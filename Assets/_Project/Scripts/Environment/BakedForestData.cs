using System;
using UnityEngine;

namespace AirCombat
{
    // The F authoring mesh stores one unique vertex triplet per face, in
    // specimen order. Retain the original material slot and tree face range.
    // All geometry remains in the existing immutable nature mesh banks.
    [PreferBinarySerialization]
    public sealed class BakedForestData : ScriptableObject
    {
        public const float CellSize = 12f;

        [Serializable] public sealed class Chunk
        {
            public Mesh source;
            public byte[] faceSlots;
            public int firstTree, treeCount, materialCount, barkSlot;
        }
        [Serializable] public struct Tree
        {
            public int chunk, firstFace, faceCount;
            public Vector3 root, firePoint, smokePoint;
            public float height, radius;
        }
        [Serializable] public struct Cell
        {
            public int x, z, start, count;
        }

        [SerializeField] private Chunk[] chunks;
        [SerializeField] private Tree[] trees;
        [SerializeField] private Cell[] cells;
        [SerializeField] private int[] entries;
        [SerializeField] private Material charcoal, scorchedLeaves;
        [SerializeField] private Mesh stump, charredTree;
        public Chunk[] Chunks => chunks;
        public Tree[] Trees => trees;
        public Material Charcoal => charcoal;
        public Material ScorchedLeaves => scorchedLeaves;
        public Mesh Stump => stump;
        public Mesh CharredTree => charredTree;
        public bool IsValid => chunks != null && chunks.Length > 0 && trees != null && trees.Length > 0 &&
            cells != null && cells.Length > 0 && entries != null && entries.Length == trees.Length &&
            charcoal && scorchedLeaves && stump && charredTree;
        public static int CellCoordinate(float value) => Mathf.FloorToInt(value / CellSize);
        internal int Entry(int index) => entries[index];
        internal bool TryCell(int x, int z, out Cell result)
        {
            int lo = 0, hi = cells.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                Cell cell = cells[mid];
                int order = cell.x.CompareTo(x);
                if (order == 0) order = cell.z.CompareTo(z);
                if (order == 0) { result = cell; return true; }
                if (order < 0) lo = mid + 1; else hi = mid - 1;
            }
            result = default; return false;
        }
#if UNITY_EDITOR
        public void SetBakedData(Chunk[] c, Tree[] t, Cell[] grid, int[] ids,
            Material black, Material burntLeaves, Mesh shortStem, Mesh tallStem)
        {
            chunks = c; trees = t; cells = grid; entries = ids;
            charcoal = black; scorchedLeaves = burntLeaves; stump = shortStem; charredTree = tallStem;
        }
#endif
    }
}
