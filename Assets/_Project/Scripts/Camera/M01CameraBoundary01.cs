using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Opt-in camera experiment. No input, physics or terrain changes in Player builds.
    [DisallowMultipleComponent]
    public sealed class M01CameraBoundary01 : MonoBehaviour
    {
#if UNITY_EDITOR
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/M01CameraBoundary01Sandbox.unity";
        // Historical CORRECT01 core stations; deliberately not a collision contour.
        static readonly Vector2[] Ridge = {
            new(-275,-1620),new(-263,-1360),new(-260,-1110),new(-223,-890),
            new(-150,-720),new(-57,-540),new(26,-350),new(157,-130),new(280,70),
            new(344,315),new(475,640),new(480,845),new(560,1050),new(640,1240),
            new(735,1050),new(810,840),new(915,610),new(1000,335),new(1080,115),
            new(1165,-180),new(1240,-430),new(1240,-610),new(1360,-790),
            new(1420,-1040),new(1430,-1345),new(1425,-1620)
        };
        static readonly string[] Names = { "Original", "Lead Clamp", "Soft Boundary" };
        [SerializeField, Min(0)] float allowedBeyondCore = 28f; // screen-world units, not pixels
        [SerializeField, Min(1)] float blendBand = 25f;
        [SerializeField, Min(.01f)] float smoothTime = .15f;
        int mode;
        float correction, velocity, wanted, applied, remaining, distanceToCore;
        Vector2 previousNormal;
        bool IsStudy => Application.isPlaying && gameObject.scene.path == ScenePath;

        void Update()
        {
            if (!IsStudy || !Application.isFocused) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame) SetMode(0);
            else if (k.digit2Key.wasPressedThisFrame) SetMode(1);
            else if (k.digit3Key.wasPressedThisFrame) SetMode(2);
        }
        public void SetMode(int value)
        {
            if (!IsStudy || value < 0 || value > 2) return;
            mode = value; ResetCorrection();
        }
        internal void ResetCorrection()
        {
            correction = velocity = wanted = applied = remaining = distanceToCore = 0f;
            previousNormal = Vector2.zero;
        }
        // Continuous nearest point on the polyline (radial normal at a join).
        static Vector2 Closest(Vector2 p)
        {
            float best = float.PositiveInfinity;
            Vector2 result = Ridge[0];
            for (int i = 0; i + 1 < Ridge.Length; i++)
            {
                Vector2 a = Ridge[i], d = Ridge[i+1]-a;
                Vector2 q = a + d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
                float dd = (p-q).sqrMagnitude;
                if (dd < best) { best = dd; result = q; }
            }
            return result;
        }
        static float SoftPositive(float x, float b)
        {
            if (x <= -b) return 0;
            if (x >= b) return x;
            return (x+b)*(x+b)/(4*b);
        }
        static float AxisBudget(float screen, float direction, float half, float margin)
        {
            // Camera translation subtracts direction from the aircraft screen point.
            float lo = -half*(1-2*margin), hi = -lo;
            if (direction > .00001f) return Mathf.Max(0,(screen-lo)/direction);
            if (direction < -.00001f) return Mathf.Max(0,(hi-screen)/-direction);
            return float.PositiveInfinity;
        }
        internal void Apply(Camera camera, Vector3 aircraft, Vector3 appliedLead, float margin)
        {
            if (!IsStudy || !camera || !camera.orthographic || !isActiveAndEnabled) return;
            Vector2 p = new(aircraft.x, aircraft.z), q = Closest(p), d = p-q;
            distanceToCore = d.magnitude;
            if (distanceToCore < .01f) { ResetCorrection(); return; }
            // Screen-space metric at flight plane Y78. The camera's world transform
            // is not the center of the visible ground rectangle for a tilted view.
            Vector3 n = new(d.x/distanceToCore,0,d.y/distanceToCore);
            Vector3 right = Vector3.ProjectOnPlane(camera.transform.right,Vector3.up);
            Vector3 up = Vector3.ProjectOnPlane(camera.transform.up,Vector3.up);
            if (right.sqrMagnitude < .01f || up.sqrMagnitude < .01f) return;
            Vector2 ns = new(Vector3.Dot(n,right)/right.sqrMagnitude,
                             Vector3.Dot(n,up)/up.sqrMagnitude);
            ns.Normalize();
            float h = camera.orthographicSize, w = h*camera.aspect;
            Vector3 v = camera.WorldToViewportPoint(new Vector3(q.x,78f,q.y));
            Vector2 cut = new((v.x-.5f)*2*w,(v.y-.5f)*2*h);
            float support = Mathf.Abs(ns.x)*w + Mathf.Abs(ns.y)*h;
            float penetration = support + Vector2.Dot(ns,cut) - allowedBeyondCore;
            // Start gently before reaching the desired boundary. Never pull the
            // camera toward the ridge, and never push the jet out of its safe rect.
            wanted = SoftPositive(penetration,blendBand);
            remaining = Mathf.Max(0,penetration); applied = 0;
            if (mode == 0) return;
            Vector3 pv = camera.WorldToViewportPoint(aircraft);
            Vector2 screen = new((pv.x-.5f)*2*w,(pv.y-.5f)*2*h);
            float budget = Mathf.Min(AxisBudget(screen.x,ns.x,w,margin),
                                      AxisBudget(screen.y,ns.y,h,margin));
            if (mode == 1)
            {
                Vector2 lead = new(Vector3.Dot(appliedLead,camera.transform.right),
                                   Vector3.Dot(appliedLead,camera.transform.up));
                // Limit only the component of look-ahead pointing across the cut.
                budget = Mathf.Min(budget,Mathf.Max(0,-Vector2.Dot(lead,ns)));
            }
            float target = Mathf.Min(wanted,budget);
            if (Vector2.Dot(previousNormal,ns) < .5f) { correction=0; velocity=0; }
            previousNormal = ns;
            float dt = Time.deltaTime;
            if (dt > 0) correction = Mathf.SmoothDamp(correction,target,ref velocity,smoothTime,Mathf.Infinity,dt);
            // Instant safety cap, gradual recovery. A soft cap is not a hard clip.
            correction = Mathf.Clamp(correction,0,budget);
            applied = correction; remaining = Mathf.Max(0,penetration-applied);
            Vector2 shift = ns*applied;
            camera.transform.position += right*(shift.x/right.sqrMagnitude)+up*(shift.y/up.sqrMagnitude);
        }
        void OnGUI()
        {
            if (!IsStudy || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(8,Screen.height-174,450,64),
                "CAMERA_BOUNDARY01 / "+Names[mode]+"   [1 / 2 / 3]\n"+
                $"Core {distanceToCore:F0} | wanted {wanted:F0} | applied {applied:F0} | excess {remaining:F0}\n"+
                "Warning: Num 1–3 / 0 off. Aircraft visibility wins.");
        }
#endif
    }
}
