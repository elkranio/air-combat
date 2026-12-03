using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Arcade flyby controller. Only yaw and speed change; no teleport during combat.
    internal sealed class ViperCombat
    {
        private enum Phase { Approach, Attack, Breakaway, Reposition, Destroyed }
        private readonly Transform owner;
        private readonly GameObject prefab;
        private readonly PlayerHitPoints player;
        private readonly FlightController playerFlight;
        private readonly AircraftRadar radar;
        private readonly ArcadeMissileLauncher playerMissiles;
        private readonly CombatHitFeedback feedback;
        private readonly ViperCombatSettings settings;
        private readonly ViperRocketLauncher rockets;
        private readonly float boundary;
        private GameObject actor;
        private PlayerHitPoints health;
        private RadarAirContact contact;
        private Phase phase;
        private float speed, yaw, age, exitYaw;
        private int passes, salvos, turnSide;
        private bool missed;

        internal ViperCombat(Transform owner, GameObject prefab, ViperRocketProjectile rocketPrefab,
            PlayerHitPoints player, FlightController playerFlight, AircraftRadar radar,
            ArcadeMissileLauncher playerMissiles, CombatHitFeedback feedback,
            ViperCombatSettings settings, float boundary)
        {
            this.owner = owner; this.prefab = prefab; this.player = player; this.playerFlight = playerFlight;
            this.radar = radar; this.playerMissiles = playerMissiles; this.feedback = feedback;
            this.settings = settings ?? new ViperCombatSettings(); this.boundary = boundary;
            rockets = new ViperRocketLauncher(owner, rocketPrefab, this.settings, player);
        }

        internal string Status => $"VIPER | {phase}{(phase == Phase.Attack ? " / INCOMING SALVO" : missed ? " / ABORT" : "")} | " +
            $"HP {(health ? health.Hp : 0)} | {speed:F0} u/s | STORES {(rockets.Loaded ? 4 : 0)} | " +
            $"PASSES {passes} / SALVOS {salvos} | LIVE {rockets.LiveCount}";

        internal bool Restart()
        {
            Clear();
            if (!prefab || !player || !playerMissiles || boundary < 400f) return false;
            Vector3 pos = new Vector3(0f, player.transform.position.y, 300f);
            actor = Object.Instantiate(prefab, pos, Quaternion.Euler(0, 180f, 0), owner);
            actor.name = "VIPER03 / Viper";
            var visual = actor.transform.Find("Visual");
            if (!visual || !rockets.Bind(actor.transform, visual))
            { Debug.LogError("VIPER03: missing Viper rocket props.", owner); Clear(); return false; }
            health = actor.AddComponent<PlayerHitPoints>();
            health.InstallHitbox(); health.ConfigureAircraftHealth(settings.hp);
            var box = actor.GetComponent<BoxCollider>();
            box.center = new Vector3(0f, .25f, .1f); box.size = new Vector3(12.4f, 3f, 11.5f);
            actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
            contact = actor.AddComponent<RadarAirContact>();
            radar.Register(contact); playerMissiles.Register(health); feedback.Track(health, false, visual);
            speed = settings.approachSpeed; yaw = 180f; phase = Phase.Approach;
            age = 0f; passes = salvos = 0; turnSide = 1; missed = false;
            Physics.SyncTransforms(); return true;
        }

        internal void Tick(float dt)
        {
            if (dt <= 0f || MissionPause.IsTacticalMapPausedFor(owner.gameObject.scene)) return;
            if (actor && !health.IsAlive)
            {
                feedback.SpawnWreck(health, speed);
                RemoveActor(); phase = Phase.Destroyed; speed = 0f;
            }
            if (actor && player.IsAlive) StepFlight(dt);
            Physics.SyncTransforms();
            rockets.Tick(dt);
        }

        private void StepFlight(float dt)
        {
            Vector3 position = actor.transform.position;
            Vector3 delta = player.transform.position - position; delta.y = 0f;
            float range = delta.magnitude;
            Vector3 lead = player.transform.forward * playerFlight.CurrentSpeed * settings.leadSeconds;
            lead.y = 0f;
            // Fixed, modest arcade lead, not an exact intercept solver.
            float aimYaw = Heading(delta + lead, yaw);
            float directYaw = Heading(delta, yaw);
            age += dt;
            float desiredSpeed = settings.approachSpeed;
            float desiredYaw = aimYaw, rate = settings.approachTurn;
            bool edge = Mathf.Abs(position.x) > boundary - 110f || Mathf.Abs(position.z) > boundary - 110f;
            if (edge && (phase == Phase.Approach || phase == Phase.Attack)) BeginExit(true);
            if (phase == Phase.Approach)
            {
                if (range <= settings.minimumRange) BeginExit(true);
                else if (range <= settings.attackRange && Mathf.Abs(Mathf.DeltaAngle(yaw, directYaw)) <= settings.acquireAngle)
                { phase = Phase.Attack; age = 0f; missed = false; }
            }
            if (phase == Phase.Attack)
            {
                desiredSpeed = settings.attackSpeed; rate = settings.attackTurn;
                if (range <= settings.minimumRange || age > settings.warningSeconds + .55f)
                    BeginExit(true);
                else if (age >= settings.warningSeconds && Mathf.Abs(Mathf.DeltaAngle(yaw, aimYaw)) <= settings.releaseAngle)
                {
                    if (rockets.Fire()) salvos++;
                    BeginExit(false);
                }
            }
            if (phase == Phase.Breakaway)
            {
                desiredSpeed = settings.exitSpeed; desiredYaw = exitYaw; rate = settings.repositionTurn;
                if (age >= settings.exitSeconds || edge) { phase = Phase.Reposition; age = 0f; }
            }
            if (phase == Phase.Reposition)
            {
                desiredSpeed = settings.exitSpeed; rate = settings.repositionTurn;
                // Keep moving out until there is room for a broad return pass.
                desiredYaw = range < settings.rearmRange ? Heading(-delta, yaw) : directYaw;
                if (!edge && range >= settings.rearmRange &&
                    Mathf.Abs(Mathf.DeltaAngle(yaw, directYaw)) < settings.acquireAngle)
                { rockets.Reload(); phase = Phase.Approach; age = 0f; missed = false; }
            }
            if (edge)
            {
                desiredYaw = Heading(new Vector3(-position.x, 0f, -position.z), yaw);
                desiredSpeed = settings.attackSpeed; rate = Mathf.Max(rate, 75f);
            }
            yaw = Mathf.MoveTowardsAngle(yaw, desiredYaw, rate * dt);
            speed = Mathf.MoveTowards(speed, desiredSpeed, (speed > desiredSpeed ? settings.braking : settings.acceleration) * dt);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            actor.transform.SetPositionAndRotation(position + rotation * Vector3.forward * (speed * dt), rotation);
        }

        private void BeginExit(bool abort)
        {
            phase = Phase.Breakaway; age = 0f; missed = abort; passes++;
            exitYaw = yaw + turnSide * 30f; turnSide = -turnSide;
        }
        private static float Heading(Vector3 v, float fallback) => v.sqrMagnitude > .001f ? Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg : fallback;
        internal void SetAltitude(float y)
        {
            if (!actor) return;
            var p = actor.transform.position; p.y = y; actor.transform.position = p;
        }
        private void RemoveActor()
        {
            rockets.Detach();
            if (health) { playerMissiles?.Unregister(health); feedback?.Untrack(health); }
            if (contact) radar?.Unregister(contact);
            if (actor) { actor.SetActive(false); Object.Destroy(actor); }
            actor = null; health = null; contact = null;
        }
        internal void Clear() { RemoveActor(); rockets.Clear(); }
    }
}
