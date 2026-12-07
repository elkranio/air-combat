using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Review only: compare a retained clean exterior and a static wreck.
    public sealed class BulwarkDamagePreview : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform clean, damaged;
        private bool gameScale, isolate, effects = true;
        private float yaw = 145f;
        private GUIStyle labelStyle;

        public void Configure(Camera camera, Transform a, Transform b)
        {
            view = camera; clean = a; damaged = b; ApplyView();
        }

        private void Start() { ApplyView(); RestartEffects(); }

        private void Update()
        {
            var keys = Keyboard.current;
            bool restart = false;
            if (Application.isFocused && keys != null)
            {
                if (keys.rKey.wasPressedThisFrame)
                { gameScale = false; isolate = false; effects = true; yaw = 145f; restart = true; }
                if (keys.f6Key.wasPressedThisFrame) gameScale = !gameScale;
                if (keys.f7Key.wasPressedThisFrame) { yaw = Mathf.Repeat(yaw+45f,360f); restart = true; }
                if (keys.f8Key.wasPressedThisFrame) { isolate = !isolate; restart = true; }
                if (keys.vKey.wasPressedThisFrame) { effects = !effects; restart = effects; }
            }
            ApplyView();
            if (restart) RestartEffects();
        }

        private void ApplyView()
        {
            if (!view || !clean || !damaged) return;
            clean.gameObject.SetActive(!isolate);
            clean.localPosition = new Vector3(-13f,0,0);
            damaged.localPosition = new Vector3(isolate ? 0f : 13f,0,0);
            clean.localRotation = damaged.localRotation = Quaternion.Euler(0,yaw,0);
            var fx = damaged.Find("Persistent FX");
            if (fx && fx.gameObject.activeSelf != effects) fx.gameObject.SetActive(effects);
            var rotation = Quaternion.Euler(50f,0,0);
            view.transform.SetPositionAndRotation(new Vector3(0,5f,0)-rotation*Vector3.forward*100f,rotation);
            view.orthographicSize = gameScale ? 80f : Mathf.Max(isolate ? 15f : 21f,
                (isolate ? 15f : 27f)/Mathf.Max(.2f,view.aspect));
        }

        private void RestartEffects()
        {
            if (!damaged || !effects) return;
            foreach (var ps in damaged.GetComponentsInChildren<ParticleSystem>(false))
            {
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(false);
            }
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12,12,510,62),GUIContent.none);
            GUI.Label(new Rect(22,16,490,23),"BULWARK03 / CLEAN vs SUPPRESSED");
            GUI.Label(new Rect(22,40,490,23),$"F6 {(gameScale ? "GAME" : "CLOSE")} | F7 TURN | F8 SOLO | V FX {(effects ? "ON" : "OFF")} | R RESET");
            if (!view || !clean || !damaged) return;
            if (!isolate) Label(clean,"CLEAN / BULWARK02");
            Label(damaged,"SUPPRESSED / BULWARK03");
        }

        private void Label(Transform subject,string caption)
        {
            var p = view.WorldToScreenPoint(subject.position - view.transform.up*10f);
            if (labelStyle == null) labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(p.x-100f,Screen.height-p.y,200f,24f),caption,labelStyle);
        }
    }
}
