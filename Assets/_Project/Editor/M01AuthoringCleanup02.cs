using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // One-shot M01 review retirement. No terrain art or shared runtime deletion.
    public static class M01AuthoringCleanup02
    {
        const string Root = "Assets/_Project/";
        const string Scenes = Root + "Scenes/Sandboxes/";
        const string Maps = Root + "Generated/MissionMaps/";
        const string Editor = Root + "Editor/";
        const string Self = Editor + "M01AuthoringCleanup02.cs";
        const string Recovery = "786e898c7dd75a0f4103b4ad24ef97c24eb850fa";
        const string Local = "Library/TridentElite/AuthoringCleanup02/";
        const string Handoff = "HANDOFF.md";
        const string Archive = "Docs/Archive/README.md";
        const string Doc = "Docs/AUTHORING_CLEANUP02.md";
        // Explicit saved scene/map pairs, not a prefix-based deletion.
        static readonly string[] RetiredPairs = {
            "M01Massif01Sandbox_9be46c69", "M01Massif02BSandbox_97ac589d",
            "M01Massif02Sandbox_a0cb1fe1", "M01MassifEast01Sandbox_0fdc6934",
            "M01MassifEast02BSandbox_f084565c", "M01MassifEast02CSandbox_44946b30",
            "M01MassifEast02CTrialASandbox_680e8b7a", "M01MassifEast02CTrialBSandbox_96d3997b",
            "M01MassifEast02CTrialCSandbox_c9e4126b", "M01MassifEast02D1Sandbox_8f9802ed",
            "M01MassifEast02D2Sandbox_4f536728", "M01MassifEast02D2_POLISH01Sandbox_2d81a9aa",
            "M01MassifEast02D2_ROCK_COLOR02Sandbox_9ebbb851", "M01MassifEast02D3Sandbox_0f3fc05f",
            "M01MassifEast02Sandbox_0433356d", "M01MassifLayout01Sandbox_4ac2ea3f",
            "M01MassifLightDebug01Sandbox_627fa547", "M01MassifShoulder01Sandbox_e99157be"
        };
        // All these files have one public authoring class; removal requires the
        // retained-source and Unity dependency checks below. No runtime scripts.
        static readonly string[] RetiredAuthoring = {
            "M01Massif01Authoring", "M01Massif02Authoring", "M01Massif02BAuthoring",
            "M01MassifEast01Authoring", "M01MassifEast02Authoring", "M01MassifEast02BAuthoring",
            "M01MassifEast02CAuthoring", "M01MassifEast02CTrialAuthoring", "M01MassifLayout01Authoring",
            "M01MassifLightDebug01Authoring", "M01MassifShoulder01Authoring", "M01RockColor02Authoring"
        };
        // Keep code, APIs and original GUIDs for historical generators/active
        // derived assets; only unregister obsolete menu commands.
        static readonly string[] HideMenus = {
            "M01MassifEast02DAuthoring",
            "Mission01MountainChunk01Authoring", "Mission01MountainChunk02Authoring",
            "Mission01MountainChunk02APaintAuthoring", "Mission01MountainChunk02BShapeAuthoring",
            "Mission01MountainChunk02CSharpAuthoring", "Mission01MountainChunk02DAuthoring",
            "Mission01MountainChunk02EAuthoring", "Mission01MountainChunk02FAuthoring",
            "Mission01MountainChunk02GAuthoring", "Mission01MountainChunk02G2Authoring",
            "Mission01MountainChunk02G3Authoring", "Mission01MountainChunk03Authoring",
            "Mission01MountainChunk04Authoring", "Mission01MountainContextAuthoring",
            "Mission01MountainLayoutAuthoring", "Mission01MountainMassAuthoring",
            "Mission01MountainNorthAuthoring", "Mission01MountainNorthCompleteAuthoring",
            "Mission01MountainSouthAuthoring", "Mission01MountainRidge02Authoring",
            "Ridge01Authoring", "Ridge02Authoring", "Ridge03Authoring", "Ridge04Authoring",
            "Ridge04PaletteAuthoring", "Ridge05Authoring", "Ridge06Authoring", "Ridge07Authoring",
            "Ridge08Authoring", "Ridge09Authoring", "Ridge10Authoring", "Ridge11Authoring",
            "RidgeGreenBeltAuthoring", "RidgeHierarchyAuthoring", "RidgeSlopeGrammarAuthoring", "RidgeTreesAuthoring"
        };
        static readonly string[] MustKeep = {
            Scenes + "Wall08JFullMassifSandbox.unity", Scenes + "RidgeAcceptedGreenDividerSandbox.unity",
            Scenes + "M01MountainAuthoringSandbox.unity", Scenes + "M01MassifEast02D2_POLISH02Sandbox.unity",
            Scenes + "M01MassifStrip01Sandbox.unity", Maps + "M01MassifEast02D2_POLISH02Sandbox_ac3f82ae.asset",
            Maps + "M01MassifStrip01Sandbox_8846f8cf.asset", Editor + "M01MassifStrip01Authoring.cs",
            Editor + "Mission01MountainLayoutCorrect02Authoring.cs", Editor + "Wall08JReferenceLock.cs"
        };
        static readonly Regex MenuAttribute = new Regex(@"\[\s*(?:UnityEditor\.)?MenuItem\s*\((?:[^""()\[\]]|""(?:\\.|[^""\\])*"")*\)\s*\]", RegexOptions.CultureInvariant);
        static readonly Regex RemainingMenu = new Regex(@"\[\s*(?:UnityEditor\.)?MenuItem\b", RegexOptions.CultureInvariant);
        static string Norm(string p) => p.Replace('\\', '/');
        static void Need(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException("AUTHORING_CLEANUP02: " + error);
        }
        static bool Mention(string code, string token) => Regex.IsMatch(code, @"\b" + Regex.Escape(token) + @"\b");
        static string Digest(string path)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
        }
        static string[] PathsForPairs() => RetiredPairs.SelectMany(p => new[] {
            Scenes + p.Substring(0, p.LastIndexOf('_')) + ".unity", Maps + p + ".asset"
        }).ToArray();
        static void RequireEditor(HashSet<string> candidates)
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && PrefabStageUtility.GetCurrentPrefabStage() == null &&
                 SceneManager.sceneCount == 1 && s.isLoaded && !s.isDirty && !string.IsNullOrEmpty(s.path),
                 "open one clean saved retained scene in idle Edit Mode");
            Need(!candidates.Contains(s.path), "active scene is retired; open saved STRIP01 first");
            Need(!EditorBuildSettings.scenes.Any(x => candidates.Contains(x.path)), "retired scene in Build Settings");
            Need(MustKeep.All(File.Exists), "expected retained baseline missing");
            Need(!candidates.Overlaps(MustKeep), "protected baseline in deletion set");
        }
        sealed class Plan
        {
            public readonly HashSet<string> Delete = new HashSet<string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> Edit = new Dictionary<string, string>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> Hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            public readonly List<string> Notes = new List<string>();
            public int MenuCount;
            public string Report() => "AUTHORING_CLEANUP02 / recovery " + Recovery + "\n" +
                "Delete: " + Delete.Count(p => p.EndsWith(".unity")) + " scenes, " + Delete.Count(p => p.EndsWith(".asset")) +
                " maps, " + Delete.Count(p => p.EndsWith(".cs")) + " editor scripts (plus their .meta files).\n" +
                "Remove " + MenuCount + " obsolete menu attributes from retained code.\n" +
                string.Join("\n", Delete.OrderBy(p => p).Select(p => "DELETE " + p)) + "\n" +
                string.Join("\n", Edit.Keys.OrderBy(p => p).Select(p => "EDIT " + p)) + "\n" + string.Join("\n", Notes);
        }
        static IEnumerable<string> LocalCodePaths()
        {
            foreach (string dir in new[] {"Assets", "Packages", "Tools/Unity"})
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string path in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                {
                    string p = Norm(path), ext = Path.GetExtension(p).ToLowerInvariant();
                    if (p != Self && (ext == ".cs" || ext == ".py" || ext == ".sh" || ext == ".ps1" || ext == ".bat" || ext == ".cmd"))
                        yield return p;
                }
            }
        }
        static HashSet<string> RetainedDependencies(string[] paths, HashSet<string> exclude)
        {
            var kept = paths.Where(p => !exclude.Contains(p) && !AssetDatabase.IsValidFolder(p)).ToArray();
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in Enumerable.Range(0, (kept.Length + 255) / 256))
                result.UnionWith(AssetDatabase.GetDependencies(kept.Skip(group * 256).Take(256).ToArray(), false));
            return result;
        }
        static Plan MakePlan()
        {
            var plan = new Plan();
            var pairs = PathsForPairs();
            Need(pairs.Length == 36 && pairs.Distinct().Count() == pairs.Length, "incorrect scene/map whitelist");
            plan.Delete.UnionWith(pairs);
            var authoring = RetiredAuthoring.Select(n => Editor + n + ".cs").ToArray();
            plan.Delete.UnionWith(authoring);
            RequireEditor(plan.Delete);
            foreach (string p in plan.Delete)
            {
                Need(File.Exists(p) && File.Exists(p + ".meta"), "missing candidate: " + p);
                Need(Regex.IsMatch(File.ReadAllText(p + ".meta"), @"(?m)^guid: [0-9a-f]{32}\s*$") &&
                    AssetDatabase.LoadMainAssetAtPath(p), "candidate not correctly imported: " + p);
            }
            var all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) ||
                                                                  p.StartsWith("Packages/", StringComparison.Ordinal)).ToArray();
            var code = LocalCodePaths().Distinct().ToDictionary(p => p, File.ReadAllText, StringComparer.Ordinal);
            // Fixed point: if a retained source or imported asset needs an old
            // authoring class, keep its whole file and reconsider its dependencies.
            bool changed;
            do
            {
                changed = false;
                var deps = RetainedDependencies(all, plan.Delete);
                foreach (string p in authoring.Where(plan.Delete.Contains).ToArray())
                {
                    string name = Path.GetFileNameWithoutExtension(p);
                    // Do not infer safety for a file with additional public/internal types.
                    var declarations = Regex.Matches(code[p], @"(?m)^\s*(?:public|internal)\s+(?:(?:static|sealed|abstract|partial|readonly)\s+)*(?:class|struct|enum|interface)\s+(\w+)");
                    var users = code.Where(kv => !plan.Delete.Contains(kv.Key) && Mention(kv.Value, name)).Select(kv => kv.Key).ToArray();
                    if (declarations.Count != 1 || declarations[0].Groups[1].Value != name || deps.Contains(p) || users.Length != 0)
                    {
                        plan.Delete.Remove(p); changed = true;
                        plan.Notes.Add("KEEP SCRIPT " + p + " (dependency/type guard) " + string.Join(", ", users));
                    }
                }
            } while (changed);
            var finalDeps = RetainedDependencies(all, plan.Delete);
            var blocked = plan.Delete.Where(finalDeps.Contains).ToArray();
            if (blocked.Length != 0)
            {
                var owners = all.Where(p => !plan.Delete.Contains(p) && !AssetDatabase.IsValidFolder(p) &&
                    AssetDatabase.GetDependencies(p, false).Intersect(blocked).Any()).ToArray();
                throw new InvalidOperationException("AUTHORING_CLEANUP02 retained imported dependencies: " + string.Join(", ", blocked) +
                    " from " + string.Join(", ", owners));
            }
            // Retire exact obsolete scene gates in the editor-only warning review.
            // Stage the edit in the plan: Preview must not modify runtime source.
            const string warningPath = Root + "Scripts/Visual/TerrainWarningProjectionReview.cs";
            Need(code.TryGetValue(warningPath, out string oldWarning), "warning review source missing");
            string warning = oldWarning.Replace("\r\n", "\n");
            string oldGate = @"        internal static bool IsReviewScene(Scene scene) => Application.isPlaying &&
            (scene.path == Sandbox || scene.path == ""Assets/_Project/Scenes/Sandboxes/M01Massif01Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01Massif02Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01Massif02BSandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifLayout01Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifEast01Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifEast02Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifEast02BSandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifEast02CSandbox.unity"" ||
             M01Massif02Review.IsEast02CTrial(scene.path) || M01Massif02Review.IsEast02DStudy(scene.path));".Replace("\r\n", "\n");
            string newGate = @"        internal static bool IsReviewScene(Scene scene) => Application.isPlaying &&
            (scene.path == Sandbox ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifEast02D2_POLISH02Sandbox.unity"" ||
             scene.path == ""Assets/_Project/Scenes/Sandboxes/M01MassifStrip01Sandbox.unity"");".Replace("\r\n", "\n");
            Need(warning.IndexOf(oldGate, StringComparison.Ordinal) >= 0 &&
                 warning.IndexOf(oldGate, StringComparison.Ordinal) == warning.LastIndexOf(oldGate, StringComparison.Ordinal),
                 "warning review scene gate changed; reconcile explicitly before cleanup");
            string newWarning = warning.Replace(oldGate, newGate);
            if (oldWarning.Contains("\r\n")) newWarning = newWarning.Replace("\n", "\r\n");
            plan.Edit.Add(warningPath, newWarning);
            plan.Notes.Add("PRUNE WARNING GATE: keep alpine, POLISH02 and STRIP01 only");
            code[warningPath] = newWarning; // Audit the exact source that Apply will write.
            // Historical authoring path references are allowed only in review/editor
            // code; an unexpected production/runtime reference blocks scene removal.
            foreach (string scene in pairs.Where(p => p.EndsWith(".unity")))
            {
                string name = Path.GetFileNameWithoutExtension(scene);
                var users = code.Where(kv => !plan.Delete.Contains(kv.Key) && Mention(kv.Value, name) &&
                    kv.Key.EndsWith(".cs") && !kv.Key.StartsWith(Editor) &&
                    !(kv.Key.StartsWith(Root + "Scripts/Scenes/M01", StringComparison.Ordinal) &&
                      (kv.Key.Contains("Massif") || kv.Key.Contains("RockColor")))).Select(kv => kv.Key).ToArray();
                Need(users.Length == 0, "unexpected runtime path references to " + scene + ": " + string.Join(", ", users));
            }
            foreach (string p in HideMenus.Select(n => Editor + n + ".cs").Concat(authoring.Where(p => !plan.Delete.Contains(p))).Distinct())
            {
                Need(File.Exists(p), "menu source missing: " + p);
                string old = code[p];
                int count = MenuAttribute.Matches(old).Count;
                if (count == 0) { plan.Notes.Add("NO MENU " + p); continue; }
                string next = MenuAttribute.Replace(old, "");
                Need(!RemainingMenu.IsMatch(next), "unhandled MenuItem expression: " + p);
                // No method bodies, GUIDs or helpers changed. Retained menu callers
                // using literal historical paths are reported rather than silently broken.
                var literalPaths = Regex.Matches(old, @"""Air Combat/[^""\r\n]+""").Cast<Match>()
                    .Select(m => m.Value.Trim('"')).Where(x => x.Length > 20).Distinct().ToArray();
                var callers = code.Where(kv => kv.Key != p && !plan.Delete.Contains(kv.Key) &&
                    kv.Value.Contains("ExecuteMenuItem") && literalPaths.Any(x => kv.Value.Contains(x))).Select(kv => kv.Key).ToArray();
                if (callers.Length > 0) { plan.Notes.Add("KEEP MENU " + p + " (caller) " + string.Join(", ", callers)); continue; }
                plan.Edit.Add(p, next); plan.MenuCount += count;
            }
            // Only update the retired MASSIF section; leave the active alpine and
            // production sections byte-for-byte (apart from existing line endings).
            string handoff = File.ReadAllText(Handoff);
            const string from = "## Resume: M01 / MASSIF_LIGHT_DEBUG01";
            const string to = "## Pending: M01 / EAST_RIDGE_POLISH01 review";
            int start = handoff.IndexOf(from, StringComparison.Ordinal), end = handoff.IndexOf(to, StringComparison.Ordinal);
            Need(start >= 0 && end > start, "handoff changed; reconcile before cleanup");
            string section = "## Resume: M01 / MOUNTAIN_FREE01 (next)\n" +
                "- [AUTHORING_CLEANUP02](Docs/AUTHORING_CLEANUP02.md) retired the old MASSIF scene chain; POLISH02 Original and STRIP01 remain saved visual references only. SHOULDER01 rejected (sheet folds); LIGHT_DEBUG01 mode 7 rejected (still a flat gray strip). Lighting diagnosis retained in the report.\n" +
                "- Next: a separate art-first sandbox, model independent mountain volumes with irregular topology at mid-poly then simplify intentionally. Use actual flight camera, aircraft and existing daylight/ground; no M01 contour, collision/map integration or production promotion in the visual trial. Preserve locked WALL08J and current alpine sandbox.\n\n";
            plan.Edit.Add(Handoff, handoff.Substring(0, start) + section + handoff.Substring(end));
            string archive = File.ReadAllText(Archive);
            plan.Edit.Add(Archive, archive.TrimEnd() + "\n\n- [Pre-AUTHORING_CLEANUP02 snapshot](https://github.com/elkranio/air-combat/tree/" + Recovery + ") — retired MASSIF scene/map/authoring chain, including lighting and shoulder experiments. Restore in a separate checkout only; retained art and generators are not a reinstall queue. See [cleanup](../AUTHORING_CLEANUP02.md).\n");
            foreach (string p in plan.Delete.SelectMany(p => new[] {p, p + ".meta"}).Concat(plan.Edit.Keys))
                plan.Hashes.Add(p, Digest(p));
            return plan;
        }
        static void SaveReport(string text)
        {
            Directory.CreateDirectory(Local);
            File.WriteAllText(Local + "plan.txt", text);
            Debug.Log(text);
        }
        // Deliberately no new permanent menu entries. Use Unity CLI.
        public static string Preview()
        {
            var plan = MakePlan();
            string report = plan.Report(); SaveReport(report); return report;
        }
        public static string Apply()
        {
            var plan = MakePlan();
            string report = plan.Report(); SaveReport(report);
            RequireEditor(plan.Delete);
            foreach (var pair in plan.Hashes) Need(Digest(pair.Key) == pair.Value, "file changed after audit: " + pair.Key);
            string backup = Local + "Backup_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            foreach (string p in plan.Hashes.Keys)
            {
                string target = Path.Combine(backup, p);
                Directory.CreateDirectory(Path.GetDirectoryName(target)); File.Copy(p, target, false);
            }
            File.WriteAllText(Path.Combine(backup, "plan.txt"), report);
            AssetDatabase.StartAssetEditing();
            try
            {
                // Scenes/maps first; editor script deletion and code edits last.
                foreach (string p in plan.Delete.OrderBy(p => p.EndsWith(".cs") ? 1 : 0).ThenBy(p => p))
                    Need(AssetDatabase.DeleteAsset(p), "delete refused: " + p);
                foreach (var p in plan.Edit) File.WriteAllText(p.Key, p.Value, new UTF8Encoding(false));
                Need(plan.Delete.All(p => !File.Exists(p) && !File.Exists(p + ".meta")), "not all candidates removed");
                Need(MustKeep.All(File.Exists), "retained baseline missing after apply");
                string done = report + "\nApplied. Backup: " + backup + "\nUnity refresh/compile and flight regression are separate checks.";
                File.WriteAllText(Local + "applied.txt", done);
                Debug.Log(done); return done;
            }
            catch
            {
                foreach (string p in plan.Hashes.Keys) File.Copy(Path.Combine(backup, p), p, true);
                throw;
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }
    }
}
