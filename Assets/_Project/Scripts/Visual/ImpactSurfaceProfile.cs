using UnityEngine;

namespace AirCombat
{
    public enum ImpactWeaponKind { Autocannon }

    // An authored weapon/surface response, not an aircraft-specific damage rule.
    [CreateAssetMenu(menuName = "Air Combat/Effects/Impact Surface Profile")]
    public sealed class ImpactSurfaceProfile : ScriptableObject
    {
        public ImpactWeaponKind weapon = ImpactWeaponKind.Autocannon;
        [Min(0f)] public float flashSize = 3.2f;
        [Range(0, 12)] public int sparkCount = 7;
        [Range(0, 8)] public int fragmentCount = 4;
        [Min(0f)] public float sparkSpeed = 35f;
        [Min(0f)] public float sparkSize = 1.05f;
        [Min(0f)] public float fragmentSpeed = 13f;
        [Min(0f)] public float fragmentSize = .48f;
        // HIT03: object-local radius and scaled-time interval. Zero disables suppression.
        [Min(0f)] public float fragmentSuppressionRadius = 3f;
        [Min(0f)] public float fragmentSuppressionSeconds = .45f;
        public Color flashColor = new Color(1f, .51f, .10f, .85f);
        public Color sparkColor = new Color(1f, .73f, .24f, 1f);
        public Color fragmentColor = new Color(.40f, .42f, .43f, 1f);
    }
}
