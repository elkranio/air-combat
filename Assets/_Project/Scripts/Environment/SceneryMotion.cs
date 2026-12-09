using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class SceneryMotion : MonoBehaviour
    {
        public enum Motion { Rotate, Breeze, Beacon }

        [SerializeField] private Motion motion;
        [SerializeField] private Vector3 axis = Vector3.forward;
        [SerializeField] private float speed = 80f;
        [SerializeField] private Renderer lamp;

        public void Configure(Motion mode, Vector3 localAxis, float rate, Renderer beacon = null)
        {
            motion = mode;
            axis = localAxis.normalized;
            speed = rate;
            lamp = beacon;
        }

        private Quaternion rest;

        private void Awake() => rest = transform.localRotation;

        private void Update()
        {
            var time = Time.time;
            switch (motion)
            {
                case Motion.Rotate:
                    transform.localRotation = rest * Quaternion.AngleAxis(time * speed % 360f, axis);
                    break;
                case Motion.Breeze:
                    transform.localRotation = rest * Quaternion.AngleAxis(
                        speed * (.72f * Mathf.Sin(time * .78f) + .28f * Mathf.Sin(time * 1.91f)), axis);
                    break;
                case Motion.Beacon:
                    var phase = Mathf.Repeat(time + speed, 3.2f);
                    var lit = phase < .13f || (phase >= .24f && phase < .38f);
                    if (lamp && lamp.enabled != lit) lamp.enabled = lit;
                    break;
            }
        }
    }
}
