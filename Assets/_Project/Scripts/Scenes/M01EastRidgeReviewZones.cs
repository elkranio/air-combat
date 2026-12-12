#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Temporary, editor-play-only world-anchored review overlay. No scene assets,
    // renderers, colliders, map entries, camera changes or terrain mutations.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1000)] // Capture Q before flight/mission input.
    public sealed class M01EastRidgeReviewZones : MonoBehaviour
    {
        const string Sandbox = "Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const float FlightY = 78f;
        const float Eps = .00001f;
        static readonly Color Ink = new Color(.52f, 1f, 1f, .95f);
        static readonly Color Outline = new Color(.025f, .05f, .07f, .88f);
        static M01EastRidgeReviewZones instance;

        sealed class Zone
        {
            public readonly string Name, Detail;
            public readonly Vector3 Center;
            public readonly float HalfX, HalfZ;
            public Zone(string name, string detail, float x, float z, float hx, float hz)
            { Name=name; Detail=detail; Center=new Vector3(x,FlightY,z); HalfX=hx; HalfZ=hz; }
        }
        readonly List<Zone> zones = new List<Zone>();
        readonly List<Rect> used = new List<Rect>();
        readonly List<Rect> frames = new List<Rect>();
        readonly List<Zone> visible = new List<Zone>();
        readonly List<Zone> fallback = new List<Zone>();
        Camera view;
        TacticalMapView map;
        GUIStyle titleStyle, detailStyle;
        bool show = false;
        bool Paused => MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isPlaying || scene.path != Sandbox || !scene.isLoaded) return;
            if (instance && instance.gameObject.scene == scene) return;
            var go = new GameObject("EAST RIDGE / temporary review zones");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            instance = go.AddComponent<M01EastRidgeReviewZones>();
        }
        public static void SetVisible(bool value)
        {
            if (instance) instance.show = value;
        }
        void OnDisable() => MissionPause.Release(this);
        void OnDestroy()
        {
            MissionPause.Release(this);
            if (instance == this) instance = null;
        }

        void Start()
        {
            var scene = gameObject.scene;
            var roots = scene.GetRootGameObjects();
            var cameraRig = roots.SelectMany(r => r.GetComponentsInChildren<ArcadeCameraFollow>())
                .FirstOrDefault(c => c.isActiveAndEnabled);
            view = cameraRig ? cameraRig.GetComponent<Camera>() : null;
            map = roots.SelectMany(r => r.GetComponentsInChildren<TacticalMapView>())
                .FirstOrDefault(m => m.isActiveAndEnabled);
            var rocks = roots.SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>())
                .Where(r => r.isActiveAndEnabled).ToArray();
            if (!view || !map) { enabled=false; return; }
            if (rocks.Length != 14 || !Enumerable.Range(12,6).All(i =>
                rocks.Count(r => r.name == "Layout_"+i && r.GetComponent<MeshFilter>() &&
                    UnityEditor.AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh) ==
                    "Assets/_Project/Art/Environment/M01EastRidgePolish01/Layout_"+i+".asset") == 1))
            {
                Debug.Log("EAST_RIDGE_REVIEW_ZONES01: old sector annotations retired on revised geometry; Q pause retained.");
                return;
            }
            // Fixed stations from the saved east ridge's validated join coordinates.
            // Flank points are resolved against the ACTUAL world-space Y78 mesh section,
            // not the old layout centerline or an estimated radar contour.
            AddFlank(rocks,17,-1220f,true,"01 / Layout 17 — east","Dotted visible on bright rock?\nRock/grass transition; approach head-on.");
            zones.Add(new Zone("02 / Join 16–15","Dotted on bend (both sides).\nNo false shelf or sudden depth jump.",1256,-644,120,75));
            AddFlank(rocks,15,-445f,false,"03 / Layout 15 — west","Reference: readable volume.\nCompare 0 / 2, turn away on boost.");
            zones.Add(new Zone("04 / Join 14–13","Accordion facets / sharp teeth.\nDoes the ridge read as one mass?",1068,151,115,75));
            AddFlank(rocks,13,365f,true,"05 / Layout 13 — east","Large bright planes vs sharp ribs.\nCheck rock/grass and danger depth.");
            AddFlank(rocks,12,730f,true,"06 / Layout 12 — east","Dotted weak or depth-occluded?\nCompare 0 / 2, diagonal approach.");
            zones.Add(new Zone("07 / Join 12–A5","Inserted-rock look / dark seam.\nCheck both sides; keep north route.",790,890,110,75));
            Debug.Log("EAST_RIDGE_REVIEW_ZONES01: " + zones.Count + "/7 review zones. Ctrl+F9 toggles all brackets and labels.");
        }

        void AddFlank(RadarTerrainObstacle[] rocks, int id, float z, bool east, string name, string detail)
        {
            var filter=rocks.Single(r=>r.name=="Layout_"+id).GetComponent<MeshFilter>();
            if (!TryFlank(filter,z,east,out float x))
            {
                Debug.LogWarning("EAST_RIDGE_REVIEW_ZONES01: no actual Y78 flank at " + name + ", Z=" + z);
                return; // no invented geometry location
            }
            zones.Add(new Zone(name,detail,x,z,52,66));
        }
        static bool TryFlank(MeshFilter filter,float z,bool east,out float x)
        {
            x=east?float.NegativeInfinity:float.PositiveInfinity;
            var mesh=filter.sharedMesh;
            if (!mesh || !mesh.isReadable) return false;
            var v=mesh.vertices; var t=mesh.triangles;
            var matrix=filter.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i++) v[i]=matrix.MultiplyPoint3x4(v[i]);
            var cuts=new Vector3[6];
            bool found=false;
            for(int i=0;i<t.Length;i+=3)
            {
                Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];
                int count=0;
                Cut(a,b,cuts,ref count); Cut(b,c,cuts,ref count); Cut(c,a,cuts,ref count);
                for(int p=0;p<count;p++) for(int q=p+1;q<count;q++)
                {
                    var u=cuts[p]; var w=cuts[q];
                    if (z<Mathf.Min(u.z,w.z)-Eps || z>Mathf.Max(u.z,w.z)+Eps) continue;
                    if(Mathf.Abs(w.z-u.z)<Eps)
                    {
                        if(Mathf.Abs(z-u.z)>Eps) continue;
                        x=east?Mathf.Max(x,u.x,w.x):Mathf.Min(x,u.x,w.x);
                    }
                    else
                    {
                        float xx=Mathf.Lerp(u.x,w.x,Mathf.Clamp01((z-u.z)/(w.z-u.z)));
                        x=east?Mathf.Max(x,xx):Mathf.Min(x,xx);
                    }
                    found=true;
                }
            }
            return found;
        }
        static void Cut(Vector3 a,Vector3 b,Vector3[] points,ref int count)
        {
            float da=a.y-FlightY, db=b.y-FlightY;
            if(Mathf.Abs(da)<Eps) points[count++]=a;
            if(Mathf.Abs(db)<Eps) points[count++]=b;
            if((da<-Eps && db>Eps)||(da>Eps && db<-Eps))
                points[count++]=Vector3.Lerp(a,b,da/(da-db));
        }

        void Update()
        {
            var k=Keyboard.current;
            if (k==null || !Application.isFocused) return;
            if (k.qKey.wasPressedThisFrame)
            {
                // Do not steal Tab/boundary pause, or resume a pause we do not own.
                if (Paused) MissionPause.Release(this);
                else if (Time.timeScale>0f) MissionPause.TryAcquire(this, MissionPause.Reason.VisualReview);
            }
            if ((k.leftCtrlKey.isPressed||k.rightCtrlKey.isPressed) && k.f9Key.wasPressedThisFrame)
                show=!show;
        }
        bool Project(Zone zone,out Rect rect)
        {
            rect=default;
            float x0=float.PositiveInfinity,y0=float.PositiveInfinity,x1=float.NegativeInfinity,y1=float.NegativeInfinity;
            for(int i=0;i<4;i++)
            {
                var p=view.WorldToScreenPoint(zone.Center+new Vector3((i&1)==0?-zone.HalfX:zone.HalfX,0,(i&2)==0?-zone.HalfZ:zone.HalfZ));
                if(p.z<=0) return false;
                float y=Screen.height-p.y;
                x0=Mathf.Min(x0,p.x); x1=Mathf.Max(x1,p.x); y0=Mathf.Min(y0,y); y1=Mathf.Max(y1,y);
            }
            // A partially visible world zone is still relevant. Clip its projected
            // frame to the view instead of rejecting it when ONE corner leaves.
            float left=Mathf.Max(8f,x0-8f), right=Mathf.Min(Screen.width-8f,x1+8f);
            float top=Mathf.Max(8f,y0-8f), bottom=Mathf.Min(Screen.height-8f,y1+8f);
            if (right-left<2f || bottom-top<2f) return false;
            rect=Rect.MinMaxRect(left,top,right,bottom);
            return true;
        }
        void OnGUI()
        {
            if ((!show && !Paused) || Event.current.type!=EventType.Repaint || !view || !view.isActiveAndEnabled || !map ||
                (Time.timeScale<=0f && !Paused) || MissionPause.IsOwnedBy(map,MissionPause.Reason.TacticalMap)) return;
            if (titleStyle==null)
            {
                titleStyle=new GUIStyle(GUI.skin.label){fontSize=14,fontStyle=FontStyle.Bold,wordWrap=false};
                titleStyle.normal.textColor=Ink;
                detailStyle=new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=false};
                detailStyle.normal.textColor=Color.white;
            }
            var old=GUI.color; var oldDepth=GUI.depth; var oldMatrix=GUI.matrix;
            GUI.depth=-100; GUI.matrix=Matrix4x4.identity;
            try
            {
                frames.Clear(); visible.Clear(); used.Clear(); fallback.Clear();
                if (show) foreach(var zone in zones) if(Project(zone,out Rect r)) { frames.Add(r); visible.Add(zone); }
                for(int i=0;i<frames.Count;i++) Brackets(frames[i]);
                for(int i=0;i<frames.Count;i++)
                    if (!Label(visible[i],frames[i])) fallback.Add(visible[i]);
                DrawFallback();
                if (Paused)
                {
                    var status = new Rect(Screen.width*.5f-100f, Screen.height-82f, 200f, 24f);
                    GUI.color=Color.white;
                    GUI.Label(status, "PAUSED / Q resume", titleStyle);
                }
            }
            finally { GUI.color=old; GUI.depth=oldDepth; GUI.matrix=oldMatrix; }
        }
        static void Fill(Rect r,Color color) { GUI.color=color; GUI.DrawTexture(r,Texture2D.whiteTexture); }
        static void Stroke(float x,float y,float w,float h)
        {
            Fill(new Rect(x-1,y-1,w+2,h+2),Outline);
            Fill(new Rect(x,y,w,h),Ink);
        }
        static void Brackets(Rect r)
        {
            float l=Mathf.Min(24f,Mathf.Min(r.width,r.height)*.45f),t=Mathf.Min(2f,l);
            Stroke(r.xMin,r.yMin,l,t); Stroke(r.xMin,r.yMin,t,l);
            Stroke(r.xMax-l,r.yMin,l,t); Stroke(r.xMax-t,r.yMin,t,l);
            Stroke(r.xMin,r.yMax-t,l,t); Stroke(r.xMin,r.yMax-l,t,l);
            Stroke(r.xMax-l,r.yMax-t,l,t); Stroke(r.xMax-t,r.yMax-l,t,l);
        }
        bool Label(Zone z,Rect r)
        {
            var title=new GUIContent(z.Name); var body=new GUIContent(z.Detail);
            float w=Mathf.Max(titleStyle.CalcSize(title).x,detailStyle.CalcSize(body).x)+18f;
            const float h=66f,gap=10f;
            // Slide each candidate along the outside edge of the zone. Clamp only
            // along the free axis, so the caption never moves into the target.
            float minX=10f, maxX=Screen.width-10f-w;
            float minY=120f, maxY=Screen.height-120f-h;
            if(maxX<minX || maxY<minY) return false;
            var choices=new List<Rect>(12);
            foreach(float y in new[]{r.center.y-h/2,r.yMin,r.yMax-h})
            {
                float yy=Mathf.Clamp(y,minY,maxY);
                choices.Add(new Rect(r.xMax+gap,yy,w,h));
                choices.Add(new Rect(r.xMin-gap-w,yy,w,h));
            }
            foreach(float x in new[]{r.center.x-w/2,r.xMin,r.xMax-w})
            {
                float xx=Mathf.Clamp(x,minX,maxX);
                choices.Add(new Rect(xx,r.yMin-h-gap,w,h));
                choices.Add(new Rect(xx,r.yMax+gap,w,h));
            }
            foreach(var b in choices)
            {
                if(b.xMin<10 || b.xMax>Screen.width-10 || b.yMin<120 || b.yMax>Screen.height-120 ||
                    frames.Any(f=>f.Overlaps(b)) || used.Any(f=>f.Overlaps(b))) continue;
                Fill(b,new Color(.025f,.055f,.07f,.80f));
                Fill(new Rect(b.x,b.y,2,b.height),Ink);
                GUI.color=Color.white;
                GUI.Label(new Rect(b.x+8,b.y+3,b.width-12,22),title,titleStyle);
                GUI.Label(new Rect(b.x+8,b.y+23,b.width-12,b.height-23),body,detailStyle);
                used.Add(b); return true;
            }
            return false;
        }
        void DrawFallback()
        {
            // Tight views may leave no legal outside caption position. Keep the
            // terrain unfilled: move the instructions to the top-center review
            // strip (text with a small shadow, no opaque panel over the rock).
            if(fallback.Count==0) return;
            float width=Mathf.Max(1f,Mathf.Min(Screen.width-24f,Screen.width*.68f));
            float x=(Screen.width-width)*.5f;
            var style=new GUIStyle(detailStyle){alignment=TextAnchor.UpperCenter,wordWrap=true};
            var shadow=new GUIStyle(style); shadow.normal.textColor=Outline;
            float y=8f;
            foreach(var zone in fallback)
            {
                var content=new GUIContent(zone.Name+" | "+zone.Detail.Replace("\n"," "));
                float h=Mathf.Max(20f,style.CalcHeight(content,width)+4f);
                GUI.color=Color.white;
                GUI.Label(new Rect(x+1,y+1,width,h),content,shadow);
                GUI.Label(new Rect(x,y,width,h),content,style);
                y+=h;
            }
        }
    }
}
#endif
