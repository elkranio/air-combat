using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lynx02Study
{
    // Only installed on the copied M01 review scene. No combat tuning or new movement.
    [DisallowMultipleComponent]
    public sealed class LynxReviewSwitch : MonoBehaviour
    {
        [Serializable] public sealed class Choice
        {
            public string label;
            public Mesh[] meshes;
            public bool customNozzles;
            public Vector3 leftNozzle, rightNozzle; // Chassis-local coordinates.
        }
        [SerializeField] private MeshFilter[] slots;
        [SerializeField] private Choice[] choices;
        [SerializeField] private int selected;
        [SerializeField] private Transform nozzleFrame, engineLeft, engineRight;
        [SerializeField] private Vector3 originalLeft, originalRight; // Socket-parent local.

#if UNITY_EDITOR
        public Mesh[] GetOriginalMeshes() => choices != null && choices.Length > 0 && choices[0] != null
            ? choices[0].meshes : null;

        public void Configure(MeshFilter[] modelSlots, Choice[] models, AirCombat.JetChassis chassis)
        {
            slots = modelSlots;
            choices = models;
            // Preserve the stock pose on repeat installs; switching only moves the
            // existing socket transforms, not the VFX objects attached to them.
            if (nozzleFrame != chassis.transform || engineLeft != chassis.EngineLeft ||
                engineRight != chassis.EngineRight)
            {
                nozzleFrame = chassis.transform;
                engineLeft = chassis.EngineLeft;
                engineRight = chassis.EngineRight;
                originalLeft = engineLeft.localPosition;
                originalRight = engineRight.localPosition;
            }
            selected = 0;
        }
#endif
        private void Awake()
        {
            // The production prefab now inherits A2; this archived geometry
            // comparison deliberately keeps its original five flat materials.
#if UNITY_EDITOR
            string[] names = { "Hull", "Wing", "Dark", "Glass", "Mark" };
            if (slots != null && slots.Length == names.Length)
                for (int i = 0; i < slots.Length; i++)
                {
                    var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                        "Assets/_Project/Art/Aircraft/PF02_Lynx/PF02_" + names[i] + ".mat");
                    if (slots[i] && material) slots[i].GetComponent<MeshRenderer>().sharedMaterial = material;
                }
#endif
            var flames = GetComponentInChildren<AirCombat.AfterburnerVfx>(true);
            if (flames) flames.UseLegacyForReview();
            var style = GetComponent<AirCombat.AutocannonTracerStyle>();
            if (style) { style.Variant = 0; style.RadiantMuzzle = false; }
            Select(selected);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f6Key.wasPressedThisFrame) Select(0);
            else if (keyboard.f7Key.wasPressedThisFrame) Select(1);
            else if (keyboard.f8Key.wasPressedThisFrame) Select(2);
            else if (keyboard.f9Key.wasPressedThisFrame) Select(3);
            else if (keyboard.f10Key.wasPressedThisFrame) Select(4);
            else if (keyboard.f11Key.wasPressedThisFrame) Select(5);
            else if (keyboard.f12Key.wasPressedThisFrame) Select(6);
        }

        public void Select(int index)
        {
            if (slots == null || choices == null || index < 0 || index >= choices.Length) return;
            var choice = choices[index];
            if (choice == null || choice.meshes == null || choice.meshes.Length != slots.Length) return;
            for (int i = 0; i < slots.Length; ++i)
                if (slots[i] == null || choice.meshes[i] == null) return;
            for (int i = 0; i < slots.Length; ++i) slots[i].sharedMesh = choice.meshes[i];
            if (nozzleFrame != null && engineLeft != null && engineRight != null)
            {
                if (choice.customNozzles)
                {
                    engineLeft.position = nozzleFrame.TransformPoint(choice.leftNozzle);
                    engineRight.position = nozzleFrame.TransformPoint(choice.rightNozzle);
                }
                else
                {
                    engineLeft.localPosition = originalLeft;
                    engineRight.localPosition = originalRight;
                }
            }
            selected = index;
        }

        private void OnGUI()
        {
            if (choices == null || selected < 0 || selected >= choices.Length) return;
            float width = Mathf.Min(850f, Screen.width - 20f);
            GUI.Box(new Rect((Screen.width - width) * .5f, 10f, width, 42f),
                "LYNX MODEL REVIEW  |  " + choices[selected].label + "\nF6 Original   F7 M4   F8 M3B   F9 M2   |   F10 L5   F11 L4B   F12 M3A");
        }
    }
}
