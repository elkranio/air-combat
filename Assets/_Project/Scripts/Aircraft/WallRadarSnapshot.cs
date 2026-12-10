using System;
using UnityEngine;

namespace AirCombat
{
    // An opt-in, stationary, scene-local radar cache. No changes to the rock
    // colliders, renderers, flight collision or projectile geometry.
    [DisallowMultipleComponent]
    public sealed class WallRadarSnapshot : MonoBehaviour
    {
        [SerializeField] private float altitude = 78f;
        [SerializeField] private Vector2[] edges;
        [SerializeField] private Vector2[] fill;
        [SerializeField] private RadarTerrainObstacle[] rocks;
        [SerializeField] private MeshFilter[] filters;
        [SerializeField] private Mesh[] meshes;
        [SerializeField] private Matrix4x4[] matrices;
        [SerializeField] private string[] dependencyHashes;
        [SerializeField] private bool presentationOnly;
        private bool registered;

#if UNITY_EDITOR
        public void Configure(float y, Vector2[] outline, Vector2[] triangles,
            RadarTerrainObstacle[] obstacles, MeshFilter[] sources, bool radarOnly = false)
        {
            presentationOnly = radarOnly; altitude = y; edges = outline; fill = triangles; rocks = obstacles; filters = sources;
            meshes = new Mesh[filters.Length]; matrices = new Matrix4x4[filters.Length];
            dependencyHashes = new string[filters.Length];
            for (int i = 0; i < filters.Length; i++)
            {
                meshes[i] = filters[i].sharedMesh;
                matrices[i] = filters[i].transform.localToWorldMatrix;
                dependencyHashes[i] = UnityEditor.AssetDatabase.GetAssetDependencyHash(
                    UnityEditor.AssetDatabase.GetAssetPath(meshes[i])).ToString();
            }
        }
#endif
        private void Start()
        {
            // All scene OnEnable registrations have completed. Read-only validation
            // is intentionally done once, not on HUD rebuilds or during flight.
            if (!MatchesSources() || !TerrainSectionUnion.RegisterSandboxBaked(
                gameObject.scene, altitude, edges, fill, rocks.Length, presentationOnly))
            {
                Debug.LogWarning("WALL04R: baked radar snapshot missing or stale; using ordinary per-rock radar. Re-bake in Edit Mode.", this);
                return;
            }
            registered = true;
            Debug.Log($"WALL04R: active Y{altitude:F1} union ({(presentationOnly ? "2-unit radar-only grid" : "exact")}), {rocks.Length} source rocks, {edges.Length/2} outline segments, {fill.Length/3} fill triangles.", this);
        }

        private bool MatchesSources()
        {
            if (rocks == null || rocks.Length == 0 || filters == null || meshes == null || matrices == null ||
                filters.Length == 0 || filters.Length != meshes.Length || filters.Length != matrices.Length) return false;
            var scene = gameObject.scene;
            foreach (var rock in rocks)
                if (!rock || rock.gameObject.scene != scene || !rock.isActiveAndEnabled || !RadarTerrainObstacle.Active.Contains(rock)) return false;
            // Reject changes in the source hierarchy, not just a changed count of
            // obstacles. No shared meshes are modified or replaced by this check.
            int total = 0;
            foreach (var rock in rocks)
                foreach (var filter in rock.GetComponentsInChildren<MeshFilter>())
                {
                    total++;
                    if (Array.IndexOf(filters, filter) < 0) return false;
                }
            if (total != filters.Length) return false;
            for (int i = 0; i < filters.Length; i++)
            {
                var f = filters[i];
                if (!f || f.gameObject.scene != scene || !f.gameObject.activeInHierarchy || !meshes[i] || f.sharedMesh != meshes[i]) return false;
                var actual = f.transform.localToWorldMatrix;
                for (int k = 0; k < 16; k++)
                    if (Mathf.Abs(actual[k] - matrices[i][k]) > .0001f) return false;
#if UNITY_EDITOR
                if (dependencyHashes == null || dependencyHashes.Length != filters.Length ||
                    UnityEditor.AssetDatabase.GetAssetDependencyHash(UnityEditor.AssetDatabase.GetAssetPath(meshes[i])).ToString() != dependencyHashes[i]) return false;
#endif
            }
            return true;
        }

        private void OnDisable()
        {
            if (registered) TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);
            registered = false;
        }
    }
}
