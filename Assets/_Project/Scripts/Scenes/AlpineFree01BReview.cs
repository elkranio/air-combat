using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Only the independent B scene uses this encounter. Original flight motor,
    // fixed camera, actual terrain sections and warning pipeline are retained.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(95)]
    public sealed class AlpineFree01BReview : MonoBehaviour, IFlightSessionEncounter
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AlpineFree01BSandbox.unity";
        [SerializeField] Transform aircraft;
        [SerializeField] ArcadeCameraFollow follow;
        [SerializeField] GameObject[] variants;
        [System.Serializable] public sealed class Section { public Vector2[] edges, fill; }
        [SerializeField] Section[] sections;
        FlightController flight;
        Afterburner boost;
        Quaternion rest;
        Vector3 previous;
        bool crashed, noClip;
        int selected;
        string viewName = "S / initial approach";
        static readonly string[] Labels = { "A Original (topology fixed)", "B Moderate +20%", "C Steep +40%" };
        public string DebugStatus => crashed ? "Terrain collision / R reset" : Labels[selected];
        bool IsStudy => Application.isPlaying && gameObject.scene.path == ScenePath;
        bool Paused => MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview);
        public void Configure(Transform player, ArcadeCameraFollow camera, GameObject[] roots, Section[] baked)
        { aircraft = player; follow = camera; variants = roots; sections = baked; }
        public void Bind(JetAssembly jet, Camera camera, AircraftRadar radar, PlayerHitPoints health, float halfExtent)
        {
            if (!IsStudy || jet.transform != aircraft || !follow || variants == null || variants.Length != 3 || sections == null || sections.Length != 3) return;
            flight = jet.GetComponent<FlightController>(); boost = jet.GetComponent<Afterburner>();
            rest = flight.Visual ? flight.Visual.localRotation : Quaternion.identity;
            previous = aircraft.position;
            jet.GetComponent<PlayerWeaponTrigger>()?.ConfigureDualSlots(null);
            CombatHud hud = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CombatHud>(); if (!candidate) continue;
                if (hud) throw new System.InvalidOperationException("ALPINE_FREE01B: multiple HUD roots");
                hud = candidate;
            }
            if (!hud) throw new System.InvalidOperationException("ALPINE_FREE01B: missing HUD");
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
        // A variant switch or NoClip exit may place the aircraft inside a solid.
        // Reject that state explicitly; ordinary collision uses the shared sweep.
        bool Inside(Vector3 p)
        {
            var rock = variants[selected].GetComponent<RadarTerrainObstacle>();
            rock.Slice(p.y); bool inside = false;
            for (int i = 0; i + 1 < rock.Edges.Count; i += 2)
            {
                Vector2 a = rock.Edges[i], b = rock.Edges[i+1];
                if ((a.y > p.z) != (b.y > p.z) && p.x < a.x + (b.x-a.x)*(p.z-a.y)/(b.y-a.y)) inside = !inside;
            }
            return inside;
        }
        public void SelectVariant(int i)
        {
            if (!IsStudy || !flight || i < 0 || i > 2 || i == selected) return;
            variants[selected].SetActive(false); selected = i; variants[selected].SetActive(true);
            RegisterSection();
            previous = aircraft.position;
            if (!noClip && !crashed && Inside(previous)) Crash(previous);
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
            var section = sections[selected];
            if (!TerrainSectionUnion.RegisterSandboxBaked(gameObject.scene,78f,section.edges,section.fill,1))
                Debug.LogWarning("ALPINE_FREE01B: baked section rejected; using per-rock exact section.",this);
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
            if(!k.leftCtrlKey.isPressed && !k.rightCtrlKey.isPressed)
            {
                if(k.f7Key.wasPressedThisFrame) SelectVariant(0);
                else if(k.f8Key.wasPressedThisFrame) SelectVariant(1);
                else if(k.f9Key.wasPressedThisFrame) SelectVariant(2);
            }
            if(k.nKey.wasPressedThisFrame) SetNoClip(!noClip);
            if(k.qKey.wasPressedThisFrame)
            {
                if(Paused) MissionPause.Release(this);
                else if(Time.timeScale>0f) MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
            }
        }
        void OnDisable(){MissionPause.Release(this); if(IsStudy)TerrainSectionUnion.ClearSandboxBaked(gameObject.scene);}
        void OnDestroy()=>MissionPause.Release(this);
        void OnGUI()
        {
            if(!IsStudy || Event.current.type!=EventType.Repaint)return;
            GUI.Box(new Rect(8,Screen.height-112,530,88),"ALPINE_FREE01B / "+Labels[selected]+" / "+viewName+
                "\nF1-F6 views | F7 Original | F8 Moderate | F9 Steep\nN collision: "+(noClip?"OFF":"ON")+" | Q pause | R reset"+
                (crashed?" | HIT":"")+(Paused?" | PAUSED":""));
        }
#endif
    }
}
