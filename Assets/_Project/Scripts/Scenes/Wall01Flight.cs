using UnityEngine;

namespace AirCombat
{
    // Same sandbox collision/retry contract as Canyon01Flight, no new flight model.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(90)]
    public sealed class Wall01Flight : MonoBehaviour, IFlightSessionEncounter
    {
        private JetAssembly jet;
        private FlightController flight;
        private Afterburner boost;
        private MissionCheats reviewCheats;
        private Quaternion rest;
        private Vector3 previous;
        private bool crashed;
        [SerializeField] private string reviewName = "WALL01 / CL06 CHUNK MASSIF";
        private string ReviewName => string.IsNullOrEmpty(reviewName)?"WALL01 / CL06 CHUNK MASSIF":reviewName;
        public void ConfigureReviewName(string name){reviewName=name;}
        public string DebugStatus => crashed ? "Terrain collision | R reset" : ReviewName+" | A/D steer | W boost | S tight | R reset";
        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            jet=aircraft;
            flight=jet.GetComponent<FlightController>();
            boost=jet.GetComponent<Afterburner>();
            reviewCheats=jet.GetComponent<MissionCheats>();
            rest=flight.Visual?flight.Visual.localRotation:Quaternion.identity;
            previous=jet.transform.position;
            CombatHud hud=null;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate=root.GetComponent<CombatHud>();
                if(!candidate)continue;
                if(hud){Debug.LogError("WALL01: multiple CombatHUD roots.",this);return;}
                hud=candidate;
            }
            if(hud&&flight&&camera)TerrainCollisionWarning.Create(hud.transform,flight,camera,reviewCheats);
            else Debug.LogError("WALL01: missing terrain warning binding.",this);
        }
        public void Restart()
        {
            if(!jet||!flight||!boost)return;
            crashed=false;
            if(flight.Visual)flight.Visual.localRotation=rest;
            boost.RestoreForRetry();
            flight.PrepareCruiseHandover();
            flight.enabled=true;
            previous=jet.transform.position;
        }
        public void SetAltitude(float altitude){if(jet)previous=jet.transform.position;}
        private void LateUpdate()
        {
            if(!jet||!flight||crashed||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            // Keep the sweep origin current while flying through the review wall.
            if(reviewCheats&&reviewCheats.NoClip){previous=jet.transform.position;return;}
            if(TerrainFlightCollision.TryHit(gameObject.scene,previous,jet.transform.position,3.5f,out Vector3 impact))
            {
                jet.transform.position=impact;
                flight.enabled=false;
                boost.enabled=false;
                crashed=true;
            }
            previous=jet.transform.position;
        }
        private void OnGUI()
        {
            if(!jet||Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,12,395,48),crashed?ReviewName.Split('/')[0].Trim()+" / TERRAIN COLLISION":ReviewName);
            GUI.Label(new Rect(22,34,375,22),crashed?"R - restart":"A/D turn   W boost   S tight   R reset");
        }
    }
}
