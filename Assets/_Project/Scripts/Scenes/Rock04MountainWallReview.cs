using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class Rock04MountainWallReview : MonoBehaviour
    {
        public enum View { Front, Game, Rear, Top, End }

        [Serializable]
        public sealed class Site
        {
            public string title;
            public Transform root;
            public Transform lynx;
            public Vector3 subject;
            public float span;
        }

        [SerializeField] private Camera surveyCamera;
        [SerializeField] private CombatCameraRig gameRig;
        [SerializeField] private Site[] sites;
        [SerializeField] private Vector3 overviewCenter;

        private static readonly string[] Views = { "Low", "Game", "Rear", "Top", "End" };
        private readonly HashSet<KeyCode> heldKeys = new();
        private int selected;
        private View view;
        private bool showControls = true;

        public void Configure(Camera survey, CombatCameraRig rig, Site[] stations, Vector3 center)
        {
            surveyCamera = survey;
            gameRig = rig;
            sites = stations;
            overviewCenter = center;
            ShowOverview();
        }

        public Camera ActiveCamera => selected > 0 && view == View.Game ? gameRig.ViewCamera : surveyCamera;
        public int Selected => selected;

        private void Start() => Select(0, View.Front);

        public void Select(int station, View angle)
        {
            if (station < 0 || station > sites.Length) throw new ArgumentOutOfRangeException(nameof(station));
            selected = station;
            view = station == 0 ? View.Front : angle;
            for (int i = 0; i < sites.Length; i++)
                sites[i].root.gameObject.SetActive(station == 0 || i + 1 == station);

            bool game = station != 0 && view == View.Game;
            surveyCamera.gameObject.SetActive(!game);
            gameRig.gameObject.SetActive(game);
            if (station == 0) { ShowOverview(); return; }

            Site site = sites[station - 1];
            if (game)
            {
                gameRig.transform.position = site.lynx.position + Vector3.up * 138f;
                gameRig.BindPlayer(site.lynx, null);
                gameRig.GetComponent<ArcadeCameraFollow>().SnapToAircraft();
                return;
            }

            Vector3 offset;
            switch (view)
            {
                case View.Rear: offset = new Vector3(.35f, .29f, .96f); break;
                case View.Top: offset = new Vector3(.08f, 1.53f, -.12f); break;
                case View.End: offset = new Vector3(-.96f, .20f, -.37f); break;
                default: offset = new Vector3(-.24f, .09f, -1.03f); break;
            }
            if (station == sites.Length && view == View.Front) offset = new Vector3(-.72f, .20f, -.10f);
            if (station == sites.Length && view == View.End) offset = new Vector3(.84f, .24f, -.18f);
            surveyCamera.orthographic = false;
            Aim(site.root.position + site.subject, offset * site.span);
        }

        private void ShowOverview()
        {
            surveyCamera.orthographic = true;
            surveyCamera.orthographicSize = 532f;
            Aim(overviewCenter, new Vector3(-140f, 1110f, -1130f));
        }

        private void Aim(Vector3 target, Vector3 offset)
        {
            surveyCamera.transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
        }

        private void Update()
        {
            if (ActiveCamera != surveyCamera) return;
            Transform cameraTransform = surveyCamera.transform;
            float speed = heldKeys.Contains(KeyCode.LeftShift) || heldKeys.Contains(KeyCode.RightShift) ? 240f : 65f;
            Vector3 motion = cameraTransform.forward * Axis(KeyCode.W, KeyCode.S) +
                cameraTransform.right * Axis(KeyCode.D, KeyCode.A) + Vector3.up * Axis(KeyCode.E, KeyCode.Q);
            cameraTransform.position += Vector3.ClampMagnitude(motion, 1f) * (speed * Time.unscaledDeltaTime);
        }

        private int Axis(KeyCode positive, KeyCode negative) =>
            (heldKeys.Contains(positive) ? 1 : 0) - (heldKeys.Contains(negative) ? 1 : 0);

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) heldKeys.Clear();
        }

        private void ReviewInput(Event input)
        {
            KeyCode key = input.keyCode;
            if (input.type == EventType.KeyUp) heldKeys.Remove(key);
            if (input.type == EventType.KeyDown && heldKeys.Add(key))
            {
                if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha0 + sites.Length)
                    Select(key - KeyCode.Alpha0, View.Front);
                else if (selected > 0 && key >= KeyCode.F1 && key <= KeyCode.F5)
                    Select(selected, (View)(key - KeyCode.F1));
                else if (key == KeyCode.R) Select(selected, view);
                else if (key == KeyCode.H) showControls = !showControls;
            }

            if (ActiveCamera != surveyCamera) return;
            Transform cameraTransform = surveyCamera.transform;
            if (input.type == EventType.MouseDrag && input.button == 1)
            {
                Vector2 delta = input.delta * .18f;
                Vector3 angles = cameraTransform.eulerAngles;
                float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x) + delta.y, -89f, 89f);
                cameraTransform.rotation = Quaternion.Euler(pitch, angles.y + delta.x, 0f);
                input.Use();
            }
            if (input.type == EventType.ScrollWheel)
            {
                float scroll = input.delta.y;
                if (surveyCamera.orthographic)
                    surveyCamera.orthographicSize = Mathf.Clamp(surveyCamera.orthographicSize + scroll * 7f, 12f, 1400f);
                else
                    cameraTransform.position -= cameraTransform.forward * (scroll * 5f);
                input.Use();
            }
        }

        private void OnGUI()
        {
            ReviewInput(Event.current);
            if (!showControls) return;
            GUILayout.BeginArea(new Rect(12, 12, Mathf.Max(260f, Screen.width - 24f), selected == 0 ? 56f : 78f), GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0  Overview")) Select(0, View.Front);
            for (int i = 0; i < sites.Length; i++)
                if (GUILayout.Button(sites[i].title)) Select(i + 1, View.Front);
            GUILayout.EndHorizontal();

            if (selected > 0)
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < Views.Length; i++)
                    if (GUILayout.Button("F" + (i + 1) + "  " + Views[i])) Select(selected, (View)i);
                GUILayout.EndHorizontal();
            }

            GUILayout.Label(ActiveCamera == surveyCamera
                ? "WASD move   Q/E altitude   RMB look   Wheel zoom   Shift fast   R reset view   H hide"
                : "Arcade camera   Size 80   Lynx at Y78   F1 / F3–F5 return to free camera   H hide");
            GUILayout.EndArea();
        }
    }
}
