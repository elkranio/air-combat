using System;
using UnityEngine;

namespace AirCombat
{
    // Exclusive to the fictional Jackal arcade encounter.
    [Serializable]
    internal sealed class JackalCombatSettings
    {
        [Header("Flight")]
        [Min(1)] public int hp = 8;
        [Min(1f)] public float approachSpeed = 95f;
        [Min(1f)] public float attackSpeed = 55f;
        [Min(1f)] public float exitSpeed = 105f;
        [Min(1f)] public float acceleration = 55f;
        [Min(1f)] public float braking = 85f;
        [Min(1f)] public float approachTurn = 45f;
        [Min(1f)] public float strafeTurn = 20f;
        [Min(1f)] public float repositionTurn = 35f;
        [Header("Attack")]
        [Min(1f)] public float attackRange = 190f;
        [Min(1f)] public float dashAcquireRange = 265f;
        [Min(1f)] public float dashSpeed = 115f;
        [Min(.1f)] public float dashSeconds = 1.6f;
        [Min(1f)] public float minimumRange = 35f;
        [Min(1f)] public float reapproachRange = 220f;
        [Range(0f,90f)] public float acquireAngle = 25f;
        [Range(0f,90f)] public float abortAngle = 45f;
        [Min(.1f)] public float warningSeconds = .7f;
        [Min(.1f)] public float burstSeconds = 1.5f;
        [Min(0f)] public float attackCooldown = 6f;
        [Min(.1f)] public float exitSeconds = 1.5f;
        [Min(0f)] public float firstAttackStagger = 1.4f;
        [Min(0f)] public float groupStartSpacing = .9f;
        [Header("Jackal-only arcade gun")]
        [Min(1f)] public float roundsPerSecond = 16f;
        [Min(1f)] public float roundSpeed = 250f;
        [Min(.1f)] public float roundLife = 1.3f;
        [Min(1)] public int roundDamage = 1;
        [Range(0f,10f)] public float spread = 2f;
        [Min(.1f)] public float tracerLength = 8f;
        [Min(.05f)] public float tracerWidth = .40f;
    }
}
