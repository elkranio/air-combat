using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Owns recording/replay state only. The controller remains the sole owner
    // of movement and fuel; the lab supplies commands and their clock.
    internal sealed class AirshowFlightLab
    {
        private readonly FlightController flight;
        private readonly Afterburner fuel;
        private readonly List<AirshowCommand> recorded = new List<AirshowCommand>();
        private readonly List<AirshowSample> samples = new List<AirshowSample>();
        private List<AirshowCommand> replay;
        private int index;
        private double time, credit;
        private string output, inputHash;
        private AirshowRunResult expected;
        internal bool Recording { get; private set; }
        internal bool Replaying => replay != null;
        internal bool Holding { get; private set; }
        internal string Status { get; private set; } = "READY";
        internal float Elapsed => (float)time;
        internal bool OwnsClock => Replaying || Holding;

        internal AirshowFlightLab(FlightController controller, Afterburner resource)
        { flight = controller; fuel = resource; flight.FlightStepped += OnStep; }

        private void BeginSamples()
        {
            time = credit = 0; index = 0; samples.Clear();
            samples.Add(new AirshowSample(flight, fuel, 0f));
        }
        internal void BeginRecording()
        {
            Cancel(); recorded.Clear(); BeginSamples(); Recording = true; Status = "RECORDING";
        }
        private void OnStep(FlightInput input, float dt)
        {
            if (!Recording || dt <= 0f) return;
            if (dt > .5f || time + dt > 120 || recorded.Count >= 99999) { EndRecording(); return; }
            recorded.Add(new AirshowCommand(input, dt)); time += dt;
            samples.Add(new AirshowSample(flight, fuel, (float)time));
        }
        internal void EndRecording()
        {
            if (!Recording) return;
            Recording = false;
            if (recorded.Count == 0) { Status = "EMPTY RECORDING"; return; }
            try
            {
                string path = AirshowFlightRun.Resolve("last-recording.json");
                AirshowFlightRun.Save(path, new AirshowFlightRun { commands = recorded.ToArray() });
                var result = AirshowRunResult.Build(samples);
                result.inputHash = AirshowFlightRun.Fingerprint(path);
                AirshowFlightRun.Save(AirshowFlightRun.Resolve("last-recording-result.json"), result);
                Status = $"SAVED / {time:F2}s";
            }
            catch (Exception ex) { Status = "SAVE FAILED"; Debug.LogException(ex); }
        }
        internal void BeginReplay(List<AirshowCommand> steps, string resultPath, string hash, AirshowRunResult reference)
        {
            Cancel(); BeginSamples(); replay = steps; output = resultPath; inputHash = hash; expected = reference != null && reference.inputHash == hash ? reference : null;
            flight.SetManualDrive(true); Status = "REPLAY";
        }
        internal void Tick(float dt)
        {
            if (replay == null) return;
            credit += Math.Max(0, dt);
            while (replay != null && credit + 1e-8 >= replay[index].duration)
            {
                credit -= replay[index].duration;
                Step();
            }
        }
        private void Step()
        {
            var command = replay[index++];
            flight.StepManual(command.Input, command.duration);
            time += command.duration;
            samples.Add(new AirshowSample(flight, fuel, (float)time));
            if (index >= replay.Count) Finish();
        }
        internal void RunFast()
        {
            while (replay != null) Step();
        }
        private void Finish()
        {
            replay = null; Holding = true; // Keep the terminal sample on screen until R/F4/F5/F6/F7/F8.
            var result = AirshowRunResult.Build(samples);
            result.inputHash = inputHash;
            AirshowFlightRun.Save(output, result);
            Status = $"DONE / {time:F2}s / {result.steps} steps";
            if (expected?.samples != null && expected.samples.Length == samples.Count)
            {
                float pos = 0, yaw = 0, speed = 0, charge = 0;
                for (int i = 0; i < samples.Count; i++)
                {
                    var a = samples[i]; var b = expected.samples[i];
                    pos = Mathf.Max(pos, Vector3.Distance(a.position, b.position));
                    yaw = Mathf.Max(yaw, Mathf.Abs(Mathf.DeltaAngle(a.yaw, b.yaw)));
                    speed = Mathf.Max(speed, Mathf.Abs(a.speed - b.speed));
                    charge = Mathf.Max(charge, Mathf.Abs(a.fuel - b.fuel));
                }
                bool pass = pos <= .02f && yaw <= .02f && speed <= .001f && charge <= .0001f;
                Status = $"PARITY {(pass ? "PASS" : "FAIL")} / pos {pos:F4}";
                Debug.Log($"AIRSHOW03: parity {(pass ? "PASS" : "FAIL")} | max position {pos:F6}, yaw {yaw:F6}, speed {speed:F6}, fuel {charge:F6}");
            }
            else if (expected != null) { Status = "PARITY FAIL / sample count"; Debug.LogWarning("AIRSHOW03: parity sample count mismatch."); }
            Debug.Log("AIRSHOW03: result written to " + output);
        }
        internal void Cancel()
        {
            Recording = false; replay = null; Holding = false; expected = null;
            flight.SetManualDrive(false); Status = "READY"; time = credit = 0;
        }
        internal void Dispose() { Cancel(); flight.FlightStepped -= OnStep; }
    }
}
