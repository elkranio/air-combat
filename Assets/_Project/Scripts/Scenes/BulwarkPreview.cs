using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Review camera only. No weapon, targeting or encounter behavior.
    public sealed class BulwarkPreview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform model;
        private bool gameScale;
        private float yaw = 145f;

        public void Configure(Camera camera, Transform subject)
        {
            view = camera;
            model = subject;
            ApplyView();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return;
            if (keys.rKey.wasPressedThisFrame) { gameScale = false; yaw = 145f; }
            if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
            if (keys.f7Key.wasPressedThisFrame) yaw = Mathf.Repeat(yaw + 45f, 360f);
            ApplyView();
        }

        private void ApplyView()
        {
            if (!view || !model) return;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            view.transform.SetPositionAndRotation(new Vector3(0f, 4f, 0f) - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(14f, 15f / Mathf.Max(.2f, view.aspect));
            model.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 390, 58), GUIContent.none);
            GUI.Label(new Rect(22, 16, 370, 23), "BULWARK / TRIDENT CIWS — VISUAL STUDY");
            GUI.Label(new Rect(22, 39, 370, 23), $"F6 {(gameScale ? "GAME" : "CLOSE")}   |   F7 TURN   |   R RESET");
        }
    }
}
