using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class M01CloudArtReview : MonoBehaviour
    {
        public static readonly string[] MeshNames =
        {
            "A_Compact_Cumulus", "B_Elongated_Cumulus", "C_Layered_Cloud_Bank",
            "D_Broken_Cloud_Cluster", "E_Dense_Faceted_Cloud", "F_Mountain_Cloud"
        };

        public static string VariantName(int mode) => mode == 0 ? "Off" : MeshNames[mode - 1].Replace('_', ' ');

        [SerializeField] private GameObject[] groups;
        [SerializeField] private Transform[] peaks;
        [SerializeField] private Vector3 isolatedCenter, seamCenter, sunlitCenter, shadedCenter;
        [SerializeField] private int selected = 1, elevation;
        [SerializeField] private bool shaded;

        public int Selected => selected;
        public int Elevation => elevation;
        public bool Shaded => shaded;
        public Vector3 IsolatedCenter => isolatedCenter;
        public Vector3 SeamCenter => seamCenter;
        public Vector3 PeakCenter => (shaded ? shadedCenter : sunlitCenter) + 9 * elevation * Vector3.up;
        public Vector3 PeakFrameCenter => shaded
            ? shadedCenter + new Vector3(15, 0, 20)
            : sunlitCenter + new Vector3(-12, 0, 20);

        public void Configure(GameObject[] choices, Transform[] peakObjects, Vector3 isolated,
                              Vector3 seam, Vector3 sunlit, Vector3 shade)
        {
            groups = choices;
            peaks = peakObjects;
            isolatedCenter = isolated;
            seamCenter = seam;
            sunlitCenter = sunlit;
            shadedCenter = shade;
            Select(1, 0, false);
        }

        public void Select(int mode, int height, bool shade)
        {
            if (mode < 0 || mode > MeshNames.Length) throw new ArgumentOutOfRangeException(nameof(mode));
            if (height < -1 || height > 1) throw new ArgumentOutOfRangeException(nameof(height));

            selected = mode;
            elevation = height;
            shaded = shade;
            for (int i = 0; i < groups.Length; i++)
            {
                groups[i].SetActive(i + 1 == selected);
                peaks[i].position = PeakCenter;
            }
        }

#if UNITY_EDITOR
        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || !Application.isFocused) return;

            for (int i = 0; i <= MeshNames.Length; i++)
            {
                if (keys[(Key)((int)Key.F5 + i)].wasPressedThisFrame)
                    Select(i, elevation, shaded);
            }

            if (keys.f12Key.wasPressedThisFrame)
            {
                if (keys.shiftKey.isPressed) Select(selected, elevation, !shaded);
                else Select(selected, elevation == 1 ? -1 : elevation + 1, shaded);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(8, Screen.height - 105, 452, 49),
                $"CLOUD03  {VariantName(selected)}   |   Peak {(shaded ? "shade" : "sun")} {9 * elevation:+0;-0;0} m" +
                "\nF5 Off   F6–F11 A–F   F12 Height   Shift+F12 Side");
        }
#endif
    }
}
