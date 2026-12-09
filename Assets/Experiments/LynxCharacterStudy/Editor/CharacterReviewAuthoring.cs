using System;
using System.Linq;
using AirCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace LynxCharacterStudy
{
    public static class CharacterReviewAuthoring
    {
        public const string Root="Assets/Experiments/LynxCharacterStudy";
        public const string Review=Root+"/Lynx_Character_Review.unity";
        const string Working="Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";
        const string Combat="Assets/_Project/Prefabs/Aircraft/PlayerLynx_Combat.prefab";
        static readonly string[] Slots={"Hull","Wing","Dark","Glass","Mark"};

        [MenuItem("Air Combat/Authoring/Lynx Character Study/Bake and open review")]
        public static void Bake()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Use saved scenes in Edit Mode after compilation.");
            if(!AssetDatabase.IsValidFolder(Root+"/Models")) AssetDatabase.CreateFolder(Root,"Models");
            var template=AssetDatabase.LoadAssetAtPath<GameObject>(Combat).GetComponentInChildren<JetChassis>(true);
            var baseline=VisualSlots(template).Select(f=>f.sharedMesh).ToArray();
            var models=new LynxCharacterReview.Choice[6];
            models[0]=new LynxCharacterReview.Choice{label="PF02 Lynx",parts=baseline};
            for(int i=0;i<5;i++)
            {
                string name=CharacterAirframes.Names[i], folder=Root+"/Models/"+name;
                if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root+"/Models",name);
                var parts=CharacterAirframes.Build(i);
                for(int j=0;j<parts.Length;j++)
                {
                    parts[j].name=Slots[j];
                    string path=folder+"/"+Slots[j]+".asset";
                    var persistent=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!persistent) AssetDatabase.CreateAsset(parts[j],path);
                    else
                    {
                        persistent.Clear();
                        persistent.name=Slots[j];
                        persistent.vertices=parts[j].vertices;
                        persistent.triangles=parts[j].triangles;
                        persistent.normals=parts[j].normals;
                        persistent.bounds=parts[j].bounds;
                        Object.DestroyImmediate(parts[j]);
                        parts[j]=persistent;EditorUtility.SetDirty(persistent);AssetDatabase.SaveAssetIfDirty(persistent);
                    }
                }
                var chassis=Object.Instantiate(template.gameObject);
                try
                {
                    chassis.name=name;
                    var slots=VisualSlots(chassis.GetComponent<JetChassis>());
                    for(int j=0;j<slots.Length;j++) slots[j].sharedMesh=parts[j];
                    if(!PrefabUtility.SaveAsPrefabAsset(chassis,folder+"/"+name+".prefab")) throw new Exception(name);
                }
                finally{Object.DestroyImmediate(chassis);}
                models[i+1]=new LynxCharacterReview.Choice{label=name,parts=parts};
            }
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Review) && !AssetDatabase.CopyAsset(Working,Review)) throw new Exception(Review);
            var scene=EditorSceneManager.OpenScene(Review);
            var player=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FlightController>(true))
                .Single(f=>f.Visual && f.Visual.GetComponentInChildren<JetChassis>(true));
            var live=player.Visual.GetComponentInChildren<JetChassis>(true);
            var review=player.GetComponent<LynxCharacterReview>() ?? player.gameObject.AddComponent<LynxCharacterReview>();
            var liveSlots=VisualSlots(live);
            models[0].parts=liveSlots.Select(f=>f.sharedMesh).ToArray();
            review.Bind(liveSlots,models);
            EditorUtility.SetDirty(review);
            PrefabUtility.RecordPrefabInstancePropertyModifications(review);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new Exception(Review);
        }

        static MeshFilter[] VisualSlots(JetChassis chassis)
        {
            if(!chassis.HasRequiredSockets) throw new Exception("Incomplete Lynx socket rig");
            var filters=chassis.transform.Find("PF02_Lynx").GetComponentsInChildren<MeshFilter>(true);
            return Slots.Select(s=>{
                var f=filters.Single(x=>x.GetComponent<MeshRenderer>().sharedMaterial.name=="PF02_"+s || x.transform.parent.name=="Lynx_"+s);
                var matrix=chassis.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                if(!matrix.isIdentity && (matrix.MultiplyPoint3x4(Vector3.one)-Vector3.one).sqrMagnitude>.000001f)
                    throw new Exception("Unexpected PF02 part transform "+s);
                return f;
            }).ToArray();
        }
    }
}
