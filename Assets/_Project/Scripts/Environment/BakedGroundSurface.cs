using UnityEngine;

namespace AirCombat
{
    // Immutable world-space triangle bank and CSR cell index, authored in Edit Mode.
    // Only the explicit ground root contributes. No mesh extraction or index build in Play Mode.
    [PreferBinarySerialization]
    public sealed class BakedGroundSurface : ScriptableObject
    {
        [SerializeField] private Vector3[] vertices;
        [SerializeField] private int[] triangles;
        [SerializeField] private byte[] rock;
        [SerializeField] private int[] offsets;
        [SerializeField] private int[] entries;
        [SerializeField] private int minCellX, minCellZ, columns, rows;
        [SerializeField] private Bounds bounds;
        public const float CellSize = 32f;
        public Bounds Bounds => bounds;
        public int TriangleCount => triangles == null ? 0 : triangles.Length / 3;
        public int CellCount => columns * rows;
        public int ReferenceCount => entries == null ? 0 : entries.Length;
        public bool IsValid => vertices != null && triangles != null && TriangleCount > 0 &&
            triangles.Length % 3 == 0 && rock != null && rock.Length == TriangleCount &&
            columns > 0 && rows > 0 && offsets != null && offsets.Length == CellCount + 1 &&
            entries != null && offsets[CellCount] == entries.Length;
        public static int Cell(float p) => Mathf.FloorToInt(p / CellSize);

#if UNITY_EDITOR
        public void SetBakedData(Vector3[] v, int[] t, byte[] k, int[] o, int[] e,
            int x, int z, int width, int depth, Bounds b)
        {
            vertices = v; triangles = t; rock = k; offsets = o; entries = e;
            minCellX = x; minCellZ = z; columns = width; rows = depth; bounds = b;
        }
#endif
        private int CellIndex(int x, int z) => (z - minCellZ) * columns + x - minCellX;
        private bool InGrid(int x, int z) => x >= minCellX && z >= minCellZ &&
            x < minCellX + columns && z < minCellZ + rows;

        private void Triangle(int i, out Vector3 a, out Vector3 b, out Vector3 c)
        {
            int j = i * 3;
            a = vertices[triangles[j]]; b = vertices[triangles[j + 1]]; c = vertices[triangles[j + 2]];
        }
        private static Vector3 UpNormal(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            return n.y < 0f ? -n : n;
        }
        private static bool HeightOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out float y)
        {
            y = 0f;
            // Calculate in local relative coordinates to avoid large-world cancellation.
            float ux = b.x - a.x, uz = b.z - a.z, vx = c.x - a.x, vz = c.z - a.z;
            float det = ux * vz - uz * vx;
            if (Mathf.Abs(det) < .000001f) return false;
            float px = p.x - a.x, pz = p.z - a.z;
            float u = (px * vz - pz * vx) / det, v = (ux * pz - uz * px) / det;
            const float edge = .00001f;
            if (u < -edge || v < -edge || u + v > 1f + edge) return false;
            y = a.y + u * (b.y - a.y) + v * (c.y - a.y);
            return true;
        }
        public bool TrySample(Vector3 point, out float height, out Vector3 normal, out bool isRock)
        {
            height = 0f; normal = Vector3.up; isRock = false;
            if (!IsValid || point.x < bounds.min.x || point.x > bounds.max.x ||
                point.z < bounds.min.z || point.z > bounds.max.z) return false;
            int x = Cell(point.x), z = Cell(point.z);
            if (!InGrid(x, z)) return false;
            int cell = CellIndex(x, z), best = -1;
            float top = float.NegativeInfinity;
            for (int j = offsets[cell]; j < offsets[cell + 1]; j++)
            {
                int i = entries[j]; Triangle(i, out var a, out var b, out var c);
                if (!HeightOnTriangle(point, a, b, c, out float y) || y <= top) continue;
                top = y; best = i; normal = UpNormal(a, b, c);
            }
            if (best < 0) return false;
            height = top; isRock = rock[best] != 0; return true;
        }
        // Segment against the real triangular surface; this is a point sweep,
        // not a general 3D sphere/collider or a model of buildings/cliffs.
        public bool TryContact(Vector3 from, Vector3 to, out Vector3 point, out float fraction)
        {
            point = default; fraction = float.PositiveInfinity;
            if (!IsValid || Mathf.Min(from.y, to.y) > bounds.max.y) return false;
            if (TrySample(from, out float startHeight, out _, out _) && from.y < startHeight - .0001f)
            { point = from; fraction = 0f; return true; }
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-12f) return false;
            if (Mathf.Max(from.x, to.x) < bounds.min.x || Mathf.Min(from.x, to.x) > bounds.max.x ||
                Mathf.Max(from.z, to.z) < bounds.min.z || Mathf.Min(from.z, to.z) > bounds.max.z) return false;
            int x0 = Mathf.Max(minCellX, Cell(Mathf.Min(from.x, to.x)));
            int z0 = Mathf.Max(minCellZ, Cell(Mathf.Min(from.z, to.z)));
            int x1 = Mathf.Min(minCellX + columns - 1, Cell(Mathf.Max(from.x, to.x)));
            int z1 = Mathf.Min(minCellZ + rows - 1, Cell(Mathf.Max(from.z, to.z)));
            // Typically one or a few cells. Even a long debug sweep is bounded by the map.
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                int cell = CellIndex(x, z);
                for (int j = offsets[cell]; j < offsets[cell + 1]; j++)
                {
                    Triangle(entries[j], out var a, out var b, out var c);
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    float den = Vector3.Dot(n, d);
                    if (Mathf.Abs(den) < 1e-8f) continue;
                    float t = Vector3.Dot(n, a - from) / den;
                    if (t < 0f || t > 1f || t >= fraction) continue;
                    Vector3 p = from + d * t;
                    if (!HeightOnTriangle(p, a, b, c, out _)) continue;
                    fraction = t; point = p;
                }
            }
            return !float.IsPositiveInfinity(fraction);
        }
    }
}
