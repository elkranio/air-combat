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
    // ART01g: independent visual-only concrete shelter; local -Z is the entrance.
    internal static class ArtLabShelterAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Folder = Root + "/Generated/HardenedShelter";
        private const string PrefabPath = Folder + "/AL04_HardenedShelter.prefab";
        private const string RowName = "ART01g / Hardened shelters";
        private const float Outer = 9.6f, Inner = 7.6f, Spring = 2f, Depth = 24f;
        private static readonly float[] Centers = { -34f, -4f, 26f };

        [MenuItem("Air Combat/Art Lab/ART01g - Build Hardened Shelters")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01g: open and save ArtLab first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            var layout = sector != null ? sector.transform : null;
            var anchors = Child(layout, "Authoring anchors (empty)");
            var old = Child(anchors, "A / Arch hangar mouth");
            var warehouse = Child(anchors, "B / Warehouse front");
            var paving = Child(layout, "Pavement");
            var parking = Child(layout, "ART01e / Aircraft parking");
            var access = Child(Child(parking, "Apron markings"), "Independent taxi access / E2");
            var lead = Child(paving, "Hangar lead-in");
            var threshold = Child(access, "Hangar threshold guide");
            var fighter = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Generated/AircraftStudyV2/AL02_Lynx_Study_V2.prefab");
            var c4 = fighter != null ? fighter.transform.Find("Airframe/Central fuselage") : null;
            var yellow = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Marking_yellow.mat");
            var ivory = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Marking_ivory.mat");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (Child(layout, RowName) != null || Directory.Exists(Folder) || AssetDatabase.IsValidFolder(Folder))
            { Debug.LogWarning("ART01g: shelter row or assets already exist; no overwrite."); return; }
            if (old == null || old.childCount != 1 || warehouse == null || warehouse.childCount != 1 ||
                !IsInstance(old.GetChild(0).gameObject, Root + "/Generated/ArchHangar/AL01_ArchHangar.prefab") ||
                !IsInstance(warehouse.GetChild(0).gameObject, Root + "/Generated/RectHangar/AL03_MaintenanceHangar.prefab") ||
                (old.localPosition-new Vector3(8,.08f,4)).sqrMagnitude > .001f ||
                (warehouse.localPosition-new Vector3(-85,.08f,16)).sqrMagnitude > .001f ||
                lead == null || threshold == null || lead.childCount != 0 || threshold.childCount != 0 ||
                Mathf.Abs(lead.localPosition.x-8f) > .01f || Mathf.Abs(threshold.localPosition.x-8f) > .01f ||
                c4 == null || c4.GetComponent<MeshFilter>() == null ||
                AssetDatabase.GetAssetPath(c4.GetComponent<MeshFilter>().sharedMesh) != Root + "/Generated/AircraftStudyV2/Central_fuselage_C4.asset" ||
                yellow == null || ivory == null || shader == null)
            { Debug.LogError("ART01g: expected saved F layout, old shelter and C4 fighter; nothing changed."); return; }

            GameObject model = null, row = null;
            bool created = false; int undo = -1;
            try
            {
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root + "/Generated", "HardenedShelter")))
                    throw new IOException("Could not create shelter folder.");
                created = true;
                var concrete = Mat(shader,"Cast concrete",154,155,145);
                var portal = Mat(shader,"Reinforced portal",137,141,132);
                var seam = Mat(shader,"Expansion joints",126,132,124);
                var inner = Mat(shader,"Interior concrete",91,104,101);
                var steel = Mat(shader,"Blast door steel",94,112,107);
                var trim = Mat(shader,"Door stiffeners",73,89,85);
                var dark = Mat(shader,"Hardware",53,63,61);
                var floor = Mat(shader,"Interior slab",123,129,122);
                var lamp = Mat(shader,"Lamp lens",220,221,197);
                model = new GameObject("AL04_HardenedShelter");
                var structure = Group(model.transform,"Reinforced shell");
                var fittings = Group(model.transform,"Exterior fittings");
                var doors = Group(model.transform,"Blast doors");
                var interior = Group(model.transform,"Interior");
                var shell = Shell();
                MeshPart(structure,"Two metre concrete shell",shell,new[]{concrete,inner,portal},true);
                // Thick portal cap above a rectangular 13.2 x 5.3 opening.
                float capY = 5.3f;
                var cap = new List<Vector2>();
                float a0 = Mathf.Asin((capY-Spring)/Inner);
                for(int i=0;i<=12;i++)
                {
                    float a = Mathf.Lerp(Mathf.PI-a0,a0,i/12f);
                    cap.Add(new Vector2(Inner*Mathf.Cos(a),Spring+Inner*Mathf.Sin(a)));
                }
                MeshPart(structure,"Upper blast bulkhead",Prism("Upper bulkhead",cap.ToArray(),0,1.35f),new[]{portal},true);
                foreach(int sign in new[]{-1,1})
                {
                    Box(structure,"Portal pier",new Vector3(sign*7.65f,2.65f,.65f),new Vector3(2.1f,5.3f,1.5f),portal,true);
                    Box(structure,"Portal wing wall",new Vector3(sign*11.35f,1.65f,.75f),new Vector3(3.9f,3.3f,2.1f),portal,true);
                    Box(fittings,"Wing wall cap",new Vector3(sign*11.35f,3.33f,.75f),new Vector3(4.0f,.16f,2.16f),concrete);
                    Box(fittings,"Track end support",new Vector3(sign*12.7f,4.35f,.2f),new Vector3(.38f,2.05f,.52f),trim);
                    Box(fittings,"Door guide post",new Vector3(sign*6.66f,2.65f,-.21f),new Vector3(.20f,5.3f,.23f),trim);
                    Box(fittings,"Safety bollard",new Vector3(sign*7.25f,.9f,-1.7f),new Vector3(.32f,1.8f,.32f),dark,true);
                    for(int i=0;i<3;i++) Box(fittings,"Safety stripe",new Vector3(sign*7.25f,.34f+i*.55f,-1.87f),new Vector3(.33f,.24f,.025f),yellow);
                    var leaf = Group(doors,sign<0?"Leaf L":"Leaf R");
                    leaf.localPosition = new Vector3(sign*10.0f,0,-.52f);
                    Box(leaf,"Armoured sliding slab",new Vector3(0,2.64f,0),new Vector3(6.6f,5.28f,.68f),steel,true);
                    foreach(float y in new[]{.65f,2.64f,4.63f})
                        Box(leaf,"Horizontal stiffener",new Vector3(0,y,-.365f),new Vector3(6.45f,.22f,.13f),trim);
                    foreach(float x in new[]{-2.85f,2.85f})
                        Box(leaf,"Vertical edge",new Vector3(x,2.64f,-.37f),new Vector3(.23f,5.16f,.14f),trim);
                }
                Box(fittings,"Sliding door overhead track",new Vector3(0,5.46f,-.39f),new Vector3(26.65f,.28f,.45f),trim);
                // Track is a low ground fitting, not a blocking collider.
                Box(fittings,"Sliding door ground track",new Vector3(0,.026f,-.52f),new Vector3(26.65f,.05f,.52f),dark);
                Box(fittings,"Portal lamp housing",new Vector3(0,6.3f,-.11f),new Vector3(1.65f,.36f,.42f),dark);
                Box(fittings,"Portal lamp lens",new Vector3(0,6.3f,-.34f),new Vector3(1.38f,.19f,.065f),lamp);
                var rearProfile = Profile(Inner);
                MeshPart(structure,"Solid rear bulkhead",Prism("Rear bulkhead",rearProfile,Depth-1.6f,Depth),new[]{inner},true);
                // Restrained cast-concrete joints, not metal standing seams.
                for(int i=1;i<=3;i++)
                {
                    float z=i*6;
                    var outer = Profile(Outer+.025f);
                    for(int j=0;j<outer.Length-1;j++)
                    {
                        Vector2 a=outer[j], b=outer[j+1];
                        var joint=Box(fittings,"Recess-colour joint",new Vector3((a.x+b.x)*.5f,(a.y+b.y)*.5f,z),
                            new Vector3((b-a).magnitude+.012f,.026f,.085f),seam);
                        joint.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                    }
                }
                foreach(float z in new[]{17.5f,20.8f})
                {
                    Box(fittings,"Vent concrete upstand",new Vector3(2.1f,11.38f,z),new Vector3(1.8f,.85f,1.65f),portal);
                    Box(fittings,"Vent cap",new Vector3(2.1f,11.91f,z),new Vector3(1.9f,.22f,1.72f),trim);
                    Box(fittings,"Vent dark grille",new Vector3(2.1f,11.76f,z-.84f),new Vector3(1.48f,.25f,.045f),dark);
                }
                Box(interior,"Interior slab",new Vector3(0,.025f,11.5f),new Vector3(15.1f,.048f,22.95f),floor);
                foreach(int sign in new[]{-1,1}) foreach(float z in new[]{6f,13f,20f})
                {
                    Box(interior,"Interior fixture",new Vector3(sign*5.9f,5.9f,z),new Vector3(.34f,.3f,1.6f),trim);
                    Box(interior,"Interior diffuser",new Vector3(sign*5.9f,5.71f,z),new Vector3(.29f,.08f,1.42f),lamp);
                }
                AssetDatabase.SaveAssets();
                var saved = PrefabUtility.SaveAsPrefabAsset(model,PrefabPath,out bool ok);
                if (!ok || saved == null) throw new IOException("Shelter prefab save failed.");
                Object.DestroyImmediate(model); model=null;
                AssetDatabase.ImportAsset(PrefabPath,ImportAssetOptions.ForceSynchronousImport);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (prefab == null || prefab.transform.Find("Blast doors/Leaf L") == null || prefab.transform.Find("Blast doors/Leaf R") == null)
                    throw new IOException("Saved shelter door hierarchy missing.");
                Undo.IncrementCurrentGroup(); undo=Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("ART01g hardened shelter row");
                row=new GameObject(RowName);row.transform.SetParent(layout,false);
                var structures=Group(row.transform,"Shelter instances");
                var markings=Group(row.transform,"Independent shelter access");
                for(int i=0;i<Centers.Length;i++)
                {
                    float x=Centers[i];
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    if(instance==null) throw new IOException("Shelter instantiate failed.");
                    instance.transform.SetParent(structures,false);
                    instance.name="H0"+(i+1)+(i==0?" / occupied open":i==1?" / closed":" / empty open");
                    instance.transform.SetLocalPositionAndRotation(new Vector3(x,.08f,24),Quaternion.identity);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    if(i==1)
                    {
                        foreach(int sign in new[]{-1,1})
                        {
                            var leaf=instance.transform.Find(sign<0?"Blast doors/Leaf L":"Blast doors/Leaf R");
                            leaf.localPosition=new Vector3(sign*3.3f,0,-.52f);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(leaf);
                        }
                    }
                    Line(markings,"Shelter branch",P(x,7),P(x,24),.4f,yellow);
                    // Concrete apron stencils H01-H03 sit outside the door/aircraft centerline.
                    Stencil(markings,x+8.8f,18,i+1,ivory);
                }
                var jet=(GameObject)PrefabUtility.InstantiatePrefab(fighter,scene);
                if(jet==null) throw new IOException("Sheltered fighter instantiate failed.");
                jet.transform.SetParent(row.transform,false);jet.name="H01 / Sheltered Lynx";
                // Partially rolled out: nose visible beyond the portal; wheels stay on apron.
                jet.transform.SetLocalPositionAndRotation(new Vector3(Centers[0],1.65f,27.8f),Quaternion.Euler(0,180,0));
                jet.transform.localScale=Vector3.one;
                PrefabUtility.RecordPrefabInstancePropertyModifications(jet.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(jet);
                Line(markings,"Shelter taxi spine",P(Centers[0],7),P(Centers[2],7),.4f,yellow);
                Line(markings,"Independent access from taxiway",P(8,-84),P(8,7),.55f,yellow);
                Undo.RegisterCreatedObjectUndo(row,"Build shelter row");
                // Remove only the original arch instance and its two dedicated lead-in marks.
                Undo.DestroyObjectImmediate(old.GetChild(0).gameObject);
                Undo.DestroyObjectImmediate(lead.gameObject);
                Undo.DestroyObjectImmediate(threshold.gameObject);
                Undo.CollapseUndoOperations(undo);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();Selection.activeGameObject=row;
                Debug.Log("ART01g: three concrete shelters, one closed, one occupied, one empty. Save scene. Old arch assets retained.",row);
            }
            catch(Exception ex)
            {
                if(undo>=0) Undo.RevertAllDownToGroup(undo);
                if(row!=null) Object.DestroyImmediate(row);
                if(model!=null) Object.DestroyImmediate(model);
                if(created) AssetDatabase.DeleteAsset(Folder);
                Debug.LogException(ex);
            }
        }
        private static bool IsInstance(GameObject go,string path) => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)==path;
        private static Transform Child(Transform p,string name)
        { if(p!=null) foreach(Transform t in p) if(t.name==name) return t; return null; }
        private static Transform Group(Transform p,string name)
        { var t=new GameObject(name).transform;t.SetParent(p,false);return t; }
        private static Material Mat(Shader shader,string name,byte r,byte g,byte b)
        {
            var m=new Material(shader){name=name};m.SetColor("_BaseColor",new Color32(r,g,b,255));
            m.SetFloat("_Smoothness",.04f);m.SetFloat("_Metallic",0f);
            AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".mat");return m;
        }
        private static GameObject Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat,bool collider=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=pos;go.transform.localScale=size;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(!collider) Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        private static Vector2[] Profile(float radius)
        {
            const int segments=16;
            var p=new List<Vector2>{new Vector2(-radius,0)};
            for(int i=0;i<=segments;i++)
            {
                float a=Mathf.PI*(1f-i/(float)segments);
                p.Add(new Vector2(radius*Mathf.Cos(a),Spring+radius*Mathf.Sin(a)));
            }
            p.Add(new Vector2(radius,0));return p.ToArray();
        }
        private static Vector3 At(Vector2 p,float z)=>new Vector3(p.x,p.y,z);
        private static Mesh Shell()
        {
            var o=Profile(Outer);var n=Profile(Inner);var b=new MeshBuild(3);
            for(int i=0;i<o.Length-1;i++)
            {
                int j=i+1;Vector2 d=o[j]-o[i];var normal=new Vector3(-d.y,d.x,0);
                b.Face(0,normal,At(o[i],0),At(o[j],0),At(o[j],Depth),At(o[i],Depth));
                b.Face(1,-normal,At(n[i],0),At(n[j],0),At(n[j],Depth),At(n[i],Depth));
                b.Face(2,Vector3.back,At(o[i],0),At(o[j],0),At(n[j],0),At(n[i],0));
                b.Face(2,Vector3.forward,At(o[i],Depth),At(o[j],Depth),At(n[j],Depth),At(n[i],Depth));
            }
            foreach(int i in new[]{0,o.Length-1})
                b.Face(2,Vector3.down,At(o[i],0),At(n[i],0),At(n[i],Depth),At(o[i],Depth));
            return b.Save("Concrete arch shell");
        }
        private static Mesh Prism(string name,Vector2[] p,float z0,float z1)
        {
            var b=new MeshBuild(1);var front=new Vector3[p.Length];var back=new Vector3[p.Length];
            for(int i=0;i<p.Length;i++){front[i]=At(p[i],z0);back[i]=At(p[i],z1);}
            b.Face(0,Vector3.back,front);b.Face(0,Vector3.forward,back);
            for(int i=0;i<p.Length;i++)
            {
                int j=(i+1)%p.Length;Vector2 d=p[j]-p[i];
                b.Face(0,new Vector3(-d.y,d.x,0),front[i],front[j],back[j],back[i]);
            }
            return b.Save(name);
        }
        private static void MeshPart(Transform p,string name,Mesh mesh,Material[] mats,bool collider)
        {
            var t=Group(p,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
            if(collider)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        private sealed class MeshBuild
        {
            private readonly List<Vector3> v=new List<Vector3>();
            private readonly List<int>[] triangles;
            internal MeshBuild(int n){triangles=new List<int>[n];for(int i=0;i<n;i++)triangles[i]=new List<int>();}
            internal void Face(int sub,Vector3 normal,params Vector3[] p)
            {
                int start=v.Count;v.AddRange(p);
                for(int i=1;i<p.Length-1;i++)
                {
                    var n=Vector3.Cross(p[i]-p[0],p[i+1]-p[0]);
                    if(n.sqrMagnitude<1e-10f) continue;
                    bool reverse=Vector3.Dot(n,normal)<0;
                    triangles[sub].Add(start);triangles[sub].Add(start+(reverse?i+1:i));triangles[sub].Add(start+(reverse?i:i+1));
                }
            }
            internal Mesh Save(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.subMeshCount=triangles.Length;
                for(int i=0;i<triangles.Length;i++)m.SetTriangles(triangles[i],i);
                m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".asset");return m;
            }
        }
        private static Vector3 P(float x,float z)=>new Vector3(x,.096f,z);
        private static void Line(Transform p,string name,Vector3 a,Vector3 b,float width,Material mat)
        {
            var d=b-a;var go=Box(p,name,(a+b)*.5f,new Vector3(width,.008f,d.magnitude+.015f),mat);
            go.transform.localRotation=Quaternion.LookRotation(d,Vector3.up);
            go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        private static void Stencil(Transform p,float x,float z,int digit,Material mat)
        {
            var t=Group(p,"H0"+digit+" stencil");
            void S(float ax,float az,float bx,float bz)=>Line(t,"Stencil segment",P(x+ax,z+az),P(x+bx,z+bz),.23f,mat);
            S(-3.2f,-1.35f,-3.2f,1.35f); S(-1.9f,-1.35f,-1.9f,1.35f); S(-3.2f,0,-1.9f,0);
            string[] digits={"abcdef","bc","abdeg","abcdg"};
            for(int i=0;i<2;i++)
            {
                float dx=i==0?-.3f:1.55f;string s=digits[i==0?0:digit];
                void D(char c,float ax,float az,float bx,float bz){if(s.Contains(c.ToString()))S(dx+ax,az,dx+bx,bz);}
                D('a',-.6f,1.35f,.6f,1.35f); D('b',.6f,1.35f,.6f,0); D('c',.6f,0,.6f,-1.35f);
                D('d',-.6f,-1.35f,.6f,-1.35f); D('e',-.6f,0,-.6f,-1.35f); D('f',-.6f,1.35f,-.6f,0);D('g',-.6f,0,.6f,0);
            }
        }
    }
}
