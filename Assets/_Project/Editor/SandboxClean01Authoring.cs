using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Retire only pre-authorized old review scenes and their dedicated map assets.
    // No mesh, material, prefab, generator, campaign, or active review asset is removed.
    public static class SandboxClean01Authoring
    {
        const string PlanPath = "Library/TridentElite/SandboxClean01/plan.json";
        const string Scenes = "Assets/_Project/Scenes/Sandboxes/";
        const string Maps = "Assets/_Project/Generated/MissionMaps/";
        [Serializable] sealed class Entry { public string path, sha256, metaSha256, guid; }
        [Serializable] sealed class Plan { public string commit; public Entry[] entries; }
        static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("SANDBOX_CLEAN01: " + message); }
        static string Hash(string path)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
        static HashSet<string> Allowed()
        {
            var a = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in new[] {"M01MountainContextSandbox", "M01MountainLayoutSandbox", "M01MountainMassSandbox",
                "RidgePolishGreenBeltSandbox", "RidgePolishHierarchySandbox", "RidgePolishSlopeGrammarSandbox", "RidgePolishTreesSandbox",
                "Rock05ReferenceSandbox", "RockRidgeReview02A", "RockRidgeReview02B", "RockShapeReview01"})
                a.Add(Scenes + name + ".unity");
            for (int i = 1; i <= 11; i++) a.Add(Scenes + "Ridge" + i.ToString("00") + "GreenDividerSandbox.unity");
            foreach (var n in new[] {"M01MountainContextSandbox_ee5e0806", "M01MountainLayoutSandbox_aa2dec47", "M01MountainMassSandbox_ba7b9416"})
                a.Add(Maps + n + ".asset");
            return a;
        }
        static Plan Audit()
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                 PrefabStageUtility.GetCurrentPrefabStage() == null && SceneManager.sceneCount == 1 && s.isLoaded && !s.isDirty &&
                 !string.IsNullOrEmpty(s.path), "open one retained clean saved scene in idle Edit Mode");
            Need(File.Exists(PlanPath), "run Tools/Unity/SandboxClean01/prepare.py first");
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(PlanPath));
            var allowed = Allowed();
            Need(plan != null && plan.entries != null && plan.entries.Length == allowed.Count &&
                 allowed.SetEquals(plan.entries.Select(e => e.path)), "authorization does not match exact whitelist");
            Need(!allowed.Contains(s.path), "active scene is a deletion candidate; open a retained scene");
            foreach (var e in plan.entries)
            {
                Need(File.Exists(e.path) && File.Exists(e.path + ".meta"), "missing candidate: " + e.path);
                Need(Hash(e.path) == e.sha256 && Hash(e.path + ".meta") == e.metaSha256, "candidate changed after prepare: " + e.path);
                Need(AssetDatabase.AssetPathToGUID(e.path) == e.guid && AssetDatabase.LoadMainAssetAtPath(e.path), "candidate not imported: " + e.path);
            }
            Need(!EditorBuildSettings.scenes.Any(x => allowed.Contains(x.path)), "candidate is in Build Settings (including disabled scenes)");
            var retained = AssetDatabase.GetAllAssetPaths().Where(p =>
                (p.StartsWith("Assets/", StringComparison.Ordinal) || p.StartsWith("Packages/", StringComparison.Ordinal)) &&
                !AssetDatabase.IsValidFolder(p) && !allowed.Contains(p)).ToArray();
            // Direct dependencies across ALL retained assets cover transitive references too.
            var hits = AssetDatabase.GetDependencies(retained, false).Where(allowed.Contains).Distinct().ToArray();
            if (hits.Length > 0)
            {
                var hitSet = new HashSet<string>(hits);
                var users = retained.Where(p => AssetDatabase.GetDependencies(p, false).Any(hitSet.Contains));
                throw new InvalidOperationException("SANDBOX_CLEAN01: retained dependencies on " + string.Join(", ", hits) + " from " + string.Join(", ", users));
            }
            Debug.Log("SANDBOX_CLEAN01: 25 authorized assets; no retained imported dependencies or Build Settings entries. Active scene remains " + s.path);
            return plan;
        }
        [MenuItem("Air Combat/Tools/Sandbox Cleanup 01/Audit only")]
        public static void Validate() { Audit(); }
        [MenuItem("Air Combat/Tools/Sandbox Cleanup 01/Remove retired scenes and maps")]
        public static void Apply()
        {
            var plan = Audit();
            string backup = "Library/TridentElite/SandboxClean01/Backup_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);
            var files = plan.entries.SelectMany(e => new[] { e.path, e.path + ".meta" }).ToArray();
            foreach (var p in files)
            {
                string target = Path.Combine(backup, p);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(p, target, false);
            }
            File.Copy(PlanPath, Path.Combine(backup, "plan.json"));
            try
            {
                foreach (var e in plan.entries)
                    Need(AssetDatabase.DeleteAsset(e.path), "delete refused: " + e.path);
                Need(files.All(p => !File.Exists(p)), "not all authorized files removed");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                File.Delete(PlanPath);
                Debug.Log("SANDBOX_CLEAN01 COMPLETE: 22 old scenes + 3 old maps removed. Recovery commit " + plan.commit + "; local backup " + backup + ". Inspect git status; no automatic commit or scene save.");
            }
            catch (Exception original)
            {
                try
                {
                    foreach (var p in files) File.Copy(Path.Combine(backup, p), p, true);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
                catch (Exception restore)
                {
                    throw new InvalidOperationException("SANDBOX_CLEAN01 failed; backup at " + backup + "; restore also failed: " + restore, original);
                }
                throw;
            }
        }
    }
}
