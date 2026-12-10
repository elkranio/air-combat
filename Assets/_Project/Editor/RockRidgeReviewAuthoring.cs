using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Independent art comparison. Original ROCK01 is a read-only lighting template.
    public static class RockRidgeReviewAuthoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/RockShapeReview01.unity";
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/RockRidgeReview02A.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string Art = Parent + "/RockRidgeReview02A";
        private const string SourceArt = Parent + "/RockShapeReview01";
        private const string Locked = "Assets/_Project/Art/Phase01VisualLock/Materials/";
        private const string Lynx = "Assets/_Project/Prefabs/Aircraft/PF02_Lynx.prefab";
        private static readonly string[] Labels = {"R1 / Long ridge", "R2 / Broken bend", "R3 / Canyon gate", "R4 / Anchor ridge"};
        private static readonly string[] MeshNames = {"R1_Long", "R2_Bend", "R3_Left", "R3_Right", "R4_Anchor"};

        [MenuItem("Air Combat/Authoring/Rocks/ROCK02A - Ridge language review")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK02A: use one clean saved scene in Edit Mode after compilation.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log("ROCK02A: existing saved review opened; no assets overwritten."); return;
            }
            Require<SceneAsset>(Source);
            if (AssetDatabase.IsValidFolder(Art) || Directory.Exists(Art) || File.Exists(ScenePath))
                throw new InvalidOperationException("ROCK02A: partial output already exists; inspect before retrying.");
            // Preflight source assets before touching scenes. Do not retain native
            // object handles across OpenScene(Single); the editor may unload them.
            CheckSourceAssets();
            var meshes = new Mesh[MeshNames.Length];
            string initialPath = initial.path;
            bool copied=false, folder=false, saved=false;
            Scene review=default;
            try
            {
                if (!AssetDatabase.CopyAsset(Source,ScenePath)) throw new InvalidOperationException("ROCK02A: copy of ROCK01 failed.");
                copied=true;
                review=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if (!review.IsValid() || !review.isLoaded || SceneManager.GetActiveScene()!=review || SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK02A: cannot open isolated copied review.");
                var roots=review.GetRootGameObjects();
                var old=roots.Select(r=>r.GetComponent<RockShapeReview>()).Single(c=>c);
                var camera=old.GetComponent<Camera>();
                var floor=roots.Single(r=>r.name=="Isolated Locked meadow");
                var names=new[]{"A1 / Broken ridge","A2 / Split crest","B1 / Limestone buttress","B2 / Fractured wall","C1 / Dipping strata","C2 / Terraced escarpment"};
                var obsolete=names.Select(n=>roots.Single(r=>r && r.name==n)).ToArray();
                if (!camera || roots.Length!=10 || !RenderSettings.sun)
                    throw new InvalidOperationException("ROCK02A: original review layout changed.");
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"RockRidgeReview02A")))
                    throw new InvalidOperationException("ROCK02A: could not create art folder.");
                folder=true;
                // OpenScene(Single) can destroy nonpersistent native Mesh objects.
                // Build only in the destination scene, then persist each mesh
                // immediately; no scene transition between construction and save.
                for(int i=0;i<meshes.Length;i++)
                {
                    var path=Art+"/"+MeshNames[i]+".asset";
                    meshes[i]=Build(i);
                    AssetDatabase.CreateAsset(meshes[i],path);
                    meshes[i]=Require<Mesh>(path);
                    if(!EditorUtility.IsPersistent(meshes[i]))
                        throw new InvalidOperationException("ROCK02A: mesh was not persisted: "+path);
                }
                // Reacquire all source assets after the scene switch/imports.
                var palette=Palette();
                var tree=Require<Mesh>(SourceArt+"/ReferencePine.asset");
                var treeMaterials=TreeMaterials();
                var lynx=Require<GameObject>(Lynx);
                // No subsequent search on the stale root array after deleting originals.
                Object.DestroyImmediate(old);
                foreach(var obsoleteRoot in obsolete) Object.DestroyImmediate(obsoleteRoot);
                floor.transform.localScale=new Vector3(245,1,245);
                camera.name="ROCK02A ridge camera"; camera.farClipPlane=3500f;
                var items=new Transform[4];
                var markerPositions=new[]{new Vector3(0,78,-145),new Vector3(0,78,-195),new Vector3(0,78,-190),new Vector3(0,78,-190)};
                for(int i=0;i<items.Length;i++)
                {
                    var root=new GameObject(Labels[i]); root.transform.position=new Vector3(i%2==0?-450:450,0,i<2?460:-460);items[i]=root.transform;
                    if(i==2)
                    {
                        AddMesh(root.transform,"Left canyon wall",meshes[2],palette,new Vector3(-90,0,0),Quaternion.Euler(0,90,0),Vector3.one);
                        AddMesh(root.transform,"Right canyon wall",meshes[3],palette,new Vector3(90,0,0),Quaternion.Euler(0,90,0),Vector3.one);
                    }
                    else AddMesh(root.transform,"Continuous ridge",meshes[i==3?4:i],palette,Vector3.zero,Quaternion.identity,Vector3.one);
                    var aircraft=(GameObject)PrefabUtility.InstantiatePrefab(lynx,review);
                    if(!aircraft) throw new InvalidOperationException("ROCK02A: aircraft reference could not instantiate.");
                    aircraft.name="Lynx / Y78 scale reference"; aircraft.transform.SetParent(root.transform,false);
                    aircraft.transform.localPosition=markerPositions[i];
                    // Sparse original-scale references outside the walls, not a nature bake.
                    for(int t=0;t<12;t++)
                    {
                        Vector3 p=i==2?new Vector3((t%2==0?-1:1)*(202+(t%3)*8),0,-235+t*38):new Vector3(-265+t*47,0,markerPositions[i].z-28-(t%3)*9);
                        AddMesh(root.transform,"Reference pine "+t,tree,treeMaterials,p,Quaternion.Euler(0,t*37,0),Vector3.one*(t%3==0?1.5f:1.15f));
                    }
                }
                var controller=camera.gameObject.AddComponent<RockRidgeReview>();
                controller.Configure(camera,items,Labels,markerPositions);
                EditorUtility.SetDirty(controller);
                if(review.GetRootGameObjects().Length!=8 || items.Any(t=>!t || t.gameObject.scene!=review || t.parent!=null) || obsolete.Any(r=>r))
                    throw new InvalidOperationException("ROCK02A: unexpected review root ownership.");
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(review) || !EditorSceneManager.SaveScene(review))
                    throw new InvalidOperationException("ROCK02A: save failed.");
                saved=true; Selection.activeGameObject=camera.gameObject;
                Debug.Log("ROCK02A: five closed meshes, four compositions. Play: 0 overview, 1–4 select, G game scale, WASD pan. Source and M01 unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    // Close only our staging copy; never save or overwrite the source.
                    if(review.IsValid() && review.isLoaded && SceneManager.GetActiveScene()==review)
                        EditorSceneManager.OpenScene(initialPath,OpenSceneMode.Single);
                    if(copied) AssetDatabase.DeleteAsset(ScenePath);
                    if(folder) AssetDatabase.DeleteAsset(Art);
                    foreach(var m in meshes) if(m && !EditorUtility.IsPersistent(m)) Object.DestroyImmediate(m);
                }
                throw;
            }
        }
        private static Material[] Palette() => new[] {Require<Material>(SourceArt+"/00_WeatheredFoot.mat"), Require<Material>(SourceArt+"/01_WarmStone.mat"), Require<Material>(SourceArt+"/02_LightStone.mat")};
        private static Material[] TreeMaterials() => new[] {"000_PineDeep__VISUAL02_.mat", "001_Pine__VISUAL02_.mat", "002_PineTip__VISUAL02_.mat", "003_Broadleaf__VISUAL02_.mat", "004_BroadleafTip__VISUAL02_.mat", "005_Bark__VISUAL02_.mat"}
            .Select(s=>Require<Material>(Locked+s)).ToArray();
        private static void CheckSourceAssets()
        {
            Palette(); TreeMaterials(); Require<Mesh>(SourceArt+"/ReferencePine.asset");
            var lynx=Require<GameObject>(Lynx);
            if(lynx.GetComponentsInChildren<MonoBehaviour>(true).Length!=0 || lynx.GetComponentsInChildren<Collider>(true).Length!=0)
                throw new InvalidOperationException("ROCK02A: Lynx reference must be render-only.");
        }
        private static T Require<T>(string path) where T:Object
        {var v=AssetDatabase.LoadAssetAtPath<T>(path);if(!v)throw new InvalidOperationException("ROCK02A: missing "+path);return v;}
        private static void AddMesh(Transform parent,string label,Mesh mesh,Material[] materials,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            var go=new GameObject(label);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=rotation;go.transform.localScale=scale;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }
        private static Mesh Build(int index)
        {
            var p=RockRidge02Geometry.Points[index];var f=RockRidge02Geometry.Faces[index];
            var v=new List<Vector3>(f.Length/4*3);var n=new List<Vector3>(v.Capacity);
            var sub=Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray();var edges=new Dictionary<(int,int),int>();
            double volume=0;
            void Edge(int a,int b){var key=(a,b);edges.TryGetValue(key,out int count);edges[key]=count+1;}
            if(f.Length%4!=0) throw new InvalidOperationException("ROCK02A: malformed face array.");
            for(int i=0;i<f.Length;i+=4)
            {
                int a=f[i],b=f[i+1],c=f[i+2],slot=f[i+3];
                if(a<0 || b<0 || c<0 || a>=p.Length || b>=p.Length || c>=p.Length || slot<0 || slot>=sub.Length)
                    throw new InvalidOperationException("ROCK02A: invalid face index.");
                Vector3 normal=Vector3.Cross(p[b]-p[a],p[c]-p[a]);
                if(normal.sqrMagnitude<.000001f)throw new InvalidOperationException("ROCK02A: degenerate face.");
                volume+=Vector3.Dot(p[a],Vector3.Cross(p[b],p[c]))/6.0;
                normal.Normalize();Edge(a,b);Edge(b,c);Edge(c,a);
                foreach(int j in new[]{a,b,c}) {sub[slot].Add(v.Count);v.Add(p[j]);n.Add(normal);}
            }
            if(volume<=0 || edges.Any(e=>e.Value!=1 || !edges.TryGetValue((e.Key.Item2,e.Key.Item1),out int opposite) || opposite!=1))
                throw new InvalidOperationException("ROCK02A: invalid closed oriented topology.");
            var m=new Mesh{name="ROCK02A_"+MeshNames[index]};m.SetVertices(v);m.SetNormals(n);m.subMeshCount=sub.Length;
            for(int i=0;i<sub.Length;i++)m.SetTriangles(sub[i],i,false);m.RecalculateBounds();return m;
        }
    }
}
