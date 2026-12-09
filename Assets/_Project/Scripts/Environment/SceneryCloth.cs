using UnityEngine;

namespace AirCombat
{
    [RequireComponent(typeof(MeshFilter))]
    [DisallowMultipleComponent]
    public sealed class SceneryCloth : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float length = 4f;
        [SerializeField, Min(0f)] private float amplitude = .28f;

        public void Configure(float span, float displacement)
        {
            length = span;
            amplitude = displacement;
        }

        private Mesh animatedMesh;
        private Vector3[] rest;
        private Vector3[] vertices;

        private void Awake()
        {
            animatedMesh = GetComponent<MeshFilter>().mesh;
            animatedMesh.MarkDynamic();
            rest = animatedMesh.vertices;
            vertices = new Vector3[rest.Length];
            var bounds = animatedMesh.bounds;
            bounds.Expand(2f * amplitude);
            animatedMesh.bounds = bounds;
        }

        private void Update()
        {
            var phase = Time.time * 4f;
            for (int i = 0; i < vertices.Length; i++)
            {
                var vertex = rest[i];
                var t = Mathf.Clamp01(vertex.x / length);
                var wave = amplitude * t * Mathf.Sin(t * 8f - phase);
                vertex.z += wave;
                vertex.y += .48f * wave + .35f * amplitude * t * Mathf.Sin(t * 4f - phase * .6f);
                vertices[i] = vertex;
            }
            animatedMesh.SetVertices(vertices, 0, vertices.Length,
                UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            animatedMesh.RecalculateNormals();
        }

        private void OnDestroy() => Destroy(animatedMesh);
    }
}
