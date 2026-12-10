using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Art comparison only. Both imported models stay baked and share the flight rig.
    [DisallowMultipleComponent]
    public sealed class Rock05BReview : MonoBehaviour
    {
        [SerializeField] private Transform original;
        [SerializeField] private Transform refined;
        [SerializeField] private Vector3 originalUnitScale = Vector3.one;
        [SerializeField] private Vector3 refinedUnitScale = Vector3.one;
        [SerializeField] private int scaleIndex = 1;
        [SerializeField] private bool showOriginal;
        private static readonly float[] Scales = { .3f, .5f, 1f };

        public void Configure(Transform a, Transform b)
        {
            original = a; refined = b;
            originalUnitScale = a.localScale; refinedUnitScale = b.localScale;
            scaleIndex = 1; showOriginal = false;
            Apply();
        }
        private void Awake() => Apply();
        private void Apply()
        {
            if (!original || !refined) return;
            float s = Scales[Mathf.Clamp(scaleIndex, 0, Scales.Length - 1)];
            // Anchor the front apron rather than letting it move away from the
            // common starting pass as the full composition shrinks.
            Vector3 position = new Vector3(0, 0, -120f + 180f * s);
            original.localScale = originalUnitScale * s;
            refined.localScale = refinedUnitScale * s;
            original.position = refined.position = position;
            original.gameObject.SetActive(showOriginal);
            refined.gameObject.SetActive(!showOriginal);
        }
        private void Update()
        {
            var key = Keyboard.current;
            if (key == null || !Application.isFocused || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            int next = scaleIndex;
            if (key.digit1Key.wasPressedThisFrame) next = 0;
            if (key.digit2Key.wasPressedThisFrame) next = 1;
            if (key.digit3Key.wasPressedThisFrame) next = 2;
            bool toggle = key.bKey.wasPressedThisFrame;
            if (next == scaleIndex && !toggle) return;
            scaleIndex = next;
            if (toggle) showOriginal = !showOriginal;
            Apply();
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            string version = showOriginal ? "ROCK05 / ORIGINAL" : "ROCK05B / MASSIF";
            GUI.Box(new Rect(12, 12, 365, 49), $"{version}   x{Scales[Mathf.Clamp(scaleIndex, 0, 2)]:0.0}");
            GUI.Label(new Rect(23, 35, 343, 20), "1 x0.3   2 x0.5   3 x1   B compare   R restart");
        }
    }
}
