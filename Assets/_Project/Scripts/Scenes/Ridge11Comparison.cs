using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only. Exactly one real obstacle is active at a time. Each mesh
    // has an editor-baked radar snapshot, registered again on every switch.
    public sealed class Ridge11Comparison : MonoBehaviour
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
        [SerializeField] private MeshRenderer[] groundRenderers;
        private bool receive=true, showGround=true;
        private readonly Dictionary<Material,Material> shadowOffMaterials=new Dictionary<Material,Material>();
        private int current;
        private bool snow = true, started;
        private string note = "";
        public void Configure(Variant[] shapes, MissionCheats reviewCheats, MeshRenderer[] floor)
        {
            variants=shapes;cheats=reviewCheats;groundRenderers=floor;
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
            v.renderer.receiveShadows=receive;
            bool registered=TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,v.edges,v.fill,1,v.radarOnly);
            if(!registered) Debug.LogWarning("RIDGE11: radar snapshot not registered; ordinary per-rock radar remains available.",this);
            note=registered?"":"Radar fallback";
        }
        private void ApplyPalette()
        {
            var v=variants[current];var materials=(Material[])v.baseMaterials.Clone();
            if(!snow)materials[3]=materials[2];
            // URP Lit controls shadow reception through a material keyword.
            // Use runtime clones only; never modify shared project materials.
            if(!receive)for(int i=0;i<materials.Length;i++)
            {
                var original=materials[i];
                if(!shadowOffMaterials.TryGetValue(original,out var clone))
                {
                    clone=new Material(original){name=original.name+" (review no receive shadows)"};
                    if(clone.HasProperty("_ReceiveShadows"))clone.SetFloat("_ReceiveShadows",0f);
                    clone.EnableKeyword("_RECEIVE_SHADOWS_OFF");shadowOffMaterials.Add(original,clone);
                }
                materials[i]=clone;
            }
            v.renderer.sharedMaterials=materials;v.renderer.receiveShadows=receive;
        }
        private void Update()
        {
            if(!started||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            int next=k.f6Key.wasPressedThisFrame?0:k.f8Key.wasPressedThisFrame?1:-1;
            if(next>=0&&next!=current)
            {
                // Only green faces below Y70 differ; Y78 section is identical.
                Select(next);
            }
            if(k.digit4Key.wasPressedThisFrame){snow=!snow;ApplyPalette();}
            if(k.f9Key.wasPressedThisFrame)ProbeBarrier();
            if(k.f10Key.wasPressedThisFrame)ProbeAhead();
            if(k.f11Key.wasPressedThisFrame){receive=!receive;ApplyPalette();note="Ridge receive shadows: "+receive;}
            if(k.f12Key.wasPressedThisFrame){showGround=!showGround;foreach(var r in groundRenderers)if(r)r.enabled=showGround;note="Ground rendering: "+showGround;}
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
            Debug.Log($"RIDGE11 {note}; first clear line X east {firstEast:F1}, west {firstWest:F1}. Y78, radius 3.5, both directions, 2u sampling; not a curved route proof.",this);
            if(blocked!=total)Debug.LogError("RIDGE11: central collision probe found a clear or asymmetric line!",this);
        }
        private void ProbeAhead()
        {
            if(!cheats)return;
            var t=cheats.transform;var a=t.position;a.y=78f;
            Vector3 direction=t.forward;direction.y=0f;direction.Normalize();
            bool hit=TerrainFlightCollision.TryHit(gameObject.scene,a,a+direction*60f,3.5f,out var point);
            note=hit?$"F10: blocked in {(point-a).magnitude:F1}u":"F10: next 60u clear";
            Debug.Log($"RIDGE11 {note}; origin {a}, heading {direction}; actual Y78 sweep, radius 3.5.",this);
        }
        private void OnDisable()
        {
            if(started){TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);foreach(var r in groundRenderers)if(r)r.enabled=true;foreach(var v in variants)if(v.renderer){v.renderer.sharedMaterials=v.baseMaterials;v.renderer.receiveShadows=true;}foreach(var m in shadowOffMaterials.Values)if(m)Destroy(m);shadowOffMaterials.Clear();}
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!started)return;
            string shape=new[]{"A / RIDGE10B control","B / wide green apron"}[current];
            GUI.Box(new Rect(12,65,535,89),GUIContent.none);
            GUI.Label(new Rect(20,67,460,20),$"F6/F8: {shape}   |   B3 / deeper");
            GUI.Label(new Rect(20,88,520,20),$"4: snow {(snow?"ON":"OFF")}  | F9 barrier / F10 ahead");
            GUI.Label(new Rect(20,108,520,20),$"F11 ridge shadows {(receive?"ON":"OFF")} | F12 ground {(showGround?"ON":"OFF")}");
            GUI.Label(new Rect(20,129,520,20),note);
        }
    }
}
