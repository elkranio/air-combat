using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // LAUNCH02: mission-owned, scaled combat-clock version of the accepted
    // LAUNCH01 poses. No camera, input, weapon or encounter ownership here.
    // Until the airborne handoff the roots are visual-only; deck damage is
    // deliberately the next atom. Transfer the same roots, never respawn them.
    internal sealed class M05CarrierLaunch : IDisposable
    {
        internal const int FighterCount = 4, BomberCount = 2;
        private const int Slots = FighterCount + BomberCount;
        private const float LiftSeconds = 2.2f, TaxiSeconds = 5.5f, TaxiLaneGap = .18f;
        private const float TaxiHold = .25f, LoadedHold = .30f, DeckHold = .35f;
        private const float RiseSeconds = 1.5f, LaunchGap = 1.2f, FormationHold = .35f, BomberHold = .40f;
        // Finish the accepted one-second visual acceleration before handing
        // off to the existing motors, which start at their cruise speed.
        private const float AccelerationSeconds = 1f, FighterRatio = .92f;
        private static readonly int[] FighterSlots = { 4, 3, 5, 1 };
        private static readonly int[] BomberSlots = { 0, 2 };
        private static readonly Vector3[] FighterPoints = {
            new Vector3(0f, 0f, 205f), new Vector3(-46f, 0f, 155f),
            new Vector3(52f, 0f, 148f), new Vector3(14f, 0f, 95f)
        };
        private readonly MonoBehaviour owner;
        private readonly Transform ship, lift;
        private readonly GameObject fighterArt, bomberArt;
        private readonly Vector3 upper, lower;
        private readonly Vector3[] deckSeats = new Vector3[Slots], taxiStarts = new Vector3[Slots];
        private readonly GameObject[] roots = new GameObject[Slots];
        private readonly Transform[] visuals = new Transform[Slots];
        private readonly float[] fighterReady = new float[FighterCount];
        private readonly float localAltitude, cruise, bomberSpeed;
        private readonly float taxiStart, taxiEnd, raiseStart, deckReady, formationReady, fighterRelease, bomberStart;
        private bool started, disposed;
        private int handedOff;
        internal bool Complete => handedOff == Slots;
        internal string Status => !started ? "WAIT" : Complete ? "AIRBORNE" : $"LAUNCHING {handedOff}/{Slots}";
        internal float FighterDeparture => fighterRelease;
        internal float LastBomberAirborne => bomberStart + LaunchGap + RiseSeconds;

        private static bool IsBomber(int slot) => slot == 0 || slot == 2;
        private Vector3 AtAltitude(Vector3 point) { point.y = localAltitude; return point; }
        private static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        private static float AccelTravel(float t, float speed)
        {
            t = Mathf.Clamp(t, 0f, AccelerationSeconds);
            return .5f * speed * t * t / AccelerationSeconds;
        }

        internal static bool TryCreate(MonoBehaviour owner, Transform ship, GameObject fighter, GameObject bomber,
            float altitude, float cruise, float bomberSpeed, Rect operation, out M05CarrierLaunch launch)
        {
            launch = null;
            var lift = ship ? ship.Find("GroupLift") : null;
            var lower = ship ? ship.Find("LiftLower") : null;
            var hangar = ship ? ship.Find("HangarInterior") : null;
            if (!lift || !lower || !hangar || lift.parent != ship || lower.parent != ship ||
                !fighter || !bomber || !fighter.GetComponent<MeshFilter>() || !bomber.GetComponent<MeshFilter>() ||
                !fighter.GetComponent<MeshFilter>().sharedMesh || !bomber.GetComponent<MeshFilter>().sharedMesh)
            {
                Debug.LogError("M05 LAUNCH02: missing HANGAR01 or role art. Install the prepared A2 prefab.", owner);
                return false;
            }
            for (int i = 0; i < Slots; i++)
                if (!lift.Find($"VTOL_{i + 1:00}") || !hangar.Find($"HangarSpawn_{i + 1:00}"))
                {
                    Debug.LogError($"M05 LAUNCH02: missing carrier parking socket {i + 1:00}.", owner);
                    return false;
                }
            var plan = new M05CarrierLaunch(owner, ship, lift, lower, hangar, fighter, bomber, altitude, cruise, bomberSpeed);
            bool Inside(Vector3 local)
            {
                Vector3 p = ship.TransformPoint(local);
                return operation.Contains(new Vector2(p.x, p.z));
            }
            for (int i = 0; i < Slots; i++)
                if (!Inside(plan.taxiStarts[i]) || !Inside(plan.deckSeats[i]) ||
                    !Inside(plan.AtAltitude(plan.deckSeats[i])) ||
                    (IsBomber(i) && !Inside(plan.AtAltitude(plan.deckSeats[i]) + Vector3.forward * AccelTravel(AccelerationSeconds, plan.bomberSpeed))))
                {
                    Debug.LogError("M05 LAUNCH02: carrier launch route outside operation bounds.", owner);
                    return false;
                }
            foreach (var point in FighterPoints)
                if (!Inside(plan.AtAltitude(point) + Vector3.forward * AccelTravel(AccelerationSeconds, plan.cruise * FighterRatio)))
                {
                    Debug.LogError("M05 LAUNCH02: formation outside operation bounds.", owner);
                    return false;
                }
            launch = plan;
            return true;
        }

        private M05CarrierLaunch(MonoBehaviour owner, Transform ship, Transform lift, Transform lower, Transform hangar,
            GameObject fighter, GameObject bomber, float altitude, float cruise, float bomberSpeed)
        {
            this.owner = owner; this.ship = ship; this.lift = lift;
            fighterArt = fighter; bomberArt = bomber;
            upper = lift.localPosition; this.lower = lower.localPosition;
            localAltitude = ship.InverseTransformPoint(new Vector3(ship.position.x, altitude, ship.position.z)).y;
            this.cruise = Mathf.Max(1f, cruise); this.bomberSpeed = Mathf.Max(1f, bomberSpeed);
            for (int i = 0; i < Slots; i++)
            {
                var socket = lift.Find($"VTOL_{i + 1:00}");
                var spawn = hangar.Find($"HangarSpawn_{i + 1:00}");
                var art = IsBomber(i) ? bomberArt : fighterArt;
                float seatHeight = -art.GetComponent<MeshFilter>().sharedMesh.bounds.min.y;
                deckSeats[i] = upper + socket.localPosition + Vector3.up * seatHeight;
                taxiStarts[i] = ship.InverseTransformPoint(spawn.position) + Vector3.up * seatHeight;
            }
            taxiStart = LiftSeconds + TaxiHold;
            taxiEnd = taxiStart + TaxiSeconds + 2f * TaxiLaneGap;
            raiseStart = taxiEnd + LoadedHold;
            deckReady = raiseStart + LiftSeconds + DeckHold;
            float formed = deckReady;
            for (int i = 0; i < FighterCount; i++)
            {
                Vector3 from = AtAltitude(deckSeats[FighterSlots[i]]);
                fighterReady[i] = deckReady + i * LaunchGap + RiseSeconds +
                    Vector3.Distance(from, AtAltitude(FighterPoints[i])) / this.cruise;
                formed = Mathf.Max(formed, fighterReady[i]);
            }
            formationReady = formed;
            fighterRelease = formationReady + FormationHold;
            bomberStart = fighterRelease + BomberHold;
        }

        private void Start()
        {
            started = true;
            for (int i = 0; i < Slots; i++)
            {
                var art = IsBomber(i) ? bomberArt : fighterArt;
                var root = new GameObject($"M05 / wave 2 {(IsBomber(i) ? "Bomber" : "Fighter")} bay {i + 1:00}");
                root.transform.SetParent(ship, false);
                root.transform.SetLocalPositionAndRotation(taxiStarts[i], Quaternion.identity);
                var visual = Object.Instantiate(art, root.transform, false).transform;
                visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                roots[i] = root; visuals[i] = visual;
            }
            Debug.Log("M05 LAUNCH02: six aircraft spawned inside A2; lowering lift.", owner);
        }

        // Called once per running combat tick. Negative age means waiting for
        // the trigger; absolute age makes a long frame or pause deterministic.
        internal void Tick(float t, Action<GameObject, Transform, bool, int> handoff)
        {
            if (disposed || t < 0f || Complete) return;
            if (!started) Start();
            float down = Ease(0f, LiftSeconds, t);
            float up = Ease(raiseStart, raiseStart + LiftSeconds, t);
            Vector3 liftOffset = Vector3.Lerp(upper, lower, down * (1f - up)) - upper;
            lift.localPosition = upper + liftOffset;
            for (int i = 0; i < Slots; i++)
            {
                if (!roots[i]) continue; // transferred: the combat owner moves it now
                float begin = taxiStart + (i % 3) * TaxiLaneGap;
                Vector3 seat = deckSeats[i];
                Vector3 p = Vector3.Lerp(taxiStarts[i], seat + lower - upper, Ease(begin, begin + TaxiSeconds, t));
                if (t >= raiseStart) p = seat + liftOffset;
                roots[i].transform.SetLocalPositionAndRotation(p, Quaternion.identity);
            }
            for (int i = 0; i < FighterCount; i++)
            {
                int slot = FighterSlots[i]; float launch = deckReady + i * LaunchGap;
                if (!roots[slot] || t < launch) continue;
                // Clamp the sampled pose to the handoff beat on a long frame.
                float sample = Mathf.Min(t, fighterRelease + AccelerationSeconds);
                Vector3 seat = deckSeats[slot], airborne = AtAltitude(seat), hold = AtAltitude(FighterPoints[i]);
                Vector3 p = sample < launch + RiseSeconds ? Vector3.Lerp(seat, airborne, Ease(launch, launch + RiseSeconds, sample)) :
                    Vector3.Lerp(airborne, hold, Ease(launch + RiseSeconds, fighterReady[i], sample));
                if (sample >= fighterRelease) p = hold + Vector3.forward * AccelTravel(sample - fighterRelease, cruise * FighterRatio);
                float turn = sample < launch + RiseSeconds ? 0f :
                    Mathf.Sin(Mathf.PI * Mathf.InverseLerp(launch + RiseSeconds, fighterReady[i], sample));
                roots[slot].transform.SetLocalPositionAndRotation(p,
                    Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation((hold - airborne).normalized, Vector3.up), turn));
            }
            if (t >= fighterRelease + AccelerationSeconds)
                for (int i = 0; i < FighterCount; i++) Transfer(FighterSlots[i], handoff);

            for (int i = 0; i < BomberCount; i++)
            {
                int slot = BomberSlots[i]; float launch = bomberStart + i * LaunchGap;
                if (!roots[slot] || t < launch) continue;
                float sample = Mathf.Min(t, launch + RiseSeconds + AccelerationSeconds);
                Vector3 seat = deckSeats[slot], airborne = AtAltitude(seat);
                roots[slot].transform.localPosition = sample < launch + RiseSeconds ?
                    Vector3.Lerp(seat, airborne, Ease(launch, launch + RiseSeconds, sample)) :
                    airborne + Vector3.forward * AccelTravel(sample - launch - RiseSeconds, bomberSpeed);
                if (t >= launch + RiseSeconds + AccelerationSeconds) Transfer(slot, handoff);
            }
        }

        private void Transfer(int slot, Action<GameObject, Transform, bool, int> handoff)
        {
            var root = roots[slot];
            if (!root) return;
            root.transform.SetParent(owner.transform, true); // no pose/heading snap
            handoff(root, visuals[slot], IsBomber(slot), slot);
            roots[slot] = null; visuals[slot] = null; handedOff++;
            Debug.Log($"M05 LAUNCH02: {root.name} -> combat ({handedOff}/{Slots}).", owner);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (started && lift) lift.localPosition = upper;
            for (int i = 0; i < Slots; i++)
            {
                if (!roots[i]) continue;
                roots[i].SetActive(false); Object.Destroy(roots[i]); roots[i] = null;
            }
        }
    }
}
