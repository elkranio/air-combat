using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirCombat
{
    public static class M01MassifShoulder01Authoring
    {
        const string Base="Assets/_Project/";
        const string Source=Base+"Scenes/Sandboxes/M01MassifStrip01Sandbox.unity";
        const string Study=Base+"Scenes/Sandboxes/M01MassifShoulder01Sandbox.unity";
        const string SourceMap=Base+"Generated/MissionMaps/M01MassifStrip01Sandbox_8846f8cf.asset";
        const string Art=Base+"Art/Environment/M01MassifShoulder01";
        const string Target=Art+"/MASSIF_SHOULDER01_Exterior.asset";
        const string SourceExport="Resources/Blender/MASSIF_STRIP01/Strip_mesh.json";
        const string ExportPath="Resources/Blender/MASSIF_SHOULDER01/Shoulder_mesh.json";
        const string Menu="Air Combat/Authoring/Missions/M01 MASSIF_SHOULDER01/";
        static readonly Vector2 Spawn=new Vector2(1400f,-350f);
        const float Heading=180f;

        [Serializable] sealed class Face { public int a,b,c,label,slot; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }
        static void Need(bool ok,string message)
        { if(!ok)throw new InvalidOperationException("MASSIF_SHOULDER01: "+message); }
        static Scene Clean()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && s.isLoaded &&
                 !s.isDirty && !string.IsNullOrEmpty(s.path),"open one clean saved Edit Mode scene");
            return s;
        }
        static T Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>()).Single(c=>c.enabled && c.gameObject.activeInHierarchy);
        static MeshFilter Filter(Scene s)
        {
            var rock=Active<RadarTerrainObstacle>(s);
            var f=rock.GetComponent<MeshFilter>();
            Need(f && f.sharedMesh && f.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                rock.GetComponentsInChildren<MeshFilter>().Length==1 &&
                !rock.GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled),"invalid authoritative obstacle");
            return f;
        }
        static Export Read(string p)
        {
            Need(File.Exists(p),"missing export: run sculpt.py");
            var d=JsonUtility.FromJson<Export>(File.ReadAllText(p));
            Need(d!=null && d.version==1 && d.vertices?.Length==5542 && d.faces?.Length==11080 &&
                 d.cornerUV?.Length==33240 && d.rim?.Length==386,"unexpected export "+p);
            return d;
        }
        static Vector3[] Flat(Export d)
        {
            var v=new Vector3[d.faces.Length*3];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];v[3*i]=d.vertices[f.a];v[3*i+1]=d.vertices[f.b];v[3*i+2]=d.vertices[f.c];
            }
            return v;
        }
        static void Match(Mesh m,Export d)
        {
            Need(m && m.isReadable && m.subMeshCount==1 && m.vertices.SequenceEqual(Flat(d)) &&
                 m.uv.SequenceEqual(d.cornerUV) && m.GetTriangles(0).SequenceEqual(Enumerable.Range(0,33240)),"native mesh mismatch");
        }
        static void Compare(Export a,Export b)
        {
            Need(a.rim.SequenceEqual(b.rim) && a.cornerUV.SequenceEqual(b.cornerUV),"rim/atlas changed");
            int moved=0,affected=0;
            for(int i=0;i<a.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=b.vertices[i];
                if(p.Equals(q))continue;
                Need(i<181*14 && i/14>=140 && i/14<=171 && i%14>=4 && i%14<=9 &&
                     p.x==q.x && p.z==q.z && p.y>90 && q.y>90 && !a.rim.Contains(i),"protected vertex changed");
                moved++;
            }
            for(int i=0;i<a.faces.Length;i++)
            {
                var f=a.faces[i];var g=b.faces[i];
                Need(f.a==g.a && f.b==g.b && f.c==g.c && f.label==g.label && f.slot==g.slot,"topology changed");
                var p=a.vertices[f.a];var q=a.vertices[f.b];var r=a.vertices[f.c];
                var x=b.vertices[f.a];var y=b.vertices[f.b];var z=b.vertices[f.c];
                if(p.Equals(x)&&q.Equals(y)&&r.Equals(z))continue;
                Need(i<5154 && f.label==1 && !(Mathf.Min(p.y,q.y,r.y)<=78.001f && Mathf.Max(p.y,q.y,r.y)>=78f) &&
                     Vector3.Cross(y-x,z-x).y>0,"crossing or projection changed");
                affected++;
            }
            Need(moved==189 && affected==452,"unexpected deformation size");
        }
        static Mesh Build(Export d)
        {
            var m=new Mesh{name="MASSIF_SHOULDER01_Exterior"};
            m.vertices=Flat(d);m.uv=d.cornerUV;m.SetTriangles(Enumerable.Range(0,33240).ToArray(),0);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }
        static string MapPath(Scene s)=>Base+"Generated/MissionMaps/"+s.name+"_"+
            AssetDatabase.AssetPathToGUID(s.path).Substring(0,8)+".asset";
        static void CheckPoints(SerializedProperty p,Vector2[] values)
        {
            Need(p!=null && p.arraySize==values.Length,"map size changed");
            for(int i=0;i<values.Length;i++)Need(p.GetArrayElementAtIndex(i).vector2Value.Equals(values[i]),"map coordinate changed");
        }
        [MenuItem(Menu+"Install from saved STRIP01")]
        public static void Install()
        {
            var s=Clean();Need(s.path==Source,"open saved STRIP01 first");
            M01MassifStrip01Authoring.VerifySaved();
            var a=Read(SourceExport);var b=Read(ExportPath);Compare(a,b);Match(Filter(s).sharedMesh,a);
            Need(!File.Exists(Study) && !File.Exists(Study+".meta") && !Directory.Exists(Art) &&
                 !File.Exists(Art+".meta"),"existing or partial study; open it instead");
            Need(AssetDatabase.GetAssetPath(Active<TacticalMapView>(s).GeographyData)==SourceMap,"unexpected source map");
            Mesh m=null;string mapPath=null;bool sceneCreated=false,mapCreated=false,folderCreated=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Study),"scene copy failed");sceneCreated=true;
                var copy=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                var filter=Filter(copy);m=Build(b);filter.sharedMesh=m;
                new Wall02MeshSculpt(filter,filter.transform).Validate(m.name);
                folderCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifShoulder01"));
                Need(folderCreated,"art folder failed");AssetDatabase.CreateAsset(m,Target);AssetDatabase.SaveAssetIfDirty(m);
                mapPath=MapPath(copy);Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"),"map occupied");
                Need(AssetDatabase.CopyAsset(SourceMap,mapPath),"map copy failed");mapCreated=true;
                var map=AssetDatabase.LoadAssetAtPath<MissionMapData>(mapPath);
                var data=new SerializedObject(map);
                data.FindProperty("sourceSceneGuid").stringValue=AssetDatabase.AssetPathToGUID(copy.path);
                data.FindProperty("sourceFingerprint").stringValue="";data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(map);
                var view=Active<TacticalMapView>(copy);view.SetGeographyForAuthoring(map);
                var vs=new SerializedObject(view);vs.FindProperty("autoBakeMap").boolValue=false;vs.ApplyModifiedPropertiesWithoutUndo();
                Active<M01Massif02Review>(copy).Configure(Spawn,Heading);
                Active<M01ChunkLayoutCorrect02Review>(copy).SetLayoutLabel("M01 / MASSIF_SHOULDER01 (geometry only)");
                EditorSceneManager.MarkSceneDirty(copy);Need(EditorSceneManager.SaveScene(copy),"save failed");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=Source)EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                if(mapCreated && File.Exists(mapPath))AssetDatabase.DeleteAsset(mapPath);
                if(folderCreated)AssetDatabase.DeleteAsset(Art);
                if(m && !AssetDatabase.Contains(m))Object.DestroyImmediate(m);
                throw;
            }
            Debug.Log("MASSIF_SHOULDER01 installed; exact flight section retained; art review pending");
        }
        [MenuItem(Menu+"Open saved sandbox")]
        public static void Open()
        {
            Clean();Need(File.Exists(Study),"install first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
        }
        [MenuItem(Menu+"Verify saved sandbox")]
        public static void VerifySaved()
        {
            var s=Clean();Need(s.path==Study,"wrong study");
            var f=Filter(s);Need(AssetDatabase.GetAssetPath(f.sharedMesh)==Target,"wrong mesh");
            var a=Read(SourceExport);var b=Read(ExportPath);Compare(a,b);Match(f.sharedMesh,b);
            new Wall02MeshSculpt(f,f.transform).Validate(f.sharedMesh.name);
            var view=Active<TacticalMapView>(s);var map=view.GeographyData;
            var original=AssetDatabase.LoadAssetAtPath<MissionMapData>(SourceMap);
            Need(map && original && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(s.path) &&
                 AssetDatabase.GetAssetPath(map)==MapPath(s) && !view.AutoBakeMap && map.HasBakedTerrainSection &&
                 map.SectionAltitude==78f && map.ObstacleCount==1,"invalid isolated map");
            Need(TerrainSectionUnion.TryBakeForAuthoring(s,78f,out var edges,out var fill,out int count) &&
                 count==1 && edges.Length>0 && fill.Length>0,"invalid live section");
            foreach(var asset in new[]{map,original})
            {
                var data=new SerializedObject(asset);CheckPoints(data.FindProperty("terrainEdges"),edges);
                CheckPoints(data.FindProperty("terrainFill"),fill);
            }
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(s,Active<Mission01LaunchSequence>(s).OperationBounds,fill,view);
            Need(Active<M01Massif02Review>(s).Matches(Spawn,Heading),"review start changed");
        }
    }
}
