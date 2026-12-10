using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace AirCombat
{
    // Production consumer of the same crash event as the sandbox. Healthy
    // trees remain in the saved static chunks; only damaged chunks get a clone.
    // No runtime mesh reads/index bake, per-tree Update, or tree colliders.
    [DisallowMultipleComponent]
    public sealed class MissionForest : MonoBehaviour, IGroundImpactResponse
    {
        [SerializeField] private BakedForestData data;
        [SerializeField] private MeshFilter[] filters;
        private const int MaxBurning = 6;
        private enum State : byte { Healthy, Burning, Shattered, Charred }
        private struct Fire { public int index; public float remaining, smokeDebt, fireDebt; }
        private struct Candidate { public int index; public float distance; }
        private sealed class ChangedChunk
        {
            internal Mesh mesh;
            internal MeshRenderer renderer;
            internal Material[] original, modified;
            internal List<int>[] indices;
        }
        private static readonly ProfilerMarker ImpactMarker = new ProfilerMarker("AirCombat.Forest.Impact");
        private static readonly ProfilerMarker RebuildMarker = new ProfilerMarker("AirCombat.Forest.RebuildDirty");
        private State[] states;
        private ChangedChunk[] changed;
        private bool[] dirty;
        private readonly List<int> touched = new List<int>(16), pending = new List<int>(8);
        private readonly List<Fire> burning = new List<Fire>(MaxBurning);
        private readonly List<Candidate> candidates = new List<Candidate>(64);
        private readonly List<GameObject> remains = new List<GameObject>(32);
        private DamageTrailPool fx;
        public BakedForestData Data => data;
        public int TreeCount => data ? data.Trees?.Length ?? 0 : 0;
        public int DestroyedCount { get; private set; }
        public int BurningCount => burning.Count;
        public int ModifiedChunkCount => touched.Count;
#if UNITY_EDITOR
        public void Configure(BakedForestData baked, MeshFilter[] bound) { data = baked; filters = bound; }
#endif

        internal bool Initialize(DamageTrailPool effects)
        {
            if (states != null) return true;
            if (!data || !data.IsValid || filters == null || filters.Length != data.Chunks.Length ||
                effects == null || !effects.HasCrashFx) return false;
            var materials = new List<Material>(12);
            for (int i = 0; i < filters.Length; i++)
            {
                var f = filters[i]; var chunk = data.Chunks[i];
                if (!f || f.gameObject.scene != gameObject.scene || chunk == null || !chunk.source ||
                    f.sharedMesh != chunk.source || chunk.faceSlots == null ||
                    chunk.faceSlots.Length * 3 != chunk.source.vertexCount ||
                    chunk.materialCount != chunk.source.subMeshCount ||
                    !f.TryGetComponent<MeshRenderer>(out var r)) return false;
                materials.Clear(); r.GetSharedMaterials(materials);
                if (materials.Count != chunk.materialCount) return false;
            }
            fx = effects;
            states = new State[data.Trees.Length];
            changed = new ChangedChunk[filters.Length]; dirty = new bool[filters.Length];
            return true;
        }

        void IGroundImpactResponse.React(GroundImpactEvent impact) => React(impact);
        internal void React(GroundImpactEvent impact)
        {
            if (states == null || impact.Radius <= 0f || !isActiveAndEnabled) return;
            using (ImpactMarker.Auto())
            {
                candidates.Clear();
                Vector3 p = impact.Position;
                float inner2 = impact.CoreRadius * impact.CoreRadius, outer2 = impact.Radius * impact.Radius;
                int x0 = BakedForestData.CellCoordinate(p.x-impact.Radius), x1 = BakedForestData.CellCoordinate(p.x+impact.Radius);
                int z0 = BakedForestData.CellCoordinate(p.z-impact.Radius), z1 = BakedForestData.CellCoordinate(p.z+impact.Radius);
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                {
                    if (!data.TryCell(x,z,out var cell)) continue;
                    for (int e = cell.start; e < cell.start+cell.count; e++)
                    {
                        int index = data.Entry(e);
                        State state = states[index];
                        if (state == State.Shattered || state == State.Charred) continue;
                        Vector3 root = data.Trees[index].root;
                        float dx = root.x-p.x, dz = root.z-p.z, distance = dx*dx+dz*dz;
                        if (distance <= inner2)
                        {
                            if (state == State.Burning) RemoveFire(index);
                            DestroyTree(index, true);
                        }
                        else if (distance <= outer2 && state == State.Healthy)
                            candidates.Add(new Candidate { index = index, distance = distance });
                    }
                }
                // Same bounded CRASH02 policy: nearest ring trees, no propagation.
                int limit = Mathf.Min(MaxBurning-burning.Count,impact.Strength >= .75f ? 4 : 2);
                for (int n = 0; n < limit && candidates.Count > 0; n++)
                {
                    int best = 0;
                    for (int i = 1; i < candidates.Count; i++)
                        if (candidates[i].distance < candidates[best].distance ||
                            (candidates[i].distance == candidates[best].distance && candidates[i].index < candidates[best].index)) best = i;
                    int index = candidates[best].index, last = candidates.Count-1;
                    candidates[best] = candidates[last]; candidates.RemoveAt(last);
                    states[index] = State.Burning; MarkDirty(data.Trees[index].chunk);
                    burning.Add(new Fire { index = index, remaining = 8f+(index%5)*.8f, smokeDebt = 1f, fireDebt = 1f });
                }
                candidates.Clear();
                FlushDirty();
            }
        }

        private void RemoveFire(int index)
        {
            for (int i = burning.Count-1; i >= 0; i--)
                if (burning[i].index == index) { burning.RemoveAt(i); return; }
        }

        private void DestroyTree(int index, bool shattered)
        {
            State state = states[index];
            if (state == State.Shattered || state == State.Charred) return;
            states[index] = shattered ? State.Shattered : State.Charred;
            DestroyedCount++;
            var tree = data.Trees[index];
            MarkDirty(tree.chunk);
            // Only already-destroyed specimens get a render-only replacement.
            // The original green triangles are omitted from the affected chunk.
            var go = new GameObject(shattered ? "Forest / shattered stump" : "Forest / charred tree");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(tree.root, Quaternion.Euler(0f,(index*137.508f)%360f,0f));
            float h = shattered ? tree.height*(.16f+(index%3)*.035f) : tree.height*.89f;
            go.transform.localScale = new Vector3(tree.radius,h,tree.radius);
            go.layer = filters[tree.chunk].gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = shattered ? data.Stump : data.CharredTree;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = data.Charcoal;
            remains.Add(go);
        }

        internal void Tick(float dt)
        {
            if (states == null || dt <= 0f || !isActiveAndEnabled) return;
            for (int i = burning.Count-1; i >= 0; i--)
            {
                Fire fire = burning[i]; fire.remaining -= dt;
                if (fire.remaining <= 0f)
                {
                    DestroyTree(fire.index,false); burning.RemoveAt(i); continue;
                }
                if (fx != null && fx.HasCrashFx)
                {
                    var tree = data.Trees[fire.index];
                    fire.smokeDebt = Mathf.Min(2f,fire.smokeDebt+dt*1.6f);
                    fire.fireDebt = Mathf.Min(2f,fire.fireDebt+dt*4f);
                    while (fire.smokeDebt >= 1f) { fire.smokeDebt -= 1f; fx.EmitGroundSmoke(tree.smokePoint); }
                    while (fire.fireDebt >= 1f) { fire.fireDebt -= 1f; fx.EmitGroundFlame(tree.firePoint); }
                }
                burning[i] = fire;
            }
            if (pending.Count != 0) FlushDirty();
        }

        private void MarkDirty(int chunk)
        {
            if (dirty[chunk]) return;
            dirty[chunk] = true; pending.Add(chunk);
        }

        private void FlushDirty()
        {
            if (pending.Count == 0) return;
            using (RebuildMarker.Auto())
            {
                foreach (int i in pending) { Rebuild(i); dirty[i] = false; }
                pending.Clear();
            }
        }

        private void Rebuild(int index)
        {
            var source = data.Chunks[index];
            var filter = filters[index];
            if (!filter) return;
            var chunk = changed[index];
            if (chunk == null)
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer) return;
                chunk = new ChangedChunk { mesh = Instantiate(source.source), renderer = renderer, original = renderer.sharedMaterials };
                chunk.mesh.name = source.source.name + " / runtime forest damage";
                chunk.mesh.MarkDynamic();
                chunk.modified = new Material[source.materialCount+2];
                System.Array.Copy(chunk.original,chunk.modified,source.materialCount);
                chunk.modified[source.materialCount] = data.Charcoal;
                chunk.modified[source.materialCount+1] = data.ScorchedLeaves;
                chunk.indices = new List<int>[chunk.modified.Length];
                for (int s = 0; s < chunk.indices.Length; s++) chunk.indices[s] = new List<int>();
                changed[index] = chunk; touched.Add(index);
            }
            foreach (var list in chunk.indices) list.Clear();
            int tree = source.firstTree, end = tree+source.treeCount;
            // Tree ranges are sorted and disjoint. Non-tree faces (shrubs, rock)
            // retain their original material and triangles without any spatial guess.
            for (int face = 0; face < source.faceSlots.Length; face++)
            {
                while (tree < end && face >= data.Trees[tree].firstFace+data.Trees[tree].faceCount) tree++;
                int slot = source.faceSlots[face];
                if (tree < end && face >= data.Trees[tree].firstFace)
                {
                    State state = states[tree];
                    if (state == State.Shattered || state == State.Charred) continue;
                    if (state == State.Burning) slot = source.materialCount+(slot == source.barkSlot ? 0 : 1);
                }
                var list = chunk.indices[slot]; int v = face*3;
                list.Add(v); list.Add(v+1); list.Add(v+2);
            }
            chunk.mesh.subMeshCount = chunk.indices.Length;
            for (int s = 0; s < chunk.indices.Length; s++) chunk.mesh.SetTriangles(chunk.indices[s],s,false);
            chunk.mesh.bounds = source.source.bounds;
            filter.sharedMesh = chunk.mesh;
            chunk.renderer.sharedMaterials = chunk.modified;
        }

        internal void ResetForest()
        {
            if (states == null) return;
            foreach (int i in touched)
            {
                var chunk = changed[i];
                if (filters[i]) filters[i].sharedMesh = data.Chunks[i].source;
                if (chunk.renderer) chunk.renderer.sharedMaterials = chunk.original;
                if (chunk.mesh) Destroy(chunk.mesh);
                changed[i] = null;
                var source = data.Chunks[i];
                System.Array.Clear(states,source.firstTree,source.treeCount);
            }
            foreach (var go in remains) if (go) { go.SetActive(false); Destroy(go); }
            foreach (int i in pending) dirty[i] = false;
            touched.Clear(); pending.Clear(); remains.Clear(); burning.Clear(); candidates.Clear();
            DestroyedCount = 0;
        }

        private void OnDestroy() { ResetForest(); fx = null; }
    }
}
