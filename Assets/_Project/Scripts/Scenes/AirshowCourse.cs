using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // AIRSHOW04: a course is derived from actual AIRSHOW03 flight samples.
    // The flight controller remains untouched. Gate tests use swept XZ segments,
    // ordered progress and a forgiving deadline; visuals never affect collision.
    internal sealed class AirshowCourse : IDisposable
    {
        [Serializable]
        internal struct Gate
        {
            public Vector3 position;
            public float yaw, time, distance;
            internal Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            internal Vector3 Right => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        }

        [Serializable]
        private sealed class CourseData
        {
            public int version = 1;
            public string inputHash;
            public float halfWidth, gateSpacing, graceSeconds, referenceDuration;
            public Gate[] gates;
        }

        private readonly FlightController flight;
        private readonly CourseData data;
        private readonly Gate[] path;
        private readonly GameObject root;
        private readonly Material material;
        private readonly LineRenderer left, right;
        private readonly LineRenderer[] markers = new LineRenderer[5];
        private Vector3 previous;
        private int next, hits, misses;
        private double elapsed;
        private float finishedTime;
        private bool disposed;
        internal bool Complete => next >= data.gates.Length;
        internal string Status => $"{(Complete ? "FINISH" : "COURSE")} | {hits}/{data.gates.Length} gates | {misses} misses | {(Complete ? finishedTime : (float)elapsed):F1}s";
        internal string Guidance
        {
            get
            {
                if (Complete) return "R retry | F11 free flight";
                Vector3 delta = data.gates[next].position - flight.transform.position; delta.y = 0f;
                float angle = Vector3.SignedAngle(flight.transform.forward, delta, Vector3.up);
                return $"NEXT {next + 1}/{data.gates.Length} | {delta.magnitude:F0}u | {(angle < -5f ? "LEFT" : angle > 5f ? "RIGHT" : "AHEAD")} {Mathf.Abs(angle):F0} deg";
            }
        }

        internal AirshowCourse(Transform owner, FlightController controller, AirshowRunResult result,
            float halfWidth, float spacing, float grace)
        {
            flight = controller;
            halfWidth = Mathf.Clamp(halfWidth, 4f, 35f);
            spacing = Mathf.Clamp(spacing, 12f, 80f);
            grace = Mathf.Clamp(grace, 1f, 15f);
            if (result == null || result.version != 1 || result.samples == null || result.samples.Length < 2 ||
                result.samples.Length > 100001 || !AirshowFlightRun.Finite(result.duration) || result.duration <= 0f || result.duration > 120.01f)
                throw new InvalidDataException("AIRSHOW04: invalid reference samples.");
            var samples = result.samples;
            if (Vector3.Distance(samples[0].position, flight.transform.position) > .05f ||
                Mathf.Abs(Mathf.DeltaAngle(samples[0].yaw, flight.transform.eulerAngles.y)) > .05f)
                throw new InvalidDataException("AIRSHOW04: reference does not start at the current spawn.");
            var distances = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                var s = samples[i];
                if (!AirshowFlightRun.Finite(s.position.x) || !AirshowFlightRun.Finite(s.position.y) || !AirshowFlightRun.Finite(s.position.z) ||
                    !AirshowFlightRun.Finite(s.time) || !AirshowFlightRun.Finite(s.yaw) ||
                    Mathf.Abs(s.position.x) > 1950f || Mathf.Abs(s.position.z) > 1950f ||
                    Mathf.Abs(s.position.y - samples[0].position.y) > .05f || (i > 0 && s.time <= samples[i - 1].time))
                    throw new InvalidDataException("AIRSHOW04: reference leaves the practice field or has invalid samples.");
                if (i > 0) distances[i] = distances[i - 1] + Vector3.Distance(samples[i - 1].position, s.position);
            }
            float length = distances[distances.Length - 1];
            if (length < 12f) throw new InvalidDataException("AIRSHOW04: reference too short.");
            Gate At(float distance)
            {
                int b = Array.BinarySearch(distances, distance);
                if (b < 0) b = ~b;
                b = Mathf.Clamp(b, 1, samples.Length - 1);
                var aSample = samples[b - 1]; var bSample = samples[b];
                float t = Mathf.InverseLerp(distances[b - 1], distances[b], distance);
                return new Gate { position = Vector3.Lerp(aSample.position, bSample.position, t),
                    yaw = Mathf.LerpAngle(aSample.yaw, bSample.yaw, t), time = Mathf.Lerp(aSample.time, bSample.time, t), distance = distance };
            }
            // Even spacing avoids a tiny final gate right after its predecessor.
            int count = Mathf.Clamp(Mathf.RoundToInt(length / spacing), 1, 2000);
            data = new CourseData { inputHash = result.inputHash, halfWidth = halfWidth, gateSpacing = length / count,
                graceSeconds = grace, referenceDuration = result.duration, gates = new Gate[count] };
            for (int i = 0; i < count; i++) data.gates[i] = At(length * (i + 1) / count);
            int pathCount = Mathf.CeilToInt(length / 4f);
            path = new Gate[pathCount + 1];
            for (int i = 0; i <= pathCount; i++) path[i] = At(length * i / pathCount);
            // Reject a course whose own reference cannot earn every gate under
            // the same ordered scoring rules. This catches ambiguous tight loops.
            previous = samples[0].position;
            for (int i = 1; i < samples.Length && !Complete; i++)
                Advance(samples[i].position, samples[i].time - samples[i - 1].time, false);
            if (!Complete || hits != count)
                throw new InvalidDataException($"AIRSHOW04: reference scored {hits}/{count}; adjust gate spacing or choose another run.");
            AirshowFlightRun.Save(AirshowFlightRun.Resolve("course.json"), data);

            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader) throw new InvalidOperationException("AIRSHOW04: missing course shader.");
            material = new Material(shader) { name = "Airshow / course preview" };
            root = new GameObject("Airshow / course preview");
            root.transform.SetParent(owner, false);
            left = MakeLine("Left corridor", .7f); right = MakeLine("Right corridor", .7f);
            for (int i = 0; i < markers.Length; i++) markers[i] = MakeLine("Gate " + i, 1.2f);
            Restart();
            flight.FlightStepped += OnStep;
        }

        private LineRenderer MakeLine(string name, float width)
        {
            var obj = new GameObject(name, typeof(LineRenderer)); obj.transform.SetParent(root.transform, false);
            var line = obj.GetComponent<LineRenderer>(); line.sharedMaterial = material;
            line.useWorldSpace = true; line.widthMultiplier = width; line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false; line.positionCount = 0;
            return line;
        }

        internal void Restart()
        {
            next = hits = misses = 0; elapsed = finishedTime = 0f;
            previous = flight.transform.position; RefreshVisuals();
        }

        private void OnStep(FlightInput input, float dt)
        {
            Advance(flight.transform.position, dt, true);
        }

        private void Advance(Vector3 current, float dt, bool live)
        {
            if (Complete || disposed || dt <= 0f) return;
            double startTime = elapsed; elapsed += dt;
            float cursor = 0f;
            bool changed = false;
            while (!Complete)
            {
                var gate = data.gates[next];
                Vector3 f = gate.Forward;
                float a = Vector3.Dot(previous - gate.position, f);
                float b = Vector3.Dot(current - gate.position, f);
                float fraction = a < -.001f && b >= -.001f && b > a ? Mathf.Clamp01(-a / (b - a)) : -1f;
                double deadline = gate.time + data.graceSeconds;
                bool crosses = fraction >= cursor && fraction <= 1f;
                if (crosses)
                {
                    Vector3 p = Vector3.Lerp(previous, current, fraction);
                    float lateral = Mathf.Abs(Vector3.Dot(p - gate.position, gate.Right));
                    double at = startTime + fraction * dt;
                    // A remote crossing of an infinite plane is not a gate event.
                    // A near miss consumes the gate; a distant miss expires on time.
                    if (lateral <= data.halfWidth * 3f && at <= deadline)
                    {
                        if (lateral <= data.halfWidth) hits++; else misses++;
                        next++; changed = true; cursor = fraction;
                        if (Complete) finishedTime = (float)at;
                        continue;
                    }
                }
                if (elapsed < deadline) break;
                misses++; next++; changed = true;
                cursor = Mathf.Max(cursor, Mathf.Clamp01((float)((deadline - startTime) / dt)));
                if (Complete) finishedTime = (float)deadline;
            }
            previous = current;
            if (live && changed) RefreshVisuals();
            if (live && Complete) Debug.Log("AIRSHOW04: " + Status);
        }

        private void RefreshVisuals()
        {
            if (Complete) { root.SetActive(false); return; }
            root.SetActive(true);
            Color active = new Color(1f, .73f, .17f, 1f), upcoming = new Color(.2f, .9f, 1f, .65f);
            for (int i = 0; i < markers.Length; i++)
            {
                var line = markers[i]; int index = next + i; line.enabled = index < data.gates.Length;
                if (!line.enabled) continue;
                var gate = data.gates[index]; Vector3 side = gate.Right * data.halfWidth;
                Vector3 a = gate.position - side, b = gate.position + side;
                line.positionCount = 4;
                line.SetPositions(new[] { a + Vector3.up * 5f, a, b, b + Vector3.up * 5f });
                line.startColor = line.endColor = i == 0 ? active : upcoming;
                line.widthMultiplier = i == 0 ? 1.6f : .85f;
            }
            float from = next == 0 ? 0f : data.gates[next - 1].distance;
            float to = data.gates[Mathf.Min(data.gates.Length - 1, next + markers.Length - 1)].distance;
            var l = new List<Vector3>(); var r = new List<Vector3>();
            void Add(Gate g) { l.Add(g.position - g.Right * data.halfWidth); r.Add(g.position + g.Right * data.halfWidth); }
            Add(next == 0 ? path[0] : data.gates[next - 1]);
            foreach (var p in path) if (p.distance > from && p.distance < to) Add(p);
            Add(data.gates[Mathf.Min(data.gates.Length - 1, next + markers.Length - 1)]);
            left.positionCount = l.Count; right.positionCount = r.Count;
            left.SetPositions(l.ToArray()); right.SetPositions(r.ToArray());
            left.startColor = left.endColor = right.startColor = right.endColor = new Color(.2f, .9f, 1f, .42f);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; flight.FlightStepped -= OnStep;
            if (root) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            if (material) UnityEngine.Object.Destroy(material);
        }
    }
}
