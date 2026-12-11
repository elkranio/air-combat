using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only. Exactly one real obstacle is active at a time. Each mesh
    // has an editor-baked radar snapshot, registered again on every switch.
    public sealed class Ridge04Comparison : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Variant
        {
            public GameObject root;
            public MeshRenderer renderer;
            public Material[] baseMaterials;
            public Vector2[] edges, fill;
            public bool radarOnly;
        }
        [SerializeField] private Variant[] variants;
        [SerializeField] private Material[] stone, transition;
        [SerializeField] private MissionCheats cheats;
        private int current, palette;
        private bool snow = true, started;
        private string note = "";
        public void Configure(Variant[] shapes, Material[] rocks, Material[] greens, MissionCheats reviewCheats)
        {
            variants=shapes;stone=rocks;transition=greens;cheats=reviewCheats;
        }
        private void Start()
        {
            started=true;
            Select(0);
        }
        private void Select(int index)
        {
            TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
            for(int i=0;i<variants.Length;i++) if(i!=index) variants[i].root.SetActive(false);
            current=index;var v=variants[current];v.root.SetActive(true);
            ApplyPalette();
            bool registered=TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,v.edges,v.fill,1,v.radarOnly);
            if(!registered) Debug.LogWarning("RIDGE04: radar snapshot not registered; ordinary per-rock radar remains available.",this);
            note=registered?"":"Radar fallback";
        }
        private void ApplyPalette()
        {
            var v=variants[current];var materials=(Material[])v.baseMaterials.Clone();
            materials[1]=transition[palette];materials[2]=stone[palette];
            if(!snow)materials[3]=stone[palette];
            v.renderer.sharedMaterials=materials;
        }
        private void Update()
        {
            if(!started||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            int next=k.f6Key.wasPressedThisFrame?0:k.f7Key.wasPressedThisFrame?1:k.f8Key.wasPressedThisFrame?2:-1;
            if(next>=0&&next!=current)
            {
                // Preserve aircraft pose during visual comparison. Never switch
                // a solid around a live collision-enabled aircraft mid-flight.
                if(cheats&&cheats.NoClip)Select(next);
                else note="Enable NoClip to switch shape";
            }
            int color=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:-1;
            if(color<0)color=k.digit5Key.wasPressedThisFrame?3:k.digit6Key.wasPressedThisFrame?4:k.digit7Key.wasPressedThisFrame?5:k.digit8Key.wasPressedThisFrame?6:-1;
            if(color>=0&&color<stone.Length&&color<transition.Length){palette=color;ApplyPalette();}
            if(k.digit4Key.wasPressedThisFrame){snow=!snow;ApplyPalette();}
        }
        private void OnDisable()
        {
            if(started)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!started)return;
            string shape=new[]{"A / scaled","B / foothills","C / local relief"}[current];
            string color=new[]{"A / slate","B / blue-violet","C / cool natural","B2 / cooler","B3 / deeper","B4 / iris","BC / blend"}[palette];
            GUI.Box(new Rect(12,65,475,48),GUIContent.none);
            GUI.Label(new Rect(20,67,460,20),$"F6/F7/F8: {shape}   |   1-3/5-8: {color}");
            GUI.Label(new Rect(20,88,460,20),$"4: snow {(snow?"ON":"OFF")}   {note}");
        }
    }
}
