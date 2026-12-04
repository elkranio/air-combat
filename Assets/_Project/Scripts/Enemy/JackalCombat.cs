using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // The sandbox owns lifetime; each Jackal flies its own simple arcade pass.
    internal sealed class JackalCombat
    {
        private enum Phase { Approach, AttackDash, Prepare, Strafe, Breakaway, Reposition, Destroyed, Parked, Takeoff }
        private sealed class Unit
        {
            public GameObject actor;
            public PlayerHitPoints health;
            public RadarAirContact contact;
            public LineRenderer[] jets;
            public LineRenderer flash;
            public Vector3 muzzle;
            public Phase phase;
            public float age, speed, yaw, exitYaw, cooldown, shotClock, flashLeft;
            public int side, passes;
            public bool turnCommitted, recovering;
            public ScriptedTakeoff takeoff;
            public float launchDelay;
        }
        private readonly Transform owner;
        private readonly GameObject prefab;
        private readonly PlayerHitPoints player;
        private readonly AircraftRadar radar;
        private readonly ArcadeMissileLauncher missiles;
        private readonly CombatHitFeedback feedback;
        private readonly JackalCombatSettings settings;
        private readonly float boundary;
        private readonly JackalGun gun;
        private readonly List<Unit> units = new List<Unit>(3);
        private Material warningMaterial;
        private float startSpacing;
        private int count;
        private readonly Rect flightBounds;
        private readonly Vector3? protectedCenter;
        private readonly float protectedRadius;
        private const float MaxRetreatSeconds = 3.5f;
        private const float BoundaryReserve = 220f;
        private const float RecoveryHysteresis = 70f;
        private const float ProtectedReserve = 180f;
        private bool scrambleStarted;
        private double scrambleElapsed;
        private float launchAltitude;
        internal int AirborneCount { get { int n = 0; foreach (var u in units) if (u.takeoff == null) n++; return n; } }
        internal int AliveCount => units.Count;
        internal void Scramble() { if (!scrambleStarted) { scrambleStarted = true; scrambleElapsed = 0d; } }

        internal JackalCombat(Transform owner, GameObject prefab, PlayerHitPoints player,
            AircraftRadar radar, ArcadeMissileLauncher missiles, CombatHitFeedback feedback,
            JackalCombatSettings settings, float boundary, Rect? operationBounds = null,
            Vector3? protectedCenter = null, float protectedRadius = 0f)
        {
            this.owner = owner; this.prefab = prefab; this.player = player; this.radar = radar;
            this.missiles = missiles; this.feedback = feedback; this.boundary = boundary;
            this.settings = settings ?? new JackalCombatSettings(); gun = new JackalGun(owner, this.settings);
            flightBounds = operationBounds ?? new Rect(-boundary, -boundary, boundary * 2f, boundary * 2f);
            this.protectedCenter = protectedCenter;
            this.protectedRadius = Mathf.Max(0f, protectedRadius);
        }
        internal string Status
        {
            get
            {
                string result = $"JACKAL | {units.Count}/{count} | SHOTS {gun.Fired} / HITS {gun.Hits} | LIVE {gun.Live}";
                foreach (var u in units) result += $" | {u.actor.name}: {u.phase} HP {u.health.Hp} CD {u.cooldown:F1}";
                return units.Count == 0 ? result + " | ALL DOWN — R" : result;
            }
        }
        internal bool Restart(int requestedCount, Transform runway = null, float cruiseAltitude = 78f)
        {
            Clear(); count = Mathf.Clamp(requestedCount, 1, 3); startSpacing = 0f;
            launchAltitude = cruiseAltitude;
            if (!prefab || !player || (!runway && !missiles) || !gun.Initialize() || boundary < 400f) { Clear(); return false; }
            warningMaterial = new Material(gun.Material) { name = "Jackal maneuver warning (runtime)" };
            warningMaterial.SetColor("_BaseColor", new Color(.52f, .9f, 1f, 1f));
            for (int i = 0; i < count; i++)
            {
                float x = i == 0 ? 0f : i == 1 ? -155f : 155f;
                float z = 300f + 115f * i;
                Vector3 pos = new Vector3(x, player.transform.position.y, z);
                float heading = Heading(player.transform.position - pos, 180f);
                if (runway)
                {
                    // Front-to-back launch queue; no teleport or taxi AI in this trial.
                    pos = runway.TransformPoint(new Vector3(0f, .84f, -25f - 30f * i));
                    heading = runway.eulerAngles.y;
                }
                var actor = Object.Instantiate(prefab, pos, Quaternion.Euler(0f, heading, 0f), owner);
                actor.name = ((char)('A' + i)).ToString();
                var u = new Unit { actor = actor, phase = Phase.Approach, yaw = heading,
                    speed = settings.approachSpeed, side = i == 1 ? -1 : 1,
                    cooldown = i * settings.firstAttackStagger };
                units.Add(u);
                var visual = actor.transform.Find("Visual");
                var nose = visual ? visual.Find("Nose cap") : null;
                var filter = nose ? nose.GetComponent<MeshFilter>() : null;
                if (!filter || !filter.sharedMesh) { Debug.LogError("Jackal: missing nose mesh.", owner); Clear(); return false; }
                var b = filter.sharedMesh.bounds; var point = b.center; point.z = b.max.z;
                u.muzzle = actor.transform.InverseTransformPoint(nose.TransformPoint(point));
                u.health = actor.AddComponent<PlayerHitPoints>(); u.health.InstallHitbox(); u.health.ConfigureAircraftHealth(settings.hp);
                var box = actor.GetComponent<BoxCollider>(); box.center = new Vector3(0f,.4f,0f); box.size = new Vector3(15f,3.3f,14.4f);
                actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
                u.contact = actor.AddComponent<RadarAirContact>();
                if (runway)
                {
                    u.phase = Phase.Parked; u.speed = 0f; u.launchDelay = 2.5f * i;
                    u.takeoff = new ScriptedTakeoff(actor.transform, visual, pos, actor.transform.rotation, visual.localRotation);
                }
                else
                {
                    radar.Register(u.contact);
                    missiles?.Register(u.health);
                }
                feedback.Track(u.health, false, visual);
                u.jets = new LineRenderer[2];
                for (int j = 0; j < 2; j++)
                {
                    float s = j == 0 ? -1f : 1f;
                    u.jets[j] = MakeLine(actor.transform, "Jackal maneuver jet", warningMaterial,
                        new Vector3(s*3.1f, .65f, -1.6f), new Vector3(s*8.6f, .65f, -2.8f), .85f, .10f);
                }
                u.flash = MakeLine(actor.transform, "Jackal muzzle flash", gun.Material, u.muzzle,
                    u.muzzle + Vector3.forward * 3f, .9f, .12f);
            }
            Physics.SyncTransforms(); return true;
        }
        private static LineRenderer MakeLine(Transform parent, string name, Material mat, Vector3 a, Vector3 b, float w1, float w2)
        {
            var go = new GameObject(name, typeof(LineRenderer)); go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>(); line.sharedMaterial = mat; line.useWorldSpace = false;
            line.positionCount = 2; line.SetPosition(0,a); line.SetPosition(1,b); line.startWidth = w1; line.endWidth = w2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            line.alignment = LineAlignment.View; line.enabled = false; return line;
        }
        internal void Tick(float dt)
        {
            if (dt <= 0f || MissionPause.IsTacticalMapPausedFor(owner.gameObject.scene)) return;
            startSpacing = Mathf.Max(0f, startSpacing - dt);
            double previous = scrambleElapsed;
            if (scrambleStarted) scrambleElapsed += dt;
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i];
                if (!u.actor || !u.health.IsAlive)
                {
                    if (u.actor && u.health) feedback.SpawnWreck(u.health, u.speed);
                    Remove(i); continue;
                }
                if (!player.IsAlive) continue;
                if (u.takeoff != null)
                {
                    if (!scrambleStarted || scrambleElapsed <= u.launchDelay) continue;
                    float launchDt = (float)(System.Math.Max(0d, scrambleElapsed - u.launchDelay) -
                        System.Math.Max(0d, previous - u.launchDelay));
                    u.phase = Phase.Takeoff;
                    if (u.takeoff.Tick(launchDt, settings.approachSpeed, 2.2f, 2.5f, launchAltitude, 18f))
                    {
                        u.takeoff = null; u.phase = Phase.Approach; u.age = 0f;
                        u.speed = settings.approachSpeed;
                        radar.Register(u.contact); missiles?.Register(u.health);
                    }
                    continue; // Normal AI begins next frame, without double movement.
                }
                Step(u, dt);
            }
            Physics.SyncTransforms(); gun.Tick(dt, player);
        }
        private void Step(Unit u, float dt)
        {
            var t = u.actor.transform; Vector3 pos = t.position;
            Vector3 delta = player.transform.position - pos; delta.y = 0f;
            float range = delta.magnitude, heading = Heading(delta,u.yaw);
            float angle = Mathf.Abs(Mathf.DeltaAngle(u.yaw,heading));
            u.age += dt; u.cooldown = Mathf.Max(0f,u.cooldown-dt); u.flashLeft = Mathf.Max(0f,u.flashLeft-dt);
            if (TryRecoveryHeading(u, pos, out float safeYaw))
            {
                if (u.phase == Phase.AttackDash || u.phase == Phase.Prepare || u.phase == Phase.Strafe)
                    u.cooldown = Mathf.Max(u.cooldown, settings.attackCooldown);
                u.phase = Phase.Reposition; u.age = 0f; u.turnCommitted = false;
                Move(u, dt, settings.attackSpeed, safeYaw, Mathf.Max(settings.repositionTurn, 70f));
                foreach (var jet in u.jets) jet.enabled = false;
                u.flash.enabled = false;
                return;
            }
            bool retreatExpired = u.phase == Phase.Reposition && u.age >= MaxRetreatSeconds;
            switch (u.phase)
            {
                case Phase.Approach:
                    if (range <= settings.minimumRange) BeginExit(u);
                    else if (range <= Mathf.Max(settings.attackRange, settings.dashAcquireRange) &&
                        angle <= settings.acquireAngle && u.cooldown <= 0f && startSpacing <= 0f)
                    {
                        u.phase = range <= settings.attackRange ? Phase.Prepare : Phase.AttackDash;
                        u.age = 0f;
                        startSpacing = Mathf.Max(0f, settings.groupStartSpacing);
                    }
                    break;
                case Phase.AttackDash:
                    // A finite arcade closing skill, never a firing phase. A failed
                    // dash consumes the normal recovery, just like a spoiled pass.
                    if (range <= settings.minimumRange || angle > settings.abortAngle) BeginExit(u);
                    else if (range <= settings.attackRange && angle <= settings.acquireAngle)
                    { u.phase = Phase.Prepare; u.age = 0f; }
                    else if (u.age >= Mathf.Max(.1f, settings.dashSeconds) ||
                        range > Mathf.Max(settings.attackRange, settings.dashAcquireRange) + 35f) BeginExit(u);
                    break;
                case Phase.Prepare:
                    if (range <= settings.minimumRange || angle > settings.abortAngle || range > settings.attackRange + 30f) BeginExit(u);
                    else if (u.age >= Mathf.Max(.1f, settings.warningSeconds))
                    {
                        // A close, aligned pass must earn its shot after the full warning.
                        if (range <= settings.attackRange && angle <= settings.acquireAngle)
                        { u.phase = Phase.Strafe; u.age = 0f; u.shotClock = 0f; }
                        else BeginExit(u);
                    }
                    break;
                case Phase.Strafe:
                    if (u.age >= settings.burstSeconds || range <= settings.minimumRange || angle > settings.abortAngle || range > settings.attackRange) BeginExit(u);
                    break;
                case Phase.Breakaway:
                    if (u.age >= settings.exitSeconds) { u.phase = Phase.Reposition; u.age = 0f; u.turnCommitted = false; }
                    break;
                case Phase.Reposition:
                    if (range > settings.minimumRange && (range >= settings.reapproachRange || retreatExpired) &&
                        u.cooldown <= 0f && angle <= settings.acquireAngle)
                    { u.phase = Phase.Approach; u.age = 0f; u.turnCommitted = false; }
                    break;
            }
            float targetSpeed = settings.approachSpeed, targetYaw = heading, turn = settings.approachTurn;
            switch (u.phase)
            {
                case Phase.AttackDash: targetSpeed = Mathf.Max(settings.approachSpeed, settings.dashSpeed); break;
                case Phase.Prepare: targetSpeed = settings.attackSpeed; break;
                case Phase.Strafe: targetSpeed = settings.attackSpeed; turn = settings.strafeTurn; break;
                case Phase.Breakaway: targetSpeed = settings.exitSpeed; targetYaw = u.exitYaw; turn = settings.repositionTurn; break;
                case Phase.Reposition:
                    targetSpeed = settings.exitSpeed; turn = settings.repositionTurn;
                    if (!retreatExpired && (range < settings.reapproachRange || u.cooldown > 0f))
                    { targetYaw = Heading(-delta,u.yaw); u.turnCommitted = false; }
                    else
                    {
                        // Do not demand separation forever from a persistent pursuer.
                        // Cooldown still gates the next warning/attack; no Viper counterattack.
                        if (retreatExpired) targetSpeed = settings.attackSpeed;
                        if (angle > 150f) u.turnCommitted = true;
                        if (angle < 75f) u.turnCommitted = false;
                        if (u.turnCommitted) targetYaw = u.yaw + u.side * 90f;
                    }
                    break;
            }
            Move(u, dt, targetSpeed, targetYaw, turn);
            if (u.phase == Phase.Strafe)
            {
                // Recheck after movement so even a long frame cannot launch a
                // fresh round beyond the close attack envelope.
                Vector3 aim = player.transform.position - t.position; aim.y = 0f;
                float shotRange = aim.magnitude;
                if (shotRange <= settings.minimumRange || shotRange > settings.attackRange ||
                    Mathf.Abs(Mathf.DeltaAngle(u.yaw, Heading(aim, u.yaw))) > settings.abortAngle)
                    BeginExit(u);
            }
            if (u.phase == Phase.Strafe)
            {
                u.shotClock -= dt;
                // No backlog of simultaneous shots after a long frame.
                if (u.shotClock <= 0f)
                {
                    gun.Fire(t.TransformPoint(u.muzzle), t.forward);
                    u.shotClock += 1f / Mathf.Max(1f,settings.roundsPerSecond);
                    u.shotClock = Mathf.Max(0f,u.shotClock); u.flashLeft = .045f;
                }
            }
            bool dash = u.phase == Phase.AttackDash;
            bool warn = dash || u.phase == Phase.Prepare || u.phase == Phase.Strafe;
            for (int i = 0; i < u.jets.Length; i++)
            {
                var jet = u.jets[i];
                jet.enabled = warn;
                if (!warn) continue;
                float side = i == 0 ? -1f : 1f;
                // Long swept cyan jets announce the dash; the original short
                // lateral jets remain the close preparation / burst tell.
                jet.SetPosition(1, dash ? new Vector3(side * 7.5f, .65f, -9f) :
                    new Vector3(side * 8.6f, .65f, -2.8f));
                jet.startWidth = dash ? 1.15f : .85f;
            }
            u.flash.enabled = u.flashLeft > 0f && u.phase == Phase.Strafe;
        }
        private bool TryRecoveryHeading(Unit u, Vector3 pos, out float yaw)
        {
            // Hysteresis prevents oscillation at the safety boundary. Return to
            // the interior instead of chasing the player along an edge.
            float margin = BoundaryReserve + (u.recovering ? RecoveryHysteresis : 0f);
            margin = Mathf.Min(margin, Mathf.Min(flightBounds.width, flightBounds.height) * .35f);
            bool edge = pos.x < flightBounds.xMin + margin || pos.x > flightBounds.xMax - margin ||
                pos.z < flightBounds.yMin + margin || pos.z > flightBounds.yMax - margin;
            bool nearProtected = false, playerProtected = false;
            if (protectedCenter.HasValue && protectedRadius > 0f)
            {
                float reserve = protectedRadius + ProtectedReserve + (u.recovering ? RecoveryHysteresis : 0f);
                nearProtected = FlatDistanceSquared(pos, protectedCenter.Value) < reserve * reserve;
                playerProtected = FlatDistanceSquared(player.transform.position, protectedCenter.Value) <
                    protectedRadius * protectedRadius;
            }
            u.recovering = edge || nearProtected;
            Vector3 center = new Vector3(flightBounds.center.x, pos.y, flightBounds.center.y);
            Vector3 inward = center - pos;
            if (playerProtected && !u.recovering && inward.sqrMagnitude < 320f * 320f)
            {
                // Hold in the interior while the player hides at the friendly field.
                Vector3 radial = -inward;
                if (radial.sqrMagnitude < 1f) radial = Vector3.forward;
                Vector3 tangent = Quaternion.Euler(0f, 90f * u.side, 0f) * radial.normalized;
                inward = tangent + radial.normalized * Mathf.Clamp((220f - radial.magnitude) / 100f, -1.5f, 1.5f);
            }
            yaw = Heading(inward, u.yaw);
            return u.recovering || playerProtected;
        }

        private static float FlatDistanceSquared(Vector3 a, Vector3 b)
        { Vector3 d = a - b; d.y = 0f; return d.sqrMagnitude; }

        private void Move(Unit u, float dt, float targetSpeed, float targetYaw, float turn)
        {
            var t = u.actor.transform;
            Vector3 pos = t.position;
            u.yaw = Mathf.MoveTowardsAngle(u.yaw, targetYaw, turn * dt);
            u.speed = Mathf.MoveTowards(u.speed, targetSpeed,
                (u.speed > targetSpeed ? settings.braking : settings.acceleration) * dt);
            var rotation = Quaternion.Euler(0f, u.yaw, 0f);
            Vector3 dir = rotation * Vector3.forward;
            float distance = u.speed * dt;
            // Last-resort swept travel cap, normally inactive because the AI
            // turns well in advance. Even a long frame cannot cross the limits.
            if (dir.x > .0001f) distance = Mathf.Min(distance, (flightBounds.xMax - .1f - pos.x) / dir.x);
            if (dir.x < -.0001f) distance = Mathf.Min(distance, (flightBounds.xMin + .1f - pos.x) / dir.x);
            if (dir.z > .0001f) distance = Mathf.Min(distance, (flightBounds.yMax - .1f - pos.z) / dir.z);
            if (dir.z < -.0001f) distance = Mathf.Min(distance, (flightBounds.yMin + .1f - pos.z) / dir.z);
            if (protectedCenter.HasValue && protectedRadius > 0f)
            {
                Vector3 offset = pos - protectedCenter.Value; offset.y = 0f;
                float outside = offset.sqrMagnitude - protectedRadius * protectedRadius;
                float along = Vector3.Dot(offset, dir);
                float discriminant = along * along - outside;
                if (outside >= 0f && along < 0f && discriminant >= 0f)
                    distance = Mathf.Min(distance, -along - Mathf.Sqrt(discriminant) - .1f);
            }
            t.SetPositionAndRotation(pos + dir * Mathf.Max(0f, distance), rotation);
        }

        private void BeginExit(Unit u)
        {
            if (u.phase == Phase.AttackDash || u.phase == Phase.Prepare || u.phase == Phase.Strafe) u.cooldown = Mathf.Max(0f,settings.attackCooldown);
            u.phase = Phase.Breakaway; u.age = 0f; u.passes++; u.exitYaw = u.yaw + u.side*30f; u.side = -u.side;
        }
        private static float Heading(Vector3 v,float fallback) => v.x*v.x+v.z*v.z > .001f ? Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg : fallback;
        internal void SetAltitude(float y)
        {
            foreach (var u in units) if (u.actor) { var p = u.actor.transform.position; p.y = y; u.actor.transform.position = p; }
        }
        private void Remove(int i)
        {
            var u = units[i];
            if (u.health) { missiles?.Unregister(u.health); feedback?.Untrack(u.health); }
            if (u.contact) radar?.Unregister(u.contact);
            if (u.actor) { u.actor.SetActive(false); Object.Destroy(u.actor); }
            units.RemoveAt(i);
        }
        internal void Clear()
        {
            for (int i = units.Count - 1; i >= 0; i--) Remove(i);
            gun.Clear(); if (warningMaterial) Object.Destroy(warningMaterial); warningMaterial = null;
            scrambleStarted = false; scrambleElapsed = 0d;
        }
    }
}
