using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // SUB05: fixed, non-interactive visual departure for MoraySandbox only.
    // Separate from the hull, existing weapon/projectile code and any gameplay tuning.
    internal sealed class MorayRoundPreview
    {
        private const float PreviewSeconds = 1.55f;
        private const float LiftSeconds = .42f;
        private readonly Transform prop;
        private readonly Vector3 loadedPosition;
        private readonly Quaternion loadedRotation;
        private readonly TrailRenderer trail;
        private readonly Material trailMaterial;
        private bool departed;
        private Vector3 origin, direction;

        internal MorayRoundPreview(Transform model)
        {
            prop = model;
            loadedPosition = prop.localPosition;
            loadedRotation = prop.localRotation;
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader)
            {
                trailMaterial = new Material(shader) { name = "Moray / preview trail" };
                if (trailMaterial.HasProperty("_BaseColor"))
                    trailMaterial.SetColor("_BaseColor", new Color(.86f, .88f, .84f));
                trail = prop.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.time = .42f;
                trail.minVertexDistance = .20f;
                trail.startWidth = .55f;
                trail.endWidth = .08f;
                trail.startColor = new Color(.95f, .95f, .89f, .95f);
                trail.endColor = new Color(.76f, .78f, .75f, 0f);
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.autodestruct = false;
            }
            Reset();
        }

        internal void Reset()
        {
            if (!prop) return;
            if (trail) { trail.emitting = false; trail.Clear(); }
            departed = false;
            prop.localPosition = loadedPosition;
            prop.localRotation = loadedRotation;
            prop.gameObject.SetActive(true);
        }

        internal void Sample(float age)
        {
            if (!prop) return;
            if (!departed)
            {
                departed = true;
                origin = prop.position;
                direction = prop.parent.forward;
                if (trail) { trail.Clear(); trail.emitting = true; }
            }
            if (age >= PreviewSeconds)
            {
                if (trail) { trail.emitting = false; trail.Clear(); }
                prop.gameObject.SetActive(false);
                return;
            }
            // Pure keyframed presentation: rise, then arc out of the review framing.
            float lift = Mathf.Clamp01(age / LiftSeconds);
            float travel = Mathf.Clamp01((age - LiftSeconds) / (PreviewSeconds - LiftSeconds));
            prop.position = origin + Vector3.up * (5f * lift + 13f * travel) +
                direction * (36f * travel * travel);
            prop.rotation = Quaternion.FromToRotation(Vector3.up,
                Vector3.Slerp(Vector3.up, (direction + Vector3.up * .32f).normalized, travel));
        }

        internal void Dispose()
        {
            if (trailMaterial) Object.Destroy(trailMaterial);
        }
    }
}
