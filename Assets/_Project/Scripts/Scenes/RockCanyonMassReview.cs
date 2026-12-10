using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only switch. Each body owns its own exact closed collision mesh.
    // A baked union removes overlapping internal edges from radar and caution.
    [DisallowMultipleComponent]
    public sealed class RockCanyonMassReview : MonoBehaviour
    {
        [SerializeField] private GameObject[] groups;
        [SerializeField] private MissionMapData[] sections;
        private int selected = 1;
        private static readonly string[] Labels = {"G1B / reference", "H1 / buttress chain", "H2 / mixed towers"};

        public void Configure(GameObject[] roots, MissionMapData[] maps)
        {
            groups = roots; sections = maps;
            for (int i = 0; i < roots.Length; i++) roots[i].SetActive(i == selected);
        }

        private void Start() => Select(1);

        private void Select(int choice)
        {
            if (groups == null || groups.Length != 3 || sections == null || sections.Length != 3) return;
            if (!groups[choice] || !sections[choice]) return;
            // Disable old first; OnEnable/OnDisable refresh the obstacle registry.
            for (int i = 0; i < groups.Length; i++)
                if (i != choice && groups[i]) groups[i].SetActive(false);
            groups[choice].SetActive(true);
            TerrainSectionUnion.RegisterBaked(gameObject.scene, sections[choice]);
            selected = choice;
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || !Application.isFocused) return;
            if (k.digit0Key.wasPressedThisFrame) Select(0);
            if (k.digit1Key.wasPressedThisFrame) Select(1);
            if (k.digit2Key.wasPressedThisFrame) Select(2);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12,66,Mathf.Min(650,Screen.width-24),48),"ROCK03D / "+Labels[selected]);
            GUI.Label(new Rect(22,88,Mathf.Min(630,Screen.width-44),22),"0 G1B | 1 H1 | 2 H2 | R restart | switch away from walls");
        }
    }
}
