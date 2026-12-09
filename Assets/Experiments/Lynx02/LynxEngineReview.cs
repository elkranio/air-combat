using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using AirCombat;

namespace Lynx02Study
{
    // Flight review only. The actual Afterburner state, not keyboard intent,
    // drives presentation. No changes to the motor, tank, weapons or stock VFX.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(39)]
    public sealed class LynxEngineReview : MonoBehaviour
    {
        [SerializeField] private FlightController flight;
        [SerializeField] private Afterburner boost;
        [SerializeField] private AfterburnerVfx stock;
        [SerializeField] private JetChassis chassis;
        [SerializeField] private Material flameMaterial;
        [SerializeField] private MeshFilter[] modelSlots;

        private readonly Transform[] jets = new Transform[2];
        private readonly MeshFilter[] jetFilters = new MeshFilter[2];
        private readonly Mesh[] shapes = new Mesh[5];
        private readonly MeshRenderer[] jetRenderers = new MeshRenderer[2];
        private Material fluidMaterial;
        private Material nozzleTailMaterial, nozzleGlowMaterial;
        private Material cruiseTailMaterial, cruiseGlowMaterial, maneuverTailMaterial, maneuverGlowMaterial;
        private readonly MeshRenderer[] nozzleGlowRenderers = new MeshRenderer[2];
        private bool polishedCruise = true, polishedManeuver = true;
        private Mesh nozzleTailMesh, nozzleGlowMesh;
        private readonly Transform[] nozzleGlows = new Transform[2];
        private bool polished = true, ownsStock, ready, flying;
        private int boostStyle = 3; // ENGINE04 default; previous passes retained.
        private static readonly string[] BoostLabels = { "ENGINE01", "ENGINE02", "ENGINE03", "ENGINE04" };
        private int mode = -1;
        private float width, height, length, spread, kick, clock;
        private string status = "CRUISE";
        private AutocannonTracerStyle tracerStyle;
        private bool ownsTracerStyle;

#if UNITY_EDITOR
        public MeshFilter[] ModelSlots => modelSlots;
        public void Configure(FlightController controller, Afterburner resource,
            AfterburnerVfx legacy, JetChassis airframe, Material material, MeshFilter[] slots)
        {
            flight = controller; boost = resource; stock = legacy;
            chassis = airframe; flameMaterial = material; modelSlots = slots;
        }
#endif
        private void Awake()
        {
            if (!flight || !boost || !stock || !chassis || !chassis.EngineLeft || !chassis.EngineRight || !flameMaterial)
            {
                Debug.LogError("ENGINE01: incomplete flight review wiring; keeping stock effects.", this);
                enabled = false;
                return;
            }
            stock.UseLegacyForReview();
            // Five reusable meshes for two renderers; ENGINE03 deforms only on GPU.
            // In each case local -Z is the exhaust direction.
            shapes[0] = Build("Lynx cruise", new[] {0f, .20f, .63f, 1f},
                new[] {.72f, .93f, .58f, .015f}, new[] {
                C(.78f, .95f, 1f, 1f), C(.26f, .72f, 1f, .98f),
                C(.09f, .42f, .87f, .75f), C(.10f, .35f, .85f, 0f) });
            // Alternating wider/narrower rings create stylized shock cells,
            // not a long smooth cone. Hot core, amber body, tapered orange tail.
            shapes[1] = Build("Lynx boost", new[] {0f, .09f, .20f, .29f, .42f, .51f, .73f, 1f},
                new[] {.68f, .97f, .64f, .84f, .50f, .64f, .36f, .015f}, new[] {
                C(1f, .99f, .80f, 1f), C(1f, .81f, .30f, 1f),
                C(1f, .97f, .68f, 1f), C(1f, .67f, .18f, .99f),
                C(1f, .87f, .40f, 1f), C(1f, .46f, .08f, .94f),
                C(1f, .26f, .05f, .68f), C(1f, .16f, .04f, 0f) });
            // Deliberately short, broad, cool-white/cyan jets for powered S.
            shapes[2] = Build("Lynx maneuver", new[] {0f, .14f, .34f, .57f, 1f},
                new[] {.68f, .94f, .87f, .49f, .015f}, new[] {
                C(.91f, .99f, 1f, 1f), C(.48f, .94f, 1f, 1f),
                C(.22f, .74f, 1f, .98f), C(.14f, .48f, .96f, .80f),
                C(.09f, .31f, .85f, 0f) });
            shapes[3] = BuildRefinedBoost();
            shapes[4] = BuildFluidBoost();
            // Shader.Find is intentionally confined to this Editor flight study.
            // A stripped/unsupported shader falls back to the smooth vertex-color mesh.
            var fluidShader = Shader.Find("AirCombat/Experiments/LynxFluidExhaust");
            if (fluidShader && fluidShader.isSupported)
                fluidMaterial = new Material(fluidShader) { name = "ENGINE03 fluid exhaust" };
            else Debug.LogWarning("ENGINE03: fluid shader unavailable; using continuous vertex-color fallback.", this);
            var nozzleShader = Shader.Find("AirCombat/LynxNozzleRadiance");
            if (nozzleShader && nozzleShader.isSupported)
            {
                nozzleTailMaterial = new Material(nozzleShader) { name = "ENGINE04 gas" };
                nozzleGlowMaterial = new Material(nozzleShader) { name = "ENGINE04 nozzle glow" };
                nozzleGlowMaterial.SetFloat("_Glow", 1f);
                cruiseTailMaterial = MakeCoolMaterial(nozzleShader, "ENGINE05 cruise gas", 1f, false);
                cruiseGlowMaterial = MakeCoolMaterial(nozzleShader, "ENGINE05 cruise glow", 1f, true);
                maneuverTailMaterial = MakeCoolMaterial(nozzleShader, "ENGINE05 maneuver gas", 2f, false);
                maneuverGlowMaterial = MakeCoolMaterial(nozzleShader, "ENGINE05 maneuver glow", 2f, true);
                nozzleTailMesh = BuildRadianceStrip();
                nozzleGlowMesh = BuildRadianceGlow();
            }
            else Debug.LogWarning("ENGINE04: radiance shader unavailable; using ENGINE03 fallback.", this);
            for (int i = 0; i < jets.Length; i++)
            {
                var go = new GameObject("ENGINE01 / exhaust " + i, typeof(MeshFilter), typeof(MeshRenderer));
                jets[i] = go.transform;
                jets[i].SetParent(i == 0 ? chassis.EngineLeft : chassis.EngineRight, false);
                jetFilters[i] = go.GetComponent<MeshFilter>();
                jetFilters[i].sharedMesh = shapes[0];
                var renderer = go.GetComponent<MeshRenderer>();
                jetRenderers[i] = renderer;
                renderer.sharedMaterial = flameMaterial;
                if (fluidMaterial || nozzleTailMaterial)
                {
                    var props = new MaterialPropertyBlock();
                    props.SetFloat("_Phase", i * 2.17f);
                    renderer.SetPropertyBlock(props);
                }
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.SetActive(false);
                if (nozzleGlowMaterial)
                {
                    var glow = new GameObject("ENGINE04 / nozzle radiance " + i, typeof(MeshFilter), typeof(MeshRenderer));
                    nozzleGlows[i] = glow.transform;
                    nozzleGlows[i].SetParent(i == 0 ? chassis.EngineLeft : chassis.EngineRight, false);
                    // The luminous source sits at the mouth, independent of jet length/yaw.
                    nozzleGlows[i].localScale = Vector3.one * 1.95f;
                    glow.GetComponent<MeshFilter>().sharedMesh = nozzleGlowMesh;
                    var glowRenderer = glow.GetComponent<MeshRenderer>();
                    nozzleGlowRenderers[i] = glowRenderer;
                    glowRenderer.sharedMaterial = nozzleGlowMaterial;
                    glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
                    glowRenderer.receiveShadows = false;
                    var glowProps = new MaterialPropertyBlock();
                    glowProps.SetFloat("_Phase", i * 2.17f);
                    glowRenderer.SetPropertyBlock(glowProps);
                    glow.SetActive(false);
                }
            }
            // The marker is attached only to the reviewed player root, before firing.
            tracerStyle = flight.GetComponent<AutocannonTracerStyle>();
            if (!tracerStyle)
            {
                tracerStyle = flight.gameObject.AddComponent<AutocannonTracerStyle>();
                ownsTracerStyle = true;
            }
            tracerStyle.Variant = 3;
            tracerStyle.RadiantMuzzle = true;
            tracerStyle.MuzzleShader = Shader.Find("AirCombat/AutocannonMuzzleRadiance");
            ready = true;
        }

        private static Material MakeCoolMaterial(Shader shader, string label, float coolMode, bool glow)
        {
            var material = new Material(shader) { name = label };
            material.SetFloat("_CoolMode", coolMode);
            material.SetFloat("_Glow", glow ? 1f : 0f);
            return material;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame) polished = !polished;
            if (keyboard != null && keyboard.f7Key.wasPressedThisFrame) boostStyle = (boostStyle + BoostLabels.Length - 1) % BoostLabels.Length;
            if (keyboard != null && keyboard.f8Key.wasPressedThisFrame && tracerStyle)
                tracerStyle.Variant = (tracerStyle.Variant + 3) % 4;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame && tracerStyle)
                tracerStyle.RadiantMuzzle = !tracerStyle.RadiantMuzzle;
            if (keyboard != null && keyboard.f10Key.wasPressedThisFrame) polishedCruise = !polishedCruise;
            if (keyboard != null && keyboard.f11Key.wasPressedThisFrame) polishedManeuver = !polishedManeuver;
            // Scripted takeoff and landing/death retain the legacy path; don't
            // swallow the launch sequence's SetManeuverFlames requests.
            flying = flight && flight.isActiveAndEnabled && boost && boost.isActiveAndEnabled;
            if (!polished || !flying)
            {
                ReleaseStock();
                return;
            }
            if (stock.enabled) { stock.enabled = false; ownsStock = true; }
            int next = boost.IsManeuvering ? 2 : boost.IsActive ? 1 : 0;
            bool entering = mode < 0;
            if (next != mode)
            {
                mode = next;
                status = mode == 1 ? "BOOST" : mode == 2 ? "MANEUVER" : "CRUISE";
                kick = mode == 1 && !entering ? 1f : 0f;
            }
            bool refined = mode == 1 && boostStyle != 0;
            bool nozzle = mode == 1 && boostStyle == 3 && nozzleTailMaterial && nozzleGlowMaterial;
            bool fluid = mode == 1 && (boostStyle == 2 || (boostStyle == 3 && !nozzle));
            bool cruise = mode == 0 && polishedCruise && cruiseTailMaterial && cruiseGlowMaterial;
            bool maneuver = mode == 2 && polishedManeuver && maneuverTailMaterial && maneuverGlowMaterial;
            bool radiance = nozzle || cruise || maneuver;
            var shape = radiance ? nozzleTailMesh : shapes[fluid ? 4 : refined ? 3 : mode];
            var material = cruise ? cruiseTailMaterial : maneuver ? maneuverTailMaterial :
                nozzle ? nozzleTailMaterial : fluid && fluidMaterial ? fluidMaterial : flameMaterial;
            var glowMaterial = cruise ? cruiseGlowMaterial : maneuver ? maneuverGlowMaterial : nozzleGlowMaterial;
            float glowScale = cruise ? 1.05f : maneuver ? 1.65f : 1.95f;
            for (int i = 0; i < jets.Length; i++)
            {
                if (jetFilters[i].sharedMesh != shape) jetFilters[i].sharedMesh = shape;
                if (jetRenderers[i].sharedMaterial != material) jetRenderers[i].sharedMaterial = material;
                if (nozzleGlows[i])
                {
                    if (radiance)
                    {
                        if (nozzleGlowRenderers[i].sharedMaterial != glowMaterial)
                            nozzleGlowRenderers[i].sharedMaterial = glowMaterial;
                        Vector3 scale = Vector3.one * glowScale;
                        if (nozzleGlows[i].localScale != scale) nozzleGlows[i].localScale = scale;
                    }
                    if (nozzleGlows[i].gameObject.activeSelf != radiance)
                        nozzleGlows[i].gameObject.SetActive(radiance);
                }
            }
            float dt = Time.deltaTime;
            clock = Mathf.Repeat(clock + dt, 60f);
            kick = Mathf.MoveTowards(kick, 0f, dt * 5.5f);
            float targetWidth = cruise ? .43f : maneuver ? .83f : mode == 1 ? (refined ? .77f : .67f) : mode == 2 ? .70f : .48f;
            float targetHeight = cruise ? .27f : maneuver ? .48f : mode == 1 ? (refined ? .50f : .44f) : mode == 2 ? .44f : .27f;
            float targetLength = cruise ? 1.35f : maneuver ? 3.8f : mode == 1 ? (nozzle ? 6.7f : refined ? 7.38f : 8.2f) : mode == 2 ? 4.1f : 1.65f;
            float targetSpread = mode == 2 ? 40f : 0f;
            // Quick ignition and smooth contraction, with a brief expansion
            // at W onset. The actual state switches the color/shape immediately.
            float blend = entering ? 1f : 1f - Mathf.Exp(-dt * (mode == 0 ? 28f : 20f));
            width = Mathf.Lerp(width, targetWidth, blend);
            height = Mathf.Lerp(height, targetHeight, blend);
            length = Mathf.Lerp(length, targetLength, blend);
            spread = Mathf.Lerp(spread, targetSpread, blend);
            // Returning to cruise should not look like power remains available.
            if (mode == 0) length = Mathf.Min(length, cruise ? 1.8f : 2.4f);
            else if (mode == 2) length = Mathf.Min(length, maneuver ? 4.5f : 5f);
            for (int i = 0; i < jets.Length; i++)
            {
                float phase = clock * (mode == 1 ? 43f : mode == 2 ? 36f : 23f) + i * 1.31f;
                float flutter = mode == 0 ? .045f : .09f;
                // Refined W holds its nozzle footprint steadier while the tail pulses.
                float w = 1f + (radiance ? 0f : refined ? .035f : flutter) * Mathf.Sin(phase);
                float l = 1f + (cruise ? .025f : maneuver ? .045f : nozzle ? .018f : fluid ? .055f : refined ? .13f : flutter) * Mathf.Sin(phase * (fluid || radiance ? .63f : 1.29f) + .7f) + (nozzle ? .035f : refined ? .09f : .13f) * kick;
                // Equal directions, small independent fluctuations; S jets
                // diverge outwards as in the original powered-turn feedback.
                jets[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * spread, 0f);
                jets[i].localScale = new Vector3(width * w, height * w, length * l);
                if (!jets[i].gameObject.activeSelf) jets[i].gameObject.SetActive(true);
            }
        }

        private void ReleaseStock()
        {
            for (int i = 0; i < jets.Length; i++)
            {
                if (jets[i] && jets[i].gameObject.activeSelf) jets[i].gameObject.SetActive(false);
                if (nozzleGlows[i] && nozzleGlows[i].gameObject.activeSelf) nozzleGlows[i].gameObject.SetActive(false);
            }
            if (ownsStock && stock) stock.enabled = true;
            ownsStock = false;
            mode = -1;
            kick = 0f;
        }
        private void OnDisable() => ReleaseStock();
        private void OnDestroy()
        {
            for (int i = 0; i < jets.Length; i++) if (jets[i]) Destroy(jets[i].gameObject);
            for (int i = 0; i < shapes.Length; i++) if (shapes[i]) Destroy(shapes[i]);
            if (fluidMaterial) Destroy(fluidMaterial);
            foreach (var glow in nozzleGlows) if (glow) Destroy(glow.gameObject);
            if (nozzleTailMesh) Destroy(nozzleTailMesh);
            if (nozzleGlowMesh) Destroy(nozzleGlowMesh);
            if (nozzleTailMaterial) Destroy(nozzleTailMaterial);
            if (nozzleGlowMaterial) Destroy(nozzleGlowMaterial);
            if (cruiseTailMaterial) Destroy(cruiseTailMaterial);
            if (cruiseGlowMaterial) Destroy(cruiseGlowMaterial);
            if (maneuverTailMaterial) Destroy(maneuverTailMaterial);
            if (maneuverGlowMaterial) Destroy(maneuverGlowMaterial);
            if (ownsTracerStyle && tracerStyle) Destroy(tracerStyle);
        }

        private void OnGUI()
        {
            if (!ready || !flying) return;
            float w = Mathf.Min(980f, Screen.width - 20f);
            GUI.Box(new Rect((Screen.width - w) * .5f, 10f, w, 60f),
                "LYNX / L5 + A2   |   ENGINE04\nF6: " + (polished ? "NEW / " + status : "STOCK EFFECTS") +
                "   |   F7 W: " + BoostLabels[boostStyle] + ((boostStyle == 2 && !fluidMaterial || boostStyle == 3 && !nozzleTailMaterial) ? " (fallback)" : "") +
                "   |   F8 AC: " + (tracerStyle && tracerStyle.HotTip ? "TRACER03" :
                    tracerStyle && tracerStyle.Radiant ? "TRACER02" :
                    tracerStyle && tracerStyle.Slim ? "TRACER01" : "STOCK") +
                "   |   F9 MUZZLE: " + (tracerStyle && tracerStyle.RadiantMuzzle ? "01" : "STOCK") +
                "\nF10 CRUISE: " + (polishedCruise ? (cruiseTailMaterial ? "05" : "fallback") : "01") +
                "   |   F11 S: " + (polishedManeuver ? (maneuverTailMaterial ? "05" : "fallback") : "01"));
        }

        // The unlit stock material blends vertex color with no depth writes.
        // Draw the orange envelope first, then the narrow shock-cell core in
        // the SAME mesh/submesh. Both are radial, so the look survives yaw/bank.
        private static Mesh BuildRefinedBoost()
        {
            var envelope = Build("W envelope", new[] {0f, .08f, .20f, .32f, .45f, .58f, .76f, 1f},
                new[] {.68f, .98f, .78f, .90f, .61f, .69f, .38f, .015f}, new[] {
                C(1f, .40f, .045f, 1f), C(1f, .48f, .035f, 1f),
                C(1f, .26f, .012f, 1f), C(1f, .36f, .018f, 1f),
                C(1f, .21f, .008f, .98f), C(1f, .27f, .012f, .95f),
                C(1f, .12f, .005f, .72f), C(1f, .075f, .005f, 0f) });
            // Three discrete tapered luminous cells. Keep the white area small,
            // with a gold edge and orange visible between the cells.
            var core = Build("W shock cells", new[] {0f, .07f, .17f, .25f, .34f, .43f, .51f, .60f, .70f, .79f},
                new[] {.36f, .42f, .065f, .37f, .065f, .31f, .055f, .23f, .045f, .012f}, new[] {
                C(1f, .95f, .72f, 1f), C(1f, .88f, .44f, 1f),
                C(1f, .42f, .04f, .24f), C(1f, .83f, .27f, 1f),
                C(1f, .38f, .025f, .18f), C(1f, .76f, .18f, .98f),
                C(1f, .30f, .012f, .15f), C(1f, .62f, .09f, .88f),
                C(1f, .24f, .008f, .12f), C(1f, .16f, .005f, 0f) });
            var result = new Mesh { name = "Lynx boost refined" };
            result.CombineMeshes(new[] {
                new CombineInstance { mesh = envelope, transform = Matrix4x4.identity },
                new CombineInstance { mesh = core, transform = Matrix4x4.identity }
            }, true, false);
            result.RecalculateBounds();
            Destroy(envelope);
            Destroy(core);
            return result;
        }

        // One uninterrupted envelope, no periodic changes to ring widths/colors.
        // The fallback is also continuous if the review shader cannot be found.
        private static Mesh BuildFluidBoost()
        {
            return Build("W fluid envelope", new[] {0f, .07f, .14f, .23f, .34f, .45f, .56f, .67f, .78f, .90f, 1f},
                new[] {.68f, .87f, .98f, .97f, .91f, .81f, .69f, .56f, .42f, .24f, .015f}, new[] {
                C(1f, .65f, .23f, 1f), C(1f, .57f, .15f, 1f), C(1f, .51f, .11f, 1f),
                C(1f, .44f, .075f, 1f), C(1f, .37f, .052f, .99f), C(1f, .30f, .035f, .96f),
                C(1f, .24f, .023f, .90f), C(1f, .18f, .014f, .79f), C(1f, .13f, .009f, .59f),
                C(1f, .095f, .006f, .28f), C(1f, .07f, .004f, 0f) }, 12);
        }

        // Static strip, expanded toward the camera around the actual exhaust axis
        // in the shader. No hard cone surface or front/back alpha accumulation.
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

        private static Color C(float r, float g, float b, float a) => new Color(r,g,b,a);
        private static Mesh Build(string name, float[] z, float[] radius, Color[] colors, int sides = 8)
        {
            var verts = new Vector3[z.Length * sides];
            var tint = new Color[verts.Length];
            var indices = new int[(z.Length - 1) * sides * 6];
            for (int r = 0; r < z.Length; r++)
            for (int i = 0; i < sides; i++)
            {
                float a = i * (2f * Mathf.PI / sides);
                int p = r * sides + i;
                verts[p] = new Vector3(Mathf.Cos(a)*radius[r], Mathf.Sin(a)*radius[r], -z[r]);
                tint[p] = colors[r];
                if (r == z.Length - 1) continue;
                int n = r * sides + (i + 1) % sides;
                int t = p * 6;
                indices[t] = p; indices[t+1] = n; indices[t+2] = p+sides;
                indices[t+3] = n; indices[t+4] = n+sides; indices[t+5] = p+sides;
            }
            var mesh = new Mesh { name = name, vertices = verts, colors = tint, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
