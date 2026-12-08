using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Shared arcade carrier AA scheduler. Both review labs use this exact
    // lock/cadence/launch path and the same independent DC11 loadout.
    internal sealed class CarrierAaFireCycle
    {
        private readonly CarrierAaSandboxSite[] sites;
        private readonly Transform[] sockets;
        private readonly CarrierAaLoadout loadout;
        private readonly AircraftRadar radar;
        private readonly SamWarningAudio warning;
        // Optional player-local feedback filter. Existing lab callers retain
        // their original cue and radar behavior when it is omitted.
        private readonly PlayerHitPoints playerWarningTarget;
        private readonly List<SurfaceToAirMissile> rounds = new List<SurfaceToAirMissile>();
        private int cursor, beepsRemaining;
        private float earliestFire, acquiredAt, nextBeep;
        private float warningStartedAt = -1f;
        private PlayerHitPoints lockedTarget;
        internal int Selected { get; private set; } = -1;
        internal int Shots { get; private set; }
        internal float Clock { get; private set; }
        internal float WarningStartedWorld { get; private set; } = -1f;
        internal string LastShot { get; private set; } = "NONE";
        internal CarrierAaFireCycle(CarrierAaSandboxSite[] sites, Transform[] sockets,
            CarrierAaLoadout loadout, AircraftRadar radar, SamWarningAudio warning, PlayerHitPoints playerWarningTarget = null)
        {
            this.sites = sites; this.sockets = sockets; this.loadout = loadout;
            this.radar = radar; this.warning = warning; this.playerWarningTarget = playerWarningTarget;
        }
        private bool PlayerFeedback(PlayerHitPoints target) => !playerWarningTarget || target == playerWarningTarget;
        internal bool IsWarningFor(PlayerHitPoints target) => target && lockedTarget == target &&
            WarningStartedWorld >= 0f && Eligible(Selected,target);
        internal bool Eligible(int slot, PlayerHitPoints target)
        {
            if (slot < 0 || slot >= sites.Length || !sites[slot] || !sites[slot].Alive ||
                !sites[slot].isActiveAndEnabled || !target || !target.IsAlive || !target.isActiveAndEnabled) return false;
            Vector3 delta = target.transform.position - sites[slot].transform.position;
            delta.y = 0f;
            float range = sites[slot].RadarThreatRadius;
            return delta.sqrMagnitude <= range * range;
        }
        internal void Tick(float dt, Func<int, PlayerHitPoints> chooseTarget)
        {
            if (dt <= 0f) return;
            Clock += dt;
            for (int i = rounds.Count-1; i >= 0; i--)
                if (!rounds[i] || !rounds[i].IsFlying) rounds.RemoveAt(i);
            bool lostLock = Selected >= 0 && !Eligible(Selected, lockedTarget);
            if (lostLock)
            {
                int lostSlot = Selected;
                string oldTarget = lockedTarget ? lockedTarget.name : "unavailable";
                CancelAcquisition();
                Debug.Log($"CARRIERAA: t={Clock:F2}s | SLOT {lostSlot+1:00} LOST LOCK {oldTarget}");
                // Prefer the already selected site if it has another eligible
                // target. Begin a fresh lock in this tick, not after a new cooldown.
                TryAcquire(lostSlot, chooseTarget);
            }
            // Single owner of cadence. A replacement lock never changes the
            // earliest permitted launch or inherits a previous lock's progress.
            float lead = loadout.PrelaunchWarningSeconds;
            float acquire = Mathf.Max(loadout.AcquisitionSeconds, lead);
            if (Selected < 0 && (lostLock || Clock >= earliestFire - acquire))
            {
                for (int step = 0; step < sites.Length; step++)
                {
                    int slot = (cursor + step) % sites.Length;
                    if (TryAcquire(slot, chooseTarget)) break;
                }
            }
            if (Selected < 0) return;
            // Picket-style silent lock, followed by three short pulses. A lost
            // target cancels both the audio and bearing, never fires early.
            if (warningStartedAt < 0f && Clock >= earliestFire - lead && Clock - acquiredAt >= acquire - lead)
            {
                warningStartedAt = Clock; WarningStartedWorld = Time.time;
                beepsRemaining = 3; nextBeep = Clock;
            }
            if (warningStartedAt >= 0f && beepsRemaining > 0 && Clock >= nextBeep)
            {
                if (PlayerFeedback(lockedTarget)) warning?.Play();
                beepsRemaining--;
                nextBeep = Clock + MissileWarningTiming.PulsePeriod;
            }
            if (Clock >= earliestFire && Clock - acquiredAt >= acquire && warningStartedAt >= 0f &&
                Clock - warningStartedAt >= lead && beepsRemaining == 0)
            {
                int slot = Selected;
                Fire(slot, lockedTarget);
                cursor = (slot + 1) % sites.Length;
                earliestFire = Clock + loadout.ShotInterval;
                CancelAcquisition();
            }
        }
        private bool TryAcquire(int slot, Func<int, PlayerHitPoints> chooseTarget)
        {
            if (!sites[slot] || !sites[slot].Alive || !sites[slot].isActiveAndEnabled) return false;
            var candidate = chooseTarget(slot);
            if (!Eligible(slot, candidate)) return false;
            Selected = slot; lockedTarget = candidate; acquiredAt = Clock;
            Debug.Log($"CARRIERAA: t={Clock:F2}s | SLOT {slot+1:00} ACQUIRE {candidate.name} | progress 0");
            return true;
        }
        private void Fire(int slot, PlayerHitPoints target)
        {
            var muzzle = sockets[slot];
            var direction = target.transform.position - muzzle.position;
            if (direction.sqrMagnitude < .01f) direction = Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(direction.normalized,
                Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > .98f ? Vector3.forward : Vector3.up);
            var shot = Object.Instantiate(loadout.MissilePrefab, muzzle.position, rotation);
            string targetName = target.gameObject.name;
            int shotNumber = ++Shots;
            shot.Launch(target.transform, target, PlayerFeedback(target) ? radar : null, sites[slot].transform, report =>
            {
                LastShot = $"#{shotNumber} {targetName}: {report}";
                Debug.Log($"CARRIERAA: t={Clock:F2}s | {LastShot}");
            });
            shot.BeginAngledLaunch(rotation);
            rounds.Add(shot);
            LastShot = $"SLOT {slot+1:00} / SHOT {Shots} / {targetName}";
            Debug.Log($"CARRIERAA: t={Clock:F2}s | {LastShot}");
        }
        private void CancelAcquisition()
        {
            Selected = -1; lockedTarget = null;
            warningStartedAt = WarningStartedWorld = -1f;
            beepsRemaining = 0;
            warning?.Stop();
        }
        internal void Stop()
        {
            CancelAcquisition();
            foreach (var shot in rounds)
            {
                if (!shot) continue;
                if (radar) radar.Unregister(shot);
                shot.gameObject.SetActive(false); Object.Destroy(shot.gameObject);
            }
            rounds.Clear();
        }
        internal void Reset()
        {
            Stop();
            cursor = Shots = 0; Clock = earliestFire = acquiredAt = nextBeep = 0f;
            LastShot = "NONE";
        }
    }
}
