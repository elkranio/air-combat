using System;
using UnityEngine;

namespace AirCombat
{
    // Closed stadium path, measured by distance. Tangents agree at all joins.
    [Serializable]
    public sealed class ShipPatrolRoute
    {
        public Vector3 center;
        public float heading;
        [Min(1f)] public float halfStraight = 90f;
        [Min(1f)] public float radius = 23f;
        [Range(0f, 1f)] public float startFraction;
        public float Length => 4f * Mathf.Max(1f, halfStraight) + 2f * Mathf.PI * Mathf.Max(1f, radius);

        public void Sample(float distance, out Vector3 position, out Vector3 forward)
        {
            float h = Mathf.Max(1f, halfStraight), r = Mathf.Max(1f, radius);
            float straight = 2f * h, arc = Mathf.PI * r;
            float d = Mathf.Repeat(distance, Length);
            float u, v, du, dv;
            if (d < straight)
            { u = -h + d; v = r; du = 1f; dv = 0f; }
            else if ((d -= straight) < arc)
            {
                float a = d / r;
                u = h + r * Mathf.Sin(a); v = r * Mathf.Cos(a);
                du = Mathf.Cos(a); dv = -Mathf.Sin(a);
            }
            else if ((d -= arc) < straight)
            { u = h - d; v = -r; du = -1f; dv = 0f; }
            else
            {
                float a = (d - straight) / r;
                u = -h - r * Mathf.Sin(a); v = -r * Mathf.Cos(a);
                du = -Mathf.Cos(a); dv = Mathf.Sin(a);
            }
            var rotation = Quaternion.Euler(0f, heading, 0f);
            position = center + rotation * new Vector3(v, 0f, u);
            forward = rotation * new Vector3(dv, 0f, du);
        }
    }
}
