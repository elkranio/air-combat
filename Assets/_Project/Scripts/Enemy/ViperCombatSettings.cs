using System;
using UnityEngine;

namespace AirCombat
{
    // All values are exclusive to the fictional Viper arcade encounter.
    [Serializable]
    internal sealed class ViperCombatSettings
    {
        [Header("Flight")]
        [Min(1)] public int hp = 5;
        [Min(1f)] public float approachSpeed = 112f;
        [Min(1f)] public float attackSpeed = 65f;
        [Min(1f)] public float exitSpeed = 120f;
        [Min(1f)] public float acceleration = 65f;
        [Min(1f)] public float braking = 100f;
        [Min(1f)] public float approachTurn = 48f;
        [Min(1f)] public float attackTurn = 55f;
        [Min(1f)] public float repositionTurn = 40f;
        [Header("Attack")]
        [Min(1f)] public float pairAttackRange = 235f;
        [Min(1f)] public float minimumRange = 48f;
        [Min(1f)] public float followupMinimumRange = 28f;
        [Min(.1f)] public float shotGap = .5f;
        [Min(.1f)] public float shotWindow = .55f;
        [Range(0f, 90f)] public float acquireAngle = 30f;
        [Range(0f, 90f)] public float releaseAngle = 12f;
        [Min(.05f)] public float warningSeconds = .55f;
        [Range(0f, 1f)] public float leadSeconds = .22f;
        [Min(.1f)] public float exitSeconds = 1.2f;
        [Min(1f)] public float rearmRange = 180f;
        [Min(.1f)] public float emptyRearmSeconds = 1.5f;
        [Header("Counterturn / arcade maneuver")]
        [Min(1f)] public float counterRange = 230f;
        [Range(0f, 90f)] public float rearCone = 65f;
        [Min(.1f)] public float counterEscapeSeconds = .65f;
        [Min(.1f)] public float counterCooldown = 3f;
        [Min(1f)] public float counterSpeed = 38f;
        [Min(1f)] public float counterTurnRate = 210f;
        [Min(1f)] public float counterBrake = 180f;
        [Min(.1f)] public float counterMinTurnSeconds = .35f;
        [Min(.1f)] public float counterMaxTurnSeconds = 1.8f;
        [Min(.1f)] public float counterSettleSeconds = .3f;
        [Header("Viper-only rocket")]
        [Min(1f)] public float rocketSpeed = 175f;
        [Min(.1f)] public float rocketLife = 2.7f;
        [Min(1)] public int rocketDamage = 2;
        [Min(.1f)] public float trailLength = 12f;
    }
}
