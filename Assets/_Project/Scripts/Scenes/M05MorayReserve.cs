using UnityEngine;

namespace AirCombat
{
    // MORAY01: mission-only allocation, not an AI or a spawn effect.
    // Two independent one-shot pair slots. Pending + local + carrier is always
    // four units on a valid running attempt; no partial pair or duplicate claim.
    internal sealed class M05MorayReserve
    {
        internal const int PairCount = 2;
        internal enum Allocation { Pending, Local, Carrier }
        private const float MinDepth = 20f, EdgeMargin = 180f, MinSeparation = 120f;
        private static readonly float[] LocalRadii = { 240f, 288f, 336f };
        private static readonly float[] LocalAngles = { 0f, 15f, -15f, 30f, -30f, 45f, -45f };
        private readonly MonoBehaviour owner;
        private readonly Collider ground;
        private readonly MeshFilter water;
        private readonly Rect operation;
        private readonly bool foreAft;
        private readonly Allocation[] states = new Allocation[PairCount];
        private readonly Vector3[,] fallback = new Vector3[PairCount, 2];
        private readonly Vector3[,] positions = new Vector3[PairCount, 2];
        private Vector3[] waterVertices;
        private int[] waterTriangles;
        private float waterY;
        internal float ZoneRadius { get; }
        internal int AllocatedCount => (states[0] == Allocation.Pending ? 0 : 2) + (states[1] == Allocation.Pending ? 0 : 2);
        internal Allocation State(int pair) => states[pair];

        internal M05MorayReserve(MonoBehaviour owner, Collider ground, MeshFilter water, Rect operation, float radius, bool foreAft)
        {
            this.owner = owner; this.ground = ground; this.water = water; this.operation = operation;
            ZoneRadius = Mathf.Max(1f, radius); this.foreAft = foreAft;
        }

        internal bool Prepare(Vector3 carrier, Vector3 inbound)
        {
            if (!ground || !water || !water.sharedMesh || !water.sharedMesh.isReadable)
            { Debug.LogError("M05 MORAY01: missing ground collider or readable water mesh.", owner); return false; }
            waterVertices = water.sharedMesh.vertices;
            waterTriangles = water.sharedMesh.triangles;
            if (waterVertices.Length == 0 || waterTriangles.Length == 0) return false;
            for (int i = 0; i < waterVertices.Length; i++) waterVertices[i] = water.transform.TransformPoint(waterVertices[i]);
            waterY = waterVertices[0].y;
            foreach (var p in waterVertices)
                if (Mathf.Abs(p.y - waterY) > .05f)
                { Debug.LogError("M05 MORAY01: expected flat authored sea.", owner); return false; }

            // Keep both pairs' fallback points separate and clear of the carrier.
            // SEA01 geometry supplies the actual water/bed, not a hardcoded shore.
            Vector3 side = Vector3.Cross(Vector3.up, inbound).normalized;
            for (int pair = 0; pair < PairCount; pair++)
            for (int member = 0; member < 2; member++)
            {
                Vector3 p = carrier + inbound * (280f + 360f * pair) + side * (member == 0 ? -256f : 256f);
                if (!TryWater(p, out fallback[pair, member]) || !HasClearance(fallback[pair, member]))
                { Debug.LogError($"M05 MORAY01: invalid carrier reserve point {pair}:{member} at {p}.", owner); return false; }
            }
            return true;
        }

        internal void Tick(Transform player, Camera view, Vector3? fighters, Vector3? bombers)
        {
            TickPair(0, fighters, player, view);
            TickPair(1, bombers, player, view);
        }

        private void TickPair(int pair, Vector3? center, Transform player, Camera view)
        {
            if (states[pair] != Allocation.Pending) return;
            if (!center.HasValue)
            { AllocateCarrier(pair, "group destroyed before trigger"); return; }
            Vector3 delta = center.Value - player.position; delta.y = 0f;
            if (delta.sqrMagnitude > ZoneRadius * ZoneRadius) return;
            // One opportunity per group, even if the player leaves or the
            // formation later crosses the coast. Both points must be valid.
            if (TryLocalPair(player, view, out Vector3 a, out Vector3 b))
            {
                positions[pair, 0] = a; positions[pair, 1] = b;
                states[pair] = Allocation.Local;
                Report(pair, "zone triggered");
            }
            else AllocateCarrier(pair, "zone triggered without two suitable offshore points");
        }

        private void AllocateCarrier(int pair, string reason)
        {
            positions[pair, 0] = fallback[pair, 0]; positions[pair, 1] = fallback[pair, 1];
            states[pair] = Allocation.Carrier;
            Report(pair, reason);
        }

        private void Report(int pair, string reason)
        {
            Debug.Log($"M05 MORAY01: {(pair == 0 ? "FIGHTERS" : "BOMBERS")} -> {states[pair]} (2) | {reason} | allocated {AllocatedCount}/4 | {positions[pair, 0]} / {positions[pair, 1]}", owner);
        }

        internal bool TryGetPosition(int pair, int member, out Vector3 position)
        {
            position = default;
            if (pair < 0 || pair >= PairCount || member < 0 || member >= 2 || states[pair] == Allocation.Pending) return false;
            position = positions[pair, member]; return true;
        }

        private bool TryLocalPair(Transform player, Camera view, out Vector3 a, out Vector3 b)
        {
            // A/B offsets relative to Lynx. Try a small
            // deterministic fan to find water without a map-wide teleport.
            a = b = default;
            Vector3 right = Vector3.ProjectOnPlane(foreAft ? player.forward : player.right, Vector3.up).normalized;
            if (right.sqrMagnitude < .01f || !view) return false;
            foreach (float radius in LocalRadii)
            foreach (float angle in LocalAngles)
            {
                Vector3 p = player.position + Quaternion.AngleAxis(angle, Vector3.up) * -right * radius;
                if (!TryLocalPoint(p, view, out Vector3 first)) continue;
                foreach (float otherRadius in LocalRadii)
                foreach (float otherAngle in LocalAngles)
                {
                    Vector3 q = player.position + Quaternion.AngleAxis(otherAngle, Vector3.up) * right * otherRadius;
                    if (!TryLocalPoint(q, view, out Vector3 second) || !Separated(first, second)) continue;
                    a = first; b = second; return true;
                }
            }
            return false;
        }

        private bool TryLocalPoint(Vector3 candidate, Camera view, out Vector3 p)
        {
            if (!TryWater(candidate, out p) || !HasClearance(p)) return false;
            Vector3 screen = view.WorldToViewportPoint(p);
            if (screen.z > 0f && screen.x >= -.05f && screen.x <= 1.05f && screen.y >= -.05f && screen.y <= 1.05f) return false;
            // Never consume a reserved carrier slot, even before that slot's
            // pair has triggered. Also keep the two local pairs distinct.
            for (int pair = 0; pair < PairCount; pair++)
            for (int member = 0; member < 2; member++)
            {
                if (!Separated(p, fallback[pair, member])) return false;
                if (states[pair] != Allocation.Pending && !Separated(p, positions[pair, member])) return false;
            }
            return true;
        }

        private static bool Separated(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b; d.y = 0f;
            return d.sqrMagnitude >= MinSeparation * MinSeparation;
        }

        // Keep the entire small hull clear of the shore and operation edge,
        // not just its center. Movement checks also cover long frame steps.
        private bool HasClearance(Vector3 p)
        {
            const float pad = 12f;
            return TryWater(p, out _) && TryWater(p + Vector3.right * pad, out _) &&
                TryWater(p - Vector3.right * pad, out _) && TryWater(p + Vector3.forward * pad, out _) &&
                TryWater(p - Vector3.forward * pad, out _);
        }

        internal bool CanMove(Vector3 from, Vector3 to)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 8f));
            for (int i = 1; i <= steps; i++)
                if (!HasClearance(Vector3.Lerp(from, to, i / (float)steps))) return false;
            return true;
        }

        // The player may fly over shallow water that is not navigable for a
        // Moray. Classify by actual water footprint and bed, not spawn margins.
        internal bool IsPlayerOverWater(Vector3 player)
        {
            Vector3 p = new Vector3(player.x, waterY, player.z);
            if (!WaterContains(p)) return false;
            Bounds bounds = ground.bounds;
            Vector3 from = new Vector3(p.x, Mathf.Max(bounds.max.y, waterY) + 1f, p.z);
            return ground.Raycast(new Ray(from, Vector3.down), out RaycastHit hit,
                from.y - bounds.min.y + 1f) && waterY - hit.point.y > .05f;
        }

        private bool TryWater(Vector3 candidate, out Vector3 p)
        {
            p = new Vector3(candidate.x, waterY, candidate.z);
            if (p.x < operation.xMin + EdgeMargin || p.x > operation.xMax - EdgeMargin ||
                p.z < operation.yMin + EdgeMargin || p.z > operation.yMax - EdgeMargin) return false;
            // Test the actual water triangles in XZ, then the authored seabed.
            // Bounds alone would wrongly accept the dry edge of the coast.
            if (!WaterContains(p)) return false;
            Bounds bounds = ground.bounds;
            Vector3 from = new Vector3(p.x, Mathf.Max(bounds.max.y, waterY) + 1f, p.z);
            float reach = from.y - bounds.min.y + 1f;
            return ground.Raycast(new Ray(from, Vector3.down), out RaycastHit hit, reach) && waterY - hit.point.y >= MinDepth;
        }

        private bool WaterContains(Vector3 p)
        {
            for (int i = 0; i < waterTriangles.Length; i += 3)
            {
                Vector3 a = waterVertices[waterTriangles[i]], b = waterVertices[waterTriangles[i+1]], c = waterVertices[waterTriangles[i+2]];
                if (Mathf.Abs(Cross(b-a, c-a)) < .001f) continue;
                float u = Cross(b-a,p-a), v = Cross(c-b,p-b), w = Cross(a-c,p-c);
                if ((u >= -.001f && v >= -.001f && w >= -.001f) || (u <= .001f && v <= .001f && w <= .001f)) return true;
            }
            return false;
        }

        private static float Cross(Vector3 a, Vector3 b) => a.x*b.z - a.z*b.x;
    }
}
