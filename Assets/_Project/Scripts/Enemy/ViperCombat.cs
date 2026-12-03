using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Arcade flyby controller. Only yaw and speed change; no teleport during combat.
    internal sealed class ViperCombat
    {
        private enum Phase { Approach, Attack, Breakaway, Reposition, Counterturn, Counterattack, Destroyed }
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
        private int passes, salvos, turnSide, shotsInPass, totalShots, counters;
        private float nextShotAge, escapeAge, attackCooldownLeft, emptyAge, telegraphAge;
        private int counterTurnSide;
        private bool counterTurnCommitted;
        private ViperManeuverFx maneuverFx;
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

        internal string Status => $"VIPER | {phase}{(TelegraphActive ? " / THRUST" : missed ? " / ABORT" : "")} | " +
            $"HP {(health ? health.Hp : 0)} | {speed:F0} u/s | STORES {rockets.LoadedCount} | CD {attackCooldownLeft:F1}s | " +
            $"PASSES {passes} / SALVOS {salvos} / SHOTS {totalShots} / COUNTERS {counters} | LIVE {rockets.LiveCount}";
        private bool IsAttack => phase == Phase.Attack || phase == Phase.Counterattack;
        private bool TelegraphActive => phase == Phase.Counterturn || IsAttack;
        private float MinimumTelegraph => Mathf.Max(.5f, settings.warningSeconds);

        internal bool Restart()
        {
            Clear();
            if (!prefab || !player || !playerMissiles || boundary < 400f) return false;
            Vector3 pos = new Vector3(0f, player.transform.position.y, 300f);
            actor = Object.Instantiate(prefab, pos, Quaternion.Euler(0, 180f, 0), owner);
            actor.name = "VIPER04 / Viper";
            var visual = actor.transform.Find("Visual");
            if (!visual || !rockets.Bind(actor.transform, visual))
            { Debug.LogError("VIPER04: missing Viper rocket props.", owner); Clear(); return false; }
            health = actor.AddComponent<PlayerHitPoints>();
            health.InstallHitbox(); health.ConfigureAircraftHealth(settings.hp);
            var box = actor.GetComponent<BoxCollider>();
            box.center = new Vector3(0f, .25f, .1f); box.size = new Vector3(12.4f, 3f, 11.5f);
            actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
            contact = actor.AddComponent<RadarAirContact>();
            radar.Register(contact); playerMissiles.Register(health); feedback.Track(health, false, visual);
            maneuverFx = new ViperManeuverFx(actor.transform);
            speed = settings.approachSpeed; yaw = 180f; phase = Phase.Approach;
            age = 0f; passes = salvos = shotsInPass = totalShots = counters = 0;
            escapeAge = attackCooldownLeft = emptyAge = nextShotAge = telegraphAge = 0f;
            counterTurnSide = turnSide = 1; counterTurnCommitted = false; missed = false;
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
            float aimYaw = Heading(delta + lead, yaw);
            float directYaw = Heading(delta, yaw);
            float rearAngle = Mathf.Abs(Mathf.DeltaAngle(yaw, directYaw));
            age += dt;
            attackCooldownLeft = Mathf.Max(0f, attackCooldownLeft - dt);
            // Count only frames since the maneuver lights were enabled. The
            // counterturn and its following attack share one continuous warning.
            telegraphAge = TelegraphActive ? telegraphAge + dt : 0f;
            bool escaping = phase == Phase.Breakaway || phase == Phase.Reposition;
            if (escaping) escapeAge += dt;
            if (rockets.LoadedCount == 0)
            {
                emptyAge += dt;
                if (escaping && escapeAge >= settings.counterEscapeSeconds && emptyAge >= settings.emptyRearmSeconds)
                { rockets.Reload(); emptyAge = 0f; }
            }
            else emptyAge = 0f;

            bool edge = Mathf.Abs(position.x) > boundary - 110f || Mathf.Abs(position.z) > boundary - 110f;
            if (edge && (phase == Phase.Approach || IsAttack || phase == Phase.Counterturn)) BeginExit(true);

            // A tail chase no longer keeps the Viper in the escape phase forever.
            // No teleport or immunity: the special turn is a visible, bounded flight maneuver.
            if (!edge && (phase == Phase.Breakaway || phase == Phase.Reposition) &&
                escapeAge >= settings.counterEscapeSeconds && attackCooldownLeft <= 0f &&
                rockets.LoadedCount > 0 && range <= settings.counterRange &&
                range > 8f && rearAngle >= 180f - settings.rearCone)
            {
                phase = Phase.Counterturn; age = 0f; missed = false; counters++;
                shotsInPass = 0;
                counterTurnSide = Mathf.DeltaAngle(yaw, aimYaw) >= 0f ? 1 : -1;
                counterTurnCommitted = true;
            }

            if (phase == Phase.Approach)
            {
                if (range <= settings.minimumRange || rockets.LoadedCount == 0) BeginExit(true);
                else if (attackCooldownLeft <= 0f && range <= settings.pairAttackRange && rearAngle <= settings.acquireAngle)
                    BeginAttack(false);
            }
            if (phase == Phase.Counterturn)
            {
                float angle = Mathf.Abs(Mathf.DeltaAngle(yaw, aimYaw));
                if (angle <= 85f) counterTurnCommitted = false;
                if (age >= settings.counterMinTurnSeconds && angle <= settings.releaseAngle)
                    BeginAttack(true);
                else if (age >= settings.counterMaxTurnSeconds) BeginExit(true);
            }

            if (IsAttack)
            {
                float minRange = phase == Phase.Counterattack || shotsInPass > 0
                    ? settings.followupMinimumRange : settings.minimumRange;
                if (range <= minRange || age > nextShotAge + settings.shotWindow ||
                    range > (phase == Phase.Counterattack ? settings.counterRange : settings.pairAttackRange) + 35f)
                    BeginExit(true);
                else if (age >= nextShotAge && (shotsInPass > 0 || telegraphAge >= MinimumTelegraph) &&
                    Mathf.Abs(Mathf.DeltaAngle(yaw, aimYaw)) <= settings.releaseAngle)
                {
                    if (rockets.FireOne())
                    {
                        if (shotsInPass == 0) salvos++;
                        shotsInPass++; totalShots++;
                        if (shotsInPass >= 2 || rockets.LoadedCount == 0) BeginExit(false);
                        else nextShotAge = age + settings.shotGap;
                    }
                    else BeginExit(true);
                }
            }
            if (phase == Phase.Breakaway && (age >= settings.exitSeconds || edge))
            { phase = Phase.Reposition; age = 0f; }
            if (!edge && phase == Phase.Reposition && attackCooldownLeft <= 0f && range >= settings.rearmRange &&
                rearAngle < settings.acquireAngle && rockets.LoadedCount > 0)
            { phase = Phase.Approach; age = 0f; missed = false; }

            float desiredSpeed = settings.approachSpeed;
            float desiredYaw = aimYaw, rate = settings.approachTurn;
            switch (phase)
            {
                case Phase.Attack:
                    desiredSpeed = settings.attackSpeed; rate = settings.attackTurn; break;
                case Phase.Counterturn:
                    desiredSpeed = settings.counterSpeed; rate = settings.counterTurnRate;
                    // Commit the initial turn direction to avoid oscillation near 180 degrees.
                    if (counterTurnCommitted) desiredYaw = yaw + counterTurnSide * 90f;
                    break;
                case Phase.Counterattack:
                    desiredSpeed = settings.counterSpeed; rate = settings.attackTurn; break;
                case Phase.Breakaway:
                    desiredSpeed = settings.exitSpeed; desiredYaw = exitYaw; rate = settings.repositionTurn; break;
                case Phase.Reposition:
                    desiredSpeed = settings.exitSpeed; rate = settings.repositionTurn;
                    desiredYaw = range < settings.rearmRange || rockets.LoadedCount == 0 ? Heading(-delta, yaw) : directYaw;
                    break;
            }
            if (edge)
            {
                desiredYaw = Heading(new Vector3(-position.x, 0f, -position.z), yaw);
                desiredSpeed = settings.attackSpeed; rate = Mathf.Max(rate, 75f);
            }
            yaw = Mathf.MoveTowardsAngle(yaw, desiredYaw, rate * dt);
            float braking = phase == Phase.Counterturn || phase == Phase.Counterattack ? settings.counterBrake : settings.braking;
            speed = Mathf.MoveTowards(speed, desiredSpeed, (speed > desiredSpeed ? braking : settings.acceleration) * dt);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            actor.transform.SetPositionAndRotation(position + rotation * Vector3.forward * (speed * dt), rotation);
            maneuverFx?.SetActive(TelegraphActive);
        }

        private void BeginAttack(bool counter)
        {
            phase = counter ? Phase.Counterattack : Phase.Attack;
            age = 0f; shotsInPass = 0; missed = false;
            nextShotAge = counter ? settings.counterSettleSeconds : MinimumTelegraph;
        }
        private void BeginExit(bool abort)
        {
            // A shared recovery window starts at the end of either attack,
            // including an aborted committed attack. An approach that never
            // committed does not restart an existing cooldown.
            if (TelegraphActive) attackCooldownLeft = Mathf.Max(0f, settings.attackCooldown);
            telegraphAge = 0f;
            phase = Phase.Breakaway; age = escapeAge = 0f; missed = abort; passes++;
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
            maneuverFx?.Dispose(); maneuverFx = null;
            rockets.Detach();
            if (health) { playerMissiles?.Unregister(health); feedback?.Untrack(health); }
            if (contact) radar?.Unregister(contact);
            if (actor) { actor.SetActive(false); Object.Destroy(actor); }
            actor = null; health = null; contact = null;
        }
        internal void Clear() { RemoveActor(); rockets.Clear(); }
    }

    // Temporary, isolated arcade telegraph; no change to the accepted model or shared FX.
    internal sealed class ViperManeuverFx
    {
        private readonly GameObject root;
        private readonly Material material;
        private readonly LineRenderer[] jets = new LineRenderer[2];
        internal ViperManeuverFx(Transform aircraft)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            material = new Material(shader) { name = "Viper counterturn jets (runtime)" };
            material.SetColor("_BaseColor", new Color(.52f, .9f, 1f, 1f));
            root = new GameObject("Viper maneuver telegraph");
            root.transform.SetParent(aircraft, false);
            for (int i = 0; i < jets.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var go = new GameObject("Viper maneuver jet", typeof(LineRenderer));
                go.transform.SetParent(root.transform, false);
                var line = go.GetComponent<LineRenderer>(); jets[i] = line;
                line.sharedMaterial = material; line.useWorldSpace = false;
                line.positionCount = 2; line.startWidth = .85f; line.endWidth = .10f;
                line.alignment = LineAlignment.View;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.SetPosition(0, new Vector3(side * 2.25f, .2f, -3.4f));
                line.SetPosition(1, new Vector3(side * 7.6f, .2f, -5.0f));
            }
            root.SetActive(false);
        }
        internal void SetActive(bool active)
        {
            if (!root) return;
            if (root.activeSelf != active) root.SetActive(active);
            if (!active) return;
            for (int i = 0; i < jets.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float flicker = .45f * Mathf.Sin(Time.time * 31f + i * 2f);
                jets[i].SetPosition(1, new Vector3(side * (7.6f + flicker), .2f, -5.0f));
            }
        }
        internal void Dispose()
        {
            if (root) { root.SetActive(false); Object.Destroy(root); }
            if (material) Object.Destroy(material);
        }
    }

}
