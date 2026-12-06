using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class CarrierComparisonSandbox : MonoBehaviour
    {
        internal enum View { Game, Top, Bow, Stern, Profile, Lift }

        private const float LiftDuration = 2.2f;

        [SerializeField] private Transform[] carriers;
        [SerializeField] private Camera comparisonCamera;
        [SerializeField] private GameObject lynxReference;

        private readonly Transform[] lifts = new Transform[3];
        private readonly Vector3[] upper = new Vector3[3], lower = new Vector3[3];
        private readonly float[] travel = new float[3];
        private readonly bool[] raised = new bool[3];
        private static readonly string[] Names = { "DC01 Baseline", "A / Naval Carrier", "B / Dominion Assault Carrier" };
        private static readonly string[] Views = { "Game camera", "Top", "Bow quarter", "Stern quarter", "Profile", "Lift close-up" };
        private int active;
        private View view;
        private bool ready;
        private GUIStyle title, help;

#if UNITY_EDITOR
        public void Configure(Transform[] models, Camera camera, GameObject lynx)
        {
            carriers = models;
            comparisonCamera = camera;
            lynxReference = lynx;
            CameraPose(camera, View.Game);
        }
#endif

        private void Start()
        {
            if (!comparisonCamera || carriers == null || carriers.Length != Names.Length)
            {
                Debug.LogError("DC11 comparison requires three carriers and one camera.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < carriers.Length; i++)
            {
                lifts[i] = carriers[i].Find("GroupLift");
                var marker = carriers[i].Find("LiftLower");
                if (!lifts[i] || !marker || marker.parent != lifts[i].parent)
                {
                    Debug.LogError($"DC11 comparison cannot find the lift for {Names[i]}.", this);
                    enabled = false;
                    return;
                }
                upper[i] = lifts[i].localPosition;
                lower[i] = marker.localPosition;
                lifts[i].localPosition = lower[i];
            }
            ready = true;
            Select(0);
            SetView(View.Game);
        }

        private void Update()
        {
            if (!ready) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Select(0);
                else if (keys.digit2Key.wasPressedThisFrame) Select(1);
                else if (keys.digit3Key.wasPressedThisFrame) Select(2);
                if (keys.vKey.wasPressedThisFrame) SetView((View)(((int)view + 1) % Views.Length));
                if (keys.cKey.wasPressedThisFrame) SetView(view == View.Lift ? View.Game : View.Lift);
                if (keys.f6Key.wasPressedThisFrame) ToggleLift();
                if (keys.rKey.wasPressedThisFrame) ResetLift();
            }
            AdvanceLift(Time.deltaTime);
        }

        private void Select(int selected)
        {
            active = selected;
            for (int i = 0; i < carriers.Length; i++) carriers[i].gameObject.SetActive(i == selected);
        }

        private void ToggleLift() => raised[active] = !raised[active];

        private void ResetLift()
        {
            raised[active] = false;
            travel[active] = 0;
            lifts[active].localPosition = lower[active];
        }

        private void AdvanceLift(float dt)
        {
            float target = raised[active] ? 1f : 0f;
            float t = Mathf.MoveTowards(travel[active], target, dt / LiftDuration);
            travel[active] = t;
            lifts[active].localPosition = Vector3.Lerp(lower[active], upper[active], Mathf.SmoothStep(0f, 1f, t));
        }

        private void SetView(View next)
        {
            view = next;
            if (lynxReference) lynxReference.SetActive(view == View.Game);
            CameraPose(comparisonCamera, view);
        }

        internal static void CameraPose(Camera camera, View view)
        {
            Vector3 focus;
            float pitch, yaw, size;
            switch (view)
            {
                case View.Top:     pitch=90; yaw=20;  size=170; focus=new Vector3(0,20,0); break;
                case View.Bow:     pitch=27; yaw=146; size=108; focus=new Vector3(0,24,0); break;
                case View.Stern:   pitch=29; yaw=59;  size=108; focus=new Vector3(0,21,0); break;
                case View.Profile: pitch=11; yaw=110; size=109; focus=new Vector3(0,20,0); break;
                case View.Lift:    pitch=61; yaw=32;  size=45;  focus=new Vector3(0,22,0); break;
                default:           pitch=50; yaw=0;   size=80;  focus=new Vector3(0,43,-21); break;
            }
            Quaternion rotation = Quaternion.Euler(pitch,yaw,0);
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.farClipPlane = Mathf.Max(4000f, camera.farClipPlane);
            camera.transform.SetPositionAndRotation(focus - rotation*Vector3.forward* (244f / Mathf.Sin(Mathf.Max(29f,pitch)*Mathf.Deg2Rad)), rotation);
        }

        private void OnGUI()
        {
            if (!ready || Event.current.type != EventType.Repaint) return;
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
            help ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            GUI.Box(new Rect(16,16,450,86), GUIContent.none);
            GUI.Label(new Rect(28,22,420,26), Names[active],title);
            GUI.Label(new Rect(28,49,420,19), $"{Views[(int)view]}   ·   Lift {travel[active]:P0}",help);
            GUI.Label(new Rect(28,71,420,19), "1–3  model    V  camera    C  close-up    F6  lift    R  reset",help);
        }
    }
}
