using UnityEngine;

namespace AirCombat
{
    // M04-only composition. Shared SAM owns acquisition, salvo timing and missiles.
    [DisallowMultipleComponent]
    public sealed class M04BastionDefense : MonoBehaviour
    {
        [SerializeField] private GameObject[] siteVisuals;
        [SerializeField] private BastionSamLoadout loadout;
        private SurfaceToAirLauncher[] sites = System.Array.Empty<SurfaceToAirLauncher>();
        private BoxCollider[] boxes;
        private Transform[] yawRoots;
        private int[] previousHp;
        private AircraftRadar radar;
        private CombatHitFeedback feedback;
        private EnemyMissileThreatHud warnings;
        private bool bound, armed;

        internal SurfaceToAirLauncher[] Sites => sites;
        public string Status
        {
            get
            {
                int alive = 0, shots = 0;
                foreach (var site in sites)
                {
                    if (!site) continue;
                    if (!site.IsDown) alive++;
                    shots += site.LaunchedCount;
                }
                return $"BASTION {alive}/{sites.Length} | SAM {shots}";
            }
        }

#if UNITY_EDITOR
        public void ConfigureForAuthoring(GameObject[] visuals, BastionSamLoadout weapon)
        { siteVisuals = visuals; loadout = weapon; }
#endif
        internal bool Bind(PlayerHitPoints player, AircraftRadar sensor, Camera view, CombatHitFeedback hitFeedback)
        {
            if (!player || !sensor || !view || !hitFeedback || !loadout || !loadout.IsConfigured ||
                loadout.MaxHp != 6 || siteVisuals == null || (siteVisuals.Length != 4 && siteVisuals.Length != 6)) return false;
            // Validate every authored instance before adding runtime components.
            foreach (var visual in siteVisuals)
                if (!visual || !visual.transform.Find("Visual/Yaw/Left") || !visual.transform.Find("Visual/Yaw/Right") ||
                    visual.GetComponent<SurfaceToAirLauncher>() || visual.GetComponentsInChildren<Renderer>(true).Length == 0)
                    return false;
            radar = sensor; feedback = hitFeedback;
            sites = new SurfaceToAirLauncher[siteVisuals.Length];
            boxes = new BoxCollider[sites.Length]; yawRoots = new Transform[sites.Length]; previousHp = new int[sites.Length];
            for (int i = 0; i < sites.Length; i++)
            {
                var root = siteVisuals[i];
                // The visual prefab has no damage receiver. Derive a single root
                // hitbox from its renderers in the authored, unrotated site pose.
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                Bounds local = new Bounds(root.transform.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
                foreach (var renderer in renderers)
                {
                    Bounds b = renderer.bounds;
                    for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                        local.Encapsulate(root.transform.InverseTransformPoint(b.center + Vector3.Scale(b.extents,new Vector3(x,y,z))));
                }
                var box = root.GetComponent<BoxCollider>();
                if (!box) box = root.AddComponent<BoxCollider>();
                box.center = local.center; box.size = local.size + Vector3.one * .5f; box.isTrigger = false;
                boxes[i] = box;
                yawRoots[i] = root.transform.Find("Visual/Yaw");
                var site = root.AddComponent<SurfaceToAirLauncher>(); sites[i] = site;
                if (!site.BindBastion(loadout, player.transform, player, radar))
                { Stop(); return false; }
                radar.Register(site);
            }
            warnings = GetComponent<EnemyMissileThreatHud>();
            if (!warnings) warnings = gameObject.AddComponent<EnemyMissileThreatHud>();
            warnings.BindSam(view, player.transform, sites);
            bound = true;
            return true;
        }

        internal bool Restart(JdamLauncher jdam)
        {
            if (!bound || !jdam) return false;
            Stop();
            for (int i = 0; i < sites.Length; i++)
            {
                yawRoots[i].gameObject.SetActive(true); boxes[i].enabled = true;
                sites[i].ResetEncounter(); previousHp[i] = sites[i].Hp;
                if (!jdam.Register(sites[i])) { Stop(); return false; }
            }
            Physics.SyncTransforms();
            return true;
        }

        internal void Arm()
        {
            if (!bound || armed) return;
            armed = true;
            foreach (var site in sites) if (site && !site.IsDown) site.SetArmed(true);
        }

        internal void Tick()
        {
            if (!bound) return;
            for (int i = 0; i < sites.Length; i++)
            {
                var site = sites[i];
                if (!site || site.Hp == previousHp[i]) continue;
                previousHp[i] = site.Hp;
                feedback.EmitInterceptionBurst(boxes[i].bounds.center, Vector3.up);
                if (!site.IsDown) continue;
                // Visual wreck: keep the fixed foundation and launcher owner alive.
                // Existing airborne missiles finish normally after site destruction.
                site.SetArmed(false);
                yawRoots[i].gameObject.SetActive(false);
                boxes[i].enabled = false;
            }
        }

        internal void Stop()
        {
            armed = false;
            foreach (var site in sites)
            {
                if (!site) continue;
                site.SetArmed(false); site.CancelProjectiles();
            }
        }

        private void OnDisable() => Stop();
        private void OnDestroy()
        {
            Stop();
            foreach (var site in sites) if (site) radar?.Unregister(site);
        }
    }
}
