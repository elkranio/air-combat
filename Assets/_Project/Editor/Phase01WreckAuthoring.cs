using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class Phase01WreckAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Art = "Assets/_Project/Art/AirfieldWreck";
        private const string Prefab = "Assets/_Project/Prefabs/AirfieldInterceptorWreck.prefab";
        private const string VfxPrefab = "Assets/_Project/Prefabs/StylizedWreckFire.prefab";
        private const string Instance = "W01  Destroyed interceptor";
        private static readonly Vector3 Hit = new Vector3(-1.05f, 1.65f, -.55f);
        private const float BreakX = -2.65f;

        [MenuItem("Air Combat/Authoring/Phase 01/Install interceptor wreck (WRECK01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("WRECK01: stop Play Mode and finish compilation first.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("WRECK01: explicitly resolve unsaved or additive scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("WRECK01: locked scene missing.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();
            var group = scene.GetRootGameObjects().Single(r => r.name == "04  Flightline and ground equipment").transform;
            var original = group.Find("Interceptor 02");
            if (!original || !original.gameObject.activeSelf || group.Find(Instance) || AssetDatabase.IsValidFolder(Art)
                || AssetDatabase.LoadMainAssetAtPath(Prefab) || AssetDatabase.LoadMainAssetAtPath(VfxPrefab))
                throw new InvalidOperationException("WRECK01: expected active original and no existing outputs; refusing overwrite.");
            var mf = original.GetComponent<MeshFilter>();
            var mr = original.GetComponent<MeshRenderer>();
            if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable || !mr || mf.sharedMesh.name != "Parked interceptor")
                throw new InvalidOperationException("WRECK01: original interceptor mesh not found/readable.");
            var palette = mr.sharedMaterials;
            if (palette.Length != mf.sharedMesh.subMeshCount || palette.Any(m => !m || !AssetDatabase.Contains(m)))
                throw new InvalidOperationException("WRECK01: unexpected interceptor material bindings.");
            var template = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Phase01VisualLock/Materials/058_Jet.mat");
            if (!template || !AssetDatabase.IsValidFolder("Assets/_Project/Prefabs")) throw new InvalidOperationException("WRECK01: missing locked palette or prefab folder.");
            GameObject temp = null, vfx = null, instance = null;
            bool artCreated = false, saved = false;
            try
            {
                var folder = AssetDatabase.CreateFolder("Assets/_Project/Art", "AirfieldWreck");
                artCreated = !string.IsNullOrEmpty(folder);
                if (!artCreated || AssetDatabase.GUIDToAssetPath(folder) != Art) throw new InvalidOperationException("WRECK01: failed to create art folder.");
                var charred = MaterialAsset(template,"Charred metal",new Color32(48,45,43,255));
                var heat = MaterialAsset(template,"Heat affected metal",new Color32(91,74,60,255));
                var inside = MaterialAsset(template,"Exposed dark structure",new Color32(28,30,30,255));
                var scorchEdge = MaterialAsset(template,"Scorch edge",ScorchColors[0]);
                var scorchMid = MaterialAsset(template,"Scorch middle",ScorchColors[1]);
                var scorchCore = MaterialAsset(template,"Scorch core",ScorchColors[2]);
                var orange = MaterialAsset(template,"Fire orange",new Color32(241,89,22,255),new Color(1f,.19f,.025f)*1.5f);
                var amber = MaterialAsset(template,"Fire amber",new Color32(255,172,46,255),new Color(1f,.47f,.055f)*2.1f);
                var core = MaterialAsset(template,"Fire core",new Color32(255,226,125,255),new Color(1f,.78f,.24f)*2.7f);
                var smokePalette = new[] {
                    MaterialAsset(template,"Smoke charcoal",new Color32(51,54,55,255)),
                    MaterialAsset(template,"Smoke slate",new Color32(76,80,81,255)),
                    MaterialAsset(template,"Smoke ash",new Color32(103,108,108,255))
                };
                var hullMaterials = palette.Concat(new[] {charred,heat,inside}).ToArray();
                var hull = new Geometry(hullMaterials.Length);
                var debris = new Geometry(hullMaterials.Length);
                BuildHull(mf.sharedMesh,hull,debris);
                var hullMesh = SaveMesh(hull.Bake("Wreck hull"),"Wreck_Hull");
                var debrisMesh = SaveMesh(debris.Bake("Wing fragment and metal shards"),"Wreck_Debris");
                var scorchMesh = SaveMesh(Scorch(),"Wreck_Scorch");
                var flameMesh = SaveMesh(Flame(),"Fire_Tongue");
                var puffMesh = SaveMesh(Puff(),"Smoke_Puff");
                // Fire asset is separately reusable; wreck contains a nested prefab instance.
                vfx = new GameObject("StylizedWreckFire");
                var flames = new Transform[5];
                for (int i=0;i<flames.Length;i++)
                    flames[i] = Attach(vfx.transform,$"Flame {i+1:00}",flameMesh,new[]{orange,amber,core},false,false).transform;
                var puffs = new Transform[11];
                var puffRenderers = new MeshRenderer[puffs.Length];
                for (int i=0;i<puffs.Length;i++)
                {
                    var puff = Attach(vfx.transform,$"Smoke {i+1:00}",puffMesh,new[]{smokePalette[0]},false,false);
                    puffs[i]=puff.transform; puffRenderers[i]=puff.GetComponent<MeshRenderer>();
                }
                vfx.AddComponent<StylizedWreckFire>().Configure(flames,puffs,puffRenderers,smokePalette,Vector3.zero);
                // Provide a useful static authoring pose before the runtime animation takes over.
                for(int i=0;i<flames.Length;i++) { flames[i].localPosition=new Vector3(.35f*(i-2),0,0); flames[i].localScale=new Vector3(.55f,1.8f,.55f); }
                for(int i=0;i<puffs.Length;i++) { float u=(float)i/puffs.Length; puffs[i].localPosition=new Vector3(3*u,2.4f+13*u,-1.2f*u); puffs[i].localScale=Vector3.one*Mathf.Lerp(.55f,1.9f,u); puffRenderers[i].sharedMaterial=smokePalette[i<4?0:i<8?1:2]; }
                var fxAsset = PrefabUtility.SaveAsPrefabAsset(vfx,VfxPrefab);
                if (!fxAsset) throw new InvalidOperationException("WRECK01: VFX prefab save failed.");
                Object.DestroyImmediate(vfx); vfx=null;
                temp=new GameObject("AirfieldInterceptorWreck");
                Attach(temp.transform,"Damaged original airframe",hullMesh,hullMaterials,true,true);
                Attach(temp.transform,"Detached wing and fragments",debrisMesh,hullMaterials,true,true);
                Attach(temp.transform,"Localized apron scorching",scorchMesh,new[]{scorchEdge,scorchMid,scorchCore},false,true);
                var fxInstance=(GameObject)PrefabUtility.InstantiatePrefab(fxAsset,temp.transform);
                if (!fxInstance) throw new InvalidOperationException("WRECK01: VFX placement failed.");
                fxInstance.transform.localPosition=Hit;
                PrefabUtility.RecordPrefabInstancePropertyModifications(fxInstance.transform);
                var prefab=PrefabUtility.SaveAsPrefabAsset(temp,Prefab);
                if (!prefab) throw new InvalidOperationException("WRECK01: wreck prefab save failed.");
                Object.DestroyImmediate(temp); temp=null;
                instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,group);
                if (!instance) throw new InvalidOperationException("WRECK01: wreck placement failed.");
                instance.name=Instance;
                instance.transform.localPosition=original.localPosition;
                instance.transform.localRotation=original.localRotation;
                instance.transform.localScale=original.localScale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                // Keep the original instance inactive for easy A/B/recovery; never alter its asset.
                original.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(original.gameObject);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("WRECK01: scene save failed.");
                saved=true;
                Selection.activeGameObject=instance;
                Debug.Log($"WRECK01: installed in place of {original.name}; {hullMesh.vertexCount} hull vertices, {debrisMesh.vertexCount} debris vertices; reusable mesh fire/smoke prefab.",instance);
            }
            catch
            {
                if (temp) Object.DestroyImmediate(temp);
                if (vfx) Object.DestroyImmediate(vfx);
                if (!saved)
                {
                    if (instance) Object.DestroyImmediate(instance);
                    original.gameObject.SetActive(true);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(original.gameObject);
                    if (AssetDatabase.LoadMainAssetAtPath(Prefab)) AssetDatabase.DeleteAsset(Prefab);
                    if (AssetDatabase.LoadMainAssetAtPath(VfxPrefab)) AssetDatabase.DeleteAsset(VfxPrefab);
                    if (artCreated) AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }

        // WRECK02: update only the existing generated art assets, keeping all GUIDs,
        // prefab links, instance transforms and the original inactive aircraft intact.
        [MenuItem("Air Combat/Authoring/Phase 01/Refine interceptor wreck (WRECK02)")]
        public static void Refine()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("WRECK02: stop Play Mode and finish compilation first.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("WRECK02: resolve unsaved or additive scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("WRECK02: locked scene missing.");
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var group = SceneManager.GetActiveScene().GetRootGameObjects()
                .Single(r => r.name == "04  Flightline and ground equipment").transform;
            var original = group.Find("Interceptor 02");
            var wreck = group.Find(Instance);
            if (!original || original.gameObject.activeSelf || !wreck || !wreck.gameObject.activeSelf
                || !AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) || !AssetDatabase.LoadAssetAtPath<GameObject>(VfxPrefab))
                throw new InvalidOperationException("WRECK02: expected installed WRECK01 and inactive original.");
            var mf = original.GetComponent<MeshFilter>();
            var mr = original.GetComponent<MeshRenderer>();
            if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable || mf.sharedMesh.name != "Parked interceptor"
                || !mr || mr.sharedMaterials.Length != mf.sharedMesh.subMeshCount)
                throw new InvalidOperationException("WRECK02: original source mesh/materials unavailable.");
            var names = new[] {"Wreck_Hull", "Wreck_Debris", "Wreck_Scorch"};
            var destinations = names.Select(n => AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/"+n+".asset")).ToArray();
            var scorchNames = new[] {"Scorch_edge", "Scorch_middle", "Scorch_core"};
            var scorchMaterials = scorchNames.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Art+"/"+n+".mat")).ToArray();
            if (destinations.Any(m => !m) || scorchMaterials.Any(m => !m))
                throw new InvalidOperationException("WRECK02: expected WRECK01 mesh and material assets.");
            var children = new[] {"Damaged original airframe", "Detached wing and fragments", "Localized apron scorching"};
            for (int i=0;i<children.Length;i++)
            {
                var child = wreck.Find(children[i]);
                var filter = child ? child.GetComponent<MeshFilter>() : null;
                if (!filter || filter.sharedMesh != destinations[i])
                    throw new InvalidOperationException("WRECK02: unexpected wreck mesh binding: "+children[i]);
            }
            var scorchRenderer = wreck.Find(children[2]).GetComponent<MeshRenderer>();
            if (!scorchRenderer || !scorchRenderer.sharedMaterials.SequenceEqual(scorchMaterials)
                || !wreck.GetComponentInChildren<StylizedWreckFire>(true))
                throw new InvalidOperationException("WRECK02: unexpected scorch or VFX binding.");
            var hull = new Geometry(mf.sharedMesh.subMeshCount+3);
            var debris = new Geometry(mf.sharedMesh.subMeshCount+3);
            BuildHull(mf.sharedMesh,hull,debris);
            var replacements = new Mesh[3];
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("WRECK02 refine art assets");
            try
            {
                replacements[0]=hull.Bake(names[0]);
                replacements[1]=debris.Bake(names[1]);
                replacements[2]=Scorch();
                for(int i=0;i<3;i++)
                    if (replacements[i].vertexCount==0 || replacements[i].subMeshCount!=destinations[i].subMeshCount)
                        throw new InvalidOperationException("WRECK02: invalid regenerated mesh: "+names[i]);
                for(int i=0;i<3;i++)
                {
                    var dst=destinations[i]; var src=replacements[i];
                    Undo.RegisterCompleteObjectUndo(dst,"WRECK02 mesh");
                    dst.Clear(); dst.indexFormat=src.indexFormat;
                    dst.vertices=src.vertices; dst.normals=src.normals;
                    dst.subMeshCount=src.subMeshCount;
                    for(int j=0;j<src.subMeshCount;j++)dst.SetTriangles(src.GetTriangles(j),j,false);
                    dst.RecalculateBounds(); EditorUtility.SetDirty(dst);
                    Undo.RegisterCompleteObjectUndo(scorchMaterials[i],"WRECK02 scorch");
                    SetColor(scorchMaterials[i],ScorchColors[i]);
                    EditorUtility.SetDirty(scorchMaterials[i]);
                }
                AssetDatabase.SaveAssets();
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject=wreck.gameObject;
                Debug.Log("WRECK02: refined hull, wing fragment and scorch in place. Enter Play Mode to review faster flames and wind-driven smoke.",wreck);
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                AssetDatabase.SaveAssets();
                throw;
            }
            finally { foreach(var mesh in replacements) if(mesh) Object.DestroyImmediate(mesh); }
        }

        // WRECK03: replace only the apron impact mesh and its existing three materials.
        // No aircraft/VFX rebuild, scene rewrite or prefab modification.
        [MenuItem("Air Combat/Authoring/Phase 01/Refine concrete impact (WRECK03)")]
        public static void RefineConcreteImpact()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("WRECK03: stop Play Mode and finish compilation first.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("WRECK03: resolve unsaved or additive scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("WRECK03: locked scene missing.");
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var group = SceneManager.GetActiveScene().GetRootGameObjects()
                .Single(r => r.name == "04  Flightline and ground equipment").transform;
            var wreck = group.Find(Instance);
            var original = group.Find("Interceptor 02");
            var surface = wreck ? wreck.Find("Localized apron scorching") : null;
            var filter = surface ? surface.GetComponent<MeshFilter>() : null;
            var renderer = surface ? surface.GetComponent<MeshRenderer>() : null;
            var destination = AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Wreck_Scorch.asset");
            var names = new[] {"Scorch_edge", "Scorch_middle", "Scorch_core"};
            var materials = names.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Art+"/"+n+".mat")).ToArray();
            if (!wreck || !wreck.gameObject.activeSelf || !original || original.gameObject.activeSelf ||
                !filter || !renderer || !destination || filter.sharedMesh != destination ||
                destination.subMeshCount != 3 || materials.Any(m => !m || !m.HasProperty("_BaseColor")) ||
                !renderer.sharedMaterials.SequenceEqual(materials) || !wreck.GetComponentInChildren<StylizedWreckFire>(true))
                throw new InvalidOperationException("WRECK03: expected installed WRECK02 and original impact bindings.");
            var replacement = ConcreteImpact();
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("WRECK03 concrete impact");
            try
            {
                if (replacement.vertexCount == 0 || replacement.subMeshCount != 3 ||
                    Enumerable.Range(0,3).Any(i => replacement.GetIndexCount(i) == 0))
                    throw new InvalidOperationException("WRECK03: invalid impact mesh.");
                Undo.RegisterCompleteObjectUndo(destination,"WRECK03 impact mesh");
                destination.Clear(); destination.indexFormat=replacement.indexFormat;
                destination.vertices=replacement.vertices; destination.normals=replacement.normals;
                destination.subMeshCount=3;
                for(int i=0;i<3;i++)
                {
                    destination.SetTriangles(replacement.GetTriangles(i),i,false);
                    Undo.RegisterCompleteObjectUndo(materials[i],"WRECK03 concrete material");
                    SetColor(materials[i],ConcreteImpactColors[i]);
                    EditorUtility.SetDirty(materials[i]);
                }
                destination.RecalculateBounds(); EditorUtility.SetDirty(destination);
                AssetDatabase.SaveAssets();
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject=wreck.gameObject;
                Debug.Log("WRECK03: concrete impact, 7 radial cracks, 4 branches and 8 spalled fragments. Existing mesh/material GUIDs preserved; hull and VFX unchanged.",wreck);
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                AssetDatabase.SaveAssets();
                throw;
            }
            finally { if(replacement) Object.DestroyImmediate(replacement); }
        }

        private static readonly Color32[] ConcreteImpactColors = {
            new Color32(143,145,143,255), new Color32(99,101,100,255), new Color32(47,50,51,255)
        };

        private static readonly Color32[] ScorchColors = {
            new Color32(105,99,88,255), new Color32(69,64,57,255), new Color32(40,38,35,255)
        };
        private static void SetColor(Material material,Color color)
        {
            material.SetColor("_BaseColor",color);
            if(material.HasProperty("_Color"))material.SetColor("_Color",color);
        }

        private static Material MaterialAsset(Material source,string name,Color color,Color? emission=null)
        {
            var m=new Material(source){name=name};
            m.SetColor("_BaseColor",color); if(m.HasProperty("_Color"))m.SetColor("_Color",color);
            m.SetFloat("_Smoothness",.04f);
            m.SetColor("_EmissionColor",emission ?? Color.black);
            if(emission.HasValue) {m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;}
            else {m.DisableKeyword("_EMISSION"); m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.EmissiveIsBlack;}
            m.enableInstancing=true;
            AssetDatabase.CreateAsset(m,Art+"/"+name.Replace(' ','_')+".mat");return m;
        }
        private static Mesh SaveMesh(Mesh m,string name){m.name=name;AssetDatabase.CreateAsset(m,Art+"/"+name+".asset");return m;}
        private static GameObject Attach(Transform parent,string name,Mesh mesh,Material[] materials,bool cast,bool receive)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=materials;r.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;r.receiveShadows=receive;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;return go;
        }

        private struct V
        {
            public Vector3 p,n;
            public V(Vector3 p,Vector3 n){this.p=p;this.n=n;}
            public static V Mix(V a,V b,float t)=>new V(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized);
        }
        private static List<V> Clip(V a,V b,V c,bool keep)
        {
            var input=new[]{a,b,c};var output=new List<V>(4);
            for(int i=0;i<3;i++)
            {
                V x=input[i],y=input[(i+1)%3];bool xIn=keep?x.p.x>=BreakX:x.p.x<BreakX;bool yIn=keep?y.p.x>=BreakX:y.p.x<BreakX;
                if(xIn)output.Add(x);
                if(xIn!=yIn)output.Add(V.Mix(x,y,(BreakX-x.p.x)/(y.p.x-x.p.x)));
            }
            return output;
        }
        private static void BuildHull(Mesh source,Geometry hull,Geometry debris)
        {
            var p=source.vertices;var n=source.normals;
            if(n.Length!=p.Length)throw new InvalidOperationException("WRECK01: source normals missing.");
            int ch=source.subMeshCount,heat=ch+1,inside=ch+2;
            var fragmentPivot=new Vector3(BreakX,1.55f,-2.5f);
            var rot=Quaternion.Euler(10,31,22);
            // Rest the detached piece on its lowest transformed vertex, including cut edges.
            float bottom=float.PositiveInfinity;
            for(int s=0;s<source.subMeshCount;s++)
            {
                var ix=source.GetTriangles(s);
                for(int i=0;i<ix.Length;i+=3)
                    foreach(V v in Clip(new V(p[ix[i]],n[ix[i]]),new V(p[ix[i+1]],n[ix[i+1]]),new V(p[ix[i+2]],n[ix[i+2]]),false))
                        bottom=Mathf.Min(bottom,(rot*(v.p-fragmentPivot)).y);
            }
            if(float.IsPositiveInfinity(bottom))throw new InvalidOperationException("WRECK01: wing cut produced no detached geometry.");
            V Fragment(V v){v.p=rot*(v.p-fragmentPivot)+new Vector3(-5.15f,.015f-bottom,-3.65f);v.n=rot*v.n;return v;}
            for(int s=0;s<source.subMeshCount;s++)
            {
                var ix=source.GetTriangles(s);
                for(int i=0;i<ix.Length;i+=3)
                {
                    V a=new V(p[ix[i]],n[ix[i]]),b=new V(p[ix[i+1]],n[ix[i+1]]),c=new V(p[ix[i+2]],n[ix[i+2]]);
                    var kept=Clip(a,b,c,true);var lost=Clip(a,b,c,false);
                    for(int k=1;k+1<kept.Count;k++) Burn(hull,kept[0],kept[k],kept[k+1],s,ch,heat,3);
                    for(int k=1;k+1<lost.Count;k++) debris.Tri(Fragment(lost[0]),Fragment(lost[k]),Fragment(lost[k+1]),s);
                }
            }
            // Dark exposed interior and angular torn rim at the wing break, inside the original silhouette.
            hull.Quad(new Vector3(BreakX,1.42f,-.95f),new Vector3(BreakX,1.50f,-3.9f),new Vector3(BreakX,1.19f,-3.9f),new Vector3(BreakX,1.24f,-.95f),inside,true);
            // Recessed cavity plate under the damaged upper skin, not a black decal on top of it.
            var center=Hit+new Vector3(0,-.44f,0);
            for(int i=0;i<9;i++)
            {
                float a=i*Mathf.PI*2/9,b=(i+1)*Mathf.PI*2/9;
                Vector3 A=Hit+new Vector3(Mathf.Cos(a)*1.15f,0,Mathf.Sin(a)*1.25f), B=Hit+new Vector3(Mathf.Cos(b)*1.15f,0,Mathf.Sin(b)*1.25f);
                hull.Face(center,B,A,inside,true);
                if(i%2==0) hull.Face(A,B,Vector3.Lerp(A,B,.52f)+new Vector3(-.12f,.35f,.04f),ch,true);
            }
            var rand=new System.Random(917);
            for(int i=0;i<11;i++)
            {
                float a=(float)rand.NextDouble()*Mathf.PI*2;float rad=1.5f+(float)rand.NextDouble()*3.2f;
                Vector3 q=new Vector3(Hit.x+Mathf.Cos(a)*rad,.02f,Hit.z+Mathf.Sin(a)*rad);
                float w=.17f+(float)rand.NextDouble()*.38f,l=.28f+(float)rand.NextDouble()*.6f;
                if(i>=9){w*=1.6f;l*=1.65f;}
                Vector3 d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),e=new Vector3(-d.z,0,d.x);
                Vector3 A=q-d*l*.5f-e*w*.5f,B=q+d*l*.5f-e*w*.5f,C=q+d*l*.35f+e*w*.5f,D=q-d*l*.4f+e*w*.5f,T=q+Vector3.up*(.08f+(float)rand.NextDouble()*.24f);
                debris.Face(A,B,T,i%3==0?heat:ch,true);debris.Face(B,C,T,ch,true);debris.Face(C,D,T,inside,true);debris.Face(D,A,T,i%2==0?heat:ch,true);
            }
        }
        private static float Distance(Vector3 p)=>Mathf.Sqrt(Mathf.Pow((p.x-Hit.x)/1.35f,2)+Mathf.Pow((p.z-Hit.z)/1.65f,2));
        private static void Burn(Geometry g,V a,V b,V c,int original,int ch,int heat,int depth)
        {
            Vector3 center=(a.p+b.p+c.p)/3f;
            // Subdivide only near the strike, preserving the original normals and all untouched faces.
            float reach=Mathf.Max(Vector3.Distance(center,a.p),Mathf.Max(Vector3.Distance(center,b.p),Vector3.Distance(center,c.p)));
            if(depth>0 && Distance(center)<2f+reach/1.35f && Mathf.Max(a.p.y,Mathf.Max(b.p.y,c.p.y))>1.05f)
            {
                V ab=V.Mix(a,b,.5f),bc=V.Mix(b,c,.5f),ca=V.Mix(c,a,.5f);
                Burn(g,a,ab,ca,original,ch,heat,depth-1);Burn(g,ab,b,bc,original,ch,heat,depth-1);Burn(g,ca,bc,c,original,ch,heat,depth-1);Burn(g,ab,bc,ca,original,ch,heat,depth-1);return;
            }
            float d=Distance(center);float irregular=.09f*Mathf.Sin(center.x*7+center.z*4);
            if(center.y>1.60f && d+irregular<.74f) return;
            int mat=d+irregular<1.28f&&center.y>.85f?ch:d+irregular<1.75f&&center.y>.85f?heat:original;
            if(center.x<BreakX+.38f && center.y>1.05f)mat=ch;
            g.Tri(a,b,c,mat);
        }
        private static Mesh Scorch()
        {
            var g=new Geometry(3);const int N=15;var rings=new Vector3[3,N];
            // Original apron surface is y=.15, aircraft root y=.2; root scale 1.24.
            // y=-.015 puts scorch above the parking surface, below the aircraft wheels.
            var center=new Vector3(-.8f,-.015f,-.55f);
            for(int j=0;j<3;j++)for(int i=0;i<N;i++)
            {
                float a=i*Mathf.PI*2/N,r=1f+.15f*Mathf.Sin(i*2.7f)+.10f*Mathf.Cos(i*4.1f);
                float size=j==0?1f:j==1?.76f:.48f;
                rings[j,i]=center+new Vector3(Mathf.Cos(a)*4.85f*r*size,0,Mathf.Sin(a)*4.45f*r*size);
            }
            for(int i=0;i<N;i++)
            {
                int k=(i+1)%N;
                for(int j=0;j<2;j++)g.Quad(rings[j,i],rings[j+1,i],rings[j+1,k],rings[j,k],j);
                g.Face(center,rings[2,k],rings[2,i],2);
            }
            return g.Bake("Scorch");
        }
        private static Mesh ConcreteImpact()
        {
            var g = new Geometry(3);
            const int N = 19;
            // Same verified apron height as WRECK02; no actual terrain excavation.
            // The dark center is under the torn fuselage; outer soot drifts downwind.
            var center = new Vector3(Hit.x,-.015f,Hit.z);
            var drift = new Vector3(.65f,0,-.30f).normalized;
            var rings = new Vector3[3,N];
            for(int i=0;i<N;i++)
            {
                float a=i*Mathf.PI*2/N;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float downwind=Mathf.Max(0,Vector3.Dot(dir,drift));
                float jag=1f+.12f*Mathf.Sin(i*2.7f)+.075f*Mathf.Cos(i*4.1f);
                float outer=4.35f*jag+.62f*downwind;
                float middle=outer*(.68f+.075f*Mathf.Sin(i*1.9f+.8f));
                float core=1.48f*(1f+.21f*Mathf.Sin(i*2.3f+.7f));
                rings[0,i]=center+new Vector3(dir.x*outer,0,dir.z*outer*.87f)+drift*.30f;
                rings[1,i]=center+new Vector3(dir.x*middle,0,dir.z*middle*.92f)+drift*.10f;
                rings[2,i]=center+new Vector3(dir.x*core,0,dir.z*core*1.10f);
            }
            for(int i=0;i<N;i++)
            {
                int k=(i+1)%N;
                // Irregular, non-concentric bands instead of a brown circular ground patch.
                for(int j=0;j<2;j++)
                {
                    UpFace(g,rings[j,i],rings[j+1,i],rings[j+1,k],j);
                    UpFace(g,rings[j,i],rings[j+1,k],rings[j,k],j);
                }
                UpFace(g,center,rings[2,k],rings[2,i],2);
            }
            // Seven deterministic radial cracks, of different lengths and angles.
            // Ribbon meshes are slightly above soot to prevent coplanar z-fighting.
            // Widths are deliberately legible at the locked gameplay camera distance.
            var rand=new System.Random(3081);
            float[] angles={.19f,1.05f,1.86f,2.77f,3.55f,4.52f,5.48f};
            float[] lengths={6.15f,5.4f,5.9f,4.9f,5.75f,5.2f,6.1f};
            var crackCenter=center+Vector3.up*.008f;
            for(int i=0;i<angles.Length;i++)
            {
                float a=angles[i], len=lengths[i];
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x);
                var points=new Vector3[5];
                points[0]=crackCenter+dir*.85f;
                for(int k=1;k<5;k++)
                {
                    float t=k/4f;
                    float offset=(k%2==0?1f:-1f)*(.18f+.36f*(float)rand.NextDouble());
                    points[k]=crackCenter+dir*Mathf.Lerp(.85f,len,t)+side*offset;
                }
                CrackRibbon(g,points,.23f,.055f);
                if(i==0 || i==2 || i==4 || i==6)
                {
                    float sign=i%4==0?1f:-1f;
                    var start=points[2];
                    var branchDir=(dir*.65f+side*sign*.76f).normalized;
                    CrackRibbon(g,new[]{start+Vector3.up*.003f,
                        start+branchDir*.86f+Vector3.up*.003f,
                        start+branchDir*1.65f+dir*.32f+Vector3.up*.003f},.12f,.035f);
                }
            }
            // Small gray spalled-concrete chips with faceted tops and darker sides.
            // Share the edge/middle materials; no new renderer or material slots.
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI*2/8+.22f+(float)rand.NextDouble()*.22f;
                float radius=1.85f+(float)rand.NextDouble()*1.75f;
                var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var e=new Vector3(-d.z,0,d.x);
                var q=center+d*radius+Vector3.up*.014f;
                float w=.14f+(float)rand.NextDouble()*.18f;
                float l=.23f+(float)rand.NextDouble()*.28f;
                float h=.09f+(float)rand.NextDouble()*.13f;
                var b0=q-d*l-e*w; var b1=q+d*l*.72f-e*w*.8f;
                var b2=q+d*l+e*w*.56f; var b3=q-d*l*.65f+e*w;
                var top=q+Vector3.up*h+d*l*.16f;
                UpFace(g,b0,b1,top,0); UpFace(g,b1,b2,top,0);
                UpFace(g,b2,b3,top,0); UpFace(g,b3,b0,top,1);
            }
            return g.Bake("Wreck_Scorch");
        }

        private static void UpFace(Geometry g,Vector3 a,Vector3 b,Vector3 c,int material)
        {
            if(Vector3.Cross(b-a,c-a).y<0)g.Face(a,c,b,material);
            else g.Face(a,b,c,material);
        }

        private static void CrackRibbon(Geometry g,Vector3[] points,float startWidth,float endWidth)
        {
            var left=new Vector3[points.Length]; var right=new Vector3[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(i-1,0)]);
                tangent.y=0; tangent.Normalize();
                var side=new Vector3(-tangent.z,0,tangent.x);
                float width=Mathf.Lerp(startWidth,endWidth,(float)i/(points.Length-1));
                left[i]=points[i]+side*width*.5f; right[i]=points[i]-side*width*.5f;
            }
            for(int i=0;i<points.Length-1;i++)
            {
                UpFace(g,left[i],right[i],right[i+1],2);
                UpFace(g,left[i],right[i+1],left[i+1],2);
            }
        }

        private static Mesh Flame()
        {
            var g=new Geometry(3);const int N=6;var rings=new Vector3[4,N];
            float[] height={0,.28f,.61f,.84f},width={.42f,.61f,.38f,.19f};
            for(int j=0;j<4;j++)for(int i=0;i<N;i++)
            {
                float a=i*Mathf.PI*2/N+(j%2)*.22f;
                rings[j,i]=new Vector3(Mathf.Cos(a)*width[j]+.16f*j/3f,height[j],Mathf.Sin(a)*width[j]);
            }
            for(int i=0;i<N;i++)
            {
                int k=(i+1)%N;
                for(int j=0;j<3;j++)g.Quad(rings[j,i],rings[j+1,i],rings[j+1,k],rings[j,k],j==0?2:j==1?1:0);
                g.Face(rings[3,i],new Vector3(.28f,1,0),rings[3,k],0);
                g.Face(Vector3.zero,rings[0,i],rings[0,k],2);
            }
            return g.Bake("Fire tongue");
        }
        private static Mesh Puff()
        {
            var g=new Geometry(1);
            // A compact lumpy shape: three overlapping coarse faceted convex lobes.
            Lobe(g,new Vector3(-.13f,0,0),.78f,0);
            Lobe(g,new Vector3(.42f,-.04f,.04f),.54f,2);
            Lobe(g,new Vector3(-.31f,.29f,-.25f),.48f,4);
            return g.Bake("Smoke puff");
        }
        private static void Lobe(Geometry g,Vector3 center,float radius,int seed)
        {
            const int N=6;var rings=new Vector3[2,N];
            for(int j=0;j<2;j++)for(int i=0;i<N;i++)
            {
                float a=i*Mathf.PI*2/N+j*.46f+seed*.12f;
                float r=.88f+.10f*Mathf.Sin(i*2.7f+j+seed);
                rings[j,i]=center+radius*new Vector3(Mathf.Cos(a)*r,j==0?-.44f:.40f,Mathf.Sin(a)*r);
            }
            Vector3 bottom=center+Vector3.down*radius*.92f,top=center+Vector3.up*radius;
            for(int i=0;i<N;i++)
            {
                int k=(i+1)%N;
                g.Outward(bottom,rings[0,i],rings[0,k],center);
                g.Outward(rings[0,i],rings[1,i],rings[1,k],center);
                g.Outward(rings[0,i],rings[1,k],rings[0,k],center);
                g.Outward(rings[1,i],top,rings[1,k],center);
            }
        }
        private sealed class Geometry
        {
            private readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
            private readonly List<int>[] indices;
            public Geometry(int count){indices=Enumerable.Range(0,count).Select(_=>new List<int>()).ToArray();}
            public void Tri(V a,V b,V c,int m)
            {
                if(Vector3.Cross(b.p-a.p,c.p-a.p).sqrMagnitude<1e-12f)return;
                int k=vertices.Count;vertices.Add(a.p);vertices.Add(b.p);vertices.Add(c.p);normals.Add(a.n);normals.Add(b.n);normals.Add(c.n);
                indices[m].Add(k);indices[m].Add(k+1);indices[m].Add(k+2);
            }
            public void Face(Vector3 a,Vector3 b,Vector3 c,int m,bool twoSided=false)
            {
                Vector3 n=Vector3.Cross(b-a,c-a).normalized;Tri(new V(a,n),new V(b,n),new V(c,n),m);
                if(twoSided)Tri(new V(c,-n),new V(b,-n),new V(a,-n),m);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int m,bool twoSided=false){Face(a,b,c,m,twoSided);Face(a,c,d,m,twoSided);}
            public void Outward(Vector3 a,Vector3 b,Vector3 c,Vector3 center){if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3f-center)<0)Face(a,c,b,0);else Face(a,b,c,0);}
            public Mesh Bake(string name)
            {
                var m=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertices(vertices);m.SetNormals(normals);m.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)m.SetTriangles(indices[i],i,false);
                m.RecalculateBounds();return m;
            }
        }
    }
}
