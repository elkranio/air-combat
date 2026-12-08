using UnityEngine;

namespace AirCombat
{
    // Serialized production hunt settings. SUB10 uses its own sandbox tuning.
    [DisallowMultipleComponent]
    public sealed class MorayCombatProfile : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float huntSpeedRatio = 1.75f;
        [SerializeField, Min(1f)] private float huntTurnRate = 440f;
        [SerializeField, Min(1f)] private float attackCommitRange = 80f;

        internal MoraySandboxTuning Apply(MoraySandboxTuning baseline, float playerCruise)
        {
            return baseline.WithHuntTuning(playerCruise * Mathf.Max(.01f, huntSpeedRatio),
                huntTurnRate, attackCommitRange);
        }
    }
}
