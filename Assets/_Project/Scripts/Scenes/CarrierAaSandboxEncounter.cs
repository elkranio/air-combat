using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class CarrierAaSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private Transform carrier;
        [SerializeField] private Collider sea;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField] private SurfaceToAirMissile picketRound;
        [SerializeField, Min(.1f)] private float shotInterval = 3f;
        [SerializeField, Min(.1f)] private float acquisitionSeconds = 2f;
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
        private LineRenderer cue;
        private Material cueMaterial;
        private SamWarningAudio warning;
        private int cursor, selected = -1, shots;
        private float clock, earliestFire, acquiredAt, nextBeep;
        private string lastShot = "NONE";
        private bool bound, defeated;

        public int Remaining
        {
            get { int n = 0; foreach (var site in sites) if (site && site.Alive) n++; return n; }
        }
        public string DebugStatus => !bound ? "NOT BOUND" : defeated ? "LYNX DOWN / R RETRY" :
            $"AA {Remaining}/4 | SHOTS {shots} | {(selected >= 0 ? $"LOCK {selected+1:00}" : "WAIT")} | {bomb.Status}";
#if UNITY_EDITOR
        public void Configure(Transform ship, Collider surface, GaussWeapon primary, SurfaceToAirMissile projectile)
        { carrier = ship; sea = surface; gauss = primary; picketRound = projectile; }
#endif
        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor, PlayerHitPoints hp, float halfExtent)
        {
            if (bound) return;
            if (!carrier || !sea || !gauss || !picketRound || !aircraft || !camera || !sensor || !hp ||
                !aircraft.TryGetComponent(out flight) || !aircraft.TryGetComponent(out input) ||
                !aircraft.TryGetComponent<AircraftTeam>(out var team))
            { Debug.LogError("CARRIERAA01: incomplete sandbox binding.", this); return; }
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
                sites[i].Initialize(modules[i].sharedMesh.bounds);
                radar.Register(sites[i]);
            }
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (shader)
            {
                cueMaterial = new Material(shader) { name = "CARRIERAA01 / acquisition" };
                cue = new GameObject("CARRIERAA01 / selected slot cue").AddComponent<LineRenderer>();
                cue.transform.SetParent(transform, false);
                cue.sharedMaterial = cueMaterial;
                cue.useWorldSpace = true; cue.loop = true; cue.positionCount = 32;
                cue.startWidth = cue.endWidth = .9f;
                cue.shadowCastingMode = ShadowCastingMode.Off; cue.receiveShadows = false;
            }
            warning = new SamWarningAudio(gameObject);
            bound = true;
            Restart();
        }
        private bool Eligible(int slot)
        {
            if (!sites[slot] || !sites[slot].Alive) return false;
            Vector3 delta = player.transform.position - sites[slot].transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= CarrierAaSandboxSite.Coverage * CarrierAaSandboxSite.Coverage;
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
            float acquire = Mathf.Max(.1f, acquisitionSeconds);
            if (selected < 0 && clock >= earliestFire - acquire)
            {
                for (int step = 0; step < sites.Length; step++)
                {
                    int slot = (cursor + step) % sites.Length;
                    if (!Eligible(slot)) continue;
                    selected = slot; acquiredAt = clock; nextBeep = clock;
                    break;
                }
            }
            if (selected < 0) return;
            ShowCue(selected);
            if (clock >= nextBeep && warning != null && warning.CanPlay)
            { warning.Play(); nextBeep = clock + .4f; }
            if (clock >= earliestFire && clock - acquiredAt >= acquire)
            {
                int slot = selected;
                Fire(slot);
                cursor = (slot + 1) % sites.Length;
                earliestFire = clock + Mathf.Max(.1f, shotInterval);
                CancelAcquisition();
            }
        }
        private void ShowCue(int slot)
        {
            if (!cue) return;
            var center = sockets[slot].position + Vector3.up * .5f;
            for (int i = 0; i < cue.positionCount; i++)
            {
                float angle = i * (2f * Mathf.PI / cue.positionCount);
                cue.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 8f);
            }
            cue.startColor = cue.endColor = new Color(1f, .52f, .14f, .6f + .4f * Mathf.Abs(Mathf.Sin(clock*12f)));
            cue.enabled = true;
        }
        private void Fire(int slot)
        {
            var muzzle = sockets[slot];
            var direction = player.transform.position - muzzle.position;
            if (direction.sqrMagnitude < .01f) direction = Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(direction.normalized,
                Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > .98f ? Vector3.forward : Vector3.up);
            var shot = Instantiate(picketRound, muzzle.position, rotation);
            shot.Launch(player.transform, health, radar, sites[slot].transform, report => lastShot = report);
            shot.BeginAngledLaunch(rotation);
            rounds.Add(shot); shots++;
            lastShot = $"SLOT {slot+1:00} / SHOT {shots}";
            Debug.Log($"CARRIERAA01: t={clock:F2}s | {lastShot} | alive {Remaining}/4", this);
        }
        private void CancelAcquisition()
        {
            selected = -1;
            if (cue) cue.enabled = false;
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
            if (cueMaterial) Destroy(cueMaterial);
        }
    }
}
