using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Isolated visual test; not a mission controller, no combat or spawning.
    [DisallowMultipleComponent]
    public sealed class CarrierPreview : MonoBehaviour
    {
        [SerializeField] private Transform lift, lower;
        [SerializeField, Min(.25f)] private float travelSeconds = 2.2f;
        private Vector3 upperPosition, lowerPosition;
        private float progress;
        private bool raised, ready;

        public void Configure(Transform carrier)
        {
            lift = carrier.Find("GroupLift");
            lower = carrier.Find("LiftLower");
        }
        private void Start()
        {
            if (!lift || !lower || lift.parent != lower.parent)
            { Debug.LogError("DC01: missing or misparented lift references.", this); enabled = false; return; }
            upperPosition = lift.localPosition;
            lowerPosition = lower.localPosition;
            ready = true;
            ResetLift();
        }
        private void ResetLift()
        {
            raised = false; progress = 0f;
            lift.localPosition = lowerPosition;
        }
        private void Update()
        {
            if (!ready || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null)
            {
                if (keys.rKey.wasPressedThisFrame) { ResetLift(); return; }
                if (keys.f6Key.wasPressedThisFrame) raised = !raised;
            }
            progress = Mathf.MoveTowards(progress, raised ? 1f : 0f, Time.deltaTime / Mathf.Max(.25f, travelSeconds));
            float eased = progress * progress * (3f - 2f * progress);
            lift.localPosition = Vector3.Lerp(lowerPosition, upperPosition, eased);
        }
        private void OnGUI()
        {
            if (!ready || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12, 12, 400, 68), GUIContent.none);
            GUI.Label(new Rect(22, 16, 375, 24), "DC01 DOMINION CARRIER / VISUAL STUDY");
            GUI.Label(new Rect(22, 42, 375, 24), $"F6 LIFT {progress:P0}  |  R RESET  |  NO COMBAT");
        }
    }
}
