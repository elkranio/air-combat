using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class Mission01ForestAuthoring
    {
        private const string Mission = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Nature = "Geography Study 02 / Decoration anchors";
        private const string Asset = "Assets/_Project/Art/Environment/Mission01_FirstSortie/M01_F_Forest.asset";
        private const string Palette = "Assets/_Project/Art/Phase01VisualLock/Materials/";
        // North-up map: move the three patrol centres south, not down in altitude.
        private const float PatrolAltitude = 78f;
        private const float PatrolSouth = 120f;
        // Exact per-material face sequences from Specimens.Extract of the locked
        // North_ridge_woodland mesh (all three of each selected specimen family).
        private static readonly int[] Pine = Pattern(12,30,18,0,0,16);
        private static readonly int[] Broadleaf = Pattern(0,0,0,20,12,16);

        [MenuItem("Air Combat/Authoring/Missions/M01 - Bake interactive forest (M01PROD04)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("M01PROD04: use saved Edit Mode after compilation/import.");
            Scene initial = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("M01PROD04: resolve unsaved edits; open one saved scene.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Mission)) throw new InvalidOperationException("M01 missing.");
            Scene scene = initial.path == Mission ? initial : EditorSceneManager.OpenScene(Mission,OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var root = roots.SingleOrDefault(r => r.name == Nature);
            if (!root || !root.activeInHierarchy || (root.transform.lossyScale-Vector3.one).sqrMagnitude > .00001f)
                throw new InvalidOperationException("M01PROD04: expected installed unit-scale F nature root.");
            var surface = roots.SelectMany(r => r.GetComponentsInChildren<MissionGroundSurface>(true)).Single();
            var encounter = roots.SelectMany(r => r.GetComponentsInChildren<Mission01ReconEncounter>(true)).Single();
            if (!surface.Data || !surface.Data.IsValid || !encounter.GetComponent<ImpactFxService>())
                throw new InvalidOperationException("M01PROD04: install PROD02/03 first.");
            using var encounterData = new SerializedObject(encounter);
            var field = encounterData.FindProperty("productionForest");
            var targetsProp = encounterData.FindProperty("targets");
            var targets = Enumerable.Range(0,targetsProp.arraySize)
                .Select(i => targetsProp.GetArrayElementAtIndex(i).objectReferenceValue as WatcherTarget).ToArray();
            if (targets.Length != 3 || targets.Any(t => !t || t.gameObject.scene != scene))
                throw new InvalidOperationException("M01PROD04: expected the three authored M01 Watchers.");
            var owners = roots.SelectMany(r => r.GetComponentsInChildren<MissionForest>(true)).ToArray();
            if (owners.Length != 0)
            {
                if (owners.Length == 1 && owners[0].gameObject == root && owners[0].Data && owners[0].Data.IsValid &&
                    field.objectReferenceValue == owners[0] && AssetDatabase.GetAssetPath(owners[0].Data) == Asset)
                {
                    var positions = PatrolPositions(targets);
                    if (MovePatrols(targets, positions))
                    {
                        if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                            throw new IOException("M01PROD04A: patrol correction save failed.");
                    }
                    LogPatrols(targets, owners[0].Data);
                    Debug.Log("M01PROD04 already installed; forest data retained. Trees: " + owners[0].TreeCount);
                    return;
                }
                throw new InvalidOperationException("M01PROD04: partial/changed installation; inspect before replacing data.");
            }
            if (field.objectReferenceValue || AssetDatabase.LoadMainAssetAtPath(Asset) || File.Exists(Asset) ||
                !AssetDatabase.IsValidFolder(Path.GetDirectoryName(Asset).Replace('\\','/')))
                throw new InvalidOperationException("M01PROD04: asset or binding already exists, or production art folder is missing.");
            var correctedPositions = PatrolPositions(targets);

            var filters = new List<MeshFilter>();
            var chunks = new List<BakedForestData.Chunk>();
            var trees = new List<BakedForestData.Tree>();
            // These are the current saved visual meshes, not a re-run of F's
            // placement RNG. Bed, erosion and authored stone roots are excluded.
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("Nature ",StringComparison.Ordinal) || !filter.transform.parent ||
                    !filter.transform.parent.name.EndsWith(" Baked nature",StringComparison.Ordinal)) continue;
                if (!filter.gameObject.activeInHierarchy || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)
                    throw new InvalidOperationException("Inactive/missing nature renderer: " + filter.name);
                var chunk = ReadChunk(filter,renderer,surface.Data,chunks.Count,trees);
                if (chunk.treeCount == 0) continue;
                filters.Add(filter); chunks.Add(chunk);
            }
            if (trees.Count < 1000 || filters.Count == 0)
                throw new InvalidOperationException("M01PROD04: unexpectedly small forest; no scene or asset changes saved.");
            var cells = new List<BakedForestData.Cell>(); var entries = new List<int>(trees.Count);
            foreach (var group in Enumerable.Range(0,trees.Count).GroupBy(i => new Vector2Int(
                BakedForestData.CellCoordinate(trees[i].root.x),BakedForestData.CellCoordinate(trees[i].root.z)))
                .OrderBy(g => g.Key.x).ThenBy(g => g.Key.y))
            {
                int start = entries.Count; entries.AddRange(group);
                cells.Add(new BakedForestData.Cell { x=group.Key.x, z=group.Key.y, start=start, count=entries.Count-start });
            }
            if (entries.Count != trees.Count || entries.Distinct().Count() != trees.Count)
                throw new InvalidOperationException("Forest cell coverage mismatch.");

            BakedForestData data = null; Material charcoal = null, scorched = null; Mesh stump = null, charred = null;
            bool createdAsset = false, saved = false;
            try
            {
                var bark = RequireMaterial("005_Bark__VISUAL02_.mat");
                var leaves = RequireMaterial("001_Pine__VISUAL02_.mat");
                charcoal = Tint(bark,"M01 forest / charcoal",new Color(.19f,.15f,.12f));
                scorched = Tint(leaves,"M01 forest / scorched foliage",new Color(.32f,.29f,.19f));
                stump = BuildRemains(true); charred = BuildRemains(false);
                data = ScriptableObject.CreateInstance<BakedForestData>(); data.name = "M01_F_Forest";
                data.SetBakedData(chunks.ToArray(),trees.ToArray(),cells.ToArray(),entries.ToArray(),charcoal,scorched,stump,charred);
                if (!data.IsValid) throw new InvalidOperationException("M01PROD04: invalid forest data.");
                AssetDatabase.CreateAsset(data,Asset); createdAsset = true;
                foreach (Object asset in new Object[]{charcoal,scorched,stump,charred}) AssetDatabase.AddObjectToAsset(asset,data);
                EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
                var owner = root.AddComponent<MissionForest>(); owner.Configure(data,filters.ToArray());
                encounter.ConfigureProductionForest(owner);
                EditorUtility.SetDirty(owner); EditorUtility.SetDirty(encounter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(encounter);
                MovePatrols(targets, correctedPositions);
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                    throw new IOException("M01PROD04: original mission save failed.");
                saved = true;
                Debug.Log($"M01PROD04: {trees.Count:N0} trees / {chunks.Count:N0} forest chunks / {cells.Count:N0} occupied cells; " +
                    $"{chunks.Sum(c=>c.faceSlots.Length):N0} validated source faces. " +
                    $"Tree height {trees.Min(t=>t.height):F2}..{trees.Max(t=>t.height):F2}; Watchers Y{PatrolAltitude:F1}. " +
                    "Saved M01 + new forest data only; F and existing mesh banks unchanged.");
                LogPatrols(targets, data);
                Selection.activeGameObject = root;
            }
            catch
            {
                if (!saved)
                {
                    // Input scene was clean; discard only our own unsaved edits.
                    try { EditorSceneManager.OpenScene(Mission,OpenSceneMode.Single); }
                    finally
                    {
                        if (createdAsset) AssetDatabase.DeleteAsset(Asset);
                        foreach (Object asset in new Object[]{data,charcoal,scorched,stump,charred})
                            if (asset && !AssetDatabase.Contains(asset)) Object.DestroyImmediate(asset);
                    }
                }
                throw;
            }
        }

        // The original M01 scene centres are (350,78,1940), (570,78,1990),
        // (800,78,1920). Accept either the original or the mistakenly lowered
        // Y76.5 position, as well as an already corrected centre. Never drift on rerun.
        private static Vector3[] PatrolPositions(WatcherTarget[] targets)
        {
            var positions = new Vector3[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                var t = targets[i];
                Vector3 original;
                switch (t.name)
                {
                    case "Recon 01": original = new Vector3(350f, PatrolAltitude, 1940f); break;
                    case "Recon 02": original = new Vector3(570f, PatrolAltitude, 1990f); break;
                    case "Recon 03": original = new Vector3(800f, PatrolAltitude, 1920f); break;
                    default: throw new InvalidOperationException("M01PROD04A: unexpected patrol name " + t.name);
                }
                Vector3 corrected = original - Vector3.forward * PatrolSouth;
                Vector3 oldMistake = original; oldMistake.y = 76.5f;
                Vector3 current = t.transform.position;
                if ((current-original).sqrMagnitude > .01f && (current-oldMistake).sqrMagnitude > .01f &&
                    (current-corrected).sqrMagnitude > .01f)
                    throw new InvalidOperationException($"M01PROD04A: custom patrol position {t.name} {current}; refusing to overwrite.");
                positions[i] = corrected;
            }
            if (targets.Select(t=>t.name).Distinct().Count()!=3)
                throw new InvalidOperationException("M01PROD04A: duplicate patrol names.");
            return positions;
        }

        private static bool MovePatrols(WatcherTarget[] targets, Vector3[] positions)
        {
            bool changed = false;
            for (int i = 0; i < targets.Length; i++)
            {
                var t = targets[i].transform;
                if ((t.position-positions[i]).sqrMagnitude < .000001f) continue;
                t.position = positions[i];
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                EditorUtility.SetDirty(t);
                changed = true;
            }
            return changed;
        }

        private static void LogPatrols(WatcherTarget[] targets, BakedForestData data)
        {
            foreach (var target in targets)
            {
                var p = target.transform.position;
                int nearby = data.Trees.Count(t =>
                {
                    float dx = t.root.x-p.x, dz = t.root.z-p.z;
                    return dx*dx+dz*dz <= 90f*90f;
                });
                Debug.Log($"M01PROD04A: {target.name} centre {p:F1}; {nearby} trees within 90 units.",target);
            }
        }

        // Editor-only quick end-to-end test: consume a real live Watcher via
        // its normal lethal-damage/fall path near the player's closest tree.
        // The debug drop is not an exact landing guarantee; use R afterwards.
        public static void TestForestCrash()
        {
            var scene = SceneManager.GetActiveScene();
            if (!EditorApplication.isPlaying || scene.path != Mission)
                throw new InvalidOperationException("M01PROD04A: start actual M01 Play Mode and take off first.");
            var roots = scene.GetRootGameObjects();
            var encounter = roots.SelectMany(r=>r.GetComponentsInChildren<Mission01ReconEncounter>()).Single();
            var forest = roots.SelectMany(r=>r.GetComponentsInChildren<MissionForest>()).Single();
            if (!encounter.InFlight || !forest.Data || !forest.Data.IsValid)
                throw new InvalidOperationException("M01PROD04A: flight and installed forest required.");
            using var serialized = new SerializedObject(encounter);
            var player = serialized.FindProperty("player").objectReferenceValue as FlightController;
            if (!player) throw new InvalidOperationException("M01PROD04A: missing player.");
            Vector3 p = player.transform.position;
            int best = -1; float distance = 80f*80f;
            for (int i=0;i<forest.Data.Trees.Length;i++)
            {
                var root = forest.Data.Trees[i].root;
                float dx = p.x-root.x, dz = p.z-root.z, d = dx*dx+dz*dz;
                if (d<distance) { best=i; distance=d; }
            }
            if (best<0) throw new InvalidOperationException("M01PROD04A: fly within 80 units of woodland first.");
            var method = typeof(WatcherTarget).GetMethod("DropForTerrainReview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (method==null) throw new InvalidOperationException("M01PROD04A: missing existing terrain drop test.");
            var targets = serialized.FindProperty("targets");
            for (int i=0;i<targets.arraySize;i++)
            {
                var target=targets.GetArrayElementAtIndex(i).objectReferenceValue as WatcherTarget;
                if (!target || !target.IsAlive) continue;
                Vector3 site=forest.Data.Trees[best].root;
                if ((bool)method.Invoke(target,new object[]{site,player.transform.forward,false}))
                { Debug.Log($"M01PROD04A: actual Watcher drop near {site:F1}; observe forest, then R.",target); return; }
            }
            throw new InvalidOperationException("M01PROD04A: no live configured Watcher available; retry R.");
        }

        public static void ForestStatus()
        {
            var scene=SceneManager.GetActiveScene();
            if (!EditorApplication.isPlaying || scene.path!=Mission)
                throw new InvalidOperationException("M01PROD04A: use actual M01 Play Mode.");
            var forest=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MissionForest>()).Single();
            Debug.Log($"M01PROD04A: {forest.TreeCount} trees, {forest.DestroyedCount} destroyed, " +
                $"{forest.BurningCount} burning, {forest.ModifiedChunkCount} modified chunks.",forest);
        }

        private static BakedForestData.Chunk ReadChunk(MeshFilter filter, MeshRenderer renderer,
            BakedGroundSurface ground, int chunkIndex, List<BakedForestData.Tree> trees)
        {
            Mesh mesh = filter.sharedMesh; var materials = renderer.sharedMaterials;
            if (!mesh || !mesh.isReadable || !EditorUtility.IsPersistent(mesh) || mesh.vertexCount % 3 != 0 ||
                mesh.subMeshCount != materials.Length || materials.Length == 0 || materials.Length > 30)
                throw new InvalidOperationException("Unexpected F nature mesh: " + filter.name);
            var ids = materials.Select(MaterialId).ToArray();
            var slots = new byte[mesh.vertexCount/3];
            for (int i=0;i<slots.Length;i++) slots[i]=byte.MaxValue;
            for (int s=0;s<mesh.subMeshCount;s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles) throw new InvalidOperationException("Nontriangle nature mesh.");
                var indices = mesh.GetTriangles(s);
                if (indices.Length%3 != 0) throw new InvalidOperationException("Malformed nature index buffer.");
                for (int i=0;i<indices.Length;i+=3)
                {
                    int a = indices[i]; int face = a/3;
                    // Buffer.Add always writes three fresh vertices in this order.
                    if (a<0 || a%3!=0 || face>=slots.Length || indices[i+1]!=a+1 || indices[i+2]!=a+2 || slots[face]!=byte.MaxValue)
                        throw new InvalidOperationException("Nature faces are no longer in F specimen order: " + filter.name);
                    slots[face]=(byte)s;
                }
            }
            if (slots.Any(s=>s==byte.MaxValue)) throw new InvalidOperationException("Unowned nature face: " + filter.name);
            int first = trees.Count, barkSlot = Array.IndexOf(ids,5);
            var vertices = mesh.vertices;
            var tr = filter.transform;
            for (int f=0;f<slots.Length;)
            {
                int id = ids[slots[f]];
                if (id >= 26 && id <= 29) { f++; continue; } // shrubs/stone untouched
                int[] pattern = id==0 ? Pine : id==3 ? Broadleaf : null;
                if (pattern == null || barkSlot < 0 || f+pattern.Length>slots.Length)
                    throw new InvalidOperationException($"Unknown F specimen at {filter.name}, face {f}, material {id}.");
                for (int n=0;n<pattern.Length;n++)
                    if (ids[slots[f+n]] != pattern[n])
                        throw new InvalidOperationException($"F specimen signature mismatch at {filter.name}, face {f+n}; no destructive guessing.");
                Bounds crown = BoundsOf(vertices,tr,f,pattern.Length-16);
                Bounds bark = BoundsOf(vertices,tr,f+pattern.Length-16,16);
                Vector3 p = new Vector3(bark.center.x,bark.min.y,bark.center.z);
                if (!ground.TrySample(p,out float y,out _,out _) || Mathf.Abs(p.y-(y-.22f))>2f)
                    throw new InvalidOperationException($"Forest root does not match F ground: {filter.name} / {p}.");
                p.y = y-.22f;
                float height = Mathf.Max(crown.max.y,bark.max.y)-p.y;
                float radius = Mathf.Max(bark.extents.x,bark.extents.z);
                if (!(height>.5f && height<50f && radius>.025f && radius<3f))
                    throw new InvalidOperationException($"Invalid tree bounds at {filter.name} / {p}: {height}, {radius}.");
                trees.Add(new BakedForestData.Tree { chunk=chunkIndex, firstFace=f, faceCount=pattern.Length,
                    root=p, height=height, radius=radius,
                    firePoint=crown.center+new Vector3(crown.extents.x*.55f,crown.extents.y*.40f,-crown.extents.z*.40f),
                    smokePoint=crown.center+Vector3.up*(crown.extents.y*.80f) });
                f+=pattern.Length;
            }
            return new BakedForestData.Chunk { source=mesh, faceSlots=slots, firstTree=first, treeCount=trees.Count-first,
                materialCount=materials.Length, barkSlot=barkSlot };
        }

        private static Bounds BoundsOf(Vector3[] vertices,Transform tr,int face,int count)
        {
            Bounds result = new Bounds(tr.TransformPoint(vertices[face*3]),Vector3.zero);
            for (int i=face*3+1;i<(face+count)*3;i++) result.Encapsulate(tr.TransformPoint(vertices[i]));
            return result;
        }
        private static int[] Pattern(params int[] counts) => counts.SelectMany((n,i)=>Enumerable.Repeat(i,n)).ToArray();
        private static int MaterialId(Material material)
        {
            if (!material) throw new InvalidOperationException("Missing F nature material.");
            string path=AssetDatabase.GetAssetPath(material), name=Path.GetFileName(path);
            if (!path.StartsWith(Palette,StringComparison.Ordinal) || name.Length<3 || !int.TryParse(name.Substring(0,3),out int id) ||
                !(id>=0 && id<=5 || id>=26 && id<=29))
                throw new InvalidOperationException("Unexpected F nature material: " + path);
            return id;
        }
        private static Material RequireMaterial(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Palette+name);
            if (!material) throw new InvalidOperationException("Missing material: " + name);
            return material;
        }
        private static Material Tint(Material source,string name,Color color)
        {
            var material = new Material(source){name=name};
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
            if (material.HasProperty("_Color")) material.SetColor("_Color",color);
            return material;
        }

        // Two shared, opaque faceted silhouettes. XZ uses the measured trunk
        // radius, Y the measured tree height; no per-tree generated geometry.
        private static Mesh BuildRemains(bool shortStem)
        {
            var vertices = new List<Vector3>(256);
            if (shortStem)
                Tube(vertices,Vector3.zero,new Vector3(.10f,1f,0f),.90f,.65f,3f);
            else
            {
                Tube(vertices,Vector3.zero,new Vector3(.16f,.60f,-.08f),.90f,.50f,12f);
                Tube(vertices,new Vector3(.16f,.60f,-.08f),new Vector3(.32f,1f,.10f),.52f,.12f,12f);
                Tube(vertices,new Vector3(.15f,.55f,-.08f),new Vector3(3.6f,.74f,.85f),.38f,.06f,12f);
                Tube(vertices,new Vector3(.22f,.69f,-.02f),new Vector3(-2.8f,.90f,1.3f),.30f,.045f,12f);
                Tube(vertices,new Vector3(.18f,.61f,-.08f),new Vector3(.2f,.79f,-3.3f),.30f,.045f,12f);
            }
            var mesh = new Mesh{name=shortStem?"M01 forest / stump mesh":"M01 forest / charred tree mesh"};
            mesh.SetVertices(vertices); mesh.SetTriangles(Enumerable.Range(0,vertices.Count).ToArray(),0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        private static void Tube(List<Vector3> v,Vector3 start,Vector3 end,float r0,float r1,float aspect)
        {
            Vector3 a=new Vector3(start.x,start.y*aspect,start.z), b=new Vector3(end.x,end.y*aspect,end.z);
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;
            Vector3 w=Vector3.Cross(axis,u);
            Vector3 Local(Vector3 p)=>new Vector3(p.x,p.y/aspect,p.z);
            void Triangle(Vector3 p,Vector3 q,Vector3 r){v.Add(Local(p));v.Add(Local(q));v.Add(Local(r));}
            const int sides=5;
            for(int i=0;i<sides;i++)
            {
                float t=2f*Mathf.PI*i/sides, n=2f*Mathf.PI*(i+1)/sides;
                Vector3 d=u*Mathf.Cos(t)+w*Mathf.Sin(t), e=u*Mathf.Cos(n)+w*Mathf.Sin(n);
                Vector3 p=a+d*r0,q=a+e*r0,r=b+e*r1,s=b+d*r1;
                Triangle(p,q,r); Triangle(p,r,s); Triangle(a,q,p); Triangle(b,s,r);
            }
        }
    }
}
