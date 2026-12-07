using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Art-only A/B review. Runtime meshes and layer visibility are never saved.
    public sealed class RiverStudyReview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private MeshRenderer water;
        [SerializeField] private Material baseline, calmStudy, dualUpper, dualLower;
        [SerializeField] private Material flowStudy, softUpper, softLower, detailStudy, artStudy;
        [SerializeField] private Vector3[] bookmarks;
        [SerializeField] private Vector4 worldBounds;
        private const float LayerGap = 6f, SoftGap = 3.2f;
        private MeshFilter waterFilter;
        private Mesh originalMesh, calmMesh;
        private Material originalMaterial;
        private GameObject lowerSurface;
        private Vector3 focus;
        private int spot, zoom, variant;
        private bool showUpper=true, showLower=true, reportedMissing;
        private static readonly float[] Scales = {80f, 35f, 220f};
        private static readonly string[] Names = { "1 ORIGINAL", "2 CALM FACETS", "3 DUAL STRONG",
            "4 RIVER FLOW", "5 SOFT DEPTH", "6 SURFACE DETAIL", "7 WATER ART" };

        public void Configure(Camera camera, MeshRenderer surface, Material oldWater, Material calmWater,
            Vector3[] points, Vector4 bounds, Material upper, Material lower, Material flow, Material softTop, Material softBottom,
            Material detail = null, Material art = null)
        {
            view=camera; water=surface; baseline=oldWater; calmStudy=calmWater;
            dualUpper=upper; dualLower=lower; flowStudy=flow; softUpper=softTop; softLower=softBottom; detailStudy=detail; bookmarks=points; worldBounds=bounds;
            artStudy=art;
        }
        private void Awake()
        {
            if (water) { waterFilter=water.GetComponent<MeshFilter>(); originalMaterial=water.sharedMaterial; }
            if (waterFilter) originalMesh=waterFilter.sharedMesh;
            ResetView();
        }
        private void OnDestroy()
        {
            if(waterFilter && originalMesh) waterFilter.sharedMesh=originalMesh;
            if(water) { water.sharedMaterial=originalMaterial; water.enabled=true; }
            if(lowerSurface) Destroy(lowerSurface);
            if(calmMesh) Destroy(calmMesh);
        }
        private void OnDisable()
        {
            if(lowerSurface) lowerSurface.SetActive(false);
            if(water) water.enabled=true;
        }
        private void ResetView()
        {
            if (!view || !water || bookmarks==null || bookmarks.Length==0) return;
            spot=zoom=0; focus=bookmarks[0];
            Select(artStudy&&EnsureMesh()?6:detailStudy&&EnsureMesh()?5:flowStudy&&EnsureMesh()?3:EnsureDual(4)?4:EnsureDual(2)?2:calmStudy&&EnsureMesh()?1:0);
            Apply();
        }
        private void Select(int mode)
        {
            if((mode==2||mode==4)&&!EnsureDual(mode)) return;
            if(mode==5&&(!detailStudy||!EnsureMesh()))
            {
                Debug.LogWarning($"WATERLAB10: Surface Detail unavailable. material={detailStudy}, source={originalMesh}",this);
                return;
            }
            if(mode==3&&(!flowStudy||!EnsureMesh())) return;
            if(mode==1&&(!calmStudy||!EnsureMesh())) return;
            if(mode==6&&(!artStudy||!EnsureMesh())) return;
            variant=mode; showUpper=showLower=true;
        }
        private void Update()
        {
            var k=Keyboard.current;
            if (!Application.isFocused || k==null || !view || !water) return;
            if (k.rKey.wasPressedThisFrame) { ResetView(); return; }
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Select(0);
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Select(1);
            if (k.digit3Key.wasPressedThisFrame || k.digit8Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Select(2);
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) Select(3);
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) Select(4);
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) Select(5);
            if (k.digit7Key.wasPressedThisFrame || k.numpad7Key.wasPressedThisFrame) Select(6);
            if ((variant==2||variant==4) && k.f8Key.wasPressedThisFrame) showUpper=!showUpper;
            if ((variant==2||variant==4) && k.f9Key.wasPressedThisFrame) showLower=!showLower;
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
        private bool EnsureMesh()
        {
            if (calmMesh) return true;
            if (!originalMesh || !originalMesh.isReadable) return false;
            calmMesh=RiverFacetMesh.Build(originalMesh,16f);
            return calmMesh!=null;
        }
        private bool EnsureDual(int mode)
        {
            var upper=mode==4?softUpper:dualUpper;
            var lower=mode==4?softLower:dualLower;
            if (!upper || !lower || !water || !EnsureMesh())
            {
                if(!reportedMissing) Debug.LogWarning($"WATERLAB09: dual unavailable. upper={upper}, lower={lower}, water={water}, source={originalMesh}",this);
                reportedMissing=true;
                return false;
            }
            if (lowerSurface) return true;
            lowerSurface=new GameObject("WATERLAB09 / lower water");
            lowerSurface.SetActive(false);
            lowerSurface.layer=water.gameObject.layer;
            lowerSurface.transform.SetParent(water.transform,false);
            lowerSurface.transform.position=water.transform.position+Vector3.down*LayerGap;
            lowerSurface.AddComponent<MeshFilter>().sharedMesh=calmMesh;
            var renderer=lowerSurface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=lower;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=true;
            return true;
        }
        private void Apply()
        {
            if (!view || !water) return;
            bool soft=variant==4&&softUpper&&softLower&&calmMesh&&lowerSurface;
            bool dual=soft||(variant==2&&dualUpper&&dualLower&&calmMesh&&lowerSurface);
            bool flow=variant==3&&flowStudy&&calmMesh;
            bool detail=variant==5&&detailStudy&&calmMesh;
            bool art=variant==6&&artStudy&&calmMesh;
            if(dual)
            {
                lowerSurface.transform.position=water.transform.position+Vector3.down*(soft?SoftGap:LayerGap);
                var renderer=lowerSurface.GetComponent<MeshRenderer>();
                var bottom=soft?softLower:dualLower;
                if(renderer.sharedMaterial!=bottom) renderer.sharedMaterial=bottom;
            }
            bool calm=variant==1&&calmStudy&&calmMesh;
            bool lowerOn=dual&&showLower;
            if(lowerSurface && lowerSurface.activeSelf!=lowerOn) lowerSurface.SetActive(lowerOn);
            water.enabled=!dual||showUpper;
            if(waterFilter && originalMesh)
            {
                var mesh=(dual||calm||flow||detail||art)?calmMesh:originalMesh;
                if(waterFilter.sharedMesh!=mesh) waterFilter.sharedMesh=mesh;
            }
            var desired=art?artStudy:detail?detailStudy:soft?softUpper:dual?dualUpper:flow?flowStudy:calm?calmStudy:baseline;
            if (desired && water.sharedMaterial!=desired) water.sharedMaterial=desired;
            view.orthographicSize=Scales[zoom];
            Quaternion rotation=Quaternion.Euler(50f,0f,0f);
            view.transform.SetPositionAndRotation(focus-rotation*Vector3.forward*320f,rotation);
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,900,76),GUIContent.none);
            string layers=(variant==2||variant==4)?$" | TOP {(water&&water.enabled?"ON":"OFF")} / BOTTOM {(lowerSurface&&lowerSurface.activeInHierarchy?"ON":"OFF")}":"";
            GUI.Label(new Rect(22,16,880,22),$"WATERLAB11 | {Names[variant]}{layers} | ORTHO {Scales[zoom]:F0}");
            GUI.Label(new Rect(22,39,880,22),"1 ORIGINAL / 2 CALM / 3 STRONG / 4 FLOW / 5 SOFT / 6 DETAIL / 7 WATER ART | F6 ZOOM | F7 BANK | R RESET");
            GUI.Label(new Rect(22,60,880,20),"WASD PAN | SHIFT FAST | F8 TOP / F9 BOTTOM (DUAL ONLY)");
        }
    }
}
