using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // One world-space surface covers the preview. The shader measures distance
    // to the shared course samples, so bends and section joins blend only once.
    internal sealed class AirshowRibbonLiteView : IDisposable
    {
        // Five preview sections and one fading predecessor.
        // Course samples are about 4 units apart, with exact gate endpoints.
        private const int MaxSections = 6, MaxSegments = 160;
        private static readonly int Segments = Shader.PropertyToID("_Segments");
        private static readonly int SectionRanges = Shader.PropertyToID("_SectionRanges");
        private static readonly int SectionBounds = Shader.PropertyToID("_SectionBounds");
        private static readonly int SectionOpacity = Shader.PropertyToID("_SectionOpacity");
        private static readonly int SectionCount = Shader.PropertyToID("_SectionCount");
        private static readonly int HalfWidth = Shader.PropertyToID("_HalfWidth");
        private static readonly int Outside = Shader.PropertyToID("_Outside");
        private static readonly int RenderStyle = Shader.PropertyToID("_RenderStyle");
        private static readonly int CurrentSection = Shader.PropertyToID("_CurrentSection");

        private readonly AirshowCourse course;
        private readonly GameObject surface;
        private readonly MeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly Vector4[] segments = new Vector4[MaxSegments];
        private readonly Vector4[] ranges = new Vector4[MaxSections];
        private readonly Vector4[] bounds = new Vector4[MaxSections];
        private readonly float[] opacity = new float[MaxSections];
        private int firstSection = -1, lastSection = -1;

        internal AirshowRibbonLiteView(Transform owner, AirshowCourse course)
        {
            this.course = course;
            var shader = Shader.Find("AirCombat/AirshowRibbonLite");
            if (!shader) throw new InvalidOperationException("Airshow Ribbon Lite shader is missing.");
            material = new Material(shader) { name = "Airshow / Ribbon Lite" };
            surface = new GameObject("Ribbon Lite surface", typeof(MeshFilter), typeof(MeshRenderer));
            surface.transform.SetParent(owner, false);
            mesh = new Mesh { name = "Airshow / Ribbon Lite surface" };
            mesh.MarkDynamic();
            surface.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal void SetStyle(bool visible, AirshowCourseStyle style)
        {
            surface.SetActive(visible);
            properties.SetFloat(RenderStyle, style switch
            {
                AirshowCourseStyle.RibbonVector => 1f,
                AirshowCourseStyle.Holographic => 2f,
                _ => 0f
            });
        }

        internal void BeginFrame(int next, int end)
        {
            Array.Clear(opacity, 0, opacity.Length);
            int first = Mathf.Max(0, next - 1);
            int last = end;
            properties.SetFloat(CurrentSection, next - first);
            if (first == firstSection && last == lastSection) return;
            firstSection = first;
            lastSection = last;
            var minimum = new Vector3(float.PositiveInfinity, 0f, float.PositiveInfinity);
            var maximum = -minimum;
            var padding = Vector3.one * (course.EffectiveHalfWidth + 1f);
            int cursor = 0;
            float elevation = course.Section(first)[0].position.y - 5f;
            for (int i = first; i < last; i++)
            {
                var span = course.Section(i);
                Vector3 lo = span[0].position, hi = lo;
                int begin = cursor;
                for (int j = 1; j < span.Length; j++)
                {
                    Vector3 a = span[j - 1].position, b = span[j].position;
                    segments[cursor++] = new Vector4(a.x, a.z, b.x, b.z);
                    lo = Vector3.Min(lo, b);
                    hi = Vector3.Max(hi, b);
                }
                lo -= padding;
                hi += padding;
                minimum = Vector3.Min(minimum, lo);
                maximum = Vector3.Max(maximum, hi);
                int slot = i - first;
                ranges[slot] = new Vector4(begin, cursor, span[0].distance, span[span.Length - 1].distance);
                bounds[slot] = new Vector4(lo.x, lo.z, hi.x, hi.z);
            }
            mesh.vertices = new[]
            {
                new Vector3(minimum.x, elevation, minimum.z), new Vector3(maximum.x, elevation, minimum.z),
                new Vector3(maximum.x, elevation, maximum.z), new Vector3(minimum.x, elevation, maximum.z)
            };
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, false);
            mesh.bounds = new Bounds(
                new Vector3((minimum.x + maximum.x) * .5f, elevation, (minimum.z + maximum.z) * .5f),
                new Vector3(maximum.x - minimum.x, 1f, maximum.z - minimum.z));
            properties.SetVectorArray(Segments, segments);
            properties.SetVectorArray(SectionRanges, ranges);
            properties.SetVectorArray(SectionBounds, bounds);
            properties.SetFloat(SectionCount, last - first);
            properties.SetFloat(HalfWidth, course.EffectiveHalfWidth);
        }

        internal void SetOpacity(int index, float value) => opacity[index - firstSection] = value;

        internal void EndFrame(bool outside)
        {
            properties.SetFloatArray(SectionOpacity, opacity);
            properties.SetFloat(Outside, outside ? 1f : 0f);
            renderer.SetPropertyBlock(properties);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(surface);
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
        }
    }
}
