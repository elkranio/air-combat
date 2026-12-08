using UnityEngine;

namespace AirCombat
{
    // Decorative azimuth motion only; no targeting, radar detection or gameplay ownership.
    [DisallowMultipleComponent]
    public sealed class AirfieldRadarSweep : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float secondsPerRevolution = 7f;

        private void Update()
        {
            transform.Rotate(0f, 360f * Time.deltaTime / Mathf.Max(.1f, secondsPerRevolution), 0f, Space.Self);
        }
    }
}
