using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Two authored arcade waves. Uses fictional scene props and the existing
    // Sandbox flight and dive animation; no objective manager or enemy AI here.
    internal sealed class Mission03WavePreview
    {
        private readonly Mission03PowerComplex site;
        private readonly CruiseMissileTarget prefab;
        private readonly GameObject visualPrefab;
        private readonly AircraftRadar radar;
        private readonly ArcadeMissileLauncher aam;
        private readonly CombatHitFeedback feedback;
        private readonly float altitude, spacing;
        private readonly Rect bounds;
        // Game-only preview pacing: three repetitions of the existing animation clips.
        private const int PreviewCount = 9, SecondCount = 12;
        internal const float SecondWaveAt = 35f;
        private const float RowPitch = 65f;
        private const float SparrowSpeedScale = .9f;
        internal const float EscortHalfLength = RowPitch * 1.5f;
        private readonly float formationSpeed;
        private Vector3 formationEnd, formationForward, formationHead;
        internal bool SecondWaveStarted => started && spawned == total && total > 0;
        internal Vector3 EscortHead => formationHead;
        internal Vector3 EscortForward => formationForward;
        internal float EscortSpeed => SecondWaveStarted && (formationHead - formationEnd).sqrMagnitude > .001f ? formationSpeed : 0f;
        private const float PreviewSpawnInterval = 1.15f;
        private readonly List<Entry> live = new List<Entry>(PreviewCount);
        private readonly CruiseMissileWrecks wrecks = new CruiseMissileWrecks();
        private float spawnClock;
        private int total, spawned, down, firstDown, saves, impacts;
        private bool started;

        private sealed class Entry
        {
            public CruiseMissileTarget Actor;
            public BuildingDestructionTrial Prop;
            public bool SecondWave;
        }

        internal Mission03WavePreview(Mission03PowerComplex site, CruiseMissileTarget prefab,
            GameObject visualPrefab, AircraftRadar radar, ArcadeMissileLauncher aam,
            CombatHitFeedback feedback, float altitude, Rect bounds, float spacing)
        {
            this.site = site; this.prefab = prefab; this.visualPrefab = visualPrefab;
            this.radar = radar; this.aam = aam; this.feedback = feedback;
            this.altitude = altitude; this.bounds = bounds;
            this.spacing = Mathf.Clamp(spacing, 20f, 100f);
            formationSpeed = Mathf.Max(.1f, prefab.GetComponent<AirRouteMotor>().RouteSpeed * SparrowSpeedScale);
        }

        internal bool IsComplete => started && total > 0 && spawned == total && live.Count == 0;
        internal bool AllDown => IsComplete && down == total;
        internal int TargetCount => PreviewCount + SecondCount;
        internal int DestroyedCount
        {
            get
            {
                int count = down;
                foreach (var entry in live)
                    if (entry.Actor != null && !entry.Actor.Alive) count++;
                return count;
            }
        }

        internal string Status => !started ? "WAVE 1 / READY" :
            $"W1 {firstDown}/{PreviewCount} | W2 {down - firstDown}/{SecondCount} DOWN / {saves} SAVES / {impacts} IMPACTS / {live.Count} LIVE" +
            (spawned < total ? $" / {total - spawned} QUEUED" :
                live.Count == 0 ? " / COMPLETE" : "");

        internal void Begin()
        {
            Clear();
            started = true;
            total = TargetCount;
            SpawnNext();
            spawnClock = PreviewSpawnInterval;
            Physics.SyncTransforms();
        }

        private void SpawnNext()
        {
            var props = site.Targets;
            bool secondWave = spawned >= PreviewCount;
            int waveIndex = secondWave ? spawned - PreviewCount : spawned;
            int i = waveIndex % props.Count;
            var prop = props[i];
            // Hand-authored arcade animation based on the M03 composition sketch.
            // Decorative sites have no effect on actor behavior.
            float side = i - (props.Count - 1) * .5f;
            Vector3 Scenic(float u, float v, float offsetX, float offsetZ) => new Vector3(
                Mathf.Lerp(bounds.xMin, bounds.xMax, u) + side * spacing * offsetX,
                altitude, Mathf.Lerp(bounds.yMin, bounds.yMax, v) + side * spacing * offsetZ);
            Vector3 start = Scenic(.016f, .92f, 0f, 1f);
            Vector3 scenicA = Scenic(.12f, .88f, 0f, 1f);
            Vector3 scenicB = Scenic(.17f, .80f, 1f, 0f);
            Vector3 scenicC = Scenic(.17f, .59f, 1f, 0f);
            Vector3 scenicD = Scenic(.23f, .45f, 1f, 0f);
            Vector3 scenicE = Scenic(.33f, .29f, 1f, 0f);
            Vector3 mark = prop.transform.position;
            mark.y = altitude;
            var clip = new[] { start, scenicA, scenicB, scenicC, scenicD, scenicE,
                mark + Vector3.forward * 300f, mark + Vector3.forward * 120f };
            if (secondWave)
            {
                // One common axis for the entire visual formation. Independent
                // target bearings used to collapse the columns during cruise.
                Vector3 entry = Scenic(.90f, .89f, 0f, 0f);
                Vector3 center = Vector3.zero;
                foreach (var target in props) center += target.transform.position;
                center /= props.Count;
                center.y = altitude;
                Vector3 approach = (center - entry).normalized;
                if (waveIndex == 0)
                {
                    formationHead = entry;
                    formationForward = approach;
                    // Finish the nominal orbit at the site; never recenter on surviving actors.
                    formationEnd = center + approach * EscortHalfLength;
                }
                Vector3 lateral = Vector3.Cross(Vector3.up, approach);
                // Match columns to the visual left/right order of the props.
                int column = 0;
                float projection = Vector3.Dot(mark - center, lateral);
                for (int j = 0; j < props.Count; j++)
                {
                    float other = Vector3.Dot(props[j].transform.position - center, lateral);
                    if (other < projection || (other == projection && j < i)) column++;
                }
                Vector3 lane = lateral * ((column - (props.Count - 1) * .5f) * spacing);
                int row = waveIndex / props.Count;
                start = entry - approach * (row * RowPitch) + lane;
                // Stay parallel until the final section of the scripted route.
                Vector3 split = center - approach * 320f + lane;
                Vector3 terminal = mark - (mark - split).normalized * 120f;
                clip = new[] { start, split, terminal };
            }
            var actor = Object.Instantiate(prefab, start, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(actor.gameObject, prop.gameObject.scene);
            actor.name = $"M03 / UD01 Moth {++spawned:00}";
            actor.InstallMothVisual(visualPrefab);
            // Use the same cruise speed as the nominal Warden formation.
            actor.GetComponent<AirRouteMotor>().SetRouteSpeed(formationSpeed);
            actor.Begin(clip, feedback);
            live.Add(new Entry { Actor = actor, Prop = prop, SecondWave = secondWave });
            radar.Register(actor);
            aam.Register(actor);
        }

        internal void Tick(float dt, float sortieTime)
        {
            if (!started) return;
            wrecks.Tick(dt, feedback);
            if (SecondWaveStarted)
                formationHead = Vector3.MoveTowards(formationHead, formationEnd, formationSpeed * Mathf.Max(0f, dt));
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var entry = live[i];
                var actor = entry.Actor;
                if (actor == null) { Remove(i); continue; }
                if (!actor.Alive)
                {
                    down++;
                    if (!entry.SecondWave) firstDown++;
                    if (actor.IsDiving) saves++;
                    Remove(i, true);
                    continue;
                }
                actor.Tick(dt);
                if (!actor.Finished) continue;
                if (!actor.IsDiving)
                {
                    // Existing Sandbox rule: no new lock, already launched AAM may hit.
                    aam.Unregister(actor);
                    actor.BeginDive(entry.Prop.transform.position.y + .8f);
                    continue;
                }
                impacts++;
                if (!entry.Prop.IsDestroyed)
                    entry.Prop.ApplyDamage(actor.transform.position, 1);
                else feedback?.EmitInterceptionBurst(actor.transform.position, actor.transform.forward);
                Remove(i);
            }
            if (spawned < PreviewCount)
            {
                spawnClock -= Mathf.Max(0f, dt);
                if (spawnClock <= 0f)
                {
                    SpawnNext();
                    spawnClock = PreviewSpawnInterval;
                }
            }
            if (spawned == PreviewCount && sortieTime >= SecondWaveAt)
                while (spawned < total) SpawnNext();
            if (live.Count > 0) Physics.SyncTransforms();
        }

        private void Remove(int index, bool leaveWreck = false)
        {
            var actor = live[index].Actor;
            radar?.Unregister(actor);
            if (actor != null)
            {
                aam?.Unregister(actor);
                if (leaveWreck) wrecks.Add(actor);
                else
                {
                    actor.gameObject.SetActive(false);
                    Object.Destroy(actor.gameObject);
                }
            }
            live.RemoveAt(index);
        }

        internal void Clear()
        {
            for (int i = live.Count - 1; i >= 0; i--) Remove(i);
            wrecks.Clear();
            started = false;
            total = spawned = down = firstDown = saves = impacts = 0;
            spawnClock = 0f;
            formationHead = formationEnd = formationForward = Vector3.zero;
        }
    }
}
