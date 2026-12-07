using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class MoraySandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject morayPrefab;
        [SerializeField] private Collider waterPlane;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField] private MoraySandboxTuning tuning = new MoraySandboxTuning();
        [Header("Moray-only arcade rounds")]
        [SerializeField] private MoraySandboxRoundTuning roundTuning = new MoraySandboxRoundTuning();
        private readonly List<MoraySandboxRound> rounds = new List<MoraySandboxRound>();
        private PlayerWeaponTrigger input;
        private int roundHits;
        private bool defeated;
        private readonly List<MoraySandboxUnit> units = new List<MoraySandboxUnit>(3);
        private JetAssembly player;
        private AircraftRadar radar;
        private PlayerHitPoints playerHealth;
        private FlightController flight;
        private CombatHitFeedback feedback;
        private ArcadeBombLauncher bomb;
        private bool bound;

        public string DebugStatus
        {
            get
            {
                if (!bound) return "MORAY / NOT BOUND";
                int alive = 0, shots = 0;
                foreach (var unit in units) { if (unit.Alive) alive++; shots += unit.Launches; }
                return $"MORAY {alive}/3 | AA {roundHits}/{shots} | {bomb.Status}";
            }
        }

#if UNITY_EDITOR
        public void Configure(GameObject prefab, Collider surface, GaussWeapon primary)
        { morayPrefab = prefab; waterPlane = surface; gauss = primary; }
#endif

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            if (bound) return;
            if (!aircraft || !camera || !sensor || !health || !gauss || !waterPlane || !morayPrefab ||
                !morayPrefab.transform.Find("CoverLeft") || !morayPrefab.transform.Find("CoverRight") ||
                !morayPrefab.transform.Find("MorayRound") || !aircraft.TryGetComponent<FlightController>(out flight) ||
                !aircraft.TryGetComponent<PlayerWeaponTrigger>(out var trigger) ||
                !aircraft.TryGetComponent<AircraftTeam>(out var team))
            { Debug.LogError("SUB09: incomplete sandbox binding; rebuild Moray if children are absent.", this); return; }
            player = aircraft; radar = sensor; playerHealth = health; input = trigger;
            team.SetSide(AircraftSide.Player);
            feedback = gameObject.AddComponent<CombatHitFeedback>();
            feedback.Bind(camera); feedback.Track(health, true);
            bomb = gameObject.AddComponent<ArcadeBombLauncher>();
            if (!bomb.Bind(flight, trigger, waterPlane, feedback))
            { Debug.LogError("SUB09: BOMB01 bind failed.", this); return; }
            trigger.ConfigureDualSlots(bomb);
            // Three overlapping, bounded game zones on an isolated flat sea.
            Vector3[] centers = { new Vector3(-80,0,180), new Vector3(0,0,180), new Vector3(80,0,180) };
            Vector3[] starts = { new Vector3(-130,0,25), new Vector3(0,0,105), new Vector3(130,0,25) };
            for (int i = 0; i < starts.Length; i++)
            {
                var actor = new GameObject($"SUB09 / Moray {i + 1:00}");
                actor.transform.SetParent(transform, false);
                var unit = actor.AddComponent<MoraySandboxUnit>();
                unit.Initialize(morayPrefab, tuning, centers[i], starts[i], i, this);
                units.Add(unit); radar.Register(unit);
            }
            bound = true;
            Restart();
        }

        private void Update()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!playerHealth.IsAlive) { StopOnDefeat(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            foreach (var unit in units) unit.Tick(dt, player.transform.position, units);
            Physics.SyncTransforms();
            bomb.TickProjectiles(dt);
        }

        internal void Fire(MoraySandboxUnit shooter, Transform loaded)
        {
            if (!bound || !playerHealth.IsAlive || !loaded) return;
            var prop = Instantiate(loaded.gameObject, loaded.position, loaded.rotation, transform);
            prop.name = "SUB10 / independent Moray round";
            prop.SetActive(true);
            rounds.Add(new MoraySandboxRound(prop.transform, shooter.transform, playerHealth, roundTuning,
                () => roundHits++, p => feedback.EmitInterceptionBurst(p, Vector3.up)));
        }

        private void LateUpdate()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!playerHealth.IsAlive) { StopOnDefeat(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f || rounds.Count == 0) return;
            Physics.SyncTransforms();
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                if (rounds[i].Tick(dt)) continue;
                rounds[i].Dispose(); rounds.RemoveAt(i);
            }
            if (!playerHealth.IsAlive) StopOnDefeat();
        }

        private void ClearRounds()
        {
            foreach (var round in rounds) round.Dispose();
            rounds.Clear();
        }

        private void StopOnDefeat()
        {
            if (defeated) return;
            defeated = true;
            ClearRounds(); bomb.CancelProjectiles();
            input.enabled = false; flight.enabled = false;
            player.GetComponent<Afterburner>()?.Tick(false, 0f);
        }

        public void Restart()
        {
            if (!bound) return;
            ClearRounds(); roundHits = 0; defeated = false;
            input.enabled = true; flight.enabled = true;
            gauss.ResetForTrial(Time.time); bomb.ResetTrial();
            playerHealth.ResetHealth(); feedback.ResetEffects();
            player.GetComponent<Afterburner>()?.RestoreForRetry();
            flight.SetInputSource(null); flight.PrepareCruiseHandover();
            foreach (var unit in units) unit.Restart();
            Physics.SyncTransforms();
        }

        public void SetAltitude(float altitude) { } // fixed waterline; each new round uses the player flight plane.

        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12f, 132f, 455f, 72f), GUIContent.none);
            GUI.Label(new Rect(22f, 136f, 430f, 22f), defeated ? "SUB10 / LYNX DOWN | R retry" : "SUB10 / Moray live rounds | RMB BOMB | R reset");
            GUI.Label(new Rect(22f, 158f, 430f, 22f), DebugStatus);
            GUI.Label(new Rect(22f, 180f, 430f, 22f), $"01 {units[0].Status}   |   02 {units[1].Status}   |   03 {units[2].Status}");
        }

        private void OnDisable() => ClearRounds();

        private void OnDestroy()
        {
            ClearRounds();
            if (radar) foreach (var unit in units) radar.Unregister(unit);
            units.Clear();
        }
    }
}
