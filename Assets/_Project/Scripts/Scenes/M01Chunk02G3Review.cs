using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    // Both meshes are verified position/index/normal-identical at install.
    // Switching only the atlas UV does not invalidate the live obstacle geometry.
    public sealed class M01Chunk02G3Review : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private MeshFilter filter;
        [SerializeField] private Mesh baseline,refined;
        [SerializeField] private Material[] atlases;
#if UNITY_EDITOR
        private int noise=2;
        public Mesh Baseline=>baseline;
        public Mesh Refined=>refined;
        public void Configure(MeshRenderer renderer,Mesh a,Mesh b,Material[] mats)
        {
            if(!renderer||!a||!b||mats==null||mats.Length!=3||!mats[0]||!mats[1]||!mats[2])
                throw new System.InvalidOperationException("CHUNK02G3: invalid review setup.");
            target=renderer;filter=renderer.GetComponent<MeshFilter>();baseline=a;refined=b;atlases=mats;noise=2;Apply();
        }
        public void ApplyDefault(){noise=2;Apply();}
        void Apply(){var mat=atlases[noise];target.sharedMaterials=new[]{mat,mat,mat};}
        void Start(){ApplyDefault();}
        void Update()
        {
            var k=Keyboard.current;if(k==null||!target||!filter)return;
            if(k.f4Key.wasPressedThisFrame)filter.sharedMesh=filter.sharedMesh==refined?baseline:refined;
            if(k.f5Key.wasPressedThisFrame){noise=0;Apply();}
            if(k.f6Key.wasPressedThisFrame){noise=1;Apply();}
            if(k.f7Key.wasPressedThisFrame){noise=2;Apply();}
        }
        void OnGUI()
        {
            if(!filter)return;
            GUI.Box(new Rect(8,Screen.height-106,365,47),(filter.sharedMesh==refined?"02G3 / deeper rock exposure":"02G2 / previous exposure")+" [F4 compare]\nF5 0% | F6 ±6% | F7 ±12%    ["+"ABC"[noise]+"]");
        }
#endif
    }
}
