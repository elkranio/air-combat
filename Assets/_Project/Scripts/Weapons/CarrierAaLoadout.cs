using UnityEngine;

namespace AirCombat
{
    // Independent carrier AA profile. Never use a Picket loadout or edit its prefab.
    public sealed class CarrierAaLoadout : ScriptableObject
    {
        [SerializeField] private SurfaceToAirMissile missilePrefab;
        [SerializeField, Min(1f)] private float engagementRange = 430f;
        [SerializeField, Min(1)] private int moduleHp = 3;
        [SerializeField, Min(.1f)] private float shotInterval = 2.5f;
        [SerializeField, Min(.1f)] private float acquisitionSeconds = 2f;
        [SerializeField, Min(.5f)] private float prelaunchWarningSeconds = .65f;

        public SurfaceToAirMissile MissilePrefab => missilePrefab;
        public bool IsConfigured => missilePrefab != null;
        public float EngagementRange => Mathf.Max(1f, engagementRange);
        public int ModuleHp => Mathf.Max(1, moduleHp);
        public float ShotInterval => Mathf.Max(.1f, shotInterval);
        public float AcquisitionSeconds => Mathf.Max(.1f, acquisitionSeconds);
        public float PrelaunchWarningSeconds => Mathf.Max(.5f, prelaunchWarningSeconds);
#if UNITY_EDITOR
        public void SetMissileForAuthoring(SurfaceToAirMissile missile) => missilePrefab = missile;
#endif
    }
}
