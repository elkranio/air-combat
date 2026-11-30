using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirCombat.ArtLab
{
    internal static class ArtLabFoundationAuthoring
    {
        private const string Root = "Assets/_Project/ArtLab";
        private const string Generated = Root + "/Generated";
        private const string ScenePath = Root + "/ArtLab_HighEndLowPoly.unity";
        private const string SourcePipeline = "Assets/_Project/Settings/ArcadeCombat_URP.asset";
        private static readonly Color32[] Meadow = {
            new Color32(116, 145, 91, 255), new Color32(124, 153, 99, 255),
            new Color32(132, 160, 105, 255), new Color32(141, 166, 112, 255),
            new Color32(109, 137, 87, 255) };
        private static Material[] grass, dirt, leaves;
        private static Material bark;
        private static Mesh crown;

        [MenuItem("Air Combat/Art Lab/ART01 - Create Green Foundation")]
        private static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // The first installer could fail immediately after creating an empty folder.
            // Reuse only an empty folder; never overwrite any generated or authored asset.
            if (File.Exists(ScenePath) || (Directory.Exists(Generated) && Directory.GetFileSystemEntries(Generated).Length != 0))
            { Debug.LogWarning("ART01 already exists or contains partial assets. Never regenerate over authored assets."); return; }
            if (Shader.Find("Universal Render Pipeline/Lit") == null ||
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SourcePipeline) == null)
            { Debug.LogError("ART01: shared URP baseline or Lit shader missing; nothing changed."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder(Root, "Generated");
                // NewScene may unload objects loaded before the scene transition.
                // Copy the serialized pipeline asset instead of cloning an in-memory object.
                const string pipelinePath = Generated + "/ArtLab_URP.asset";
                if (!AssetDatabase.CopyAsset(SourcePipeline, pipelinePath))
                    throw new IOException("ART01 could not copy the shared URP baseline.");
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("ART01: Lit shader missing after scene creation.");
                var layout = new GameObject("ART01 / Hero sector").transform;
                grass = new Material[Meadow.Length];
                for (int i = 0; i < grass.Length; i++) grass[i] = Mat(shader, "Meadow_" + i, Meadow[i]);
                dirt = new[] { Mat(shader, "Dirt_0", new Color32(151, 117, 91, 255)),
                    Mat(shader, "Dirt_1", new Color32(160, 125, 99, 255)),
                    Mat(shader, "Dirt_2", new Color32(145, 111, 87, 255)) };
                var concrete = Mat(shader, "Concrete", new Color32(150, 152, 151, 255));
                var taxi = Mat(shader, "Taxiway", new Color32(121, 127, 128, 255));
                var seam = Mat(shader, "Concrete_joint", new Color32(133, 137, 136, 255));
                var ivory = Mat(shader, "Marking_ivory", new Color32(220, 219, 204, 255));
                var yellow = Mat(shader, "Marking_yellow", new Color32(225, 188, 58, 255));
                bark = Mat(shader, "Bark", new Color32(103, 91, 72, 255));
                leaves = new[] { Mat(shader, "Foliage_0", new Color32(103, 135, 91, 255)),
                    Mat(shader, "Foliage_1", new Color32(120, 151, 103, 255)),
                    Mat(shader, "Foliage_2", new Color32(137, 162, 116, 255)) };
                CreateGround(layout);
                var paving = Group(layout, "Pavement");
                Slab(paving, "Main apron", -120, 52, -62, 58, concrete);
                Slab(paving, "Taxiway segment", -210, 210, -101, -68, taxi);
                Slab(paving, "Apron access", -120, 52, -68, -62, concrete);
                // Thin, low-contrast seams are deliberately not a texture grid.
                for (int x = -100; x < 52; x += 24) Mark(paving, "Apron joint", x, -2, .10f, 119f, seam);
                for (int z = -42; z < 58; z += 24) Mark(paving, "Apron joint", -34, z, 171f, .10f, seam);
                for (int x = -198; x < 210; x += 24) Mark(paving, "Taxi edge dash", x, -70, 13f, .50f, ivory);
                Mark(paving, "Taxi guide", 0, -84, 400f, .45f, yellow);
                // Reserved future hangar mouth faces -Z; keep the approach clear.
                Mark(paving, "Hangar lead-in", -12, -42, .55f, 84f, yellow);
                Mark(paving, "Stand line left", -31, -15, .55f, 24f, yellow);
                Mark(paving, "Stand line right", 7, -15, .55f, 24f, yellow);
                Mark(paving, "Stand stop", -12, -3, 38f, .55f, yellow);
                var anchors = Group(layout, "Authoring anchors (empty)");
                Anchor(anchors, "A / Arch hangar mouth", -12, .08f, 4);
                Anchor(anchors, "B / Warehouse front", -85, .08f, 29);
                Anchor(anchors, "C / Parked aircraft", -12, .08f, -23);
                Anchor(anchors, "D / Communications mast", 39, .08f, -28);
                var vegetation = Group(layout, "Trial foliage / biome samples");
                crown = CreateCrown();
                float[,] trees = { {75,-48,1.0f},{87,-35,.82f},{67,-25,.92f},
                    {83,14,1.15f},{96,20,.8f},{68,36,.94f}, {99,49,1.1f},
                    {-146,18,.9f},{-156,32,1.13f},{-139,45,.8f},
                    {30,98,1.0f},{46,107,1.16f},{63,97,.9f},{-53,105,1.1f},{-67,96,.82f} };
                for (int i = 0; i < trees.GetLength(0); i++) Tree(vegetation, trees[i,0], trees[i,1], trees[i,2], i);
                var sunObject = new GameObject("ART01 / Key daylight", typeof(Light));
                var sun = sunObject.GetComponent<Light>();
                sun.type = LightType.Directional; sun.color = new Color(1f, .965f, .91f);
                sun.intensity = 1.35f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .88f;
                sun.shadowBias = .035f; sun.shadowNormalBias = .18f;
                sun.transform.rotation = Quaternion.Euler(49f, -37f, 0f);
                RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.56f, .59f, .62f); RenderSettings.fog = false;
                var camObject = new GameObject("ART01 / Fixed camera", typeof(Camera), typeof(AudioListener));
                camObject.tag = "MainCamera";
                var camera = camObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.63f, .72f, .78f); camera.orthographic = true;
                camera.nearClipPlane = .3f; camera.farClipPlane = 800f; camera.allowMSAA = true;
                var extra = camObject.AddComponent<UniversalAdditionalCameraData>();
                extra.renderShadows = true; extra.renderPostProcessing = false;
                var view = camObject.AddComponent<ArtLabStaticViews>();
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
                if (pipeline == null) throw new InvalidOperationException("ART01: copied URP asset could not be loaded.");
                view.Configure(pipeline); view.SetView(1);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("ART01 scene save failed.");
                Selection.activeGameObject = camObject;
                Debug.Log("ART01 created. Game view / Play: 1 reference, 2 gameplay framing, 3 overview. Static only. No campaign files changed.");
            }
            catch (Exception ex) { Debug.LogException(ex); Debug.LogError("ART01 stopped; inspect new ArtLab assets before retry. Existing missions untouched."); }
        }

        private static Transform Group(Transform parent, string name)
        { var go = new GameObject(name).transform; go.SetParent(parent, false); return go; }
        private static void Anchor(Transform parent, string name, float x, float y, float z)
        { Group(parent, name).localPosition = new Vector3(x,y,z); }
        private static Material Mat(Shader shader, string name, Color color)
        {
            var m = new Material(shader) { name = name }; m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0f); m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, Generated + "/" + name + ".mat"); return m;
        }
        private static float Height(float x, float z)
        {
            // Flat staging area and road; soft relief grows outside the sector.
            float edge = Mathf.Max(Mathf.Abs(x) - 125f, Mathf.Abs(z) - 115f);
            float fade = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0,100,edge));
            if (z >= -106 && z <= -63) fade = 0;
            return -.04f + fade * (2f + 12f * Mathf.PerlinNoise(x*.018f+11,z*.018f+18));
        }
        private static void CreateGround(Transform parent)
        {
            const int nx = 80, nz = 72; const float step = 6f;
            var vertices = new List<Vector3>(nx*nz*6);
            var indices = new List<int>[grass.Length+dirt.Length];
            for (int i=0;i<indices.Length;i++) indices[i] = new List<int>();
            Vector3 Point(int x,int z)
            {
                float px = -240+x*step, pz = -216+z*step;
                // Shared vertex coordinates, jittered away from paved footprint to avoid a checkerboard.
                if (Mathf.Abs(px)>126 || Mathf.Abs(pz)>108)
                {
                    px += (Mathf.PerlinNoise(x*.73f+12,z*.71f+21)-.5f)*2.5f;
                    pz += (Mathf.PerlinNoise(x*.61f+32,z*.83f+7)-.5f)*2.5f;
                }
                return new Vector3(px,Height(px,pz),pz);
            }
            void Triangle(Vector3 a,Vector3 b,Vector3 c)
            {
                Vector3 p=(a+b+c)/3f;
                float roadCenter=81f+3.5f*Mathf.Sin(p.x*.035f);
                bool road=Mathf.Abs(p.z-roadCenter)<7.8f;
                float noise=Mathf.PerlinNoise(p.x*.045f+3,p.z*.045f+9);
                float detail=Mathf.PerlinNoise(p.x*.18f+23,p.z*.18f+19);
                int band=road?grass.Length+Mathf.Clamp(Mathf.FloorToInt(detail*dirt.Length),0,dirt.Length-1)
                    :Mathf.Clamp(Mathf.FloorToInt((noise*.78f+detail*.22f)*grass.Length),0,grass.Length-1);
                int start=vertices.Count; vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices[band].Add(start);indices[band].Add(start+1);indices[band].Add(start+2);
            }
            for(int z=0;z<nz;z++) for(int x=0;x<nx;x++)
            {
                var a=Point(x,z);var b=Point(x+1,z);var c=Point(x,z+1);var d=Point(x+1,z+1);
                if((x+z)%2==0){Triangle(a,c,d);Triangle(a,d,b);}else{Triangle(a,c,b);Triangle(b,c,d);}
            }
            var mesh=new Mesh { name="ArtLab meadow mesh",indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices);mesh.subMeshCount=indices.Length;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Generated+"/Meadow.asset");
            var go=new GameObject("Green terrain / faceted mesh",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
            go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshCollider>().sharedMesh=mesh;
            var materials=new List<Material>(grass);materials.AddRange(dirt);
            var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterials=materials.ToArray();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        private static GameObject Cube(Transform parent,string name,Vector3 p,Vector3 scale,Material mat,bool collision)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(!collision)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        private static void Slab(Transform parent,string name,float x0,float x1,float z0,float z1,Material mat)
        {
            var go=Cube(parent,name,new Vector3((x0+x1)*.5f,.02f,(z0+z1)*.5f),new Vector3(x1-x0,.12f,z1-z0),mat,true);
            go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        private static void Mark(Transform parent,string name,float x,float z,float w,float l,Material mat)
        {
            var go=Cube(parent,name,new Vector3(x,.086f,z),new Vector3(w,.008f,l),mat,false);
            go.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        private static Mesh CreateCrown()
        {
            float t=(1+Mathf.Sqrt(5))/2;
            Vector3[] p={new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),
                new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),
                new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)};
            int[] f={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,
                3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
            var v=new List<Vector3>();var idx=new List<int>();
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {int n=v.Count;v.Add(a);v.Add(b);v.Add(c);idx.Add(n);idx.Add(n+1);idx.Add(n+2);}
            for(int i=0;i<f.Length;i+=3)
            {
                Vector3 a=p[f[i]].normalized,b=p[f[i+1]].normalized,c=p[f[i+2]].normalized;
                Vector3 ab=(a+b).normalized,bc=(b+c).normalized,ca=(c+a).normalized;
                Face(a,ab,ca);Face(b,bc,ab);Face(c,ca,bc);Face(ab,bc,ca);
            }
            var m=new Mesh {name="Trial crown / flat 80 faces"};m.SetVertices(v);m.SetTriangles(idx,0);
            m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Generated+"/TreeCrown.asset");return m;
        }
        private static void Tree(Transform parent,float x,float z,float s,int seed)
        {
            var root=Group(parent,"Trial tree "+seed.ToString("00"));root.localPosition=new Vector3(x,Height(x,z),z);
            root.localScale=Vector3.one*s;root.localRotation=Quaternion.Euler(0,seed*71f,0);
            var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);trunk.name="Trunk";trunk.transform.SetParent(root,false);
            trunk.transform.localPosition=new Vector3(0,3.2f,0);trunk.transform.localScale=new Vector3(.65f,3.2f,.65f);
            trunk.GetComponent<MeshRenderer>().sharedMaterial=bark;
            for(int j=0;j<3;j++)
            {
                var go=new GameObject("Crown "+j,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);
                float angle=j*2.4f+seed;go.transform.localPosition=new Vector3(Mathf.Cos(angle)*1.6f,6.6f+j*.52f,Mathf.Sin(angle)*1.5f);
                go.transform.localScale=new Vector3(3.2f-j*.25f,3.2f-j*.12f,2.9f+j*.1f);
                go.transform.localRotation=Quaternion.Euler(j*13,seed*47+j*31,0);
                go.GetComponent<MeshFilter>().sharedMesh=crown;go.GetComponent<MeshRenderer>().sharedMaterial=leaves[(seed+j)%leaves.Length];
            }
        }
    }
}
