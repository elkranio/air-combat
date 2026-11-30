using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirCombat.ArtLab
{
    // Art-only observer. No mission components, movement, shake or automatic camera changes.
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class ArtLabStaticViews : MonoBehaviour
    {
        [SerializeField] private UniversalRenderPipelineAsset pipeline;
        private RenderPipelineAsset previous;
        private bool ownsPipeline;
#if UNITY_EDITOR
        public void Configure(UniversalRenderPipelineAsset asset) { pipeline = asset; }
#endif
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            SetView(1);
            if (pipeline == null) return;
            previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            ownsPipeline = true;
        }
        private void OnDisable()
        {
            if (ownsPipeline && QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
            ownsPipeline = false;
        }
        // One static comparison camera: production pitch and zoom, lab-only oblique yaw.
        // Retain the argument for the original foundation authoring API.
        public void SetView(int view)
        {
            var cam = GetComponent<Camera>();
            var center = new Vector3(-16f, 0f, -8f);
            var rotation = Quaternion.Euler(50f, -25f, 0f);
            cam.orthographic = true; cam.orthographicSize = 80f;
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * 210f, rotation);
        }
    }
}
