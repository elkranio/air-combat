using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Material-only extension of the existing saved comparison. No geometry bake.
    public static class Ridge04PaletteAuthoring
    {
        const string ScenePath = "Assets/_Project/Scenes/Sandboxes/Ridge04GreenDividerSandbox.unity";
        const string Art = "Assets/_Project/Art/Environment/Ridge04GreenDivider";
        const string Folder = Art + "/PaletteStudy";
        static readonly string[] Names = {"B2_Cooler", "B3_Deeper", "B4_Iris", "BC_Blend"};
        static readonly string[] Hex = {"#69758C", "#62677D", "#6D7194"};

        static void Require(bool good, string why)
        {
            if (!good) throw new InvalidOperationException("RIDGE04 palette: " + why);
        }
        static Material Make(Material source, string name, Color color)
        {
            var material = new Material(source) {name = name};
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, Folder + "/" + name + ".mat");
            return material;
        }
        static Material Read(SerializedProperty array, int index)
        {
            var mat = array.GetArrayElementAtIndex(index).objectReferenceValue as Material;
            Require(mat && EditorUtility.IsPersistent(mat) && mat.HasProperty("_BaseColor"), "missing persistent base material at " + index);
            return mat;
        }
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE04 - Extend palette comparison")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "exit Play Mode first.");
            Require(!EditorApplication.isCompiling && !EditorApplication.isUpdating, "compilation/import still active.");
            Require(SceneManager.sceneCount == 1 && initial.IsValid() && initial.isLoaded && !initial.isDirty && !string.IsNullOrEmpty(initial.path), "open one saved clean scene; do not discard unrelated edits.");
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), "saved RIDGE04 scene missing.");
            var scene = initial.path == ScenePath ? initial : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controllers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Ridge04Comparison>(true)).ToArray();
            Require(controllers.Length == 1, "expected one comparison controller.");
            var controller = controllers[0];
            using var data = new SerializedObject(controller);
            var stone = data.FindProperty("stone");
            var transition = data.FindProperty("transition");
            var variants = data.FindProperty("variants");
            Require(stone != null && transition != null && variants != null && variants.arraySize == 3, "unexpected comparison serialization.");
            if (stone.arraySize == 7 && transition.arraySize == 7)
            {
                for (int i = 3; i < 7; i++)
                {
                    Require(AssetDatabase.GetAssetPath(Read(stone,i)) == Folder + "/RIDGE04_Stone_" + Names[i-3] + ".mat" &&
                        AssetDatabase.GetAssetPath(Read(transition,i)) == Folder + "/RIDGE04_Transition_" + Names[i-3] + ".mat", "existing palette references differ; inspect before reinstall.");
                }
                Debug.Log("RIDGE04 palette: already installed; no changes."); return;
            }
            Require(stone.arraySize == 3 && transition.arraySize == 3, "expected original three palettes.");
            for (int i = 0; i < 3; i++) { Read(stone,i); Read(transition,i); }
            var baseMaterials = variants.GetArrayElementAtIndex(0).FindPropertyRelative("baseMaterials");
            Require(baseMaterials != null && baseMaterials.arraySize >= 4, "missing variant base materials.");
            var meadow = Read(baseMaterials,0);
            var b = Read(stone,1); var c = Read(stone,2);
            var transitionTemplate = Read(transition,1);
            var colors = new Color[4];
            for (int i = 0; i < Hex.Length; i++)
                Require(ColorUtility.TryParseHtmlString(Hex[i], out colors[i]), "invalid palette color.");
            colors[3] = Color.Lerp(b.GetColor("_BaseColor"), c.GetColor("_BaseColor"), .5f);
            Require(AssetDatabase.IsValidFolder(Art) && !Directory.Exists(Folder) && !File.Exists(Folder+".meta"), "partial palette folder exists; inspect before retry.");
            bool created = false, saved = false;
            try
            {
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Art,"PaletteStudy")), "cannot create palette folder.");
                created = true;
                var rocks = new Material[4]; var greens = new Material[4];
                for (int i = 0; i < 4; i++)
                {
                    rocks[i] = Make(b,"RIDGE04_Stone_"+Names[i],colors[i]);
                    greens[i] = Make(transitionTemplate,"RIDGE04_Transition_"+Names[i],Color.Lerp(meadow.GetColor("_BaseColor"),colors[i],.28f));
                }
                AssetDatabase.SaveAssets();
                stone.arraySize = 7; transition.arraySize = 7;
                for (int i = 0; i < 4; i++)
                {
                    stone.GetArrayElementAtIndex(i+3).objectReferenceValue = rocks[i];
                    transition.GetArrayElementAtIndex(i+3).objectReferenceValue = greens[i];
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(controller);
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene), "cannot save RIDGE04 palette bindings.");
                saved = true;
                Debug.Log("RIDGE04 palette: 1-3 originals, 4 snow, 5 B2 cooler, 6 B3 deeper, 7 B4 iris, 8 BC 50/50. F6-F8 shapes unchanged.");
            }
            catch
            {
                if (!saved && created)
                {
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                    AssetDatabase.DeleteAsset(Folder);
                }
                throw;
            }
        }
    }
}
