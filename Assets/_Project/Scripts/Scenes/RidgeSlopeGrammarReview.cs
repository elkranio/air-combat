using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Bare mountain A/B; no runtime mesh mutation or radar bake.
    public sealed class RidgeSlopeGrammarReview : MonoBehaviour
    {
        [SerializeField] private RidgeHierarchyReview.Shape[] shapes;
        [SerializeField] private RidgeAcceptedProbes probes;
        [SerializeField] private MissionCheats player;
#if UNITY_EDITOR
        private int current;
        private bool started,radarOk;
        public void Configure(RidgeHierarchyReview.Shape[] ridges,RidgeAcceptedProbes diagnostic,MissionCheats pilot)
        { shapes=ridges;probes=diagnostic;player=pilot; }
        private void Start(){started=true;Select(0);}
        private void Select(int index)
        {
            TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
            for(int i=0;i<shapes.Length;i++)if(i!=index)shapes[i].root.SetActive(false);
            var s=shapes[index];s.root.SetActive(true);current=index;
            probes.Configure(s.obstacle,player);
            radarOk=TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,s.edges,s.fill,1,false);
            if(!radarOk)Debug.LogError("RIDGE_POLISH03: exact radar snapshot registration failed.",this);
        }
        private void Update()
        {
            if(!started||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            int next=k.f5Key.wasPressedThisFrame?0:k.f6Key.wasPressedThisFrame?1:-1;
            if(next>=0&&next!=current)Select(next);
        }
        private void OnDisable(){if(started&&gameObject.scene.IsValid())TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);}
        private void OnGUI()
        {
            if(!started||Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,112,455,65),GUIContent.none);
            GUI.Label(new Rect(20,114,435,20),"F5 A / F6 B | no trees / props");
            GUI.Label(new Rect(20,134,435,20),current==0?"A / accepted bare ridge":"B / grass contour grammar");
            GUI.Label(new Rect(20,154,435,20),radarOk?"Patch: center-south X -60..60 | exact Y78":"RADAR REGISTRATION FAILED");
        }
#endif
    }
}
