using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Temporary, Play Mode-only color comparison. No saved scene, prefab or material changes.
    [InitializeOnLoad]
    internal static class M04Tank01LiveryReview
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const string ReviewName = "TANK01 / visual review";
        private const string PendingKey = "AirCombat.TANK01.LiveryReview.Pending";
        private static readonly string[] Parts = {
            "Hull_Olive", "Hull_Skirt", "Hull_Tracks", "Hull_Wheels", "Hull_Marks", "Hull_Detail",
            "Turret_Olive", "Turret_Light", "Turret_Detail", "Turret_Marks"
        };
        private static readonly string[] Labels = { "A / Black Red", "B / Ivory Vermilion", "C / Graphite Amber" };
        private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);
        private static readonly Color32[][] Palettes = {
            new[] { C(43,46,52), C(117,31,42), C(29,31,35), C(76,79,85), C(227,65,57), C(32,35,40),
                    C(51,55,61), C(84,88,94), C(29,32,37), C(227,65,57) },
            new[] { C(205,209,201), C(111,118,123), C(40,44,48), C(137,145,145), C(230,82,43), C(60,66,71),
                    C(185,192,190), C(235,236,226), C(54,61,67), C(230,82,43) },
            new[] { C(84,97,107), C(47,55,65), C(30,34,40), C(104,113,120), C(238,180,51), C(39,46,53),
                    C(65,78,91), C(115,130,142), C(33,41,50), C(238,180,51) }
        };
        private static readonly List<Material> PreviewMaterials = new List<Material>();
        private static GameObject group, original;
        private static bool originalWasActive;

        static M04Tank01LiveryReview()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Air Combat/Missions/M04 - Preview TANK01 three liveries")]
        private static void Preview()
        {
            if (EditorApplication.isPlaying)
            {
                Show();
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                Debug.LogError("TANK01 livery: open the saved M04 scene first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(PendingKey, true);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Air Combat/Missions/M04 - Clear TANK01 livery preview")]
        private static void ClearMenu()
        {
            SessionState.SetBool(PendingKey, false);
            if (EditorApplication.isPlaying) Clear();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.SetBool(PendingKey, false);
                EditorApplication.delayCall += () => { if (EditorApplication.isPlaying) Show(); };
            }
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                SessionState.SetBool(PendingKey, false);
                Clear();
            }
        }

        private static void Show()
        {
            if (!EditorApplication.isPlaying) return;
            Clear();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("TANK01 livery: expected M04."); return; }
            var roots = scene.GetRootGameObjects();
            var tank = roots.SingleOrDefault(r => r.name == ReviewName);
            var environment = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            if (!tank || !tank.activeSelf || !ground || tank.GetComponentsInChildren<Collider>(true).Length != 0 ||
                tank.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
            {
                Debug.LogError("TANK01 livery: expected active, visual-only TANK01 review and saved terrain.");
                return;
            }
            var sourceRenderers = tank.GetComponentsInChildren<MeshRenderer>(true);
            if (sourceRenderers.Length != Parts.Length || Parts.Any(p => sourceRenderers.Count(r => r.name == p && r.sharedMaterial && r.sharedMaterial.HasProperty("_BaseColor")) != 1))
            {
                Debug.LogError("TANK01 livery: unexpected V3 visual/material hierarchy.");
                return;
            }
            // Along the existing tank's forward axis, clear of the neighboring aircraft row.
            // Verify the same footprint the existing TANK01 authoring pass uses.
            var positions = new Vector3[Palettes.Length];
            var rotation = tank.transform.rotation;
            Physics.SyncTransforms();
            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 p = tank.transform.position + tank.transform.forward * ((i - 1) * 18f);
                if (!ground.Raycast(new Ray(p + Vector3.up * 150f, Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y) > .6f)
                { Debug.LogError("TANK01 livery: preview position is not on dry terrain."); return; }
                p.y = hit.point.y;
                foreach (float x in new[] {-2.85f, 0f, 2.85f})
                foreach (float z in new[] {-4.6f, 0f, 7.0f})
                {
                    Vector3 q = p + rotation * new Vector3(x, 0f, z);
                    if (!ground.Raycast(new Ray(q + Vector3.up * 150f, Vector3.down), out RaycastHit sample, 250f) || Mathf.Abs(sample.point.y - p.y) > .3f)
                    { Debug.LogError("TANK01 livery: uneven preview footprint; original unchanged."); return; }
                }
                positions[i] = p;
            }
            original = tank; originalWasActive = tank.activeSelf;
            try
            {
                group = new GameObject("TANK01 / temporary livery comparison");
                SceneManager.MoveGameObjectToScene(group, scene);
                for (int i = 0; i < Palettes.Length; i++)
                {
                    var copy = Object.Instantiate(tank, positions[i], rotation, group.transform);
                    copy.name = "TANK01 / " + Labels[i];
                    foreach (var renderer in copy.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        int part = Array.IndexOf(Parts, renderer.name);
                        if (part < 0) throw new InvalidOperationException("Unexpected livery part: " + renderer.name);
                        var mat = new Material(renderer.sharedMaterial) { name = Labels[i] + " / " + Parts[part], hideFlags = HideFlags.DontSave };
                        PreviewMaterials.Add(mat);
                        mat.SetColor("_BaseColor", Palettes[i][part]);
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Palettes[i][part]);
                        renderer.sharedMaterial = mat;
                    }
                }
                original.SetActive(false);
                Debug.Log("TANK01 livery: A rear (black/red), B center (ivory/vermilion), C forward (graphite/amber). Stop Play to restore the original.", group);
            }
            catch (Exception ex) { Clear(); Debug.LogException(ex); }
        }

        private static void Clear()
        {
            if (original) original.SetActive(originalWasActive);
            original = null;
            if (group) Object.DestroyImmediate(group);
            group = null;
            foreach (var mat in PreviewMaterials) if (mat) Object.DestroyImmediate(mat);
            PreviewMaterials.Clear();
        }
    }
}
