using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class Mission04Water06Authoring
    {
        const string Root = "Assets/_Project/";
        const string Folder = Root + "Art/Environment/Mission04_BridgeOperation/";
        const string MaterialPath = Folder + "Water06.mat";
        const string RiverPath = Folder + "Water09.mat";

        private enum Surface { Flat, Textured, River }

        [MenuItem("Air Combat/Missions/M04 - Apply WATER06 Surface")]
        static void Apply() => SetSurface(Surface.Textured);
        [MenuItem("Air Combat/Missions/M04 - Apply WATER09 River")]
        static void ApplyRiver() => SetSurface(Surface.River);
        [MenuItem("Air Combat/Missions/M04 - Restore WATER04 Surface")]
        static void Restore() => SetSurface(Surface.Flat);
        static void SetSurface(Surface surface)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != Root + "Scenes/Mission04_BridgeOperation.unity") { Debug.LogError("Open M04 first."); return; }
            MeshRenderer renderer = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "M04 Water04")
                    {
                        if (renderer != null) { Debug.LogError("Multiple water objects; unchanged."); return; }
                        renderer = t.GetComponent<MeshRenderer>();
                    }
            var original = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Water04.mat");
            var mat = surface == Surface.River ? AssetDatabase.LoadAssetAtPath<Material>(RiverPath) : original;
            if (!renderer || !original || !mat || !mat.shader || !mat.shader.isSupported)
            {
                Debug.LogError("M04 water renderer or requested material is unavailable.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool textured = surface == Surface.Textured;
            if (textured)
            {
                var lit = original.shader;
                mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (!mat) { mat = new Material(lit); AssetDatabase.CreateAsset(mat,MaterialPath); }
                mat.shader = lit;
                mat.SetColor("_BaseColor",original.GetColor("_BaseColor"));
                mat.SetFloat("_Metallic",0f); mat.SetFloat("_Smoothness",.68f);
                mat.SetFloat("_BumpScale",.85f); mat.SetFloat("_DetailNormalMapScale",.65f);
                mat.SetFloat("_DetailAlbedoMapScale",0f);
                mat.SetTexture("_BaseMap",MakeTexture("Water06_Tone",false,0));
                mat.SetTexture("_BumpMap",MakeTexture("Water06_Normal",true,0));
                mat.SetTexture("_DetailNormalMap",MakeTexture("Water06_Detail",true,1));
                mat.SetTextureScale("_BaseMap",new Vector2(32,32));
                mat.SetTextureScale("_DetailAlbedoMap",new Vector2(76,76));
                mat.EnableKeyword("_NORMALMAP"); mat.DisableKeyword("_DETAIL_MULX2"); mat.EnableKeyword("_DETAIL_SCALED");
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            Undo.RecordObject(renderer, "Water surface");
            renderer.sharedMaterial = mat;
            var trial = renderer.GetComponent<Mission04WaterPresetTrial>();
            if (trial) Undo.DestroyObjectImmediate(trial);
            var motion = renderer.GetComponent<Mission04WaterMotion>();
            if (textured && !motion) Undo.AddComponent<Mission04WaterMotion>(renderer.gameObject);
            if (!textured && motion) Undo.DestroyObjectImmediate(motion);
            renderer.SetPropertyBlock(null);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { Debug.LogError("M04 water scene save failed."); return; }
            Selection.activeGameObject = renderer.gameObject;
            Debug.Log($"M04 water material saved: {mat.name}.");
        }
        // Periodic directional wave field; integer frequencies make the textures seamless.
        static float Height(float u,float v,int variant)
        {
            float k = 2f*Mathf.PI;
            if (variant == 0)
                return .50f*Mathf.Sin(k*(2*u+3*v)+.8f*Mathf.Sin(k*(u-v)))
                    + .28f*Mathf.Sin(k*(5*u-v)+1.2f) + .18f*Mathf.Sin(k*(3*u-4*v)+2.1f);
            return .48f*Mathf.Sin(k*(3*u+2*v)+Mathf.Sin(k*(u+v)))
                + .27f*Mathf.Sin(k*(2*u-5*v)+.9f) + .17f*Mathf.Sin(k*(6*u+v)+2f);
        }
        static Texture2D MakeTexture(string name,bool normal,int variant)
        {
            const int n = 256;
            string path = Folder + name + ".png";
            var tex = new Texture2D(n,n,TextureFormat.RGBA32,false,true);
            var pixels = new Color[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                if (normal)
                {
                    float e=1f/n;
                    float dx=(Height(u+e,v,variant)-Height(u-e,v,variant))/(2*e);
                    float dy=(Height(u,v+e,variant)-Height(u,v-e,variant))/(2*e);
                    var p=new Vector3(-dx*.035f,-dy*.035f,1).normalized;
                    pixels[y*n+x]=new Color(p.x*.5f+.5f,p.y*.5f+.5f,p.z*.5f+.5f,1);
                }
                else
                {
                    float h=Height(u,v,0);
                    float tone=Mathf.Clamp01(.94f+.055f*h);
                    pixels[y*n+x]=new Color(tone,tone,tone,1);
                }
            }
            tex.SetPixels(pixels); tex.Apply(); File.WriteAllBytes(path,tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.convertToNormalmap=false; importer.sRGBTexture=false;
            importer.wrapMode=TextureWrapMode.Repeat; importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true; importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
