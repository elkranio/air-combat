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
    // Independent saved study, never edits the POLISH02 source or campaign.
    public static class M01MassifStrip01Authoring
    {
        const string Base="Assets/_Project/";
        const string Source=Base+"Scenes/Sandboxes/M01MassifEast02D2_POLISH02Sandbox.unity";
        const string Study=Base+"Scenes/Sandboxes/M01MassifStrip01Sandbox.unity";
        const string SourceMesh=Base+"Art/Environment/M01MassifEast02D/MASSIF_EAST02D2_POLISH02_Exterior.asset";
        const string Art=Base+"Art/Environment/M01MassifStrip01";
        const string Target=Art+"/MASSIF_STRIP01_Exterior.asset";
        const string OriginalExport="Resources/Blender/MASSIF_EAST02D/D2_POLISH02_mesh.json";
        const string ExportPath="Resources/Blender/MASSIF_STRIP01/Strip_mesh.json";
        const string Menu="Air Combat/Authoring/Missions/M01 MASSIF_STRIP01/";
        const float Altitude=78f;

        [Serializable] sealed class Face { public int a,b,c,label,slot; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }
        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("MASSIF_STRIP01: "+message);
        }
        static Scene Clean()
        {
            var scene=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && scene.isLoaded &&
                 !scene.isDirty && !string.IsNullOrEmpty(scene.path),"open one clean saved scene in Edit Mode");
            return scene;
        }
        static T Active<T>(Scene scene) where T:Behaviour => scene.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>()).Single(x=>x.enabled && x.gameObject.activeInHierarchy);
        static MeshFilter Filter(Scene scene)
        {
            var rock=Active<RadarTerrainObstacle>(scene);
            var filter=rock.GetComponent<MeshFilter>();
            Need(filter && filter.sharedMesh && filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                 rock.GetComponentsInChildren<MeshFilter>().Length==1 &&
                 !rock.GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled),"invalid authoritative obstacle");
            return filter;
        }
        static Export Read(string path)
        {
            Need(File.Exists(path),"missing export; run Tools/Blender/MASSIF_STRIP01/sculpt.py");
            var d=JsonUtility.FromJson<Export>(File.ReadAllText(path));
            Need(d!=null && d.version==1 && d.vertices?.Length==5542 && d.faces?.Length==11080 &&
                 d.cornerUV?.Length==33240 && d.rim?.Length==386,"unexpected export "+path);
            return d;
        }
        static Vector3[] Flat(Export d)
        {
            var p=new Vector3[d.faces.Length*3];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];
                Need(f.slot==0 && (f.label==0 || f.label==1),"unexpected atlas slot");
                p[3*i]=d.vertices[f.a];p[3*i+1]=d.vertices[f.b];p[3*i+2]=d.vertices[f.c];
                for(int j=0;j<3;j++)
                {
                    var uv=d.cornerUV[3*i+j];
                    Need(uv.x>.5f*f.label && uv.x<.5f*(f.label+1) && uv.y>.5f && uv.y<1f,"atlas tile changed");
                }
            }
            return p;
        }
        static void Match(Mesh mesh,Export d)
        {
            Need(mesh && mesh.isReadable && mesh.subMeshCount==1 && mesh.vertices.SequenceEqual(Flat(d)) &&
                 mesh.uv.SequenceEqual(d.cornerUV) && mesh.GetTriangles(0).SequenceEqual(Enumerable.Range(0,33240)),
                 "native mesh differs from exact export");
        }
        static void Compare(Export a,Export b)
        {
            const int half=2771;
            Need(a.rim.SequenceEqual(b.rim) && b.vertices.Max(p=>p.y)<=a.vertices.Max(p=>p.y),"rim/crest changed");
            int moved=0,affected=0;
            for(int i=0;i<half;i++)
            {
                var p=a.vertices[i];var q=b.vertices[i];
                var low=a.vertices[i+half];var bottom=b.vertices[i+half];
                Need(bottom.x==q.x && bottom.z==q.z && bottom.y==low.y && bottom.y<q.y,"paired shell differs");
                if(p.Equals(q)){Need(bottom.Equals(low),"unexpected underside change");continue;}
                int row=i/14,col=i%14;
                Need(i<181*14 && ((row>=105 && row<=117)||(row>=140 && row<=171)) && col>=4 && col<=9 &&
                     p.y>90 && q.y>90 && p.z==q.z && Mathf.Abs(p.x-q.x)<=3.01f,"protected station moved "+i);
                moved++;
            }
            Need(moved==263,"unexpected moved upper point count");
            foreach(int k in a.rim)Need(a.vertices[k].Equals(b.vertices[k]) && a.vertices[k+half].Equals(b.vertices[k+half]),"buried rim changed");
            for(int i=0;i<a.faces.Length;i++)
            {
                var f=a.faces[i];var g=b.faces[i];
                Need(f.a==g.a && f.b==g.b && f.c==g.c && f.label==g.label && f.slot==g.slot,"source topology differs");
                var p=a.vertices[f.a];var q=a.vertices[f.b];var r=a.vertices[f.c];
                var x=b.vertices[f.a];var y=b.vertices[f.b];var z=b.vertices[f.c];
                bool movedFace=!p.Equals(x)||!q.Equals(y)||!r.Equals(z);
                bool crossing=Mathf.Min(p.y,q.y,r.y)<=Altitude+.001f && Mathf.Max(p.y,q.y,r.y)>=Altitude;
                if(crossing)Need(!movedFace && Enumerable.Range(3*i,3).All(k=>a.cornerUV[k].Equals(b.cornerUV[k])),"flight section changed");
                if(i<5154 && movedFace)
                {
                    Need(f.label==1 && Vector3.Cross(y-x,z-x).y>.25f*Vector3.Cross(q-p,r-p).y,"folded upper face "+i);
                    affected++;
                }
            }
            Need(affected==646,"unexpected changed upper face count");
        }
        static Mesh Build(Export d)
        {
            var m=new Mesh{name="MASSIF_STRIP01_Exterior"};
            try
            {
                m.vertices=Flat(d);m.uv=d.cornerUV;
                m.SetTriangles(Enumerable.Range(0,33240).ToArray(),0);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
                return m;
            }
            catch{Object.DestroyImmediate(m);throw;}
        }
        static (Vector2[] edges,Vector2[] fill) Section(Scene scene)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,Altitude,out var edges,out var fill,out int count) &&
                 count==1 && edges.Length>0 && fill.Length>0,"invalid live section");
            return (edges,fill);
        }
        static string MapPath(Scene scene)=>Base+"Generated/MissionMaps/"+scene.name+"_"+
            AssetDatabase.AssetPathToGUID(scene.path).Substring(0,8)+".asset";
        static void CheckPoints(SerializedProperty p,Vector2[] values)
        {
            Need(p!=null && p.arraySize==values.Length,"saved map size differs");
            for(int i=0;i<values.Length;i++)Need(p.GetArrayElementAtIndex(i).vector2Value.Equals(values[i]),"saved map differs");
        }
        static void CheckMap(Scene scene,Vector2[] edges,Vector2[] fill)
        {
            var view=Active<TacticalMapView>(scene);var map=view.GeographyData;
            Need(map && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(scene.path) && AssetDatabase.GetAssetPath(map)==MapPath(scene) &&
                 map.SectionAltitude==Altitude && map.HasBakedTerrainSection && map.ObstacleCount==1,"invalid isolated map");
            var so=new SerializedObject(map);
            CheckPoints(so.FindProperty("terrainEdges"),edges);CheckPoints(so.FindProperty("terrainFill"),fill);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(scene,Active<Mission01LaunchSequence>(scene).OperationBounds,fill,view);
            Need(Active<M01Massif02Review>(scene).Matches(new Vector2(1260f,100f),0),"review spawn changed");
        }
        [MenuItem(Menu+"Install from saved POLISH02")]
        public static void Install()
        {
            var source=Clean();Need(source.path==Source,"open saved POLISH02 first");
            M01MassifEast02DAuthoring.VerifySaved();
            Need(AssetDatabase.GetAssetPath(Filter(source).sharedMesh)==SourceMesh,"wrong source mesh");
            var a=Read(OriginalExport);var b=Read(ExportPath);
            Match(Filter(source).sharedMesh,a);Compare(a,b);
            var original=Section(source);
            if(File.Exists(Study))
            {
                Open();VerifySaved();
                var retained=Section(SceneManager.GetActiveScene());
                Need(retained.edges.SequenceEqual(original.edges) && retained.fill.SequenceEqual(original.fill),"retained study section differs");
                return;
            }
            Need(!File.Exists(Study+".meta") && !AssetDatabase.IsValidFolder(Art) && !Directory.Exists(Art) &&
                 !File.Exists(Art+".meta"),"partial outputs are present");
            Mesh mesh=null;string mapPath=null;bool sceneCreated=false,mapOwned=false,folderCreated=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Study),"copy failed");sceneCreated=true;
                var scene=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                mapPath=MapPath(scene);Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"),"map occupied");mapOwned=true;
                var filter=Filter(scene);
                mesh=Build(b);filter.sharedMesh=mesh;
                new Wall02MeshSculpt(filter,filter.transform).Validate(mesh.name);
                var section=Section(scene);
                Need(section.edges.SequenceEqual(original.edges) && section.fill.SequenceEqual(original.fill),"live flight section differs");
                folderCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifStrip01"));
                Need(folderCreated,"could not create isolated art folder");
                AssetDatabase.CreateAsset(mesh,Target);AssetDatabase.SaveAssetIfDirty(mesh);
                Active<M01ChunkLayoutCorrect02Review>(scene).SetLayoutLabel("M01 / MASSIF_STRIP01 (Original atlas)");
                EditorSceneManager.MarkSceneDirty(scene);
                var view=Active<TacticalMapView>(scene);
                MissionAutoMap.Refresh(view,true);
                Need(EditorSceneManager.SaveScene(scene),"could not save isolated scene");
                MissionAutoMap.Refresh(view,true);Need(!scene.isDirty,"map refresh left scene dirty");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=Source)EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                if(mapOwned && File.Exists(mapPath))AssetDatabase.DeleteAsset(mapPath);
                if(folderCreated)AssetDatabase.DeleteAsset(Art);
                if(mesh && !AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
                throw;
            }
            Debug.Log("MASSIF_STRIP01 installed / exact section retained; visual acceptance pending");
        }
        [MenuItem(Menu+"Open saved study")]
        public static void Open()
        {
            Clean();Need(File.Exists(Study),"install the study first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
        }
        [MenuItem(Menu+"Verify saved study")]
        public static void VerifySaved()
        {
            var scene=Clean();Need(scene.path==Study,"wrong study scene");
            var filter=Filter(scene);Need(AssetDatabase.GetAssetPath(filter.sharedMesh)==Target,"wrong isolated mesh");
            var a=Read(OriginalExport);var b=Read(ExportPath);Compare(a,b);Match(filter.sharedMesh,b);
            new Wall02MeshSculpt(filter,filter.transform).Validate(filter.sharedMesh.name);
            var section=Section(scene);CheckMap(scene,section.edges,section.fill);
        }
    }
}
