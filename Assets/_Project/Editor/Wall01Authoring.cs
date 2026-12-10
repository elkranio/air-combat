using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // WALL01: assembly only. Every rock remains an instance of the real M01
    // CL06 kit. No new mesh, material, imported model or terrain generator.
    public static class Wall01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string Destination = Root + "Scenes/Sandboxes/Wall01ChunkMassifSandbox.unity";
        private const string CliffPath = Root + "Prefabs/Environment/Cliffs/CL06_";
        private static readonly string[] Names = { "A_Bastion", "B_Pillar", "C_Fracture", "D_Buttress", "E_Crown" };
        // Confirmed against the actual prefab instances in M01's CL06 layout v3.
        private static readonly string[] Guids = {
            "431ae5e7d4f8c1744ab38da14fc27ba5", "c5c0e8dc39aecaf49bb849f5e2debbf4",
            "fa91bc683e2c2b741860c16bb371d93e", "3fdaa3dbe03c0aa4ab2497b86073e20d",
            "ad9b9d933f0cb6d41a8bc012112939f4"
        };
        private readonly struct Piece
        {
            public readonly int Kind;
            public readonly Vector3 Scale;
            public readonly Quaternion Rotation;
            public Piece(int kind, float sx, float sy, float sz, float qy, float qw)
            { Kind = kind; Scale = new Vector3(sx,sy,sz); Rotation = new Quaternion(0,qy,0,qw); }
        }
        // Saved M01 outer-wall instances 001–009: exact authored scale and yaw.
        // Positions are moved into a standalone horizontal composition.
        private static readonly Piece[] Edge = {
            new Piece(3,1.086f,1.06f,1.123f,-.9703801f,.24158321f),
            new Piece(0,1.062f,.94f,1.056f,-.68886083f,.7248936f),
            new Piece(3,1.147f,1.06f,1.062f,-.45562258f,.8901731f),
            new Piece(0,1.106f,1.06f,1.088f,.93411106f,.35698256f),
            new Piece(2,1.083f,.98f,1.07f,.16788723f,.9858062f),
            new Piece(4,1.081f,1.02f,1.151f,.5641748f,.82565546f),
            new Piece(2,1.063f,1.02f,1.152f,-.38534245f,.92277366f),
            new Piece(1,1.117f,.98f,1.066f,-.8839697f,.46754423f),
            new Piece(2,1.03f,.94f,1.075f,.38727424f,.9219646f)
        };
        // M01 plateau instances 099–105: larger footprint, similar heights.
        private static readonly Piece[] Fill = {
            new Piece(2,1.403f,1.06f,1.389f,-.9439739f,.33002013f),
            new Piece(3,1.414f,1.02f,1.473f,.9002428f,.4353882f),
            new Piece(1,1.365f,.94f,1.353f,-.12723772f,.99187225f),
            new Piece(3,1.337f,1.06f,1.448f,.9010391f,.43373778f),
            new Piece(2,1.411f,1.02f,1.437f,-.9797329f,.20030858f),
            new Piece(2,1.463f,.98f,1.416f,.95535576f,.29545793f),
            new Piece(2,1.462f,1.06f,1.458f,-.10539631f,.9944303f)
        };

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("WALL01: missing " + path);
            return asset;
        }
        private static GameObject[] LoadKit()
        {
            return Names.Select((name,i) => {
                string path = CliffPath + name + ".prefab";
                if (AssetDatabase.AssetPathToGUID(path) != Guids[i])
                    throw new InvalidOperationException("WALL01: M01 cliff identity changed: " + path);
                var prefab = Require<GameObject>(path);
                var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                if (filters.Length != 1 || !filters[0].sharedMesh || !filters[0].GetComponent<MeshRenderer>() ||
                    !prefab.GetComponent<RadarTerrainObstacle>())
                    throw new InvalidOperationException("WALL01: unexpected cliff structure: " + path);
                return prefab;
            }).ToArray();
        }
        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false);
            return go.transform;
        }
        private static void Add(Scene scene, Transform parent, GameObject[] kit, Piece piece, int index,
            Vector3 position, bool reverse)
        {
            var chunk = (GameObject)PrefabUtility.InstantiatePrefab(kit[piece.Kind],scene);
            if (!chunk) throw new InvalidOperationException("WALL01: cliff instantiation failed.");
            chunk.name = $"{index+1:00} / CL06_{Names[piece.Kind]}";
            var t = chunk.transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            t.localRotation = (reverse ? Quaternion.Euler(0,180,0) : Quaternion.identity) * piece.Rotation;
            t.localScale = piece.Scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(chunk);
        }
        private static GameObject Assemble(Scene scene, GameObject[] kit)
        {
            var root = new GameObject("WALL01 - CL06 rectangular massif (rotate this root)");
            var front = Group(root.transform,"01 Front cliff / south");
            var middle = Group(root.transform,"02 Plateau fill / provisional");
            var rear = Group(root.transform,"03 Rear cliff / north");
            // Native M01 edge pitch ~71.8. The ends are tucked in a little by
            // placement only; no chamfer or mesh editing in this first atom.
            for (int i=0; i<Edge.Length; i++)
            {
                float x=(4-i)*72f;
                bool end=i==0 || i==Edge.Length-1;
                if (end) x-=Mathf.Sign(x)*9f;
                float tuck=end?12f:0f;
                float jitter = (i%3-1)*3f;
                Add(scene,front,kit,Edge[i],i,new Vector3(x,0,-76f+tuck+jitter),false);
                Add(scene,rear,kit,Edge[(i+4)%Edge.Length],i,new Vector3(x,0,76f-tuck-jitter),true);
            }
            for (int i=0; i<Fill.Length; i++)
                Add(scene,middle,kit,Fill[i],i,new Vector3((i-3)*90f,0,(i%3-1)*5f),false);
            return root;
        }
        private static Bounds Measure(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length != 25 || root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length != 25)
                throw new InvalidOperationException("WALL01: expected 25 independent CL06 pieces.");
            Bounds box=renderers[0].bounds;
            foreach(var r in renderers)
            {
                if (!r.enabled || r.sharedMaterials.Any(m=>!m)) throw new InvalidOperationException("WALL01: invalid renderer.");
                box.Encapsulate(r.bounds);
            }
            if (box.size.x < 500f || box.size.z < 100f || box.max.y <= 78f || box.size.x <= box.size.z)
                throw new InvalidOperationException($"WALL01: unexpected massif bounds {box.size}; inspect native kit scale.");
            return box;
        }

        [MenuItem("Air Combat/Authoring/Rocks/WALL01 - CL06 chunk massif")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException($"WALL01: clean saved Edit Mode required. Playing={EditorApplication.isPlayingOrWillChangePlaymode}, Compiling={EditorApplication.isCompiling}, Updating={EditorApplication.isUpdating}, SceneCount={SceneManager.sceneCount}, Valid={initial.IsValid()}, Loaded={initial.isLoaded}, Dirty={initial.isDirty}, Path={initial.path}");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            { EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single); return; }
            if(File.Exists(Destination)||File.Exists(Destination+".meta"))
                throw new InvalidOperationException("WALL01: partial output exists; inspect first.");
            Require<SceneAsset>(Source); LoadKit();
            string previous=initial.path; Scene scene=default; bool copied=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination)) throw new InvalidOperationException("WALL01: template copy failed.");
                copied=true; scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("WALL01: destination not active.");
                var roots=scene.GetRootGameObjects();
                var oldEncounter=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var session=oldEncounter.GetComponent<FlightSession>();
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var rig=roots.Select(r=>r.GetComponent<CombatCameraRig>()).Single(r=>r);
                var hud=roots.Select(r=>r.GetComponent<CombatHud>()).Single(r=>r);
                var oldInner=roots.Single(r=>r.name=="Inner ridge");
                var oldOuter=roots.Single(r=>r.name=="Outer ridge");
                var oldGuide=roots.Single(r=>r.name=="Optional flight-plane guide (G)");
                var floor=roots.Single(r=>r.name=="Isolated Locked meadow");
                if(!session||!player||!rig||!hud||!RenderSettings.sun||!floor.GetComponent<MeshRenderer>()||
                    !oldInner.GetComponent<RadarTerrainObstacle>()||!oldOuter.GetComponent<RadarTerrainObstacle>())
                    throw new InvalidOperationException("WALL01: unexpected flight template.");
                // Reacquire assets after the scene switch; keep existing native prefabs read-only.
                var massif=Assemble(scene,LoadKit());
                Bounds box=Measure(massif);
                Object.DestroyImmediate(oldInner); Object.DestroyImmediate(oldOuter);
                Object.DestroyImmediate(oldGuide); Object.DestroyImmediate(oldEncounter);
                session.gameObject.name="WALL01 flight session";
                session.gameObject.AddComponent<Wall01Flight>();
                // Eastbound, south of the actual measured front, so the fixed
                // north-looking game camera sees the rock on the upper side.
                Vector3 start=new Vector3(box.min.x-35f,78f,box.min.z-55f);
                player.transform.SetPositionAndRotation(start,Quaternion.LookRotation(Vector3.right,Vector3.up));
                rig.transform.position=start+Vector3.up*244f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,2000f);
                session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                EditorUtility.SetDirty(session);
                if(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()!=25)
                    throw new InvalidOperationException("WALL01: unexpected remaining obstacle count.");
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("WALL01: save failed.");
                saved=true; Selection.activeGameObject=massif;
                Debug.Log($"WALL01: 25 original CL06 prefabs, measured bounds {box.size}. Play eastbound along the south face; R retry. Rotate the selected root in Edit Mode. No geometry changes.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)
                        EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied) AssetDatabase.DeleteAsset(Destination);
                }
                throw;
            }
        }
    }
}
