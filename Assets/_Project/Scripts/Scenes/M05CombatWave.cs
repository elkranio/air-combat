using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Mission-owned fictional arcade waves. No scene actors or input while
    // the show/story is active. The sandbox flight/shot logic is reused as-is.
    internal sealed class M05CombatWave : IDisposable
    {
        private const int GroupSize = 3, AircraftHp = 20;
        private const int FighterTotal = GroupSize + M05CarrierLaunch.FighterCount;
        private const int BomberTotal = GroupSize + M05CarrierLaunch.BomberCount;
        private sealed class Unit
        {
            internal GameObject Root;
            internal PlayerHitPoints Health;
            internal RadarAirContact Contact;
            internal HarrierFlight Flight;
            internal DominionGaussTrial Gun;
            internal bool Bomber, SecondWave;
            internal Transform Visual;
            internal float EvasionPhase, EvasionWeight, Bank;
        }
        private readonly MonoBehaviour owner;
        private readonly FlightController player;
        private readonly PlayerWeaponTrigger trigger;
        private readonly PlayerHitPoints playerHealth;
        private readonly Camera view;
        private readonly AircraftRadar radar;
        private readonly CombatHud hud;
        private readonly Transform runway, carrier;
        private readonly Collider ground;
        private readonly CombatHitFeedback feedback;
        private M05MorayCombat liveMoray;
        private M05FriendlyStrike strike;
        private M05CarrierAa carrierAa;
        internal string CarrierAaStatus => carrierAa != null ? carrierAa.Status : "";
        internal MissionObjectiveRow CarrierAaObjective => carrierAa != null ? carrierAa.Objective : default;
        internal bool TryGetMapCarrierAa(int index,out Vector3 position,out float radius)
        {
            position=default; radius=0f;
            return carrierAa != null && carrierAa.TryMap(index,out position,out radius);
        }
        internal bool StrikeFailed { get; private set; }
        internal bool Succeeded { get; private set; }
        internal MissionObjectiveRow StrikeObjective => strike != null ? strike.SortieObjective(age) : default;
        internal MissionObjectiveRow BridgeObjective => strike != null ? strike.BridgeObjective : default;
        internal bool TryGetMapStrike(int index, out Vector3 position, out Vector3 forward)
        {
            position=forward=default;
            return strike != null && strike.TryMap(index,out position,out forward);
        }
        internal void TickSuccessVisual(float dt) => strike?.TickAfterSuccess(dt);
        internal int MorayDown => liveMoray != null ? liveMoray.Down : 0;
        internal int MoraySpawned => liveMoray != null ? liveMoray.Spawned : 0;
        internal int MapMorayCount => liveMoray != null ? M05MorayReserve.PairCount * 2 : 0;
        internal bool TryGetMapMoray(int index, out Vector3 position, out bool exposed, bool debugFullRange)
        {
            position = default; exposed = false;
            return liveMoray != null && liveMoray.TryGetContact(index, out position, out exposed, debugFullRange);
        }
        internal M05MorayReserve MorayReserve { get; private set; }
        private readonly GameObject fighterArt, bomberArt;
        private readonly GaussWeapon gauss;
        private readonly ArcadeBombLauncher bomb;
        private readonly List<Unit> units = new List<Unit>(FighterTotal + BomberTotal);
        private M05CarrierLaunch launch;
        private float secondWaveDelay;
        private bool equipped, running;
        private int fighterDown, bomberDown;
        private float age, bomberSpeed, arrivalRadius;
        private float evasionRange, evasionAngle, evasionPeriod;
        private const float BomberTurnRate = 40f, BomberMaxBank = 12f;
        private Vector3 destination;
        internal bool Started { get; private set; }
        // Read-only tactical-map snapshot, including aircraft outside local radar range.
        internal int MapAircraftCount => units.Count;
        internal bool TryGetMapAircraft(int index, out Vector3 position, out Vector3 forward, out bool bomber)
        {
            position = forward = default; bomber = false;
            if (index < 0 || index >= units.Count) return false;
            var unit = units[index];
            if (!unit.Root || !unit.Root.activeInHierarchy || !unit.Health || !unit.Health.IsAlive) return false;
            position = unit.Root.transform.position;
            forward = unit.Root.transform.forward;
            bomber = unit.Bomber;
            return true;
        }
        internal bool WaveCleared => Started && fighterDown == FighterTotal && bomberDown == BomberTotal && MorayDown == 4;
        internal string Status => $"BOMBERS {bomberDown}/{BomberTotal} | FIGHTERS {fighterDown}/{FighterTotal}";
        internal string StrikeStatus => strike != null ? strike.Status : "SB02 NOT AVAILABLE";
        internal MissionObjectiveRow BomberObjective => MissionObjectiveRow.Counter("Intercept bombers", bomberDown, BomberTotal, true);
        internal MissionObjectiveRow FighterObjective => MissionObjectiveRow.Counter("Destroy fighters", fighterDown, FighterTotal, true);
        internal MissionObjectiveRow MorayObjective => MissionObjectiveRow.Counter("Destroy Moray", MorayDown, 4, true);
        internal MissionObjectiveRow CheckpointClock
        {
            get
            {
                int tenths = Mathf.FloorToInt(age * 10f);
                return new MissionObjectiveRow("Checkpoint time", MissionObjectiveState.Active,
                    $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}");
            }
        }

        internal M05CombatWave(MonoBehaviour owner, FlightController player, PlayerWeaponTrigger trigger,
            PlayerHitPoints playerHealth, Camera view, AircraftRadar radar, CombatHitFeedback feedback,
            CombatHud hud, Collider ground, Transform runway, Transform carrier, GameObject fighterArt, GameObject bomberArt,
            Material core, Material trail)
        {
            this.owner = owner; this.player = player; this.trigger = trigger; this.playerHealth = playerHealth;
            this.view = view; this.radar = radar; this.hud = hud; this.runway = runway; this.carrier = carrier;
            this.fighterArt = fighterArt; this.bomberArt = bomberArt;
            this.ground = ground; this.feedback = feedback;
            if (!ground || !radar || !player.GetComponent<AircraftTeam>() ||
                !fighterArt.GetComponent<MeshFilter>() || !bomberArt.GetComponent<MeshFilter>())
                throw new InvalidOperationException("M05 COMBAT01: invalid ground, team, radar or Harrier mesh.");
            player.GetComponent<AircraftTeam>().SetSide(AircraftSide.Player);
            gauss = player.gameObject.AddComponent<GaussWeapon>();
            gauss.ConfigureArt(core, trail);
            gauss.enabled = false;
            bomb = owner.gameObject.AddComponent<ArcadeBombLauncher>();
            if (!bomb.Bind(player, trigger, ground, feedback, carrier))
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

        internal bool Begin(float altitude, Rect operation, float carrierOffset, float lead, float spacing,
            float speedRatio, float radius, float maneuverRange, float maneuverAngle, float maneuverPeriod,
            MeshFilter water, float morayZoneRadius, bool morayForeAft, GameObject morayPrefab,
            MoraySandboxTuning morayTuning, MoraySandboxRoundTuning morayRoundTuning, float revealSeconds,
            float wave2Delay, GameObject strikeArt, Material strikePlume, CarrierAaLoadout aaProfile)
        {
            if (Started) return true;
            if (!carrier || !runway) return false;
            if (!M05CarrierAa.Valid(carrier,aaProfile))
            { Debug.LogError("M05 CARRIERAA04: missing DC11 loadout or A2 slots. Run InstallCarrierAa.",owner); return false; }
            if (!M05FriendlyStrike.Valid(strikeArt,carrier))
            { Debug.LogError("M05 STRIKE03: missing SB02 or A2 island/bridge bindings. Run InstallStrike.",owner); return false; }
            if (!morayPrefab || !morayPrefab.transform.Find("CoverLeft") || !morayPrefab.transform.Find("CoverRight") ||
                !morayPrefab.transform.Find("MorayRound") || morayTuning == null || morayRoundTuning == null)
            { Debug.LogError("M05 MORAY02: missing Moray asset or tuning. Run M05CombatAuthoring.InstallMoray.", owner); return false; }
            var profile = morayPrefab.GetComponent<MorayCombatProfile>();
            if (!profile)
            { Debug.LogError("M05 MORAY06: missing MorayCombatProfile on the bound prefab.", owner); return false; }
            destination = runway.position; destination.y = altitude;
            // Staged airborne groups at the real carrier, not a fixed distance
            // from the runway. Moving the carrier moves the whole formation.
            Vector3 origin = carrier.position; origin.y = altitude;
            Vector3 toRunway = destination - origin;
            float offset = Mathf.Max(0f, carrierOffset), separation = Mathf.Max(1f, lead);
            if (toRunway.magnitude <= offset + separation + Mathf.Max(1f, radius) + 100f)
            {
                Debug.LogError("M05 SEA01: carrier too close to the runway for the formation.", owner);
                return false;
            }
            Vector3 inbound = toRunway.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, inbound);
            Vector3 Position(float along, float lateral) => origin + inbound * along + side * lateral;
            bool Inside(Vector3 p) => p.x >= operation.xMin + 100f && p.x <= operation.xMax - 100f &&
                p.z >= operation.yMin + 100f && p.z <= operation.yMax - 100f;
            // Validate every spawn before creating anything. Clamping a wing
            // to a boundary silently changes its spacing and travel time.
            for (int i = 0; i < GroupSize; i++)
            {
                float lateral = (i - 1) * spacing;
                if (!Inside(Position(offset + separation, lateral)) || !Inside(Position(offset, lateral)))
                {
                    Debug.LogError("M05 SEA01: formation outside operation bounds. Check carrier and wing offsets.", owner);
                    return false;
                }
            }
            // Reserve all four fallback positions before creating actors. An
            // invalid authored sea must not silently discard a pair later.
            Physics.SyncTransforms();
            var reserve = new M05MorayReserve(owner, ground, water, operation, morayZoneRadius, morayForeAft);
            if (!reserve.Prepare(origin, inbound)) return false;
            bomberSpeed = Mathf.Max(1f, player.CruiseSpeed * speedRatio);
            if (!M05CarrierLaunch.TryCreate(owner, carrier, fighterArt, bomberArt, altitude,
                player.CruiseSpeed, bomberSpeed, operation, out launch)) return false;
            secondWaveDelay = Mathf.Max(0f, wave2Delay);
            MorayReserve = reserve;
            strike = new M05FriendlyStrike(owner,strikeArt,runway,carrier,altitude,player.CruiseSpeed,feedback,reserve,strikePlume);
            if (carrierAa==null) carrierAa=new M05CarrierAa(owner,carrier,aaProfile,playerHealth,radar,view);
            carrierAa.Begin(strike);
            // One production source for MORAY06; copy rather than mutate SUB10 tuning.
            var huntTuning = profile.Apply(morayTuning, player.CruiseSpeed);
            liveMoray = new M05MorayCombat(owner, player.transform, playerHealth, radar, feedback,
                reserve, morayPrefab, huntTuning, morayRoundTuning, revealSeconds);
            Equip();
            for (int i = 0; i < GroupSize; i++)
            {
                float lateral = (i - 1) * spacing;
                Spawn(false, Position(offset + separation, lateral), destination);
                Spawn(true, Position(offset, lateral), destination);
            }
            arrivalRadius = Mathf.Max(1f, radius);
            evasionRange = Mathf.Max(1f, maneuverRange);
            evasionAngle = Mathf.Clamp(maneuverAngle, 0f, 25f);
            evasionPeriod = Mathf.Max(1f, maneuverPeriod);
            age = 0f; Started = running = true;
            Physics.SyncTransforms();
            // Actual release owns flight authority. Only the mission enables input.
            trigger.enabled = true;
            float arrivalSeconds = (toRunway.magnitude - offset - arrivalRadius) / bomberSpeed;
            Debug.Log($"M05 SEA01: 3+3 from carrier {origin} | straight-line bomber ETA {arrivalSeconds:F1}s | LMB {trigger.PrimaryHudStatus?.HudName} | RMB {trigger.SecondaryHudStatus?.HudName}", owner);
            Debug.Log($"M05 MORAY06: hunt {huntTuning.submergedSpeed:F1}u/s | cruise {player.CruiseSpeed:F1}u/s | yaw {huntTuning.turnRate:F1}deg/s | commit {huntTuning.attackCommitRange:F1}u | outer {huntTuning.engagementRange:F1}u | MORAY07 extra surface {huntTuning.extraSurfaceSeconds:F1}s", owner);
            Debug.Log($"M05 LAUNCH02: prepare at {secondWaveDelay:F2}s | fighter departure {secondWaveDelay + launch.FighterDeparture:F2}s | last bomber airborne {secondWaveDelay + launch.LastBomberAirborne:F2}s", owner);
            return true;
        }

        private void Spawn(bool isBomber, Vector3 position, Vector3 target)
        {
            var prefab = isBomber ? bomberArt : fighterArt;
            var root = new GameObject($"M05 / Harrier {(isBomber ? "Bomber" : "Fighter")} {units.Count / 2 + 1:00}");
            root.transform.SetParent(owner.transform, false);
            root.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            var visual = Object.Instantiate(prefab, root.transform, false);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Activate(root, visual.transform, isBomber, false, (units.Count / 2) * (2f * Mathf.PI / GroupSize));
        }

        private void ActivateSecondWave(GameObject root, Transform visual, bool isBomber, int slot)
        {
            Activate(root, visual, isBomber, true, slot * (Mathf.PI * .5f));
            Debug.Log($"M05 LAUNCH02: combat handoff at checkpoint {age:F2}s: {root.name}", owner);
        }

        private void Activate(GameObject root, Transform visual, bool isBomber, bool secondWave, float evasionPhase)
        {
            var prefab = isBomber ? bomberArt : fighterArt;
            root.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
            var hp = root.AddComponent<PlayerHitPoints>();
            hp.InstallHitbox(); hp.ConfigureAircraftHealth(AircraftHp);
            var bounds = prefab.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box = root.GetComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;
            var unit = new Unit
            {
                Root = root, Health = hp, Bomber = isBomber, SecondWave = secondWave, Visual = visual,
                Contact = root.AddComponent<RadarAirContact>(),
                EvasionPhase = evasionPhase
            };
            if (!isBomber)
            {
                unit.Flight = new HarrierFlight(root.transform, visual, player.transform, player.CruiseSpeed);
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
                    if (TickBomber(u, dt)) reached = true;
                }
                else u.Flight.Tick(dt, u.Gun.IsCharging, u.Gun.CueSteeringDelta(age, dt));
            }
            Physics.SyncTransforms();
            if (reached) { running = false; return true; }
            // Transfer after iterating existing aircraft, so a newly handed-off
            // actor cannot be advanced by a full extra combat frame.
            launch.Tick(age - secondWaveDelay, ActivateSecondWave);
            MorayReserve.Tick(player.transform, view,
                GroupCenter(false), GroupCenter(true));
            strike.Tick(dt,age);
            liveMoray.TickUnits(dt, player.transform.forward * player.CurrentSpeed,strike);
            Physics.SyncTransforms();
            bomb.TickProjectiles(dt);
            liveMoray.TickRounds(dt);
            if (!playerHealth.IsAlive) return false; // Existing safety gate owns player defeat.
            if (strike.Resolved)
            {
                running=false;
                carrierAa.Freeze();
                StrikeFailed=!strike.BridgeDown;
                Succeeded=strike.BridgeDown;
                Debug.Log($"M05 STRIKE03: {(Succeeded ? "SUCCESS" : "FAILED")} | SB02 {strike.Returned} home / {strike.Down} down | checkpoint {age:F2}s",owner);
                return false;
            }
            carrierAa.Tick(dt);
            float cueRange = CueRange();
            foreach (var u in units)
                if (!u.Bomber && u.Health && u.Health.IsAlive)
                    u.Gun.Tick(age, null, u.Flight.CanStartCue(cueRange));
            return false;
        }

        // BOMBER02: shallow, continuous course deviations only while threatened.
        // No shot-reading, chasing, random frame-to-frame decisions or changes to speed.
        private bool TickBomber(Unit u, float dt)
        {
            var t = u.Root.transform;
            Vector3 from = t.position;
            Vector3 toTarget = destination - from; toTarget.y = 0f;
            float remaining = toTarget.magnitude;
            if (remaining <= arrivalRadius) return true;

            Vector3 toPlayer = player.transform.position - from; toPlayer.y = 0f;
            float proximity = Mathf.InverseLerp(evasionRange, evasionRange * .5f, toPlayer.magnitude);
            // Fade in/out over distance and time. Settle back onto the runway
            // course before arrival, even if the player keeps pursuing.
            float terminalFade = Mathf.InverseLerp(arrivalRadius + 40f, arrivalRadius + 240f, remaining);
            float weight = Mathf.SmoothStep(0f, 1f, proximity) * Mathf.SmoothStep(0f, 1f, terminalFade);
            u.EvasionWeight = Mathf.MoveTowards(u.EvasionWeight, weight, dt / .7f);
            float angle = Mathf.Sin(age * (2f * Mathf.PI / evasionPeriod) + u.EvasionPhase)
                * evasionAngle * u.EvasionWeight;
            Vector3 desired = Quaternion.AngleAxis(angle, Vector3.up) * toTarget.normalized;
            Quaternion before = t.rotation;
            t.rotation = Quaternion.RotateTowards(before, Quaternion.LookRotation(desired, Vector3.up), BomberTurnRate * dt);
            float yawRate = Vector3.SignedAngle(before * Vector3.forward, t.forward, Vector3.up) / dt;
            float targetBank = -Mathf.Clamp(yawRate / BomberTurnRate, -1f, 1f) * BomberMaxBank;
            u.Bank = Mathf.Lerp(u.Bank, targetBank, 1f - Mathf.Exp(-5f * dt));
            if (u.Visual) u.Visual.localRotation = Quaternion.Euler(0f, 0f, u.Bank);
            Vector3 step = t.forward * (bomberSpeed * dt);
            t.position = from + step;

            // Preserve physical arrival semantics even for a long frame or tiny
            // debug arrival radius: the actual movement segment must hit the circle.
            float fraction = Mathf.Clamp01(Vector3.Dot(toTarget, step) / Mathf.Max(.000001f, step.sqrMagnitude));
            return (toTarget - step * fraction).sqrMagnitude <= arrivalRadius * arrivalRadius;
        }

        // MORAY01 zones remain bound to the first wave, not reinforcements.
        internal Vector3? GroupCenter(bool bomber)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (var u in units)
            {
                if (u.SecondWave || u.Bomber != bomber || !u.Health || !u.Health.IsAlive || !u.Root.activeInHierarchy) continue;
                sum += u.Root.transform.position;
                count++;
            }
            return count > 0 ? (Vector3?)(sum / count) : null;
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
            carrierAa?.Stop();
            launch?.Dispose(); launch = null;
            liveMoray?.Dispose(); liveMoray = null;
            strike?.Dispose(); strike = null;
            MorayReserve = null;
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
            StrikeFailed = Succeeded = false;
            if (hud) hud.BindCombatLoadout(null, playerHealth);
        }

        public void Dispose()
        {
            Stop();
            carrierAa?.Dispose(); carrierAa=null;
            if (gauss) Object.Destroy(gauss);
            if (bomb) Object.Destroy(bomb);
        }
    }
}
