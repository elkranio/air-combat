using UnityEngine;

namespace AirCombat
{
    // Put this on a collider's GameObject for a local override, or on its
    // parent for a shared default. The closest authored surface wins.
    [DisallowMultipleComponent]
    public sealed class ImpactSurface : MonoBehaviour
    {
        [SerializeField] private ImpactSurfaceProfile[] profiles;
        public void Configure(ImpactSurfaceProfile profile) => profiles = new[] { profile };
        internal ImpactSurfaceProfile Resolve(ImpactWeaponKind weapon)
        {
            if (profiles != null)
                foreach (var profile in profiles)
                    if (profile && profile.weapon == weapon) return profile;
            return null;
        }
    }
}
