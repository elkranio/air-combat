using UnityEngine;
using UnityEngine.InputSystem;

namespace Lynx02Study
{
    // Static visual comparison; only updates transforms when controls change.
    public sealed class LynxLiveryComparison : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Transform[] displays;
        [SerializeField] string[] captions;
        [SerializeField] MeshRenderer ground;
        [SerializeField] Material meadow, neutral;
        [SerializeField] float gameSize = 80f;
        float yaw;
        bool gameScale, top, bank, neutralFloor;
        float lastAspect;
        GUIStyle captionStyle;

        public void Configure(Camera camera, Transform[] models, string[] labels, MeshRenderer floor, Material green, Material gray, float flightSize)
        {
            view=camera; displays=models; captions=labels; ground=floor; meadow=green; neutral=gray;
            gameSize=flightSize > 0 ? flightSize : 80f; ApplyView();
        }
        void Awake() => ApplyView();
        void Update()
        {
            if (!view) return;
            bool changed=!Mathf.Approximately(lastAspect,view.aspect);
            var k=Keyboard.current;
            if (k!=null && Application.isFocused)
            {
                if (k.f6Key.wasPressedThisFrame) { gameScale=!gameScale; changed=true; }
                if (k.f7Key.wasPressedThisFrame) { yaw=Mathf.Repeat(yaw+45f,360f); changed=true; }
                if (k.f8Key.wasPressedThisFrame) { top=!top; changed=true; }
                if (k.f9Key.wasPressedThisFrame) { bank=!bank; changed=true; }
                if (k.f10Key.wasPressedThisFrame) { neutralFloor=!neutralFloor; changed=true; }
                if (k.rKey.wasPressedThisFrame) { yaw=0; gameScale=top=bank=neutralFloor=false; changed=true; }
            }
            if (changed) ApplyView();
        }
        void ApplyView()
        {
            if (!view || displays==null) return;
            lastAspect=view.aspect;
            var q=Quaternion.Euler(top?90f:50f,0f,0f);
            view.transform.SetPositionAndRotation(-(q*Vector3.forward)*150f,q);
            view.orthographicSize=gameScale?gameSize:Mathf.Max(13f,43f/Mathf.Max(.2f,view.aspect));
            foreach (var t in displays) if (t) t.localRotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(0,0,bank?37f:0f);
            if (ground) ground.sharedMaterial=neutralFloor?neutral:meadow;
        }
        void OnGUI()
        {
            if (!view || displays==null || captions==null) return;
            float w=Mathf.Min(Screen.width-20f,790f);
            GUI.Box(new Rect((Screen.width-w)*.5f,10f,w,46f),"TRIDENT ELITE / L5 LIVERY01\nF6 Scale   F7 Rotate   F8 Top   F9 Bank   F10 Ground   R Reset");
            if (captionStyle==null) captionStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=14};
            for (int i=0;i<displays.Length && i<captions.Length;i++)
            {
                if (!displays[i]) continue;
                var p=view.WorldToScreenPoint(displays[i].position-view.transform.up*10f);
                float cw=Mathf.Min(180f,Screen.width*.24f);
                GUI.Label(new Rect(p.x-cw*.5f,Screen.height-p.y,cw,26f),captions[i],captionStyle);
            }
        }
    }
}
