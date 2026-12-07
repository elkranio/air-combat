using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Sandbox-only fictional magnetic arcade orb. It has no rigidbody or
    // shared weapon logic; the encounter owns its clock and temporary visuals.
    internal sealed class HarrierMagnetronTrial
    {
        private enum Phase { Idle, Eject, Chase, Fuse, Flash }
        // 1.5 times the 11-unit player gameplay hitbox length.
        private const float MinStartDistance = 16.5f;
        private const float Near = 65f;
        private const float EjectSeconds = .20f;
        private const float ChaseSeconds = 3.2f;
        private const float FuseSeconds = .22f;
        private const float FadeSeconds = .22f;
        private const float Cooldown = 5.5f;
        private const float Radius = 10f;
        private const int TrialDamage = 2;
        private const float EjectDistance = 12f;
        private const float CourseOffsetSeconds = .30f;
        private const float ChaseAccelerationSeconds = .35f;
        private const float LampSize = .80f;
        private static readonly Color Yellow = new Color(1f, .78f, .05f);
        private static readonly Color Red = new Color(1f, .06f, .025f);
        private readonly PlayerHitPoints actor, player;
        private readonly float cruise;
        private readonly GameObject stage;
        private readonly Material dark, light, glow;
        private readonly Transform marker, core, flash;
        private readonly bool ready;
        private Phase phase;
        private Vector3 origin, position, departure;
        private float age, cooldown, chaseAge;
        private bool detonated;
        private int activations, hits;

        internal bool IsActive => phase != Phase.Idle;
        internal string Status => !ready ? "MAG unavailable" :
            $"MAG {hits}/{activations} {(IsActive ? phase.ToString().ToUpperInvariant() : cooldown > 0f ? $"{cooldown:F1}s" : "READY")}";

        // Keep the existing sandbox constructor signature. The old ring
        // material is no longer needed by this presentation.
        internal HarrierMagnetronTrial(Transform owner, PlayerHitPoints source,
            PlayerHitPoints target, Material tracer, float playerCruise)
        {
            actor = source;
            player = target;
            cruise = Mathf.Max(1f, playerCruise);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader)
            {
                Debug.LogError("VTOL05c: missing sandbox orb presentation shader.", owner);
                return;
            }
            dark = new Material(shader) { name = "Magnetron / shell" };
            dark.SetColor("_BaseColor", new Color(.09f, .12f, .15f));
            light = new Material(shader) { name = "Magnetron / lamp" };
            light.SetColor("_BaseColor", Yellow);
            glow = new Material(shader) { name = "Magnetron / flash" };
            glow.SetColor("_BaseColor", new Color(2.5f, 1.8f, .8f));
            stage = new GameObject("VTOL05c / Magnetron arcade orb");
            stage.transform.SetParent(owner, false);
            marker = new GameObject("Mine visual").transform;
            marker.SetParent(stage.transform, false);
            var shell = MakeVisual(marker, "Mine shell", dark, PrimitiveType.Cube);
            shell.localScale = new Vector3(1.5f, .95f, 1.5f);
            shell.localRotation = Quaternion.Euler(0f, 45f, 0f);
            core = MakeVisual(marker, "Mine lamp", light, PrimitiveType.Sphere);
            core.localPosition = Vector3.up * .55f;
            core.localScale = Vector3.one * LampSize;
            flash = MakeVisual(stage.transform, "Mine flash", glow, PrimitiveType.Sphere);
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
                float distanceSquared = delta.sqrMagnitude;
                if (distanceSquared < MinStartDistance * MinStartDistance ||
                    distanceSquared > Near * Near) return;
                Begin();
                Draw();
                return;
            }

            float previousAge = age;
            age += dt;
            switch (phase)
            {
                case Phase.Eject:
                    position = Vector3.Lerp(origin, departure, Mathf.Clamp01(age / EjectSeconds));
                    if (age >= EjectSeconds) Enter(Phase.Chase);
                    break;
                case Phase.Chase:
                    AdvanceOrb(Mathf.Min(dt, Mathf.Max(0f, ChaseSeconds - previousAge)));
                    if (InBlastArea()) Enter(Phase.Fuse);
                    else if (age >= ChaseSeconds) Enter(Phase.Flash);
                    break;
                case Phase.Fuse:
                    // Red is a warning only: retain exactly the same arcade
                    // movement and acceleration clock until detonation.
                    AdvanceOrb(Mathf.Min(dt, Mathf.Max(0f, FuseSeconds - previousAge)));
                    if (age >= FuseSeconds) Detonate();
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
            // Fixed stylized departure pose, biased toward the player's
            // current course. This is a scene-space arcade presentation offset.
            Vector3 direction = player.transform.position - origin +
                player.transform.forward * (cruise * CourseOffsetSeconds);
            direction.y = 0f;
            if (direction.sqrMagnitude < .001f)
                direction = Vector3.ProjectOnPlane(actor.transform.forward, Vector3.up);
            if (direction.sqrMagnitude < .001f) direction = Vector3.forward;
            departure = origin + direction.normalized * EjectDistance;
            chaseAge = 0f;
            cooldown = Cooldown;
            detonated = false;
            activations++;
            Enter(Phase.Eject);
        }

        private void AdvanceOrb(float dt)
        {
            // Existing magnetic arcade movement, accelerated relative to the
            // player cruise. No shared projectile or flight logic involved.
            chaseAge += dt;
            Vector3 target = player.transform.position;
            if (Mathf.Abs(target.y - position.y) > 5f) return;
            target.y = position.y;
            float speed = cruise * Mathf.Lerp(.70f, 1.45f,
                Mathf.Clamp01(chaseAge / ChaseAccelerationSeconds));
            position = Vector3.MoveTowards(position, target, speed * dt);
        }

        private bool InBlastArea()
        {
            Vector3 delta = player.transform.position - position;
            if (Mathf.Abs(delta.y) > 5f) return false;
            delta.y = 0f;
            return delta.sqrMagnitude <= Radius * Radius;
        }

        private void Detonate()
        {
            // Evaluate the arcade damage only once, after the visible fuse.
            detonated = true;
            if (InBlastArea() && player.ApplyDamage(position, TrialDamage)) hits++;
            Enter(Phase.Flash);
        }

        private void Enter(Phase next)
        {
            phase = next;
            age = 0f;
        }

        private void Draw()
        {
            bool fading = phase == Phase.Flash;
            bool exploding = fading && detonated;
            bool fuse = phase == Phase.Fuse;
            float fade = fading ? Mathf.Clamp01(age / FadeSeconds) : 0f;
            marker.gameObject.SetActive(!exploding);
            marker.position = position;
            marker.rotation = Quaternion.Euler(0f, 35f + age * 160f, 0f);
            marker.localScale = Vector3.one * (fading ? 1f - fade : 1f);
            core.localScale = Vector3.one * LampSize * (fuse ? 1.25f : 1f);
            light.SetColor("_BaseColor", fuse ? Red : Yellow);
            flash.gameObject.SetActive(exploding);
            if (!exploding) return;
            flash.position = position;
            flash.localScale = Vector3.one * Mathf.Lerp(4.5f, .2f, fade);
            glow.SetColor("_BaseColor", Color.Lerp(new Color(2.5f, 1.8f, .8f),
                new Color(1f, .18f, .03f), fade));
        }

        internal void Cancel()
        {
            Enter(Phase.Idle);
            detonated = false;
            chaseAge = 0f;
            if (!ready) return;
            marker.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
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
