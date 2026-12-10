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
        private readonly CrashTerrainQuery terrain;
        private readonly List<Part> parts = new List<Part>(3);
        private Part detached;
        private Vector3 velocity, angular;
        private bool grounded;
        private AircraftGroundWreck ground;
        internal AircraftSection LostSection => detached != null ? detached.data.kind : AircraftSection.Body;
        internal bool IsReady => parts.Count == 3;
        internal bool IsFlying => detached != null && !grounded && detached.root && detached.root.gameObject.activeSelf;
        internal Transform DetachedTransform => detached != null ? detached.root : null;
        internal Vector3 DetachedVelocity => velocity;

        internal AircraftBreakupRig(Transform model, Transform owner, AircraftBreakupSet set, DamageTrailPool fx, IGroundImpactResponse groundResponse = null, CrashTerrainQuery terrain = null)
        {
            this.model = model;
            this.terrain = terrain;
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
            ground = new AircraftGroundWreck(model, owner, fx, parts[0].originals[0].GetComponent<MeshRenderer>(), groundResponse, terrain);
        }

        internal void TickGround(float dt) => ground?.Tick(dt);
        internal bool LandBody(Vector3 position, Vector3 heading, Vector3 impactVelocity, float groundY)
            => ground != null && ground.LandBody(position, heading, impactVelocity, groundY, LostSection);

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
            if (terrain != null)
            {
                Bounds local = detached.modelBounds;
                local.center -= detached.data.pivot;
                float gap = terrain.BoxClearance(t,next,local,groundY,out Vector3 touch);
                if (gap <= 0f)
                {
                    Vector3 correction = Vector3.up*(-gap);
                    Land(next+correction,touch+correction,groundY);
                    return;
                }
                t.position=next;
                return;
            }
            // Flat ground fallback. Use a conservative rotated bound while falling
            // so the outboard tip does not travel through the floor.
            Bounds bounds = detached.modelBounds;
            Vector3 localCenter = bounds.center - detached.data.pivot;
            Vector3 extents = bounds.extents;
            Vector3 x = t.TransformVector(Vector3.right * extents.x);
            Vector3 y = t.TransformVector(Vector3.up * extents.y);
            Vector3 z = t.TransformVector(Vector3.forward * extents.z);
            Vector3 support = t.TransformVector(localCenter) - x * Mathf.Sign(x.y)
                - y * Mathf.Sign(y.y) - z * Mathf.Sign(z.y);
            if (next.y + support.y <= groundY)
            {
                Vector3 corrected = next + Vector3.up * (groundY - next.y - support.y);
                Land(corrected, corrected + support, groundY);
                return;
            }
            t.position = next;
        }

        private void Land(Vector3 next, Vector3 contact, float groundY)
        {
            var t = detached.root;
            Vector3 heading = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (heading.sqrMagnitude < .01f) heading = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            // The air-scale section breaks into compact ground-scale fragments under
            // the contact burst. Its old airborne emitter stops immediately.
            ground?.LandSection(Vector3.Lerp(next,contact,.35f), heading, velocity, groundY, detached.data.kind);
            t.position = next;
            grounded = true;
            t.gameObject.SetActive(false);
            velocity = angular = Vector3.zero;
        }

        internal void Reset()
        {
            if (!IsReady) return;
            if (detached != null)
            {
                for (int i = 0; i < detached.originals.Length; i++)
                    if (detached.originals[i]) detached.originals[i].sharedMesh = detached.data.pieces[i].source;
                if (detached.root) detached.root.gameObject.SetActive(false);
            }
            detached = null;
            grounded = false;
            ground?.Reset();
            velocity = angular = Vector3.zero;
        }
        internal void Dispose()
        {
            Reset();
            foreach (var part in parts) if (part.root) Object.Destroy(part.root.gameObject);
            parts.Clear();
            ground?.Dispose();
            ground = null;
        }
    }
}
