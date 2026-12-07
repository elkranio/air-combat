using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // One-opponent presentation trial using the accepted practice path.
    // No pursuit AI or campaign changes.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class GaussSandboxEncounter : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private GameObject harrierVisual;
        [SerializeField] private GaussWeapon gauss;
        [SerializeField, Min(1)] private int practiceHp = 20;
        private readonly List<PlayerHitPoints> targets = new List<PlayerHitPoints>();
        private readonly List<Transform> targetVisuals = new List<Transform>();
        // Independent, repeating display paths in sandbox-local coordinates.
        // Headings, axes and periods are art/gameplay test values, not AI settings.
        private static readonly float[] StartYaw = { 180f, 100f, 260f, 35f, 315f };
        private static readonly float[] LongAxis = { 145f, 180f, 165f, 195f, 155f };
        private static readonly float[] SideAxis = { 85f, -105f, 95f, -125f, 110f };
        private static readonly float[] Period = { 23f, 24f, 21f, 28f, 26f };
        private float pathTime;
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
        private DominionGaussTrial opponent;

        public string DebugStatus => gauss
            ? $"P {gauss.HitCount}/{gauss.FiredCount} | {down}/{targets.Count} down | {opponent?.Status}"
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
            for (int i = 0; i < 1; i++)
            {
                // Keep collision and radar on the unbanked root, just as on the
                // shared flight motor. Only the render-only child rolls.
                var target = new GameObject($"GAUSS / moving Harrier {i + 1:00}");
                target.transform.SetParent(transform, false);
                var visual = Instantiate(harrierVisual, target.transform, false);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                targetVisuals.Add(visual.transform);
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
            opponent = new DominionGaussTrial(targets[0], gauss);
            bound = true;
            SamplePaths(0f, 0f, true);
            Physics.SyncTransforms();
        }

        private void Update()
        {
            if (!bound || Time.deltaTime <= 0f ||
                MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            pathTime += Time.deltaTime;
            SamplePaths(pathTime, Time.deltaTime, false);
            // The shared projectile queries Physics after the visual transforms move.
            Physics.SyncTransforms();
            var keys = Application.isFocused ? Keyboard.current : null;
            opponent.Tick(pathTime, keys);
        }

        private void SamplePaths(float at, float dt, bool reset)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!target || (!reset && !target.IsAlive)) continue;
                Quaternion basis = orientation * Quaternion.Euler(0f, StartYaw[i], 0f);
                Vector3 forward = basis * Vector3.forward;
                Vector3 right = basis * Vector3.right;
                float angle = Mathf.Repeat(at, Period[i]) * (2f * Mathf.PI / Period[i]);
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                Vector3 start = origin + orientation * offsets[i];
                Vector3 position = start + forward * (LongAxis[i] * sin)
                    + right * (SideAxis[i] * (1f - cos));
                position.y = altitude;
                Vector3 tangent = forward * (LongAxis[i] * cos) + right * (SideAxis[i] * sin);
                Quaternion rotation = Quaternion.LookRotation(tangent, Vector3.up);
                // The bank is cosmetic and follows the curvature of this preset path.
                float previousRoll = Mathf.DeltaAngle(0f, targetVisuals[i].localEulerAngles.z);
                float yawRate = dt > .0001f
                    ? Vector3.SignedAngle(target.transform.forward, tangent, Vector3.up) / dt : 0f;
                float desiredRoll = Mathf.Clamp(-yawRate * 1.25f, -38f, 38f);
                float roll = reset ? 0f : Mathf.MoveTowards(previousRoll, desiredRoll, 100f * dt);
                target.transform.SetPositionAndRotation(position, rotation);
                targetVisuals[i].localRotation = Quaternion.Euler(0f, 0f, roll);
            }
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
            pathTime = 0f;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                target.ResetHealth();
                target.gameObject.SetActive(true);
            }
            SamplePaths(0f, 0f, true);
            opponent.Reset();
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
            opponent?.Dispose();
            foreach (var hp in targets)
            {
                if (!hp) continue;
                hp.Damaged -= OnTargetDamaged;
                if (radar) radar.Unregister(hp.GetComponent<RadarAirContact>());
            }
        }
    }
}
