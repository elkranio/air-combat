using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // LAUNCH01: deterministic scenic timing lab only. No encounter actors,
    // weapons, AI, mission dependencies, or modifications to the carrier prefab.
    public sealed class M05CarrierLaunchSandbox : MonoBehaviour
    {
        [SerializeField] private Transform ship, lift, lower;
        [SerializeField] private GameObject fighterArt, bomberArt, hangar;
        [SerializeField] private Camera view;
        [SerializeField, Min(.1f)] private float liftSeconds = 2.2f;
        [SerializeField, Min(.1f)] private float taxiSeconds = 5.5f;
        [SerializeField, Min(0f)] private float taxiLaneGap = .18f;
        [SerializeField, Min(.1f)] private float riseSeconds = 1.5f;
        [SerializeField, Min(.1f)] private float launchGap = 1.2f;
        [SerializeField, Min(.1f)] private float fighterTransitSpeed = 70f;
        [SerializeField, Min(.1f)] private float cruiseSpeed = 70f;
        [SerializeField] private float flightAltitude = 78f;
        private const float TaxiHold = .25f, LoadedHold = .30f, DeckHold = .35f;
        private const float FormationHold = .35f, BomberHold = .40f, ExitHold = 2f;
        private const float FighterRatio = .92f, BomberRatio = .738f;
        // Front row then rear center. Rear outside bays are bombers.
        private static readonly int[] FighterSlots = { 4, 3, 5, 1 };
        private static readonly int[] BomberSlots = { 0, 2 };
        private static readonly Vector3[] FighterPoints = {
            new Vector3(0f, 0f, 205f), new Vector3(-46f, 0f, 155f),
            new Vector3(52f, 0f, 148f), new Vector3(14f, 0f, 95f)
        };
        private readonly Transform[] planes = new Transform[6];
        private readonly Vector3[] deckSeats = new Vector3[6];
        private readonly Vector3[] taxiStarts = new Vector3[6];
        private Transform productionHangar;
        private readonly float[] fighterReady = new float[4];
        private Renderer[] shell;
        private bool[] shellEnabled;
        private Vector3 upper;
        private float clock, taxiStart, taxiEnd, raiseStart, deckReady, formationReady, fighterRelease,
            bomberStart, bomberRelease, clearDeck, end;
        private bool paused, cutaway, wasPlaying;
        private int cameraMode;
        private const float ClearZ = 170f;

        public void Configure(Transform carrier, GameObject fighter, GameObject bomber, Camera camera,
            GameObject interior, float playerCruise)
        {
            ship = carrier; lift = ship.Find("GroupLift"); lower = ship.Find("LiftLower");
            fighterArt = fighter; bomberArt = bomber; view = camera; hangar = interior;
            cruiseSpeed = Mathf.Max(1f, playerCruise);
            fighterTransitSpeed = cruiseSpeed;
        }

        private void Start()
        {
            if (!ship || !lift || !lower || !fighterArt || !bomberArt || !view)
            { Debug.LogError("LAUNCH01: missing sandbox references.", this); enabled = false; return; }
            upper = lift.localPosition;
            productionHangar = ship.Find("HangarInterior");
            if (!productionHangar && !hangar)
            { Debug.LogError("HANGAR01: missing hangar geometry.", this); enabled = false; return; }
            var all = ship.GetComponentsInChildren<Renderer>(true);
            var exterior = new System.Collections.Generic.List<Renderer>();
            foreach (var r in all)
            {
                // The real floor and liners remain visible in the cutaway;
                // HangarCeiling is a separate exterior part and is hidden.
                if (productionHangar && (r.transform == productionHangar || r.transform.IsChildOf(productionHangar))) continue;
                if (hangar && (r.transform == hangar.transform || r.transform.IsChildOf(hangar.transform))) continue;
                if (!r.transform.IsChildOf(lift) && r.transform != lift) exterior.Add(r);
            }
            shell = exterior.ToArray(); shellEnabled = new bool[shell.Length];
            for (int i = 0; i < shell.Length; i++) shellEnabled[i] = shell[i].enabled;
            for (int i = 0; i < planes.Length; i++)
            {
                var socket = lift.Find($"VTOL_{i + 1:00}");
                var art = i == 0 || i == 2 ? bomberArt : fighterArt;
                var mesh = art.GetComponent<MeshFilter>();
                if (!socket || !mesh || !mesh.sharedMesh)
                { Debug.LogError("LAUNCH01: missing bay or accepted mesh.", this); enabled = false; return; }
                float seatHeight = -mesh.sharedMesh.bounds.min.y;
                deckSeats[i] = upper + socket.localPosition + Vector3.up * seatHeight;
                Vector3 parked = deckSeats[i] + (lower.localPosition - upper);
                parked.z = i >= 3 ? -70f : -100f;
                if (productionHangar)
                {
                    var spawn = productionHangar.Find($"HangarSpawn_{i + 1:00}");
                    if (!spawn)
                    { Debug.LogError("HANGAR01: missing real hangar parking socket.", this); enabled = false; return; }
                    parked = ship.InverseTransformPoint(spawn.position) + Vector3.up * seatHeight;
                }
                taxiStarts[i] = parked;
                planes[i] = Instantiate(art, ship, false).transform;
                planes[i].name = $"LAUNCH01 / {(i == 0 || i == 2 ? "Bomber" : "Fighter")} bay {i + 1:00}";
            }
            RebuildSchedule(); Sample(0f); wasPlaying = true;
            Debug.Log($"LAUNCH01 schedule: lift down {liftSeconds:F2}s | loaded {taxiEnd:F2}s | deck ready {deckReady:F2}s | " +
                $"fighters formed {formationReady:F2}s / released {fighterRelease:F2}s | bomber 1 free {bomberStart + riseSeconds:F2}s | " +
                $"bomber 2 free {bomberRelease:F2}s | both clear deck {clearDeck:F2}s", this);
        }

        private void RebuildSchedule()
        {
            taxiStart = liftSeconds + TaxiHold;
            taxiEnd = taxiStart + taxiSeconds + 2f * taxiLaneGap;
            raiseStart = taxiEnd + LoadedHold;
            deckReady = raiseStart + liftSeconds + DeckHold;
            formationReady = deckReady;
            for (int i = 0; i < FighterSlots.Length; i++)
            {
                Vector3 from = AtAltitude(deckSeats[FighterSlots[i]]);
                fighterReady[i] = deckReady + i * launchGap + riseSeconds +
                    Vector3.Distance(from, AtAltitude(FighterPoints[i])) / Mathf.Max(1f, fighterTransitSpeed);
                formationReady = Mathf.Max(formationReady, fighterReady[i]);
            }
            fighterRelease = formationReady + FormationHold;
            bomberStart = fighterRelease + BomberHold;
            bomberRelease = bomberStart + launchGap + riseSeconds;
            // Accelerating for one second after vertical rise adds half a second to travel.
            float speed = Mathf.Max(1f, cruiseSpeed * BomberRatio);
            float travel = Mathf.Max(0f, ClearZ - deckSeats[BomberSlots[1]].z);
            float travelTime = travel < speed * .5f ? Mathf.Sqrt(2f * travel / speed) : travel / speed + .5f;
            clearDeck = bomberRelease + travelTime;
            end = clearDeck + ExitHold;
        }

        private Vector3 AtAltitude(Vector3 point) { point.y = flightAltitude; return point; }
        private static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        private static float Travel(float seconds, float speed)
        {
            float t = Mathf.Max(0f, seconds);
            return speed * (t < 1f ? .5f * t * t : t - .5f);
        }

        private void Update()
        {
            if (!wasPlaying) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.rKey.wasPressedThisFrame) { clock = 0f; paused = false; }
                if (k.spaceKey.wasPressedThisFrame) paused = !paused;
                if (k.vKey.wasPressedThisFrame) cameraMode = (cameraMode + 1) % 4;
                if (k.leftArrowKey.wasPressedThisFrame) { paused = true; clock = Mathf.Max(0f, clock - .5f); }
                if (k.rightArrowKey.wasPressedThisFrame) { paused = true; clock = Mathf.Min(end, clock + .5f); }
            }
            if (!paused) clock = Mathf.Min(end, clock + Time.unscaledDeltaTime);
            Sample(clock);
        }

        private void Sample(float t)
        {
            float down = Ease(0f, liftSeconds, t);
            float up = Ease(raiseStart, raiseStart + liftSeconds, t);
            Vector3 liftOffset = Vector3.Lerp(upper, lower.localPosition, down * (1f - up)) - upper;
            lift.localPosition = upper + liftOffset;
            // Two rows begin 30 units apart; same lane timing and easing keeps
            // them separated while the front row moves into the far sockets.
            for (int i = 0; i < planes.Length; i++)
            {
                Vector3 seat = deckSeats[i];
                Vector3 parked = taxiStarts[i];
                float begin = taxiStart + (i % 3) * taxiLaneGap;
                Vector3 target = seat + (lower.localPosition - upper);
                Vector3 p = Vector3.Lerp(parked, target, Ease(begin, begin + taxiSeconds, t));
                if (t >= raiseStart) p = seat + liftOffset;
                planes[i].SetLocalPositionAndRotation(p, Quaternion.identity);
            }
            for (int i = 0; i < FighterSlots.Length; i++)
            {
                int slot = FighterSlots[i]; float launch = deckReady + i * launchGap;
                if (t < launch) continue;
                Vector3 seat = deckSeats[slot], airborne = AtAltitude(seat);
                Vector3 hold = AtAltitude(FighterPoints[i]);
                Vector3 p = t < launch + riseSeconds ? Vector3.Lerp(seat, airborne, Ease(launch, launch + riseSeconds, t)) :
                    Vector3.Lerp(airborne, hold, Ease(launch + riseSeconds, fighterReady[i], t));
                if (t >= fighterRelease) p = hold + Vector3.forward * Travel(t - fighterRelease, cruiseSpeed * FighterRatio);
                planes[slot].localPosition = p;
                // The scenic holding poses face the common departure heading.
                Vector3 route = hold - airborne;
                float turn = t < launch + riseSeconds ? 0f :
                    Mathf.Sin(Mathf.PI * Mathf.InverseLerp(launch + riseSeconds, fighterReady[i], t));
                planes[slot].localRotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.LookRotation(route.normalized, Vector3.up), turn);
            }
            for (int i = 0; i < BomberSlots.Length; i++)
            {
                int slot = BomberSlots[i]; float launch = bomberStart + i * launchGap;
                if (t < launch) continue;
                Vector3 seat = deckSeats[slot], airborne = AtAltitude(seat);
                planes[slot].localPosition = t < launch + riseSeconds ?
                    Vector3.Lerp(seat, airborne, Ease(launch, launch + riseSeconds, t)) :
                    airborne + Vector3.forward * Travel(t - launch - riseSeconds, cruiseSpeed * BomberRatio);
            }
            bool inside = cameraMode == 3 || (cameraMode == 0 && t >= liftSeconds && t < raiseStart);
            SetCutaway(inside);
            FrameCamera(t, inside);
        }

        private void SetCutaway(bool enabledView)
        {
            bool useMock = enabledView && !productionHangar;
            if (hangar && hangar.activeSelf != useMock) hangar.SetActive(useMock);
            if (cutaway == enabledView) return;
            cutaway = enabledView;
            for (int i = 0; i < shell.Length; i++) if (shell[i]) shell[i].enabled = !cutaway && shellEnabled[i];
        }

        private void FrameCamera(float t, bool inside)
        {
            Vector3 focus = new Vector3(0f, 22f, -5f);
            float size = 115f;
            if (inside) { focus = new Vector3(0f, 14f, -40f); size = 75f; }
            else if (cameraMode == 1) size = 80f;
            else if (cameraMode == 2) { focus.z = 105f; size = 220f; }
            else if (cameraMode == 0)
            {
                float expand = Ease(deckReady, formationReady, t);
                focus = Vector3.Lerp(focus, new Vector3(0f, 45f, 75f), expand);
                size = Mathf.Lerp(size, 155f, expand);
            }
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            view.orthographicSize = size;
            view.transform.SetPositionAndRotation(ship.TransformPoint(focus) - rotation * Vector3.forward * 380f, rotation);
        }

        private string Phase(float t) => t < liftSeconds ? "LOWER LIFT" : t < taxiEnd ? "LOAD SIX" :
            t < raiseStart ? "LOADED" : t < deckReady ? "RAISE LIFT" : t < formationReady ? "FORM FOUR" :
            t < fighterRelease ? "FORMATION READY" : t < bomberStart ? "FIGHTERS RELEASED" :
            t < bomberRelease ? "LAUNCH BOMBERS" : t < clearDeck ? "BOMBERS DEPART" : "COMPLETE";

        private void OnGUI()
        {
            if (!wasPlaying || Event.current.type != EventType.Repaint) return;
            string mode = cameraMode == 0 ? "AUTO" : cameraMode == 1 ? "DECK" : cameraMode == 2 ? "WIDE" : "CUTAWAY";
            GUI.Box(new Rect(12f, 12f, 490f, 168f), GUIContent.none);
            GUI.Label(new Rect(22f, 18f, 470f, 23f), $"LAUNCH01  |  {clock:F2} / {end:F2}s  |  {Phase(clock)}{(paused ? " / PAUSED" : "")}");
            GUI.Label(new Rect(22f, 42f, 470f, 23f), $"Lift down {liftSeconds:F2}  /  Six loaded {taxiEnd:F2}  /  Deck ready {deckReady:F2}s");
            GUI.Label(new Rect(22f, 65f, 470f, 23f), $"Fighter formation {formationReady:F2}  /  Group released {fighterRelease:F2}s");
            GUI.Label(new Rect(22f, 88f, 470f, 23f), $"Bomber 1 airborne {bomberStart + riseSeconds:F2}  /  Bomber 2 {bomberRelease:F2}s");
            GUI.Label(new Rect(22f, 111f, 470f, 23f), $"Both clear deck {clearDeck:F2}s  |  Camera: {mode}");
            GUI.Label(new Rect(22f, 134f, 470f, 23f), "R replay  |  Space pause  |  Arrows scrub  |  V view");
            if (cutaway) GUI.Label(new Rect(22f, 180f, 470f, 24f), productionHangar
                ? "HANGAR01 / REAL A2 HANGAR CUTAWAY" : "TEMP HANGAR CUTAWAY / NOT PRODUCTION GEOMETRY");
        }
    }
}
