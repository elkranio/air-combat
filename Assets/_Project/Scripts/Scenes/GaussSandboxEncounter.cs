using UnityEngine;

namespace AirCombat
{
    // VTOL01: one independently moving Harrier. Flight-only review;
    // the accepted Dominion visual comparison is kept separate.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class GaussSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject harrierVisual;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField, Min(1)] private int practiceHp = 20;
        private PlayerHitPoints target;
        private HarrierFlight harrier;
        private RadarAirContact contact;
        private JetAssembly player;
        private PlayerHitPoints playerHealth;
        private Camera view;
        private AircraftRadar radar;
        private Vector3 origin;
        private Quaternion orientation;
        private Quaternion visualRest;
        private float altitude;
        private bool bound;

        public string DebugStatus => gauss
            ? $"P {gauss.HitCount}/{gauss.FiredCount} | {(target && target.IsAlive ? harrier?.Status : "DOWN")} | FLIGHT ONLY"
            : "GAUSS UNAVAILABLE";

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
            orientation = aircraft.transform.rotation;
            altitude = origin.y;
            if (flight.Visual) visualRest = flight.Visual.localRotation;
            team.SetSide(AircraftSide.Player);
            trigger.ConfigureDualSlots(null);
            Bounds bounds = mesh.sharedMesh.bounds;
            var actor = new GameObject("VTOL01 / Harrier");
            actor.transform.SetParent(transform, false);
            var visual = Instantiate(harrierVisual, actor.transform, false);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            actor.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
            target = actor.AddComponent<PlayerHitPoints>();
            target.InstallHitbox();
            target.ConfigureAircraftHealth(practiceHp);
            var box = actor.GetComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            contact = actor.AddComponent<RadarAirContact>();
            radar.Register(contact);
            target.Damaged += OnTargetDamaged;
            ResetTargetPose();
            harrier = new HarrierFlight(actor.transform, visual.transform,
                player.transform, flight.CruiseSpeed);
            bound = true;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (!bound || !target || !target.IsAlive || !playerHealth.IsAlive ||
                Time.deltaTime <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            harrier.Tick(Time.deltaTime);
            Physics.SyncTransforms();
        }

        private void ResetTargetPose()
        {
            Vector3 p = origin + orientation * new Vector3(0f, 0f, 120f);
            p.y = altitude;
            target.transform.SetPositionAndRotation(p, orientation * Quaternion.Euler(0f, 180f, 0f));
        }

        private void OnTargetDamaged(PlayerHitPoints hp, Vector3 point)
        {
            if (!hp.IsAlive) hp.gameObject.SetActive(false);
        }

        public void Restart()
        {
            if (!bound) return;
            gauss.ResetForTrial(Time.time);
            playerHealth.ResetHealth();
            player.GetComponent<Afterburner>()?.RestoreForRetry();
            var flight = player.GetComponent<FlightController>();
            if (flight)
            {
                flight.SetInputSource(null);
                if (flight.Visual) flight.Visual.localRotation = visualRest;
                flight.PrepareCruiseHandover();
            }
            target.ResetHealth();
            ResetTargetPose();
            target.gameObject.SetActive(true);
            harrier.Reset();
            Physics.SyncTransforms();
        }

        public void SetAltitude(float value)
        {
            altitude = value;
            if (target)
            {
                var p = target.transform.position;
                p.y = value;
                target.transform.position = p;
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
            if (target) target.Damaged -= OnTargetDamaged;
            if (radar && contact) radar.Unregister(contact);
        }
    }
}
