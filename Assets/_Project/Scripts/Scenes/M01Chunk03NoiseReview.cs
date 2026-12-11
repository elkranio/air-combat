using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    // Sandbox-only comparison: the exact same mesh and lights, three albedos.
    public sealed class M01Chunk03NoiseReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private Material[] control, subtle, moderate;
#if UNITY_EDITOR
        private int variant = 1;
        public void Configure(MeshRenderer renderer, Material[] a, Material[] b, Material[] c)
        { target = renderer; control = a; subtle = b; moderate = c; target.sharedMaterials = b; }
        private void Update()
        {
            var k = Keyboard.current; if (k == null || !target) return;
            if (k.f5Key.wasPressedThisFrame) { variant = 0; target.sharedMaterials = control; }
            if (k.f6Key.wasPressedThisFrame) { variant = 1; target.sharedMaterials = subtle; }
            if (k.f7Key.wasPressedThisFrame) { variant = 2; target.sharedMaterials = moderate; }
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(8, Screen.height - 106, 330, 47), "CHUNK03 / Refined alpine study\nF5 A 0% | F6 B ±5% | F7 C ±9%    [" + "ABC"[variant] + "]");
        }
#endif
    }
}
