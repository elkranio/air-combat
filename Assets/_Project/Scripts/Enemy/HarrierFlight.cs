using UnityEngine;

namespace AirCombat
{
    // Arcade flight prototype. No weapon, damage or mission ownership.
    // The sandbox supplies the player as a movement reference.
    internal sealed class HarrierFlight
    {
        private enum Phase { Cruise, Pass, QuickTurn, Recover }
        private const float NormalTurn = 70f;
        private const float QuickTurnRate = 175f;
        private const float ManeuverCooldown = 5f;
        private const float PassSeconds = .85f;
        private const float MaxTurnSeconds = 1.35f;
        private const float RecoverSeconds = .4f;
        private readonly Transform root, visual, reference;
        private readonly float cruise;
        private readonly Quaternion visualRest;
        private AircraftMotor motor;
        private Phase phase;
        private float age, cooldown, turnSide;
        private int maneuvers;

        // Provisional game-space offset for the approach; not a projectile solver.
        private Vector3 ApproachPoint => reference.position + reference.forward * 28f;

        internal bool CanStartCue
        {
            get
            {
                if (!reference || phase != Phase.Cruise) return false;
                Vector3 delta = reference.position - root.position; delta.y = 0f;
                if (delta.magnitude < 75f || delta.magnitude > 260f) return false;
                Vector3 marker = ApproachPoint - root.position; marker.y = 0f;
                return marker.sqrMagnitude > .01f && Vector3.Angle(root.forward, marker) <= 8f;
            }
        }

        internal string Status => $"{phase} {motor.CurrentSpeed:F0}u/s | TURN {cooldown:F1}s | {maneuvers} used";

        internal HarrierFlight(Transform root, Transform visual, Transform reference, float playerCruise)
        {
            this.root = root;
            this.visual = visual;
            this.reference = reference;
            cruise = Mathf.Max(1f, playerCruise * .92f);
            visualRest = visual.localRotation;
            Reset();
        }

        internal void Reset()
        {
            visual.localRotation = visualRest;
            motor = new AircraftMotor(root, visual, cruise);
            phase = Phase.Cruise;
            age = cooldown = 0f;
            turnSide = 1f;
            maneuvers = 0;
        }

        internal void Tick(float dt, bool holdHeading)
        {
            if (dt <= 0f || !reference) return;
            // A movement reference only. Keep the same fixed-altitude flight as
            // the player; never snap the heading or the position to the reference.
            Vector3 offset = reference.position - root.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            float angle = distance > .01f ? Vector3.SignedAngle(root.forward, offset, Vector3.up) : 0f;
            age += dt;
            cooldown = Mathf.Max(0f, cooldown - dt);

            // While the accepted world-space cue plays, keep a straight pass.
            // Its direction must not sweep or snap after being shown.
            if (holdHeading)
            {
                motor.Tick(cruise, 0f, 60f, 100f, NormalTurn, 38f, 150f, dt);
                return;
            }

            switch (phase)
            {
                case Phase.Cruise:
                    if (distance < 45f) Enter(Phase.Pass);
                    else if (cooldown <= 0f && Mathf.Abs(angle) >= 100f)
                    {
                        // One bounded, visible arcade turn; commit to a side
                        // so the model cannot twitch around the 180-degree seam.
                        turnSide = angle < 0f ? -1f : 1f;
                        cooldown = ManeuverCooldown;
                        maneuvers++;
                        Enter(Phase.QuickTurn);
                    }
                    break;
                case Phase.Pass:
                    if (age >= PassSeconds) Enter(Phase.Cruise);
                    break;
                case Phase.QuickTurn:
                    if (Mathf.Abs(angle) <= 35f || age >= MaxTurnSeconds) Enter(Phase.Recover);
                    break;
                case Phase.Recover:
                    if (age >= RecoverSeconds) Enter(Phase.Cruise);
                    break;
            }

            float rate = phase == Phase.QuickTurn ? QuickTurnRate : NormalTurn;
            float speed = phase == Phase.QuickTurn ? cruise * .58f : cruise;
            float steerAngle = angle;
            if (phase == Phase.Cruise && distance >= 75f && distance <= 300f)
            {
                Vector3 marker = ApproachPoint - root.position; marker.y = 0f;
                if (marker.sqrMagnitude > .01f)
                    steerAngle = Vector3.SignedAngle(root.forward, marker, Vector3.up);
            }
            float steer = Mathf.Clamp(steerAngle / Mathf.Max(.001f, rate * dt), -1f, 1f);
            if (phase == Phase.Pass) steer = 0f;
            if (phase == Phase.QuickTurn && Mathf.Abs(angle) > 85f) steer = turnSide;
            motor.Tick(speed, steer, 60f, 100f, rate,
                phase == Phase.QuickTurn ? 58f : 38f, 150f, dt);
        }

        private void Enter(Phase next)
        {
            phase = next;
            age = 0f;
        }
    }
}
