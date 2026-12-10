using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Review-only visual switch. Same mesh, obstacle, baked radar and shadows.
    public sealed class Ridge02PaletteReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private Material[] paletteB;
        [SerializeField] private Material[] paletteC;
        private bool muted;
        public void Configure(MeshRenderer renderer,Material[] b,Material[] c)
        {
            target=renderer;paletteB=b;paletteC=c;
        }
        private void Update()
        {
            if(!target||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            if(k.digit1Key.wasPressedThisFrame){target.sharedMaterials=paletteB;muted=false;}
            if(k.digit2Key.wasPressedThisFrame){target.sharedMaterials=paletteC;muted=true;}
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!target)return;
            GUI.Box(new Rect(12,65,395,27),muted?"2 / C - Muted stone   |   1 - Cool stone":"1 / B - Cool stone   |   2 - Muted stone");
        }
    }
}
