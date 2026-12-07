using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // SUB08: standalone waterline and launch presentation review, not combat.
    public sealed class MorayArtReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform display;
        [SerializeField] private GameObject sea;
        private bool gameScale, hideSea;
        private float yaw;
        private Transform leftCover, rightCover;
        private MorayRoundPreview round;
        private MorayUnderwaterSilhouette silhouette;
        private Vector3 surfacePosition;
        private float coverAge, cycleAge, depth;
        private bool cycling;
        private const float OpenSeconds = .65f;
        private const float OpenHold = .35f;
        private const float ExposedSeconds = 2.5f;
        private const float CloseSeconds = .75f;
        private const float Slide = 1.56f;
        private const float LaunchBeat = OpenSeconds + OpenHold;
        private const float CloseBeat = LaunchBeat + ExposedSeconds;
        private const float EndBeat = CloseBeat + CloseSeconds;
        private const float SubmergedDepth = 6f;
        private const float RiseSeconds = 1.25f;
        private const float SettleSeconds = .35f;
        private const float DiveDelay = .25f;
        private const float DiveSeconds = 1.35f;
        private const float SurfaceBeat = RiseSeconds + SettleSeconds;
        private const float DiveBeat = SurfaceBeat + EndBeat + DiveDelay;
        private const float CycleEnd = DiveBeat + DiveSeconds;

        private void Awake()
        {
            if (!display) return;
            surfacePosition = display.position;
            leftCover = display.Find("CoverLeft");
            rightCover = display.Find("CoverRight");
            var prop = display.Find("MorayRound");
            if (prop) round = new MorayRoundPreview(prop);
            else Debug.LogWarning("SUB05: rebuild Moray to add the round prop.", this);
            if (leftCover && rightCover && sea)
                silhouette = new MorayUnderwaterSilhouette(display, leftCover, rightCover, sea.transform.position.y);
            ResetCycle();
        }

        public void Configure(Camera camera, Transform model, GameObject floor)
        {
            view=camera; display=model; sea=floor;
            Apply();
        }

        private void Update()
        {
            var keys=Keyboard.current;
            if (Application.isFocused && keys!=null)
            {
                bool changed=false;
                if (keys.f6Key.wasPressedThisFrame) { gameScale=!gameScale; changed=true; }
                // Avoid rotating the parent while a launch preview is running.
                if (!cycling && keys.f7Key.wasPressedThisFrame) { yaw=Mathf.Repeat(yaw+45f,360f); changed=true; }
                if (keys.f8Key.wasPressedThisFrame) { hideSea=!hideSea; changed=true; }
                if (keys.rKey.wasPressedThisFrame)
                {
                    gameScale=hideSea=false; yaw=0; changed=true;
                    ResetCycle();
                }
                else if (keys.f9Key.wasPressedThisFrame && !cycling && leftCover && rightCover && round != null)
                {
                    ResetCycle();
                    cycling=true;
                }
                // Quick static comparison, without triggering a launch.
                else if (keys.f10Key.wasPressedThisFrame && !cycling && display)
                {
                    SetDepth(depth > .01f ? 0f : SubmergedDepth);
                }
                if (changed) Apply();
            }
            // Continue an active animation even if the Game window loses focus.
            if (!cycling) return;
            float dt = Mathf.Max(0f, Time.deltaTime);
            cycleAge = Mathf.Min(cycleAge + dt, CycleEnd);
            float previousCoverAge = coverAge;
            coverAge = Mathf.Clamp(cycleAge - SurfaceBeat, 0f, EndBeat);
            float opening = coverAge < OpenSeconds ? Mathf.SmoothStep(0f, 1f, coverAge / OpenSeconds) :
                coverAge < CloseBeat ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (coverAge - CloseBeat) / CloseSeconds);
            ApplyCovers(opening);
            // Sample the accepted round only with the vessel in its surfaced pose.
            // A large frame may cross the end of the entire cover cycle.
            SetDepth(cycleAge < RiseSeconds ? SubmergedDepth * (1f - Mathf.SmoothStep(0f, 1f, cycleAge / RiseSeconds)) : 0f);
            if (coverAge >= LaunchBeat && previousCoverAge < EndBeat)
                round.Sample(coverAge - LaunchBeat);
            if (cycleAge >= DiveBeat)
                SetDepth(SubmergedDepth * Mathf.SmoothStep(0f, 1f, (cycleAge - DiveBeat) / DiveSeconds));
            if (cycleAge >= CycleEnd)
            {
                cycling=false;
                round.Reset();
            }
        }

        private void ResetCycle()
        {
            cycling=false; cycleAge=coverAge=0f;
            ApplyCovers(0f);
            round?.Reset();
            SetDepth(SubmergedDepth);
        }

        private void OnDestroy()
        {
            round?.Dispose();
            silhouette?.Dispose();
        }

        private void Apply()
        {
            if (view) view.orthographicSize=gameScale?80f:24f;
            if (display) display.localRotation=Quaternion.Euler(0,yaw,0);
            if (sea) sea.SetActive(!hideSea);
            RefreshSilhouette();
        }

        private void SetDepth(float value)
        {
            depth = value;
            if (display) display.position = surfacePosition - Vector3.up * depth;
            RefreshSilhouette();
        }

        private void RefreshSilhouette()
        {
            // Matte water occludes the real hull; a separate soft-edged footprint
            // conveys the underwater position. It is not a second physical actor.
            if (silhouette != null)
                silhouette.Sample(display, hideSea ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, SubmergedDepth, depth)));
        }

        private void ApplyCovers(float amount)
        {
            if (leftCover) leftCover.localPosition = Vector3.left * (Slide * amount);
            if (rightCover) rightCover.localPosition = Vector3.right * (Slide * amount);
        }

        private string CoverStatus()
        {
            if (!leftCover || !rightCover || round == null) return "REBUILD MODEL";
            if (!cycling) return depth > .01f ? "SUBMERGED" : "SURFACED / CLOSED";
            if (cycleAge < RiseSeconds) return "SURFACING";
            if (cycleAge < SurfaceBeat) return "SETTLING";
            if (cycleAge >= DiveBeat) return "DIVING";
            if (coverAge >= EndBeat) return "CLOSED / PREPARE TO DIVE";
            if (coverAge < OpenSeconds) return "OPENING";
            if (coverAge < LaunchBeat) return "OPEN";
            if (coverAge < LaunchBeat + .18f) return "LAUNCH";
            if (coverAge < CloseBeat) return "EXPOSED";
            return "CLOSING";
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,580,105),GUIContent.none);
            GUI.Label(new Rect(22,16,550,22),"SUB08 / MORAY — surface and dive preview");
            GUI.Label(new Rect(22,39,550,22),$"F6 {(gameScale?"GAME":"CLOSE")}  |  F7 TURN (idle)  |  F8 SEA  |  F9 CYCLE");
            GUI.Label(new Rect(22,62,550,22),$"F10 STATIC VIEW  |  R RESET  |  {CoverStatus()}");
            GUI.Label(new Rect(22,85,550,18),$"DEPTH: {depth:F1}u  |  {(silhouette != null && silhouette.Ready ? "SILHOUETTE OK" : "NO SILHOUETTE")}");
        }
    }
}
