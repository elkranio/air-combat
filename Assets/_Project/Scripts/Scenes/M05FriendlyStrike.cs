using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // M05's fictional, authored friendly sortie. A separate lifecycle from
    // hostile aircraft, player weapons and the existing spectator sandbox.
    internal sealed class M05FriendlyStrike : IDisposable
    {
        internal const int Count = 2;
        private const float StartAt = 110f, DepartureGap = 2f;
        private const float AttackStart = 450f, ReleaseDistance = 135f;
        private const float ReturnTurnRate = 90f, HomeRadius = 40f;
        private enum State { Outbound, Turning, Returning, Home, Down }
        private sealed class Unit
        {
            internal GameObject Root;
            internal PlayerHitPoints Health;
            internal JetChassis Chassis;
            internal AfterburnerVfx Vfx;
            internal State State;
            internal Vector3 Velocity;
            internal bool OverWater;
            internal float Turned;
        }
        private readonly MonoBehaviour owner;
        private readonly GameObject art;
        private readonly CombatHitFeedback feedback;
        private readonly M05MorayReserve water;
        private readonly M05StrikeBombReview bombs;
        private readonly Unit[] units = new Unit[Count];
        private readonly Vector3 home, course, release;
        private readonly float cruise, attack;
        private readonly Material plume;
        private bool spawned, disposed;
        internal bool Spawned => spawned;
        internal bool BridgeDown => bombs.BridgeDown;
        internal bool InFlight => bombs.InFlight;
        internal int Down => CountState(State.Down);
        internal int Returned => CountState(State.Home);
        internal bool Resolved => spawned && Down + Returned == Count && !InFlight;
        internal string Status => !spawned ? "WAIT 01:50" : $"SB02 {Returned} HOME / {Down} DOWN";
        internal MissionObjectiveRow SortieObjective(float age) => new MissionObjectiveRow("Friendly strike", !spawned ? MissionObjectiveState.Pending : Resolved ? (BridgeDown ? MissionObjectiveState.Complete : MissionObjectiveState.Failed) : MissionObjectiveState.Active,
            !spawned ? $"{Mathf.CeilToInt(Mathf.Max(0f, StartAt-age))}s" : $"{Returned} RTB / {Down} LOST");
        internal MissionObjectiveRow BridgeObjective => new MissionObjectiveRow("Destroy carrier bridge", BridgeDown ? MissionObjectiveState.Complete : Resolved ? MissionObjectiveState.Failed : spawned ? MissionObjectiveState.Active : MissionObjectiveState.Pending);

        internal static bool Valid(GameObject art, Transform carrier)
        {
            if (!art || !carrier) return false;
            var chassis = art.GetComponent<JetChassis>();
            var island = carrier.Find("Island");
            var mesh = island ? island.GetComponent<MeshFilter>() : null;
            return chassis && chassis.HasRequiredSockets && carrier.Find("BridgeVisual") && mesh && mesh.sharedMesh &&
                mesh.sharedMesh.isReadable && island.GetComponent<MeshRenderer>();
        }

        internal M05FriendlyStrike(MonoBehaviour owner, GameObject art, Transform runway, Transform carrier,
            float altitude, float lynxCruise, CombatHitFeedback feedback, M05MorayReserve water, Material plume)
        {
            this.owner = owner; this.art = art; this.feedback = feedback; this.water = water; this.plume = plume;
            home = runway.position; home.y = altitude;
            Vector3 aim = carrier.Find("BridgeVisual").position; aim.y = altitude;
            course = (aim-home).normalized;
            release = aim-course*ReleaseDistance;
            cruise = Mathf.Max(1f, lynxCruise*.90f);
            attack = Mathf.Max(1f, lynxCruise*.50f);
            bombs = new M05StrikeBombReview(owner.transform, carrier, carrier.Find("Island"), carrier.Find("BridgeVisual"), feedback);
        }

        private int CountState(State state)
        {
            int n=0;
            foreach (var u in units) if (u != null && u.State == state) n++;
            return n;
        }

        private bool Active(Unit u) => u != null && u.Health && u.Health.IsAlive && u.Root && u.Root.activeInHierarchy &&
            u.State != State.Home && u.State != State.Down;

        private void Spawn()
        {
            spawned = true;
            // Both are airborne at the same checkpoint beat. Center the
            // accepted two-second in-air spacing on the runway marker.
            for (int i=0; i<Count; i++)
            {
                var actor = new GameObject($"M05 / SB02 {i+1:00}");
                actor.transform.SetParent(owner.transform,false);
                Vector3 p = home + course * ((.5f-i)*cruise*DepartureGap);
                actor.transform.SetPositionAndRotation(p, Quaternion.LookRotation(course, Vector3.up));
                var visual = Object.Instantiate(art,actor.transform,false);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                var chassis = visual.GetComponent<JetChassis>();
                actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Player);
                var hp = actor.AddComponent<PlayerHitPoints>();
                hp.InstallHitbox(); hp.ConfigureAircraftHealth(1);
                hp.Damaged += OnDamaged;
                var u = new Unit { Root=actor, Health=hp, Chassis=chassis, State=State.Outbound, Velocity=course*cruise,
                    OverWater=water.IsPlayerOverWater(p) };
                if (plume)
                {
                    u.Vfx = actor.AddComponent<AfterburnerVfx>();
                    u.Vfx.ConfigureScriptedManeuver(chassis,plume);
                }
                units[i] = u;
            }
            Debug.Log("M05 STRIKE03: 110.00s / two friendly SB02 airborne above runway",owner);
        }

        internal void Tick(float dt,float age)
        {
            if (disposed || dt <= 0f) return;
            if (!spawned)
            {
                if (age < StartAt) return;
                Spawn();
                dt = Mathf.Clamp(age-StartAt,0f,dt);
            }
            // Existing detached props advance even if both aircraft are lost.
            bombs.Tick(dt);
            for (int i=0; i<Count; i++)
            {
                var u = units[i];
                if (!Active(u)) continue;
                Vector3 before = u.Root.transform.position;
                Move(u,i,dt);
                if (!Active(u)) continue;
                u.Velocity = dt > .000001f ? (u.Root.transform.position-before)/dt : u.Velocity;
                bool over = water.IsPlayerOverWater(u.Root.transform.position);
                if (over != u.OverWater)
                    Debug.Log($"M05 STRIKE03: {u.Root.name} {(over ? "SEA ENTRY" : "LAND ENTRY")} | checkpoint {age:F2}s",owner);
                u.OverWater=over;
            }
        }

        private void Move(Unit u,int slot,float dt)
        {
            if (dt <= 0f) return;
            Transform t=u.Root.transform;
            if (u.State == State.Outbound)
            {
                float remaining=Mathf.Max(0f,Vector3.Dot(release-t.position,course));
                float approach=Mathf.Max(0f,remaining-(AttackStart-ReleaseDistance));
                float fastTime=Mathf.Min(dt,approach/cruise);
                float slowTime=dt-fastTime;
                float travel=Mathf.Min(remaining,fastTime*cruise+slowTime*attack);
                t.position += course*travel;
                if (u.Vfx) u.Vfx.SetScriptedManeuver(remaining-travel <= AttackStart-ReleaseDistance);
                if (remaining-travel > .001f) return;
                t.position=release;
                bombs.Release(slot,u.Chassis.MissileMount.position,course);
                if (u.Vfx) u.Vfx.SetScriptedManeuver(false);
                u.State=State.Turning;
                // A fixed visual half-turn after release, followed by home leg.
                return;
            }
            if (u.State == State.Turning)
            {
                float turn=Mathf.Min(180f-u.Turned,ReturnTurnRate*dt);
                t.rotation=Quaternion.AngleAxis(turn,Vector3.up)*t.rotation;
                t.position+=t.forward*(cruise*turn/ReturnTurnRate);
                u.Turned+=turn;
                if (u.Turned>=179.999f) u.State=State.Returning;
                return;
            }
            Vector3 toHome=home-t.position;
            if (toHome.magnitude <= HomeRadius || toHome.magnitude <= cruise*dt)
            {
                t.position=home;
                u.State=State.Home; u.OverWater=false;
                u.Root.SetActive(false);
                Debug.Log($"M05 STRIKE03: {u.Root.name} RETURNED",owner);
                return;
            }
            t.rotation=Quaternion.LookRotation(toHome,Vector3.up);
            t.position=Vector3.MoveTowards(t.position,home,cruise*dt);
        }

        private void OnDamaged(PlayerHitPoints hp,Vector3 point)
        {
            if (hp.IsAlive) return;
            foreach (var u in units)
            {
                if (u == null || u.Health != hp || u.State == State.Down || u.State == State.Home) continue;
                u.State=State.Down; u.OverWater=false;
                feedback.EmitInterceptionBurst(point,u.Root.transform.forward);
                u.Root.SetActive(false);
                Debug.Log($"M05 STRIKE03: {u.Root.name} DOWN | {bombs.Status}",owner);
                break;
            }
        }

        // Preserve a living over-water contact while eligible; otherwise pick
        // another currently eligible ally. Return legs keep the same priority.
        internal PlayerHitPoints Priority(PlayerHitPoints current,Vector3 from,out Vector3 velocity)
        {
            velocity=Vector3.zero;
            Unit best=null; float nearest=float.PositiveInfinity;
            foreach (var u in units)
            {
                if (!Active(u) || !u.OverWater) continue;
                if (u.Health == current) { velocity=u.Velocity; return current; }
                Vector3 delta=u.Root.transform.position-from; delta.y=0f;
                if (delta.sqrMagnitude<nearest) { nearest=delta.sqrMagnitude; best=u; }
            }
            if (best==null) return null;
            velocity=best.Velocity;
            return best.Health;
        }

        internal PlayerHitPoints ActiveHealth(int index) => index>=0 && index<Count && Active(units[index]) ? units[index].Health : null;

        internal bool TryMap(int index,out Vector3 position,out Vector3 forward)
        {
            position=forward=default;
            if (index<0 || index>=Count || !Active(units[index])) return false;
            position=units[index].Root.transform.position;
            forward=units[index].Root.transform.forward;
            return true;
        }

        internal void TickAfterSuccess(float dt) { if (!disposed) bombs.Tick(dt); }

        public void Dispose()
        {
            if (disposed) return;
            disposed=true;
            foreach (var u in units)
            {
                if (u==null) continue;
                if (u.Health) u.Health.Damaged-=OnDamaged;
                if (u.Root) { u.Root.SetActive(false); Object.Destroy(u.Root); }
            }
            bombs.Dispose();
        }
    }
}
