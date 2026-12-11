using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only. Exactly one real obstacle is active at a time. Each mesh
    // has an editor-baked radar snapshot, registered again on every switch.
    public sealed class Ridge05Comparison : MonoBehaviour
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
        [SerializeField] private MissionCheats cheats;
        private int current;
        private bool snow = true, started;
        private string note = "";
        public void Configure(Variant[] shapes, MissionCheats reviewCheats)
        {
            variants=shapes;cheats=reviewCheats;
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
            if(!registered) Debug.LogWarning("RIDGE05: radar snapshot not registered; ordinary per-rock radar remains available.",this);
            note=registered?"":"Radar fallback";
        }
        private void ApplyPalette()
        {
            var v=variants[current];var materials=(Material[])v.baseMaterials.Clone();
            if(!snow)materials[3]=materials[2];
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
            if(k.digit4Key.wasPressedThisFrame){snow=!snow;ApplyPalette();}
        }
        private void OnDisable()
        {
            if(started)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!started)return;
            string shape=new[]{"A / exact control","B / raised spurs","C / deep relief"}[current];
            GUI.Box(new Rect(12,65,475,48),GUIContent.none);
            GUI.Label(new Rect(20,67,460,20),$"F6/F7/F8: {shape}   |   B3 / deeper");
            GUI.Label(new Rect(20,88,460,20),$"4: snow {(snow?"ON":"OFF")}   {note}");
        }
    }
}
