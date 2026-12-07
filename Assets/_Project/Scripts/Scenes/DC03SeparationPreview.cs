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
        [SerializeField] private bool motionStudy;
        [SerializeField] private bool externalClock;
        private const float Duration = 5f;
        private float ReviewDuration => motionStudy ? 6.5f : Duration;
        private const float Reveal = 1.35f;
        private readonly Transform[] pieces = new Transform[2];
        private readonly Mesh[] ownedMeshes = new Mesh[2];
        private readonly Transform[] accents = new Transform[3];
        private Transform intact, visualRoot;
        private float time, yaw = 35f;
        private bool paused, gameScale;

        public void Configure(Camera camera, Mesh body, Material[] bodyPaint, Mesh fragment, Material[] colors, bool scenicMotion = false)
        {
            view = camera; sourceMesh = body; sourcePaint = bodyPaint;
            fragmentMesh = fragment; fragmentPaint = colors; motionStudy = scenicMotion;
            Frame();
        }

        // The independent review still owns its clock unless a saved storyboard opts in.
        public void UseExternalClock() => externalClock = true;

        public void SampleReview(float at, bool wide, float angle)
        {
            if (!externalClock || !visualRoot) return;
            time = Mathf.Clamp(at, 0f, ReviewDuration);
            gameScale = wide;
            yaw = angle;
            Frame(); Sample(time);
        }

        public Camera ReviewCamera => view;

        // The sequence uses its own peel. The independent review keeps Sample().
        public void SampleExterior(float age, Vector3 position, Quaternion rotation)
        {
            if (!externalClock || !visualRoot) return;
            transform.SetPositionAndRotation(position, rotation);
            visualRoot.localPosition = Vector3.zero;
            intact.gameObject.SetActive(age < 0f);
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                float departure = i == 0 ? 1.4f : 1.6f;
                piece.gameObject.SetActive(age >= 0f && age < departure);
                if (!piece.gameObject.activeSelf) continue;
                float sign = i == 0 ? -1f : 1f;
                float kick = 1f - Mathf.Exp(-age * 15f);
                piece.localPosition = new Vector3(sign * (5f * kick + 14f * age),
                    sign * 2f * kick - 9f * age * age, -age * (i == 0 ? 139f : 122f));
                piece.localRotation = Quaternion.Euler(12f * kick + 46f * age,
                    sign * (23f * kick + 40f * age), sign * 175f * age);
                piece.localScale = Vector3.one;
            }
            foreach (var accent in accents) accent.gameObject.SetActive(false);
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
            if (externalClock || !visualRoot) return;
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
            time = Mathf.Clamp(time, 0f, ReviewDuration);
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
            // Reveal the existing full-size scenic row with the exterior peel.
            // The closed exterior is the pre-reveal visual; no scale-in effect.
            float fan = Ease((at - Reveal - 1.30f) / .65f);
            for (int i = 0; i < accents.Length; i++)
            {
                var accent = accents[i];
                float slot = i - 1;
                accent.gameObject.SetActive(revealed);
                var rowPose = new Vector3(0f, 0f, -2.5f + slot * 5.5f);
                var finalPose = new Vector3(slot * 8f, 1.5f, i == 1 ? 12f : 7f);
                accent.localPosition = motionStudy ? ScenicPose(i, at) : Vector3.Lerp(rowPose, finalPose, fan);
                float turn = motionStudy ? Ease((at - Reveal - .5f) / 2f) : fan;
                accent.localRotation = Quaternion.Euler(0f, slot * (motionStudy ? 8f : 14f) * turn, 0f);
                accent.localScale = Vector3.one;
            }
        }

        // Local display keyframes only, independent of world positions, targets or physics.
        private static Vector3 ScenicPose(int index, float at)
        {
            float slot = index - 1;
            var start = new Vector3(0f, 0f, -2.5f + slot * 5.5f);
            var end = new Vector3(index == 1 ? 2f : slot * 5f, .8f + index * .35f, 35f + slot * 11f);
            float u = Mathf.Clamp01((at - Reveal - .45f - (2 - index) * .17f) / 4.3f);
            // Deliberately stagger the visual beats rather than expanding into a horizontal fan.
            float move = u * u * (3f - 2f * u);
            return Vector3.Lerp(start, end, move);
        }

        private void Frame()
        {
            if (!view) return;
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            Vector3 center = transform.position;
            if (motionStudy)
            {
                var composition = (ScenicPose(0, time) + ScenicPose(1, time) + ScenicPose(2, time)) / 3f;
                center = transform.TransformPoint(composition * Ease((time - Reveal) / .7f));
            }
            view.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 100f, rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(24f, 26f / Mathf.Max(.2f, view.aspect));
        }

        private void OnGUI()
        {
            if (externalClock || !visualRoot) return;
            GUI.Box(new Rect(12f, 12f, 480f, 82f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 460f, 22f), motionStudy ? "C04c.1 / SCENIC MOTION" : "DC03c / ROW REVEAL — C03b ART REVIEW");
            GUI.Label(new Rect(22f, 40f, 460f, 22f), $"F6 {(gameScale ? "GAME" : "CLOSE")}  |  F7 TURN  |  F12 / R REPLAY");
            GUI.Label(new Rect(22f, 63f, 460f, 22f), $"SPACE PAUSE  |  ARROWS SCRUB  |  {time:F2} / {ReviewDuration:F1} s");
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
