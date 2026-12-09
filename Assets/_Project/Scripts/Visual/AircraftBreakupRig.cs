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
        }
        private readonly Transform model;
        private readonly List<Part> parts = new List<Part>(3);
        private Part detached;
        private Vector3 velocity, angular;
        internal AircraftSection LostSection => detached != null ? detached.data.kind : AircraftSection.Body;
        internal bool IsReady => parts.Count == 3;
        internal bool IsFlying => detached != null && detached.root.gameObject.activeSelf;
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
                parts.Add(new Part { data = section, originals = filters });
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
        }

        internal Transform Detach(AircraftSection section, Vector3 aircraftVelocity)
        {
            if (!IsReady || detached != null || section == AircraftSection.Body) return null;
            foreach (var part in parts)
            {
                if (part.data.kind != section) continue;
                detached = part;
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
            if (next.y <= groundY + 1.5f)
            {
                // Temporary end of detached-part flight; CRASH01/WRECK01 own contact effects.
                t.position = new Vector3(next.x, groundY + 1.5f, next.z);
                t.gameObject.SetActive(false);
                return;
            }
            t.position = next;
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
            velocity = angular = Vector3.zero;
        }
        internal void Dispose()
        {
            Reset();
            foreach (var part in parts) if (part.root) Object.Destroy(part.root.gameObject);
            parts.Clear();
        }
    }
}
