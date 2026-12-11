using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Material redistribution only: keep CHUNK02F geometry, replace only per-face UV labels.
    public static class Mission01MountainChunk02G2Authoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string E=Base+"Art/Environment/M01MountainChunk02E/";
        const string FFolder=Base+"Art/Environment/M01MountainChunk02F";
        const string Baseline=FFolder+"/Chunk02F.asset";
        const string Folder=Base+"Art/Environment/M01MountainChunk02G2";
        const string Derived=Folder+"/Chunk02G2.asset";
        const string Source="Resources/Blender/M01_MOUNTAIN_CHUNK02F/chunk02f_mesh.json";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK02G2/";
        [Serializable] sealed class Manifest { public int version,totalFaces,changedFaces,grassToRock,rockToGrass,boundaryFaces; public string sourceSha256,derivedSha256; public string[] atlasSha256; }
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        static void Need(bool b,string msg){ if(!b) throw new InvalidOperationException("CHUNK02G2: "+msg); }
        static string Hash(byte[] bytes){ using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(File.ReadAllBytes(p))==h;
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static MeshFilter Resolve(out Scene s,out MeshRenderer renderer,out M01Chunk02FReview old,out M01Chunk02GReview previous,out string mapPath)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            s=SceneManager.GetActiveScene(); Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="CHUNK02 / stepped alpine relief");
            Need(target&&target.gameObject.activeInHierarchy&&root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected only CHUNK02 active.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected exactly one CHUNK02 obstacle.");
            var mf=target.GetComponent<MeshFilter>(); renderer=target.GetComponent<MeshRenderer>(); old=target.GetComponent<M01Chunk02FReview>(); previous=target.GetComponent<M01Chunk02GReview>();
            Need(mf&&mf.sharedMesh&&renderer&&old,"install CHUNK02F first.");
            string path=AssetDatabase.GetAssetPath(mf.sharedMesh); Need(path==Baseline||path==Derived||path==Base+"Art/Environment/M01MountainChunk02G/Chunk02G.asset","unexpected active mesh: "+path);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData; string guid=AssetDatabase.AssetPathToGUID(Workbench); mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&File.Exists(mapPath),"invalid isolated map.");
            return mf;
        }
        static Material[] Materials(Manifest manifest)
        {
            Need(manifest.atlasSha256!=null&&manifest.atlasSha256.Length==3,"invalid atlas manifest.");
            var mats=new Material[3];
            for(int i=0;i<3;i++)
            {
                string stem=E+"Faces_"+"ABC"[i]; Need(Matches(stem+".png",manifest.atlasSha256[i]),"E atlas changed: "+stem);
                mats[i]=AssetDatabase.LoadAssetAtPath<Material>(stem+".mat"); Need(mats[i],"missing E material: "+stem);
            }
            return mats;
        }
        static Mesh Build(Mesh baseline, Data d, Manifest m)
        {
            Need(baseline&&baseline.isReadable&&baseline.vertexCount==d.faces.Length*3&&baseline.uv.Length==d.faces.Length*3,"invalid F baseline mesh.");
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.cornerUV!=null&&d.faces.Length==m.totalFaces&&d.cornerUV.Length==d.faces.Length*3,"invalid G export.");
            var srcV=baseline.vertices; var srcN=baseline.normals; var srcT=baseline.tangents; var srcUv=baseline.uv;
            var uv=new Vector2[srcUv.Length]; Array.Copy(srcUv,uv,srcUv.Length);
            for(int i=0;i<d.faces.Length;i++)
                for(int j=0;j<3;j++) uv[3*i+j]=d.cornerUV[3*i+j];
            var mesh=UnityEngine.Object.Instantiate(baseline);
            mesh.name="M01 CHUNK02G2 rock exposure";
            mesh.vertices=srcV; mesh.normals=srcN; if(srcT!=null&&srcT.Length==srcV.Length) mesh.tangents=srcT; mesh.uv=uv; mesh.bounds=baseline.bounds;
            Need(mesh.vertexCount==baseline.vertexCount&&mesh.subMeshCount==baseline.subMeshCount&&mesh.bounds.Equals(baseline.bounds),"mesh clone mismatch.");
            return mesh;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G2 - Install rock exposure")]
        public static void Install()
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var previous,out var mapPath);
            if(mf.GetComponent<M01Chunk02G2Review>()){ Debug.Log("CHUNK02G2 already installed; use SelectExposure/SelectBase."); return; }
            Need(File.Exists(Files+"Manifest.json"),"run the Blender builder first.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&Matches(Source,manifest.sourceSha256)&&Matches(Files+"chunk02g2_mesh.json",manifest.derivedSha256),"source/derived manifest mismatch.");
            var mats=Materials(manifest);
            var baseline=AssetDatabase.LoadAssetAtPath<Mesh>(Baseline); Need(baseline,"missing F baseline mesh.");
            Need(!File.Exists(Derived)&&!File.Exists(Derived+".meta"),"derived mesh path occupied.");
            var data=JsonUtility.FromJson<Data>(File.ReadAllText(Files+"chunk02g2_mesh.json"));
            var oldMap=File.ReadAllBytes(mapPath); Section(s,out var e0,out var f0);
            Mesh mesh=null; bool saved=false,created=false;
            try
            {
                mesh=Build(baseline,data,manifest); mf.sharedMesh=mesh;
                Section(s,out var e1,out var f1); Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                if(!AssetDatabase.IsValidFolder(Folder)) Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainChunk02G2")),"could not create owned art folder.");
                AssetDatabase.CreateAsset(mesh,Derived); created=true; AssetDatabase.SaveAssetIfDirty(mesh);
                old.enabled=false; if(previous) previous.enabled=false; var review=mf.gameObject.AddComponent<M01Chunk02G2Review>(); review.Configure(renderer,baseline,mesh,mats);
                Need(oldMap.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed.");
                EditorSceneManager.MarkSceneDirty(s); Need(EditorSceneManager.SaveScene(s),"save failed."); saved=true; Selection.activeGameObject=mf.gameObject;
                Debug.Log($"CHUNK02G2: {manifest.changedFaces} changed faces ({manifest.grassToRock} grass->rock, {manifest.rockToGrass} rock->grass); {manifest.boundaryFaces} boundary faces. Geometry unchanged. E face atlas C (12%).");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{ EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single); if(created) Need(AssetDatabase.DeleteAsset(Derived),"rollback could not delete derived mesh."); else if(mesh&&!AssetDatabase.Contains(mesh)) UnityEngine.Object.DestroyImmediate(mesh); }
                    catch(Exception rollback){ throw new InvalidOperationException("CHUNK02G2 failed: "+original+"\nRollback failed: "+rollback,original); }
                }
                throw;
            }
        }
        static void Select(bool refined)
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var previous,out var mapPath);
            var review=mf.GetComponent<M01Chunk02G2Review>(); Need(review&&review.enabled,"install G2 first.");
            var wanted=refined?review.Refined:review.Baseline; Need(wanted,"missing comparison mesh.");
            Section(s,out var e0,out var f0); var mapBefore=File.ReadAllBytes(mapPath); bool saved=false;
            try
            {
                mf.sharedMesh=wanted; review.ApplyDefault(); Section(s,out var e1,out var f1); Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"Y78 changed during selection.");
                Need(mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed."); EditorSceneManager.MarkSceneDirty(s); Need(EditorSceneManager.SaveScene(s),"save failed."); saved=true; Selection.activeGameObject=mf.gameObject;
            }
            catch(Exception original)
            {
                if(!saved){ try{ EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);} catch(Exception rollback){ throw new InvalidOperationException("CHUNK02G2 selection failed: "+original+"\nRollback failed: "+rollback,original);} }
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G2 - Select F baseline")]
        public static void SelectBase()=>Select(false);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G2 - Select rock exposure")]
        public static void SelectExposure()=>Select(true);
    }
}
