using UnityEngine;

namespace AirCombat
{
    // Composition, radar and objective progress. Forward the existing serialized FX port.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-30)]
    public sealed class Mission01ReconEncounter : MonoBehaviour, IAirTargetEffects, IPrimaryObjectiveSource
    {
        [SerializeField] private Mission01LaunchSequence launch;
        [SerializeField] private FlightController player;
        [SerializeField] private WatcherTarget[] targets;
        [SerializeField] private float groundY;
        [SerializeField] private ImpactFxService productionImpacts;
        [SerializeField] private MissionForest productionForest;
        private bool forestReady;
        private DamageTrailPool damageFx;
        private AircraftRadar radar;
        private AirTargetCombatEffects airTargetEffects;
        private bool ready;
        public bool InFlight => ready && launch != null && launch.isActiveAndEnabled && launch.State == Mission01LaunchSequence.Phase.Flight;
        private DestroyTargetsObjective primaryObjective;
        public ObjectiveProgress PrimaryProgress => primaryObjective != null ? primaryObjective.Read() : default;
        public int Eliminated => PrimaryProgress.Destroyed;
#if UNITY_EDITOR
        public void ConfigureForAuthoring(Mission01LaunchSequence sequence, FlightController flight, WatcherTarget[] units, float floor)
        { launch = sequence; player = flight; targets = units; groundY = floor; }
        public void ConfigureProductionImpacts(ImpactFxService service) => productionImpacts = service;
        public void ConfigureProductionForest(MissionForest forest) => productionForest = forest;
#endif
        private void Start()
        {
            if (launch == null || player == null || targets == null || targets.Length != 3)
            { Debug.LogError("RE01: missing mission references.", this); enabled = false; return; }
            radar = player.GetComponent<AircraftRadar>();
            foreach (var target in targets)
            {
                if (target == null || !target.Initialize(CanRunTargets, this, player.CruiseSpeed * .23f, groundY))
                { Debug.LogError("RE01: invalid target authoring.", this); enabled = false; return; }
                radar?.Register(target);
            }
            var rig = FindAnyObjectByType<ArcadeCameraFollow>();
            airTargetEffects = new AirTargetCombatEffects(transform, player.transform,
                rig != null ? rig.GetComponent<Camera>() : null);
            BindProductionDestruction();
            primaryObjective = new DestroyTargetsObjective(targets);
            ready = true;
        }

        private void BindProductionDestruction()
        {
            // Explicit M01 opt-in; existing legacy compositions still work without it.
            if (!productionImpacts) return;
            if (!productionImpacts.isActiveAndEnabled || !MissionGroundSurface.TryGet(gameObject.scene, out _))
            { Debug.LogError("M01PROD03: invalid impact service or missing baked ground; keeping legacy Watcher effects.", this); return; }
            productionImpacts.SetFragmentVariant(3);
            damageFx = new DamageTrailPool(transform, productionImpacts.ParticleShader);
            if (!damageFx.IsActive || !damageFx.HasCrashFx)
            {
                Debug.LogError("M01PROD03: damage particle pools unavailable; keeping legacy Watcher effects.", this);
                damageFx.Dispose(); damageFx = null; return;
            }
            damageFx.PrepareSurfaceFx();
            var terrain = new CrashTerrainQuery(gameObject.scene);
            forestReady = productionForest && productionForest.Initialize(damageFx);
            if (productionForest && !forestReady)
                Debug.LogError("M01PROD04: invalid forest binding; retaining intact forest.", productionForest);
            var router = new GroundImpactRouter(null, null, terrain: terrain, terrainFx: damageFx,
                productionForest: forestReady ? productionForest : null);
            foreach (var target in targets)
                if (!target.BindProductionDestruction(damageFx, transform, router, terrain))
                    Debug.LogError("M01PROD03: invalid production destruction binding on " + target.name, target);
        }

        private bool CanRunTargets() => this != null && isActiveAndEnabled && InFlight;

        private void Update()
        {
            if (!ready || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (MissionRetry.WasRequestedThisFrame(gameObject.scene))
            {
                // The mission has already reset the player and SAMs this frame.
                foreach (var round in FindObjectsByType<BallisticProjectile>())
                    if (round.gameObject.scene == gameObject.scene && round.IsOwnedBy(player.transform))
                    { round.enabled = false; Destroy(round.gameObject); }
                airTargetEffects?.Reset();
                if (productionImpacts) productionImpacts.Clear();
                damageFx?.Clear();
                if (forestReady && productionForest) productionForest.ResetForest();
            }
            else if (forestReady && productionForest)
                productionForest.Tick(Time.deltaTime);
        }

        // Keep the existing scene reference for Overlord and Watcher bindings.
        // The actual particle/audio resources and emission policy live in the service.
        public void AirBurst(Vector3 p, Vector3 forward) => airTargetEffects?.AirBurst(p, forward);
        public void GroundBurst(Vector3 p, Vector3 forward) => airTargetEffects?.GroundBurst(p, forward);
        public void EmitSmoke(Vector3 p, bool burning) => airTargetEffects?.EmitSmoke(p, burning);

        private void OnDestroy()
        {
            if (radar != null && targets != null) foreach (var t in targets) if (t != null) radar.Unregister(t);
            airTargetEffects?.Dispose();
            airTargetEffects = null;
            damageFx?.Dispose();
            damageFx = null;
        }
    }
}
