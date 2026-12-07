using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Art-only view. No flight/mission state or shared material mutation.
    public sealed class RiverStudyReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private MeshRenderer water;
        [SerializeField] private Material baseline, study, litStudy, facetStudy;
        private MeshFilter waterFilter;
        private Mesh originalMesh, facetMesh;
        [SerializeField] private Vector3[] bookmarks;
        [SerializeField] private Vector4 worldBounds;
        private Vector3 focus;
        private int spot, zoom;
        private int variant;
        private static readonly float[] Scales = {80f, 35f, 220f};

        public void Configure(Camera camera, MeshRenderer surface, Material oldWater, Material newWater,
            Vector3[] points, Vector4 bounds, Material newLitWater = null, Material newFacetWater = null)
        {
            view=camera; water=surface; baseline=oldWater; study=newWater; litStudy=newLitWater; facetStudy=newFacetWater; bookmarks=points; worldBounds=bounds;
            ResetView();
        }
        private void Awake()
        {
            if (water) waterFilter=water.GetComponent<MeshFilter>();
            if (waterFilter) originalMesh=waterFilter.sharedMesh;
            if (facetStudy && originalMesh && originalMesh.isReadable)
                facetMesh=RiverFacetMesh.Build(originalMesh);
            else if (facetStudy) Debug.LogWarning("WATERLAB03: missing readable source footprint.",this);
            ResetView();
        }
        private void OnDestroy()
        {
            if(waterFilter && originalMesh) waterFilter.sharedMesh=originalMesh;
            if(facetMesh) Destroy(facetMesh);
        }
        private void ResetView()
        {
            if (!view || !water || bookmarks==null || bookmarks.Length==0) return;
            spot=zoom=0; variant=facetMesh&&facetStudy?3:litStudy?2:1; focus=bookmarks[0]; Apply();
        }
        private void Update()
        {
            var k=Keyboard.current;
            if (!Application.isFocused || k==null || !view || !water) return;
            if (k.rKey.wasPressedThisFrame) { ResetView(); return; }
            if (k.digit1Key.wasPressedThisFrame) variant=0;
            if (k.digit2Key.wasPressedThisFrame) variant=1;
            if (k.digit3Key.wasPressedThisFrame && litStudy) variant=2;
            if (k.digit4Key.wasPressedThisFrame && facetStudy && facetMesh) variant=3;
            if (k.f6Key.wasPressedThisFrame) zoom=(zoom+1)%Scales.Length;
            if (k.f7Key.wasPressedThisFrame && bookmarks!=null && bookmarks.Length>0)
            { spot=(spot+1)%bookmarks.Length; focus=bookmarks[spot]; }
            Vector2 move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),
                                     (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            if (move.sqrMagnitude>0)
            {
                float speed=k.leftShiftKey.isPressed?220f:70f;
                focus+=new Vector3(move.x,0,move.y).normalized*speed*Time.unscaledDeltaTime;
                focus.x=Mathf.Clamp(focus.x,worldBounds.x,worldBounds.z);
                focus.z=Mathf.Clamp(focus.z,worldBounds.y,worldBounds.w);
            }
            Apply();
        }
        private void Apply()
        {
            if (!view || !water) return;
            bool facets=variant==3&&facetStudy&&facetMesh;
            if(waterFilter && originalMesh)
            {
                var mesh=facets?facetMesh:originalMesh;
                if(waterFilter.sharedMesh!=mesh) waterFilter.sharedMesh=mesh;
            }
            var desired=facets?facetStudy:variant==0?baseline:variant==2&&litStudy?litStudy:study;
            if (water.sharedMaterial!=desired) water.sharedMaterial=desired;
            view.orthographicSize=Scales[zoom];
            Quaternion rotation=Quaternion.Euler(50f,0f,0f);
            view.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*320f,rotation);
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,650,76),GUIContent.none);
            GUI.Label(new Rect(22,16,630,22),$"WATERLAB03 | {(variant==0?"WATER09 / ORIGINAL":variant==1?"01 / RIBBONS":variant==2?"02 / LIT WAVES":"03 / FACETS")} | ORTHO {Scales[zoom]:F0}");
            GUI.Label(new Rect(22,39,630,22),"1 ORIGINAL / 2 RIBBONS / 3 LIT / 4 FACETS | F6 ZOOM | F7 BANK | R RESET");
            GUI.Label(new Rect(22,60,520,20),"WASD PAN | SHIFT FAST | same camera angle / same terrain");
        }
    }
}
