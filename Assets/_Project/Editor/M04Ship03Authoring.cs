using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // SHIP03: visual proportions only. Requires the saved SHIP02 prefab.
    internal static class M04Ship03Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string BoatPath = Root + "Prefabs/Environment/SHIP01_PatrolBoat.prefab";
        private const string Art = Root + "Art/Environment/Dominion/SHIP01/";
        private const string GroupName = "SHIP02 armament visual";
        private const string Marker = "SHIP03 visual proportions";

        [MenuItem("Air Combat/Missions/M04 - Apply SHIP03 visual proportions")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
            if (asset == null || asset.transform.Find(GroupName) == null)
            {
                Debug.LogError("SHIP03: apply SHIP02 first; nothing changed."); return;
            }
            if (asset.transform.Find(GroupName + "/" + Marker) != null)
            {
                Selection.activeObject = asset; Debug.Log("SHIP03 already applied."); return;
            }

            var created = new List<string>();
            GameObject contents = null;
            bool saved = false;
            try
            {
                contents = PrefabUtility.LoadPrefabContents(BoatPath);
                var root = contents.transform;
                var group = Required(root, GroupName);
                var wheelhouse = Required(root, "Wheelhouse").GetComponent<MeshRenderer>();
                if (wheelhouse == null) throw new InvalidOperationException("Missing wheelhouse renderer.");
                var materials = wheelhouse.sharedMaterials;
                // SHIP01 wheelhouse surface order: Dark, Armor, Glass, Hull, Steel.
                string[] expected = { "Dark", "Armor", "Glass", "Hull", "Steel" };
                if (materials.Length != expected.Length)
                    throw new InvalidOperationException("Unexpected wheelhouse material count.");
                for (int i = 0; i < expected.Length; i++)
                    if (materials[i] == null || materials[i].name != "SHIP01_" + expected[i])
                        throw new InvalidOperationException("Unexpected wheelhouse material at slot " + i);

                foreach (string suffix in new[] { "L", "R" })
                {
                    var launcher = Required(group, "Mantis vertical " + suffix + "/Mantis visual");
                    var rack = Required(group, "Defensive rack " + suffix);
                    var display = Required(group, "Defensive display " + suffix);
                    if (launcher.GetComponentsInChildren<MeshRenderer>(true).Length == 0 ||
                        rack.GetComponent<MeshFilter>() == null || display.GetComponent<MeshFilter>() == null)
                        throw new InvalidOperationException("Missing SHIP02 visual geometry: " + suffix);

                    // Both offset and scale must change together: original lower
                    // mesh bound stays on the mount's Y=0, without sinking or floating.
                    var scale = launcher.localScale; scale.y *= 1.35f; launcher.localScale = scale;
                    var position = launcher.localPosition; position.y *= 1.35f; launcher.localPosition = position;

                    // Preserve the rack's inboard attachment, extend its outer support.
                    var rackScale = rack.localScale; rackScale.x *= 1.32f; rack.localScale = rackScale;
                    var p = display.localPosition;
                    p.x += suffix == "L" ? -.32f : .32f;
                    p.y += .10f;
                    display.localPosition = p;
                    display.localScale *= 1.25f;
                }

                // Local material variants: never change the shared SHIP01 palette
                // or the actual Mantis material assets.
                materials[1] = Variant(materials[1], "WheelhouseArmor", new Color32(92, 105, 106, 255), created);
                materials[2] = Variant(materials[2], "WheelhouseGlass", new Color32(43, 82, 96, 255), created);
                materials[4] = Variant(materials[4], "WheelhouseRoof", new Color32(118, 130, 130, 255), created);
                wheelhouse.sharedMaterials = materials;
                var marker = new GameObject(Marker);
                marker.transform.SetParent(group, false);
                PrefabUtility.SaveAsPrefabAsset(contents, BoatPath, out saved);
                if (!saved) throw new InvalidOperationException("SHIP03 prefab save failed.");
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(BoatPath);
                Debug.Log("SHIP03 applied: taller front visuals, larger outboard rear displays, darker wheelhouse. Open M04 and inspect in Play Mode.");
            }
            catch (Exception ex)
            {
                if (!saved) foreach (string path in created) AssetDatabase.DeleteAsset(path);
                Debug.LogException(ex);
            }
            finally { if (contents != null) PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static Transform Required(Transform parent, string path)
        {
            var child = parent.Find(path);
            if (child == null) throw new InvalidOperationException("Missing SHIP02 child: " + path);
            return child;
        }

        private static Material Variant(Material source, string suffix, Color color, List<string> created)
        {
            string name = "SHIP03_" + suffix;
            string path = Art + name + ".mat";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Refusing to overwrite " + path);
            if (!source.HasProperty("_BaseColor"))
                throw new InvalidOperationException("Missing URP base color: " + source.name);
            var material = new Material(source) { name = name };
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            created.Add(path);
            return material;
        }
    }
}
