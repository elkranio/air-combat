using UnityEngine;

namespace AirCombat
{
    public enum PlayerEnginePhase { Silent, Ready, Takeoff, Flight, Landing }

    public interface IPlayerEngineAudioContext
    {
        PlayerEnginePhase EngineAudioPhase { get; }
        FlightController EngineAudioFlight { get; }
    }

    // Player-prefab cockpit mix. Legacy class/script name preserves the script GUID.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(140)]
    public sealed class Mission01EngineAudio : MonoBehaviour
    {
        [SerializeField] private FlightController flight;
        [SerializeField] private MissionEngineAudioProfile profile;
        private IPlayerEngineAudioContext context;
        private Afterburner boost;
        private AudioSource engine, thrust;
        private float blend, engineLevel, pitch;

#if UNITY_EDITOR
        public void ConfigureForAuthoring(FlightController player, MissionEngineAudioProfile sharedProfile)
        { flight = player; profile = sharedProfile; }
#endif

        private void Awake()
        {
            flight = GetComponent<FlightController>();
            if (flight == null || profile == null || profile.cruiseLoop == null || profile.boostLoop == null)
            {
                Debug.LogWarning("Engine audio: missing player or shared engine profile.", this);
                enabled = false;
                return;
            }
            boost = flight.GetComponent<Afterburner>();
            if (boost == null) { enabled = false; return; }
            engine = CreateSource("Cruise engine", profile.cruiseLoop);
            thrust = CreateSource("Afterburner engine", profile.boostLoop);
            pitch = profile.cruisePitch;
        }

        private void Start()
        {
            // Mission owners finish binding in Awake. Resolve once, by actual aircraft,
            // not by scene name or by the presence of a manually placed audio component.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<IPlayerEngineAudioContext>(true))
                    if (candidate.EngineAudioFlight == flight)
                    { context = candidate; return; }
        }

        private AudioSource CreateSource(string objectName, AudioClip clip)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.clip = clip;
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.ignoreListenerPause = false;
            source.volume = 0f;
            return source;
        }

        private void LateUpdate()
        {
            if (engine == null || thrust == null || flight == null) return;
            // Free flight and CombatSandbox have no scripted takeoff/landing owner.
            var phase = context is MonoBehaviour owner && owner != null ? context.EngineAudioPhase :
                flight.isActiveAndEnabled ? PlayerEnginePhase.Flight : PlayerEnginePhase.Silent;
            if (phase == PlayerEnginePhase.Silent) { StopLoops(); return; }
            // Tactical map already owns AudioListener.pause and timeScale.
            // Do not restart the playback heads while Unity reports them paused.
            if (AudioListener.pause || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!engine.isPlaying) engine.Play();
            if (!thrust.isPlaying) thrust.Play();

            bool takingOff = phase == PlayerEnginePhase.Takeoff;
            bool flying = phase == PlayerEnginePhase.Flight;
            bool powered = takingOff || (flying && boost.IsActive);
            float targetBlend = powered ? 1f : 0f;
            float dt = Time.deltaTime;
            blend = Mathf.MoveTowards(blend, targetBlend, dt / Mathf.Max(.02f,
                powered ? profile.attackSeconds : profile.releaseSeconds));
            float targetLevel = phase == PlayerEnginePhase.Ready ? profile.idleVolume :
                phase == PlayerEnginePhase.Landing ? Mathf.Lerp(profile.idleVolume, profile.cruiseVolume, .35f) : profile.cruiseVolume;
            engineLevel = Mathf.MoveTowards(engineLevel, targetLevel, dt / .3f);
            // Pitch follows the actual motor speed, not the key or debug travel.
            float ratio = flying ? flight.CurrentSpeed / Mathf.Max(1f, flight.CruiseSpeed) : 1f;
            float targetPitch = profile.cruisePitch * (takingOff ? 1.06f : flying ? Mathf.Clamp(1f + (ratio - 1f) * .12f, .9f, 1.12f) : .9f);
            pitch = Mathf.MoveTowards(pitch, targetPitch, dt * .65f);
            // Replace the cruise sound with the boost sound instead of layering them.
            // Both loops keep their playback heads running; only the short transition
            // is audible on both channels. At either endpoint one channel is silent.
            float mix = Mathf.SmoothStep(0f, 1f, blend);
            engine.volume = engineLevel * (1f - mix);
            engine.pitch = pitch;
            thrust.volume = profile.boostVolume * mix;
            thrust.pitch = profile.boostPitch;
        }

        private void StopLoops()
        {
            if (engine != null) { engine.Stop(); engine.volume = 0f; }
            if (thrust != null) { thrust.Stop(); thrust.volume = 0f; }
            blend = engineLevel = 0f;
            pitch = profile != null ? profile.cruisePitch : 1f;
        }

        private void OnDisable() => StopLoops();
        private void OnDestroy()
        {
            if (engine != null) Destroy(engine.gameObject);
            if (thrust != null) Destroy(thrust.gameObject);
        }
    }
}
