using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Idempotent sandbox-only forest yard. Reuse the project's existing low-poly art.
    public static class WatcherCrashForestAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string Label = "CRASH02 / forest response yard";
        private const string Art = "Assets/_Project/ArtLab/Generated/";
        [MenuItem("Air Combat/Sandbox/Combat/Watcher forest response (CRASH02)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("CRASH02: use saved Edit Mode after successful compilation.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("CRASH02: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("CRASH02: install the existing Watcher range first.");
            Mesh crown = Require<Mesh>(Art+"TreeCrown.asset");
            Material bark = Require<Material>(Art+"Bark.mat");
            var leaves = new[] {Require<Material>(Art+"Foliage_0.mat"),Require<Material>(Art+"Foliage_1.mat"),Require<Material>(Art+"Foliage_2.mat")};
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            WatcherDestructionEncounter encounter=null;
            GameObject existing=null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name==Label) existing=root;
                foreach (var e in root.GetComponentsInChildren<WatcherDestructionEncounter>(true))
                {
                    if (encounter) throw new InvalidOperationException("CRASH02: ambiguous encounter.");
                    encounter=e;
                }
            }
            if (!encounter) throw new InvalidOperationException("CRASH02: encounter missing.");
            if (existing)
            {
                var saved=existing.GetComponent<CrashForestReview>();
                if (!saved) throw new InvalidOperationException("CRASH02: existing yard lacks its manager.");
                UpgradeExistingForest(existing.transform);
                encounter.ConfigureForest(saved);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("CRASH02: save failed.");
                Selection.activeGameObject=existing;
                Debug.Log("CRASH02B: existing forest rebound and upgraded with charred-tree silhouettes."); return;
            }
            var yard = new GameObject(Label);
            SceneManager.MoveGameObjectToScene(yard,scene);
            try
            {
                var rng = new System.Random(7219);
                // West / Watcher 02 patrol. Broad irregular woodland; east and
                // south lanes remain available for CRASH01 open-ground comparison.
                Vector3 center=new Vector3(-105f,0f,-65f);
                Vector3 scaleGroup=new Vector3(-105f,0f,18f);
                int count=0;
                for (int x=-10;x<=10;x++) for (int z=-8;z<=8;z++)
                {
                    float nx=x/10.5f,nz=z/8.5f;
                    if (nx*nx+nz*nz>1.10f || rng.NextDouble()<.10) continue;
                    Vector3 p=center+new Vector3(x*10f+Range(rng,-2.5f,2.5f),0f,z*10f+Range(rng,-2.5f,2.5f));
                    if ((p-scaleGroup).sqrMagnitude<29f*29f) continue;
                    float height=Range(rng,7f,11f);
                    Tree(yard.transform,p,height,Range(rng,0f,360f),crown,bark,leaves[rng.Next(leaves.Length)],++count);
                }
                var forest=yard.AddComponent<CrashForestReview>();
                encounter.ConfigureForest(forest);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("CRASH02: save failed.");
                Selection.activeGameObject=yard;
                Debug.Log("CRASH02B: "+count+" trees installed. Burned trees now remain as charred silhouettes instead of disappearing into stumps.");
            }
            catch
            {
                if (yard) Object.DestroyImmediate(yard);
                throw;
            }
        }
        private static float Range(System.Random rng,float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        private static T Require<T>(string path) where T:Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new InvalidOperationException("CRASH02: missing "+path); return a; }
        private static void UpgradeExistingForest(Transform yard)
        {
            foreach (Transform root in yard)
            {
                var trunk = root.Find("Trunk");
                if (!trunk || !trunk.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial) continue;
                if (!root.Find("BurntBranches")) BurntBranches(root, EstimateHeight(trunk), renderer.sharedMaterial);
            }
        }
        private static float EstimateHeight(Transform trunk)
        {
            return Mathf.Max(1f, trunk.localScale.y / .22f);
        }
        private static void Tree(Transform parent,Vector3 position,float height,float yaw,Mesh mesh,Material bark,Material leaf,int index)
        {
            var root=new GameObject("Tree "+index.ToString("000")).transform;
            root.SetParent(parent,false); root.localPosition=position; root.localRotation=Quaternion.Euler(0f,yaw,0f);
            var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name="Trunk"; trunk.transform.SetParent(root,false);
            trunk.transform.localPosition=Vector3.up*(height*.22f);
            trunk.transform.localScale=new Vector3(height*.085f,height*.22f,height*.085f);
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.GetComponent<MeshRenderer>().sharedMaterial=bark;
            var canopy=new GameObject("Crown"); canopy.transform.SetParent(root,false);
            canopy.AddComponent<MeshFilter>().sharedMesh=mesh;
            canopy.AddComponent<MeshRenderer>().sharedMaterial=leaf;
            Bounds b=mesh.bounds;
            Vector3 scale=new Vector3(height*.64f/Mathf.Max(.01f,b.size.x),height*.74f/Mathf.Max(.01f,b.size.y),height*.64f/Mathf.Max(.01f,b.size.z));
            canopy.transform.localScale=scale;
            canopy.transform.localPosition=Vector3.up*(height*.63f)-Vector3.Scale(b.center,scale);
            BurntBranches(root,height,bark);
        }
        private static void BurntBranches(Transform root,float height,Material bark)
        {
            var group = new GameObject("BurntBranches").transform;
            group.SetParent(root,false);
            // The original cylinder ends at 0.44h. Overlap the new central stem
            // with it, then attach every branch to that stem (no floating pieces).
            Branch(group,height,new Vector3(0f,.40f,0f),new Vector3(0f,.89f,0f),.048f,bark,"Snag");
            Branch(group,height,new Vector3(0f,.54f,0f),new Vector3(-.22f,.73f,.045f),.027f,bark,"Branch A");
            Branch(group,height,new Vector3(0f,.62f,0f),new Vector3(.20f,.83f,.075f),.023f,bark,"Branch B");
            Branch(group,height,new Vector3(0f,.49f,0f),new Vector3(.035f,.67f,-.21f),.022f,bark,"Branch C");
            group.gameObject.SetActive(false);
        }
        private static void Branch(Transform parent,float height,Vector3 from,Vector3 to,float width,Material bark,string label)
        {
            var branch=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            branch.name=label; branch.transform.SetParent(parent,false);
            Vector3 axis=to-from;
            branch.transform.localPosition=(from+to)*(height*.5f);
            branch.transform.localRotation=Quaternion.FromToRotation(Vector3.up,axis);
            branch.transform.localScale=new Vector3(height*width,height*axis.magnitude*.5f,height*width);
            Object.DestroyImmediate(branch.GetComponent<Collider>());
            branch.GetComponent<MeshRenderer>().sharedMaterial=bark;
        }
    }
}
