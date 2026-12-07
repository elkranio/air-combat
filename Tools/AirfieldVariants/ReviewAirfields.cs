#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ReviewAirfields
{
    private const string PlayCheck = "AirfieldVariants.PlayCheck";
    private static readonly string[] ScenePaths =
    {
        "Assets/Experiments/VerdantAirfield/Verdant Airfield.unity",
        "Assets/Experiments/VerdantAirfieldArcade/Verdant Airfield - Arcade.unity",
        "Assets/Experiments/GremlinDispatch/Gremlin Dispatch - After Hours.unity",
    };

    public static void BuildAndCapture()
    {
        Build("VerdantAirfieldArcade", "Verdant Airfield - Arcade");
        Build("GremlinDispatch", "Gremlin Dispatch - After Hours");
        Capture("VerdantAirfield", "Verdant Airfield");
    }

    private static void Build(string folder, string sceneName)
    {
        Type type = Type.GetType($"{folder}.AirfieldAuthoring, {folder}.Authoring", true);
        type.GetMethod("Build").Invoke(null, null);
        Capture(folder, sceneName);
    }

    public static void VerifyPlay()
    {
        SessionState.SetString(PlayCheck + ".Pipeline", AssetDatabase.GetAssetPath(QualitySettings.renderPipeline));
        SessionState.SetInt(PlayCheck, 0);
        OpenForPlay(0);
    }

    [InitializeOnLoadMethod]
    private static void WatchPlay() => EditorApplication.playModeStateChanged += CheckPlayState;

    private static void CheckPlayState(PlayModeStateChange state)
    {
        int index = SessionState.GetInt(PlayCheck, -1);
        if (index < 0) return;
        try
        {
            string path = ScenePaths[index];
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                string profile = Path.GetDirectoryName(path).Replace('\\', '/') + "/Rendering/Airfield URP.asset";
                if (AssetDatabase.GetAssetPath(QualitySettings.renderPipeline) != profile)
                    throw new InvalidOperationException($"Play mode did not apply {profile}.");
                Debug.Log($"Play mode confirmed for {path}");
                OnNextUpdate(() => EditorApplication.isPlaying = false);
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string expected = SessionState.GetString(PlayCheck + ".Pipeline", "");
                if (AssetDatabase.GetAssetPath(QualitySettings.renderPipeline) != expected)
                    throw new InvalidOperationException($"Exiting {path} did not restore the project render profile.");
                if (index + 1 == ScenePaths.Length)
                {
                    SessionState.EraseInt(PlayCheck);
                    EditorApplication.Exit(0);
                    return;
                }
                SessionState.SetInt(PlayCheck, index + 1);
                OnNextUpdate(() => OpenForPlay(index + 1));
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            SessionState.EraseInt(PlayCheck);
            EditorApplication.Exit(1);
        }
    }

    private static void OpenForPlay(int index)
    {
        EditorSceneManager.OpenScene(ScenePaths[index]);
        EditorApplication.isPlaying = true;
    }

    private static void OnNextUpdate(Action action)
    {
        void Run()
        {
            EditorApplication.update -= Run;
            action();
        }
        EditorApplication.update += Run;
    }

    private static void Capture(string folder, string sceneName)
    {
        string root = $"Assets/Experiments/{folder}";
        string path = $"{root}/{sceneName}.unity";
        var scene = EditorSceneManager.OpenScene(path);
        string[] dependencies = AssetDatabase.GetDependencies(path, true);
        if (dependencies.Any(item => item.StartsWith("Assets/") && !item.StartsWith(root + "/")))
            throw new InvalidOperationException($"Scene {sceneName} uses a shared project asset.");
        var nodes = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>()).ToArray();
        if (nodes.Any(node => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0))
            throw new InvalidOperationException($"Scene {sceneName} has a missing script.");
        var filters = nodes.Select(node => node.GetComponent<MeshFilter>()).Where(filter => filter != null).ToArray();
        if (filters.Any(filter => filter.sharedMesh == null))
            throw new InvalidOperationException($"Scene {sceneName} has a missing mesh.");
        Camera camera = nodes.Select(node => node.GetComponent<Camera>()).Single(view => view != null);
        if (!camera.orthographic || !Mathf.Approximately(camera.orthographicSize, 80) ||
            !Mathf.Approximately(camera.transform.eulerAngles.x, 50) ||
            !Mathf.Approximately(camera.transform.eulerAngles.y, 0) ||
            !Mathf.Approximately(camera.nearClipPlane, .3f) || !Mathf.Approximately(camera.farClipPlane, 700))
            throw new InvalidOperationException($"Scene {sceneName} lost its production camera settings.");

        RenderPipelineAsset previous = QualitySettings.renderPipeline;
        var profile = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>($"{root}/Rendering/Airfield URP.asset");
        var daylight = nodes.Single(node => node.name == "Daylight");
        var binding = daylight.GetComponents<MonoBehaviour>().Single();
        if (new SerializedObject(binding).FindProperty("profile").objectReferenceValue != profile)
            throw new InvalidOperationException($"Scene {sceneName} has an invalid render profile.");
        if (QualitySettings.renderPipeline == profile)
            throw new InvalidOperationException($"Scene {sceneName} applied its Play profile in edit mode.");

        var target = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            QualitySettings.renderPipeline = profile;
            target.Create();
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Airfield Previews");
            File.WriteAllBytes(Path.Combine("Airfield Previews", sceneName + ".png"), image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = null;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            QualitySettings.renderPipeline = previous;
        }
        Debug.Log($"{sceneName}: scene-local assets, verified production camera, {filters.Length} meshes, {filters.Sum(f => f.sharedMesh.triangles.Length / 3)} triangles.");
    }
}
#endif
