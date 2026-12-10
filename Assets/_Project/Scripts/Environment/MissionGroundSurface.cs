using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Explicit mission opt-in. Registered before normal flight/FX binding; no Update.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1100)]
    public sealed class MissionGroundSurface : MonoBehaviour
    {
        [SerializeField] private BakedGroundSurface data;
        private static readonly Dictionary<SceneHandle, MissionGroundSurface> Scenes =
            new Dictionary<SceneHandle, MissionGroundSurface>();
        private SceneHandle registeredScene;
        private bool registered;
        public BakedGroundSurface Data => data;

#if UNITY_EDITOR
        public void Configure(BakedGroundSurface surface) => data = surface;
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Scenes.Clear();
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (!data || !data.IsValid)
            { Debug.LogError("MissionGroundSurface: missing/invalid baked surface.", this); return; }
            registeredScene = gameObject.scene.handle;
            if (Scenes.TryGetValue(registeredScene, out var old) && old && old != this)
            { Debug.LogError("MissionGroundSurface: duplicate mission surface.", this); return; }
            Scenes[registeredScene] = this; registered = true;
        }
        private void OnDisable()
        {
            if (registered && Scenes.TryGetValue(registeredScene, out var current) && current == this)
                Scenes.Remove(registeredScene);
            registered = false;
        }
        internal static bool TryGet(Scene scene, out BakedGroundSurface surface)
        {
            surface = null;
            if (!Scenes.TryGetValue(scene.handle, out var owner) || !owner || !owner.isActiveAndEnabled) return false;
            surface = owner.data; return surface && surface.IsValid;
        }
        internal static bool TryContact(Scene scene, Vector3 from, Vector3 to,
            out Vector3 point, out float fraction)
        {
            point = default; fraction = float.PositiveInfinity;
            return TryGet(scene, out var surface) && surface.TryContact(from, to, out point, out fraction);
        }
    }
}
