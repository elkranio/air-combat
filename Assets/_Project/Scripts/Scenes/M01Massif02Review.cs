using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Opt-in on the isolated art study only. No campaign or global input change.
    [DisallowMultipleComponent]
    public sealed class M01Massif02Review : MonoBehaviour
    {
#if UNITY_EDITOR
        const string Sandbox = "Assets/_Project/Scenes/Sandboxes/M01Massif02Sandbox.unity";
        [SerializeField] Vector2 spawnXZ;
        [SerializeField] float heading;
        bool IsStudy => gameObject.scene.path == Sandbox ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01Massif02BSandbox.unity" ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifLayout01Sandbox.unity" ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast01Sandbox.unity" ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02Sandbox.unity" ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02BSandbox.unity" ||
            gameObject.scene.path == "Assets/_Project/Scenes/Sandboxes/M01MassifEast02CSandbox.unity";
        bool Paused => MissionPause.IsOwnedBy(this,MissionPause.Reason.VisualReview);

        public void Configure(Vector2 point,float yaw) { spawnXZ=point; heading=yaw; }
        public bool Matches(Vector2 point,float yaw) => spawnXZ.Equals(point) && heading==yaw;

        internal void PlaceAircraft(Transform aircraft,float altitude)
        {
            if (!IsStudy || !Application.isPlaying) return;
            aircraft.SetPositionAndRotation(new Vector3(spawnXZ.x,altitude,spawnXZ.y),Quaternion.Euler(0f,heading,0f));
        }

        void Update()
        {
            if (!IsStudy || !Application.isPlaying || !Application.isFocused) return;
            var keyboard=Keyboard.current;
            if (keyboard==null || !keyboard.qKey.wasPressedThisFrame) return;
            if (Paused) MissionPause.Release(this);
            else if (Time.timeScale>0f) MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
        }
        void OnDisable() => MissionPause.Release(this);
        void OnDestroy() => MissionPause.Release(this);
        void OnGUI()
        {
            if (!Paused || Event.current.type!=EventType.Repaint) return;
            var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=14};
            style.normal.textColor=new Color(.53f,.89f,.92f);
            GUI.Label(new Rect(Screen.width*.5f-100f,Screen.height-82f,200f,24f),"PAUSED / Q resume",style);
        }
#endif
    }
}
