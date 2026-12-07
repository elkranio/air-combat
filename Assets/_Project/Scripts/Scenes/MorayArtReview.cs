using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Standalone static model review only.
    public sealed class MorayArtReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform display;
        [SerializeField] private GameObject sea;
        private bool gameScale, hideSea;
        private float yaw;

        public void Configure(Camera camera, Transform model, GameObject floor)
        {
            view = camera;
            display = model;
            sea = floor;
            Apply();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return;
            bool changed = false;
            if (keys.f6Key.wasPressedThisFrame) { gameScale = !gameScale; changed = true; }
            if (keys.f7Key.wasPressedThisFrame) { yaw = Mathf.Repeat(yaw + 45f, 360f); changed = true; }
            if (keys.f8Key.wasPressedThisFrame) { hideSea = !hideSea; changed = true; }
            if (keys.rKey.wasPressedThisFrame) { gameScale = hideSea = false; yaw = 0; changed = true; }
            if (changed) Apply();
        }

        private void Apply()
        {
            if (view) view.orthographicSize = gameScale ? 80f : 24f;
            if (display) display.localRotation = Quaternion.Euler(0, yaw, 0);
            if (sea) sea.SetActive(!hideSea);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 430, 60), GUIContent.none);
            GUI.Label(new Rect(22, 16, 410, 22), "SUB03 / MORAY — exterior art only");
            GUI.Label(new Rect(22, 39, 410, 22), $"F6 {(gameScale ? "GAME" : "CLOSE")}  |  F7 TURN  |  F8 SEA  |  R RESET");
        }
    }
}
