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
    // Material-only: no new mesh, obstacle, transform, geometry selection or map bake.
    public static class Mission01MountainChunk02APaintAuthoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art=Base+"Art/Environment/M01MountainChunk02A/";
        const string OriginalMesh=Base+"Art/Environment/M01MountainChunk02/Chunk02.asset";
        const string Export="Resources/Blender/M01_MOUNTAIN_CHUNK02/chunk02_mesh.json";
        const string Chunk="CHUNK02 / stepped alpine relief";
        [Serializable] sealed class Manifest { public int version,vertices,faces; public string exportSha256,blendMeshSha256; }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK02A: "+msg);}
        static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static string MeshHash(Mesh m,Transform t)
        {
            using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms))
            {
                void V(Vector3 p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
                w.Write(m.vertexCount);foreach(var p in m.vertices)V(p);
                var normals=m.normals;w.Write(normals.Length);foreach(var p in normals)V(p);
                var uv=m.uv;w.Write(uv.Length);foreach(var p in uv){w.Write(p.x);w.Write(p.y);}
                w.Write(m.subMeshCount);for(int i=0;i<m.subMeshCount;i++){w.Write((int)m.GetTopology(i));var a=m.GetTriangles(i);w.Write(a.Length);foreach(int j in a)w.Write(j);}
                V(m.bounds.center);V(m.bounds.extents);var matrix=t.localToWorldMatrix;for(int i=0;i<16;i++)w.Write(matrix[i]);
                w.Flush();return Hash(ms.ToArray());
            }
        }
        static void CheckSource(Mesh m,MeshData d)
        {
            Need(m&&m.isReadable&&AssetDatabase.GetAssetPath(m)==OriginalMesh,"expected the actual original CHUNK02 mesh asset.");
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.uv!=null&&d.vertices.Length==1836&&d.uv.Length==1836&&d.faces.Length==3668,"unexpected source export dimensions.");
            Need(m.vertexCount==d.faces.Length*3&&m.subMeshCount==3,"unexpected Unity mesh dimensions.");
            var v=m.vertices;var n=m.normals;var uv=m.uv;Need(n.Length==v.Length&&uv.Length==v.Length,"missing source normals or UV.");
            var slots=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var ids=new[]{f.a,f.b,f.c};
                Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad source face.");
                var normal=Vector3.Cross(d.vertices[f.b]-d.vertices[f.a],d.vertices[f.c]-d.vertices[f.a]);normal.Normalize();
                for(int j=0;j<3;j++)
                {
                    int k=3*i+j;Need(v[k].Equals(d.vertices[ids[j]])&&uv[k].Equals(d.uv[ids[j]])&&(n[k]-normal).sqrMagnitude<1e-10f,"source mesh/export mismatch at face "+i+" corner "+j);
                    slots[f.slot].Add(k);
                }
            }
            for(int i=0;i<3;i++)Need(m.GetTopology(i)==MeshTopology.Triangles&&m.GetTriangles(i).SequenceEqual(slots[i]),"source index order changed, slot "+i);
        }
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02A - Install continuous paint")]
        public static void Install()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open the clean saved workbench with CHUNK02 selected.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name==Chunk);
            Need(target&&target.gameObject.activeInHierarchy,"select CHUNK02 using Mission01MountainChunk03Authoring.Select02() before installing paint.");
            Need(root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected one active variant.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected the CHUNK02 obstacle only.");
            var mf=target.GetComponent<MeshFilter>();var mr=target.GetComponent<MeshRenderer>();var review=target.GetComponent<M01Chunk02NoiseReview>();
            Need(mf&&mr&&review&&review.enabled&&review.OriginalGrass,"missing original CHUNK02 renderer or material review.");
            Need(File.Exists(Export)&&File.Exists(Art+"Manifest.json"),"run the CHUNK02A Blender paint builder first.");
            var raw=File.ReadAllBytes(Export);var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Art+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&manifest.vertices==1836&&manifest.faces==3668&&manifest.exportSha256==Hash(raw),"paint was not baked from this exact CHUNK02 export.");
            var mesh=mf.sharedMesh;CheckSource(mesh,JsonUtility.FromJson<MeshData>(File.ReadAllText(Export)));
            string hash=MeshHash(mesh,target);Section(s,out var e0,out var f0);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData;string guid=AssetDatabase.AssetPathToGUID(Workbench);string mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated CHUNK02 map.");
            var mapBefore=File.ReadAllBytes(mapPath);var meshBefore=File.ReadAllBytes(OriginalMesh);
            if(review.HasPaint){Debug.Log("CHUNK02A already installed. No changes. Mesh SHA256 "+hash);return;}
            var created=new List<string>();bool saved=false;
            try
            {
                var mats=new Material[3];
                for(int i=0;i<3;i++)
                {
                    string stem="ABC"[i]+"_Albedo",texPath=Art+stem+".png",matPath=Art+stem+".mat";
                    Need(!File.Exists(matPath)&&!File.Exists(matPath+".meta"),"existing derived material: "+matPath);
                    var ti=AssetImporter.GetAtPath(texPath) as TextureImporter;Need(ti!=null,"texture not imported: "+texPath);
                    ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Trilinear;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=1024;ti.SaveAndReimport();
                    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);Need(tex&&tex.width==1024&&tex.height==1024,"invalid paint texture: "+texPath);
                    var mat=new Material(review.OriginalGrass){name="CHUNK02A "+stem};mat.SetTexture("_BaseMap",tex);
                    AssetDatabase.CreateAsset(mat,matPath);created.Add(matPath);mats[i]=mat;
                }
                review.ConfigurePaint(mats[0],mats[1],mats[2]);EditorUtility.SetDirty(review);EditorUtility.SetDirty(mr);
                Need(mf.sharedMesh==mesh&&MeshHash(mesh,target)==hash&&meshBefore.SequenceEqual(File.ReadAllBytes(OriginalMesh)),"geometry or original mesh asset changed.");
                Section(s,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"Y78 section changed.");
                Need(view.GeographyData==map&&mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed during material pass.");
                EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;
                Selection.activeGameObject=target.gameObject;Debug.Log($"CHUNK02A: same mesh asset, {mesh.vertexCount} flat vertices / 3668 faces, identical mesh SHA256 {hash}, exact Y78 ({e0.Length} edge / {f0.Length} fill vertices), unchanged map bytes. F4 original/paint, F5/F6/F7 noise.");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);foreach(var p in created)Need(AssetDatabase.DeleteAsset(p),"rollback could not delete "+p);}
                    catch(Exception rollback){throw new InvalidOperationException("CHUNK02A failed: "+original+"\nRollback failed: "+rollback,original);}
                }
                throw;
            }
        }
    }
}
