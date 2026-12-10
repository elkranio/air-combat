using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    internal static class Rock04MountainShapes
    {
        internal sealed class Shape
        {
            public readonly string Name;
            public readonly Vector3 Target;
            public readonly float ReviewDistance;
            public readonly Section[] Sections;

            public Shape(string name, Vector3 target, float reviewDistance, params Section[] sections)
            {
                Name = name;
                Target = target;
                ReviewDistance = reviewDistance;
                Sections = sections;
            }
        }

        // Along strike: base X and depth limits, the two main fracture breaks,
        // then the elevation, depth and rake of the shared watershed.
        internal readonly struct Section
        {
            public readonly float X, FrontToe, BackToe, FrontY, FrontZ, BackY, BackZ, CrestY, CrestZ, Rake, FrontFan, BackFan;

            public Section(float x, float frontToe, float backToe, float frontY, float frontZ,
                float backY, float backZ, float crestY, float crestZ, float rake, float frontFan = 0, float backFan = 0)
            {
                X = x; FrontToe = frontToe; BackToe = backToe;
                FrontY = frontY; FrontZ = frontZ; BackY = backY; BackZ = backZ;
                CrestY = crestY; CrestZ = crestZ; Rake = rake; FrontFan = frontFan; BackFan = backFan;
            }
        }

        private static Section Tip(float x, float toeZ, float crestY, float crestZ, float rake) =>
            new Section(x, toeZ, toeZ, 0, 0, 0, 0, crestY, crestZ, rake);

        public static readonly Shape[] All =
        {
            // Paired summits, split by a high saddle. The eastern spur throws a shadow
            // across the recess, and the back slopes toward a lower transverse shoulder.
            new Shape("01 Twin Citadel", new Vector3(1, 58, 1), 265,
                Tip(-114, -3, 10, -5, 1),
                new Section(-98,-30,29, 18,-23, 18,23, 37,8,2, 14,4),
                new Section(-79,-55,49, 37,-37, 46,37, 85,13,9, 29,14),
                new Section(-56,-58,61, 96,-28, 72,53, 121,19,3, 31,8),
                new Section(-36,-49,48, 59,-35, 96,37, 149,7,5, 11,0),
                new Section(-17,-34,43, 107,-10, 73,30, 133,18,3),
                new Section(6,-37,46, 44,-16, 58,35, 106,23,-2, 4,25),
                new Section(22,-55,53, 99,-47, 79,48, 132,-3,0, 8,30),
                new Section(42,-67,66, 119,-51, 109,46, 166,6,-3, 16,13),
                new Section(58,-50,60, 88,-24, 110,38, 148,24,1, 25,8),
                new Section(86,-39,45, 34,-22, 56,29, 86,16,-4, 17,8),
                new Section(101,-24,26, 23,-13, 30,16, 49,9,-5),
                Tip(110, 4, 9, 3,-1)),

            // Long sheared slab with a gently falling skyline and a broad dip slope.
            new Shape("02 Tilted Escarpment", new Vector3(1, 41, 5), 304,
                Tip(-147, 11, 8, 11, 0),
                new Section(-131,-21,48, 23,-9, 24,39, 52,21,6),
                new Section(-108,-41,67, 39,-29, 54,55, 79,8,9, 13,13),
                new Section(-79,-51,74, 78,-42, 55,52, 103,-8,12, 4,14),
                new Section(-46,-55,82, 83,-43, 73,63, 117,-13,11, 11,5),
                new Section(-17,-48,90, 55,-47, 83,50, 114,-13,8, 24,0),
                new Section(24,-53,93, 74,-50, 74,68, 109,-10,5, 29,10),
                new Section(50,-49,89, 52,-37, 50,64, 101,-1,12, 15,21),
                new Section(92,-44,64, 63,-37, 35,46, 77,7,10, 4,21),
                new Section(122,-35,42, 29,-21, 29,30, 66,4,3, 18,5),
                new Section(137,-20,22, 18,-12, 21,14, 33,-2,3),
                Tip(149, -2, 6, 0, 0)),

            // Compact prow. Long arris at the nose, high broken seam at the rear.
            new Shape("03 Knife Prow", new Vector3(-3, 67, -4), 258,
                Tip(-80, -12, 10, -13, 0),
                new Section(-67,-36,23, 27,-30, 36,16, 67,-6,9, 8,9),
                new Section(-53,-52,32, 53,-43, 68,24, 105,-10,10, 19,5),
                new Section(-35,-62,42, 121,-50, 110,32, 152,-18,8, 8,11),
                new Section(-20,-63,47, 130,-48, 94,35, 172,-31,3, 6,20),
                new Section(-5,-52,53, 78,-41, 118,45, 136,-8,-1, 26,20),
                new Section(11,-41,68, 47,-36, 87,52, 116,13,4, 37,21),
                new Section(38,-33,62, 51,-18, 64,50, 81,31,2, 29,17),
                new Section(60,-18,49, 21,-8, 36,37, 49,29,-1, 21,12),
                new Section(78,-3,28, 18,0, 24,23, 32,14,-4),
                Tip(91, 13, 5, 13, 0)),

            // Broad low hipped back and a long broken central spine, with an
            // oblique front buttress projecting from the southern face.
            new Shape("04 Broken Rampart", new Vector3(-4, 44, 6), 291,
                Tip(-135, 14, 10, 14, 0),
                new Section(-119,-18,54, 22,-11, 26,43, 51,32,8),
                new Section(-93,-38,69, 52,-33, 40,51, 81,27,5, 16,9),
                new Section(-65,-54,79, 79,-45, 53,67, 103,12,8, 33,23),
                new Section(-39,-78,91, 77,-59, 73,72, 131,-2,7, 23,10),
                new Section(-10,-65,86, 46,-55, 86,54, 118,8,3, 8,8),
                new Section(13,-52,74, 76,-40, 67,50, 107,23,-3, 0,12),
                new Section(33,-38,70, 48,-25, 56,47, 89,30,-5, 10,20),
                new Section(56,-53,77, 61,-37, 60,60, 98,21,0, 27,19),
                new Section(77,-58,71, 61,-47, 71,59, 99,15,3, 33,11),
                new Section(107,-35,56, 39,-28, 49,43, 79,24,3, 25,17),
                new Section(123,-20,39, 20,-10, 30,29, 48,28,2),
                Tip(138, 12, 8, 15,0)),

            // A re-entrant face in plan, closed by two forward spurs. The open
            // middle and stepped rear watershed make this an asymmetric bend piece.
            new Shape("05 Crescent Wall", new Vector3(1, 48, 13), 280,
                Tip(-126,-57,8,-57,0),
                new Section(-111,-77,-11, 25,-62, 31,-15, 60,-46,7),
                new Section(-90,-86,14, 49,-71, 57,3, 91,-35,6, 20,4),
                new Section(-66,-58,47, 88,-47, 70,39, 125,-9,3, 15,16),
                new Section(-41,-24,73, 49,-13, 91,58, 140,24,2, 8,25),
                new Section(-15,-12,92, 82,3, 77,67, 126,41,4, 0,26),
                new Section(9,-9,91, 61,9, 54,71, 107,38,-1, 6,25),
                new Section(35,-21,81, 81,4, 78,59, 122,31,2, 11,18),
                new Section(58,-44,66, 93,-35, 88,47, 132,13,-2, 7,12),
                new Section(76,-63,53, 62,-46, 71,37, 114,-3,0, 29,14),
                new Section(99,-73,25, 54,-60, 51,17, 91,-18,-3, 25,12),
                new Section(118,-66,2, 30,-52, 29,-4, 55,-29,-3),
                Tip(134,-43,7,-43,0)),
        };

        public static Mesh Build(Shape shape)
        {
            var points = new List<Vector3>();
            var faces = new List<Vector3Int>();
            var front = new List<int[]>();
            var back = new List<int[]>();
            for (int i = 0; i < shape.Sections.Length; i++)
            {
                Section section = shape.Sections[i];
                int crest = Point(points, section.X + section.Rake, section.CrestY, section.CrestZ);
                int toe = Point(points, section.X, -9f, section.FrontToe - section.FrontFan);
                if (i == 0 || i == shape.Sections.Length - 1)
                {
                    var terminal = new[] { toe, crest };
                    front.Add(terminal);
                    back.Add(terminal);
                    continue;
                }

                front.Add(Profile(points, section, toe, crest, true));
                int backToe = Point(points, section.X, -9f, section.BackToe + section.BackFan);
                back.Add(Profile(points, section, backToe, crest, false));
            }

            for (int i = 1; i < front.Count; i++)
            {
                Stitch(points, faces, front[i - 1], front[i], true);
                Stitch(points, faces, back[i - 1], back[i], false);
                Add(faces, front[i - 1][0], front[i][0], back[i - 1][0]);
                Add(faces, back[i - 1][0], front[i][0], back[i][0]);
            }

            Validate(shape.Name, points, faces);
            var vertices = new List<Vector3>(faces.Count * 3);
            var indices = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            foreach (Vector3Int face in faces)
            {
                Vector3 a = points[face.x], b = points[face.y], c = points[face.z];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                Vector3 centroid = (a + b + c) / 3f;
                float stratum = Mathf.Sin(centroid.x * .043f + centroid.z * .021f);
                int slot = 0;
                if (normal.y > .54f && centroid.y < 29f + stratum * 11f) slot = 3;
                else if (normal.y > .51f || (normal.y > .20f && stratum > .65f)) slot = 1;
                else if (normal.y < .10f && stratum < -.47f) slot = 2;

                indices[slot].Add(vertices.Count);
                indices[slot].Add(vertices.Count + 1);
                indices[slot].Add(vertices.Count + 2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }

            var mesh = new Mesh { name = shape.Name, subMeshCount = indices.Length };
            mesh.SetVertices(vertices);
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int[] Profile(List<Vector3> points, Section s, int toe, int crest, bool front)
        {
            float y = front ? s.FrontY : s.BackY;
            float z = front ? s.FrontZ : s.BackZ;
            float toeZ = points[toe].z;
            float fan = front ? s.FrontFan : s.BackFan;
            var profile = new List<int> { toe };
            if (fan > 0f || (y > 60f && Mathf.Abs(toeZ - z) > 14f))
            {
                // A short, tapered debris apron under steep fractures. Its upper limit varies per break.
                float h = Mathf.Min(y * .51f, 7f + fan * .58f + Mathf.Abs(toeZ - z) * .17f);
                profile.Add(Point(points, s.X + s.Rake * .23f, h, Mathf.Lerp(toeZ, z, fan > 0f ? .38f : .52f)));
            }
            profile.Add(Point(points, s.X + s.Rake * (front ? .70f : -.25f), y, z));
            profile.Add(crest);
            return profile.ToArray();
        }

        private static int Point(List<Vector3> points, float x, float y, float z)
        {
            points.Add(new Vector3(x, y, z));
            return points.Count - 1;
        }

        private static void Stitch(List<Vector3> points, List<Vector3Int> faces, int[] left, int[] right, bool reverse)
        {
            int l = 0, r = 0;
            while (l < left.Length - 1 || r < right.Length - 1)
            {
                int a = left[l], b = right[r];
                bool advanceLeft = r == right.Length - 1 ||
                    (l < left.Length - 1 &&
                     (points[left[l + 1]] - points[b]).sqrMagnitude <= (points[right[r + 1]] - points[a]).sqrMagnitude);
                int c = advanceLeft ? left[++l] : right[++r];
                if (reverse) Add(faces, b, a, c);
                else Add(faces, a, b, c);
            }
        }

        private static void Add(List<Vector3Int> faces, int a, int b, int c)
        {
            if (a != b && b != c && c != a) faces.Add(new Vector3Int(a, b, c));
        }

        private static void Validate(string name, List<Vector3> points, List<Vector3Int> faces)
        {
            var edges = new Dictionary<Vector2Int, (int Count, int Orientation)>();
            float volume = 0;
            foreach (Vector3Int f in faces)
            {
                Vector3 a = points[f.x], b = points[f.y], c = points[f.z];
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < .01f)
                    throw new InvalidOperationException(name + " has a collapsed face.");
                volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
                CountEdge(f.x, f.y);
                CountEdge(f.y, f.z);
                CountEdge(f.z, f.x);
            }
            if (volume <= 0f) throw new InvalidOperationException(name + " has inverted winding.");
            foreach (var edge in edges.Values)
                if (edge.Count != 2 || edge.Orientation != 0)
                    throw new InvalidOperationException(name + " has a boundary or inconsistent winding.");

            void CountEdge(int a, int b)
            {
                var key = new Vector2Int(Mathf.Min(a, b), Mathf.Max(a, b));
                edges.TryGetValue(key, out var old);
                edges[key] = (old.Count + 1, old.Orientation + (a < b ? 1 : -1));
            }
        }
    }
}
