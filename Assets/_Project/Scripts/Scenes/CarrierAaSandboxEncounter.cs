using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class CarrierAaSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private Transform carrier;
        [SerializeField] private Collider sea;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField] private CarrierAaLoadout loadout;
        private readonly CarrierAaSandboxSite[] sites = new CarrierAaSandboxSite[4];
        private readonly Transform[] sockets = new Transform[4];
        private CarrierAaFireCycle cycle;
        private System.Func<int, PlayerHitPoints> targetForSlot;
        private JetAssembly player;
        private FlightController flight;
        private AircraftRadar radar;
        private PlayerHitPoints health;
        private PlayerWeaponTrigger input;
        private CombatHitFeedback feedback;
        private ArcadeBombLauncher bomb;
        private SamWarningAudio warning;
        private bool bound, defeated;

        public int Remaining
        {
            get { int n = 0; foreach (var site in sites) if (site && site.Alive) n++; return n; }
        }
        public string DebugStatus => !bound ? "NOT BOUND" : defeated ? "LYNX DOWN / R RETRY" :
            $"AA {Remaining}/4 | SHOTS {cycle.Shots} | {(cycle.Selected >= 0 ? $"LOCK {cycle.Selected+1:00}" : "WAIT")} | {bomb.Status}";
#if UNITY_EDITOR
        public void Configure(Transform ship, Collider surface, GaussWeapon primary, CarrierAaLoadout profile)
        { carrier = ship; sea = surface; gauss = primary; loadout = profile; }
#endif
        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor, PlayerHitPoints hp, float halfExtent)
        {
            if (bound) return;
            if (!carrier || !sea || !gauss || !loadout || !loadout.IsConfigured || !aircraft || !camera || !sensor || !hp ||
                !aircraft.TryGetComponent(out flight) || !aircraft.TryGetComponent(out input) ||
                !aircraft.TryGetComponent<AircraftTeam>(out var team))
            { Debug.LogError("CARRIERAA02: incomplete sandbox binding. Run M05CarrierAaSandboxAuthoring.InstallLoadout in Edit Mode.", this); return; }
            var modules = new MeshFilter[4];
            for (int i = 0; i < sites.Length; i++)
            {
                var module = carrier.Find($"DefenseModule_{i+1:00}");
                sockets[i] = carrier.Find($"DefenseVisual_{i+1:00}");
                modules[i] = module ? module.GetComponent<MeshFilter>() : null;
                if (!modules[i] || !modules[i].sharedMesh || !sockets[i])
                { Debug.LogError($"CARRIERAA01: missing A2 defense slot {i+1}.", this); return; }
            }
            player = aircraft; radar = sensor; health = hp;
            team.SetSide(AircraftSide.Player);
            feedback = gameObject.AddComponent<CombatHitFeedback>();
            feedback.Bind(camera); feedback.Track(health, true);
            bomb = gameObject.AddComponent<ArcadeBombLauncher>();
            if (!bomb.Bind(flight, input, sea, feedback, carrier))
            { Debug.LogError("CARRIERAA01: BOMB04 binding failed.", this); return; }
            input.EquipDualSlots(gauss, bomb);
            for (int i = 0; i < sites.Length; i++)
            {
                sites[i] = modules[i].gameObject.AddComponent<CarrierAaSandboxSite>();
                sites[i].Initialize(modules[i].sharedMesh.bounds, loadout);
                radar.Register(sites[i]);
            }
            // The same red, player-local bearing vector and three-pulse audio as Picket.
            gameObject.AddComponent<EnemyMissileThreatHud>().BindSamCue(camera, aircraft.transform, CurrentWarning);
            warning = new SamWarningAudio(gameObject);
            cycle = new CarrierAaFireCycle(sites, sockets, loadout, radar, warning);
            targetForSlot = _ => health;
            bound = true;
            Restart();
        }
        private void Update()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!health.IsAlive) { StopOnDefeat(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Physics.SyncTransforms();
            bomb.TickProjectiles(dt);
            cycle.Tick(dt, targetForSlot);
        }
        private EnemyMissileStressTest.WarningCue? CurrentWarning()
        {
            if (!bound || defeated || !health || !health.IsAlive || cycle.Selected < 0 ||
                cycle.WarningStartedWorld < 0f || !cycle.Eligible(cycle.Selected, health)) return null;
            Vector3 bearing = sites[cycle.Selected].transform.position;
            bearing.y = player.transform.position.y;
            return new EnemyMissileStressTest.WarningCue(bearing, cycle.WarningStartedWorld);
        }
        private void StopOnDefeat()
        {
            if (defeated) return;
            defeated = true; cycle.Stop(); bomb.CancelProjectiles();
            input.enabled = false; flight.enabled = false;
            player.GetComponent<Afterburner>()?.Tick(false, 0f);
        }
        public void Restart()
        {
            if (!bound) return;
            cycle.Reset(); defeated = false;
            foreach (var site in sites) site.ResetSite();
            input.enabled = true; flight.enabled = true;
            gauss.ResetForTrial(Time.time); bomb.ResetTrial();
            health.ResetHealth(); feedback.ResetEffects();
            player.GetComponent<Afterburner>()?.RestoreForRetry();
            flight.SetInputSource(null); flight.PrepareCruiseHandover();
            Physics.SyncTransforms();
        }
        public void SetAltitude(float altitude) { }
        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12f,132f,500f,86f), GUIContent.none);
            GUI.Label(new Rect(22f,136f,480f,22f), "CARRIERAA01 / RMB BOMB | TAB MAP | R RETRY");
            GUI.Label(new Rect(22f,158f,480f,22f), DebugStatus);
            GUI.Label(new Rect(22f,180f,480f,22f), $"{cycle.Clock:F1}s | {cycle.LastShot}");
        }
        private void OnDisable() { cycle?.Stop(); }
        private void OnDestroy()
        {
            if (radar) foreach (var site in sites) if (site) radar.Unregister(site);
            warning?.Dispose();
        }
    }
}
