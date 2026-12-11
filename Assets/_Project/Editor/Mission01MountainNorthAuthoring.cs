using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tri=AirCombat.Mission01MountainChunk01Authoring.Tri;
namespace AirCombat
{
    // Append two authored northbound chunks transactionally; G3/04/05/06 remain read-only.
    public static class Mission01MountainNorthAuthoring
    {
        const string Base="Assets/_Project/", Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string G3=Base+"Art/Environment/M01MountainChunk02G3/Chunk02G3.asset", Four=Base+"Art/Environment/M01MountainChunk04/Chunk04.asset", SouthFolder=Base+"Art/Environment/M01MountainSouth", E=Base+"Art/Environment/M01MountainChunk02E/";
        const string Folder=Base+"Art/Environment/M01MountainNorth", Files="Resources/Blender/M01_MOUNTAIN_CHUNK07_08/", Source="Resources/Blender/M01_MOUNTAIN_CHUNK02G3/chunk02g3_mesh.json";
        static string MeshPath(int i)=>Folder+"/Chunk"+i.ToString("00")+".asset";
        static string Name(int i)=>"CHUNK"+i.ToString("00")+" / northern extension";
        static string Export(int i)=>Files+"chunk"+i.ToString("00")+"_mesh.json";
        [Serializable] sealed class Context {public int version=1;public float northBoundary;public Tri[] ground;}
        [Serializable] struct Face {public int a,b,c,slot,parent,label;}
        [Serializable] sealed class Data {public int version;public Vector3[] vertices,overlap,spine;public Face[] faces;public Vector2[] cornerUV;public int[] rim;}
        [Serializable] sealed class Manifest {public int version;public int[] totalFaces,topFaces;public float northBoundary;public string sourceSha256,contextSha256;public string[] derivedSha256,atlasSha256;}
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("M01 north extension: "+msg);}
        static string Hash(string p){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(p)==h;
        static T One<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single(t=>t.gameObject.activeInHierarchy);
        static Transform Child(Transform p,string name)=>p.Cast<Transform>().SingleOrDefault(t=>t.name==name);
        static RadarTerrainObstacle[] Active(Scene s)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        static Scene Resolve(out Transform root,out Transform g3,out Transform four,out Transform five,out Transform six,out TacticalMapView view,out string mapPath,out float boundary)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for imports/compilation.");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks").transform;
            g3=Child(root,"CHUNK02 / stepped alpine relief");four=Child(root,"CHUNK04 / southern continuation");five=Child(root,"CHUNK05 / southern extension");six=Child(root,"CHUNK06 / southern extension");
            Need(g3&&four&&five&&six&&g3.gameObject.activeInHierarchy&&four.gameObject.activeInHierarchy&&five.gameObject.activeInHierarchy&&six.gameObject.activeInHierarchy&&g3.localToWorldMatrix.Equals(Matrix4x4.identity)&&four.localToWorldMatrix.Equals(Matrix4x4.identity)&&five.localToWorldMatrix.Equals(Matrix4x4.identity)&&six.localToWorldMatrix.Equals(Matrix4x4.identity)&&root.localToWorldMatrix.Equals(Matrix4x4.identity),"missing south baseline / unexpected transform.");
            Need(AssetDatabase.GetAssetPath(g3.GetComponent<MeshFilter>().sharedMesh)==G3&&AssetDatabase.GetAssetPath(four.GetComponent<MeshFilter>().sharedMesh)==Four&&AssetDatabase.GetAssetPath(five.GetComponent<MeshFilter>().sharedMesh)==SouthFolder+"/Chunk05.asset"&&AssetDatabase.GetAssetPath(six.GetComponent<MeshFilter>().sharedMesh)==SouthFolder+"/Chunk06.asset","expected G3/04/05/06 active.");
            Need(Active(s).Length==4&&!Child(root,Name(7))&&!Child(root,Name(8)),"expected only south baseline before north extension.");
            boundary=One<Mission01LaunchSequence>(s).OperationBounds.yMax;Need(Mathf.Abs(boundary-2550f)<.01f,"operation boundary differs from documented Z=2550: "+boundary);
            view=One<TacticalMapView>(s);var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(Workbench);mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");return s;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 North - Export F context")]
        public static void Prepare()
        {
            var s=Resolve(out _,out var g3,out _,out _,out _,out _,out _,out float boundary);
            Need(!File.Exists(Files+"M01_Mountain_Chunk07_08.blend"),"existing editable source; do not overwrite.");
            var data=One<MissionGroundSurface>(s).Data;Need(data&&data.IsValid,"missing F ground.");var bank=new SerializedObject(data);var vp=bank.FindProperty("vertices");var tp=bank.FindProperty("triangles");Need(vp!=null&&tp!=null&&tp.arraySize%3==0,"missing F arrays.");
            var v=new Vector3[vp.arraySize];for(int i=0;i<v.Length;i++)v[i]=vp.GetArrayElementAtIndex(i).vector3Value;
            var bounds=g3.GetComponent<MeshFilter>().sharedMesh.bounds;var list=new List<Tri>();for(int i=0;i<tp.arraySize;i+=3){var a=v[tp.GetArrayElementAtIndex(i).intValue];var b=v[tp.GetArrayElementAtIndex(i+1).intValue];var c=v[tp.GetArrayElementAtIndex(i+2).intValue];if(Mathf.Min(a.x,b.x,c.x)>bounds.max.x+500||Mathf.Max(a.x,b.x,c.x)<bounds.min.x-500||Mathf.Max(a.z,b.z,c.z)<-1990f||Mathf.Min(a.z,b.z,c.z)>bounds.max.z+850f)continue;list.Add(new Tri{a=a,b=b,c=c});}
            Need(list.Count>0,"empty F excerpt.");Directory.CreateDirectory(Files);File.WriteAllText(Files+"context.json",JsonUtility.ToJson(new Context{ground=list.ToArray(),northBoundary=boundary},true));Debug.Log($"North: {list.Count} real F triangles; boundary Z={boundary}; south baseline unchanged.");
        }
        static bool InFill(Vector2 p,Vector2[] fill)
        {
            float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            for(int i=0;i<fill.Length;i+=3){var a=fill[i];var b=fill[i+1];var c=fill[i+2];if(Mathf.Abs(Cross(b-a,c-a))<.0001f)continue;float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);if((u>=-.05f&&v>=-.05f&&w>=-.05f)||(u<=.05f&&v<=.05f&&w<=.05f))return true;}return false;
        }
        static Vector2[] Section(Scene s,int expected){bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out var e,out var f,out int n);Need(ok&&n==expected&&e.Length>0&&f.Length>0,$"Y78: ok={ok}, count={n}, edges={e.Length}, fill={f.Length}");return f;}
        static void Probes(Vector3[] p,Vector2[] fill,string label){Need(p!=null&&p.Length>0&&p.All(q=>InFill(new Vector2(q.x,q.z),fill)),label+" failed at Y78.");}
        static Mesh Build(Data d,int idx,Manifest m)
        {
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();int top=0;
            foreach(var pair in d.faces.Select((f,i)=>(f,i))){var f=pair.f;int[] ids={f.a,f.b,f.c};Need(ids.All(k=>k>=0&&k<d.vertices.Length)&&f.label>=0&&f.label<=2,"invalid face.");var a=d.vertices[f.a];var b=d.vertices[f.b];var c=d.vertices[f.c];var norm=Vector3.Cross(b-a,c-a);Need(norm.sqrMagnitude>1e-8f,"collapsed face.");norm.Normalize();if(norm.y>1e-6f)top++;for(int j=0;j<3;j++){var q=d.cornerUV[3*pair.i+j];Need(q.x>=0&&q.x<=1&&q.y>=0&&q.y<=1&&((q.x>=.5f?1:0)+(q.y<.5f?2:0))==f.label,"bad atlas tile.");ix.Add(v.Count);v.Add(d.vertices[ids[j]]);n.Add(norm);uv.Add(q);}}
            Need(top==m.topFaces[idx-7],"top count mismatch.");var mesh=new Mesh{name="M01 "+Name(idx)};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=1;mesh.SetTriangles(ix,0);mesh.RecalculateBounds();return mesh;
        }
        static void MatchG3(Transform target,Data src)
        {
            var mesh=target.GetComponent<MeshFilter>().sharedMesh;Need(src!=null&&src.version==1&&src.vertices!=null&&src.faces!=null&&src.cornerUV!=null&&mesh&&mesh.isReadable&&mesh.vertexCount==src.faces.Length*3&&mesh.uv.SequenceEqual(src.cornerUV)&&mesh.subMeshCount==3,"G3 native/source mismatch.");
            var v=mesh.vertices;var slots=new[]{new List<int>(),new List<int>(),new List<int>()};for(int i=0;i<src.faces.Length;i++){var f=src.faces[i];int[] ids={f.a,f.b,f.c};Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<src.vertices.Length),"bad G3 face.");for(int j=0;j<3;j++){int k=3*i+j;Need(v[k].Equals(src.vertices[ids[j]]),"G3 native positions differ.");slots[f.slot].Add(k);}}for(int i=0;i<3;i++)Need(mesh.GetTriangles(i).SequenceEqual(slots[i]),"G3 native index order differs.");
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 North - Install CHUNK07 and CHUNK08")]
        public static void Install()
        {
            var s=Resolve(out var root,out var g3,out var four,out var five,out var six,out var view,out var mapPath,out float boundary);
            var oldReview=six.GetComponent<M01ChunkSouthReview>();Need(oldReview&&oldReview.enabled,"expected south ridge review active.");
            Need(File.Exists(Files+"Manifest.json"),"run Blender builder first.");var m=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));Need(m!=null&&m.version==1&&m.northBoundary==boundary&&m.derivedSha256?.Length==2&&m.topFaces?.Length==2&&m.totalFaces?.Length==2&&Matches(Source,m.sourceSha256)&&Matches(Files+"context.json",m.contextSha256),"manifest mismatch.");
            MatchG3(g3,JsonUtility.FromJson<Data>(File.ReadAllText(Source)));
            var mats=new Material[3];Need(m.atlasSha256?.Length==3,"invalid atlas manifest.");for(int i=0;i<3;i++){string stem=E+"Faces_"+"ABC"[i];Need(Matches(stem+".png",m.atlasSha256[i]),"atlas changed.");mats[i]=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");Need(mats[i]&&AssetDatabase.GetAssetPath(mats[i].GetTexture("_BaseMap"))==stem+".png","missing E material.");}
            var bank=One<MissionGroundSurface>(s).Data;var ds=new Data[2];
            for(int i=0;i<2;i++){int idx=i+7;Need(Matches(Export(idx),m.derivedSha256[i])&&!File.Exists(MeshPath(idx))&&!File.Exists(MeshPath(idx)+".meta"),"export mismatch or occupied asset path.");var d=ds[i]=JsonUtility.FromJson<Data>(File.ReadAllText(Export(idx)));Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces?.Length==m.totalFaces[i]&&d.cornerUV?.Length==d.faces.Length*3&&d.rim?.Length>20&&d.overlap?.Length>=6&&d.spine?.Length>=20,"invalid extension export.");foreach(int k in d.rim)Need(k>=0&&k<d.vertices.Length,"invalid rim index.");for(int j=0;j<d.rim.Length;j++){var a=d.vertices[d.rim[j]];var b=d.vertices[d.rim[(j+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(a.x-b.x,a.z-b.z).magnitude/3f));for(int k=0;k<=steps;k++){var p=Vector3.Lerp(a,b,(float)k/steps);Need(bank.TrySample(p,out float h,out _,out _)&&p.y<h-2f,"rim not buried: "+p);}}}
            Need(ds[1].vertices.Max(p=>p.z)>ds[0].vertices.Max(p=>p.z)+200f&&ds[1].vertices.Max(p=>p.z)<boundary-200f,"unexpected north composition extent.");
            var mapBytes=File.ReadAllBytes(mapPath);var g3Hash=Hash(G3);var fourHash=Hash(Four);var fiveHash=Hash(SouthFolder+"/Chunk05.asset");var sixHash=Hash(SouthFolder+"/Chunk06.asset");var meshes=new Mesh[2];var gos=new GameObject[2];var created=new List<string>();bool saved=false,mapTouched=false;
            try{
                var disable=new[]{four.gameObject,five.gameObject,six.gameObject};foreach(var go in disable)go.SetActive(false);try{Probes(ds[0].overlap,Section(s,1),"G3 side of join");}finally{foreach(var go in disable)go.SetActive(true);}
                for(int i=0;i<2;i++){int idx=i+7;var mesh=meshes[i]=Build(ds[i],idx,m);var go=gos[i]=new GameObject(Name(idx));go.transform.SetParent(root,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mats[2];mr.receiveShadows=true;go.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,go.transform).Validate(Name(idx)+" closed exterior");}
                var all=new[]{g3.gameObject,four.gameObject,five.gameObject,six.gameObject,gos[0],gos[1]};
                try{for(int i=0;i<2;i++){for(int j=0;j<all.Length;j++)all[j].SetActive(j==i+4);var f=Section(s,1);Probes(ds[i].overlap,f,"new side of join "+(i+7));Probes(ds[i].spine,f,"spine "+(i+7));if(i==0)Probes(ds[1].overlap,f,"07 side of 08 join");}}finally{foreach(var go in all)go.SetActive(true);}
                var both=Section(s,6);foreach(var d in ds){Probes(d.overlap,both,"union join");Probes(d.spine,both,"union spine");}
                if(!AssetDatabase.IsValidFolder(Folder))Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainNorth")),"cannot create art folder.");
                for(int i=0;i<2;i++){string path=MeshPath(i+7);AssetDatabase.CreateAsset(meshes[i],path);created.Add(path);AssetDatabase.SaveAssetIfDirty(meshes[i]);}
                oldReview.enabled=false;gos[1].AddComponent<M01ChunkNorthReview>().Configure(all.Select(go=>go.GetComponent<MeshRenderer>()).ToArray(),mats);
                EditorSceneManager.MarkSceneDirty(s);mapTouched=true;MissionAutoMap.Refresh(view,true);Need(view.GeographyData&&view.GeographyData.ObstacleCount==6&&view.GeographyData.HasBakedTerrainSection,"map did not include six obstacles.");Need(Hash(G3)==g3Hash&&Hash(Four)==fourHash&&Hash(SouthFolder+"/Chunk05.asset")==fiveHash&&Hash(SouthFolder+"/Chunk06.asset")==sixHash,"accepted assets changed.");Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=gos[1];Debug.Log($"North: six obstacles, CHUNK07/08 upper faces {m.topFaces[0]}/{m.topFaces[1]}, terminal rim Z={ds[1].vertices.Max(p=>p.z)}, north operation limit Z={boundary}; further north composition pending. South baseline unchanged.");
            }catch(Exception original){if(!saved){try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);if(mapTouched){File.WriteAllBytes(mapPath,mapBytes);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}foreach(var p in created)Need(AssetDatabase.DeleteAsset(p),"rollback failed to delete "+p);foreach(var mesh in meshes)if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);}catch(Exception rollback){throw new InvalidOperationException("North extension failed: "+original+"\nRollback failed: "+rollback,original);}}throw;}
        }
    }
}
