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
            Debug.Log("ARCH RENDER PASS: single ownership, additive host policy, unload, disable and editor restore.");
            EditorApplication.Exit(0);
        }

        private static IEnumerator Verify()
        {
            RenderPipelineAsset original = QualitySettings.renderPipeline;
            var load = Load(WorkingPath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            Scene working = SceneManager.GetSceneByPath(WorkingPath);
            var profile = FindProfile(working);
            RenderPipelineAsset asset = ProfileOf(profile);
            Require(asset && QualitySettings.renderPipeline == asset, "Working airfield did not acquire its standalone profile.");
            profile.enabled = false;
            Require(QualitySettings.renderPipeline == original, "Disable did not restore the incoming quality override.");
            profile.enabled = true;
            Require(QualitySettings.renderPipeline == asset, "Re-enable did not acquire the standalone override.");

            Scene host = SceneManager.CreateScene("ARCH neutral render host");
            Require(SceneManager.SetActiveScene(host), "Could not activate the neutral host.");
            yield return null;
            Require(QualitySettings.renderPipeline == original, "Adding a neutral host did not release the study override.");
            Require(SceneManager.SetActiveScene(working), "Could not activate the additive study.");
            yield return null;
            Require(QualitySettings.renderPipeline == original, "Active additive study displaced the incoming quality override.");
            var unloadHost = SceneManager.UnloadSceneAsync(host);
            while (!unloadHost.isDone) yield return null;
            yield return null;
            Require(SceneManager.sceneCount == 1 && QualitySettings.renderPipeline == asset, "Study did not reacquire its standalone override.");

            host = SceneManager.CreateScene("ARCH neutral render host 2");
            Require(SceneManager.SetActiveScene(host), "Could not activate the second neutral host.");
            var unloadStudy = SceneManager.UnloadSceneAsync(working);
            while (!unloadStudy.isDone) yield return null;
            yield return null;
            Require(SceneManager.sceneCount == 1 && QualitySettings.renderPipeline == original, "Unloading the study did not restore its host profile.");
            var additive = Load(WorkingPath, LoadSceneMode.Additive);
            while (!additive.isDone) yield return null;
            yield return null;
            working = SceneManager.GetSceneByPath(WorkingPath);
            Require(working.IsValid() && ProfileOf(FindProfile(working)) == asset, "Additive study has an invalid profile binding.");
            Require(QualitySettings.renderPipeline == original, "Additive load displaced the incoming quality override.");
            Require(SceneManager.SetActiveScene(working), "Could not activate the loaded additive study.");
            yield return null;
            Require(QualitySettings.renderPipeline == original, "Active additive study displaced its host profile.");
            Require(SceneManager.SetActiveScene(host), "Could not restore neutral host as active scene.");
            unloadStudy = SceneManager.UnloadSceneAsync(working);
            while (!unloadStudy.isDone) yield return null;
            yield return null;
            Require(SceneManager.sceneCount == 1 && QualitySettings.renderPipeline == original, "Additive unload changed the host profile.");
            Debug.Log("ARCH RENDER Phase01 working airfield: standalone and additive contracts passed.");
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
