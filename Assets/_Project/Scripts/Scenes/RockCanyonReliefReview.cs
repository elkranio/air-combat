using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Isolated art/flight comparison. No changes to campaign rock registration.
    [DisallowMultipleComponent]
    public sealed class RockCanyonReliefReview : MonoBehaviour
    {
        [SerializeField] private MeshFilter[] walls;
        [SerializeField] private Mesh[] variants; // F1, G1A, G1B, D2, F2 pairs
        [SerializeField] private Material[] stone;
        private int selected=1;
        private static readonly string[] Labels = {"F1 / reference", "G1A / shallow buttresses", "G1B / stronger buttresses", "D2 / reference", "F2 / reference"};

        public void Configure(MeshFilter[] filters, Mesh[] meshes, Material[] palette)
        { walls=filters; variants=meshes; stone=palette; Select(1); }
        private void Awake() => Select(1);
        private void Select(int choice)
        {
            if(walls==null||walls.Length!=2||variants==null||variants.Length!=10||stone==null||stone.Length!=3) return;
            choice=Mathf.Clamp(choice,0,4);
            for(int i=0;i<2;i++)
                if(!walls[i]||!variants[choice*2+i]||!walls[i].GetComponent<RadarTerrainObstacle>()||!walls[i].GetComponent<MeshRenderer>())return;
            for(int i=0;i<2;i++)
            {
                var wall=walls[i]; var mesh=variants[choice*2+i];
                var obstacle=wall.GetComponent<RadarTerrainObstacle>();
                if(wall.sharedMesh!=mesh)
                {
                    obstacle.enabled=false;
                    wall.sharedMesh=mesh;
                    obstacle.enabled=true;
                }
                // F2's six slots include pale masks; use the original stone only.
                wall.GetComponent<MeshRenderer>().sharedMaterials=mesh.subMeshCount==6?
                    new[]{stone[0],stone[1],stone[2],stone[0],stone[1],stone[2]}:stone;
            }
            selected=choice;
        }
        private void Update()
        {
            var k=Keyboard.current;if(k==null||!Application.isFocused)return;
            if(k.digit0Key.wasPressedThisFrame)Select(0);
            if(k.digit1Key.wasPressedThisFrame)Select(1);
            if(k.digit2Key.wasPressedThisFrame)Select(2);
            if(k.digit3Key.wasPressedThisFrame)Select(3);
            if(k.digit4Key.wasPressedThisFrame)Select(4);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,66,Mathf.Min(650,Screen.width-24),48),"ROCK03C / "+Labels[selected]);
            GUI.Label(new Rect(22,88,Mathf.Min(630,Screen.width-44),22),"0 F1 | 1 G1A | 2 G1B | 3 D2 | 4 F2 | R restart");
        }
    }
}
