using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // M04 review encounter, not campaign victory/RTB. FlightSession owns R and
    // the existing tactical map owns pause. All spawned objects are trial-owned.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class M04ShipTrial : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject boatPrefab;
        [SerializeField] private Collider groundMesh;
        [SerializeField] private ShipPatrolRoute[] routes;
        [Header("Boat patrol / damage")]
        [SerializeField, Min(0f)] private float patrolSpeed = 8f;
        [SerializeField, Min(1)] private int boatHp = 3;
        [Header("SHIP-only arcade attack tuning")]
        [SerializeField, Min(1f)] private float detectionRange = 210f;
        [SerializeField, Min(.1f)] private float cooldown = 3.5f;
        [SerializeField] private ShipRocketSettings rocketSettings = new ShipRocketSettings();
        [Header("BOMB01 review loadout")]
        [SerializeField] private bool useGuidedBombForReview; // Set before Play to compare JDAM09.
        [Header("Unchanged JDAM sandbox defaults")]
        [SerializeField] private JdamSettings jdamSettings = new JdamSettings();

        private readonly List<ShipPatrolUnit> boats = new List<ShipPatrolUnit>();
        private readonly List<ShipVerticalRocket> rockets = new List<ShipVerticalRocket>();
        private JetAssembly player;
        private PlayerHitPoints health;
        private AircraftRadar radar;
        private FlightController flight;
        private Afterburner boost;
        private PlayerWeaponTrigger trigger;
        private CombatHitFeedback feedback;
        private TargetingCursor cursor;
        private JdamLauncher jdam;
        private ArcadeBombLauncher bomb;
        private M04AirfieldLaunch launch;
        private M04Scramble scramble;
        private M04BastionDefense defense;
        private M04StationEvacuation station;
        private Material rocketHull, rocketFx;
        private GameObject boatRoot;
        private M04Cm02FlightReview storyObjective;
        private bool bound, ready, defeated;
        private int shots, hits, destroyed;
        private float patrolTravel;

        public string DebugStatus => $"SHIP07 | MOVE {patrolTravel:F0} | BOATS {boats.Count - destroyed}/{boats.Count} | AA {shots}/{hits} | {(bomb ? bomb.Status : jdam?.Status)}";

        public void Configure(GameObject prefab, Collider ground, ShipPatrolRoute[] patrols)
        { boatPrefab = prefab; groundMesh = ground; routes = patrols; }

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor, PlayerHitPoints playerHealth, float halfExtent)
        {
            player = aircraft; radar = sensor; health = playerHealth;
            flight = player.GetComponent<FlightController>();
            boost = player.GetComponent<Afterburner>();
            trigger = player.GetComponent<PlayerWeaponTrigger>();
            var team = player.GetComponent<AircraftTeam>();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var fx = Shader.Find("AirCombat/SandboxEffect");
            if (!boatPrefab || !groundMesh || routes == null || (routes.Length != 4 && routes.Length != 3 && routes.Length != 7) || !flight || !boost || !trigger || !team || !lit || !fx)
            { Debug.LogError("SHIP05: incomplete M04 trial binding.", this); return; }
            team.SetSide(AircraftSide.Player);
            var nurs = player.GetComponentInChildren<ArcadeNursLauncher>(true);
            var aam = player.GetComponentInChildren<ArcadeMissileLauncher>(true);
            if (nurs) nurs.gameObject.SetActive(false);
            if (aam) aam.gameObject.SetActive(false);
            foreach (var gun in player.GetComponentsInChildren<AutocannonWeapon>(true))
                if (gun.Preset != null && gun.Preset.Continuous) gun.enabled = false;
            feedback = GetComponent<CombatHitFeedback>();
            if (!feedback) feedback = gameObject.AddComponent<CombatHitFeedback>();
            feedback.Bind(camera); feedback.Track(health, true);
            cursor = camera.GetComponent<TargetingCursor>();
            if (!cursor) cursor = camera.gameObject.AddComponent<TargetingCursor>();
            cursor.Bind(camera);
            jdam = gameObject.AddComponent<JdamLauncher>();
            if (!jdam.Bind(player, camera, cursor, feedback, jdamSettings))
            { Debug.LogError("SHIP05: JDAM binding failed.", this); return; }
            jdam.SetTrialGroundMesh(groundMesh);
            // Keep the existing JDAM registry for encounter/target reset, but
            // equip only one secondary. No scene/prefab regeneration required.
            if (!useGuidedBombForReview)
            {
                bomb = gameObject.AddComponent<ArcadeBombLauncher>();
                if (!bomb.Bind(flight, trigger, groundMesh, feedback))
                { Debug.LogError("BOMB01: bomb binding failed.", this); return; }
            }
            trigger.ConfigureDualSlots(bomb ? (MonoBehaviour)bomb : jdam);
            rocketHull = new Material(lit) { name = "SHIP05 rocket body / runtime" };
            rocketHull.SetColor("_BaseColor", new Color(.52f, .59f, .57f));
            rocketHull.SetFloat("_Smoothness", .08f);
            rocketFx = new Material(fx) { name = "SHIP05 rocket FX / runtime" };
            launch = GetComponent<M04AirfieldLaunch>();
            if (launch && !launch.Bind(flight, trigger, cursor, camera))
            { Debug.LogError("AIRFIELD01: launch binding failed.", this); return; }
            scramble = GetComponent<M04Scramble>();
            if (scramble && !scramble.Bind(health, radar, feedback, launch ? launch.CruiseAltitude : 78f))
            { Debug.LogError("SCRAMBLE01: missing encounter binding.", this); return; }
            defense = GetComponent<M04BastionDefense>();
            if (defense && !defense.Bind(health, radar, camera, feedback))
            { Debug.LogError("BASTION01: missing encounter binding.", this); return; }
            station = GetComponent<M04StationEvacuation>();
            if (station && !station.Bind(camera, groundMesh, feedback))
            { Debug.LogError("TANK04: missing station binding.", this); return; }
            if (launch)
                foreach (var review in FindObjectsByType<M04Cm02FlightReview>())
                    if (review.gameObject.scene == gameObject.scene && review.ObjectiveAirfield == launch)
                    { storyObjective = review; break; }
            bound = true;
        }

        private void OnGUI()
        {
            if (!bound || !ready || !launch || !launch.SortieActive || defeated || Event.current.type != EventType.Repaint ||
                MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var primary = storyObjective ? storyObjective.ReadPrimaryObjective() :
                new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Unavailable);
            var ships = MissionObjectiveRow.Counter("Clear ships for RTB", destroyed, boats.Count, boats.Count > 0);
            var tanks = station ? station.ReadOptionalObjective() : default;
            MissionObjectivesView.Draw(null, false, primary, ships, tanks);
        }

        private void Start() { Restart(); }

        public void Restart()
        {
            if (!bound) return;
            ready = false; defeated = false;
            if (defense) defense.Stop();
            jdam.ResetTrial();
            if (bomb) bomb.ResetTrial();
            ClearRockets(); ClearBoats(); ClearPlayerRounds();
            if (scramble) scramble.Clear();
            feedback.ResetEffects();
            trigger.enabled = false;
            foreach (var gun in player.GetComponentsInChildren<AutocannonWeapon>()) gun.ResetContinuous(Time.time);
            health.ResetHealth();
            boost.RestoreForRetry();
            if (launch) launch.RestartLaunch();
            else { flight.enabled = true; flight.PrepareCruiseHandover(); trigger.enabled = true; }
            shots = hits = destroyed = 0;
            patrolTravel = 0f;
            boatRoot = new GameObject("SHIP05 / patrol units");
            boatRoot.transform.SetParent(transform, false);
            for (int i = 0; i < routes.Length; i++)
            {
                var instance = Instantiate(boatPrefab, boatRoot.transform);
                instance.name = "SHIP01 / Barracuda " + (i + 1);
                var unit = instance.AddComponent<ShipPatrolUnit>();
                if (!unit.Initialize(this, routes[i], radar, boatHp, detectionRange, .5f + .3f * i) || !jdam.Register(unit))
                {
                    Debug.LogError("SHIP05: invalid boat or JDAM hitbox: " + instance.name, this);
                    jdam.ResetTrial(); ClearBoats(); return;
                }
                boats.Add(unit);
            }
            if (scramble && !scramble.Restart())
            { Debug.LogError("SCRAMBLE01: Jackal initialization failed.", this); jdam.ResetTrial(); ClearBoats(); return; }
            if (defense && !defense.Restart(jdam))
            { Debug.LogError("BASTION01: site initialization failed.", this); jdam.ResetTrial(); ClearBoats(); if (scramble) scramble.Clear(); return; }
            if (station && !station.Restart(jdam))
            { Debug.LogError("TANK04: station target reset failed.", this); jdam.ResetTrial(); ClearBoats(); if (scramble) scramble.Clear(); if (defense) defense.Stop(); return; }
            Physics.SyncTransforms(); ready = true;
        }

        public void SetAltitude(float altitude) { } // Boats stay on the waterline.

        private void Update()
        {
            if (!ready || defeated || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!health.IsAlive)
            {
                defeated = true;
                if (launch) launch.Fail();
                jdam.CeaseFire(Time.time); jdam.CancelProjectiles();
                if (bomb) { bomb.CeaseFire(Time.time); bomb.CancelProjectiles(); }
                trigger.enabled = false;
                feedback.SpawnWreck(health, flight.CurrentSpeed);
                flight.enabled = false; boost.Tick(false, 0f);
                ClearPlayerRounds(); ClearRockets();
                if (scramble) scramble.Clear();
                if (defense) defense.Stop();
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (launch)
            {
                launch.TickFlightClock(dt);
                if (!launch.PatrolActive) return;
            }
            foreach (var boat in boats)
            {
                if (boat == null || !boat.IsAlive) continue;
                Vector3 before = boat.transform.position;
                boat.TickMove(dt, patrolSpeed);
                patrolTravel += Vector3.Distance(before, boat.transform.position);
            }
            // Move station actors before syncing their target colliders and
            // ticking the selected secondary projectile hit tests.
            if (station) station.Tick(dt);
            Physics.SyncTransforms();
            if (bomb) bomb.TickProjectiles(dt); else jdam.TickProjectiles(dt);
            if (defense) defense.Tick();
            if (scramble && (!launch || launch.FlightActive)) scramble.Tick(dt);
        }

        private void LateUpdate()
        {
            if (!ready || defeated || !health.IsAlive || Time.deltaTime <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (launch)
            {
                // Only attempt recovery after control was handed over in an
                // earlier frame; never capture on the takeoff handover frame.
                bool wasFlying = launch.FlightActive;
                launch.TickLaunch(Time.deltaTime);
                if (!launch.FlightActive) return;
                if (wasFlying && launch.TryLanding(boats.Count > 0 && destroyed == boats.Count, Time.deltaTime))
                {
                    jdam.CeaseFire(Time.time); jdam.CancelProjectiles();
                    if (bomb) { bomb.CeaseFire(Time.time); bomb.CancelProjectiles(); }
                    boost.Tick(false, 0f);
                    ClearPlayerRounds(); ClearRockets();
                    if (scramble) scramble.Clear();
                    if (defense) defense.Stop();
                    // Keep the story review and station state intact. The primary
                    // timer continues even after the aircraft is on the runway.
                    return;
                }
            }
            if (defense) defense.Arm();
            rockets.RemoveAll(r => r == null);
            foreach (var boat in boats) if (boat != null) boat.TickFire(health, Time.time, cooldown);
        }

        internal void Fire(ShipPatrolUnit boat, Vector3 position)
        {
            var go = new GameObject("SHIP05 / arcade rocket");
            go.transform.SetParent(transform, false); go.transform.position = position;
            var shot = go.AddComponent<ShipVerticalRocket>();
            shot.Launch(boat.transform, health, rocketSettings, rocketHull, rocketFx, () => hits++);
            rockets.Add(shot); shots++;
        }

        internal void Hit(ShipPatrolUnit boat, Vector3 point, bool killed)
        {
            feedback.EmitInterceptionBurst(point, boat.transform.forward);
            if (!killed) return;
            destroyed++;
            // Placeholder destruction, no sinking/water-specific FX yet.
            feedback.EmitInterceptionBurst(boat.transform.position + Vector3.up * 3f, boat.transform.forward);
        }

        private void ClearPlayerRounds() => BallisticProjectile.ClearOwned(player ? player.transform : null);
        private void ClearBoats()
        {
            if (boatRoot) { boatRoot.SetActive(false); Destroy(boatRoot); }
            boatRoot = null; boats.Clear();
        }
        private void ClearRockets()
        {
            foreach (var rocket in rockets) if (rocket) { rocket.gameObject.SetActive(false); Destroy(rocket.gameObject); }
            rockets.Clear();
        }
        private void OnDisable()
        {
            ready = false;
            if (jdam) { jdam.CeaseFire(Time.time); jdam.CancelProjectiles(); }
            if (bomb) { bomb.CeaseFire(Time.time); bomb.CancelProjectiles(); }
            ClearRockets(); ClearBoats();
            if (scramble) scramble.Clear();
            if (defense) defense.Stop();
        }
        private void OnDestroy()
        {
            if (rocketHull) Destroy(rocketHull);
            if (rocketFx) Destroy(rocketFx);
        }
    }
}
