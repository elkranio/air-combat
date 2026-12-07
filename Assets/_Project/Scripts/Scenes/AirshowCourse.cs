using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AirCombat
{
    // AIRSHOW06A: finite, ordered gate crossings own progress; the local visible
    // corridor owns the continuous time penalty. Reference times are metadata
    // only. No flight-controller or time-scale changes.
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
            public int version = 2;
            public string inputHash;
            public float halfWidth, gateSpacing, edgeTolerance, outsideTimeMultiplier, referenceDuration;
            public Gate[] gates;
        }

        private readonly FlightController flight;
        private readonly CourseData data;
        private readonly Gate[][] sections;
        private readonly bool waitForStart;
        private readonly float entryHeadingDot;
        // Only the active gate can advance. A small near miss at that gate
        // is allowed (and still incurs outside time), never a future gate.
        private const float NearMissAllowance = 4f;
        private const float MaxSampleDistance = 1f, MaxSampleSeconds = .02f;
        internal float HalfWidth => data.halfWidth;
        internal float EffectiveHalfWidth => data.halfWidth + data.edgeTolerance;
        internal int NextSection => next;
        internal int SectionCount => sections.Length;
        internal Vector3 ReferenceOffset { get; }
        internal ReadOnlySpan<Gate> Section(int index) => sections[index];
        private Vector3 previous;
        private int next, hits, misses;
        private double elapsed, outsideElapsed, bonusSeconds;
        private bool disposed, entryHeadingRejected;
        internal bool Started { get; private set; }
        internal bool Complete => next >= data.gates.Length;
        internal bool Outside { get; private set; }
        internal bool MissedActiveGate { get; private set; }
        internal float ActualTime => (float)elapsed;
        internal float OutsideSeconds => (float)outsideElapsed;
        internal float OutsidePenalty => (float)(outsideElapsed * (data.outsideTimeMultiplier - 1f));
        internal float OutsideTimeMultiplier => data.outsideTimeMultiplier;
        internal float AdjustedTime => Mathf.Max(0f, (float)(elapsed + outsideElapsed * (data.outsideTimeMultiplier - 1f) - bonusSeconds));
        internal bool TryAwardTimeBonus(float seconds)
        {
            if (!Started || Complete || disposed || !AirshowFlightRun.Finite(seconds) || seconds < 0f) return false;
            bonusSeconds += seconds;
            return true;
        }
        internal string Status => $"{(Complete ? "FINISH" : "COURSE")} | {next}/{data.gates.Length} | TIME {AdjustedTime:F2}s" +
            (Outside ? $"  OUT x{data.outsideTimeMultiplier:0.##}" : "");
        internal string Guidance
        {
            get
            {
                if (Complete) return "R retry | F11 free flight";
                Vector3 delta = data.gates[next].position - flight.transform.position; delta.y = 0f;
                float angle = Vector3.SignedAngle(flight.transform.forward, delta, Vector3.up);
                return $"{(Outside ? "REJOIN" : "NEXT")} {next + 1}/{data.gates.Length} | {delta.magnitude:F0}u | {(angle < -5f ? "LEFT" : angle > 5f ? "RIGHT" : "AHEAD")} {Mathf.Abs(angle):F0} deg";
            }
        }

        internal AirshowCourse(FlightController controller, AirshowRunResult result,
            float halfWidth, float spacing, float edgeTolerance, float outsideTimeMultiplier,
            Pose? referencePose = null, bool waitForStart = false, bool saveDiagnostics = true,
            float entryHeadingTolerance = 85f, bool translateReference = false)
        {
            flight = controller;
            this.waitForStart = waitForStart;
            entryHeadingDot = Mathf.Cos(Mathf.Clamp(entryHeadingTolerance, 1f, 85f) * Mathf.Deg2Rad);
            halfWidth = Mathf.Clamp(halfWidth, 4f, 35f);
            spacing = Mathf.Clamp(spacing, 12f, 80f);
            edgeTolerance = Mathf.Clamp(edgeTolerance, 0f, 4f);
            outsideTimeMultiplier = Mathf.Clamp(outsideTimeMultiplier, 1f, 6f);
            if (result == null || result.version != 1 || result.samples == null || result.samples.Length < 2 ||
                result.samples.Length > 100001 || !AirshowFlightRun.Finite(result.duration) || result.duration <= 0f || result.duration > 120.01f)
                throw new InvalidDataException("AIRSHOW04: invalid reference samples.");
            var samples = result.samples;
            var pose = referencePose ?? new Pose(flight.transform.position, flight.transform.rotation);
            if (translateReference)
            {
                var offset = pose.position - samples[0].position;
                ReferenceOffset = new Vector3(offset.x, 0f, offset.z);
            }
            if (Vector3.Distance(samples[0].position + ReferenceOffset, pose.position) > .05f ||
                Mathf.Abs(Mathf.DeltaAngle(samples[0].yaw, pose.rotation.eulerAngles.y)) > .05f)
                throw new InvalidDataException("AIRSHOW04: reference does not start at the current spawn.");
            var distances = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                var s = samples[i];
                if (!AirshowFlightRun.Finite(s.position.x) || !AirshowFlightRun.Finite(s.position.y) || !AirshowFlightRun.Finite(s.position.z) ||
                    !AirshowFlightRun.Finite(s.time) || !AirshowFlightRun.Finite(s.yaw) ||
                    Mathf.Abs(s.position.x + ReferenceOffset.x) > 1950f || Mathf.Abs(s.position.z + ReferenceOffset.z) > 1950f ||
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
                // Resample in the recorded coordinates so spacing and times are
                // independent of the scene's placement.
                return new Gate { position = Vector3.Lerp(aSample.position, bSample.position, t) + ReferenceOffset,
                    yaw = Mathf.LerpAngle(aSample.yaw, bSample.yaw, t), time = Mathf.Lerp(aSample.time, bSample.time, t), distance = distance };
            }
            // Even spacing avoids a tiny final gate right after its predecessor.
            int count = Mathf.Clamp(Mathf.RoundToInt(length / spacing), 1, 2000);
            data = new CourseData { inputHash = result.inputHash, halfWidth = halfWidth, gateSpacing = length / count,
                edgeTolerance = edgeTolerance, outsideTimeMultiplier = outsideTimeMultiplier,
                referenceDuration = result.duration, gates = new Gate[count] };
            for (int i = 0; i < count; i++) data.gates[i] = At(length * (i + 1) / count);
            int pathCount = Mathf.CeilToInt(length / 4f);
            var path = new Gate[pathCount + 1];
            for (int i = 0; i <= pathCount; i++) path[i] = At(length * i / pathCount);
            // Cache short centreline sections with exact gate endpoints. These
            // follow the rendered rails' resampling, with a round edge tolerance.
            sections = new Gate[count][];
            int pathIndex = 1;
            for (int i = 0; i < count; i++)
            {
                var from = i == 0 ? path[0] : data.gates[i - 1];
                var to = data.gates[i];
                var points = new List<Gate> { from };
                while (pathIndex < path.Length && path[pathIndex].distance < to.distance)
                {
                    if (path[pathIndex].distance > from.distance) points.Add(path[pathIndex]);
                    pathIndex++;
                }
                points.Add(to);
                sections[i] = points.ToArray();
            }
            // Reject an ambiguous course if its own reference cannot pass every
            // gate with zero outside time under the same runtime rules.
            previous = samples[0].position + ReferenceOffset;
            for (int i = 1; i < samples.Length && !Complete; i++)
                Advance(samples[i].position + ReferenceOffset, samples[i].time - samples[i - 1].time, false);
            if (!Complete || hits != count || outsideElapsed > .001)
                throw new InvalidDataException($"AIRSHOW06A: reference passed {hits}/{count}, outside {outsideElapsed:F3}s; adjust width/spacing or choose another run.");
            if (saveDiagnostics) AirshowFlightRun.Save(AirshowFlightRun.Resolve("course.json"), data);

            Restart();
            flight.FlightStepped += OnStep;
        }

        internal void Restart()
        {
            next = hits = misses = 0;
            elapsed = outsideElapsed = bonusSeconds = 0;
            Started = !waitForStart;
            Outside = false;
            MissedActiveGate = false;
            entryHeadingRejected = false;
            previous = flight.transform.position;
        }

#if UNITY_EDITOR
        // Explicit M05 rendezvous test only: no recorded or awarded score.
        internal void MarkCompleteForDebug()
        {
            Restart();
            Started = true;
            next = hits = data.gates.Length;
        }
#endif

        internal bool IsEntryHeadingAligned(Vector3 heading)
        {
            heading.y = 0f;
            return Vector3.Dot(heading.normalized, sections[0][0].Forward) >= entryHeadingDot;
        }

        internal bool TakeEntryHeadingRejection()
        {
            bool rejected = entryHeadingRejected;
            entryHeadingRejected = false;
            return rejected;
        }

        private void OnStep(FlightInput input, float dt)
        {
            Vector3 current = flight.transform.position;
            if (!Started)
            {
                // Entrance is an extra arming plane, not a 94th gate. A
                // forward, aligned crossing inside its finite width starts the clock.
                // Accept a step starting exactly on the plane as well (QA and
                // exact frame-boundary crossings). Wrong-way/remote passes do not arm.
                var gate = sections[0][0];
                float a = Vector3.Dot(previous - gate.position, gate.Forward);
                float b = Vector3.Dot(current - gate.position, gate.Forward);
                bool inbound = a <= 0f && b > 0f;
                bool outbound = a >= 0f && b < 0f;
                if (dt <= 0f || (!inbound && !outbound))
                { previous = current; return; }
                float fraction = Mathf.Clamp01(-a / (b - a));
                Vector3 crossing = Vector3.Lerp(previous, current, fraction);
                if (Mathf.Abs(Vector3.Dot(crossing - gate.position, gate.Right)) > EffectiveHalfWidth ||
                    Mathf.Abs(crossing.y - gate.position.y) > 1f || !InsideCorridor(crossing))
                { previous = current; return; }
                if (!inbound || !IsEntryHeadingAligned(flight.transform.forward))
                {
                    entryHeadingRejected = true;
                    previous = current;
                    return;
                }
                Started = true;
                previous = crossing;
                dt *= 1f - fraction;
            }
            Advance(current, dt, true);
        }

        // Preview sections are visual guidance only. A later branch cannot
        // clear the time penalty while the active gate is still outstanding.
        private bool InsideCorridor(Vector3 point)
        {
            if (Complete) return true;
            float limit2 = EffectiveHalfWidth * EffectiveHalfWidth;
            point.y = 0f;
            var points = sections[next];
            for (int j = 1; j < points.Length; j++)
            {
                Vector3 a = points[j - 1].position, b = points[j].position; a.y = b.y = 0f;
                Vector3 edge = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(point - a, edge) / Mathf.Max(.000001f, edge.sqrMagnitude));
                if ((point - (a + t * edge)).sqrMagnitude <= limit2) return true;
            }
            return false;
        }

        private bool CrossesActiveGate(Vector3 start, Vector3 end, out float fraction, out bool nearMiss,
            out bool crossedPlane)
        {
            var gate = data.gates[next];
            nearMiss = false;
            crossedPlane = false;
            Vector3 f = gate.Forward;
            float a = Vector3.Dot(start - gate.position, f);
            float b = Vector3.Dot(end - gate.position, f);
            fraction = -1f;
            // A finite forward crossing; remote or reverse plane crossings
            // cannot consume any gates. Epsilon admits the exact final sample.
            if (a >= 0f || b < -.001f || b <= a) return false;
            crossedPlane = b >= 0f;
            fraction = Mathf.Clamp01(-a / (b - a));
            Vector3 p = Vector3.Lerp(start, end, fraction);
            float lateral = Mathf.Abs(Vector3.Dot(p - gate.position, gate.Right));
            if (lateral <= EffectiveHalfWidth) return true;
            // A near miss consumes only this gate. Keep the final gate strict.
            nearMiss = next < data.gates.Length - 1 && lateral <= EffectiveHalfWidth + NearMissAllowance;
            return nearMiss;
        }

        internal Vector3 RecoveryApproach(float distance)
        {
            Gate gate = data.gates[next];
            float station = gate.distance - distance;
            Vector3 forward = gate.Forward;
            for (int i = next; i >= 0; i--)
            {
                var section = sections[i];
                for (int j = section.Length - 1; j > 0; j--)
                {
                    Gate a = section[j - 1], b = section[j];
                    if (station < a.distance) continue;
                    Vector3 point = Vector3.Lerp(a.position, b.position, Mathf.InverseLerp(a.distance, b.distance, station));
                    // A tight turn can fold the earlier route behind the gate's exit.
                    return Vector3.Dot(point - gate.position, forward) <= -15f
                        ? point : gate.position - forward * distance;
                }
            }
            Gate entry = sections[0][0];
            return entry.position + entry.Forward * station;
        }

        private void Accumulate(Vector3 start, Vector3 end, float seconds)
        {
            if (seconds <= 0f) return;
            elapsed += seconds;
            // Continuous time integration by short spatial/temporal samples;
            // no rounded 100 ms ticks or global Time.timeScale changes.
            if (!InsideCorridor(Vector3.Lerp(start, end, .5f)))
                outsideElapsed += seconds;
        }

        private void Advance(Vector3 current, float dt, bool live)
        {
            if (Complete || disposed || dt <= 0f) return;
            int slices = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Vector3.Distance(previous, current) / MaxSampleDistance,
                dt / MaxSampleSeconds)), 1, 128);
            float seconds = dt / slices;
            for (int i = 0; i < slices && !Complete; i++)
            {
                Vector3 start = Vector3.Lerp(previous, current, (float)i / slices);
                Vector3 end = Vector3.Lerp(previous, current, (float)(i + 1) / slices);
                if (!CrossesActiveGate(start, end, out float fraction, out bool nearMiss, out bool crossedPlane))
                {
                    if (live && crossedPlane) MissedActiveGate = true;
                    Accumulate(start, end, seconds);
                    continue;
                }

                Vector3 crossing = Vector3.Lerp(start, end, fraction);
                Accumulate(start, crossing, seconds * fraction);
                if (nearMiss) misses++; else hits++;
                next++;
                MissedActiveGate = false;
                // At most one gate per <=1-unit slice. No chain of expirations
                // or same-position projections can eat the remaining course.
                if (!Complete) Accumulate(crossing, end, seconds * (1f - fraction));
            }
            previous = current;
            Outside = !Complete && !InsideCorridor(current);
            if (live && Complete)
                Debug.Log($"AIRSHOW06A-FIX: {Status} | actual {ActualTime:F2}s | outside {OutsideSeconds:F2}s | bonus {bonusSeconds:F2}s | near misses {misses}");
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; flight.FlightStepped -= OnStep;
        }
    }
}
