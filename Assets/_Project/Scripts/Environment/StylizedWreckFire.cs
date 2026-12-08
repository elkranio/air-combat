using UnityEngine;

namespace AirCombat
{
    // Fixed-size mesh VFX pool. No per-frame allocations, spawning, or material instances.
    [DisallowMultipleComponent]
    public sealed class StylizedWreckFire : MonoBehaviour
    {
        [SerializeField] private Transform[] flames;
        [SerializeField] private Transform[] smoke;
        [SerializeField] private MeshRenderer[] smokeRenderers;
        [SerializeField] private Material[] smokePalette;
        [SerializeField] private Vector3 origin = Vector3.zero;
        [SerializeField] private Vector3 wind = new Vector3(.65f, 0, -.30f);
        [SerializeField, Min(.1f)] private float lifetime = 5.2f;
        private float clock;

        public void Configure(Transform[] tongues, Transform[] puffs, MeshRenderer[] renderers, Material[] palette, Vector3 fireOrigin)
        {
            flames = tongues; smoke = puffs; smokeRenderers = renderers;
            smokePalette = palette; origin = fireOrigin;
        }

        private void OnEnable() { clock = 0; Pose(); }
        private void Update() { clock += Time.deltaTime; Pose(); }

        private void Pose()
        {
            if (flames == null || smoke == null || smokeRenderers == null || smokePalette == null || smokePalette.Length != 3) return;
            // WRECK02: 30% faster flame animation; smoke keeps its original lifetime.
            float fireClock = clock * 1.30f;
            for (int i = 0; i < flames.Length; i++)
            {
                if (!flames[i]) continue;
                float a = i * 2.399963f;
                float wave = Mathf.Sin(fireClock * (6.2f + i * .31f) + a);
                float ripple = Mathf.Sin(fireClock * (10.4f + i * .17f) + a * 2f);
                float ring = i == 0 ? 0f : .65f;
                float height = (i == 0 ? 2.6f : 1.65f + .38f * Mathf.Sin(a)) * (1f + .15f * wave + .07f * ripple);
                float width = i == 0 ? .83f : .48f;
                flames[i].localPosition = origin + new Vector3(Mathf.Cos(a)*ring, .02f, Mathf.Sin(a)*ring*.8f);
                flames[i].localRotation = Quaternion.Euler(7f*Mathf.Sin(fireClock*3.1f+a), a*Mathf.Rad2Deg, 9f*Mathf.Cos(fireClock*3.7f+a));
                flames[i].localScale = new Vector3(width*(1f+.07f*wave), height, width);
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                if (!smoke[i]) continue;
                float seed = i * 2.399963f;
                float u = Mathf.Repeat(clock / Mathf.Max(.1f,lifetime) + (float)i / smoke.Length, 1f);
                float t = u * lifetime;
                // Rise quickly, then drift; grow and disappear via a small terminal shrink.
                float radius = Mathf.Lerp(.72f, 2.22f, Mathf.Sqrt(u));
                radius *= Mathf.SmoothStep(0f,1f,Mathf.Clamp01(u/.045f)) * (1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((u-.83f)/.17f)));
                float wobble = .48f + .48f*u;
                // Scale the existing serialized wind rather than changing its initializer:
                // already-authored WRECK01 prefabs retain their wind vector and respond too.
                Vector3 horizontalWind = new Vector3(wind.x,0,wind.z) * 2.5f;
                smoke[i].localPosition = origin + Vector3.up*(2.15f+2.55f*t) + horizontalWind*(t*(.22f+.78f*u))
                    + new Vector3(Mathf.Sin(seed+t*1.35f)*wobble,0,Mathf.Cos(seed+t*.91f)*wobble);
                smoke[i].localRotation = Quaternion.Euler(seed*31f+t*9f, seed*57f+t*14f, seed*19f-t*7f);
                smoke[i].localScale = new Vector3(radius*1.10f, radius*.80f, radius*1.10f);
                if (i < smokeRenderers.Length && smokeRenderers[i])
                {
                    var material = smokePalette[u < .30f ? 0 : u < .67f ? 1 : 2];
                    if (smokeRenderers[i].sharedMaterial != material) smokeRenderers[i].sharedMaterial = material;
                }
            }
        }
    }
}
