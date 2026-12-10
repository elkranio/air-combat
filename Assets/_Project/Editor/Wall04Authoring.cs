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
    // Local front-wall seam infill only. The accepted 25 chunk meshes are read-only.
    public static class Wall04Authoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall03AFineLipSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string Folder = "Wall04Seams";
        private const string Art = Parent + "/" + Folder;
        private const int Columns = 7;
        private const float FlightY = 78.001f;

        private readonly struct Triangle
        {
            public readonly Vector3 A,B,C;
            public Triangle(Vector3 a,Vector3 b,Vector3 c){A=a;B=b;C=c;}
        }
        private sealed class Chunk
        {
            public readonly MeshFilter Filter;
            public readonly Bounds Bounds;
            public readonly List<Triangle> Faces=new List<Triangle>();
            public Chunk(MeshFilter f,Transform root)
            {
                Filter=f;var m=f.sharedMesh;
                if(!m||!m.isReadable)throw new InvalidOperationException("WALL04: unreadable source mesh: "+f.name);
                var matrix=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var v=m.vertices.Select(p=>matrix.MultiplyPoint3x4(p)).ToArray();
                if(v.Length==0)throw new InvalidOperationException("WALL04: empty source.");
                var b=new Bounds(v[0],Vector3.zero);foreach(var p in v)b.Encapsulate(p);Bounds=b;
                for(int s=0;s<m.subMeshCount;s++)
                {
                    var t=m.GetTriangles(s);
                    for(int i=0;i<t.Length;i+=3)Faces.Add(new Triangle(v[t[i]],v[t[i+1]],v[t[i+2]]));
                }
            }
            // Intersections of the actual triangle mesh with a line along +Z.
            // Only use the first solid interval, not a bounding-box approximation.
            public bool Interval(float x,float y,out float near,out float far)
            {
                near=far=0;
                if(x<Bounds.min.x||x>Bounds.max.x||y<Bounds.min.y||y>Bounds.max.y)return false;
                var hits=new List<float>();
                foreach(var f in Faces)
                {
                    float bx=f.B.x-f.A.x,by=f.B.y-f.A.y,cx=f.C.x-f.A.x,cy=f.C.y-f.A.y;
                    float det=bx*cy-by*cx;if(Mathf.Abs(det)<1e-6f)continue;
                    float px=x-f.A.x,py=y-f.A.y;
                    float u=(px*cy-py*cx)/det,v=(bx*py-by*px)/det;
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    hits.Add(f.A.z+u*(f.B.z-f.A.z)+v*(f.C.z-f.A.z));
                }
                hits.Sort();
                var unique=new List<float>();
                foreach(float h in hits)if(unique.Count==0||h-unique[unique.Count-1]>.005f)unique.Add(h);
                if(unique.Count<2)return false;
                near=unique[0];far=unique[1];return far-near>.1f;
            }
        }
        private sealed class Seam
        {
            public Mesh Mesh;public Material Material;public float X,Width,Depth,Top;
        }
        // First continuous solid interval of the two neighboring chunks, from south.
        private static bool Envelope(Chunk a,Chunk b,float x,float y,out float near,out float far)
        {
            bool ha=a.Interval(x,y,out float an,out float af),hb=b.Interval(x,y,out float bn,out float bf);
            near=far=0;if(!ha&&!hb)return false;
            if(!ha){near=bn;far=bf;return true;}if(!hb){near=an;far=af;return true;}
            if(an<=bn){near=an;far=bn<=af+.01f?Mathf.Max(af,bf):af;}
            else {near=bn;far=an<=bf+.01f?Mathf.Max(af,bf):bf;}
            return true;
        }
        private static bool Shoulders(Chunk a,Chunk b,float x,float half,float y,out float left,out float right)
        {
            left=right=0;
            float l=x-half,r=x+half;
            if(!a.Interval(l,y,out float al,out float af)||!b.Interval(r,y,out float br,out float bf))return false;
            if(!Envelope(a,b,l,y,out left,out float lf)||!Envelope(a,b,r,y,out right,out float rf))return false;
            // Each end must be a shoulder of its own chunk, with enough solid thickness to bury the join.
            return al-left<1.5f&&br-right<1.5f&&af-left>8f&&bf-right>8f&&lf-left>8f&&rf-right>8f;
        }
        private static List<(float X,float Half,float Score)> FindValleys(Chunk a,Chunk b)
        {
            var candidates=new List<(float X,float Half,float Score)>();
            float mid=(a.Bounds.center.x+b.Bounds.center.x)*.5f;
            float span=b.Bounds.center.x-a.Bounds.center.x;
            // Search near the actual neighbor transition rather than the nominal chunk pivot.
            for(float x=mid-span*.27f;x<=mid+span*.27f;x+=1.25f)
            foreach(float w in new[]{11f,15f,19f,23f})
            {
                if(!Shoulders(a,b,x,w,FlightY,out float l,out float r))continue;
                if(!Envelope(a,b,x,FlightY,out float z,out _))continue;
                float d=z-(l+r)*.5f;
                // Prefer a small local valley, not a large reshaping of the whole chunk.
                float score=d-w*.23f-Mathf.Abs(x-mid)*.06f;
                if(d<6f||score<=0)continue;
                candidates.Add((x,w,score));
            }
            return candidates.OrderByDescending(c=>c.Score).ToList();
        }
        // Each sample has an outer face and an inner face. The ends and upper
        // cap are embedded into the existing solids. The visible center remains
        // recessed relative to its shoulders, so the joint does not become flat.
        private static bool Row(Chunk a,Chunk b,float center,float half,float y,float strength,int seed,
            out Vector3[] front,out Vector3[] back,out float exposed)
        {
            front=new Vector3[Columns];back=new Vector3[Columns];exposed=0;
            if(!Envelope(a,b,center-half,y,out float l,out float lf)||lf-l<6f||
                !Envelope(a,b,center+half,y,out float r,out float rf)||rf-r<6f)return false;
            float groove=3.5f+(seed%3)*1.5f;
            for(int j=0;j<Columns;j++)
            {
                float t=j/(float)(Columns-1),x=center+Mathf.Lerp(-half,half,t);
                if(!Envelope(a,b,x,y,out float original,out float inner)||inner-original<6f)return false;
                float baseDepth=Mathf.Lerp(l,r,t);
                float shape=1f-Mathf.Abs(2f*t-1f);
                float target=baseDepth+groove*shape+2.2f;
                // Only expose infill in existing depressions; never protrude beyond the chord.
                float limit=18f+(seed%3)*2f;
                float desired=Mathf.Max(target,original-limit);
                float z=Mathf.Lerp(original+2.2f,Mathf.Min(original+2.2f,desired),strength);
                if(j==0||j==Columns-1)z=original+2.2f;
                float rear=Mathf.Min(inner-.8f,Mathf.Max(original+4.5f,z+6f));
                if(rear-z<1f)return false;
                front[j]=new Vector3(x,y,z);back[j]=new Vector3(x,y,rear);
                exposed=Mathf.Max(exposed,original-z);
            }
            return true;
        }
        private static Seam Build(Chunk a,Chunk b,int seed)
        {
            foreach(var candidate in FindValleys(a,b))
            {
                var seam=BuildAt(a,b,seed,candidate.X,candidate.Half);
                if(seam!=null)return seam;
            }
            return null;
        }
        private static Seam BuildAt(Chunk a,Chunk b,int seed,float x,float half)
        {
            // Stay below the crown. The top terminates inside both original shells.
            // Do not change the accepted lip, nor add a new plateau cap.
            float minTop=Mathf.Min(a.Bounds.max.y,b.Bounds.max.y);
            float topLimit=Mathf.Min(minTop*.90f,minTop-5f);
            if(topLimit<FlightY+5f)return null;
            float baseY=Mathf.Max(.05f,Mathf.Max(a.Bounds.min.y,b.Bounds.min.y)+.05f);
            var rows=new List<(Vector3[] F,Vector3[] B)>();
            float maxExposure=0;
            // Choose one span for the entire strip; avoid moving source chunks or
            // pinching the seam into an isolated pillar. Reject discontinuous samples.
            float[] levels={baseY,Mathf.Lerp(baseY,FlightY,.45f),FlightY};
            foreach(float y in levels)
            {
                if(!Row(a,b,x,half,y,1f,seed,out var f,out var r,out float exposed))return null;
                rows.Add((f,r));maxExposure=Mathf.Max(maxExposure,exposed);
            }
            if(maxExposure<3f)return null;
            // Seek the highest continuous embedded termination; taper the visible
            // fill above flight altitude rather than cutting into the top lip.
            bool capped=false;float top=0;
            for(float y=topLimit;y>=FlightY+5f;y-=3f)
            {
                float shoulder=Mathf.Lerp(FlightY,y,.55f);
                if(!Row(a,b,x,half,shoulder,.60f,seed,out var sf,out var sb,out _))continue;
                if(!Row(a,b,x,half,y,0f,seed,out var tf,out var tb,out _))continue;
                rows.Add((sf,sb));rows.Add((tf,tb));top=y;capped=true;break;
            }
            if(!capped)return null;
            // Extend the buried base slightly below ground without altering x/z.
            var low=rows[0];for(int j=0;j<Columns;j++){low.F[j].y=baseY-1f;low.B[j].y=baseY-1f;}
            var p=new List<Vector3>();
            foreach(var row in rows){p.AddRange(row.F);p.AddRange(row.B);}
            var tri=new List<int>();
            int Id(int row,int col,bool back)=>row*Columns*2+(back?Columns:0)+col;
            void Quad(int i,int j,int k,int l){tri.Add(i);tri.Add(j);tri.Add(k);tri.Add(i);tri.Add(k);tri.Add(l);}
            int last=rows.Count-1;
            for(int i=0;i<last;i++)
            {
                for(int j=0;j<Columns-1;j++)
                {
                    Quad(Id(i,j,false),Id(i+1,j,false),Id(i+1,j+1,false),Id(i,j+1,false));
                    Quad(Id(i,j,true),Id(i,j+1,true),Id(i+1,j+1,true),Id(i+1,j,true));
                }
                Quad(Id(i,0,false),Id(i,0,true),Id(i+1,0,true),Id(i+1,0,false));
                Quad(Id(i,Columns-1,false),Id(i+1,Columns-1,false),Id(i+1,Columns-1,true),Id(i,Columns-1,true));
            }
            for(int j=0;j<Columns-1;j++)
            {
                Quad(Id(0,j,false),Id(0,j+1,false),Id(0,j+1,true),Id(0,j,true));
                Quad(Id(last,j,false),Id(last,j,true),Id(last,j+1,true),Id(last,j+1,false));
            }
            // Check indexed closed orientation and positive signed volume before flat-shading.
            var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;
            for(int i=0;i<tri.Count;i+=3)
            {
                int ia=tri[i],ib=tri[i+1],ic=tri[i+2];var pa=p[ia];var pb=p[ib];var pc=p[ic];
                if(Vector3.Cross(pb-pa,pc-pa).sqrMagnitude<.000001f)return null;
                volume+=Vector3.Dot(pa-p[0],Vector3.Cross(pb-p[0],pc-p[0]))/6.0;
                for(int j=0;j<3;j++)
                {
                    int u=tri[i+j],v=tri[i+(j+1)%3];var key=u<v?(u,v):(v,u);
                    edges.TryGetValue(key,out var e);edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));
                }
            }
            if(volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0))return null;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();
            for(int i=0;i<tri.Count;i+=3)
            {
                var pa=p[tri[i]];var pb=p[tri[i+1]];var pc=p[tri[i+2]];var n=Vector3.Cross(pb-pa,pc-pa).normalized;
                foreach(var v in new[]{pa,pb,pc}){vertices.Add(v);normals.Add(n);uv.Add(new Vector2(v.x*.01f,v.y*.01f));}
            }
            // Use existing neighboring stone material, no new palette or lighting.
            var mat=a.Filter.GetComponent<MeshRenderer>().sharedMaterial;
            if(!mat)return null;
            var mesh=new Mesh{name=$"WALL04_Seam_{seed:00}",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.SetTriangles(Enumerable.Range(0,vertices.Count).ToArray(),0);mesh.RecalculateBounds();
            return new Seam{Mesh=mesh,Material=mat,X=x,Width=half*2f,Depth=maxExposure,Top=top};
        }

        [MenuItem("Air Combat/Authoring/Rocks/WALL04 - Local front seam infill")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL04: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("WALL04: install WALL03A first.");
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(Art)||AssetDatabase.IsValidFolder(Art))
                throw new InvalidOperationException("WALL04: partial output exists; inspect before retrying.");
            bool copied=false,createdFolder=false,saved=false;Scene scene=default;string previous=initial.path;
            var seams=new List<Seam>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL04: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("WALL04: destination not active.");
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name.StartsWith("WALL03A - Fine top lip",StringComparison.Ordinal));
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var filters=root.GetComponentsInChildren<MeshFilter>(true);
                if(filters.Length!=25||front.GetComponentsInChildren<MeshFilter>(true).Length!=9||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25||
                    filters.Any(f=>!f.sharedMesh||!f.GetComponent<MeshRenderer>()||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL04: unexpected WALL03A source.");
                var original=filters.Select(f=>f.sharedMesh).ToArray();
                var chunks=front.GetComponentsInChildren<MeshFilter>(true).Select(f=>new Chunk(f,root.transform)).OrderBy(c=>c.Bounds.center.x).ToArray();
                for(int i=0;i<chunks.Length-1;i++)
                {
                    var seam=Build(chunks[i],chunks[i+1],i+1);
                    if(seam==null){Debug.LogWarning($"WALL04 {i+1:00}: no suitable continuous valley / embedded cap; left unchanged.");continue;}
                    seams.Add(seam);Debug.Log($"WALL04 {i+1:00}: X {seam.X:F1}, span {seam.Width:F1}, maximum local fill {seam.Depth:F1}, top Y {seam.Top:F1}.");
                }
                if(seams.Count==0)throw new InvalidOperationException("WALL04: no safe seam infill; no output saved. Inspect candidate logs.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL04: art folder creation failed.");
                createdFolder=true;
                var group=new GameObject("04 Front seam infill / local bridges");group.transform.SetParent(root.transform,false);
                foreach(var seam in seams)
                {
                    AssetDatabase.CreateAsset(seam.Mesh,Art+"/"+seam.Mesh.name+".asset");
                    var go=new GameObject(seam.Mesh.name);go.transform.SetParent(group.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=seam.Mesh;go.AddComponent<MeshRenderer>().sharedMaterial=seam.Material;
                    go.AddComponent<RadarTerrainObstacle>();
                }
                if(filters.Where((f,i)=>f.sharedMesh!=original[i]).Any()||
                    root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=25+seams.Count)
                    throw new InvalidOperationException("WALL04: original mesh / obstacle ownership changed.");
                root.name="WALL04 - Local seam infill (rotate this root)";
                flight.ConfigureReviewName("WALL04 / SEAM INFILL");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL04: scene save failed.");
                saved=true;Selection.activeGameObject=root;
                Debug.Log($"WALL04: {seams.Count}/8 joins filled. 25 original meshes, transforms and plateau retained. Play to review contact, radar and appearance.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(createdFolder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
            finally {foreach(var seam in seams)if(seam.Mesh&&!EditorUtility.IsPersistent(seam.Mesh))Object.DestroyImmediate(seam.Mesh);}
        }
    }
}
