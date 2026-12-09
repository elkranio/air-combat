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
        }
        [SerializeField] private MeshFilter[] slots;
        [SerializeField] private Choice[] choices;
        [SerializeField] private int selected;

#if UNITY_EDITOR
        public Mesh[] GetOriginalMeshes() => choices != null && choices.Length > 0 && choices[0] != null
            ? choices[0].meshes : null;

        public void Configure(MeshFilter[] modelSlots, Choice[] models)
        {
            slots = modelSlots;
            choices = models;
            selected = 0;
        }
#endif
        private void Awake() => Select(selected);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            // Keep the previous review keys and add three independent silhouettes.
            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (shift && keyboard.f7Key.wasPressedThisFrame) Select(6);
            else if (shift && keyboard.f8Key.wasPressedThisFrame) Select(7);
            else if (shift && keyboard.f9Key.wasPressedThisFrame) Select(8);
            else if (shift && keyboard.f10Key.wasPressedThisFrame) Select(9);
            else if (keyboard.f6Key.wasPressedThisFrame) Select(0);
            else if (keyboard.f7Key.wasPressedThisFrame) Select(1);
            else if (keyboard.f8Key.wasPressedThisFrame) Select(2);
            else if (keyboard.f9Key.wasPressedThisFrame) Select(3);
            else if (keyboard.f10Key.wasPressedThisFrame) Select(4);
            else if (keyboard.f11Key.wasPressedThisFrame) Select(5);
        }

        public void Select(int index)
        {
            if (slots == null || choices == null || index < 0 || index >= choices.Length) return;
            var choice = choices[index];
            if (choice == null || choice.meshes == null || choice.meshes.Length != slots.Length) return;
            for (int i = 0; i < slots.Length; ++i)
                if (slots[i] == null || choice.meshes[i] == null) return;
            for (int i = 0; i < slots.Length; ++i) slots[i].sharedMesh = choice.meshes[i];
            selected = index;
        }

        private void OnGUI()
        {
            if (choices == null || selected < 0 || selected >= choices.Length) return;
            float width = Mathf.Min(850f, Screen.width - 20f);
            GUI.Box(new Rect((Screen.width - width) * .5f, 10f, width, 62f),
                "LYNX MODEL REVIEW  |  " + choices[selected].label + "\nF6 Original   F7 A Sabre   F8 B Kite   F9 C Panther   F10 A2   F11 C2\nShift+F7 D Fang   Shift+F8 E Scythe   Shift+F9 F Wraith   Shift+F10 G Berkut");
        }
    }
}
