using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only; never swap or deactivate the obstacle MeshFilter.
    [DisallowMultipleComponent]
    public sealed class Wall08FShoulderReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer original;
        [SerializeField] private MeshRenderer[] alternatives;
        [SerializeField] private FlightController flight;
        private bool ready, frozen;
        private int current=-1;
        static readonly string[] Names={"A / near-zero shoulder", "B / reduced shoulder", "C / variable shoulder"};
        public void Configure(MeshRenderer baseline,MeshRenderer[] variants,FlightController controller)
        {original=baseline;alternatives=variants;flight=controller;}
        private void OnEnable()
        {
            if(!Application.isPlaying)return;
            if(!original||!flight||alternatives==null||alternatives.Length!=3||
                !alternatives[0]||!alternatives[1]||!alternatives[2])
            {Debug.LogError("WALL08F: missing study bindings.",this);enabled=false;return;}
            ready=true;frozen=false;Apply(-1);
        }
        private void Apply(int value)
        {
            current=value;
            original.enabled=current<0;
            for(int i=0;i<alternatives.Length;i++)alternatives[i].enabled=i==current;
            Debug.Log("WALL08F: "+(current<0?"08E original":Names[current]),this);
        }
        private void Update()
        {
            if(!ready||!Application.isFocused)return;
            var k=Keyboard.current;if(k==null)return;
            // R retry re-enables flight through the normal encounter contract.
            if(frozen&&flight.enabled)frozen=false;
            if(k.f5Key.wasPressedThisFrame)
            {
                if(frozen){flight.enabled=true;frozen=false;}
                else if(flight.isActiveAndEnabled){flight.enabled=false;frozen=true;}
            }
            if(k.f9Key.wasPressedThisFrame)Apply(-1);
            else if(k.f6Key.wasPressedThisFrame)Apply(0);
            else if(k.f7Key.wasPressedThisFrame)Apply(1);
            else if(k.f8Key.wasPressedThisFrame)Apply(2);
        }
        private void OnGUI()
        {
            if(!ready||Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,86,395,76),"WALL08F / "+(current<0?"08E original":Names[current]));
            GUI.Label(new Rect(22,108,375,20),"F6 A   F7 B   F8 C   F9 original");
            GUI.Label(new Rect(22,131,375,20),"F5 freeze/resume: "+(frozen?"FROZEN":"flight"));
        }
        private void OnDisable()
        {
            if(!ready)return;
            if(original)original.enabled=true;
            foreach(var r in alternatives)if(r)r.enabled=false;
            if(frozen&&flight)flight.enabled=true;
            ready=false;frozen=false;
        }
    }
}
