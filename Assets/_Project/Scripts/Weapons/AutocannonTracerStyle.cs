using UnityEngine;

namespace AirCombat
{
    // Optional per-aircraft presentation override. No update loop or gameplay state.
    [DisallowMultipleComponent]
    public sealed class AutocannonTracerStyle : MonoBehaviour
    {
        public bool Slim { get; set; } = true;
    }
}
