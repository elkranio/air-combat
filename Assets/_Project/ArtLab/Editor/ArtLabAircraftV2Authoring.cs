using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat.ArtLab
{
    // ART01c2: visual-only twin-engine fighter study, +Z forward, Y up.
    // Every mesh/material is owned by ArtLab. No changes to the combat Lynx.
    internal static class ArtLabAircraftV2Authoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string Folder = Root + "/Generated/AircraftStudyV2";
        private const string PrefabPath = Folder + "/AL02_Lynx_Study_V2.prefab";
        private static Material hull, shoulder, wing, underside, glass, frame, dark, metal, orange, rubber;

        [MenuItem("Air Combat/Art Lab/ART01c2 - Build Fighter V2")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01c2: open and save ArtLab first."); return; }
            var sector = Array.Find(scene.GetRootGameObjects(), g => g.name == "ART01 / Hero sector");
            var anchors = sector != null ? sector.transform.Find("Authoring anchors (empty)") : null;
            Transform anchor = null;
            if (anchors != null) foreach (Transform child in anchors)
                if (child.name == "C / Parked aircraft") { anchor = child; break; }
            if (anchor == null || !AssetDatabase.IsValidFolder(Root + "/Generated"))
            { Debug.LogError("ART01c2: missing aircraft anchor or foundation."); return; }
            if (anchor.Find("AL02_Lynx_Study_V2") != null || Directory.Exists(Folder) || AssetDatabase.IsValidFolder(Folder))
            { Debug.LogWarning("ART01c2: existing aircraft/asset folder; nothing overwritten."); return; }
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("ART01c2: URP Lit missing."); return; }
            GameObject model = null, instance = null; bool created = false;
            try
            {
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Root + "/Generated", "AircraftStudyV2")))
                    throw new IOException("AircraftStudy folder creation failed.");
                created = true;
                hull = Mat(shader,"Hull blue grey",72,100,122,.14f);
                shoulder = Mat(shader,"Dorsal panels",105,132,149,.14f);
                wing = Mat(shader,"Wing blue grey",89,116,138,.12f);
                underside = Mat(shader,"Lower airframe",56,77,94,.08f);
                glass = Mat(shader,"Canopy tinted",35,103,127,.56f);
                frame = Mat(shader,"Canopy frame",41,57,69,.17f);
                dark = Mat(shader,"Intakes and nozzles",31,37,43,.12f);
                metal = Mat(shader,"Machined metal",137,148,151,.27f);
                orange = Mat(shader,"Trident orange",220,132,66,.10f);
                rubber = Mat(shader,"Rubber",39,43,47,.03f);
                model = new GameObject("AL02_Lynx_Study_V2");
                var body = Group(model.transform,"Airframe");
                var controls = Group(model.transform,"Control surfaces");
                var cockpit = Group(model.transform,"Cockpit");
                var engines = Group(model.transform,"Engine assemblies");
                var gear = Group(model.transform,"Landing gear / deployed");

                // Sections: z, x, y, half-width, half-height. Nose is a solid taper.
                Part(body,"Central fuselage",hull,Fuselage());
                Loft(body,"Radome",underside,12,R(5.15f,0,-.03f,.43f,.34f),
                    R(6.15f,0,-.055f,.23f,.19f),R(6.8f,0,-.085f,.075f,.07f),R(7.05f,0,-.085f,.025f,.025f));
                Loft(cockpit,"Canopy sill",frame,12,R(1.28f,0,.66f,.29f,.12f),
                    R(2.1f,0,.72f,.60f,.22f),R(3.12f,0,.67f,.60f,.22f),R(4.1f,0,.48f,.43f,.17f),R(4.85f,0,.36f,.10f,.045f));
                Loft(cockpit,"Raised tinted canopy",glass,12,R(1.43f,0,.73f,.29f,.13f),
                    R(2.1f,0,.79f,.54f,.37f),R(2.95f,0,.80f,.56f,.40f),
                    R(3.72f,0,.67f,.44f,.30f),R(4.42f,0,.48f,.25f,.12f),R(4.75f,0,.39f,.10f,.05f));
                Loft(cockpit,"Canopy bow",frame,12,R(2.95f,0,.80f,.57f,.41f),R(3.10f,0,.775f,.547f,.39f));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    string side = sign < 0 ? "L " : "R ";
                    var pod = Group(engines,side+"nacelle");
                    Loft(pod,side+"Engine body",hull,10,R(-5.65f,sign*1.38f,-.08f,.75f,.63f),
                        R(-4.55f,sign*1.38f,-.04f,.85f,.73f),R(-2.2f,sign*1.39f,-.03f,.87f,.73f),
                        R(.1f,sign*1.37f,-.07f,.84f,.67f),R(1.70f,sign*1.34f,-.12f,.75f,.58f));
                    // True recessed ducts. Beveled octagonal front lip and dark internal tunnel.
                    // The rear cap of the nacelle is behind the cavity, not across its mouth.
                    Duct(pod,side+"Intake",shoulder,dark,8,
                        R(1.68f,sign*1.34f,-.12f,.75f,.58f),R(2.32f,sign*1.40f,-.12f,.69f,.51f),
                        R(1.74f,sign*1.34f,-.12f,.49f,.34f),R(2.32f,sign*1.40f,-.12f,.54f,.37f));
                    Loft(pod,side+"Nozzle collar",metal,12,R(-6.02f,sign*1.38f,-.08f,.68f,.57f),
                        R(-5.63f,sign*1.38f,-.08f,.76f,.64f));
                    Duct(pod,side+"Nozzle",dark,underside,12,
                        R(-6.02f,sign*1.38f,-.08f,.68f,.57f),R(-6.37f,sign*1.38f,-.08f,.57f,.48f),
                        R(-6.05f,sign*1.38f,-.08f,.36f,.31f),R(-6.37f,sign*1.38f,-.08f,.46f,.38f));
                    // Swept glove and wing: a bold silhouette with geometric two-tone panels.
                    Panel(body,side+"wing glove",shoulder,sign,
                        W(.73f,2.45f,.40f,-.34f),W(2.35f,.86f,.36f,-.25f),
                        W(2.83f,-1.1f,.27f,-.19f),W(1.10f,-2.72f,.35f,-.28f));
                    Panel(controls,side+"main wing",wing,sign,
                        W(2.04f,.63f,.22f,-.19f),W(4.25f,-1.37f,.09f,-.075f),
                        W(4.25f,-2.57f,.09f,-.075f),W(2.42f,-3.42f,.18f,-.15f),W(1.9f,-2.45f,.20f,-.16f));
                    Panel(controls,side+"painted wing tip",orange,sign,
                        W(4.25f,-1.37f,.09f,-.075f),W(5.16f,-2.19f,.055f,-.05f),
                        W(5.16f,-2.34f,.055f,-.05f),W(4.25f,-2.57f,.09f,-.075f));
                    Panel(controls,side+"tailplane",wing,sign,
                        W(1.42f,-3.72f,.22f,-.14f),W(3.48f,-4.76f,.13f,-.08f),
                        W(3.52f,-5.43f,.08f,-.055f),W(1.53f,-6.02f,.16f,-.11f));
                    Fin(controls,side+"canted vertical fin",shoulder,sign,
                        new Vector2(.36f,-3.05f),new Vector2(2.28f,-4.22f),
                        new Vector2(2.34f,-5.20f),new Vector2(.36f,-5.95f));
                    // Gear is separate and can later be hidden or animated, not merged into the hull.
                    Wheel(gear,side+"main wheel",new Vector3(sign*1.72f,-1.11f,-2.62f),.46f,.25f);
                }
                Wheel(gear,"Nose wheel",new Vector3(0,-1.16f,3.8f),.41f,.21f);
                AssetDatabase.SaveAssets();
                var prefab = PrefabUtility.SaveAsPrefabAsset(model, PrefabPath);
                if (prefab == null) throw new IOException("Aircraft prefab save failed.");
                Object.DestroyImmediate(model); model = null;
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                if (instance == null) throw new IOException("Aircraft instance failed.");
                instance.transform.SetParent(anchor,false);
                // Gear bottom is -1.57. Stand to the right of V1, at the same heading and scale.
                instance.transform.SetLocalPositionAndRotation(new Vector3(14f,1.57f,10f),Quaternion.Euler(0,180,0));
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance,"ART01c2 place fighter study");
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = instance;
                Debug.Log("ART01c2: fighter study installed. Save scene; evaluate from the existing static camera. No combat assets changed.",instance);
            }
            catch (Exception ex)
            {
                if (model != null) Object.DestroyImmediate(model);
                if (instance != null) Object.DestroyImmediate(instance);
                if (created) AssetDatabase.DeleteAsset(Folder);
                Debug.LogException(ex); Debug.LogError("ART01c2 stopped; removed new aircraft assets.");
            }
        }
        [MenuItem("Air Combat/Art Lab/ART01c4 - Flatten V2 Fuselage")]
        private static void FlattenExisting()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty)
            { Debug.LogWarning("ART01c4: open and save ArtLab first."); return; }
            const string meshPath = Folder + "/Central_fuselage_C4.asset";
            const string originalPath = Folder + "/Central_fuselage.asset";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var center = prefab != null ? prefab.transform.Find("Airframe/Central fuselage") : null;
            var current = center != null ? center.GetComponent<MeshFilter>() : null;
            string currentPath = current != null ? AssetDatabase.GetAssetPath(current.sharedMesh) : "";
            if (currentPath != originalPath && currentPath != meshPath)
            { Debug.LogError("ART01c4: unexpected V2 mesh binding; nothing changed."); return; }
            GameObject contents = null;
            Mesh temporary = null;
            try
            {
                // Persist a new mesh asset rather than copying into the imported mesh in memory.
                // Old assets remain for rollback, and every prefab instance uses the same new mesh.
                var replacement = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                temporary = Fuselage().Mesh("Central fuselage C4");
                if (replacement == null)
                {
                    AssetDatabase.CreateAsset(temporary, meshPath);
                    temporary = null; // ownership transferred to AssetDatabase
                }
                else
                {
                    // A retry is allowed only for a mesh with our expected geometry.
                    if (replacement.vertexCount != temporary.vertexCount ||
                        (replacement.bounds.min - temporary.bounds.min).sqrMagnitude > .000001f ||
                        (replacement.bounds.max - temporary.bounds.max).sqrMagnitude > .000001f)
                        throw new InvalidOperationException("Unexpected existing C4 mesh; inspect it before retry.");
                    var a = replacement.vertices; var b = temporary.vertices;
                    for (int i = 0; i < a.Length; i++)
                        if ((a[i] - b[i]).sqrMagnitude > .000001f)
                            throw new InvalidOperationException("Existing C4 mesh has different vertices.");
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(meshPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                replacement = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (replacement == null) throw new IOException("C4 mesh could not be reloaded.");
                contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                var target = contents.transform.Find("Airframe/Central fuselage");
                if (target == null || target.GetComponent<MeshFilter>() == null)
                    throw new InvalidOperationException("V2 central mesh filter is missing.");
                target.GetComponent<MeshFilter>().sharedMesh = replacement;
                var oldSpine = contents.transform.Find("Airframe/Dorsal spine");
                if (oldSpine != null) Object.DestroyImmediate(oldSpine.gameObject);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath, out bool saved);
                if (!saved) throw new IOException("V2 prefab save failed.");
                PrefabUtility.UnloadPrefabContents(contents); contents = null;
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var verified = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var verifiedCenter = verified != null ? verified.transform.Find("Airframe/Central fuselage") : null;
                if (verifiedCenter == null || verified.transform.Find("Airframe/Dorsal spine") != null ||
                    AssetDatabase.GetAssetPath(verifiedCenter.GetComponent<MeshFilter>().sharedMesh) != meshPath)
                    throw new IOException("C4 prefab verification failed after import.");
                Debug.Log("ART01c4: verified saved prefab uses Central_fuselage_C4.asset and has no separate dorsal spine. Save scene; commit mesh, meta and prefab.", verified);
            }
            catch (Exception ex) { Debug.LogException(ex); Debug.LogError("ART01c4 stopped; new mesh, if created, is retained for safe retry."); }
            finally
            {
                if (contents != null) PrefabUtility.UnloadPrefabContents(contents);
                if (temporary != null) Object.DestroyImmediate(temporary);
            }
        }
        private static Transform Group(Transform parent,string name)
        { var t = new GameObject(name).transform; t.SetParent(parent,false); return t; }
        private static Material Mat(Shader shader,string name,byte r,byte g,byte b,float smooth)
        {
            var m = new Material(shader) {name=name}; m.SetColor("_BaseColor",new Color32(r,g,b,255));
            m.SetFloat("_Smoothness",smooth); m.SetFloat("_Metallic",0f);
            AssetDatabase.CreateAsset(m,Folder+"/"+name.Replace(' ','_')+".mat");return m;
        }
        private struct Ring { public float z,x,y,w,h; }
        private static Ring R(float z,float x,float y,float w,float h) => new Ring{z=z,x=x,y=y,w=w,h=h};
        private struct WingPoint { public float x,z,top,bottom; }
        private static WingPoint W(float x,float z,float top,float bottom) => new WingPoint{x=x,z=z,top=top,bottom=bottom};
        private static Vector3 Avg(params Vector3[] p)
        { Vector3 c=Vector3.zero; foreach(var v in p)c+=v; return c/p.Length; }
        // C4: lower the dorsal crown by ~23-25% behind the canopy, keep the belly
        // at the original height, and widen the shoulders to merge into the pods.
        // Forward rings, canopy, radome and gear remain unchanged.
        private static Builder Fuselage() => LoftBuilder(12,
            R(-5.65f,0,.03f,.52f,.29f),R(-4.4f,0,.045f,.98f,.425f),
            R(-1.7f,0,.075f,1.35f,.585f),R(.8f,0,.08f,1.28f,.64f),
            R(2.6f,0,.11f,.87f,.63f),R(4.25f,0,.035f,.62f,.47f),
            R(5.15f,0,-.03f,.43f,.34f));
        private static void Loft(Transform parent,string name,Material mat,int sides,params Ring[] rings)
        { Part(parent,name,mat,LoftBuilder(sides,rings)); }
        private static Builder LoftBuilder(int sides,params Ring[] rings)
        {
            var b=new Builder(); var sections=new Vector3[rings.Length][];
            for(int j=0;j<rings.Length;j++)
            {
                var r=rings[j]; sections[j]=new Vector3[sides];
                for(int i=0;i<sides;i++) { float a=2*Mathf.PI*i/sides; sections[j][i]=new Vector3(r.x+r.w*Mathf.Cos(a),r.y+r.h*Mathf.Sin(a),r.z); }
            }
            for(int j=0;j<sections.Length-1;j++)
            {
                var a=sections[j];var c=sections[j+1];var inside=(Avg(a)+Avg(c))*.5f;
                for(int i=0;i<sides;i++){int k=(i+1)%sides;b.Face(inside,a[i],a[k],c[k],c[i]);}
            }
            b.Face(Avg(sections[1]),sections[0]); b.Face(Avg(sections[sections.Length-2]),sections[sections.Length-1]);
            return b;
        }
        private static Vector3[] Section(Ring r,int n)
        {
            var points=new Vector3[n];
            for(int i=0;i<n;i++){float a=2*Mathf.PI*i/n;points[i]=new Vector3(r.x+r.w*Mathf.Cos(a),r.y+r.h*Mathf.Sin(a),r.z);}
            return points;
        }
        private static void Duct(Transform parent,string name,Material skin,Material lining,int n,Ring outerBack,Ring outerLip,Ring innerBack,Ring innerLip)
        {
            var ob=Section(outerBack,n);var ol=Section(outerLip,n);
            var ib=Section(innerBack,n);var il=Section(innerLip,n);
            var exterior=new Builder();var interior=new Builder();
            for(int i=0;i<n;i++)
            {
                int k=(i+1)%n;
                Vector3 wall=Avg(ob[i],ob[k],ol[i],ol[k],ib[i],ib[k],il[i],il[k]);
                exterior.Face(wall,ob[i],ob[k],ol[k],ol[i]);
                exterior.Face(wall,ol[i],ol[k],il[k],il[i]);
                exterior.Face(wall,ob[i],ib[i],ib[k],ob[k]);
                interior.Face(wall,ib[i],il[i],il[k],ib[k]);
            }
            // Dark recessed back plate faces the opening, whichever direction the duct points.
            interior.Face(Avg(ib)-Vector3.forward*Mathf.Sign(innerLip.z-innerBack.z),ib);
            Part(parent,name+" lip and shell",skin,exterior);
            Part(parent,name+" recessed lining",lining,interior);
        }
        [MenuItem("Air Combat/Art Lab/ART01c2 - Toggle V2 85 Percent Scale")]
        private static void ToggleScale()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath) return;
            var sector=Array.Find(scene.GetRootGameObjects(),g=>g.name=="ART01 / Hero sector");
            var anchors=sector!=null?sector.transform.Find("Authoring anchors (empty)"):null;
            Transform v2=null;
            if(anchors!=null) foreach(Transform a in anchors) if(a.name=="C / Parked aircraft") v2=a.Find("AL02_Lynx_Study_V2");
            if(v2==null){Debug.LogWarning("Build Fighter V2 first.");return;}
            Undo.RecordObject(v2,"V2 scale comparison");
            float scale=v2.localScale.x>.92f?.85f:1f;
            v2.localScale=Vector3.one*scale;var p=v2.localPosition;p.y=1.57f*scale;v2.localPosition=p;
            PrefabUtility.RecordPrefabInstancePropertyModifications(v2);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("ART01c2 V2 scale: "+scale.ToString("P0"),v2);
        }
        private static void Panel(Transform parent,string name,Material mat,int sign,params WingPoint[] outline)
        {
            var a=new Vector3[outline.Length];var c=new Vector3[outline.Length];
            for(int i=0;i<outline.Length;i++){var p=outline[i];a[i]=new Vector3(sign*p.x,p.top,p.z);c[i]=new Vector3(sign*p.x,p.bottom,p.z);}
            Solid(parent,name,mat,a,c);
        }
        private static void Fin(Transform parent,string name,Material mat,int sign,params Vector2[] outline)
        {
            var a=new Vector3[outline.Length];var c=new Vector3[outline.Length];
            for(int i=0;i<outline.Length;i++){var p=outline[i];float x=sign*(1.53f+.20f*p.x);float thickness=Mathf.Lerp(.16f,.055f,Mathf.InverseLerp(.36f,2.34f,p.x));a[i]=new Vector3(x+thickness,p.x,p.y);c[i]=new Vector3(x-thickness,p.x,p.y);}
            Solid(parent,name,mat,a,c);
        }
        private static void Solid(Transform parent,string name,Material mat,Vector3[] a,Vector3[] c)
        {
            var b=new Builder();Vector3 inside=(Avg(a)+Avg(c))*.5f;
            b.Face(inside,a); b.Face(inside,c);
            for(int i=0;i<a.Length;i++){int k=(i+1)%a.Length;b.Face(inside,a[i],a[k],c[k],c[i]);}
            Part(parent,name,mat,b);
        }
        private static void Wheel(Transform parent,string name,Vector3 center,float radius,float halfWidth)
        {
            var root=Group(parent,name);root.localPosition=center;
            var b=new Builder();const int n=12;
            var a=new Vector3[n];var c=new Vector3[n];
            for(int i=0;i<n;i++){float t=i*2*Mathf.PI/n;a[i]=new Vector3(-halfWidth,radius*Mathf.Cos(t),radius*Mathf.Sin(t));c[i]=new Vector3(halfWidth,a[i].y,a[i].z);}
            b.Face(Vector3.zero,a);b.Face(Vector3.zero,c);
            for(int i=0;i<n;i++){int k=(i+1)%n;b.Face(Vector3.zero,a[i],a[k],c[k],c[i]);}
            Part(root,name+" tyre",rubber,b);
            var strut=GameObject.CreatePrimitive(PrimitiveType.Cube);strut.name="Strut";strut.transform.SetParent(root,false);
            strut.transform.localPosition=new Vector3(0,.48f,0);strut.transform.localScale=new Vector3(.24f,1.08f,.26f);
            Object.DestroyImmediate(strut.GetComponent<Collider>());strut.GetComponent<MeshRenderer>().sharedMaterial=metal;
            var hub=new Builder(); var ha=new Vector3[n]; var hc=new Vector3[n];
            for(int i=0;i<n;i++){float t=i*2*Mathf.PI/n;ha[i]=new Vector3(-halfWidth-.015f,radius*.53f*Mathf.Cos(t),radius*.53f*Mathf.Sin(t));hc[i]=new Vector3(halfWidth+.015f,ha[i].y,ha[i].z);}
            hub.Face(Vector3.zero,ha);hub.Face(Vector3.zero,hc);
            for(int i=0;i<n;i++){int k=(i+1)%n;hub.Face(Vector3.zero,ha[i],ha[k],hc[k],hc[i]);}
            Part(root,name+" hub",metal,hub);
        }
        private static void Part(Transform parent,string name,Material mat,Builder b)
        {
            var mesh=b.Mesh(name);AssetDatabase.CreateAsset(mesh,Folder+"/"+name.Replace(' ','_')+".asset");
            var t=Group(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        private sealed class Builder
        {
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<int> indices=new List<int>();
            internal void Face(Vector3 inside,params Vector3[] p)
            {
                // Independent vertices per face keep hard low-poly normals. Unity winding
                // uses the cross product of triangle edges for the visible normal.
                var n=Vector3.Cross(p[1]-p[0],p[2]-p[0]);
                bool reverse=Vector3.Dot(n,inside-p[0])>0;
                int start=vertices.Count;vertices.AddRange(p);
                for(int i=1;i<p.Length-1;i++){indices.Add(start);indices.Add(start+(reverse?i+1:i));indices.Add(start+(reverse?i:i+1));}
            }
            internal Mesh Mesh(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
    }
}
