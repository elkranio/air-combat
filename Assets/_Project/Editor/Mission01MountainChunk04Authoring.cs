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
    // Add a second solid to the saved sandbox. Never modify the accepted G3 mesh.
    public static class Mission01MountainChunk04Authoring
    {
        const string Base="Assets/_Project/", Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string G3=Base+"Art/Environment/M01MountainChunk02G3/Chunk02G3.asset", E=Base+"Art/Environment/M01MountainChunk02E/";
        const string Folder=Base+"Art/Environment/M01MountainChunk04", MeshPath=Folder+"/Chunk04.asset";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK04/", Source="Resources/Blender/M01_MOUNTAIN_CHUNK02G3/chunk02g3_mesh.json";
        const string OldName="CHUNK02 / stepped alpine relief", NewName="CHUNK04 / southern continuation";
        [Serializable] sealed class Context {public int version=1; public Tri[] ground;}
        [Serializable] struct Face {public int a,b,c,slot,label;}
        [Serializable] sealed class Data {public int version;public Vector3[] vertices,overlap,spine;public Face[] faces;public Vector2[] cornerUV;public int[] rim;}
        [Serializable] sealed class Manifest {public int version,totalFaces,topFaces,overlapSamples;public string sourceSha256,contextSha256,derivedSha256;public string[] atlasSha256;}
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK04: "+msg);}
        static string Hash(string p){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(p))).Replace("-","").ToLowerInvariant();}
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(p)==h;
        static T One<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single(t=>t.gameObject.activeInHierarchy);
        static Transform Child(Transform p,string name)=>p.Cast<Transform>().SingleOrDefault(t=>t.name==name);
        static RadarTerrainObstacle[] Active(Scene s)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        static Scene Resolve(out Transform root,out Transform old,out TacticalMapView view,out string mapPath)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for imports/compilation.");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks").transform;Need(root.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected mountain root transform.");
            old=Child(root,OldName);Need(old&&old.gameObject.activeInHierarchy&&old.localToWorldMatrix.Equals(Matrix4x4.identity),"missing active G3 chunk.");
            var mf=old.GetComponent<MeshFilter>();Need(mf&&AssetDatabase.GetAssetPath(mf.sharedMesh)==G3,"select G3 exposure in Edit Mode first.");
            view=One<TacticalMapView>(s);var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(Workbench);mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");return s;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK04 - Export south context")]
        public static void Prepare()
        {
            var s=Resolve(out var root,out var old,out _,out _);Need(!Child(root,NewName)&&Active(s).Length==1,"expected standalone G3 before prepare.");
            Need(!File.Exists(Files+"M01_Mountain_Chunk04.blend"),"existing editable source; do not overwrite.");
            var data=One<MissionGroundSurface>(s).Data;Need(data&&data.IsValid,"missing F ground.");var bank=new SerializedObject(data);var vp=bank.FindProperty("vertices");var tp=bank.FindProperty("triangles");Need(vp!=null&&tp!=null&&tp.arraySize%3==0,"missing F arrays.");
            var v=new Vector3[vp.arraySize];for(int i=0;i<v.Length;i++)v[i]=vp.GetArrayElementAtIndex(i).vector3Value;
            var list=new List<Tri>();for(int i=0;i<tp.arraySize;i+=3){var a=v[tp.GetArrayElementAtIndex(i).intValue];var b=v[tp.GetArrayElementAtIndex(i+1).intValue];var c=v[tp.GetArrayElementAtIndex(i+2).intValue];if(Mathf.Min(a.x,b.x,c.x)>300||Mathf.Max(a.x,b.x,c.x)<-600||Mathf.Min(a.z,b.z,c.z)>-300||Mathf.Max(a.z,b.z,c.z)<-1500)continue;list.Add(new Tri{a=a,b=b,c=c});}
            Need(list.Count>0,"empty F excerpt.");Directory.CreateDirectory(Files);File.WriteAllText(Files+"context.json",JsonUtility.ToJson(new Context{ground=list.ToArray()},true));Debug.Log($"CHUNK04: {list.Count} real F triangles exported, G3 untouched.");
        }
        static bool InFill(Vector2 p,Vector2[] fill)
        {
            float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            for(int i=0;i<fill.Length;i+=3){var a=fill[i];var b=fill[i+1];var c=fill[i+2];if(Mathf.Abs(Cross(b-a,c-a))<.0001f)continue;float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);if((u>=-.05f&&v>=-.05f&&w>=-.05f)||(u<=.05f&&v<=.05f&&w<=.05f))return true;}return false;
        }
        static Vector2[] Section(Scene s,int expected){bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out var e,out var f,out int n);Need(ok&&n==expected&&e.Length>0&&f.Length>0,$"Y78: ok={ok}, count={n}, edges={e.Length}, fill={f.Length}");return f;}
        static void Probes(Vector3[] p,Vector2[] fill,string label){Need(p!=null&&p.Length>0&&p.All(q=>InFill(new Vector2(q.x,q.z),fill)),label+" failed at Y78.");}
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK04 - Install southern continuation")]
        public static void Install()
        {
            var s=Resolve(out var root,out var old,out var view,out var mapPath);Need(!Child(root,NewName)&&Active(s).Length==1,"expected G3 alone; CHUNK04 may already be installed.");
            var oldReview=old.GetComponent<M01Chunk02G3Review>();Need(oldReview&&oldReview.enabled,"expected G3 review active.");
            Need(File.Exists(Files+"Manifest.json"),"run Blender builder first.");var m=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));Need(m!=null&&m.version==1&&Matches(Source,m.sourceSha256)&&Matches(Files+"context.json",m.contextSha256)&&Matches(Files+"chunk04_mesh.json",m.derivedSha256),"manifest mismatch.");
            // Confirm the real accepted Unity geometry corresponds to the Blender join input.
            var src=JsonUtility.FromJson<Data>(File.ReadAllText(Source));var native=old.GetComponent<MeshFilter>().sharedMesh;
            Need(src!=null&&src.version==1&&src.vertices!=null&&src.faces!=null&&src.cornerUV!=null&&native&&native.isReadable&&native.vertexCount==src.faces.Length*3&&native.uv.SequenceEqual(src.cornerUV)&&native.subMeshCount==3,"G3 native/source mismatch.");
            var nv=native.vertices;var slots=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<src.faces.Length;i++){var f=src.faces[i];int[] ids={f.a,f.b,f.c};Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<src.vertices.Length),"bad G3 source face.");for(int j=0;j<3;j++){int k=3*i+j;Need(nv[k].Equals(src.vertices[ids[j]]),"G3 positions differ from join input.");slots[f.slot].Add(k);}}
            for(int i=0;i<3;i++)Need(native.GetTriangles(i).SequenceEqual(slots[i]),"G3 native topology differs from join input.");
            var d=JsonUtility.FromJson<Data>(File.ReadAllText(Files+"chunk04_mesh.json"));Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.faces.Length==m.totalFaces&&d.cornerUV!=null&&d.cornerUV.Length==d.faces.Length*3&&d.rim!=null&&d.rim.Length>20&&d.overlap!=null&&d.overlap.Length>=6&&d.spine!=null&&d.spine.Length>=20,"invalid new export.");
            var mats=new Material[3];Need(m.atlasSha256!=null&&m.atlasSha256.Length==3,"invalid atlas manifest.");for(int i=0;i<3;i++){string stem=E+"Faces_"+"ABC"[i];Need(Matches(stem+".png",m.atlasSha256[i]),"atlas changed.");mats[i]=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");Need(mats[i]&&AssetDatabase.GetAssetPath(mats[i].GetTexture("_BaseMap"))==stem+".png","missing E material.");}
            Need(!File.Exists(MeshPath)&&!File.Exists(MeshPath+".meta"),"derived mesh path occupied.");
            var bank=One<MissionGroundSurface>(s).Data;foreach(int i in d.rim)Need(i>=0&&i<d.vertices.Length,"invalid rim index.");
            for(int i=0;i<d.rim.Length;i++){var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(a.x-b.x,a.z-b.z).magnitude/3f));for(int j=0;j<=steps;j++){var p=Vector3.Lerp(a,b,(float)j/steps);Need(bank.TrySample(p,out float h,out _,out _)&&p.y<h-2f,"rim not buried: "+p);}}
            Probes(d.overlap,Section(s,1),"G3 side of overlap");var mapBytes=File.ReadAllBytes(mapPath);var g3Bytes=File.ReadAllBytes(G3);bool created=false,saved=false,mapTouched=false;Mesh mesh=null;
            try{
                var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();int top=0;
                for(int i=0;i<d.faces.Length;i++){var f=d.faces[i];int[] ids={f.a,f.b,f.c};Need(ids.All(k=>k>=0&&k<d.vertices.Length)&&f.label>=0&&f.label<=2,"invalid face.");var a=d.vertices[f.a];var b=d.vertices[f.b];var c=d.vertices[f.c];var norm=Vector3.Cross(b-a,c-a);Need(norm.sqrMagnitude>1e-8f,"collapsed face.");norm.Normalize();if(norm.y>1e-6f)top++;for(int j=0;j<3;j++){var q=d.cornerUV[3*i+j];Need(q.x>=0&&q.x<=1&&q.y>=0&&q.y<=1&&((q.x>=.5f?1:0)+(q.y<.5f?2:0))==f.label,"bad atlas tile.");ix.Add(v.Count);v.Add(d.vertices[ids[j]]);n.Add(norm);uv.Add(q);}}
                Need(top==m.topFaces,"top count mismatch.");mesh=new Mesh{name="M01 CHUNK04 southern continuation"};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=1;mesh.SetTriangles(ix,0);mesh.RecalculateBounds();
                var go=new GameObject(NewName);go.transform.SetParent(root,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mats[2];mr.receiveShadows=true;go.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,go.transform).Validate("CHUNK04 closed exterior");
                // Validate overlap separately on the new solid, then exact union.
                old.gameObject.SetActive(false);try{var only=Section(s,1);Probes(d.overlap,only,"CHUNK04 side of overlap");Probes(d.spine,only,"CHUNK04 south ridge");}finally{old.gameObject.SetActive(true);}
                var both=Section(s,2);Probes(d.overlap,both,"union overlap");Probes(d.spine,both,"union south ridge");
                if(!AssetDatabase.IsValidFolder(Folder))Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainChunk04")),"cannot create art folder.");AssetDatabase.CreateAsset(mesh,MeshPath);created=true;AssetDatabase.SaveAssetIfDirty(mesh);
                oldReview.enabled=false;go.AddComponent<M01Chunk04Review>().Configure(old.GetComponent<MeshRenderer>(),mr,mats);
                EditorSceneManager.MarkSceneDirty(s);mapTouched=true;MissionAutoMap.Refresh(view,true);Need(view.GeographyData&&view.GeographyData.ObstacleCount==2&&view.GeographyData.HasBakedTerrainSection,"map did not include both obstacles.");Need(g3Bytes.SequenceEqual(File.ReadAllBytes(G3)),"accepted G3 asset changed.");Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=go;Debug.Log($"CHUNK04: {top} top / {d.faces.Length} total; {d.overlap.Length} common blocked samples; {d.spine.Length} south samples; map contains both obstacles. G3 unchanged.");
            }catch(Exception original){if(!saved){try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);if(mapTouched){File.WriteAllBytes(mapPath,mapBytes);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}if(created)Need(AssetDatabase.DeleteAsset(MeshPath),"rollback failed to delete new mesh.");else if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);}catch(Exception rollback){throw new InvalidOperationException("CHUNK04 failed: "+original+"\nRollback failed: "+rollback,original);}}throw;}
        }
    }
}
