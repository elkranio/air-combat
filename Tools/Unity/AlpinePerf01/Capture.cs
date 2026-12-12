using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using AirCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Run in the open Editor via the Pipeline script runner, outside Assets.
public static class AlpinePerfCapture
{
    const string Root = "Library/TridentElite/AlpinePerf01";
    static string folder;
    static string label;
    static int firstFrame;
    static int editTicks;
    static double transitionMs;
    static bool oldProfileEditor;
    static bool oldRunInBackground;
    static readonly Stopwatch Clock = new Stopwatch();
    static readonly string[] CounterNames =
    {
        "GC Allocated In Frame", "Draw Calls Count", "SetPass Calls Count", "Triangles Count", "Vertices Count",
        "Shadow Casters Count", "Vertex Buffer Upload In Frame Bytes", "Index Buffer Upload In Frame Bytes"
    };
    static readonly FrameTiming[] Timings = new FrameTiming[1];
    static readonly string[] Routes = { "far", "near", "near-warning-off", "near-f10", "near-boost" };
    static readonly string[] OverheadRoutes = { "near", "near-sampling", "near-hud", "near-hud", "near-sampling", "near" };
    static readonly string[] FirstWarningRoutes = { "first-warning", "near-f10", "near" };
    static readonly ProfilerRecorder[] Counters = new ProfilerRecorder[CounterNames.Length];
    static readonly long[,] FrameCounters = new long[4096, CounterNames.Length];
    static readonly RouteFrame[] RouteFrames = new RouteFrame[4096];
    static readonly System.Reflection.FieldInfo F10 = typeof(AlpineFree01FReview)
        .GetField("showDiagnostic", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static string[] matrix;
    static int routeIndex, settleFrame, routeFrameCount, lastFrame, previousGc;
    static bool collecting, oldF10, isOverhead;
    static bool gpuRoute, oldGpuModule;
    static int orbitSeconds;
    static int orbitGc, orbitTriggerFrame;
    static bool orbitTimeline;
    static int oldWarning;
    static ulong timingTimestamp;
    static AlpineFree01FReview review;
    static FlightController flight;
    static ArcadeCameraFollow follow;
    static Afterburner boost;
    static IFlightInputSource oldInput;
    static System.Reflection.MethodInfo startHud, stopHud;
    static readonly StraightInput Pilot = new StraightInput();

    sealed class StraightInput : IFlightInputSource
    {
        public bool Boost;
        public float Steer;
        public FlightInput Read(float dt) => new FlightInput(Steer, boost: Boost);
    }

    struct RouteFrame
    {
        public int Frame, Collections;
        public float Ms, X, Speed;
        public bool Focused, Boost;
        public double Cpu, Main, Render, Present, Gpu;
    }

    public static string RouteMatrix(bool overhead) =>
        StartRoutes(overhead ? "overhead" : "routes",
            overhead ? OverheadRoutes : Routes.Concat(Routes.Reverse()).ToArray(), overhead);

    public static string FirstWarningAndOverlay() => StartRoutes("first-warning", FirstWarningRoutes, false);

    public static string GpuPair() =>
        StartRoutes("gpu", new[] { "far", "near", "near-warning-off" }, false, gpu: true);

    public static string Orbit(int seconds) => StartOrbit(seconds, false);

    public static string OrbitTimeline(int seconds) => StartOrbit(seconds, true);

    static string StartOrbit(int seconds, bool useTimeline)
    {
        if (seconds < 10 || seconds > 60) throw new ArgumentOutOfRangeException(nameof(seconds));
        FindFlight();
        Prepare(useTimeline ? "orbit-timeline" : "orbit", preserveRecording: useTimeline);
        ResolveHud();
        orbitSeconds = seconds;
        orbitTimeline = useTimeline;
        orbitTriggerFrame = -1;
        orbitGc = GC.CollectionCount(0);
        TerrainWarningProjectionReview.SetMode(5);
        F10.SetValue(review, false);
        Pilot.Boost = false;
        // Tangent at the north rim of a clockwise 170u circle, entirely outside the Y78 section.
        float turnRate = new SerializedObject(flight).FindProperty("turnRate").floatValue;
        Pilot.Steer = flight.CruiseSpeed * Mathf.Rad2Deg / (170f * turnRate);
        flight.SetInputSource(Pilot);
        flight.transform.SetPositionAndRotation(new Vector3(-107f, 78f, -783f), Quaternion.Euler(0, 90, 0));
        review.Restart();
        follow.SnapToAircraft();
        Application.runInBackground = true;
        startHud.Invoke(null, new object[] { useTimeline ? "orbit-timeline" : "orbit", false });
        if (useTimeline)
        {
            label = "orbit-spike";
            BeginRecording();
        }
        Clock.Restart();
        EditorApplication.playModeStateChanged += OnOrbitPlayMode;
        EditorApplication.update += SampleOrbit;
        return folder;
    }

    static void SampleOrbit()
    {
        bool valid = flight && flight.isActiveAndEnabled && Application.isFocused && !EditorApplication.isPaused;
        if (valid && Clock.Elapsed.TotalSeconds < orbitSeconds)
        {
            if (!orbitTimeline) return;
            int nowGc = GC.CollectionCount(0);
            if (orbitTriggerFrame < 0 && Clock.Elapsed.TotalSeconds > 2.0 && nowGc > orbitGc &&
                Time.unscaledDeltaTime >= .010f)
                orbitTriggerFrame = Time.frameCount;
            orbitGc = nowGc;
            if (orbitTriggerFrame < 0 || Time.frameCount < orbitTriggerFrame + 3) return;
        }
        FinishOrbit(valid);
    }

    static void OnOrbitPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) FinishOrbit(false);
    }

    static void FinishOrbit(bool valid)
    {
        EditorApplication.update -= SampleOrbit;
        EditorApplication.playModeStateChanged -= OnOrbitPlayMode;
        try
        {
            if (orbitTimeline) ProfilerDriver.enabled = false;
            string path = (string)stopHud.Invoke(null, null);
            if (orbitTimeline)
                StopAndExport($"gc_trigger_game_frame={orbitTriggerFrame}\n");
            WriteEnvironment(Path.Combine(folder, "orbit"), FormattableString.Invariant(
                $"finished={valid}\nseconds={Clock.Elapsed.TotalSeconds:F2}\nsteer={Pilot.Steer:R}\ncsv={path}\ngc_trigger_game_frame={orbitTriggerFrame}\n"));
        }
        finally
        {
            RestoreFlight();
            EditorApplication.isPlaying = false;
        }
    }

    static void FindFlight()
    {
        if (!Application.isPlaying || EditorApplication.isPaused ||
            SceneManager.GetActiveScene().path != AlpineFree01FReview.ScenePath)
            throw new InvalidOperationException("Run the saved F sandbox in unpaused Play Mode.");
        review = UnityEngine.Object.FindAnyObjectByType<AlpineFree01FReview>();
        flight = UnityEngine.Object.FindObjectsByType<FlightController>().Single();
        follow = UnityEngine.Object.FindAnyObjectByType<ArcadeCameraFollow>();
        if (!review || !follow || flight.transform.position.y != 78f)
            throw new InvalidOperationException("Expected one F review, follow camera and Y78 player.");
        boost = flight.GetComponent<Afterburner>();
        oldInput = flight.InputSource;
        oldF10 = (bool)F10.GetValue(review);
        oldWarning = TerrainWarningProjectionReview.Mode;
    }

    static void ResolveHud()
    {
        var hud = typeof(AlpineFree01FReview).Assembly.GetType("AirCombat.AlpinePerf01", true);
        startHud = hud.GetMethod("Begin");
        stopHud = hud.GetMethod("End");
    }

    static string StartRoutes(string prefix, string[] variants, bool overhead, bool gpu = false)
    {
        FindFlight();
        isOverhead = overhead;
        if (overhead) ResolveHud();
        Prepare(prefix, preserveRecording: !overhead);
        gpuRoute = gpu;
        if (gpu)
        {
            oldGpuModule = ProfilerDriver.IsAreaEnabled(ProfilerArea.GPU);
            ProfilerDriver.SetAreaEnabled(ProfilerArea.GPU, true);
        }
        for (int i = 0; i < Counters.Length; i++)
            Counters[i] = ProfilerRecorder.StartNew(i == 0 ? ProfilerCategory.Memory : ProfilerCategory.Render, CounterNames[i], 1);
        matrix = variants;
        routeIndex = 0;
        Pilot.Steer = 0;
        flight.SetInputSource(Pilot);
        Application.runInBackground = true;
        SetNextRoute();
        EditorApplication.playModeStateChanged += OnRoutePlayMode;
        EditorApplication.update += SampleRoute;
        return folder;
    }

    static void SetNextRoute()
    {
        string route = matrix[routeIndex];
        label = $"{routeIndex + 1:D2}-{route}";
        TerrainWarningProjectionReview.SetMode(route == "near-warning-off" ? 7 : 5);
        F10.SetValue(review, route == "near-f10");
        Pilot.Boost = false;
        // Settle shared rendering after exporting the previous recording.
        Place(route == "first-warning" ? -220f : -178f);
        settleFrame = Time.frameCount + 25;
        lastFrame = -1;
        routeFrameCount = 0;
        collecting = false;
        timingTimestamp = 0;
        Clock.Restart();
    }

    static void Place(float x)
    {
        var position = new Vector3(x, 78f, matrix[routeIndex] == "far" ? -1090f : -783f);
        flight.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 90, 0));
        review.Restart();
        follow.SnapToAircraft();
    }

    static void SampleRoute()
    {
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        try
        {
            if (Clock.Elapsed.TotalSeconds > 20 || EditorApplication.isPaused || !flight.isActiveAndEnabled ||
                !Application.isFocused)
                throw new InvalidOperationException("A comparison needs a focused, unpaused flight without collisions.");
            string route = matrix[routeIndex];
            if (!collecting)
            {
                if (route == "first-warning" && Time.frameCount == settleFrame - 5)
                    BeginRecording();
                if (Time.frameCount < settleFrame) return;
                collecting = true;
                Pilot.Boost = route == "near-boost";
                Place(-165f);
                previousGc = GC.CollectionCount(0);
                if (!isOverhead && !ProfilerDriver.enabled) BeginRecording();
                if (route == "near-sampling" || route == "near-hud")
                    startHud.Invoke(null, new object[] { label, route == "near-hud" });
                return;
            }
            if (!isOverhead) FrameTimingManager.CaptureFrameTimings();
            float x = flight.transform.position.x;
            if (x >= -155f)
            {
                if (routeFrameCount >= RouteFrames.Length)
                    throw new InvalidOperationException("Route sample buffer exhausted.");
                var sample = new RouteFrame
                {
                    Frame = Time.frameCount, Ms = Time.unscaledDeltaTime * 1000f,
                    X = x, Speed = flight.CurrentSpeed, Focused = Application.isFocused, Boost = boost.IsActive
                };
                int gc = GC.CollectionCount(0);
                sample.Collections = gc - previousGc;
                previousGc = gc;
                if (!isOverhead && FrameTimingManager.GetLatestTimings(1, Timings) != 0 &&
                    Timings[0].frameStartTimestamp > timingTimestamp)
                {
                    var timing = Timings[0];
                    timingTimestamp = timing.frameStartTimestamp;
                    sample.Cpu = timing.cpuFrameTime;
                    sample.Main = timing.cpuMainThreadFrameTime;
                    sample.Render = timing.cpuRenderThreadFrameTime;
                    sample.Present = timing.cpuMainThreadPresentWaitTime;
                    sample.Gpu = timing.gpuFrameTime;
                }
                for (int i = 0; i < Counters.Length; i++)
                    FrameCounters[routeFrameCount, i] = Counters[i].Valid && Counters[i].Count != 0 ? Counters[i].LastValue : -1;
                RouteFrames[routeFrameCount++] = sample;
            }
            if (x < -60f) return;
            if (route == "near-sampling" || route == "near-hud")
                stopHud.Invoke(null, null);
            if (!isOverhead) StopAndExport($"route={route}\n");
            else WriteEnvironment(Path.Combine(folder, label), $"route={route}\n");
            ExportRoute();
            if (++routeIndex < matrix.Length) SetNextRoute();
            else FinishRoutes();
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "route-error.txt"), ex.ToString());
            FinishRoutes();
        }
    }

    static void ExportRoute()
    {
        using var csv = new StreamWriter(Path.Combine(folder, label + "-route.csv"));
        csv.WriteLine("game_frame,frame_ms,x,speed,focused,boost,gc_gen0,cpu_ms,main_ms,render_ms,present_ms,gpu_ms," +
            "gc_bytes,draw_calls,setpass,triangles,vertices,shadow_casters,vertex_upload_bytes,index_upload_bytes");
        for (int frame = 0; frame < routeFrameCount; frame++)
        {
            var s = RouteFrames[frame];
            csv.Write(FormattableString.Invariant(
                $"{s.Frame},{s.Ms:F6},{s.X:F3},{s.Speed:F3},{s.Focused},{s.Boost},{s.Collections},{s.Cpu:F6},{s.Main:F6},{s.Render:F6},{s.Present:F6},{s.Gpu:F6}"));
            for (int i = 0; i < Counters.Length; i++) csv.Write("," + FrameCounters[frame, i].ToString(CultureInfo.InvariantCulture));
            csv.WriteLine();
        }
    }

    static void OnRoutePlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) FinishRoutes();
    }

    static void FinishRoutes()
    {
        EditorApplication.update -= SampleRoute;
        EditorApplication.playModeStateChanged -= OnRoutePlayMode;
        foreach (var counter in Counters)
        {
            if (counter.Valid) counter.Dispose();
        }
        try
        {
            if (isOverhead && Application.isPlaying) stopHud.Invoke(null, null);
            RestoreFlight();
        }
        finally
        {
            if (gpuRoute) ProfilerDriver.SetAreaEnabled(ProfilerArea.GPU, oldGpuModule);
            File.WriteAllText(Path.Combine(folder, "status.txt"), $"Completed {routeIndex}/{matrix.Length} passes.");
            EditorApplication.isPlaying = false;
        }
    }

    static void RestoreFlight()
    {
        if (flight) flight.SetInputSource(oldInput);
        if (review) F10.SetValue(review, oldF10);
        if (Application.isPlaying && TerrainWarningProjectionReview.Mode != oldWarning)
            TerrainWarningProjectionReview.SetMode(oldWarning);
        RestoreProfiler();
        Application.runInBackground = oldRunInBackground;
    }

    public static string Startup(string runLabel)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            SceneManager.sceneCount != 1 || scene.path != AlpineFree01FReview.ScenePath || scene.isDirty)
            throw new InvalidOperationException("Open the clean saved AlpineFree01F sandbox in idle Edit Mode.");
        if (!EditorSettings.enterPlayModeOptionsEnabled ||
            !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload) ||
            EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableSceneReload))
            throw new InvalidOperationException("CLI startup capture requires scene reload on and domain reload off.");
        Prepare("startup");
        label = "startup";
        File.WriteAllText(Path.Combine(folder, "label.txt"), runLabel);
        EditorApplication.playModeStateChanged += OnPlayMode;
        BeginRecording();
        editTicks = 0;
        EditorApplication.update += EnterAfterEditFrames;
        return folder;
    }

    static void EnterAfterEditFrames()
    {
        if (++editTicks < 6) return;
        EditorApplication.update -= EnterAfterEditFrames;
        Clock.Restart();
        EditorApplication.isPlaying = true;
    }

    static void Prepare(string prefix, bool preserveRecording = true)
    {
        if (ProfilerDriver.enabled)
            throw new InvalidOperationException("Stop the current Profiler recording first.");
        folder = Path.Combine(Root, prefix + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
        Directory.CreateDirectory(folder);
        if (preserveRecording && ProfilerDriver.firstFrameIndex >= 0 &&
            !ProfilerDriver.SaveProfile(Path.Combine(folder, "previous.data")))
            throw new IOException("Unable to preserve the currently loaded Profiler recording.");
        oldProfileEditor = ProfilerDriver.profileEditor;
        oldRunInBackground = Application.runInBackground;
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true);
        EditorWindow.GetWindow(gameViewType).Focus();
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            transitionMs = Clock.Elapsed.TotalMilliseconds;
            Application.runInBackground = true;
            firstFrame = Time.frameCount;
            EditorApplication.update += SampleStartup;
        }
        if (state == PlayModeStateChange.ExitingPlayMode) CancelStartup();
    }

    static void SampleStartup()
    {
        if (Time.frameCount - firstFrame < 65 && Clock.Elapsed.TotalSeconds < 15) return;
        try
        {
            StopAndExport(FormattableString.Invariant($"play_request_to_entered_ms={transitionMs:F2}\n"));
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, label + "-error.txt"), ex.ToString());
        }
        finally
        {
            CancelStartup();
            EditorApplication.isPlaying = false;
        }
    }

    static void CancelStartup()
    {
        EditorApplication.update -= SampleStartup;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        RestoreProfiler();
        Application.runInBackground = oldRunInBackground;
    }

    static void BeginRecording()
    {
        ProfilerDriver.ClearAllFrames();
        ProfilerDriver.profileEditor = true;
        ProfilerDriver.enabled = true;
    }

    static void RestoreProfiler()
    {
        ProfilerDriver.enabled = false;
        ProfilerDriver.profileEditor = oldProfileEditor;
    }

    static void StopAndExport(string extra = "")
    {
        ProfilerDriver.enabled = false;
        var path = Path.Combine(folder, label);
        if (!ProfilerDriver.SaveProfile(path + ".data"))
            throw new IOException("Profiler did not save " + path + ".data");
        WriteEnvironment(path, extra);
        ExportFrames(path);
    }

    static void WriteEnvironment(string path, string extra)
    {
        File.WriteAllText(path + ".txt", FormattableString.Invariant(
            $"unity={Application.unityVersion}\nresolution={Screen.width}x{Screen.height}\nquality={QualitySettings.names[QualitySettings.GetQualityLevel()]}\nvsync={QualitySettings.vSyncCount}\ntarget_fps={Application.targetFrameRate}\nfocused={Application.isFocused}\neditor_focused={InternalEditorUtility.isApplicationActive}\ngraphics={SystemInfo.graphicsDeviceType} / {SystemInfo.graphicsDeviceName}\ncpu={SystemInfo.processorType}\n") + extra);
    }

    public static void ExportLoaded(string path)
    {
        ExportFrames(Path.GetFullPath(path));
    }

    static void ExportFrames(string path)
    {
        using var frames = new StreamWriter(path + "-frames.csv");
        using var markers = new StreamWriter(path + "-markers.csv");
        frames.WriteLine("frame,frame_ms,main_thread,player_loop_ms,editor_loop_ms,editor_loop_without_player_ms,render_thread_span_ms,gc_alloc_main_bytes,gc_collect_ms");
        markers.WriteLine("frame,thread,marker,total_ms,calls,first_start_ms,scoped_gc_alloc_bytes");
        for (int frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
        {
            using var main = ProfilerDriver.GetRawFrameDataView(frame, 0);
            if (!main.valid) continue;
            var mainMarkers = new Dictionary<string, (double ms, int count, double first, long bytes)>();
            long gcBytes = 0;
            double renderSpan = 0;
            double nestedPlayer = 0;
            for (int thread = 0; ; thread++)
            {
                using var data = ProfilerDriver.GetRawFrameDataView(frame, thread);
                if (!data.valid) break;
                bool render = data.threadName.Contains("GfxDevice") || data.threadName.Contains("Render Thread");
                var totals = thread == 0 ? mainMarkers : new Dictionary<string, (double ms, int count, double first, long bytes)>();
                double start = double.MaxValue;
                double end = 0;
                int editorLastChild = -1;
                for (int sample = 0; sample < data.sampleCount; sample++)
                {
                    if (render)
                    {
                        double at = data.GetSampleStartTimeMs(sample);
                        start = Math.Min(start, at);
                        end = Math.Max(end, at + data.GetSampleTimeMs(sample));
                    }
                    string name = data.GetSampleName(sample);
                    if (thread == 0 && name == "GC.Alloc" && data.GetSampleMetadataCount(sample) > 0)
                        gcBytes += data.GetSampleMetadataAsLong(sample, 0);
                    if (!Include(name)) continue;
                    double ms = data.GetSampleTimeMs(sample);
                    double atMs = data.GetSampleStartTimeMs(sample);
                    if (thread == 0 && name == "EditorLoop")
                        editorLastChild = sample + data.GetSampleChildrenCountRecursive(sample);
                    if (thread == 0 && name == "PlayerLoop" && sample <= editorLastChild)
                        nestedPlayer += ms;
                    long bytes = -1;
                    if (thread == 0 && (name.StartsWith("AirCombat.", StringComparison.Ordinal) ||
                        name.Contains("FlightSession.Awake") || name.Contains("RadarTerrainObstacle.OnEnable")))
                    {
                        bytes = 0;
                        int lastChild = Math.Min(data.sampleCount - 1, sample + data.GetSampleChildrenCountRecursive(sample));
                        for (int child = sample + 1; child <= lastChild; child++)
                            if (data.GetSampleName(child) == "GC.Alloc" && data.GetSampleMetadataCount(child) > 0)
                                bytes += data.GetSampleMetadataAsLong(child, 0);
                    }
                    totals.TryGetValue(name, out var aggregate);
                    totals[name] = (aggregate.ms + ms, aggregate.count + 1,
                        aggregate.count == 0 ? atMs : Math.Min(aggregate.first, atMs), bytes < 0 ? -1 : aggregate.bytes + bytes);
                }
                if (render && start != double.MaxValue) renderSpan = Math.Max(renderSpan, end - start);
                foreach (var item in totals)
                    markers.WriteLine(FormattableString.Invariant(
                        $"{frame},\"{data.threadName}\",\"{item.Key.Replace("\"", "\"\"")}\",{item.Value.ms:F6},{item.Value.count},{item.Value.first:F6},{item.Value.bytes}"));
            }
            mainMarkers.TryGetValue("PlayerLoop", out var player);
            mainMarkers.TryGetValue("EditorLoop", out var editor);
            mainMarkers.TryGetValue("GC.Collect", out var gc);
            frames.WriteLine(FormattableString.Invariant(
                $"{frame},{main.frameTimeMs:F6},\"{main.threadName}\",{player.ms:F6},{editor.ms:F6},{editor.ms - nestedPlayer:F6},{renderSpan:F6},{gcBytes},{gc.ms:F6}"));
        }
    }

    static bool Include(string name) => name != null &&
        (name == "PlayerLoop" || name == "EditorLoop" || name.StartsWith("AirCombat.", StringComparison.Ordinal) ||
        name.Contains("GC.") && name != "GC.Alloc" || name.Contains("GarbageCollect") ||
        name.Contains("Awake") || name.Contains("OnEnable") || name.Contains("Start") || name.Contains("EnterPlay") ||
        name.Contains("Load") || name.Contains("Upload") || name.Contains("Shader") ||
        name.Contains("CreateGPU") || name.Contains("Gfx.") || name.Contains("Present") ||
        name.Contains("WaitFor") || name.Contains("Shadow") || name.Contains("Canvas") ||
        name.Contains("RenderPipeline") || name.Contains("DrawRenderers") || name.Contains("AlpineFree01FReview.OnGUI"));
}
