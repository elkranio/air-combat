using UnityEngine;
using UnityEngine.InputSystem;

namespace Lynx02Study
{
    // Only installed in the existing flight review scene. No runtime mesh generation.
    [DisallowMultipleComponent]
    public sealed class LynxBellyReview : MonoBehaviour
    {
        [SerializeField] private MeshFilter hull;
        [SerializeField] private Mesh[] choices;
        private int selected;
        private static readonly string[] Labels = { "A / L5 stock", "B / belly +35%", "C / belly +60%", "D / faceted keel" };

#if UNITY_EDITOR
        public Mesh Baseline => choices != null && choices.Length == 4 ? choices[0] : null;
        public void Configure(MeshFilter target, Mesh[] models)
        {
            hull = target;
            choices = models;
            selected = 0;
        }
#endif
        private void Awake()
        {
            if (!hull || choices == null || choices.Length != Labels.Length)
            {
                Debug.LogError("LYNX_BELLY01: missing review bindings.", this);
                enabled = false;
                return;
            }
            foreach (var mesh in choices)
                if (!mesh) { enabled = false; Debug.LogError("LYNX_BELLY01: missing mesh.", this); return; }
            Select(0);
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Select(0);
            else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Select(1);
            else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Select(2);
            else if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) Select(3);
        }

        public void Select(int index)
        {
            if (!hull || choices == null || index < 0 || index >= choices.Length || !choices[index]) return;
            hull.sharedMesh = choices[index];
            selected = index;
        }

        private void OnGUI()
        {
            float w = Mathf.Min(700f, Screen.width - 20f);
            GUI.Box(new Rect((Screen.width - w) * .5f, 76f, w, 42f),
                "LYNX_BELLY01  |  " + Labels[selected] + "\n1 A stock    2 B +35%    3 C +60%    4 D keel");
        }
    }
}
