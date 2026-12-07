using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Art-only view. No flight/mission state or shared material mutation.
    public sealed class RiverStudyReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private MeshRenderer water;
        [SerializeField] private Material baseline, study, litStudy, facetStudy, calmStudy, flowStudy, underStudy;
        [SerializeField] private Material dualUpper, dualLower;
        private GameObject lowerSurface;
        private const float LayerGap = 3.2f;
        private MeshFilter waterFilter;
        private Mesh originalMesh, facetMesh, calmMesh;
        [SerializeField] private Vector3[] bookmarks;
        [SerializeField] private Vector4 worldBounds;
        private Vector3 focus;
        private int spot, zoom;
        private int variant;
        private static readonly float[] Scales = {80f, 35f, 220f};

        public void Configure(Camera camera, MeshRenderer surface, Material oldWater, Material newWater,
            Vector3[] points, Vector4 bounds, Material newLitWater = null, Material newFacetWater = null, Material newCalmWater = null, Material newFlowWater = null, Material newUnderWater = null, Material newDualUpper = null, Material newDualLower = null)
        {
            view=camera; water=surface; baseline=oldWater; study=newWater; litStudy=newLitWater; facetStudy=newFacetWater; calmStudy=newCalmWater; flowStudy=newFlowWater; underStudy=newUnderWater; dualUpper=newDualUpper; dualLower=newDualLower; bookmarks=points; worldBounds=bounds;
            ResetView();
        }
        private void Awake()
        {
            if (water) waterFilter=water.GetComponent<MeshFilter>();
            if (waterFilter) originalMesh=waterFilter.sharedMesh;
            ResetView();
        }
        private void OnDestroy()
        {
            if(waterFilter && originalMesh) waterFilter.sharedMesh=originalMesh;
            if(facetMesh) Destroy(facetMesh);
            if(lowerSurface) Destroy(lowerSurface);
            if(calmMesh) Destroy(calmMesh);
        }
        private void ResetView()
        {
            if (!view || !water || bookmarks==null || bookmarks.Length==0) return;
            spot=zoom=0; focus=bookmarks[0];
            variant=litStudy?2:1;
            if (EnsureDual()) variant=7;
            else if (underStudy && EnsureMesh(4)) variant=6;
            else if (flowStudy && EnsureMesh(4)) variant=5;
            else if (calmStudy && EnsureMesh(4)) variant=4;
            else if (facetStudy && EnsureMesh(3)) variant=3;
            Apply();
        }
        private void Update()
        {
            var k=Keyboard.current;
            if (!Application.isFocused || k==null || !view || !water) return;
            if (k.rKey.wasPressedThisFrame) { ResetView(); return; }
            if (k.digit1Key.wasPressedThisFrame) variant=0;
            if (k.digit2Key.wasPressedThisFrame) variant=1;
            if (k.digit3Key.wasPressedThisFrame && litStudy) variant=2;
            if (k.digit4Key.wasPressedThisFrame && facetStudy && EnsureMesh(3)) variant=3;
            if (k.digit5Key.wasPressedThisFrame && calmStudy && EnsureMesh(4)) variant=4;
            if (k.digit6Key.wasPressedThisFrame && flowStudy && EnsureMesh(4)) variant=5;
            if (k.digit7Key.wasPressedThisFrame && underStudy && EnsureMesh(4)) variant=6;
            if (k.digit8Key.wasPressedThisFrame && EnsureDual()) variant=7;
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
        // Each lattice is built only when its mode is first requested in Play Mode.
        private bool EnsureMesh(int mode)
        {
            if (mode==4 && calmMesh) return true;
            if (mode==3 && facetMesh) return true;
            if (!originalMesh || !originalMesh.isReadable) return false;
            if (mode==4) calmMesh=RiverFacetMesh.Build(originalMesh,16f);
            else facetMesh=RiverFacetMesh.Build(originalMesh,8f);
            return mode==4 ? calmMesh!=null : facetMesh!=null;
        }
        // Runtime-only second surface, reusing the 16-unit lattice. No shared
        // asset is changed and no new mesh needs to be baked or allocated.
        private bool EnsureDual()
        {
            if (!dualUpper || !dualLower || !water || !EnsureMesh(4)) return false;
            if (lowerSurface) return true;
            lowerSurface=new GameObject("WATERLAB07 / lower water");
            lowerSurface.SetActive(false);
            lowerSurface.transform.SetParent(water.transform,false);
            lowerSurface.transform.localPosition=Vector3.down*LayerGap;
            lowerSurface.AddComponent<MeshFilter>().sharedMesh=calmMesh;
            var renderer=lowerSurface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=dualLower;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            return true;
        }
        private void OnDisable()
        {
            if(lowerSurface) lowerSurface.SetActive(false);
        }
        private void Apply()
        {
            if (!view || !water) return;
            bool dual=variant==7&&dualUpper&&dualLower&&calmMesh&&lowerSurface;
            if(lowerSurface && lowerSurface.activeSelf!=dual) lowerSurface.SetActive(dual);
            bool under=variant==6&&underStudy&&calmMesh;
            bool flow=variant==5&&flowStudy&&calmMesh;
            bool calm=variant==4&&calmStudy&&calmMesh;
            bool facets=variant==3&&facetStudy&&facetMesh;
            if(waterFilter && originalMesh)
            {
                var mesh=(dual||under||flow||calm)?calmMesh:facets?facetMesh:originalMesh;
                if(waterFilter.sharedMesh!=mesh) waterFilter.sharedMesh=mesh;
            }
            var desired=dual?dualUpper:under?underStudy:flow?flowStudy:calm?calmStudy:facets?facetStudy:variant==0?baseline:variant==2&&litStudy?litStudy:study;
            if (water.sharedMaterial!=desired) water.sharedMaterial=desired;
            view.orthographicSize=Scales[zoom];
            Quaternion rotation=Quaternion.Euler(50f,0f,0f);
            view.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*320f,rotation);
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,940,76),GUIContent.none);
            GUI.Label(new Rect(22,16,920,22),$"WATERLAB07 | {(variant==0?"WATER09 / ORIGINAL":variant==1?"01 / RIBBONS":variant==2?"02 / LIT WAVES":variant==3?"03 / FACETS":variant==4?"04 / CALM FACETS":variant==5?"05 / RIVER FLOW":variant==6?"06 / UNDERBODY":"07 / TWO SURFACES")} | ORTHO {Scales[zoom]:F0}");
            GUI.Label(new Rect(22,39,920,22),"1 ORIGINAL / 2 RIBBONS / 3 LIT / 4 FACETS / 5 CALM / 6 FLOW / 7 UNDERBODY / 8 DUAL | F6 ZOOM | F7 BANK | R RESET");
            GUI.Label(new Rect(22,60,520,20),"WASD PAN | SHIFT FAST | same camera angle / same terrain");
        }
    }
}
