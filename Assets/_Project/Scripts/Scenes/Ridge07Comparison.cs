using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only. Exactly one real obstacle is active at a time. Each mesh
    // has an editor-baked radar snapshot, registered again on every switch.
    public sealed class Ridge07Comparison : MonoBehaviour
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
            Select(1);
        }
        private void Select(int index)
        {
            TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
            for(int i=0;i<variants.Length;i++) if(i!=index) variants[i].root.SetActive(false);
            current=index;var v=variants[current];v.root.SetActive(true);
            ApplyPalette();
            bool registered=TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,v.edges,v.fill,1,v.radarOnly);
            if(!registered) Debug.LogWarning("RIDGE07: radar snapshot not registered; ordinary per-rock radar remains available.",this);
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
            int next=k.f6Key.wasPressedThisFrame?0:k.f8Key.wasPressedThisFrame?1:-1;
            if(next>=0&&next!=current)
            {
                // Preserve aircraft pose during visual comparison. Never switch
                // a solid around a live collision-enabled aircraft mid-flight.
                if(cheats&&cheats.NoClip)Select(next);
                else note="Enable NoClip to switch shape";
            }
            if(k.digit4Key.wasPressedThisFrame){snow=!snow;ApplyPalette();}
            if(k.f9Key.wasPressedThisFrame)ProbeBarrier();
            if(k.f10Key.wasPressedThisFrame)ProbeAhead();
        }
        // Queries the actual gameplay collision path, even with review NoClip on.
        // No aircraft motion, no geometry mutation, no runtime radar rebake.
        private bool Blocks(float x,float z0,float z1)
        {
            return TerrainFlightCollision.TryHit(gameObject.scene,new Vector3(x,78f,z0),new Vector3(x,78f,z1),3.5f,out _);
        }
        private void ProbeBarrier()
        {
            var rock=variants[current].root.GetComponent<RadarTerrainObstacle>();
            if(!rock||!RadarTerrainObstacle.Active.Contains(rock)){note="F9: no live rock registered";Debug.LogError(note,this);return;}
            rock.Slice(78f);
            float left=float.PositiveInfinity,right=float.NegativeInfinity;
            foreach(var p in rock.Edges){left=Mathf.Min(left,p.x);right=Mathf.Max(right,p.x);}
            int blocked=0,total=0,east=0,west=0;float firstEast=float.NaN,firstWest=float.NaN;
            for(int x=-180;x<=180;x+=2){total++;if(Blocks(x,-180f,180f)&&Blocks(x,180f,-180f))blocked++;}
            // Straight north/south lines strictly inside the overall flight-section
            // X extent, beyond the protected central region. Curved routes still
            // require manual flight; a zero count does not prove they are absent.
            for(float x=182f;x<=right-4f;x+=2f)if(!Blocks(x,-180f,180f)&&!Blocks(x,180f,-180f)){east++;if(float.IsNaN(firstEast))firstEast=x;}
            for(float x=-182f;x>=left+4f;x-=2f)if(!Blocks(x,-180f,180f)&&!Blocks(x,180f,-180f)){west++;if(float.IsNaN(firstWest))firstWest=x;}
            note=$"F9: core {blocked}/{total} blocked; end lines E {east}, W {west}";
            Debug.Log($"RIDGE07 {note}; first clear line X east {firstEast:F1}, west {firstWest:F1}. Y78, radius 3.5, both directions, 2u sampling; not a curved route proof.",this);
            if(blocked!=total)Debug.LogError("RIDGE07: central collision probe found a clear or asymmetric line!",this);
        }
        private void ProbeAhead()
        {
            if(!cheats)return;
            var t=cheats.transform;var a=t.position;a.y=78f;
            Vector3 direction=t.forward;direction.y=0f;direction.Normalize();
            bool hit=TerrainFlightCollision.TryHit(gameObject.scene,a,a+direction*60f,3.5f,out var point);
            note=hit?$"F10: blocked in {(point-a).magnitude:F1}u":"F10: next 60u clear";
            Debug.Log($"RIDGE07 {note}; origin {a}, heading {direction}; actual Y78 sweep, radius 3.5.",this);
        }
        private void OnDisable()
        {
            if(started)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!started)return;
            string shape=new[]{"RIDGE06C / control","RIDGE07 / full relief"}[current];
            GUI.Box(new Rect(12,65,535,68),GUIContent.none);
            GUI.Label(new Rect(20,67,460,20),$"F6/F8: {shape}   |   B3 / deeper");
            GUI.Label(new Rect(20,88,520,20),$"4: snow {(snow?"ON":"OFF")}  | F9 barrier / F10 ahead");
            GUI.Label(new Rect(20,108,520,20),note);
        }
    }
}
