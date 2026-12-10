using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Isolated art review, no flight simulation or mission dependencies.
    [DisallowMultipleComponent]
    public sealed class RockRidgeReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform[] items;
        [SerializeField] private string[] labels;
        [SerializeField] private Vector3[] markers;
        [SerializeField] private string reviewTitle = "ROCK02A";
        private int selected=-1;
        private bool gameScale;
        private Vector3 pan;
        private static readonly Quaternion Rotation=Quaternion.Euler(50f,0,0);
        public void Configure(Camera camera,Transform[] groups,string[] names,Vector3[] markerPositions, string title = "ROCK02A")
        {view=camera;items=groups;labels=names;markers=markerPositions;reviewTitle=title;Show(0);}
        public void Show(int choice)
        {selected=Mathf.Clamp(choice-1,-1,items.Length-1);pan=Vector3.zero;Frame();}
        private void Start(){Show(0);}
        private void Frame()
        {
            if(!view || items==null || items.Length==0)return;
            Vector3 focus;
            if(selected<0)
            {focus=new Vector3(0,60,0);view.orthographicSize=Mathf.Max(670,830/Mathf.Max(.5f,view.aspect));}
            else if(gameScale)
            {focus=items[selected].position+markers[selected]+Vector3.forward*52;view.orthographicSize=80;}
            else
            {focus=items[selected].position+new Vector3(0,60,0);view.orthographicSize=Mathf.Max(305,390/Mathf.Max(.5f,view.aspect));}
            view.transform.SetPositionAndRotation(focus+pan-Rotation*Vector3.forward*1050,Rotation);
        }
        private void Update()
        {
            var k=Keyboard.current;if(k==null || !Application.isFocused)return;
            if(k.digit0Key.wasPressedThisFrame)Show(0);
            if(k.digit1Key.wasPressedThisFrame)Show(1);
            if(k.digit2Key.wasPressedThisFrame)Show(2);
            if(k.digit3Key.wasPressedThisFrame)Show(3);
            if(k.digit4Key.wasPressedThisFrame)Show(4);
            if(k.gKey.wasPressedThisFrame && selected>=0){gameScale=!gameScale;pan=Vector3.zero;Frame();}
            if(k.rKey.wasPressedThisFrame){pan=Vector3.zero;Frame();}
            if(selected<0)return;
            float x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),z=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);
            if(x!=0 || z!=0){pan+=new Vector3(x,0,z).normalized*(gameScale?130:260)*Time.unscaledDeltaTime;pan.x=Mathf.Clamp(pan.x,-370,370);pan.z=Mathf.Clamp(pan.z,-370,370);Frame();}
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || !view || items==null || labels==null)return;
            GUI.Box(new Rect(12,12,Mathf.Min(Screen.width-24,650),53),(string.IsNullOrEmpty(reviewTitle)?"ROCK02A":reviewTitle)+" / "+(selected<0?"overview":labels[selected]));
            GUI.Label(new Rect(24,35,Mathf.Min(Screen.width-48,620),23),"0 overview | 1–4 select | G game scale | WASD pan | R reset camera");
            if(selected>=0)return;
            for(int i=0;i<items.Length;i++)
            {
                var p=view.WorldToScreenPoint(items[i].position+new Vector3(0,0,-350));
                if(p.z>0)GUI.Box(new Rect(p.x-112,Screen.height-p.y,224,25),labels[i]);
            }
        }
    }
}
