#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AirCombat
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(110)]
    public sealed class AlpinePerf01 : MonoBehaviour
    {
        private const int Capacity = 16384;
        private const int HistogramBins = 10001;
        private const string Output = "Library/TridentElite/AlpinePerf01/hud";
        private const string ToggleMenu = "Air Combat/Diagnostics/ALPINE_PERF01 Toggle HUD";
        private const long Unavailable = -1;
        private static readonly ProfilerMarker SampleMarker = new ProfilerMarker("AirCombat.AlpinePerf01.Sample");
        private static readonly ProfilerMarker HudMarker = new ProfilerMarker("AirCombat.AlpinePerf01.RefreshHUD");
        private static readonly string[] MarkerNames =
        {
            "AirCombat.TerrainCollision.Sweep", "AirCombat.TerrainWarning.Query",
            "AirCombat.TerrainWarning02.ProjectSurface", "AirCombat.TerrainRadar.Draw",
            "AirCombat.AlpineFree01F.ProfileOverlay"
        };
        private static readonly string[] RenderCounters =
        {
            "Draw Calls Count", "SetPass Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count"
        };

        private struct Frame
        {
            public int Number, Collections;
            public float Ms;
            public bool Focused;
            public int WarningMode;
            public FrameTiming Timing;
            public long GcBytes, SampleTicks, HudTicks;
        }

        private readonly Frame[] frames = new Frame[Capacity];
        private readonly long[,] metrics = new long[Capacity, MarkerNames.Length + RenderCounters.Length];
        private readonly int[] histogram = new int[HistogramBins];
        private readonly FrameTiming[] timingBuffer = new FrameTiming[1];
        private readonly Recorder[] markers = new Recorder[MarkerNames.Length];
        private readonly bool[] ownedMarkers = new bool[MarkerNames.Length];
        private readonly ProfilerRecorder[] render = new ProfilerRecorder[RenderCounters.Length];
        private ProfilerRecorder gc;
        private static AlpinePerf01 active;
        private Text hud;
        private int count, skip, over16, over33, over50, previousGc;
        private float maxMs;
        private double nextRefresh;
        private ulong lastTiming;
        private bool capturing, showHud;
        private string label, started;

        [UnityEditor.MenuItem(ToggleMenu)]
        public static void Toggle()
        {
            try
            {
                if (active && active.capturing) End();
                else Begin("manual", true);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("ALPINE_PERF01: " + ex.Message);
            }
        }

        [UnityEditor.MenuItem(ToggleMenu, true)]
        private static bool CanToggle() => Application.isPlaying &&
            SceneManager.GetActiveScene().path == AlpineFree01FReview.ScenePath;

        // CLI entry for a sampling-only control pass or the ordinary F9 capture.
        public static void Begin(string runLabel, bool show)
        {
            var scene = SceneManager.GetActiveScene();
            var review = FindAnyObjectByType<AlpineFree01FReview>();
            if (!Application.isPlaying || scene.path != AlpineFree01FReview.ScenePath ||
                !review || review.gameObject.scene != scene)
                throw new InvalidOperationException("ALPINE_PERF01 requires the saved F sandbox in Play Mode.");
            var tool = review.GetComponent<AlpinePerf01>();
            if (!tool) tool = review.gameObject.AddComponent<AlpinePerf01>();
            if (tool.capturing) throw new InvalidOperationException("ALPINE_PERF01 is already recording.");
            foreach (char character in runLabel)
                if (!char.IsLetterOrDigit(character) && character != '-' && character != '_')
                    throw new ArgumentException("Use letters, digits, hyphens or underscores for the capture label.", nameof(runLabel));
            tool.StartCapture(runLabel, show);
            active = tool;
        }

        public static string End()
        {
            if (!active || !active.capturing) return null;
            var tool = active;
            tool.ReleaseRecorders();
            try
            {
                return tool.Export();
            }
            finally
            {
                tool.enabled = false;
                if (tool.hud) tool.hud.transform.parent.gameObject.SetActive(false);
                active = null;
            }
        }

        private void StartCapture(string runLabel, bool show)
        {
            enabled = true;
            label = runLabel;
            started = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            count = over16 = over33 = over50 = 0;
            maxMs = 0;
            lastTiming = 0;
            nextRefresh = 0;
            previousGc = GC.CollectionCount(0);
            skip = 2;
            Array.Clear(histogram, 0, histogram.Length);
            showHud = show;
            try
            {
                gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
                for (int i = 0; i < render.Length; i++)
                    render[i] = ProfilerRecorder.StartNew(ProfilerCategory.Render, RenderCounters[i], 1);
                ConnectMarkers();
                if (showHud) ShowHud();
                capturing = true;
            }
            catch
            {
                enabled = false;
                throw;
            }
        }

        private void ConnectMarkers()
        {
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null) continue;
                var recorder = Recorder.Get(MarkerNames[i]);
                if (!recorder.isValid) continue;
                ownedMarkers[i] = !recorder.enabled;
                if (ownedMarkers[i]) recorder.enabled = true;
                markers[i] = recorder;
            }
        }

        private void ShowHud()
        {
            if (!hud)
            {
                var panel = new GameObject("ALPINE_PERF01 HUD", typeof(RectTransform), typeof(Canvas));
                panel.transform.SetParent(transform, false);
                var canvas = panel.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                var line = new GameObject("Metrics", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                line.transform.SetParent(panel.transform, false);
                hud = line.GetComponent<Text>();
                hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                hud.fontSize = 15;
                hud.raycastTarget = false;
                hud.horizontalOverflow = HorizontalWrapMode.Overflow;
                hud.alignment = TextAnchor.UpperLeft;
                var shadow = line.AddComponent<Shadow>();
                shadow.effectDistance = new Vector2(1f, -1f);
                var rect = hud.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(12, -12);
                rect.sizeDelta = new Vector2(560, 145);
            }
            hud.transform.parent.gameObject.SetActive(true);
            hud.text = "ALPINE_PERF01  |  F9 сохранить";
        }

        private void LateUpdate()
        {
            if (!capturing || count == Capacity) return;
            if (skip > 0)
            {
                FrameTimingManager.CaptureFrameTimings();
                previousGc = GC.CollectionCount(0);
                skip--;
                return;
            }
            long start = Stopwatch.GetTimestamp();
            using (SampleMarker.Auto())
            {
                FrameTimingManager.CaptureFrameTimings();
                CollectFrame();
            }
            long sampled = Stopwatch.GetTimestamp();
            ref Frame frame = ref frames[count - 1];
            frame.SampleTicks = sampled - start;
            if (Time.realtimeSinceStartupAsDouble >= nextRefresh || count == Capacity)
            {
                using (HudMarker.Auto())
                {
                    // Projection can register its marker on the first actual warning.
                    ConnectMarkers();
                    if (showHud) RefreshHud(in frame);
                }
                nextRefresh = Time.realtimeSinceStartupAsDouble + .5;
                frame.HudTicks = Stopwatch.GetTimestamp() - sampled;
            }
        }

        private void CollectFrame()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            int nowGc = GC.CollectionCount(0);
            FrameTiming timing = default;
            if (FrameTimingManager.GetLatestTimings(1, timingBuffer) != 0 && timingBuffer[0].frameStartTimestamp > lastTiming)
            {
                timing = timingBuffer[0];
                lastTiming = timing.frameStartTimestamp;
            }
            frames[count] = new Frame
            {
                Number = Time.frameCount - 1, Ms = ms, Timing = timing, GcBytes = Last(gc),
                Collections = nowGc - previousGc, Focused = Application.isFocused,
                WarningMode = TerrainWarningProjectionReview.Mode
            };
            previousGc = nowGc;
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = markers[i];
                metrics[count, i] = marker == null ? Unavailable : marker.sampleBlockCount > 0 ? marker.elapsedNanoseconds : 0;
            }
            for (int i = 0; i < render.Length; i++) metrics[count, MarkerNames.Length + i] = Last(render[i]);
            histogram[Mathf.Clamp(Mathf.FloorToInt(ms * 10f), 0, HistogramBins - 1)]++;
            if (ms > 16.67f) over16++;
            if (ms > 33.33f) over33++;
            if (ms > 50f) over50++;
            maxMs = Mathf.Max(maxMs, ms);
            count++;
        }

        private void RefreshHud(in Frame frame)
        {
            hud.text = FormattableString.Invariant(
                $@"ALPINE_PERF01  |  F9 сохранить  |  {count}/{Capacity}{(count == Capacity ? "  буфер полон" : "")}
Кадр {frame.Ms:F2} мс  {1000f / Mathf.Max(.001f, frame.Ms):F0} FPS  |  CPU {Ms(frame.Timing.cpuMainThreadFrameTime)}  RT {Ms(frame.Timing.cpuRenderThreadFrameTime)}  GPU {Ms(frame.Timing.gpuFrameTime)}
P50 / P95 / P99 {Approx(.5f):F1} / {Approx(.95f):F1} / {Approx(.99f):F1} мс  |  max {maxMs:F2} мс
>16.67 / >33.33 / >50 мс  {over16} / {over33} / {over50}  |  GC {Number(frame.GcBytes)} B
Terrain мс  sweep {MarkerMs(0)}  query {MarkerMs(1)}  surface {MarkerMs(2)}  radar {MarkerMs(3)}  F10 {MarkerMs(4)}");
        }

        private float Approx(float quantile)
        {
            int rank = Mathf.CeilToInt(count * quantile);
            for (int bin = 0; bin < histogram.Length; bin++)
            {
                rank -= histogram[bin];
                if (rank <= 0) return bin * .1f;
            }
            return maxMs;
        }

        private static long Last(ProfilerRecorder recorder) =>
            recorder.Valid && recorder.Count != 0 ? recorder.LastValue : Unavailable;

        private static string Number(long value) => value < 0 ? "—" : value.ToString(CultureInfo.InvariantCulture);
        private static string Ms(double value) => value > 0 ? value.ToString("F2", CultureInfo.InvariantCulture) : "—";
        private string MarkerMs(int index)
        {
            long ns = metrics[count - 1, index];
            return ns < 0 ? "—" : (ns / 1e6).ToString("F2", CultureInfo.InvariantCulture);
        }

        private string Export()
        {
            Directory.CreateDirectory(Output);
            string path = Path.Combine(Output, started + "-" + label);
            using (var csv = new StreamWriter(path + ".csv"))
            {
                csv.WriteLine("frame,frame_ms,focused_now,warning_mode_now,gc_bytes,gc_gen0_delta," +
                    "timing_frame_start,cpu_ms,cpu_main_ms,cpu_render_ms,present_wait_ms,gpu_ms," +
                    "sample_us,hud_refresh_us,sweep_ns,query_ns,project_ns,radar_ns,f10_ns," +
                    "draw_calls,setpass_calls,triangles,vertices,shadow_casters");
                for (int i = 0; i < count; i++)
                {
                    ref Frame f = ref frames[i];
                    csv.Write(FormattableString.Invariant(
                        $"{f.Number},{f.Ms:F6},{f.Focused},{f.WarningMode},{f.GcBytes},{f.Collections},{f.Timing.frameStartTimestamp},{f.Timing.cpuFrameTime:F6},{f.Timing.cpuMainThreadFrameTime:F6},{f.Timing.cpuRenderThreadFrameTime:F6},{f.Timing.cpuMainThreadPresentWaitTime:F6},{f.Timing.gpuFrameTime:F6},{Micros(f.SampleTicks):F3},{Micros(f.HudTicks):F3}"));
                    for (int metric = 0; metric < metrics.GetLength(1); metric++)
                        csv.Write("," + metrics[i, metric].ToString(CultureInfo.InvariantCulture));
                    csv.WriteLine();
                }
            }
            var sorted = new float[count];
            double sampleUs = 0, refreshUs = 0;
            int refreshCount = 0, gpuCount = 0, cpuCount = 0, gcFrames = 0, gcCollections = 0;
            long gcBytes = 0;
            for (int i = 0; i < count; i++)
            {
                ref Frame f = ref frames[i];
                sorted[i] = f.Ms;
                sampleUs += Micros(f.SampleTicks);
                refreshUs += Micros(f.HudTicks);
                if (f.HudTicks != 0) refreshCount++;
                if (f.Timing.gpuFrameTime > 0) gpuCount++;
                if (f.Timing.cpuMainThreadFrameTime > 0) cpuCount++;
                if (f.GcBytes >= 0) { gcFrames++; gcBytes += f.GcBytes; }
                gcCollections += f.Collections;
            }
            Array.Sort(sorted);
            float Percentile(float p) => count == 0 ? 0f : sorted[Mathf.CeilToInt(p * count) - 1];
            using (var report = new StreamWriter(path + ".txt"))
            {
                report.WriteLine("ALPINE_PERF01 / " + label);
                report.WriteLine(FormattableString.Invariant($"Unity {Application.unityVersion} | {Screen.width}x{Screen.height} | {QualitySettings.names[QualitySettings.GetQualityLevel()]} | VSync {QualitySettings.vSyncCount} | {SystemInfo.graphicsDeviceType}"));
                report.WriteLine(FormattableString.Invariant($"Frames {count}/{Capacity} | P50/P95/P99/max ms {Percentile(.5f):F3}/{Percentile(.95f):F3}/{Percentile(.99f):F3}/{maxMs:F3}"));
                report.WriteLine(FormattableString.Invariant($">16.67/33.33/50 ms {over16}/{over33}/{over50} | CPU/GPU samples {cpuCount}/{gpuCount} | GC bytes {gcBytes} over {gcFrames} frames | gen0 count delta {gcCollections}"));
                report.WriteLine(FormattableString.Invariant($"Mean sampler {sampleUs / Math.Max(1, count):F3} us/frame | refresh {refreshUs / Math.Max(1, refreshCount):F3} us over {refreshCount} refreshes"));
                report.WriteLine("Profiler counters refer to the completed frame. FrameTiming columns are delayed observations, zero when unavailable.");
                report.WriteLine("CPU timings include waits. Marker timings are CPU. GC and render counters can include Editor work.");
            }
            return path + ".csv";
        }

        private static double Micros(long ticks) => ticks * (1e6 / Stopwatch.Frequency);

        private void ReleaseRecorders()
        {
            capturing = false;
            if (gc.Valid) gc.Dispose();
            for (int i = 0; i < render.Length; i++)
                if (render[i].Valid) render[i].Dispose();
            for (int i = 0; i < markers.Length; i++)
            {
                if (ownedMarkers[i] && markers[i] != null) markers[i].enabled = false;
                markers[i] = null;
                ownedMarkers[i] = false;
            }
        }

        private void OnDisable()
        {
            ReleaseRecorders();
            if (active == this) active = null;
        }
    }
}
#endif
