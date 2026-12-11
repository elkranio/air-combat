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
#if UNITY_EDITOR
        private int variant = 1;
        private bool originalPaint;
        public bool HasPaint => paintControl != null && paintControl.Length == 3 &&
            paintSubtle != null && paintSubtle.Length == 3 && paintModerate != null && paintModerate.Length == 3;
        public Material OriginalGrass => subtle != null && subtle.Length == 3 ? subtle[0] : null;
        public void ConfigurePaint(Material a, Material b, Material c)
        {
            if (!target || !a || !b || !c || !OriginalGrass || HasPaint)
                throw new System.InvalidOperationException("CHUNK02A: invalid or already configured paint review.");
            paintControl=new[] {a,a,a}; paintSubtle=new[] {b,b,b}; paintModerate=new[] {c,c,c};
            originalPaint=false; variant=1; Apply();
        }
        private void Apply()
        {
            target.sharedMaterials = HasPaint && !originalPaint
                ? (variant==0?paintControl:variant==1?paintSubtle:paintModerate)
                : (variant==0?control:variant==1?subtle:moderate);
        }
        public void Configure(MeshRenderer renderer, Material[] a, Material[] b, Material[] c)
        { target=renderer; control=a; subtle=b; moderate=c; target.sharedMaterials=b; }
        private void Update()
        {
            var k=Keyboard.current;if(k==null||!target)return;
            if(HasPaint && k.f4Key.wasPressedThisFrame){originalPaint=!originalPaint;Apply();}
            if(k.f5Key.wasPressedThisFrame){variant=0;Apply();}
            if(k.f6Key.wasPressedThisFrame){variant=1;Apply();}
            if(k.f7Key.wasPressedThisFrame){variant=2;Apply();}
        }
        private void OnGUI()
        {
            string label=HasPaint?(originalPaint?"CHUNK02 / original paint":"CHUNK02A / continuous paint")+"  [F4 compare]":"CHUNK02 / stepped alpine relief";
            GUI.Box(new Rect(8,Screen.height-106,350,47),label+"\nF5 A 0% | F6 B ±6% | F7 C ±12%    ["+"ABC"[variant]+"]");
        }
#endif
    }
}
