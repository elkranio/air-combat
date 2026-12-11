using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SourceData=AirCombat.Mission01MountainChunk01Authoring.MeshData;

namespace AirCombat
{
    // Local geometry trial; source assets read-only, one scene obstacle.
    public static class Mission01MountainChunk02FAuthoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string E=Base+"Art/Environment/M01MountainChunk02E/";
        const string Shape=Base+"Art/Environment/M01MountainChunk02B/Chunk02B.asset";
        const string Baseline=E+"CHUNK02E_FaceUV.asset";
        const string Folder=Base+"Art/Environment/M01MountainChunk02F";
        const string Derived=Folder+"/Chunk02F.asset";
        const string Source="Resources/Blender/M01_MOUNTAIN_CHUNK02B/chunk02b_mesh.json";
        const string UVFile="Resources/Blender/M01_MOUNTAIN_CHUNK02E/FaceUV.json";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK02F/";
        const float Guard=78.01f;
        [Serializable] sealed class Manifest {public int version,topFaces,totalFaces,splitEdges,splitParents,movedOld,repaintedChildren;public string shapeSha256,uvSha256,derivedSha256;public string[] atlasSha256;}
        [Serializable] sealed class UVData {public int version;public Vector2[] continuous;}
        [Serializable] struct Face {public int a,b,c,slot,parent,label;}
        [Serializable] sealed class Data {public int version;public Vector3[] vertices;public Face[] faces;public Vector2[] cornerUV;public int[] rim;}
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK02F: "+msg);}
        static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(File.ReadAllBytes(p))==h;
        static int[] Ids(Face f)=>new[]{f.a,f.b,f.c};
        static int[] Ids(Mission01MountainChunk01Authoring.Face f)=>new[]{f.a,f.b,f.c};
        static bool Finite(float a)=>!float.IsNaN(a)&&!float.IsInfinity(a);
        static bool Good(Vector2 p)=>Finite(p.x)&&Finite(p.y)&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;
        static int Tile(Vector2 p)=>(p.x>=.5f?1:0)+(p.y<.5f?2:0);
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static MeshFilter Resolve(out Scene s,out MeshRenderer renderer,out M01Chunk02NoiseReview old,out string mapPath)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="CHUNK02 / stepped alpine relief");
            Need(target&&target.gameObject.activeInHierarchy&&root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected only CHUNK02 active.");
            Need(target.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected mesh transform.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected exactly one CHUNK02 obstacle.");
            var mf=target.GetComponent<MeshFilter>();renderer=target.GetComponent<MeshRenderer>();old=target.GetComponent<M01Chunk02NoiseReview>();
            Need(mf&&mf.sharedMesh&&renderer&&old&&old.HasComparison,"install CHUNK02E first.");
            string path=AssetDatabase.GetAssetPath(mf.sharedMesh);Need(path==Shape||path==Baseline||path==Derived,"unexpected active mesh: "+path);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData;string guid=AssetDatabase.AssetPathToGUID(Workbench);mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");return mf;
        }
        static Material[] Materials(Manifest manifest)
        {
            Need(manifest.atlasSha256!=null&&manifest.atlasSha256.Length==3,"invalid atlas manifest.");
            var mats=new Material[3];for(int i=0;i<3;i++)
            {
                string stem=E+"Faces_"+"ABC"[i];Need(Matches(stem+".png",manifest.atlasSha256[i]),"E atlas changed: "+stem);
                mats[i]=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat");Need(mats[i]&&AssetDatabase.GetAssetPath(mats[i].GetTexture("_BaseMap"))==stem+".png","missing E material: "+stem);
            }return mats;
        }
        static Mesh Build(SourceData a,UVData au,Data b,Mesh baseline,Manifest manifest)
        {
            Need(a!=null&&a.version==1&&a.vertices!=null&&a.vertices.Length==1836&&a.faces!=null&&a.faces.Length==3668,"invalid B export.");
            Need(au!=null&&au.version==1&&au.continuous!=null&&au.continuous.Length==3668*3,"invalid E UV export.");
            Need(b!=null&&b.version==1&&b.vertices!=null&&b.faces!=null&&b.cornerUV!=null&&b.rim!=null&&a.rim.SequenceEqual(b.rim)&&b.vertices.Length>1836&&b.faces.Length==manifest.totalFaces&&b.cornerUV.Length==b.faces.Length*3&&b.faces.Length<=6000,"invalid derived export.");
            Need(baseline&&baseline.isReadable&&baseline.vertexCount==3668*3&&baseline.subMeshCount==3&&baseline.uv.SequenceEqual(au.continuous),"invalid native E face mesh.");
            var original=baseline.vertices;var origNormals=baseline.normals;Need(origNormals.Length==original.Length,"missing source normals.");
            var sourceSlots=new[]{new List<int>(),new List<int>(),new List<int>()};var parentCount=new int[a.faces.Length];var guard=new bool[a.faces.Length];var protectedVerts=new HashSet<int>(a.rim);
            for(int i=0;i<a.faces.Length;i++)
            {
                var f=a.faces[i];var ids=Ids(f);Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<a.vertices.Length),"bad source face.");
                guard[i]=ids.Any(k=>a.vertices[k].y<=Guard);if(guard[i])foreach(int k in ids)protectedVerts.Add(k);
                for(int j=0;j<3;j++){int k=3*i+j;Need(original[k].Equals(a.vertices[ids[j]]),"B/E corner order changed.");sourceSlots[f.slot].Add(k);}
            }
            for(int i=0;i<3;i++)Need(baseline.GetTriangles(i).SequenceEqual(sourceSlots[i]),"B/E slot order changed.");
            for(int i=0;i<b.vertices.Length;i++)
            {
                var q=b.vertices[i];Need(Finite(q.x)&&Finite(q.y)&&Finite(q.z),"nonfinite derived vertex.");
                if(i>=a.vertices.Length){Need(q.y>Guard,"new vertex below upper guard.");continue;}
                var p=a.vertices[i];Need(p.x.Equals(q.x)&&p.z.Equals(q.z)&&Mathf.Abs(p.y-q.y)<=4.501f,"original vertex displaced outside local Y allowance.");
                if(protectedVerts.Contains(i))Need(p.Equals(q),"protected vertex changed.");
            }
            Need(a.vertices.Max(p=>p.y).Equals(b.vertices.Max(p=>p.y)),"peak height changed.");
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var slots=new[]{new List<int>(),new List<int>(),new List<int>()};
            int lastParent=-1,topCount=0;
            for(int i=0;i<b.faces.Length;i++)
            {
                var f=b.faces[i];var ids=Ids(f);Need(f.parent>=0&&f.parent<a.faces.Length&&f.parent>=lastParent&&ids.All(k=>k>=0&&k<b.vertices.Length)&&f.label>=0&&f.label<3,"invalid child face.");lastParent=f.parent;parentCount[f.parent]++;
                var p=a.faces[f.parent];var pids=Ids(p);Need(f.slot==p.slot,"parent submesh changed.");
                var coords=ids.Select(k=>b.vertices[k]).ToArray();bool unchanged=ids.SequenceEqual(pids)&&coords.SequenceEqual(pids.Select(k=>a.vertices[k]));
                if(guard[f.parent])Need(unchanged&&b.cornerUV.Skip(i*3).Take(3).SequenceEqual(au.continuous.Skip(f.parent*3).Take(3)),"protected Y78/lower triangle changed.");
                var normal=Vector3.Cross(coords[1]-coords[0],coords[2]-coords[0]);Need(normal.sqrMagnitude>1e-8f,"collapsed child face.");normal.Normalize();
                var pn=Vector3.Cross(a.vertices[p.b]-a.vertices[p.a],a.vertices[p.c]-a.vertices[p.a]);if(pn.y>1e-6f){Need(normal.y>0,"folded upper face.");topCount++;}
                for(int j=0;j<3;j++)
                {
                    var u=b.cornerUV[3*i+j];Need(Good(u)&&Tile(u)==f.label,"bad face atlas coordinate.");
                    slots[f.slot].Add(v.Count);v.Add(coords[j]);n.Add(unchanged?origNormals[3*f.parent+j]:normal);uv.Add(u);
                }
            }
            Need(parentCount.All(c=>c>=1&&c<=4)&&Enumerable.Range(0,guard.Length).All(i=>!guard[i]||parentCount[i]==1)&&topCount==manifest.topFaces&&topCount>1716,"bad parent coverage or count.");
            var mesh=new Mesh{name="M01 CHUNK02F localized rock refinement"};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=3;for(int i=0;i<3;i++)mesh.SetTriangles(slots[i],i,false);mesh.RecalculateBounds();
            Need(mesh.bounds.Equals(baseline.bounds),"overall bounds changed.");return mesh;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02F - Install local rock refinement")]
        public static void Install()
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var mapPath);
            if(mf.GetComponent<M01Chunk02FReview>()){Debug.Log("CHUNK02F already installed; use SelectRefined/SelectBase.");return;}
            Need(old.enabled,"expected E review enabled before install.");
            var baseline=AssetDatabase.LoadAssetAtPath<Mesh>(Baseline);Need(baseline,"missing E face mesh.");
            Need(File.Exists(Files+"Manifest.json"),"run the Blender builder first.");var m=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));
            Need(m!=null&&m.version==1&&Matches(Source,m.shapeSha256)&&Matches(UVFile,m.uvSha256)&&Matches(Files+"chunk02f_mesh.json",m.derivedSha256),"source/derived manifest mismatch.");
            var mats=Materials(m);var a=JsonUtility.FromJson<SourceData>(File.ReadAllText(Source));var au=JsonUtility.FromJson<UVData>(File.ReadAllText(UVFile));var b=JsonUtility.FromJson<Data>(File.ReadAllText(Files+"chunk02f_mesh.json"));
            Need(!File.Exists(Derived)&&!File.Exists(Derived+".meta"),"derived mesh path occupied.");
            var oldMap=File.ReadAllBytes(mapPath);var oldShape=File.ReadAllBytes(Shape);var oldFace=File.ReadAllBytes(Baseline);Section(s,out var e0,out var f0);
            Mesh mesh=null;bool saved=false,created=false;
            try
            {
                mesh=Build(a,au,b,baseline,m);mf.sharedMesh=mesh;
                new Wall02MeshSculpt(mf,mf.transform).Validate("CHUNK02F local refinement");
                Section(s,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                if(!AssetDatabase.IsValidFolder(Folder))Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainChunk02F")),"could not create owned art folder.");
                AssetDatabase.CreateAsset(mesh,Derived);created=true;AssetDatabase.SaveAssetIfDirty(mesh);
                old.enabled=false;var review=mf.gameObject.AddComponent<M01Chunk02FReview>();review.Configure(renderer,baseline,mesh,mats);
                Need(oldMap.SequenceEqual(File.ReadAllBytes(mapPath))&&oldShape.SequenceEqual(File.ReadAllBytes(Shape))&&oldFace.SequenceEqual(File.ReadAllBytes(Baseline)),"source assets or map changed.");
                EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=mf.gameObject;
                Debug.Log($"CHUNK02F: {m.topFaces} upper / {m.totalFaces} total triangles; {m.splitParents} locally refined parents; {m.movedOld} rock vertices moved; {m.repaintedChildren} reassigned children. Exact Y78 unchanged. E face atlas C (12%).");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);if(created)Need(AssetDatabase.DeleteAsset(Derived),"rollback could not delete derived mesh.");else if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);}
                    catch(Exception rollback){throw new InvalidOperationException("CHUNK02F failed: "+original+"\nRollback failed: "+rollback,original);}
                }throw;
            }
        }
        static void Select(bool refined)
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var mapPath);var review=mf.GetComponent<M01Chunk02FReview>();
            Need(review&&review.enabled&&!old.enabled,"install F first.");var wanted=refined?review.Refined:review.Baseline;
            Need(wanted&&AssetDatabase.GetAssetPath(wanted)==(refined?Derived:Baseline),"missing comparison mesh.");
            Section(s,out var e0,out var f0);var mapBefore=File.ReadAllBytes(mapPath);bool saved=false;
            try
            {
                mf.sharedMesh=wanted;review.ApplyDefault();Section(s,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"Y78 changed during selection.");
                Need(mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed.");EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=mf.gameObject;
            }
            catch(Exception original){if(!saved){try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);}catch(Exception rollback){throw new InvalidOperationException("CHUNK02F selection failed: "+original+"\nRollback failed: "+rollback,original);}}throw;}
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02F - Select B plus E baseline")]
        public static void SelectBase()=>Select(false);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02F - Select local refinement")]
        public static void SelectRefined()=>Select(true);
    }
}
