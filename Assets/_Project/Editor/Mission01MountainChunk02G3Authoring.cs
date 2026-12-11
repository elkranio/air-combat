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
    public static class Mission01MountainChunk02G3Authoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string E=Base+"Art/Environment/M01MountainChunk02E/";
        const string Baseline=Base+"Art/Environment/M01MountainChunk02G2/Chunk02G2.asset";
        const string Folder=Base+"Art/Environment/M01MountainChunk02G3";
        const string Derived=Folder+"/Chunk02G3.asset";
        const string Source="Resources/Blender/M01_MOUNTAIN_CHUNK02G2/chunk02g2_mesh.json";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK02G3/";
        [Serializable] sealed class Manifest { public int version,totalFaces,changedFaces,grassToRock,rockToGrass; public float projectedRockF,projectedRockG2,projectedRockG3,targetGain,actualGain,boundaryG2,boundaryG3; public string sourceSha256,derivedSha256; public string[] atlasSha256; }
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        static void Need(bool b,string msg){ if(!b) throw new InvalidOperationException("CHUNK02G3: "+msg); }
        static string Hash(byte[] bytes){ using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
        static bool Matches(string p,string h)=>File.Exists(p)&&Hash(File.ReadAllBytes(p))==h;
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static MeshFilter Resolve(out Scene s,out MeshRenderer renderer,out M01Chunk02G2Review old,out string mapPath)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            s=SceneManager.GetActiveScene(); Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open clean saved mountain workbench.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="CHUNK02 / stepped alpine relief");
            Need(target&&target.gameObject.activeInHierarchy&&root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected only CHUNK02 active.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected exactly one CHUNK02 obstacle.");
            var mf=target.GetComponent<MeshFilter>(); renderer=target.GetComponent<MeshRenderer>(); old=target.GetComponent<M01Chunk02G2Review>();
            Need(mf&&mf.sharedMesh&&renderer&&old,"install CHUNK02G2 first.");
            string path=AssetDatabase.GetAssetPath(mf.sharedMesh); Need(path==Baseline||path==Derived,"unexpected active mesh: "+path);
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
        static bool SameGeometry(Mesh a,Mesh b)
        {
            return a&&b&&a.vertexCount==b.vertexCount&&a.subMeshCount==b.subMeshCount&&a.bounds.Equals(b.bounds)
                &&a.vertices.SequenceEqual(b.vertices)&&a.normals.SequenceEqual(b.normals)&&a.tangents.SequenceEqual(b.tangents)
                &&Enumerable.Range(0,a.subMeshCount).All(i=>a.GetTopology(i)==b.GetTopology(i)&&a.GetIndices(i).SequenceEqual(b.GetIndices(i)));
        }
        static int Tile(Vector2 uv)=>(uv.x>=.5f?1:0)+(uv.y<.5f?2:0);
        static Mesh Build(Mesh baseline,Data source,Data d,Manifest m)
        {
            Need(source!=null&&d!=null&&source.version==1&&d.version==1&&source.vertices!=null&&d.vertices!=null&&source.faces!=null&&d.faces!=null&&source.cornerUV!=null&&d.cornerUV!=null&&source.rim!=null&&d.rim!=null,"invalid export.");
            Need(source.vertices.SequenceEqual(d.vertices)&&source.rim.SequenceEqual(d.rim)&&source.faces.Length==d.faces.Length&&d.faces.Length==m.totalFaces&&source.cornerUV.Length==d.faces.Length*3&&d.cornerUV.Length==source.cornerUV.Length,"export geometry changed.");
            Need(baseline&&baseline.isReadable&&baseline.vertexCount==d.faces.Length*3&&baseline.uv.SequenceEqual(source.cornerUV),"G2 mesh or UV differs from export.");
            var positions=baseline.vertices; int changed=0;
            for(int i=0;i<d.faces.Length;i++)
            {
                var a=source.faces[i]; var b=d.faces[i];
                Need(a.a==b.a&&a.b==b.b&&a.c==b.c&&a.slot==b.slot&&a.parent==b.parent,"face topology changed.");
                bool diff=a.label!=b.label; if(diff){Need(a.label==0&&b.label==1,"only grass to rock allowed.");changed++;}
                int[] ids={a.a,a.b,a.c};
                for(int j=0;j<3;j++)
                {
                    int k=3*i+j; Need(ids[j]>=0&&ids[j]<source.vertices.Length&&positions[k].Equals(source.vertices[ids[j]]),"native vertex order changed.");
                    var old=source.cornerUV[k]; var q=d.cornerUV[k];
                    Need(Tile(old)==a.label&&Tile(q)==b.label&&q.x>=0&&q.x<=1&&q.y>=0&&q.y<=1,"invalid atlas tile.");
                    Need(diff?(Mathf.Abs(q.x-old.x-.5f)<.000001f&&q.y.Equals(old.y)):q.Equals(old),"unexpected UV change.");
                }
            }
            Need(changed==m.changedFaces&&changed==m.grassToRock&&changed>0&&m.rockToGrass==0,"invalid repaint count.");
            var mesh=UnityEngine.Object.Instantiate(baseline); mesh.name="M01 CHUNK02G3 rock exposure"; mesh.uv=d.cornerUV;
            Need(SameGeometry(baseline,mesh),"mesh clone geometry changed."); return mesh;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G3 - Install rock exposure")]
        public static void Install()
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var mapPath);
            if(mf.GetComponent<M01Chunk02G3Review>()){ Debug.Log("CHUNK02G3 already installed; use SelectExposure/SelectBase."); return; }
            Need(File.Exists(Files+"Manifest.json"),"run the Blender builder first.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&Matches(Source,manifest.sourceSha256)&&Matches(Files+"chunk02g3_mesh.json",manifest.derivedSha256),"source/derived manifest mismatch.");
            var mats=Materials(manifest);
            var baseline=AssetDatabase.LoadAssetAtPath<Mesh>(Baseline); Need(baseline,"missing G2 baseline mesh.");
            Need(!File.Exists(Derived)&&!File.Exists(Derived+".meta"),"derived mesh path occupied.");
            var data=JsonUtility.FromJson<Data>(File.ReadAllText(Files+"chunk02g3_mesh.json"));
            var source=JsonUtility.FromJson<Data>(File.ReadAllText(Source));
            Need(old.enabled&&mf.sharedMesh==baseline,"select G2 exposure before installing G3.");
            var oldMeshBytes=File.ReadAllBytes(Baseline);
            var oldMap=File.ReadAllBytes(mapPath); Section(s,out var e0,out var f0);
            Mesh mesh=null; bool saved=false,created=false;
            try
            {
                mesh=Build(baseline,source,data,manifest); mf.sharedMesh=mesh;
                Section(s,out var e1,out var f1); Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                if(!AssetDatabase.IsValidFolder(Folder)) Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainChunk02G3")),"could not create owned art folder.");
                AssetDatabase.CreateAsset(mesh,Derived); created=true; AssetDatabase.SaveAssetIfDirty(mesh);
                old.enabled=false; var review=mf.gameObject.AddComponent<M01Chunk02G3Review>(); review.Configure(renderer,baseline,mesh,mats);
                Need(oldMap.SequenceEqual(File.ReadAllBytes(mapPath))&&oldMeshBytes.SequenceEqual(File.ReadAllBytes(Baseline)),"map or G2 source asset changed.");
                EditorSceneManager.MarkSceneDirty(s); Need(EditorSceneManager.SaveScene(s),"save failed."); saved=true; Selection.activeGameObject=mf.gameObject;
                Debug.Log($"CHUNK02G3: {manifest.changedFaces} changed faces ({manifest.grassToRock} grass->rock, {manifest.rockToGrass} rock->grass); projected rock proxy {manifest.projectedRockG2:F0} -> {manifest.projectedRockG3:F0}; rock/grass boundary {manifest.boundaryG2:F1} -> {manifest.boundaryG3:F1}u. Geometry unchanged. E face atlas C (12%).");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{ EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single); if(created) Need(AssetDatabase.DeleteAsset(Derived),"rollback could not delete derived mesh."); else if(mesh&&!AssetDatabase.Contains(mesh)) UnityEngine.Object.DestroyImmediate(mesh); }
                    catch(Exception rollback){ throw new InvalidOperationException("CHUNK02G3 failed: "+original+"\nRollback failed: "+rollback,original); }
                }
                throw;
            }
        }
        static void Select(bool refined)
        {
            var mf=Resolve(out var s,out var renderer,out var old,out var mapPath);
            var review=mf.GetComponent<M01Chunk02G3Review>(); Need(review&&review.enabled,"install G3 first.");
            var wanted=refined?review.Refined:review.Baseline; Need(wanted&&SameGeometry(mf.sharedMesh,wanted),"missing or non-identical comparison mesh.");
            Section(s,out var e0,out var f0); var mapBefore=File.ReadAllBytes(mapPath); bool saved=false;
            try
            {
                mf.sharedMesh=wanted; review.ApplyDefault(); Section(s,out var e1,out var f1); Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"Y78 changed during selection.");
                Need(mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed."); EditorSceneManager.MarkSceneDirty(s); Need(EditorSceneManager.SaveScene(s),"save failed."); saved=true; Selection.activeGameObject=mf.gameObject;
            }
            catch(Exception original)
            {
                if(!saved){ try{ EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);} catch(Exception rollback){ throw new InvalidOperationException("CHUNK02G3 selection failed: "+original+"\nRollback failed: "+rollback,original);} }
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G3 - Select G2 baseline")]
        public static void SelectBase()=>Select(false);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02G3 - Select rock exposure")]
        public static void SelectExposure()=>Select(true);
    }
}
