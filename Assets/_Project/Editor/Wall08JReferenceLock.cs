using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // The accepted scene is a reference, never an installer target. The cleanup
    // is a one-time migration guarded by the pinned Git checkpoint and local-byte hashes.
    public static class Wall08JReferenceLock
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity";
        public const string MeshPath = "Assets/_Project/Art/Environment/Wall08JFullMassif/WALL08J_FullMassif_Exterior.asset";
        public const string TextPath = "Assets/_Project/Editor/Wall08JFullMassifGeometry.txt";
        private const string SceneDir = "Assets/_Project/Scenes/Sandboxes/";
        private const string ArtDir = "Assets/_Project/Art/Environment/";
        private const string EditorDir = "Assets/_Project/Editor/";
        private const string RuntimeDir = "Assets/_Project/Scripts/Scenes/";
        private const string ArtFolder = ArtDir + "Wall08JFullMassif";
        private const string PlanPath = "Library/WallReferenceLock/authorized.json";
        private const string RoofFolder = ArtDir + "Wall06DPlateauRamp";
        private const string RoofMaterial = RoofFolder + "/WALL06D_Plateau.mat";
        private const string H4Text = EditorDir + "Wall08H4EdgeReliefGeometry.txt";
        private const string I4Text = EditorDir + "Wall08I4PlateauReliefGeometry.txt";
        private const string I5Text = EditorDir + "Wall08I5PlateauReliefGeometry.txt";
        private static readonly string[] Protected = { ScenePath, MeshPath, TextPath, RoofMaterial, H4Text, I4Text, I5Text };
        private static readonly string[] ProtectedFiles = {
            ScenePath, ScenePath + ".meta", MeshPath, MeshPath + ".meta", TextPath, TextPath + ".meta", ArtFolder + ".meta",
            RoofMaterial, RoofMaterial + ".meta", RoofFolder + ".meta", H4Text, H4Text + ".meta", I4Text, I4Text + ".meta", I5Text, I5Text + ".meta"
        };

        [Serializable] private sealed class Entry { public string path; public string sha256; }
        [Serializable] private sealed class Plan
        {
            public int version;
            public Entry[] items;
            public string[] retiredScenes, retiredScripts, artFolders, artAssets;
        }

        private static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("CLIFF_LOCK01: " + error);
        }
        private static string Canonical(string path) => path.Replace('\\', '/').TrimEnd('/');
        internal static bool IsProtected(string path, bool includeParents)
        {
            path = Canonical(path);
            if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) path = path.Substring(0, path.Length - 5);
            return Protected.Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase) ||
                (includeParents && p.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)));
        }
        private static bool OldScene(string path) => path != ScenePath && Regex.IsMatch(path,
            "^" + Regex.Escape(SceneDir) + @"Wall0[1-8][^/]*Sandbox\.unity$");
        private static bool OldScript(string path) => Regex.IsMatch(path,
            "^" + Regex.Escape(EditorDir) + @"Wall0[1-8][^/]*Authoring\.cs$") ||
            path == RuntimeDir + "Wall06VisualDiagnostic.cs" || path == RuntimeDir + "Wall08FShoulderReview.cs";
        private static bool OldFolder(string path) => path != ArtFolder && Regex.IsMatch(path,
            "^" + Regex.Escape(ArtDir) + @"Wall0[1-8][^/]+$");
        private static bool OldArt(string path)
        {
            if (IsProtected(path, false) || !path.StartsWith(ArtDir, StringComparison.Ordinal)) return false;
            int slash = path.IndexOf('/', ArtDir.Length);
            return slash >= 0 && OldFolder(path.Substring(0, slash));
        }
        private static bool IsFile(string path) => File.Exists(path) && !AssetDatabase.IsValidFolder(path);
        private static void CheckEditor()
        {
            var active = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && active.IsValid() && active.isLoaded &&
                !active.isDirty && !string.IsNullOrEmpty(active.path),
                "Requires one clean saved Edit Mode scene. Save/discard your own changes explicitly and retry; nothing was saved or discarded here.");
        }
        private static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
        private static void CheckHash(Dictionary<string, string> manifest, string path)
        {
            Require(manifest.TryGetValue(path, out string expected) && File.Exists(path) && Hash(path) == expected,
                "Missing or changed authorized file: " + path + ". Preserve changes; do not delete it.");
        }
        private static void CheckPair(Dictionary<string, string> manifest, string path)
        {
            CheckHash(manifest, path); CheckHash(manifest, path + ".meta");
        }

        [MenuItem("Air Combat/Sandbox/Flight/WALL08J Locked reference")]
        public static void Open()
        {
            CheckEditor();
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null, "Missing protected scene; restore from checkpoint.");
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static void ValidateReference()
        {
            Open();
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var obstacles = roots.SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
            Require(obstacles.Length == 1 && obstacles[0].enabled && obstacles[0].gameObject.activeInHierarchy,
                "Reference must have one active authoritative obstacle.");
            var obstacle = obstacles[0];
            var filters = obstacle.GetComponentsInChildren<MeshFilter>(true);
            Require(filters.Length == 1, "Reference obstacle must contain exactly one mesh filter.");
            var filter = filters[0]; var mesh = filter.sharedMesh; var renderer = filter.GetComponent<MeshRenderer>();
            Require(mesh && mesh.isReadable && AssetDatabase.GetAssetPath(mesh) == MeshPath && mesh.triangles.Length == 6962 * 3 &&
                renderer && renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sharedMaterials.Length == 3 &&
                renderer.sharedMaterials.All(m => m), "Reference mesh/material/renderer contract changed.");
            var materialGuids = renderer.sharedMaterials.Select(m => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))).ToArray();
            Require(materialGuids.SequenceEqual(new[] { "6c40a0ebefc38bf488139dcf9e0e30d5", "194e3e05fbe7d3e478ec4280ae5c713b", "9a8955f14c930a741b614ec03aab0826" }) &&
                AssetDatabase.GetAssetPath(renderer.sharedMaterials[2]) == RoofMaterial, "Reference material bindings changed.");
            for (int i = 0; i < 16; ++i)
                Require(Mathf.Abs(filter.transform.localToWorldMatrix[i] - Matrix4x4.identity[i]) < .0001f, "Reference mesh transform changed.");
            var baked = AssetDatabase.LoadAssetAtPath<TextAsset>(TextPath);
            Require(baked && baked.text.StartsWith("WALL08J 3483 6962", StringComparison.Ordinal), "Missing canonical geometry text.");
            var snapshot = roots.SelectMany(r => r.GetComponentsInChildren<WallRadarSnapshot>(true)).ToArray();
            Require(snapshot.Length == 1 && snapshot[0].enabled, "Reference must retain one enabled baked radar snapshot.");
            var root = snapshot[0].transform;
            Require(obstacle.transform.IsChildOf(root) && root.GetComponentsInChildren<MeshFilter>(true).Length == 1,
                "Unexpected additional massif geometry.");
            new Wall02MeshSculpt(filter, root).Validate("locked WALL08J exterior");
            var serialized = new SerializedObject(snapshot[0]);
            Require(Mathf.Abs(serialized.FindProperty("altitude").floatValue - 78f) < .001f &&
                !serialized.FindProperty("presentationOnly").boolValue, "Expected the saved exact Y78 radar snapshot.");
            void Ref(string name, UnityEngine.Object expected)
            {
                var array = serialized.FindProperty(name);
                Require(array != null && array.isArray && array.arraySize == 1 &&
                    array.GetArrayElementAtIndex(0).objectReferenceValue == expected, "Stale radar snapshot reference: " + name);
            }
            Ref("rocks", obstacle); Ref("filters", filter); Ref("meshes", mesh);
            var hashes = serialized.FindProperty("dependencyHashes");
            Require(hashes != null && hashes.arraySize == 1 && hashes.GetArrayElementAtIndex(0).stringValue ==
                AssetDatabase.GetAssetDependencyHash(MeshPath).ToString(), "Saved radar dependency hash is stale. Investigate import/settings; do not resave the lock blindly.");
            var edges = serialized.FindProperty("edges"); var fill = serialized.FindProperty("fill");
            Require(edges.arraySize > 0 && edges.arraySize % 2 == 0 && fill.arraySize > 0 && fill.arraySize % 3 == 0,
                "Missing exact baked radar geometry.");
            foreach (var transform in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0,
                    "Missing component script on reference object: " + transform.name);
            var sessions = roots.SelectMany(r => r.GetComponentsInChildren<FlightSession>(true)).ToArray();
            Require(sessions.Length == 1, "Expected one reference FlightSession.");
            var player = new SerializedObject(sessions[0]).FindProperty("player").objectReferenceValue as JetAssembly;
            var cheats = player ? player.GetComponent<MissionCheats>() : null;
            Require(cheats && cheats.enabled && cheats.gameObject.activeInHierarchy, "Missing enabled reference player cheats.");
            var options = new SerializedObject(cheats);
            foreach (string n in new[] { "noClip", "tripleSpeed", "infiniteAfterburner" })
                Require(options.FindProperty(n).boolValue, "Missing saved review option: " + n);
            Require(!scene.isDirty, "Reference unexpectedly became dirty. Do not save it.");
            Debug.Log($"CLIFF_LOCK01: saved reference validated: {mesh.triangles.Length / 3} triangles, 1 obstacle, exact Y78 snapshot, {edges.arraySize / 2} outline segments. Runtime registration/contact/profile remain separate checks.");
        }

        public static void Cleanup()
        {
            CheckEditor();
            Require(File.Exists(PlanPath), "Run lock_reference.py prepare first; no authorized deletion manifest.");
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(PlanPath));
            Require(plan != null && plan.version == 1 && plan.items != null && plan.retiredScenes != null &&
                plan.retiredScripts != null && plan.artFolders != null && plan.artAssets != null, "Invalid cleanup manifest.");
            var manifest = plan.items.ToDictionary(e => e.path, e => e.sha256, StringComparer.Ordinal);
            Require(plan.retiredScenes.Length == 28 && plan.retiredScripts.Length == 25 && plan.artAssets.Length == 103 && plan.retiredScenes.All(OldScene) && plan.retiredScripts.All(OldScript) &&
                plan.artFolders.All(OldFolder) && plan.artAssets.All(OldArt) &&
                plan.retiredScenes.Distinct().Count() == plan.retiredScenes.Length, "Manifest exceeds the pinned retired WALL lineage.");
            foreach (var p in ProtectedFiles) CheckHash(manifest, p);
            // Validate and explicitly open the preserved reference before any deletion. Never save it.
            ValidateReference();
            var all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && IsFile(p)).ToArray();
            var retire = new HashSet<string>(plan.retiredScenes.Concat(plan.retiredScripts).Concat(plan.artAssets), StringComparer.Ordinal);
            foreach (var p in all.Where(p => OldScene(p) || OldScript(p) || OldArt(p)))
                Require(retire.Contains(p), "Unexpected local WALL file not authorized for cleanup: " + p);
            foreach (var p in retire.Where(File.Exists)) CheckPair(manifest, p);
            foreach (var folder in plan.artFolders.Where(Directory.Exists)) CheckHash(manifest, folder + ".meta");
            foreach (var buildScene in EditorBuildSettings.scenes)
                Require(!OldScene(buildScene.path), "Retired WALL scene appears in Build Settings: " + buildScene.path);
            Require(!EditorBuildSettings.scenes.Any(s => s.path == ScenePath), "Reference must not be in player Build Settings.");
            // Source names used in code are not necessarily represented as Unity asset dependencies.
            var retiredTypes = plan.retiredScripts.Select(Path.GetFileNameWithoutExtension).ToArray();
            var retiredNames = plan.retiredScenes.Select(Path.GetFileName).ToArray();
            foreach (var p in all.Where(p => p.EndsWith(".cs", StringComparison.Ordinal) && !retire.Contains(p) &&
                p != EditorDir + "Wall08JReferenceLock.cs"))
            {
                string content = File.ReadAllText(p);
                foreach (var name in retiredTypes)
                    Require(!Regex.IsMatch(content, @"\b" + Regex.Escape(name) + @"\b"), "Surviving source references retired type: " + p + " / " + name);
                foreach (var name in retiredNames)
                    Require(!content.Contains(name), "Surviving source references retired scene: " + p + " / " + name);
            }
            // Keep every dependency of every surviving imported Assets file, not just of J.
            // A retained old material can itself depend on another old asset: recursive union covers that.
            var retained = all.Where(p => !retire.Contains(p)).ToArray();
            var live = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < retained.Length; i += 256)
                live.UnionWith(AssetDatabase.GetDependencies(retained.Skip(i).Take(256).ToArray(), true));
            foreach (var p in plan.retiredScenes.Concat(plan.retiredScripts))
                Require(!live.Contains(p), "Retained asset depends on retired scene/script: " + p + ". Cleanup stopped before deletion.");
            var preserve = plan.artAssets.Where(p => File.Exists(p) && live.Contains(p)).ToArray();
            var delete = plan.retiredScenes.Concat(plan.retiredScripts).Concat(plan.artAssets.Where(p => !live.Contains(p)))
                .Where(File.Exists).Distinct().ToArray();
            Require(delete.All(p => !IsProtected(p, true)), "Refusing to delete protected reference or parent.");
            Debug.Log($"CLIFF_LOCK01: dependency preflight passed. Delete {delete.Length} retired assets; preserve {preserve.Length} live older art dependencies:\n" + string.Join("\n", preserve));
            // All potentially failing checks precede deletion. Git checkpoint is the rollback authority
            // if the editor/OS stops partway through. No automatic reset/clean or scene save.
            int removed = 0, empty = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in delete)
                {
                    CheckPair(manifest, p);
                    Require(AssetDatabase.DeleteAsset(p), "Deletion failed after " + removed + " assets: " + p + ". Inspect Git status and recover only from the checkpoint if needed.");
                    ++removed;
                }
                foreach (var folder in plan.artFolders.Where(Directory.Exists))
                {
                    if (Directory.EnumerateFileSystemEntries(folder).Any()) continue;
                    CheckHash(manifest, folder + ".meta");
                    Require(AssetDatabase.DeleteAsset(folder), "Could not remove empty retired folder: " + folder);
                    ++empty;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (var p in ProtectedFiles) CheckHash(manifest, p);
            Debug.Log($"CLIFF_LOCK01: removed {removed} authorized retired assets and {empty} empty art folders; retained {preserve.Length} live art dependencies. Reference unchanged. Recompile, run Verify(), then Git verify; no assets saved.");
        }

        [MenuItem("Air Combat/Tools/Verify WALL08J reference lock")]
        public static void Verify()
        {
            ValidateReference();
            var files = AssetDatabase.GetAllAssetPaths();
            Require(!files.Any(OldScene) && !files.Any(OldScript), "Retired WALL scenes/authoring still present. Inspect cleanup.");
            Debug.Log("CLIFF_LOCK01: one saved WALL reference, no retired WALL scene or authoring tool. Run Git lock check for exact blob hashes.");
        }
    }

    // Protect normal Unity editor operations, including attempts to delete/move an enclosing folder.
    // External filesystem/Git operations require the separate pinned-hash checker.
    internal sealed class Wall08JAssetProtection : AssetModificationProcessor
    {
        private static AssetDeleteResult OnWillDeleteAsset(string assetPath, RemoveAssetOptions options)
        {
            if (!Wall08JReferenceLock.IsProtected(assetPath, true)) return AssetDeleteResult.DidNotDelete;
            Debug.LogError("CLIFF_LOCK01: protected reference cannot be deleted: " + assetPath);
            return AssetDeleteResult.FailedDelete;
        }
        private static AssetMoveResult OnWillMoveAsset(string sourcePath, string destinationPath)
        {
            if (!Wall08JReferenceLock.IsProtected(sourcePath, true) && !Wall08JReferenceLock.IsProtected(destinationPath, true))
                return AssetMoveResult.DidNotMove;
            Debug.LogError("CLIFF_LOCK01: protected reference cannot be moved or overwritten: " + sourcePath + " -> " + destinationPath);
            return AssetMoveResult.FailedMove;
        }
        private static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (string p in paths.Where(p => Wall08JReferenceLock.IsProtected(p, false)))
                Debug.LogError("CLIFF_LOCK01: save refused for immutable reference: " + p + ". Use a derived scene/mesh for changes.");
            return paths.Where(p => !Wall08JReferenceLock.IsProtected(p, false)).ToArray();
        }
    }
}
