using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Opt-in flight review only. Four reusable quads; no per-shot objects,
    // dynamic lights, physics or particle system. Gas drifts in world space.
    [DisallowMultipleComponent]
    public sealed class AutocannonMuzzleReviewFx : MonoBehaviour
    {
        private const float FlashLifetime = .065f;
        private const float GasLifetime = .16f;
        private static readonly int AgeId = Shader.PropertyToID("_Age");
        private static readonly int GasId = Shader.PropertyToID("_Gas");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static readonly int ExtentId = Shader.PropertyToID("_Extent");

        private sealed class Slot
        {
            public Transform visual, socket;
            public MeshRenderer renderer;
            public Vector3 origin, velocity, axis;
            public float start, seed;
            public bool active;
        }
        private readonly Slot[] flashes = new Slot[2];
        private readonly Slot[] gases = new Slot[2];
        private readonly bool[] replaces = new bool[2];
        private Material material;
        private Mesh quad;
        private MaterialPropertyBlock block;
        private Transform owner;
        private FlightController flight;

        public void Initialize(Shader shader, Transform aircraft)
        {
            if (material != null) return;
            owner = aircraft;
            flight = owner != null ? owner.GetComponent<FlightController>() : null;
            material = new Material(shader) { name = "MUZZLE01 / flash and gas" };
            block = new MaterialPropertyBlock();
            quad = new Mesh { name = "MUZZLE01 / shared quad" };
            quad.vertices = new[] { new Vector3(-1,-1,0), new Vector3(1,-1,0),
                new Vector3(1,1,0), new Vector3(-1,1,0) };
            quad.triangles = new[] { 0,1,2,0,2,3 };
            // Vertex shader expands in camera space. Conservative local bounds.
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 12f);
            for (int i = 0; i < 2; i++)
            {
                flashes[i] = CreateSlot("MUZZLE01 / flash " + i);
                gases[i] = CreateSlot("MUZZLE01 / gas " + i);
            }
        }

        private Slot CreateSlot(string label)
        {
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return new Slot { visual = go.transform, renderer = renderer };
        }

        public bool ReplacesStock(int barrel) => replaces[barrel];
        public void UseStock(int barrel)
        {
            replaces[barrel] = false;
            Hide(flashes[barrel]);
        }

        public bool PlayShot(int barrel, Transform socket, Vector3 muzzle,
            Vector3 direction, int firedCount)
        {
            if (!isActiveAndEnabled || !material || socket == null) return false;
            float now = Time.time;
            float seed = (firedCount % 17) * .73f + barrel * 1.37f;
            var flash = flashes[barrel];
            flash.socket = socket;
            flash.axis = direction;
            flash.origin = muzzle;
            flash.start = now;
            flash.seed = seed;
            flash.active = true;
            var gas = gases[barrel];
            gas.origin = muzzle + direction * .65f;
            gas.axis = direction;
            // Some inherited airframe velocity; the puff still falls behind it.
            gas.velocity = direction * (8f + (flight != null ? flight.CurrentSpeed * .65f : 0f));
            gas.start = now;
            gas.seed = seed;
            gas.active = true;
            replaces[barrel] = true;
            Draw(flash, false, 0f, .0f);
            Draw(gas, true, 0f, .0f);
            return true;
        }

        private void LateUpdate()
        {
            if (!material) return;
            float now = Time.time;
            for (int i = 0; i < 2; i++)
            {
                Tick(flashes[i], false, now, FlashLifetime);
                Tick(gases[i], true, now, GasLifetime);
            }
        }

        private void Tick(Slot slot, bool gas, float now, float lifetime)
        {
            if (slot == null || !slot.active) return;
            float elapsed = Mathf.Max(0f, now - slot.start);
            if (elapsed >= lifetime || (!gas && slot.socket == null)) { Hide(slot); return; }
            Draw(slot, gas, elapsed / lifetime, elapsed);
        }

        private void Draw(Slot slot, bool gas, float age, float elapsed)
        {
            Vector3 axis = gas || owner == null ? slot.axis : owner.forward;
            Vector3 center = gas ? slot.origin + slot.velocity * elapsed : slot.socket.position + axis * .55f;
            slot.visual.SetPositionAndRotation(center, Quaternion.LookRotation(axis, Vector3.up));
            block.Clear();
            block.SetFloat(AgeId, age);
            block.SetFloat(GasId, gas ? 1f : 0f);
            block.SetFloat(SeedId, slot.seed);
            block.SetVector(ExtentId, gas
                ? new Vector4(Mathf.Lerp(.95f, 2.45f, age), Mathf.Lerp(.70f, 1.75f, age), 0f, 0f)
                : new Vector4(2.15f, 1.55f, 0f, 0f));
            slot.renderer.SetPropertyBlock(block);
            slot.renderer.enabled = true;
        }

        private static void Hide(Slot slot)
        {
            if (slot == null) return;
            slot.active = false;
            if (slot.renderer != null) slot.renderer.enabled = false;
        }
        private void OnDisable()
        {
            for (int i = 0; i < 2; i++) { Hide(flashes[i]); Hide(gases[i]); }
        }
        private void OnDestroy()
        {
            for (int i = 0; i < 2; i++)
            {
                if (flashes[i]?.visual != null) Destroy(flashes[i].visual.gameObject);
                if (gases[i]?.visual != null) Destroy(gases[i].visual.gameObject);
            }
            if (material != null) Destroy(material);
            if (quad != null) Destroy(quad);
        }
    }
}
