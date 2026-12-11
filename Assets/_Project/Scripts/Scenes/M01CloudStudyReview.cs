using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Only the authored comparison scene uses this controller. No weather or gameplay service.
    [DisallowMultipleComponent]
    public sealed class M01CloudStudyReview : MonoBehaviour
    {
        public static readonly string[] Names = { "OFF", "A / Faceted solid", "B / Three layers", "C / Density flow", "D / Hybrid" };
        [SerializeField] private GameObject[] variants;
        [SerializeField] private Vector3 seamCenter, peakCenter;
        [SerializeField, Range(0,4)] private int selected = 2;
        private bool moving = true;
        private float clock;
        private static readonly int ClockId = Shader.PropertyToID("_TridentCloudTime");
        public Vector3 SeamCenter => seamCenter;
        public Vector3 PeakCenter => peakCenter;
        public int Selected => selected;

        public void Configure(GameObject[] choices, Vector3 seam, Vector3 peak)
        {
            variants = choices; seamCenter = seam; peakCenter = peak;
            Select(2, 0f);
        }
        public void Select(int mode, float time)
        {
            if (variants == null || variants.Length != 4 || mode < 0 || mode > 4 || float.IsNaN(time) || float.IsInfinity(time))
                throw new System.ArgumentException("CLOUD01: expected variant 0..4 and finite time.");
            selected = mode; clock = time;
            for (int i = 0; i < variants.Length; i++)
                if (variants[i]) variants[i].SetActive(i + 1 == selected);
            Shader.SetGlobalFloat(ClockId, clock);
        }
#if UNITY_EDITOR
        private void OnEnable() { Shader.SetGlobalFloat(ClockId, clock); }
        private void Start() { Select(selected, clock); }
        private void Update()
        {
            var k = Keyboard.current;
            if (k != null && Application.isFocused)
            {
                if (k.f5Key.wasPressedThisFrame) Select(0, clock);
                if (k.f6Key.wasPressedThisFrame) Select(1, clock);
                if (k.f7Key.wasPressedThisFrame) Select(2, clock);
                if (k.f8Key.wasPressedThisFrame) Select(3, clock);
                if (k.f9Key.wasPressedThisFrame) Select(4, clock);
                if (k.f10Key.wasPressedThisFrame) moving = !moving;
            }
            if (moving) clock += Time.unscaledDeltaTime;
            Shader.SetGlobalFloat(ClockId, clock);
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(8, Screen.height-115, 425, 54),
                "CLOUD01  " + Names[selected] + (moving ? "  / FLOW" : "  / FROZEN") +
                "\nF5 OFF | F6 A | F7 B | F8 C | F9 D | F10 freeze");
        }
        private void OnDisable() { Shader.SetGlobalFloat(ClockId, 0f); }
#endif
    }
}
