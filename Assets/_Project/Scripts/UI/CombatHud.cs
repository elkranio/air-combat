using UnityEngine;

namespace AirCombat
{
    // Prefab-level UI composition. No scene links are serialized in the prefab;
    // each scene supplies its own camera, aircraft instruments and radar sensor.
    [DisallowMultipleComponent]
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private FlightHud statusBar;
        [SerializeField] private RadarHud radarDisplay;
        [SerializeField] private WeaponHud weaponDisplay;
        [SerializeField] private TargetMarkerHud targetMarker;

        private MissionBoundaryGuard operationBoundary;
        private GUIStyle boundaryLabel;

        public TargetMarkerHud Marker => targetMarker;

        internal void BindCombatLoadout(PlayerWeaponTrigger source, PlayerHitPoints health)
        {
            if (weaponDisplay != null) weaponDisplay.Bind(source);
            if (targetMarker != null) targetMarker.BindCannonSight(source, health);
        }

        internal void BindPrimaryWeaponStatus(IWeaponHudStatus source)
        {
            if (weaponDisplay != null) weaponDisplay.BindPrimaryStatus(source);
        }

        internal void BindNavigationTarget(System.Func<Vector3?> target)
        {
            if (targetMarker != null) targetMarker.BindNavigationTarget(target, showOnScreen: true);
            if (radarDisplay != null) radarDisplay.BindNavigationTarget(target);
        }

        internal void BindOperationBoundary(MissionBoundaryGuard boundary)
        {
            operationBoundary = boundary;
            if (radarDisplay != null) radarDisplay.BindOperationBoundary(boundary);
        }

        // Shared screen presentation; the mission-owned guard remains the sole
        // source of warning level, distance, audio and boundary failure.
        private void OnGUI()
        {
            if (operationBoundary == null || operationBoundary.WarningLevel == 0 ||
                !Application.isFocused || Event.current.type != EventType.Repaint ||
                MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;

            int warningLevel = operationBoundary.WarningLevel;
            if (boundaryLabel == null) boundaryLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
            };
            boundaryLabel.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * .022f, 14f, 26f));
            float width = Mathf.Min(Screen.width * .92f, 660f);
            // Below the mission/debug panels and above landing/status HUD.
            var rect = new Rect((Screen.width - width) * .5f, Screen.height * .66f, width,
                Mathf.Max(36f, boundaryLabel.fontSize * 1.8f));
            Color previous = GUI.color;
            int previousDepth = GUI.depth;
            GUI.depth = -20;
            GUI.color = new Color(.035f, .045f, .055f, .82f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            Color ink = warningLevel == 2 ? new Color(1f, .32f, .25f) : new Color(1f, .79f, .35f);
            if (warningLevel == 2) ink.a = Mathf.Lerp(.68f, 1f, .5f + .5f * Mathf.Sin(Time.unscaledTime * 9f));
            GUI.color = ink;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            boundaryLabel.normal.textColor = ink;
            string message = warningLevel == 2 ? "RETURN TO COMBAT AREA" : "APPROACHING OPERATION BOUNDARY";
            GUI.Label(rect, $"{message}  /  {Mathf.CeilToInt(operationBoundary.WarningDistance)} m", boundaryLabel);
            GUI.color = previous;
            GUI.depth = previousDepth;
        }

        public void ConfigureParts(FlightHud bar, RadarHud radar)
        {
            statusBar = bar;
            radarDisplay = radar;
        }

        public void Bind(Camera camera, Afterburner boost, PlayerHitPoints hitPoints,
            AircraftRadar sensor, PlayerWeaponTrigger weapons = null)
        {
            if (statusBar == null || radarDisplay == null)
            {
                Debug.LogError("Combat HUD prefab has missing bar or radar components.", this);
                return;
            }
            statusBar.Bind(camera, boost, hitPoints);
            if (weaponDisplay != null) weaponDisplay.Bind(weapons);
            // Only oblique cameras need camera-relative radar presentation.
            // Legacy WeaponLab/GroundAttackLab stay north-up, unchanged.
            bool oblique = camera != null &&
                camera.GetComponent<ArcadeCameraFollow>() != null;
            if (targetMarker != null)
            {
                targetMarker.Bind(camera, oblique ? sensor : null);
                targetMarker.BindCannonSight(weapons, hitPoints);
            }
            radarDisplay.Bind(sensor, oblique ? camera : null);
        }
    }
}
