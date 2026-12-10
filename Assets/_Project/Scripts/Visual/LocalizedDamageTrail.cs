using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // A permitted top-surface triangle in model space. Project in XZ so a
    // coarse gameplay hitbox cannot put a damage source in mid-air.
    internal readonly struct DamageTrailRegion
    {
        private readonly Vector3 a, b, c;
        internal AircraftSection Section { get; }
        internal DamageTrailRegion(Vector3 a, Vector3 b, Vector3 c, AircraftSection section = AircraftSection.Body)
        { this.a = a; this.b = b; this.c = c; Section = section; }

        internal Vector3 Project(Vector3 point)
        {
            float bx = b.x - a.x, bz = b.z - a.z;
            float cx = c.x - a.x, cz = c.z - a.z;
            float px = point.x - a.x, pz = point.z - a.z;
            float det = bx * cz - bz * cx;
            if (Mathf.Abs(det) > 1e-6f)
            {
                float u = (px * cz - pz * cx) / det;
                float v = (bx * pz - bz * px) / det;
                if (u >= 0f && v >= 0f && u + v <= 1f)
                    return a + (b - a) * u + (c - a) * v;
            }
            Vector3 best = Edge(point, a, b);
            Vector3 next = Edge(point, b, c);
            if (DistanceXZ(point, next) < DistanceXZ(point, best)) best = next;
            next = Edge(point, c, a);
            if (DistanceXZ(point, next) < DistanceXZ(point, best)) best = next;
            return best;
        }

        private static Vector3 Edge(Vector3 p, Vector3 start, Vector3 end)
        {
            Vector3 d = end - start;
            float length = d.x * d.x + d.z * d.z;
            float t = length > 1e-6f
                ? Mathf.Clamp01(((p.x - start.x) * d.x + (p.z - start.z) * d.z) / length) : 0f;
            return start + d * t;
        }

        internal static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return x * x + z * z;
        }
    }

    // Per-target presentation; first threshold is a one-shot, second is a
    // single persistent region-projected point. No changes to damage rules.
    internal sealed class LocalizedDamageTrail
    {
        private readonly Transform model;
        private readonly DamageTrailRegion[] regions;
        private readonly DamageTrailPool pool;
        private bool burning;
        private Vector3 criticalPoint;
        private Transform criticalAnchor;
        private AircraftSection criticalSection;
        internal bool OnDetachedPart => burning && criticalAnchor && criticalAnchor != model;
        private float smokeDebt, fireDebt;

        internal LocalizedDamageTrail(Transform model, DamageTrailRegion[] regions, DamageTrailPool pool)
        {
            this.model = model;
            this.regions = regions;
            this.pool = pool;
        }

        internal void Reset()
        {
            burning = false;
            criticalPoint = default;
            criticalAnchor = model;
            criticalSection = AircraftSection.Body;
            smokeDebt = fireDebt = 0f;
        }

        internal void OnDamage(int previousHp, int hp, int maxHp, Vector3 worldHit, Vector3 velocity)
        {
            if (hp <= 0 || !model || regions == null || regions.Length == 0) return;
            bool first = previousHp > maxHp * .6f && hp <= maxHp * .6f;
            bool second = !burning && previousHp > maxHp * .3f && hp <= maxHp * .3f;
            if (!first && !second) return;
            Vector3 local = model.InverseTransformPoint(worldHit);
            Vector3 nearest = regions[0].Project(local);
            AircraftSection nearestSection = regions[0].Section;
            float best = DamageTrailRegion.DistanceXZ(local, nearest);
            for (int i = 1; i < regions.Length; i++)
            {
                Vector3 candidate = regions[i].Project(local);
                float d = DamageTrailRegion.DistanceXZ(local, candidate);
                // Prefer the visible top surface if two regions overlap in planform.
                if (d < best - 1e-6f || (Mathf.Abs(d - best) <= 1e-6f && candidate.y > nearest.y))
                { best = d; nearest = candidate; nearestSection = regions[i].Section; }
            }
            nearest.y += .04f; // tiny clearance from the rendered skin
            if (first && pool != null && pool.IsActive)
                pool.EmitThresholdBurst(model.TransformPoint(nearest), velocity);
            if (second)
            {
                burning = true;
                criticalPoint = nearest;
                criticalAnchor = model;
                criticalSection = nearestSection;
                smokeDebt = fireDebt = 1f;
            }
        }

        // Preserve the exact world-space source at separation, then follow the
        // detached piece in its new local frame. Existing particles stay in world space.
        internal void Transfer(AircraftSection section, Transform part)
        {
            if (!burning || !part || criticalSection != section || !criticalAnchor) return;
            criticalPoint = part.InverseTransformPoint(criticalAnchor.TransformPoint(criticalPoint));
            criticalAnchor = part;
        }

        // True also when healthy: opt-in replaces legacy live damage smoke.
        internal bool Tick(float dt, Vector3 velocity, Vector3 forward)
        {
            if (pool == null || !pool.IsActive || !model)
            {
                smokeDebt = fireDebt = 0f;
                return false;
            }
            if (!burning || !criticalAnchor || !criticalAnchor.gameObject.activeInHierarchy) return true;
            Vector3 p = criticalAnchor.TransformPoint(criticalPoint);
            float rate = Mathf.Clamp(velocity.magnitude / 4f, 9f, 20f);
            smokeDebt = Mathf.Min(4f, smokeDebt + dt * rate);
            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                pool.EmitSmoke(p, velocity, true);
            }
            fireDebt = Mathf.Min(4f, fireDebt + dt * 24f);
            while (fireDebt >= 1f)
            {
                fireDebt -= 1f;
                pool.EmitFlame(p, velocity, forward);
            }
            return true;
        }
    }

    // Scene-owned, bounded opaque mesh particles, shared by every opted-in target.
    // World-space smoke is left behind as the aircraft moves; no rigidbodies or collisions.
    internal sealed class DamageTrailPool
    {
        private static readonly Color32 Ash = new Color32(103,108,108,255);
        private static readonly Color32 Slate = new Color32(76,80,81,255);
        private static readonly Color32 Charcoal = new Color32(51,54,55,255);
        private static readonly Color32 Orange = new Color32(241,89,22,255);
        private static readonly Color32 Amber = new Color32(255,172,46,255);
        private static readonly Color32 Core = new Color32(255,226,125,255);
        private readonly System.Random random = new System.Random(6147);
        private GameObject root;
        private ParticleSystem smoke, fire, thresholdSmoke;
        private ParticleSystem groundSmoke, groundFire, fireball;
        private ParticleSystem surfacePieces, surfaceRings;
        private Mesh ringMesh;
        private Material material;
        private Mesh puffMesh, flameMesh;
        internal bool Enabled { get; set; } = true;
        internal bool IsActive => Enabled && smoke && fire && thresholdSmoke;
        // F8 compares living/airborne damage only; ground crashes remain active.
        internal bool HasCrashFx => groundSmoke && groundFire && fireball;

        internal DamageTrailPool(Transform owner, Shader shader)
        {
            if (!shader || !shader.isSupported)
            {
                Debug.LogWarning("DAMAGE01: particle shader unavailable; keeping legacy live damage smoke.", owner);
                return;
            }
            root = new GameObject("DAMAGE01 / local damage trails");
            root.transform.SetParent(owner, false);
            material = new Material(shader) { name = "DAMAGE01 / opaque faceted particles" };
            material.SetFloat("_DstBlend", (float)BlendMode.Zero);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_FacetStrength", .75f);
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = (int)RenderQueue.Geometry;
            puffMesh = BuildPuff();
            flameMesh = BuildFlame();
            smoke = MakePool("DAMAGE01 / smoke", 256, puffMesh, false);
            fire = MakePool("DAMAGE01 / fire", 128, flameMesh, true);
            // Same puff mesh and material, but the one-shot cloud expands quickly.
            thresholdSmoke = MakePool("DAMAGE02 / threshold cloud", 48, puffMesh, false);
            var burstSize = thresholdSmoke.sizeOverLifetime;
            burstSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f,.45f), new Keyframe(.18f,1.15f), new Keyframe(.55f,1.55f),
                new Keyframe(.78f,1.50f), new Keyframe(1f,0f)));
            // Reuse the same opaque meshes and material for a separate, bounded
            // ground budget. Ground smoke rises; it does not use the long thin air trail.
            groundSmoke = MakePool("CRASH01 / ground smoke", 192, puffMesh, false);
            var groundSize = groundSmoke.sizeOverLifetime;
            groundSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f,.65f), new Keyframe(.18f,1.05f), new Keyframe(.68f,1.65f),
                new Keyframe(.85f,1.8f), new Keyframe(1f,0f)));
            groundFire = MakePool("CRASH01 / ground flames", 96, flameMesh, true);
            fireball = MakePool("CRASH01 / fireball", 64, puffMesh, false);
            var fireballSize = fireball.sizeOverLifetime;
            fireballSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f,.8f), new Keyframe(.20f,1.5f), new Keyframe(.48f,1.1f),
                new Keyframe(1f,0f)));
        }

        internal void PrepareSurfaceFx()
        {
            if (!root || !material || surfacePieces) return;
            surfacePieces = MakePool("CRASH03 / spray and stone", 144, puffMesh, false);
            var main = surfacePieces.main; main.gravityModifier = 2.2f;
            var size = surfacePieces.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f,.85f),new Keyframe(.18f,1f),new Keyframe(.75f,.8f),new Keyframe(1f,0f)));
            ringMesh = BuildSurfaceRing();
            surfaceRings = MakePool("CRASH03 / foam rings", 24, ringMesh, false);
            var spin = surfaceRings.rotationOverLifetime; spin.enabled = false;
            var ringSize = surfaceRings.sizeOverLifetime;
            ringSize.size = new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(
                new Keyframe(0f,.22f),new Keyframe(.4f,.70f),new Keyframe(1f,1f)));
        }

        // A horizontal, broken 18-sided band; no alpha sorting or animated shader.
        private static Mesh BuildSurfaceRing()
        {
            var v = new List<Vector3>(108);
            const int count = 18;
            for (int i=0;i<count;i++)
            {
                float a = i*Mathf.PI*2f/count, b = (i+.80f)*Mathf.PI*2f/count;
                var u = new Vector3(Mathf.Cos(a),0f,Mathf.Sin(a));
                var w = new Vector3(Mathf.Cos(b),0f,Mathf.Sin(b));
                v.Add(u*.90f); v.Add(w); v.Add(u);
                v.Add(u*.90f); v.Add(w*.90f); v.Add(w);
            }
            return Bake("CRASH03 / segmented foam ring",v);
        }

        internal void EmitRockContact(Vector3 p, Vector3 velocity, bool body)
        {
            if (!surfacePieces) return;
            float scale = body ? 1f : .52f;
            Vector3 carry = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity,Vector3.up)*.045f,3.5f);
            for (int i=0;i<(body?12:5);i++)
            {
                float angle = R(0f,Mathf.PI*2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                var color = Color.Lerp(new Color(.29f,.30f,.29f),new Color(.60f,.58f,.52f),R(0f,1f));
                float up = R(5f,9f)*Mathf.Lerp(.7f,1f,scale);
                Put(surfacePieces,p+Vector3.up*.25f+dir*R(.25f,1.3f)*scale,
                    carry+dir*R(4f,11f)*scale+Vector3.up*up,R(.32f,.78f)*scale,
                    Mathf.Min(.9f,up/10.8f),color,RandomRotation());
            }
        }

        internal void EmitWaterContact(Vector3 p, Vector3 velocity, bool body, float shoreMargin)
        {
            if (!surfacePieces || !surfaceRings) return;
            float scale = body ? 1f : .54f;
            Vector3 carry = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(velocity,Vector3.up)*.04f,3f);
            // Low-poly pale blue/white spray, with short ballistic arcs.
            for (int i=0;i<(body?24:10);i++)
            {
                float angle = R(0f,Mathf.PI*2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                float up = R(9f,16f)*Mathf.Lerp(.65f,1f,scale);
                float spread = R(4f,10f)*scale;
                Color color = Color.Lerp(new Color(.48f,.77f,.83f),new Color(.91f,.97f,.96f),R(0f,1f));
                Put(surfacePieces,p+Vector3.up*.1f+dir*R(.2f,1.5f)*scale,
                    carry+dir*spread+Vector3.up*up,R(.46f,1.25f)*scale,
                    Mathf.Min(1.35f,up/10.8f),color,RandomRotation());
            }
            // Two expanding foam bands, sized to remain inside the flat water patch.
            float radius = Mathf.Min(shoreMargin-.1f,body?9f:4.7f);
            if (radius < .8f) return;
            Put(surfaceRings,p,Vector3.zero,radius,body?1.2f:.85f,
                new Color(.73f,.90f,.91f),Quaternion.identity);
            Put(surfaceRings,p+Vector3.up*.012f,Vector3.zero,radius*.62f,body?.85f:.58f,
                new Color(.87f,.95f,.95f),Quaternion.Euler(0f,10f,0f));
        }

        private ParticleSystem MakePool(string label, int limit, Mesh mesh, bool hot)
        {
            var go = new GameObject(label);
            go.transform.SetParent(root.transform, false);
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
            main.startLifetime = 1f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, hot
                ? new AnimationCurve(new Keyframe(0f,.65f), new Keyframe(.25f,1f), new Keyframe(.65f,.85f), new Keyframe(1f,0f))
                : new AnimationCurve(new Keyframe(0f,.25f), new Keyframe(.20f,.43f),
                    new Keyframe(.55f,1.40f), new Keyframe(.82f,1.85f), new Keyframe(1f,0f)));
            if (!hot)
            {
                var spin = ps.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
                spin.x = new ParticleSystem.MinMaxCurve(-.65f,.65f);
                spin.y = new ParticleSystem.MinMaxCurve(-.85f,.85f);
                spin.z = new ParticleSystem.MinMaxCurve(-.5f,.5f);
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
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            ps.Play();
            return ps;
        }

        internal void EmitSmoke(Vector3 p, Vector3 velocity, bool severe)
        {
            Color color = severe ? Color.Lerp(Charcoal, Slate, R(0f,.8f)) : Color.Lerp(Slate, Ash, R(.2f,1f));
            Vector3 drift = velocity * .08f + new Vector3(R(-1.3f,1.3f), R(.3f,1f), R(-1.3f,1.3f));
            // Start at the authored socket. Small newborn puffs leave the
            // silhouette visible, then expand in the world-space wake.
            Put(smoke, p, drift, (severe ? R(2.8f,3.8f) : R(2.0f,2.9f)) * .675f,
                severe ? R(1.7f,2.3f) : R(1.3f,1.9f), color,
                Quaternion.Euler(R(0f,360f),R(0f,360f),R(0f,360f)));
        }

        internal void EmitThresholdBurst(Vector3 p, Vector3 velocity)
        {
            // One compact event, not a second sustained trail. Brief orange/amber
            // flash gives way to an expanding group of gray puffs left in the wake.
            var rotation = Quaternion.Euler(R(-25f,25f), R(0f,360f), R(-25f,25f));
            Put(fire, p, velocity * .55f + Vector3.up * 2f, 2.6f, .13f, Orange, rotation);
            Put(fire, p + Vector3.up * .15f, velocity * .55f, 1.65f, .09f, Core, rotation);
            for (int i = 0; i < 5; i++)
            {
                Vector3 spread = new Vector3(R(-3f,3f), R(.5f,2f), R(-3f,3f));
                Put(thresholdSmoke, p + spread * .08f, velocity * .12f + spread,
                    R(1.7f,2.4f), R(.75f,1.10f), Color.Lerp(Slate, Ash, R(.2f,1f)),
                    Quaternion.Euler(R(0f,360f),R(0f,360f),R(0f,360f)));
            }
        }

        internal void EmitFlame(Vector3 p, Vector3 velocity, Vector3 forward)
        {
            Vector3 axis = (-forward + Vector3.up * .48f).normalized;
            Vector3 flow = velocity * .72f - forward * 2f + Vector3.up * 2f;
            var rotation = Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(R(-9f,9f), R(0f,360f), R(-9f,9f));
            Put(fire, p + axis * .55f, flow, R(1.8f,2.6f), R(.20f,.34f), Orange, rotation);
            Put(fire, p + Vector3.up * .2f, flow, R(.9f,1.45f), R(.13f,.23f), Color.Lerp(Amber, Core, R(0f,.75f)), rotation);
        }

        internal void EmitGroundCrash(Vector3 p, Vector3 impactVelocity, bool body, float lift = 0f)
        {
            if (!HasCrashFx) return;
            // Compact opaque flash at contact, immediately expanding into darker
            // smoke. Small section impacts use the same style, not the body blast.
            Vector3 carry = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(impactVelocity,Vector3.up)*.055f,4f);
            float scale = body ? 1f : .43f;
            int hot = body ? 12 : 4;
            for (int i=0;i<hot;i++)
            {
                float angle = R(0f,Mathf.PI*2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                Vector3 offset = dir * R(.25f,3.8f)*scale + Vector3.up*(R(.8f,2.7f)*scale+(i%2==0?lift*.7f:0f));
                Color color = i%4==0 ? Core : i%3==0 ? Amber : Orange;
                Put(fireball,p+offset,carry+dir*R(2f,6f)*scale+Vector3.up*R(2f,5f),
                    R(2.6f,4.6f)*scale,R(.17f,.36f),color,RandomRotation());
            }
            int count = body ? 16 : 6;
            for (int i=0;i<count;i++)
            {
                float angle = R(0f,Mathf.PI*2f);
                Vector3 dir = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                Vector3 offset = dir * R(.5f,4f)*scale + Vector3.up*(R(.65f,2.1f)*scale+(i%2==0?lift*.45f:0f));
                Color color = body ? Color.Lerp(Charcoal,Slate,R(.1f,.75f)) : Color.Lerp(Slate,Ash,R(.25f,1f));
                Put(groundSmoke,p+offset,carry+dir*R(1.3f,4.5f)*scale+Vector3.up*R(3f,6f),
                    R(2.4f,3.8f)*scale,body?R(1.6f,2.8f):R(.7f,1.3f),color,RandomRotation());
            }
            // Brief angular sparks/fire pieces; no light or collision.
            for (int i=0;i<(body?8:4);i++)
            {
                Vector3 v = new Vector3(R(-7f,7f)*scale,R(3f,7f),R(-7f,7f)*scale);
                Put(groundFire,p+Vector3.up*.6f,v+carry,R(.65f,1.4f)*scale,R(.12f,.25f),Amber,
                    Quaternion.FromToRotation(Vector3.up,v.normalized));
            }
        }
        internal void EmitGroundSmoke(Vector3 p)
        {
            if (!HasCrashFx) return;
            var drift = new Vector3(R(.5f,1.5f),R(3.2f,5.6f),R(-.6f,.6f));
            Put(groundSmoke,p+Vector3.up*.8f,drift,R(1.35f,2.15f),R(2.0f,3.1f),
                Color.Lerp(Charcoal,Slate,R(.05f,.75f)),RandomRotation());
        }
        internal void EmitGroundFlame(Vector3 p)
        {
            if (!HasCrashFx) return;
            var v = new Vector3(R(-.6f,.6f),R(1.8f,3f),R(-.5f,.5f));
            var rotation = Quaternion.Euler(R(-15f,15f),R(0f,360f),R(-15f,15f));
            Put(groundFire,p,v,R(1.1f,1.65f),R(.25f,.40f),Orange,rotation);
            Put(groundFire,p+Vector3.up*.12f,v,R(.55f,.9f),R(.16f,.27f),Color.Lerp(Amber,Core,R(0f,.55f)),rotation);
        }
        private Quaternion RandomRotation() => Quaternion.Euler(R(0f,360f),R(0f,360f),R(0f,360f));

        private float R(float min, float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        private static void Put(ParticleSystem pool, Vector3 p, Vector3 v, float size, float life, Color color, Quaternion rotation)
        {
            if (!pool) return;
            pool.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size,
                startLifetime = life, startColor = color, rotation3D = rotation.eulerAngles }, 1);
        }

        internal void ClearLive()
        {
            if (smoke) smoke.Clear();
            if (fire) fire.Clear();
            if (thresholdSmoke) thresholdSmoke.Clear();
        }
        internal void Clear()
        {
            ClearLive();
            if (groundSmoke) groundSmoke.Clear();
            if (groundFire) groundFire.Clear();
            if (fireball) fireball.Clear();
            if (surfacePieces) surfacePieces.Clear();
            if (surfaceRings) surfaceRings.Clear();
        }
        internal void Dispose()
        {
            Enabled = false;
            if (root) Object.Destroy(root);
            if (material) Object.Destroy(material);
            if (puffMesh) Object.Destroy(puffMesh);
            if (flameMesh) Object.Destroy(flameMesh);
            if (ringMesh) Object.Destroy(ringMesh);
            smoke = fire = thresholdSmoke = groundSmoke = groundFire = fireball = surfacePieces = surfaceRings = null;
        }

        // Same coarse ring/lobe vocabulary and palette as Phase01WreckAuthoring.
        // Split every face's vertices so lighting stays faceted.
        private static Mesh BuildPuff()
        {
            var v = new List<Vector3>();
            Lobe(v, new Vector3(-.13f,0f,0f), .78f, 0);
            Lobe(v, new Vector3(.42f,-.04f,.04f), .54f, 2);
            Lobe(v, new Vector3(-.31f,.29f,-.25f), .48f, 4);
            return Bake("DAMAGE01 / lumpy smoke", v);
        }
        private static void Lobe(List<Vector3> v, Vector3 center, float radius, int seed)
        {
            const int n = 6;
            var rings = new Vector3[2,n];
            for (int j=0;j<2;j++) for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n+j*.46f+seed*.12f;
                float r=.88f+.10f*Mathf.Sin(i*2.7f+j+seed);
                rings[j,i]=center+radius*new Vector3(Mathf.Cos(a)*r,j==0?-.44f:.40f,Mathf.Sin(a)*r);
            }
            Vector3 bottom=center+Vector3.down*radius*.92f, top=center+Vector3.up*radius;
            for(int i=0;i<n;i++)
            {
                int k=(i+1)%n;
                Face(v,bottom,rings[0,i],rings[0,k],center);
                Face(v,rings[0,i],rings[1,i],rings[1,k],center);
                Face(v,rings[0,i],rings[1,k],rings[0,k],center);
                Face(v,rings[1,i],top,rings[1,k],center);
            }
        }
        private static Mesh BuildFlame()
        {
            var v = new List<Vector3>();
            const int n=6;
            var rings=new Vector3[3,n];
            float[] height={0f,.30f,.72f}, width={.30f,.48f,.25f};
            for(int j=0;j<3;j++) for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n+(j%2)*.22f;
                rings[j,i]=new Vector3(Mathf.Cos(a)*width[j]+.12f*j,height[j]*1.6f,Mathf.Sin(a)*width[j]);
            }
            Vector3 center = new Vector3(.10f,.55f,0f);
            for(int i=0;i<n;i++)
            {
                int k=(i+1)%n;
                for(int j=0;j<2;j++)
                {
                    Face(v,rings[j,i],rings[j+1,i],rings[j+1,k],center);
                    Face(v,rings[j,i],rings[j+1,k],rings[j,k],center);
                }
                Face(v,rings[2,i],new Vector3(.28f,1.6f,0f),rings[2,k],center);
                Face(v,Vector3.zero,rings[0,i],rings[0,k],center);
            }
            return Bake("DAMAGE01 / flame tongue",v);
        }
        private static void Face(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            if (Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3f-center) < 0f) { var t=b; b=c; c=t; }
            v.Add(a); v.Add(b); v.Add(c);
        }
        private static Mesh Bake(string name, List<Vector3> v)
        {
            var indices = new int[v.Count];
            for (int i=0;i<indices.Length;i++) indices[i]=i;
            var mesh = new Mesh { name=name, vertices=v.ToArray(), triangles=indices, uv=new Vector2[v.Count] };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
