using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // F repairs visible red profiles only. E remains an immutable comparison.
    public static class AlpineFree01FAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = AlpineFree01EReview.ScenePath;
        const string Study = AlpineFree01FReview.ScenePath;
        const string SourceMesh = Base + "Art/Environment/AlpineFree01E/Alpine01E.asset";
        const string Art = Base + "Art/Environment/AlpineFree01F";
        const string MeshPath = Art + "/Alpine01F.asset";
        const string Menu = "Air Combat/Authoring/ALPINE_FREE01F/";
        const string Report = "Library/TridentElite/AlpineFree01F";
        const int Triangles = 80784;
        const float H = 78f, Cell = 10f, Radius = 26f, Reach = 80f;
        const int Grid = 121; // -600..600; source district is centered locally.
        static readonly float SinPitch = Mathf.Sin(50f * Mathf.Deg2Rad);
        static readonly float CosPitch = Mathf.Cos(50f * Mathf.Deg2Rad);
        static readonly Vector3 ToCamera = new Vector3(0f, SinPitch, -CosPitch);
        static readonly float[] Directions = { -30f, 0f, 30f };
        static void Need(bool condition, string why)
        { if (!condition) throw new InvalidOperationException("ALPINE_FREE01F: " + why); }
        static Scene Clean()
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                SceneManager.sceneCount == 1 && s.IsValid() && s.isLoaded && !s.isDirty && !string.IsNullOrEmpty(s.path) &&
                PrefabStageUtility.GetCurrentPrefabStage() == null, "open one clean saved idle Edit Mode scene");
            return s;
        }
        static T One<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        struct Segment
        {
            public Vector3 a, b, normal;
            public int face;
            public Vector3 Mid => (a + b) * .5f;
            public float Length => new Vector2(b.x - a.x, b.z - a.z).magnitude;
        }
        static List<Segment> Section(Vector3[] v, int[] indices, HashSet<Vector3> pinned = null, float plane = H)
        {
            var result = new List<Segment>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = v[indices[i]]; var b = v[indices[i+1]]; var c = v[indices[i+2]];
                if (Mathf.Min(a.y,b.y,c.y) > plane || Mathf.Max(a.y,b.y,c.y) <= plane) continue;
                var n = Vector3.Cross(b-a,c-a); Need(n.y > 0f, "non-heightfield face on flight plane");
                // Pin by position, not render index: material/normal seams duplicate vertices.
                pinned?.Add(a); pinned?.Add(b); pinned?.Add(c);
                Vector3 p = default, q = default; int count = 0;
                Add(a,b); Add(b,c); Add(c,a);
                if (count == 2 && (p-q).sqrMagnitude > 1e-10f)
                    result.Add(new Segment { a=p, b=q, normal=n.normalized, face=i });
                void Add(Vector3 u, Vector3 w)
                {
                    if ((u.y > plane) == (w.y > plane)) return;
                    if (u.y > w.y) { var tmp=u; u=w; w=tmp; }
                    var hit = Vector3.LerpUnclamped(u,w,(plane-u.y)/(w.y-u.y));
                    if (count++ == 0) p=hit; else q=hit;
                }
            }
            Need(result.Count > 0, "empty flight contour"); return result;
        }
        // Static heightfield lookup: only upward-facing top triangles, never the buried shell.
        sealed class Heights
        {
            readonly Vector3[] v; readonly int[] ix;
            readonly List<int>[] bins = new List<int>[Grid*Grid];
            static int Bin(float x) => Mathf.Clamp(Mathf.FloorToInt(x/Cell)+Grid/2,0,Grid-1);
            public Heights(Vector3[] vertices,int[] indices)
            {
                v=vertices; ix=indices;
                for(int i=0;i<ix.Length;i+=3)
                {
                    var a=v[ix[i]]; var b=v[ix[i+1]]; var c=v[ix[i+2]];
                    if(Vector3.Cross(b-a,c-a).y <= 1e-7f) continue;
                    Need(Mathf.Max(Mathf.Abs(a.x),Mathf.Abs(b.x),Mathf.Abs(c.x),Mathf.Abs(a.z),Mathf.Abs(b.z),Mathf.Abs(c.z)) <= 600f,
                        "top mesh exceeds profile grid");
                    for(int z=Bin(Mathf.Min(a.z,b.z,c.z));z<=Bin(Mathf.Max(a.z,b.z,c.z));z++)
                        for(int x=Bin(Mathf.Min(a.x,b.x,c.x));x<=Bin(Mathf.Max(a.x,b.x,c.x));x++)
                        {
                            int k=z*Grid+x;
                            if(bins[k]==null) bins[k]=new List<int>();
                            bins[k].Add(i);
                        }
                }
            }
            public float At(float x,float z)
            {
                var bin=bins[Bin(z)*Grid+Bin(x)]; float height=0f;
                if(bin==null)return height;
                foreach(int i in bin)
                {
                    var a=v[ix[i]]; var b=v[ix[i+1]]; var c=v[ix[i+2]];
                    float bx=b.x-a.x,bz=b.z-a.z,cx=c.x-a.x,cz=c.z-a.z;
                    float det=bx*cz-bz*cx;
                    if(Mathf.Abs(det)<1e-7f)continue;
                    float px=x-a.x,pz=z-a.z;
                    float u=(px*cz-pz*cx)/det,w=(bx*pz-bz*px)/det;
                    if(u>=-1e-5f&&w>=-1e-5f&&u+w<=1.00001f)
                        height=Mathf.Max(height,a.y+u*(b.y-a.y)+w*(c.y-a.y));
                }
                return height;
            }
            // Approximate camera ray visibility; fixed direction, 2u increments. This is
            // diagnostic only, never a gameplay or collision acceptance test.
            public bool Hidden(Segment s,float cameraDistance)
            {
                if(Vector3.Dot(s.normal,ToCamera)<=.001f)return true;
                var p=s.Mid;
                for(float t=2f;t<cameraDistance;t+=2f)
                {
                    var q=p+ToCamera*t;
                    if(At(q.x,q.z)>q.y+.25f)return true;
                }
                return false;
            }
        }
        // Positive weighted, compact spatial field. Includes healthy profile samples
        // with zero demand; no single bad triangle gets to stamp a hard notch.
        sealed class Field
        {
            readonly float[,] data=new float[Grid,Grid], weights=new float[Grid,Grid];
            static float Coord(int i)=>(i-Grid/2)*Cell;
            public void Add(float x,float z,float demand,float weight)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt((x-Radius)/Cell)+Grid/2),x1=Mathf.Min(Grid-1,Mathf.CeilToInt((x+Radius)/Cell)+Grid/2);
                int z0=Mathf.Max(0,Mathf.FloorToInt((z-Radius)/Cell)+Grid/2),z1=Mathf.Min(Grid-1,Mathf.CeilToInt((z+Radius)/Cell)+Grid/2);
                for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++)
                {
                    float dx=Coord(i)-x,dz=Coord(j)-z,t=1f-(dx*dx+dz*dz)/(Radius*Radius);
                    if(t<=0f)continue;
                    float w=t*t*weight; data[i,j]+=w*demand;weights[i,j]+=w;
                }
            }
            public void Finish()
            { for(int z=0;z<Grid;z++)for(int x=0;x<Grid;x++)data[x,z]/=weights[x,z]+1f; }
            static float W(int i,float t)
            {
                float u=1f-t;
                switch(i){case 0:return u*u*u/6f;case 1:return(3f*t*t*t-6f*t*t+4f)/6f;
                    case 2:return(-3f*t*t*t+3f*t*t+3f*t+1f)/6f;default:return t*t*t/6f;}
            }
            public float At(float x,float z)
            {
                float gx=x/Cell+Grid/2,gz=z/Cell+Grid/2;
                int ix=Mathf.FloorToInt(gx),iz=Mathf.FloorToInt(gz);float tx=gx-ix,tz=gz-iz,sum=0f;
                for(int j=0;j<4;j++)for(int i=0;i<4;i++)
                    sum+=W(i,tx)*W(j,tz)*data[Mathf.Clamp(ix+i-1,0,Grid-1),Mathf.Clamp(iz+j-1,0,Grid-1)];
                return Mathf.Clamp01(sum);
            }
        }
        struct Profile
        {
            public float excess, peak, run40, projectedRun40;
            public int rays;
            public float Score=>Mathf.Max(excess,.4f*peak);
        }
        static Profile Measure(Segment s,Heights heights,Field field=null, bool repair=false)
        {
            var p=s.Mid;
            var outward=new Vector2(s.normal.x,s.normal.z).normalized;
            var result=new Profile();
            if(outward.sqrMagnitude<.5f)return result;
            foreach(float angle in Directions)
            {
                float c=Mathf.Cos(angle*Mathf.Deg2Rad),a=Mathf.Sin(angle*Mathf.Deg2Rad);
                var d=new Vector2(c*outward.x-a*outward.y,a*outward.x+c*outward.y);
                float screenRun=Mathf.Sqrt(d.x*d.x+SinPitch*SinPitch*d.y*d.y);
                // Camera-facing flanks reveal more of the apron. Demand a shorter
                // profile there. Side/rear approaches still contribute to the scan.
                float target=Mathf.Lerp(1.0f,1.35f,Mathf.Max(0f,-d.y));
                float sum=0f,peak=0f,run40=Reach,minHeight=H; int count=0;
                for(float r=4f;r<=Reach;r+=4f)
                {
                    float x=p.x+d.x*r,z=p.z+d.y*r,y=heights.At(x,z);
                    // A distinct mountain beyond a saddle is not this flank.
                    if(y>=H-.02f)break;
                    if(minHeight<=H-40f && y>minHeight+8f)break;
                    minHeight=Mathf.Min(minHeight,y);
                    float ideal=Mathf.Max(0f,H-target*r*screenRun);
                    float excess=Mathf.Max(0f,y-ideal);
                    sum+=excess;peak=Mathf.Max(peak,excess);count++;
                    if(y<=H-40f && run40==Reach)run40=r;
                    if(field!=null && y>0f && y<H)
                        field.Add(x,z,repair ? Mathf.Clamp01((excess-2f)/10f) : 0f, s.Length/3f * (repair ? 2f : 1f));
                    if(y<=2f)break;
                }
                if(count==0)continue;
                result.rays++;
                result.excess=Mathf.Max(result.excess,sum/(Reach/4f));
                result.peak=Mathf.Max(result.peak,peak);
                result.run40=Mathf.Max(result.run40,run40);
                result.projectedRun40=Mathf.Max(result.projectedRun40,
                    Mathf.Sqrt(Mathf.Pow(d.x*run40,2f)+Mathf.Pow(d.y*run40*SinPitch-40f*CosPitch,2f)));
            }
            return result;
        }
        static Mesh Build(Mesh source,float cameraDistance,Vector3 offset,out Vector2[] debugEdges,out Color32[] colors)
        {
            Need(source && source.isReadable && source.subMeshCount==3 && source.vertexCount==Triangles*3 &&
                Enumerable.Range(0,3).Sum(i=>(long)source.GetIndexCount(i))==Triangles*3L,"unexpected E mesh");
            var v=source.vertices;var original=(Vector3[])v.Clone();var n=source.normals;var ix=source.triangles;
            Need(n.Length==v.Length,"missing authored normals");
            var pinned=new HashSet<Vector3>();var before=Section(v,ix,pinned);var heights=new Heights(v,ix);var field=new Field();
            // The actual gameplay section uses the +.001 plane. Pin both sections,
            // including all duplicated positions, and compare them bit-for-bit below.
            var gameplayBefore=Section(v,ix,pinned,H+.001f);
            var oldProfiles=ReportProfiles("E_before",before,heights,offset,cameraDistance,out _,out var oldColors);
            var red=new bool[before.Count];int redCount=0;
            for(int i=0;i<before.Count;i++)
            {
                var c=oldColors[i];red[i]=c.r==255&&c.g==66&&c.b==55;
                if(red[i])redCount++;
                Measure(before[i],heights,field,red[i]);
            }
            Need(redCount>0,"no visible red profiles in source");
            field.Finish();
            // Identify the reported impact by nearest segment to its local position,
            // not by trusting that the diagnostic index survived a source change.
            var hit=new Vector2(-359.5f,178.8f);int target=-1;float distance=float.PositiveInfinity;
            for(int i=0;i<before.Count;i++)
            {
                var a=new Vector2(before[i].a.x,before[i].a.z);
                var b=new Vector2(before[i].b.x,before[i].b.z);var d=b-a;
                var q=a+d*(d.sqrMagnitude>1e-10f?Mathf.Clamp01(Vector2.Dot(hit-a,d)/d.sqrMagnitude):0f);
                float ds=(q-hit).sqrMagnitude;if(ds<distance){distance=ds;target=i;}
            }
            Need(target>=0&&distance<25f,"reported impact not found within 5u of source contour");
            if(target!=183||!red[target])Debug.LogWarning($"ALPINE_FREE01F: reported #183 red; resolved #{target}, red={red[target]}. Check baseline/rounding.");
            float targetBefore=Measure(before[target],heights).Score;
            int moved=0;float maxMove=0f;
            for(int i=0;i<v.Length;i++)
            {
                var p=v[i];if(p.y<=0f||p.y>=H||pinned.Contains(p))continue;
                float t=p.y/H,u=1f-t;
                // C1 at ground and flight plane; monotonic for 0<=strength<=1.
                float shape=4f*H*t*t*u*u, strength=field.At(p.x,p.z);
                if(strength<=1e-6f)continue;
                float displacement=strength*shape;
                float dy=1f-strength*8f*t*u*(1f-2f*t);
                Need(dy>0f,"nonmonotone lower flank");
                float dx=-shape*(field.At(p.x+.25f,p.z)-field.At(p.x-.25f,p.z))*2f;
                float dz=-shape*(field.At(p.x,p.z+.25f)-field.At(p.x,p.z-.25f))*2f;
                var old=n[i];n[i]=new Vector3(old.x*dy-old.y*dx,old.y,old.z*dy-old.y*dz).normalized;
                p.y-=displacement;Need(p.y>=0f&&p.y<H,"vertex crossed preserved band");
                if(p.y!=v[i].y){moved++;maxMove=Mathf.Max(maxMove,displacement);}
                v[i]=p;
            }
            Need(moved>0,"no lower profile corrections");
            for(int i=0;i<ix.Length;i+=3)
            {
                int a=ix[i],b=ix[i+1],c=ix[i+2];
                var old=Vector3.Cross(original[b]-original[a],original[c]-original[a]);
                var now=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                Need(now.sqrMagnitude>1e-8f&&old.y==now.y,"degenerate triangle or XZ winding changed");
            }
            var after=Section(v,ix);
            Need(before.Count==after.Count,"flight section count changed");
            for(int i=0;i<before.Count;i++)
                Need(before[i].face==after[i].face&&before[i].a.Equals(after[i].a)&&before[i].b.Equals(after[i].b),"flight section moved");
            var gameplayAfter=Section(v,ix,null,H+.001f);
            Need(gameplayBefore.Count==gameplayAfter.Count,"gameplay section count changed");
            for(int i=0;i<gameplayBefore.Count;i++)
                Need(gameplayBefore[i].face==gameplayAfter[i].face&&gameplayBefore[i].a.Equals(gameplayAfter[i].a)&&
                    gameplayBefore[i].b.Equals(gameplayAfter[i].b),"gameplay section moved");
            var newHeights=new Heights(v,ix);
            var newProfiles=ReportProfiles("F_after",after,newHeights,offset,cameraDistance,out debugEdges,out colors);
            float targetAfter=Measure(after[target],newHeights).Score;
            float redLength=0f,redOld=0f,redNew=0f;
            for(int i=0;i<before.Count;i++)if(red[i])
            {
                float len=before[i].Length;redLength+=len;
                // Heights references the mutable vertex array: use original vertices for the baseline.
                redNew+=Measure(after[i],newHeights).Score*len;
            }
            var baselineHeights=new Heights(original,ix);
            for(int i=0;i<before.Count;i++)if(red[i])redOld+=Measure(before[i],baselineHeights).Score*before[i].Length;
            Need(redLength>0f&&redNew<redOld,"original red profiles did not improve");
            Debug.Log($"ALPINE_FREE01F: {redCount} visible red segments; red score {redOld/redLength:F2} -> {redNew/redLength:F2}u; reported hit #{target} score {targetBefore:F2} -> {targetAfter:F2}u; both Y78 planes pinned.");
            if(targetAfter>=targetBefore-.05f)Debug.LogWarning("ALPINE_FREE01F: reported hit profile essentially unchanged; pinned crossing faces may require a separate repair.");
            Need(newProfiles.mean<=oldProfiles.mean+.01f,"mean profile excess regressed");
            Need(newProfiles.hidden<=oldProfiles.hidden+.005f,"camera-ray hidden share regressed");
            Debug.Log($"ALPINE_FREE01F: moved {moved} render vertices, max {maxMove:F2}u; all {after.Count} Y78 segments unchanged; mean excess {oldProfiles.mean:F2} -> {newProfiles.mean:F2}u; hidden {oldProfiles.hidden:P1} -> {newProfiles.hidden:P1}.");
            var result=Object.Instantiate(source);result.name="ALPINE_FREE01F / Targeted repair";
            try{result.vertices=v;result.normals=n;result.RecalculateBounds();return result;}
            catch{Object.DestroyImmediate(result);throw;}
        }
        static (float mean,float hidden) ReportProfiles(string label,List<Segment> segments,Heights heights,Vector3 offset,float cameraDistance,
            out Vector2[] outline,out Color32[] colors)
        {
            var e=new List<Vector2>();var c=new List<Color32>();
            var csv=new StringBuilder("face,x1,z1,x2,z2,worst_mean_excess,worst_peak_excess,score,run40,projected_run40,hidden,rays\n");
            float total=0f,weighted=0f,hidden=0f,poor=0f,unmeasured=0f;
            foreach(var s in segments)
            {
                var p=Measure(s,heights);bool h=heights.Hidden(s,cameraDistance);float len=s.Length;
                var a=new Vector2(s.a.x+offset.x,s.a.z+offset.z);var b=new Vector2(s.b.x+offset.x,s.b.z+offset.z);
                e.Add(a);e.Add(b);
                c.Add(h||p.rays==0?new Color32(237,73,230,255):p.Score>8f?new Color32(255,66,55,255):p.Score>3f?new Color32(255,203,60,255):new Color32(65,235,112,255));
                total+=len;weighted+=p.excess*len;if(h)hidden+=len;if(p.Score>8f)poor+=len;if(p.rays==0)unmeasured+=len;
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1:R},{2:R},{3:R},{4:R},{5:F3},{6:F3},{7:F3},{8:F2},{9:F2},{10},{11}\n",s.face,a.x,a.y,b.x,b.y,p.excess,p.peak,p.Score,p.run40,p.projectedRun40,h?1:0,p.rays);
            }
            Directory.CreateDirectory(Report);File.WriteAllText(Report+"/"+label+".csv",csv.ToString());
            Debug.Log($"ALPINE_FREE01F {label}: mean profile excess {weighted/total:F2}u; poor {poor/total:P1}; unmeasured {unmeasured/total:P1}; camera-ray hidden {hidden/total:P1}; {Report}/{label}.csv");
            outline=e.ToArray();colors=c.ToArray();return(weighted/total,hidden/total);
        }
        [MenuItem(Menu+"Install or open")]
        public static void Install()
        {
            string previous=Clean().path;
            if(File.Exists(Study)){Open();VerifySaved();return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved E scene missing");
            Need(!File.Exists(Study+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial outputs; inspect before retry");
            Need(!EditorBuildSettings.scenes.Any(x=>x.path==Study),"review scene must not be in build");
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(SourceMesh);Need(source,"install E first");
            bool folder=false,copied=false,saved=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Study),"scene copy failed");copied=true;
                var scene=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                var root=scene.GetRootGameObjects().Single(r=>r.name=="ALPINE_FREE01E / mountain district");
                var rock=root.GetComponent<RadarTerrainObstacle>();var filter=root.GetComponent<MeshFilter>();var renderer=root.GetComponent<MeshRenderer>();
                Need(rock&&filter&&renderer&&filter.sharedMesh==source&&root.transform.position==AlpineFree01AReview.Center&&
                    root.transform.rotation==Quaternion.identity&&root.transform.localScale==Vector3.one&&renderer.sharedMaterials.Length==3&&
                    renderer.sharedMaterials.All(m=>m),"unexpected E mesh/transform");
                var player=One<JetAssembly>(scene);var follow=One<ArcadeCameraFollow>(scene);var session=One<FlightSession>(scene);
                var reviewE=One<AlpineFree01EReview>(scene);Need(reviewE.HasSavedSection(rock,filter),"invalid E source section");
                var cameraProps=new SerializedObject(follow);Need(Mathf.Abs(cameraProps.FindProperty("pitch").floatValue-50f)<.001f&&
                    Mathf.Abs(cameraProps.FindProperty("yaw").floatValue)<.001f,"diagnostic requires original pitch/yaw");
                float cameraDistance=Mathf.Max(20f,follow.transform.position.y-player.transform.position.y)/SinPitch;
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","AlpineFree01F")),"art folder creation failed");folder=true;
                var mesh=Build(source,cameraDistance,root.transform.position,out var diagnosticEdges,out var colors);
                try{AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);}
                finally{if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);}
                filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);Need(filter.sharedMesh,"mesh reload failed");
                root.name="ALPINE_FREE01F / mountain district";
                Object.DestroyImmediate(reviewE);
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,H,out var unionEdges,out var fill,out int count)&&count==1&&
                    unionEdges.Length>0&&fill.Length>0,"invalid Y78 union");
                var exact=rock.CopyExactOutlineForAuthoring(H);Need(exact.Length>0&&exact.Length%2==0,"invalid exact section");
                var review=session.gameObject.AddComponent<AlpineFree01FReview>();
                review.Configure(player.transform,follow,rock,filter,exact,fill,diagnosticEdges,colors);
                session.gameObject.name="ALPINE_FREE01F / flight session";
                EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"cannot save F scene");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();saved=true;
                Debug.Log($"ALPINE_FREE01F installed: {exact.Length/2} exact segments, {fill.Length/3} radar triangles; F10 profile diagnostic; impacts.csv on hit.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied&&File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
        [MenuItem(Menu+"Open saved study")]
        public static void Open(){Clean();Need(File.Exists(Study),"install first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);}
        [MenuItem(Menu+"Verify saved study")]
        public static void VerifySaved()
        {
            var scene=Clean();Need(scene.path==Study,"wrong scene");var rock=One<RadarTerrainObstacle>(scene);var filter=rock.GetComponent<MeshFilter>();
            var mesh=filter.sharedMesh;Need(rock.enabled&&rock.gameObject.activeInHierarchy&&mesh&&AssetDatabase.GetAssetPath(mesh)==MeshPath&&
                mesh.vertexCount==Triangles*3&&mesh.subMeshCount==3&&Enumerable.Range(0,3).Sum(i=>(long)mesh.GetIndexCount(i))==Triangles*3L&&
                !rock.GetComponentsInChildren<Collider>(true).Any(),"invalid isolated mesh");
            Need(One<AlpineFree01FReview>(scene).HasSavedSection(rock,filter)&&One<ArcadeCameraFollow>(scene)&&One<FlightSession>(scene),"invalid review bindings");
        }
    }
}
