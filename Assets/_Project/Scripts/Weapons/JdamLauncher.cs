using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Separate secondary slot. Ground designation never registers with AAM.
    [DisallowMultipleComponent]
    internal sealed class JdamLauncher : MonoBehaviour, ITriggeredWeapon, IMagazineHudStatus
    {
        private sealed class Candidate
        {
            public DamageableTarget target;
            public BoxCollider box;
        }
        private readonly List<Candidate> candidates = new List<Candidate>();
        private readonly List<JdamProjectile> live = new List<JdamProjectile>();
        private JdamSettings settings;
        private JetAssembly aircraft;
        private FlightController flight;
        private Terrain terrain;
        private Camera view;
        private TargetingCursor cursor;
        private CombatHitFeedback feedback;
        private Material bodyMaterial, trailMaterial;
        private Candidate selected;
        private float progress, lostTime, readyAt, releasedUntil;
        private bool heldLast = true, aiming, outOfRange, equipped;
        private int shots, hits;
        private GUIStyle label;
        private Texture2D warningIcon;
        private const float PreviewInterval = 1f / 15f;
        private float nextPreviewAt, warningSince;
        private bool predictedMiss;

        public string HudName => "JDAM LAUNCHER";
        public string AmmoName => "GUIDED BOMB";
        public int AmmoCapacity => 1;
        public int AmmoRemaining => settings != null && Time.time >= readyAt ? 1 : 0;
        public float ReloadRemaining(float now) => Mathf.Max(0f, readyAt - now);
        public float Readiness01(float now) => settings == null ? 0f : Mathf.Clamp01(1f - ReloadRemaining(now) / Mathf.Max(.1f, settings.cooldown));
        private bool Locked => selected != null && Alive(selected.target) && progress >= 1f;
        internal string Status => settings == null ? "JDAM UNAVAILABLE" :
            $"JDAM06 | {(AmmoRemaining == 0 ? $"RELOAD {ReloadRemaining(Time.time):F1}s" : outOfRange ? "OUT OF RANGE" : Locked ? "LOCKED" : selected != null ? $"LOCK {progress:P0}" : "READY")} | SHOTS {shots} / HITS {hits} | TARGETS {AliveCount}/{candidates.Count}";
        private int AliveCount { get { int n = 0; foreach (var c in candidates) if (Alive(c.target)) n++; return n; } }

        internal bool Bind(JetAssembly owner, Camera camera, TargetingCursor pointer,
            CombatHitFeedback hitFeedback, JdamSettings tuning)
        {
            aircraft = owner; view = camera; cursor = pointer; feedback = hitFeedback;
            settings = tuning ?? new JdamSettings();
            flight = owner ? owner.GetComponent<FlightController>() : null;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var effect = Shader.Find("AirCombat/SandboxEffect");
            if (!aircraft || !flight || !view || !cursor || !lit || !effect || !lit.isSupported || !effect.isSupported) return false;
            bodyMaterial = new Material(lit) { name = "JDAM01 body (runtime)" };
            bodyMaterial.SetColor("_BaseColor", new Color(.88f, .90f, .81f));
            bodyMaterial.SetFloat("_Smoothness", .12f);
            trailMaterial = new Material(effect) { name = "JDAM01 trail (runtime)" };
            warningIcon = MakeWarningIcon();
            return true;
        }

        internal void SetTrialTerrain(Terrain value) { terrain = value; }

        internal static bool Alive(DamageableTarget target)
        {
            if (!target || !target.isActiveAndEnabled || target.Domain != CombatTargetDomain.Ground) return false;
            if (target is PicketHealth picket) return picket.IsAlive;
            if (target is DepotBuildingTarget depot) return !depot.IsDestroyed;
            if (target is BuildingDestructionTrial building) return !building.IsDestroyed;
            return false;
        }

        internal bool Register(DamageableTarget target)
        {
            if (!Alive(target)) return false;
            var box = target.GetComponent<BoxCollider>();
            if (!box || !box.enabled) return false;
            candidates.Add(new Candidate { target = target, box = box });
            return true;
        }

        private bool InRange(Candidate c)
        {
            if (c == null || !Alive(c.target) || !c.box || !c.box.enabled) return false;
            Vector3 delta = c.box.bounds.center - aircraft.transform.position; delta.y = 0f;
            return delta.sqrMagnitude <= Mathf.Max(1f, settings.range) * Mathf.Max(1f, settings.range);
        }

        private bool TryBounds(Candidate c, out Rect bounds)
        {
            bounds = default;
            if (c == null || !Alive(c.target) || !c.box || !c.box.enabled || !view) return false;
            Bounds b = c.box.bounds;
            Vector3 center = view.WorldToScreenPoint(b.center);
            if (center.z <= view.nearClipPlane || center.z >= view.farClipPlane || !view.pixelRect.Contains(new Vector2(center.x, center.y))) return false;
            float x0 = float.PositiveInfinity, y0 = float.PositiveInfinity, x1 = float.NegativeInfinity, y1 = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = view.WorldToScreenPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                if (p.z <= view.nearClipPlane) continue;
                x0 = Mathf.Min(x0,p.x); x1 = Mathf.Max(x1,p.x);
                y0 = Mathf.Min(y0,p.y); y1 = Mathf.Max(y1,p.y);
            }
            if (float.IsInfinity(x0)) return false;
            bounds = Rect.MinMaxRect(x0,y0,x1,y1); return true;
        }

        private Rect PickArea(Rect r)
        {
            float s = Mathf.Clamp(view.pixelHeight / 720f, .75f, 3f);
            Vector2 size = new Vector2(Mathf.Max(r.width, 24f*s) + 12f*s, Mathf.Max(r.height, 24f*s) + 12f*s);
            return new Rect(r.center - size*.5f, size);
        }

        private Candidate Pick()
        {
            outOfRange = false;
            if (!cursor || !cursor.HasPointer) return null;
            Vector2 p = cursor.Position;
            if (InRange(selected) && TryBounds(selected, out Rect old) && PickArea(old).Contains(p)) return selected;
            Candidate best = null; float d = float.PositiveInfinity;
            foreach (var c in candidates)
            {
                if (!TryBounds(c, out Rect b) || !PickArea(b).Contains(p)) continue;
                if (!InRange(c)) { outOfRange = true; continue; }
                float dist = (b.center - p).sqrMagnitude;
                if (dist >= d) continue;
                d = dist; best = c;
            }
            if (best != null) outOfRange = false;
            return best;
        }

        public void TickTrigger(bool held, float now)
        {
            equipped = true;
            if (settings == null || !Application.isFocused) { ResetLock(); heldLast = true; return; }
            if (now < readyAt) { ResetLock(); heldLast = held; return; }
            if (!InRange(selected)) ResetLock(); // grace cannot extend the weapon range
            Candidate hover = Pick();
            if (hover != null)
            {
                if (selected != hover) { ResetLock(); selected = hover; }
                aiming = true; lostTime = 0f;
                progress = Mathf.Min(1f, progress + Time.deltaTime / Mathf.Max(.01f, settings.acquireSeconds));
            }
            else if (selected != null)
            {
                aiming = false; lostTime += Time.deltaTime;
                if (lostTime >= (Locked ? settings.lockedGraceSeconds : settings.partialGraceSeconds)) ResetLock();
            }
            UpdateLaunchPreview(now);
            // As with AAM, require a fresh RMB press; offscreen grace preserves lock but cannot release offscreen.
            if (held && !heldLast && Locked && InRange(selected) && TryBounds(selected, out _)) Fire(now);
            heldLast = held;
        }

        private bool TryReleasePose(out Vector3 start, out Vector3 direction)
        {
            var root = aircraft.transform;
            direction = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            start = root.position + direction * 3f + Vector3.down * 1.2f;
            return direction.sqrMagnitude >= .001f;
        }

        private void UpdateLaunchPreview(float now)
        {
            if (!Locked) { predictedMiss = false; nextPreviewAt = 0f; return; }
            if (now < nextPreviewAt) return;
            nextPreviewAt = now + PreviewInterval;
            bool miss = !TryReleasePose(out Vector3 start, out Vector3 direction) ||
                !JdamProjectile.PredictTargetContact(start, direction, flight.CurrentSpeed, selected.box, settings);
            if (miss && !predictedMiss) warningSince = now;
            predictedMiss = miss;
        }

        private void Fire(float now)
        {
            if (!TryReleasePose(out Vector3 start, out Vector3 direction)) return;
            Vector3 point = selected.box.bounds.center;
            live.Add(JdamProjectile.Create(transform, start, direction, flight.CurrentSpeed, point, terrain, settings,
                bodyMaterial, trailMaterial, feedback));
            shots++; readyAt = now + Mathf.Max(.1f, settings.cooldown);
            releasedUntil = now + .45f; ResetLock();
        }

        internal void TickProjectiles(float dt)
        {
            if (dt <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var shot = live[i];
                if (shot && shot.Step(dt)) continue;
                if (shot)
                {
                    if (shot.AcceptedHit) hits++;
                    shot.gameObject.SetActive(false); Destroy(shot.gameObject);
                }
                live.RemoveAt(i);
            }
        }

        private void ResetLock()
        {
            selected = null; progress = lostTime = 0f; aiming = outOfRange = false;
            predictedMiss = false; nextPreviewAt = warningSince = 0f;
        }
        public void CeaseFire(float now) { equipped = false; heldLast = true; ResetLock(); releasedUntil = 0f; }
        internal void CancelProjectiles()
        {
            foreach (var shot in live) if (shot) { shot.gameObject.SetActive(false); Destroy(shot.gameObject); }
            live.Clear();
        }
        internal void ResetTrial()
        {
            CeaseFire(Time.time); CancelProjectiles(); candidates.Clear(); readyAt = 0f; shots = hits = 0;
        }
        private void OnDisable() { CeaseFire(Time.time); CancelProjectiles(); }
        private void OnApplicationFocus(bool focused) { if (!focused) CeaseFire(Time.time); }
        private void OnDestroy()
        {
            CancelProjectiles();
            if (bodyMaterial) Destroy(bodyMaterial);
            if (trailMaterial) Destroy(trailMaterial);
            if (warningIcon) Destroy(warningIcon);
        }

        private void OnGUI()
        {
            if (!equipped || !view || !Application.isFocused || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            Rect pixels = view.pixelRect;
            float s = Mathf.Clamp(pixels.height / 720f, .75f, 3f);
            if (label == null) label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.fontSize = Mathf.RoundToInt(13f*s);
            Color tint = Locked ? new Color(1f,.35f,.25f) : new Color(1f,.78f,.35f);
            Color old = GUI.color; int depth = GUI.depth; GUI.depth = -20;
            GUI.BeginGroup(new Rect(pixels.xMin, Screen.height - pixels.yMax, pixels.width, pixels.height));
            if (TryBounds(selected, out Rect b))
            {
                float pad = 5f*s;
                var box = new Rect(b.xMin-pixels.xMin-pad, pixels.yMax-b.yMax-pad, b.width+2f*pad,b.height+2f*pad);
                float arm = Mathf.Min(12f*s, Mathf.Min(box.width,box.height)*.4f), w = 2f*s;
                for (int x=0;x<2;x++) for (int y=0;y<2;y++)
                {
                    float xx = x==0 ? box.xMin : box.xMax-w, yy = y==0 ? box.yMin : box.yMax-w;
                    Paint(new Rect(x==0 ? xx : xx+w-arm,yy,arm,w),tint);
                    Paint(new Rect(xx,y==0 ? yy : yy+w-arm,w,arm),tint);
                }
                Paint(new Rect(box.x,box.yMax+4f*s,box.width,3f*s),new Color(.06f,.08f,.09f,.9f));
                Paint(new Rect(box.x,box.yMax+4f*s,box.width*progress,3f*s),tint);
                DrawLabel(new Rect(box.center.x-80f*s,box.yMin-22f*s,160f*s,20f*s),Locked ? "LOCKED / RMB" : aiming ? "LOCKING" : "HOLD",tint);
                if (Locked && predictedMiss && warningIcon && Mathf.Repeat(Time.time - warningSince, .5f) < .35f)
                {
                    float size = 27f*s;
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(box.center.x-size*.5f, box.center.y-size*.5f, size, size), warningIcon);
                }
            }
            string status = Time.time < releasedUntil ? "JDAM AWAY" : AmmoRemaining == 0 ? null : outOfRange ? "OUT OF RANGE" : null;
            if (status != null) DrawLabel(new Rect(pixels.width*.5f-140f*s,pixels.height-76f*s,280f*s,22f*s),status,tint);
            GUI.EndGroup(); GUI.color = old; GUI.depth = depth;
        }
        // One small runtime icon, independent of fonts, scaled with the existing HUD.
        private static Texture2D MakeWarningIcon()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "JDAM bad approach warning", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size*size];
            var dark = new Color32(38, 12, 12, 255);
            var red = new Color32(242, 48, 39, 255);
            var white = new Color32(255, 247, 232, 255);
            for (int y=0; y<size; y++) for (int x=0; x<size; x++)
            {
                float dx = Mathf.Abs(x+.5f-size*.5f), yy = y+.5f;
                float halfWidth = (60f-yy)*.54f;
                if (yy < 4f || yy > 60f || dx > halfWidth) continue;
                bool outline = yy < 8f || dx > halfWidth-4f;
                bool mark = dx < 3.3f && ((yy >= 24f && yy <= 43f) || (yy >= 13f && yy <= 19f));
                pixels[y*size+x] = outline ? dark : mark ? white : red;
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return texture;
        }

        private void DrawLabel(Rect r, string text, Color color)
        {
            GUI.color = Color.white; label.normal.textColor = new Color(.04f,.05f,.06f,.95f);
            GUI.Label(new Rect(r.x+1f,r.y+1f,r.width,r.height),text,label);
            label.normal.textColor = color; GUI.Label(r,text,label);
        }
        private static void Paint(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r,Texture2D.whiteTexture); }
    }
}
