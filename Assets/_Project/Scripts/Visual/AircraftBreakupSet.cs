using UnityEngine;

namespace AirCombat
{
    public enum AircraftSection { Body, LeftWing, RightWing, Tail }

    // Editor-baked render-only geometry. The original intact mesh is not modified.
    public sealed class AircraftBreakupSet : ScriptableObject
    {
        [System.Serializable]
        public sealed class Piece
        {
            public string partName;
            public Mesh source, remaining, detached;
        }
        [System.Serializable]
        public sealed class Section
        {
            public AircraftSection kind;
            public Vector3 pivot;
            public Piece[] pieces;
        }
        public Section[] sections;
    }
}
