using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Encounter-owned visual arcade rounds; independent of AC01, Warden and Viper.
    // A round has no homing and survives its source aircraft until expiry/hit/reset.
    internal sealed class JackalGun
    {
        private sealed class Round
        {
            public LineRenderer line, core;
            public Vector3 point, direction;
            public float remaining, distance;
        }
        private readonly Transform owner;
        private readonly JackalCombatSettings settings;
        private readonly List<Round> rounds = new List<Round>();
        private Material material, coreMaterial;
        // Raise the narrower visual layer slightly to prevent coplanar depth fighting.
        private static readonly Vector3 CoreLift = Vector3.up * .045f;
        private System.Random random = new System.Random(611);
        internal int Fired { get; private set; }
        internal int Hits { get; private set; }
        internal int Live => rounds.Count;
        internal Material Material => material;

        internal JackalGun(Transform owner, JackalCombatSettings settings)
        { this.owner = owner; this.settings = settings; }

        internal bool Initialize()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader || !shader.isSupported) return false;
            material = new Material(shader) { name = "Jackal arcade tracer (runtime)" };
            material.SetColor("_BaseColor", new Color(1f, .22f, .12f, 1f));
            coreMaterial = new Material(shader) { name = "Jackal tracer core (runtime)" };
            // HDR hot core: near-white at the center, with the original red outer rim.
            coreMaterial.SetColor("_BaseColor", new Color(2.4f, 1.8f, 1.05f, 1f));
            random = new System.Random(611); Fired = Hits = 0;
            return true;
        }

        internal void Fire(Vector3 muzzle, Vector3 forward)
        {
            if (!material) return;
            float offset = (float)(random.NextDouble() * 2.0 - 1.0) * settings.spread;
            var direction = Quaternion.Euler(0f, offset, 0f) * forward;
            var go = new GameObject("Jackal / arcade round", typeof(LineRenderer));
            go.transform.SetParent(owner, false);
            var line = go.GetComponent<LineRenderer>();
            line.sharedMaterial = material; line.useWorldSpace = true; line.positionCount = 2;
            line.startWidth = line.endWidth = Mathf.Max(.05f, settings.tracerWidth);
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.SetPosition(0, muzzle); line.SetPosition(1, muzzle);
            var coreObject = new GameObject("Jackal / tracer core", typeof(LineRenderer));
            coreObject.transform.SetParent(go.transform, false);
            var core = coreObject.GetComponent<LineRenderer>();
            core.sharedMaterial = coreMaterial; core.useWorldSpace = true; core.positionCount = 2;
            core.startWidth = core.endWidth = line.startWidth * .52f;
            core.alignment = LineAlignment.View;
            core.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            core.receiveShadows = false;
            core.SetPosition(0, muzzle + CoreLift); core.SetPosition(1, muzzle + CoreLift);
            rounds.Add(new Round { line = line, core = core, point = muzzle, direction = direction.normalized,
                remaining = Mathf.Max(.1f, settings.roundLife) });
            Fired++;
        }

        internal void Tick(float dt, PlayerHitPoints player)
        {
            var box = player ? player.GetComponent<BoxCollider>() : null;
            for (int i = rounds.Count - 1; i >= 0; i--)
            {
                var r = rounds[i];
                float step = Mathf.Min(dt, r.remaining);
                float distance = Mathf.Max(1f, settings.roundSpeed) * step;
                Vector3 end = r.point + r.direction * distance;
                bool hit = false; Vector3 hitPoint = end; float hitDistance = float.PositiveInfinity;
                if (player && player.IsAlive && box && box.enabled)
                {
                    if ((box.ClosestPoint(r.point) - r.point).sqrMagnitude < .000001f)
                    { hit = true; hitPoint = r.point; hitDistance = 0f; }
                    else if (box.Raycast(new Ray(r.point, r.direction), out var info, distance))
                    { hit = true; hitPoint = info.point; hitDistance = info.distance; }
                }
                if (RadarTerrainObstacle.TryProjectileHit(owner.gameObject.scene, r.point, end,
                    out float rockAt, out _) && rockAt * distance <= hitDistance)
                { Remove(i); continue; }
                if (hit)
                {
                    player.ApplyDamage(hitPoint, Mathf.Max(1, settings.roundDamage)); Hits++;
                    Remove(i); continue;
                }
                r.point = end; r.distance += distance; r.remaining -= step;
                if (r.remaining <= 0f) { Remove(i); continue; }
                Vector3 tail = end - r.direction * Mathf.Min(r.distance, settings.tracerLength);
                r.line.SetPosition(0, tail);
                r.line.SetPosition(1, end);
                r.core.SetPosition(0, tail + CoreLift);
                r.core.SetPosition(1, end + CoreLift);
            }
        }

        private void Remove(int i)
        {
            var line = rounds[i].line;
            if (line) { line.gameObject.SetActive(false); Object.Destroy(line.gameObject); }
            rounds.RemoveAt(i);
        }
        internal void Clear()
        {
            for (int i = rounds.Count - 1; i >= 0; i--) Remove(i);
            if (material) Object.Destroy(material);
            if (coreMaterial) Object.Destroy(coreMaterial);
            material = coreMaterial = null;
        }
    }
}
