using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Shared authored arcade presentation for the sandbox and M05. No physics,
    // guidance or damage query; the owning encounter decides the outcome.
    internal sealed class M05StrikeBombReview : IDisposable
    {
        private const float ClipSeconds = 1.8f;
        private readonly Transform root, carrier, island, bridge;
        private readonly MeshFilter islandMesh;
        private readonly MeshRenderer islandRenderer;
        private readonly Mesh original, damaged;
        private readonly Material[] originalMaterials, damagedMaterials;
        private readonly Material bombMaterial, burntMaterial;
        private readonly CombatHitFeedback feedback;
        private readonly Transform[] props = new Transform[2];
        private readonly Vector3[] origins = new Vector3[2];
        private readonly float[] ages = new float[2];
        private readonly bool[] released = new bool[2], arrived = new bool[2];
        private float smokeDebt, cloudDebt, fireDebt;
        private bool bridgeDown;
        private int releases, impacts;
        internal bool HasReleased => releases > 0;
        internal bool InFlight => releases > impacts;
        internal bool BridgeDown => bridgeDown;
        internal string Status => $"BOMBS {releases}/2 | IMPACTS {impacts}/2 | BRIDGE {(bridgeDown ? "DESTROYED" : "INTACT")}";
        internal Vector3 CameraFocus
        {
            get
            {
                for (int i = 0; i < props.Length; i++)
                    if (released[i] && !arrived[i]) return Vector3.Lerp(props[i].position, bridge.position, .5f);
                return bridge.position;
            }
        }

        internal M05StrikeBombReview(Transform parent, Transform ship, Transform islandPart, Transform marker, CombatHitFeedback fx)
        {
            root = new GameObject("STRIKEBOMB01 / runtime review").transform;
            root.SetParent(parent, false);
            carrier = ship; island = islandPart; bridge = marker; feedback = fx;
            islandMesh = island.GetComponent<MeshFilter>(); islandRenderer = island.GetComponent<MeshRenderer>();
            original = islandMesh.sharedMesh; originalMaterials = islandRenderer.sharedMaterials;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("STRIKEBOMB01: missing URP/Lit.");
            bombMaterial = new Material(shader) { name = "STRIKEBOMB01 / olive prop" };
            bombMaterial.SetColor("_BaseColor", new Color(.30f,.34f,.23f));
            bombMaterial.SetFloat("_Smoothness", .1f);
            burntMaterial = new Material(shader) { name = "STRIKEBOMB01 / scorched metal" };
            burntMaterial.SetColor("_BaseColor", new Color(.12f,.10f,.09f));
            burntMaterial.SetFloat("_Smoothness", .05f);
            // DC11's entire island is one native mesh. Retain the lower island
            // and compress only its upper visual triangles into a dark wreck.
            // Never mutate the shared source mesh or any gameplay collider.
            damaged = Object.Instantiate(original);
            damaged.name = "STRIKEBOMB01 / island wreck (runtime)";
            var vertices = original.vertices;
            var upper = new bool[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = carrier.InverseTransformPoint(island.TransformPoint(vertices[i]));
                if (p.y <= 36.73f) continue;
                upper[i] = true;
                float height = p.y - 36.73f;
                p.y = 36.73f + height * .16f;
                p.x += Mathf.Sin(p.z * .37f) * Mathf.Min(height*.14f, 2.8f);
                vertices[i] = island.InverseTransformPoint(carrier.TransformPoint(p));
            }
            var scorched = new List<int>();
            int slots = original.subMeshCount;
            damaged.subMeshCount = slots + 1;
            damaged.vertices = vertices;
            for (int i = 0; i < slots; i++)
            {
                var intact = new List<int>(); var indices = original.GetTriangles(i);
                for (int j = 0; j < indices.Length; j += 3)
                {
                    var a = indices[j]; var b = indices[j+1]; var c = indices[j+2];
                    var target = upper[a] || upper[b] || upper[c] ? scorched : intact;
                    target.Add(a); target.Add(b); target.Add(c);
                }
                damaged.SetTriangles(intact, i, false);
            }
            damaged.SetTriangles(scorched, slots, false);
            damaged.RecalculateNormals(); damaged.RecalculateBounds();
            damagedMaterials = new Material[slots+1];
            Array.Copy(originalMaterials, damagedMaterials, Mathf.Min(slots,originalMaterials.Length));
            damagedMaterials[slots] = burntMaterial;
            for (int i = 0; i < props.Length; i++)
            {
                var node = new GameObject($"SB02 / bomb {i+1:00}").transform;
                node.SetParent(root, false);
                // Same visual vocabulary as BOMB01, a slightly larger prop.
                Part(node, PrimitiveType.Capsule, Vector3.zero, new Vector3(2f,3.3f,2f), Quaternion.Euler(90f,0f,0f));
                Part(node, PrimitiveType.Cube, new Vector3(0f,0f,-2.4f), new Vector3(3f,.18f,1.5f), Quaternion.identity);
                Part(node, PrimitiveType.Cube, new Vector3(0f,0f,-2.4f), new Vector3(.18f,3f,1.5f), Quaternion.identity);
                props[i] = node; node.gameObject.SetActive(false);
            }
        }

        private void Part(Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.transform.SetParent(parent,false);
            go.transform.SetLocalPositionAndRotation(pos,rotation); go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>(); collider.enabled = false; Object.Destroy(collider);
            go.GetComponent<Renderer>().sharedMaterial = bombMaterial;
        }

        internal void Release(int slot, Vector3 origin, Vector3 course)
        {
            if (released[slot]) return;
            released[slot] = true; releases++; ages[slot] = 0f; origins[slot] = origin;
            props[slot].SetPositionAndRotation(origin,Quaternion.LookRotation(course, Vector3.up));
            props[slot].gameObject.SetActive(true);
            Debug.Log($"STRIKEBOMB01: SB02 {slot+1:00} RELEASE | {releases}/2", root);
        }

        // Fixed-duration visual clip: the marker is an authored story endpoint,
        // not an acquired target; no physical trajectory solver or hit query.
        internal void Tick(float dt)
        {
            for (int i = 0; i < props.Length; i++)
            {
                if (!released[i] || arrived[i]) continue;
                ages[i] += dt;
                float t = Mathf.Clamp01(ages[i] / ClipSeconds);
                Vector3 p = Vector3.Lerp(origins[i], bridge.position, t);
                p.y = Mathf.Lerp(origins[i].y, bridge.position.y, t*t);
                Vector3 delta = p - props[i].position;
                if (delta.sqrMagnitude > .0001f) props[i].rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                props[i].position = p;
                if (t < 1f) continue;
                arrived[i] = true; impacts++; props[i].gameObject.SetActive(false);
                if (bridgeDown)
                {
                    Debug.Log($"STRIKEBOMB01: SB02 {i+1:00} REDUNDANT IMPACT | bridge already destroyed", root);
                    continue;
                }
                bridgeDown = true;
                islandMesh.sharedMesh = damaged; islandRenderer.sharedMaterials = damagedMaterials;
                feedback.EmitTerrainCrash(bridge.position);
                feedback.EmitInterceptionBurst(bridge.position, Vector3.up);
                Debug.Log($"STRIKEBOMB01: SB02 {i+1:00} IMPACT | BRIDGE DESTROYED", root);
            }
            if (bridgeDown)
            {
                Vector3 burn = bridge.position - carrier.up*4f;
                feedback.EmitStationWreck(burn, dt, ref smokeDebt, ref cloudDebt, ref fireDebt);
            }
        }

        internal void Reset()
        {
            islandMesh.sharedMesh = original; islandRenderer.sharedMaterials = originalMaterials;
            bridgeDown = false; releases = impacts = 0;
            smokeDebt = cloudDebt = fireDebt = 0f;
            for (int i = 0; i < props.Length; i++)
            {
                props[i].gameObject.SetActive(false); released[i] = arrived[i] = false; ages[i] = 0f;
            }
        }

        public void Dispose()
        {
            if (islandMesh) islandMesh.sharedMesh = original;
            if (islandRenderer) islandRenderer.sharedMaterials = originalMaterials;
            if (root) Object.Destroy(root.gameObject);
            Object.Destroy(damaged); Object.Destroy(bombMaterial); Object.Destroy(burntMaterial);
        }
    }
}
