using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    internal enum AirshowCourseStyle { Original, Ribbon, Beacons, Energy, Aviation, RibbonLite, RibbonVector, Holographic }

    // Reads the course's shared samples and status. Mesh/line lifetime and fades
    // belong to the view and cannot advance gates or change the clock.
    internal sealed class AirshowCourseVisuals : IDisposable
    {
        private const int PreviewCount = 5;
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
        private static readonly int ActiveGate = Shader.PropertyToID("_ActiveGate");
        private static readonly int Outside = Shader.PropertyToID("_Outside");
        private static readonly int Energy = Shader.PropertyToID("_Energy");

        private sealed class SectionView
        {
            public MeshRenderer renderer;
            public Mesh mesh;
            public int index = -1;
            public float opacity;
        }

        private readonly AirshowCourse course;
        private readonly GameObject root, original;
        private readonly Material lineMaterial, meshMaterial;
        private readonly LineRenderer left, right;
        private readonly LineRenderer[] markers = new LineRenderer[PreviewCount];
        private readonly SectionView[] sections = new SectionView[PreviewCount + 1];
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        private readonly AirshowCorridorMesh builder = new AirshowCorridorMesh();
        private AirshowRibbonLiteView ribbonLite;
        private AirshowCourseStyle style;
        private int lastNext = -1;
        private bool lastOutside;
        private float lastReveal;

        internal AirshowCourseStyle Style => style;

        internal AirshowCourseVisuals(Transform owner, AirshowCourse course, AirshowCourseStyle style)
        {
            this.course = course;
            var lineShader = Shader.Find("AirCombat/SandboxEffect");
            var meshShader = Shader.Find("AirCombat/AirshowCorridor");
            if (!lineShader || !meshShader) throw new InvalidOperationException("Airshow corridor shaders are missing.");
            lineMaterial = new Material(lineShader) { name = "Airshow / original rails" };
            meshMaterial = new Material(meshShader) { name = "Airshow / corridor prototypes" };
            root = new GameObject("Airshow / corridor visuals");
            root.transform.SetParent(owner, true);
            original = new GameObject("Original");
            original.transform.SetParent(root.transform, false);
            left = MakeLine("Left corridor", .7f);
            right = MakeLine("Right corridor", .7f);
            for (int i = 0; i < markers.Length; i++) markers[i] = MakeLine("Gate " + i, 1.2f);
            for (int i = 0; i < sections.Length; i++)
            {
                var obj = new GameObject("Preview section", typeof(MeshFilter), typeof(MeshRenderer));
                obj.transform.SetParent(root.transform, false);
                var mesh = new Mesh { name = "Airshow / preview section" };
                mesh.MarkDynamic();
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = meshMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                sections[i] = new SectionView { renderer = renderer, mesh = mesh };
            }
            SetStyle(style);
        }

        internal void SetStyle(AirshowCourseStyle value, float reveal = 1f)
        {
            bool useRibbon = UsesRibbonSurface(value);
            bool keepPreview = useRibbon && UsesRibbonSurface(style) && lastNext >= 0;
            if (useRibbon && ribbonLite == null)
                ribbonLite = new AirshowRibbonLiteView(root.transform, course);
            ribbonLite?.SetStyle(useRibbon, value);
            style = value;
            original.SetActive(style == AirshowCourseStyle.Original);
            if (keepPreview)
            {
                // Rebuild the glyphs while preserving each live section's fade for A/B.
                foreach (var section in sections)
                    if (section.index >= 0) builder.Build(section.mesh, course, section.index, style);
                Refresh(0f, reveal);
                return;
            }
            Reset(reveal);
        }

        internal void Reset(float reveal = 1f)
        {
            lastNext = -1;
            foreach (var section in sections) Hide(section);
            Refresh(0f, reveal);
        }

        internal void Refresh(float dt, float reveal = 1f)
        {
            if (course.Complete || reveal <= 0f)
            {
                if (root.activeSelf) root.SetActive(false);
                return;
            }
            if (!root.activeSelf) root.SetActive(true);
            int next = course.NextSection;
            if (style == AirshowCourseStyle.Original)
            {
                if (next != lastNext) UpdateOriginal(next);
                if (next != lastNext || lastOutside != course.Outside || lastReveal != reveal)
                    ColorOriginal(reveal);
            }
            else
            {
                int end = Mathf.Min(course.SectionCount, next + PreviewCount);
                bool useRibbon = UsesRibbonSurface(style);
                if (useRibbon) ribbonLite.BeginFrame(next, end);
                if (next != lastNext)
                {
                    foreach (var section in sections)
                        if (section.index < next - 1 || section.index >= end) Hide(section);
                    for (int index = next; index < end; index++)
                    {
                        if (Array.Exists(sections, section => section.index == index)) continue;
                        var section = Array.Find(sections, slot => slot.index < 0);
                        builder.Build(section.mesh, course, index, style);
                        section.index = index;
                        section.opacity = lastNext < 0 || index == next ? PreviewOpacity(index - next) : 0f;
                        section.renderer.enabled = true;
                    }
                }
                foreach (var section in sections)
                {
                    if (section.index < 0) continue;
                    int offset = section.index - next;
                    float target = offset < 0 ? 0f : PreviewOpacity(offset);
                    // Enter gently in the distance. A passed section fades in
                    // at most .16s, and only its immediate predecessor can linger.
                    section.opacity = Mathf.MoveTowards(section.opacity, target, dt / (offset < 0 ? .16f : .30f));
                    if (offset < 0 && section.opacity <= 0f) { Hide(section); continue; }
                    float opacity = section.opacity * RevealSection(reveal, offset);
                    if (useRibbon) ribbonLite.SetOpacity(section.index, opacity);
                    properties.SetFloat(Opacity, opacity);
                    properties.SetFloat(ActiveGate, offset == 0 ? 1f : 0f);
                    properties.SetFloat(Outside, course.Outside ? 1f : 0f);
                    properties.SetFloat(Energy, style == AirshowCourseStyle.Energy ? 1f : 0f);
                    section.renderer.SetPropertyBlock(properties);
                }
                if (useRibbon) ribbonLite.EndFrame(course.Outside);
            }
            lastNext = next;
            lastOutside = course.Outside;
            lastReveal = reveal;
        }

        private static bool UsesRibbonSurface(AirshowCourseStyle value) =>
            value == AirshowCourseStyle.RibbonLite || value == AirshowCourseStyle.RibbonVector ||
            value == AirshowCourseStyle.Holographic;

        private static float PreviewOpacity(int offset) => 1f - .15f * offset;

        private static float RevealSection(float reveal, int offset)
        {
            // The first section starts immediately; more distant sections join in order.
            float delay = .14f * Mathf.Max(0, offset);
            return Mathf.SmoothStep(0f, 1f, (reveal - delay) / .42f);
        }

        private static void Hide(SectionView section)
        {
            section.index = -1;
            section.opacity = 0f;
            section.renderer.enabled = false;
        }

        private LineRenderer MakeLine(string name, float width)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(original.transform, false);
            var line = obj.GetComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            return line;
        }

        private void UpdateOriginal(int next)
        {
            var leftPoints = new List<Vector3>();
            var rightPoints = new List<Vector3>();
            for (int i = 0; i < markers.Length; i++)
            {
                var line = markers[i];
                int index = next + i;
                line.enabled = index < course.SectionCount;
                if (!line.enabled) continue;
                var section = course.Section(index);
                var gate = section[section.Length - 1];
                Vector3 side = gate.Right * course.HalfWidth;
                Vector3 a = gate.position - side, b = gate.position + side;
                line.positionCount = 4;
                line.SetPositions(new[] { a + Vector3.up * 5f, a, b, b + Vector3.up * 5f });
                line.widthMultiplier = i == 0 ? 1.6f : .85f;
                for (int j = i == 0 ? 0 : 1; j < section.Length; j++)
                {
                    var point = section[j];
                    Vector3 edge = point.Right * course.HalfWidth;
                    leftPoints.Add(point.position - edge);
                    rightPoints.Add(point.position + edge);
                }
            }
            left.positionCount = leftPoints.Count;
            right.positionCount = rightPoints.Count;
            left.SetPositions(leftPoints.ToArray());
            right.SetPositions(rightPoints.ToArray());
        }

        private void ColorOriginal(float reveal)
        {
            Color active = course.Outside ? new Color(1f, .18f, .12f, 1f) : new Color(1f, .73f, .17f, 1f);
            Color upcoming = course.Outside ? new Color(1f, .22f, .16f, .55f) : new Color(.2f, .9f, 1f, .65f);
            for (int i = 0; i < markers.Length; i++)
            {
                Color ink = i == 0 ? active : upcoming;
                ink.a *= RevealSection(reveal, i);
                markers[i].startColor = markers[i].endColor = ink;
            }
            Color rail = course.Outside
                ? new Color(1f, .16f, .1f, .8f) : new Color(.2f, .9f, 1f, .42f);
            rail.a *= reveal;
            left.startColor = left.endColor = right.startColor = right.endColor = rail;
        }

        public void Dispose()
        {
            root.SetActive(false);
            ribbonLite?.Dispose();
            foreach (var section in sections) UnityEngine.Object.Destroy(section.mesh);
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(lineMaterial);
            UnityEngine.Object.Destroy(meshMaterial);
        }
    }
}
