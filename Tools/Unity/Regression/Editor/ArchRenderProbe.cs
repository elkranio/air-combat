using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    [InitializeOnLoad]
    public static class ArchRenderProbe
    {
        private const string Key = "Arch01.RenderProbe";
        private const string WorkingPath = "Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity";
        private static IEnumerator probe;

        static ArchRenderProbe()
        {
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += CheckEditorRestoration;
        }

        public static void Run()
        {
            RegressionWorkspace.RequireOutputDirectory();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetString(Key + ".EditorOverride", AssetDatabase.GetAssetPath(QualitySettings.renderPipeline) ?? "");
            SessionState.SetString(Key, DateTime.UtcNow.AddMinutes(5).Ticks.ToString());
            EditorApplication.EnterPlaymode();
        }

        private static void Poll()
        {
            string value = SessionState.GetString(Key, "");
            if (value.Length == 0) return;
            try
            {
                if (DateTime.UtcNow.Ticks > long.Parse(value)) throw new TimeoutException("Render profile probe timed out.");
                if (!EditorApplication.isPlaying || Time.frameCount < 2) return;
                probe ??= Verify();
                if (probe.MoveNext()) return;
                SessionState.EraseString(Key);
                SessionState.SetBool(Key + ".Restore", true);
                EditorApplication.ExitPlaymode();
            }
            catch (Exception ex)
            {
                SessionState.EraseString(Key);
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static void CheckEditorRestoration(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + ".Restore", false)) return;
            SessionState.EraseBool(Key + ".Restore");
            string expected = SessionState.GetString(Key + ".EditorOverride", "");
            SessionState.EraseString(Key + ".EditorOverride");
            if ((AssetDatabase.GetAssetPath(QualitySettings.renderPipeline) ?? "") != expected)
            {
                Debug.LogError("ARCH RENDER: Play Mode changed the editor quality override.");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("ARCH RENDER PASS: shared production URP, MSAA, scene transitions and editor restore.");
            EditorApplication.Exit(0);
        }

        private static IEnumerator Verify()
        {
            const string assetPath = "Assets/_Project/Settings/ArcadeCombat_URP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            Require(asset != null, "Missing production URP asset.");
            Require(asset.msaaSampleCount == 4 && Mathf.Approximately(asset.renderScale, 1f),
                "Production URP must use MSAA 4x and render scale 1.");
            Require(GraphicsSettings.defaultRenderPipeline == asset, "Graphics Settings is not using production URP.");
            for (int i = 0; i < QualitySettings.names.Length; i++)
                Require(QualitySettings.GetRenderPipelineAssetAt(i) == null, "Quality tier overrides production URP: " + QualitySettings.names[i]);
            AssertPipeline(asset, "neutral host");

            var load = Load(WorkingPath, LoadSceneMode.Additive);
            while (!load.isDone) yield return null;
            yield return null;
            Scene working = SceneManager.GetSceneByPath(WorkingPath);
            Require(working.IsValid() && SceneManager.SetActiveScene(working), "Could not activate additive working airfield.");
            yield return null;
            AssertPipeline(asset, "additive working airfield");
            Require(working.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Any(camera => camera.enabled && camera.allowMSAA), "Working airfield camera does not allow MSAA.");
            Scene host = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .First(scene => scene != working);
            Require(SceneManager.SetActiveScene(host), "Could not restore neutral host.");
            var unload = SceneManager.UnloadSceneAsync(working);
            while (!unload.isDone) yield return null;
            yield return null;
            AssertPipeline(asset, "after additive unload");

            string[] paths = {
                WorkingPath,
                "Assets/_Project/ArtLab/ArtLab_HighEndLowPoly.unity",
                "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity",
                "Assets/_Project/Scenes/Missions/Mission02_ConvoyInterdiction.unity",
                "Assets/_Project/Scenes/Missions/Mission03_SparrowInterception.unity",
                "Assets/_Project/Scenes/Missions/Mission04_BridgeOperation.unity",
                "Assets/_Project/Scenes/Missions/Mission05_Airshow.unity",
                "Assets/_Project/Scenes/Sandboxes/CombatSandbox.unity"
            };
            foreach (string path in paths)
            {
                load = Load(path, LoadSceneMode.Single);
                while (!load.isDone) yield return null;
                yield return null;
                yield return null;
                AssertPipeline(asset, path);
                Debug.Log("ARCH RENDER shared: " + path);
            }
        }

        private static AsyncOperation Load(string path, LoadSceneMode mode) =>
            EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(mode));

        private static void AssertPipeline(UniversalRenderPipelineAsset expected, string context)
        {
            Require(QualitySettings.renderPipeline == null, "Scene installed a quality override: " + context);
            Require(GraphicsSettings.defaultRenderPipeline == expected && GraphicsSettings.currentRenderPipeline == expected,
                "Scene displaced the production URP: " + context);
        }

        private static void Require(bool good, string message)
        {
            if (!good) throw new InvalidOperationException(message);
        }
    }
}
