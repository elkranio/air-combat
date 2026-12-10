using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // ROCK_CLEAN01: explicit retired review packages only. Never infer unused art
    // from a filename alone outside the narrowly named CANYON01B study.
    public static class RockReviewCleanup
    {
        private const string Root = "Assets/_Project/";
        private const string Scenes = Root + "Scenes/Sandboxes/";
        private const string Art = Root + "Art/Environment/";
        private const string Editor = Root + "Editor/";
        private const string Runtime = Root + "Scripts/Scenes/";
        private const string Self = Editor + "RockReviewCleanup.cs";
        private const string Handoff = "HANDOFF.md";
        private const string SharedRock01 = Editor + "RockShapeReviewAuthoring.cs";
        private static readonly string[] Fixed = {
            Scenes + "RockShapeReview01B.unity", Art + "RockShapeReview01B",
            Scenes + "RockCanyonAnatomySandbox.unity", Art + "RockCanyonAnatomy03B",
            Editor + "RockCanyonAnatomyAuthoring.cs", Runtime + "RockCanyonAnatomyReview.cs",
            Scenes + "RockCanyonDirectionalSandbox.unity", Art + "RockCanyonDirectional03B2",
            Editor + "RockCanyonAnatomyDirectional.cs", Runtime + "RockCanyonDirectionalReview.cs",
            Scenes + "RockCanyonMonolithicSandbox.unity", Art + "RockCanyonMonolithic03B3",
            Editor + "RockCanyonMonolithicAuthoring.cs", Runtime + "RockCanyonMonolithicReview.cs",
            Editor + "ROCK03B3_Geometry.json", "Tools/Art/ROCK03B3_Generate.py",
            Scenes + "RockCanyonReliefSandbox.unity", Art + "RockCanyonRelief03C",
            Editor + "RockCanyonReliefAuthoring.cs", Runtime + "RockCanyonReliefReview.cs",
            Editor + "ROCK03C_Geometry.json", "Tools/Art/ROCK03C_Generate.py",
            Scenes + "RockCanyonMassSandbox.unity", Art + "RockCanyonMass03D",
            Editor + "RockCanyonMassAuthoring.cs", Runtime + "RockCanyonMassReview.cs",
            Editor + "ROCK03D_Geometry.json", "Tools/Art/ROCK03D_Generate.py",
            Scenes + "ROCK04 Mountain Wall Review.unity", Art + "Rock04MountainWalls",
            Editor + "ROCK04", Runtime + "Rock04MountainWallReview.cs",
            Scenes + "Rock05BMassifSandbox.unity", Art + "Rock05BMassif",
            Editor + "Rock05BMassifAuthoring.cs", Runtime + "Rock05BReview.cs",
            "Tools/Blender/ROCK05B", "Resources/Blender/ROCK05B"
        };
        private static readonly string[] DiscoveryRoots = {
            Scenes.TrimEnd('/'), Art.TrimEnd('/'), Editor.TrimEnd('/'), Runtime.TrimEnd('/'),
            Root + "Prefabs/Environment", "Assets/Experiments", "Tools/Art", "Tools/Blender", "Resources/Blender"
        };
        private static readonly string[] RetiredDocs = {
            "Docs/ROCK03B.md", "Docs/ROCK03B2.md", "Docs/ROCK03B3.md", "Docs/ROCK03C.md",
            "Docs/ROCK03D.md", "Docs/ROCK04.md", "Docs/ROCK05B.md", "Docs/CANYON01B.md"
        };
        private static readonly string[] Preserved = {
            Scenes + "RockShapeReview01.unity", Scenes + "RockRidgeReview02A.unity",
            Scenes + "RockRidgeReview02B.unity", Scenes + "RockCanyonLoopSandbox.unity",
            Scenes + "Rock05ReferenceSandbox.unity", Scenes + "Rock05CHybridSandbox.unity",
            Scenes + "Rock06ReferenceSandbox.unity", Scenes + "Canyon01SPassSandbox.unity"
        };
        private static readonly StringComparer Ord = StringComparer.OrdinalIgnoreCase;
        private const string RetiredNote = "> RETIRED by ROCK_CLEAN01 — historical review only. The rejected scene/art may no longer exist; do not reinstall it. See [cleanup and current direction](ROCK_CLEAN01.md).";
        private const string Rock01Note = "> ROCK_CLEAN01: the ROCK01B second comparison is retired. The original ROCK01 scene and art are retained as the ROCK02 template dependency. Do not reinstall ROCK01B.";

        private static bool Exists(string p) => File.Exists(p) || Directory.Exists(p);
        private static string Norm(string p) => p.Replace('\\', '/').TrimEnd('/');
        private static bool Under(string path, string root) => Ord.Equals(path, root) || path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
        private static bool InsideAny(string path, IEnumerable<string> roots) => roots.Any(root => Under(path, root));
        private static bool AssetPath(string p) => p.StartsWith("Assets/", StringComparison.Ordinal);
        private static string Key(string p) => Regex.Replace(Path.GetFileNameWithoutExtension(p).ToLowerInvariant(), "[^a-z0-9]", "");
        private static bool CodexName(string p)
        {
            string n = Key(p);
            return n.StartsWith("canyon01b", StringComparison.Ordinal) ||
                   n.StartsWith("canyon01visualvariants", StringComparison.Ordinal) ||
                   n.StartsWith("canyon01variants", StringComparison.Ordinal) ||
                   n.StartsWith("canyonvisualvariants", StringComparison.Ordinal);
        }

        // Walk only explicit study roots; stop at a matched study folder, so no
        // broad shared parent is ever deleted. Never use git status as deletion intent.
        private static void Discover(string folder, List<string> candidates)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder).Select(Norm))
            {
                if (entry.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0) continue;
                if (CodexName(entry)) { candidates.Add(entry); continue; }
                if (Directory.Exists(entry)) Discover(entry, candidates);
            }
        }

        private static string[] Candidates()
        {
            var paths = Fixed.Where(Exists).ToList();
            foreach (string folder in DiscoveryRoots) Discover(folder, paths);
            var result = new List<string>();
            foreach (string path in paths.Distinct(Ord).OrderBy(p => p.Length).ThenBy(p => p, Ord))
                if (!InsideAny(path, result)) result.Add(path);
            // Fail closed on suspicious inputs or a protected scene.
            if (result.Any(p => p.Contains("..") || Path.IsPathRooted(p) ||
                Preserved.Any(keep => Under(keep, p))))
                throw new InvalidOperationException("ROCK_CLEAN01: invalid or protected deletion path.");
            return result.ToArray();
        }

        private static void RequireEditor(bool applying, string[] paths)
        {
            if (!File.Exists("ProjectSettings/ProjectVersion.txt") ||
                !Ord.Equals(Norm(Path.GetFullPath("Assets")), Norm(Path.GetFullPath(Application.dataPath))))
                throw new InvalidOperationException("ROCK_CLEAN01: editor working directory is not the active project.");
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("ROCK_CLEAN01: wait for import/compile and exit Play Mode.");
            if (!applying) return;
            var scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !scene.IsValid() || !scene.isLoaded || scene.isDirty || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("ROCK_CLEAN01: open one clean saved retained scene; no automatic save/discard.");
            if (InsideAny(scene.path, paths))
                throw new InvalidOperationException("ROCK_CLEAN01: open M01 or CANYON01 before deleting the active review.");
            foreach (var buildScene in EditorBuildSettings.scenes)
                if (InsideAny(buildScene.path, paths))
                    throw new InvalidOperationException("ROCK_CLEAN01: candidate in Build Settings: " + buildScene.path);
        }

        private static List<string> Check(string[] paths)
        {
            var issues = new List<string>();
            foreach (string p in paths.Where(AssetPath))
                if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)))
                    issues.Add("Not imported; refresh and wait before cleanup: " + p);
            var all = AssetDatabase.GetAllAssetPaths().Where(AssetPath).ToArray();
            var kept = all.Where(p => !InsideAny(p, paths) && !AssetDatabase.IsValidFolder(p)).ToArray();
            // Unity dependency closure includes serialized references in scenes,
            // prefabs, ScriptableObjects, materials and imported binary assets.
            if (paths.Any(AssetPath))
            {
                var hits = new HashSet<string>(AssetDatabase.GetDependencies(kept, true)
                    .Where(p => InsideAny(p, paths)), Ord);
                if (hits.Count != 0)
                {
                    foreach (string path in hits.OrderBy(p => p, Ord)) issues.Add("Retained asset dependency: " + path);
                    // Identify referencing scenes and prefabs without one call per mesh.
                    foreach (string owner in kept.Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)))
                    {
                        string[] refs = AssetDatabase.GetDependencies(owner, true).Where(hits.Contains).ToArray();
                        if (refs.Length != 0) issues.Add("  " + owner + " -> " + string.Join(", ", refs));
                    }
                }
            }
            // Detect retained source using retired script types or direct paths.
            // The one historical ROCK01B installer is disabled separately below.
            var scriptNames = all.Where(p => p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && InsideAny(p, paths))
                .Select(p => Path.GetFileNameWithoutExtension(p)).Distinct(Ord).ToArray();
            var fileNames = paths.Where(AssetPath).Select(p => Path.GetFileName(p)).Distinct(Ord).ToArray();
            foreach (string source in kept.Where(p => p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !Ord.Equals(p, Self) && File.Exists(p)))
            {
                string code = File.ReadAllText(source);
                foreach (string type in scriptNames)
                    if (Regex.IsMatch(code, @"\b" + Regex.Escape(type) + @"\b")) issues.Add("Retained source mentions " + type + ": " + source);
                foreach (string name in fileNames)
                {
                    if (Ord.Equals(source, SharedRock01) && name.StartsWith("RockShapeReview01B", StringComparison.Ordinal)) continue;
                    if (code.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                        issues.Add("Retained source mentions retired path " + name + ": " + source);
                }
            }
            return issues.Distinct().ToList();
        }

        private static string Report(string[] paths, List<string> issues)
        {
            var report = new StringBuilder("ROCK_CLEAN01\n");
            report.AppendLine("Deletion roots (including their .meta files): " + paths.Length);
            foreach (string p in paths) report.AppendLine("  " + p);
            report.AppendLine("Preserved review/template scenes:");
            foreach (string p in Preserved.Where(Exists)) report.AppendLine("  " + p);
            if (!paths.Any(p => AssetPath(p) && p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) && CodexName(p)) &&
                !paths.Any(p => AssetPath(p) && Directory.Exists(p) && CodexName(p) && Directory.GetFiles(p, "*.unity", SearchOption.AllDirectories).Length > 0))
            {
                report.AppendLine("No explicitly named local CANYON01B scene found; unmatched Codex output is NOT guessed/deleted.");
                if (Directory.Exists(Scenes)) foreach (string scene in Directory.GetFiles(Scenes, "*Canyon*.unity", SearchOption.TopDirectoryOnly).Select(Norm).Where(p => !InsideAny(p, paths) && !Preserved.Contains(p, Ord)))
                    report.AppendLine("  Inspect unmatched canyon scene: " + scene);
            }
            report.AppendLine("Dependency blockers: " + issues.Count);
            foreach (string issue in issues) report.AppendLine(issue);
            return report.ToString();
        }

        private static void LogReport(string report)
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/ROCK_CLEAN01_plan.txt", report);
            Debug.Log(report);
        }

        [MenuItem("Air Combat/Tools/ROCK_CLEAN01 - Preview retired reviews")]
        public static void Plan()
        {
            string[] paths = Candidates(); RequireEditor(false, paths);
            LogReport(Report(paths, Check(paths)));
        }

        private static void CopyFile(string p, string backup)
        {
            if (!File.Exists(p)) return;
            string destination = Path.Combine(backup, p);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(p, destination, false);
        }
        private static void Backup(string p, string backup)
        {
            if (Directory.Exists(p))
            {
                foreach (string file in Directory.GetFiles(p, "*", SearchOption.AllDirectories).Select(Norm)) CopyFile(file, backup);
            }
            else CopyFile(p, backup);
            if (AssetPath(p)) CopyFile(p + ".meta", backup);
        }
        private static void InsertNote(string path, string note)
        {
            if (!File.Exists(path)) return;
            string old = File.ReadAllText(path);
            if (old.Contains(note)) return;
            int end = old.IndexOf('\n');
            File.WriteAllText(path, end < 0 ? old + "\n\n" + note + "\n" : old.Substring(0, end + 1) + "\n" + note + "\n" + old.Substring(end + 1));
        }
        private static void UpdateHandoff(bool codexFound)
        {
            if (!File.Exists(Handoff)) return;
            string old = File.ReadAllText(Handoff);
            if (old.Contains("## RESUME HERE — ROCK_CLEAN01")) return;
            const string marker = "## RESUME HERE";
            int index = old.IndexOf(marker, StringComparison.Ordinal);
            if (index < 0) { Debug.LogWarning("ROCK_CLEAN01: HANDOFF has no resume heading; see Docs/ROCK_CLEAN01.md."); return; }
            string prefix = old.Substring(0, index);
            string previous = old.Substring(index).Replace(marker, "## Previous checkpoint");
            string next = "## RESUME HERE — ROCK_CLEAN01 / existing canyon wall language\n\n" +
                "2026-12-10 | User rejects the latest Codex canyon art and stops expanding the mountain study collection. " +
                "Retire the explicitly rejected review packages; keep CANYON01, existing campaign cliffs, the ROCK03A flight template, and useful ROCK05/05C/06 comparisons. " +
                (codexFound ? "Explicitly named local CANYON01B outputs were included in cleanup. " : "CANYON01B local output was not identified; do not assume it was deleted. ") +
                "Next task: improve joins between our existing cliff sections, selective planar chamfers on sharp edges, modest secondary forms; no new canyon generator, no campaign integration until approved. " +
                "See [cleanup](Docs/ROCK_CLEAN01.md). Previous checkpoints are history, not reinstall instructions.\n\n";
            File.WriteAllText(Handoff, prefix + next + previous);
        }

        [MenuItem("Air Combat/Tools/ROCK_CLEAN01 - Remove retired reviews")]
        public static void Apply()
        {
            string[] paths = Candidates(); RequireEditor(true, paths);
            var issues = Check(paths); string report = Report(paths, issues); LogReport(report);
            if (issues.Count != 0)
                throw new InvalidOperationException("ROCK_CLEAN01: dependency blockers; nothing deleted. Read Temp/ROCK_CLEAN01_plan.txt.");
            if (paths.Length == 0) { Debug.Log("ROCK_CLEAN01: no remaining named deletion targets."); return; }
            // Preserve a byte-for-byte recovery copy even for untracked Codex work.
            string backup = "Library/RockCleanupBackups/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);
            foreach (string p in paths) Backup(p, backup);
            foreach (string p in RetiredDocs.Concat(new[] { Handoff, "Docs/ROCK01.md", SharedRock01, SharedRock01 + ".meta" }).Distinct(Ord)) CopyFile(p, backup);
            File.WriteAllText(Path.Combine(backup, "plan.txt"), report);
            bool codexFound = paths.Any(CodexName);
            // Retire the shared ROCK01B menu/entry point without removing the
            // original installer that ROCK02A still relies on.
            string oldInstaller = File.Exists(SharedRock01) ? File.ReadAllText(SharedRock01) : null;
            const string menu = "[MenuItem(\"Air Combat/Authoring/Rocks/ROCK01B - Install irregular shape studies\")]";
            string retiredInstaller = oldInstaller?.Replace(menu, "[Obsolete(\"ROCK01B retired by ROCK_CLEAN01; do not reinstall.\")]" );
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in paths.OrderBy(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ? 0 : 1))
                {
                    if (AssetPath(path))
                    {
                        if (!AssetDatabase.DeleteAsset(path)) throw new IOException("Could not delete Unity asset: " + path);
                    }
                    else if (Directory.Exists(path)) Directory.Delete(path, true);
                    else if (File.Exists(path)) File.Delete(path);
                }
                if (oldInstaller != null && !string.Equals(oldInstaller, retiredInstaller, StringComparison.Ordinal))
                    File.WriteAllText(SharedRock01, retiredInstaller);
                foreach (string doc in RetiredDocs)
                    if (!Ord.Equals(doc, "Docs/CANYON01B.md") || codexFound) InsertNote(doc, RetiredNote);
                InsertNote("Docs/ROCK01.md", Rock01Note);
                UpdateHandoff(codexFound);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException("ROCK_CLEAN01: stopped after partial cleanup. Recovery backup: " + backup + ". See inner error; do not rerun blindly.", e);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            if (paths.Any(Exists)) throw new IOException("ROCK_CLEAN01: some targets remain; inspect backup and status: " + backup);
            Debug.Log("ROCK_CLEAN01 removed " + paths.Length + " roots. Backup: " + backup + ". Recompile and review git status; no campaign scene saved.");
        }
    }
}
