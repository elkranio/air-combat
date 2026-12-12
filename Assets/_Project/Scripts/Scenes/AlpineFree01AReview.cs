using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Only the independently saved ALPINE_FREE01A scene owns this component.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(95)]
    public sealed class AlpineFree01AReview : MonoBehaviour
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AlpineFree01ASandbox.unity";
        public static readonly Vector3 Center = new Vector3(-350f, 0f, -400f);
        [SerializeField] Transform aircraft;
        [SerializeField] ArcadeCameraFollow follow;
        public void Configure(Transform player, ArcadeCameraFollow camera)
        { aircraft = player; follow = camera; }
        public static Vector3 Spawn => Center + new Vector3(-165f, 78f, -560f);
        public static Quaternion SpawnRotation => Quaternion.Euler(0f, 12f, 0f);
#if UNITY_EDITOR
        string viewName = "S / initial approach";
        bool IsStudy => Application.isPlaying && gameObject.scene.path == ScenePath;
        bool Paused => MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview);
        public void Go(int view)
        {
            if (!IsStudy || !aircraft || !follow) return;
            Vector3 p; float yaw;
            switch (view)
            {
                case 1: p=new Vector3(-165,78,-560); yaw=12; viewName="S / approach"; break;
                case 2: p=new Vector3(-560,78,-32); yaw=90; viewName="W / approach"; break;
                case 3: p=new Vector3(100,78,560); yaw=180; viewName="N / approach"; break;
                case 4: p=new Vector3(560,78,14); yaw=270; viewName="E / approach"; break;
                case 5: p=new Vector3(-15,300,-25); yaw=0; viewName="Interior / elevated visual only"; break;
                case 6: p=new Vector3(-530,78,-510); yaw=45; viewName="SW / corner"; break;
                default: return;
            }
            aircraft.SetPositionAndRotation(Center+p,Quaternion.Euler(0f,yaw,0f));
            follow.SnapToAircraft();
        }
        void Update()
        {
            if (!IsStudy || !Application.isFocused) return;
            var k=Keyboard.current;if(k==null)return;
            if(k.f1Key.wasPressedThisFrame)Go(1);
            else if(k.f2Key.wasPressedThisFrame)Go(2);
            else if(k.f3Key.wasPressedThisFrame)Go(3);
            else if(k.f4Key.wasPressedThisFrame)Go(4);
            else if(k.f5Key.wasPressedThisFrame)Go(5);
            else if(k.f6Key.wasPressedThisFrame)Go(6);
            if(k.qKey.wasPressedThisFrame)
            {
                if(Paused)MissionPause.Release(this);
                else if(Time.timeScale>0f)MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
            }
        }
        void OnDisable()=>MissionPause.Release(this);
        void OnDestroy()=>MissionPause.Release(this);
        void OnGUI()
        {
            if(!IsStudy || Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(8,Screen.height-90,490,75),"ALPINE_FREE01A / "+viewName+"\nF1 South | F2 West | F3 North | F4 East\nF5 elevated | F6 corner | Q pause | R reset"+(Paused?" | PAUSED":""));
        }
#endif
    }
}
