using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace M01GeographyStudy02
{
    // Material-only pass. No mesh regeneration and no Locked asset mutation.
    public static class LandscapeColor02
    {
        private const string Palette="Assets/_Project/Art/Phase01VisualLock/Materials/";
        private const string MeadowPath=Palette+"006_Meadow__VISUAL03_.mat";
        private const string DeepPath=Palette+"008_MeadowDeep__VISUAL03_.mat";
        private const string SoftPath=GeographyAuthoring.Package+"Baked/F/LowMeadowSoft.mat";
        private const float DeepWeight=.40f;

        internal static Material GetOrCreate(Material meadow,Material deep)
        {
            if(!meadow || !deep || !meadow.HasProperty("_BaseColor") || !deep.HasProperty("_BaseColor"))
                throw new InvalidOperationException("Expected Locked meadow palette.");
            var tint=Color.Lerp(meadow.GetColor("_BaseColor"),deep.GetColor("_BaseColor"),DeepWeight);
            var soft=AssetDatabase.LoadAssetAtPath<Material>(SoftPath);
            if(!soft)
            {
                if(AssetDatabase.LoadMainAssetAtPath(SoftPath)) throw new InvalidOperationException(SoftPath);
                soft=new Material(meadow){name="LowMeadowSoft"};
                soft.SetColor("_BaseColor",tint);
                if(soft.HasProperty("_Color")) soft.SetColor("_Color",tint);
                AssetDatabase.CreateAsset(soft,SoftPath);
            }
            else if(soft.GetColor("_BaseColor")!=tint || (soft.HasProperty("_Color") && soft.GetColor("_Color")!=tint))
            {
                soft.SetColor("_BaseColor",tint);
                if(soft.HasProperty("_Color")) soft.SetColor("_Color",tint);
                EditorUtility.SetDirty(soft);
            }
            AssetDatabase.SaveAssetIfDirty(soft);
            return soft;
        }

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Apply COLOR02 - Low meadow")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Use one saved scene in Edit Mode after compilation.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=GeographyAuthoring.WorkingScene)
                scene=EditorSceneManager.OpenScene(GeographyAuthoring.WorkingScene,OpenSceneMode.Single);
            var land=scene.GetRootGameObjects().Single(r=>r.name==GeographyAuthoring.LandRoot);
            var meadow=AssetDatabase.LoadAssetAtPath<Material>(MeadowPath);
            var deep=AssetDatabase.LoadAssetAtPath<Material>(DeepPath);
            if(!meadow || !deep) throw new InvalidOperationException("Locked meadow materials missing.");
            var soft=GetOrCreate(meadow,deep);
            int changed=0,already=0,renderers=0;
            foreach(var renderer in land.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots=renderer.sharedMaterials;
                bool modified=false;
                for(int i=0;i<slots.Length;i++)
                {
                    if(slots[i]==soft) { already++;continue; }
                    if(slots[i]!=deep) continue;
                    slots[i]=soft;changed++;modified=true;
                }
                if(!modified) continue;
                renderer.sharedMaterials=slots;EditorUtility.SetDirty(renderer);renderers++;
            }
            if(changed+already==0) throw new InvalidOperationException("No low meadow material slots found on F ground.");
            if(changed>0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save F scene.");
            }
            Debug.Log($"F COLOR02: {changed} replaced slots on {renderers} renderers, {already} already soft. Ground meshes unchanged.");
        }
    }
}
