using System.Collections.Generic;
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
        private readonly List<SurfaceToAirMissile> rounds = new List<SurfaceToAirMissile>();
        private JetAssembly player;
        private FlightController flight;
        private AircraftRadar radar;
        private PlayerHitPoints health;
        private PlayerWeaponTrigger input;
        private CombatHitFeedback feedback;
        private ArcadeBombLauncher bomb;
        private SamWarningAudio warning;
        private int cursor, selected = -1, shots, beepsRemaining;
        private float clock, earliestFire, acquiredAt, nextBeep;
        private float warningStartedAt = -1f, warningStartedWorld = -1f;
        private string lastShot = "NONE";
        private bool bound, defeated;

        public int Remaining
        {
            get { int n = 0; foreach (var site in sites) if (site && site.Alive) n++; return n; }
        }
        public string DebugStatus => !bound ? "NOT BOUND" : defeated ? "LYNX DOWN / R RETRY" :
            $"AA {Remaining}/4 | SHOTS {shots} | {(selected >= 0 ? $"LOCK {selected+1:00}" : "WAIT")} | {bomb.Status}";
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
            bound = true;
            Restart();
        }
        private bool Eligible(int slot)
        {
            if (!sites[slot] || !sites[slot].Alive) return false;
            Vector3 delta = player.transform.position - sites[slot].transform.position;
            delta.y = 0f;
            float range = sites[slot].RadarThreatRadius;
            return delta.sqrMagnitude <= range * range;
        }
        private void Update()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!health.IsAlive) { StopOnDefeat(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;
            Physics.SyncTransforms();
            bomb.TickProjectiles(dt);
            for (int i = rounds.Count-1; i >= 0; i--)
                if (!rounds[i] || !rounds[i].IsFlying) rounds.RemoveAt(i);
            if (selected >= 0 && !Eligible(selected)) CancelAcquisition();
            // Single owner of cadence. Start the next lock during the global
            // interval; a lost lock cannot cause a burst of catch-up shots.
            float lead = loadout.PrelaunchWarningSeconds;
            float acquire = Mathf.Max(loadout.AcquisitionSeconds, lead);
            if (selected < 0 && clock >= earliestFire - acquire)
            {
                for (int step = 0; step < sites.Length; step++)
                {
                    int slot = (cursor + step) % sites.Length;
                    if (!Eligible(slot)) continue;
                    selected = slot; acquiredAt = clock;
                    break;
                }
            }
            if (selected < 0) return;
            // Picket-style silent lock, followed by three short pulses. A lost
            // target cancels both the audio and bearing, never fires early.
            if (warningStartedAt < 0f && clock >= earliestFire - lead && clock - acquiredAt >= acquire - lead)
            {
                warningStartedAt = clock; warningStartedWorld = Time.time;
                beepsRemaining = 3; nextBeep = clock;
            }
            if (warningStartedAt >= 0f && beepsRemaining > 0 && clock >= nextBeep)
            {
                warning?.Play(); beepsRemaining--;
                nextBeep = clock + MissileWarningTiming.PulsePeriod;
            }
            if (clock >= earliestFire && clock - acquiredAt >= acquire && warningStartedAt >= 0f &&
                clock - warningStartedAt >= lead && beepsRemaining == 0)
            {
                int slot = selected;
                Fire(slot);
                cursor = (slot + 1) % sites.Length;
                earliestFire = clock + loadout.ShotInterval;
                CancelAcquisition();
            }
        }
        private EnemyMissileStressTest.WarningCue? CurrentWarning()
        {
            if (!bound || defeated || !health || !health.IsAlive || selected < 0 || warningStartedAt < 0f || !Eligible(selected))
                return null;
            Vector3 bearing = sites[selected].transform.position;
            bearing.y = player.transform.position.y;
            return new EnemyMissileStressTest.WarningCue(bearing, warningStartedWorld);
        }
        private void Fire(int slot)
        {
            var muzzle = sockets[slot];
            var direction = player.transform.position - muzzle.position;
            if (direction.sqrMagnitude < .01f) direction = Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(direction.normalized,
                Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > .98f ? Vector3.forward : Vector3.up);
            var shot = Instantiate(loadout.MissilePrefab, muzzle.position, rotation);
            shot.Launch(player.transform, health, radar, sites[slot].transform, report => lastShot = report);
            shot.BeginAngledLaunch(rotation);
            rounds.Add(shot); shots++;
            lastShot = $"SLOT {slot+1:00} / SHOT {shots}";
            Debug.Log($"CARRIERAA01: t={clock:F2}s | {lastShot} | alive {Remaining}/4", this);
        }
        private void CancelAcquisition()
        {
            selected = -1;
            warningStartedAt = warningStartedWorld = -1f;
            beepsRemaining = 0;
            warning?.Stop();
        }
        private void ClearRounds()
        {
            foreach (var shot in rounds)
            {
                if (!shot) continue;
                if (radar) radar.Unregister(shot);
                shot.gameObject.SetActive(false); Destroy(shot.gameObject);
            }
            rounds.Clear();
        }
        private void StopOnDefeat()
        {
            if (defeated) return;
            defeated = true; CancelAcquisition(); ClearRounds(); bomb.CancelProjectiles();
            input.enabled = false; flight.enabled = false;
            player.GetComponent<Afterburner>()?.Tick(false, 0f);
        }
        public void Restart()
        {
            if (!bound) return;
            CancelAcquisition(); ClearRounds();
            cursor = shots = 0; clock = earliestFire = acquiredAt = nextBeep = 0f;
            lastShot = "NONE"; defeated = false;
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
            GUI.Label(new Rect(22f,180f,480f,22f), $"{clock:F1}s | {lastShot}");
        }
        private void OnDisable() { CancelAcquisition(); ClearRounds(); }
        private void OnDestroy()
        {
            if (radar) foreach (var site in sites) if (site) radar.Unregister(site);
            warning?.Dispose();
        }
    }
}
