using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Isolated art comparison only; never attached to a mission or player prefab.
    [DisallowMultipleComponent]
    public sealed class RockShapeReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform[] specimens;
        [SerializeField] private string[] labels;
        [SerializeField] private string reviewTitle = "ROCK01";
        private int selected = -1;
        private bool flightScale;
        private GUIStyle labelStyle;

        public void Configure(Camera camera, Transform[] items, string[] names, string title = "ROCK01")
        {
            view = camera; specimens = items; labels = names; reviewTitle = title;
            Show(0);
        }

        // 0 overview; 1..6 individual rock. No scene save required for viewing.
        public void Show(int choice)
        {
            if (!view || specimens == null || specimens.Length == 0) return;
            selected = Mathf.Clamp(choice - 1, -1, specimens.Length - 1);
            Frame();
        }

        public void SetFlightScale(bool enabled) { flightScale = enabled; Frame(); }

        private void Frame()
        {
            if (!view) return;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            Vector3 focus;
            if (selected < 0)
            {
                focus = new Vector3(0f, 35f, 0f);
                // Fit the whole 3x2 grid even in a narrower Game view.
                view.orthographicSize = specimens.Length == 3
                    ? Mathf.Max(180f, 500f / Mathf.Max(.5f, view.aspect))
                    : Mathf.Max(375f, 610f / Mathf.Max(.5f, view.aspect));
            }
            else
            {
                Vector3 p = specimens[selected].position;
                focus = p + (flightScale ? new Vector3(0f, 78f, -28f) : new Vector3(0f, 52f, 0f));
                view.orthographicSize = flightScale ? 80f : Mathf.Max(135f, 160f / Mathf.Max(.5f, view.aspect));
            }
            view.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * (selected < 0 ? 380f : 320f), rotation);
        }

        private void Start() { Show(0); }
        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.digit0Key.wasPressedThisFrame) Show(0);
            if (k.digit1Key.wasPressedThisFrame) Show(1);
            if (k.digit2Key.wasPressedThisFrame) Show(2);
            if (k.digit3Key.wasPressedThisFrame) Show(3);
            if (k.digit4Key.wasPressedThisFrame) Show(4);
            if (k.digit5Key.wasPressedThisFrame) Show(5);
            if (k.digit6Key.wasPressedThisFrame) Show(6);
            if (k.gKey.wasPressedThisFrame) SetFlightScale(!flightScale);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !view || specimens == null || labels == null) return;
            GUI.Box(new Rect(12, 12, 510, 52), reviewTitle + " / " + (selected < 0 ? "overview" : labels[selected]));
            GUI.Label(new Rect(24, 34, 490, 24), "0 overview  |  1–" + specimens.Length + " specimen  |  G " + (flightScale ? "game scale (80)" : "full specimen"));
            if (selected >= 0) return;
            labelStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            for (int i = 0; i < specimens.Length; i++)
            {
                Vector3 p = view.WorldToScreenPoint(specimens[i].position + new Vector3(0f, 3f, -125f));
                if (p.z > 0) GUI.Box(new Rect(p.x - 100, Screen.height - p.y, 200, 25), labels[i], labelStyle);
            }
        }
    }
}
