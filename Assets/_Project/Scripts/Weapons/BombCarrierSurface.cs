using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // BOMB04: query-only surface for the authored carrier. No scene colliders,
    // physics layers or global weapon/aircraft collision changes. Cache mesh
    // data once, but sample each part's current transform (including the lift).
    internal sealed class BombCarrierSurface
    {
        private sealed class Part
        {
            internal MeshFilter Filter;
            internal MeshRenderer Renderer;
            internal Mesh Mesh;
            internal Bounds Bounds;
            internal Vector3[] Vertices;
            internal int[] Indices;
        }

        private readonly Transform root;
        private readonly Part[] parts;
        private readonly Bounds envelope;

        internal BombCarrierSurface(Transform carrier)
        {
            root = carrier;
            var list = new List<Part>();
            Bounds bounds = default;
            foreach (var filter in carrier.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!mesh || !renderer) continue;
                if (!mesh.isReadable)
                    throw new InvalidOperationException($"BOMB04: carrier mesh is not readable: {mesh.name}");
                var part = new Part { Filter = filter, Renderer = renderer, Mesh = mesh,
                    Bounds = mesh.bounds, Vertices = mesh.vertices, Indices = mesh.triangles };
                if (part.Indices.Length == 0) continue;
                Vector3 min = part.Bounds.min, max = part.Bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? min.x : max.x,
                        (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                    Vector3 local = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (list.Count == 0 && i == 0) bounds = new Bounds(local, Vector3.zero);
                    else bounds.Encapsulate(local);
                }
                list.Add(part);
            }
            if (list.Count == 0) throw new InvalidOperationException("BOMB04: carrier has no surface meshes.");
            // The authored lift travels 8u vertically. Leave conservative room
            // for that and the moving scenic cover pieces in the broad phase.
            bounds.Expand(32f);
            envelope = bounds;
            parts = list.ToArray();
        }

        internal bool TryHit(Vector3 from, Vector3 to, out Vector3 point, out float fraction)
        {
            point = default; fraction = float.PositiveInfinity;
            if (!root || !root.gameObject.activeInHierarchy) return false;
            if (!SegmentBounds(envelope, root.InverseTransformPoint(from), root.InverseTransformPoint(to))) return false;
            foreach (var part in parts)
            {
                if (!part.Filter || !part.Renderer || !part.Renderer.enabled ||
                    !part.Filter.gameObject.activeInHierarchy) continue;
                // The carrier uses fixed meshes and moving transforms. If art
                // swaps a mesh, refresh just that part's cached geometry.
                var mesh = part.Filter.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                if (mesh != part.Mesh)
                {
                    part.Mesh = mesh; part.Bounds = mesh.bounds;
                    part.Vertices = mesh.vertices; part.Indices = mesh.triangles;
                }
                var t = part.Filter.transform;
                Vector3 a = t.InverseTransformPoint(from), b = t.InverseTransformPoint(to);
                if (!SegmentBounds(part.Bounds, a, b)) continue;
                Vector3 delta = b - a;
                float length = delta.magnitude;
                if (length <= .000001f) continue;
                Vector3 dir = delta / length;
                var v = part.Vertices; var indices = part.Indices;
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    if (!RayTriangle(a, dir, v[indices[i]], v[indices[i + 1]], v[indices[i + 2]], out float distance)) continue;
                    float f = distance / length;
                    if (f >= 0f && f <= 1f && f < fraction) fraction = f;
                }
            }
            if (float.IsPositiveInfinity(fraction)) return false;
            point = Vector3.LerpUnclamped(from, to, fraction);
            return true;
        }

        private static bool SegmentBounds(Bounds bounds, Vector3 from, Vector3 to)
        {
            // Pad flat deck triangles' zero-thickness mesh bounds slightly.
            bounds.Expand(.002f);
            if (bounds.Contains(from)) return true;
            Vector3 delta = to - from;
            float length = delta.magnitude;
            return length > .000001f && bounds.IntersectRay(new Ray(from, delta / length), out float near)
                && near <= length;
        }

        // Two-sided segment/triangle intersection: the carrier includes thin
        // decorative deck faces as well as solid meshes. Caller limits length.
        private static bool RayTriangle(Vector3 origin, Vector3 dir, Vector3 a, Vector3 b,
            Vector3 c, out float distance)
        {
            distance = 0f;
            Vector3 e1 = b - a, e2 = c - a;
            Vector3 p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < .000001f) return false;
            float inv = 1f / det;
            Vector3 s = origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < -.00001f || u > 1.00001f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(dir, q) * inv;
            if (v < -.00001f || u + v > 1.00001f) return false;
            distance = Vector3.Dot(e2, q) * inv;
            return distance >= 0f;
        }
    }
}
