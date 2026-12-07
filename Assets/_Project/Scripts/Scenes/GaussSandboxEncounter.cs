using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // VTOL06c: three Harriers; camera-width cue distance.
    // The accepted visual cue remains separate from the flight controller.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class GaussSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject harrierVisual;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField, Min(1)] private int practiceHp = 20;
        private sealed class Unit
        {
            public PlayerHitPoints Health;
            public HarrierFlight Flight;
            public DominionGaussTrial Opponent;
            public RadarAirContact Contact;
            public Vector3 SpawnOffset;
        }

        // Preserve the center spawn; move both flank spawns farther apart.
        private static readonly Vector3[] StartOffsets =
        {
            new Vector3(0f, 0f, 420f),
            new Vector3(-110f, 0f, 490f),
            new Vector3(110f, 0f, 490f)
        };
        private readonly List<Unit> units = new List<Unit>(StartOffsets.Length);
        private float duelAge;
        private JetAssembly player;
        private PlayerHitPoints playerHealth;
        private Camera view;
        private AircraftRadar radar;
        private Vector3 origin;
        private Quaternion orientation;
        private Quaternion visualRest;
        private float altitude;
        private bool bound;

        public string DebugStatus
        {
            get
            {
                if (!gauss) return "GAUSS UNAVAILABLE";
                int alive = 0, enemyFired = 0, enemyHits = 0;
                string flight = "DOWN";
                foreach (var unit in units)
                {
                    enemyFired += unit.Opponent.FiredCount;
                    enemyHits += unit.Opponent.HitCount;
                    if (!unit.Health || !unit.Health.IsAlive) continue;
                    if (alive == 0) flight = unit.Flight.Status;
                    alive++;
                }
                return $"P {gauss.HitCount}/{gauss.FiredCount} | E {enemyHits}/{enemyFired} | H {alive}/{units.Count} | {flight}";
            }
        }

#if UNITY_EDITOR
        public void Configure(GameObject visual, GaussWeapon weapon)
        {
            harrierVisual = visual;
            gauss = weapon;
        }
#endif

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            if (bound) return;
            if (!aircraft || !camera || !sensor || !health || !gauss || !harrierVisual ||
                !harrierVisual.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh ||
                !aircraft.TryGetComponent<PlayerWeaponTrigger>(out var trigger) ||
                !aircraft.TryGetComponent<AircraftTeam>(out var team) ||
                !aircraft.TryGetComponent<FlightController>(out var flight))
            {
                Debug.LogError("GAUSS01a: missing player, weapon, camera or Harrier visual.", this);
                return;
            }
            player = aircraft;
            playerHealth = health;
            view = camera;
            radar = sensor;
            origin = aircraft.transform.position;
            Vector3 screenRight = Vector3.ProjectOnPlane(view.transform.right, Vector3.up);
            orientation = Quaternion.LookRotation(screenRight.sqrMagnitude > .001f ? screenRight.normalized : Vector3.right, Vector3.up);
            altitude = origin.y;
            if (flight.Visual) visualRest = flight.Visual.localRotation;
            team.SetSide(AircraftSide.Player);
            trigger.ConfigureDualSlots(null);
            ResetPlayerPose();
            Bounds bounds = mesh.sharedMesh.bounds;
            for (int i = 0; i < StartOffsets.Length; i++)
            {
                var actor = new GameObject($"VTOL04 / Harrier {i + 1:00}");
                actor.transform.SetParent(transform, false);
                var visual = Instantiate(harrierVisual, actor.transform, false);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
                var hp = actor.AddComponent<PlayerHitPoints>();
                hp.InstallHitbox();
                hp.ConfigureAircraftHealth(practiceHp);
                var box = actor.GetComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                var unit = new Unit
                {
                    Health = hp,
                    SpawnOffset = StartOffsets[i],
                    Contact = actor.AddComponent<RadarAirContact>()
                };
                ResetTargetPose(unit);
                unit.Flight = new HarrierFlight(actor.transform, visual.transform,
                    player.transform, flight.CruiseSpeed);
                unit.Opponent = new DominionGaussTrial(hp, gauss);
                units.Add(unit);
                radar.Register(unit.Contact);
                hp.Damaged += OnTargetDamaged;
            }
            bound = true;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (!bound || Time.deltaTime <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!playerHealth.IsAlive)
            {
                foreach (var unit in units)
                {
                    unit.Opponent.CancelCue();
                }
                return;
            }
            duelAge += Time.deltaTime;
            foreach (var unit in units)
            {
                if (!unit.Health || !unit.Health.IsAlive) continue;
                unit.Flight.Tick(Time.deltaTime, unit.Opponent.IsCharging,
                    unit.Opponent.CueSteeringDelta(duelAge, Time.deltaTime));
            }
            Physics.SyncTransforms();
            float cueRange = GetCueRange();
            foreach (var unit in units)
            {
                if (!unit.Health || !unit.Health.IsAlive) continue;
                unit.Opponent.Tick(duelAge, null,
                    unit.Flight.CanStartCue(cueRange));
            }
        }

        // Use the horizontal center-row span on the player's flight plane.
        // This is a radial sandbox distance, not an on-screen visibility test.
        private float GetCueRange()
        {
            if (!view || !player) return 0f;
            var plane = new Plane(Vector3.up, player.transform.position);
            Ray left = view.ViewportPointToRay(new Vector3(0f, .5f, 0f));
            Ray right = view.ViewportPointToRay(new Vector3(1f, .5f, 0f));
            if (!plane.Raycast(left, out float leftDistance) ||
                !plane.Raycast(right, out float rightDistance)) return 0f;
            return Vector3.Distance(left.GetPoint(leftDistance),
                right.GetPoint(rightDistance)) * .65f;
        }

        private void ResetPlayerPose()
        {
            Vector3 p = origin; p.y = altitude;
            player.transform.SetPositionAndRotation(p, orientation);
            view.GetComponent<ArcadeCameraFollow>()?.SnapToAircraft();
        }

        private void ResetTargetPose(Unit unit)
        {
            Vector3 p = origin + orientation * unit.SpawnOffset;
            p.y = altitude;
            unit.Health.transform.SetPositionAndRotation(p, orientation * Quaternion.Euler(0f, 180f, 0f));
        }

        private void OnTargetDamaged(PlayerHitPoints hp, Vector3 point)
        {
            if (hp.IsAlive) return;
            foreach (var unit in units)
            {
                if (unit.Health != hp) continue;
                unit.Opponent.CancelCue();
                hp.gameObject.SetActive(false);
                break;
            }
        }

        public void Restart()
        {
            if (!bound) return;
            gauss.ResetForTrial(Time.time);
            playerHealth.ResetHealth();
            ResetPlayerPose();
            player.GetComponent<Afterburner>()?.RestoreForRetry();
            var flight = player.GetComponent<FlightController>();
            if (flight)
            {
                flight.SetInputSource(null);
                if (flight.Visual) flight.Visual.localRotation = visualRest;
                flight.PrepareCruiseHandover();
            }
            duelAge = 0f;
            foreach (var unit in units)
            {
                unit.Health.ResetHealth();
                ResetTargetPose(unit);
                unit.Health.gameObject.SetActive(true);
                unit.Flight.Reset();
                unit.Opponent.Reset();
            }
            Physics.SyncTransforms();
        }

        public void SetAltitude(float value)
        {
            altitude = value;
            foreach (var unit in units)
            {
                if (!unit.Health) continue;
                var p = unit.Health.transform.position;
                p.y = value;
                unit.Health.transform.position = p;
            }
            Physics.SyncTransforms();
        }

        private void OnGUI()
        {
            if (!bound || !view || !gauss || Event.current.type != EventType.Repaint ||
                MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            // Sandbox-only sight: reuse the nose axis, not the mouse cursor.
            // Production HUD integration is GAUSS01b.
            var p = view.WorldToScreenPoint(gauss.AimPoint(53f));
            if (p.z <= 0f || !view.pixelRect.Contains(new Vector2(p.x, p.y))) return;
            float y = Screen.height - p.y;
            Color old = GUI.color;
            GUI.color = new Color(.05f, .08f, .10f, .85f);
            GUI.DrawTexture(new Rect(p.x - 8f, y - 2f, 5f, 4f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x + 3f, y - 2f, 5f, 4f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x - 2f, y - 8f, 4f, 5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x - 2f, y + 3f, 4f, 5f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(p.x - 7f, y - 1f, 4f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x + 3f, y - 1f, 4f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x - 1f, y - 7f, 2f, 4f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x - 1f, y + 3f, 2f, 4f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnDestroy()
        {
            foreach (var unit in units)
            {
                unit.Opponent?.Dispose();
                if (unit.Health) unit.Health.Damaged -= OnTargetDamaged;
                if (radar && unit.Contact) radar.Unregister(unit.Contact);
            }
            units.Clear();
        }
    }
}
