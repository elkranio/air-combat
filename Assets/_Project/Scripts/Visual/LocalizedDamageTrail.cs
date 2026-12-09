using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Per-target presentation state. Model-local sockets are supplied by the aircraft;
    // the hit position is used only when a health threshold is crossed.
    internal sealed class LocalizedDamageTrail
    {
        private readonly Transform model;
        private readonly Vector3[] sockets;
        private readonly DamageTrailPool pool;
        private int primary = -1, critical = -1;
        private float primaryDebt, secondaryDebt, fireDebt;

        internal LocalizedDamageTrail(Transform model, Vector3[] sockets, DamageTrailPool pool)
        {
            this.model = model;
            this.sockets = sockets;
            this.pool = pool;
        }

        internal void Reset()
        {
            primary = critical = -1;
            primaryDebt = secondaryDebt = fireDebt = 0f;
        }

        internal void OnDamage(int previousHp, int hp, int maxHp, Vector3 worldHit)
        {
            if (hp <= 0 || !model || sockets == null || sockets.Length == 0) return;
            bool first = primary < 0 && previousHp > maxHp * .6f && hp <= maxHp * .6f;
            bool second = critical < 0 && previousHp > maxHp * .3f && hp <= maxHp * .3f;
            if (!first && !second) return;
            Vector3 local = model.InverseTransformPoint(worldHit);
            int nearest = 0;
            float best = float.PositiveInfinity;
            // Top-facing sockets: use the aircraft's planform rather than the
            // height of the broad gameplay hitboxes. No mesh/physics query.
            for (int i = 0; i < sockets.Length; i++)
            {
                float x = local.x - sockets[i].x, z = local.z - sockets[i].z;
                float d = x * x + z * z;
                if (d < best) { best = d; nearest = i; }
            }
            if (first) { primary = nearest; primaryDebt = 1f; }
            if (second)
            {
                critical = nearest;
                if (primary < 0) primary = nearest;
                if (critical != primary) secondaryDebt = 1f;
                fireDebt = 1f;
            }
        }

        // True also when healthy: the opted-in live damage presentation owns
        // the smoke decision. Death and all legacy emitters remain separate.
        internal bool Tick(float dt, Vector3 velocity, Vector3 forward)
        {
            if (pool == null || !pool.IsActive || !model)
            {
                primaryDebt = secondaryDebt = fireDebt = 0f;
                return false;
            }
            if (primary < 0) return true;
            bool severe = critical >= 0;
            float rate = Mathf.Clamp(velocity.magnitude / 4f, 9f, 20f);
            // Preserve the lighter first damage site if a different site catches fire.
            // A second threshold at the same socket upgrades that existing plume.
            bool primarySevere = severe && critical == primary;
            EmitSmoke(primary, dt, rate * (primarySevere ? 1.35f : 1f), primarySevere, velocity, ref primaryDebt);
            if (severe && critical != primary)
                EmitSmoke(critical, dt, rate, true, velocity, ref secondaryDebt);
            if (severe)
            {
                fireDebt = Mathf.Min(4f, fireDebt + dt * 24f);
                Vector3 p = model.TransformPoint(sockets[critical]);
                while (fireDebt >= 1f)
                {
                    fireDebt -= 1f;
                    pool.EmitFlame(p, velocity, forward);
                }
            }
            return true;
        }

        private void EmitSmoke(int site, float dt, float rate, bool severe, Vector3 velocity, ref float debt)
        {
            debt = Mathf.Min(4f, debt + dt * rate);
            Vector3 p = model.TransformPoint(sockets[site]);
            while (debt >= 1f)
            {
                debt -= 1f;
                pool.EmitSmoke(p, velocity, severe);
            }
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
        private ParticleSystem smoke, fire;
        private Material material;
        private Mesh puffMesh, flameMesh;
        internal bool Enabled { get; set; } = true;
        internal bool IsActive => Enabled && smoke && fire;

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

        internal void EmitFlame(Vector3 p, Vector3 velocity, Vector3 forward)
        {
            Vector3 axis = (-forward + Vector3.up * .48f).normalized;
            Vector3 flow = velocity * .72f - forward * 2f + Vector3.up * 2f;
            var rotation = Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(R(-9f,9f), R(0f,360f), R(-9f,9f));
            Put(fire, p + axis * .55f, flow, R(1.8f,2.6f), R(.20f,.34f), Orange, rotation);
            Put(fire, p + Vector3.up * .2f, flow, R(.9f,1.45f), R(.13f,.23f), Color.Lerp(Amber, Core, R(0f,.75f)), rotation);
        }

        private float R(float min, float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        private static void Put(ParticleSystem pool, Vector3 p, Vector3 v, float size, float life, Color color, Quaternion rotation)
        {
            if (!pool) return;
            pool.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size,
                startLifetime = life, startColor = color, rotation3D = rotation.eulerAngles }, 1);
        }

        internal void Clear()
        {
            if (smoke) smoke.Clear();
            if (fire) fire.Clear();
        }
        internal void Dispose()
        {
            Enabled = false;
            if (root) Object.Destroy(root);
            if (material) Object.Destroy(material);
            if (puffMesh) Object.Destroy(puffMesh);
            if (flameMesh) Object.Destroy(flameMesh);
            smoke = fire = null;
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
