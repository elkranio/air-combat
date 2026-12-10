using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only switch. Original radar/flight geometry is never swapped.
    [DisallowMultipleComponent]
    public sealed class RockCanyonAnatomyReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] original;
        [SerializeField] private MeshFilter[] visual;
        [SerializeField] private Mesh[] variants; // D1 inner/outer, D2 inner/outer, D3 inner/outer
        private int selected;
        private static readonly string[] Labels = { "Original", "D1 / tilted strata", "D2 / fractured ribs", "D3 / broken mass" };

        public void Configure(MeshRenderer[] baseline, MeshFilter[] display, Mesh[] meshes)
        {
            original = baseline; visual = display; variants = meshes;
            Select(1);
        }

        private void Awake() => Select(1);

        private void Select(int choice)
        {
            if (original == null || original.Length != 2 || visual == null || visual.Length != 2 ||
                variants == null || variants.Length != 6 || !original[0] || !original[1] || !visual[0] || !visual[1]) return;
            selected = Mathf.Clamp(choice, 0, 3);
            for (int i = 0; i < 2; i++)
            {
                if (selected != 0) visual[i].sharedMesh = variants[(selected - 1) * 2 + i];
                original[i].enabled = selected == 0;
                visual[i].gameObject.SetActive(selected != 0);
            }
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.digit0Key.wasPressedThisFrame) Select(0);
            if (k.digit1Key.wasPressedThisFrame) Select(1);
            if (k.digit2Key.wasPressedThisFrame) Select(2);
            if (k.digit3Key.wasPressedThisFrame) Select(3);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12, 66, Mathf.Min(510, Screen.width - 24), 48), "ROCK03B / " + Labels[selected]);
            GUI.Label(new Rect(22, 88, Mathf.Min(490, Screen.width - 44), 22), "0 original | 1–3 anatomy | test sector after spawn; R restart");
        }
    }
}
