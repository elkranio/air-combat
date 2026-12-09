using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // One prepared set per target; all mesh assets shared across targets. No
    // geometry generation, colliders or GameObject creation on the lethal hit.
    internal sealed class AircraftBreakupRig
    {
        private sealed class Part
        {
            internal AircraftBreakupSet.Section data;
            internal Transform root;
            internal MeshFilter[] originals;
            internal Bounds modelBounds;
        }
        private readonly Transform model;
        private readonly List<Part> parts = new List<Part>(3);
        private Part detached;
        private Vector3 velocity, angular;
        private bool grounded;
        private Mesh scrapMesh;
        private readonly Transform[] scraps = new Transform[3];
        internal AircraftSection LostSection => detached != null ? detached.data.kind : AircraftSection.Body;
        internal bool IsReady => parts.Count == 3;
        internal bool IsFlying => detached != null && !grounded && detached.root.gameObject.activeSelf;
        internal Transform DetachedTransform => detached != null ? detached.root : null;
        internal Vector3 DetachedVelocity => velocity;

        internal AircraftBreakupRig(Transform model, Transform owner, AircraftBreakupSet set)
        {
            this.model = model;
            if (!model || !owner || !set || set.sections == null) return;
            // Validate every source binding before allocating any objects.
            foreach (var section in set.sections)
            {
                if (section == null || section.kind == AircraftSection.Body || section.pieces == null || section.pieces.Length == 0) { parts.Clear(); return; }
                var filters = new MeshFilter[section.pieces.Length];
                for (int i = 0; i < filters.Length; i++)
                {
                    var piece = section.pieces[i];
                    if (piece == null || !piece.source || !piece.remaining || !piece.detached) { parts.Clear(); return; }
                    var child = model.Find(piece.partName);
                    if (!child || !child.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh != piece.source ||
                        !child.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterials.Length != 1) { parts.Clear(); return; }
                    filters[i] = filter;
                }
                Bounds bounds = section.pieces[0].detached.bounds;
                for (int i = 1; i < section.pieces.Length; i++)
                    bounds.Encapsulate(section.pieces[i].detached.bounds);
                parts.Add(new Part { data = section, originals = filters, modelBounds = bounds });
            }
            if (parts.Count != 3 || parts[0].data.kind == parts[1].data.kind || parts[0].data.kind == parts[2].data.kind || parts[1].data.kind == parts[2].data.kind)
            { parts.Clear(); return; }
            foreach (var part in parts)
            {
                var go = new GameObject(model.name + " / detached " + part.data.kind);
                go.SetActive(false);
                part.root = go.transform;
                part.root.SetParent(owner, false);
                for (int i = 0; i < part.originals.Length; i++)
                {
                    var child = new GameObject(part.data.pieces[i].partName);
                    child.transform.SetParent(part.root, false);
                    child.transform.localPosition = -part.data.pivot;
                    child.AddComponent<MeshFilter>().sharedMesh = part.data.pieces[i].detached;
                    var src = part.originals[i].GetComponent<MeshRenderer>();
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = src.sharedMaterial;
                    renderer.shadowCastingMode = src.shadowCastingMode;
                    renderer.receiveShadows = src.receiveShadows;
                    renderer.lightProbeUsage = src.lightProbeUsage;
                    renderer.reflectionProbeUsage = src.reflectionProbeUsage;
                    child.layer = src.gameObject.layer;
                }
            }
            // Prepare three small static scraps once per target, not on impact.
            var dark = model.Find("Dark");
            var sourceRenderer = dark ? dark.GetComponent<MeshRenderer>() : null;
            if (!sourceRenderer) sourceRenderer = parts[0].originals[0].GetComponent<MeshRenderer>();
            scrapMesh = MakeScrapMesh();
            for (int i = 0; i < scraps.Length; i++)
            {
                var go = new GameObject(model.name + " / ground scrap " + i);
                go.SetActive(false);
                go.layer = sourceRenderer.gameObject.layer;
                scraps[i] = go.transform;
                scraps[i].SetParent(owner, false);
                go.AddComponent<MeshFilter>().sharedMesh = scrapMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = sourceRenderer.sharedMaterial;
                renderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
                renderer.receiveShadows = sourceRenderer.receiveShadows;
            }
        }

        internal Transform Detach(AircraftSection section, Vector3 aircraftVelocity)
        {
            if (!IsReady || detached != null || section == AircraftSection.Body) return null;
            foreach (var part in parts)
            {
                if (part.data.kind != section) continue;
                detached = part;
                grounded = false;
                part.root.SetPositionAndRotation(model.TransformPoint(part.data.pivot), model.rotation);
                // The authored range uses unit-scale rigid models and owner.
                part.root.localScale = model.lossyScale;
                for (int i = 0; i < part.originals.Length; i++)
                    part.originals[i].sharedMesh = part.data.pieces[i].remaining;
                float sign = section == AircraftSection.LeftWing ? -1f : 1f;
                Vector3 eject = section == AircraftSection.Tail ? -model.forward * 7f : model.right * (sign * 8f);
                velocity = aircraftVelocity * .85f + eject + Vector3.down * 3f;
                angular = section == AircraftSection.Tail ? new Vector3(95f, 35f, 55f) : new Vector3(55f, sign * 38f, sign * 130f);
                part.root.gameObject.SetActive(true);
                return part.root;
            }
            return null;
        }

        internal void Tick(float dt, float groundY)
        {
            if (!IsFlying || dt <= 0f) return;
            var t = detached.root;
            Vector3 next = t.position + velocity * dt + Vector3.down * (12f * dt * dt);
            velocity += Vector3.down * (24f * dt);
            t.rotation *= Quaternion.Euler(angular * dt);
            // Flat ground only. Use a conservative rotated bound while falling
            // so the outboard tip does not travel through the floor.
            Bounds bounds = detached.modelBounds;
            Vector3 localCenter = bounds.center - detached.data.pivot;
            Vector3 extents = bounds.extents;
            float lower = t.TransformVector(localCenter).y -
                Mathf.Abs(t.TransformVector(Vector3.right * extents.x).y) -
                Mathf.Abs(t.TransformVector(Vector3.up * extents.y).y) -
                Mathf.Abs(t.TransformVector(Vector3.forward * extents.z).y);
            if (next.y + lower <= groundY)
            {
                Land(next, groundY);
                return;
            }
            t.position = next;
        }

        private void Land(Vector3 next, float groundY)
        {
            var t = detached.root;
            Vector3 heading = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (heading.sqrMagnitude < .01f) heading = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (heading.sqrMagnitude < .01f) heading = Vector3.forward;
            t.rotation = Quaternion.LookRotation(heading, Vector3.up);
            Bounds bounds = detached.modelBounds;
            float bottom = (bounds.min.y - detached.data.pivot.y) * t.lossyScale.y;
            t.position = new Vector3(next.x, groundY - bottom + .035f, next.z);
            grounded = true;
            velocity = angular = Vector3.zero;
            // Keep the large piece visible but stop its airborne fire emitter.
            // Scatter three tiny pieces beyond the bounds of the settled section.
            Vector3 center = t.TransformPoint(bounds.center - detached.data.pivot);
            Vector3 extents = Vector3.Scale(bounds.extents, t.lossyScale);
            for (int i = 0; i < scraps.Length; i++)
            {
                var scrap = scraps[i];
                if (!scrap) continue;
                float side = i == 1 ? -1f : 1f;
                Vector3 p = center + t.right * (side * (extents.x * (i == 2 ? .75f : .45f) + .4f))
                    + t.forward * ((i == 0 ? 1f : -1f) * (extents.z + .7f + .5f * i));
                p.y = groundY + .025f;
                scrap.SetPositionAndRotation(p, t.rotation * Quaternion.Euler(0f, 35f + i * 117f, 0f));
                scrap.localScale = Vector3.one * (.72f + i * .18f);
                scrap.gameObject.SetActive(true);
            }
        }

        private static Mesh MakeScrapMesh()
        {
            var a = new Vector3(-.48f,0f,-.28f);
            var b = new Vector3(.51f,0f,-.20f);
            var c = new Vector3(.10f,0f,.42f);
            var d = a + Vector3.up * .18f;
            var e = b + Vector3.up * .28f;
            var f = c + Vector3.up * .12f;
            // Split faces for crisp low-poly normals, flat underside.
            var vertices = new[] { a,b,c, d,f,e, a,d,e,a,e,b, b,e,f,b,f,c, c,f,d,c,d,a };
            var indices = new int[vertices.Length];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            var mesh = new Mesh { name = "DEATH02 / ground scrap", vertices = vertices,
                triangles = indices, uv = new Vector2[vertices.Length] };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        internal void Reset()
        {
            if (!IsReady) return;
            if (detached != null)
            {
                for (int i = 0; i < detached.originals.Length; i++)
                    detached.originals[i].sharedMesh = detached.data.pieces[i].source;
                if (detached.root) detached.root.gameObject.SetActive(false);
            }
            detached = null;
            grounded = false;
            foreach (var scrap in scraps) if (scrap) scrap.gameObject.SetActive(false);
            velocity = angular = Vector3.zero;
        }
        internal void Dispose()
        {
            Reset();
            foreach (var part in parts) if (part.root) Object.Destroy(part.root.gameObject);
            parts.Clear();
            foreach (var scrap in scraps) if (scrap) Object.Destroy(scrap.gameObject);
            if (scrapMesh) Object.Destroy(scrapMesh);
        }
    }
}
