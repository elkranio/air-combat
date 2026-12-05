using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // One sample of pilot intent, not a velocity or a requested world pose.
    public readonly struct FlightInput
    {
        public readonly float Steer;
        public readonly bool Boost, Maneuver, Precision, DebugTripleSpeed;

        public FlightInput(float steer, bool boost = false, bool maneuver = false,
            bool precision = false, bool debugTripleSpeed = false)
        {
            Steer = float.IsNaN(steer) ? 0f : Mathf.Clamp(steer, -1f, 1f);
            Boost = boost;
            Maneuver = maneuver;
            Precision = precision;
            DebugTripleSpeed = debugTripleSpeed;
        }
    }

    // Called exactly once per unpaused controller Update. Sources can use
    // simulation delta time; they must not move the aircraft or tick its fuel.
    public interface IFlightInputSource
    {
        FlightInput Read(float deltaTime);
    }

    internal sealed class KeyboardFlightInputSource : IFlightInputSource
    {
        internal static readonly KeyboardFlightInputSource Instance = new KeyboardFlightInputSource();

        public FlightInput Read(float deltaTime)
        {
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null) return default;
            float steer = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            return new FlightInput(steer, boost: keyboard.wKey.isPressed,
                maneuver: keyboard.sKey.isPressed,
                precision: keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed,
                debugTripleSpeed: keyboard.spaceKey.isPressed);
        }
    }
}
