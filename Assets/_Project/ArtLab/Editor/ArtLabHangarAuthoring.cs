using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat.ArtLab
{
    // ART01b: isolated reusable architectural model. Local -Z is the open mouth.
    internal static class ArtLabHangarAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Folder = Root + "/Generated/ArchHangar";
        private const float Outer = 18.5f, Inner = 17.45f, Spring = 3.2f, Depth = 46f;
        private const int Segments = 24;

        [MenuItem("Air Combat/Art Lab/ART01b - Apply Oblique Camera")]
        private static void ApplyObliqueCamera()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            { Debug.LogError("ART01b: open ArtLab_HighEndLowPoly first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            var cameraRoot = Array.Find(scene.GetRootGameObjects(), g => g.GetComponent<ArtLabStaticViews>() != null);
            Transform anchor = null;
            if (sector != null)
            {
                var group = sector.transform.Find("Authoring anchors (empty)");
                if (group != null) foreach (Transform child in group)
                    if (child.name == "A / Arch hangar mouth") { anchor = child; break; }
            }
            if (anchor == null || cameraRoot == null)
            { Debug.LogError("ART01b: missing foundation references; nothing changed."); return; }
            // The green contains the prefab but not its scene instance. Recover it only
            // if the anchor is empty; preserve any existing authored placement.
            if (anchor.childCount == 0)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/AL01_ArchHangar.prefab");
                if (prefab == null)
                { Debug.LogError("ART01b: existing hangar prefab missing; nothing changed."); return; }
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (instance == null)
                { Debug.LogError("ART01b: prefab placement failed; nothing changed."); return; }
                Undo.RegisterCreatedObjectUndo(instance, "Restore arch hangar instance");
                instance.transform.SetParent(anchor, false);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            }
            Undo.RecordObjects(new Object[] { cameraRoot.transform, cameraRoot.GetComponent<Camera>() }, "ART01b oblique view");
            cameraRoot.GetComponent<ArtLabStaticViews>().SetView(1);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = cameraRoot;
            Debug.Log("ART01b: camera 50/-25/80. Save scene (Ctrl+S). Existing hangar preserved.", cameraRoot);
        }

        [MenuItem("Air Combat/Art Lab/ART01b - Build Arch Hangar")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            { Debug.LogError("ART01b: open ArtLab_HighEndLowPoly first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            Transform anchor = null;
            // The authored anchor name contains a slash, so resolve by child name rather than a path.
            if (sector != null)
            {
                var group = sector.transform.Find("Authoring anchors (empty)");
                if (group != null) foreach (Transform child in group)
                    if (child.name == "A / Arch hangar mouth") { anchor = child; break; }
            }
            var cameraRoot = Array.Find(scene.GetRootGameObjects(), g => g.GetComponent<ArtLabStaticViews>() != null);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (anchor == null || cameraRoot == null || shader == null ||
                !AssetDatabase.IsValidFolder(Root + "/Generated"))
            { Debug.LogError("ART01b: incomplete foundation; nothing changed."); return; }
            if (anchor.childCount != 0 || AssetDatabase.IsValidFolder(Folder) || Directory.Exists(Folder))
            { Debug.LogWarning("ART01b: hangar or assets already exist. Never overwrite authored work."); return; }
            if (scene.isDirty)
            { Debug.LogWarning("ART01b: save the current ArtLab scene before building."); return; }
            GameObject model = null, instance = null;
            bool createdFolder = false;
            try
            {
                string guid = AssetDatabase.CreateFolder(Root + "/Generated", "ArchHangar");
                if (string.IsNullOrEmpty(guid)) throw new IOException("Could not create hangar folder.");
                createdFolder = true;
                var skin = Mat(shader, "Roof", new Color32(157, 164, 170, 255));
                var seam = Mat(shader, "Standing seam", new Color32(139, 148, 157, 255));
                var rim = Mat(shader, "Portal concrete", new Color32(117, 128, 138, 255));
                var lining = Mat(shader, "Interior lining", new Color32(104, 119, 125, 255));
                var ribs = Mat(shader, "Interior steel", new Color32(77, 92, 102, 255));
                var rear = Mat(shader, "Rear panels", new Color32(115, 126, 130, 255));
                var floor = Mat(shader, "Interior floor", new Color32(121, 127, 128, 255));
                var doors = Mat(shader, "Door panels", new Color32(133, 143, 149, 255));
                var dark = Mat(shader, "Hardware", new Color32(57, 65, 72, 255));
                var yellow = Mat(shader, "Safety amber", new Color32(222, 181, 57, 255));
                var light = Mat(shader, "Lamp diffuser", new Color32(211, 226, 225, 255));
                model = new GameObject("AL01_ArchHangar");
                var root = model.transform;
                var structure = Group(root, "Structure");
                var detail = Group(root, "Panel joints and frames");
                var interior = Group(root, "Interior");
                var portal = Group(root, "Entrance hardware");
                // Shell is one closed hollow mesh, with separately shaded inner skin.
                MeshPart(structure, "Hollow arched shell", Shell("Shell", Outer, Inner, 0, Depth),
                    new[] { skin, lining, rim }, Vector3.zero, true);
                MeshPart(structure, "Closed rear wall", RearWall(), new[] { rear }, Vector3.zero, true);
                var front = Shell("Portal ring", Outer + .23f, Inner - .18f, -.55f, .65f);
                MeshPart(structure, "Portal surround", front, new[] { rim, rim, rim }, Vector3.zero, false);
                // Thin raised standing seams: restrained silhouettes, not thick black stripes.
                var joint = Shell("Standing seam profile", Outer + .065f, Outer - .02f, -.075f, .075f);
                for (int i = 1; i < 8; i++)
                    MeshPart(detail, "Roof joint " + i, joint, new[] { seam, seam, seam }, new Vector3(0,0,i*Depth/8), false);
                var rib = Shell("Inner structural rib", Inner + .04f, Inner - .29f, -.22f, .22f);
                for (int i = 0; i < 7; i++)
                    MeshPart(interior, "Inner frame " + i, rib, new[] { ribs, ribs, ribs }, new Vector3(0,0,2.4f+i*6.8f), false);
                // Small floor overlay, no new collider: the foundation apron is solid.
                Box(interior, "Recessed floor", new Vector3(0,.026f,Depth*.5f), new Vector3(Inner*2-.08f,.05f,Depth-.06f), floor, false, false);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(detail, "Foundation plinth", new Vector3(sign*18.15f,.33f,Depth*.5f), new Vector3(1.65f,.66f,Depth), rim, true);
                    // Open leaves are parked against the sides. Separate transforms for later animation.
                    var leaf = Group(portal, sign < 0 ? "Door L / open pose" : "Door R / open pose");
                    leaf.localPosition = new Vector3(sign*15.65f,0,.8f);
                    Box(leaf, "Leaf", new Vector3(0,3.8f,0), new Vector3(2.6f,7.6f,.46f), doors, true);
                    for (int j=1;j<=3;j++) Box(leaf,"Horizontal seam",new Vector3(0,j*1.9f,-.245f),new Vector3(2.56f,.085f,.035f),seam,false);
                    Box(leaf, "Leading edge",new Vector3(-sign*1.31f,3.8f,-.03f),new Vector3(.12f,7.6f,.52f),dark,false);
                    var post = Group(portal,"Safety jamb"); post.localPosition = new Vector3(sign*17.05f,0,-.84f);
                    Box(post,"Jamb",new Vector3(0,3.5f,0),new Vector3(.62f,7f,.55f),dark,true);
                    for(int j=0;j<5;j++) Box(post,"Amber band",new Vector3(0,.62f+j*1.35f,-.29f),new Vector3(.63f,.58f,.035f),yellow,false);
                    for (int i=0;i<4;i++)
                    {
                        float z=6f+i*10f;
                        Box(interior,"Lamp housing",new Vector3(sign*14.75f,8.7f,z),new Vector3(.48f,.44f,2.5f),dark,false);
                        Box(interior,"Lamp diffuser",new Vector3(sign*14.75f,8.45f,z),new Vector3(.37f,.09f,2.2f),light,false);
                    }
                    // Exterior service base at the portal, intentionally understated.
                    Box(portal,"Bollard",new Vector3(sign*19.5f,.95f,-1.3f),new Vector3(.45f,1.9f,.45f),yellow,true);
                }
                for(int i=-2;i<=2;i++)
                    Box(interior,"Rear panel mullion",new Vector3(i*5.2f,2.6f,Depth-.78f),new Vector3(.15f,5.2f,.16f),ribs,false);
                AssetDatabase.SaveAssets();
                var prefab = PrefabUtility.SaveAsPrefabAsset(model, Folder + "/AL01_ArchHangar.prefab");
                if (prefab == null) throw new IOException("Hangar prefab save failed.");
                Object.DestroyImmediate(model); model = null;
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (instance == null) throw new IOException("Hangar instance failed.");
                instance.transform.SetParent(anchor, false);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                // -Z mouth is at (-12, .08, 4), rear at z=50, all on the existing apron.
                Undo.RegisterCreatedObjectUndo(instance, "ART01b place arch hangar");
                Undo.RecordObjects(new Object[] { cameraRoot.transform, cameraRoot.GetComponent<Camera>() }, "ART01b gameplay view");
                cameraRoot.GetComponent<ArtLabStaticViews>().SetView(1);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = instance;
                Debug.Log("ART01b: hangar installed. Save scene. Compare in Game view or Play: fixed lab camera, 50/-25/80. No other scenes changed.", instance);
            }
            catch (Exception ex)
            {
                if (model != null) Object.DestroyImmediate(model);
                if (instance != null) Object.DestroyImmediate(instance);
                if (createdFolder) AssetDatabase.DeleteAsset(Folder);
                Debug.LogException(ex);
                Debug.LogError("ART01b stopped; removed new hangar assets. Existing foundation was not regenerated.");
            }
        }

        private static Transform Group(Transform parent,string name)
        { var t = new GameObject(name).transform; t.SetParent(parent,false); return t; }
        private static Material Mat(Shader shader,string name,Color color)
        {
            var m = new Material(shader) { name = name }; m.SetColor("_BaseColor",color);
            m.SetFloat("_Smoothness",.04f); m.SetFloat("_Metallic",0f);
            AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".mat"); return m;
        }
        private static void Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material,bool collision,bool shadows=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
            go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;
            if(!shadows)r.shadowCastingMode=ShadowCastingMode.Off;
            if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        private static void MeshPart(Transform parent,string name,Mesh mesh,Material[] materials,Vector3 position,bool collision)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials=materials;
            if(collision)go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        private static Vector2[] Profile(float radius)
        {
            var p=new Vector2[Segments+3];p[0]=new Vector2(radius,0);
            for(int i=0;i<=Segments;i++)
            {
                float a=Mathf.PI*i/Segments;
                p[i+1]=new Vector2(radius*Mathf.Cos(a),Spring+radius*Mathf.Sin(a));
            }
            p[p.Length-1]=new Vector2(-radius,0);return p;
        }
        private static Vector3 Normal(int i)
        {
            float a=Mathf.PI*Mathf.Clamp(i-1,0,Segments)/Segments;
            return new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
        }
        private static Vector3 At(Vector2 p,float z)=>new Vector3(p.x,p.y,z);
        private static Mesh Shell(string name,float outer,float inner,float z0,float z1)
        {
            var o=Profile(outer);var n=Profile(inner);var b=new MeshBuilder(3);
            for(int i=0;i<o.Length-1;i++)
            {
                Vector3 a=Normal(i),c=Normal(i+1);
                b.Quad(0,At(o[i],z0),At(o[i+1],z0),At(o[i+1],z1),At(o[i],z1),a,c,c,a);
                b.Quad(1,At(n[i],z0),At(n[i+1],z0),At(n[i+1],z1),At(n[i],z1),-a,-c,-c,-a);
                b.FlatQuad(2,At(o[i],z0),At(o[i+1],z0),At(n[i+1],z0),At(n[i],z0),Vector3.back);
                b.FlatQuad(2,At(o[i],z1),At(o[i+1],z1),At(n[i+1],z1),At(n[i],z1),Vector3.forward);
            }
            foreach(int i in new[]{0,o.Length-1})
                b.FlatQuad(2,At(o[i],z0),At(n[i],z0),At(n[i],z1),At(o[i],z1),Vector3.down);
            return b.Save(name);
        }
        private static Mesh RearWall()
        {
            var p=Profile(Inner+.08f);var b=new MeshBuilder(1);
            const float z0=Depth-.65f,z1=Depth-.02f;
            for(int i=0;i<p.Length;i++)
            {
                int j=(i+1)%p.Length;
                b.Triangle(0,new Vector3(0,Spring,z0),At(p[i],z0),At(p[j],z0),Vector3.back);
                b.Triangle(0,new Vector3(0,Spring,z1),At(p[i],z1),At(p[j],z1),Vector3.forward);
                Vector2 d=p[j]-p[i];var normal=new Vector3(d.y,-d.x,0).normalized;
                b.FlatQuad(0,At(p[i],z0),At(p[j],z0),At(p[j],z1),At(p[i],z1),normal);
            }
            return b.Save("Rear wall");
        }
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> v=new List<Vector3>(), normals=new List<Vector3>();
            private readonly List<int>[] tris;
            internal MeshBuilder(int count)
            { tris=new List<int>[count];for(int i=0;i<count;i++)tris[i]=new List<int>(); }
            internal void Quad(int s,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd)
            {
                int k=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                normals.Add(na);normals.Add(nb);normals.Add(nc);normals.Add(nd);
                bool flip=Vector3.Dot(Vector3.Cross(b-a,c-a),na+nb+nc)<0;
                tris[s].AddRange(flip?new[]{k,k+2,k+1,k,k+3,k+2}:new[]{k,k+1,k+2,k,k+2,k+3});
            }
            internal void FlatQuad(int s,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n)=>Quad(s,a,b,c,d,n,n,n,n);
            internal void Triangle(int s,Vector3 a,Vector3 b,Vector3 c,Vector3 n)
            {
                int k=v.Count;v.Add(a);v.Add(b);v.Add(c);normals.Add(n);normals.Add(n);normals.Add(n);
                tris[s].AddRange(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0?new[]{k,k+2,k+1}:new[]{k,k+1,k+2});
            }
            internal Mesh Save(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.SetNormals(normals);m.subMeshCount=tris.Length;
                for(int i=0;i<tris.Length;i++)m.SetTriangles(tris[i],i);
                m.RecalculateBounds();AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".asset");return m;
            }
        }
    }
}
