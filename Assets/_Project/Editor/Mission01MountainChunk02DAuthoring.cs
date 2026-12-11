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
    // Material-only: no new mesh, obstacle, transform, geometry selection or map bake.
    public static class Mission01MountainChunk02DAuthoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art=Base+"Art/Environment/M01MountainChunk02D/";
        const string ShapeMesh=Base+"Art/Environment/M01MountainChunk02B/Chunk02B.asset";
        const string SoftArt=Base+"Art/Environment/M01MountainChunk02A/";
        const string Export="Resources/Blender/M01_MOUNTAIN_CHUNK02B/chunk02b_mesh.json";
        const string Masks="Resources/Blender/M01_MOUNTAIN_CHUNK02A/";
        const string Palette="Resources/Blender/M01_MOUNTAIN_CHUNK02/palette.json";
        const string Chunk="CHUNK02 / stepped alpine relief";
        [Serializable] sealed class Manifest { public int version; public string shapeSha256,rockSha256,snowSha256,paletteSha256; public string[] softAlbedoSha256,aaAlbedoSha256; }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("CHUNK02D: "+msg);}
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
        static void Section(Scene s,out Vector2[] edges,out Vector2[] fill)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,78f,out edges,out fill,out int count);
            Need(ok&&count==1&&edges.Length>0&&fill.Length>0,$"Y78: ok={ok}, count={count}, edges={edges.Length}, fill={fill.Length}.");
        }
        static bool Matches(string path,string hash)=>File.Exists(path)&&Hash(File.ReadAllBytes(path))==hash;
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02D - Install antialiased paint")]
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
            Need(mf&&mr&&review&&review.enabled&&review.HasPaint&&review.HasSharp,"CHUNK02C sharp paint must be installed first.");
            var mesh=mf.sharedMesh;Need(mesh&&mesh.isReadable&&AssetDatabase.GetAssetPath(mesh)==ShapeMesh&&mesh.vertexCount==3668*3&&mesh.subMeshCount==3,"expected the accepted CHUNK02B mesh, use SelectBroad in Edit Mode if needed.");
            Need(File.Exists(Art+"Manifest.json"),"run the CHUNK02D Blender builder first.");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Art+"Manifest.json"));
            Need(manifest!=null&&manifest.version==1&&Matches(Export,manifest.shapeSha256)&&Matches(Masks+"RockMask.png",manifest.rockSha256)&&Matches(Masks+"SnowMask.png",manifest.snowSha256)&&Matches(Palette,manifest.paletteSha256),"shape or source masks do not match baked manifest.");
            Need(manifest.softAlbedoSha256!=null&&manifest.softAlbedoSha256.Length==3&&manifest.aaAlbedoSha256!=null&&manifest.aaAlbedoSha256.Length==3,"invalid atlas manifest.");
            for(int i=0;i<3;i++)
            {
                string stem="ABC"[i]+"_Albedo";
                Need(Matches(SoftArt+stem+".png",manifest.softAlbedoSha256[i])&&Matches(Art+stem+".png",manifest.aaAlbedoSha256[i]),"atlas file mismatch: "+stem);
                var mat=review.SoftPaint(i);Need(mat&&AssetDatabase.GetAssetPath(mat)==SoftArt+stem+".mat"&&AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap"))==SoftArt+stem+".png","unexpected soft material: "+stem);
            }
            string hash=MeshHash(mesh,target);Section(s,out var e0,out var f0);
            var view=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single(t=>t.gameObject.activeInHierarchy);
            var map=view.GeographyData;string guid=AssetDatabase.AssetPathToGUID(Workbench);string mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==1&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated map.");
            var mapBefore=File.ReadAllBytes(mapPath);var meshBefore=File.ReadAllBytes(ShapeMesh);
            if(review.HasAA){Debug.Log("CHUNK02D already installed. No changes.");return;}
            var created=new List<string>();bool saved=false;
            try
            {
                var mats=new Material[3];
                for(int i=0;i<3;i++)
                {
                    string stem="ABC"[i]+"_Albedo",texPath=Art+stem+".png",matPath=Art+stem+".mat";
                    Need(!File.Exists(matPath)&&!File.Exists(matPath+".meta"),"existing derived material: "+matPath);
                    var ti=AssetImporter.GetAtPath(texPath) as TextureImporter;Need(ti!=null,"texture not imported: "+texPath);
                    ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Trilinear;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.maxTextureSize=2048;ti.anisoLevel=8;ti.SaveAndReimport();
                    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);Need(tex&&tex.width==2048&&tex.height==2048,"invalid AA atlas: "+texPath);
                    var mat=new Material(review.SoftPaint(i)){name="CHUNK02D "+stem};mat.SetTexture("_BaseMap",tex);
                    AssetDatabase.CreateAsset(mat,matPath);created.Add(matPath);mats[i]=mat;
                }
                review.ConfigureAA(mats[0],mats[1],mats[2]);EditorUtility.SetDirty(review);EditorUtility.SetDirty(mr);
                Need(mf.sharedMesh==mesh&&MeshHash(mesh,target)==hash&&meshBefore.SequenceEqual(File.ReadAllBytes(ShapeMesh)),"shape or geometry changed.");
                Section(s,out var e1,out var f1);Need(e0.SequenceEqual(e1)&&f0.SequenceEqual(f1),"exact Y78 section changed.");
                Need(view.GeographyData==map&&mapBefore.SequenceEqual(File.ReadAllBytes(mapPath)),"map asset changed.");
                EditorSceneManager.MarkSceneDirty(s);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;
                Selection.activeGameObject=target.gameObject;Debug.Log("CHUNK02D: AA paint installed. Identical B mesh SHA256 "+hash+", exact Y78 and map unchanged. F4 AA/sharp/soft/original; F5-F7 noise unchanged.");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);foreach(var p in created)Need(AssetDatabase.DeleteAsset(p),"rollback could not delete "+p);}
                    catch(Exception rollback){throw new InvalidOperationException("CHUNK02D failed: "+original+"\nRollback failed: "+rollback,original);}
                }
                throw;
            }
        }
    }
}
