using UnityEngine;

namespace AirCombat
{
    // Optional per-aircraft presentation override. No update loop or gameplay state.
    [DisallowMultipleComponent]
    public sealed class AutocannonTracerStyle : MonoBehaviour
    {
        public int Variant { get; set; } = 1; // 0 stock, 1 slim, 2 radiant, 3 hot tip.
        public bool Slim { get => Variant != 0; set => Variant = value ? 1 : 0; }
        public bool Radiant => Variant == 2 || Variant == 3;
        public bool HotTip => Variant == 3;
        public bool RadiantMuzzle { get; set; } // Independent of the tracer comparison.
    }
}
