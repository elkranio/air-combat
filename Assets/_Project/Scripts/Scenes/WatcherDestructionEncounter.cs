using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox composition. Real RE01 targets, AC-01 and shared flight session.
    // The existing damage/death port stays intact until the later DAMAGE01 pass.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)] // Sync target poses after Watcher (-25), before rounds (0).
    public sealed class WatcherDestructionEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private WatcherTarget[] targets;
        [SerializeField] private AutocannonWeapon gun;
        [SerializeField] private ImpactFxService impacts;
        private JetAssembly player;
        private AircraftRadar radar;
        private PlayerHitPoints health;
        private FlightController flight;
        private AirTargetCombatEffects airFx;
        private DamageTrailPool damageFx;
        [SerializeField] private AircraftBreakupSet breakupSet;
        [SerializeField] private CrashForestReview forest;
        [SerializeField] private CrashSurfaceReview surfaces;
        [SerializeField] private GroundPropReview props;
        [SerializeField] private Collider bombGround;
        private ArcadeBombLauncher bomb;
        private GroundImpactRouter groundResponse;
#if UNITY_EDITOR
        public void ConfigureBreakup(AircraftBreakupSet set) => breakupSet = set;
        public void ConfigureForest(CrashForestReview value) => forest = value;
        public void ConfigureSurfaces(CrashSurfaceReview value) => surfaces = value;
        public void ConfigureGroundProps(GroundPropReview value, Collider ground)
        { props = value; bombGround = ground; }
#endif
        private Quaternion visualRest;
        private bool bound;
        private int initialShots, initialHits;

        public void Configure(WatcherTarget[] units, AutocannonWeapon cannon, ImpactFxService service)
        { targets = units; gun = cannon; impacts = service; }

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints playerHealth, float halfExtent)
        {
            if (bound) return;
            if (!aircraft || !camera || !sensor || !playerHealth || !gun || !impacts ||
                targets == null || targets.Length != 3 || !aircraft.TryGetComponent<FlightController>(out flight) ||
                !aircraft.TryGetComponent<PlayerWeaponTrigger>(out var trigger) ||
                !aircraft.TryGetComponent<AircraftTeam>(out var team))
            { Debug.LogError("HIT01: incomplete flight sandbox bindings.", this); return; }
            player = aircraft; radar = sensor; health = playerHealth;
            if (flight.Visual) visualRest = flight.Visual.localRotation;
            team.SetSide(AircraftSide.Player);
            trigger.EquipDualSlots(gun, null);
            airFx = new AirTargetCombatEffects(transform, player.transform, camera);
            damageFx = new DamageTrailPool(transform, impacts.ParticleShader);
            if (forest) forest.Initialize(damageFx);
            if (surfaces) surfaces.Initialize(damageFx);
            if (props) props.Initialize(damageFx);
            if (forest || surfaces || props) groundResponse = new GroundImpactRouter(forest,surfaces,props);
            if (props && bombGround)
            {
                bomb = gameObject.AddComponent<ArcadeBombLauncher>();
                if (bomb.Bind(flight,trigger,bombGround,null,contactReview: props,impactReview: OnBombImpact))
                    trigger.EquipDualSlots(gun,bomb);
                else
                {
                    Debug.LogError("DESTRUCT01: bomb binding failed; AC-01 remains available.",this);
                    bomb.enabled = false; Destroy(bomb); bomb = null;
                }
            }
            foreach (var target in targets)
            {
                if (!target || !target.Initialize(CanRun, airFx, flight.CruiseSpeed * .23f, 0f))
                { Debug.LogError("HIT01: invalid Watcher target.", this); return; }
                target.ConfigureDamageTrail(damageFx);
                target.ConfigureBreakup(breakupSet, transform, groundResponse);
                radar.Register(target);
            }
            initialShots = gun.FiredCount; initialHits = gun.HitCount;
            impacts.SetFragmentVariant(3);
            bound = true;
            Physics.SyncTransforms();
        }
        private bool CanRun() => bound && isActiveAndEnabled && health && health.IsAlive;
        private bool OnBombImpact(Vector3 point,Vector3 velocity,float radius)
        {
            if (groundResponse == null) return false;
            int before = props ? props.DestroyedCount : 0;
            if (groundResponse.KindAt(point) != GroundSurfaceKind.Water)
                damageFx.EmitGroundCrash(point,velocity,true);
            // Same XZ event as aircraft crashes; bomb VFX remain at actual roof/ground contact.
            point.y = 0f;
            groundResponse.React(GroundImpactEvent.Bomb(point,velocity,radius));
            return props && props.DestroyedCount > before;
        }
        private void Update()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (Application.isFocused && Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
            {
                impacts.UseProfiles = !impacts.UseProfiles;
                impacts.Clear();
            }
            if (Application.isFocused && Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
                impacts.SetFragmentVariant(impacts.FragmentVariant % 3 + 1);
            if (Application.isFocused && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            {
                damageFx.Enabled = !damageFx.Enabled;
                damageFx.ClearLive();
            }
            if (groundResponse != null && Application.isFocused && Keyboard.current != null &&
                Keyboard.current.f9Key.wasPressedThisFrame && player && health.IsAlive)
            {
                Vector3 p = player.transform.position; p.y = 0f;
                // Same surface choice as actual contact; preview never creates a wreck.
                if (groundResponse.KindAt(p) != GroundSurfaceKind.Water)
                    damageFx.EmitGroundCrash(p,Vector3.zero,true);
                groundResponse.React(GroundImpactEvent.Crash(p,Vector3.zero,true));
            }
            if (CanRun())
            {
                if (forest) forest.Tick(Time.deltaTime);
                if (props) props.Tick(Time.deltaTime);
                if (bomb) bomb.TickProjectiles(Time.deltaTime);
            }
            else if (bomb) bomb.CancelProjectiles();
            // Exactly once here, not once per round/target. Keep the actual
            // moving collider poses visible to the swept projectile raycasts.
            Physics.SyncTransforms();
        }
        public string DebugStatus
        {
            get
            {
                int alive = 0;
                if (targets != null) foreach (var t in targets) if (t && t.IsAlive) alive++;
                return gun && impacts ? $"RE01 {alive}/3 | HITS {gun.HitCount-initialHits}/{gun.FiredCount-initialShots} | FX {impacts.PlayedCount}" : "HIT01 unavailable";
            }
        }
        public void Restart()
        {
            if (!bound) return;
            gun.CeaseFire(Time.time);
            gun.ResetContinuous(Time.time);
            BallisticProjectile.ClearOwned(player.transform, gameObject.scene);
            airFx.Reset(); impacts.Clear(); damageFx?.Clear();
            if (forest) forest.ResetForest();
            if (props) props.ResetProps();
            if (bomb) bomb.ResetTrial();
            health.ResetHealth();
            player.GetComponent<Afterburner>()?.RestoreForRetry();
            if (flight.Visual) flight.Visual.localRotation = visualRest;
            flight.PrepareCruiseHandover();
            foreach (var t in targets) t.Initialize(CanRun, airFx, flight.CruiseSpeed * .23f, 0f);
            initialShots = gun.FiredCount; initialHits = gun.HitCount;
            Physics.SyncTransforms();
        }
        public void SetAltitude(float altitude) { } // No altitude comparison enabled in this scene.
        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12, 118, 450, 104 + (forest ? 20 : 0) + (surfaces ? 20 : 0) + (props ? 40 : 0)),
                props ? "WATCHER DESTRUCTION / DESTRUCT01" : surfaces ? "WATCHER DESTRUCTION / CRASH03" : forest ? "WATCHER DESTRUCTION / CRASH02" : breakupSet ? "WATCHER DESTRUCTION / CRASH01" : "WATCHER DESTRUCTION / DAMAGE02");
            GUI.Label(new Rect(22, 140, 430, 20), $"LMB AC-01 | R reset | F6 {(impacts.UseProfiles ? "PROFILE" : "LEGACY")} | F7 HIT0{impacts.FragmentVariant}");
            GUI.Label(new Rect(22, 160, 420, 20), DebugStatus);
            GUI.Label(new Rect(22, 180, 420, 20), $"CHIP BURSTS {impacts.FragmentBurstCount} | SUPPRESSED {impacts.SuppressedFragmentHits}");
            GUI.Label(new Rect(22, 200, 420, 20), $"F8 DAMAGE {(damageFx != null && damageFx.IsActive ? "LOCAL / LO-FI" : "LEGACY")}");
            if (forest) GUI.Label(new Rect(22, 220, 420, 20), $"F9 ground test | TREES {forest.DestroyedCount} destroyed / {forest.BurningCount} burning / {forest.Count} total");
            if (surfaces && player) GUI.Label(new Rect(22, forest ? 240 : 220, 420, 20),
                $"F9 surface test | BELOW: {surfaces.KindAt(player.transform.position)}");
            if (props)
            {
                float y = 220 + (forest ? 20 : 0) + (surfaces ? 20 : 0);
                GUI.Label(new Rect(22,y,420,20),$"RMB BOMB | F9 test | BUILDINGS {props.DestroyedCount}/{props.Count} destroyed");
                if (bomb) GUI.Label(new Rect(22,y+20,420,20),bomb.Status);
            }
        }
        private void OnDestroy()
        {
            if (radar && targets != null) foreach (var t in targets) if (t) radar.Unregister(t);
            airFx?.Dispose();
            damageFx?.Dispose();
        }
    }
}
