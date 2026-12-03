# Mission04 river surface — WATER09

The existing `Mission04_BridgeOperation` scene uses the matte animated WATER09 on `M04 Water04`, plane Y-16, with authored diagonal riverbed and steep banks. Open the saved scene; old water installers and preset comparisons are retired. Preserve the existing environment transform, camera and water assets. [Material](../Assets/_Project/Art/Environment/Mission04_BridgeOperation/Water09.mat) · [shader](../Assets/_Project/Art/Environment/Mission04_BridgeOperation/M04River.shader).

World-space flow and short angular crests, muted shallows, broken shoreline foam, real main-light shadows. WATER09 reconstructs bed depth via inverse view-projection rather than a single camera-origin ray; this is important for the orthographic gameplay camera. The material exposes Bank foam opacity and Bank foam color. Unity 6000.6.10f1 / D3D12 checks used the actual 50-degree camera and Y78 cruise. Existing vendor assets remain untouched.

Accepted as good enough for mission construction. Next: floating-unit and bridge/train placeholders, gameplay balance first. Sinking, water splashes and additional water polish deferred. Historical comparisons and old installers remain available in Git.
