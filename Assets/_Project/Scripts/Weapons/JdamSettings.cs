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
        [Header("Stylized flight / presentation only")]
        [Min(.3f)] public float flightSeconds = 1.45f;
        [Min(0f)] public float popUpHeight = 18f;
    }
}
