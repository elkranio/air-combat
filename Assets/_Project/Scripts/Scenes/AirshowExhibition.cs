using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // AIRSHOW06B: an isolated fictional balloon-popping prop, not an equipped
    // combat weapon. Owns only the show targets, visuals and time credit.
    internal sealed class AirshowExhibition : IDisposable, IWeaponHudStatus
    {
        [Serializable]
        private sealed class Layout
        {
            public int version;
            public TargetSpec[] targets;
        }

        [Serializable]
        private sealed class TargetSpec
        {
            public string id;
            public Vector3 position;
            public int revealAfterGates;
        }

        private sealed class Target
        {
            internal GameObject visual;
            internal Vector3 position;
            internal int revealAfterGates;
            internal float inflationAge;
            internal bool popped, revealed;
        }

        private readonly AirshowCourse course;
        private readonly FlightController flight;
        private readonly GameObject root;
        private readonly Material effect;
        private readonly Material[] balloonMaterials;
        private readonly Target[] targets;
        private readonly LineRenderer aim, beam;
        private readonly ParticleSystem confetti;
        private readonly float radius, aimLength, range, cooldown, bonus;
        private float nextShotAt, beamUntil, feedbackUntil;
        private int hits;
        private string feedback;
        private bool disposed;
        private const float NoseOffset = 7.3f;

        // AS07: M05 opts into a separate flight-time pulse. The laboratory
        // retains its original immediate ray shot and course-time cooldown.
        private readonly bool usePulse;
        private readonly LineRenderer pulseTrail;
        private readonly AudioSource speaker;
        private readonly AudioClip shotClip, popClip;
        private const float PulseSpeed = 400f;
        private const float InflateDuration = .8f, InflatePeakTime = .56f;
        private const float InflateStartScale = .12f, InflatePeakScale = 1.08f;
        private float weaponTime, pulseTravel;
        private Vector3 pulseOrigin, pulseDirection;
        private bool pulseActive, pulseCanScore, balloonsHidden, scoringStarted;

        public string HudName => "SHOW PULSE";

        // The exhibition owns the clock and the actual shot gate. The HUD
        // samples that state; Time.time must not advance this cooldown.
        public float Readiness01(float now)
        {
            if (disposed || !usePulse || !flight || !flight.isActiveAndEnabled ||
                !aim || !aim.enabled) return 0f;
            if (!pulseActive && weaponTime >= nextShotAt) return 1f;
            return Mathf.Min(.998f, Mathf.Clamp01(1f - (nextShotAt - weaponTime) / cooldown));
        }

        internal int ScoredHits => hits;
        internal int ScoringTargetCount => targets.Length;
        internal float ScoredBonus => hits * bonus;
        internal string ShotFeedback => weaponTime < feedbackUntil ? feedback : "";

        internal string WeaponStatus
        {
            get
            {
                float remaining = Mathf.Max(0f, nextShotAt - weaponTime);
                string ready = remaining > 0f ? $"RELOAD {remaining:F1}s" : pulseActive ? "IN FLIGHT" : "READY";
                string recent = pulseActive ? " | PULSE" : weaponTime < feedbackUntil ? " | " + feedback : "";
                return $"{HudName} [LMB] | {ready}{recent}";
            }
        }

        internal string Status
        {
            get
            {
                if (usePulse)
                    return $"BALLOONS {hits}/{targets.Length} | BONUS −{hits * bonus:F1}s";
                float remaining = Mathf.Max(0f, nextShotAt - course.ActualTime);
                string rail = course.Complete ? "FINISH" : remaining > 0f ? $"RELOAD {remaining:F1}s" : "READY";
                string recent = course.ActualTime < feedbackUntil ? " | " + feedback : "";
                return $"BALLOONS {hits}/{targets.Length} | -{hits * bonus:F1}s | {rail}{recent}";
            }
        }

        // The layout is only valid for the committed Staircase command file.
        // Never silently place those balloons on an arbitrary recording/course.
        internal static AirshowExhibition TryCreate(Transform owner, FlightController flight, AirshowCourse course,
            string inputHash, float radius, float aimLength, float range, float cooldown, float bonus)
        {
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Tools", "Airshow", "AIRSHOW05", "03-staircase");
            string reference = Path.Combine(folder, "reference.json");
            if (!File.Exists(reference) || AirshowFlightRun.Fingerprint(reference) != inputHash) return null;
            string layoutPath = Path.Combine(folder, "balloons.json");
            return CreateFromJson(owner, flight, course, File.ReadAllText(layoutPath), flight.transform.position.y,
                radius, aimLength, range, cooldown, bonus);
        }

        // M05 has a serialized layout and an explicit airborne reference altitude.
        internal static AirshowExhibition CreateFromJson(Transform owner, FlightController flight, AirshowCourse course,
            string json, float referenceAltitude, float radius, float aimLength, float range, float cooldown, float bonus,
            bool usePulse = false)
        {
            var layout = JsonUtility.FromJson<Layout>(json);
            if (layout == null || layout.version != 1 || layout.targets == null || layout.targets.Length != 8)
                throw new InvalidDataException("AIRSHOW06B: expected the eight Staircase balloons.");
            var ids = new HashSet<string>();
            int previousReveal = -1;
            foreach (var t in layout.targets)
            {
                if (t == null || string.IsNullOrEmpty(t.id) || !ids.Add(t.id) ||
                    !AirshowFlightRun.Finite(t.position.x) || !AirshowFlightRun.Finite(t.position.y) ||
                    !AirshowFlightRun.Finite(t.position.z) || Mathf.Abs(t.position.y - referenceAltitude) > .05f ||
                    Mathf.Abs(t.position.x + course.ReferenceOffset.x) > 1950f ||
                    Mathf.Abs(t.position.z + course.ReferenceOffset.z) > 1950f)
                    throw new InvalidDataException("AIRSHOW06B: invalid balloon layout.");
                t.position += course.ReferenceOffset;
                // Only M05 uses staged appearance. The old lab JSON need not
                // contain reveal metadata. Reject missing/ambiguous M05 stages.
                if (usePulse && (t.revealAfterGates <= previousReveal ||
                    t.revealAfterGates >= course.SectionCount))
                    throw new InvalidDataException("AS08b: invalid reveal gate for " + t.id);
                previousReveal = t.revealAfterGates;
            }
            return new AirshowExhibition(owner, flight, course, layout.targets, radius, aimLength, range, cooldown, bonus, usePulse);
        }

        private AirshowExhibition(Transform owner, FlightController controller, AirshowCourse course, TargetSpec[] specs,
            float radius, float aimLength, float range, float cooldown, float bonus, bool usePulse)
        {
            this.usePulse = usePulse;
            this.course = course;
            flight = controller;
            this.radius = Mathf.Clamp(radius, 2f, 10f);
            this.aimLength = Mathf.Clamp(aimLength, 15f, 60f);
            this.range = Mathf.Clamp(range, this.aimLength, 200f);
            this.cooldown = Mathf.Clamp(cooldown, .25f, 5f);
            this.bonus = Mathf.Clamp(bonus, 0f, 5f);
            var effectShader = Shader.Find("AirCombat/SandboxEffect");
            var balloonShader = Shader.Find("Universal Render Pipeline/Lit");
            if (!effectShader || !balloonShader) throw new InvalidOperationException("AIRSHOW06B: missing show shaders.");
            root = new GameObject("Airshow / exhibition");
            root.transform.SetParent(owner, false);
            effect = new Material(effectShader) { name = "Airshow / exhibition effects" };
            balloonMaterials = new Material[3];
            targets = new Target[specs.Length];
            try
            {
                Color[] colors = { new Color(1f, .20f, .35f), new Color(1f, .66f, .10f), new Color(.73f, .26f, 1f) };
                for (int i = 0; i < colors.Length; i++)
                {
                    var mat = new Material(balloonShader) { name = "Airshow / balloon " + i };
                    mat.SetColor("_BaseColor", colors[i]);
                    mat.SetFloat("_Smoothness", .55f);
                    balloonMaterials[i] = mat;
                }
                for (int i = 0; i < specs.Length; i++)
                {
                    var spec = specs[i];
                    var obj = new GameObject("Airshow balloon " + spec.id);
                    obj.transform.SetParent(root.transform, false);
                    obj.transform.position = spec.position;
                    MakeSphere(obj.transform, "Envelope", Vector3.zero,
                        new Vector3(this.radius * 2f, this.radius * 2f, this.radius * 2f), balloonMaterials[i % 3]);
                    MakeSphere(obj.transform, "Knot", Vector3.down * (this.radius + .5f),
                        new Vector3(1.6f, 1.6f, 1.6f), balloonMaterials[i % 3]);
                    targets[i] = new Target { position = spec.position, visual = obj,
                        revealAfterGates = spec.revealAfterGates };
                }
                aim = MakeLine("Exhibition sight", .30f);
                beam = MakeLine("Exhibition shot", usePulse ? 1.35f : .95f);
                if (usePulse)
                {
                    beam.numCapVertices = 4;
                    pulseTrail = MakeLine("Exhibition pulse tail", 1.1f);
                    pulseTrail.startWidth = .08f;
                    pulseTrail.endWidth = 1.1f;
                    pulseTrail.startColor = new Color(.2f, .65f, 1f, 0f);
                    pulseTrail.endColor = new Color(.42f, .9f, 1f, .85f);
                    beam.startColor = new Color(.60f, .94f, 1f, 1f);
                    beam.endColor = Color.white;
                    speaker = root.AddComponent<AudioSource>();
                    speaker.playOnAwake = false;
                    speaker.spatialBlend = 0f;
                    speaker.dopplerLevel = 0f;
                    speaker.ignoreListenerPause = false;
                    speaker.volume = .35f;
                    shotClip = MakePulseSound(false);
                    popClip = MakePulseSound(true);
                }
                var fx = new GameObject("Exhibition confetti", typeof(ParticleSystem));
                fx.transform.SetParent(root.transform, false);
                confetti = fx.GetComponent<ParticleSystem>();
                confetti.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = confetti.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 1.5f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .95f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 24f);
                main.startSize = new ParticleSystem.MinMaxCurve(.65f, 1.35f);
                main.startColor = new ParticleSystem.MinMaxGradient(colors[0], colors[1]);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.gravityModifier = .4f;
                main.maxParticles = 256;
                var emission = confetti.emission; emission.enabled = false;
                var shape = confetti.shape; shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .5f;
                var renderer = fx.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = effect;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Restart();
            }
            catch { Dispose(); throw; }
        }

        private static void MakeSphere(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            var collider = obj.GetComponent<Collider>();
            if (collider) { collider.enabled = false; UnityEngine.Object.Destroy(collider); }
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private LineRenderer MakeLine(string name, float width)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(root.transform, false);
            var line = obj.GetComponent<LineRenderer>();
            line.sharedMaterial = effect;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        internal void Restart()
        {
            if (disposed) return;
            root.SetActive(true);
            foreach (var t in targets)
            {
                t.popped = false;
                t.revealed = !usePulse;
                t.inflationAge = 0f;
                t.visual.transform.localScale = Vector3.one * (usePulse ? InflateStartScale : 1f);
                t.visual.SetActive(t.revealed);
            }
            hits = 0;
            nextShotAt = beamUntil = feedbackUntil = 0f;
            feedback = "";
            aim.enabled = beam.enabled = false;
            confetti.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            weaponTime = pulseTravel = 0f;
            pulseActive = pulseCanScore = balloonsHidden = scoringStarted = false;
            if (pulseTrail) pulseTrail.enabled = false;
            if (speaker) speaker.Stop();
        }

        // Appearance is triggered only by ordered course progress. Animation
        // uses the same paused simulation delta as the pulse, not course time
        // or world proximity. Missed targets remain available once revealed.
        private void UpdateBalloonAppearance(float dt)
        {
            if (!course.Started || course.Complete) return;
            foreach (var t in targets)
            {
                if (t.popped) continue;
                if (!t.revealed)
                {
                    if (course.NextSection < t.revealAfterGates) continue;
                    t.revealed = true;
                    t.inflationAge = 0f;
                    t.visual.transform.localScale = Vector3.one * InflateStartScale;
                    t.visual.SetActive(true);
                    continue; // Do not backdate the animation before unlock.
                }
                if (t.inflationAge >= InflateDuration) continue;
                t.inflationAge = Mathf.Min(InflateDuration, t.inflationAge + dt);
                float scale;
                if (t.inflationAge < InflatePeakTime)
                {
                    float u = t.inflationAge / InflatePeakTime;
                    float remaining = 1f - u;
                    scale = Mathf.Lerp(InflateStartScale, InflatePeakScale,
                        1f - remaining * remaining * remaining);
                }
                else
                {
                    float u = (t.inflationAge - InflatePeakTime) / (InflateDuration - InflatePeakTime);
                    scale = Mathf.SmoothStep(InflatePeakScale, 1f, u);
                }
                t.visual.transform.localScale = Vector3.one * scale;
            }
        }

        // True sphere intersection along the actual yaw-aligned sight. No
        // aim assist, collider queries or interaction with combat actors.
        internal static bool RaySphere(Vector3 origin, Vector3 direction, Vector3 center,
            float radius, float range, out float distance)
        {
            Vector3 offset = center - origin;
            float along = Vector3.Dot(offset, direction);
            float discriminant = radius * radius - (offset.sqrMagnitude - along * along);
            distance = 0f;
            if (discriminant < 0f) return false;
            float halfChord = Mathf.Sqrt(discriminant);
            if (along + halfChord < 0f) return false;
            distance = Mathf.Max(0f, along - halfChord);
            return distance <= range;
        }

        // Legacy lab entry point. Its course clock and instant shot are unchanged.
        internal void Tick(bool firePressed)
        {
            if (disposed) return;
            if (usePulse) { TickFlight(Time.deltaTime, firePressed); return; }
            if (course.Complete)
            {
                if (root.activeSelf) root.SetActive(false);
                return;
            }
            if (!course.Started)
            {
                aim.enabled = beam.enabled = false;
                return;
            }
            float now = course.ActualTime;
            Vector3 direction = Vector3.ProjectOnPlane(flight.transform.forward, Vector3.up).normalized;
            Vector3 origin = flight.transform.position + direction * NoseOffset;
            bool ready = now >= nextShotAt;
            if (firePressed && ready)
            {
                nextShotAt = now + cooldown;
                Target hit = null;
                float end = range;
                foreach (var t in targets)
                {
                    if (t.popped || !RaySphere(origin, direction, t.position, radius, range, out float distance)) continue;
                    if (hit == null || distance < end) { hit = t; end = distance; }
                }
                beam.SetPosition(0, origin);
                beam.SetPosition(1, origin + direction * end);
                beam.startColor = new Color(.65f, .95f, 1f, 1f);
                beam.endColor = Color.white;
                beamUntil = now + .12f;
                feedbackUntil = now + 1.1f;
                feedback = "MISS";
                TryPop(hit);
                ready = false;
            }
            aim.SetPosition(0, origin);
            aim.SetPosition(1, origin + direction * aimLength);
            aim.startColor = aim.endColor = ready ? new Color(.38f, 1f, .60f, .95f) : new Color(.6f, .65f, .7f, .40f);
            aim.enabled = true;
            beam.enabled = now < beamUntil;
        }

        // M05: the aircraft is already advanced to the end of this step.
        // A new pulse starts at its nose NOW, not at a predicted future pose.
        // Only existing pulses consume this step's travel; no first-frame jump.
        internal void TickFlight(float dt, bool firePressed)
        {
            if (disposed || !usePulse || dt < 0f ||
                MissionPause.IsTacticalMapPausedFor(flight.gameObject.scene)) return;
            if (!root.activeSelf) root.SetActive(true);
            weaponTime += dt;
            if (course.Started && !scoringStarted)
            {
                scoringStarted = true;
                // GO starts a fresh scoring weapon cycle, even if a practice
                // pulse was launched on the approach just before this step.
                pulseActive = pulseCanScore = false;
                pulseTravel = 0f;
                nextShotAt = feedbackUntil = 0f;
                feedback = "";
            }
            if (course.Complete && !balloonsHidden)
            {
                balloonsHidden = true;
                pulseCanScore = false;
                foreach (var t in targets) t.visual.SetActive(false);
            }
            // Sweep against the radius displayed at the start of this step.
            // Unlock/grow afterward, so a hidden balloon cannot intercept a
            // pulse retroactively on the step that crosses its reveal gate.
            if (pulseActive) AdvancePulse(dt);
            UpdateBalloonAppearance(dt);

            Vector3 direction = Vector3.ProjectOnPlane(flight.transform.forward, Vector3.up).normalized;
            Vector3 origin = flight.transform.position + direction * NoseOffset;
            bool ready = !pulseActive && weaponTime >= nextShotAt;
            if (firePressed && ready && direction.sqrMagnitude > .5f)
            {
                pulseOrigin = origin;
                pulseDirection = direction;
                pulseTravel = 0f;
                pulseActive = true;
                // A practice shot cannot become a scoring shot by crossing GO
                // in flight. A shot arriving after FINISH cannot change the result.
                pulseCanScore = course.Started && !course.Complete;
                nextShotAt = weaponTime + cooldown;
                feedback = "";
                feedbackUntil = 0f;
                speaker.PlayOneShot(shotClip);
                ready = false;
            }
            aim.SetPosition(0, origin);
            aim.SetPosition(1, origin + direction * aimLength);
            aim.startColor = aim.endColor = ready ? new Color(.38f, 1f, .60f, .95f) : new Color(.6f, .65f, .7f, .40f);
            aim.enabled = true;
            DrawPulse();
        }

        private void AdvancePulse(float dt)
        {
            float step = Mathf.Min(PulseSpeed * dt, range - pulseTravel);
            if (step <= 0f) return;
            Vector3 from = pulseOrigin + pulseDirection * pulseTravel;
            Target hit = null;
            float end = step;
            // Swept ray/sphere over the actual traveled segment. At a long
            // frame, the closest eligible balloon wins; no physics layers.
            if (pulseCanScore && course.Started && !course.Complete)
                foreach (var t in targets)
                {
                    if (t.popped || !t.revealed) continue;
                    float liveRadius = radius * t.visual.transform.localScale.x;
                    if (!RaySphere(from, pulseDirection, t.position, liveRadius, step, out float distance)) continue;
                    if (hit == null || distance < end) { hit = t; end = distance; }
                }
            pulseTravel = Mathf.Min(range, pulseTravel + end);
            if (hit != null || pulseTravel >= range - .0001f)
            {
                pulseActive = false;
                feedback = pulseCanScore ? "MISS" : "PRACTICE";
                feedbackUntil = weaponTime + 1.1f;
                if (TryPop(hit)) speaker.PlayOneShot(popClip);
            }
        }

        private bool TryPop(Target hit)
        {
            if (hit == null || hit.popped || !course.TryAwardTimeBonus(bonus)) return false;
            hit.popped = true;
            hit.visual.SetActive(false);
            hits++;
            feedback = $"HIT -{bonus:F1}s";
            confetti.transform.position = hit.position;
            if (!confetti.isPlaying) confetti.Play(false);
            confetti.Emit(32);
            return true;
        }

        private void DrawPulse()
        {
            beam.enabled = pulseActive;
            pulseTrail.enabled = pulseActive;
            if (!pulseActive) return;
            Vector3 head = pulseOrigin + pulseDirection * pulseTravel;
            beam.SetPosition(0, head - pulseDirection * 1.5f);
            beam.SetPosition(1, head + pulseDirection * 1.5f);
            pulseTrail.SetPosition(0, head - pulseDirection * Mathf.Min(12f, pulseTravel));
            pulseTrail.SetPosition(1, head);
        }

        // Failure/disable cannot leave a stationary shot or a live sight.
        // Retry restores all eight targets, cooldown and feedback separately.
        internal void SuspendFlightWeapon()
        {
            if (disposed || !usePulse) return;
            pulseActive = pulseCanScore = false;
            aim.enabled = beam.enabled = pulseTrail.enabled = false;
            if (speaker) speaker.Stop();
            confetti.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            root.SetActive(false);
        }

        // Short, soft synthesized display sounds; no external asset or combat
        // audio dependency. The shared listener pause also pauses these clips.
        private static AudioClip MakePulseSound(bool impact)
        {
            const int sampleRate = 24000;
            float duration = impact ? .115f : .15f;
            float startHz = impact ? 520f : 1050f;
            float endHz = impact ? 210f : 290f;
            var samples = new float[Mathf.CeilToInt(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float u = t / duration;
                float attack = Mathf.Clamp01(t / .004f);
                float envelope = attack * (1f - u) * Mathf.Exp(-3.2f * u);
                float phase = 2f * Mathf.PI * (startHz * t + .5f * (endHz - startHz) * t * u);
                samples[i] = envelope * (.53f * Mathf.Sin(phase) + .13f * Mathf.Sin(phase * 2f) + .18f * Mathf.Sin(phase * .5f));
            }
            var clip = AudioClip.Create(impact ? "Airshow balloon pop" : "Airshow pulse", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            if (effect) UnityEngine.Object.Destroy(effect);
            if (shotClip) UnityEngine.Object.Destroy(shotClip);
            if (popClip) UnityEngine.Object.Destroy(popClip);
            foreach (var mat in balloonMaterials) if (mat) UnityEngine.Object.Destroy(mat);
        }
    }
}
