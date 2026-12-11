using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
namespace AirCombat
{
    // Visual-only A/B switch; no collision or radar state is touched.
    public sealed class RidgeTreesReview : MonoBehaviour
    {
        [SerializeField] private GameObject trees;
#if UNITY_EDITOR
        public void Configure(GameObject root) { trees=root; }
        private void Update()
        {
            if(!trees||!Application.isFocused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            var k=Keyboard.current;if(k==null)return;
            if(k.f6Key.wasPressedThisFrame)trees.SetActive(false);
            if(k.f8Key.wasPressedThisFrame)trees.SetActive(true);
        }
        private void OnGUI()
        {
            if(!trees||Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(12,112,330,24),GUIContent.none);
            GUI.Label(new Rect(20,114,315,20),"F6 bare / F8 pines | "+(trees.activeSelf?"TREES ON":"TREES OFF"));
        }
#endif
    }
}
