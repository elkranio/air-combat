using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Visual operations lab only. One persistent actor per stand; no combat or mission dependencies.
    [DisallowMultipleComponent]
    public sealed class AirfieldOperationsTrial : MonoBehaviour
    {
        [Serializable]
        public sealed class Aircraft
        {
            public Transform root;
            public GameObject gear;
            public float groundY;
        }
        [SerializeField] private Aircraft[] aircraft;
        [SerializeField] private Camera observer;
        [SerializeField, Min(1f)] private float taxiSpeed = 19f;
        [SerializeField, Min(1f)] private float holdingSpeed = 85f;
        [SerializeField, Range(2f, 3f)] private float departureGap = 2.5f;
        [SerializeField, Range(40f, 60f)] private float trailingApproachSpeed = 45f;
        private enum Phase { Parked, Queued, TaxiOut, Takeoff, HoldingTurn, HoldingLeg, Approach, TaxiIn }
        private sealed class Unit
        {
            public Aircraft art;
            public Phase phase;
            public float standX, altitude, along, speed, bank;
            public float liftOffAt = -1f, touchdownAt = -1f;
            public Path outbound, inbound, holding;
        }
        private Unit[] units;
        // Return is a spaced pair on the same circuit, not a parking reservation.
        private const float RecoveryGateSpacing = 100f;
        private float bravoTaxiDelay, trialElapsed;
        private bool returnRequested, paused;
        private int rate = 1;
        private GUIStyle label;
        private const float TakeoffStart = -165f, LiftOffZ = -65f, AirGate = 310f, ApproachGate = -430f, ExitZ = 170f;
        public static float StandX(int i) => i == 0 ? 88f : 124f;
        public const float StandZ = -90f;
        public const float PavementTop = .08f;

#if UNITY_EDITOR
        public void Configure(Aircraft[] actors, Camera camera) { aircraft = actors; observer = camera; }
#endif
        private static Vector3 P(float x, float z) => new Vector3(x, 0f, z);

        private void Start()
        {
            if (aircraft == null || aircraft.Length != 2 || observer == null ||
                Array.Exists(aircraft, a => a == null || a.root == null || a.gear == null))
            { Debug.LogError("OPS01: incomplete authoring references.", this); enabled = false; return; }
            units = new Unit[2];
            for (int i = 0; i < units.Length; i++)
            {
                float x = StandX(i);
                units[i] = new Unit { art = aircraft[i], standX = x, altitude = 104f - i * 26f,
                    outbound = new Path(12f, P(x, StandZ), P(x, -40), P(48, -40), P(48, -200), P(0, -200), P(0, TakeoffStart)),
                    inbound = new Path(12f, P(0, ExitZ), P(0, 190), P(48, 190), P(48, -135), P(x, -135), P(x, StandZ)),
                    holding = new Path(120f, P(0, AirGate), P(0, 480), P(-420, 480), P(-420, -600), P(0, -600), P(0, ApproachGate)) };
            }
            ResetTrial(); SetView(1);
        }

        private void Update()
        {
            if (units == null) return;
            var keys = Keyboard.current;
            if (keys != null && Application.isFocused)
            {
                if (keys.tKey.wasPressedThisFrame) Scramble();
                if (keys.lKey.wasPressedThisFrame) RequestReturn();
                if (keys.rKey.wasPressedThisFrame) ResetTrial();
                if (keys.pKey.wasPressedThisFrame) paused = !paused;
                if (keys.fKey.wasPressedThisFrame) rate = rate == 1 ? 2 : 1;
                if (keys.digit1Key.wasPressedThisFrame) SetView(1);
                if (keys.digit2Key.wasPressedThisFrame) SetView(2);
                if (keys.digit3Key.wasPressedThisFrame) SetView(3);
            }
            if (paused) return;
            // Small substeps keep accelerated playback independent of render FPS.
            float left = Mathf.Min(Time.unscaledDeltaTime, .1f) * rate;
            while (left > .00001f)
            {
                float dt = Mathf.Min(left, 1f / 60f); left -= dt;
                Tick(dt);
            }
        }

        private void Tick(float dt)
        {
            trialElapsed += dt;
            if (units[0].phase == Phase.Queued) Change(units[0], Phase.TaxiOut);
            if (units[1].phase == Phase.Queued)
            {
                bravoTaxiDelay -= dt;
                if (bravoTaxiDelay <= 0f) Change(units[1], Phase.TaxiOut);
            }
            for (int i = 0; i < units.Length; i++) TickUnit(i, dt);
        }

        private void TickUnit(int i, float dt)
        {
            Unit u = units[i];
            switch (u.phase)
            {
                case Phase.TaxiOut:
                    if (Follow(u, u.outbound, u.art.groundY, taxiSpeed, 12f, dt, false, false)) Change(u, Phase.Takeoff);
                    break;
                case Phase.Takeoff:
                {
                    float z = TakeoffStart + u.along;
                    u.speed = Mathf.MoveTowards(u.speed, 95f, 24f * dt);
                    u.along = Mathf.Min(AirGate - TakeoffStart, u.along + u.speed * dt);
                    z = TakeoffStart + u.along;
                    if (u.liftOffAt < 0f && z >= LiftOffZ) u.liftOffAt = trialElapsed;
                    float climb = Mathf.InverseLerp(LiftOffZ, AirGate, z);
                    float height = Mathf.Lerp(u.art.groundY, u.altitude, Mathf.SmoothStep(0f, 1f, climb));
                    float pitch = 12f * Mathf.Sin(Mathf.PI * climb);
                    Pose(u, new Vector3(0, height, z), Quaternion.Euler(-pitch, 0, 0));
                    u.art.gear.SetActive(height < u.art.groundY + 12f);
                    if (z >= AirGate) Change(u, Phase.HoldingTurn);
                    break;
                }
                case Phase.HoldingTurn:
                    if (Follow(u, u.holding, u.altitude, holdingSpeed, 20f, dt, true, false))
                    {
                        // Alpha is ahead on the circuit. Land in flight order so
                        // Bravo can use this same circuit instead of waiting for parking.
                        if (returnRequested && AllDeparted() && CanApproach(i))
                            Change(u, Phase.Approach);
                        else Change(u, Phase.HoldingLeg);
                    }
                    break;
                case Phase.HoldingLeg:
                {
                    u.speed = Mathf.MoveTowards(u.speed, holdingSpeed, 20f * dt);
                    u.along = Mathf.Min(AirGate - ApproachGate, u.along + u.speed * dt);
                    u.bank = Mathf.MoveTowards(u.bank, 0f, 45f * dt);
                    Pose(u, new Vector3(0, u.altitude, ApproachGate + u.along), Quaternion.Euler(0, 0, u.bank));
                    if (u.along >= AirGate - ApproachGate) Change(u, Phase.HoldingTurn);
                    break;
                }
                case Phase.Approach:
                {
                    float z = ApproachGate + u.along;
                    float approachSpeed = i == 0 ? 65f : trailingApproachSpeed;
                    float desired = z < -150f ? approachSpeed : Mathf.Lerp(approachSpeed, taxiSpeed, Mathf.InverseLerp(-150f, 130f, z));
                    u.speed = Mathf.MoveTowards(u.speed, desired, 18f * dt);
                    u.along = Mathf.Min(ExitZ - ApproachGate, u.along + u.speed * dt);
                    z = ApproachGate + u.along;
                    if (u.touchdownAt < 0f && z >= -150f) u.touchdownAt = trialElapsed;
                    float descent = Mathf.InverseLerp(ApproachGate, -150f, z);
                    float height = Mathf.Lerp(u.altitude, u.art.groundY, Mathf.SmoothStep(0f, 1f, descent));
                    // A small flare fades out before taxi; the ground pose never dips below the slab.
                    float pitch = -8f * Mathf.Sin(Mathf.PI * descent) +
                        5f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(-190f, -100f, z));
                    u.bank = Mathf.MoveTowards(u.bank, 0f, 45f * dt);
                    Pose(u, new Vector3(0, height, z), Quaternion.Euler(-pitch, 0, u.bank));
                    u.art.gear.SetActive(true);
                    if (z >= ExitZ) Change(u, Phase.TaxiIn);
                    break;
                }
                case Phase.TaxiIn:
                    if (Follow(u, u.inbound, u.art.groundY, taxiSpeed, 12f, dt, false, true))
                    { Park(u); if (AllParked()) returnRequested = false; }
                    break;
            }
        }

        private bool Follow(Unit u, Path path, float y, float targetSpeed, float acceleration, float dt, bool air, bool stop)
        {
            float remain = path.Length - u.along;
            if (stop) targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(2f * acceleration * remain));
            u.speed = Mathf.MoveTowards(u.speed, targetSpeed, acceleration * dt);
            // Finish the last tiny distance even at low speed; never overshoot the stand.
            float step = Mathf.Max(stop ? .1f : 0f, u.speed) * dt;
            u.along = Mathf.Min(path.Length, u.along + step);
            path.Sample(u.along, out Vector3 point, out Vector3 heading);
            float desiredBank = 0f;
            if (air)
            {
                path.Sample(Mathf.Min(path.Length, u.along + 18f), out _, out Vector3 ahead);
                desiredBank = Mathf.Clamp(-Vector3.SignedAngle(heading, ahead, Vector3.up) * 2.4f, -22f, 22f);
            }
            u.bank = Mathf.MoveTowards(u.bank, desiredBank, 45f * dt);
            point.y = y;
            Pose(u, point, Quaternion.LookRotation(heading, Vector3.up) * Quaternion.Euler(0, 0, u.bank));
            return u.along >= path.Length;
        }

        private void Pose(Unit u, Vector3 local, Quaternion rotation)
        { u.art.root.SetPositionAndRotation(transform.TransformPoint(local), transform.rotation * rotation); }
        private static void Change(Unit u, Phase phase) { u.phase = phase; u.along = 0f; }
        private bool CanApproach(int i)
        {
            if (i == 0) return true;
            Unit lead = units[0];
            // A parked Alpha with no touchdown is not a completed recovery.
            return (lead.phase == Phase.Approach && lead.along >= RecoveryGateSpacing) ||
                lead.phase == Phase.TaxiIn || (lead.phase == Phase.Parked && lead.touchdownAt >= 0f);
        }
        private bool AllParked() => Array.TrueForAll(units, u => u.phase == Phase.Parked);
        private bool AllDeparted() => Array.TrueForAll(units, u => u.phase != Phase.Queued && u.phase != Phase.TaxiOut && u.phase != Phase.Takeoff);
        private void Park(Unit u)
        {
            Change(u, Phase.Parked); u.speed = u.bank = 0f;
            Pose(u, new Vector3(u.standX, u.art.groundY, StandZ), Quaternion.identity);
            u.art.gear.SetActive(true);
        }
        private void Scramble()
        {
            if (!AllParked()) return;
            returnRequested = false;
            // Bravo's stand is farther from the shared taxiway. Both aircraft
            // use identical acceleration and takeoff rolls; compensate for
            // the extra taxi distance to obtain the requested lift-off gap.
            float routeDelay = (units[1].outbound.Length - units[0].outbound.Length) / taxiSpeed;
            bravoTaxiDelay = Mathf.Max(0f, departureGap - routeDelay);
            foreach (Unit u in units)
            {
                u.liftOffAt = u.touchdownAt = -1f;
                Change(u, Phase.Queued);
            }
        }
        private void RequestReturn() { if (!AllParked()) returnRequested = true; }
        private void ResetTrial()
        {
            returnRequested = paused = false; rate = 1;
            bravoTaxiDelay = trialElapsed = 0f;
            foreach (Unit u in units) { Park(u); u.liftOffAt = u.touchdownAt = -1f; }
        }
        private void SetView(int view)
        {
            // No follow, zoom animation or camera shake. Change angle only by explicit input.
            Vector3 center = view == 2 ? P(-175, -60) : view == 3 ? P(80, -105) : P(35, 0);
            float size = view == 2 ? 620f : view == 3 ? 95f : 230f;
            float distance = view == 2 ? 1100f : view == 3 ? 230f : 470f;
            Quaternion rotation = transform.rotation * Quaternion.Euler(50f, 0f, 0f);
            observer.orthographic = true; observer.orthographicSize = size;
            observer.farClipPlane = 3000f;
            observer.transform.SetPositionAndRotation(transform.TransformPoint(center) - rotation * Vector3.forward * distance, rotation);
        }
        private void OnGUI()
        {
            if (units == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            GUILayout.BeginArea(new Rect(12, 12, 360, 280), GUI.skin.box);
            GUILayout.Label("OPS01 / DOMINION AIRFIELD", label);
            bool alphaRecovery = units[0].phase == Phase.Approach || units[0].phase == Phase.TaxiIn;
            bool bravoRecovery = units[1].phase == Phase.Approach || units[1].phase == Phase.TaxiIn;
            string clearance = !AllDeparted() ? "DEPARTURE" : alphaRecovery && bravoRecovery ? "PAIR RECOVERY" :
                alphaRecovery ? "ALPHA RECOVERY" : bravoRecovery ? "BRAVO RECOVERY" : "FREE";
            GUILayout.Label($"Runway: {clearance} | Return: {(returnRequested ? "REQUESTED" : "NO")}", label);
            string gap = units[1].liftOffAt >= 0f ? $"{units[1].liftOffAt - units[0].liftOffAt:F2}s" : "--";
            GUILayout.Label($"Lift-off gap: {gap} / target {departureGap:F1}s", label);
            string arrivalGap = units[1].touchdownAt >= 0f ? $"{units[1].touchdownAt - units[0].touchdownAt:F2}s" : "--";
            GUILayout.Label($"Touchdown gap: {arrivalGap}", label);
            for (int i = 0; i < units.Length; i++) GUILayout.Label($"{(i == 0 ? "ALPHA" : "BRAVO")}  {units[i].phase}  |  {units[i].speed:F0} u/s", label);
            GUILayout.BeginHorizontal();
            GUI.enabled = AllParked(); if (GUILayout.Button("T / Scramble")) Scramble();
            GUI.enabled = !AllParked(); if (GUILayout.Button("L / Land both")) RequestReturn();
            GUI.enabled = true; GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(paused ? "P / Resume" : "P / Pause")) paused = !paused;
            if (GUILayout.Button($"F / x{rate}")) rate = rate == 1 ? 2 : 1;
            if (GUILayout.Button("R / Reset")) ResetTrial();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1 / Base")) SetView(1);
            if (GUILayout.Button("2 / Airspace")) SetView(2);
            if (GUILayout.Button("3 / Apron")) SetView(3);
            GUILayout.EndHorizontal(); GUILayout.EndArea();
        }

        // Rounded authored route, arc-length sampled. Endpoints have exact headings;
        // no physics or snapping between straight/turn segments.
        private sealed class Path
        {
            private readonly List<Vector3> points = new List<Vector3>();
            private readonly List<float> distances = new List<float>();
            public float Length => distances[distances.Count - 1];
            public Path(float radius, params Vector3[] corners)
            {
                Add(corners[0]);
                for (int i = 1; i < corners.Length - 1; i++)
                {
                    Vector3 c = corners[i], prev = corners[i - 1], next = corners[i + 1];
                    float cut = Mathf.Min(radius, Mathf.Min(Vector3.Distance(prev, c), Vector3.Distance(next, c)) * .45f);
                    Vector3 a = c + (prev - c).normalized * cut, b = c + (next - c).normalized * cut;
                    Add(a);
                    for (int j = 1; j <= 32; j++)
                    { float t = j / 32f; Add(Vector3.Lerp(Vector3.Lerp(a, c, t), Vector3.Lerp(c, b, t), t)); }
                }
                Add(corners[corners.Length - 1]);
            }
            private void Add(Vector3 p)
            {
                if (points.Count == 0) { points.Add(p); distances.Add(0f); return; }
                float d = Vector3.Distance(points[points.Count - 1], p);
                if (d < .0001f) return;
                points.Add(p); distances.Add(Length + d);
            }
            private Vector3 Point(float d)
            {
                d = Mathf.Clamp(d, 0f, Length);
                int low = 0, high = distances.Count - 1;
                while (high - low > 1) { int m = (low + high) / 2; if (distances[m] <= d) low = m; else high = m; }
                return Vector3.Lerp(points[low], points[high], Mathf.InverseLerp(distances[low], distances[high], d));
            }
            public void Sample(float d, out Vector3 point, out Vector3 heading)
            {
                point = Point(d);
                heading = (Point(d + 1f) - Point(d - 1f)).normalized;
            }
        }
    }
}
