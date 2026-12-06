using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace AirCombat
{
    // JSON contract for a fictional, noncombat flight exercise. Recorded runs
    // retain actual frame durations; generated runs subdivide each command.
    [Serializable]
    public sealed class AirshowFlightRun
    {
        public int version = 1;
        public float stepSeconds;
        public AirshowCommand[] commands;

        public static string Folder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "AirshowRuns");
        public static string Resolve(string name) => Path.Combine(Folder, name);
        public static AirshowFlightRun Load(string path)
        {
            var run = JsonUtility.FromJson<AirshowFlightRun>(File.ReadAllText(path));
            if (run == null) throw new InvalidDataException("Empty flight run.");
            return run;
        }
        internal static string Fingerprint(string path)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        }
        internal static void Save(string path, object data)
        {
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
        }

        // Expand only once, before taking ownership of the live aircraft.
        // Bound memory/work even for malformed or unreasonably dense input.
        internal List<AirshowCommand> Expand()
        {
            if (version != 1 || commands == null || commands.Length == 0 || commands.Length > 100000 ||
                !Finite(stepSeconds) || stepSeconds < 0f || stepSeconds > .5f ||
                (stepSeconds > 0f && stepSeconds < .001f))
                throw new InvalidDataException("Invalid run header/stepSeconds (0 or .001..0.5).");
            var steps = new List<AirshowCommand>();
            double total = 0;
            foreach (var command in commands)
            {
                if (!Finite(command.duration) || command.duration <= 0f || !Finite(command.steer) ||
                    Mathf.Abs(command.steer) > 1f || (stepSeconds == 0f && command.duration > .5f))
                    throw new InvalidDataException("Invalid flight command duration/steer.");
                total += command.duration;
                if (total > 120.01) throw new InvalidDataException("Flight run exceeds 120 seconds.");
                double left = command.duration;
                do
                {
                    var step = command;
                    step.duration = stepSeconds == 0f ? command.duration : (float)Math.Min(left, stepSeconds);
                    if (steps.Count >= 100000) throw new InvalidDataException("Flight run exceeds 100000 steps.");
                    steps.Add(step);
                    left -= step.duration;
                } while (left > 0.0000001);
            }
            return steps;
        }
        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    // Both replay consumers read the same expanded commands and frame budget.
    // They still own what happens during a step and when the flight is released.
    internal sealed class AirshowReplayCursor
    {
        private readonly List<AirshowCommand> steps;
        private int index;
        private double credit;

        internal AirshowReplayCursor(List<AirshowCommand> steps) => this.steps = steps;

        internal bool Finished => index >= steps.Count;

        internal void AddFrameTime(float dt) => credit += Math.Max(0, dt);

        internal bool TryTakeDue(out AirshowCommand step)
        {
            if (!Finished && credit + 1e-8 >= steps[index].duration)
            {
                step = TakeNext();
                credit -= step.duration;
                return true;
            }
            step = default;
            return false;
        }

        internal AirshowCommand TakeNext() => steps[index++];
    }

    [Serializable]
    public struct AirshowCommand
    {
        public float duration, steer;
        public bool boost, maneuver, precision;
        internal FlightInput Input => new FlightInput(steer, boost, maneuver, precision);
        internal AirshowCommand(FlightInput input, float dt)
        {
            duration = dt; steer = input.Steer; boost = input.Boost;
            maneuver = input.Maneuver; precision = input.Precision;
        }
    }

    [Serializable]
    public struct AirshowSample
    {
        public float time, yaw, speed, fuel;
        public Vector3 position;
        public bool boosting, maneuvering;
        internal AirshowSample(FlightController flight, Afterburner resource, float time)
        {
            this.time = time; position = flight.transform.position;
            yaw = flight.transform.eulerAngles.y; speed = flight.CurrentSpeed;
            fuel = resource.Charge01; boosting = resource.IsActive; maneuvering = resource.IsManeuvering;
        }
    }

    [Serializable]
    public sealed class AirshowRunResult
    {
        public int version = 1;
        public string inputHash;
        public AirshowSample[] samples;
        public float duration, distance, minimumFuel;
        public int steps;
        internal static AirshowRunResult Build(List<AirshowSample> values)
        {
            var result = new AirshowRunResult { samples = values.ToArray(), steps = values.Count - 1,
                duration = values[values.Count - 1].time, minimumFuel = 1f };
            for (int i = 0; i < values.Count; i++)
            {
                result.minimumFuel = Mathf.Min(result.minimumFuel, values[i].fuel);
                if (i > 0) result.distance += Vector3.Distance(values[i - 1].position, values[i].position);
            }
            return result;
        }
    }
}
