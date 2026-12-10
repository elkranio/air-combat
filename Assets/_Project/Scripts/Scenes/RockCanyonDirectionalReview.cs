using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only A/B switch; collision and radar always use the source walls.
    [DisallowMultipleComponent]
    public sealed class RockCanyonDirectionalReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] original;
        [SerializeField] private MeshFilter[] visual;
        [SerializeField] private Mesh[] variants; // D2, E1, E2, E3 inner/outer pairs
        [SerializeField] private Material pale, ivory;
        private int selected;
        private static readonly string[] Labels={"D2 / reference", "E1 / directional ribs", "E2 / directional mass", "E3 / pale crests", "Original / bare wall"};
        public void Configure(MeshRenderer[] baseline,MeshFilter[] display,Mesh[] meshes,Material chalk,Material crest)
        {original=baseline;visual=display;variants=meshes;pale=chalk;ivory=crest;Select(1);}
        private void Awake()=>Select(1);
        private void Select(int choice)
        {
            if(original==null||original.Length!=2||visual==null||visual.Length!=2||variants==null||variants.Length!=8||!pale||!ivory)return;
            for(int i=0;i<2;i++)if(!original[i]||!visual[i]||!visual[i].GetComponent<MeshRenderer>())return;
            selected=Mathf.Clamp(choice,0,4);
            for(int i=0;i<2;i++)
            {
                if(selected!=4)
                {
                    visual[i].sharedMesh=variants[selected*2+i];
                    var palette=original[i].sharedMaterials;
                    visual[i].GetComponent<MeshRenderer>().sharedMaterials=selected==3?
                        new[]{palette[0],palette[1],palette[2],pale,ivory}:palette;
                }
                original[i].enabled=selected==4;
                visual[i].gameObject.SetActive(selected!=4);
            }
        }
        private void Update()
        {
            var k=Keyboard.current;if(k==null||!Application.isFocused)return;
            if(k.digit0Key.wasPressedThisFrame)Select(0);
            if(k.digit1Key.wasPressedThisFrame)Select(1);
            if(k.digit2Key.wasPressedThisFrame)Select(2);
            if(k.digit3Key.wasPressedThisFrame)Select(3);
            if(k.digit4Key.wasPressedThisFrame)Select(4);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,66,Mathf.Min(610,Screen.width-24),48),"ROCK03B2 / "+Labels[selected]);
            GUI.Label(new Rect(22,88,Mathf.Min(590,Screen.width-44),22),"0 D2 | 1 E1 | 2 E2 | 3 pale caps | 4 bare | R restart");
        }
    }
}
