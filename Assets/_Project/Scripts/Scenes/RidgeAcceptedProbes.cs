using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Read-only sandbox diagnostic. No art settings, no variant switching,
    // no collider or radar changes. Absent behavior in a player build.
    public sealed class RidgeAcceptedProbes : MonoBehaviour
    {
        [SerializeField] private RadarTerrainObstacle rock;
        [SerializeField] private MissionCheats player;
#if UNITY_EDITOR
        public void Configure(RadarTerrainObstacle obstacle,MissionCheats pilot)
        {rock=obstacle;player=pilot;}
        private string note="";
        private void Update()
        {
            if(!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            if(k.f9Key.wasPressedThisFrame)Barrier();
            if(k.f10Key.wasPressedThisFrame)Ahead();
        }
        private bool Blocks(float x,float z0,float z1)
        {return TerrainFlightCollision.TryHit(gameObject.scene,new Vector3(x,78f,z0),new Vector3(x,78f,z1),3.5f,out _);}
        private void Barrier()
        {
            if(!rock||!RadarTerrainObstacle.Active.Contains(rock)){note="F9: no live rock registered";Debug.LogError(note,this);return;}
            int blocked=0;for(int x=-180;x<=180;x+=2)if(Blocks(x,-180f,180f)&&Blocks(x,180f,-180f))blocked++;
            note=$"F9: core {blocked}/181 blocked";
            Debug.Log("RIDGE_ACCEPT01 "+note+"; Y78, radius 3.5, 2u sampling, both directions; not a curved route proof.",this);
            if(blocked!=181)Debug.LogError("RIDGE_ACCEPT01: core straight sweep failed.",this);
        }
        private void Ahead()
        {
            if(!player)return;var t=player.transform;var a=t.position;a.y=78f;
            var dir=t.forward;dir.y=0f;dir.Normalize();
            bool hit=TerrainFlightCollision.TryHit(gameObject.scene,a,a+dir*60f,3.5f,out var point);
            note=hit?$"F10: blocked in {(point-a).magnitude:F1}u":"F10: next 60u clear";
            Debug.Log("RIDGE_ACCEPT01 "+note,this);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,65,330,44),GUIContent.none);
            GUI.Label(new Rect(20,67,310,20),"F9 barrier / F10 ahead | fixed B3 + snow");
            GUI.Label(new Rect(20,87,310,20),note);
        }
#endif
    }
}
