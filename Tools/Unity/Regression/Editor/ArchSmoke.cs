using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    [InitializeOnLoad]
    public static class ArchSmoke
    {
        private const string Key = "ArchSmoke";
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] Names = {
            "Mission01_FirstSortie", "Mission02_ConvoyInterdiction", "Mission03_SparrowInterception",
            "Mission04_BridgeOperation", "Mission05_Airshow", "AtlasSandbox", "CombatSandbox", "AirshowSandbox",
            "OperationsSandbox" };
        private static readonly int[] CombatModes = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
        private static int checkAfter;
        private static bool updateBusy;
        private static readonly List<string> errors = new();
        private static int index = -1;
        private static int combatIndex = -1;

        static ArchSmoke()
        {
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += Advance;
            Application.logMessageReceived += RecordRuntimeException;
        }

        public static void Run()
        {
            RegressionWorkspace.RequireOutputDirectory();
            SessionState.SetString(Key, DateTime.UtcNow.AddMinutes(10).Ticks.ToString());
            SessionState.SetInt(Key + ".Index", 0); SessionState.EraseString(Key + ".Errors");
            SessionState.SetInt(Key + ".Combat", -1);
            OpenCase(0, -1);
        }

        internal static void RunAudits()
        {
            string output = RegressionWorkspace.RequireOutputDirectory();
            CallAudit(typeof(AssetDependencyAudit), "Audit");
            CallAudit(typeof(AssetDependencyAudit), "AuditSceneReachability");
            string project = System.IO.Path.GetDirectoryName(Application.dataPath);
            foreach (string report in new[] { "AirCombat-asset-audit.txt", "AirCombat-scene-reachability.txt" })
            {
                string path = System.IO.Path.Combine(project, "Temp", report);
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, report), bytes);
                using var sha = System.Security.Cryptography.SHA256.Create();
                Debug.Log($"ARCH editor {report} {bytes.Length} {BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "")}");
            }
            foreach (string mission in Names.Take(5))
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Missions/" + mission + ".unity");
                CallAudit(typeof(SharedMissionAudit), "Audit");
            }
            Debug.Log("ARCH EDITOR AUDITS PASS.");
        }

        public static void BuildWindows()
        {
            var directory = System.IO.Path.Combine(RegressionWorkspace.RequireOutputDirectory(), "Player");
            System.IO.Directory.CreateDirectory(directory);
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var build = BuildPipeline.BuildPlayer(scenes, directory + "/Trident.exe",
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            var summary = build.summary;
            Debug.Log($"ARCH build {summary.result}: {scenes.Length} enabled scenes, errors={summary.totalErrors}, warnings={summary.totalWarnings}, size={summary.totalSize}.");
            if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Windows player build failed.");
        }

        private static void CallAudit(Type type, string name) =>
            type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

        private static void OpenCase(int next, int mode)
        {
            if (next >= Names.Length)
            {
                Debug.Log("ARCH ALL " + (errors.Count == 0 ? "PASS" : string.Join(" / ", errors)));
                SessionState.EraseString(Key);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
                return;
            }
            SessionState.SetInt(Key + ".Index", next);
            SessionState.SetInt(Key + ".Combat", mode);
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + (Names[next].StartsWith("Mission", StringComparison.Ordinal) ? "Missions/" : "Sandboxes/") + Names[next] + ".unity");
            var map = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TacticalMapView>(true)).FirstOrDefault();
            if (map) Put(map, "autoBakeMap", false); // Use the committed map on the disposable project.
            if (mode >= 0)
            {
                var encounter = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatSandboxEncounter>(true)).Single();
                Put(encounter, "mode", (CombatSandboxEncounter.SandboxMode)mode);
            }
            checkAfter = 0;
            EditorApplication.EnterPlaymode();
        }

        private static void Poll()
        {
            string deadline = SessionState.GetString(Key, "");
            if (deadline.Length == 0 || updateBusy) return;
            if (DateTime.UtcNow.Ticks > long.Parse(deadline))
            {
                Debug.LogError("ARCH timeout");
                SessionState.EraseString(Key);
                EditorApplication.Exit(1);
                return;
            }
            if (!EditorApplication.isPlaying) return;
            if (checkAfter == 0)
            {
                Time.captureDeltaTime = 1f / 30f;
                checkAfter = Time.frameCount + 4;
                return;
            }
            if (Time.frameCount < checkAfter) return;
            index = SessionState.GetInt(Key + ".Index", 0);
            combatIndex = SessionState.GetInt(Key + ".Combat", -1);
            string label = Names[index] + (combatIndex >= 0 ? "/" + ((CombatSandboxEncounter.SandboxMode)combatIndex) : "");
            updateBusy = true;
            try
            {
                UnityEngine.Profiling.Profiler.BeginSample("ARCH verification");
                Verify(index);
                Debug.Log("ARCH PASS " + label);
            }
            catch (Exception ex)
            {
                string message = label + " " + (ex.InnerException ?? ex).Message;
                string recorded = SessionState.GetString(Key + ".Errors", "");
                SessionState.SetString(Key + ".Errors", recorded + message + "\n");
                Debug.LogException(ex);
            }
            finally
            {
                UnityEngine.Profiling.Profiler.EndSample();
                SessionState.SetBool(Key + ".Advance", true);
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Advance(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + ".Advance", false)) return;
            SessionState.SetBool(Key + ".Advance", false);
            index = SessionState.GetInt(Key + ".Index", 0); combatIndex = SessionState.GetInt(Key + ".Combat", -1);
            updateBusy = false;
            errors.Clear();
            errors.AddRange(SessionState.GetString(Key + ".Errors", "").Split('\n', StringSplitOptions.RemoveEmptyEntries));
            if (index == 5) OpenCase(6, CombatModes[0]);
            else if (index == 6 && combatIndex + 1 < CombatModes.Length) OpenCase(6, CombatModes[combatIndex + 1]);
            else OpenCase(index + 1, -1);
        }

        private static void RecordRuntimeException(string condition, string stack, LogType type)
        {
            if (type != LogType.Exception || updateBusy || !EditorApplication.isPlaying ||
                SessionState.GetString(Key, "").Length == 0 || !stack.Contains("AirCombat.")) return;
            int scene = SessionState.GetInt(Key + ".Index", 0);
            string recorded = SessionState.GetString(Key + ".Errors", "");
            SessionState.SetString(Key + ".Errors", recorded + Names[scene] + ": " + condition + "\n");
        }

        private static void Verify(int sceneIndex)
        {
            if (sceneIndex == 8)
            {
                ArchLifecycleProbe.Operations(Find<AirfieldOperationsTrial>());
                return;
            }
            var session = Find<FlightSession>();
            Require(session.isActiveAndEnabled, "FlightSession disabled after initialization.");
            FlightController flight = Read<FlightController>(session, "flight");
            Require(flight && Read<ArcadeCameraFollow>(session, "arcadeCamera"), "Shared player or camera did not bind.");
            var audio = flight.GetComponent<Mission01EngineAudio>();
            Require(audio != null, "Engine audio not attached.");
            var map = Object.FindObjectsByType<TacticalMapView>().SingleOrDefault();
            if (map != null)
            {
                Vector3 before = flight.transform.position;
                Call(map, "TryOpen");
                Require(Time.timeScale == 0f && AudioListener.pause && Read<bool>(map, "IsOpen"), "Tab did not acquire pause.");
                Debug.Log($"ARCH map {Names[sceneIndex]} {MapHash(Read<Canvas>(map, "canvas"))}");
                var atlas = Object.FindObjectsByType<AtlasDocking>().SingleOrDefault();
                if (atlas)
                {
                    Vector3 atlasPosition = Read<Transform>(atlas, "atlas").position;
                    Call(atlas, "LateUpdate");
                    Require(Read<Transform>(atlas, "atlas").position == atlasPosition, "Atlas advanced on Tab.");
                    var texts = ((Canvas)Get(map, "canvas")).GetComponentsInChildren<UnityEngine.UI.Text>();
                    Require(texts.Any(t => t.text.Contains("ATLAS")), "M05 map lacks Atlas annotation.");
                }
                Require(before == flight.transform.position, "Player moved while opening map.");
                Call(map, "Close");
                Require(Time.timeScale == 1f && !AudioListener.pause, "Tab release did not restore global state.");
            }

            switch (sceneIndex)
            {
                case 0:
                {
                    ArchFlightProbe.RadarTerrain(flight.gameObject.scene);
                    ArchFlightProbe.Landing();
                    var mission = Find<Mission01LaunchSequence>();
                    var gas = Deplete(flight);
                    Call(mission, "ResetToReady");
                    CheckFuel(gas);
                    CheckFuelLifecycle();
                    Require(mission.State.ToString() == "Ready", "M01 retry state.");
                    Call(mission, "StartAirborne");
                    Require(mission.State.ToString() == "Flight" && flight.enabled, "M01 production handoff.");
                    PoseResetRound(flight, () =>
                    {
                        var retries = typeof(Mission01LaunchSequence).Assembly.GetType("AirCombat.MissionRetry");
                        retries.GetMethod("MarkRequested", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { mission });
                        Call(Find<Mission01ReconEncounter>(), "Update");
                    }, expectedActive: true, sceneOnly: true);
                    break;
                }
                case 1:
                {
                    var mission = Find<Mission02RouteTrial>();
                    var gas = Deplete(flight);
                    var warden = Object.FindObjectsByType<WardenCombat>().First();
                    var escortRound = MakeRound(warden.transform, "ARCH escort round");
                    PoseResetRound(flight, mission.Restart, sceneOnly: true);
                    CheckFuel(gas);
                    Require(!escortRound.gameObject.activeSelf, "M02 escort left one of its rounds active.");
                    Require(mission.DebugStatus.Contains("M02"), "M02 status missing.");
                    ArchLifecycleProbe.ConvoyAndCargo(mission, Find<Mission02CargoEvacuation>());
                    break;
                }
                case 2:
                {
                    var mission = Find<Mission03Flight>();
                    var gas = Deplete(flight);
                    PoseResetRound(flight, mission.Restart, sceneOnly: true);
                    CheckFuel(gas);
                    Require(mission.DebugStatus.Contains("M03"), "M03 status missing.");
                    break;
                }
                case 3:
                {
                    var mission = Find<M04ShipTrial>();
                    var gas = Deplete(flight);
                    PoseResetRound(flight, () => { mission.Restart(); Call(Find<M04AirfieldLaunch>(), "RestartLaunch"); });
                    CheckFuel(gas);
                    ProbeRockets(flight, ship: true);
                    ArchLifecycleProbe.Station(mission, Find<M04AirfieldLaunch>(), Find<M04StationEvacuation>());
                    ArchJdamProbe.Run(mission, flight);
                    break;
                }
                case 4:
                    M05(flight);
                    break;
                case 5:
                    Atlas(Find<AtlasDocking>(), flight);
                    break;
                case 6:
                {
                    var trial = Find<CombatSandboxEncounter>();
                    Require(trial.isActiveAndEnabled, "Sandbox encounter disabled.");
                    string activation = TrialActorHash(trial.gameObject.scene);
                    var gas = Deplete(flight);
                    PoseResetRound(flight, trial.Restart);
                    Debug.Log($"ARCH isolation {combatIndex}: {activation} {TrialActorHash(trial.gameObject.scene)}");
                    var trigger = flight.GetComponent<PlayerWeaponTrigger>();
                    var state = Read<bool>(trial, "encounterReady");
                    Debug.Log($"ARCH sandbox {combatIndex}: {flight.transform.position:F4} {flight.transform.eulerAngles.y:F3} {flight.CurrentSpeed:F3} {gas.Charge01:F4} {gas.IsActive} {state} {trigger.PrimaryHudStatus?.HudName} {trigger.SecondaryHudStatus?.HudName}");
                    if (combatIndex == 1) ProbeRockets(flight, ship: false);
                    if (combatIndex == 0 || combatIndex == 10) ArchDamageProbe.Run(trial, combatIndex);
                    break;
                }
                case 7:
                {
                    var lab = Find<AirshowSandbox>();
                    var gas = Deplete(flight);
                    lab.Restart();
                    CheckFuel(gas);
                    Require(flight.enabled, "Airshow lab lost flight.");
                    CompareReplays(lab);
                    break;
                }
            }
        }

        private static void CompareReplays(AirshowSandbox sandbox)
        {
            string input = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath),
                "Tools/Airshow/AIRSHOW05/03-staircase/reference.json");
            var directory = System.IO.Path.Combine(Application.dataPath, "../Library/ArchReplays");
            string fast = System.IO.Path.Combine(directory, "fast.json");
            string ticked = System.IO.Path.Combine(directory, "ticked.json");
            var lab = Get(sandbox, "lab");
            sandbox.RunFast(input, fast);
            Require(Read<bool>(lab, "Holding"), "Batch replay did not hold terminal pose.");
            Call(sandbox, "BeginRun", input, ticked, null);
            Require(Read<bool>(lab, "Replaying"), "Ticked replay did not start.");
            Call(lab, "Tick", 0f);
            float[] deltas = { 1f / 30f, 1f / 144f, .08f, .021f };
            for (int j = 0; j < 2200 && Read<bool>(lab, "Replaying"); j++)
                Call(lab, "Tick", deltas[j % deltas.Length]);
            byte[] baseline = System.IO.File.ReadAllBytes(fast);
            Require(Read<bool>(lab, "Holding") && baseline.SequenceEqual(System.IO.File.ReadAllBytes(ticked)),
                "Batch and ticked lab replay differ.");
            Debug.Log("ARCH replay PASS " + BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(baseline)).Replace("-", ""));
            sandbox.Restart();
            Require(!Read<bool>(lab, "Replaying") && !Read<bool>(lab, "Holding"), "R did not release the replay clock.");
        }

        private static string TrialActorHash(Scene scene)
        {
            var states = new List<string>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name.StartsWith("IN01 / ") || root.name.StartsWith("SAM02 / ") || root.name.StartsWith("D1 / EF-01 Tiger"))
                    states.Add($"root|{root.name}|{root.activeSelf}");
                foreach (var actor in root.GetComponentsInChildren<MantisGun>(true))
                    states.Add($"Mantis|{actor.name}|{actor.gameObject.activeSelf}|{actor.gameObject.activeInHierarchy}");
                foreach (var actor in root.GetComponentsInChildren<WardenCombat>(true))
                    states.Add($"Warden|{actor.name}|{actor.gameObject.activeSelf}|{actor.gameObject.activeInHierarchy}");
                foreach (var actor in root.GetComponentsInChildren<SurfaceToAirLauncher>(true))
                    states.Add($"SAM|{actor.name}|{actor.gameObject.activeSelf}|{actor.gameObject.activeInHierarchy}");
            }
            states.Sort(StringComparer.Ordinal);
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", states)))).Replace("-", "");
        }

        private static void ProbeRockets(FlightController flight, bool ship)
        {
            Vector3 origin = new Vector3(-670f, 15f, -620f);
            var shot = new GameObject("ARCH cold launch");
            var shooter = new GameObject("ARCH cold-launch shooter");
            var health = flight.GetComponent<PlayerHitPoints>();
            var cheats = flight.GetComponent<MissionCheats>();
            if (cheats) Put(cheats, "invulnerable", false);
            health.ResetHealth();
            flight.transform.position = new Vector3(origin.x, 78f, origin.z + 185f);
            shot.transform.position = origin;
            Physics.SyncTransforms();
            var effects = new Material(Shader.Find("AirCombat/SandboxEffect"));
            var hull = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            int hits = 0;
            Action hit = () => hits++;
            Component rocket;
            if (ship)
            {
                var runtime = typeof(MantisVerticalRocket).Assembly;
                rocket = shot.AddComponent(runtime.GetType("AirCombat.ShipVerticalRocket"));
                var settings = Activator.CreateInstance(runtime.GetType("AirCombat.ShipRocketSettings"), true);
                Call(rocket, "Launch", shooter.transform, health, settings, hull, effects, hit);
            }
            else
            {
                var mantis = shot.AddComponent<MantisVerticalRocket>();
                rocket = mantis;
                mantis.Launch(shooter.transform, health, .48f, .32f, .22f, 240f, 310f, 3,
                    25f, 20f, hull, effects, hit);
            }

            var lines = shot.GetComponentsInChildren<LineRenderer>(true);
            var trail = shot.GetComponentInChildren<TrailRenderer>();
            var body = shot.transform.Find("Rocket body");
            Require(lines.Length == 5 && trail && body && body.GetComponent<MeshRenderer>().sharedMaterial == hull &&
                lines.All(l => l.sharedMaterial == effects && l.useWorldSpace && l.positionCount == 2),
                "Cold-launch presentation hierarchy differs.");
            var samples = new List<string>();
            for (int step = 0; step < 100; step++)
            {
                samples.Add($"{step} {Read<object>(rocket, "phase")} {shot.transform.position:F5} {body.rotation:F5} {body.localScale:F5} {body.gameObject.activeSelf} {trail.emitting} {trail.time:F4} {trail.startWidth:F4} {trail.endWidth:F4} {trail.startColor} {trail.endColor}");
                foreach (var line in lines)
                    samples.Add($"{line.name} {line.enabled} {line.widthMultiplier:F4} {line.numCapVertices} {line.startColor} {line.endColor} {line.GetPosition(0):F5} {line.GetPosition(1):F5}");
                if (Get(rocket, "phase").ToString() == "Puff" && Read<float>(rocket, "age") > .44f) break;
                Call(rocket, "LateUpdate");
            }
            Require(hits == 1 && Get(rocket, "phase").ToString() == "Puff", "Cold-launch probe did not exercise a live hit and puff.");
            using var sha = System.Security.Cryptography.SHA256.Create();
            string hash = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", samples)))).Replace("-", "");
            Debug.Log($"ARCH rocket {(ship ? "Ship" : "Mantis")} {hash} hits={hits} hp={health.Hp}");
            Object.Destroy(shot); Object.Destroy(shooter); Object.Destroy(effects); Object.Destroy(hull);
        }

        private static string MapHash(Canvas canvas)
        {
            var lines = new List<string>();
            foreach (var node in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                lines.Add($"{node.GetSiblingIndex()}|{node.name}|{node.anchorMin:F4}|{node.anchorMax:F4}|{node.anchoredPosition:F4}|{node.sizeDelta:F4}|{node.localEulerAngles:F4}|{node.localScale:F4}");
                var text = node.GetComponent<UnityEngine.UI.Text>();
                if (text) lines.Add($"{text.text}|{text.fontSize}|{text.fontStyle}|{text.alignment}|{text.color}");
                var texture = node.GetComponent<UnityEngine.UI.RawImage>();
                if (texture) lines.Add($"{texture.texture?.name}|{texture.uvRect}|{texture.color}");
            }
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", lines)))).Replace("-", "");
        }

        private static Afterburner Deplete(FlightController flight)
        {
            var fuel = flight.GetComponent<Afterburner>();
            var cheats = flight.GetComponent<MissionCheats>();
            if (cheats) Put(cheats, "infiniteAfterburner", false);
            fuel.enabled = true;
            fuel.TickResource(true, true, .35f);
            Require(fuel.IsActive && fuel.Charge01 < .99f, "Fuel probe did not consume charge.");
            return fuel;
        }

        private static void CheckFuel(Afterburner fuel)
        {
            Require(fuel.enabled && fuel.Charge01 == 1f && !fuel.IsActive && !fuel.IsManeuvering &&
                !Read<bool>(fuel, "wasHeld") && Read<float>(fuel, "delayRemaining") == 0f, "Retry fuel state changed.");
        }

        private static void CheckFuelLifecycle()
        {
            var fuel = new GameObject("ARCH fuel lifecycle probe").AddComponent<Afterburner>();
            MethodInfo restore = typeof(Afterburner).GetMethod("RestoreForRetry", Flags);
            void Reset()
            {
                if (restore == null) { fuel.enabled = false; fuel.enabled = true; }
                else restore.Invoke(fuel, null);
            }

            fuel.TickResource(true, false, .6f);
            fuel.TickResource(false, false, .1f);
            Reset(); CheckFuel(fuel);
            fuel.TickResource(true, true, .35f);
            fuel.enabled = false;
            Reset(); CheckFuel(fuel);
            fuel.TickResource(true, false, .6f);
            fuel.gameObject.SetActive(false);
            float charge = fuel.Charge01;
            Reset();
            Require(fuel.enabled && fuel.Charge01 == charge && charge < .99f &&
                !fuel.IsActive && !fuel.IsManeuvering, "Inactive aircraft reset before normal activation.");
            fuel.gameObject.SetActive(true);
            CheckFuel(fuel);
            Debug.Log("ARCH fuel PASS: held W/S, pending recharge, disabled component, inactive GameObject and reactivation.");
        }

        private static BallisticProjectile MakeRound(Transform owner, string name, Scene? scene = null)
        {
            var root = new GameObject(name);
            if (scene.HasValue) SceneManager.MoveGameObjectToScene(root, scene.Value);
            var round = root.AddComponent<BallisticProjectile>();
            round.BindOwner(owner);
            return round;
        }

        private static void PoseResetRound(FlightController flight, Action reset, bool expectedActive = false, bool sceneOnly = false)
        {
            var owned = MakeRound(flight.transform, "ARCH player round");
            var unrelated = MakeRound(new GameObject("ARCH unrelated owner").transform, "ARCH unrelated round");
            var externalScene = SceneManager.CreateScene("ARCH active additive rounds");
            var external = MakeRound(flight.transform, "ARCH same owner across scenes", externalScene);
            bool seesAdditive = Object.FindObjectsByType<BallisticProjectile>().Contains(external) && external.IsOwnedBy(flight.transform);
            reset();
            Require(owned.gameObject.activeSelf == expectedActive &&
                (!expectedActive || !owned.enabled) && unrelated.gameObject.activeSelf && unrelated.enabled,
                "Projectile cleanup lost owner or immediate-disable behavior.");
            Debug.Log($"ARCH rounds scope={(sceneOnly ? "scene" : "wide")} search={seesAdditive} externalActive={external.gameObject.activeSelf} externalEnabled={external.enabled}");
            Require(external.gameObject.activeSelf == (sceneOnly || !seesAdditive), "Round scene scope changed.");
        }

        private static void M05(FlightController flight)
        {
            var mission = Find<Mission05Airshow>();
            var atlas = Find<AtlasDocking>();
            object course = Get(mission, "course"), show = Get(mission, "exhibition");
            var cheats = Get(mission, "cheats");
            Require(!Read<bool>(mission, "skipAirshow") && !Read<bool>(mission, "debugShowSkipped") &&
                Read<bool>(cheats, "SkipTakeoff") && Get(mission, "phase").ToString() == "Approach" &&
                !Read<bool>(atlas, "missionCaptureEnabled") && Read<int>(course, "NextSection") == 0,
                "Saved M05 no longer starts on approach with Atlas capture disabled.");
            Debug.Log("ARCH M05 authored startup: Skip Takeoff, course unstarted, Atlas capture disabled.");
            Put(mission, "skipAirshow", true);
            mission.Restart();
            Require(Read<bool>(mission, "debugShowSkipped") && Read<bool>(course, "Complete") &&
                Read<bool>(atlas, "missionCaptureEnabled") && Read<int>(course, "NextSection") == 93, "Skip Airshow debug path changed.");
            CompleteAtlas(atlas, flight);
            mission.Restart();
            ProbeAtlasInterrupted(atlas, flight);
            mission.Restart();
            BeginAtlasProbeCapture(atlas, flight);
            Vector3 failedPosition = flight.transform.position;
            Call(mission, "Fail", failedPosition, "ARCH ASSISTED ABORT", false, false);
            atlas.enabled = false;
            Require(!Read<bool>(atlas, "ownsFlight") && Read<bool>(atlas, "missionHalted") &&
                !Read<bool>(atlas, "missionCaptureEnabled") && !flight.enabled &&
                flight.transform.position == failedPosition, "Disabling Atlas after mission failure handed flight back.");
            atlas.enabled = true;
            Debug.Log("ARCH P1 mission failure owns flight after Atlas halt.");
            var gas = Deplete(flight);
            mission.Restart(); CheckFuel(gas);
            Require(Read<bool>(mission, "debugShowSkipped") && Read<int>(atlas, "completedCycles") == 0, "M05 skip R did not reset Atlas.");
            Deplete(flight);
            Call(mission, "QuickRetry"); CheckFuel(gas);
            Require(!Read<bool>(course, "Started") && !Read<bool>(atlas, "missionCaptureEnabled") &&
                Read<int>(course, "NextSection") == 0, "F6 did not enable the normal show.");
            var starts = (Transform)Get(mission, "courseStart");
            Require(Vector3.Distance(flight.transform.position, starts.position - starts.forward * 100f) < .02f, "F6 position changed.");
            Call(flight, "SetManualDrive", true);
            for (int i = 0; i < 50 && !Read<bool>(course, "Started"); i++)
            {
                Call(flight, "StepManual", new FlightInput(0), Time.deltaTime);
                Call(mission, "LateUpdate");
            }
            Call(flight, "SetManualDrive", false);
            Require(Read<bool>(course, "Started") && Read<float>(Get(mission, "entry"), "goUntil") > Time.time,
                "F6 entry failed to trigger the normal GO.");
            Put(mission, "skipAirshow", false);
            Put(cheats, "skipTakeoff", false);
            mission.Restart();
            Call(mission, "BeginTakeoff");
            float takeoff = 0;
            while (Get(mission, "phase").ToString() == "Takeoff" && takeoff < 6f)
            {
                Call(mission, "LateUpdate");
                takeoff += Time.deltaTime;
            }
            Require(Get(mission, "phase").ToString() == "Approach" && takeoff > 4.65 && takeoff < 4.8, "M05 nominal takeoff drift.");
            Deplete(flight);
            Call(mission, "BeginQa", true); CheckFuel(gas);
            for (int j = 0; j < 80 && (Get(mission, "qaReplay") ?? Get(mission, "qaSteps")) != null; j++) Call(mission, "TickQa", .1f);
            Require(Read<int>(show, "hits") == 1 && Read<float>(course, "OutsideSeconds") == 0 && !Read<bool>(atlas, "missionCaptureEnabled"), "M05 F7 behavior changed.");
            MissAndRecover(mission, flight, course, show);
            mission.Restart();
            Call(mission, "BeginQa", false);
            for (int j = 0; j < 440 && (Get(mission, "qaReplay") ?? Get(mission, "qaSteps")) != null; j++) Call(mission, "LateUpdate", new object[0]);
            // Finish remaining fixed steps if the graph still has some queued.
            for (int j = 0; j < 450 && (Get(mission, "qaReplay") ?? Get(mission, "qaSteps")) != null; j++) Call(mission, "TickQa", .1f);
            Call(mission, "LateUpdate");
            Require(Read<int>(course, "NextSection") == 93 && Read<int>(show, "hits") == 0 &&
                Mathf.Abs(Read<float>(course, "AdjustedTime") - 40.0451f) < .002f && Read<bool>(atlas, "missionCaptureEnabled"),
                "M05 F8 result or Atlas activation changed.");
            Debug.Log($"ARCH M05 nominal takeoff={takeoff:F4}; F7 one hit; F8 score={Read<float>(course, "AdjustedTime"):F4}.");
        }

        private static void MissAndRecover(Mission05Airshow mission, FlightController flight, object course, object show)
        {
            Call(mission, "LateUpdate");
            int index = Read<int>(course, "NextSection");
            var section = (Array)((Array)Get(course, "sections")).GetValue(index);
            var active = section.GetValue(section.Length - 1);
            Vector3 gate = Read<Vector3>(active, "position");
            var yaw = Quaternion.Euler(0, Read<float>(active, "yaw"), 0);
            Vector3 f = yaw * Vector3.forward;
            Vector3 r = yaw * Vector3.right;

            void SetAndFly(Vector3 start, int count)
            {
                flight.transform.SetPositionAndRotation(start, yaw);
                Put(course, "previous", start);
                Call(flight, "SetManualDrive", true);
                for (int j = 0; j < count; j++)
                {
                    Call(flight, "StepManual", new FlightInput(0), Time.deltaTime);
                    Call(mission, "LateUpdate");
                }
                Call(flight, "SetManualDrive", false);
            }

            SetAndFly(gate - f * 3f + r * 38f, 10);
            Require(Read<int>(course, "NextSection") == index && Read<float>(course, "OutsideSeconds") > 0 &&
                Get(mission, "RecoveryNavigationTarget") != null, "Active gate did not survive the miss.");
            SetAndFly(gate - f * 22f, 1);
            Require((Vector3?)Get(mission, "RecoveryNavigationTarget") == (Vector3?)gate, "Inbound navigation did not select the active gate.");
            SetAndFly(gate - f * 4f, 4);
            float actual = Read<float>(course, "ActualTime"), outside = Read<float>(course, "OutsideSeconds");
            int hits = Read<int>(show, "hits");
            Require(Read<int>(course, "NextSection") == index + 1 && Get(mission, "RecoveryNavigationTarget") == null &&
                hits == 1 && Mathf.Abs(Mathf.Max(0, actual + 2f * outside - 2f * hits) - Read<float>(course, "AdjustedTime")) < .001f,
                "Recovery and mixed score do not match the baseline contract.");
            Debug.Log($"ARCH M05 recovery gate={index + 1} actual={actual:F4} outside={outside:F4} hits={hits} adjusted={Read<float>(course, "AdjustedTime"):F4}.");
        }

        private static void CompleteAtlas(AtlasDocking atlas, FlightController flight, int expectedCycles = 1)
        {
            Put(atlas, "resetFrame", -1);
            for (int j = 0; j < 420 && Read<int>(atlas, "completedCycles") < expectedCycles; j++)
            {
                Call(flight, "SetManualDrive", true);
                if (flight.enabled) Call(flight, "StepManual", new FlightInput(0), Time.deltaTime);
                Call(atlas, "LateUpdate");
            }
            Call(flight, "SetManualDrive", false);
            Require(Read<int>(atlas, "completedCycles") == expectedCycles && flight.enabled &&
                Mathf.Abs(flight.transform.position.y - 78f) < .05f, "Atlas did not finish and release the ordinary motor at cruise height.");
        }

        private static void Atlas(AtlasDocking atlas, FlightController flight)
        {
            var session = Find<FlightSession>();
            Call(session, "ResetFlight");
            CompleteAtlas(atlas, flight);
            var gas = Deplete(flight);
            Call(session, "ResetFlight"); CheckFuel(gas);
            CompleteAtlas(atlas, flight);
            Call(session, "ResetFlight");
            ProbeAtlasInterrupted(atlas, flight);
            Deplete(flight);
            Call(session, "ResetFlight"); CheckFuel(gas);
            var body = Read<Transform>(atlas, "atlas");
            var rear = Read<Transform>(atlas, "rearMouth");
            float speed = Read<float>(atlas, "atlasSpeed");
            var route = Get(atlas, "holding");
            float leg = Read<float>(route, "Leg"), arc = Read<float>(route, "Arc");
            CompleteAtlas(atlas, flight);
            for (int j = 0; j < 50 && Get(atlas, "phase").ToString() == "Complete"; j++)
                Call(atlas, "LateUpdate");
            Require(Get(atlas, "phase").ToString() == "Approach", "Atlas failed to reopen after handover.");
            Put(atlas, "routeDistance", leg + arc);
            Call(atlas, "ApplyRoutePose");
            Vector3 approach = rear.position - body.forward * 122f;
            approach.y = 78f;
            flight.transform.SetPositionAndRotation(approach, body.rotation);
            Put(atlas, "previousPlayer", approach);
            CompleteAtlas(atlas, flight, expectedCycles: 2);
            Debug.Log("ARCH AtlasSandbox repeat and release PASS.");
            Call(session, "ResetFlight");
            foreach (float distance in new[] { leg - 6f * speed, leg + .5f * arc })
            {
                Put(atlas, "routeDistance", distance);
                Call(atlas, "ApplyRoutePose");
                Vector3 forward = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
                Vector3 position = rear.position - forward * 90f; position.y = 78f;
                flight.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
                Put(atlas, "previousPlayer", position);
                Call(atlas, "EvaluateCapture", new Vector3(0, 0, 25f), .02f);
                Require(Read<string>(atlas, "reason").Contains("TURN") && !Read<bool>(atlas, "ownsFlight"),
                    "Atlas accepted unsafe straight or turn.");
            }
        }

        private static void BeginAtlasProbeCapture(AtlasDocking atlas, FlightController flight)
        {
            var rear = Read<Transform>(atlas, "rearMouth");
            Call(atlas, "BeginCapture", rear.localPosition - 70f*Vector3.forward, 22f*Vector3.forward, 2.8f);
            Call(atlas, "TickAssisted", .35f);
            Require(Read<bool>(atlas, "ownsFlight") && !flight.enabled && Get(atlas, "phase").ToString() == "Climb",
                "Atlas interruption fixture did not enter assisted climb.");
        }

        private static void ProbeAtlasInterrupted(AtlasDocking atlas, FlightController flight)
        {
            BeginAtlasProbeCapture(atlas, flight);
            Vector3 expected = flight.transform.position;
            expected.y = Read<float>(atlas, "cruiseAltitude");
            Quaternion heading = Read<Quaternion>(atlas, "atlasRotation");
            atlas.enabled = false;
            Require(flight.enabled && !Read<bool>(atlas, "ownsFlight") &&
                Vector3.Distance(expected, flight.transform.position)<.001f &&
                Quaternion.Angle(heading, flight.transform.rotation)<.01f &&
                Quaternion.Angle(Read<Quaternion>(atlas, "visualRest"), flight.Visual.localRotation)<.01f &&
                Mathf.Abs(flight.CruiseSpeed-flight.CurrentSpeed)<.001f &&
                !flight.GetComponent<PlayerWeaponTrigger>().enabled,
                "Atlas interruption changed cruise handback.");
            Debug.Log($"ARCH P1 disable {atlas.gameObject.scene.name}: {flight.transform.position:F3} {flight.transform.eulerAngles.y:F3} {flight.CurrentSpeed:F3}.");
            atlas.enabled = true;
        }

        private static T Find<T>() where T : Component => Object.FindObjectsByType<T>().Single();
        private static object Get(object instance, string name) =>
            instance.GetType().GetField(name, Flags)?.GetValue(instance) ?? instance.GetType().GetProperty(name, Flags)?.GetValue(instance);
        private static T Read<T>(object instance, string name) => (T)Get(instance, name);
        private static void Put(object instance, string name, object value) => instance.GetType().GetField(name, Flags).SetValue(instance, value);
        private static object Call(object instance, string name, params object[] args) =>
            (instance.GetType().GetMethod(name, Flags) ?? throw new MissingMethodException(instance.GetType().Name, name)).Invoke(instance, args);
        private static void Require(bool pass, string message) { if (!pass) throw new InvalidOperationException(message); }
    }
}
