using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Scene-local, opt-in impact presentation. Three world-space mesh particle
    // pools are made once; successful hits emit values only. No damage or input.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class ImpactFxService : MonoBehaviour
    {
        private static readonly Dictionary<SceneHandle, ImpactFxService> Scenes = new Dictionary<SceneHandle, ImpactFxService>();
        [SerializeField] private Shader meshParticleShader;
        private readonly System.Random random = new System.Random(2719);
        private ParticleSystem flashes, sparks, fragments;
        private Material lightMaterial, chipMaterial;
        private Mesh flashMesh, sparkMesh, chipMesh, plateMesh, sliverMesh;
        private SceneHandle sceneHandle;
        private bool registered;
        public bool UseProfiles { get; set; } = true;
        public int FragmentVariant { get; private set; } = 1;
        public bool UseMetalChips => FragmentVariant >= 2;
        public int PlayedCount { get; private set; }
        public int FragmentBurstCount { get; private set; }
        public int SuppressedFragmentHits { get; private set; }
        private int fragmentHistoryVersion;

        internal Shader ParticleShader => meshParticleShader;
        public void Configure(Shader shader) => meshParticleShader = shader;

        private void Awake()
        {
            sceneHandle = gameObject.scene.handle;
            if (!meshParticleShader || !meshParticleShader.isSupported || Scenes.ContainsKey(sceneHandle))
            {
                Debug.LogWarning("HIT01: missing shader or duplicate scene service; keeping legacy impacts.", this);
                enabled = false;
                return;
            }
            lightMaterial = new Material(meshParticleShader) { name = "Impact / additive hot particles" };
            lightMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
            chipMaterial = new Material(meshParticleShader) { name = "Impact / metal chips" };
            chipMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            flashMesh = Diamond("Impact flash", .5f, .5f, .5f);
            sparkMesh = Diamond("Impact spark", .13f, 1.15f, .13f);
            chipMesh = Diamond("Impact fragment", .50f, .35f, .22f);
            plateMesh = Plate("HIT02 / chipped plate", false);
            sliverMesh = Plate("HIT02 / narrow sliver", true);
            flashes = MakePool("Impact / flashes", 64, flashMesh, lightMaterial, 0f, true);
            sparks = MakePool("Impact / sparks", 192, sparkMesh, lightMaterial, .35f, true);
            fragments = MakePool("Impact / fragments", 128, chipMesh, chipMaterial, 1.2f, false);
            Scenes.Add(sceneHandle, this);
            registered = true;
        }

        public static bool TryPlay(ImpactWeaponKind weapon, Collider surfaceCollider, Vector3 point,
            Vector3 normal, Vector3 incoming, Vector3 surfaceVelocity = default)
        {
            if (!surfaceCollider || !Scenes.TryGetValue(surfaceCollider.gameObject.scene.handle, out var service) ||
                !service || !service.isActiveAndEnabled || !service.UseProfiles) return false;
            // GetComponentInParent includes this collider's object. A local
            // override deliberately takes precedence over a parent default.
            var surface = surfaceCollider.GetComponentInParent<ImpactSurface>();
            var profile = surface ? surface.Resolve(weapon) : null;
            if (!profile) return false;
            service.Emit(surface, profile, point, normal, incoming, surfaceVelocity);
            return true;
        }

        private ParticleSystem MakePool(string label, int limit, Mesh mesh, Material material, float gravity, bool hot)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = limit;
            main.startSpeed = 0f;
            main.startRotation3D = true;
            main.gravityModifier = gravity;
            main.startLifetime = .3f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                AnimationCurve.Linear(0f, 1f, 1f, hot ? .12f : .45f));
            var color = ps.colorOverLifetime; color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f),
                new GradientColorKey(hot ? new Color(1f,.42f,.12f) : Color.white, 1f) },
                new[] { new GradientAlphaKey(1f,0f), new GradientAlphaKey(1f,.25f), new GradientAlphaKey(0f,1f) });
            color.color = new ParticleSystem.MinMaxGradient(fade);
            if (!hot)
            {
                var spin = ps.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
                spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
                spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
            }
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.enableGPUInstancing = false;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            ps.Play();
            return ps;
        }

        // Change only the fragment pool; flashes and sparks keep their original setup.
        // No new systems/materials or mesh allocation on a hit.
        public void SetMetalChips(bool enabled) => SetFragmentVariant(enabled ? 2 : 1);

        public void SetFragmentVariant(int variant)
        {
            FragmentVariant = Mathf.Clamp(variant, 1, 3);
            bool enabled = UseMetalChips;
            ResetFragmentHistory();
            if (!fragments) return;
            fragments.Clear();
            var main = fragments.main;
            main.maxParticles = enabled ? 192 : 128;
            main.gravityModifier = enabled ? 2.5f : 1.2f;
            var size = fragments.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, enabled
                ? new AnimationCurve(new Keyframe(0f,1f,0f,0f), new Keyframe(.65f,1f,0f,0f), new Keyframe(1f,0f,0f,0f))
                : AnimationCurve.Linear(0f, 1f, 1f, .45f));
            var color = fragments.colorOverLifetime;
            color.enabled = !enabled; // keep the new pieces solid until they shrink away
            var renderer = fragments.GetComponent<ParticleSystemRenderer>();
            renderer.SetMeshes(enabled ? new[] { plateMesh, sliverMesh } : new[] { chipMesh });
        }

        private void Emit(ImpactSurface surface, ImpactSurfaceProfile profile, Vector3 point, Vector3 normal, Vector3 incoming, Vector3 surfaceVelocity)
        {
            PlayedCount++;
            Vector3 n = normal.sqrMagnitude > .0001f ? normal.normalized : -incoming.normalized;
            if (n.sqrMagnitude < .0001f) n = Vector3.up;
            Vector3 incident = incoming.sqrMagnitude > .0001f ? incoming.normalized : -n;
            Vector3 reflected = Vector3.Reflect(incident, n).normalized;
            // Fan follows the reflected shot and surface normal, with slight upward bias.
            Vector3 axis = (reflected * .70f + n * .30f + Vector3.up * .22f).normalized;
            if (axis.sqrMagnitude < .0001f) axis = n;
            Vector3 tangent = Vector3.Cross(axis, Mathf.Abs(axis.y) > .93f ? Vector3.right : Vector3.up).normalized;
            Vector3 bitangent = Vector3.Cross(axis, tangent);
            Vector3 origin = point + n * .18f;
            if (profile.flashSize > 0f)
            {
                Put(flashes, origin, n * 2f, profile.flashSize * 1.22f, .105f, profile.flashColor, Quaternion.identity);
                Put(flashes, origin, n * 3f, profile.flashSize * .63f, .052f, new Color(1f,.98f,.85f,1f), Quaternion.identity);
            }
            int sparkCount = Mathf.Clamp(profile.sparkCount,0,12);
            for (int i = 0; i < sparkCount; i++)
            {
                float a = i * (2f * Mathf.PI / sparkCount) + R(-.24f,.24f);
                Vector3 v = Fan(axis, tangent, bitangent, n, a, R(.22f,1.05f));
                Put(sparks, origin, v * (profile.sparkSpeed * R(.65f,1.35f)),
                    profile.sparkSize * R(.72f,1.25f), R(.12f,.25f), profile.sparkColor,
                    Quaternion.FromToRotation(Vector3.up, v));
            }
            int fragmentCount = Mathf.Clamp(profile.fragmentCount,0,8);
            if (fragmentCount <= 0 || profile.fragmentSize <= 0f) return;
            // Flash/sparks and hit counters have already been processed for EVERY hit.
            if (FragmentVariant == 3 && !surface.TryReserveFragmentSite(this,
                    fragmentHistoryVersion, profile, point, Time.time))
            {
                SuppressedFragmentHits++;
                return;
            }
            FragmentBurstCount++;
            if (UseMetalChips)
            {
                EmitMetalChips(profile, fragmentCount, origin, n, axis, tangent, bitangent, surfaceVelocity);
                return;
            }
            for (int i = 0; i < fragmentCount; i++)
            {
                Vector3 v = Fan(axis,tangent,bitangent,n,R(0f,2f*Mathf.PI),R(.5f,1.6f));
                Color c = profile.fragmentColor * R(.75f,1.25f); c.a = profile.fragmentColor.a;
                Put(fragments, origin, v * (profile.fragmentSpeed * R(.65f,1.4f)),
                    profile.fragmentSize * R(.7f,1.4f), R(.23f,.47f), c,
                    Quaternion.Euler(R(0,360),R(0,360),R(0,360)));
            }
        }

        private void EmitMetalChips(ImpactSurfaceProfile profile, int count, Vector3 origin,
            Vector3 n, Vector3 axis, Vector3 tangent, Vector3 bitangent, Vector3 surfaceVelocity)
        {
            // HIT03: halve the base count and narrow the random spread (AircraftSkin: 2–3).
            // Preserve HIT02's original 4–6 pieces for direct A/B comparison.
            count = FragmentVariant == 3
                ? Mathf.Clamp((count + 1) / 2 + random.Next(0, 2), 0, 8)
                : Mathf.Clamp(count + random.Next(0, 3), 0, 8);
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Fan(axis, tangent, bitangent, n, R(0f, 2f * Mathf.PI), R(.65f, 2.1f));
                Vector3 velocity = surfaceVelocity * .70f + v * (profile.fragmentSpeed * R(.85f, 1.7f));
                // The initial ejection must be outward in the moving target's frame,
                // even on the nose or on a grazing hit. No collision simulation later.
                float outward = Vector3.Dot(velocity - surfaceVelocity, n);
                velocity += n * Mathf.Max(0f, 2f - outward);
                Color c = profile.fragmentColor * R(.24f, .95f);
                c.a = 1f;
                Put(fragments, origin, velocity, profile.fragmentSize * R(1.35f, 2.7f),
                    R(.8f, 1.4f), c, Quaternion.Euler(R(0,360),R(0,360),R(0,360)));
            }
        }

        private static Vector3 Fan(Vector3 axis, Vector3 t, Vector3 b, Vector3 n, float a, float spread)
        {
            Vector3 v = (axis + (t * Mathf.Cos(a) + b * Mathf.Sin(a)) * spread).normalized;
            float into = Vector3.Dot(v, n);
            if (into < 0f) v = Vector3.Reflect(v,n);
            return v;
        }
        private float R(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        private static void Put(ParticleSystem pool, Vector3 p, Vector3 v, float size, float life, Color color, Quaternion rotation)
        {
            if (!pool || size <= 0f) return;
            pool.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size,
                startLifetime = life, startColor = color, rotation3D = rotation.eulerAngles }, 1);
        }
        private static Mesh Diamond(string label,float x,float y,float z)
        {
            var mesh = new Mesh { name = label, vertices = new[] { new Vector3(0,y,0), new Vector3(0,-y,0),
                new Vector3(x,0,0), new Vector3(0,0,z), new Vector3(-x,0,0), new Vector3(0,0,-z) },
                triangles = new[] { 0,3,2, 0,4,3, 0,5,4, 0,2,5, 1,2,3, 1,3,4, 1,4,5, 1,5,2 } };
            mesh.uv = new Vector2[6];
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
        private static Mesh Plate(string label, bool narrow)
        {
            // Two asymmetric, thin triangular prisms; flat silhouettes at gameplay scale.
            Vector3 a = new Vector3(-.50f, 0f, narrow ? -.10f : -.31f);
            Vector3 b = new Vector3(.56f, 0f, narrow ? -.17f : -.22f);
            Vector3 c = new Vector3(narrow ? -.14f : .07f, 0f, narrow ? .17f : .49f);
            Vector3 h = Vector3.up * (narrow ? .055f : .085f);
            var mesh = new Mesh { name = label, vertices = new[] { a+h,b+h,c+h,a-h,b-h,c-h },
                triangles = new[] { 0,2,1, 3,4,5, 0,1,4, 0,4,3, 1,2,5, 1,5,4, 2,0,3, 2,3,5 } };
            mesh.uv = new Vector2[6];
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
        private void ResetFragmentHistory()
        {
            unchecked { fragmentHistoryVersion++; }
            FragmentBurstCount = SuppressedFragmentHits = 0;
        }
        public void Clear()
        {
            ResetFragmentHistory();
            if (flashes) flashes.Clear();
            if (sparks) sparks.Clear();
            if (fragments) fragments.Clear();
            PlayedCount = 0;
        }
        private void OnDestroy()
        {
            if (registered && Scenes.TryGetValue(sceneHandle, out var service) && service == this) Scenes.Remove(sceneHandle);
            if (lightMaterial) Destroy(lightMaterial);
            if (chipMaterial) Destroy(chipMaterial);
            if (flashMesh) Destroy(flashMesh);
            if (sparkMesh) Destroy(sparkMesh);
            if (chipMesh) Destroy(chipMesh);
            if (plateMesh) Destroy(plateMesh);
            if (sliverMesh) Destroy(sliverMesh);
        }
    }
}
