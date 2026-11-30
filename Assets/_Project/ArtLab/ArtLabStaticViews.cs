using UnityEngine;
using UnityEngine.InputSystem;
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
            if (!Application.isPlaying || pipeline == null) return;
            previous = QualitySettings.renderPipeline;
            QualitySettings.renderPipeline = pipeline;
            ownsPipeline = true;
        }
        private void OnDisable()
        {
            if (ownsPipeline && QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
            ownsPipeline = false;
        }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) return;
            if (keyboard.digit1Key.wasPressedThisFrame) SetView(1);
            if (keyboard.digit2Key.wasPressedThisFrame) SetView(2);
            if (keyboard.digit3Key.wasPressedThisFrame) SetView(3);
        }
        public void SetView(int view)
        {
            var cam = GetComponent<Camera>();
            Vector3 center = view == 3 ? new Vector3(0,0,-5) : new Vector3(-16,0,-8);
            float size = view == 3 ? 140f : view == 2 ? 80f : 74f;
            float yaw = view == 2 ? 0f : -35f;
            var rotation = Quaternion.Euler(50f,yaw,0);
            cam.orthographic = true; cam.orthographicSize = size;
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * (view == 3 ? 340f : 210f), rotation);
        }
    }
}
