using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Six hand-shaped, closed cross-section cages. No generation in Play Mode.
    public static class RockShapeReviewAuthoring
    {
        private const string Mission = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/RockShapeReview01.unity";
        private const string Art = "Assets/_Project/Art/Environment/RockShapeReview01";
        private const string Locked = "Assets/_Project/Art/Phase01VisualLock/";
        private const string Lynx = "Assets/_Project/Prefabs/Aircraft/PF02_Lynx.prefab";
        private static readonly string[] Names = { "A1 / Broken ridge", "A2 / Split crest", "B1 / Limestone buttress", "B2 / Fractured wall", "C1 / Dipping strata", "C2 / Terraced escarpment" };
        private static readonly string[] Ids = { "A1", "A2", "B1", "B2", "C1", "C2" };
        private static readonly float[] X = { -120,-105,-81,-54,-27,0,27,54,81,105,120 };

        // Longitudinal stations: explicit crest height, centre offset, half width.
        // Profile controls the cross-section, not a random noise field.
        private sealed class Cage
        {
            internal readonly float[] h, center, width, z, y;
            internal Cage(float[] h, float[] center, float[] width, float[] z, float[] y)
            { this.h=h; this.center=center; this.width=width; this.z=z; this.y=y; }
        }
        private static readonly Cage[] Cages = {
            new Cage(new float[]{12,45,87,104,91,125,109,91,68,34,10}, new float[]{-8,-10,-14,-8,2,12,9,0,-9,-5,2}, new float[]{30,53,64,70,72,72,69,66,57,45,29},
                new float[]{-1,-.82f,-.61f,-.38f,-.16f,.03f,.20f,.43f,.65f,.84f,1}, new float[]{0,.10f,.30f,.58f,.81f,1,.85f,.67f,.42f,.17f,0}),
            new Cage(new float[]{13,48,105,125,96,79,91,119,108,48,12}, new float[]{6,3,-8,-14,-9,4,15,12,3,-5,-5}, new float[]{27,53,72,69,66,58,67,73,65,46,29},
                new float[]{-1,-.80f,-.55f,-.30f,-.10f,.12f,.29f,.49f,.69f,.86f,1}, new float[]{0,.13f,.32f,.64f,1,.90f,.72f,.60f,.45f,.13f,0}),
            new Cage(new float[]{15,67,94,121,125,106,119,101,83,62,15}, new float[]{0,-6,5,-4,9,-2,7,-4,5,0,0}, new float[]{31,55,73,64,75,60,74,63,69,49,32},
                new float[]{-1,-.86f,-.76f,-.68f,-.58f,-.34f,.02f,.37f,.63f,.83f,1}, new float[]{0,.14f,.37f,.69f,.88f,1,.94f,.77f,.47f,.17f,0}),
            new Cage(new float[]{16,74,111,125,96,120,105,125,78,65,16}, new float[]{9,-5,-13,4,12,-10,8,-9,4,9,0}, new float[]{28,55,68,74,57,76,58,73,61,51,29},
                new float[]{-1,-.88f,-.79f,-.65f,-.48f,-.25f,.03f,.33f,.61f,.84f,1}, new float[]{0,.16f,.54f,.80f,.98f,.88f,1,.78f,.51f,.18f,0}),
            new Cage(new float[]{13,40,82,106,125,119,110,93,76,41,12}, new float[]{-9,-7,-3,3,7,9,8,2,-5,-7,-5}, new float[]{31,49,63,73,73,70,68,65,58,48,30},
                new float[]{-1,-.83f,-.69f,-.50f,-.37f,-.16f,-.05f,.17f,.40f,.69f,1}, new float[]{0,.11f,.34f,.39f,.66f,.71f,.94f,1,.72f,.31f,0}),
            new Cage(new float[]{14,53,97,116,125,111,106,113,84,47,14}, new float[]{7,7,1,-7,-12,-6,5,12,10,3,-1}, new float[]{29,55,68,73,75,65,71,71,66,49,29},
                new float[]{-1,-.86f,-.68f,-.51f,-.36f,-.17f,.03f,.23f,.40f,.70f,1}, new float[]{0,.12f,.15f,.47f,.51f,.78f,.83f,1,.86f,.26f,0})
        };

        [MenuItem("Air Combat/Authoring/Rocks/ROCK01 - Install six shape studies")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK01: use one clean saved scene in Edit Mode after compilation.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log("ROCK01: existing saved review opened; no assets overwritten."); return;
            }
            if (AssetDatabase.IsValidFolder(Art) || System.IO.Directory.Exists(Art))
                throw new InvalidOperationException("ROCK01: output folder already exists without the review scene; inspect before retrying.");
            var meadow = Require<Material>(Locked+"Materials/006_Meadow__VISUAL03_.mat");
            var stone = Require<Material>(Locked+"Materials/028_Stone__VISUAL02_.mat");
            var woodland = Require<Mesh>(Locked+"Meshes/North_ridge_woodland.asset");
            var lynx = Require<GameObject>(Lynx);
            if (lynx.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 || lynx.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("ROCK01: expected render-only Lynx visual prefab.");
            var treeMaterials = new[] { "000_PineDeep__VISUAL02_.mat", "001_Pine__VISUAL02_.mat", "002_PineTip__VISUAL02_.mat", "003_Broadleaf__VISUAL02_.mat", "004_BroadleafTip__VISUAL02_.mat", "005_Bark__VISUAL02_.mat" }
                .Select(s=>Require<Material>(Locked+"Materials/"+s)).ToArray();
            var mission = initial.path == Mission ? initial : EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
            var sun = RenderSettings.sun;
            if (!sun) throw new InvalidOperationException("ROCK01: M01 has no approved sun.");
            var sourceCamera = mission.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c=>c.GetComponent<ArcadeCameraFollow>());
            var grade = mission.GetRootGameObjects().Single(r=>r.name=="Geography Study 02 / Daylight Clear").GetComponent<Volume>();
            if (!sourceCamera || !grade || !grade.sharedProfile) throw new InvalidOperationException("ROCK01: missing installed F lighting/camera.");
            var ambientMode=RenderSettings.ambientMode; var sky=RenderSettings.ambientSkyColor;
            var equator=RenderSettings.ambientEquatorColor; var ground=RenderSettings.ambientGroundColor;
            float intensity=RenderSettings.ambientIntensity; bool fog=RenderSettings.fog; var skybox=RenderSettings.skybox;
            // NewScene(Additive) failed to activate under the connected editor.
            // Capture M01 render settings while it is active, then create the review
            // as the only ordinary scene. Read component data from a preview copy.
            string sunName=sun.name;
            if(mission.isDirty) throw new InvalidOperationException("ROCK01: M01 became dirty while opening; save or resolve it before retrying.");
            Scene review=default, reference=default; bool folder=false, saved=false;
            try
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art/Environment", "RockShapeReview01"); folder=true;
                // Identical restrained warm-stone palette in every specimen. No material experiment yet.
                Material[] palette = {
                    Tint(stone,"00_WeatheredFoot",new Color(.44f,.38f,.29f)),
                    Tint(stone,"01_WarmStone",new Color(.57f,.50f,.40f)),
                    Tint(stone,"02_LightStone",new Color(.64f,.57f,.46f)),
                    Tint(stone,"03_Fracture",new Color(.48f,.42f,.34f)),
                    Tint(stone,"04_Ledge",new Color(.59f,.52f,.42f))
                };
                var meshes = new Mesh[6];
                for(int i=0;i<6;i++) { meshes[i]=Build(i); AssetDatabase.CreateAsset(meshes[i],Art+"/"+Ids[i]+".asset"); }
                var tree = ExtractTree(woodland); AssetDatabase.CreateAsset(tree,Art+"/ReferencePine.asset");
                review=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                if(!review.IsValid() || !review.isLoaded || SceneManager.GetActiveScene()!=review || SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK01: empty single review scene was not opened.");
                // The original scene is now closed, so its component handles are invalid.
                // Preview loading preserves the source values without making M01 active.
                reference=EditorSceneManager.OpenPreviewScene(Mission);
                if(!reference.IsValid() || !reference.isLoaded || SceneManager.GetActiveScene()!=review)
                    throw new InvalidOperationException("ROCK01: could not read M01 as an isolated preview.");
                var referenceRoots=reference.GetRootGameObjects();
                sun=referenceRoots.SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Single(l=>l.name==sunName && l.type==LightType.Directional);
                sourceCamera=referenceRoots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c=>c.GetComponent<ArcadeCameraFollow>());
                grade=referenceRoots.Single(r=>r.name=="Geography Study 02 / Daylight Clear").GetComponent<Volume>();
                if(!sourceCamera || !grade || !grade.sharedProfile)
                    throw new InvalidOperationException("ROCK01: reference camera or daylight volume missing.");
                var lightGo=new GameObject("M01 reference sun");
                lightGo.transform.rotation=sun.transform.rotation;
                var light=lightGo.AddComponent<Light>(); EditorUtility.CopySerialized(sun,light);
                if(sun.TryGetComponent<UniversalAdditionalLightData>(out var sd))
                    EditorUtility.CopySerialized(sd,lightGo.AddComponent<UniversalAdditionalLightData>());
                RenderSettings.sun=light; RenderSettings.ambientMode=ambientMode; RenderSettings.ambientSkyColor=sky;
                RenderSettings.ambientEquatorColor=equator; RenderSettings.ambientGroundColor=ground;
                RenderSettings.ambientIntensity=intensity; RenderSettings.fog=fog; RenderSettings.skybox=skybox;
                var volumeGo=new GameObject("M01 Daylight Clear"); volumeGo.layer=grade.gameObject.layer;
                var volume=volumeGo.AddComponent<Volume>(); volume.isGlobal=grade.isGlobal; volume.priority=grade.priority;
                volume.weight=grade.weight; volume.sharedProfile=grade.sharedProfile;
                var camGo=new GameObject("ROCK01 review camera"); var camera=camGo.AddComponent<Camera>();
                camera.CopyFrom(sourceCamera); camera.targetTexture=null; camera.rect=new Rect(0,0,1,1);
                camera.orthographic=true; camera.nearClipPlane=.1f; camera.farClipPlane=1800f;
                var sourceData=sourceCamera.GetUniversalAdditionalCameraData(); var camData=camera.GetUniversalAdditionalCameraData();
                camData.volumeLayerMask=sourceData.volumeLayerMask; camData.renderPostProcessing=sourceData.renderPostProcessing;
                camGo.tag="MainCamera";
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name="Isolated Locked meadow";
                Object.DestroyImmediate(floor.GetComponent<Collider>()); floor.transform.localScale=new Vector3(160,1,140);
                floor.GetComponent<MeshRenderer>().sharedMaterial=meadow;
                var items=new Transform[6];
                for(int i=0;i<6;i++)
                {
                    var root=new GameObject(Names[i]); root.transform.position=new Vector3((i%3-1)*380f,0,i<3?205f:-205f); items[i]=root.transform;
                    AddMesh(root.transform,"Closed rock / "+Ids[i],meshes[i],palette,Vector3.zero,Vector3.one);
                    // Same scale and placement in every display, no artificial tree-size variation across variants.
                    for(int t=0;t<5;t++)
                        AddMesh(root.transform,"Reference pine "+t,tree,treeMaterials,new Vector3(-105+t*9,0,-105+(t%2)*8),Vector3.one*(t%2==0?1.5f:1.15f));
                    var aircraft=(GameObject)PrefabUtility.InstantiatePrefab(lynx,review); aircraft.name="Lynx / Y78 scale reference";
                    aircraft.transform.SetParent(root.transform,false); aircraft.transform.localPosition=new Vector3(85,78,-91);
                }
                var controller=camGo.AddComponent<RockShapeReview>(); controller.Configure(camera,items,Names);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.ClosePreviewScene(reference)) throw new InvalidOperationException("ROCK01: could not close M01 reference preview.");
                reference=default;
                if(SceneManager.GetActiveScene()!=review || SceneManager.sceneCount!=1 ||
                    review.GetRootGameObjects().Length!=10 || items.Any(t=>t.gameObject.scene!=review))
                    throw new InvalidOperationException("ROCK01: unexpected review root ownership; refusing to save.");
                if(!EditorSceneManager.SaveScene(review,ScenePath)) throw new InvalidOperationException("ROCK01: review save failed.");
                saved=true; Selection.activeGameObject=camGo;
                Debug.Log("ROCK01: six saved closed meshes; "+string.Join(", ",meshes.Select(m=>m.name+" "+m.triangles.Length/3+" tris"))+". Play, 0/1–6/G. M01 unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(reference.IsValid() && reference.isLoaded) EditorSceneManager.ClosePreviewScene(reference);
                    // The single review is our own unsaved staging scene. Do not
                    // close a user scene or save any of the failed staging objects.
                    if(review.IsValid() && review.isLoaded && SceneManager.GetActiveScene()==review)
                        EditorSceneManager.OpenScene(Mission,OpenSceneMode.Single);
                    if(folder) AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }

        private const string SecondScene = "Assets/_Project/Scenes/Sandboxes/RockShapeReview01B.unity";
        private const string SecondArt = "Assets/_Project/Art/Environment/RockShapeReview01B";

        [MenuItem("Air Combat/Authoring/Rocks/ROCK01B - Install irregular shape studies")]
        public static void InstallSecondPass()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK01B: use one clean saved scene in Edit Mode after compilation.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SecondScene))
            {
                EditorSceneManager.OpenScene(SecondScene, OpenSceneMode.Single);
                Debug.Log("ROCK01B: existing saved review opened; no assets overwritten."); return;
            }
            Require<SceneAsset>(ScenePath); // ROCK01A must have completed successfully.
            if (AssetDatabase.IsValidFolder(SecondArt) || System.IO.Directory.Exists(SecondArt) || System.IO.File.Exists(SecondScene))
                throw new InvalidOperationException("ROCK01B: partial output already exists; inspect before retrying.");
            string initialPath = initial.path;
            bool folder = false, copied = false, saved = false;
            Scene review = default;
            try
            {
                // Copy only the existing isolated review, not M01. Keep its exact sun,
                // exposure, palette, tree reference, and camera settings for A/B comparison.
                if (!AssetDatabase.CopyAsset(ScenePath, SecondScene))
                    throw new InvalidOperationException("ROCK01B: could not copy the original saved review.");
                copied = true;
                review = EditorSceneManager.OpenScene(SecondScene, OpenSceneMode.Single);
                if (!review.IsValid() || !review.isLoaded || SceneManager.GetActiveScene() != review)
                    throw new InvalidOperationException("ROCK01B: could not open the review copy.");
                var roots = review.GetRootGameObjects();
                var controller = roots.Select(r => r.GetComponent<RockShapeReview>()).Single(c => c);
                var camera = controller.GetComponent<Camera>();
                var oldIndices = new[] { 0, 2, 3 }; // A1, B1, B2 only
                // Resolve ALL specimen handles while the copied scene is intact.
                // DestroyImmediate invalidates Unity object handles even when an
                // ordinary managed array still retains them. Never enumerate that
                // original root snapshot by name after the first destruction.
                var allSpecimens = Names.Select(name => roots.Single(r => r && r.name == name)).ToArray();
                var sourceRoots = oldIndices.Select(i => allSpecimens[i]).ToArray();
                var obsoleteRoots = new[] { allSpecimens[1], allSpecimens[4], allSpecimens[5] };
                // Transform.Find treats '/' as a hierarchy separator. ROCK01 uses
                // a literal slash in its direct-child names, not nested transforms.
                var filters = new MeshFilter[oldIndices.Length];
                var palette = new[] { "00_WeatheredFoot", "01_WarmStone", "02_LightStone", "03_Fracture", "04_Ledge" }
                    .Select(n => Require<Material>(Art + "/" + n + ".mat")).ToArray();
                if (!camera) throw new InvalidOperationException("ROCK01B: review camera missing.");
                for (int j = 0; j < oldIndices.Length; j++)
                {
                    string id = Ids[oldIndices[j]];
                    string label = "Closed rock / " + id;
                    var matches = sourceRoots[j].transform.Cast<Transform>().Where(t => t.name == label).ToArray();
                    if (matches.Length != 1)
                        throw new InvalidOperationException($"ROCK01B: expected exactly one direct child '{label}', found {matches.Length}.");
                    var child = matches[0];
                    var mesh = Require<Mesh>(Art + "/" + id + ".asset");
                    if (!child.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh != mesh)
                        throw new InvalidOperationException($"ROCK01B: source mesh binding changed on {label}.");
                    if (!child.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterials.SequenceEqual(palette))
                        throw new InvalidOperationException($"ROCK01B: source palette binding changed on {label}.");
                    filters[j] = filter;
                }
                if (roots.Length != 10 || sourceRoots.Any(r => r.transform.parent != null))
                    throw new InvalidOperationException("ROCK01B: unexpected original review layout.");
                string guid = AssetDatabase.CreateFolder("Assets/_Project/Art/Environment", "RockShapeReview01B");
                if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("ROCK01B: could not create art folder.");
                folder = true;
                var items = new Transform[3];
                for (int i=0; i<items.Length; i++)
                {
                    var mesh = RockShapeReviewDegrid.Build(i);
                    AssetDatabase.CreateAsset(mesh, SecondArt + "/" + RockShapeReviewDegrid.Ids[i] + ".asset");
                    var root = sourceRoots[i]; root.name = RockShapeReviewDegrid.Names[i];
                    root.transform.position = new Vector3((i-1)*330f,0,0);
                    filters[i].sharedMesh = mesh;
                    filters[i].name = "Closed rock / " + RockShapeReviewDegrid.Ids[i];
                    items[i] = root.transform;
                    Debug.Log($"ROCK01B: {mesh.name}, {mesh.triangles.Length/3} triangles, bounds {mesh.bounds.size}.");
                }
                // Rebind the controller before removing the three retired specimens.
                controller.Configure(camera, items, RockShapeReviewDegrid.Names, "ROCK01B");
                EditorUtility.SetDirty(controller);
                foreach (var obsolete in obsoleteRoots) Object.DestroyImmediate(obsolete);
                var remainingRoots = review.GetRootGameObjects();
                if (remainingRoots.Length != 7 || !controller || !camera ||
                    items.Any(t => !t || t.gameObject.scene != review || t.parent != null) ||
                    obsoleteRoots.Any(r => r))
                    throw new InvalidOperationException("ROCK01B: unexpected review root ownership after removing retired specimens.");
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.MarkSceneDirty(review) || !EditorSceneManager.SaveScene(review))
                    throw new InvalidOperationException("ROCK01B: review save failed.");
                saved = true; Selection.activeGameObject = controller.gameObject;
                Debug.Log("ROCK01B: three irregular shape studies saved. Play / 0, 1–3, G. ROCK01 and M01 unchanged.");
            }
            catch
            {
                if (!saved)
                {
                    if (review.IsValid() && review.isLoaded && SceneManager.GetActiveScene() == review)
                        EditorSceneManager.OpenScene(initialPath, OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(SecondScene);
                    if (folder) AssetDatabase.DeleteAsset(SecondArt);
                }
                throw;
            }
        }

        private static T Require<T>(string path) where T:Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path); if(!a) throw new InvalidOperationException("Missing "+path); return a; }
        private static Material Tint(Material source,string label,Color c)
        {
            var m=new Material(source){name=label}; if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",c);
            if(m.HasProperty("_Color")) m.SetColor("_Color",c); AssetDatabase.CreateAsset(m,Art+"/"+label+".mat"); return m;
        }
        private static void AddMesh(Transform parent,string label,Mesh mesh,Material[] materials,Vector3 position,Vector3 scale)
        {
            var o=new GameObject(label); o.transform.SetParent(parent,false); o.transform.localPosition=position; o.transform.localScale=scale;
            o.AddComponent<MeshFilter>().sharedMesh=mesh; o.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }

        private static Mesh ExtractTree(Mesh source)
        {
            if(source.subMeshCount!=6 || !source.isReadable) throw new InvalidOperationException("ROCK01: locked woodland layout changed.");
            var bark=source.GetTriangles(5).Distinct().OrderBy(i=>i).ToArray();
            int end=1; while(end<bark.Length && bark[end]==bark[end-1]+1) end++;
            if(end>=bark.Length || bark[0]!=0 || bark[end]!=138) throw new InvalidOperationException("ROCK01: first locked pine range changed.");
            var v=source.vertices.Take(138).ToArray(); var n=source.normals.Take(138).ToArray();
            var origin=new Vector3((v.Min(p=>p.x)+v.Max(p=>p.x))*.5f,v.Min(p=>p.y),(v.Min(p=>p.z)+v.Max(p=>p.z))*.5f);
            for(int i=0;i<v.Length;i++) v[i]-=origin;
            var m=new Mesh{name="ROCK01 / Locked pine",vertices=v,normals=n,subMeshCount=6};
            for(int s=0;s<6;s++)
            {
                var indices=source.GetTriangles(s); var keep=new List<int>();
                for(int i=0;i<indices.Length;i+=3) if(indices[i]<138 && indices[i+1]<138 && indices[i+2]<138)
                    {keep.Add(indices[i]);keep.Add(indices[i+1]);keep.Add(indices[i+2]);}
                m.SetTriangles(keep,s,false);
            }
            m.RecalculateBounds(); return m;
        }

        private static Mesh Build(int variant)
        {
            Cage c=Cages[variant]; int rows=X.Length, columns=c.z.Length, count=rows*columns;
            var points=new Vector3[count*2];
            int P(int i,int j)=>i*columns+j;
            for(int i=0;i<rows;i++) for(int j=0;j<columns;j++)
            {
                float z=c.center[i]+c.width[i]*c.z[j];
                // Small coherent variations within the mid-band, leaving all ridgelines legible.
                float wave=(j==0||j==columns-1||c.y[j]>=.99f)?0f:Mathf.Sin(i*.91f+j*.67f+variant*.8f)*Mathf.Sin(j*Mathf.PI/(columns-1))*2.2f;
                float h=Mathf.Max(.35f,c.h[i]*c.y[j]+wave);
                points[P(i,j)]=new Vector3(X[i],h,z); points[count+P(i,j)]=new Vector3(X[i],-4f,z);
            }
            var v=new List<Vector3>(); var normal=new List<Vector3>(); var slots=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            var edges=new Dictionary<(int,int),int>();
            void Edge(int a,int b){var key=a<b?(a,b):(b,a); edges.TryGetValue(key,out int n);edges[key]=n+1;}
            void Tri(int a,int b,int d,int slot)
            {
                Vector3 n=Vector3.Cross(points[b]-points[a],points[d]-points[a]);
                if(n.sqrMagnitude<.000001f) throw new InvalidOperationException("ROCK01: degenerate face "+Ids[variant]);
                Edge(a,b);Edge(b,d);Edge(d,a); int k=v.Count; n.Normalize();
                v.Add(points[a]);v.Add(points[b]);v.Add(points[d]);normal.Add(n);normal.Add(n);normal.Add(n);
                slots[slot].Add(k);slots[slot].Add(k+1);slots[slot].Add(k+2);
            }
            int Slot(int i,int j)
            {
                if(j==0 || j==columns-2) return 0;
                if(variant>=4 && (j==2||j==4||j==6)) return 4; // coherent shelf bands
                if(variant>=2 && variant<4 && (j==2||j==3) && i%3==1) return 3;
                if(j==4||j==5||j==6) return 2;
                return 1;
            }
            for(int i=0;i<rows-1;i++) for(int j=0;j<columns-1;j++)
            {
                int a=P(i,j),b=P(i+1,j),d=P(i,j+1),e=P(i+1,j+1),s=Slot(i,j);
                if(((i+j+variant)&1)==0){Tri(a,d,e,s);Tri(a,e,b,s);}else{Tri(a,d,b,s);Tri(d,e,b,s);}
                Tri(a+count,b+count,e+count,0);Tri(a+count,e+count,d+count,0);
            }
            for(int i=0;i<rows-1;i++)
            {
                int a=P(i,0),b=P(i+1,0);Tri(a,b,b+count,0);Tri(a,b+count,a+count,0);
                a=P(i,columns-1);b=P(i+1,columns-1);Tri(a,b+count,b,0);Tri(a,a+count,b+count,0);
            }
            for(int j=0;j<columns-1;j++)
            {
                int a=P(0,j),b=P(0,j+1);Tri(a,b+count,b,0);Tri(a,a+count,b+count,0);
                a=P(rows-1,j);b=P(rows-1,j+1);Tri(a,b,b+count,0);Tri(a,b+count,a+count,0);
            }
            if(edges.Values.Any(n=>n!=2)) throw new InvalidOperationException("ROCK01: nonclosed cage "+Ids[variant]);
            var mesh=new Mesh{name="ROCK01_"+Ids[variant]}; mesh.SetVertices(v);mesh.SetNormals(normal);mesh.subMeshCount=slots.Length;
            for(int i=0;i<slots.Length;i++)mesh.SetTriangles(slots[i],i,false);
            mesh.RecalculateBounds(); return mesh;
        }
    }
}
