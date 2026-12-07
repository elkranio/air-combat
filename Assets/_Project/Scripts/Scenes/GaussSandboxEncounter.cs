using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Passive arcade target trial. No enemy pilot, weapons or campaign changes.
    [DisallowMultipleComponent]
    public sealed class GaussSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject harrierVisual;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField, Min(1)] private int practiceHp = 20;
        private readonly List<PlayerHitPoints> targets = new List<PlayerHitPoints>();
        private readonly List<Vector3> offsets = new List<Vector3>
        {
            new Vector3(0f, 0f, 120f), new Vector3(-65f, 0f, 185f),
            new Vector3(65f, 0f, 185f), new Vector3(0f, 0f, 255f),
            new Vector3(0f, 0f, 365f)
        };
        private JetAssembly player;
        private PlayerHitPoints playerHealth;
        private Camera view;
        private AircraftRadar radar;
        private Vector3 origin;
        private Quaternion orientation;
        private Quaternion visualRest;
        private float altitude;
        private bool bound;
        private int down;

        public string DebugStatus => gauss
            ? $"GAUSS | {gauss.HitCount}/{gauss.FiredCount} hits | {down}/{targets.Count} targets"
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
                !aircraft.TryGetComponent<AircraftTeam>(out var team))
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
            var flight = player.GetComponent<FlightController>();
            if (flight && flight.Visual) visualRest = flight.Visual.localRotation;
            team.SetSide(AircraftSide.Player);
            trigger.ConfigureDualSlots(null);
            Bounds bounds = mesh.sharedMesh.bounds;
            for (int i = 0; i < offsets.Count; i++)
            {
                var target = Instantiate(harrierVisual, transform);
                target.name = $"GAUSS / passive Harrier {i + 1:00}";
                target.transform.SetPositionAndRotation(origin + orientation * offsets[i],
                    orientation * Quaternion.Euler(0f, 180f, 0f));
                target.AddComponent<AircraftTeam>().SetSide(AircraftSide.Hostile);
                var hp = target.AddComponent<PlayerHitPoints>();
                hp.InstallHitbox();
                hp.ConfigureAircraftHealth(practiceHp);
                var box = target.GetComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                var contact = target.AddComponent<RadarAirContact>();
                radar.Register(contact);
                hp.Damaged += OnTargetDamaged;
                targets.Add(hp);
            }
            bound = true;
            Physics.SyncTransforms();
        }

        private void OnTargetDamaged(PlayerHitPoints hp, Vector3 point)
        {
            if (hp.IsAlive) return;
            down++;
            hp.gameObject.SetActive(false);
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
            down = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                Vector3 p = origin + orientation * offsets[i];
                p.y = altitude;
                target.transform.SetPositionAndRotation(p, orientation * Quaternion.Euler(0f, 180f, 0f));
                target.ResetHealth();
                target.gameObject.SetActive(true);
            }
            Physics.SyncTransforms();
        }

        public void SetAltitude(float value)
        {
            altitude = value;
            foreach (var target in targets)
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
            foreach (var hp in targets)
            {
                if (!hp) continue;
                hp.Damaged -= OnTargetDamaged;
                if (radar) radar.Unregister(hp.GetComponent<RadarAirContact>());
            }
        }
    }
}
