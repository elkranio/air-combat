using UnityEngine;

namespace AirCombat
{
    // M04 composition only. The existing Jackal actor owns both the staged
    // launch and combat, and M04ShipTrial owns this encounter's lifecycle.
    [DisallowMultipleComponent]
    public sealed class M04Scramble : MonoBehaviour
    {
        [SerializeField] private GameObject jackalPrefab;
        [SerializeField] private Transform runway;
        [SerializeField] private Vector3 zoneCenter = new Vector3(0f, 0f, -85f);
        [SerializeField, Min(1f)] private float zoneRadius = 430f;
        [SerializeField, Min(0f)] private float friendlyAvoidRadius = 500f;
        [SerializeField] private JackalCombatSettings settings = new JackalCombatSettings();
        private JackalCombat fighters;
        private PlayerHitPoints player;
        private float altitude, messageRemaining;
        private bool triggered, ready;
        private GUIStyle label;

        public Vector3 ZoneCenter => zoneCenter;
        public float ZoneRadius => zoneRadius;
        public Transform MapRunway => runway;

#if UNITY_EDITOR
        public void ConfigureForAuthoring(GameObject prefab, Transform enemyRunway)
        { jackalPrefab = prefab; runway = enemyRunway; }
#endif
        internal bool Bind(PlayerHitPoints health, AircraftRadar radar, CombatHitFeedback feedback, float cruiseAltitude)
        {
            if (!health || !radar || !feedback || !jackalPrefab || !runway) return false;
            player = health; altitude = cruiseAltitude;
            // No AAM in M04; physical AC01 contact remains unchanged.
            var launch = GetComponent<M04AirfieldLaunch>();
            if (!launch || !launch.MapRunway) return false;
            fighters = new JackalCombat(transform, jackalPrefab, health, radar, null, feedback, settings,
                2000f, new Rect(-2000f,-1400f,4000f,2800f), launch.MapRunway.position, friendlyAvoidRadius);
            return true;
        }
        internal bool Restart()
        {
            triggered = false; messageRemaining = 0f;
            ready = fighters != null && fighters.Restart(3, runway, altitude);
            return ready;
        }
        internal void Tick(float dt)
        {
            if (!ready || dt <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            messageRemaining = Mathf.Max(0f, messageRemaining - dt);
            Vector3 delta = player.transform.position - zoneCenter; delta.y = 0f;
            if (!triggered && delta.sqrMagnitude <= zoneRadius * zoneRadius)
            {
                triggered = true; messageRemaining = 7f;
                fighters.Scramble();
            }
            fighters.Tick(dt);
        }
        internal void Clear()
        {
            ready = false; triggered = false; messageRemaining = 0f;
            fighters?.Clear();
        }
        private void OnDisable() => Clear();
        private void OnGUI()
        {
            if (!ready || !triggered || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float w = Mathf.Min(630f, Screen.width - 24f);
            var r = new Rect((Screen.width-w)*.5f, 12f, w, 30f);
            string text = messageRemaining > 0f ? "COMMS: Three enemy fighters scrambling!" :
                $"JACKAL  |  AIRBORNE {fighters.AirborneCount}  |  ALIVE {fighters.AliveCount}/3";
            GUI.Box(r, GUIContent.none); GUI.Label(r, text, label);
        }
    }
}
