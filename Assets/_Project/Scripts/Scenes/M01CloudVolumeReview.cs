using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class M01CloudVolumeReview : MonoBehaviour
    {
        public static readonly string[] Names = { "OFF", "A / Compact", "B / Billows", "C / Bank", "D / Crown" };
        [SerializeField] GameObject[] groups;
        [SerializeField] Transform[] seamAnchors, peakAnchors;
        [SerializeField] Vector3 seamCenter, peakCenter;
        [SerializeField, Range(0,4)] int selected = 2;
        [SerializeField, Range(-1,1)] int elevation;
        public Vector3 SeamCenter => seamCenter + Vector3.up * (elevation * 6f);
        public Vector3 PeakCenter => peakCenter + Vector3.up * (elevation * 6f);
        public int Selected => selected;
        public int Elevation => elevation;
        public void Configure(GameObject[] choices, Transform[] seams, Transform[] peaks, Vector3 seam, Vector3 peak)
        {
            groups = choices; seamAnchors = seams; peakAnchors = peaks;
            seamCenter = seam; peakCenter = peak;
            Select(2, 0);
        }
        public void Select(int mode, int height = 0)
        {
            if (mode < 0 || mode > 4 || height < -1 || height > 1 || groups == null || groups.Length != 4 ||
                seamAnchors == null || seamAnchors.Length != 4 || peakAnchors == null || peakAnchors.Length != 4)
                throw new System.ArgumentException("CLOUD02: expected mode 0..4, elevation -1..1 and four families.");
            selected = mode; elevation = height;
            for (int i = 0; i < 4; i++)
            {
                if (!groups[i] || !seamAnchors[i] || !peakAnchors[i]) throw new System.InvalidOperationException("CLOUD02: missing variant.");
                seamAnchors[i].position = SeamCenter;
                peakAnchors[i].position = PeakCenter;
                groups[i].SetActive(i + 1 == selected);
            }
        }
#if UNITY_EDITOR
        void Start() => Select(selected, elevation);
        void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.f5Key.wasPressedThisFrame) Select(0, elevation);
            if (k.f6Key.wasPressedThisFrame) Select(1, elevation);
            if (k.f7Key.wasPressedThisFrame) Select(2, elevation);
            if (k.f8Key.wasPressedThisFrame) Select(3, elevation);
            if (k.f9Key.wasPressedThisFrame) Select(4, elevation);
            if (k.f10Key.wasPressedThisFrame) Select(selected, elevation == 1 ? -1 : elevation + 1);
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(8, Screen.height-115, 425, 54), "CLOUD02  " + Names[selected] +
                " / STATIC / height " + (elevation * 6) + "u\nF5 OFF | F6 A | F7 B | F8 C | F9 D | F10 height");
        }
#endif
    }
}
