using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Both cold-launch projectiles create the same child renderers. Each
    // projectile still drives its own phases and appearance over time.
    internal readonly struct ColdLaunchRocketVisuals
    {
        internal readonly Transform Body;
        internal readonly LineRenderer Exhaust, Glow, EjectSmoke, NoseJet, TailJet;
        internal readonly TrailRenderer Trail;

        internal ColdLaunchRocketVisuals(Transform root, Material hull, Material effects)
        {
            var model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            model.name = "Rocket body";
            model.transform.SetParent(root, false);
            model.transform.localScale = new Vector3(1.1f, 2.6f, 1.1f);
            var collider = model.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            var renderer = model.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = hull;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Body = model.transform;

            Exhaust = MakeLine(root, "Motor core", effects, 1.1f);
            Glow = MakeLine(root, "Motor glow", effects, 2.3f);
            EjectSmoke = MakeLine(root, "Cold ejection smoke", effects, 3f);
            NoseJet = MakeLine(root, "Attitude jet / nose", effects, .65f);
            TailJet = MakeLine(root, "Attitude jet / tail", effects, .65f);

            var trailObject = new GameObject("Rocket smoke");
            trailObject.transform.SetParent(root, false);
            Trail = trailObject.AddComponent<TrailRenderer>();
            Trail.sharedMaterial = effects;
            Trail.time = .42f;
            Trail.minVertexDistance = 1f;
            Trail.startWidth = 1.8f;
            Trail.endWidth = .25f;
            Trail.startColor = new Color(.69f, .71f, .68f, .64f);
            Trail.endColor = new Color(.55f, .57f, .54f, 0f);
            Trail.shadowCastingMode = ShadowCastingMode.Off;
            Trail.receiveShadows = false;
            Trail.Clear();
            Trail.emitting = false;
        }

        private static LineRenderer MakeLine(Transform root, string label, Material material, float width)
        {
            var go = new GameObject(label);
            go.transform.SetParent(root, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
