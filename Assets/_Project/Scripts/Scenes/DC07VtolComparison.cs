using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Static art comparison only. No flight, physics, weapons or mission state.
    public sealed class DC07VtolComparison : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform[] displays;
        [SerializeField] private string[] captions;
        private float yaw;
        private bool flightScale;
        private GUIStyle labelStyle;

        public void Configure(Camera camera, Transform[] models, string[] labels)
        {
            view = camera; displays = models; captions = labels;
            ApplyView();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return;
            if (keys.rKey.wasPressedThisFrame) { yaw = 0f; flightScale = false; }
            if (keys.f6Key.wasPressedThisFrame) flightScale = !flightScale;
            if (keys.f7Key.wasPressedThisFrame) yaw = Mathf.Repeat(yaw + 45f, 360f);
            ApplyView();
        }

        private void ApplyView()
        {
            if (!view || displays == null) return;
            // Identical 50-degree angle. F6 uses the production 80-unit ortho size.
            view.orthographicSize = flightScale ? 80f : Mathf.Max(25f, 51f / Mathf.Max(.2f, view.aspect));
            foreach (var model in displays)
                if (model) model.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private void OnGUI()
        {
            if (!view || displays == null || captions == null) return;
            if (labelStyle == null)
                labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
            GUI.Box(new Rect(12, 12, 415, 64), GUIContent.none);
            GUI.Label(new Rect(22, 16, 395, 24), "DC07b / DOMINION VTOL SILHOUETTES");
            GUI.Label(new Rect(22, 40, 395, 24), $"F6 SCALE: {(flightScale ? "GAME" : "CLOSE")}   |   F7 TURN   |   R RESET");
            for (int i = 0; i < displays.Length && i < captions.Length; i++)
            {
                if (!displays[i]) continue;
                var p = view.WorldToScreenPoint(displays[i].position - view.transform.up * 10f);
                float w = Mathf.Min(180f, Screen.width / 4f);
                GUI.Label(new Rect(p.x - w / 2f, Screen.height - p.y, w, 24), captions[i], labelStyle);
            }
        }
    }
}
