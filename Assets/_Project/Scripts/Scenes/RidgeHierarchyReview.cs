using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Exactly one visible, physical ridge; no runtime geometry edits or bake.
    public sealed class RidgeHierarchyReview : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Shape
        {
            public GameObject root;
            public RadarTerrainObstacle obstacle;
            public Vector2[] edges, fill;
        }
        [SerializeField] private Shape[] shapes;
        [SerializeField] private GameObject[] groves;
        [SerializeField] private RidgeAcceptedProbes probes;
        [SerializeField] private MissionCheats player;
#if UNITY_EDITOR
        private int current;
        private bool started, radarOk;
        public void Configure(Shape[] ridges, GameObject[] trees, RidgeAcceptedProbes diagnostic, MissionCheats pilot)
        { shapes= ridges; groves=trees; probes=diagnostic; player=pilot; }
        private void Start() { started=true; Select(0); }
        private void Select(int index)
        {
            TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
            int shape=index/2;
            for(int i=0;i<shapes.Length;i++) if(i!=shape) shapes[i].root.SetActive(false);
            shapes[shape].root.SetActive(true);
            for(int i=0;i<groves.Length;i++) groves[i].SetActive(i==index);
            current=index;
            var s=shapes[shape];
            probes.Configure(s.obstacle,player);
            radarOk=TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,s.edges,s.fill,1,false);
            if(!radarOk) Debug.LogError("RIDGE_POLISH02: exact snapshot registration failed; check radar.",this);
        }
        private void Update()
        {
            if(!started||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            int next=k.f5Key.wasPressedThisFrame?0:k.f6Key.wasPressedThisFrame?1:k.f7Key.wasPressedThisFrame?2:k.f8Key.wasPressedThisFrame?3:-1;
            if(next>=0&&next!=current) Select(next);
        }
        private void OnDisable()
        { if(started&&gameObject.scene.IsValid())TerrainSectionUnion.ClearSandboxBaked(gameObject.scene); }
        private void OnGUI()
        {
            if(!started||Event.current.type!=EventType.Repaint)return;
            string label=new[]{"A / original trees + ridge","B / organic trees only","C / incised relief + original trees","D / incised relief + organic trees"}[current];
            GUI.Box(new Rect(12,112,455,65),GUIContent.none);
            GUI.Label(new Rect(20,114,435,20),"F5 A / F6 B / F7 C / F8 D");
            GUI.Label(new Rect(20,134,435,20),label);
            GUI.Label(new Rect(20,154,435,20),radarOk?"Exact Y78 radar / normal collision":"RADAR REGISTRATION FAILED");
        }
#endif
    }
}
