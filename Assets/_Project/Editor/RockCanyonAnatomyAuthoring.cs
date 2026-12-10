using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // ROCK03B: local geology trial, with the original Y78 section held exactly.
    // Every new edge is shared by adjacent faces. No independent triangle jitter.
    public static partial class RockCanyonAnatomyAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string ScenePath = Root + "Scenes/Sandboxes/RockCanyonAnatomySandbox.unity";
        private const string Parent = Root + "Art/Environment";
        private const string Folder = "RockCanyonAnatomy03B";
        private const string Art = Parent + "/" + Folder;
        private const float FlightY = 78f;
        private static readonly Quaternion Untilted = Quaternion.Euler(0, 26f, 0);
        private static readonly string[] Names = { "Inner ridge", "Outer ridge" };

        private readonly struct Face
        {
            internal readonly Vector3 A, B, C;
            internal readonly int Slot;
            internal Face(Vector3 a, Vector3 b, Vector3 c, int slot) { A=a; B=b; C=c; Slot=slot; }
            internal Vector3 Centre => (A+B+C)/3f;
        }
        // Exact position keys: the source already duplicates vertices for flat normals.
        private readonly struct Edge : IEquatable<Edge>
        {
            internal readonly Vector3 A, B;
            internal Edge(Vector3 a, Vector3 b)
            { if (Compare(a,b)<=0) { A=a; B=b; } else { A=b; B=a; } }
            public bool Equals(Edge e) => A.Equals(e.A) && B.Equals(e.B);
            public override bool Equals(object obj) => obj is Edge e && Equals(e);
            public override int GetHashCode() { unchecked { return A.GetHashCode()*397 ^ B.GetHashCode(); } }
        }
        private static int Compare(Vector3 a, Vector3 b)
        { int c=a.x.CompareTo(b.x); if(c!=0)return c; c=a.y.CompareTo(b.y); return c!=0?c:a.z.CompareTo(b.z); }
        private static float Smooth(float a,float b,float v)
        { float t=Mathf.Clamp01((v-a)/(b-a)); return t*t*(3-2*t); }
        // Ellipse parameter measured from the real ROCK03A start, expressed in
        // approximate along-track units. Same test sector on both walls.
        private static float Along(Vector3 p)
        {
            var v=Untilted*p;
            float t=Mathf.Atan2(v.z/330f,v.x/530f);
            return Mathf.DeltaAngle(-90f,t*Mathf.Rad2Deg)*Mathf.Deg2Rad*530f;
        }
        private static float Sector(float s) => Smooth(-85,-40,s)*(1-Smooth(215,260,s));
        private static bool Refine(Face f)
        {
            if(Mathf.Max(f.A.y,Mathf.Max(f.B.y,f.C.y))<=0) return false;
            float a=Along(f.A),b=Along(f.B),c=Along(f.C);
            // Angular seam is opposite the local test sector.
            return Mathf.Max(a,Mathf.Max(b,c))>=-100 && Mathf.Min(a,Mathf.Min(b,c))<=275 &&
                Mathf.Max(a,Mathf.Max(b,c))-Mathf.Min(a,Mathf.Min(b,c))<700;
        }
        private static List<Face> Read(Mesh mesh)
        {
            if(!mesh || !mesh.isReadable || mesh.subMeshCount!=3) throw new InvalidOperationException("ROCK03B: expected readable three-slot ROCK03A mesh.");
            var result=new List<Face>(); var v=mesh.vertices;
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                var t=mesh.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3) result.Add(new Face(v[t[i]],v[t[i+1]],v[t[i+2]],s));
            }
            return result;
        }
        private static Vector3 PlanePoint(Vector3 a,Vector3 b)
        {
            if(a.y>b.y) { var t=a;a=b;b=t; }
            if(a.y==FlightY)return a; if(b.y==FlightY)return b;
            var p=Vector3.LerpUnclamped(a,b,(FlightY-a.y)/(b.y-a.y));p.y=FlightY;return p;
        }
        private static void Add(List<Face> faces,Vector3 a,Vector3 b,Vector3 c,int slot)
        {
            if(a.Equals(b)||b.Equals(c)||c.Equals(a))return;
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-10f)throw new InvalidOperationException("ROCK03B: degenerate face.");
            faces.Add(new Face(a,b,c,slot));
        }
        // Exact cut along the flight plane, including original triangles that
        // cross it. This prevents a displaced triangle from changing Y78 contact.
        private static List<Face> CutAtFlightPlane(List<Face> source)
        {
            var result=new List<Face>(source.Count*2);
            foreach(var f in source)
            {
                var p=new[]{f.A,f.B,f.C};
                if(p.All(v=>v.y>=FlightY)||p.All(v=>v.y<=FlightY)){result.Add(f);continue;}
                for(int side=-1;side<=1;side+=2)
                {
                    var polygon=new List<Vector3>(4);
                    for(int i=0;i<3;i++)
                    {
                        var a=p[i];var b=p[(i+1)%3];
                        bool keep=side*(a.y-FlightY)>=0, next=side*(b.y-FlightY)>=0;
                        if(keep && (polygon.Count==0||!polygon[polygon.Count-1].Equals(a)))polygon.Add(a);
                        if(keep!=next)
                        {
                            var cross=PlanePoint(a,b);
                            if(polygon.Count==0||!polygon[polygon.Count-1].Equals(cross))polygon.Add(cross);
                        }
                    }
                    if(polygon.Count>1&&polygon[0].Equals(polygon[polygon.Count-1]))polygon.RemoveAt(polygon.Count-1);
                    for(int j=1;j+1<polygon.Count;j++)Add(result,polygon[0],polygon[j],polygon[j+1],f.Slot);
                }
            }
            return result;
        }
        private static Vector3 Split(Edge e,int pass)
        {
            // Asymmetric, deterministic edge locations; canonical endpoint
            // ordering ensures adjacent triangles get bit-identical vertices.
            float f=Mathf.Sin(e.A.x*.029f+e.A.y*.071f+e.A.z*.041f+e.B.x*.017f+e.B.z*.013f+pass*2.7f);
            return Vector3.LerpUnclamped(e.A,e.B,.5f+.13f*f);
        }
        private static List<Face> RefineOnce(List<Face> source,int pass,Func<Face,Edge,bool> choose=null)
        {
            var splits=new Dictionary<Edge,Vector3>();
            void Mark(Vector3 a,Vector3 b)
            {var key=new Edge(a,b);if(!splits.ContainsKey(key))splits.Add(key,Split(key,pass));}
            foreach(var f in source)if(Refine(f))
            {
                if(choose==null||choose(f,new Edge(f.A,f.B)))Mark(f.A,f.B);
                if(choose==null||choose(f,new Edge(f.B,f.C)))Mark(f.B,f.C);
                if(choose==null||choose(f,new Edge(f.C,f.A)))Mark(f.C,f.A);
            }
            var result=new List<Face>(source.Count*2);
            foreach(var f in source)
            {
                var a=f.A;var b=f.B;var c=f.C;
                bool ab=splits.TryGetValue(new Edge(a,b),out var m),bc=splits.TryGetValue(new Edge(b,c),out var n),ca=splits.TryGetValue(new Edge(c,a),out var q);
                int count=(ab?1:0)+(bc?1:0)+(ca?1:0);
                if(count==0){result.Add(f);continue;}
                if(count==3)
                {Add(result,a,m,q,f.Slot);Add(result,m,b,n,f.Slot);Add(result,q,n,c,f.Slot);Add(result,m,n,q,f.Slot);continue;}
                if(count==1)
                {
                    if(ab){Add(result,a,m,c,f.Slot);Add(result,m,b,c,f.Slot);}
                    else if(bc){Add(result,b,n,a,f.Slot);Add(result,n,c,a,f.Slot);}
                    else {Add(result,c,q,b,f.Slot);Add(result,q,a,b,f.Slot);}
                    continue;
                }
                // Conforming transition with two marked edges. Rotate to the
                // shared middle corner; do not split an unmarked third edge.
                if(ab&&bc){Add(result,a,m,c,f.Slot);Add(result,m,n,c,f.Slot);Add(result,m,b,n,f.Slot);}
                else if(bc&&ca){Add(result,b,n,a,f.Slot);Add(result,n,q,a,f.Slot);Add(result,n,c,q,f.Slot);}
                else{Add(result,c,q,b,f.Slot);Add(result,q,m,b,f.Slot);Add(result,q,a,m,f.Slot);}
            }
            return result;
        }

        // Structural features are explicit local cuts/ribs, not per-face noise.
        // Triangular profiles create sharp shoulders; bounded envelopes leave
        // quieter planes between the major geological events.
        private static float Tent(float x,float width) => Mathf.Max(0,1-Mathf.Abs(x)/width);
        private static float Rib(float s,float y,float x,float slope,float width,float height,float amplitude)
        {
            float axis=x+slope*(y-65f)+3.5f*Mathf.Sin(y*.041f+x*.07f);
            float vertical=Smooth(4,23,y)*(1-Smooth(height-18,height,y));
            return amplitude*vertical*(Tent(s-axis,width)-.58f*Tent(s-axis-width*.82f,width*.46f));
        }
        private static float Bed(float s,float y,float x,float level,float slope,float span,float width,float amplitude)
        {
            float u=s-x;
            float along=1-Smooth(span*.62f,span,Mathf.Abs(u));
            float d=y-(level+slope*u+2.8f*Mathf.Sin(u*.047f));
            return amplitude*along*(Tent(d,width)-.65f*Tent(d-width*.83f,width*.44f));
        }
        private static float Relief(int variant,float s,float y)
        {
            switch(variant)
            {
                case 0: // D1: tilted, interrupted slabs with long cleavage planes.
                    return Bed(s,y,20,33,.32f,73,11,11)+Bed(s,y,79,63,.29f,95,13,12)
                        +Bed(s,y,151,108,.25f,88,10,9)+Bed(s,y,184,39,-.17f,53,8,-8)
                        +Rib(s,y,113,-.23f,8,121,-6);
                case 1: // D2: broad ribs, narrow shadowed clefts and broken ends.
                    return Rib(s,y,-15,.14f,19,116,12)+Rib(s,y,37,-.10f,13,91,9)
                        +Rib(s,y,73,.21f,26,145,14)+Rib(s,y,144,-.20f,17,125,-11)
                        +Rib(s,y,177,.13f,24,112,12)+Rib(s,y,216,-.09f,10,65,7)
                        +Bed(s,y,70,42,-.19f,48,7,-5);
                default: // D3: two local broken masses, separated by a quiet slab.
                    return Rib(s,y,4,.34f,29,127,11)+Rib(s,y,26,-.12f,12,76,-8)
                        +Bed(s,y,12,43,.36f,40,9,10)+Bed(s,y,38,95,-.23f,42,10,-7)
                        +Rib(s,y,150,.22f,34,142,13)+Rib(s,y,173,-.26f,10,97,-10)
                        +Bed(s,y,175,29,.28f,50,8,8)+Bed(s,y,195,114,-.40f,36,11,7);
            }
        }
        private static Vector3 Shape(Vector3 p,int side,int variant)
        {
            float s=Along(p), envelope=Sector(s);
            if(envelope<=0 || p.y<=0 || p.y==FlightY) return p;
            // Keep ground contact and the exact flight-plane contour. No motion
            // along Y: triangles cut at Y78 stay entirely on their own side.
            float pin=Smooth(0,12,Mathf.Abs(p.y-FlightY))*Smooth(0,9,p.y);
            float relief=Relief(variant,s+(side<0?9f:0),p.y);
            // Positive relief pushes toward the corridor on its facing side;
            // bounded amplitude also limits occlusion changes away from Y78.
            float d=Mathf.Clamp(relief,-12f,12f)*envelope*pin;
            var radial=new Vector3(p.x,0,p.z).normalized;
            return p-radial*(side*d);
        }
        private static int MaterialSlot(Face f,int variant)
        {
            var p=f.Centre;float s=Along(p),w=Sector(s);
            // Remove the continuous foot band in the core of the trial. Use
            // the unchanged existing palette, no new tint or random per-face colors.
            if(f.Slot==0 && p.y>0 && w>.55f+.12f*Mathf.Sin(s*.071f))return 1;
            return f.Slot;
        }
        private static List<Face> Deform(List<Face> refined,int side,int variant)
        {
            var result=new List<Face>(refined.Count);
            var points=new Dictionary<Vector3,Vector3>();
            Vector3 M(Vector3 p){if(!points.TryGetValue(p,out var v)){v=Shape(p,side,variant);points.Add(p,v);}return v;}
            foreach(var f in refined)Add(result,M(f.A),M(f.B),M(f.C),MaterialSlot(f,variant));
            if(result.Count!=refined.Count)throw new InvalidOperationException("ROCK03B: collapsed triangle.");
            return result;
        }
        private static void ValidateClosed(List<Face> faces,string label)
        {
            var edges=new Dictionary<Edge,(int count,int orientation)>();double volume=0;
            void Track(Vector3 a,Vector3 b)
            {
                var key=new Edge(a,b);edges.TryGetValue(key,out var entry);
                edges[key]=(entry.count+1,entry.orientation+(a.Equals(key.A)?1:-1));
            }
            foreach(var f in faces)
            {
                Track(f.A,f.B);Track(f.B,f.C);Track(f.C,f.A);
                volume+=Vector3.Dot(f.A,Vector3.Cross(f.B,f.C))/6.0;
            }
            if(edges.Values.Any(e=>e.count!=2||e.orientation!=0)||volume<=1)
                throw new InvalidOperationException("ROCK03B: invalid closed oriented mesh "+label);
        }
        private static List<(Vector2,Vector2)> Section(List<Face> faces,float y)
        {
            var result=new List<(Vector2,Vector2)>();
            foreach(var f in faces)
            {
                var p=new[]{f.A,f.B,f.C};Vector2 a=default,b=default;int n=0;
                for(int i=0;i<3;i++)
                {
                    var u=p[i];var v=p[(i+1)%3];if((u.y>y)==(v.y>y))continue;
                    if(u.y>v.y){var t=u;u=v;v=t;}
                    var hit=Vector3.LerpUnclamped(u,v,(y-u.y)/(v.y-u.y));
                    if(n++==0)a=new Vector2(hit.x,hit.z);else b=new Vector2(hit.x,hit.z);
                }
                if(n==2&&(a-b).sqrMagnitude>1e-10f)result.Add((a,b));
            }
            return result;
        }
        private static float Distance(Vector2 p,List<(Vector2,Vector2)> edges)
        {
            float best=float.PositiveInfinity;
            foreach(var e in edges)
            {
                var d=e.Item2-e.Item1;float t=Mathf.Clamp01(Vector2.Dot(p-e.Item1,d)/d.sqrMagnitude);
                best=Mathf.Min(best,(p-e.Item1-d*t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }
        private static void ValidateSection(List<Face> source,List<Face> output,string label)
        {
            // Use the same +.001 plane as RadarTerrainObstacle.Slice.
            var a=Section(source,FlightY+.001f);var b=Section(output,FlightY+.001f);
            if(a.Count==0||b.Count==0)throw new InvalidOperationException("ROCK03B: empty section "+label);
            float max=0;
            void CompareSections(List<(Vector2,Vector2)> x,List<(Vector2,Vector2)> y)
            {foreach(var e in x){max=Mathf.Max(max,Distance(e.Item1,y));max=Mathf.Max(max,Distance(e.Item2,y));max=Mathf.Max(max,Distance((e.Item1+e.Item2)*.5f,y));}}
            CompareSections(a,b);CompareSections(b,a);
            if(max>.03f)throw new InvalidOperationException($"ROCK03B: flight-plane deviation {max:F4} in {label}.");
            Debug.Log($"ROCK03B {label}: {output.Count} tris, Y78 section error <= {max:F4} (sampled).");
        }
        private static Mesh MeshFrom(List<Face> faces,string label,int slotCount=3)
        {
            var vertices=new List<Vector3>(faces.Count*3);var normals=new List<Vector3>(faces.Count*3);
            var slots=Enumerable.Range(0,slotCount).Select(_=>new List<int>()).ToArray();
            foreach(var f in faces)
            {
                var normal=Vector3.Cross(f.B-f.A,f.C-f.A).normalized;int i=vertices.Count;
                vertices.Add(f.A);vertices.Add(f.B);vertices.Add(f.C);normals.Add(normal);normals.Add(normal);normals.Add(normal);
                slots[f.Slot].Add(i);slots[f.Slot].Add(i+1);slots[f.Slot].Add(i+2);
            }
            var m=new Mesh{name=label,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(vertices);m.SetNormals(normals);m.subMeshCount=slotCount;
            for(int i=0;i<slotCount;i++)m.SetTriangles(slots[i],i,false);
            m.RecalculateBounds();return m;
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK03B - Canyon anatomy")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03B: exit Play Mode and save the single open scene first.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)){EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("ROCK03B: install ROCK03A first.");
            if(AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art)||File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("ROCK03B: partial output exists; inspect before retrying.");
            string previous=initial.path;Scene scene=default;bool copied=false,folder=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,ScenePath))throw new InvalidOperationException("ROCK03B: copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03B: destination scene not active.");
                var roots=scene.GetRootGameObjects();
                var walls=Names.Select(n=>roots.Single(r=>r&&r.name==n)).ToArray();
                var session=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var original=new MeshRenderer[2];var display=new MeshFilter[2];var assets=new Mesh[6];
                for(int i=0;i<2;i++)
                {
                    var t=walls[i].transform;
                    var filter=walls[i].GetComponent<MeshFilter>();original[i]=walls[i].GetComponent<MeshRenderer>();
                    if(!filter||!filter.sharedMesh||!original[i]||!walls[i].GetComponent<RadarTerrainObstacle>()||
                        !EditorUtility.IsPersistent(filter.sharedMesh)||original[i].sharedMaterials.Length!=3||
                        t.position!=Vector3.zero||t.rotation!=Quaternion.identity||t.lossyScale!=Vector3.one)
                        throw new InvalidOperationException("ROCK03B: unexpected original wall binding "+Names[i]);
                }
                if(!RenderSettings.sun||!session.GetComponent<FlightSession>())throw new InvalidOperationException("ROCK03B: flight or lighting template missing.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("ROCK03B: folder creation failed.");
                folder=true;
                for(int i=0;i<2;i++)
                {
                    var source=Read(walls[i].GetComponent<MeshFilter>().sharedMesh);
                    var refined=RefineOnce(RefineOnce(CutAtFlightPlane(source),0),1);
                    ValidateClosed(refined,Names[i]+" base refinement");
                    for(int v=0;v<3;v++)
                    {
                        string label=$"D{v+1}_{(i==0?"Inner":"Outer")}";
                        var faces=Deform(refined,i==0?-1:1,v);
                        ValidateClosed(faces,label);ValidateSection(source,faces,label);
                        var mesh=MeshFrom(faces,label);string path=Art+"/"+label+".asset";
                        AssetDatabase.CreateAsset(mesh,path);assets[v*2+i]=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                        if(!assets[v*2+i]||!EditorUtility.IsPersistent(assets[v*2+i]))throw new InvalidOperationException("ROCK03B: mesh save failed "+label);
                    }
                    // Sibling root, NOT a child of RadarTerrainObstacle: its
                    // GetComponentsInChildren<MeshFilter>() must see only baseline.
                    var go=new GameObject("Anatomy render only / "+Names[i]);
                    display[i]=go.AddComponent<MeshFilter>();display[i].sharedMesh=assets[i];
                    var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=original[i].sharedMaterials;
                    renderer.shadowCastingMode=original[i].shadowCastingMode;renderer.receiveShadows=original[i].receiveShadows;
                }
                var review=session.gameObject.AddComponent<RockCanyonAnatomyReview>();review.Configure(original,display,assets);
                if(walls.Any(w=>w.GetComponentsInChildren<MeshFilter>(true).Length!=1)||
                    display.Any(f=>!f||f.transform.parent||f.gameObject.scene!=scene)||SceneManager.GetActiveScene()!=scene)
                    throw new InvalidOperationException("ROCK03B: incorrect visual/collision separation.");
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("ROCK03B: save failed.");
                saved=true;Selection.activeGameObject=session.gameObject;
                Debug.Log("ROCK03B: Play; 0 original / 1 D1 / 2 D2 / 3 D3. First ~300 units after spawn. Original collision/radar, lighting and flight unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(ScenePath);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
    }
}
