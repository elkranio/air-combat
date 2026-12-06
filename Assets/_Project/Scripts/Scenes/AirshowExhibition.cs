using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // AIRSHOW06B: an isolated fictional balloon-popping prop, not an equipped
    // combat weapon. Owns only the show targets, visuals and time credit.
    internal sealed class AirshowExhibition : IDisposable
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
        }

        private sealed class Target
        {
            internal GameObject visual;
            internal Vector3 position;
            internal bool popped;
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

        internal string Status
        {
            get
            {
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
            string json, float referenceAltitude, float radius, float aimLength, float range, float cooldown, float bonus)
        {
            var layout = JsonUtility.FromJson<Layout>(json);
            if (layout == null || layout.version != 1 || layout.targets == null || layout.targets.Length != 8)
                throw new InvalidDataException("AIRSHOW06B: expected the eight Staircase balloons.");
            var ids = new HashSet<string>();
            foreach (var t in layout.targets)
            {
                if (t == null || string.IsNullOrEmpty(t.id) || !ids.Add(t.id) ||
                    !AirshowFlightRun.Finite(t.position.x) || !AirshowFlightRun.Finite(t.position.y) ||
                    !AirshowFlightRun.Finite(t.position.z) || Mathf.Abs(t.position.y - referenceAltitude) > .05f ||
                    Mathf.Abs(t.position.x) > 1950f || Mathf.Abs(t.position.z) > 1950f)
                    throw new InvalidDataException("AIRSHOW06B: invalid balloon layout.");
            }
            return new AirshowExhibition(owner, flight, course, layout.targets, radius, aimLength, range, cooldown, bonus);
        }

        private AirshowExhibition(Transform owner, FlightController controller, AirshowCourse course, TargetSpec[] specs,
            float radius, float aimLength, float range, float cooldown, float bonus)
        {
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
                    targets[i] = new Target { position = spec.position, visual = obj };
                }
                aim = MakeLine("Exhibition sight", .30f);
                beam = MakeLine("Exhibition shot", .95f);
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
            foreach (var t in targets) { t.popped = false; t.visual.SetActive(true); }
            hits = 0;
            nextShotAt = beamUntil = feedbackUntil = 0f;
            feedback = "";
            aim.enabled = beam.enabled = false;
            confetti.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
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

        // Called once after normal player movement, never by headless flight
        // replay or by the combat trigger. Cooldown uses unpenalized course time.
        internal void Tick(bool firePressed)
        {
            if (disposed) return;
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
                if (hit != null && course.TryAwardTimeBonus(bonus))
                {
                    hit.popped = true;
                    hit.visual.SetActive(false);
                    hits++;
                    feedback = $"HIT -{bonus:F1}s";
                    confetti.transform.position = hit.position;
                    if (!confetti.isPlaying) confetti.Play(false);
                    confetti.Emit(32);
                }
                ready = false;
            }
            aim.SetPosition(0, origin);
            aim.SetPosition(1, origin + direction * aimLength);
            aim.startColor = aim.endColor = ready ? new Color(.38f, 1f, .60f, .95f) : new Color(.6f, .65f, .7f, .40f);
            aim.enabled = true;
            beam.enabled = now < beamUntil;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            if (effect) UnityEngine.Object.Destroy(effect);
            foreach (var mat in balloonMaterials) if (mat) UnityEngine.Object.Destroy(mat);
        }
    }
}
