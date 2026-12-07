using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class ArchAuthoringProbe
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root+"Scenes/Sandboxes/CombatSandbox.unity";

        public static void Run()
        {
            string output = RegressionWorkspace.RequireOutputDirectory();
            ArchSmoke.RunAudits();
            var original = File.ReadAllBytes(ScenePath);
            try
            {
                Verify(typeof(JackalCombatAuthoring),CombatSandboxEncounter.SandboxMode.Jackal,original,output,
                    ("jackalPrefab",Root+"Prefabs/Aircraft/Jackal.prefab"));
                Verify(typeof(JdamSandboxAuthoring),CombatSandboxEncounter.SandboxMode.Jdam,original,output,
                    ("jdamPicketPrefab",Root+"Prefabs/Environment/SAM01_Picket_Mobile.prefab"),
                    ("jdamWarehousePrefab",Root+"Prefabs/Environment/BD01_SupplyWarehouse.prefab"),
                    ("jdamBuildingPrefab",Root+"Prefabs/Environment/PG02_ControlBuilding.prefab"));
                Verify(typeof(ViperCombatAuthoring),CombatSandboxEncounter.SandboxMode.Viper,original,output,
                    ("viperPrefab",Root+"Prefabs/Aircraft/Viper.prefab"),
                    ("viperRocketPrefab",Root+"Prefabs/Aircraft/ViperRocket.prefab"));
                Debug.Log("ARCH F02 authored menu contracts PASS.");
            }
            finally { Restore(original); }
        }

        private static void Verify(Type installer,CombatSandboxEncounter.SandboxMode mode,byte[] baseline,string output,
            params (string field,string path)[] assignments)
        {
            Restore(baseline);
            var menu=installer.GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic);
            menu.Invoke(null,null);
            var scene=SceneManager.GetActiveScene();
            Require(scene.path==ScenePath,"Menu did not open the saved CombatSandbox.");
            var encounter=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatSandboxEncounter>(true)).Single();
            Require(Selection.activeGameObject==encounter.gameObject && !scene.isDirty,"Menu did not save and select its encounter.");
            var fields=new SerializedObject(encounter);
            Require(fields.FindProperty("mode").intValue==(int)mode,"Wrong selected sandbox mode.");
            foreach(var assignment in assignments)
                Require(AssetDatabase.GetAssetPath(fields.FindProperty(assignment.field).objectReferenceValue)==assignment.path,
                    "Wrong prefab assignment: "+assignment.field);
            byte[] written=File.ReadAllBytes(ScenePath);
            File.WriteAllBytes(Path.Combine(output,$"F02-{mode}.unity"),written);
            menu.Invoke(null,null);
            Require(written.SequenceEqual(File.ReadAllBytes(ScenePath)),"Second save changed scene bytes.");
            using var sha=SHA256.Create();
            Debug.Log($"ARCH F02 {mode} fields={string.Join(",",assignments.Select(a=>a.field))} save={BitConverter.ToString(sha.ComputeHash(written))}");

            new GameObject("ARCH duplicate encounter").AddComponent<CombatSandboxEncounter>();
            Require(EditorSceneManager.SaveScene(scene),"Disposable invalid encounter could not be saved.");
            byte[] invalid=File.ReadAllBytes(ScenePath);
            bool rejected=false;
            void MatchError(string log, string trace, LogType type)
            {
                if(type==LogType.Error && (log.Contains("encounter") || log.Contains("model"))) rejected=true;
            }
            Application.logMessageReceived += MatchError;
            try { menu.Invoke(null,null); }
            finally { Application.logMessageReceived -= MatchError; }
            Require(rejected && invalid.SequenceEqual(File.ReadAllBytes(ScenePath)),
                "Duplicate encounters did not give a stable rejection.");
        }

        private static void Restore(byte[] bytes)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            File.WriteAllBytes(ScenePath,bytes);
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void Require(bool good,string message)
        {
            if(!good) throw new InvalidOperationException(message);
        }
    }
}
