using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace VerdantAirfieldArcade
{
    [DisallowMultipleComponent]
    public sealed class AirfieldRenderProfile : MonoBehaviour
    {
        [SerializeField] private RenderPipelineAsset profile;

        private RenderPipelineAsset previous;
        private bool applied;

#if UNITY_EDITOR
        public void SetProfile(RenderPipelineAsset asset)
        {
            Release();
            profile = asset;
            Refresh();
        }
#endif

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += ActiveSceneChanged;
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
            Refresh();
        }

        private void Update() => Refresh();
        private void ActiveSceneChanged(Scene previousScene, Scene nextScene) => Refresh();
        private void SceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();
        private void SceneUnloaded(Scene scene) => Refresh();

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            Release();
        }

        private void Refresh()
        {
            // Additive use respects the host scene's lighting and the current quality level.
            Scene scene = gameObject.scene;
            if (!Application.IsPlaying(gameObject) || profile == null || !scene.isLoaded || SceneManager.sceneCount != 1 ||
                SceneManager.GetActiveScene() != scene)
            {
                Release();
                return;
            }

            if (applied && QualitySettings.renderPipeline == profile) return;
            previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = profile;
            applied = true;
        }

        private void Release()
        {
            if (applied && QualitySettings.renderPipeline == profile)
                QualitySettings.renderPipeline = previous;
            applied = false;
            previous = null;
        }
    }
}
