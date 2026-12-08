using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AirCombat
{
    // Compact mesh-based radar. Ordinary labs remain north-up. Production
    // oblique and historical C2 cameras use the actual view axes for both
    // contacts and the jet, regardless of camera movement or fixed yaw.
    // Graphics are clipped to the disc; UI never intercepts the mouse.
    [DisallowMultipleComponent]
    public sealed class RadarHud : MaskableGraphic
    {
        private const int CircleSegments = 72;
        private const float Padding = 3f;

        [Header("Layout (pixels, screen-top-right origin)")]
        [SerializeField, Range(.08f, .3f)] private float screenHeightFraction = .15f;
        [SerializeField] private Vector2 screenInset = new Vector2(18f, 16f);
        [SerializeField, Range(.1f, 1f)] private float opacity = .82f;

        private readonly List<RadarDetection> detected = new List<RadarDetection>(16);
        private AircraftRadar radar;
        private Camera presentationCamera;
        private MissionBoundaryGuard operationBoundary;
        private System.Func<Vector3?> navigationTarget;
        internal static readonly Color BoundaryInk = new Color(1f, .56f, .30f, .92f);

        internal void BindOperationBoundary(MissionBoundaryGuard boundary)
        {
            operationBoundary = boundary;
            SetVerticesDirty();
        }

        internal void BindNavigationTarget(System.Func<Vector3?> target)
        {
            navigationTarget = target;
            SetVerticesDirty();
        }

        // Camera choice affects only presentation, never AircraftRadar samples.
        // A null camera preserves north-up for legacy combat labs.
        public void Bind(AircraftRadar sensor, Camera camera = null)
        {
            radar = sensor;
            presentationCamera = camera;
            SetVerticesDirty();
        }
        private int lastScreenHeight = -1;
        private int lastScreenWidth = -1;
        private float lastSizeFraction = -1f;
        private Vector2 lastInset = new Vector2(float.NaN, float.NaN);

        // A scene can own this HUD without altering the camera prefab or creating
        // permanent scene assets. No GraphicRaycaster: the radar never eats clicks.
        public static RadarHud Create(Transform sceneOwner, AircraftRadar sensor)
        {
            var canvasObject = new GameObject("Aircraft Radar Canvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(sceneOwner, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            var graphicObject = new GameObject("Radar", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(RadarHud));
            graphicObject.transform.SetParent(canvasObject.transform, false);
            var result = graphicObject.GetComponent<RadarHud>();
            result.raycastTarget = false;
            result.maskable = false;
            result.color = Color.white;
            result.radar = sensor;
            result.Layout();
            return result;
        }

        private void LateUpdate()
        {
            Layout();
            if (radar == null) return;
            // Neither the paused Tab snapshot nor a hidden cinematic HUD can
            // consume a first-detection cue. Use the same mission pause gate.
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene) ||
                MissionPause.IsVisualReviewPausedFor(gameObject.scene))
                radar.Sample(detected);
            else radar.SampleForHud(detected, Time.deltaTime);
            SetVerticesDirty();
        }

        private void Layout()
        {
            if (lastScreenHeight == Screen.height && lastScreenWidth == Screen.width &&
                Mathf.Approximately(lastSizeFraction, screenHeightFraction) && lastInset == screenInset)
                return;
            lastScreenHeight = Screen.height;
            lastScreenWidth = Screen.width;
            lastSizeFraction = screenHeightFraction;
            lastInset = screenInset;
            float diameter = Mathf.Clamp(Screen.height * screenHeightFraction, 112f, 166f);
            rectTransform.anchorMin = Vector2.one;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = Vector2.one;
            rectTransform.sizeDelta = new Vector2(diameter, diameter);
            rectTransform.anchoredPosition = new Vector2(-screenInset.x, -screenInset.y);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f - Padding;
            if (radius <= 0f) return;
            Vector2 center = rectTransform.rect.center;

            Disk(mesh, center, radius, new Color(.025f, .075f, .095f, .32f));
            if (radar != null)
            {
                GetDisplayAxes(out Vector2 terrainRight, out Vector2 terrainUp);
                TerrainRadarOverlay.Draw(mesh, radar, center, radius,
                    terrainRight, terrainUp, opacity * color.a);
            }
            Ring(mesh, center, radius * .5f, .8f, new Color(.47f, .75f, .77f, .20f));
            Segment(mesh, center + Vector2.left * radius * .92f,
                center + Vector2.right * radius * .92f, .8f,
                new Color(.47f, .75f, .77f, .13f));
            Segment(mesh, center + Vector2.down * radius * .92f,
                center + Vector2.up * radius * .92f, .8f,
                new Color(.47f, .75f, .77f, .13f));
            Ring(mesh, center, radius, 1.4f, new Color(.52f, .83f, .84f, .54f));

            if (radar != null)
            {
                float scale = radius / radar.Range;
                GetDisplayAxes(out Vector2 displayRight, out Vector2 displayUp);
                DrawOperationBoundary(mesh, center, radius, scale, displayRight, displayUp);
                for (int i = 0; i < detected.Count; i++)
                {
                    var contact = detected[i];
                    Vector2 at = center + RelativeOnDisplay(contact.RelativePosition, displayRight, displayUp) * scale;
                    float threatRadius = contact.ThreatRadius * scale;
                    if (contact.Kind == RadarContactType.GroundDefense && threatRadius > .1f)
                        ClippedThreatRing(mesh, at, threatRadius, center, radius);
                }
                for (int i = 0; i < detected.Count; i++)
                {
                    var contact = detected[i];
                    Vector2 offset = RelativeOnDisplay(contact.RelativePosition, displayRight, displayUp) * scale;
                    Vector2 at = center + offset;
                    if (contact.InRange && contact.DiscoveryAge >= 0f)
                        DrawDiscoveryPulse(mesh, center + Vector2.ClampMagnitude(offset, radius - 5.2f),
                            center, radius, contact.DiscoveryAge);
                    if (contact.Kind == RadarContactType.Aircraft)
                    {
                        if (!contact.InRange)
                        {
                            // A known but unscanned aircraft has bearing only. Its
                            // distance and nose direction stay undisclosed.
                            if (offset.sqrMagnitude < .0001f) continue;
                            at = center + offset.normalized * (radius - 4.5f);
                            Disk(mesh, at, 4.4f, new Color(1f, .28f, .20f, .22f));
                            Disk(mesh, at, 2.6f, new Color(1f, .38f, .25f, .98f));
                            continue;
                        }
                        // The arrow follows the aircraft's world heading in the
                        // same camera-projected axes as the player's glyph.
                        if (offset.magnitude > radius - 7f)
                            at = center + offset.normalized * (radius - 7f);
                        Vector2 nose = RelativeOnDisplay(contact.Heading, displayRight, displayUp);
                        nose = nose.sqrMagnitude > .0001f ? nose.normalized : Vector2.up;
                        Vector2 wing = new Vector2(nose.y, -nose.x);
                        Disk(mesh, at, 6f, new Color(1f, .26f, .20f, .18f));
                        Triangle(mesh, at + nose * 6f, at - nose * 4f - wing * 4.5f,
                            at - nose * 4f + wing * 4.5f,
                            new Color(1f, .34f, .26f, .98f));
                    }
                    else if (contact.Kind == RadarContactType.IncomingMissile)
                    {
                        // Inbound missile is visibly different from a ground-site dot.
                        // Keep even its glow inside the radar boundary.
                        Vector2 fromCenter = at - center;
                        if (fromCenter.magnitude > radius - 7f)
                            at = center + fromCenter.normalized * (radius - 7f);
                        Disk(mesh, at, 6.6f, new Color(1f, .67f, .18f, .18f));
                        Vector2 toward = contact.HasMissileHeading
                            ? RelativeOnDisplay(contact.Heading, displayRight, displayUp) : center - at;
                        // A vertical launch has no ground-plane direction yet.
                        if (contact.HasMissileHeading && toward.sqrMagnitude <= .0001f)
                        {
                            Disk(mesh, at, 3.2f, new Color(1f, .82f, .31f, .98f));
                            continue;
                        }
                        toward = toward.sqrMagnitude > .0001f ? toward.normalized : Vector2.up;
                        Vector2 missileRight = new Vector2(toward.y, -toward.x);
                        Triangle(mesh, at + toward * 5.1f, at - toward * 3.4f - missileRight * 4.4f,
                            at - toward * 3.4f + missileRight * 4.4f,
                            new Color(1f, .82f, .31f, .98f));
                    }
                    else if (contact.Kind == RadarContactType.MoraySubmerged)
                    {
                        if (!contact.InRange) continue;
                        if (offset.magnitude > radius - 5.2f)
                            at = center + offset.normalized * (radius - 5.2f);
                        Ring(mesh, at, 3.8f, 1.2f, new Color(.70f, .46f, .47f, .95f));
                        Disk(mesh, at, 1.3f, new Color(.63f, .42f, .44f, .72f));
                    }
                    else
                    {
                        // A coverage-only contact contributes its ring, not an off-disc dot.
                        if (!contact.InRange) continue;
                        if (offset.magnitude > radius - 5.2f)
                            at = center + offset.normalized * (radius - 5.2f);
                        Disk(mesh, at, 5.2f, new Color(1f, .22f, .15f, .20f));
                        Disk(mesh, at, 2.65f, new Color(1f, .31f, .20f, .95f));
                    }
                }
                Vector3? target = navigationTarget?.Invoke();
                if (target.HasValue)
                {
                    Vector3 delta = target.Value - radar.transform.position;
                    Vector2 offset = RelativeOnDisplay(new Vector2(delta.x, delta.z), displayRight, displayUp) * scale;
                    Vector2 at = center + Vector2.ClampMagnitude(offset, radius - 7f);
                    Vector2 a = at + Vector2.up * 5f, b = at + Vector2.right * 5f;
                    Vector2 c = at + Vector2.down * 5f, d = at + Vector2.left * 5f;
                    Disk(mesh, at, 6f, new Color(.025f, .075f, .095f, .86f));
                    Color ink = TargetMarkerHud.NavigationInk;
                    Segment(mesh, a, b, 1.6f, ink); Segment(mesh, b, c, 1.6f, ink);
                    Segment(mesh, c, d, 1.6f, ink); Segment(mesh, d, a, 1.6f, ink);
                }
            }

            // Render the aircraft icon in precisely the same axes as contacts.
            // Fixed-yaw C2 => icon rotates while map stays still; C1b rotating
            // view => icon stays roughly upper-right and world contacts rotate.
            GetDisplayAxes(out Vector2 iconRight, out Vector2 iconUp);
            Vector2 heading = radar != null
                ? RelativeOnDisplay(radar.Heading, iconRight, iconUp).normalized
                : Vector2.up;
            Vector2 right = new Vector2(heading.y, -heading.x);
            Disk(mesh, center, 5.7f, new Color(.46f, .98f, .91f, .13f));
            Triangle(mesh, center + heading * 7f, center - heading * 5f - right * 4.2f,
                center - heading * 5f + right * 4.2f, new Color(.68f, 1f, .94f, .98f));
        }

        private void GetDisplayAxes(out Vector2 right, out Vector2 up) =>
            GetDisplayAxes(presentationCamera, out right, out up);

        // Shared with TacticalMapView; keep both instruments in the same axes.
        internal static void GetDisplayAxes(Camera camera, out Vector2 right, out Vector2 up)
        {
            right = Vector2.right;
            up = Vector2.up;
            if (camera == null) return; // Other labs stay north-up.

            // Project the actual camera screen axes onto the horizontal X/Z
            // plane; normalize away pitch foreshortening for a readable 2D radar.
            // No guesswork about heading lock, smoothing or fixed yaw offset.
            Vector3 cameraRight = camera.transform.right;
            Vector3 cameraUp = camera.transform.up;
            right = new Vector2(cameraRight.x, cameraRight.z).normalized;
            up = new Vector2(cameraUp.x, cameraUp.z).normalized;
        }

        internal static Vector2 RelativeOnDisplay(Vector2 offset, Vector2 right, Vector2 up)
        {
            return new Vector2(Vector2.Dot(offset, right), Vector2.Dot(offset, up));
        }

        private void DrawOperationBoundary(VertexHelper mesh, Vector2 center, float radius,
            float scale, Vector2 right, Vector2 up)
        {
            if (operationBoundary == null) return;
            Rect bounds = operationBoundary.Bounds;
            Vector3 p = radar.transform.position;
            Vector2 origin = new Vector2(p.x, p.z);
            Vector2 Project(float x, float z) => RelativeOnDisplay(new Vector2(x, z) - origin, right, up) * scale;
            void Edge(Vector2 a, Vector2 b)
            {
                if (!ClipSegmentToDisc(ref a, ref b, radius - 2f)) return;
                Segment(mesh, center + a, center + b, 2f, BoundaryInk);
            }
            Vector2 sw = Project(bounds.xMin, bounds.yMin);
            Vector2 se = Project(bounds.xMax, bounds.yMin);
            Vector2 ne = Project(bounds.xMax, bounds.yMax);
            Vector2 nw = Project(bounds.xMin, bounds.yMax);
            Edge(sw, se); Edge(se, ne); Edge(ne, nw); Edge(nw, sw);
        }

        private void DrawDiscoveryPulse(VertexHelper mesh, Vector2 at, Vector2 radarCenter,
            float radarRadius, float age)
        {
            const float interval = .48f, duration = .38f;
            if (age >= 2f * interval + duration) return;
            int pulse = Mathf.FloorToInt(age / interval);
            if (pulse < 0 || pulse >= 3) return;
            float phase = (age - pulse * interval) / duration;
            if (phase >= 1f) return;
            // Small, warm-white accent on the existing contact, not a threat
            // radius. Exactly three expanding/fading rings, no persistent UI.
            float expansion = Mathf.Lerp(5.5f, 19f, phase);
            float alpha = .94f * (1f - phase) * (1f - phase);
            ClippedRing(mesh, at, expansion, radarCenter, radarRadius, 1.5f,
                new Color(1f, .82f, .62f, alpha));
        }

        private void ClippedThreatRing(VertexHelper mesh, Vector2 at, float threatRadius,
            Vector2 radarCenter, float radarRadius) =>
            ClippedRing(mesh, at, threatRadius, radarCenter, radarRadius, 1.35f,
                new Color(1f, .25f, .18f, .48f));

        private void ClippedRing(VertexHelper mesh, Vector2 at, float ringRadius,
            Vector2 radarCenter, float radarRadius, float width, Color tint)
        {
            Vector2 from = at + Vector2.right * ringRadius;
            for (int i = 1; i <= CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                Vector2 to = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ringRadius;
                Vector2 a = from - radarCenter, b = to - radarCenter;
                if (ClipSegmentToDisc(ref a, ref b, radarRadius - 1.5f))
                    Segment(mesh, a + radarCenter, b + radarCenter, width, tint);
                from = to;
            }
        }

        // Clips each straight ring segment to the radar disc. Zones never spill
        // into the game view outside the instrument, even near the scan boundary.
        private static bool ClipSegmentToDisc(ref Vector2 a, ref Vector2 b, float radius)
        {
            Vector2 d = b - a;
            float aa = Vector2.Dot(d, d);
            if (aa < 0.000001f) return false;
            float bb = 2f * Vector2.Dot(a, d);
            float cc = Vector2.Dot(a, a) - radius * radius;
            float discriminant = bb * bb - 4f * aa * cc;
            if (discriminant < 0f) return false;
            float root = Mathf.Sqrt(discriminant);
            float enter = (-bb - root) / (2f * aa);
            float exit = (-bb + root) / (2f * aa);
            float start = Mathf.Max(0f, enter);
            float end = Mathf.Min(1f, exit);
            if (end <= start) return false;
            Vector2 original = a;
            a = original + d * start;
            b = original + d * end;
            return true;
        }

        private void Ring(VertexHelper mesh, Vector2 at, float radius, float width, Color tint)
        {
            Vector2 from = at + Vector2.right * radius;
            for (int i = 1; i <= CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                Vector2 to = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Segment(mesh, from, to, width, tint);
                from = to;
            }
        }

        private void Disk(VertexHelper mesh, Vector2 at, float radius, Color tint)
        {
            Color32 c = Tint(tint);
            int first = mesh.currentVertCount;
            AddVertex(mesh, at, c);
            for (int i = 0; i <= CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                AddVertex(mesh, at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, c);
                if (i > 0) mesh.AddTriangle(first, first + i, first + i + 1);
            }
        }

        private void Segment(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < 0.000001f) return;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            Color32 c = Tint(tint);
            int first = mesh.currentVertCount;
            AddVertex(mesh, a - normal, c);
            AddVertex(mesh, b - normal, c);
            AddVertex(mesh, b + normal, c);
            AddVertex(mesh, a + normal, c);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int first = mesh.currentVertCount;
            Color32 vertexColor = Tint(tint);
            AddVertex(mesh, a, vertexColor);
            AddVertex(mesh, b, vertexColor);
            AddVertex(mesh, c, vertexColor);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private Color32 Tint(Color source)
        {
            source.a *= opacity * color.a;
            return source;
        }

        private static void AddVertex(VertexHelper mesh, Vector2 position, Color32 tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = tint;
            mesh.AddVert(vertex);
        }
    }
}
