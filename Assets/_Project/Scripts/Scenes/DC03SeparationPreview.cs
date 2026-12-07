using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Reversible, time-sampled motion graphics. Not a flight or combat simulation.
    [DisallowMultipleComponent]
    public sealed class DC03SeparationPreview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Mesh sourceMesh, fragmentMesh;
        [SerializeField] private Material[] sourcePaint, fragmentPaint;
        private const float Duration = 5f;
        private const float Reveal = 1.35f;
        private readonly Transform[] pieces = new Transform[2];
        private readonly Mesh[] ownedMeshes = new Mesh[2];
        private readonly Transform[] accents = new Transform[3];
        private Transform intact, visualRoot;
        private float time, yaw = 35f;
        private bool paused, gameScale;

        public void Configure(Camera camera, Mesh body, Material[] bodyPaint, Mesh fragment, Material[] colors)
        {
            view = camera; sourceMesh = body; sourcePaint = bodyPaint;
            fragmentMesh = fragment; fragmentPaint = colors;
            Frame();
        }

        private void Start()
        {
            if (!view || !sourceMesh || !sourceMesh.isReadable || !fragmentMesh ||
                sourcePaint == null || fragmentPaint == null ||
                sourcePaint.Length != sourceMesh.subMeshCount || fragmentPaint.Length != fragmentMesh.subMeshCount)
            {
                Debug.LogError("DC03c: incomplete scenic render assets.", this);
                enabled = false;
                return;
            }
            visualRoot = new GameObject("DC03c / render-only group").transform;
            visualRoot.SetParent(transform, false);
            intact = MakeVisual("Intact exterior", sourceMesh, sourcePaint);
            // Partition the existing exterior triangles for a graphic peel-away effect.
            // No concealed or internal parts are created.
            var vertices = sourceMesh.vertices;
            for (int side = 0; side < 2; side++)
            {
                var mesh = Instantiate(sourceMesh);
                ownedMeshes[side] = mesh;
                mesh.name = "DC03c / temporary shell artwork " + side;
                for (int slot = 0; slot < sourceMesh.subMeshCount; slot++)
                {
                    var original = sourceMesh.GetTriangles(slot);
                    var selected = new List<int>();
                    for (int j = 0; j < original.Length; j += 3)
                    {
                        float center = vertices[original[j]].x + vertices[original[j+1]].x + vertices[original[j+2]].x;
                        if ((center < 0f ? 0 : 1) != side) continue;
                        selected.Add(original[j]); selected.Add(original[j+1]); selected.Add(original[j+2]);
                    }
                    mesh.SetTriangles(selected, slot, false);
                }
                mesh.RecalculateBounds();
                pieces[side] = MakeVisual("Exterior art piece " + side, mesh, sourcePaint);
            }
            for (int i = 0; i < accents.Length; i++)
                accents[i] = MakeVisual("Graphic fragment " + i, fragmentMesh, fragmentPaint);
            Frame(); Sample(0f);
        }

        private Transform MakeVisual(string label, Mesh mesh, Material[] paint)
        {
            var node = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            node.transform.SetParent(visualRoot, false);
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return node.transform;
        }

        private void Update()
        {
            if (!visualRoot) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null)
            {
                if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
                if (keys.f7Key.wasPressedThisFrame) yaw = Mathf.Repeat(yaw + 45f, 360f);
                if (keys.f12Key.wasPressedThisFrame || keys.rKey.wasPressedThisFrame) { time = 0f; paused = false; }
                if (keys.spaceKey.wasPressedThisFrame) paused = !paused;
                if (keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed)
                {
                    paused = true;
                    time += (keys.rightArrowKey.isPressed ? 1f : -1f) * Time.unscaledDeltaTime;
                }
            }
            if (!paused) time += Time.unscaledDeltaTime;
            time = Mathf.Clamp(time, 0f, Duration);
            Frame(); Sample(time);
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));

        private void Sample(float at)
        {
            bool revealed = at >= Reveal;
            float spread = Ease((at - Reveal) / 1.35f);
            float retire = Ease((at - 2.65f) / .7f);
            visualRoot.localPosition = Vector3.forward * Mathf.Lerp(-7f, 0f, Ease(at / Reveal));
            intact.gameObject.SetActive(!revealed);
            for (int i = 0; i < pieces.Length; i++)
            {
                float sign = i == 0 ? -1f : 1f;
                var piece = pieces[i];
                piece.gameObject.SetActive(revealed && retire < 1f);
                piece.localPosition = new Vector3(sign * 8f * spread, -1.6f * spread, -4f * spread);
                piece.localRotation = Quaternion.Euler(12f * spread, sign * 27f * spread, sign * 18f * spread);
                piece.localScale = Vector3.one * Mathf.Max(.001f, 1f - retire);
            }
            // Establish the row along the exterior artwork, between its two
            // halves, before easing into the accepted final display pose.
            float show = Ease((at - Reveal - .40f) / .45f);
            float fan = Ease((at - Reveal - 1.30f) / .65f);
            for (int i = 0; i < accents.Length; i++)
            {
                var accent = accents[i];
                float slot = i - 1;
                accent.gameObject.SetActive(show > 0f);
                var rowPose = new Vector3(0f, 0f, -2.5f + slot * 5.5f);
                var finalPose = new Vector3(slot * 8f, 1.5f, i == 1 ? 12f : 7f);
                accent.localPosition = Vector3.Lerp(rowPose, finalPose, fan);
                accent.localRotation = Quaternion.Euler(0f, slot * 14f * fan, 0f);
                accent.localScale = Vector3.one * Mathf.Max(.001f, show);
            }
        }

        private void Frame()
        {
            if (!view) return;
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            view.transform.SetPositionAndRotation(transform.position - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(24f, 26f / Mathf.Max(.2f, view.aspect));
        }

        private void OnGUI()
        {
            if (!visualRoot) return;
            GUI.Box(new Rect(12f, 12f, 480f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 460f, 22f), "DC03c / ROW REVEAL — C03b ART REVIEW");
            GUI.Label(new Rect(22f, 40f, 460f, 22f), $"F6 {(gameScale ? "GAME" : "CLOSE")}  |  F7 TURN  |  F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 460f, 22f), $"SPACE PAUSE  |  ARROWS SCRUB  |  {time:F2} / {Duration:F1} s");
        }

        private void OnEnable()
        {
            if (visualRoot) visualRoot.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (visualRoot) visualRoot.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            // The component can be removed without destroying the stage itself.
            // Release the owned visual hierarchy before disposing its private meshes.
            if (visualRoot)
            {
                visualRoot.gameObject.SetActive(false);
                Destroy(visualRoot.gameObject);
                visualRoot = null;
            }
            for (int i = 0; i < ownedMeshes.Length; i++)
            {
                if (ownedMeshes[i]) Destroy(ownedMeshes[i]);
                ownedMeshes[i] = null;
            }
        }
    }
}
