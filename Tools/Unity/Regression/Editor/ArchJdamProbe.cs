using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace AirCombat
{
    internal static class ArchJdamProbe
    {
        private delegate bool Sweep(Vector3 from, Vector3 to, out Vector3 point, out DamageableTarget target);
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static void Run(M04ShipTrial mission, FlightController player)
        {
            VerifyAllocationRecorder();
            var boat = Read<List<ShipPatrolUnit>>(mission, "boats").First(unit => unit.IsAlive);
            var box = boat.GetComponent<BoxCollider>();
            var launcher = Read<Component>(mission, "jdam");
            Type projectileType = typeof(M04ShipTrial).Assembly.GetType("AirCombat.JdamProjectile", true);
            var factory = projectileType.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
            var aim = box.bounds.center;
            Vector3 start = aim - Vector3.forward * 85f;
            start.y = player.transform.position.y;
            if (start.y < aim.y + 35f) start.y = aim.y + 78f;
            var shot = (Component)factory.Invoke(null, new object[]
            {
                launcher.transform, start, Vector3.forward, player.CruiseSpeed, aim,
                Read<Terrain>(launcher, "terrain"), Read<object>(launcher, "settings"),
                Read<Material>(launcher, "bodyMaterial"), Read<Material>(launcher, "trailMaterial"),
                Read<CombatHitFeedback>(launcher, "feedback"), Read<Collider>(launcher, "trialGroundMesh"), boat, box
            });
            try
            {
                Physics.SyncTransforms();
                var sample = (Sweep)projectileType.GetMethod("FirstContact", Fields).CreateDelegate(typeof(Sweep), shot);
                var near = aim + Vector3.up * (box.bounds.extents.y + 1f);
                Require(sample(near, aim, out _, out var contact) && contact == boat, "JDAM missed the authored M04 ship hitbox.");
                var clear = near + Vector3.up * 200f;
                Require(!sample(clear, clear + Vector3.forward, out _, out _), "JDAM empty-water probe was obstructed.");
                Measure("authored hull", sample, near, aim);
                Measure("empty sweep", sample, clear, clear + Vector3.forward);
                DenseContact(sample, boat, aim);

                var step = (Func<float,bool>)projectileType.GetMethod("Step", Fields).CreateDelegate(typeof(Func<float,bool>), shot);
                int hpBefore = Read<int>(boat, "hp");
                int ticks = 0;
                using var allocations = RecordAllocations();
                long heapBefore = Profiler.GetMonoUsedSizeLong();
                int collections = GC.CollectionCount(0);
                long started = Stopwatch.GetTimestamp();
                bool live;
                do { live = step(1f / 30f); ticks++; } while (live && ticks < 600);
                long elapsed = Stopwatch.GetTimestamp() - started;
                long heapGrowth = Profiler.GetMonoUsedSizeLong() - heapBefore;
                bool collected = GC.CollectionCount(0) != collections;
                int events = StopAllocations(allocations);
                Require(!live && (bool)projectileType.GetProperty("AcceptedHit", Fields).GetValue(shot) &&
                    Read<int>(boat, "hp") < hpBefore, "One M04 JDAM release did not reach its authored target.");
                Debug.Log($"ARCH JDAM release: {ticks} steps at 30 Hz, {events} GC.Alloc events including impact, " +
                    $"{HeapGrowth(heapGrowth,collected)}, " +
                    $"{Milliseconds(elapsed):F3} ms total, hull HP {hpBefore}->{Read<int>(boat, "hp")}.");
            }
            finally { Object.DestroyImmediate(shot.gameObject); }
        }

        private static void Measure(string name, Sweep sweep, Vector3 from, Vector3 to)
        {
            const int reps = 4096;
            for (int i = 0; i < 128; i++) sweep(from, to, out _, out _);
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < reps; i++) sweep(from, to, out _, out _);
            long ticks = Stopwatch.GetTimestamp() - start;
            const int allocationReps = 128;
            using var allocations = RecordAllocations();
            long heapBefore = Profiler.GetMonoUsedSizeLong();
            int collections = GC.CollectionCount(0);
            for (int i = 0; i < allocationReps; i++) sweep(from, to, out _, out _);
            long heapGrowth = Profiler.GetMonoUsedSizeLong() - heapBefore;
            bool collected = GC.CollectionCount(0) != collections;
            int events = StopAllocations(allocations);
            Debug.Log($"ARCH JDAM {name}: {events} GC.Alloc events / {allocationReps} calls, " +
                $"{HeapGrowth(heapGrowth,collected)}, {reps} timing calls, " +
                $"{1000*Milliseconds(ticks)/reps:F3} us/call.");
        }

        private static string HeapGrowth(long bytes, bool collected) => collected
            ? "net heap delta discarded after GC"
            : $"{bytes} B net managed heap growth";

        private static ProfilerRecorder RecordAllocations() => ProfilerRecorder.StartNew(
            ProfilerCategory.Internal, "GC.Alloc", 2048, ProfilerRecorderOptions.CollectOnlyOnCurrentThread);

        private static int StopAllocations(ProfilerRecorder allocations)
        {
            allocations.Stop();
            Require(allocations.Valid && allocations.Count < allocations.Capacity,
                "GC allocation recorder is unavailable or saturated.");
            return allocations.Count;
        }

        private static void VerifyAllocationRecorder()
        {
            using var allocations = RecordAllocations();
            var sample = new byte[2048];
            GC.KeepAlive(sample);
            Require(StopAllocations(allocations)>0, "GC allocation recorder failed its byte-array control.");
        }

        private static void DenseContact(Sweep sweep, ShipPatrolUnit target, Vector3 aim)
        {
            const int count = 128;
            var decoys = new GameObject("ARCH JDAM ignored geometry");
            try
            {
                for (int i=0; i<count; i++)
                {
                    var item = new GameObject("Ignored collider");
                    item.transform.SetParent(decoys.transform);
                    item.transform.position = aim + Vector3.up * (8f + i*.4f);
                    item.AddComponent<BoxCollider>().size = Vector3.one * .25f;
                }
                Physics.SyncTransforms();
                var from = aim + Vector3.up * 66f;
                var hits = Physics.RaycastAll(from, Vector3.down, 66f, ~0, QueryTriggerInteraction.Ignore);
                Require(hits.Length >= count + 1 && sweep(from, aim, out _, out var contact) && contact == target,
                    "JDAM selected the wrong target behind dense ignored geometry.");
                Measure("dense sweep", sweep, from, aim);
                Debug.Log($"ARCH JDAM density: {hits.Length} candidates, authoritative authored ship retained.");
            }
            finally { Object.DestroyImmediate(decoys); }
        }

        private static double Milliseconds(long ticks) => 1000d * ticks / Stopwatch.Frequency;
        private static T Read<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Fields).GetValue(instance);
        private static void Require(bool good, string message)
        {
            if (!good) throw new InvalidOperationException(message);
        }
    }
}
