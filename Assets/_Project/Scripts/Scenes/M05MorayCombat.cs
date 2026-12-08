using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // M05's adapter to the accepted SUB10 game actors. All timing is driven
    // by the existing mission tick. Reserve slots, not live counts, own identity.
    internal sealed class M05MorayCombat : IDisposable
    {
        private readonly MonoBehaviour owner;
        private readonly Transform player;
        private readonly PlayerHitPoints health;
        private readonly AircraftRadar radar;
        private readonly CombatHitFeedback feedback;
        private readonly M05MorayReserve reserve;
        private readonly GameObject prefab;
        private readonly MoraySandboxTuning tuning;
        private readonly MoraySandboxRoundTuning roundTuning;
        private readonly float revealSeconds;
        private readonly MoraySandboxUnit[] slots = new MoraySandboxUnit[4];
        private readonly bool[] created = new bool[4];
        private readonly List<MoraySandboxUnit> units = new List<MoraySandboxUnit>(4);
        private readonly List<MoraySandboxRound> rounds = new List<MoraySandboxRound>();
        private readonly Dictionary<MoraySandboxUnit, PlayerHitPoints> targets = new Dictionary<MoraySandboxUnit, PlayerHitPoints>(4);
        private bool disposed;
        internal int Spawned => units.Count;
        internal int Down
        {
            get { int count = 0; foreach (var u in units) if (!u || !u.Alive) count++; return count; }
        }

        internal M05MorayCombat(MonoBehaviour owner, Transform player, PlayerHitPoints health,
            AircraftRadar radar, CombatHitFeedback feedback, M05MorayReserve reserve, GameObject prefab,
            MoraySandboxTuning tuning, MoraySandboxRoundTuning roundTuning, float revealSeconds)
        {
            this.owner = owner; this.player = player; this.health = health; this.radar = radar;
            this.feedback = feedback; this.reserve = reserve; this.prefab = prefab; this.tuning = tuning;
            this.roundTuning = roundTuning; this.revealSeconds = Mathf.Max(0f, revealSeconds);
        }

        internal void TickUnits(float dt, Vector3 playerVelocity, M05FriendlyStrike strike)
        {
            if (disposed || !health.IsAlive) return;
            // Existing units get the frame first. A newly allocated actor has
            // its full reveal delay rather than consuming the spawn frame.
            bool overWater = reserve.IsPlayerOverWater(player.position);
            foreach (var u in units)
            {
                if (!u || !u.Alive) continue;
                targets.TryGetValue(u,out var previous);
                Vector3 velocity=Vector3.zero;
                var priority=strike != null ? strike.Priority(previous,u.transform.position,out velocity) : null;
                var target=priority ? priority : health;
                if (target != previous)
                    Debug.Log($"M05 MORAY08: {u.name} PRIORITY {(priority ? priority.name : "LYNX")}",owner);
                targets[u]=target;
                u.Tick(dt,target.transform.position,units,priority ? true : overWater,priority ? velocity : playerVelocity);
            }
            for (int pair = 0; pair < M05MorayReserve.PairCount; pair++)
            for (int member = 0; member < 2; member++)
            {
                int index = pair * 2 + member;
                if (created[index] || !reserve.TryGetPosition(pair, member, out Vector3 p)) continue;
                var root = new GameObject($"M05 / Moray {index + 1:00}");
                root.transform.SetParent(owner.transform, false);
                var unit = root.AddComponent<MoraySandboxUnit>();
                unit.Initialize(prefab, tuning, p, p, index, Fire, reserve.CanMove, revealSeconds);
                slots[index] = unit; created[index] = true; units.Add(unit);
                radar.Register(unit, discoveryPing: true);
            }
        }

        private void Fire(MoraySandboxUnit shooter, Transform loaded)
        {
            if (disposed || !health.IsAlive || !loaded) return;
            // TickUnits has already bound the current target for this actor.
            if (!targets.TryGetValue(shooter,out var target) || !target || !target.IsAlive || !target.isActiveAndEnabled) return;
            var prop = Object.Instantiate(loaded.gameObject, loaded.position, loaded.rotation, owner.transform);
            prop.name = "M05 / independent Moray round";
            prop.SetActive(true);
            rounds.Add(new MoraySandboxRound(prop.transform, shooter.transform, target, roundTuning,
                null, p => feedback.EmitInterceptionBurst(p, Vector3.up)));
        }

        internal void TickRounds(float dt)
        {
            if (disposed) return;
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                if (health.IsAlive && rounds[i].HasActiveTarget && rounds[i].Tick(dt)) continue;
                rounds[i].Dispose(); rounds.RemoveAt(i);
            }
        }

        // Normal Tab follows radar reach. Editor debug can inspect all revealed
        // live actors, without exposing deep reserve or changing actual radar.
        internal bool TryGetContact(int index, out Vector3 position, out bool exposed, bool debugFullRange)
        {
            position = default; exposed = false;
            if (index < 0 || index >= slots.Length) return false;
            var unit = slots[index];
            if (!unit || !unit.IsRadarVisible) return false;
            Vector3 delta = unit.RadarPosition - player.position; delta.y = 0f;
            float reach = radar.Range + unit.RadarThreatRadius;
            if (!debugFullRange && delta.sqrMagnitude > reach * reach) return false;
            position = unit.RadarPosition; exposed = unit.Vulnerable; return true;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var round in rounds) round.Dispose();
            rounds.Clear();
            foreach (var u in units)
            {
                if (!u) continue;
                if (radar) radar.Unregister(u);
                u.gameObject.SetActive(false); Object.Destroy(u.gameObject);
            }
            units.Clear();
        }
    }
}
