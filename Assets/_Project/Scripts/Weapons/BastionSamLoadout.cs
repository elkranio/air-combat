using UnityEngine;

namespace AirCombat
{
    // Independent Bastion weapon policy. No mutable encounter state.
    [CreateAssetMenu(menuName = "Air Combat/Weapons/Bastion SAM Loadout")]
    public sealed class BastionSamLoadout : ScriptableObject
    {
        [SerializeField] private SurfaceToAirMissile projectile;
        [SerializeField, Min(1f)] private float engagementRange = 430f;
        [SerializeField, Min(.1f)] private float lockSeconds = 2f;
        [SerializeField, Min(.1f)] private float reloadSeconds = 5f;
        [SerializeField, Min(.5f)] private float prelaunchWarningSeconds = .65f;
        [SerializeField, Min(.1f)] private float salvoGap = .8f;
        [SerializeField, Min(1)] private int maxHp = 6;

        public SurfaceToAirMissile Projectile => projectile;
        public float EngagementRange => engagementRange;
        public float LockSeconds => lockSeconds;
        public float ReloadSeconds => reloadSeconds;
        public float PrelaunchWarningSeconds => prelaunchWarningSeconds;
        public float SalvoGap => salvoGap;
        public int MaxHp => maxHp;
        public bool IsConfigured => projectile != null && engagementRange >= 1f &&
            lockSeconds >= .1f && reloadSeconds >= .1f && prelaunchWarningSeconds >= .5f &&
            salvoGap >= .1f && maxHp >= 1;
    }
}
