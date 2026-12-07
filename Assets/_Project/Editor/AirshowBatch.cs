using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AirCombat
{
    // Batchmode must enter real Play Mode so prefab lifecycle, fuel and scene
    // bindings are identical to the interactive sandbox. SessionState survives
    // the domain reload. Never save the evaluated pose back into the scene.
    [InitializeOnLoad]
    public static class AirshowBatch
    {
        private const string Prefix = "AirCombat.AirshowBatch.";
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AirshowSandbox.unity";
        static AirshowBatch() { EditorApplication.update += Poll; }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use -batchmode for AirshowBatch.Run.");
            try
            {
                string input = Path.GetFullPath(Argument("-airshowInput"));
                string output = Path.GetFullPath(Argument("-airshowOutput"));
                if (!File.Exists(input) && !Directory.Exists(input)) throw new FileNotFoundException("Input run missing", input);
                if (string.Equals(input, output, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Input and output must be different files.");
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                SessionState.SetString(Prefix + "input", input);
                SessionState.SetString(Prefix + "output", output);
                SessionState.SetString(Prefix + "deadline", DateTime.UtcNow.AddMinutes(2).Ticks.ToString());
                SessionState.SetBool(Prefix + "active", true);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception ex) { End(1, ex); }
        }
        private static string Argument(string key)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, key);
            if (i < 0 || i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                throw new ArgumentException("Missing " + key);
            return args[i + 1];
        }
        private static void Poll()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Prefix + "active", false)) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(SessionState.GetString(Prefix + "deadline", "0")))
                    throw new TimeoutException("AIRSHOW03: Play Mode initialization timed out.");
                if (!EditorApplication.isPlaying) return;
                var labs = UnityEngine.Object.FindObjectsByType<AirshowSandbox>();
                if (labs.Length != 1 || !labs[0].LabReady) return;
                var lab = labs[0];
                string input = SessionState.GetString(Prefix + "input", "");
                string output = SessionState.GetString(Prefix + "output", "");
                if (Directory.Exists(input))
                {
                    var paths = Directory.GetFiles(input, "*.json", SearchOption.TopDirectoryOnly);
                    Array.Sort(paths, StringComparer.Ordinal);
                    if (paths.Length == 0) throw new InvalidDataException("No JSON candidates in " + input);
                    var sources = new System.Collections.Generic.HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);
                    Directory.CreateDirectory(output);
                    foreach (string path in paths)
                    {
                        string target = Path.GetFullPath(Path.Combine(output, Path.GetFileNameWithoutExtension(path) + ".result.json"));
                        if (sources.Contains(target)) throw new IOException("Output would overwrite an input: " + target);
                        lab.RunFast(path, target);
                    }
                }
                else lab.RunFast(input, output);
                End(0, null);
            }
            catch (Exception ex) { End(1, ex); }
        }
        private static void End(int code, Exception error)
        {
            SessionState.SetBool(Prefix + "active", false);
            if (error != null) Debug.LogException(error);
            EditorApplication.Exit(code);
        }
    }
}
