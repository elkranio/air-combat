using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    // Same E face atlas on either shape. Geometry selection is Edit Mode only:
    // never leave the live RadarTerrainObstacle projectile cache stale.
    public sealed class M01Chunk02FReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private Mesh baseline, refined;
        [SerializeField] private Material[] atlases;
#if UNITY_EDITOR
        private int noise=2;
        public Mesh Baseline=>baseline;
        public Mesh Refined=>refined;
        public void Configure(MeshRenderer renderer, Mesh a, Mesh b, Material[] mats)
        {
            if(!renderer||!a||!b||mats==null||mats.Length!=3||!mats[0]||!mats[1]||!mats[2])
                throw new System.InvalidOperationException("CHUNK02F: invalid review setup.");
            target=renderer;baseline=a;refined=b;atlases=mats;noise=2;Apply();
        }
        public void ApplyDefault(){noise=2;Apply();}
        void Apply(){var mat=atlases[noise];target.sharedMaterials=new[]{mat,mat,mat};}
        void Start(){ApplyDefault();}
        void Update()
        {
            var k=Keyboard.current;if(k==null||!target)return;
            if(k.f5Key.wasPressedThisFrame){noise=0;Apply();}
            if(k.f6Key.wasPressedThisFrame){noise=1;Apply();}
            if(k.f7Key.wasPressedThisFrame){noise=2;Apply();}
        }
        void OnGUI()
        {
            if(!target)return;
            var f=target.GetComponent<MeshFilter>();
            GUI.Box(new Rect(8,Screen.height-106,400,47),(f&&f.sharedMesh==refined?"02F / local rock refinement":"02B + 02E / baseline")+"\nF5 0% | F6 ±6% | F7 ±12%   ["+"ABC"[noise]+"]");
        }
#endif
    }
}
