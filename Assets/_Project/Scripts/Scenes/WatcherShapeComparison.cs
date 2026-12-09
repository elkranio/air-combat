using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only camera and labels. No changes to the combat Watcher.
    public sealed class WatcherShapeComparison : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Transform[] displays;
        [SerializeField] string[] captions;
        [SerializeField] string heading;
        bool gameScale, top;
        float yaw;
        GUIStyle style;
        public void Configure(Camera camera,Transform[] models,string[] labels,string title=null)
        { view=camera;displays=models;captions=labels;heading=title;Apply(); }
        void Awake() => Apply();
        void Update()
        {
            var k=Keyboard.current;if(k==null||!Application.isFocused)return;
            bool change=false;
            if(k.rKey.wasPressedThisFrame){gameScale=top=false;yaw=0;change=true;}
            if(k.f6Key.wasPressedThisFrame){gameScale=!gameScale;change=true;}
            if(k.f7Key.wasPressedThisFrame){yaw=Mathf.Repeat(yaw+45f,360f);change=true;}
            if(k.f8Key.wasPressedThisFrame){top=!top;change=true;}
            if(change)Apply();
        }
        void Apply()
        {
            if(!view||displays==null)return;
            var rotation=Quaternion.Euler(top?90:50,0,0);
            view.transform.SetPositionAndRotation(-(rotation*Vector3.forward)*244f,rotation);
            view.orthographicSize=gameScale?80f:Mathf.Max(35f,38f/Mathf.Max(.2f,view.aspect));
            foreach(var model in displays)if(model)model.localRotation=Quaternion.Euler(0,yaw,0);
        }
        void OnGUI()
        {
            if(!view||displays==null||captions==null)return;
            if(style==null)style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=14,fontStyle=FontStyle.Bold};
            GUI.Box(new Rect(12,12,390,58),string.IsNullOrEmpty(heading)?"WATCHER01 / RE01 SILHOUETTES":heading);
            GUI.Label(new Rect(22,38,370,24),"F6 SCALE / F7 TURN / F8 TOP / R RESET");
            for(int i=0;i<displays.Length&&i<captions.Length;i++)
            {
                if(!displays[i])continue;
                var p=view.WorldToScreenPoint(displays[i].position-view.transform.up*12f);
                GUI.Label(new Rect(p.x-100,Screen.height-p.y,200,24),captions[i],style);
            }
        }
    }
}
