using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat.ArtLab
{
    // ART01e: scene-only parking composition; never modifies aircraft or material assets.
    internal static class ArtLabParkingAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Base = Root + "/Generated/AircraftStudyV2/AL02_Lynx_Study_V2.prefab";
        private const string V1 = Root + "/Generated/AircraftStudy/AL02_Lynx_Study.prefab";
        private const string Dark = Root + "/Generated/LynxLiveries/AL02_Lynx_Dark_Combat.prefab";
        private const string Arctic = Root + "/Generated/LynxLiveries/AL02_Lynx_Arctic.prefab";
        private const string Legacy = "Assets/_Project/Prefabs/Aircraft/PF02_Lynx.prefab";
        private const string ParkingName = "ART01e / Aircraft parking";
        private static readonly string[] OldMarks = { "Stand line left", "Stand line right", "Stand stop" };
        private static readonly string[] Digits = { "abcdef", "bc", "abdeg", "abcdg", "bcfg" };

        [MenuItem("Air Combat/Art Lab/ART01e - Build Aircraft Parking")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01e: open and save ArtLab first."); return; }
            var roots = scene.GetRootGameObjects();
            var sector = Array.Find(roots, g => g.name == "ART01 / Hero sector");
            if (sector == null) { Debug.LogError("ART01e: sector missing."); return; }
            var layout = sector.transform;
            if (Child(layout, ParkingName) != null)
            { Debug.LogWarning("ART01e: parking already exists; nothing changed."); return; }
            var paving = Child(layout, "Pavement");
            var anchors = Child(layout, "Authoring anchors (empty)");
            var stand = Child(anchors, "C / Parked aircraft");
            var oldRow = Child(layout, "ART01d / Livery comparison");
            var legacy = Array.Find(roots, g => g.name == "PF02_Lynx" && IsInstance(g, Legacy));
            var obsolete = new List<GameObject>();
            // Fail closed on unexpected scene edits rather than deleting arbitrary objects.
            if (paving == null || stand == null || oldRow == null || legacy == null ||
                !CollectAircraft(stand, new[] { V1, Base }, obsolete) ||
                !CollectAircraft(oldRow, new[] { Base, Dark, Arctic }, null))
            { Debug.LogError("ART01e: expected comparison layout not found. No changes made."); return; }
            obsolete.Add(oldRow.gameObject); obsolete.Add(legacy);
            foreach (string name in OldMarks)
            {
                var t = Child(paving, name);
                if (t == null || t.childCount != 0 || t.GetComponent<MeshRenderer>() == null)
                { Debug.LogError("ART01e: missing old parking mark " + name); return; }
                obsolete.Add(t.gameObject);
            }
            if (Child(paving, "Hangar lead-in") == null || Child(paving, "Taxi guide") == null)
            { Debug.LogError("ART01e: missing taxi route."); return; }
            var prefabs = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Base),
                AssetDatabase.LoadAssetAtPath<GameObject>(Dark), AssetDatabase.LoadAssetAtPath<GameObject>(Arctic) };
            var c4 = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Generated/AircraftStudyV2/Central_fuselage_C4.asset");
            var yellow = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Marking_yellow.mat");
            var ivory = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Marking_ivory.mat");
            if (yellow == null || ivory == null || c4 == null)
            { Debug.LogError("ART01e: missing C4 mesh or paint materials."); return; }
            foreach (var asset in prefabs)
            {
                var center = asset != null ? asset.transform.Find("Airframe/Central fuselage") : null;
                if (center == null || center.GetComponent<MeshFilter>()?.sharedMesh != c4 ||
                    asset.transform.Find("Airframe/Dorsal spine") != null)
                { Debug.LogError("ART01e: expected C4 geometry on every livery."); return; }
            }
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("ART01e aircraft parking");
            GameObject parking = null;
            try
            {
                parking = new GameObject(ParkingName);
                parking.transform.SetParent(layout, false);
                var marks = Group(parking.transform, "Apron markings");
                var aircraft = Group(parking.transform, "Parked aircraft");
                float[] xs = { -99f, -77f, -55f, -33f };
                string[] names = { "01 / Trident", "02 / Dark Combat", "03 / Arctic" };
                for (int i = 0; i < xs.Length; i++)
                {
                    float x = xs[i];
                    var bay = Group(marks, "Stand 0" + (i + 1));
                    // 18 x 25 stand, 4-unit clearance between painted bays.
                    Line(bay, "Left edge", P(x-9,-42), P(x-9,-17), .32f, yellow);
                    Line(bay, "Right edge", P(x+9,-42), P(x+9,-17), .32f, yellow);
                    Line(bay, "Rear edge", P(x-9,-17), P(x+9,-17), .32f, yellow);
                    Line(bay, "Stop bar", P(x-2.8f,-31), P(x+2.8f,-31), .32f, yellow);
                    Digit(bay, 0, x-1.6f, -12.8f, ivory);
                    Digit(bay, i+1, x+1.6f, -12.8f, ivory);
                    // Nose-out parking. Each stand curves onto the common eastbound guide.
                    Line(bay, "Lead-out", P(x,-31), P(x,-45), .32f, yellow);
                    Vector3 last = P(x,-45);
                    const float radius = 7f;
                    for (int j=1; j<=12; j++)
                    {
                        float angle = j * Mathf.PI / 24f;
                        var next = P(x+radius*(1-Mathf.Cos(angle)), -45-radius*Mathf.Sin(angle));
                        Line(bay, "Rounded branch", last, next, .32f, yellow); last = next;
                    }
                    if (i == 3) continue;
                    var jet = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                    if (jet == null) throw new InvalidOperationException("Could not instantiate " + names[i]);
                    jet.transform.SetParent(aircraft, false);
                    jet.name = names[i];
                    // Wheels bottom -1.57; pavement top .08. Do not copy trial scale overrides.
                    jet.transform.SetLocalPositionAndRotation(new Vector3(x,1.65f,-29), Quaternion.Euler(0,180,0));
                    jet.transform.localScale = Vector3.one;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(jet);
                }
                Line(marks, "Common taxi spine", P(xs[0]+7,-52), P(-12,-52), .32f, yellow);
                // Continue the existing hangar lead-in to the actual portal; keep it separate.
                Line(marks, "Hangar threshold guide", P(-12,0), P(-12,4), .55f, yellow);
                // All new objects are complete before removing the old scene instances.
                Undo.RegisterCreatedObjectUndo(parking, "Build aircraft parking");
                foreach (var go in obsolete) Undo.DestroyObjectImmediate(go);
                Undo.CollapseUndoOperations(undo);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = parking;
                Debug.Log("ART01e: 4 stands, 3 C4 aircraft; comparison instances removed, all assets retained. Save scene.", parking);
            }
            catch (Exception ex)
            {
                Undo.RevertAllDownToGroup(undo);
                if (parking != null) Object.DestroyImmediate(parking);
                Debug.LogException(ex);
            }
        }
        private static bool IsInstance(GameObject go, string assetPath) =>
            go != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == assetPath;
        private static bool CollectAircraft(Transform parent, string[] paths, List<GameObject> removal)
        {
            if (parent == null || parent.childCount != paths.Length) return false;
            var remaining = new List<string>(paths);
            foreach (Transform child in parent)
            {
                string p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
                if (!remaining.Remove(p)) return false;
                removal?.Add(child.gameObject);
            }
            return remaining.Count == 0;
        }
        private static Transform Child(Transform parent, string name)
        { if (parent != null) foreach (Transform t in parent) if (t.name == name) return t; return null; }
        private static Transform Group(Transform parent, string name)
        { var t = new GameObject(name).transform; t.SetParent(parent,false); return t; }
        private static Vector3 P(float x,float z) => new Vector3(x,.096f,z);
        private static void Line(Transform parent, string name, Vector3 a, Vector3 b, float width, Material material)
        {
            var delta=b-a;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.SetLocalPositionAndRotation((a+b)*.5f, Quaternion.LookRotation(delta,Vector3.up));
            go.transform.localScale=new Vector3(width,.008f,delta.magnitude+.025f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        private static void Digit(Transform parent, int n, float x, float z, Material paint)
        {
            // Large seven-segment stencil: no font, texture, external asset or runtime UI.
            float w=1.05f,h=2.1f;
            void Segment(char id,float ax,float az,float bx,float bz)
            { if (Digits[n].IndexOf(id)>=0) Line(parent,"Stencil "+n,P(x+ax,z+az),P(x+bx,z+bz),.38f,paint); }
            Segment('a',-w,h,w,h); Segment('b',w,h,w,0); Segment('c',w,0,w,-h);
            Segment('d',-w,-h,w,-h); Segment('e',-w,0,-w,-h); Segment('f',-w,h,-w,0); Segment('g',-w,0,w,0);
        }
    }
}
