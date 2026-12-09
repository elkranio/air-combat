using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LynxCharacterStudy
{
    [DisallowMultipleComponent]
    public sealed class LynxCharacterReview : MonoBehaviour
    {
        [Serializable] public sealed class Choice { public string label; public Mesh[] parts; }
        [SerializeField] MeshFilter[] slots;
        [SerializeField] Choice[] choices;
        public int Selected { get; private set; }
        public string Label => choices[Selected].label;
#if UNITY_EDITOR
        public void Bind(MeshFilter[] filters,Choice[] models) {slots=filters;choices=models;}
#endif
        public void Select(int index)
        {
            if(index<0 || index>=choices.Length) return;
            for(int i=0;i<slots.Length;i++)slots[i].sharedMesh=choices[index].parts[i];
            Selected=index;
        }
        void Update()
        {
            var k=Keyboard.current;
            if(k==null) return;
            for(int i=0;i<6;i++) if(k[(Key)((int)Key.F6+i)].wasPressedThisFrame) Select(i);
        }
        void OnGUI()
        {
            GUI.Box(new Rect(12,12,240,44),Label+"\nF6  PF02     F7–F11  Candidates");
        }
    }
}
