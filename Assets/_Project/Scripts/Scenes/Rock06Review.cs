using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class Rock06Review : MonoBehaviour
    {
        [SerializeField] private Transform massif;
        [SerializeField] private Vector3 unitScale = Vector3.one;
        [SerializeField] private Quaternion front = Quaternion.identity;
        [SerializeField] private int scaleIndex=1;
        [SerializeField] private int yawStep;
        private static readonly float[] Scales={.3f,.5f,1f};
        public void Configure(Transform model)
        {
            massif=model;unitScale=model.localScale;front=model.rotation;scaleIndex=1;yawStep=0;Apply();
        }
        private void Awake()=>Apply();
        private void Apply()
        {
            if (!massif) return;
            float s=Scales[Mathf.Clamp(scaleIndex,0,2)];
            massif.localScale=unitScale*s;
            massif.rotation=Quaternion.Euler(0,yawStep*30f,0)*front;
            massif.position=new Vector3(0,0,-120f+180f*s);
        }
        private void Update()
        {
            var key=Keyboard.current;
            if (key==null || !Application.isFocused || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            int next=scaleIndex;int yaw=yawStep;
            if (key.digit1Key.wasPressedThisFrame) next=0;
            if (key.digit2Key.wasPressedThisFrame) next=1;
            if (key.digit3Key.wasPressedThisFrame) next=2;
            if (key.qKey.wasPressedThisFrame) yaw=(yaw+11)%12;
            if (key.eKey.wasPressedThisFrame) yaw=(yaw+1)%12;
            if (next==scaleIndex && yaw==yawStep) return;
            scaleIndex=next;yawStep=yaw;Apply();
        }
        private void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12,12,390,49),$"ROCK06 / STEPPED MASSIF   x{Scales[Mathf.Clamp(scaleIndex,0,2)]:0.0}   {yawStep*30} deg");
            GUI.Label(new Rect(23,35,368,20),"1 x0.3   2 x0.5   3 x1   Q/E rotate   R restart");
        }
    }
}
