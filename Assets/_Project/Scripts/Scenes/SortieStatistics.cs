using System;
using System.Collections.Generic;

namespace AirCombat
{
    // One instance per sortie. A delayed projectile keeps a token for the
    // attack that emitted it, never a pointer to the next attack or sortie.
    internal sealed class SortieStatistics
    {
        private sealed class Counter
        {
            internal string Name;
            internal int Attacks, Effective;
        }

        private readonly List<Counter> weapons = new List<Counter>();
        private bool recording, stopped;
        internal double Elapsed { get; private set; }

        // Bind only the equipped player slots. AI and unused mounts stay unbound.
        internal void BindWeapons(PlayerWeaponTrigger trigger)
        {
            if (trigger == null) return;
            BindWeapon(trigger.PrimaryHudStatus);
            BindWeapon(trigger.SecondaryHudStatus);
        }

        private void BindWeapon(object weapon)
        {
            if (weapon is AutocannonWeapon gun) gun.BindSortieStatistics(this);
            else if (weapon is ArcadeNursLauncher nurs) nurs.BindSortieStatistics(this);
            else if (weapon is ArcadeMissileLauncher aam) aam.BindSortieStatistics(this);
        }

        // Capture combat state before the mission clears its runtime actors.
        internal SortieResult CaptureLanding(string mission, bool success, PlayerHitPoints health,
            int air, int ground, int structures, SortieObjectiveResult[] objectives)
        {
            return new SortieResult(mission, success, Elapsed, health != null ? health.DamageTaken : -1,
                air, ground, structures, objectives, SnapshotWeapons());
        }

        // Keep the clock running through rollout, not the combat actors.
        internal SortieResult FinishLanding(SortieResult captured, PlayerHitPoints health)
        {
            Stop();
            if (captured == null) return null;
            return new SortieResult(captured.Mission, captured.Success, Elapsed,
                health != null ? health.DamageTaken : -1, captured.Air, captured.Ground, captured.Structures,
                captured.Objectives, captured.Weapons);
        }

        internal void Begin()
        {
            if (!stopped) recording = true;
        }

        internal void Tick(float dt)
        {
            if (recording && dt > 0f) Elapsed += dt;
        }

        internal void Stop()
        {
            recording = false;
            stopped = true;
        }

        // The weapon calls this only when an attack actually emits its first
        // projectile. Invoke the returned token on accepted damage, not contact.
        internal Action BeginAttack(string weapon)
        {
            if (!recording) return null;
            Counter counter = null;
            foreach (var entry in weapons)
                if (entry.Name == weapon) { counter = entry; break; }
            if (counter == null)
            {
                counter = new Counter { Name = weapon };
                weapons.Add(counter);
            }
            counter.Attacks++;
            bool credited = false;
            return () =>
            {
                if (!recording || credited) return;
                credited = true;
                counter.Effective++;
            };
        }

        internal SortieWeaponResult[] SnapshotWeapons()
        {
            var results = new SortieWeaponResult[weapons.Count];
            for (int i = 0; i < results.Length; i++)
                results[i] = new SortieWeaponResult(weapons[i].Name, weapons[i].Attacks, weapons[i].Effective);
            return results;
        }
    }

    internal readonly struct SortieWeaponResult
    {
        internal readonly string Name;
        internal readonly int Attacks, Effective;
        internal SortieWeaponResult(string name, int attacks, int effective)
        { Name = name; Attacks = attacks; Effective = effective; }
        internal float Ratio => Attacks > 0 ? (float)Effective / Attacks : 0f;
    }

    internal enum SortieObjectiveOutcome { Complete, Incomplete, Escaped, Unavailable }

    internal readonly struct SortieObjectiveResult
    {
        internal readonly string Name;
        internal readonly int Done, Total;
        internal readonly SortieObjectiveOutcome Outcome;
        internal readonly bool Optional;
        internal SortieObjectiveResult(string name, int done, int total, SortieObjectiveOutcome outcome, bool optional)
        { Name = name; Done = done; Total = total; Outcome = outcome; Optional = optional; }
    }

    // Mission-owned snapshot; no live actor or weapon references are retained.
    internal sealed class SortieResult
    {
        internal readonly string Mission;
        internal readonly bool Success;
        internal readonly double Seconds;
        internal readonly int Damage, Air, Ground, Structures;
        internal readonly SortieObjectiveResult[] Objectives;
        internal readonly SortieWeaponResult[] Weapons;

        internal SortieResult(string mission, bool success, double seconds, int damage,
            int air, int ground, int structures, SortieObjectiveResult[] objectives, SortieWeaponResult[] weapons)
        {
            Mission = mission; Success = success; Seconds = seconds; Damage = damage;
            Air = air; Ground = ground; Structures = structures;
            Objectives = (SortieObjectiveResult[])objectives.Clone();
            Weapons = (SortieWeaponResult[])weapons.Clone();
        }
    }
}
