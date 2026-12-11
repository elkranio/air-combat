using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    public sealed class M01Chunk04Review : MonoBehaviour
    {
        [SerializeField] MeshRenderer north,south;
        [SerializeField] Material[] atlas;
#if UNITY_EDITOR
        int noise=2;
        public void Configure(MeshRenderer a,MeshRenderer b,Material[] mats){north=a;south=b;atlas=mats;ApplyDefault();}
        public void ApplyDefault(){noise=2;Apply();}
        void Apply(){var mat=atlas[noise];north.sharedMaterials=new[]{mat,mat,mat};south.sharedMaterials=new[]{mat};}
        void Start(){ApplyDefault();}
        void Update(){var k=Keyboard.current;if(k==null)return;if(k.f5Key.wasPressedThisFrame){noise=0;Apply();}if(k.f6Key.wasPressedThisFrame){noise=1;Apply();}if(k.f7Key.wasPressedThisFrame){noise=2;Apply();}}
        void OnGUI(){GUI.Box(new Rect(8,Screen.height-106,360,47),"G3 + CHUNK04 / southern join\nF5 0% | F6 ±6% | F7 ±12%    ["+"ABC"[noise]+"]");}
#endif
    }
}
