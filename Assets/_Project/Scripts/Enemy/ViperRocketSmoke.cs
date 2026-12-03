using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Viper-only presentation. One world-space emitter per launcher; no shared
    // particle budgets or material mutations. Remains alive after a rocket ends.
    internal sealed class ViperRocketSmoke
    {
        private const float Spacing = .55f;
        private readonly GameObject root;
        private readonly ParticleSystem particles;
        private readonly Material material;
        private readonly Texture2D mask;

        internal ViperRocketSmoke(Transform owner)
        {
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader || !shader.isSupported)
            {
                Debug.LogWarning("VIPER06: smoke shader missing; using hot exhaust only.", owner);
                return;
            }
            mask = BuildMask();
            material = new Material(shader) { name = "Viper smoke (runtime)" };
            material.SetTexture("_ParticleMask", mask);
            root = new GameObject("Viper / rocket smoke");
            root.transform.SetParent(owner, false);
            particles = root.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startSize = 2.4f;
            main.startLifetime = .65f;
            main.gravityModifier = 0f;
            main.maxParticles = 2048;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .8f, 1f, 1.65f));
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.85f, 0f), new GradientAlphaKey(1f, .12f),
                    new GradientAlphaKey(.55f, .6f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            particles.Play();
        }

        // Explicit rate-over-distance: interpolate each sample along the actual
        // swept segment, preserving spacing across frame boundaries. No frame
        // rate dependent emission and no smoke beyond a collision point.
        internal void EmitSegment(Vector3 start, Vector3 end, ref float untilNext)
        {
            if (!particles) return;
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length <= .00001f) return;
            Vector3 direction = delta / length;
            while (untilNext <= length)
            {
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = start + direction * untilNext,
                    velocity = Vector3.up * .32f,
                    startSize = 2.4f,
                    startLifetime = .65f,
                    startColor = new Color(.60f, .62f, .64f, .48f)
                }, 1);
                untilNext += Spacing;
            }
            untilNext -= length;
        }

        private static Texture2D BuildMask()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Viper continuous smoke mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - p.magnitude) / .8f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return texture;
        }

        internal void Dispose()
        {
            if (particles) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (root) { root.SetActive(false); Object.Destroy(root); }
            if (material) Object.Destroy(material);
            if (mask) Object.Destroy(mask);
        }
    }
}
