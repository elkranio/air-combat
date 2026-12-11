using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MeshData=AirCombat.Mission01MountainChunk01Authoring.MeshData;

namespace AirCombat
{
    // Same scene object, same renderer/materials, same topology. Only upper Y changes.
    public static class Mission01MountainChunk02BShapeAuthoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Source=Base+"Art/Environment/M01MountainChunk02/Chunk02.asset";
        const string Folder=Base+"Art/Environment/M01MountainChunk02B";
        const string Derived=Folder+"/Chunk02B.asset";
        const string Export="Resources/Blender/M01_MOUNTAIN_CHUNK02/chunk02_mesh.json";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK02B/";
        const float Guard=78.01f;
        [Serializable] sealed class Manifest { public int version,changed; public string sourceSha256,derivedSha256; public float maxLift; }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK02B: "+msg);}
        static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static MeshFilter Resolve(out Scene s,out MeshRenderer renderer,out string mapPath)
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open the clean saved mountain workbench.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="CHUNK02 / stepped alpine relief");
            Need(target&&target.gameObject.activeInHierarchy,"select CHUNK02 with Mission01MountainChunk03Authoring.Select02() first.");
            Need(root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected one active variant.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected the CHUNK02 obstacle only.");
            var mf=target.GetComponent<MeshFilter>();renderer=target.GetComponent<MeshRenderer>();
            Need(mf&&renderer&&mf.sharedMesh&&target.GetComponent<M01Chunk02NoiseReview>(),"missing CHUNK02 components.");
            Need(target.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected mesh transform; vertices must already be in world coordinates.");
            var p=AssetDatabase.GetAssetPath(mf.sharedMesh);Need(p==Source||p==Derived,"unexpected active mesh: "+p);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData;string guid=AssetDatabase.AssetPathToGUID(Workbench);mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");
            return mf;
        }
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78 bake: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static MeshData Read(string path)=>JsonUtility.FromJson<MeshData>(File.ReadAllText(path));
        static void Dimensions(MeshData d)
        {
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.uv!=null&&d.rim!=null&&d.vertices.Length==1836&&d.uv.Length==1836&&d.faces.Length==3668,"unexpected export dimensions.");
        }
        static void CheckMesh(Mesh m,MeshData d)
        {
            Dimensions(d);Need(m&&m.isReadable&&m.vertexCount==d.faces.Length*3&&m.subMeshCount==3,"unexpected native mesh dimensions.");
            var v=m.vertices;var n=m.normals;var uv=m.uv;Need(n.Length==v.Length&&uv.Length==v.Length,"missing normals/UV.");
            var slots=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var ids=new[]{f.a,f.b,f.c};Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad export face.");
                var normal=Vector3.Cross(d.vertices[f.b]-d.vertices[f.a],d.vertices[f.c]-d.vertices[f.a]);normal.Normalize();
                for(int j=0;j<3;j++){int k=3*i+j;Need(v[k].Equals(d.vertices[ids[j]])&&uv[k].Equals(d.uv[ids[j]])&&(n[k]-normal).sqrMagnitude<1e-10f,"mesh/export mismatch at face "+i+" corner "+j);slots[f.slot].Add(k);}
            }
            for(int i=0;i<3;i++)Need(m.GetTopology(i)==MeshTopology.Triangles&&m.GetTriangles(i).SequenceEqual(slots[i]),"index order changed in slot "+i);
        }
        static int CheckDelta(MeshData a,MeshData b)
        {
            Dimensions(a);Dimensions(b);Need(a.uv.SequenceEqual(b.uv)&&a.rim.SequenceEqual(b.rim),"UV/rim changed.");
            var protectedIds=new HashSet<int>(a.rim);for(int i=918;i<1836;i++)protectedIds.Add(i);
            for(int i=0;i<a.faces.Length;i++)
            {
                var f=a.faces[i];var g=b.faces[i];Need(f.a==g.a&&f.b==g.b&&f.c==g.c&&f.slot==g.slot,"face/slot changed.");
                Need(f.a>=0&&f.a<1836&&f.b>=0&&f.b<1836&&f.c>=0&&f.c<1836,"bad face index.");
                if(Mathf.Min(a.vertices[f.a].y,a.vertices[f.b].y,a.vertices[f.c].y)<=Guard){protectedIds.Add(f.a);protectedIds.Add(f.b);protectedIds.Add(f.c);}
            }
            int changed=0;
            for(int i=0;i<a.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=b.vertices[i];Need(p.x.Equals(q.x)&&p.z.Equals(q.z),"XZ changed.");
                Need(!float.IsNaN(q.y)&&!float.IsInfinity(q.y)&&q.y>=p.y&&q.y-p.y<=18.001f,"invalid lift.");
                if(!p.Equals(q)){Need(!protectedIds.Contains(i),"protected flight/lower triangle changed.");changed++;}
            }
            Need(changed>0&&a.vertices.Max(p=>p.y).Equals(b.vertices.Max(p=>p.y)),"no lift or maximum height changed.");return changed;
        }
        static void Apply(MeshFilter mf,MeshRenderer renderer,Scene scene,string mapPath,Mesh wanted)
        {
            var previous=mf.sharedMesh;if(previous==wanted){Selection.activeGameObject=mf.gameObject;return;}
            var materials=renderer.sharedMaterials;byte[] mapBefore=File.ReadAllBytes(mapPath);byte[] sourceBefore=File.ReadAllBytes(Source);
            Section(scene,out var e0,out var f0);bool saved=false;
            try
            {
                mf.sharedMesh=wanted;new Wall02MeshSculpt(mf,mf.transform).Validate("CHUNK02B shape");
                Section(scene,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                Need(renderer.sharedMaterials.SequenceEqual(materials)&&sourceBefore.SequenceEqual(File.ReadAllBytes(Source))&&mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"materials, source or map changed.");
                EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"save failed.");saved=true;
                Selection.activeGameObject=mf.gameObject;Debug.Log("CHUNK02B: "+wanted.name+" selected; exact Y78 and materials unchanged. Geometry switch is Edit Mode only.");
            }
            catch
            {
                if(!saved){try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);}catch(Exception rollback){Debug.LogException(rollback);}}
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02B - Install broadened crown")]
        public static void Install()
        {
            var mf=Resolve(out var scene,out var renderer,out var mapPath);
            Need(File.Exists(Export)&&File.Exists(Files+"chunk02b_mesh.json")&&File.Exists(Files+"Manifest.json"),"run the CHUNK02B Blender builder first.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Files+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&manifest.sourceSha256==Hash(File.ReadAllBytes(Export))&&manifest.derivedSha256==Hash(File.ReadAllBytes(Files+"chunk02b_mesh.json")),"source/derived export hash mismatch.");
            var a=Read(Export);var b=Read(Files+"chunk02b_mesh.json");int changed=CheckDelta(a,b);Need(changed==manifest.changed,"changed count mismatch.");
            var original=AssetDatabase.LoadAssetAtPath<Mesh>(Source);CheckMesh(original,a);
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Derived);
            if(existing){CheckMesh(existing,b);Apply(mf,renderer,scene,mapPath,existing);return;}
            Need(mf.sharedMesh==original,"select original CHUNK02 before first install.");
            Need(!File.Exists(Derived)&&!File.Exists(Derived+".meta"),"derived path occupied.");
            if(!AssetDatabase.IsValidFolder(Folder))Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainChunk02B")),"cannot create art folder.");
            Mesh mesh=null;bool created=false;
            try
            {
                mesh=UnityEngine.Object.Instantiate(original);mesh.name="M01 CHUNK02B broadened crown";
                var v=mesh.vertices;var n=mesh.normals;
                for(int i=0;i<b.faces.Length;i++)
                {
                    var f=b.faces[i];int k=i*3;var p=b.vertices[f.a];var q=b.vertices[f.b];var r=b.vertices[f.c];
                    if(v[k].Equals(p)&&v[k+1].Equals(q)&&v[k+2].Equals(r))continue;
                    var normal=Vector3.Cross(q-p,r-p);Need(normal.sqrMagnitude>1e-8f,"collapsed changed face.");normal.Normalize();
                    v[k]=p;v[k+1]=q;v[k+2]=r;n[k]=n[k+1]=n[k+2]=normal;
                }
                mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();CheckMesh(mesh,b);
                AssetDatabase.CreateAsset(mesh,Derived);created=true;AssetDatabase.SaveAssetIfDirty(mesh);
                Apply(mf,renderer,scene,mapPath,mesh);Debug.Log($"CHUNK02B: {changed} upper vertices lifted; 1716 top / 3668 total faces unchanged; max Y {mesh.bounds.max.y:F3}.");
            }
            catch
            {
                // Apply reopens the prior saved scene on failure. Never delete a selected asset.
                try{if(created){var current=SceneManager.GetActiveScene();if(!current.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).Any(f=>f.sharedMesh==mesh))AssetDatabase.DeleteAsset(Derived);}else if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);}catch(Exception rollback){Debug.LogException(rollback);}
                throw;
            }
        }
        static void Select(string path)
        {
            var mf=Resolve(out var scene,out var renderer,out var mapPath);var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);Need(mesh,"requested shape not installed: "+path);
            var a=Read(Export);var b=Read(Files+"chunk02b_mesh.json");CheckDelta(a,b);CheckMesh(mesh,path==Source?a:b);
            Apply(mf,renderer,scene,mapPath,mesh);
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02B - Select original shape")]
        public static void SelectBase()=>Select(Source);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02B - Select broadened crown")]
        public static void SelectBroad()=>Select(Derived);
    }
}
