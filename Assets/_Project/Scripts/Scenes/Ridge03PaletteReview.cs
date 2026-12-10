using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Review-only visual switch. Same mesh, obstacle, baked radar and shadows.
    public sealed class Ridge03PaletteReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private Material[] snowPalette;
        [SerializeField] private Material[] barePalette;
        private bool bare;
        public void Configure(MeshRenderer renderer,Material[] b,Material[] c)
        {
            target=renderer;snowPalette=b;barePalette=c;
        }
        private void Update()
        {
            if(!target||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            if(k.digit1Key.wasPressedThisFrame){target.sharedMaterials=snowPalette;bare=false;}
            if(k.digit2Key.wasPressedThisFrame){target.sharedMaterials=barePalette;bare=true;}
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!target)return;
            GUI.Box(new Rect(12,65,395,27),bare?"2 / Bare stone   |   1 - Snow":"1 / Snow   |   2 - Bare stone");
        }
    }
}
