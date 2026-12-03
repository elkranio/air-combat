using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Owns six passive targets. Only runtime instances are touched.
    internal sealed class JdamSandboxTrial
    {
        internal static readonly Vector3 Origin = new Vector3(-290f,0f,-100f);
        private readonly Transform owner;
        private readonly Terrain terrain;
        private readonly GameObject picket, warehouse, building;
        private readonly JdamLauncher launcher;
        private GameObject root;

        internal JdamSandboxTrial(Transform owner, Terrain terrain, GameObject picket,
            GameObject warehouse, GameObject building, JdamLauncher launcher)
        { this.owner = owner; this.terrain = terrain; this.picket = picket; this.warehouse = warehouse; this.building = building; this.launcher = launcher; }

        internal bool Restart()
        {
            Clear();
            if (!terrain || !picket || !warehouse || !building || !launcher) return false;
            launcher.SetTrialTerrain(terrain);
            root = new GameObject("JDAM01 / passive targets"); root.transform.SetParent(owner,false);
            for (int i=0;i<6;i++)
            {
                Vector3 pos = Origin + new Vector3((i%3-1)*60f,0f,i<3 ? 0f : 65f);
                pos.y = terrain.SampleHeight(pos)+terrain.transform.position.y;
                var instance = Object.Instantiate(i<3 ? picket : i<5 ? warehouse : building,pos,Quaternion.identity,root.transform);
                instance.name = $"JDAM01 / {(i<3 ? "Picket" : i<5 ? "Warehouse" : "Control building")} {i+1}";
                DamageableTarget target;
                if (i<3)
                {
                    var deploy = instance.GetComponent<PicketDeploymentVisual>();
                    if (deploy) deploy.SetDeploymentImmediate(true);
                    foreach (var dust in instance.GetComponentsInChildren<GroundMovementDust>(true)) dust.enabled = false;
                    var hp = instance.GetComponent<PicketHealth>(); target = hp;
                    if (hp) hp.Killed += dead =>
                    {
                        var debris = PicketDestructionFx.Spawn(dead.transform,terrain,Vector3.zero);
                        if (debris && root) debris.transform.SetParent(root.transform,true);
                    };
                }
                else if (i<5) target = instance.GetComponent<DepotBuildingTarget>();
                else
                {
                    var trial = instance.AddComponent<BuildingDestructionTrial>();
                    target = trial.Initialize() ? trial : null;
                }
                if (!launcher.Register(target))
                {
                    Debug.LogError("JDAM01: invalid passive target " + instance.name,owner);
                    Clear(); return false;
                }
            }
            Physics.SyncTransforms(); return true;
        }

        internal void Clear()
        {
            if (launcher) launcher.ResetTrial();
            if (root) { root.SetActive(false); Object.Destroy(root); }
            root = null;
        }
    }
}
