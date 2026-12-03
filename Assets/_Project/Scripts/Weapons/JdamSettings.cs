using System;
using UnityEngine;

namespace AirCombat
{
    // Game-only tuning. No shared missile/NURS data or actual weapon simulation.
    [Serializable]
    internal sealed class JdamSettings
    {
        public bool requireManeuver = true;
        [Min(.01f)] public float acquireSeconds = .75f;
        [Min(0f)] public float partialGraceSeconds = .5f;
        [Min(0f)] public float lockedGraceSeconds = 1f;
        [Min(1f)] public float range = 150f;
        [Min(.1f)] public float cooldown = 5f;
        [Min(1)] public int damage = 3;
        [Header("Arcade release / glide")]
        [Min(.1f)] public float dropSeconds = .65f;
        [Min(1f)] public float glideSpeed = 110f;
        [Min(.1f)] public float glideSeconds = 2.4f;
        [Range(0f, 90f)] public float turnBudget = 65f;
        [Min(0f)] public float turnRate = 100f;
    }
}
