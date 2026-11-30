using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat.ArtLab
{
    // ART01d: material-only trials on the accepted C4 geometry.
    internal static class ArtLabLiveryAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Source = Root + "/Generated/AircraftStudyV2";
        private const string Target = Root + "/Generated/LynxLiveries";
        private const string PrefabPath = Source + "/AL02_Lynx_Study_V2.prefab";
        private const string RowName = "ART01d / Livery comparison";
        // Hull, dorsal panels, wings, lower airframe, canopy, frame, wing tips.
        private static readonly string[] Slots = {
            "Hull_blue_grey", "Dorsal_panels", "Wing_blue_grey", "Lower_airframe",
            "Canopy_tinted", "Canopy_frame", "Trident_orange"
        };
        private static readonly string[] Names = { "Trident", "Dark Combat", "Arctic" };
        private static readonly Color32[][] Colors = {
            // Baseline uses the original material assets, not these values.
            null,
            new Color32[] { C(48,53,64), C(66,73,86), C(56,62,74), C(37,42,50),
                            C(105,144,153), C(37,43,51), C(205,83,67) },
            new Color32[] { C(187,197,200), C(122,145,158), C(163,180,189), C(92,112,126),
                            C(32,75,93), C(57,72,81), C(226,119,51) }
        };
        private static Color32 C(byte r, byte g, byte b) => new Color32(r,g,b,255);

        [MenuItem("Air Combat/Art Lab/ART01d - Build Livery Comparison")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01d: open and save ArtLab first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var center = prefab != null ? prefab.transform.Find("Airframe/Central fuselage") : null;
            if (sector == null || center == null || center.GetComponent<MeshFilter>() == null ||
                AssetDatabase.GetAssetPath(center.GetComponent<MeshFilter>().sharedMesh) != Source + "/Central_fuselage_C4.asset" ||
                prefab.transform.Find("Airframe/Dorsal spine") != null)
            { Debug.LogError("ART01d: expected the saved C4 aircraft and ArtLab foundation; nothing changed."); return; }
            foreach (Transform child in sector.transform)
                if (child.name == RowName) { Debug.LogWarning("ART01d: comparison row already exists."); return; }
            if (AssetDatabase.IsValidFolder(Target) || Directory.Exists(Target))
            { Debug.LogWarning("ART01d: livery assets already exist; no overwrite."); return; }
            var original = new Material[Slots.Length];
            var used = new HashSet<Material>();
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var material in renderer.sharedMaterials) used.Add(material);
            for (int i = 0; i < Slots.Length; i++)
            {
                original[i] = AssetDatabase.LoadAssetAtPath<Material>(Source + "/" + Slots[i] + ".mat");
                if (original[i] == null || !original[i].HasProperty("_BaseColor") || !used.Contains(original[i]))
                { Debug.LogError("ART01d: missing or unused paint slot " + Slots[i]); return; }
            }
            GameObject row = null;
            bool created = false;
            try
            {
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root + "/Generated", "LynxLiveries")))
                    throw new IOException("Could not create livery folder.");
                created = true;
                row = new GameObject(RowName);
                row.transform.SetParent(sector.transform, false);
                for (int variant = 0; variant < Names.Length; variant++)
                {
                    var paint = new Dictionary<Material, Material>();
                    string slug = Names[variant].Replace(' ', '_');
                    if (variant != 0)
                    {
                        if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Target, slug)))
                            throw new IOException("Could not create " + slug);
                        for (int slot = 0; slot < Slots.Length; slot++)
                        {
                            var material = new Material(original[slot]) { name = slug + " / " + Slots[slot] };
                            material.SetColor("_BaseColor", Colors[variant][slot]);
                            AssetDatabase.CreateAsset(material, Target + "/" + slug + "/" + Slots[slot] + ".mat");
                            paint.Add(original[slot], material);
                        }
                    }
                    // A prefab instance is saved as a variant so the geometry remains inherited.
                    var jet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    if (jet == null) throw new IOException("Aircraft instantiate failed.");
                    jet.transform.SetParent(row.transform, false);
                    jet.name = "Lynx / " + Names[variant];
                    if (variant != 0)
                    {
                        int changed = 0;
                        foreach (var renderer in jet.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mats = renderer.sharedMaterials; bool dirty = false;
                            for (int j = 0; j < mats.Length; j++)
                                if (mats[j] != null && paint.TryGetValue(mats[j], out var replacement))
                                { mats[j] = replacement; dirty = true; changed++; }
                            if (dirty)
                            {
                                renderer.sharedMaterials = mats;
                                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                            }
                        }
                        if (changed < Slots.Length) throw new IOException("Unexpected paint slot count: " + changed);
                        // Save at the inherited root pose, before arranging the comparison row.
                        string path = Target + "/AL02_Lynx_" + slug + ".prefab";
                        var saved = PrefabUtility.SaveAsPrefabAsset(jet, path, out bool ok);
                        if (!ok || saved == null) throw new IOException("Variant save failed: " + slug);
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                        var variantAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (variantAsset == null || PrefabUtility.GetPrefabAssetType(variantAsset) != PrefabAssetType.Variant)
                            throw new IOException("Expected prefab variant: " + slug);
                        var actual = new HashSet<Material>();
                        foreach (var renderer in variantAsset.GetComponentsInChildren<MeshRenderer>(true))
                            foreach (var material in renderer.sharedMaterials) actual.Add(material);
                        foreach (var material in paint.Values)
                            if (!actual.Contains(material)) throw new IOException("Variant paint not persisted: " + material.name);
                        Object.DestroyImmediate(jet);
                        jet = (GameObject)PrefabUtility.InstantiatePrefab(variantAsset, scene);
                        if (jet == null) throw new IOException("Variant instantiate failed.");
                        jet.transform.SetParent(row.transform, false);
                        jet.name = "Lynx / " + Names[variant];
                    }
                    // Free left side of apron; same heading/scale as the existing study.
                    jet.transform.SetLocalPositionAndRotation(new Vector3(-92f+variant*21f,1.65f,-13f),Quaternion.Euler(0,180,0));
                    jet.transform.localScale = Vector3.one;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(jet);
                }
                AssetDatabase.SaveAssets();
                Undo.RegisterCreatedObjectUndo(row,"ART01d livery comparison");
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = row;
                Debug.Log("ART01d: Trident, Dark Combat, Arctic; shared C4 geometry, independent materials. Save ArtLab scene and commit new assets.",row);
            }
            catch (Exception ex)
            {
                if (row != null) Object.DestroyImmediate(row);
                if (created) AssetDatabase.DeleteAsset(Target);
                Debug.LogException(ex);
                Debug.LogError("ART01d stopped; new row/assets removed. Original V2 unchanged.");
            }
        }
    }
}
