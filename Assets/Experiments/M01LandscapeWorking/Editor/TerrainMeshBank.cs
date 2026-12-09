using UnityEngine;

namespace M01GeographyStudy02
{
    [PreferBinarySerialization]
    internal sealed class TerrainMeshBank : ScriptableObject
    {
        [SerializeField] private Mesh[] tiles;
        internal void SaveTiles(Mesh[] value) => tiles=value;
    }
}
