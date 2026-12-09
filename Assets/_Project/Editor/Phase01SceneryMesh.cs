using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AirCombat
{
    internal sealed class Phase01SceneryMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly Dictionary<Material, List<int>> faces = new Dictionary<Material, List<int>>();

        private void Face(Material material, params Vector3[] points)
        {
            if (!faces.TryGetValue(material, out var indices))
                faces.Add(material, indices = new List<int>());
            var start = vertices.Count;
            vertices.AddRange(points);
            for (var i = 1; i < points.Length - 1; i++)
            {
                indices.Add(start);
                indices.Add(start + i);
                indices.Add(start + i + 1);
            }
        }

        internal void Quad(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            => Face(material, a, b, c, d);

        internal void Floor(Material material, float x0, float z0, float x1, float z1, float y)
            => Quad(material, new Vector3(x0, y, z0), new Vector3(x0, y, z1),
                new Vector3(x1, y, z1), new Vector3(x1, y, z0));

        internal void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var h = size * .5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            var a = P(-1,-1,-1); var b = P(1,-1,-1); var c = P(1,-1,1); var d = P(-1,-1,1);
            var e = P(-1,1,-1); var f = P(1,1,-1); var g = P(1,1,1); var h1 = P(-1,1,1);
            Quad(material, a, b, c, d);
            Quad(material, e, h1, g, f);
            Quad(material, a, e, f, b);
            Quad(material, b, f, g, c);
            Quad(material, c, g, h1, d);
            Quad(material, d, h1, e, a);
        }

        internal void Box(Material material, float x, float y, float z, float w, float h, float d)
            => Box(material, new Vector3(x,y,z), new Vector3(w,h,d), Quaternion.identity);

        internal void Beam(Material material, Vector3 a, Vector3 b, float width, float depth)
            => Box(material, (a + b) * .5f, new Vector3(width, depth, Vector3.Distance(a,b)),
                Quaternion.LookRotation(b-a, Mathf.Abs(Vector3.Dot((b-a).normalized,Vector3.up)) > .99f
                    ? Vector3.forward : Vector3.up));

        // Cross-section runs counterclockwise in XY and is swept along Z.
        internal void Section(Material wall, Material cap, Vector2[] outline, float back, float front)
        {
            var rear = outline.Select(p => new Vector3(p.x, p.y, back)).ToArray();
            var near = outline.Select(p => new Vector3(p.x, p.y, front)).ToArray();
            Face(cap, near);
            Face(cap, rear.Reverse().ToArray());
            for (int i = 0; i < outline.Length; i++)
            {
                int next = (i + 1) % outline.Length;
                Quad(wall, rear[i], rear[next], near[next], near[i]);
            }
        }

        internal void Tube(Material material, Vector3 a, Vector3 b, float baseRadius, float tipRadius, int sides = 10)
        {
            var axis = (b-a).normalized;
            var u = Vector3.Cross(Mathf.Abs(axis.y) > .95f ? Vector3.forward : Vector3.up, axis).normalized;
            var v = Vector3.Cross(axis, u);
            var start = new Vector3[sides];
            var end = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                var angle = i * 2f * Mathf.PI / sides;
                var direction = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                start[i] = a + direction * baseRadius;
                end[i] = b + direction * tipRadius;
            }
            Face(material, end);
            Face(material, start.Reverse().ToArray());
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Quad(material, start[i], start[next], end[next], end[i]);
            }
        }

        internal (Mesh mesh, Material[] materials) Build(string name)
        {
            if (faces.Count == 0) throw new InvalidOperationException(name + " is empty.");
            var mesh = new Mesh { name = name, subMeshCount = faces.Count };
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            var materials = new Material[faces.Count];
            var slot = 0;
            foreach (var face in faces)
            {
                materials[slot] = face.Key;
                mesh.SetTriangles(face.Value, slot++, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return (mesh, materials);
        }
    }
}
