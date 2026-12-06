using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Tessellate the exposed edges of the same horizontal segment capsules the
    // course uses. Clipping buried edges keeps tight turns from drawing loops
    // on the inside radius. Adjacent sections are joined for preview only.
    internal sealed class AirshowCorridorMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<(Vector3 start, Vector3 end)> neighbors = new List<(Vector3, Vector3)>();
        private readonly List<Vector3> beacons = new List<Vector3>();
        private AirshowCourseStyle style;
        private float width;

        private static readonly Color Ribbon = new Color(.36f, .81f, .95f, .81f);
        private static readonly Color LiteChevron = Ribbon * .75f;
        private static readonly Color VectorInk = new Color(.71f, .97f, .96f, .88f);
        private static readonly Color HologramInk = new Color(.60f, .94f, 1f, .89f);
        private static readonly Color HologramShadow = new Color(.04f, .19f, .25f, .46f);
        private static readonly Color Beacon = new Color(.38f, .96f, .83f, .91f);
        private static readonly Color Energy = new Color(.64f, .69f, 1f, .64f);
        private static readonly Color Aviation = new Color(.86f, .91f, .76f, .84f);

        internal void Build(Mesh mesh, AirshowCourse course, int index, AirshowCourseStyle mode)
        {
            vertices.Clear(); colors.Clear(); uv.Clear(); triangles.Clear(); neighbors.Clear(); beacons.Clear();
            style = mode;
            width = course.EffectiveHalfWidth;
            var section = course.Section(index);
            float first = section[0].distance, last = section[section.Length - 1].distance;
            if (mode == AirshowCourseStyle.Holographic)
            {
                AddHologramMarkers(section, first, last);
                Upload(mesh);
                return;
            }
            if (mode == AirshowCourseStyle.RibbonVector)
            {
                AddVectorMarkers(section, index);
                Upload(mesh);
                return;
            }
            if (mode == AirshowCourseStyle.RibbonLite)
            {
                AddMarkers(section, mode, first, last);
                Upload(mesh);
                return;
            }
            int low = index, high = index;
            while (low > 0 && course.Section(low)[0].distance > first - width * 2f) low--;
            while (high + 1 < course.SectionCount && course.Section(high + 1)[0].distance < last + width * 2f) high++;
            for (int i = low; i <= high; i++)
            {
                var span = course.Section(i);
                for (int j = 1; j < span.Length; j++) neighbors.Add((span[j - 1].position, span[j].position));
            }

            AddMarkers(section, mode, first, last);
            // Emit a join at each span's start. The next span owns the shared
            // join, so mesh fades never double the same round edge.
            Vector3 prior = index == 0 ? Vector3.zero : PreviousDirection(course.Section(index - 1));
            for (int i = 1; i < section.Length; i++)
            {
                var a = section[i - 1];
                var b = section[i];
                Vector3 direction = (b.position - a.position).normalized;
                if (direction.sqrMagnitude < .5f) continue;
                if (prior.sqrMagnitude > .5f) Corner(a.position, prior, direction, a.distance);
                prior = direction;
                if (mode == AirshowCourseStyle.Beacons) continue;
                Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
                int pieces = Mathf.Max(1, Mathf.CeilToInt((b.position - a.position).magnitude));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 normal = right * side;
                    for (int j = 0; j < pieces; j++)
                    {
                        float t = (float)j / pieces, end = (float)(j + 1) / pieces;
                        Vector3 from = Vector3.Lerp(a.position, b.position, t) + normal * width;
                        Vector3 to = Vector3.Lerp(a.position, b.position, end) + normal * width;
                        Edge(from, to, normal, normal, Mathf.Lerp(a.distance, b.distance, (t + end) * .5f));
                    }
                }
            }
            Upload(mesh);
        }

        private void AddHologramMarkers(ReadOnlySpan<AirshowCourse.Gate> section, float first, float last)
        {
            const float spacing = 19f, offset = 10f;
            float firstChevron = Mathf.Ceil((first - offset) / spacing) * spacing + offset;
            for (float station = firstChevron; station < last; station += spacing)
            {
                var mark = PositionAt(section, station);
                // The glyphs float above the rails and follow the sampled flight heading.
                Vector3 center = mark.position - Vector3.up * 1.6f;
                Vector3 tip = center + mark.Forward * 2.8f + Vector3.up * .55f;
                Vector3 tail = center - mark.Forward * 1.35f;
                Vector3 wing = mark.Right * 3.25f;
                Stroke(tail - wing, tip, 1.1f, HologramShadow);
                Stroke(tip, tail + wing, 1.1f, HologramShadow);
                Stroke(tail - wing, tip, .53f, HologramInk);
                Stroke(tip, tail + wing, .53f, HologramInk);
            }

            var gate = section[section.Length - 1];
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 across = gate.Right * side;
                Vector3 edge = gate.position + across * width - Vector3.up * 4.85f;
                Stroke(edge, edge - across * 2.4f, .50f, HologramInk, true);
            }
        }

        private void AddVectorMarkers(ReadOnlySpan<AirshowCourse.Gate> section, int index)
        {
            var start = section[0];
            var gate = section[section.Length - 1];
            float turn = Mathf.Abs(Mathf.DeltaAngle(start.yaw, gate.yaw));
            bool showDirection = index % 2 == 0 || turn >= 24f;
            var mark = PositionAt(section, Mathf.Lerp(start.distance, gate.distance, .42f));
            Vector3 down = Vector3.down * 4.85f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 outward = gate.Right * side;
                Vector3 foot = gate.position + outward * width + down;
                Vector3 back = -gate.Forward;
                Vector3 elbow = foot + outward * 1.65f + back * 1.05f;
                Vector3 tail = elbow + back * 3.65f;
                Color translucent = new Color(VectorInk.r, VectorInk.g, VectorInk.b, .15f);
                Quad(foot, elbow, tail, foot + back * 3.6f, VectorInk, translucent, true, gate.distance);
                Stroke(foot, foot - outward * Mathf.Min(4.5f, width * .4f), .7f, VectorInk, true);

                if (!showDirection) continue;
                Vector3 across = mark.Right;
                Vector3 center = mark.position + across * (side * Mathf.Min(width * .53f, 7.5f)) + down;
                Vector3 forward = mark.Forward;
                Vector3 tip = center + forward * 1.8f;
                Vector3 notch = center - forward * .22f;
                Vector3 tails = center - forward * 1.7f;
                Color subdued = new Color(VectorInk.r, VectorInk.g, VectorInk.b, .33f);
                Quad(tip, notch, tails - across * .76f, tails - across * 1.65f, VectorInk, subdued, false, mark.distance);
                Quad(tip, notch, tails + across * .76f, tails + across * 1.65f, VectorInk, subdued, false, mark.distance);
            }
        }

        private void Upload(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
        }

        private void AddMarkers(ReadOnlySpan<AirshowCourse.Gate> section, AirshowCourseStyle mode, float first, float last)
        {
            Gate(section[section.Length - 1]);
            if (mode != AirshowCourseStyle.Beacons && mode != AirshowCourseStyle.Ribbon &&
                mode != AirshowCourseStyle.RibbonLite) return;
            float spacing = mode == AirshowCourseStyle.Beacons ? 9f : mode == AirshowCourseStyle.RibbonLite ? 24f : 16f;
            Color chevron = mode == AirshowCourseStyle.RibbonLite ? LiteChevron : Ribbon;
            for (float station = (Mathf.Floor(first / spacing) + 1f) * spacing; station < last; station += spacing)
            {
                var mark = PositionAt(section, station);
                if (mode == AirshowCourseStyle.Beacons)
                {
                    float left = BeaconEdge(mark, -1), right = BeaconEdge(mark, 1);
                    // A very tight reversal can swallow the inside rail. Leave
                    // a gap there instead of placing widely detached markers.
                    if (Mathf.Max(left, right) <= width + 5f)
                    {
                        BeaconAt(mark, -1, left, false);
                        BeaconAt(mark, 1, right, false);
                    }
                }
                else
                {
                    float offset = Mathf.Min(width * .53f, 8f);
                    Arrow(mark.position - mark.Right * offset, mark, chevron);
                    Arrow(mark.position + mark.Right * offset, mark, chevron);
                }
            }
        }

        private static Vector3 PreviousDirection(ReadOnlySpan<AirshowCourse.Gate> span) =>
            (span[span.Length - 1].position - span[span.Length - 2].position).normalized;

        private static AirshowCourse.Gate PositionAt(ReadOnlySpan<AirshowCourse.Gate> span, float distance)
        {
            int i = 1;
            while (i < span.Length - 1 && span[i].distance < distance) i++;
            var a = span[i - 1];
            var b = span[i];
            float t = Mathf.InverseLerp(a.distance, b.distance, distance);
            return new AirshowCourse.Gate
            {
                position = Vector3.Lerp(a.position, b.position, t),
                yaw = Mathf.LerpAngle(a.yaw, b.yaw, t),
                distance = distance
            };
        }

        private bool Inside(Vector3 point, float radius)
        {
            float limit = radius * radius;
            foreach (var (a, b) in neighbors)
            {
                Vector3 edge = b - a, offset = point - a;
                edge.y = offset.y = 0f;
                float t = Mathf.Clamp01(Vector3.Dot(offset, edge) / Mathf.Max(.000001f, edge.sqrMagnitude));
                if ((offset - edge * t).sqrMagnitude < limit) return true;
            }
            return false;
        }

        private void Corner(Vector3 point, Vector3 prior, Vector3 direction, float distance)
        {
            float bend = Vector3.SignedAngle(prior, direction, Vector3.up);
            if (Mathf.Abs(bend) < .05f) return;
            Vector3 outward = Vector3.Cross(Vector3.up, prior).normalized * -Mathf.Sign(bend);
            float arcLength = Mathf.Abs(bend) * Mathf.Deg2Rad * width;
            int pieces = Mathf.Max(1, Mathf.CeilToInt(arcLength));
            for (int i = 0; i < pieces; i++)
            {
                Vector3 a = Quaternion.AngleAxis(bend * i / pieces, Vector3.up) * outward;
                Vector3 b = Quaternion.AngleAxis(bend * (i + 1) / pieces, Vector3.up) * outward;
                Edge(point + a * width, point + b * width, a, b, distance + arcLength * (i + .5f) / pieces);
            }
        }

        private void Edge(Vector3 from, Vector3 to, Vector3 normalA, Vector3 normalB, float distance)
        {
            Vector3 midpoint = (from + to) * .5f;
            if (Inside(midpoint, width - .075f)) return;
            // Hold XZ fixed at the envelope. Lower the artwork to leave a
            // separate visual plane for the aircraft and its exhibition sight.
            Vector3 a = from + Vector3.down * 5f, b = to + Vector3.down * 5f;
            switch (style)
            {
                case AirshowCourseStyle.Ribbon:
                    Color clear = new Color(Ribbon.r, Ribbon.g, Ribbon.b, 0f);
                    Quad(a, b, b - normalB * 4.4f, a - normalA * 4.4f,
                        new Color(Ribbon.r, Ribbon.g, Ribbon.b, .47f), clear, false, distance);
                    Stroke(a, b, .34f, Ribbon);
                    break;
                case AirshowCourseStyle.Energy:
                    a += Vector3.down * 1.8f;
                    b += Vector3.down * 1.8f;
                    Quad(a, b, b + Vector3.up * 5.2f, a + Vector3.up * 5.2f,
                        Energy, new Color(Energy.r, Energy.g, Energy.b, .055f), false, distance);
                    Stroke(a, b, .44f, Energy);
                    if (Mathf.Repeat(distance, 8f) < 3f)
                        Stroke(a + Vector3.up * 3.2f, b + Vector3.up * 3.2f, .28f,
                            new Color(Energy.r, Energy.g, Energy.b, .37f));
                    break;
                case AirshowCourseStyle.Aviation:
                    if (Mathf.Repeat(distance, 10f) < 6f) Stroke(a, b, .51f, Aviation);
                    break;
                case AirshowCourseStyle.Beacons:
                    // This mode only reaches Edge at round joins. Sparse
                    // markers trace the exposed arc if there is no inner pair.
                    Vector3 center = midpoint - Vector3.up * 3.4f, tangent = (to - from).normalized;
                    foreach (Vector3 beacon in beacons)
                        if ((center - beacon).sqrMagnitude < 49f) return;
                    BeaconGlyph(center, tangent, (normalA + normalB).normalized, 1.15f, distance, false);
                    break;
            }
        }

        private void Arrow(Vector3 center, AirshowCourse.Gate frame, Color ink)
        {
            center += Vector3.down * 4.92f;
            Vector3 tip = center + frame.Forward * 2.15f;
            Vector3 back = center - frame.Forward * 1.2f;
            Stroke(back - frame.Right * 1.9f, tip, .47f, ink);
            Stroke(tip, back + frame.Right * 1.9f, .47f, ink);
        }

        private float BeaconEdge(AirshowCourse.Gate mark, int side)
        {
            Vector3 outward = mark.Right * side;
            float edge = width;
            // Cross-section ends inside a neighboring capsule on tight bends.
            while (edge <= width + 5f && Inside(mark.position + outward * edge, width - .015f)) edge += .45f;
            return edge;
        }

        private void BeaconAt(AirshowCourse.Gate mark, int side, float edge, bool gate)
        {
            Vector3 outward = mark.Right * side;
            Vector3 center = mark.position + outward * edge - Vector3.up * (gate ? 2f : 3.4f);
            BeaconGlyph(center, mark.Forward, outward, gate ? 2.7f : 1.55f, mark.distance, gate);
        }

        private void BeaconGlyph(Vector3 center, Vector3 tangent, Vector3 outward, float radius, float distance, bool gate)
        {
            beacons.Add(center);
            Vector3 front = center + tangent * radius;
            Vector3 back = center - tangent * radius;
            Vector3 outer = center + outward * (radius * .72f), inner = center - outward * (radius * .72f);
            Quad(front, outer, back, inner, new Color(Beacon.r, Beacon.g, Beacon.b, gate ? .37f : .22f),
                new Color(Beacon.r, Beacon.g, Beacon.b, .18f), gate, distance);
            Stroke(back, outer, .47f, Beacon, gate);
            Stroke(outer, front, .47f, Beacon, gate);
            Stroke(front, inner, .47f, Beacon, gate);
            Stroke(inner, back, .47f, Beacon, gate);
            Stroke(center, center + Vector3.up * 2f + tangent * .6f, .4f, Beacon, gate);
        }

        private void Gate(AirshowCourse.Gate gate)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (style == AirshowCourseStyle.Beacons) { BeaconAt(gate, side, width, true); continue; }
                Vector3 outward = gate.Right * side;
                Vector3 foot = gate.position + outward * width - Vector3.up * 4.9f;
                if (style == AirshowCourseStyle.Aviation)
                {
                    Stroke(foot, foot - outward * 4.5f, .66f, Aviation, true);
                    Stroke(foot, foot - gate.Forward * 4.8f, .66f, Aviation, true);
                    Vector3 tape = foot - gate.Forward * 3.5f - outward * 1.2f;
                    Stroke(tape, tape - gate.Forward * 2.3f, .35f, Aviation, true);
                }
                else if (style == AirshowCourseStyle.Energy)
                {
                    foot += Vector3.down * 1.8f;
                    Stroke(foot, foot + Vector3.up * 5.5f + gate.Forward * .45f, .69f, Energy, true);
                    Stroke(foot, foot - outward * 3f, .60f, Energy, true);
                }
                else
                {
                    Stroke(foot, foot - outward * 4f, .77f, Ribbon, true);
                    Stroke(foot, foot - gate.Forward * 2.6f, .56f, Ribbon, true);
                }
            }
        }

        private void Stroke(Vector3 a, Vector3 b, float thickness, Color ink, bool gate = false)
        {
            Vector3 direction = b - a;
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized * (thickness * .5f);
            Quad(a - side, b - side, b + side, a + side, ink, ink, gate, 0f);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color first, Color last, bool gate, float distance)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            colors.Add(first); colors.Add(first); colors.Add(last); colors.Add(last);
            var control = new Vector2(gate ? 1f : 0f, distance);
            uv.Add(control); uv.Add(control); uv.Add(control); uv.Add(control);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }
    }
}
