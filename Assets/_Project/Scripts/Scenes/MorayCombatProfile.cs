using UnityEngine;

namespace AirCombat
{
    // Serialized production hunt settings. SUB10 uses its own sandbox tuning.
    [DisallowMultipleComponent]
    public sealed class MorayCombatProfile : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float huntSpeedRatio = 1.75f;
        [SerializeField, Min(1f)] private float huntTurnRate = 440f;
        [Tooltip("Commit radius around the projected aircraft position at launch.")]
        [SerializeField, Min(1f)] private float attackCommitRange = 80f;
        [Tooltip("Additional vulnerable surface time after the covers close.")]
        [SerializeField, Min(0f)] private float extraSurfaceSeconds = 2f;

        internal MoraySandboxTuning Apply(MoraySandboxTuning baseline, float playerCruise)
        {
            return baseline.WithHuntTuning(playerCruise * Mathf.Max(.01f, huntSpeedRatio),
                huntTurnRate, attackCommitRange, extraSurfaceSeconds);
        }
    }
}
