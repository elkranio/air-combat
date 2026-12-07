using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    [InitializeOnLoad]
    public static class ArchRenderProbe
    {
        private const string Key = "Arch01.RenderProbe";
        private static readonly string[] Paths =
        {
            "Assets/Experiments/VerdantAirfield/Verdant Airfield.unity",
            "Assets/Experiments/VerdantAirfieldArcade/Verdant Airfield - Arcade.unity",
            "Assets/Experiments/GremlinDispatch/Gremlin Dispatch - After Hours.unity"
        };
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
            Debug.Log("ARCH RENDER PASS: single ownership, additive host policy, unload, disable and editor restore.");
            EditorApplication.Exit(0);
        }

        private static IEnumerator Verify()
        {
            RenderPipelineAsset original = QualitySettings.renderPipeline;
            for (int i = 0; i < Paths.Length; i++)
            {
                string singlePath = Paths[i];
                var singleLoad = Load(singlePath, LoadSceneMode.Single);
                while (!singleLoad.isDone) yield return null;
                yield return null;
                Scene single = SceneManager.GetSceneByPath(singlePath);
                var standalone = FindProfile(single);
                RenderPipelineAsset singleAsset = ProfileOf(standalone);
                Require(singleAsset && QualitySettings.renderPipeline == singleAsset,
                    single.name + " did not install its standalone pipeline.");

                standalone.enabled = false;
                Require(QualitySettings.renderPipeline == original, "Disable did not restore the incoming quality override.");
                standalone.enabled = true;
                Require(QualitySettings.renderPipeline == singleAsset, "Re-enable did not acquire the standalone override.");

                string additivePath = Paths[(i+1) % Paths.Length];
                var additiveLoad = Load(additivePath, LoadSceneMode.Additive);
                while (!additiveLoad.isDone) yield return null;
                yield return null;
                Scene additive = SceneManager.GetSceneByPath(additivePath);
                RenderPipelineAsset additiveAsset = ProfileOf(FindProfile(additive));
                Require(additiveAsset && additiveAsset != singleAsset && QualitySettings.renderPipeline == original,
                    "Additive loading displaced the incoming quality override.");
                Require(SceneManager.SetActiveScene(additive), "Could not activate the additive variant.");
                yield return null;
                Require(QualitySettings.renderPipeline == original, "An active additive variant claimed the global pipeline.");

                var unload = SceneManager.UnloadSceneAsync(single);
                while (!unload.isDone) yield return null;
                yield return null;
                Require(SceneManager.sceneCount == 1 && QualitySettings.renderPipeline == additiveAsset,
                    "The remaining standalone variant did not acquire the override.");

                Scene host = SceneManager.CreateScene("ARCH render host " + i);
                Require(SceneManager.SetActiveScene(host), "Could not activate the neutral render host.");
                var leave = SceneManager.UnloadSceneAsync(additive);
                while (!leave.isDone) yield return null;
                yield return null;
                Require(SceneManager.sceneCount == 1 && QualitySettings.renderPipeline == original,
                    "Unloading the variant did not hand the pipeline back to its host.");
                Debug.Log($"ARCH RENDER {Path.GetFileNameWithoutExtension(singlePath)} → " +
                    $"{Path.GetFileNameWithoutExtension(additivePath)}: standalone and additive contracts passed.");
            }
        }

        private static AsyncOperation Load(string path, LoadSceneMode mode) =>
            EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(mode));

        private static Behaviour FindProfile(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Behaviour>(true))
                .Single(component => component && component.GetType().Name == "AirfieldRenderProfile");

        private static RenderPipelineAsset ProfileOf(Behaviour profile) =>
            (RenderPipelineAsset)new SerializedObject(profile).FindProperty("profile").objectReferenceValue;

        private static void Require(bool good, string message)
        {
            if (!good) throw new InvalidOperationException(message);
        }
    }
}
