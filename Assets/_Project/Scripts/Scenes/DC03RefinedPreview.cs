using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Static comparison only: no flight, projectile behavior or mission state.
    public sealed class DC03RefinedPreview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform original, refined;
        private float yaw = 35f;
        private bool gameScale, solo;
        private GUIStyle labelStyle;

        public void Configure(Camera camera, Transform a, Transform b)
        {
            view = camera; original = a; refined = b;
            ApplyView();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return;
            if (keys.rKey.wasPressedThisFrame) { yaw = 35f; gameScale = false; solo = false; }
            if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
            if (keys.f7Key.wasPressedThisFrame) yaw = Mathf.Repeat(yaw + 45f, 360f);
            if (keys.f8Key.wasPressedThisFrame) solo = !solo;
            ApplyView();
        }

        private void ApplyView()
        {
            if (!view || !original || !refined) return;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            view.transform.SetPositionAndRotation(new Vector3(0, 3f, 0) - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(14f, (solo ? 12f : 28f) / Mathf.Max(.2f, view.aspect));
            original.gameObject.SetActive(!solo);
            original.localPosition = new Vector3(-16f, 3f, 0f);
            refined.localPosition = new Vector3(solo ? 0f : 16f, 3f, 0f);
            original.localRotation = refined.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private void OnGUI()
        {
            if (!view || !original || !refined) return;
            GUI.Box(new Rect(12, 12, 430, 58), GUIContent.none);
            GUI.Label(new Rect(22, 16, 410, 23), "DC03b / DOMINION — EXTERIOR ART REVIEW");
            GUI.Label(new Rect(22, 39, 410, 23), $"F6 {(gameScale ? "GAME" : "CLOSE")} | F7 TURN | F8 SOLO | R RESET");
            if (gameScale) return;
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
            if (!solo) Label(original, "DC03 / ORIGINAL");
            Label(refined, "DC03b / REFINED");
        }

        private void Label(Transform subject, string caption)
        {
            var p = view.WorldToScreenPoint(subject.position - view.transform.up * 11f);
            float w = Mathf.Min(180f, Screen.width * .42f);
            GUI.Label(new Rect(p.x - w / 2f, Screen.height - p.y, w, 24), caption, labelStyle);
        }
    }
}
