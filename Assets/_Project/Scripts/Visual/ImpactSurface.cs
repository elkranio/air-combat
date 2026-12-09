using UnityEngine;

namespace AirCombat
{
    // Put this on a collider's GameObject for a local override, or on its
    // parent for a shared default. The closest authored surface wins.
    [DisallowMultipleComponent]
    public sealed class ImpactSurface : MonoBehaviour
    {
        [SerializeField] private ImpactSurfaceProfile[] profiles;
        private const int FragmentHistoryCapacity = 16;
        private struct FragmentSite
        {
            public Vector3 localPoint;
            public float expiresAt;
            public ImpactSurfaceProfile profile;
        }
        // One bounded history per authored surface, shared by its colliders.
        private readonly FragmentSite[] fragmentSites = new FragmentSite[FragmentHistoryCapacity];
        private int fragmentSiteCount;
        private ImpactFxService historyOwner;
        private int historyVersion;

        internal bool TryReserveFragmentSite(ImpactFxService owner, int version,
            ImpactSurfaceProfile profile, Vector3 worldPoint, float now)
        {
            if (historyOwner != owner || historyVersion != version)
            {
                historyOwner = owner;
                historyVersion = version;
                fragmentSiteCount = 0;
            }
            float radius = profile.fragmentSuppressionRadius;
            float seconds = profile.fragmentSuppressionSeconds;
            if (radius <= 0f || seconds <= 0f) return true;
            Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
            float radiusSquared = radius * radius;
            int expired = -1, oldest = 0;
            for (int i = 0; i < fragmentSiteCount; i++)
            {
                var site = fragmentSites[i];
                if (site.expiresAt <= now)
                {
                    if (expired < 0) expired = i;
                }
                else if (site.profile == profile && (site.localPoint - localPoint).sqrMagnitude <= radiusSquared)
                    return false; // Do not move or extend a site's cooldown on suppressed hits.
                if (site.expiresAt < fragmentSites[oldest].expiresAt) oldest = i;
            }
            int slot = expired >= 0 ? expired :
                fragmentSiteCount < FragmentHistoryCapacity ? fragmentSiteCount++ : oldest;
            fragmentSites[slot] = new FragmentSite
            { localPoint = localPoint, expiresAt = now + seconds, profile = profile };
            return true;
        }

        private void OnDisable() { fragmentSiteCount = 0; }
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
