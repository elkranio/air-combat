using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Standalone exterior and decorative launch timing review only.
    public sealed class MorayArtReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform display;
        [SerializeField] private GameObject sea;
        private bool gameScale, hideSea;
        private float yaw;
        private Transform leftCover, rightCover;
        private MorayRoundPreview round;
        private float coverAge;
        private bool cycling;
        private const float OpenSeconds = .65f;
        private const float OpenHold = .35f;
        private const float ExposedSeconds = 2.5f;
        private const float CloseSeconds = .75f;
        private const float Slide = 1.56f;
        private const float LaunchBeat = OpenSeconds + OpenHold;
        private const float CloseBeat = LaunchBeat + ExposedSeconds;
        private const float EndBeat = CloseBeat + CloseSeconds;

        private void Awake()
        {
            if (!display) return;
            leftCover = display.Find("CoverLeft");
            rightCover = display.Find("CoverRight");
            var prop = display.Find("MorayRound");
            if (prop) round = new MorayRoundPreview(prop);
            else Debug.LogWarning("SUB05: rebuild Moray to add the round prop.", this);
        }

        public void Configure(Camera camera, Transform model, GameObject floor)
        {
            view=camera; display=model; sea=floor;
            Apply();
        }
        private void Update()
        {
            var keys=Keyboard.current;
            if (!Application.isFocused || keys==null) return;
            bool changed=false;
            if (keys.f6Key.wasPressedThisFrame) { gameScale=!gameScale; changed=true; }
            if (keys.f7Key.wasPressedThisFrame) { yaw=Mathf.Repeat(yaw+45f,360f); changed=true; }
            if (keys.f8Key.wasPressedThisFrame) { hideSea=!hideSea; changed=true; }
            if (keys.f9Key.wasPressedThisFrame && leftCover && rightCover)
            {
                coverAge = 0f;
                cycling = true;
                ApplyCovers(0f);
                round?.Reset();
            }
            if (keys.rKey.wasPressedThisFrame)
            {
                gameScale=hideSea=false; yaw=0; changed=true;
                cycling=false; coverAge=0f; ApplyCovers(0f);
                round?.Reset();
            }
            if (changed) Apply();
            if (!cycling) return;
            coverAge = Mathf.Min(coverAge + Time.deltaTime, EndBeat);
            float opening = coverAge < OpenSeconds ? Mathf.SmoothStep(0f, 1f, coverAge / OpenSeconds) :
                coverAge < CloseBeat ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (coverAge - CloseBeat) / CloseSeconds);
            ApplyCovers(opening);
            if (coverAge >= LaunchBeat) round?.Sample(coverAge - LaunchBeat);
            if (coverAge >= EndBeat) cycling=false;
        }
        private void OnDestroy() => round?.Dispose();

        private void Apply()
        {
            if (view) view.orthographicSize=gameScale?80f:24f;
            if (display) display.localRotation=Quaternion.Euler(0,yaw,0);
            if (sea) sea.SetActive(!hideSea);
        }
        private void ApplyCovers(float amount)
        {
            if (leftCover) leftCover.localPosition = Vector3.left * (Slide * amount);
            if (rightCover) rightCover.localPosition = Vector3.right * (Slide * amount);
        }
        private string CoverStatus()
        {
            if (!leftCover || !rightCover || round == null) return "REBUILD MODEL";
            if (!cycling) return "CLOSED";
            if (coverAge < OpenSeconds) return "OPENING";
            if (coverAge < LaunchBeat) return "OPEN";
            if (coverAge < LaunchBeat + .18f) return "LAUNCH";
            if (coverAge < CloseBeat) return "EXPOSED";
            return "CLOSING";
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,470,82),GUIContent.none);
            GUI.Label(new Rect(22,16,410,22),"SUB06 / MORAY — vertical launch preview");
            GUI.Label(new Rect(22,39,450,22),$"F6 {(gameScale?"GAME":"CLOSE")}  |  F7 TURN  |  F8 SEA  |  F9 CYCLE  |  R RESET");
            GUI.Label(new Rect(22,62,450,22), $"COVERS: {CoverStatus()}");
        }
    }
}
