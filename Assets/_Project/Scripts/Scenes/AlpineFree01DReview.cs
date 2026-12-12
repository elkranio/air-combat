using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Only the independent D scene uses this encounter. Original flight motor,
    // fixed camera, actual terrain sections and warning pipeline are retained.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(95)]
    public sealed class AlpineFree01DReview : MonoBehaviour, IFlightSessionEncounter
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AlpineFree01DSandbox.unity";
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
        string viewName = "S / initial approach";
        public string DebugStatus => crashed ? "Terrain collision / R reset" : "Adaptive slopes";
        bool IsStudy => Application.isPlaying && gameObject.scene.path == ScenePath;
        bool Paused => MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview);
        public void Configure(Transform player, ArcadeCameraFollow camera, RadarTerrainObstacle obstacle,
            MeshFilter meshFilter, Vector2[] outline, Vector2[] triangles, Vector2[] debugEdges, Color32[] colors)
        {
            aircraft=player; follow=camera; rock=obstacle; filter=meshFilter;
            bakedMesh=filter.sharedMesh; bakedMatrix=filter.transform.localToWorldMatrix;
            edges=outline; fill=triangles; diagnosticEdges=debugEdges; diagnosticColors=colors;
        }
        public bool HasSavedSection(RadarTerrainObstacle obstacle, MeshFilter meshFilter)
        {
            return aircraft && follow && rock && filter && bakedMesh && rock==obstacle && filter==meshFilter &&
                filter.sharedMesh==bakedMesh && filter.transform.localToWorldMatrix.Equals(bakedMatrix) &&
                edges!=null && edges.Length>0 && edges.Length%2==0 &&
                fill!=null && fill.Length>0 && fill.Length%3==0 && diagnosticEdges!=null && diagnosticColors!=null &&
                diagnosticEdges.Length==diagnosticColors.Length*2 && diagnosticColors.Length>0;
        }
        public void Bind(JetAssembly jet, Camera camera, AircraftRadar radar, PlayerHitPoints health, float halfExtent)
        {
            if (!IsStudy) return;
            if (jet.transform != aircraft || !HasSavedSection(rock,filter))
                throw new System.InvalidOperationException("ALPINE_FREE01D: saved source/section mismatch");
            flight = jet.GetComponent<FlightController>(); boost = jet.GetComponent<Afterburner>();
            rest = flight.Visual ? flight.Visual.localRotation : Quaternion.identity;
            previous = aircraft.position;
            jet.GetComponent<PlayerWeaponTrigger>()?.ConfigureDualSlots(null);
            CombatHud hud = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CombatHud>(); if (!candidate) continue;
                if (hud) throw new System.InvalidOperationException("ALPINE_FREE01D: multiple HUD roots");
                hud = candidate;
            }
            if (!hud) throw new System.InvalidOperationException("ALPINE_FREE01D: missing HUD");
            // No cheat passed: warning remains visible during our scene-local
            // NoClip comparison, while the actual aircraft sweep is bypassed.
            TerrainCollisionWarning.Create(hud.transform, flight, camera);
        }
        public void Restart()
        {
            if (!IsStudy || !flight || !boost) return;
            crashed = false;
            if (flight.Visual) flight.Visual.localRotation = rest;
            boost.RestoreForRetry(); flight.PrepareCruiseHandover(); flight.enabled = true;
            previous = aircraft.position;
        }
        public void SetAltitude(float altitude) { if (aircraft) previous = aircraft.position; }
        void Crash(Vector3 at)
        {
            aircraft.position = at; previous = at; flight.enabled = false; boost.enabled = false; crashed = true;
        }
        bool Inside(Vector3 p)
        {
            if (Mathf.Abs(p.y-78f) >= .001f)
            {
                // The elevated F5 view is above every summit; do not invalidate
                // the cached Y78 slice just to test that visual-only view.
                if (!rock.ContainsHeight(p.y)) return false;
                rock.Slice(p.y);
            }
            var contour = Mathf.Abs(p.y-78f)<.001f ? edges : rock.Edges.ToArray();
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
            if (!IsStudy || !flight || noClip == value) return;
            noClip = value;
            if (value && crashed) Restart();
            previous = aircraft.position;
            if (!value && Inside(previous)) Crash(previous);
        }
        void RegisterSection()
        {
            if (!HasSavedSection(rock,filter) || !rock.PrimeExactSection(78f,edges,fill) ||
                !TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,edges,fill,1))
                Debug.LogError("ALPINE_FREE01D: baked section rejected; normal per-rock queries remain available. Reinstall before profiling.",this);
            else Debug.Log("ALPINE_FREE01D: exact Y78 collision/warning/radar cache loaded (no runtime bake).",this);
        }
        void LateUpdate()
        {
            if (!IsStudy || !flight || crashed || Paused || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!noClip && TerrainFlightCollision.TryHit(gameObject.scene, previous, aircraft.position, 3.5f, out var impact)) Crash(impact);
            previous = aircraft.position;
        }
#if UNITY_EDITOR
        void Start() { if (IsStudy && flight) { RegisterSection(); TerrainWarningProjectionReview.SetMode(5); } }
        public void Go(int view)
        {
            if (!IsStudy || !flight || !follow) return;
            Vector3 p; float yaw;
            switch (view)
            {
                case 1: p=new Vector3(-165,78,-560); yaw=12; viewName="S / approach"; break;
                case 2: p=new Vector3(-560,78,-32); yaw=90; viewName="W / approach"; break;
                case 3: p=new Vector3(100,78,560); yaw=180; viewName="N / approach"; break;
                case 4: p=new Vector3(560,78,14); yaw=270; viewName="E / approach"; break;
                case 5: p=new Vector3(-15,300,-25); yaw=0; viewName="Interior / elevated"; break;
                case 6: p=new Vector3(-530,78,-510); yaw=45; viewName="SW / corner"; break;
                default: return;
            }
            aircraft.SetPositionAndRotation(AlpineFree01AReview.Center+p,Quaternion.Euler(0f,yaw,0f));
            Restart(); follow.SnapToAircraft();
        }
        void Update()
        {
            if (!IsStudy || !Application.isFocused) return;
            var k=Keyboard.current; if(k==null) return;
            if(k.f1Key.wasPressedThisFrame) Go(1);
            else if(k.f2Key.wasPressedThisFrame) Go(2);
            else if(k.f3Key.wasPressedThisFrame) Go(3);
            else if(k.f4Key.wasPressedThisFrame) Go(4);
            else if(k.f5Key.wasPressedThisFrame) Go(5);
            else if(k.f6Key.wasPressedThisFrame) Go(6);
            if(k.f10Key.wasPressedThisFrame) showDiagnostic=!showDiagnostic;
            if(k.nKey.wasPressedThisFrame) SetNoClip(!noClip);
            if(k.qKey.wasPressedThisFrame)
            {
                if(Paused) MissionPause.Release(this);
                else if(Time.timeScale>0f) MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
            }
        }
        void OnDisable(){MissionPause.Release(this); if(IsStudy)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);}
        void OnDestroy()=>MissionPause.Release(this);
        void DrawDiagnostic()
        {
            var camera=follow.GetComponent<Camera>();
            if(!camera || diagnosticEdges==null || diagnosticColors==null) return;
            var old=GUI.color; var matrix=GUI.matrix;
            try
            {
                for(int i=0;i<diagnosticColors.Length;i++)
                {
                    var a=diagnosticEdges[i*2]; var b=diagnosticEdges[i*2+1];
                    var p=camera.WorldToScreenPoint(new Vector3(a.x,78.001f,a.y));
                    var q=camera.WorldToScreenPoint(new Vector3(b.x,78.001f,b.y));
                    if(p.z<=0 || q.z<=0 || Mathf.Max(p.x,q.x)<0 || Mathf.Min(p.x,q.x)>Screen.width ||
                        Mathf.Max(p.y,q.y)<0 || Mathf.Min(p.y,q.y)>Screen.height) continue;
                    Vector2 start=new Vector2(p.x,Screen.height-p.y), end=new Vector2(q.x,Screen.height-q.y), d=end-start;
                    GUI.matrix=matrix; GUI.color=diagnosticColors[i];
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,start);
                    GUI.DrawTexture(new Rect(start.x,start.y-1.5f,Mathf.Max(1f,d.magnitude),3f),Texture2D.whiteTexture);
                }
            }
            finally {GUI.matrix=matrix;GUI.color=old;}
            GUI.Box(new Rect(8,Screen.height-160,530,43),"X-RAY Y78 diagnostic (NOT gameplay warning)\nGreen >= 0.95 | Yellow >= 0.65 | Red shallow | Magenta hidden");
        }
        void OnGUI()
        {
            if(!IsStudy || Event.current.type!=EventType.Repaint)return;
            if(showDiagnostic) DrawDiagnostic();
            GUI.Box(new Rect(8,Screen.height-112,530,88),"ALPINE_FREE01D / Adaptive slopes / "+viewName+
                "\nF1-F6 views | F10 contour diagnostic\nN collision: "+(noClip?"OFF":"ON")+" | Q pause | R reset"+
                (crashed?" | HIT":"")+(Paused?" | PAUSED":""));
        }
#endif
    }
}
