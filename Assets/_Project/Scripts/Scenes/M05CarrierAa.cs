using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Mission ownership only: the existing DC11 arcade AA lab supplies all
    // receiver, lock, cadence, warning and projectile behaviour.
    internal sealed class M05CarrierAa : IDisposable
    {
        internal const int Count = 4;
        private readonly CarrierAaSandboxSite[] sites = new CarrierAaSandboxSite[Count];
        private readonly Transform[] sockets = new Transform[Count];
        private readonly PlayerHitPoints player;
        private readonly AircraftRadar radar;
        private readonly CarrierAaFireCycle cycle;
        private readonly SamWarningAudio warning;
        private readonly EnemyMissileThreatHud warningHud;
        private readonly bool ownsWarningHud;
        private readonly Func<int, PlayerHitPoints> choose;
        private M05FriendlyStrike strike;
        private bool active, frozen, disposed;
        internal int Down
        {
            get { int n=0; foreach (var s in sites) if (s && !s.Alive) n++; return n; }
        }
        internal string Status => active ? $"CARRIER AA {Count-Down}/{Count} LIVE" : "";
        internal MissionObjectiveRow Objective => active ? MissionObjectiveRow.Counter("Disable carrier AA",Down,Count,true,optional:true,resolved:frozen) : default;

        internal static bool Valid(Transform carrier, CarrierAaLoadout profile)
        {
            if (!carrier || !profile || !profile.IsConfigured) return false;
            for (int i=0;i<Count;i++)
            {
                var module=carrier.Find($"DefenseModule_{i+1:00}");
                var mesh=module ? module.GetComponent<MeshFilter>() : null;
                if (!mesh || !mesh.sharedMesh || !carrier.Find($"DefenseVisual_{i+1:00}")) return false;
            }
            return true;
        }

        internal M05CarrierAa(MonoBehaviour owner, Transform carrier, CarrierAaLoadout profile,
            PlayerHitPoints player, AircraftRadar radar, Camera view)
        {
            this.player=player; this.radar=radar;
            for (int i=0;i<Count;i++)
            {
                var module=carrier.Find($"DefenseModule_{i+1:00}");
                sockets[i]=carrier.Find($"DefenseVisual_{i+1:00}");
                sites[i]=module.gameObject.AddComponent<CarrierAaSandboxSite>();
                sites[i].Initialize(module.GetComponent<MeshFilter>().sharedMesh.bounds,profile);
                sites[i].SuspendSite();
            }
            warning=new SamWarningAudio(owner.gameObject);
            cycle=new CarrierAaFireCycle(sites,sockets,profile,radar,warning,player);
            choose=NearestEligible;
            var existing=owner.GetComponent<EnemyMissileThreatHud>();
            ownsWarningHud=!existing;
            warningHud=existing ? existing : owner.gameObject.AddComponent<EnemyMissileThreatHud>();
            warningHud.BindSamCue(view,player.transform,CurrentWarning);
        }

        internal void Begin(M05FriendlyStrike sortie)
        {
            strike=sortie;
            cycle.Reset(); active=true; frozen=false;
            foreach (var site in sites)
            {
                site.ResetSite();
                radar.Register(site);
            }
            Physics.SyncTransforms();
            Debug.Log("M05 CARRIERAA04: four live DC11 modules; existing loadout and cyclic scheduler.");
        }

        // The range lab already chooses the nearest eligible aircraft. Extend
        // its candidate set to Lynx and the two living mission SB02 actors.
        private PlayerHitPoints NearestEligible(int slot)
        {
            PlayerHitPoints best=cycle.Eligible(slot,player) ? player : null;
            float bestDistance=best ? DistanceSquared(slot,best) : float.PositiveInfinity;
            if (strike!=null)
                for (int i=0;i<M05FriendlyStrike.Count;i++)
                {
                    var candidate=strike.ActiveHealth(i);
                    if (!cycle.Eligible(slot,candidate)) continue;
                    float distance=DistanceSquared(slot,candidate);
                    if (distance<bestDistance) { best=candidate; bestDistance=distance; }
                }
            return best;
        }
        private float DistanceSquared(int slot,PlayerHitPoints target)
        {
            Vector3 delta=target.transform.position-sites[slot].transform.position;
            delta.y=0f;
            return delta.sqrMagnitude;
        }

        internal void Tick(float dt)
        {
            if (active && !frozen && !disposed) cycle.Tick(dt,choose);
        }
        private EnemyMissileStressTest.WarningCue? CurrentWarning()
        {
            if (!active || frozen || disposed || !player || !player.IsAlive || !cycle.IsWarningFor(player)) return null;
            Vector3 bearing=sites[cycle.Selected].transform.position;
            bearing.y=player.transform.position.y;
            return new EnemyMissileStressTest.WarningCue(bearing,cycle.WarningStartedWorld);
        }
        internal bool TryMap(int index,out Vector3 position,out float radius)
        {
            position=default; radius=0f;
            if (!active || index<0 || index>=Count || !sites[index] || !sites[index].IsRadarVisible) return false;
            position=sites[index].RadarPosition; radius=sites[index].RadarThreatRadius;
            return true;
        }
        // Final tableau: stop all shots/cues but keep the accepted module damage
        // and map/objective counts until the next reset.
        internal void Freeze()
        {
            if (!active || frozen) return;
            frozen=true; cycle.Stop();
        }
        // Restore the authored ship for the pre-combat show or the next attempt.
        // Receivers are allocated once, so R cannot add duplicate colliders.
        internal void Stop()
        {
            if (disposed || !active) return;
            cycle.Stop(); active=false; frozen=false; strike=null;
            foreach (var site in sites)
            {
                if (!site) continue;
                if (radar) radar.Unregister(site);
                site.SuspendSite();
            }
        }
        public void Dispose()
        {
            if (disposed) return;
            Stop(); disposed=true;
            if (warningHud)
            {
                warningHud.BindSamCue(null,null,null);
                if (ownsWarningHud) Object.Destroy(warningHud);
            }
            warning.Dispose();
            foreach (var site in sites) if (site) site.ReleaseSite();
        }
    }
}
