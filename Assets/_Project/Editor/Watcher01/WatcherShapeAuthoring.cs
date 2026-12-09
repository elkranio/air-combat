using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art comparison only. +Z forward; Y up. Existing RE01 combat and visual assets are read-only.
    public static class WatcherShapeAuthoring
    {
        const string Root = "Assets/_Project/";
        const string Source = Root + "Art/Aircraft/Dominion/RE01_Watcher/";
        const string Output = Root + "Art/Aircraft/Dominion/RE01_Watcher/ShapeReview";
        const string ScenePath = Root + "Scenes/Sandboxes/WatcherShapeSandbox.unity";
        static readonly string[] Names = { "W1 / Longbow", "W2 / Surveyor", "W3 / High-V" };

        [MenuItem("Air Combat/Sandbox/Art/Watcher shape comparison")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("WATCHER01: use saved Edit Mode after successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("WATCHER01: save dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            RefuseUnimported(ScenePath);
            var original = Require<GameObject>(Source + "RE01_Watcher.prefab");
            var combat = Require<GameObject>(Root + "Prefabs/Aircraft/RE01_Watcher_Combat.prefab");
            var rotor = combat.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PusherRotor");
            var rotorMesh = rotor.GetComponent<MeshFilter>().sharedMesh;
            var rotorMat = rotor.GetComponent<MeshRenderer>().sharedMaterial;
            if (!rotorMesh || !rotorMat) throw new InvalidOperationException("WATCHER01: rotor assets missing.");
            var materials = new[] { Require<Material>(Source + "RE01_Hull.mat"), Require<Material>(Source + "RE01_Upper.mat"),
                Require<Material>(Source + "RE01_Dark.mat"), Require<Material>(Source + "RE01_Equipment.mat") };
            var oldGold = Require<Material>(Source + "RE01_Gold.mat");
            var lighting = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            var floor = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            if (!sourceCamera) throw new InvalidOperationException("WATCHER01: shared camera missing.");
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder(Source.TrimEnd('/'), "ShapeReview");
            var meshes = new Mesh[3];
            for (int i = 0; i < meshes.Length; i++)
            {
                var draft = Build(i);
                string path = Output + "/Watcher_" + (i + 1) + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing) { EditorUtility.CopySerialized(draft, existing); Object.DestroyImmediate(draft); meshes[i] = existing; }
                else { RefuseUnimported(path); AssetDatabase.CreateAsset(draft, path); meshes[i] = draft; }
                EditorUtility.SetDirty(meshes[i]);
            }
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(lighting, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "WATCHER01 / comparison floor";
            ground.transform.position = new Vector3(0, -4.5f, 0);
            ground.transform.localScale = new Vector3(35, 1, 35);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
            var models = new Transform[4];
            var baseline = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
            // Remove the old gold accent from the comparison only. Original mesh geometry is unchanged.
            foreach (var renderer in baseline.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int k = 0; k < slots.Length; k++) if (slots[k] == oldGold) slots[k] = materials[1];
                renderer.sharedMaterials = slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            baseline.name = "W0 / original RE01";
            PrefabUtility.RecordPrefabInstancePropertyModifications(baseline);
            models[0] = baseline.transform;
            for (int i = 0; i < meshes.Length; i++)
            {
                var go = new GameObject(Names[i], typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = meshes[i];
                go.GetComponent<MeshRenderer>().sharedMaterials = materials;
                models[i+1] = go.transform;
            }
            for (int i = 0; i < models.Length; i++)
            {
                models[i].position = new Vector3(i % 2 == 0 ? -19f : 19f, 0, i < 2 ? 18f : -18f);
                if (i == 0) PrefabUtility.RecordPrefabInstancePropertyModifications(models[i]);
                var prop = new GameObject("PusherRotor", typeof(MeshFilter), typeof(MeshRenderer));
                prop.transform.SetParent(models[i], false);
                prop.transform.localPosition = rotor.localPosition;
                prop.transform.localRotation = rotor.localRotation;
                prop.transform.localScale = rotor.localScale;
                prop.GetComponent<MeshFilter>().sharedMesh = rotorMesh;
                prop.GetComponent<MeshRenderer>().sharedMaterial = rotorMat;
                prop.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var cameraObject = new GameObject("WATCHER01 / art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var cam = cameraObject.GetComponent<Camera>();
            cam.CopyFrom(sourceCamera);
            cam.orthographic = true;
            new GameObject("WATCHER01 / controls").AddComponent<WatcherShapeComparison>()
                .Configure(cam, models, new[] { "W0 / ORIGINAL", "W1 / LONGBOW", "W2 / SURVEYOR", "W3 / HIGH-V" });
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("WATCHER01: failed to save scene.");
            Selection.activeGameObject = models[1].gameObject;
            Debug.Log("WATCHER01: four static displays saved. Play / F6 scale / F7 turn / F8 top / R reset.");
        }

        // Each candidate preserves the original 25-unit span, body envelope and rotor socket.
        // Body stations: z, half width, center y, half height. Tail and wings are actual closed lofts.
        static Mesh Build(int variant)
        {
            var b = new Builder();
            float[][] body;
            float[][] wing;
            if (variant == 0)
            {
                // Longbow: slender straight reconnaissance platform, fuller sensor nose, clean tapered wing.
                body = new[] { S(-8,.52f,.15f,.58f), S(-6.6f,.82f,.15f,.75f), S(-2.2f,.91f,0,.91f),
                    S(2.4f,1.05f,.04f,1.05f), S(5.5f,1.47f,.18f,1.42f), S(7.5f,1.23f,.25f,1.05f), S(8.7f,.65f,.2f,.55f), S(9,.24f,.16f,.24f) };
                wing = new[] { S(.65f,2.1f,-2.25f,.40f), S(2.5f,1.75f,-1.85f,.37f), S(8.4f,.94f,-1.18f,.24f), S(12.5f,.5f,-.89f,.13f) };
            }
            else if (variant == 1)
            {
                // Surveyor: large blunt equipment bay, shoulder wing root, flatter industrial fuselage.
                body = new[] { S(-8,.59f,.15f,.65f), S(-6.1f,1.05f,.1f,.75f), S(-2.8f,1.20f,0,.88f),
                    S(2.5f,1.42f,.02f,1.04f), S(5.7f,1.52f,.18f,1.36f), S(7.6f,1.38f,.25f,1.08f), S(8.7f,.91f,.22f,.62f), S(9,.47f,.17f,.27f) };
                wing = new[] { S(.7f,2.35f,-2.55f,.42f), S(3.2f,1.8f,-2.05f,.36f), S(8.3f,.90f,-1.25f,.24f), S(12.5f,.35f,-1.08f,.13f) };
            }
            else
            {
                // High-V: compact midbody, swept outer wing, high open V tail.
                body = new[] { S(-8,.53f,.15f,.58f), S(-6.5f,.88f,.1f,.70f), S(-2.8f,1.02f,.03f,.87f),
                    S(2.7f,1.17f,.05f,1.04f), S(5.4f,1.45f,.16f,1.38f), S(7.3f,1.19f,.28f,1.14f), S(8.5f,.74f,.25f,.64f), S(9,.24f,.16f,.26f) };
                wing = new[] { S(.65f,2.3f,-2.3f,.40f), S(3.8f,1.65f,-1.8f,.34f), S(8.0f,.65f,-1.65f,.22f), S(12.5f,-.45f,-2.10f,.12f) };
            }
            b.Body(body, 0, 1, 12);
            foreach (int side in new[] {-1,1})
            {
                b.Wing(wing, side, 1, .10f, variant == 2 ? .40f : .12f);
                // Root overlaps fuselage. Tip stays forward of the rotor disk and outside its central sweep.
                float[][] tail = variant == 0 ? new[] { S(.38f,-5.45f,-7.95f,.25f), S(1.7f,-5.85f,-7.95f,.20f), S(3.45f,-6.65f,-8.25f,.12f) } :
                    variant == 1 ? new[] { S(.48f,-5.0f,-7.85f,.28f), S(1.9f,-5.65f,-8.10f,.23f), S(3.5f,-6.05f,-8.25f,.14f) } :
                    new[] { S(.39f,-5.25f,-7.8f,.28f), S(1.55f,-5.7f,-8.0f,.21f), S(3.0f,-6.4f,-8.2f,.12f) };
                b.Wing(tail, side, 1, .26f, variant == 0 ? 1.80f : variant == 1 ? 2.40f : 3.25f);
                if (variant == 1)
                {
                    // Small paired ventral equipment fairings, not weapons or nacelles.
                    b.Ellipsoid(new Vector3(side * 1.05f,-.66f,2.65f), new Vector3(.38f,.42f,1.55f),3,8);
                }
            }
            // EO/IR turret and dark optical face, shaped for an unarmed observation drone.
            b.Ellipsoid(new Vector3(0,-1.14f,5.55f), new Vector3(.70f,.77f,.76f),3,10);
            b.Ellipsoid(new Vector3(0,-1.32f,6.11f), new Vector3(.40f,.39f,.27f),2,8);
            // Dorsal engine cooling intake and aft collar; rotor is the real existing separate asset.
            b.Ellipsoid(new Vector3(0,.84f,-5.5f), new Vector3(.52f,.35f,1.08f),2,8);
            b.Body(new[] { S(-8.55f,.42f,.15f,.42f), S(-7.75f,.49f,.15f,.49f) },2,2,10);
            return b.BuildMesh("Watcher_" + (variant+1));
        }
        static float[] S(float a,float b,float c,float d) => new[] {a,b,c,d};

        sealed class Builder
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int>[] indices = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            // Orient each facet against the interior of its local convex segment. Duplicate vertices for flat normals.
            void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 inside,int mat)
            {
                var n = Vector3.Cross(b-a,c-a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n,(a+b+c)/3f-inside)<0) { var t=b;b=c;c=t; }
                int p=vertices.Count; vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices[mat].Add(p);indices[mat].Add(p+1);indices[mat].Add(p+2);
            }
            static Vector3 Center(Vector3[] ring)
            { var c=Vector3.zero; foreach(var p in ring)c+=p;return c/ring.Length; }
            void Loft(Vector3[][] rings,Func<int,int,int> material)
            {
                int n=rings[0].Length;
                for(int r=0;r<rings.Length-1;r++)
                {
                    var a=rings[r];var b=rings[r+1];var inside=(Center(a)+Center(b))*.5f;
                    for(int i=0;i<n;i++)
                    { int j=(i+1)%n;int m=material(r,i);Tri(a[i],a[j],b[j],inside,m);Tri(a[i],b[j],b[i],inside,m); }
                }
                foreach(int r in new[]{0,rings.Length-1})
                {
                    var ring=rings[r];var center=Center(ring);
                    var inside=Vector3.Lerp(center,Center(rings[r==0?1:r-1]),.5f);
                    for(int i=0;i<n;i++) Tri(center,ring[i],ring[(i+1)%n],inside,material(Mathf.Min(r,rings.Length-2),i));
                }
            }
            public void Body(float[][] stations,int lower,int upper,int sides)
            {
                var rings=stations.Select(s=>Enumerable.Range(0,sides).Select(i=>{
                    float a=2*Mathf.PI*i/sides;return new Vector3(s[1]*Mathf.Cos(a),s[2]+s[3]*Mathf.Sin(a),s[0]);
                }).ToArray()).ToArray();
                Loft(rings,(r,i)=>i<sides/2?upper:lower);
            }
            public void Wing(float[][] stations,int side,int mat,float rootY,float tipY)
            {
                float x0=stations[0][0],x1=stations[stations.Length-1][0];
                var rings=stations.Select(s=>{
                    float x=side*s[0],y=Mathf.Lerp(rootY,tipY,Mathf.InverseLerp(x0,x1,s[0]));
                    float lead=s[1],trail=s[2],chord=lead-trail,h=s[3];
                    return new[]{new Vector3(x,y,lead),new Vector3(x,y+h,lead-.30f*chord),
                        new Vector3(x,y+.22f*h,trail),new Vector3(x,y-.22f*h,trail),
                        new Vector3(x,y-.62f*h,lead-.34f*chord)};
                }).ToArray();
                Loft(rings,(r,i)=>mat);
            }
            public void Ellipsoid(Vector3 center,Vector3 radius,int mat,int sides)
            {
                // Small closed faceted capsule; finite poles avoid zero-area triangles.
                float[] z={-.98f,-.72f,0,.72f,.98f};
                var rings=z.Select(t=>Enumerable.Range(0,sides).Select(i=>{
                    float a=2*Mathf.PI*i/sides,k=Mathf.Sqrt(1-t*t);
                    return center+new Vector3(radius.x*k*Mathf.Cos(a),radius.y*k*Mathf.Sin(a),radius.z*t);
                }).ToArray()).ToArray();
                Loft(rings,(r,i)=>mat);
            }
            public Mesh BuildMesh(string name)
            {
                var m=new Mesh {name=name};m.SetVertices(vertices);m.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)m.SetTriangles(indices[i],i);
                m.RecalculateNormals();m.RecalculateBounds();
                if (Mathf.Abs(m.bounds.size.x-25f)>.01f || vertices.Count>6000)
                    throw new InvalidOperationException("WATCHER01: unexpected span or geometry budget in "+name);
                Debug.Log(name+": "+indices.Sum(x=>x.Count/3)+" triangles, span "+m.bounds.size.x);
                return m;
            }
        }
        static T Require<T>(string path) where T:Object
        { var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(!asset)throw new InvalidOperationException("WATCHER01: missing "+path);return asset; }
        static void RefuseUnimported(string path)
        { if(System.IO.File.Exists(path)||System.IO.File.Exists(path+".meta"))throw new InvalidOperationException("WATCHER01: unimported asset "+path); }
    }
}
