using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Sandbox-only first environment consumer. One manager, no tree scripts,
    // physics queries, recursive fires or per-frame scans of the intact forest.
    [DisallowMultipleComponent]
    public sealed class CrashForestReview : MonoBehaviour, IGroundImpactResponse
    {
        private const float CellSize = 12f;
        private const int MaxBurning = 6;
        private enum State { Healthy, Burning, Destroyed }
        private sealed class Tree
        {
            internal Transform trunk, crown, burntBranches;
            internal MeshRenderer trunkRenderer, crownRenderer;
            internal MeshRenderer[] burntBranchRenderers;
            internal Material bark, leaves;
            internal Vector3 position, trunkPosition, trunkScale, crownScale, firePoint, smokePoint;
            internal float remaining, smokeDebt, fireDebt;
            internal State state;
        }
        private struct Candidate
        {
            internal int index;
            internal float distance;
        }
        private readonly List<Tree> trees = new List<Tree>(320);
        private readonly Dictionary<Vector2Int, List<int>> cells = new Dictionary<Vector2Int, List<int>>();
        private readonly List<int> burning = new List<int>(MaxBurning);
        private readonly List<Candidate> candidates = new List<Candidate>(320);
        private Material charcoal, scorchedLeaves;
        private DamageTrailPool fx;
        private bool initialized;
        internal int DestroyedCount { get; private set; }
        internal int BurningCount => burning.Count;
        internal int Count => trees.Count;

        internal void Initialize(DamageTrailPool effects)
        {
            if (initialized) return;
            fx = effects;
            foreach (Transform root in transform)
            {
                var trunk = root.Find("Trunk"); var crown = root.Find("Crown");
                if (!trunk || !crown || !trunk.TryGetComponent<MeshRenderer>(out var tr) ||
                    !crown.TryGetComponent<MeshRenderer>(out var cr) || !tr.sharedMaterial || !cr.sharedMaterial) continue;
                var burnt = root.Find("BurntBranches");
                if (burnt) burnt.gameObject.SetActive(false);
                Bounds cb = cr.bounds;
                var tree = new Tree { trunk = trunk, crown = crown, burntBranches = burnt, trunkRenderer = tr, crownRenderer = cr,
                    burntBranchRenderers = burnt ? burnt.GetComponentsInChildren<MeshRenderer>(true) : System.Array.Empty<MeshRenderer>(),
                    bark = tr.sharedMaterial, leaves = cr.sharedMaterial, position = root.position,
                    trunkPosition = trunk.localPosition, trunkScale = trunk.localScale, crownScale = crown.localScale,
                    // Visible fire at the crown edge, with smoke rising above it.
                    firePoint = cb.center + new Vector3(cb.extents.x*.55f,cb.extents.y*.40f,-cb.extents.z*.40f),
                    smokePoint = cb.center + Vector3.up*(cb.extents.y*.80f) };
                int index = trees.Count; trees.Add(tree);
                Vector2Int cell = Cell(tree.position.x,tree.position.z);
                if (!cells.TryGetValue(cell,out var bucket)) { bucket = new List<int>(8); cells.Add(cell,bucket); }
                bucket.Add(index);
            }
            if (trees.Count == 0) return;
            charcoal = Tint(trees[0].bark,"CRASH02 / charcoal bark",new Color(.19f,.15f,.12f));
            scorchedLeaves = Tint(trees[0].leaves,"CRASH02 / scorched foliage",new Color(.32f,.29f,.19f));
            initialized = true;
        }
        private static Material Tint(Material source, string label, Color color)
        {
            var m = new Material(source) { name = label };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",color);
            if (m.HasProperty("_Color")) m.SetColor("_Color",color);
            return m;
        }
        private static Vector2Int Cell(float x,float z)
            => new Vector2Int(Mathf.FloorToInt(x/CellSize),Mathf.FloorToInt(z/CellSize));

        void IGroundImpactResponse.React(GroundImpactEvent impact) => React(impact);
        internal void React(GroundImpactEvent impact)
        {
            if (!initialized || impact.Radius <= 0f) return;
            candidates.Clear();
            Vector3 p = impact.Position;
            float inner2 = impact.CoreRadius*impact.CoreRadius, outer2 = impact.Radius*impact.Radius;
            var lo = Cell(p.x-impact.Radius,p.z-impact.Radius);
            var hi = Cell(p.x+impact.Radius,p.z+impact.Radius);
            for (int x=lo.x;x<=hi.x;x++) for (int z=lo.y;z<=hi.y;z++)
            {
                if (!cells.TryGetValue(new Vector2Int(x,z),out var bucket)) continue;
                foreach (int i in bucket)
                {
                    Tree t = trees[i];
                    if (t.state == State.Destroyed) continue;
                    float dx = t.position.x-p.x, dz = t.position.z-p.z, d = dx*dx+dz*dz;
                    if (d <= inner2)
                    {
                        if (t.state == State.Burning) burning.Remove(i);
                        DestroyTree(i,true);
                    }
                    else if (d <= outer2 && t.state == State.Healthy)
                        candidates.Add(new Candidate { index = i, distance = d });
                }
            }
            // Nearest eligible ring trees first; leave the rest healthy. No propagation.
            int limit = Mathf.Min(MaxBurning-burning.Count,impact.Strength >= .75f ? 4 : 2);
            for (int n=0;n<limit && candidates.Count>0;n++)
            {
                int best = 0;
                for (int i=1;i<candidates.Count;i++) if (candidates[i].distance < candidates[best].distance) best=i;
                int index = candidates[best].index;
                int last = candidates.Count-1; candidates[best]=candidates[last]; candidates.RemoveAt(last);
                Ignite(index);
            }
        }
        private void Ignite(int index)
        {
            Tree t = trees[index];
            t.state = State.Burning;
            t.remaining = 8f + (index%5)*.8f;
            t.smokeDebt = t.fireDebt = 1f;
            if (t.crownRenderer) t.crownRenderer.sharedMaterial = scorchedLeaves;
            if (t.trunkRenderer) t.trunkRenderer.sharedMaterial = charcoal;
            if (t.crown) t.crown.localScale = t.crownScale*.85f;
            if (t.burntBranches) t.burntBranches.gameObject.SetActive(false);
            burning.Add(index);
        }
        private void DestroyTree(int index, bool shattered)
        {
            Tree t = trees[index];
            if (t.state == State.Destroyed) return;
            t.state = State.Destroyed;
            DestroyedCount++;
            if (t.trunkRenderer) t.trunkRenderer.sharedMaterial = charcoal;
            if (shattered)
            {
                if (t.crown) t.crown.gameObject.SetActive(false);
                if (t.burntBranches) t.burntBranches.gameObject.SetActive(false);
                // Direct impact core still breaks trees down to short shattered stumps.
                float fraction = .32f+(index%3)*.10f;
                if (t.trunk)
                {
                    t.trunk.localScale = new Vector3(t.trunkScale.x*.88f,t.trunkScale.y*fraction,t.trunkScale.z*.88f);
                    t.trunk.localPosition = t.trunkPosition - Vector3.up*(t.trunkScale.y*(1f-fraction));
                }
            }
            else
            {
                // Burned-out ring trees remain as full-height charred silhouettes,
                // not vanishing stumps. Replace the lush crown with sparse black branches.
                if (t.crown) t.crown.gameObject.SetActive(false);
                if (t.trunk)
                {
                    t.trunk.localScale = new Vector3(t.trunkScale.x*.94f,t.trunkScale.y,t.trunkScale.z*.94f);
                    t.trunk.localPosition = t.trunkPosition;
                }
                if (t.burntBranches)
                {
                    t.burntBranches.gameObject.SetActive(true);
                    foreach (var r in t.burntBranchRenderers) if (r) r.sharedMaterial = charcoal;
                }
            }
            t.remaining = t.fireDebt = t.smokeDebt = 0f;
        }
        internal void Tick(float dt)
        {
            if (!initialized || dt <= 0f) return;
            for (int i=burning.Count-1;i>=0;i--)
            {
                int index = burning[i]; Tree t = trees[index];
                t.remaining -= dt;
                if (t.remaining <= 0f)
                {
                    DestroyTree(index,false); burning.RemoveAt(i); continue;
                }
                if (fx == null || !fx.HasCrashFx) continue;
                t.smokeDebt = Mathf.Min(2f,t.smokeDebt+dt*1.6f);
                t.fireDebt = Mathf.Min(2f,t.fireDebt+dt*4f);
                while (t.smokeDebt >= 1f) { t.smokeDebt -= 1f; fx.EmitGroundSmoke(t.smokePoint); }
                while (t.fireDebt >= 1f) { t.fireDebt -= 1f; fx.EmitGroundFlame(t.firePoint); }
            }
        }
        internal void ResetForest()
        {
            if (!initialized) return;
            foreach (Tree t in trees)
            {
                if (t.state == State.Healthy) continue;
                t.state = State.Healthy;
                if (t.trunk) { t.trunk.localPosition=t.trunkPosition; t.trunk.localScale=t.trunkScale; }
                if (t.crown) { t.crown.localScale=t.crownScale; t.crown.gameObject.SetActive(true); }
                if (t.burntBranches) t.burntBranches.gameObject.SetActive(false);
                if (t.trunkRenderer) t.trunkRenderer.sharedMaterial=t.bark;
                if (t.crownRenderer) t.crownRenderer.sharedMaterial=t.leaves;
                t.remaining=t.smokeDebt=t.fireDebt=0f;
            }
            DestroyedCount=0; burning.Clear(); candidates.Clear();
        }
        private void OnDestroy()
        {
            if (charcoal) Destroy(charcoal);
            if (scorchedLeaves) Destroy(scorchedLeaves);
        }
    }
}
