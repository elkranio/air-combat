using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Approval pass, NOT a new modeling pass. Copy the exact saved 09A mesh,
    // never regenerate it or derive it from rejected foothill experiments.
    public static class RidgeAcceptedAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/Ridge09GreenDividerSandbox.unity";
        public const string Destination = Base + "Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/RidgeAcceptedGreenDivider";
        const string SourceMesh = Parent + "/Ridge09GreenDivider/RIDGE09_OriginalSnow.asset";
        const string AcceptedMesh = Art + "/RIDGE_Accepted.asset";
        static void Require(bool good, string why)
        { if (!good) throw new InvalidOperationException("RIDGE_ACCEPT01: " + why); }

        [MenuItem("Air Combat/Authoring/Rocks/RIDGE_ACCEPT01 - Accepted green divider")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compile/import.");
            Require(SceneManager.sceneCount==1,"open exactly one scene.");
            Require(initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path),"open a saved scene.");
            Require(!initial.isDirty,"save or explicitly discard current scene changes first; no automatic save.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {
                EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                Debug.Log("RIDGE_ACCEPT01: opened existing reference; not regenerated.");return;
            }
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved RIDGE09 source missing.");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Source,Destination),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var control=roots.Single(r=>r.GetComponent<Ridge09Comparison>());
                var ridge=roots.Single(r=>r.name=="RIDGE09 / Variant OriginalSnow");
                var discard=new[]{roots.Single(r=>r.name=="RIDGE09 / Variant SummitCaps"),roots.Single(r=>r.name=="RIDGE09 / Variant ValleyTongues")};
                var mf=ridge.GetComponent<MeshFilter>();var mr=ridge.GetComponent<MeshRenderer>();
                var rock=ridge.GetComponent<RadarTerrainObstacle>();
                var source=mf.sharedMesh;var materials=mr.sharedMaterials;
                Require(source&&source.isReadable&&AssetDatabase.GetAssetPath(source)==SourceMesh&&rock,"unexpected 09A mesh or obstacle.");
                Require(ridge.transform.position==Vector3.zero&&ridge.transform.rotation==Quaternion.identity&&ridge.transform.localScale==Vector3.one,"unexpected world transform.");
                Require(source.vertexCount==2304&&source.subMeshCount==5&&Enumerable.Range(0,source.subMeshCount).Sum(i=>source.GetTriangles(i).Length)==2304,"unexpected saved 09A topology; do not silently substitute a different study.");
                Require(materials.Length==source.subMeshCount&&materials.All(m=>m)&&materials[2].name.Contains("B3")&&materials[3].name.Contains("Snow"),"expected B3, original snow and all ground slots.");
                var sunRoot=roots.Single(r=>r.name=="M01 reference sun");
                var sun=sunRoot.GetComponent<Light>();var lightData=sunRoot.GetComponent<UniversalAdditionalLightData>();
                Require(sun&&sun.type==LightType.Directional&&lightData,"missing M01 review sun.");
                var player=roots.Single(r=>r.GetComponent<JetAssembly>());var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.activeInHierarchy,"missing review cheats.");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                Require(!roots.SelectMany(r=>r.GetComponentsInChildren<WallRadarSnapshot>(true)).Any(),"unexpected previous standalone snapshot.");

                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"RidgeAcceptedGreenDivider")),"art folder creation failed.");folder=true;
                Require(AssetDatabase.CopyAsset(SourceMesh,AcceptedMesh),"native mesh copy failed.");
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(AcceptedMesh);
                Require(mesh&&mesh.isReadable&&mesh.vertices.SequenceEqual(source.vertices)&&mesh.normals.SequenceEqual(source.normals)&&mesh.subMeshCount==source.subMeshCount,"copy changed vertices/normals/material slots.");
                for(int i=0;i<mesh.subMeshCount;i++)Require(mesh.GetTriangles(i).SequenceEqual(source.GetTriangles(i)),"copy changed face indices/slots.");
                mf.sharedMesh=mesh;
                // Copy palette assets so a later experiment cannot accidentally
                // edit the accepted mountain through a shared rock/snow material.
                var copies=new Material[materials.Length];
                for(int i=0;i<materials.Length;i++)
                {
                    var original=materials[i];var path=AssetDatabase.GetAssetPath(original);
                    string target=Art+"/Slot_"+i.ToString("D2")+".mat";
                    Require(!string.IsNullOrEmpty(path)&&AssetDatabase.CopyAsset(path,target),"material copy failed: "+original.name);
                    copies[i]=AssetDatabase.LoadAssetAtPath<Material>(target);
                    Require(copies[i]&&copies[i].shader==original.shader,"material copy missing or shader changed.");
                }
                mr.sharedMaterials=copies;mr.receiveShadows=true;
                Object.DestroyImmediate(control);foreach(var r in discard)Object.DestroyImmediate(r);
                ridge.name="RIDGE / Accepted 09A";ridge.SetActive(true);
                new Wall02MeshSculpt(mf,ridge.transform).Validate("RIDGE_ACCEPT01 closed exterior");
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()==1,"expected exactly one obstacle, including inactive.");
                var lightProps=new SerializedObject(lightData);var usePipeline=lightProps.FindProperty("m_UsePipelineSettings");
                Require(usePipeline!=null,"URP light bias override field missing.");usePipeline.boolValue=false;lightProps.ApplyModifiedPropertiesWithoutUndo();
                sun.shadowBias=.30f;sun.shadowNormalBias=0f;EditorUtility.SetDirty(sun);EditorUtility.SetDirty(lightData);
                // Normal collision on by default. Keep the existing editor-only
                // flight review conveniences; no variant/palette/snow hotkeys.
                var props=new SerializedObject(cheats);
                foreach(var key in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
                {var p=props.FindProperty(key);Require(p!=null,"missing cheat "+key);p.boolValue=key!="noClip";}
                props.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                flight.ConfigureReviewName("RIDGE / ACCEPTED 09A");flight.gameObject.name="RIDGE accepted flight session";EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var edges,out var fill,out int count)&&count==1&&edges.Length>=6&&fill.Length>=3;
                Require(exact&&edges.Length%2==0&&fill.Length%3==0,"exact Y78 bake failed; reference not saved (no grid fallback for approval).");
                var snap=new GameObject("RIDGE / Exact radar snapshot").AddComponent<WallRadarSnapshot>();
                snap.Configure(78f,edges,fill,new[]{rock},new[]{mf},false);EditorUtility.SetDirty(snap);
                var probe=new GameObject("RIDGE / Collision probes").AddComponent<RidgeAcceptedProbes>();probe.Configure(rock,cheats);EditorUtility.SetDirty(probe);
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated accepted reference.");saved=true;
                Selection.activeGameObject=ridge;
                Debug.Log($"RIDGE_ACCEPT01: saved exact 09A, 768 triangles, 5 slots, B3, original snow, normal collision ON, sun bias .30/0, exact Y78 radar {edges.Length/2} edges / {fill.Length/3} triangles. F9/F10 diagnostic only. Sources unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(Destination);if(folder)AssetDatabase.DeleteAsset(Art);}
                throw;
            }
        }
    }
}
