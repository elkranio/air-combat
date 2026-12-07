using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Sandbox-only fictional arcade hazard. Three animated display markers and
    // a short, clearly marked area-effect beat; no physics bodies, fragments,
    // pursuit or shared weapon/flight changes.
    internal sealed class HarrierBurstPodsTrial
    {
        private const int Count = 3;
        private const int RingSegments = 40;
        private const float Near = 65f;
        private const float MoveSeconds = .32f;
        private const float WarningSeconds = .30f;
        private const float FlashSeconds = .20f;
        private const float Cooldown = 5.5f;
        private const float Radius = 14f;
        private const int TrialDamage = 2;
        private const float BurstAt = MoveSeconds + WarningSeconds;
        private readonly PlayerHitPoints actor, player;
        private readonly GameObject stage;
        private readonly Material dark, bright, glow;
        private readonly Transform[] markers = new Transform[Count];
        private readonly Transform[] cores = new Transform[Count];
        private readonly LineRenderer[] rings = new LineRenderer[Count];
        private readonly Vector3[] from = new Vector3[Count];
        private readonly Vector3[] to = new Vector3[Count];
        private readonly Vector3[] circle = new Vector3[RingSegments];
        private readonly bool ready;
        private System.Random variants = new System.Random(712);
        private float age, cooldown;
        private bool active, resolved;
        private int volleys, hits;

        internal bool IsActive => active;
        internal string Status => !ready ? "PODS unavailable" :
            $"PODS {hits}/{volleys} {(active ? "ACTIVE" : cooldown > 0f ? $"{cooldown:F1}s" : "READY")}";

        internal HarrierBurstPodsTrial(Transform owner, PlayerHitPoints source,
            PlayerHitPoints target, Material tracer)
        {
            actor = source;
            player = target;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader || !tracer)
            {
                Debug.LogError("VTOL05a: missing sandbox hazard presentation material.", owner);
                return;
            }
            dark = new Material(shader) { name = "Burst Pods / dark marker" };
            dark.SetColor("_BaseColor", new Color(.10f, .12f, .15f));
            bright = new Material(shader) { name = "Burst Pods / warm core" };
            bright.SetColor("_BaseColor", new Color(1f, .72f, .18f));
            glow = new Material(tracer) { name = "Burst Pods / warning ring" };
            glow.SetColor("_Tint", new Color(1f, .45f, .12f));
            glow.SetFloat("_Intensity", 1.8f);
            stage = new GameObject("VTOL05a / temporary arcade hazards");
            stage.transform.SetParent(owner, false);
            for (int i = 0; i < Count; i++)
            {
                markers[i] = MakeVisual(stage.transform, "Pod marker", dark);
                cores[i] = MakeVisual(markers[i], "Pod light", bright);
                cores[i].localPosition = Vector3.up * .55f;
                cores[i].localScale = Vector3.one * .55f;
                var ring = new GameObject("Pod warning / flash").AddComponent<LineRenderer>();
                ring.transform.SetParent(stage.transform, false);
                ring.sharedMaterial = glow;
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = RingSegments;
                ring.shadowCastingMode = ShadowCastingMode.Off;
                ring.receiveShadows = false;
                ring.enabled = false;
                rings[i] = ring;
            }
            ready = true;
            Cancel();
        }

        private static Transform MakeVisual(Transform parent, string name, Material material)
        {
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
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
            if (!active)
            {
                if (!allowStart || cooldown > 0f) return;
                Vector3 delta = player.transform.position - actor.transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > Near * Near) return;
                Begin();
                Sample(0f);
                return;
            }
            float previous = age;
            age += dt;
            // Do not skip the visible warning phase on the frame that enters it.
            if (previous < MoveSeconds && age >= MoveSeconds) age = MoveSeconds;
            Sample(age);
            if (!resolved && age >= BurstAt)
            {
                resolved = true;
                ResolveArcadeZone();
            }
            if (age >= BurstAt + FlashSeconds) Cancel();
        }

        private void Begin()
        {
            active = true;
            resolved = false;
            age = 0f;
            cooldown = Cooldown;
            volleys++;
            // Freeze an authored fan of game-space marker destinations at the
            // start of the effect. No homing, future-position solver or physics.
            Vector3 center = actor.transform.position;
            Vector3 side = actor.transform.right;
            Vector3 toward = player.transform.position - center;
            toward.y = 0f;
            if (toward.sqrMagnitude < .01f) toward = actor.transform.forward;
            Vector3 fanSide = Vector3.Cross(Vector3.up, toward.normalized);
            for (int i = 0; i < Count; i++)
            {
                float lane = i - 1f;
                from[i] = center + side * (lane * 4f);
                float variation = (float)variants.NextDouble() * 6f - 3f;
                to[i] = center + toward * .68f + fanSide * (lane * 19f + variation);
                to[i].y = center.y;
                markers[i].gameObject.SetActive(true);
            }
        }

        private void Sample(float at)
        {
            bool slow = at >= MoveSeconds;
            bool flash = at >= BurstAt;
            float slowU = Mathf.Clamp01((at - MoveSeconds) / WarningSeconds);
            float flashU = Mathf.Clamp01((at - BurstAt) / FlashSeconds);
            // Piecewise visual tween: quick departure, then a short ease-out.
            float progress = !slow ? .72f * Mathf.Clamp01(at / MoveSeconds) :
                .72f + .28f * (1f - (1f - slowU) * (1f - slowU));
            for (int i = 0; i < Count; i++)
            {
                var marker = markers[i];
                marker.gameObject.SetActive(!flash);
                if (!flash)
                {
                    marker.position = Vector3.Lerp(from[i], to[i], progress);
                    marker.rotation = Quaternion.Euler(35f, at * 360f + i * 60f, 45f);
                    marker.localScale = Vector3.one * 2.8f;
                    cores[i].localScale = Vector3.one * Mathf.Lerp(.55f, .9f, slowU);
                }
                var ring = rings[i];
                ring.enabled = slow && flashU < 1f;
                if (!ring.enabled) continue;
                ring.transform.position = to[i];
                float radius = flash ? Radius * Mathf.Lerp(.65f, 1.12f, flashU) : Radius;
                for (int j = 0; j < RingSegments; j++)
                {
                    float a = j * (2f * Mathf.PI / RingSegments);
                    circle[j] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                }
                ring.SetPositions(circle);
                ring.widthMultiplier = flash ? Mathf.Lerp(2.8f, .35f, flashU) : Mathf.Lerp(.7f, 1.5f, slowU);
                float alpha = flash ? 1f - flashU : Mathf.Lerp(.55f, .95f, slowU);
                ring.startColor = ring.endColor = new Color(1f, .9f, .65f, alpha);
            }
        }

        private void ResolveArcadeZone()
        {
            // One accepted HP event per volley, even if the display circles overlap.
            // Same fixed-altitude XZ game space as the sandbox flight controller.
            if (!player || !player.IsAlive) return;
            for (int i = 0; i < Count; i++)
            {
                Vector3 delta = player.transform.position - to[i];
                if (Mathf.Abs(delta.y) > 5f) continue;
                delta.y = 0f;
                if (delta.sqrMagnitude > Radius * Radius) continue;
                if (player.ApplyDamage(to[i], TrialDamage)) hits++;
                break;
            }
        }

        internal void Cancel()
        {
            active = resolved = false;
            age = 0f;
            if (!ready) return;
            for (int i = 0; i < Count; i++)
            {
                if (markers[i]) markers[i].gameObject.SetActive(false);
                if (rings[i]) rings[i].enabled = false;
            }
        }

        internal void Reset()
        {
            Cancel();
            cooldown = 0f;
            volleys = hits = 0;
            variants = new System.Random(712);
        }

        internal void Dispose()
        {
            Cancel();
            if (stage) Object.Destroy(stage);
            if (dark) Object.Destroy(dark);
            if (bright) Object.Destroy(bright);
            if (glow) Object.Destroy(glow);
        }
    }
}
