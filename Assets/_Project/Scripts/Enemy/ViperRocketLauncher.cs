using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Owns only Viper's four cosmetic stores and its own live projectile list.
    internal sealed class ViperRocketLauncher
    {
        private readonly Transform owner;
        private readonly ViperRocketProjectile prefab;
        private readonly ViperCombatSettings settings;
        private readonly PlayerHitPoints player;
        private readonly List<ViperRocketProjectile> live = new List<ViperRocketProjectile>();
        private readonly Transform[] bodies = new Transform[4];
        private readonly Transform[] collars = new Transform[4];
        private readonly Vector3[] localMuzzles = new Vector3[4];
        private Transform aircraft;
        private ViperRocketSmoke smoke;
        private int loadedCount;
        private static readonly int[] FireOrder = { 1, 2, 0, 3 };
        internal int LiveCount => live.Count;
        internal int LoadedCount => loadedCount;

        internal ViperRocketLauncher(Transform owner, ViperRocketProjectile prefab,
            ViperCombatSettings settings, PlayerHitPoints player)
        { this.owner = owner; this.prefab = prefab; this.settings = settings; this.player = player; }

        internal bool Bind(Transform source, Transform visual)
        {
            aircraft = source;
            string[] names = { "L rocket 2", "L rocket 1", "R rocket 1", "R rocket 2" };
            // Sort by actual lateral mount coordinate below, not by authored numbering.
            for (int i = 0; i < names.Length; i++)
            {
                var body = visual.Find(names[i]);
                var collar = visual.Find(names[i] + " collar");
                var mesh = body ? body.GetComponent<MeshFilter>() : null;
                if (!body || !collar || !mesh || !mesh.sharedMesh) return false;
                bodies[i] = body; collars[i] = collar;
                var bounds = mesh.sharedMesh.bounds;
                var p = bounds.center; p.z = bounds.max.z;
                localMuzzles[i] = aircraft.InverseTransformPoint(body.TransformPoint(p));
            }
            for (int i = 0; i < 3; i++) for (int j = i + 1; j < 4; j++)
            {
                if (localMuzzles[i].x <= localMuzzles[j].x) continue;
                var p = localMuzzles[i]; localMuzzles[i] = localMuzzles[j]; localMuzzles[j] = p;
                var b = bodies[i]; bodies[i] = bodies[j]; bodies[j] = b;
                var c = collars[i]; collars[i] = collars[j]; collars[j] = c;
            }
            Reload(); return true;
        }

        internal void Reload()
        {
            if (!aircraft) return;
            loadedCount = 4;
            for (int i = 0; i < 4; i++)
            { bodies[i].gameObject.SetActive(true); collars[i].gameObject.SetActive(true); }
        }

        internal bool FireOne()
        {
            if (loadedCount <= 0 || !aircraft || !prefab) return false;
            int i = FireOrder[4 - loadedCount];
            Vector3 forward = aircraft.forward;
            Vector3 start = aircraft.TransformPoint(localMuzzles[i]);
            start.y = aircraft.position.y;
            var shot = Object.Instantiate(prefab, start, Quaternion.LookRotation(forward, Vector3.up), owner);
            if (smoke == null) smoke = new ViperRocketSmoke(owner);
            shot.Launch(forward, settings, smoke);
            live.Add(shot);
            loadedCount--;
            bodies[i].gameObject.SetActive(false); collars[i].gameObject.SetActive(false);
            return true;
        }

        internal void Tick(float dt)
        {
            var hitbox = player ? player.GetComponent<BoxCollider>() : null;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var rocket = live[i];
                if (rocket && rocket.Step(dt, player, hitbox)) continue;
                if (rocket) { rocket.gameObject.SetActive(false); Object.Destroy(rocket.gameObject); }
                live.RemoveAt(i);
            }
        }

        internal void Detach() { aircraft = null; loadedCount = 0; }
        internal void Clear()
        {
            Detach();
            foreach (var rocket in live)
                if (rocket) { rocket.gameObject.SetActive(false); Object.Destroy(rocket.gameObject); }
            live.Clear();
            smoke?.Dispose();
            smoke = null;
        }
    }
}
