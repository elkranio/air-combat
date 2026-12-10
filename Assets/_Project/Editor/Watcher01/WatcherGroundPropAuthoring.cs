using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Add a small, independent building test to the saved CRASH03 range.
    public static class WatcherGroundPropAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string Label = "DESTRUCT01 / building response yard";
        private const string Art = "Assets/_Project/Art/Environment/Infrastructure/PG02_ControlBuilding/";
        [MenuItem("Air Combat/Sandbox/Combat/Watcher building response (DESTRUCT01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("DESTRUCT01: use saved Edit Mode after successful compilation.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("DESTRUCT01: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("DESTRUCT01: existing range required.");
            var prefab = Require<GameObject>("Assets/_Project/Prefabs/Environment/PG02_ControlBuilding.prefab");
            var concrete = Require<Material>(Art+"PG02_Concrete.mat");
            var wall = Require<Material>(Art+"PG02_Wall.mat");
            var dark = Require<Material>(Art+"PG02_Dark.mat");
            var roof = Require<Material>(Art+"PG02_Roof.mat");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            WatcherDestructionEncounter encounter = null;
            Collider ground = null;
            GameObject yard = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == Label) yard = root;
                if (root.name == "HIT01 / flat practice field") ground = root.GetComponent<Collider>();
                foreach (var e in root.GetComponentsInChildren<WatcherDestructionEncounter>(true))
                {
                    if (encounter) throw new InvalidOperationException("DESTRUCT01: ambiguous encounter.");
                    encounter = e;
                }
            }
            if (!encounter || !ground) throw new InvalidOperationException("DESTRUCT01: encounter/flat ground missing.");
            if (yard)
            {
                var saved = yard.GetComponent<GroundPropReview>();
                if (!saved) throw new InvalidOperationException("DESTRUCT01: existing yard lacks its manager.");
                encounter.ConfigureGroundProps(saved,ground);
                Save(scene,yard); return;
            }
            yard = new GameObject(Label);
            SceneManager.MoveGameObjectToScene(yard,scene);
            try
            {
                // Clear dry lane, away from western forest, eastern rock/water and scale groups.
                Building(yard.transform,prefab,new Vector3(0f,0f,-190f),0f,concrete,wall,dark,roof,1);
                Building(yard.transform,prefab,new Vector3(42f,0f,-100f),28f,concrete,wall,dark,roof,2);
                Building(yard.transform,prefab,new Vector3(12f,0f,35f),-22f,concrete,wall,dark,roof,3);
                encounter.ConfigureGroundProps(yard.AddComponent<GroundPropReview>(),ground);
                Save(scene,yard);
            }
            catch
            {
                if (yard) Object.DestroyImmediate(yard);
                throw;
            }
        }
        private static T Require<T>(string path) where T:Object
        { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new InvalidOperationException("DESTRUCT01: missing " + path); return a; }
        private static void Building(Transform parent,GameObject prefab,Vector3 pos,float yaw,
            Material concrete,Material wall,Material dark,Material roof,int index)
        {
            var root = new GameObject("PG02 / test building " + index).transform;
            root.SetParent(parent,false); root.localPosition=pos; root.localRotation=Quaternion.Euler(0f,yaw,0f);
            // Only render geometry from the existing prefab, not its gameplay components.
            var intact = new GameObject("Intact").transform;
            intact.SetParent(root,false);
            CopyVisual(prefab.transform,intact);
            var ruin = new GameObject("Ruin").transform;
            ruin.SetParent(root,false);
            // PG07's approved control-building footprint and ruin language. One
            // collapsed state, shared project materials, no detached physics pieces.
            Block(ruin,"Foundation",concrete,new Vector3(0,.145f,0),new Vector3(27.57f,.29f,19.28f));
            Block(ruin,"Charred floor",dark,new Vector3(-3,.40f,-.65f),new Vector3(18.2f,.25f,14f));
            Block(ruin,"Rear wall left",wall,new Vector3(-8.5f,2.15f,-7.3f),new Vector3(7,3.7f,.9f));
            Block(ruin,"Rear wall stump",dark,new Vector3(-.2f,1.25f,-7.3f),new Vector3(5,1.9f,.9f));
            Block(ruin,"Left wall",wall,new Vector3(-12.1f,2.4f,-3.65f),new Vector3(.9f,4.2f,6.1f));
            Block(ruin,"Left broken wall",wall,new Vector3(-12,1.4f,3.2f),new Vector3(.9f,2.2f,4.8f),new Vector3(0,0,-7));
            Block(ruin,"Front wall stump",wall,new Vector3(-8.1f,1.6f,6.35f),new Vector3(6.1f,2.6f,.8f));
            Block(ruin,"Broken pier",dark,new Vector3(3.9f,1.55f,6.3f),new Vector3(1.6f,2.5f,.95f),new Vector3(0,0,12));
            Block(ruin,"Damaged annex",wall,new Vector3(9.1f,1.8f,-2.2f),new Vector3(6.7f,3f,9.7f));
            Block(ruin,"Fallen annex roof",roof,new Vector3(9.3f,3.75f,-2.5f),new Vector3(6.9f,.65f,8.9f),new Vector3(7,4,-9));
            Block(ruin,"Collapsed roof left",roof,new Vector3(-7.4f,2.65f,-2.2f),new Vector3(7.5f,.8f,8.1f),new Vector3(17,-12,19));
            Block(ruin,"Collapsed roof right",roof,new Vector3(1.6f,1.6f,2.1f),new Vector3(6.5f,.75f,5.4f),new Vector3(-10,23,-12));
            var rng = new System.Random(7402);
            for (int i=0;i<12;i++)
                Block(ruin,"Settled rubble",i%3==0?dark:wall,new Vector3(R(rng,-8.5f,5.2f),.73f,R(rng,-5.1f,5.2f)),
                    new Vector3(R(rng,1.1f,2.7f),R(rng,.45f,.9f),R(rng,1,2.4f)),
                    new Vector3(R(rng,-18,18),R(rng,0,360),R(rng,-16,16)));
            ruin.gameObject.SetActive(false);
        }
        private static void CopyVisual(Transform source,Transform parent)
        {
            var go = new GameObject(source.name); go.layer=source.gameObject.layer;
            var t=go.transform; t.SetParent(parent,false);
            t.localPosition=source.localPosition; t.localRotation=source.localRotation; t.localScale=source.localScale;
            if (source.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh &&
                source.TryGetComponent<MeshRenderer>(out var mr) && mr.enabled)
            {
                go.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
                var r=go.AddComponent<MeshRenderer>(); r.sharedMaterials=mr.sharedMaterials;
                r.shadowCastingMode=mr.shadowCastingMode; r.receiveShadows=mr.receiveShadows;
            }
            foreach (Transform child in source) if (child.gameObject.activeSelf) CopyVisual(child,t);
        }
        private static void Block(Transform parent,string name,Material material,Vector3 pos,Vector3 size,Vector3 rotation=default)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos;
            go.transform.localRotation=Quaternion.Euler(rotation); go.transform.localScale=size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        private static float R(System.Random rng,float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        private static void Save(Scene scene,GameObject yard)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("DESTRUCT01: scene save failed.");
            Selection.activeGameObject=yard;
            Debug.Log("DESTRUCT01: three PG02 buildings. RMB bomb, F9 preview, R reset.");
        }
    }
}
