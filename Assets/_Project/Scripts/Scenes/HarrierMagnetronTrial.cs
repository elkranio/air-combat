using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Sandbox-only fictional magnetic arcade orb. It has no rigidbody or
    // shared weapon logic; the encounter owns its clock and temporary visuals.
    internal sealed class HarrierMagnetronTrial
    {
        private enum Phase { Idle, Eject, Arm, Active, Flash }
        private const float Near = 65f;
        private const float EjectSeconds = .28f;
        private const float ArmSeconds = .30f;
        private const float ActiveSeconds = 2.8f;
        private const float FadeSeconds = .22f;
        private const float Cooldown = 5.5f;
        private const float Radius = 12f;
        private const int TrialDamage = 2;
        private const int RingSegments = 48;
        private readonly PlayerHitPoints actor, player;
        private readonly float cruise;
        private readonly GameObject stage;
        private readonly Material dark, light, glow;
        private readonly Transform marker, core;
        private readonly LineRenderer ring;
        private readonly Vector3[] circle = new Vector3[RingSegments];
        private readonly bool ready;
        private Phase phase;
        private Vector3 origin, position, departure;
        private float age, cooldown;
        private bool contact;
        private int activations, hits;

        internal bool IsActive => phase != Phase.Idle;
        internal string Status => !ready ? "MAG unavailable" :
            $"MAG {hits}/{activations} {(IsActive ? phase.ToString().ToUpperInvariant() : cooldown > 0f ? $"{cooldown:F1}s" : "READY")}";

        internal HarrierMagnetronTrial(Transform owner, PlayerHitPoints source,
            PlayerHitPoints target, Material tracer, float playerCruise)
        {
            actor = source;
            player = target;
            cruise = Mathf.Max(1f, playerCruise);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader || !tracer)
            {
                Debug.LogError("VTOL05b: missing sandbox orb presentation material.", owner);
                return;
            }
            dark = new Material(shader) { name = "Magnetron / shell" };
            dark.SetColor("_BaseColor", new Color(.09f, .16f, .19f));
            light = new Material(shader) { name = "Magnetron / core" };
            light.SetColor("_BaseColor", new Color(.24f, .95f, 1f));
            glow = new Material(tracer) { name = "Magnetron / warning ring" };
            glow.SetColor("_Tint", new Color(.18f, .85f, 1f));
            glow.SetFloat("_Intensity", 2f);
            stage = new GameObject("VTOL05b / Magnetron arcade orb");
            stage.transform.SetParent(owner, false);
            marker = MakeVisual(stage.transform, "Orb shell", dark, PrimitiveType.Cube);
            marker.localScale = Vector3.one * 3.8f;
            core = MakeVisual(marker, "Orb core", light, PrimitiveType.Sphere);
            core.localPosition = Vector3.up * .5f;
            core.localScale = Vector3.one * .72f;
            ring = new GameObject("Orb warning ring").AddComponent<LineRenderer>();
            ring.transform.SetParent(stage.transform, false);
            ring.sharedMaterial = glow;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = RingSegments;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ready = true;
            Cancel();
        }

        private static Transform MakeVisual(Transform parent, string name, Material material, PrimitiveType shape)
        {
            var visual = GameObject.CreatePrimitive(shape);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            var collider = visual.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return visual.transform;
        }

        internal void Tick(float dt, bool allowStart)
        {
            if (!ready || dt <= 0f) return;
            if (!actor || !actor.IsAlive || !player || !player.IsAlive) { Cancel(); return; }
            cooldown = Mathf.Max(0f, cooldown - dt);
            if (phase == Phase.Idle)
            {
                if (!allowStart || cooldown > 0f) return;
                Vector3 delta = player.transform.position - actor.transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > Near * Near) return;
                Begin();
                Draw();
                return;
            }

            age += dt;
            switch (phase)
            {
                case Phase.Eject:
                    position = Vector3.Lerp(origin, departure, Mathf.Clamp01(age / EjectSeconds));
                    if (age >= EjectSeconds) Enter(Phase.Arm);
                    break;
                case Phase.Arm:
                    // A distinct visible pause before the arcade orb becomes active.
                    if (age >= ArmSeconds) Enter(Phase.Active);
                    break;
                case Phase.Active:
                    if (age >= ActiveSeconds) { contact = false; Enter(Phase.Flash); break; }
                    AdvanceOrb(dt);
                    break;
                case Phase.Flash:
                    if (age >= FadeSeconds) { Cancel(); return; }
                    break;
            }
            Draw();
        }

        private void Begin()
        {
            origin = actor.transform.position;
            position = origin;
            // Fixed stylized departure pose, independent of player steering.
            departure = origin + actor.transform.right * 12f;
            cooldown = Cooldown;
            contact = false;
            activations++;
            Enter(Phase.Eject);
        }

        private void AdvanceOrb(float dt)
        {
            // Abstract game-space movement rather than simulated flight. The orb
            // never predicts a future player position or uses a projectile solver.
            Vector3 target = player.transform.position;
            if (Mathf.Abs(target.y - position.y) > 5f) return;
            target.y = position.y;
            float speed = cruise * Mathf.Lerp(.35f, 1.25f, Mathf.Clamp01(age / .35f));
            position = Vector3.MoveTowards(position, target, speed * dt);
            if ((target - position).sqrMagnitude > Radius * Radius) return;
            contact = true;
            if (player.ApplyDamage(position, TrialDamage)) hits++;
            Enter(Phase.Flash);
        }

        private void Enter(Phase next)
        {
            phase = next;
            age = 0f;
        }

        private void Draw()
        {
            bool flash = phase == Phase.Flash;
            marker.gameObject.SetActive(!flash);
            marker.position = position;
            // The object has no flight nose; rotation is only a cosmetic pulse.
            marker.rotation = Quaternion.Euler(35f, age * 160f, 45f);
            float pulse = phase == Phase.Arm ? Mathf.Clamp01(age / ArmSeconds) :
                phase == Phase.Active ? .8f + .2f * Mathf.Sin(age * 20f) : 0f;
            core.localScale = Vector3.one * Mathf.Lerp(.65f, .95f, pulse);
            ring.enabled = phase == Phase.Arm || phase == Phase.Active || flash;
            if (!ring.enabled) return;
            ring.transform.position = position;
            float fade = flash ? Mathf.Clamp01(age / FadeSeconds) : 0f;
            float radius = flash ? Radius * Mathf.Lerp(1f, contact ? 1.3f : .45f, fade) : Radius;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * (2f * Mathf.PI / RingSegments);
                circle[i] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            ring.SetPositions(circle);
            ring.widthMultiplier = flash ? Mathf.Lerp(contact ? 2.5f : 1f, .1f, fade) :
                phase == Phase.Arm ? Mathf.Lerp(.55f, 1.2f, pulse) : 1.2f;
            float alpha = flash ? 1f - fade : phase == Phase.Arm ? Mathf.Lerp(.35f, 1f, pulse) : .85f;
            ring.startColor = ring.endColor = new Color(1f, 1f, 1f, alpha);
        }

        internal void Cancel()
        {
            Enter(Phase.Idle);
            contact = false;
            if (!ready) return;
            marker.gameObject.SetActive(false);
            ring.enabled = false;
        }

        internal void Reset()
        {
            Cancel();
            cooldown = 0f;
            activations = hits = 0;
        }

        internal void Dispose()
        {
            Cancel();
            if (stage) Object.Destroy(stage);
            if (dark) Object.Destroy(dark);
            if (light) Object.Destroy(light);
            if (glow) Object.Destroy(glow);
        }
    }
}
