using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // One independent green-massif art study. Never replace or regenerate the
    // currently saved M01 mountain sandbox (whatever its local art revision).
    public static class M01Massif02BAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/M01Massif02Sandbox.unity";
        const string Study = Base + "Scenes/Sandboxes/M01Massif02BSandbox.unity";
        const string Art = Base + "Art/Environment/M01Massif02B";
        const string MeshPath = Art + "/MASSIF02B_Exterior.asset";
        const string ExportPath = "Resources/Blender/MASSIF02B/Massif02B_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 MASSIF02B/";
        const string RockName = "MASSIF02B / East Flank";
        const float FlightY = 78f;
        static readonly Vector2 Spawn = new Vector2(1191f,-185f);

        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("MASSIF02B: " + message);
        }

        static T[] Active<T>(Scene s) where T : Behaviour => s.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>())
            .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();

        static Scene Clean(string expected = null)
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && s.IsValid() && s.isLoaded &&
                 !s.isDirty && !string.IsNullOrEmpty(s.path), "open one clean saved scene in idle Edit Mode");
            Need(expected == null || s.path == expected, "expected " + expected + ", got " + s.path);
            return s;
        }

        static string MapPath(Scene s) => Base + "Generated/MissionMaps/" + s.name + "_" +
            AssetDatabase.AssetPathToGUID(s.path).Substring(0,8) + ".asset";

        static Mesh Build(BakedGroundSurface ground)
        {
            Need(File.Exists(ExportPath), "generate the offline mesh first: python Tools/Blender/MASSIF02B/sculpt.py");
            var d = JsonUtility.FromJson<Export>(File.ReadAllText(ExportPath));
            Need(d != null && d.version == 1 && d.vertices?.Length > 0 && d.faces?.Length > 0 &&
                 d.cornerUV?.Length == d.faces.Length * 3 && d.rim?.Length > 0, "bad mesh export");
            // Every exposed low toe edge must actually be buried in the existing F ground.
            // The higher end/rear rim is part of the closed exterior, not a buried toe.
            int half = d.vertices.Length / 2;
            Need(half * 2 == d.vertices.Length, "expected paired top/bottom export");
            for (int i=0; i<d.rim.Length; i++)
            {
                int a=d.rim[i], b=d.rim[(i+1)%d.rim.Length];
                Need(a>=0 && a<half && b>=0 && b<half, "bad rim index");
                CheckBuried(d.vertices[a+half],d.vertices[b+half],ground);
                if (d.vertices[a].y <= -21.9f && d.vertices[b].y <= -21.9f)
                    CheckBuried(d.vertices[a],d.vertices[b],ground);
            }
            var flat = new Vector3[d.faces.Length * 3];
            for (int i=0; i<d.faces.Length; i++)
            {
                var f=d.faces[i];
                Need(f.slot == 0 && (f.label == 0 || f.label == 1), "unexpected face material");
                Vector3 a=d.vertices[f.a], b=d.vertices[f.b], c=d.vertices[f.c];
                float lo=Mathf.Min(a.y,b.y,c.y), hi=Mathf.Max(a.y,b.y,c.y);
                Need(!(lo <= FlightY + .001f && hi >= FlightY) || f.label == 1, "flight section must be rock");
                flat[3*i]=a; flat[3*i+1]=b; flat[3*i+2]=c;
            }
            var mesh = new Mesh { name = "MASSIF02B_Exterior" };
            try
            {
                mesh.vertices=flat; mesh.uv=d.cornerUV;
                mesh.SetTriangles(Enumerable.Range(0,flat.Length).ToArray(),0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
            catch { Object.DestroyImmediate(mesh); throw; }
        }

        static void CheckBuried(Vector3 a, Vector3 b, BakedGroundSurface ground)
        {
            int steps = Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/5));
            for (int i=0;i<=steps;i++)
            {
                var p=Vector3.Lerp(a,b,i/(float)steps);
                Need(ground.TrySample(p,out float y,out _,out _) && y-p.y>2, "unburied toe/closure at " + p);
            }
        }

        [MenuItem(Menu+"Install independent sandbox")]
        public static void Install()
        {
            var initial=Clean();
            Need(initial.path==Source,"open clean MASSIF02 sandbox");
            string returnPath=initial.path;
            Need(!File.Exists(Study) && !File.Exists(Study+".meta") && !Directory.Exists(Art) &&
                 !File.Exists(Art+".meta"), "study already exists or partial assets present; use Open, do not overwrite");
            // Copy the working MASSIF02 with its camera and review settings.
            var source=initial;
            Clean(Source);
            var oldView=Active<TacticalMapView>(source).Single();
            var sourceMap=oldView.GeographyData;
            string oldMapPath=AssetDatabase.GetAssetPath(sourceMap);
            Need(sourceMap && sourceMap.SourceSceneGuid==AssetDatabase.AssetPathToGUID(Source) &&
                 sourceMap.HasBakedTerrainSection && oldMapPath==MapPath(source), "source map is not isolated");
            byte[] oldSceneBytes=File.ReadAllBytes(Source), oldMapBytes=File.ReadAllBytes(oldMapPath);
            var oldRock=Active<RadarTerrainObstacle>(source).Single();
            var oldFilter=oldRock.GetComponent<MeshFilter>();
            const string SourceMesh=Base+"Art/Environment/M01Massif02/MASSIF02_Exterior.asset";
            Need(oldRock.name=="MASSIF02 / East Flank" && oldFilter && oldFilter.sharedMesh &&
                 AssetDatabase.GetAssetPath(oldFilter.sharedMesh)==SourceMesh &&
                 oldFilter.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected MASSIF02 source binding");
            byte[] oldMeshBytes=File.ReadAllBytes(SourceMesh);
            float sourceCrest=oldFilter.sharedMesh.bounds.max.y;
            Mesh mesh=null;
            bool sceneCreated=false, artCreated=false, mapOwned=false;
            string mapPath=null;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Study), "could not copy saved source scene");
                sceneCreated=true;
                var s=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                mapPath=MapPath(s);
                Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"), "study map path already occupied");
                mapOwned=true;
                var ground=Active<MissionGroundSurface>(s).Single().Data;
                var launch=Active<Mission01LaunchSequence>(s).Single();
                var view=Active<TacticalMapView>(s).Single();
                var review=Active<M01ChunkLayoutCorrect02Review>(s).Single();
                var follow=Active<ArcadeCameraFollow>(s).Single();
                var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
                Need(ground && ground.IsValid && player &&
                     new SerializedObject(launch).FindProperty("cruiseAltitude").floatValue==FlightY,
                     "unexpected ground, player or cruise altitude");
                var previous=Active<RadarTerrainObstacle>(s);
                var mats=Enumerable.Range(0,3).Select(i=>AssetDatabase.LoadAssetAtPath<Material>(
                    Base+"Art/Environment/M01MountainChunk02E/Faces_"+"ABC"[i]+".mat")).ToArray();
                Need(mats.All(m=>m),"missing existing F mountain atlas materials");
                mesh=Build(ground);
                var bounds=launch.OperationBounds;
                Need(bounds.Contains(new Vector2(mesh.bounds.min.x,mesh.bounds.min.z)) &&
                     bounds.Contains(new Vector2(mesh.bounds.max.x,mesh.bounds.max.z)),"study outside operation bounds");
                var rock=new GameObject(RockName);
                var filter=rock.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=rock.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[2];renderer.receiveShadows=true;
                rock.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(filter,rock.transform).Validate(RockName);
                // Deactivate only in the copied scene. Keep original objects and
                // all prefab/material bindings intact in the source sandbox.
                foreach(var obstacle in previous) obstacle.gameObject.SetActive(false);
                Need(Active<RadarTerrainObstacle>(s).Length==1,"expected a single active study solid");
                review.Configure(new[]{renderer},mats);
                review.SetLayoutLabel("M01 / MASSIF02B (block sculpt)");
                var cheats=player.GetComponent<MissionCheats>();
                Need(cheats && cheats.enabled && cheats.gameObject.activeInHierarchy,"expected active scene-local MissionCheats");
                var options=new SerializedObject(cheats);
                options.FindProperty("skipTakeoff").boolValue=true;
                options.FindProperty("tripleSpeed").boolValue=true;
                options.FindProperty("infiniteAfterburner").boolValue=true;
                options.FindProperty("invulnerable").boolValue=true;
                options.FindProperty("noClip").boolValue=false;
                options.ApplyModifiedPropertiesWithoutUndo();
                Need(follow && mesh.bounds.max.y <= sourceCrest + .001f, "unexpected higher crest or missing camera");
                Need(TerrainSectionUnion.TryBakeForAuthoring(s,FlightY,out var edges,out var fill,out int count) &&
                     count==1 && edges.Length>0 && fill.Length>0,"live Y78 union failed");
                CheckSpawn(edges,fill);
                var oldSection=new SerializedObject(sourceMap);
                Need(Same(oldSection.FindProperty("terrainEdges"),edges) &&
                     Same(oldSection.FindProperty("terrainFill"),fill),"Y78 map section changed relative to MASSIF02");
                var flightReview=launch.GetComponent<M01Massif02Review>();
                Need(flightReview && flightReview.enabled && flightReview.Matches(Spawn,0f),"source review controls changed");
                artCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01Massif02B"));
                Need(artCreated,"could not create isolated art folder");
                AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);
                EditorSceneManager.MarkSceneDirty(s);
                MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData && AssetDatabase.GetAssetPath(view.GeographyData)==mapPath,
                     "study did not receive a separate map");
                Need(EditorSceneManager.SaveScene(s),"study scene save failed");
                // First bake created and bound the unique map; after saving the
                // scene, repeat to persist the clean disk fingerprint.
                MissionAutoMap.Refresh(view,true);
                Need(!s.isDirty,"unexpected dirty scene after second map bake");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                VerifySaved();
                Need(File.ReadAllBytes(Source).SequenceEqual(oldSceneBytes) &&
                     File.ReadAllBytes(oldMapPath).SequenceEqual(oldMapBytes) &&
                     File.ReadAllBytes(SourceMesh).SequenceEqual(oldMeshBytes),"source scene/map/mesh bytes changed");
                Selection.activeGameObject=Active<RadarTerrainObstacle>(SceneManager.GetActiveScene()).Single().gameObject;
                Debug.Log($"MASSIF02B INSTALLED: {mesh.vertexCount/3} faces; old scene/map unchanged. Review spawn X1191 / Z-185; Q pause, R retry.");
            }
            catch
            {
                // Never save or reconstruct the source. Remove only assets
                // created in this attempt; leave an existing study untouched.
                if (sceneCreated)
                {
                    EditorSceneManager.OpenScene(returnPath,OpenSceneMode.Single);
                    if (File.Exists(Study)) AssetDatabase.DeleteAsset(Study);
                    if (mapOwned && mapPath!=null && File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                }
                else if (SceneManager.GetActiveScene().path!=returnPath)
                    EditorSceneManager.OpenScene(returnPath,OpenSceneMode.Single);
                if (artCreated) AssetDatabase.DeleteAsset(Art);
                if(mesh && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
                throw;
            }
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;

        static void CheckSpawn(Vector2[] edges,Vector2[] fill)
        {
            float distance=float.PositiveInfinity;
            for(int i=0;i<edges.Length;i+=2)
            {
                Vector2 a=edges[i], v=edges[i+1]-a;
                float t=Mathf.Clamp01(Vector2.Dot(Spawn-a,v)/Mathf.Max(1e-8f,v.sqrMagnitude));
                distance=Mathf.Min(distance,Vector2.Distance(Spawn,a+t*v));
            }
            for(int i=0;i<fill.Length;i+=3)
            {
                Vector2 a=fill[i],b=fill[i+1],c=fill[i+2];
                float x=Cross(b-a,Spawn-a),y=Cross(c-b,Spawn-b),z=Cross(a-c,Spawn-c);
                Need(!(x>=0f && y>=0f && z>=0f) && !(x<=0f && y<=0f && z<=0f),"spawn inside rock");
            }
            Need(distance>12f && distance<60f,"spawn is not a safe near-wall point: "+distance);
            Debug.Log($"MASSIF02B spawn: {Spawn}; clearance {distance:F1}u, heading north.");
        }

        static bool Same(SerializedProperty p, Vector2[] values)
        {
            if(p==null || p.arraySize!=values.Length)return false;
            for(int i=0;i<values.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(values[i]))return false;
            return true;
        }

        [MenuItem(Menu+"Verify saved sandbox")]
        public static void VerifySaved()
        {
            var s=Clean(Study);
            var rock=Active<RadarTerrainObstacle>(s).Single();
            var filter=rock.GetComponent<MeshFilter>();
            Need(rock.name==RockName && filter && filter.sharedMesh &&
                 AssetDatabase.GetAssetPath(filter.sharedMesh)==MeshPath &&
                 filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected study binding");
            new Wall02MeshSculpt(filter,rock.transform).Validate(RockName);
            var view=Active<TacticalMapView>(s).Single();
            var map=view.GeographyData;
            Need(map && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(Study) && map.ObstacleCount==1 &&
                 map.SectionAltitude==FlightY && map.HasBakedTerrainSection &&
                 AssetDatabase.GetAssetPath(map)==MapPath(s),"bad isolated map");
            Need(TerrainSectionUnion.TryBakeForAuthoring(s,FlightY,out var edges,out var fill,out int count) &&
                 count==1 && edges.Length>0 && fill.Length>0,"missing live section");
            CheckSpawn(edges,fill);
            var launch=Active<Mission01LaunchSequence>(s).Single();
            var review=launch.GetComponent<M01Massif02Review>();
            Need(review && review.enabled && review.Matches(Spawn,0f),"saved review spawn/pause missing");
            var so=new SerializedObject(map);
            Need(Same(so.FindProperty("terrainEdges"),edges) && Same(so.FindProperty("terrainFill"),fill),
                 "saved map differs from current exterior");
            Debug.Log($"MASSIF02B verified: one closed solid; Y78 {edges.Length/2} edges; {fill.Length/3} fill triangles.");
        }

        [MenuItem(Menu+"Open saved sandbox")]
        public static void Open()
        {
            Clean();Need(File.Exists(Study),"study not installed");
            EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
        }

        [MenuItem(Menu+"Capture three gameplay-scale views")]
        public static void Capture()
        {
            Clean(Study);
            ArtCapture.CapturePoint(1191f,-185f);
            ArtCapture.CapturePoint(1179f,-91f);
            ArtCapture.CapturePoint(1151f,-15f);
        }
    }
}
