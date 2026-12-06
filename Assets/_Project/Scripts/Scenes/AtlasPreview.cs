using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only display controls. The Atlas asset has no gameplay component.
    public sealed class AtlasPreview : MonoBehaviour
    {
        [SerializeField] private Transform rearLeft, rearRight, dropLeft, dropRight;
        private bool rearOpen = true, dropOpen;
        public void Configure(Transform atlas)
        {
            rearLeft = atlas.Find("RearDoor_L"); rearRight = atlas.Find("RearDoor_R");
            dropLeft = atlas.Find("DropDoor_L"); dropRight = atlas.Find("DropDoor_R");
        }
        private void Start()
        {
            if (!rearLeft || !rearRight || !dropLeft || !dropRight)
            { Debug.LogError("SERVICE01: preview door references missing.", this); enabled = false; return; }
            Apply();
        }
        private void Update()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return;
            bool changed = false;
            if (keys.f6Key.wasPressedThisFrame) { rearOpen = !rearOpen; changed = true; }
            if (keys.f7Key.wasPressedThisFrame) { dropOpen = !dropOpen; changed = true; }
            if (keys.rKey.wasPressedThisFrame) { rearOpen = true; dropOpen = false; changed = true; }
            if (changed) Apply();
        }
        private void Apply()
        {
            rearLeft.localRotation = Quaternion.Euler(0, rearOpen ? 100f : 0f, 0);
            rearRight.localRotation = Quaternion.Euler(0, rearOpen ? -100f : 0f, 0);
            dropLeft.localRotation = Quaternion.Euler(0, 0, dropOpen ? -90f : 0f);
            dropRight.localRotation = Quaternion.Euler(0, 0, dropOpen ? 90f : 0f);
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12, 12, 360, 65), GUIContent.none);
            GUI.Label(new Rect(22, 16, 345, 24), "AT01 ATLAS / VISUAL STUDY");
            GUI.Label(new Rect(22, 41, 345, 24), $"F6 REAR {(rearOpen ? "OPEN" : "CLOSED")}  |  F7 BELLY {(dropOpen ? "OPEN" : "CLOSED")}  |  R");
        }
    }
}
