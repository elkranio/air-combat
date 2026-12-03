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
        [Header("M04 / bridge reinforcement trial")]
        [SerializeField] private bool bridgeWaveEnabled;
        [SerializeField] private Vector3 bridgeZoneCenter = new Vector3(1402.1f, 0f, 920.3f);
        [SerializeField, Min(1f)] private float bridgeZoneRadius = 520f;
        private JackalCombat fighters, bridgeFighters;
        private bool bridgeTriggered, bridgeLaunched;
        private float runwayClearTime;
        private PlayerHitPoints player;
        private float altitude, messageRemaining;
        private bool triggered, ready;
        private GUIStyle label;

        public Vector3 ZoneCenter => zoneCenter;
        public float ZoneRadius => zoneRadius;
        public Transform MapRunway => runway;
        public bool BridgeWaveEnabled => bridgeWaveEnabled;
        public Vector3 BridgeZoneCenter => bridgeZoneCenter;
        public float BridgeZoneRadius => bridgeZoneRadius;

#if UNITY_EDITOR
        public void ConfigureForAuthoring(GameObject prefab, Transform enemyRunway)
        { jackalPrefab = prefab; runway = enemyRunway; }
        public void EnableBridgeWave(Vector3 center, float radius)
        { bridgeZoneCenter = center; bridgeZoneRadius = radius; bridgeWaveEnabled = true; }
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
            if (bridgeWaveEnabled)
                bridgeFighters = new JackalCombat(transform, jackalPrefab, health, radar, null, feedback, settings,
                    2000f, new Rect(-2000f,-1400f,4000f,2800f), launch.MapRunway.position, friendlyAvoidRadius);
            return true;
        }
        internal bool Restart()
        {
            triggered = false; messageRemaining = 0f;
            bridgeTriggered = bridgeLaunched = false; runwayClearTime = 0f;
            bridgeFighters?.Clear();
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
            // A direct flight to the bridge must not leave the original queue
            // blocking the runway. Release that finite group first, then reserves.
            if (bridgeWaveEnabled && !bridgeTriggered)
            {
                Vector3 toBridge = player.transform.position - bridgeZoneCenter; toBridge.y = 0f;
                if (toBridge.sqrMagnitude <= bridgeZoneRadius * bridgeZoneRadius)
                {
                    bridgeTriggered = true;
                    if (!triggered)
                    { triggered = true; messageRemaining = 7f; fighters.Scramble(); }
                }
            }
            fighters.Tick(dt);
            // No second queue may appear until all surviving first-wave aircraft
            // have left the ground and the runway has had a small clearance gap.
            bool runwayClear = triggered && fighters.AirborneCount == fighters.AliveCount;
            runwayClearTime = runwayClear ? runwayClearTime + dt : 0f;
            if (bridgeTriggered && !bridgeLaunched && runwayClearTime >= 2.5f)
            {
                bridgeLaunched = true; // one attempt per sortie, including failure
                if (bridgeFighters != null && bridgeFighters.Restart(3, runway, altitude))
                { bridgeFighters.Scramble(); messageRemaining = 7f; }
                else
                { Debug.LogError("SCRAMBLE02: reserve initialization failed.", this); }
            }
            if (bridgeLaunched) bridgeFighters?.Tick(dt);
        }
        internal void Clear()
        {
            ready = false; triggered = false; messageRemaining = 0f;
            fighters?.Clear(); bridgeFighters?.Clear();
            bridgeTriggered = bridgeLaunched = false; runwayClearTime = 0f;
        }
        private void OnDisable() => Clear();
        private void OnGUI()
        {
            if (!ready || !triggered || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float w = Mathf.Min(630f, Screen.width - 24f);
            var r = new Rect((Screen.width-w)*.5f, 12f, w, 30f);
            string text = messageRemaining > 0f ? (bridgeLaunched ?
                "COMMS: Three more enemy fighters scrambling!" : "COMMS: Three enemy fighters scrambling!") :
                $"JACKAL  |  W1 {fighters.AliveCount}/3  AIR {fighters.AirborneCount}";
            if (messageRemaining <= 0f && bridgeWaveEnabled)
                text += bridgeLaunched ? $"  |  W2 {bridgeFighters?.AliveCount ?? 0}/3  AIR {bridgeFighters?.AirborneCount ?? 0}" :
                    bridgeTriggered ? "  |  W2 WAITING FOR RUNWAY" : "  |  W2 RESERVE";
            GUI.Box(r, GUIContent.none); GUI.Label(r, text, label);
        }
    }
}
