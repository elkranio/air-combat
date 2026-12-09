using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Shot presentation and physical projectile creation. The weapon mount
    // owns firing cadence and trigger requests.
    [DisallowMultipleComponent]
    public sealed class AutocannonEmitter : MonoBehaviour
    {
        private const int VoiceCount = 5;
        private Material tracerMaterial;
        private Material haloMaterial;
        private Material arcadeCoreMaterial;
        private Material arcadeHeadMaterial;
        private bool ownsHaloMaterial;
        private bool arcadeVisuals;
        private float arcadeCoreWidth = .82f;
        private float arcadeGlowWidth = 3.4f;
        private float arcadeGlowAlpha = .90f;
        private float arcadeOuterGlowWidth = 7.5f;
        private float arcadeOuterGlowAlpha = .24f;
        private float arcadeHeadSize = 2.4f;
        private float arcadeImpactScale = 1f;
        private float arcadeFlashSeconds = .085f;
        private LineRenderer[] flashGlows;
        private AudioClip shotClip;
        private AudioClip[] soundVariants;
        private float soundVolume;
        private float muzzleVelocity;
        private float maxRange;
        private float tracerLength;
        private int hitDamage = 1;
        private AudioSource[] voices;
        private Renderer[] flashes;
        private float[] flashUntil;
        private int nextVoice;
        private int nextBarrel;
        private bool configured;
        private JetChassis chassis;
        private Transform owner;
        private AutocannonTracerStyle tracerStyle;
        private bool tracerStyleResolved;
        private static readonly int TracerIntensity = Shader.PropertyToID("_Intensity");
        private static readonly int TracerHotTip = Shader.PropertyToID("_HotTip");
        private MaterialPropertyBlock tracerProperties;
        private AutocannonMuzzleReviewFx muzzleReview;
        private bool muzzleReviewTried;

        public void BindOwner(Transform aircraftRoot)
        {
            owner = aircraftRoot;
            tracerStyle = null;
            tracerStyleResolved = false;
        }

        public void BindChassis(JetChassis visualChassis) { chassis = visualChassis; }

        // Must be called before Configure. Optional: old lab emitters retain their
        // existing alpha-blended lines and flashes, without a style migration.
        public void ConfigureArcadeVisuals(Material glow, Material core, Material head,
            float coreWidth, float glowWidth, float glowAlpha,
            float outerWidth, float outerAlpha, float headSize,
            float impactScale, float flashSeconds)
        {
            if (configured || glow == null) return;
            arcadeVisuals = true;
            haloMaterial = glow; // Asset-owned: do not Destroy this material.
            arcadeCoreMaterial = core != null ? core : tracerMaterial;
            arcadeHeadMaterial = head != null ? head : glow;
            arcadeCoreWidth = Mathf.Clamp(coreWidth, .3f, 1.5f);
            arcadeGlowWidth = Mathf.Max(arcadeCoreWidth, glowWidth);
            arcadeGlowAlpha = Mathf.Clamp01(glowAlpha);
            arcadeOuterGlowWidth = Mathf.Max(arcadeGlowWidth, outerWidth);
            arcadeOuterGlowAlpha = Mathf.Clamp01(outerAlpha);
            arcadeHeadSize = Mathf.Clamp(headSize, .5f, 6f);
            arcadeImpactScale = Mathf.Clamp(impactScale, 0f, 3f);
            arcadeFlashSeconds = Mathf.Clamp(flashSeconds, .04f, .2f);
        }

        public void Configure(Material tracer, AudioClip fallbackShot, AudioClip[] clips,
            float volume, float velocity, float range, float length, int damage = 1)
        {
            if (configured) return; // Idempotent for future prefab/scene composition.
            configured = true;
            tracerMaterial = tracer;
            shotClip = fallbackShot;
            soundVariants = clips;
            soundVolume = volume;
            muzzleVelocity = velocity;
            maxRange = range;
            tracerLength = length;
            hitDamage = Mathf.Max(1, damage);

            // Original bounded voice pool, shot variation and muzzle positions.
            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                voices[i] = source;
            }
            // Only legacy lab emitters allocate a runtime material. Arcade mounts
            // use the shared soft-additive URP material referenced by their preset.
            if (haloMaterial == null)
            {
                var shader = Shader.Find("AirCombat/SandboxEffect");
                if (shader != null)
                {
                    haloMaterial = new Material(shader) { name = "Weapon Lab tracer halo (runtime)" };
                    ownsHaloMaterial = true;
                }
                else Debug.LogWarning("Tracer halo shader missing; using core-only tracers.", this);
            }

            flashes = new Renderer[2];
            flashUntil = new float[2];
            if (arcadeVisuals) flashGlows = new LineRenderer[2];
            for (int i = 0; i < flashes.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = i == 0 ? "Autocannon Muzzle L" : "Autocannon Muzzle R";
                var socket = chassis != null ? (i == 0 ? chassis.AutocannonLeft : chassis.AutocannonRight) : null;
                go.transform.SetParent(socket != null ? socket : transform, false);
                go.transform.localPosition = socket != null ? Vector3.zero : MuzzleOffset(i);
                go.transform.localScale = arcadeVisuals
                    ? new Vector3(1.35f, 1.35f, 2.35f)
                    : new Vector3(1.02f, 1.02f, 1.85f);
                var collider = go.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                flashes[i] = go.GetComponent<Renderer>();
                flashes[i].sharedMaterial = tracerMaterial;
                flashes[i].shadowCastingMode = ShadowCastingMode.Off;
                flashes[i].enabled = false;
                if (arcadeVisuals)
                {
                    // Additive flare extends forward from the same authored
                    // muzzle socket; entirely visual, no scene lights or shadows.
                    var flareObject = new GameObject("Autocannon Flash Glow");
                    flareObject.transform.SetParent(socket != null ? socket : transform, false);
                    flareObject.transform.localPosition = socket != null
                        ? Vector3.zero : MuzzleOffset(i);
                    var flare = flareObject.AddComponent<LineRenderer>();
                    flare.sharedMaterial = haloMaterial;
                    flare.useWorldSpace = false;
                    flare.positionCount = 2;
                    flare.SetPosition(0, new Vector3(0f, 0f, -.25f));
                    flare.SetPosition(1, new Vector3(0f, 0f, 3.5f));
                    flare.widthMultiplier = 3.0f;
                    flare.startColor = new Color(1f, .91f, .58f, .95f);
                    flare.endColor = new Color(1f, .58f, .16f, .05f);
                    flare.shadowCastingMode = ShadowCastingMode.Off;
                    flare.receiveShadows = false;
                    flare.enabled = false;
                    flashGlows[i] = flare;
                }
            }
        }

        public void SetSoundVariants(AudioClip[] clips) { soundVariants = clips; }

        // Called by the weapon mount in LateUpdate.
        public void TickVisuals()
        {
            if (flashes == null) return;
            for (int i = 0; i < flashes.Length; i++)
            {
                bool visible = Time.time < flashUntil[i] &&
                    !(muzzleReview != null && muzzleReview.ReplacesStock(i));
                if (flashes[i] != null) flashes[i].enabled = visible;
                if (flashGlows != null && flashGlows[i] != null)
                    flashGlows[i].enabled = visible;
            }
        }

        // The renderer copies the block. Reuse a single block per emitter;
        // never modify the shared asset or allocate a material per projectile.
        private void SetTracerIntensity(LineRenderer line, float multiplier, bool hotTip = false)
        {
            var material = line.sharedMaterial;
            if (!material || !material.HasProperty(TracerIntensity)) return;
            if (tracerProperties == null) tracerProperties = new MaterialPropertyBlock();
            tracerProperties.Clear();
            tracerProperties.SetFloat(TracerIntensity, material.GetFloat(TracerIntensity) * multiplier);
            if (hotTip && material.HasProperty(TracerHotTip))
                tracerProperties.SetFloat(TracerHotTip, 1f);
            line.SetPropertyBlock(tracerProperties);
        }

        public void Emit(Vector3 direction, Action onHit, int firedCount)
        {
            // Resolve once on the first actual shot, after review Awake has run.
            if (!tracerStyleResolved)
            {
                if (owner != null) tracerStyle = owner.GetComponent<AutocannonTracerStyle>();
                tracerStyleResolved = true;
            }
            bool slim = arcadeVisuals && tracerStyle != null && tracerStyle.Slim;
            bool radiant = slim && tracerStyle.Radiant;
            bool hotTip = radiant && tracerStyle.HotTip && haloMaterial != null && haloMaterial.HasProperty(TracerHotTip);
            float brightness = .94f + .025f * (firedCount % 5);
            int barrel = nextBarrel;
            nextBarrel = 1 - nextBarrel;
            var socket = chassis != null ? (barrel == 0 ? chassis.AutocannonLeft : chassis.AutocannonRight) : null;
            var muzzle = socket != null ? socket.position : transform.TransformPoint(MuzzleOffset(barrel));
            var round = new GameObject("Autocannon Round");
            round.transform.SetPositionAndRotation(muzzle, Quaternion.LookRotation(direction, Vector3.up));
            var line = round.AddComponent<LineRenderer>();
            line.sharedMaterial = arcadeVisuals && arcadeCoreMaterial != null
                ? arcadeCoreMaterial : tracerMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = slim ? Mathf.Max(.22f, arcadeCoreWidth * .68f)
                : arcadeVisuals ? arcadeCoreWidth : .50f;
            line.numCapVertices = slim ? 0 : 2;
            line.startColor = radiant ? new Color(1f, .42f, .075f, .13f * brightness)
                : slim ? new Color(1f, .48f, .10f, .18f * brightness)
                : arcadeVisuals ? new Color(1f, .64f, .19f, .82f)
                : new Color(1f, .69f, .33f, 1f);
            line.endColor = radiant ? new Color(1f, .985f, .94f, Mathf.Min(1f, .96f * brightness))
                : slim ? new Color(1f, .96f, .78f, Mathf.Min(1f, .96f * brightness))
                : arcadeVisuals ? new Color(1f, 1f, .94f, 1f)
                : new Color(1f, 1f, .90f, 1f);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (radiant) SetTracerIntensity(line, 1.5f);
            LineRenderer halo = null;
            if (haloMaterial != null)
            {
                // LineRenderer halo remains on a child; never duplicate on one object.
                var haloObject = new GameObject("Tracer Halo");
                haloObject.transform.SetParent(round.transform, false);
                halo = haloObject.AddComponent<LineRenderer>();
                halo.sharedMaterial = haloMaterial;
                halo.useWorldSpace = true;
                halo.positionCount = 2;
                halo.widthMultiplier = radiant ? Mathf.Max(.65f, arcadeGlowWidth * .61f) * 1.2f
                    : slim ? Mathf.Max(.65f, arcadeGlowWidth * .61f)
                    : arcadeVisuals ? arcadeGlowWidth : 1.10f;
                // Extra raster area only: the shader retains the previous halo width
                // over the tail and expands smoothly around the leading hot region.
                if (hotTip) halo.widthMultiplier *= 1.35f;
                halo.numCapVertices = slim ? 0 : 2;
                halo.startColor = radiant ? new Color(1f, .28f, .035f, .045f * brightness)
                    : slim ? new Color(1f, .33f, .045f, .065f * brightness)
                    : arcadeVisuals ? new Color(1f, .35f, .065f, arcadeGlowAlpha * .55f)
                    : new Color(1f, .55f, .17f, .13f);
                halo.endColor = radiant ? new Color(1f, .63f, .16f, .40f * brightness)
                    : slim ? new Color(1f, .72f, .20f, .40f * brightness)
                    : arcadeVisuals ? new Color(1f, .82f, .23f, arcadeGlowAlpha)
                    : new Color(1f, .91f, .50f, .22f);
                halo.shadowCastingMode = ShadowCastingMode.Off;
                halo.receiveShadows = false;
                if (radiant) SetTracerIntensity(halo, 1.6f, hotTip);
            }
            LineRenderer outer = null;
            LineRenderer head = null;
            if (arcadeVisuals && !slim)
            {
                // The far halo is broad but soft. It is not a solid neon cylinder.
                outer = MakeAdditiveLine(round.transform, "Tracer / soft outer glow",
                    haloMaterial, arcadeOuterGlowWidth);
                outer.startColor = new Color(1f, .30f, .035f, arcadeOuterGlowAlpha * .45f);
                outer.endColor = new Color(1f, .63f, .16f, arcadeOuterGlowAlpha);

                // A small radial additive sprite rides the *front* of the round.
                // Its line segment is updated by BallisticProjectile, so it has
                // exactly the same lifetime and trajectory as the physical round.
                head = MakeAdditiveLine(round.transform, "Tracer / hot leading head",
                    arcadeHeadMaterial, arcadeHeadSize);
                head.startColor = head.endColor = new Color(1f, .91f, .56f, 1f);
            }
            Action<Vector3> impactFx = null;
            if (arcadeVisuals && arcadeImpactScale > 0f) impactFx = SpawnArcadeImpact;
            var projectile = round.AddComponent<BallisticProjectile>();
            projectile.Configure(direction, muzzleVelocity, maxRange, tracerLength, line, halo,
                onHit, hitDamage, outer, head, arcadeHeadSize, impactFx);
            projectile.BindOwner(owner);
            flashUntil[barrel] = Time.time + (arcadeVisuals ? arcadeFlashSeconds : .052f);
            bool newFlash = false;
            if (arcadeVisuals && tracerStyle != null && tracerStyle.RadiantMuzzle && socket != null)
            {
                if (!muzzleReviewTried)
                {
                    muzzleReviewTried = true;
                    var shader = Shader.Find("AirCombat/Experiments/LynxMuzzleRadiance");
                    if (shader != null && shader.isSupported)
                    {
                        muzzleReview = gameObject.AddComponent<AutocannonMuzzleReviewFx>();
                        muzzleReview.Initialize(shader, owner);
                    }
                    else Debug.LogWarning("MUZZLE01 shader unavailable; keeping stock muzzle flashes.", this);
                }
                if (muzzleReview != null)
                    newFlash = muzzleReview.PlayShot(barrel, socket, muzzle, direction, firedCount);
            }
            if (!newFlash && muzzleReview != null) muzzleReview.UseStock(barrel);
            flashes[barrel].enabled = !newFlash;
            if (newFlash && flashGlows != null && flashGlows[barrel] != null)
                flashGlows[barrel].enabled = false;
            var clip = soundVariants != null && soundVariants.Length == 4 && soundVariants[1] != null
                ? soundVariants[1] : shotClip;
            if (clip != null && voices != null)
            {
                var source = voices[nextVoice++ % voices.Length];
                source.Stop();
                source.clip = clip;
                source.volume = soundVolume;
                source.pitch = 0.97f + .014f * (firedCount % 5);
                source.Play();
            }
        }

        private static LineRenderer MakeAdditiveLine(Transform parent, string name,
            Material material, float width)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var result = child.AddComponent<LineRenderer>();
            result.sharedMaterial = material;
            result.useWorldSpace = true;
            result.positionCount = 2;
            result.widthMultiplier = width;
            result.numCapVertices = 4;
            result.shadowCastingMode = ShadowCastingMode.Off;
            result.receiveShadows = false;
            return result;
        }

        private void SpawnArcadeImpact(Vector3 position)
        {
            ArcadeCannonImpactFx.Spawn(position, haloMaterial, arcadeImpactScale);
        }

        private static Vector3 MuzzleOffset(int barrel)
        {
            return new Vector3(barrel == 0 ? -1.35f : 1.35f, -.55f, 5.6f);
        }

        private void OnDestroy()
        {
            if (muzzleReview != null) Destroy(muzzleReview);
            if (ownsHaloMaterial && haloMaterial != null) Destroy(haloMaterial);
        }
    }
}
