using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Static art review only. No mission/flight/weapon components.
    public sealed class M05StrikeArtReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform strike, lynx;
        [SerializeField] private GameObject payload;
        private bool gameScale;
        private int yawStep, pitchStep;
        private static readonly float[] Pitches = {50f, 90f, 20f};
        public void Configure(Camera camera, Transform model, Transform reference, GameObject round)
        { view=camera;strike=model;lynx=reference;payload=round;ApplyView(); }
        private void Update()
        {
            var keys=Keyboard.current;
            if(!Application.isFocused || keys==null) return;
            if(keys.f6Key.wasPressedThisFrame) gameScale=!gameScale;
            if(keys.f7Key.wasPressedThisFrame) yawStep=(yawStep+1)%8;
            if(keys.f8Key.wasPressedThisFrame) pitchStep=(pitchStep+1)%Pitches.Length;
            if(keys.mKey.wasPressedThisFrame && payload) payload.SetActive(!payload.activeSelf);
            if(keys.rKey.wasPressedThisFrame){gameScale=false;yawStep=pitchStep=0;if(payload)payload.SetActive(true);}
            ApplyView();
        }
        private void ApplyView()
        {
            if(!view||!strike||!lynx)return;
            var rotation=Quaternion.Euler(Pitches[pitchStep],0f,0f);
            view.transform.SetPositionAndRotation(-(rotation * Vector3.forward) * 244f, rotation);
            view.orthographicSize=gameScale?80f:Mathf.Max(18f,32f/Mathf.Max(.2f,view.aspect));
            strike.localRotation=lynx.localRotation=Quaternion.Euler(0f,yawStep*45f,0f);
        }
        private void OnGUI()
        {
            if(!view||!strike||!lynx||Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12f,12f,510f,72f),GUIContent.none);
            GUI.Label(new Rect(22f,16f,490f,22f),"STRIKEART01 / GANNET vs LYNX (original scale)");
            GUI.Label(new Rect(22f,39f,490f,22f),$"F6 {(gameScale?"GAME":"CLOSE")} | F7 yaw | F8 pitch | M payload | R reset");
            Label(strike,"SB01 GANNET / STRIKE");Label(lynx,"LYNX / REFERENCE");
        }
        private void Label(Transform model,string label)
        {
            var p=view.WorldToScreenPoint(model.position-view.transform.up*11f);
            GUI.Label(new Rect(p.x-100f,Screen.height-p.y,200f,22f),label);
        }
    }
}
