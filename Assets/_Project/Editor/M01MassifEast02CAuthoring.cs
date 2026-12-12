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
    // currently saved MASSIF_EAST02 sandbox or campaign.
    public static class M01MassifEast02CAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/M01MassifEast02Sandbox.unity";
        const string Study = Base + "Scenes/Sandboxes/M01MassifEast02CSandbox.unity";
        const string Art = Base + "Art/Environment/M01MassifEast02C";
        const string MeshPath = Art + "/MASSIF_EAST02C_Exterior.asset";
        const string ExportPath = "Resources/Blender/MASSIF_EAST02C/Layout_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 MASSIF_EAST02C/";
        const string RockName = "MASSIF_EAST02C / Ridge";
        const float FlightY = 78f;
        static readonly Vector2 Spawn = new Vector2(1260f,100f);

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
            if (!condition) throw new InvalidOperationException("MASSIF_EAST02C: " + message);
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
            Need(File.Exists(ExportPath), "generate the offline mesh first: python Tools/Blender/MASSIF_EAST02C/sculpt.py");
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
                if (d.vertices[a].y <= -54.9f && d.vertices[b].y <= -54.9f)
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
            var mesh = new Mesh { name = "MASSIF_EAST02C_Exterior" };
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

        static void CheckCamera(ArcadeCameraFollow follow, Transform player, Mesh mesh)
        {
            var camera=follow.GetComponent<Camera>();
            var so=new SerializedObject(follow);
            float pitch=so.FindProperty("pitch").floatValue, yaw=so.FindProperty("yaw").floatValue;
            float size=so.FindProperty("orthographicSize").floatValue;
            Need(camera && camera.orthographic && pitch>=40f && pitch<=80f && !float.IsNaN(yaw) && !float.IsInfinity(yaw) && size>0 && !float.IsInfinity(size),"invalid gameplay camera");
            var rotation=Quaternion.Euler(pitch,yaw,0);
            var forward=rotation*Vector3.forward; var up=rotation*Vector3.up;
            float down=-forward.y, height=Mathf.Max(20f,camera.transform.position.y-player.position.y);
            float required=mesh.bounds.max.y-FlightY+size*Mathf.Abs(up.y)+(camera.nearClipPlane+18f)*down;
            // Preserve the saved gameplay camera unless its clipping margin is insufficient.
            if(required>height)
            {
                camera.transform.SetPositionAndRotation(player.position-forward*(required/down),rotation);
                camera.farClipPlane=Mathf.Max(camera.farClipPlane+(required-height)/down,
                    (required+FlightY-mesh.bounds.min.y+size*Mathf.Abs(up.y))/down+20f);
                Debug.Log($"MASSIF_EAST02C: sandbox camera height {height:F1} -> {required:F1}; unchanged pitch/yaw/size. Check shadows.");
            }
            camera.farClipPlane=Mathf.Max(camera.farClipPlane,(Mathf.Max(height,required)+FlightY-mesh.bounds.min.y+size*Mathf.Abs(up.y))/down+20f);
        }

        [MenuItem(Menu+"Install independent sandbox")]
        public static void Install()
        {
            var initial=Clean();
            Need(initial.path==Source || initial.path==Base+"Scenes/Sandboxes/M01MassifEast02BSandbox.unity",
                 "open clean MASSIF_EAST02 or EAST02B sandbox");
            string returnPath=initial.path;
            Need(!File.Exists(Study) && !File.Exists(Study+".meta") && !Directory.Exists(Art) &&
                 !File.Exists(Art+".meta"), "study exists or partial assets present; use Open, do not overwrite");
            Need(File.Exists(Source),"missing saved MASSIF_EAST02 sandbox");
            Mesh mesh=null;
            bool sceneCreated=false, artCreated=false, mapOwned=false;
            string mapPath=null;
            try
            {
                if(initial.path!=Source) EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                var source=Clean(Source);
                var oldView=Active<TacticalMapView>(source).Single();
                var sourceMap=oldView.GeographyData;
                string oldMapPath=AssetDatabase.GetAssetPath(sourceMap);
                Need(sourceMap && sourceMap.SourceSceneGuid==AssetDatabase.AssetPathToGUID(Source) &&
                     sourceMap.HasBakedTerrainSection && oldMapPath==MapPath(source), "source map is not isolated");
                var oldRocks=Active<RadarTerrainObstacle>(source);
                Need(oldRocks.Length==1 && oldRocks[0].name=="MASSIF_EAST02 / Ridge", "expected the installed high escarpment solid");
                var originalFilter=oldRocks[0].GetComponent<MeshFilter>();
                Need(originalFilter && originalFilter.sharedMesh && AssetDatabase.GetAssetPath(originalFilter.sharedMesh)==
                     Base+"Art/Environment/M01MassifEast02/MASSIF_EAST02_Exterior.asset" &&
                     originalFilter.transform.localToWorldMatrix.Equals(Matrix4x4.identity), "unexpected source mesh binding");
                var sourcePaths=oldRocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>())
                    .Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).Concat(new[]{Source,oldMapPath}).Distinct().ToArray();
                Need(sourcePaths.All(File.Exists),"source asset is not a saved native file");
                var sourceBytes=sourcePaths.Select(File.ReadAllBytes).ToArray();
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
                Need(Mathf.Abs(bounds.xMin+1100)<.01f && Mathf.Abs(bounds.xMax-2200)<.01f &&
                     Mathf.Abs(bounds.yMin+1400)<.01f && Mathf.Abs(bounds.yMax-2550)<.01f,"operation bounds changed");
                var rock=new GameObject(RockName);
                var filter=rock.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=rock.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[2];renderer.receiveShadows=true;
                rock.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(filter,rock.transform).Validate(RockName);
                foreach(var obstacle in previous) obstacle.gameObject.SetActive(false);
                Need(Active<RadarTerrainObstacle>(s).Length==1,"expected a single active study solid");
                review.Configure(new[]{renderer},mats);
                review.SetLayoutLabel("M01 / MASSIF_EAST02C (upper shoulders + folded facets)");
                var cheats=player.GetComponent<MissionCheats>();
                Need(cheats && cheats.enabled && cheats.gameObject.activeInHierarchy,"expected active scene-local MissionCheats");
                var options=new SerializedObject(cheats);
                options.FindProperty("skipTakeoff").boolValue=true;
                options.FindProperty("tripleSpeed").boolValue=true;
                options.FindProperty("infiniteAfterburner").boolValue=true;
                options.FindProperty("invulnerable").boolValue=true;
                options.FindProperty("noClip").boolValue=false;
                options.ApplyModifiedPropertiesWithoutUndo();
                // High body is deliberate; keep orthographic framing and adjust only the copied camera distance.
                Need(mesh.bounds.max.y>390f && mesh.bounds.max.y<410f,"expected high backbone");
                CheckCamera(Active<ArcadeCameraFollow>(s).Single(),player,mesh);
                Need(TerrainSectionUnion.TryBakeForAuthoring(s,FlightY,out var edges,out var fill,out int count) &&
                     count==1 && edges.Length>0 && fill.Length>0,"live Y78 union failed");
                // The old mission's route requirements are stricter than mere
                // connectivity: actual Watchers/SAMs, both southern crossings,
                // northern passage, optional access, no unintended valley entry.
                Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(s,bounds,fill,view);
                CheckSpawn(edges,fill);
                var flightReview=launch.GetComponent<M01Massif02Review>();
                if(!flightReview)flightReview=launch.gameObject.AddComponent<M01Massif02Review>();
                flightReview.Configure(Spawn,0f);
                artCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifEast02C"));
                Need(artCreated,"could not create isolated art folder");
                AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);
                EditorSceneManager.MarkSceneDirty(s);
                MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData && AssetDatabase.GetAssetPath(view.GeographyData)==mapPath,
                     "study did not receive a separate map");
                Need(EditorSceneManager.SaveScene(s),"study scene save failed");
                MissionAutoMap.Refresh(view,true);
                Need(!s.isDirty,"unexpected dirty scene after second map bake");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                VerifySaved();
                Need(sourcePaths.Select((p,i)=>File.ReadAllBytes(p).SequenceEqual(sourceBytes[i])).All(x=>x),
                     "source scene/map/mesh bytes changed");
                Selection.activeGameObject=Active<RadarTerrainObstacle>(SceneManager.GetActiveScene()).Single().gameObject;
                Debug.Log($"MASSIF_EAST02C INSTALLED: {mesh.vertexCount/3} faces; old scene/map/mesh bytes unchanged. Review spawn X1260 / Z100; Q pause, R retry.");
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=returnPath)
                    EditorSceneManager.OpenScene(returnPath,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(Study)) AssetDatabase.DeleteAsset(Study);
                if(mapOwned && mapPath!=null && File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                if(artCreated) AssetDatabase.DeleteAsset(Art);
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
            Debug.Log($"MASSIF_EAST02C spawn: {Spawn}; clearance {distance:F1}u, heading north.");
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
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(s,launch.OperationBounds,fill,view);
            var review=launch.GetComponent<M01Massif02Review>();
            Need(review && review.enabled && review.Matches(Spawn,0f),"saved review spawn/pause missing");
            var so=new SerializedObject(map);
            Need(Same(so.FindProperty("terrainEdges"),edges) && Same(so.FindProperty("terrainFill"),fill),
                 "saved map differs from current exterior");
            Debug.Log($"MASSIF_EAST02C verified: one closed solid; Y78 {edges.Length/2} edges; {fill.Length/3} fill triangles.");
        }

        [MenuItem(Menu+"Open saved sandbox")]
        public static void Open()
        {
            Clean();Need(File.Exists(Study),"study not installed");
            EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
        }

        [MenuItem(Menu+"Capture overview and three gameplay views")]
        public static void Capture()
        {
            Clean(Study);
            ArtCapture.CaptureOverview(-1100f,-1400f,2200f,2550f);
            ArtCapture.CapturePoint(1250f,-110f);
            ArtCapture.CapturePoint(1260f,100f);
            ArtCapture.CapturePoint(1260f,280f);
        }
    }
}
