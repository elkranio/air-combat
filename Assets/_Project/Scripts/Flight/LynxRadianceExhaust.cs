using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Accepted ENGINE04/05 profile. Presentation only, owned by AfterburnerVfx.
    // One instance per opted-in player chassis; no keyboard, GUI or experiment refs.
    internal sealed class LynxRadianceExhaust
    {
        private readonly Mesh tailMesh, glowMesh;
        private readonly Material[] tails = new Material[3], glows = new Material[3];
        private readonly MeshRenderer[] tailRenderers = new MeshRenderer[2], glowRenderers = new MeshRenderer[2];
        private readonly Transform[] jets = new Transform[2], sources = new Transform[2];
        private int mode = -1;
        private float width, height, length, spread, kick, clock;
        private const float BoostRiseSeconds = .240f;
        private const float ManeuverRiseSeconds = .140f;
        private const float MinimumJetLength = .05f;
        private float riseStart, riseElapsed;
        private float coastDuration, coastStartWidth, coastStartHeight, coastStartSpread;
        private float coastStartGlow, coastStartCool, glowScale;
        private static readonly int CoolModeId = Shader.PropertyToID("_CoolMode");

        public LynxRadianceExhaust(Shader shader, JetChassis chassis)
        {
            tailMesh = BuildRadianceStrip();
            glowMesh = BuildRadianceGlow();
            // Modes match the reviewed shader: cruise=1, W=0, maneuver=2.
            for (int i = 0; i < 3; i++)
            {
                float cool = i == 0 ? 1f : i == 2 ? 2f : 0f;
                tails[i] = MakeMaterial(shader, cool, false);
                glows[i] = MakeMaterial(shader, cool, true);
            }
            for (int i = 0; i < 2; i++)
            {
                var socket = i == 0 ? chassis.EngineLeft : chassis.EngineRight;
                tailRenderers[i] = Create(socket, tailMesh, "Lynx exhaust / gas", i);
                glowRenderers[i] = Create(socket, glowMesh, "Lynx exhaust / nozzle", i);
                jets[i] = tailRenderers[i].transform;
                sources[i] = glowRenderers[i].transform;
            }
        }

        private static Material MakeMaterial(Shader shader, float cool, bool glow)
        {
            var material = new Material(shader) { name = "Lynx exhaust / " + cool + (glow ? " glow" : " gas") };
            material.SetFloat("_CoolMode", cool);
            material.SetFloat("_Glow", glow ? 1f : 0f);
            return material;
        }

        private static MeshRenderer Create(Transform socket, Mesh mesh, string name, int index)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(socket, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetFloat("_Phase", index * 2.17f);
            renderer.SetPropertyBlock(block);
            go.SetActive(false);
            return renderer;
        }

        public void Tick(int next, float dt)
        {
            if (next < 0) { Hide(); return; }
            bool entering = mode < 0;
            if (next != mode)
            {
                int previous = mode;
                mode = next;
                // A powered-to-cruise transition starts at the displayed geometry,
                // including a short tap released halfway through ignition.
                coastDuration = mode == 0 && previous > 0
                    ? (previous == 1 ? BoostRiseSeconds : ManeuverRiseSeconds) : 0f;
                coastStartWidth = width;
                coastStartHeight = height;
                coastStartSpread = spread;
                coastStartGlow = glowScale;
                coastStartCool = previous == 2 ? 2f : 0f;
                // The nozzle lights immediately. Start the gas column at its
                // currently displayed nominal length, or a tiny positive length
                // from cold (the shader needs a nonzero exhaust axis).
                if (entering) length = MinimumJetLength;
                if (mode == 2) length = Mathf.Min(length, 4.5f);
                riseStart = length;
                riseElapsed = 0f;
                kick = mode == 1 && !entering ? 1f : 0f;
                if (coastDuration <= 0f)
                    glowScale = mode == 0 ? 1.05f : mode == 2 ? 1.65f : 1.95f;
                if (mode == 0) SetCruiseColor(coastDuration > 0f ? coastStartCool : 1f);
                for (int i = 0; i < 2; i++)
                {
                    tailRenderers[i].sharedMaterial = tails[mode];
                    glowRenderers[i].sharedMaterial = glows[mode];
                }
            }
            // Accepted nominal sizes from ENGINE04/05. Powered jets now
            // have a finite, frame-rate-independent ignition ramp.
            clock = Mathf.Repeat(clock + dt, 60f);
            kick = Mathf.MoveTowards(kick, 0f, dt * 5.5f);
            float targetWidth = mode == 0 ? .43f : mode == 2 ? .83f : .77f;
            float targetHeight = mode == 0 ? .27f : mode == 2 ? .48f : .50f;
            float targetLength = mode == 0 ? 1.35f : mode == 2 ? 3.8f : 6.7f;
            float targetSpread = mode == 2 ? 40f : 0f;
            float blend = entering ? 1f : 1f - Mathf.Exp(-dt * (mode == 0 ? 28f : 20f));
            if (coastDuration > 0f)
            {
                // Same finite smoothstep as ignition, but back to the accepted
                // cruise profile. Do not clamp a long powered tail on release.
                float t = Mathf.Clamp01(riseElapsed / coastDuration);
                float eased = t * t * (3f - 2f * t);
                length = Mathf.Lerp(riseStart, targetLength, eased);
                width = Mathf.Lerp(coastStartWidth, targetWidth, eased);
                height = Mathf.Lerp(coastStartHeight, targetHeight, eased);
                spread = Mathf.Lerp(coastStartSpread, targetSpread, eased);
                glowScale = Mathf.Lerp(coastStartGlow, 1.05f, eased);
                SetCruiseColor(Mathf.Lerp(coastStartCool, 1f, eased));
                riseElapsed = Mathf.Min(coastDuration, riseElapsed + Mathf.Max(0f, dt));
                if (t >= 1f) coastDuration = 0f;
            }
            else
            {
                width = Mathf.Lerp(width, targetWidth, blend);
                height = Mathf.Lerp(height, targetHeight, blend);
                if (mode == 0)
                {
                    length = Mathf.Min(Mathf.Lerp(length, targetLength, blend), 1.8f);
                }
                else
                {
                    float duration = mode == 1 ? BoostRiseSeconds : ManeuverRiseSeconds;
                    float t = Mathf.Clamp01(riseElapsed / duration);
                    float eased = t * t * (3f - 2f * t);
                    length = Mathf.Lerp(riseStart, targetLength, eased);
                    // Draw the first ignition frame at the starting length, even
                    // after a long frame. Subsequent frames use scaled game time.
                    riseElapsed = Mathf.Min(duration, riseElapsed + Mathf.Max(0f, dt));
                }
                spread = Mathf.Lerp(spread, targetSpread, blend);
                if (mode == 2) length = Mathf.Min(length, 4.5f);
            }
            for (int i = 0; i < 2; i++)
            {
                float phase = clock * (mode == 1 ? 43f : mode == 2 ? 36f : 23f) + i * 1.31f;
                float l = 1f + (mode == 0 ? .025f : mode == 2 ? .045f : .018f) *
                    Mathf.Sin(phase * .63f + .7f) + (mode == 1 ? .035f : .13f) * kick;
                jets[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * spread, 0f);
                jets[i].localScale = new Vector3(width, height, length * l);
                sources[i].localScale = Vector3.one * glowScale;
                if (!jets[i].gameObject.activeSelf) jets[i].gameObject.SetActive(true);
                if (!sources[i].gameObject.activeSelf) sources[i].gameObject.SetActive(true);
            }
        }

        // The cruise materials are private to this exhaust, never shared assets.
        // Their shader supports continuous warm -> cruise -> maneuver color.
        private void SetCruiseColor(float cool)
        {
            tails[0].SetFloat(CoolModeId, cool);
            glows[0].SetFloat(CoolModeId, cool);
        }

        public void Hide()
        {
            if (mode < 0) return;
            for (int i = 0; i < 2; i++)
            {
                if (jets[i]) jets[i].gameObject.SetActive(false);
                if (sources[i]) sources[i].gameObject.SetActive(false);
            }
            mode = -1;
            length = riseStart = riseElapsed = coastDuration = 0f;
            kick = 0f;
        }

        public void Dispose()
        {
            Hide();
            for (int i = 0; i < 2; i++)
            {
                if (jets[i]) Object.Destroy(jets[i].gameObject);
                if (sources[i]) Object.Destroy(sources[i].gameObject);
            }
            foreach (var m in tails) if (m) Object.Destroy(m);
            foreach (var m in glows) if (m) Object.Destroy(m);
            if (tailMesh) Object.Destroy(tailMesh);
            if (glowMesh) Object.Destroy(glowMesh);
        }

        private static Mesh BuildRadianceStrip()
        {
            const int segments = 12;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                vertices[i * 2] = new Vector3(-1f, 0f, -t);
                vertices[i * 2 + 1] = new Vector3(1f, 0f, -t);
                if (i == segments) continue;
                int p = i * 2, k = i * 6;
                triangles[k] = p; triangles[k+1] = p+1; triangles[k+2] = p+2;
                triangles[k+3] = p+1; triangles[k+4] = p+3; triangles[k+5] = p+2;
            }
            var mesh = new Mesh { name = "ENGINE04 gas strip", vertices = vertices, triangles = triangles };
            // Include the camera-facing expansion and downstream distortion in culling bounds.
            mesh.bounds = new Bounds(new Vector3(0f, 0f, -.5f), new Vector3(4f, 6f, 1.5f));
            return mesh;
        }

        private static Mesh BuildRadianceGlow()
        {
            var mesh = new Mesh { name = "ENGINE04 nozzle glow", vertices = new[] {
                new Vector3(-1f,-1f,0f), new Vector3(1f,-1f,0f),
                new Vector3(-1f,1f,0f), new Vector3(1f,1f,0f) },
                triangles = new[] {0,1,2,1,3,2} };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
            return mesh;
        }

    }
}
