using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirCombat
{
    // Explicit, isolated review terrain. No changes to the existing flat field,
    // woodland, water/rock patches, buildings or mission assets.
    public static class WatcherCrashTerrainAuthoring
    {
        private const string ScenePath="Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string MeshPath="Assets/_Project/ArtLab/Generated/CRASH_Terrain01.asset";
        private const string Label="TERRAIN01 / slope review";
        private static readonly Vector4 RockArea=new Vector4(158f,262f,375f,485f);
        [MenuItem("Air Combat/Sandbox/Combat/Watcher terrain crash (TERRAIN01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("TERRAIN01: use saved Edit Mode after compilation.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("TERRAIN01: save dirty scenes first.");
            var grass=Require<Material>("Assets/_Project/Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            var stone=Require<Material>("Assets/_Project/Art/Environment/Mission02_ConvoyInterdiction/M02_RockTop.mat");
            Require<SceneAsset>(ScenePath);
            var scene=SceneManager.GetActiveScene();
            if (scene.path!=ScenePath) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            WatcherDestructionEncounter encounter=null;
            GameObject root=null;
            foreach (var obj in scene.GetRootGameObjects())
            {
                if (obj.name==Label) root=obj;
                foreach (var e in obj.GetComponentsInChildren<WatcherDestructionEncounter>(true))
                {
                    if (encounter) throw new InvalidOperationException("TERRAIN01: ambiguous encounter.");
                    encounter=e;
                }
            }
            if (!encounter) throw new InvalidOperationException("TERRAIN01: encounter missing.");
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (!mesh)
            {
                mesh=Build(); AssetDatabase.CreateAsset(mesh,MeshPath); AssetDatabase.SaveAssets();
            }
            if (!mesh.isReadable || mesh.subMeshCount!=2) throw new InvalidOperationException("TERRAIN01: unexpected cached mesh.");
            bool created=!root;
            if (created) { root=new GameObject(Label); SceneManager.MoveGameObjectToScene(root,scene); }
            try
            {
                var filter=root.GetComponent<MeshFilter>(); if (!filter) filter=root.AddComponent<MeshFilter>();
                var renderer=root.GetComponent<MeshRenderer>(); if (!renderer) renderer=root.AddComponent<MeshRenderer>();
                var collider=root.GetComponent<MeshCollider>(); if (!collider) collider=root.AddComponent<MeshCollider>();
                root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity); root.transform.localScale=Vector3.one;
                filter.sharedMesh=mesh; renderer.sharedMaterials=new[]{grass,stone}; collider.sharedMesh=mesh;
                encounter.ConfigureCrashTerrain(filter,collider,RockArea);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("TERRAIN01: save failed.");
                Selection.activeGameObject=root;
                Debug.Log("TERRAIN01: 15/30/50 degree ramps and rock hill, west-to-east at Z=430. F10 drop / Shift+F10 wing loss / R reset.");
            }
            catch { if (created && root) Object.DestroyImmediate(root); throw; }
        }
        private static T Require<T>(string path) where T:Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new InvalidOperationException("TERRAIN01: missing "+path); return a; }
        private static Mesh Build()
        {
            var v=new List<Vector3>(); var grass=new List<int>(); var rock=new List<int>();
            float[] xs={-52f,-40f,40f,52f}, zs={-55f,-35f,-12f,12f,35f,55f};
            for (int i=0;i<3;i++)
            {
                float angle=i==0?15f:i==1?30f:50f;
                float high=2f+24f*Mathf.Tan(angle*Mathf.Deg2Rad);
                float[] h={0f,0f,2f,high,high,0f};
                var points=new Vector3[xs.Length,zs.Length];
                for (int x=0;x<xs.Length;x++) for (int z=0;z<zs.Length;z++)
                    points[x,z]=new Vector3(-210f+i*140f+xs[x],.04f+(x==0||x==xs.Length-1?0f:h[z]),430f+zs[z]);
                Grid(v,grass,points);
            }
            var hill=new Vector3[7,7];
            for (int x=0;x<7;x++) for (int z=0;z<7;z++)
            {
                float a=(x-3)/3f,b=(z-3)/3f;
                float h=(x==0||x==6||z==0||z==6)?0f:
                    Mathf.Max(0f,1f-Mathf.Sqrt(a*a+b*b)*.92f)*(26f+5f*Mathf.Sin(x*2.7f+z*1.9f));
                hill[x,z]=new Vector3(210f+a*52f,.04f+h,430f+b*55f);
            }
            Grid(v,rock,hill);
            var mesh=new Mesh {name="TERRAIN01 / explicit faceted slopes",vertices=v.ToArray()};
            mesh.subMeshCount=2; mesh.SetTriangles(grass,0); mesh.SetTriangles(rock,1);
            var uv=new Vector2[v.Count]; for (int i=0;i<v.Count;i++) uv[i]=new Vector2(v[i].x,v[i].z)*.05f;
            mesh.uv=uv; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        private static void Grid(List<Vector3> v,List<int> indices,Vector3[,] p)
        {
            for (int x=0;x<p.GetLength(0)-1;x++) for (int z=0;z<p.GetLength(1)-1;z++)
            {
                Vector3 a=p[x,z],b=p[x+1,z],c=p[x,z+1],d=p[x+1,z+1];
                Face(v,indices,a,c,b); Face(v,indices,b,c,d);
            }
        }
        private static void Face(List<Vector3> v,List<int> indices,Vector3 a,Vector3 b,Vector3 c)
        { int i=v.Count; v.Add(a);v.Add(b);v.Add(c); indices.Add(i);indices.Add(i+1);indices.Add(i+2); }
    }
}
