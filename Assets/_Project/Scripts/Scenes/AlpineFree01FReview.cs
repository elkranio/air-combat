using UnityEngine;
#if UNITY_EDITOR
using Unity.Profiling;
using UnityEngine.InputSystem;
using System;
using System.IO;
using System.Globalization;
#endif

namespace AirCombat
{
    // Same sweep and controls as E. All new analysis is baked; only hits are logged.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(95)]
    public sealed class AlpineFree01FReview : MonoBehaviour, IFlightSessionEncounter
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AlpineFree01FSandbox.unity";
#if UNITY_EDITOR
        static readonly ProfilerMarker BindMarker = new ProfilerMarker("AirCombat.AlpineFree01F.Bind");
        static readonly ProfilerMarker WarningSetupMarker = new ProfilerMarker("AirCombat.AlpineFree01F.WarningSetup");
        static readonly ProfilerMarker RegisterMarker = new ProfilerMarker("AirCombat.AlpineFree01F.RegisterSection");
        static readonly ProfilerMarker PrimeMarker = new ProfilerMarker("AirCombat.AlpineFree01F.PrimeObstacle");
        static readonly ProfilerMarker UnionMarker = new ProfilerMarker("AirCombat.AlpineFree01F.RegisterUnion");
        static readonly ProfilerMarker ProfileOverlayMarker = new ProfilerMarker("AirCombat.AlpineFree01F.ProfileOverlay");
#endif
        [SerializeField] Transform aircraft;
        [SerializeField] ArcadeCameraFollow follow;
        [SerializeField] RadarTerrainObstacle rock;
        [SerializeField] MeshFilter filter;
        [SerializeField] Mesh bakedMesh;
        [SerializeField] Matrix4x4 bakedMatrix;
        [SerializeField] Vector2[] edges, fill;
        [SerializeField] Vector2[] diagnosticEdges;
        [SerializeField] Color32[] diagnosticColors;
        bool showDiagnostic;
        FlightController flight;
        Afterburner boost;
        Quaternion rest;
        Vector3 previous;
        bool crashed, noClip;
        string viewName="S / initial approach";
        public string DebugStatus=>crashed?"Terrain collision / R reset":"Targeted repair";
        bool IsStudy=>Application.isPlaying&&gameObject.scene.path==ScenePath;
        bool Paused=>MissionPause.IsOwnedBy(this,MissionPause.Reason.VisualReview);
        public void Configure(Transform player,ArcadeCameraFollow camera,RadarTerrainObstacle obstacle,
            MeshFilter meshFilter,Vector2[] outline,Vector2[] triangles,Vector2[] debugEdges,Color32[] colors)
        {
            aircraft=player;follow=camera;rock=obstacle;filter=meshFilter;
            bakedMesh=filter.sharedMesh;bakedMatrix=filter.transform.localToWorldMatrix;
            edges=outline;fill=triangles;diagnosticEdges=debugEdges;diagnosticColors=colors;
        }
        public bool HasSavedSection(RadarTerrainObstacle obstacle,MeshFilter meshFilter)
        {
            return aircraft&&follow&&rock&&filter&&bakedMesh&&rock==obstacle&&filter==meshFilter&&
                filter.sharedMesh==bakedMesh&&filter.transform.localToWorldMatrix.Equals(bakedMatrix)&&
                edges!=null&&edges.Length>0&&edges.Length%2==0&&fill!=null&&fill.Length>0&&fill.Length%3==0&&
                diagnosticEdges!=null&&diagnosticColors!=null&&diagnosticEdges.Length==diagnosticColors.Length*2&&diagnosticColors.Length>0;
        }
        public void Bind(JetAssembly jet,Camera camera,AircraftRadar radar,PlayerHitPoints health,float halfExtent)
        {
            if(!IsStudy)return;
#if UNITY_EDITOR
            using var bindSample = BindMarker.Auto();
#endif
            if(jet.transform!=aircraft||!HasSavedSection(rock,filter))
                throw new System.InvalidOperationException("ALPINE_FREE01F: saved source/section mismatch");
            flight=jet.GetComponent<FlightController>();boost=jet.GetComponent<Afterburner>();
            rest=flight.Visual?flight.Visual.localRotation:Quaternion.identity;previous=aircraft.position;
            jet.GetComponent<PlayerWeaponTrigger>()?.ConfigureDualSlots(null);
            CombatHud hud=null;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate=root.GetComponent<CombatHud>();if(!candidate)continue;
                if(hud)throw new System.InvalidOperationException("ALPINE_FREE01F: multiple HUD roots");hud=candidate;
            }
            if(!hud)throw new System.InvalidOperationException("ALPINE_FREE01F: missing HUD");
#if UNITY_EDITOR
            using var warningSample = WarningSetupMarker.Auto();
#endif
            TerrainCollisionWarning.Create(hud.transform,flight,camera);
        }
        public void Restart()
        {
            if(!IsStudy||!flight||!boost)return;
            crashed=false;if(flight.Visual)flight.Visual.localRotation=rest;
            boost.RestoreForRetry();flight.PrepareCruiseHandover();flight.enabled=true;previous=aircraft.position;
        }
        public void SetAltitude(float altitude){if(aircraft)previous=aircraft.position;}
        void Crash(Vector3 at,string cause)
        {
#if UNITY_EDITOR
            LogImpact(at,previous,aircraft.position,cause);
#endif
            aircraft.position=at;previous=at;flight.enabled=false;boost.enabled=false;crashed=true;
        }
        bool Inside(Vector3 p)
        {
            if(Mathf.Abs(p.y-78f)>=.001f)
            {
                if(!rock.ContainsHeight(p.y))return false;
                rock.Slice(p.y);
            }
            var contour=Mathf.Abs(p.y-78f)<.001f?edges:rock.Edges.ToArray();
            bool inside=false;
            for(int i=0;i+1<contour.Length;i+=2)
            {
                var a=contour[i];var b=contour[i+1];
                if((a.y>p.z)!=(b.y>p.z)&&p.x<a.x+(b.x-a.x)*(p.z-a.y)/(b.y-a.y))inside=!inside;
            }
            return inside;
        }
        public void SetNoClip(bool value)
        {
            if(!IsStudy||!flight||noClip==value)return;
            noClip=value;if(value&&crashed)Restart();previous=aircraft.position;
            if(!value&&Inside(previous))Crash(previous,"noclip_off_inside");
        }
        void LateUpdate()
        {
            if(!IsStudy||!flight||crashed||Paused||MissionPause.IsTacticalMapPausedFor(gameObject.scene))return;
            if(!noClip&&TerrainFlightCollision.TryHit(gameObject.scene,previous,aircraft.position,3.5f,out var impact))Crash(impact,"sweep");
            previous=aircraft.position;
        }
#if UNITY_EDITOR
        string lastHit="";
        void RegisterSection()
        {
            using var registration = RegisterMarker.Auto();
            bool registered = false;
            if (HasSavedSection(rock, filter))
            {
                bool primed;
                using (PrimeMarker.Auto())
                    primed = rock.PrimeExactSection(78f, edges, fill);
                if (primed)
                {
                    using (UnionMarker.Auto())
                        registered = TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene, 78f, edges, fill, 1);
                }
            }
            if (!registered)
                Debug.LogError("ALPINE_FREE01F: baked section rejected; normal per-rock queries remain available. Reinstall before profiling.", this);
            else Debug.Log("ALPINE_FREE01F: exact Y78 collision/warning/radar cache loaded (no runtime bake).", this);
        }
        void Start(){if(IsStudy&&flight){RegisterSection();TerrainWarningProjectionReview.SetMode(5);}}
        void LogImpact(Vector3 at,Vector3 from,Vector3 attempted,string cause)
        {
            // Nearest Y78 diagnostic segment to reported sweep position; not a claim
            // that this is the exact hit triangle or the closest physical contact.
            var p=new Vector2(at.x,at.z);int nearest=-1;float best=float.PositiveInfinity;Vector2 point=default;
            for(int i=0;i<diagnosticColors.Length;i++)
            {
                var a=diagnosticEdges[i*2];var d=diagnosticEdges[i*2+1]-a;
                float t=d.sqrMagnitude>1e-10f?Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude):0f;
                var q=a+d*t;float ds=(p-q).sqrMagnitude;
                if(ds<best){best=ds;nearest=i;point=q;}
            }
            var local=filter.transform.InverseTransformPoint(at);
            var color=nearest>=0?diagnosticColors[nearest]:new Color32(0,0,0,0);
            string grade=color.b>200?"hidden_or_unmeasured":color.r>200?(color.g>150?"yellow":"red"):color.g>150?"green":"unknown";
            float yaw=aircraft.eulerAngles.y;
            lastHit=string.Format(CultureInfo.InvariantCulture,"HIT local ({0:F1}, {1:F1}) yaw {2:F1} | {3} #{4}",local.x,local.z,yaw,grade,nearest);
            Debug.Log("ALPINE_FREE01F "+lastHit+string.Format(CultureInfo.InvariantCulture,
                " | world ({0:F2},{1:F2},{2:F2}) | nearest Y78 distance {3:F2}u | {4}",at.x,at.y,at.z,Mathf.Sqrt(best),cause),this);
            try
            {
                const string dir="Library/TridentElite/AlpineFree01F";
                Directory.CreateDirectory(dir);string path=dir+"/impacts.csv";
                if(!File.Exists(path))File.WriteAllText(path,"utc,frame,view,cause,world_x,world_y,world_z,local_x,local_y,local_z,yaw,from_x,from_y,from_z,attempt_x,attempt_y,attempt_z,nearest_segment,nearest_x,nearest_z,nearest_distance,profile_grade\n");
                File.AppendAllText(path,string.Format(CultureInfo.InvariantCulture,
                    "{0:O},{1},{2},{3},{4:R},{5:R},{6:R},{7:R},{8:R},{9:R},{10:R},{11:R},{12:R},{13:R},{14:R},{15:R},{16:R},{17},{18:R},{19:R},{20:R},{21}\n",
                    DateTime.UtcNow,Time.frameCount,viewName,cause,at.x,at.y,at.z,local.x,local.y,local.z,yaw,
                    from.x,from.y,from.z,attempted.x,attempted.y,attempted.z,nearest,point.x,point.y,Mathf.Sqrt(best),grade));
            }
            catch(Exception e){Debug.LogWarning("ALPINE_FREE01F: impact CSV unavailable: "+e.Message,this);}
        }
        public void Go(int view)
        {
            if(!IsStudy||!flight||!follow)return;
            Vector3 p;float yaw;
            switch(view)
            {
                case 1:p=new Vector3(-165,78,-560);yaw=12;viewName="S / approach";break;
                case 2:p=new Vector3(-560,78,-32);yaw=90;viewName="W / approach";break;
                case 3:p=new Vector3(100,78,560);yaw=180;viewName="N / approach";break;
                case 4:p=new Vector3(560,78,14);yaw=270;viewName="E / approach";break;
                case 5:p=new Vector3(-15,300,-25);yaw=0;viewName="Interior / elevated";break;
                case 6:p=new Vector3(-530,78,-510);yaw=45;viewName="SW / corner";break;
                case 7:
                    yaw=32.7f; p=new Vector3(-359.5f,78f,178.8f)-Quaternion.Euler(0f,yaw,0f)*Vector3.forward*50f;
                    if(Inside(AlpineFree01AReview.Center+p)) { Debug.LogWarning("ALPINE_FREE01F: replay start inside terrain; approach manually."); return; }
                    viewName="Reported hit / replay";break;
                default:return;
            }
            aircraft.SetPositionAndRotation(AlpineFree01AReview.Center+p,Quaternion.Euler(0f,yaw,0f));
            Restart();follow.SnapToAircraft();
        }
        void Update()
        {
            if(!IsStudy||!Application.isFocused)return;
            var k=Keyboard.current;if(k==null)return;
            if(k.f1Key.wasPressedThisFrame)Go(1);
            else if(k.f2Key.wasPressedThisFrame)Go(2);
            else if(k.f3Key.wasPressedThisFrame)Go(3);
            else if(k.f4Key.wasPressedThisFrame)Go(4);
            else if(k.f5Key.wasPressedThisFrame)Go(5);
            else if(k.f6Key.wasPressedThisFrame)Go(6);
            else if(k.f7Key.wasPressedThisFrame)Go(7);
            if(k.f9Key.wasPressedThisFrame)AlpinePerf01.Toggle();
            if(k.f10Key.wasPressedThisFrame)showDiagnostic=!showDiagnostic;
            if(k.nKey.wasPressedThisFrame)SetNoClip(!noClip);
            if(k.qKey.wasPressedThisFrame)
            {
                if(Paused)MissionPause.Release(this);
                else if(Time.timeScale>0f)MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
            }
        }
        void OnDisable(){MissionPause.Release(this);if(IsStudy)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);}
        void OnDestroy()=>MissionPause.Release(this);
        void DrawDiagnostic()
        {
            using var sample = ProfileOverlayMarker.Auto();
            var camera=follow.GetComponent<Camera>();
            if(!camera||diagnosticEdges==null||diagnosticColors==null)return;
            var old=GUI.color;var matrix=GUI.matrix;
            try
            {
                for(int i=0;i<diagnosticColors.Length;i++)
                {
                    var a=diagnosticEdges[i*2];var b=diagnosticEdges[i*2+1];
                    var p=camera.WorldToScreenPoint(new Vector3(a.x,78f,a.y));
                    var q=camera.WorldToScreenPoint(new Vector3(b.x,78f,b.y));
                    if(p.z<=0||q.z<=0||Mathf.Max(p.x,q.x)<0||Mathf.Min(p.x,q.x)>Screen.width||
                        Mathf.Max(p.y,q.y)<0||Mathf.Min(p.y,q.y)>Screen.height)continue;
                    Vector2 start=new Vector2(p.x,Screen.height-p.y),end=new Vector2(q.x,Screen.height-q.y),d=end-start;
                    GUI.matrix=matrix;GUI.color=diagnosticColors[i];
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,start);
                    GUI.DrawTexture(new Rect(start.x,start.y-1.5f,Mathf.Max(1f,d.magnitude),3f),Texture2D.whiteTexture);
                }
            }
            finally{GUI.matrix=matrix;GUI.color=old;}
            GUI.Box(new Rect(8,Screen.height-160,630,43),"X-RAY lower profile score (NOT gameplay warning)\nGreen <=3u | Yellow 3..8u | Red >8u excess | Magenta hidden/unmeasured");
        }
        void OnGUI()
        {
            if(!IsStudy||Event.current.type!=EventType.Repaint)return;
            if(showDiagnostic)DrawDiagnostic();
            GUI.Box(new Rect(8,Screen.height-112,630,88),"ALPINE_FREE01F / Targeted repair / "+viewName+
                "\nF1-F6 views | F7 hit approach | F9 perf | F10 profile\nN collision: "+(noClip?"OFF":"ON")+" | Q pause | R reset"+
                (crashed?"\n"+lastHit:"")+(Paused?" | PAUSED":""));
        }
#endif
    }
}
