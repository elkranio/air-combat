using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Game-only damage wrapper. Wrecks keep their authored mesh, not a new physics actor.
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class M04TankTarget : DamageableTarget
    {
        private sealed class Paint
        {
            internal Renderer renderer;
            internal int slot;
            internal Color color;
            internal MaterialPropertyBlock original;
        }
        private readonly List<Paint> paints = new List<Paint>();
        private BoxCollider hitbox;
        private CombatHitFeedback feedback;
        private Bounds visualLocal;
        private bool bound, escaped;
        private int hp;
        private float smokeDebt, cloudDebt, fireDebt;
        public bool IsDestroyed => bound && hp == 0;
        public bool IsAlive => bound && hp > 0 && !escaped && isActiveAndEnabled;
        public override CombatTargetDomain Domain => CombatTargetDomain.Ground;

        internal bool Bind(CombatHitFeedback effects)
        {
            if (bound || !effects) return false;
            feedback = effects;
            var filters = GetComponentsInChildren<MeshFilter>(true);
            bool first = true;
            foreach (var filter in filters)
            {
                if (!filter.sharedMesh) continue;
                Bounds b = filter.sharedMesh.bounds;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 p = transform.InverseTransformPoint(filter.transform.TransformPoint(
                        b.center + Vector3.Scale(b.extents, new Vector3(x,y,z))));
                    if (first) { visualLocal = new Bounds(p, Vector3.zero); first = false; }
                    else visualLocal.Encapsulate(p);
                }
            }
            if (first) return false;
            hitbox = GetComponent<BoxCollider>();
            hitbox.center = visualLocal.center;
            hitbox.size = visualLocal.size + Vector3.one * .25f;
            hitbox.isTrigger = false;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material || !material.HasProperty("_BaseColor")) continue;
                    var original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original, i);
                    paints.Add(new Paint { renderer = renderer, slot = i,
                        color = material.GetColor("_BaseColor"), original = original });
                }
            }
            bound = true;
            ResetTarget();
            return true;
        }

        // Collider.bounds becomes empty after disabling the hitbox. Keep actual
        // visual bounds available for the off-map exit animation instead.
        internal Bounds WorldVisualBounds()
        {
            var bounds = new Bounds(transform.TransformPoint(visualLocal.center), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
                bounds.Encapsulate(transform.TransformPoint(visualLocal.center +
                    Vector3.Scale(visualLocal.extents, new Vector3(x,y,z))));
            return bounds;
        }

        internal void ResetTarget()
        {
            hp = 3; escaped = false;
            smokeDebt = cloudDebt = fireDebt = 0f;
            foreach (var p in paints)
                if (p.renderer) p.renderer.SetPropertyBlock(p.original.isEmpty ? null : p.original, p.slot);
            hitbox.enabled = true;
        }

        internal void Escape()
        {
            escaped = true;
            hitbox.enabled = false;
        }

        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!IsAlive || damage <= 0) return false;
            hp = Mathf.Max(0, hp - damage);
            if (hp > 0) { feedback.EmitInterceptionBurst(point, transform.forward); return true; }
            hitbox.enabled = false;
            foreach (var p in paints)
            {
                if (!p.renderer) continue;
                var block = new MaterialPropertyBlock();
                p.renderer.GetPropertyBlock(block, p.slot);
                var c = p.color;
                block.SetColor("_BaseColor", new Color(c.r*.27f, c.g*.26f, c.b*.25f, c.a));
                p.renderer.SetPropertyBlock(block, p.slot);
            }
            feedback.EmitInterceptionBurst(point, transform.forward);
            return true;
        }

        internal void TickWreck(float dt)
        {
            if (!IsDestroyed || dt <= 0f) return;
            // Single stylized fire focus on the stopped model, using the existing FX pool.
            Vector3 point = transform.TransformPoint(new Vector3(visualLocal.center.x,
                visualLocal.max.y * .72f, visualLocal.center.z - .75f));
            feedback.EmitStationWreck(point, dt, ref smokeDebt, ref cloudDebt, ref fireDebt);
        }
    }
}
