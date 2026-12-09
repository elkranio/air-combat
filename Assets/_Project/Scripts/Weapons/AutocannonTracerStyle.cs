using UnityEngine;

namespace AirCombat
{
    // Optional per-aircraft presentation override. No update loop or gameplay state.
    [DisallowMultipleComponent]
    public sealed class AutocannonTracerStyle : MonoBehaviour
    {
        [SerializeField, Range(0, 3)] private int variant = 1;
        [SerializeField] private bool radiantMuzzle;
        [SerializeField] private Shader muzzleShader;
        public int Variant { get => variant; set => variant = Mathf.Clamp(value, 0, 3); } // 0 stock, 1 slim, 2 radiant, 3 hot tip.
        public bool Slim { get => Variant != 0; set => Variant = value ? 1 : 0; }
        public bool Radiant => Variant == 2 || Variant == 3;
        public bool HotTip => Variant == 3;
        public bool RadiantMuzzle { get => radiantMuzzle; set => radiantMuzzle = value; }
        public Shader MuzzleShader { get => muzzleShader; set => muzzleShader = value; }
    }
}
