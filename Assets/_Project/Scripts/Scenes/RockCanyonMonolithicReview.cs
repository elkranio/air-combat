using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // ROCK03B3 only. Actual render meshes and radar obstacles share one filter.
    // Changing a specimen invalidates the old geometry cache via OnDisable/Enable.
    [DisallowMultipleComponent]
    public sealed class RockCanyonMonolithicReview : MonoBehaviour
    {
        [SerializeField] private MeshFilter[] walls;
        [SerializeField] private Mesh[] variants; // D2, F1, F2, E2: inner/outer pairs
        [SerializeField] private Material[] stone;
        [SerializeField] private Material[] caps;
        private int selected = 2;
        private static readonly string[] Labels = {"D2 / reference", "F1 / vertical monolith", "F2 / inclined monolith", "F3 / pale crests", "E2 / reference"};

        public void Configure(MeshFilter[] filters, Mesh[] meshes, Material[] palette, Material[] palePalette)
        {
            walls = filters; variants = meshes; stone = palette; caps = palePalette;
            Select(2);
        }
        private void Awake() => Select(2);
        private void Select(int choice)
        {
            if (walls == null || walls.Length != 2 || variants == null || variants.Length != 8 ||
                stone == null || stone.Length != 3 || caps == null || caps.Length != 3) return;
            choice = Mathf.Clamp(choice, 0, 4);
            int pair = choice == 3 ? 2 : choice == 4 ? 3 : choice;
            for (int i = 0; i < 2; i++)
                if (!walls[i] || !variants[pair * 2 + i] || !walls[i].GetComponent<RadarTerrainObstacle>() || !walls[i].GetComponent<MeshRenderer>()) return;
            for (int i = 0; i < 2; i++)
            {
                var wall = walls[i]; var mesh = variants[pair * 2 + i];
                var obstacle = wall.GetComponent<RadarTerrainObstacle>();
                if (wall.sharedMesh != mesh)
                {
                    obstacle.enabled = false;
                    wall.sharedMesh = mesh;
                    obstacle.enabled = true;
                }
                // F2/F3 use the exact same mesh and geometry; only materials change.
                wall.GetComponent<MeshRenderer>().sharedMaterials = mesh.subMeshCount == 6 ?
                    new[] { stone[0], stone[1], stone[2], choice == 3 ? caps[0] : stone[0],
                        choice == 3 ? caps[1] : stone[1], choice == 3 ? caps[2] : stone[2] } : stone;
            }
            selected = choice;
        }
        private void Update()
        {
            var k = Keyboard.current; if (k == null || !Application.isFocused) return;
            if (k.digit0Key.wasPressedThisFrame) Select(0);
            if (k.digit1Key.wasPressedThisFrame) Select(1);
            if (k.digit2Key.wasPressedThisFrame) Select(2);
            if (k.digit3Key.wasPressedThisFrame) Select(3);
            if (k.digit4Key.wasPressedThisFrame) Select(4);
        }
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12,66,Mathf.Min(650,Screen.width-24),48),"ROCK03B3 / " + Labels[selected]);
            GUI.Label(new Rect(22,88,Mathf.Min(630,Screen.width-44),22),"0 D2 | 1 F1 | 2 F2 | 3 pale crests | 4 E2 | R restart");
        }
    }
}
