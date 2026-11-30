using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat.ArtLab
{
    // ART01f: static maintenance hangar. Local -Z is the front, +Z is the depth.
    internal static class ArtLabWarehouseAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Folder = Root + "/Generated/RectHangar";
        private const string PrefabPath = Folder + "/AL03_MaintenanceHangar.prefab";
        private const float Width = 60f, Depth = 40f, Eave = 16f, Rise = 4.8f;

        [MenuItem("Air Combat/Art Lab/ART01f - Build Maintenance Hangar")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01f: open and save ArtLab first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            var layout = sector != null ? sector.transform : null;
            var anchors = Child(layout, "Authoring anchors (empty)");
            var anchor = Child(anchors, "B / Warehouse front");
            var shelter = Child(anchors, "A / Arch hangar mouth");
            var parking = Child(layout, "ART01e / Aircraft parking");
            var marks = Child(parking, "Apron markings");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (anchor == null || shelter == null || marks == null || shader == null ||
                !AssetDatabase.IsValidFolder(Root + "/Generated") ||
                Child(marks, "Independent taxi access / E2") == null ||
                (shelter.localPosition-new Vector3(8,.08f,4)).sqrMagnitude > .001f ||
                (anchor.localPosition-new Vector3(-85,.08f,29)).sqrMagnitude > .001f)
            { Debug.LogError("ART01f: expected saved E2 layout; nothing changed."); return; }
            if (anchor.childCount != 0 || Directory.Exists(Folder) || AssetDatabase.IsValidFolder(Folder))
            { Debug.LogWarning("ART01f: hangar/asset folder already exists; no overwrite."); return; }

            GameObject model = null, instance = null;
            bool created = false;
            var oldAnchor = anchor.localPosition;
            try
            {
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root+"/Generated", "RectHangar")))
                    throw new IOException("Could not create RectHangar folder.");
                created = true;
                var wall = Mat(shader,"Wall panels", 150,158,166);
                var wallAlt = Mat(shader,"Wall panels shade", 144,152,160);
                var roof = Mat(shader,"Roof panels", 178,186,192);
                var seam = Mat(shader,"Roof and wall seams", 129,142,153);
                var trim = Mat(shader,"Structural steel", 103,118,129);
                var footing = Mat(shader,"Concrete base", 139,144,143);
                var inner = Mat(shader,"Interior wall", 92,104,111);
                var floor = Mat(shader,"Interior floor", 119,126,126);
                var door = Mat(shader,"Service door", 113,132,144);
                var glass = Mat(shader,"Roof lights", 82,111,128, .18f);
                var dark = Mat(shader,"Hardware", 58,69,76);
                var amber = Mat(shader,"Safety amber", 219,179,56);
                var lamp = Mat(shader,"Lamp diffuser", 211,222,220);

                model = new GameObject("AL03_MaintenanceHangar");
                var structure = Group(model.transform,"Structure");
                var panels = Group(model.transform,"Facade and panel joints");
                var roofGroup = Group(model.transform,"Gable roof");
                var interior = Group(model.transform,"Interior");
                var service = Group(model.transform,"Doors and service fixtures");
                // Full-depth side and rear walls. The front is built around two real openings.
                foreach (int side in new[]{-1,1})
                {
                    Box(structure,"Side wall",new Vector3(side*29.7f,8,Depth*.5f),new Vector3(.6f,Eave,Depth),wall,true);
                    Box(structure,"Side foundation",new Vector3(side*29.7f,.45f,Depth*.5f),new Vector3(1,.9f,Depth),footing,true);
                    for(int i=0;i<8;i++)
                    {
                        float z=2.5f+i*5;
                        Box(panels,"Side cladding panel",new Vector3(side*30.02f,8.4f,z),new Vector3(.11f,14.7f,4.92f),i%3==0?wallAlt:wall);
                        Box(panels,"Side upright seam",new Vector3(side*30.12f,8.4f,z-2.5f),new Vector3(.17f,15.2f,.15f),seam);
                    }
                    Box(panels,"Side eave beam",new Vector3(side*30.13f,15.85f,Depth*.5f),new Vector3(.34f,.65f,Depth),trim);
                }
                Box(structure,"Rear wall",new Vector3(0,8,Depth-.3f),new Vector3(59.4f,Eave,.6f),inner,true);
                for(int i=0;i<10;i++)
                    Box(panels,"Rear cladding panel",new Vector3(-27+i*6,8.4f,Depth+.025f),new Vector3(5.9f,14.7f,.11f),i%3==0?wallAlt:wall);
                foreach(float x in new[]{-27.5f,0f,27.5f})
                    Box(structure,"Front pier",new Vector3(x,8,.35f),new Vector3(x==0?10:5,Eave,.7f),wall,true);
                Box(structure,"Front header",new Vector3(0,14.5f,.35f),new Vector3(60,3,.7f),wall,true);
                Box(structure,"Front fascia",new Vector3(0,15.8f,-.1f),new Vector3(60.7f,.7f,.45f),trim);
                // Solid triangular gable ends; roof is two pitched panels with an actual thickness.
                var gable = Gable();
                MeshPart(structure,"Front gable",gable,wall,Vector3.zero,true);
                MeshPart(structure,"Rear gable",gable,wall,new Vector3(0,0,Depth-.55f),true);
                float angle = Mathf.Atan2(Rise,Width*.5f)*Mathf.Rad2Deg;
                float slopeLength = Mathf.Sqrt(30*30+Rise*Rise);
                foreach (int side in new[]{-1,1})
                {
                    var slope = Group(roofGroup,side<0?"West slope":"East slope");
                    slope.localPosition = new Vector3(side*15,Eave+Rise*.5f,Depth*.5f);
                    slope.localRotation = Quaternion.Euler(0,0,-side*angle);
                    Box(slope,"Roof skin",new Vector3(0,.20f,0),new Vector3(slopeLength+1.25f,.40f,Depth+1.1f),roof,true);
                    for(int i=0;i<8;i++)
                    {
                        float z=-17.5f+i*5;
                        Box(slope,"Standing seam",new Vector3(0,.43f,z),new Vector3(slopeLength+1.18f,.08f,.095f),seam);
                    }
                    // Wide rectangular dark-blue skylight strips are visible from the actual game camera.
                    for(int i=0;i<4;i++)
                    {
                        float z=-13.5f+i*9;
                        Box(slope,"Skylight frame",new Vector3(0,.48f,z),new Vector3(13.4f,.16f,1.9f),trim);
                        Box(slope,"Skylight glass",new Vector3(0,.58f,z),new Vector3(12.9f,.09f,1.43f),glass);
                        Box(slope,"Skylight mullion",new Vector3(0,.64f,z),new Vector3(.13f,.06f,1.43f),trim);
                    }
                    Box(slope,"Eave flashing",new Vector3(side*(slopeLength*.5f+.54f),.17f,0),new Vector3(.18f,.48f,Depth+1.15f),trim);
                    foreach(int end in new[]{-1,1})
                        Box(slope,"Gable flashing",new Vector3(0,.17f,end*(Depth*.5f+.51f)),new Vector3(slopeLength+1.25f,.48f,.17f),trim);
                }
                Box(roofGroup,"Ridge cap",new Vector3(0,Eave+Rise+.45f,Depth*.5f),new Vector3(.82f,.24f,Depth+1.1f),trim);

                // Closed left bay, open right bay. Door leaves are separate groups for later animation.
                var closed = Group(service,"Bay 01 / closed door"); closed.localPosition=new Vector3(-15,0,-.07f);
                for(int i=0;i<4;i++)
                {
                    var leaf=Group(closed,"Leaf "+(i+1));leaf.localPosition=new Vector3(-7.5f+i*5,0,0);
                    Box(leaf,"Door panel",new Vector3(0,6.45f,0),new Vector3(4.94f,12.9f,.45f),door,true);
                    for(int j=1;j<=4;j++) Box(leaf,"Horizontal fold",new Vector3(0,j*2.58f,-.245f),new Vector3(4.93f,.10f,.06f),seam);
                }
                var open = Group(service,"Bay 02 / open door");open.localPosition=new Vector3(15,0,0);
                foreach(int side in new[]{-1,1})
                {
                    var leaf=Group(open,side<0?"Leaf L parked":"Leaf R parked");
                    leaf.localPosition=new Vector3(side*9.15f,0,.2f);
                    Box(leaf,"Stacked door",new Vector3(0,6.35f,0),new Vector3(1.25f,12.7f,.75f),door,true);
                    for(int j=1;j<=4;j++) Box(leaf,"Fold",new Vector3(0,j*2.54f,-.39f),new Vector3(1.24f,.1f,.07f),seam);
                }
                foreach(float cx in new[]{-15f,15f})
                {
                    Box(service,"Portal lintel",new Vector3(cx,13.15f,-.17f),new Vector3(20.8f,.58f,.58f),trim);
                    foreach(int side in new[]{-1,1})
                    {
                        float x=cx+side*10.15f;
                        Box(service,"Portal upright",new Vector3(x,6.5f,-.12f),new Vector3(.45f,13,.55f),trim);
                        Box(service,"Safety post",new Vector3(x,1.25f,-1.05f),new Vector3(.48f,2.5f,.48f),dark,true);
                        for(int j=0;j<3;j++) Box(service,"Safety band",new Vector3(x,.45f+j*.8f,-1.30f),new Vector3(.49f,.37f,.03f),amber);
                    }
                    Box(service,"Exterior lamp housing",new Vector3(cx,14.1f,-.48f),new Vector3(2.1f,.46f,.48f),dark);
                    Box(service,"Exterior lamp lens",new Vector3(cx,14.0f,-.74f),new Vector3(1.85f,.25f,.08f),lamp);
                }
                // Darker floor and readable framing; no fake plane blocking the open bay.
                Box(interior,"Interior slab overlay",new Vector3(0,.026f,Depth*.5f),new Vector3(59.1f,.05f,Depth-.8f),floor);
                for(int i=0;i<4;i++)
                {
                    float z=5+i*10;
                    foreach(int side in new[]{-1,1})
                        Box(interior,"Interior column",new Vector3(side*28.85f,7.7f,z),new Vector3(.7f,15.4f,.65f),trim);
                    Box(interior,"Cross beam",new Vector3(0,15.35f,z),new Vector3(58.1f,.65f,.7f),trim);
                }
                // Side-mounted utility fittings, restrained at this camera scale.
                foreach(float z in new[]{2f,Depth-2f})
                {
                    Box(service,"Rain downpipe",new Vector3(30.35f,8,z),new Vector3(.32f,15.7f,.32f),trim);
                    Box(service,"Pipe shoe",new Vector3(30.62f,.35f,z),new Vector3(.8f,.35f,.4f),trim);
                }
                Box(service,"Electrical enclosure",new Vector3(30.53f,2.2f,7),new Vector3(.9f,3.8f,2.4f),door,true);
                Box(service,"Enclosure cover",new Vector3(31.02f,2.2f,7),new Vector3(.14f,3.45f,2.08f),trim);
                Box(service,"Side personnel door",new Vector3(30.10f,2.1f,13),new Vector3(.22f,4.2f,2.45f),door);
                Box(service,"Side door lintel",new Vector3(30.25f,4.25f,13),new Vector3(.48f,.27f,2.75f),trim);

                AssetDatabase.SaveAssets();
                var savedPrefab=PrefabUtility.SaveAsPrefabAsset(model,PrefabPath,out bool ok);
                if (!ok || savedPrefab == null) throw new IOException("Maintenance hangar prefab save failed.");
                Object.DestroyImmediate(model); model=null;
                AssetDatabase.ImportAsset(PrefabPath,ImportAssetOptions.ForceSynchronousImport);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if(prefab==null) throw new IOException("Saved prefab could not be loaded.");
                if (Child(Child(prefab.transform,"Doors and service fixtures"),"Bay 02 / open door")==null)
                    throw new IOException("Saved open bay missing.");
                instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                if(instance==null) throw new IOException("Maintenance hangar instantiate failed.");
                Undo.IncrementCurrentGroup(); int undo=Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("ART01f maintenance hangar");
                Undo.RecordObject(anchor,"Move warehouse anchor onto apron");
                // Move the empty anchor forward so the entire 60 x 40 structure stays on the apron.
                anchor.localPosition=new Vector3(-85,.08f,16);
                instance.transform.SetParent(anchor,false);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance,"Place maintenance hangar");
                Undo.CollapseUndoOperations(undo);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject=instance;
                Debug.Log("ART01f: maintenance hangar installed. Save scene. No mission, aircraft or camera changes.",instance);
            }
            catch(Exception ex)
            {
                if(model!=null) Object.DestroyImmediate(model);
                if(instance!=null) Object.DestroyImmediate(instance);
                if(anchor!=null) anchor.localPosition=oldAnchor;
                if(created) AssetDatabase.DeleteAsset(Folder);
                Debug.LogException(ex);
            }
        }
        private static Transform Child(Transform p,string name)
        { if(p!=null) foreach(Transform t in p) if(t.name==name) return t; return null; }
        private static Transform Group(Transform p,string name)
        { var t=new GameObject(name).transform;t.SetParent(p,false);return t; }
        private static Material Mat(Shader shader,string name,byte r,byte g,byte b,float smooth=.06f)
        {
            var m=new Material(shader){name=name};m.SetColor("_BaseColor",new Color32(r,g,b,255));
            m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
            AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".mat");return m;
        }
        private static void Box(Transform p,string name,Vector3 pos,Vector3 scale,Material material,bool collision=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=pos;go.transform.localScale=scale;
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
            if(!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        private static Mesh Gable()
        {
            var v=new[]{new Vector3(-30,Eave,0),new Vector3(30,Eave,0),new Vector3(0,Eave+Rise,0),
                new Vector3(-30,Eave,.55f),new Vector3(30,Eave,.55f),new Vector3(0,Eave+Rise,.55f)};
            // Flat normals per face. Cross-product normals point away from the solid.
            var faces=new[]{new[]{0,2,1},new[]{3,4,5},new[]{0,1,4,3},new[]{1,2,5,4},new[]{2,0,3,5}};
            var verts=new System.Collections.Generic.List<Vector3>();var indices=new System.Collections.Generic.List<int>();
            var center=new Vector3(0,Eave+Rise/3,.275f);
            foreach(var face in faces)
            {
                int start=verts.Count;foreach(int i in face)verts.Add(v[i]);
                bool reverse=Vector3.Dot(Vector3.Cross(v[face[1]]-v[face[0]],v[face[2]]-v[face[0]]),center-v[face[0]])>0;
                for(int i=1;i<face.Length-1;i++){indices.Add(start);indices.Add(start+(reverse?i+1:i));indices.Add(start+(reverse?i:i+1));}
            }
            var m=new Mesh{name="Gable end"};m.SetVertices(verts);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,Folder+"/Gable_end.asset");return m;
        }
        private static void MeshPart(Transform p,string name,Mesh mesh,Material mat,Vector3 pos,bool collision)
        {
            var t=Group(p,name);t.localPosition=pos;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(collision)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
}
