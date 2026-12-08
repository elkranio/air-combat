using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // STRIKE02: straight scripted approach with a positional attack-run phase.
    // Same live DC11 AA; no strike weapon, AI, player or mission state.
    [DisallowMultipleComponent, DefaultExecutionOrder(-70)]
    public sealed class M05StrikeRangeSandbox : MonoBehaviour
    {
        [SerializeField] private Transform carrier;
        [SerializeField] private GameObject kestrelArt;
        [SerializeField] private CarrierAaLoadout loadout;
        [SerializeField] private Camera view;
        [SerializeField] private bool strikeBombReview;
        [SerializeField] private Vector3 runway, bridge;
        [SerializeField, Min(1f)] private float lynxCruise = 70f;
        [SerializeField, Range(.1f, 1f)] private float speedRatio = .90f;
        [SerializeField, Range(.1f, 1f)] private float attackSpeedRatio = .50f;
        [SerializeField, Min(1f)] private float attackStartDistance = 450f;
        [SerializeField, Min(0f)] private float departureGap = 2f;
        [SerializeField, Min(1f)] private float releaseDistance = 135f;
        [SerializeField, Min(0f)] private float approachMargin = 160f;
        [SerializeField, Min(0f)] private float flightAltitude = 78f;
        private readonly CarrierAaSandboxSite[] sites = new CarrierAaSandboxSite[4];
        private readonly Transform[] sockets = new Transform[4];
        private readonly PlayerHitPoints[] aircraft = new PlayerHitPoints[2];
        private readonly AfterburnerVfx[] maneuverVfx = new AfterburnerVfx[2];
        private readonly float[] along = new float[2], deathTime = new float[2];
        private readonly bool[] passedRelease = new bool[2];
        private readonly LineRenderer[] deathMarks = new LineRenderer[2];
        private CarrierAaFireCycle cycle;
        private SamWarningAudio warning;
        private CombatHitFeedback feedback;
        private Material guideMaterial;
        private System.Func<int, PlayerHitPoints> chooseTarget;
        private Vector3 course, aim, lateral;
        private float startAlong, runwayAlong, endAlong, startFlightTime;
        private int farthest, mode = 1;
        private bool bound, finished;
        private M05StrikeBombReview bombReview;
        private float Speed => Mathf.Max(1f, lynxCruise * speedRatio);
        private float AttackSpeed => Mathf.Clamp(lynxCruise * attackSpeedRatio, 1f, Speed);
        private float DepartureGap => Mathf.Max(0f, departureGap);
        private float Gap => Speed * DepartureGap;
        private float AttackStart => Mathf.Max(runwayAlong, -Mathf.Max(attackStartDistance, releaseDistance));
        private float AttackEnd => Mathf.Max(AttackStart, -releaseDistance);
        private bool InAttack(float distance) => distance >= AttackStart && distance < AttackEnd;

        // The inverse of DistanceAtTime. A shared route clock preserves the
        // actual two-second departure gap even when only one aircraft slows.
        private float FlightTimeAt(float distance)
        {
            float before = Mathf.Max(0f, Mathf.Min(distance, AttackStart) - runwayAlong);
            float attack = Mathf.Max(0f, Mathf.Min(distance, AttackEnd) - AttackStart);
            float after = Mathf.Max(0f, distance - AttackEnd);
            return before / Speed + attack / AttackSpeed + after / Speed;
        }

        private float DistanceAtTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            float cruiseSeconds = (AttackStart - runwayAlong) / Speed;
            if (seconds < cruiseSeconds) return runwayAlong + seconds * Speed;
            seconds -= cruiseSeconds;
            float attackSeconds = (AttackEnd - AttackStart) / AttackSpeed;
            if (seconds < attackSeconds) return AttackStart + seconds * AttackSpeed;
            return AttackEnd + (seconds - attackSeconds) * Speed;
        }

#if UNITY_EDITOR
        public void Configure(Transform ship, GameObject art, CarrierAaLoadout profile, Camera camera,
            Vector3 runwayPosition, Vector3 bridgePosition, float cruise, float altitude)
        {
            carrier = ship; kestrelArt = art; loadout = profile; view = camera;
            runway = runwayPosition; bridge = bridgePosition;
            lynxCruise = cruise; flightAltitude = altitude;
        }
#endif
        private void Start()
        {
            if (!carrier || !kestrelArt || !loadout || !loadout.IsConfigured || !view)
            { Debug.LogError("STRIKE01: incomplete lab bindings.", this); return; }
            aim = bridge; aim.y = flightAltitude;
            runway.y = flightAltitude;
            Vector3 route = aim - runway;
            if (route.sqrMagnitude < 1f) { Debug.LogError("STRIKE01: empty M05 route.", this); return; }
            course = route.normalized; lateral = Vector3.Cross(Vector3.up, course);
            runwayAlong = -route.magnitude;
            float firstEntry = float.PositiveInfinity, maxDistance = -1f;
            var modules = new MeshFilter[4];
            for (int i = 0; i < sites.Length; i++)
            {
                var module = carrier.Find($"DefenseModule_{i+1:00}");
                sockets[i] = carrier.Find($"DefenseVisual_{i+1:00}");
                modules[i] = module ? module.GetComponent<MeshFilter>() : null;
                if (!modules[i] || !modules[i].sharedMesh || !sockets[i])
                { Debug.LogError($"STRIKE01: missing A2 slot {i+1}.", this); return; }
                Vector3 p = module.position; p.y = flightAltitude;
                float runwayDistance = (p-runway).sqrMagnitude;
                if (runwayDistance > maxDistance) { maxDistance = runwayDistance; farthest = i; }
                Vector3 relative = p - aim;
                float side = Vector3.Dot(relative, lateral);
                float radius = loadout.EngagementRange;
                if (Mathf.Abs(side) <= radius)
                    firstEntry = Mathf.Min(firstEntry, Vector3.Dot(relative, course) - Mathf.Sqrt(radius*radius-side*side));
            }
            if (float.IsPositiveInfinity(firstEntry))
            { Debug.LogError("STRIKE01: route never intersects carrier AA coverage.", this); return; }
            // Skip the long M05 cruise, not its geometry or separation. Both
            // aircraft have already departed, exactly departureGap seconds apart.
            startAlong = Mathf.Max(DistanceAtTime(DepartureGap), firstEntry - approachMargin);
            startFlightTime = FlightTimeAt(startAlong);
            endAlong = loadout.EngagementRange + 300f;
            for (int i = 0; i < sites.Length; i++)
            {
                sites[i] = modules[i].gameObject.AddComponent<CarrierAaSandboxSite>();
                sites[i].Initialize(modules[i].sharedMesh.bounds, loadout);
            }
            for (int i = 0; i < aircraft.Length; i++)
            {
                var actor = new GameObject($"{(strikeBombReview ? "SB02" : "Kestrel")} {i+1:00}");
                actor.transform.SetParent(transform, false);
                var visual = Instantiate(kestrelArt, actor.transform, false);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var team = actor.AddComponent<AircraftTeam>(); team.SetSide(AircraftSide.Player);
                var health = actor.AddComponent<PlayerHitPoints>();
                health.InstallHitbox(); health.ConfigureAircraftHealth(1);
                health.Damaged += OnDamaged;
                aircraft[i] = health;
            }
            feedback = gameObject.AddComponent<CombatHitFeedback>(); feedback.Bind(view);
            if (strikeBombReview)
            {
                var island = carrier.Find("Island");
                var socket = carrier.Find("BridgeVisual");
                if (!island || !socket || !island.GetComponent<MeshFilter>() || !island.GetComponent<MeshRenderer>())
                { Debug.LogError("STRIKEBOMB01: missing A2 island/bridge bindings.", this); return; }
                bombReview = new M05StrikeBombReview(transform, carrier, island, socket, feedback);
            }
            warning = new SamWarningAudio(gameObject);
            cycle = new CarrierAaFireCycle(sites, sockets, loadout, null, warning);
            chooseTarget = NearestEligible;
            CreateGuides();
            if (guideMaterial)
                for (int i = 0; i < aircraft.Length; i++)
                {
                    var chassis = aircraft[i].GetComponentInChildren<JetChassis>();
                    if (!chassis || !chassis.EngineLeft || !chassis.EngineRight) continue;
                    maneuverVfx[i] = aircraft[i].gameObject.AddComponent<AfterburnerVfx>();
                    maneuverVfx[i].ConfigureScriptedManeuver(chassis, guideMaterial);
                }
            bound = true;
            Restart(strikeBombReview ? 3 : 1);
        }
        private Vector3 At(float distance) => aim + course * distance;
        private PlayerHitPoints NearestEligible(int slot)
        {
            PlayerHitPoints best = null;
            float nearest = float.PositiveInfinity;
            foreach (var target in aircraft)
            {
                if (!cycle.Eligible(slot, target)) continue;
                Vector3 delta = target.transform.position - sites[slot].transform.position; delta.y = 0f;
                if (delta.sqrMagnitude < nearest) { best = target; nearest = delta.sqrMagnitude; }
            }
            return best;
        }
        private void Restart(int scenario)
        {
            if (!bound) return;
            cycle.Reset(); feedback.ResetEffects(); finished = false; mode = scenario;
            bombReview?.Reset();
            for (int i = 0; i < sites.Length; i++)
            {
                sites[i].ResetSite();
                if (mode == 3 || (mode == 1 && i != farthest))
                    sites[i].ApplyDamage(sites[i].transform.position, loadout.ModuleHp);
            }
            for (int i = 0; i < aircraft.Length; i++)
            {
                along[i] = DistanceAtTime(startFlightTime - DepartureGap*i);
                deathTime[i] = -1f; passedRelease[i] = false;
                var actor = aircraft[i];
                actor.transform.SetPositionAndRotation(At(along[i]), Quaternion.LookRotation(course, Vector3.up));
                actor.gameObject.SetActive(true); actor.ResetHealth();
                if (maneuverVfx[i]) maneuverVfx[i].SetScriptedManeuver(InAttack(along[i]));
                if (deathMarks[i]) deathMarks[i].enabled = false;
            }
            Physics.SyncTransforms(); FrameCamera();
            Debug.Log($"STRIKE02: {ModeName} | cruise {Speed:F1}u/s | attack {AttackSpeed:F1}u/s | gap {DepartureGap:F1}s | farthest slot {farthest+1:00} | M05 leg {-runwayAlong:F1}u | attack {-AttackStart:F1}u to {-AttackEnd:F1}u before bridge | runway to release {FlightTimeAt(AttackEnd):F2}s | skipped {startFlightTime:F2}s", this);
        }
        private string ModeName => mode == 1 ? $"FARTHEST ONLY / {farthest+1:00}" : mode == 2 ? "ALL FOUR" : "AA OFF";
        private void Update()
        {
            if (!bound) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Restart(1);
                else if (keys.digit2Key.wasPressedThisFrame) Restart(2);
                else if (keys.digit3Key.wasPressedThisFrame) Restart(3);
                else if (keys.rKey.wasPressedThisFrame) Restart(mode);
            }
            if (Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            // Keep the burning bridge visible after the range run ends.
            bombReview?.Tick(dt);
            if (finished) return;
            bool allDone = true;
            for (int i = 0; i < aircraft.Length; i++)
            {
                if (!aircraft[i].IsAlive) continue;
                // Position is a pure function of each aircraft's route time.
                // No AA state, steering or missile outcome influences its speed.
                float previous = along[i];
                float routeTime = startFlightTime + cycle.Clock + dt - DepartureGap*i;
                along[i] = DistanceAtTime(routeTime);
                aircraft[i].transform.position = At(along[i]);
                if (maneuverVfx[i]) maneuverVfx[i].SetScriptedManeuver(InAttack(along[i]));
                if (previous < AttackStart && along[i] >= AttackStart)
                    Debug.Log($"STRIKE02: {aircraft[i].name} ATTACK RUN at lab t={FlightTimeAt(AttackStart)-startFlightTime+DepartureGap*i:F2}s | {AttackSpeed:F1}u/s", this);
                if (!passedRelease[i] && along[i] >= -releaseDistance)
                {
                    passedRelease[i] = true;
                    if (bombReview != null)
                    {
                        var chassis = aircraft[i].GetComponentInChildren<JetChassis>();
                        // Sample the authored release pose, not the overshot frame.
                        Vector3 release = chassis.MissileMount.position + At(-releaseDistance) - aircraft[i].transform.position;
                        bombReview.Release(i, release, course);
                    }
                    float releaseTime = FlightTimeAt(-releaseDistance);
                    Debug.Log($"STRIKE02: {aircraft[i].name} REACHED RELEASE LINE at lab t={releaseTime-startFlightTime+DepartureGap*i:F2}s | from runway {releaseTime:F2}s | continuing at {Speed:F1}u/s", this);
                }
                if (along[i] < endAlong) allDone = false;
            }
            Physics.SyncTransforms();
            if (allDone && (bombReview == null || !bombReview.InFlight))
            {
                finished = true; cycle.Stop();
                Debug.Log($"STRIKE02: FINISHED | {ModeName} | shots {cycle.Shots} | A {Result(0)} | B {Result(1)}", this);
                return;
            }
            cycle.Tick(dt, chooseTarget);
        }
        private void OnDamaged(PlayerHitPoints health, Vector3 point)
        {
            if (health.IsAlive) return;
            int i = System.Array.IndexOf(aircraft, health);
            if (i < 0 || deathTime[i] >= 0f) return;
            deathTime[i] = cycle.Clock;
            feedback.EmitInterceptionBurst(point, course);
            if (deathMarks[i])
            {
                Vector3 p = health.transform.position;
                deathMarks[i].SetPosition(0, p-lateral*10f);
                deathMarks[i].SetPosition(1, p+lateral*10f);
                deathMarks[i].enabled = true;
            }
            Debug.Log($"STRIKE02: {health.name} DOWN at lab t={deathTime[i]:F2}s | {along[i]+releaseDistance:+0.0;-0.0;0.0}u relative to release (negative = before) | from runway {FlightTimeAt(along[i]):F2}s | world {health.transform.position}", this);
            health.gameObject.SetActive(false);
        }
        private void LateUpdate() { if (bound && (!finished || (bombReview != null && bombReview.HasReleased))) FrameCamera(); }
        private void FrameCamera()
        {
            if (bombReview != null && bombReview.HasReleased)
            {
                view.orthographicSize = 80f;
                Quaternion strikeRotation = Quaternion.Euler(50f,0f,0f);
                Vector3 strikeFocus = bombReview.CameraFocus;
                view.transform.SetPositionAndRotation(strikeFocus-strikeRotation*Vector3.forward*380f, strikeRotation);
                return;
            }
            // North-up/pitch 50 as in the main game. Put the rear survivor at
            // roughly 12% of screen width and reserve the right side for shots.
            int rear = aircraft[1].IsAlive ? 1 : aircraft[0].IsAlive ? 0 : -1;
            if (rear < 0) return;
            float aspect = Mathf.Max(.4f, view.aspect);
            float separation = aircraft[0].IsAlive && aircraft[1].IsAlive ? Mathf.Max(0f, along[0]-along[1]) : 0f;
            view.orthographicSize = Mathf.Max(80f, Mathf.Max((separation*Mathf.Abs(course.x)+40f)/(1.5f*aspect), separation*Mathf.Abs(course.z)*.7f));
            float halfWidth = view.orthographicSize * aspect;
            Vector3 focus = aircraft[rear].transform.position + Vector3.right*(halfWidth*.76f) + Vector3.forward*(course.z*separation*.5f);
            Quaternion rotation = Quaternion.Euler(50f,0f,0f);
            view.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*380f, rotation);
        }
        private void CreateGuides()
        {
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader) return;
            guideMaterial = new Material(shader) { name = "STRIKE01 / review guides" };
            var route = Line("M05 flight line", new Color(.55f,.80f,.85f,.55f), .38f);
            route.SetPosition(0, runway); route.SetPosition(1, At(endAlong+Gap));
            var attack = Line("Attack run begins", new Color(.2f,.92f,.95f,.95f), .9f);
            attack.SetPosition(0, At(AttackStart)-lateral*20f);
            attack.SetPosition(1, At(AttackStart)+lateral*20f);
            var release = Line("Release line", new Color(1f,.77f,.24f,.95f), 1.1f);
            release.SetPosition(0, At(-releaseDistance)-lateral*25f);
            release.SetPosition(1, At(-releaseDistance)+lateral*25f);
            for (int i=0; i<deathMarks.Length; i++)
            {
                deathMarks[i] = Line($"Down {i+1:00}",new Color(1f,.22f,.17f,.95f), .9f);
                deathMarks[i].enabled = false;
            }
        }
        private LineRenderer Line(string label, Color color, float width)
        {
            var line = new GameObject("STRIKE01 / "+label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false); line.useWorldSpace = true; line.positionCount = 2;
            line.sharedMaterial = guideMaterial; line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            return line;
        }
        private string Result(int i) => deathTime[i] >= 0f
            ? $"DOWN t={deathTime[i]:F1}s | release {along[i]+releaseDistance:+0.0;-0.0;0.0}u | {(passedRelease[i] ? "AFTER" : "BEFORE")}"
            : $"LIVE | {(InAttack(along[i]) ? "ATTACK" : passedRelease[i] ? "EXIT" : "CRUISE")} {(InAttack(along[i]) ? AttackSpeed : Speed):F1}u/s | release {along[i]+releaseDistance:+0.0;-0.0;0.0}u | {(passedRelease[i] ? "CROSSED" : "NOT YET")}";
        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12f,12f,630f,170f), GUIContent.none);
            GUI.Label(new Rect(22f,16f,600f,22f), (strikeBombReview ? "STRIKEBOMB01" : "STRIKE02")+" / 1 farthest AA | 2 all AA | 3 off | R retry");
            GUI.Label(new Rect(22f,39f,600f,22f), $"{ModeName} | {Speed:F1}/{AttackSpeed:F1}u/s | gap {DepartureGap:F1}s | t={cycle.Clock:F1}s | shots {cycle.Shots}");
            GUI.Label(new Rect(22f,62f,600f,22f), "A: "+Result(0));
            GUI.Label(new Rect(22f,85f,600f,22f), "B: "+Result(1));
            GUI.Label(new Rect(22f,108f,600f,22f), finished ? "FINISHED / R retry" : "Cyan = attack start | Gold = release | Red = down | Negative = before release");
            if (bombReview != null) GUI.Label(new Rect(22f,131f,600f,22f), bombReview.Status);
        }
        private void OnDisable() => cycle?.Stop();
        private void OnDestroy()
        {
            foreach (var health in aircraft) if (health) health.Damaged -= OnDamaged;
            bombReview?.Dispose();
            warning?.Dispose();
            if (guideMaterial) Destroy(guideMaterial);
        }
    }
}
