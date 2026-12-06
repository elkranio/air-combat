using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // SERVICE02 sandbox owner. The moving-frame path is independent of the
    // aircraft motor; the latter owns all free flight, including missed passes.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(90)] // after FlightController.Update, before camera LateUpdate
    public sealed class AtlasDocking : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform atlas;
        [Header("Capture (relative to rear mouth)")]
        [SerializeField, Min(1f)] private float atlasSpeed = 45f;
        [SerializeField, Min(12f)] private float nearDistance = 60f;
        [SerializeField, Min(13f)] private float farDistance = 110f;
        [SerializeField, Min(1f)] private float lateralTolerance = 5f;
        [SerializeField, Range(1f, 35f)] private float headingTolerance = 15f;
        [SerializeField, Min(.1f)] private float holdSeconds = .5f;
        [SerializeField, Min(.5f)] private float minimumClimbSeconds = 1.4f;
        [SerializeField, Min(0f)] private float reserveDistance = 8f;
        [SerializeField, Min(1f)] private float maxClosingSpeed = 60f;
        [Header("Assisted sequence")]
        [SerializeField, Min(.5f)] private float entrySeconds = 1.65f;
        [SerializeField, Min(1f)] private float serviceSeconds = 1.5f;
        [SerializeField, Min(.5f)] private float dropSeconds = 1.15f;
        [SerializeField, Min(.5f)] private float departureSeconds = 2.2f;
        [SerializeField, Min(10f)] private float departureLead = 36f;
        private const float MouthClearance = 10f, EntrySpeed = 16f;
        private enum Phase { Approach, Climb, Enter, Service, Drop, Depart, Complete }
        private Phase phase;
        private FlightController flight;
        private Afterburner fuel;
        private PlayerWeaponTrigger weapons;
        private PlayerHitPoints health;
        private Transform rearMouth, berth, dropExit, rearLeft, rearRight, dropLeft, dropRight;
        private Vector3 atlasSpawn, previousPlayer, climbStart, climbEnd;
        private Quaternion atlasRotation, visualRest, climbRotation, climbVisual;
        private float cruiseAltitude, aligned, elapsed, climbDuration, closingAtCapture, lateralAtCapture;
        private int resetFrame = -1;
        private bool bound, ownsFlight, wasEligible;
        private string reason = "APPROACH FROM ASTERN";
        private Material guideMaterial;
        private LineRenderer[] guides;
        private float currentAft, currentHeading, currentClosing;

        public void Configure(Transform serviceAircraft) => atlas = serviceAircraft;
        public string DebugStatus => $"ATLAS / {phase.ToString().ToUpperInvariant()} | {reason}";
        public FlightController EngineAudioFlight => flight;
        public PlayerEnginePhase EngineAudioPhase => !bound || !isActiveAndEnabled ? PlayerEnginePhase.Silent :
            phase == Phase.Service ? PlayerEnginePhase.Silent : PlayerEnginePhase.Flight;

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar radar, PlayerHitPoints playerHealth, float halfExtent)
        {
            flight = aircraft.GetComponent<FlightController>();
            fuel = aircraft.GetComponent<Afterburner>();
            weapons = aircraft.GetComponent<PlayerWeaponTrigger>();
            health = playerHealth;
            if (atlas)
            {
                rearMouth = atlas.Find("RearMouth"); berth = atlas.Find("Berth"); dropExit = atlas.Find("DropExit");
                rearLeft = atlas.Find("RearDoor_L"); rearRight = atlas.Find("RearDoor_R");
                dropLeft = atlas.Find("DropDoor_L"); dropRight = atlas.Find("DropDoor_R");
            }
            if (!flight || !flight.Visual || !fuel || !weapons || !atlas || !rearMouth || !berth || !dropExit ||
                !rearLeft || !rearRight || !dropLeft || !dropRight)
                throw new System.InvalidOperationException("SERVICE02: missing player, Atlas or docking sockets/doors.");
            if (Vector3.Angle(atlas.up, Vector3.up) > .1f || (atlas.lossyScale - Vector3.one).sqrMagnitude > .0001f ||
                Mathf.Abs(rearMouth.localPosition.x - berth.localPosition.x) > .01f ||
                Mathf.Abs(rearMouth.localPosition.y - berth.localPosition.y) > .01f ||
                Mathf.Abs(dropExit.localPosition.x - berth.localPosition.x) > .01f ||
                Mathf.Abs(dropExit.localPosition.z - berth.localPosition.z) > .01f)
                throw new System.InvalidOperationException("SERVICE02: expected level, unit-scale Atlas and aligned sockets.");
            atlasSpawn = atlas.position; atlasRotation = atlas.rotation;
            cruiseAltitude = flight.transform.position.y;
            if (dropExit.position.y <= cruiseAltitude + 2.5f || berth.position.y <= cruiseAltitude)
                throw new System.InvalidOperationException("SERVICE02: Atlas must be above the ordinary flight plane.");
            visualRest = flight.Visual.localRotation;
            bound = true;
        }

        private void Start()
        {
            if (!bound) { enabled = false; return; }
            BuildGuides();
            Restart();
        }

        public void Restart()
        {
            if (!bound) return;
            atlas.SetPositionAndRotation(atlasSpawn, atlasRotation);
            phase = Phase.Approach; aligned = elapsed = 0f; wasEligible = false;
            reason = "APPROACH FROM ASTERN";
            ownsFlight = false;
            flight.Visual.localRotation = visualRest;
            flight.SetInputSource(null); flight.SetManualDrive(false);
            fuel.enabled = false; fuel.enabled = true;
            health.ResetHealth();
            flight.PrepareCruiseHandover(); flight.enabled = true;
            weapons.enabled = false;
            previousPlayer = flight.transform.position;
            currentAft = rearMouth.localPosition.z - atlas.InverseTransformPoint(previousPlayer).z;
            currentHeading = currentClosing = 0f;
            resetFrame = Time.frameCount;
            SetDoors(1f, 0f); UpdateGuides(false);
        }
        public void SetAltitude(float altitude) { } // fixed flight plane in this lab

        private void LateUpdate()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || resetFrame == Time.frameCount)
            {
                previousPlayer = flight.transform.position;
                return;
            }
            Vector3 localVelocity = atlas.InverseTransformDirection((flight.transform.position - previousPlayer) / dt);
            localVelocity.z -= atlasSpeed;
            atlas.position += atlas.forward * (atlasSpeed * dt);
            if (phase == Phase.Approach)
            {
                EvaluateCapture(localVelocity, dt);
                UpdateGuides(wasEligible);
            }
            else if (phase == Phase.Complete)
            {
                elapsed += dt;
                SetDoors(0f, 1f - Smooth(elapsed / .6f));
            }
            else
            {
                fuel.Tick(false, dt);
                TickAssisted(dt);
            }
            previousPlayer = flight.transform.position;
        }

        private void EvaluateCapture(Vector3 velocity, float dt)
        {
            Vector3 local = atlas.InverseTransformPoint(flight.transform.position);
            currentAft = rearMouth.localPosition.z - local.z;
            currentHeading = Vector3.Angle(atlas.forward, flight.transform.forward);
            currentClosing = velocity.z;
            // No movement authority until ALL gates and a complete trajectory
            // have passed. A fast pass under the bay remains normal free flight.
            if (currentAft < nearDistance || currentAft > farDistance)
                reason = currentAft < nearDistance ? "TOO CLOSE / GO AROUND" : "APPROACH FROM ASTERN";
            else if (Mathf.Abs(local.x - rearMouth.localPosition.x) > lateralTolerance || currentHeading > headingTolerance)
                reason = "ALIGN WITH CORRIDOR";
            else if (Mathf.Abs(flight.transform.position.y - cruiseAltitude) > .5f || Mathf.Abs(velocity.y) > 2f)
                reason = "WRONG FLIGHT PLANE";
            else if (velocity.z < 2f)
                reason = "CLOSE ON ATLAS";
            else if (!TryPlan(local, velocity, out float duration))
                reason = "INSUFFICIENT CLIMB ROOM / SLOW DOWN";
            else
            {
                // Do not count the part of a frame before entering the corridor.
                if (wasEligible) aligned += dt;
                wasEligible = true;
                reason = "CAPTURE ALIGNMENT";
                if (aligned >= holdSeconds) BeginCapture(local, velocity, duration);
                return;
            }
            aligned = 0f; wasEligible = false;
        }

        private bool TryPlan(Vector3 local, Vector3 velocity, out float duration)
        {
            Vector3 stage = rearMouth.localPosition - Vector3.forward * MouthClearance;
            float distance = stage.z - local.z;
            // Reserve enough track to climb at the current closing speed; do
            // not rescue a late approach by abruptly braking or teleporting.
            duration = Mathf.Max(minimumClimbSeconds, distance / 32f);
            if (distance < velocity.z * minimumClimbSeconds + reserveDistance || velocity.z > maxClosingSpeed ||
                duration > 4.5f) return false;
            // Validate the entire cubic's longitudinal velocity analytically,
            // including the interior extremum, not just its end points.
            return AtlasDockingPath.SpeedWithin(distance, velocity.z, EntrySpeed, duration, maxClosingSpeed);
        }

        private void BeginCapture(Vector3 local, Vector3 velocity, float duration)
        {
            climbStart = local;
            climbEnd = rearMouth.localPosition - Vector3.forward * MouthClearance;
            climbDuration = duration; closingAtCapture = velocity.z; lateralAtCapture = velocity.x;
            climbRotation = flight.transform.rotation; climbVisual = flight.Visual.localRotation;
            ownsFlight = true;
            flight.enabled = false; weapons.enabled = false;
            fuel.Tick(false, 0f);
            phase = Phase.Climb; elapsed = 0f;
            reason = "ASSISTED APPROACH";
            UpdateGuides(false);
            Debug.Log($"SERVICE02 CAPTURE: aft={currentAft:F1}, closing={currentClosing:F1}, heading={currentHeading:F1}, climb={duration:F2}s", this);
        }

        private void TickAssisted(float dt)
        {
            // Consume leftover time across phase boundaries; no extra one-frame
            // teleport or time loss at slow frame rates.
            while (dt > 0f && phase != Phase.Complete)
            {
                float duration = phase == Phase.Climb ? climbDuration : phase == Phase.Enter ? entrySeconds :
                    phase == Phase.Service ? serviceSeconds : phase == Phase.Drop ? dropSeconds : departureSeconds;
                float step = Mathf.Min(dt, Mathf.Max(0f, duration - elapsed));
                elapsed += step; dt -= step;
                float u = Mathf.Clamp01(elapsed / duration);
                float s = Smooth(u);
                Vector3 p = berth.localPosition;
                Quaternion rotation = atlas.rotation, visual = visualRest;
                switch (phase)
                {
                    case Phase.Climb:
                        p = Vector3.Lerp(climbStart, climbEnd, s);
                        p.x = AtlasDockingPath.Hermite(climbStart.x, climbEnd.x, lateralAtCapture, 0f, climbDuration, u);
                        p.z = AtlasDockingPath.Hermite(climbStart.z, climbEnd.z, closingAtCapture, EntrySpeed, climbDuration, u);
                        rotation = Quaternion.Slerp(climbRotation, atlas.rotation, Smooth(u / .6f));
                        float upSpeed = (climbEnd.y - climbStart.y) * 6f * u * (1f - u) / climbDuration;
                        float forwardSpeed = atlasSpeed + AtlasDockingPath.Speed(climbEnd.z-climbStart.z, closingAtCapture, EntrySpeed, climbDuration, u);
                        visual = Quaternion.Slerp(climbVisual, visualRest, Smooth(u / .6f)) *
                            Quaternion.Euler(-Mathf.Min(12f, Mathf.Atan2(upSpeed, forwardSpeed) * Mathf.Rad2Deg), 0f, 0f);
                        break;
                    case Phase.Enter:
                        p.z = AtlasDockingPath.Hermite(climbEnd.z, berth.localPosition.z, EntrySpeed, 0f, entrySeconds, u);
                        break;
                    case Phase.Service:
                        SetDoors(1f - Smooth(u / .32f), Smooth((u - .50f) / .50f));
                        break;
                    case Phase.Drop:
                        // Drop through the fully open belly, vertically first.
                        // The fixed flight plane is below the DropExit socket.
                        p.y = Mathf.Lerp(berth.localPosition.y, cruiseAltitude - atlas.position.y, s);
                        break;
                    case Phase.Depart:
                        p.y = cruiseAltitude - atlas.position.y;
                        p.z += AtlasDockingPath.Hermite(0f, departureLead, 0f, flight.CruiseSpeed - atlasSpeed, departureSeconds, u);
                        break;
                }
                flight.transform.SetPositionAndRotation(atlas.TransformPoint(p), rotation);
                flight.Visual.localRotation = visual;
                if (elapsed < duration) break;
                elapsed = 0f;
                switch (phase)
                {
                    case Phase.Climb: phase = Phase.Enter; reason = "ENTERING BAY"; break;
                    case Phase.Enter: phase = Phase.Service; reason = "SERVICE / PLACEHOLDER"; break;
                    case Phase.Service: phase = Phase.Drop; reason = "BELLY RELEASE"; SetDoors(0f, 1f); break;
                    case Phase.Drop: phase = Phase.Depart; reason = "DEPARTING"; break;
                    case Phase.Depart:
                        phase = Phase.Complete; reason = "FLIGHT CONTROL RESTORED / R RETRY";
                        flight.Visual.localRotation = visualRest;
                        flight.PrepareCruiseHandover();
                        ownsFlight = false; flight.enabled = true;
                        Debug.Log("SERVICE02 COMPLETE: normal flight plane and cruise motor restored.", this);
                        break;
                }
            }
        }

        private static float Smooth(float u) { u = Mathf.Clamp01(u); return u*u*(3f-2f*u); }
        private void SetDoors(float rear, float belly)
        {
            rearLeft.localRotation = Quaternion.Euler(0, 100f * rear, 0);
            rearRight.localRotation = Quaternion.Euler(0, -100f * rear, 0);
            dropLeft.localRotation = Quaternion.Euler(0, 0, -90f * belly);
            dropRight.localRotation = Quaternion.Euler(0, 0, 90f * belly);
        }

        private void BuildGuides()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            guideMaterial = new Material(shader) { name = "Atlas capture guide (runtime)" };
            guides = new LineRenderer[5];
            for (int i = 0; i < guides.Length; i++)
            {
                var go = new GameObject("Capture guide " + i, typeof(LineRenderer));
                go.transform.SetParent(transform, false);
                var line = guides[i] = go.GetComponent<LineRenderer>();
                line.sharedMaterial = guideMaterial; line.useWorldSpace = true;
                line.positionCount = i < 2 ? 2 : 3; line.widthMultiplier = i < 2 ? .18f : .45f;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            }
        }
        private Vector3 GuidePoint(float x, float aft)
        {
            Vector3 p = rearMouth.position + atlas.right * x - atlas.forward * aft;
            p.y = cruiseAltitude - .6f; return p;
        }
        private void UpdateGuides(bool valid)
        {
            if (guides == null) return;
            bool show = phase == Phase.Approach;
            guideMaterial.SetColor("_BaseColor", valid ? new Color(.40f, 1f, .52f) : new Color(.20f, .73f, .90f));
            foreach (var line in guides) line.enabled = show;
            if (!show) return;
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * lateralTolerance;
                guides[i].SetPosition(0, GuidePoint(x, farDistance));
                guides[i].SetPosition(1, GuidePoint(x, nearDistance));
            }
            for (int i = 2; i < 5; i++)
            {
                float aft = Mathf.Lerp(farDistance, nearDistance, (i - 1f) / 4f);
                guides[i].SetPosition(0, GuidePoint(-3f, aft + 2.5f));
                guides[i].SetPosition(1, GuidePoint(0f, aft));
                guides[i].SetPosition(2, GuidePoint(3f, aft + 2.5f));
            }
        }
        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12, 12, 480, 88), GUIContent.none);
            GUI.Label(new Rect(22, 16, 460, 24), "AT01 ATLAS / " + phase.ToString().ToUpperInvariant());
            GUI.Label(new Rect(22, 40, 460, 24), reason);
            string info = phase == Phase.Approach ? $"AFT {currentAft:F0} | HDG {currentHeading:F0}° | CLOSE {currentClosing:F0} | LOCK {aligned / Mathf.Max(.01f, holdSeconds):P0}" : "R retry / no weapon swap in SERVICE02";
            GUI.Label(new Rect(22, 64, 460, 24), info);
        }
        private void OnDisable()
        {
            if (guides != null) foreach (var line in guides) if (line) line.enabled = false;
            if (ownsFlight && flight)
            {
                Vector3 p = flight.transform.position; p.y = cruiseAltitude;
                flight.transform.SetPositionAndRotation(p, atlasRotation);
                flight.Visual.localRotation = visualRest;
                flight.PrepareCruiseHandover(); flight.enabled = true;
                ownsFlight = false;
            }
        }
        private void OnDestroy() { if (guideMaterial) Destroy(guideMaterial); }
    }

    internal static class AtlasDockingPath
    {
        internal static float Hermite(float a, float b, float v0, float v1, float time, float u)
        {
            float u2 = u*u, u3 = u2*u;
            return (2*u3-3*u2+1)*a + (u3-2*u2+u)*time*v0 + (-2*u3+3*u2)*b + (u3-u2)*time*v1;
        }
        internal static float Speed(float distance, float v0, float v1, float time, float u)
        {
            float a = -6f*distance/time+3f*(v0+v1), b = 6f*distance/time-4f*v0-2f*v1;
            return (a*u+b)*u+v0;
        }
        internal static bool SpeedWithin(float distance, float v0, float v1, float time, float cap)
        {
            if (time <= 0f || v0 < 0f || v1 < 0f || v0 > cap || v1 > cap) return false;
            float a = -6f*distance/time+3f*(v0+v1), b = 6f*distance/time-4f*v0-2f*v1;
            if (Mathf.Abs(a) < .0001f) return true;
            float t = -b/(2f*a);
            if (t <= 0f || t >= 1f) return true;
            float speed = Speed(distance, v0, v1, time, t);
            return speed >= 0f && speed <= cap;
        }
    }
}
