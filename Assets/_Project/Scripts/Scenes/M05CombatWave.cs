using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // One mission-owned fictional arcade wave. No scene actors or input while
    // the show/story is active. The sandbox flight/shot logic is reused as-is.
    internal sealed class M05CombatWave : IDisposable
    {
        private const int GroupSize = 3, AircraftHp = 20;
        private sealed class Unit
        {
            internal GameObject Root;
            internal PlayerHitPoints Health;
            internal RadarAirContact Contact;
            internal HarrierFlight Flight;
            internal DominionGaussTrial Gun;
            internal bool Bomber;
        }
        private readonly MonoBehaviour owner;
        private readonly FlightController player;
        private readonly PlayerWeaponTrigger trigger;
        private readonly PlayerHitPoints playerHealth;
        private readonly Camera view;
        private readonly AircraftRadar radar;
        private readonly CombatHud hud;
        private readonly Transform runway, carrier;
        private readonly GameObject fighterArt, bomberArt;
        private readonly GaussWeapon gauss;
        private readonly ArcadeBombLauncher bomb;
        private readonly List<Unit> units = new List<Unit>(GroupSize * 2);
        private bool equipped, running;
        private int fighterDown, bomberDown;
        private float age, bomberSpeed, arrivalRadius;
        private Vector3 destination;
        internal bool Started { get; private set; }
        internal bool WaveCleared => Started && fighterDown == GroupSize && bomberDown == GroupSize;
        internal string Status => $"BOMBERS {bomberDown}/{GroupSize} | FIGHTERS {fighterDown}/{GroupSize}";
        internal MissionObjectiveRow BomberObjective => MissionObjectiveRow.Counter("Intercept bombers", bomberDown, GroupSize, true);
        internal MissionObjectiveRow FighterObjective => MissionObjectiveRow.Counter("Destroy fighters", fighterDown, GroupSize, true);

        internal M05CombatWave(MonoBehaviour owner, FlightController player, PlayerWeaponTrigger trigger,
            PlayerHitPoints playerHealth, Camera view, AircraftRadar radar, CombatHitFeedback feedback,
            CombatHud hud, Collider ground, Transform runway, Transform carrier, GameObject fighterArt, GameObject bomberArt,
            Material core, Material trail)
        {
            this.owner = owner; this.player = player; this.trigger = trigger; this.playerHealth = playerHealth;
            this.view = view; this.radar = radar; this.hud = hud; this.runway = runway; this.carrier = carrier;
            this.fighterArt = fighterArt; this.bomberArt = bomberArt;
            if (!ground || !radar || !player.GetComponent<AircraftTeam>() ||
                !fighterArt.GetComponent<MeshFilter>() || !bomberArt.GetComponent<MeshFilter>())
                throw new InvalidOperationException("M05 COMBAT01: invalid ground, team, radar or Harrier mesh.");
            player.GetComponent<AircraftTeam>().SetSide(AircraftSide.Player);
            gauss = player.gameObject.AddComponent<GaussWeapon>();
            gauss.ConfigureArt(core, trail);
            gauss.enabled = false;
            bomb = owner.gameObject.AddComponent<ArcadeBombLauncher>();
            if (!bomb.Bind(player, trigger, ground, feedback))
                throw new InvalidOperationException("M05 COMBAT01: BOMB03 binding failed.");
            bomb.enabled = false;
        }

        internal void Equip()
        {
            if (equipped) return;
            trigger.enabled = false;
            foreach (var behaviour in player.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is ITriggeredWeapon && behaviour != gauss) behaviour.enabled = false;
            gauss.enabled = true; bomb.enabled = true;
            trigger.EquipDualSlots(gauss, bomb);
            gauss.ResetForTrial(Time.time); bomb.ResetTrial();
            if (hud) hud.BindCombatLoadout(trigger, playerHealth);
            equipped = true;
        }

        internal void Begin(float altitude, Rect operation, float spawnDistance, float lead, float spacing,
            float speedRatio, float radius)
        {
            if (Started) return;
            Equip();
            destination = runway.position; destination.y = altitude;
            // Fixed incoming arc from the authored carrier side. The current
            // carrier itself is outside the playable boundary; spawn the two
            // already airborne trios inside it at the manual handoff.
            Vector3 origin = carrier.position; origin.y = altitude;
            Vector3 outbound = (origin - destination).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, outbound);
            float far = Mathf.Max(350f, spawnDistance);
            float near = Mathf.Max(250f, far - Mathf.Max(1f, lead));
            for (int i = 0; i < GroupSize; i++)
            {
                float lateral = (i - 1) * spacing;
                Spawn(false, Position(near, lateral), destination);
                Spawn(true, Position(far, lateral), destination);
            }
            Vector3 Position(float along, float lateral)
            {
                Vector3 p = destination + outbound * along + side * lateral;
                p.x = Mathf.Clamp(p.x, operation.xMin + 100f, operation.xMax - 100f);
                p.z = Mathf.Clamp(p.z, operation.yMin + 100f, operation.yMax - 100f);
                return p;
            }
            bomberSpeed = Mathf.Max(1f, player.CruiseSpeed * speedRatio);
            arrivalRadius = Mathf.Max(1f, radius);
            age = 0f; Started = running = true;
            Physics.SyncTransforms();
            // Actual release owns flight authority. Only the mission enables input.
            trigger.enabled = true;
            Debug.Log($"M05 COMBAT01: 3+3 airborne | LMB {trigger.PrimaryHudStatus?.HudName} | RMB {trigger.SecondaryHudStatus?.HudName}", owner);
        }

        private void Spawn(bool isBomber, Vector3 position, Vector3 target)
        {
            var prefab = isBomber ? bomberArt : fighterArt;
            var root = new GameObject($"M05 / Harrier {(isBomber ? "Bomber" : "Fighter")} {units.Count / 2 + 1:00}");
            root.transform.SetParent(owner.transform, false);
            root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            var visual = Object.Instantiate(prefab, root.transform, false);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
            var hp = root.AddComponent<PlayerHitPoints>();
            hp.InstallHitbox(); hp.ConfigureAircraftHealth(AircraftHp);
            var bounds = prefab.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box = root.GetComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;
            var unit = new Unit { Root = root, Health = hp, Bomber = isBomber, Contact = root.AddComponent<RadarAirContact>() };
            if (!isBomber)
            {
                unit.Flight = new HarrierFlight(root.transform, visual.transform, player.transform, player.CruiseSpeed);
                unit.Gun = new DominionGaussTrial(hp, gauss);
            }
            units.Add(unit); radar.Register(unit.Contact); hp.Damaged += OnDamaged;
        }

        // Returns true only if a living bomber physically enters the target
        // circle; never a guessed ETA, camera visibility or timer-based loss.
        internal bool Tick(float dt)
        {
            if (!running || dt <= 0f || !playerHealth.IsAlive) return false;
            age += dt;
            bool reached = false;
            foreach (var u in units)
            {
                if (!u.Health || !u.Health.IsAlive) continue;
                if (u.Bomber)
                {
                    var t = u.Root.transform;
                    t.position = Vector3.MoveTowards(t.position, destination, bomberSpeed * dt);
                    if ((t.position - destination).sqrMagnitude <= arrivalRadius * arrivalRadius) reached = true;
                }
                else u.Flight.Tick(dt, u.Gun.IsCharging, u.Gun.CueSteeringDelta(age, dt));
            }
            Physics.SyncTransforms();
            if (reached) { running = false; return true; }
            bomb.TickProjectiles(dt);
            float cueRange = CueRange();
            foreach (var u in units)
                if (!u.Bomber && u.Health && u.Health.IsAlive)
                    u.Gun.Tick(age, null, u.Flight.CanStartCue(cueRange));
            return false;
        }

        private float CueRange()
        {
            var plane = new Plane(Vector3.up, player.transform.position);
            var left = view.ViewportPointToRay(new Vector3(0f, .5f, 0f));
            var right = view.ViewportPointToRay(new Vector3(1f, .5f, 0f));
            if (!plane.Raycast(left, out float l) || !plane.Raycast(right, out float r)) return 0f;
            return Vector3.Distance(left.GetPoint(l), right.GetPoint(r)) * .65f;
        }

        private void OnDamaged(PlayerHitPoints hp, Vector3 point)
        {
            if (hp.IsAlive) return;
            foreach (var u in units)
            {
                if (u.Health != hp) continue;
                hp.Damaged -= OnDamaged;
                u.Gun?.CancelCue();
                if (u.Bomber) bomberDown++; else fighterDown++;
                // Match accepted sandbox damage/removal behavior for now.
                u.Root.SetActive(false);
                break;
            }
        }

        internal void Stop()
        {
            running = equipped = false;
            if (trigger) trigger.enabled = false;
            if (gauss) { gauss.ResetForTrial(Time.time); gauss.enabled = false; }
            if (bomb) { bomb.ResetTrial(); bomb.enabled = false; }
            foreach (var u in units)
            {
                if (u.Health) u.Health.Damaged -= OnDamaged;
                if (radar && u.Contact) radar.Unregister(u.Contact);
                if (u.Root) u.Root.SetActive(false);
                u.Gun?.Dispose();
                if (u.Root) Object.Destroy(u.Root);
            }
            units.Clear();
        }

        internal void Reset()
        {
            Stop(); Started = false; fighterDown = bomberDown = 0; age = 0f;
            if (hud) hud.BindCombatLoadout(null, playerHealth);
        }

        public void Dispose()
        {
            Stop();
            if (gauss) Object.Destroy(gauss);
            if (bomb) Object.Destroy(bomb);
        }
    }
}
