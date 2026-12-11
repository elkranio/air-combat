using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    public sealed class M01ChunkLayoutCorrect02Review : MonoBehaviour
    {
        [SerializeField] MeshRenderer[] renderers;
        [SerializeField] Material[] atlas;
        [SerializeField] bool apex;
#if UNITY_EDITOR
        [SerializeField] string layoutLabel;
        int noise=2;
        public void SetLayoutLabel(string value){layoutLabel=value;}
        public void MarkApexReview(){apex=true;}
        public void Configure(MeshRenderer[] targets,Material[] mats){renderers=targets;atlas=mats;Apply();}
        void Apply(){if(renderers==null||atlas==null||atlas.Length<3)return;foreach(var r in renderers){if(!r)continue;var m=r.sharedMaterials;for(int i=0;i<m.Length;i++)m[i]=atlas[noise];r.sharedMaterials=m;}}
        void Start(){noise=2;Apply();}
        void Update(){var k=Keyboard.current;if(k==null)return;if(k.f5Key.wasPressedThisFrame){noise=0;Apply();}if(k.f6Key.wasPressedThisFrame){noise=1;Apply();}if(k.f7Key.wasPressedThisFrame){noise=2;Apply();}}
        void OnGUI(){GUI.Box(new Rect(8,Screen.height-106,420,47),(!string.IsNullOrEmpty(layoutLabel)?layoutLabel:apex?"M01 / RIDGE_APEX01 (15 chunks)":"M01 / CORRECTED RIDGE ROUTE (15 derived chunks)")+"\nF5 0% | F6 ±6% | F7 ±12%    ["+"ABC"[noise]+"]");}
#endif
    }
}
