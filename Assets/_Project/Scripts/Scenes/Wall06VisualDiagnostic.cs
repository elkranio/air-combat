using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Sandbox-only visual A/B. Never disable a terrain GameObject, MeshFilter,
    // RadarTerrainObstacle or modify a mesh/material asset.
    [DisallowMultipleComponent]
    public sealed class Wall06VisualDiagnostic : MonoBehaviour
    {
        [SerializeField] private MeshRenderer unified;
        [SerializeField] private MeshRenderer[] localBridges;
        [SerializeField] private MeshRenderer[] massifRenderers;

        private bool[] bridgeEnabled;
        private ShadowCastingMode[] casting;
        private Material[] originalMaterials, uniformMaterials;
        private bool ready, hideBridges, uniform, noCast;

        public void Configure(MeshRenderer body, MeshRenderer[] bridges, MeshRenderer[] casters)
        {
            unified = body; localBridges = bridges; massifRenderers = casters;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (!unified || localBridges == null || localBridges.Length != 3 ||
                massifRenderers == null || massifRenderers.Length != 28)
            { Debug.LogError("WALL06F: missing diagnostic bindings", this); enabled = false; return; }
            originalMaterials = unified.sharedMaterials;
            if (originalMaterials.Length != 4 || !originalMaterials[0])
            { Debug.LogError("WALL06F: expected four material slots", this); enabled = false; return; }
            for (int i = 0; i < originalMaterials.Length; i++)
                if (!originalMaterials[i]) { enabled = false; return; }
            bridgeEnabled = new bool[localBridges.Length];
            for (int i = 0; i < localBridges.Length; i++)
            {
                if (!localBridges[i]) { enabled = false; return; }
                bridgeEnabled[i] = localBridges[i].enabled;
            }
            casting = new ShadowCastingMode[massifRenderers.Length];
            for (int i = 0; i < massifRenderers.Length; i++)
            {
                if (!massifRenderers[i]) { enabled = false; return; }
                casting[i] = massifRenderers[i].shadowCastingMode;
            }
            uniformMaterials = new Material[originalMaterials.Length];
            for (int i = 0; i < uniformMaterials.Length; i++) uniformMaterials[i] = originalMaterials[0];
            hideBridges = uniform = noCast = false;
            ready = true;
            Debug.Log("WALL06F: F6 bridge visuals 03/04/05; F7 unified wall material; F8 massif shadow casting; F9 reset. Geometry and radar untouched.", this);
        }

        private void Update()
        {
            if (!ready) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f9Key.wasPressedThisFrame)
            {
                hideBridges = uniform = noCast = false;
                Apply(); return;
            }
            bool changed = false;
            if (keyboard.f6Key.wasPressedThisFrame) { hideBridges = !hideBridges; changed = true; }
            if (keyboard.f7Key.wasPressedThisFrame) { uniform = !uniform; changed = true; }
            if (keyboard.f8Key.wasPressedThisFrame) { noCast = !noCast; changed = true; }
            if (changed) Apply();
        }

        private void Apply()
        {
            for (int i = 0; i < localBridges.Length; i++)
                if (localBridges[i]) localBridges[i].enabled = !hideBridges && bridgeEnabled[i];
            if (unified) unified.sharedMaterials = uniform ? uniformMaterials : originalMaterials;
            for (int i = 0; i < massifRenderers.Length; i++)
                if (massifRenderers[i]) massifRenderers[i].shadowCastingMode = noCast ? ShadowCastingMode.Off : casting[i];
            Debug.Log($"WALL06F: bridges {(hideBridges ? "HIDDEN" : "original")}; material {(uniform ? "UNIFORM" : "original")}; shadows {(noCast ? "CAST OFF" : "original")}", this);
        }

        private void OnGUI()
        {
            if (!ready || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12, 66, 395, 91), "WALL06F / VISUAL DIAGNOSTIC");
            GUI.Label(new Rect(22, 86, 375, 22), "F6  Bridges 03/04/05: " + (hideBridges ? "HIDDEN" : "original"));
            GUI.Label(new Rect(22, 107, 375, 22), "F7  Mesa material: " + (uniform ? "UNIFORM" : "original"));
            GUI.Label(new Rect(22, 128, 375, 22), "F8  Cast shadows: " + (noCast ? "OFF" : "original") + "     F9 reset all");
        }

        private void OnDisable()
        {
            if (!ready) return;
            hideBridges = uniform = noCast = false;
            Apply(); ready = false;
        }
    }
}
