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
    // Append the remaining nine authored chunks transactionally; all six accepted assets remain read-only.
    public static class Mission01MountainNorthCompleteAuthoring
    {
        const string Base="Assets/_Project/", Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string G3=Base+"Art/Environment/M01MountainChunk02G3/Chunk02G3.asset", Four=Base+"Art/Environment/M01MountainChunk04/Chunk04.asset", SouthFolder=Base+"Art/Environment/M01MountainSouth", E=Base+"Art/Environment/M01MountainChunk02E/";
        const string Folder=Base+"Art/Environment/M01MountainNorthComplete", Files="Resources/Blender/M01_RIDGE_NORTH_COMPLETE/";
        const string NorthFolder=Base+"Art/Environment/M01MountainNorth", Res="Resources/Blender/";
        const int NewCount=9, PriorCount=6;
        static readonly string[] PriorNames={"CHUNK02 / stepped alpine relief","CHUNK04 / southern continuation","CHUNK05 / southern extension","CHUNK06 / southern extension","CHUNK07 / northern extension","CHUNK08 / northern extension"};
        static readonly string[] PriorAssets={G3,Four,SouthFolder+"/Chunk05.asset",SouthFolder+"/Chunk06.asset",NorthFolder+"/Chunk07.asset",NorthFolder+"/Chunk08.asset"};
        static readonly string[] PriorExports={Res+"M01_MOUNTAIN_CHUNK02G3/chunk02g3_mesh.json",Res+"M01_MOUNTAIN_CHUNK04/chunk04_mesh.json",Res+"M01_MOUNTAIN_CHUNK05_06/chunk05_mesh.json",Res+"M01_MOUNTAIN_CHUNK05_06/chunk06_mesh.json",Res+"M01_MOUNTAIN_CHUNK07_08/chunk07_mesh.json",Res+"M01_MOUNTAIN_CHUNK07_08/chunk08_mesh.json"};
        [Serializable] sealed class SpineData {public Vector3[] points;}
        static string MeshPath(int i)=>Folder+"/Chunk"+i.ToString("00")+".asset";
        static string Name(int i)=>"CHUNK"+i.ToString("00")+" / northern extension";
        static string Export(int i)=>Files+"chunk"+i.ToString("00")+"_mesh.json";
        [Serializable] sealed class Context {public int version=1;public float northBoundary;public Tri[] ground;}
        [Serializable] struct Face {public int a,b,c,slot,parent,label;}
        [Serializable] sealed class Data {public int version;public Vector3[] vertices,overlap,spine;public Face[] faces;public Vector2[] cornerUV;public int[] rim;}
        [Serializable] sealed class Manifest {public int version;public int[] totalFaces,topFaces;public float northBoundary;public string sourceSha256,contextSha256,probeSha256;public string[] priorSha256,derivedSha256,atlasSha256;}
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("M01 north complete: "+msg);}
        static string Hash(string p){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(p)==h;
        static T One<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single(t=>t.gameObject.activeInHierarchy);
        static Transform Child(Transform p,string name)=>p.Cast<Transform>().SingleOrDefault(t=>t.name==name);
        static RadarTerrainObstacle[] Active(Scene s)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        static Scene Resolve(out Transform root,out Transform[] prior,out TacticalMapView view,out string mapPath,out float boundary)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for imports/compilation.");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks").transform;
            Need(root.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected mountain root transform.");
            prior=new Transform[PriorCount];
            for(int i=0;i<PriorCount;i++)
            {
                var t=prior[i]=Child(root,PriorNames[i]);Need(t&&t.gameObject.activeInHierarchy&&t.localToWorldMatrix.Equals(Matrix4x4.identity),"missing accepted chunk: "+PriorNames[i]);
                var mf=t.GetComponent<MeshFilter>();Need(mf&&mf.sharedMesh&&AssetDatabase.GetAssetPath(mf.sharedMesh)==PriorAssets[i],"unexpected accepted mesh: "+PriorNames[i]);
            }
            var active=Active(s);Need(active.Length==PriorCount,"expected exactly six obstacles before extension.");
            foreach(var t in prior)Need(active.Any(o=>o.transform==t),"missing active obstacle: "+t.name);
            for(int i=9;i<=17;i++)Need(!Child(root,Name(i)),"extension already present: "+Name(i));
            boundary=One<Mission01LaunchSequence>(s).OperationBounds.yMax;Need(Mathf.Abs(boundary-2550f)<.01f,"operation boundary differs from documented Z=2550: "+boundary);
            view=One<TacticalMapView>(s);var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(Workbench);mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==PriorCount&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated six-obstacle map.");return s;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 North Complete - Export F context")]
        public static void Prepare()
        {
            var s=Resolve(out _,out var prior,out _,out _,out float boundary);
            Need(!File.Exists(Files+"M01_Ridge_North_Complete.blend"),"existing editable source; do not overwrite.");
            var data=One<MissionGroundSurface>(s).Data;Need(data&&data.IsValid,"missing F ground.");var bank=new SerializedObject(data);var vp=bank.FindProperty("vertices");var tp=bank.FindProperty("triangles");Need(vp!=null&&tp!=null&&tp.arraySize%3==0,"missing F arrays.");
            var v=new Vector3[vp.arraySize];for(int i=0;i<v.Length;i++)v[i]=vp.GetArrayElementAtIndex(i).vector3Value;
            var bounds=prior[0].GetComponent<MeshFilter>().sharedMesh.bounds;foreach(var t in prior)bounds.Encapsulate(t.GetComponent<MeshFilter>().sharedMesh.bounds);
            var list=new List<Tri>();for(int i=0;i<tp.arraySize;i+=3){var a=v[tp.GetArrayElementAtIndex(i).intValue];var b=v[tp.GetArrayElementAtIndex(i+1).intValue];var c=v[tp.GetArrayElementAtIndex(i+2).intValue];if(Mathf.Min(a.x,b.x,c.x)>bounds.max.x+500||Mathf.Max(a.x,b.x,c.x)<bounds.min.x-500||Mathf.Max(a.z,b.z,c.z)<-1990f||Mathf.Min(a.z,b.z,c.z)>boundary+550f)continue;list.Add(new Tri{a=a,b=b,c=c});}
            Need(list.Count>0,"empty F excerpt.");Directory.CreateDirectory(Files);File.WriteAllText(Files+"context.json",JsonUtility.ToJson(new Context{ground=list.ToArray(),northBoundary=boundary},true));Debug.Log($"North complete: {list.Count} real F triangles; boundary Z={boundary}; six accepted chunks unchanged.");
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
            Need(top==m.topFaces[idx-9],"top count mismatch.");var mesh=new Mesh{name="M01 "+Name(idx)};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=1;mesh.SetTriangles(ix,0);mesh.RecalculateBounds();return mesh;
        }
        static void MatchPrior(Transform target,Data src,int submeshes)
        {
            var mesh=target.GetComponent<MeshFilter>().sharedMesh;
            Need(src!=null&&src.version==1&&src.vertices!=null&&src.faces!=null&&src.cornerUV!=null&&mesh&&mesh.isReadable&&mesh.vertexCount==src.faces.Length*3&&mesh.uv.SequenceEqual(src.cornerUV)&&mesh.subMeshCount==submeshes,"native/source mismatch: "+target.name);
            var v=mesh.vertices;var slots=Enumerable.Range(0,submeshes).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<src.faces.Length;i++){var f=src.faces[i];int[] ids={f.a,f.b,f.c};Need(f.slot>=0&&f.slot<submeshes&&ids.All(k=>k>=0&&k<src.vertices.Length),"bad accepted face: "+target.name);for(int j=0;j<3;j++){int k=3*i+j;Need(v[k].Equals(src.vertices[ids[j]]),"native positions differ: "+target.name);slots[f.slot].Add(k);}}
            for(int i=0;i<submeshes;i++)Need(mesh.GetTriangles(i).SequenceEqual(slots[i]),"native index order differs: "+target.name);
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 North Complete - Install CHUNK09 through 17")]
        public static void Install()
        {
            var s=Resolve(out var root,out var prior,out var view,out var mapPath,out float boundary);
            var oldReview=prior[PriorCount-1].GetComponent<M01ChunkNorthReview>();Need(oldReview&&oldReview.enabled,"expected 07/08 ridge review active.");
            Need(File.Exists(Files+"Manifest.json"),"run Blender builder first.");var m=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));
            Need(m!=null&&m.version==1&&m.northBoundary==boundary&&m.priorSha256?.Length==PriorCount&&m.derivedSha256?.Length==NewCount&&m.topFaces?.Length==NewCount&&m.totalFaces?.Length==NewCount&&Matches(PriorExports[PriorCount-1],m.sourceSha256)&&Matches(Files+"context.json",m.contextSha256)&&Matches(Files+"Spine.json",m.probeSha256),"manifest mismatch.");
            for(int i=0;i<PriorCount;i++){Need(Matches(PriorExports[i],m.priorSha256[i]),"accepted source changed: "+PriorNames[i]);MatchPrior(prior[i],JsonUtility.FromJson<Data>(File.ReadAllText(PriorExports[i])),i==0?3:1);}
            var spine=JsonUtility.FromJson<SpineData>(File.ReadAllText(Files+"Spine.json"));Need(spine!=null&&spine.points?.Length>=350&&spine.points.Max(p=>p.z)>=boundary+219f,"missing terminal/continuity probes.");
            var mats=new Material[3];Need(m.atlasSha256?.Length==3,"invalid atlas manifest.");for(int i=0;i<3;i++){string stem=E+"Faces_"+"ABC"[i];Need(Matches(stem+".png",m.atlasSha256[i]),"atlas changed.");mats[i]=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");Need(mats[i]&&AssetDatabase.GetAssetPath(mats[i].GetTexture("_BaseMap"))==stem+".png","missing E material.");}
            var bank=One<MissionGroundSurface>(s).Data;Need(bank&&bank.IsValid,"missing F ground.");var ds=new Data[NewCount];
            float lastZ=prior[PriorCount-1].GetComponent<MeshFilter>().sharedMesh.bounds.max.z;
            for(int i=0;i<NewCount;i++)
            {
                int idx=i+9;Need(Matches(Export(idx),m.derivedSha256[i])&&!File.Exists(MeshPath(idx))&&!File.Exists(MeshPath(idx)+".meta"),"export mismatch or occupied asset path: "+idx);
                var d=ds[i]=JsonUtility.FromJson<Data>(File.ReadAllText(Export(idx)));Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces?.Length==m.totalFaces[i]&&d.cornerUV?.Length==d.faces.Length*3&&d.rim?.Length>20&&d.overlap?.Length>=6&&d.spine?.Length>=20,"invalid extension export: "+idx);
                float endZ=d.vertices.Max(p=>p.z);Need(endZ>lastZ+200f&&endZ<=boundary+410.1f,"unexpected chunk extent: "+idx);lastZ=endZ;
                foreach(int k in d.rim)Need(k>=0&&k<d.vertices.Length,"invalid rim index.");for(int j=0;j<d.rim.Length;j++){var a=d.vertices[d.rim[j]];var b=d.vertices[d.rim[(j+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(a.x-b.x,a.z-b.z).magnitude/3f));for(int k=0;k<=steps;k++){var p=Vector3.Lerp(a,b,(float)k/steps);Need(bank.TrySample(p,out float h,out _,out _)&&p.y<h-2f,"rim not buried: "+idx+" / "+p);}}
            }
            Need(Mathf.Abs(lastZ-(boundary+410f))<.1f,"terminal coverage too short.");
            var mapBytes=File.ReadAllBytes(mapPath);var oldHashes=PriorAssets.Select(Hash).ToArray();var meshes=new Mesh[NewCount];var gos=new GameObject[NewCount];var created=new List<string>();bool saved=false,mapTouched=false;
            var before=prior.Select(t=>t.gameObject).ToArray();
            try
            {
                Section(s,PriorCount);
                // Confirm the predecessor side of the first join in isolation.
                try{for(int j=0;j<before.Length;j++)before[j].SetActive(j==PriorCount-1);Probes(ds[0].overlap,Section(s,1),"08 side of 09 join");}finally{foreach(var go in before)go.SetActive(true);}
                for(int i=0;i<NewCount;i++){int idx=i+9;var mesh=meshes[i]=Build(ds[i],idx,m);var go=gos[i]=new GameObject(Name(idx));go.transform.SetParent(root,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mats[2];mr.receiveShadows=true;go.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,go.transform).Validate(Name(idx)+" closed exterior");}
                var all=before.Concat(gos).ToArray();
                try{for(int i=0;i<NewCount;i++){for(int j=0;j<all.Length;j++)all[j].SetActive(j==i+PriorCount);var f=Section(s,1);Probes(ds[i].overlap,f,"new side of join "+(i+9));Probes(ds[i].spine,f,"spine "+(i+9));if(i+1<NewCount)Probes(ds[i+1].overlap,f,"predecessor side of join "+(i+10));}}finally{foreach(var go in all)go.SetActive(true);}
                var union=Section(s,PriorCount+NewCount);foreach(var d in ds){Probes(d.overlap,union,"union join");Probes(d.spine,union,"union spine");}Probes(spine.points,union,"continuous/terminal north spine");
                if(!AssetDatabase.IsValidFolder(Folder))Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainNorthComplete")),"cannot create art folder.");
                for(int i=0;i<NewCount;i++){string path=MeshPath(i+9);AssetDatabase.CreateAsset(meshes[i],path);created.Add(path);AssetDatabase.SaveAssetIfDirty(meshes[i]);}
                oldReview.enabled=false;gos[NewCount-1].AddComponent<M01ChunkNorthCompleteReview>().Configure(all.Select(go=>go.GetComponent<MeshRenderer>()).ToArray(),mats);
                EditorSceneManager.MarkSceneDirty(s);mapTouched=true;MissionAutoMap.Refresh(view,true);Need(view.GeographyData&&view.GeographyData.ObstacleCount==PriorCount+NewCount&&view.GeographyData.HasBakedTerrainSection&&AssetDatabase.GetAssetPath(view.GeographyData)==mapPath,"map did not include fifteen obstacles.");
                Need(PriorAssets.Select(Hash).SequenceEqual(oldHashes),"accepted assets changed.");Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=gos[NewCount-1];Debug.Log($"North complete: {PriorCount+NewCount} obstacles, nine new chunks, {m.topFaces.Sum()} new upper faces, rim Z={lastZ}; north operation limit Z={boundary}; {spine.points.Length} continuous/terminal probes passed. Prior six assets unchanged.");
            }
            catch(Exception original){if(!saved){try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);if(mapTouched){File.WriteAllBytes(mapPath,mapBytes);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}foreach(var p in created)Need(AssetDatabase.DeleteAsset(p),"rollback failed to delete "+p);foreach(var mesh in meshes)if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);}catch(Exception rollback){throw new InvalidOperationException("North complete failed: "+original+"\nRollback failed: "+rollback,original);}}throw;}
        }
    }
}
