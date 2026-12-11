using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // CLOUD01: immutable source scene -> independent visual review copy. All cloud shapes
    // are reproducible from this generator; no Blender dependency or runtime mesh builds.
    public static class M01CloudStudyAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/M01CloudStudySandbox.unity";
        const string ArtParent = Base + "Art/Environment";
        const string Art = ArtParent + "/M01CloudStudy01";
        const string RootName = "M01 / CLOUD01 comparison";
        const string Menu = "Air Combat/Authoring/M01 Clouds/";
        const float FlightY = 78f;

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("CLOUD01: " + message);
        }
        static string Hash(string path)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
        }
        static Scene IdleScene()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount == 1 &&
                 PrefabStageUtility.GetCurrentPrefabStage() == null, "use one idle Edit Mode scene.");
            var s = SceneManager.GetActiveScene();
            Need(s.IsValid() && s.isLoaded && !string.IsNullOrEmpty(s.path), "open a saved scene.");
            return s;
        }
        static M01CloudStudyReview Review(Scene s)
        {
            Need(s.path == Destination, "open M01CloudStudySandbox, not the working mountains.");
            var r = s.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<M01CloudStudyReview>(true)).ToArray();
            Need(r.Length == 1 && r[0] && r[0].gameObject.activeInHierarchy, "missing unique active review controller.");
            return r[0];
        }
        static MeshFilter Chunk(Scene s, string name)
        {
            var matches = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(false))
                .Where(m => m && m.name == name && m.transform.parent && m.transform.parent.name == "M01 / RIDGE_LAYOUT_CORRECT02").ToArray();
            Need(matches.Length == 1 && matches[0].sharedMesh && matches[0].sharedMesh.isReadable,
                "expected one readable active " + name + " in derived ridge.");
            return matches[0];
        }

        [MenuItem(Menu + "01 Install / open saved study")]
        public static void Install()
        {
            var initial = IdleScene();
            Need(!initial.isDirty, "save your current scene first; no automatic save/discard.");
            if (File.Exists(Destination))
            {
                var existing = initial.path == Destination ? initial : EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                Review(existing);
                Debug.Log("CLOUD01 already installed; opened saved study. No regeneration.");
                return;
            }
            Need(initial.path == Source, "open the current saved M01MountainAuthoringSandbox before first install.");
            Need(!AssetDatabase.IsValidFolder(Art) && !Directory.Exists(Art) && !File.Exists(Art + ".meta"),
                "generated art already exists without the scene; inspect before retrying.");
            var sourceHash = Hash(Source);
            var source05 = Chunk(initial, "Layout_05"); var source06 = Chunk(initial, "Layout_06");
            var protectedPaths = new[] { AssetDatabase.GetAssetPath(source05.sharedMesh), AssetDatabase.GetAssetPath(source06.sharedMesh) }
                .Distinct().ToArray();
            Need(protectedPaths.All(p => !string.IsNullOrEmpty(p) && File.Exists(p)), "mountains must be persistent assets.");
            var protectedHashes = protectedPaths.Select(Hash).ToArray();
            // Measure actual current, possibly Codex-polished meshes, not old JSON/guessed coordinates.
            var plan = Plan(new Surface(source05), new Surface(source06));
            var shader = Shader.Find("TridentElite/MountainCloudStudy");
            Need(shader && shader.isSupported, "cloud shader missing or unsupported; inspect shader Console.");
            bool madeScene = false, madeArt = false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source, Destination), "scene copy failed."); madeScene = true;
                var scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                Need(scene.path == Destination, "unexpected open scene.");
                Chunk(scene, "Layout_05"); Chunk(scene, "Layout_06");
                // Full original terrain/obstacle context is retained. The old review's F5-F7
                // handlers are disabled only here so the accepted copied rock material stays put.
                foreach (var old in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<M01ChunkLayoutCorrect02Review>(true)))
                    old.enabled = false;
                var guid = AssetDatabase.CreateFolder(ArtParent, "M01CloudStudy01");
                Need(!string.IsNullOrEmpty(guid), "could not create dedicated art folder."); madeArt = true;
                var noise = MakeNoise(); AssetDatabase.CreateAsset(noise, Art + "/CloudDensity.asset");
                var mats = Materials(shader, noise);
                var root = new GameObject(RootName);
                var variants = new GameObject[4];
                for (int v = 0; v < 4; v++)
                {
                    var group = new GameObject(M01CloudStudyReview.Names[v+1]);
                    group.transform.SetParent(root.transform, false);
                    variants[v] = group;
                    BuildFamily(group.transform, plan.Seam, "SeamCloud", v, mats);
                    BuildFamily(group.transform, plan.Peak, "PeakCloud", v, mats);
                }
                var review = root.AddComponent<M01CloudStudyReview>();
                review.Configure(variants, plan.Seam.Anchor, plan.Peak.Anchor);
                Need(Hash(Source) == sourceHash && protectedPaths.Select(Hash).SequenceEqual(protectedHashes),
                    "source scene or source meshes unexpectedly changed.");
                EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene), "could not save independent study scene.");
                Selection.activeGameObject = root;
                Debug.Log($"CLOUD01 INSTALLED: {Destination}\nSeam {plan.Seam.Anchor:F1}; peak crest {plan.Crest:F1}; cloud ring {plan.Peak.Anchor:F1}\nF5 OFF / F6 A / F7 B / F8 C / F9 D / F10 freeze. Edit: Select(0..4, time). CapturePair().");
            }
            catch
            {
                // Only assets created by this invocation are removed; the source was never saved.
                if (madeScene && SceneManager.GetActiveScene().path == Destination)
                    EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
                if (madeScene) AssetDatabase.DeleteAsset(Destination);
                if (madeArt) AssetDatabase.DeleteAsset(Art);
                Shader.SetGlobalFloat("_TridentCloudTime", 0f);
                throw;
            }
        }

        // Selection changes only this saved comparison copy, not materials or source assets.
        public static void Select(int mode, float time = 0f)
        {
            var scene = IdleScene(); var r = Review(scene); r.Select(mode, time);
            EditorSceneManager.MarkSceneDirty(scene);
            SceneView.RepaintAll();
            Debug.Log("CLOUD01: " + M01CloudStudyReview.Names[mode] + " / time " + time.ToString("F2", CultureInfo.InvariantCulture));
        }
        [MenuItem(Menu + "02 Off")] public static void Off() => Select(0);
        [MenuItem(Menu + "03 A Faceted")] public static void A() => Select(1);
        [MenuItem(Menu + "04 B Layered")] public static void B() => Select(2);
        [MenuItem(Menu + "05 C Density")] public static void C() => Select(3);
        [MenuItem(Menu + "06 D Hybrid")] public static void D() => Select(4);
        [MenuItem(Menu + "07 Capture seam and peak")]
        public static void CapturePair()
        {
            var scene = IdleScene(); var r = Review(scene);
            var camera = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ArcadeCameraFollow>(false))
                .Single(c => c.enabled && c.gameObject.activeInHierarchy);
            var fields = new SerializedObject(camera);
            var rot = Quaternion.Euler(fields.FindProperty("pitch").floatValue, fields.FindProperty("yaw").floatValue, 0f);
            var forward = rot * Vector3.forward;
            Need(forward.y < -.1f, "unexpected camera orientation.");
            // Project the cloud center onto the same Y78 focus plane; no raised camera/zoom.
            Vector3 Project(Vector3 p) => p + forward * ((FlightY - p.y) / forward.y);
            var seam = Project(r.SeamCenter); var peak = Project(r.PeakCenter);
            var a = ArtCapture.CapturePoint(seam.x, seam.z, 1f, 1600, 900, FlightY);
            var b = ArtCapture.CapturePoint(peak.x, peak.z, 1f, 1600, 900, FlightY);
            Debug.Log("CLOUD01 " + M01CloudStudyReview.Names[r.Selected] + "\nSEAM: " + a + "\nPEAK: " + b);
        }
        public static void Capture(int mode, float time = 0f) { Select(mode, time); CapturePair(); }

        // Fast vertical surface queries in world coordinates. No physics or terrain changes.
        sealed class Surface
        {
            const float Cell = 16f;
            public readonly Vector3[] Points;
            public readonly Bounds Bounds;
            readonly int[] indices;
            readonly Dictionary<Vector2Int,List<int>> bins = new Dictionary<Vector2Int,List<int>>();
            static int Bin(float x) => Mathf.FloorToInt(x / Cell);
            public Surface(MeshFilter f)
            {
                var mesh = f.sharedMesh;
                Points = mesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
                Need(Points.Length > 0, "empty mountain mesh.");
                var b = new Bounds(Points[0], Vector3.zero);
                foreach (var p in Points) b.Encapsulate(p);
                Bounds = b; indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = Points[indices[i]]; var c = Points[indices[i+1]]; var d = Points[indices[i+2]];
                    int x0 = Bin(Mathf.Min(a.x,c.x,d.x)), x1 = Bin(Mathf.Max(a.x,c.x,d.x));
                    int z0 = Bin(Mathf.Min(a.z,c.z,d.z)), z1 = Bin(Mathf.Max(a.z,c.z,d.z));
                    for (int x=x0; x<=x1; x++) for (int z=z0; z<=z1; z++)
                    {
                        var key = new Vector2Int(x,z);
                        if (!bins.TryGetValue(key,out var list)) bins[key] = list = new List<int>();
                        list.Add(i);
                    }
                }
            }
            public float Top(float x, float z)
            {
                if (!bins.TryGetValue(new Vector2Int(Bin(x),Bin(z)), out var list)) return float.NegativeInfinity;
                float result = float.NegativeInfinity;
                foreach (int i in list)
                {
                    var a=Points[indices[i]]; var b=Points[indices[i+1]]-a; var c=Points[indices[i+2]]-a;
                    float det=b.x*c.z-b.z*c.x;
                    if (Mathf.Abs(det)<1e-6f) continue;
                    float px=x-a.x,pz=z-a.z;
                    float u=(px*c.z-pz*c.x)/det, v=(b.x*pz-b.z*px)/det;
                    if (u>=-1e-4f && v>=-1e-4f && u+v<=1.0001f) result=Mathf.Max(result,a.y+u*b.y+v*c.y);
                }
                return result;
            }
        }
        sealed class CloudPath
        {
            public readonly Vector3 Anchor;
            public readonly Vector3[] Points; // world path; geometry becomes anchor-local
            public readonly float Width, Height;
            public CloudPath(Vector3 anchor, Vector3[] points, float width, float height)
            { Anchor=anchor; Points=points; Width=width; Height=height; }
        }
        sealed class CloudPlan
        {
            public CloudPath Seam, Peak;
            public Vector3 Crest;
        }
        static Vector3 Horizontal(Vector3 v) => new Vector3(v.x,0f,v.z);
        static CloudPlan Plan(Surface a, Surface b)
        {
            float x0=Mathf.Max(a.Bounds.min.x,b.Bounds.min.x), x1=Mathf.Min(a.Bounds.max.x,b.Bounds.max.x);
            float z0=Mathf.Max(a.Bounds.min.z,b.Bounds.min.z), z1=Mathf.Min(a.Bounds.max.z,b.Bounds.max.z);
            Need(x1>x0 && z1>z0, "05/06 bounds do not overlap; inspect actual seam.");
            var middle=new Vector3((x0+x1)*.5f,0f,(z0+z1)*.5f);
            Vector3 seam=Vector3.zero; float best=float.PositiveInfinity;
            int nx=Mathf.Clamp(Mathf.CeilToInt((x1-x0)/3f),2,90), nz=Mathf.Clamp(Mathf.CeilToInt((z1-z0)/3f),2,90);
            for(int ix=0;ix<=nx;ix++) for(int iz=0;iz<=nz;iz++)
            {
                float x=Mathf.Lerp(x0,x1,ix/(float)nx), z=Mathf.Lerp(z0,z1,iz/(float)nz);
                float ya=a.Top(x,z), yb=b.Top(x,z);
                if(ya<FlightY+5 || yb<FlightY+5) continue;
                // Prefer a high overlap where visible surfaces actually meet, not AABB center alone.
                float score=Mathf.Abs(ya-yb)*2f+Horizontal(new Vector3(x,0,z)-middle).magnitude*.22f-Mathf.Min(ya,yb)*.14f;
                if(score<best){best=score;seam=new Vector3(x,Mathf.Max(ya,yb)+4f,z);}
            }
            Need(!float.IsInfinity(best), "no high shared seam surface sampled; no guessed cloud placement.");
            var tangent=Horizontal(a.Bounds.center-b.Bounds.center).normalized;
            Need(tangent.sqrMagnitude>.9f,"invalid ridge direction.");
            var side=Vector3.Cross(Vector3.up,tangent);
            float Top(float x,float z)=>Mathf.Max(a.Top(x,z),b.Top(x,z));
            // Use the ridge footprint to keep the seam ribbon local, not across the flight lane.
            float Reach(Vector3 center,Vector3 direction,float level,float cap)
            {
                float last=0;
                for(float r=2;r<=cap;r+=2)
                {var p=center+direction*r;if(Top(p.x,p.z)<level)break;last=r;}
                return last;
            }
            float left=Mathf.Clamp(Reach(seam,-side,FlightY+4,42)*.74f,15f,33f);
            float right=Mathf.Clamp(Reach(seam,side,FlightY+4,42)*.74f,15f,33f);
            var seamPoints=new Vector3[21];
            for(int i=0;i<seamPoints.Length;i++)
            {
                float t=i/(float)(seamPoints.Length-1), q=t*2-1;
                var p=seam+side*(q<0?q*left:q*right)+tangent*(Mathf.Sin(t*Mathf.PI)*5f+q*3f);
                float h=Top(p.x,p.z);
                // Draped but not painted on the rock. Ends descend softly; core clears both surfaces.
                p.y=seam.y-8f*q*q;
                if(!float.IsInfinity(h))p.y=Mathf.Max(p.y,h+2.5f);
                seamPoints[i]=p;
            }
            // A real crest, away from the seam. Peak cloud sits below it, on an incomplete arc.
            var eligible=a.Points.Where(p=>Horizontal(p-seam).magnitude>=65f && p.y>FlightY+32f).ToArray();
            Need(eligible.Length>0,"could not find separate high crest on Layout_05.");
            var crest=eligible.OrderByDescending(p=>p.y).First();
            float ringY=crest.y-19f;
            var arc=new Vector3[25];
            for(int i=0;i<arc.Length;i++)
            {
                float t=i/(float)(arc.Length-1);
                // Mostly camera-facing south arc, deliberately asymmetric and incomplete.
                float angle=Mathf.Lerp(165f,350f,t)*Mathf.Deg2Rad;
                var dir=new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));
                float r=Reach(crest,dir,ringY,82f);
                float floor=Reach(crest,dir,FlightY,105f);
                // Keep near the actual high contour; only a small outward offset, no giant halo.
                r=Mathf.Clamp(r+4f,8f,Mathf.Max(8f,Mathf.Min(76f,floor-3f)));
                arc[i]=new Vector3(crest.x,ringY+1.5f*Mathf.Sin(t*5f),crest.z)+dir*r;
            }
            // Reduce abrupt radius jumps on irregular peaks without touching mountain geometry.
            for(int pass=0;pass<2;pass++)
            {
                var old=(Vector3[])arc.Clone();
                for(int i=1;i<arc.Length-1;i++)arc[i]=old[i]*.6f+(old[i-1]+old[i+1])*.2f;
            }
            var peakAnchor=new Vector3(crest.x,ringY,crest.z);
            return new CloudPlan { Seam=new CloudPath(seam,seamPoints,13f,6f),
                Peak=new CloudPath(peakAnchor,arc,10f,4.2f), Crest=crest };
        }

        // Repeatable low-frequency periodic noise; no photographic assets.
        static float Random01(int x,int y,int seed)
        {
            unchecked { uint h=(uint)(x*374761393+y*668265263+seed*1274126177); h=(h^(h>>13))*1274126177u; return (h^(h>>16))/4294967295f; }
        }
        static float ValueNoise(float x,float y,int period,int seed)
        {
            int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
            float u=x-ix,v=y-iy; u=u*u*(3-2*u);v=v*v*(3-2*v);
            int Wrap(int a)=>(a%period+period)%period;
            return Mathf.Lerp(Mathf.Lerp(Random01(Wrap(ix),Wrap(iy),seed),Random01(Wrap(ix+1),Wrap(iy),seed),u),
                Mathf.Lerp(Random01(Wrap(ix),Wrap(iy+1),seed),Random01(Wrap(ix+1),Wrap(iy+1),seed),u),v);
        }
        static Texture2D MakeNoise()
        {
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true){name="CLOUD01 periodic density",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                byte c=(byte)Mathf.RoundToInt(255f*(ValueNoise(u*4,v*4,4,19)*.72f+ValueNoise(u*9,v*9,9,83)*.28f));
                pixels[y*n+x]=new Color32(c,c,c,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,false);return tex;
        }
        static Material MaterialAsset(Shader shader,Texture2D noise,string name,bool solid,float opacity,float softness,float strength,float motion,float flow,float phase)
        {
            var m=new Material(shader){name=name};
            m.SetTexture("_CloudNoise",noise);
            m.SetColor("_BaseColor",new Color(.92f,.93f,.93f,1));
            m.SetColor("_ShadowColor",new Color(.60f,.67f,.71f,1));
            m.SetFloat("_Opacity",opacity);m.SetFloat("_Softness",softness);m.SetFloat("_NoiseStrength",strength);
            m.SetFloat("_Motion",motion);m.SetFloat("_Flow",flow);m.SetFloat("_Phase",phase);m.SetFloat("_Solid",solid?1:0);
            m.SetFloat("_SrcBlend",(float)(solid?BlendMode.One:BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend",(float)(solid?BlendMode.Zero:BlendMode.OneMinusSrcAlpha));m.SetFloat("_ZWrite",solid?1:0);
            m.SetOverrideTag("RenderType",solid?"Opaque":"Transparent");
            m.renderQueue=(int)(solid?RenderQueue.Geometry:RenderQueue.Transparent);
            AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        static Material[] Materials(Shader s,Texture2D n)=>new[]{
            MaterialAsset(s,n,"A_Solid",true,1,.4f,.12f,1.1f,.4f,1),
            MaterialAsset(s,n,"B_Low",false,.36f,.70f,.23f,1.25f,.65f,3),
            MaterialAsset(s,n,"B_Middle",false,.46f,.58f,.30f,1.65f,.85f,7),
            MaterialAsset(s,n,"B_Upper",false,.44f,.53f,.26f,1.1f,1.05f,11),
            MaterialAsset(s,n,"C_Density",false,.86f,.61f,.72f,1.8f,1.25f,13),
            MaterialAsset(s,n,"D_Core",true,1,.40f,.12f,.85f,.55f,17),
            MaterialAsset(s,n,"D_Soft",false,.61f,.73f,.43f,1.7f,1f,23)};

        static void BuildFamily(Transform group,CloudPath p,string name,int variant,Material[] m)
        {
            var parent=new GameObject(name);parent.transform.SetParent(group,false);parent.transform.position=p.Anchor;
            switch(variant)
            {
                case 0: Add(parent.transform,p,name,"A",m[0],true,.92f,1f,Vector3.zero,1);break;
                case 1:
                    Add(parent.transform,p,name,"B_Low",m[1],false,1.13f,.62f,new Vector3(-2,-2,1),3);
                    Add(parent.transform,p,name,"B_Middle",m[2],false,.94f,.84f,new Vector3(1,1,-1.5f),7);
                    Add(parent.transform,p,name,"B_Upper",m[3],false,.73f,1f,new Vector3(2,4,1),11);break;
                case 2: Add(parent.transform,p,name,"C",m[4],false,1.08f,1.05f,Vector3.zero,13);break;
                case 3:
                    Add(parent.transform,p,name,"D_Core",m[5],true,.57f,.68f,new Vector3(0,0,0),17);
                    Add(parent.transform,p,name,"D_Soft",m[6],false,1.15f,1f,new Vector3(0,1,0),23);break;
            }
        }
        static void Add(Transform parent,CloudPath p,string family,string layer,Material mat,bool solid,float width,float height,Vector3 offset,int seed)
        {
            var mesh=solid?Tube(p,width,height,seed):Sheet(p,width,height,seed);
            mesh.name=family+"_"+layer;
            // GPU wobble is bounded; pad culling bounds, not collider or terrain data.
            var b=mesh.bounds;b.Expand(8f);mesh.bounds=b;
            AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");
            var go=new GameObject(layer);go.transform.SetParent(parent,false);go.transform.localPosition=offset;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        }
        static Vector3 Side(Vector3[] p,int i)
        {
            var t=Horizontal(p[Mathf.Min(i+1,p.Length-1)]-p[Mathf.Max(0,i-1)]).normalized;
            Need(t.sqrMagnitude>.9f,"collapsed cloud path segment.");return Vector3.Cross(Vector3.up,t);
        }
        static float Envelope(float t,int seed)
        {
            float end=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.55f);
            return end*(.84f+.13f*Mathf.Sin(t*17f+seed)+.10f*Mathf.Sin(t*31f+seed*.7f));
        }
        static Mesh Finish(List<Vector3> v,List<Vector2> uv,List<Color> colors,List<int> indices,bool flat)
        {
            if(flat)
            {
                var fv=new List<Vector3>(indices.Count);var fu=new List<Vector2>(indices.Count);var fc=new List<Color>(indices.Count);
                foreach(int i in indices){fv.Add(v[i]);fu.Add(uv[i]);fc.Add(colors[i]);}
                v=fv;uv=fu;colors=fc;indices=Enumerable.Range(0,v.Count).ToList();
            }
            Need(v.Count>0 && indices.Count>0 && indices.Count%3==0,"empty cloud mesh.");
            for(int i=0;i<indices.Count;i+=3)
                Need(Vector3.Cross(v[indices[i+1]]-v[indices[i]],v[indices[i+2]]-v[indices[i]]).sqrMagnitude>1e-9f,"degenerate generated cloud triangle.");
            var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh Tube(CloudPath path,float width,float height,int seed)
        {
            const int sides=12;var p=path.Points;
            var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var tri=new List<int>();
            void Vertex(Vector3 pos,float t,float u,float shade){v.Add(pos-path.Anchor);uv.Add(new Vector2(t,u));colors.Add(new Color(shade,0,0,1));}
            Vertex(p[0],0,.5f,.5f);
            for(int i=1;i<p.Length-1;i++)
            {
                float t=i/(float)(p.Length-1), env=Envelope(t,seed);var side=Side(p,i);
                for(int j=0;j<sides;j++)
                {
                    float u=j/(float)sides, angle=u*2*Mathf.PI;
                    float lobe=1f+.11f*Mathf.Sin(t*23f+angle*3f+seed)+.06f*Mathf.Sin(angle*5f-t*11f);
                    var pos=p[i]+side*(Mathf.Cos(angle)*path.Width*width*env*lobe)+Vector3.up*(Mathf.Sin(angle)*path.Height*height*env*lobe);
                    Vertex(pos,t,u,.5f+.25f*Mathf.Sin(angle));
                }
            }
            int end=v.Count;Vertex(p[p.Length-1],1,.5f,.5f);
            int rings=p.Length-2;
            for(int j=0;j<sides;j++) {int k=(j+1)%sides;tri.AddRange(new[]{0,1+k,1+j});}
            for(int i=0;i<rings-1;i++)for(int j=0;j<sides;j++)
            {int a=1+i*sides+j,b=1+i*sides+(j+1)%sides,c=a+sides,d=b+sides;tri.AddRange(new[]{a,b,c,b,d,c});}
            for(int j=0;j<sides;j++){int a=1+(rings-1)*sides+j,b=1+(rings-1)*sides+(j+1)%sides;tri.AddRange(new[]{end,a,b});}
            return Finish(v,uv,colors,tri,true);
        }
        static Mesh Sheet(CloudPath path,float width,float height,int seed)
        {
            const int across=10;var p=path.Points;
            var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var tri=new List<int>();
            // Nonzero end width but zero alpha: no zero-area end triangles.
            for(int i=0;i<p.Length;i++)
            {
                float t=i/(float)(p.Length-1),env=Envelope(t,seed);var side=Side(p,i);
                for(int j=0;j<=across;j++)
                {
                    float u=j/(float)across,q=u*2-1,inside=Mathf.Max(0,1-q*q);
                    float halfWidth=path.Width*width*Mathf.Max(.12f,env)*(1+.12f*Mathf.Sin(t*26f+q*2+seed));
                    float dome=path.Height*height*env*inside*(.8f+.17f*Mathf.Sin(t*19f+q*3+seed));
                    var pos=p[i]+side*(q*halfWidth)+Vector3.up*dome;
                    v.Add(pos-path.Anchor);uv.Add(new Vector2(t,u));
                    float mask=(i==0||i==p.Length-1||j==0||j==across)?0f:Mathf.Pow(inside,.8f)*Mathf.Pow(Mathf.Sin(Mathf.PI*t),.55f);
                    colors.Add(new Color(.5f+.22f*Mathf.Sin(t*16+q*4+seed),0,0,mask));
                }
            }
            for(int i=0;i<p.Length-1;i++)for(int j=0;j<across;j++)
            {int a=i*(across+1)+j,b=a+1,c=a+across+1,d=c+1;tri.AddRange(new[]{a,c,b,b,c,d});}
            return Finish(v,uv,colors,tri,false);
        }
    }
}
