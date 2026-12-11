using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    // Sandbox-only comparison: the exact same mesh and lights, three albedos.
    public sealed class M01Chunk02NoiseReview : MonoBehaviour
    {
        [SerializeField] private MeshRenderer target;
        [SerializeField] private Material[] control, subtle, moderate;
        [SerializeField] private Material[] paintControl, paintSubtle, paintModerate;
        [SerializeField] private Material[] sharpControl, sharpSubtle, sharpModerate;
        [SerializeField] private Material[] aaControl, aaSubtle, aaModerate;
        [SerializeField] private Mesh comparisonBase, comparisonFaces, comparisonFlat;
        [SerializeField] private Material[] comparisonAtlases;
#if UNITY_EDITOR
        private int variant = 1;
        // 0 original, 1 soft, 2 binary sharp, 3 subpixel AA; 4–7 comparison.
        private int paintMode;
        private bool modeInitialized;
        public bool HasComparison => comparisonBase && comparisonFaces && comparisonFlat && comparisonAtlases != null && comparisonAtlases.Length == 9;
        private bool ComparisonAvailable => HasComparison && target && target.TryGetComponent<MeshFilter>(out var f) &&
            (f.sharedMesh == comparisonBase || f.sharedMesh == comparisonFaces || f.sharedMesh == comparisonFlat);
        public void ConfigureComparison(Mesh source, Mesh faces, Mesh flat, Material[] mats)
        {
            if (!target || HasComparison || !source || !faces || !flat || mats == null || mats.Length != 9)
                throw new System.InvalidOperationException("CHUNK02E: invalid comparison setup.");
            comparisonBase=source; comparisonFaces=faces; comparisonFlat=flat; comparisonAtlases=mats;
            paintMode=5; modeInitialized=true; variant=0; Apply();
        }
        public bool HasPaint => paintControl != null && paintControl.Length == 3 &&
            paintSubtle != null && paintSubtle.Length == 3 && paintModerate != null && paintModerate.Length == 3;
        public bool HasSharp => Valid(sharpControl) && Valid(sharpSubtle) && Valid(sharpModerate);
        public bool HasAA => Valid(aaControl) && Valid(aaSubtle) && Valid(aaModerate);
        public void ConfigureAA(Material a, Material b, Material c)
        {
            if (!target || !HasSharp || HasAA || !a || !b || !c)
                throw new System.InvalidOperationException("CHUNK02D: invalid or already configured AA review.");
            aaControl=new[] {a,a,a}; aaSubtle=new[] {b,b,b}; aaModerate=new[] {c,c,c};
            paintMode=3; modeInitialized=true; variant=1; Apply();
        }
        private static bool Valid(Material[] a) => a != null && a.Length == 3 && a[0] && a[1] && a[2];
        public Material SoftPaint(int i) => HasPaint ? (i==0?paintControl:i==1?paintSubtle:paintModerate)[0] : null;
        public void ConfigureSharp(Material a, Material b, Material c)
        {
            if (!target || !HasPaint || HasSharp || !a || !b || !c)
                throw new System.InvalidOperationException("CHUNK02C: invalid or already configured sharp review.");
            sharpControl=new[] {a,a,a}; sharpSubtle=new[] {b,b,b}; sharpModerate=new[] {c,c,c};
            paintMode=2; modeInitialized=true; variant=1; Apply();
        }
        private void EnsureMode()
        {
            if (modeInitialized) return;
            paintMode=ComparisonAvailable?5:HasAA?3:HasSharp?2:HasPaint?1:0; variant=ComparisonAvailable?0:1; modeInitialized=true;
        }
        public Material OriginalGrass => subtle != null && subtle.Length == 3 ? subtle[0] : null;
        public void ConfigurePaint(Material a, Material b, Material c)
        {
            if (!target || !a || !b || !c || !OriginalGrass || HasPaint)
                throw new System.InvalidOperationException("CHUNK02A: invalid or already configured paint review.");
            paintControl=new[] {a,a,a}; paintSubtle=new[] {b,b,b}; paintModerate=new[] {c,c,c};
            paintMode=1; modeInitialized=true; variant=1; Apply();
        }
        private void Apply()
        {
            if (ComparisonAvailable)
            {
                var f=target.GetComponent<MeshFilter>();
                // Only UVs differ. Position/normal/index order verified by installer.
                if (Application.isPlaying) f.sharedMesh=paintMode==4?comparisonFaces:paintMode==7?comparisonFlat:comparisonBase;
                if (paintMode>=4)
                {
                    int family=paintMode==5?1:paintMode==6?2:0;
                    var mat=comparisonAtlases[family*3+variant];
                    target.sharedMaterials=new[]{mat,mat,mat};return;
                }
            }
            target.sharedMaterials = HasAA && paintMode==3
                ? (variant==0?aaControl:variant==1?aaSubtle:aaModerate)
                : HasSharp && paintMode==2
                ? (variant==0?sharpControl:variant==1?sharpSubtle:sharpModerate)
                : HasPaint && paintMode!=0
                    ? (variant==0?paintControl:variant==1?paintSubtle:paintModerate)
                    : (variant==0?control:variant==1?subtle:moderate);
        }
        public void Configure(MeshRenderer renderer, Material[] a, Material[] b, Material[] c)
        { target=renderer; control=a; subtle=b; moderate=c; target.sharedMaterials=b; }
        private void Start(){if(ComparisonAvailable){paintMode=4;modeInitialized=true;variant=0;Apply();}}
        private void Update()
        {
            var k=Keyboard.current;if(k==null||!target)return;
            EnsureMode();
            if(HasPaint && k.f4Key.wasPressedThisFrame)
            {
                if(ComparisonAvailable) paintMode=paintMode==4?5:paintMode==5?6:paintMode==6?7:paintMode==7?0:paintMode==0?3:paintMode==3?2:paintMode==2?1:4;
                else {int modes=HasAA?4:HasSharp?3:2;paintMode=(paintMode+modes-1)%modes;}
                Apply();
            }
            if(k.f5Key.wasPressedThisFrame){variant=0;Apply();}
            if(k.f6Key.wasPressedThisFrame){variant=1;Apply();}
            if(k.f7Key.wasPressedThisFrame){variant=2;Apply();}
        }
        private void OnGUI()
        {
            EnsureMode();
            string label=HasPaint?(paintMode==0?"CHUNK02 / original paint":paintMode==1?"CHUNK02A / soft paint":paintMode==2?"CHUNK02C / sharp paint":"CHUNK02D / AA paint")+"  [F4 compare]":"CHUNK02 / stepped alpine relief";
            if(ComparisonAvailable)
            {
                if(paintMode>=4)label="02E / "+(paintMode==4?"clean face regions":paintMode==5?"faceted polygons":paintMode==6?"protected contour":"flat face noise");
                label+=" [F4 compare]";
            }
            GUI.Box(new Rect(8,Screen.height-106,420,47),label+"\nF5 A 0% | F6 B ±6% | F7 C ±12%    ["+"ABC"[variant]+"]");
        }
#endif
    }
}
