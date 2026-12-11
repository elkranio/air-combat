using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Paint study; UV-only copies retain exact positions, normals and index order. No new obstacles or map bake.
    public static class Mission01MountainChunk02EAuthoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art=Base+"Art/Environment/M01MountainChunk02E/";
        const string ShapeMesh=Base+"Art/Environment/M01MountainChunk02B/Chunk02B.asset";
        const string SoftArt=Base+"Art/Environment/M01MountainChunk02A/";
        const string Export="Resources/Blender/M01_MOUNTAIN_CHUNK02B/chunk02b_mesh.json";
        const string UVFile="Resources/Blender/M01_MOUNTAIN_CHUNK02E/FaceUV.json";
        const string Chunk="CHUNK02 / stepped alpine relief";
        [Serializable] sealed class Manifest { public int version; public string shapeSha256,uvSha256; public string[] atlasSha256; }
        [Serializable] sealed class UVData { public int version; public Vector2[] continuous,flat; }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK02E: "+msg);}
        static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        static string MeshHash(Mesh m,Transform t,bool includeUV=true)
        {
            using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms))
            {
                void V(Vector3 p){w.Write(p.x);w.Write(p.y);w.Write(p.z);}
                w.Write(m.vertexCount);foreach(var p in m.vertices)V(p);
                var normals=m.normals;w.Write(normals.Length);foreach(var p in normals)V(p);
                if(includeUV){var uv=m.uv;w.Write(uv.Length);foreach(var p in uv){w.Write(p.x);w.Write(p.y);}}
                w.Write(m.subMeshCount);for(int i=0;i<m.subMeshCount;i++){w.Write((int)m.GetTopology(i));var a=m.GetTriangles(i);w.Write(a.Length);foreach(int j in a)w.Write(j);}
                V(m.bounds.center);V(m.bounds.extents);var matrix=t.localToWorldMatrix;for(int i=0;i<16;i++)w.Write(matrix[i]);
                w.Flush();return Hash(ms.ToArray());
            }
        }
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static bool Matches(string path,string hash)=>File.Exists(path)&&Hash(File.ReadAllBytes(path))==hash;
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02E - Install paint comparison")]
        public static void Install()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compilation/imports.");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open the clean saved workbench with CHUNK02B selected.");
            var root=s.GetRootGameObjects().Single(r=>r.name=="M01 / Custom mountain chunks");
            var target=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name==Chunk);
            Need(target&&target.gameObject.activeInHierarchy&&root.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"expected only CHUNK02 active.");
            var active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length==1&&active[0].gameObject==target.gameObject,"expected exactly one CHUNK02 obstacle.");
            var mf=target.GetComponent<MeshFilter>();var mr=target.GetComponent<MeshRenderer>();var review=target.GetComponent<M01Chunk02NoiseReview>();
            Need(mf&&mr&&review&&review.enabled&&review.HasPaint&&review.HasSharp&&review.HasAA,"CHUNK02D paint comparison must be installed first.");
            var mesh=mf.sharedMesh;Need(mesh&&mesh.isReadable&&AssetDatabase.GetAssetPath(mesh)==ShapeMesh&&mesh.vertexCount==3668*3&&mesh.subMeshCount==3,"expected the accepted CHUNK02B mesh, use SelectBroad in Edit Mode if needed.");
            Need(File.Exists(Art+"Manifest.json"),"run the CHUNK02E Blender builder first.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Art+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&Matches(Export,manifest.shapeSha256)&&Matches(UVFile,manifest.uvSha256),"shape or UV export does not match baked manifest.");
            Need(manifest.atlasSha256!=null&&manifest.atlasSha256.Length==9,"invalid atlas manifest.");
            var uv=JsonUtility.FromJson<UVData>(File.ReadAllText(UVFile));
            Need(uv!=null&&uv.version==1&&uv.continuous!=null&&uv.flat!=null&&uv.continuous.Length==mesh.vertexCount&&uv.flat.Length==mesh.vertexCount,"invalid UV copy dimensions.");
            bool Good(Vector2 p)=>p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;
            Need(uv.continuous.All(Good)&&uv.flat.All(Good),"invalid UV coordinates.");
            string[] families={"Faces","Polygon","Guarded"};
            for(int i=0;i<9;i++)
            {
                string stem=families[i/3]+"_"+"ABC"[i%3];
                Need(Matches(Art+stem+".png",manifest.atlasSha256[i]),"atlas file mismatch: "+stem);
            }
            for(int i=0;i<3;i++){var mat=review.SoftPaint(i);Need(mat&&AssetDatabase.GetAssetPath(mat)==SoftArt+"ABC"[i]+"_Albedo.mat","unexpected soft material.");}
            // The UV arrays are indexed in the original exported face-corner order.
            var d=JsonUtility.FromJson<Mission01MountainChunk01Authoring.MeshData>(File.ReadAllText(Export));
            Need(d!=null&&d.vertices!=null&&d.vertices.Length==1836&&d.faces!=null&&d.faces.Length==3668&&d.uv!=null&&d.uv.Length==1836,"invalid B export.");
            var positions=mesh.vertices;var originalUV=mesh.uv;Need(originalUV.Length==positions.Length,"missing source UV.");
            var expected=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var ids=new[]{f.a,f.b,f.c};Need(f.slot>=0&&f.slot<3&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad export face.");
                for(int j=0;j<3;j++){int k=i*3+j;Need(positions[k].Equals(d.vertices[ids[j]])&&originalUV[k].Equals(d.uv[ids[j]]),"B export/native corner order mismatch at "+k);expected[f.slot].Add(k);}
            }
            for(int i=0;i<3;i++)Need(mesh.GetTriangles(i).SequenceEqual(expected[i]),"B export/native index order mismatch.");
            string hash=MeshHash(mesh,target);Section(s,out var e0,out var f0);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData;string guid=AssetDatabase.AssetPathToGUID(Workbench);string mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");
            var mapBefore=File.ReadAllBytes(mapPath);var meshBefore=File.ReadAllBytes(ShapeMesh);
            if(review.HasComparison){Debug.Log("CHUNK02E already installed. No changes.");return;}
            var created=new List<string>();bool saved=false;
            try
            {
                var geom=MeshHash(mesh,target,false);
                Mesh Copy(string name,Vector2[] coords)
                {
                    string path=Art+name+".asset";Need(!File.Exists(path)&&!File.Exists(path+".meta"),"existing UV mesh: "+path);
                    var copy=UnityEngine.Object.Instantiate(mesh);copy.name=name;copy.uv=coords;
                    try
                    {
                        Need(MeshHash(copy,target,false)==geom&&copy.uv.SequenceEqual(coords),"UV-only copy changed geometry: "+name);
                        AssetDatabase.CreateAsset(copy,path);created.Add(path);AssetDatabase.SaveAssetIfDirty(copy);return copy;
                    }
                    catch{if(copy&&!AssetDatabase.Contains(copy))UnityEngine.Object.DestroyImmediate(copy);throw;}
                }
                var faces=Copy("CHUNK02E_FaceUV",uv.continuous);var flat=Copy("CHUNK02E_FlatUV",uv.flat);
                var mats=new Material[9];
                for(int i=0;i<9;i++)
                {
                    string stem=families[i/3]+"_"+"ABC"[i%3],texPath=Art+stem+".png",matPath=Art+stem+".mat";
                    Need(!File.Exists(matPath)&&!File.Exists(matPath+".meta"),"existing derived material: "+matPath);
                    var ti=AssetImporter.GetAtPath(texPath) as TextureImporter;Need(ti!=null,"texture not imported: "+texPath);
                    ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Trilinear;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=2048;ti.anisoLevel=8;ti.SaveAndReimport();
                    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);Need(tex&&tex.width==2048&&tex.height==2048,"invalid atlas: "+texPath);
                    var mat=new Material(review.SoftPaint(i%3)){name="CHUNK02E "+stem};mat.SetTexture("_BaseMap",tex);
                    AssetDatabase.CreateAsset(mat,matPath);created.Add(matPath);mats[i]=mat;
                }
                // Bake each UV-only copy once in edit mode; compare exact arrays before saving.
                foreach(var copy in new[]{faces,flat})
                {
                    mf.sharedMesh=copy;Section(s,out var ec,out var fc);
                    Need(e0.SequenceEqual(ec)&&f0.SequenceEqual(fc),"UV-only copy changed Y78 section.");
                }
                mf.sharedMesh=mesh;
                review.ConfigureComparison(mesh,faces,flat,mats);EditorUtility.SetDirty(review);EditorUtility.SetDirty(mr);
                Need(mf.sharedMesh==mesh&&MeshHash(mesh,target)==hash&&meshBefore.SequenceEqual(File.ReadAllBytes(ShapeMesh)),"shape or geometry changed.");
                Section(s,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                Need(view.GeographyData==map&&mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed.");
                EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;
                Selection.activeGameObject=target.gameObject;Debug.Log("CHUNK02E: paint comparison installed. Identical B mesh SHA256 "+hash+", exact Y78 and map unchanged. F4 four new modes plus original/AA/sharp/soft; F5-F7 noise unchanged.");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);foreach(var p in created)Need(AssetDatabase.DeleteAsset(p),"rollback could not delete "+p);}
                    catch(Exception rollback){throw new InvalidOperationException("CHUNK02E failed: "+original+"\nRollback failed: "+rollback,original);}
                }
                throw;
            }
        }
    }
}
