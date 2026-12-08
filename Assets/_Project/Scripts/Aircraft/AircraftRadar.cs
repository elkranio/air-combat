using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // A contact supplies its world position and (optional) attack radius.
    // Radar detection is owned by the aircraft, never by the HUD or the target.
    public enum RadarContactType { GroundDefense, IncomingMissile, Aircraft, MoraySubmerged }

    public interface IRadarContact
    {
        Vector3 RadarPosition { get; }
        float RadarThreatRadius { get; }
        bool IsRadarVisible { get; }
        RadarContactType RadarKind { get; }
    }

    // Aircraft additionally expose the direction of their nose in world space.
    // Ground sites and missiles keep the original, smaller IRadarContact contract.
    public interface IRadarAirContact : IRadarContact
    {
        Vector3 RadarForward { get; }
    }

    // Directional missiles do not implicitly gain off-range bearing visibility.
    public interface IRadarMissileHeading : IRadarContact
    {
        Vector3 RadarForward { get; }
    }

    // Explicit opt-in for incoming threats whose bearing is always known.
    public interface IRadarBearingContact : IRadarContact { }

    public readonly struct RadarDetection
    {
        public readonly Vector2 RelativePosition;
        public readonly float ThreatRadius;
        public readonly RadarContactType Kind;
        public readonly Vector2 Heading;
        public readonly bool InRange;
        public readonly Vector3 WorldPosition;
        public readonly bool HasMissileHeading;
        // Negative means no discovery animation requested for this sample.
        public readonly float DiscoveryAge;

        public RadarDetection(Vector2 relativePosition, float threatRadius, RadarContactType kind,
            Vector2 heading, bool inRange, Vector3 worldPosition = default, bool hasMissileHeading = false,
            float discoveryAge = -1f)
        {
            RelativePosition = relativePosition;
            ThreatRadius = threatRadius;
            Kind = kind;
            Heading = heading;
            InRange = inRange;
            WorldPosition = worldPosition;
            HasMissileHeading = hasMissileHeading;
            DiscoveryAge = discoveryAge;
        }
    }

    [DisallowMultipleComponent]
    public sealed class AircraftRadar : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float range = 460f;

        private readonly List<IRadarContact> contacts = new List<IRadarContact>();
        // Opt-in actor identity, independent of submerged/surfaced contact kind.
        // Registration owns the lifetime; sampling the tactical map never consumes a ping.
        private readonly Dictionary<IRadarContact, float> discoveryFirstSeen = new Dictionary<IRadarContact, float>();
        private float discoveryClock;

        public float Range => Mathf.Max(1f, range);
        // World-space heading; RadarHud transforms it through the presentation camera.
        public Vector2 Heading
        {
            get
            {
                Vector3 forward = transform.forward;
                Vector2 heading = new Vector2(forward.x, forward.z);
                return heading.sqrMagnitude > 0.0001f ? heading.normalized : Vector2.up;
            }
        }

        public void Register(IRadarContact contact) => Register(contact, false);

        internal void Register(IRadarContact contact, bool discoveryPing)
        {
            if (contact == null || contacts.Contains(contact)) return;
            contacts.Add(contact);
            if (discoveryPing) discoveryFirstSeen.Add(contact, -1f);
        }

        public void Unregister(IRadarContact contact)
        {
            contacts.Remove(contact);
            if (contact != null) discoveryFirstSeen.Remove(contact);
            if (discoveryFirstSeen.Count == 0) discoveryClock = 0f;
        }

        // Ordinary read-only samples never start or advance an animation.
        public void Sample(List<RadarDetection> results) => SampleCore(results, false);

        internal void SampleForHud(List<RadarDetection> results, float dt)
        {
            if (discoveryFirstSeen.Count != 0) discoveryClock += Mathf.Max(0f, dt);
            SampleCore(results, true);
        }

        // Aircraft and explicitly opted-in inbound threats get off-range bearings.
        // Ground defenses and legacy lab missiles remain sensor-limited.
        // X is world east (+X), Y is world north (+Z); presentation is separate.
        private void SampleCore(List<RadarDetection> results, bool observeDiscovery)
        {
            results.Clear();
            float rangeSquared = Range * Range;

            foreach (var contact in contacts)
            {
                // Interface references to destroyed Unity objects are not C# null.
                if (contact == null || (contact is Object component && component == null) ||
                    !contact.IsRadarVisible) continue;
                Vector3 delta = contact.RadarPosition - transform.position;
                delta.y = 0f;
                bool inRange = delta.sqrMagnitude <= rangeSquared;
                var air = contact as IRadarAirContact;
                float threatRadius = Mathf.Max(0f, contact.RadarThreatRadius);
                float reach = Range + threatRadius;
                bool coverageInRange = contact.RadarKind == RadarContactType.GroundDefense &&
                    threatRadius > 0f && delta.sqrMagnitude <= reach * reach;
                if (!inRange && !coverageInRange && air == null && !(contact is IRadarBearingContact)) continue;

                var directionalMissile = contact as IRadarMissileHeading;
                Vector2 heading = Vector2.zero;
                if (air != null || directionalMissile != null)
                {
                    Vector3 forward = air != null ? air.RadarForward : directionalMissile.RadarForward;
                    Vector2 flat = new Vector2(forward.x, forward.z);
                    heading = flat.sqrMagnitude > .0001f ? flat.normalized : Vector2.zero;
                }
                float discoveryAge = -1f;
                if (observeDiscovery && inRange && discoveryFirstSeen.TryGetValue(contact, out float firstSeen))
                {
                    if (firstSeen < 0f) discoveryFirstSeen[contact] = firstSeen = discoveryClock;
                    discoveryAge = discoveryClock - firstSeen;
                }
                results.Add(new RadarDetection(new Vector2(delta.x, delta.z),
                    threatRadius, contact.RadarKind,
                    heading, inRange, contact.RadarPosition, directionalMissile != null, discoveryAge));
            }
        }
    }
}
