using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Finalize the accepted WALL06F F6-only look. Remove the actual obsolete
    // solids, not just their renderers. No changes to the unified mesa mesh.
    public static class Wall06FinalAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall06ECleanShoulderSandbox.unity";
        const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall06GFinalLocalSandbox.unity";
        const float FlightY = 78f;
        const double Step = .25;
        static readonly string[] Removed = { "WALL04_Seam_03", "WALL04_Seam_04", "WALL04_Seam_05" };

        readonly struct Edge
        {
            public readonly double X0, Z0, X1, Z1;
            public Edge(double x0,double z0,double x1,double z1)
            { X0=x0;Z0=z0;X1=x1;Z1=z1; }
            public bool Cross(double x,out double z)
            {
                z=0;
                if((X0>x)==(X1>x))return false;
                z=Z0+(Z1-Z0)*(x-X0)/(X1-X0);return true;
            }
        }
        readonly struct Span
        {
            public readonly double Lo,Hi;
            public Span(double lo,double hi){Lo=lo;Hi=hi;}
        }
        sealed class Section
        {
            public readonly string Name;
            public readonly List<Edge> Edges=new List<Edge>();
            public double Min=double.PositiveInfinity,Max=double.NegativeInfinity;
            public Section(MeshFilter f)
            {
                Name=f.sharedMesh.name;
                var v=f.sharedMesh.vertices;var matrix=f.transform.localToWorldMatrix;
                for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);
                var t=f.sharedMesh.triangles;double h=FlightY+.001f;
                for(int i=0;i<t.Length;i+=3)
                {
                    double ax=0,az=0,bx=0,bz=0;int n=0;
                    for(int j=0;j<3;j++)
                    {
                        Vector3 p=v[t[i+j]],q=v[t[i+(j+1)%3]];
                        if((p.y>h)==(q.y>h))continue;
                        if(p.y>q.y){var temp=p;p=q;q=temp;}
                        double u=(h-p.y)/((double)q.y-p.y);
                        double x=p.x+((double)q.x-p.x)*u,z=p.z+((double)q.z-p.z)*u;
                        if(n++==0){ax=x;az=z;}else{bx=x;bz=z;}
                    }
                    if(n!=2)continue;
                    double dx=ax-bx,dz=az-bz;
                    if(dx*dx+dz*dz<=1e-20)continue;
                    Edges.Add(new Edge(ax,az,bx,bz));Min=Math.Min(Min,Math.Min(ax,bx));Max=Math.Max(Max,Math.Max(ax,bx));
                }
            }
            public bool TrySpans(double x,List<Span> output)
            {
                if(x<Min||x>=Max)return true;
                var hits=new List<double>();
                foreach(var e in Edges)if(e.Cross(x,out double z))hits.Add(z);
                hits.Sort();
                if((hits.Count&1)!=0)return false;
                for(int i=0;i<hits.Count;i+=2)if(hits[i+1]>hits[i])output.Add(new Span(hits[i],hits[i+1]));
                return true;
            }
        }
        static List<Span> Union(List<Span> raw)
        {
            raw.Sort((a,b)=>a.Lo.CompareTo(b.Lo));var result=new List<Span>();
            foreach(var s in raw)
            {
                if(result.Count==0||s.Lo>result[result.Count-1].Hi)result.Add(s);
                else
                {
                    var last=result[result.Count-1];result[result.Count-1]=new Span(last.Lo,Math.Max(last.Hi,s.Hi));
                }
            }
            return result;
        }
        // Sample actual section intervals along +Z, then compute the removed
        // union minus the retained union. This is a geometric review report,
        // not a physics/radar substitute or a proof over all altitudes.
        static void Difference(List<Span> removed,List<Span> retained,out double length,out double max)
        {
            length=max=0;
            foreach(var s in removed)
            {
                double z=s.Lo;
                foreach(var r in retained)
                {
                    if(r.Hi<=z)continue;if(r.Lo>=s.Hi)break;
                    double gap=Math.Max(0,Math.Min(r.Lo,s.Hi)-z);
                    length+=gap;max=Math.Max(max,gap);z=Math.Max(z,r.Hi);if(z>=s.Hi)break;
                }
                double tail=Math.Max(0,s.Hi-z);length+=tail;max=Math.Max(max,tail);
            }
        }
        static void ReportRemoval(MeshFilter[] all,MeshFilter[] remove)
        {
            var retained=all.Except(remove).Select(f=>new Section(f)).ToArray();
            var gone=remove.Select(f=>new Section(f)).ToArray();
            if(gone.Any(s=>s.Edges.Count==0||double.IsInfinity(s.Min)||double.IsInfinity(s.Max)))
                throw new InvalidOperationException("WALL06G: missing removed-bridge flight section.");
            double lo=gone.Min(s=>s.Min),hi=gone.Max(s=>s.Max);
            if(hi-lo>1000||hi<=lo)throw new InvalidOperationException("WALL06G: unexpected review span.");
            int count=(int)Math.Ceiling((hi-lo)/Step);double dx=(hi-lo)/count;
            double total=0,maxLoss=0,maxFront=0;int retries=0;
            var area=new double[gone.Length];var depth=new double[gone.Length];
            for(int i=0;i<count;i++)
            {
                double x=lo+(i+.5)*dx;List<Span> keep=null;List<Span>[] per=null;
                bool Sample(double sample)
                {
                    var k=new List<Span>();var p=new List<Span>[gone.Length];
                    foreach(var s in retained)if(!s.TrySpans(sample,k))return false;
                    for(int j=0;j<gone.Length;j++)
                    {p[j]=new List<Span>();if(!gone[j].TrySpans(sample,p[j]))return false;p[j]=Union(p[j]);}
                    keep=Union(k);per=p;return true;
                }
                if(!Sample(x))
                {
                    if(!Sample(x+.0005)&&!Sample(x-.0005))throw new InvalidOperationException($"WALL06G: odd section crossings at X{x:F4}. No bridge removed.");
                    retries++;
                }
                for(int j=0;j<gone.Length;j++)
                {
                    Difference(per[j],keep,out double len,out double thick);area[j]+=len*dx;depth[j]=Math.Max(depth[j],thick);
                }
                var lost=Union(per.SelectMany(p=>p).ToList());
                Difference(lost,keep,out double l,out double m);total+=l*dx;maxLoss=Math.Max(maxLoss,m);
                if(lost.Count!=0&&keep.Count!=0)maxFront=Math.Max(maxFront,Math.Max(0,keep[0].Lo-lost[0].Lo));
            }
            for(int j=0;j<gone.Length;j++)Debug.Log($"WALL06G: {gone[j].Name} Y78 sampled exclusive area {area[j]:F2} u^2, max uncovered +Z span {depth[j]:F2} u.");
            Debug.Log($"WALL06G: removal Y78: total sampled area {total:F2} u^2, largest uncovered +Z span {maxLoss:F2} u, max south-front retreat {maxFront:F2} u; {count} strips, {retries} retries. Removed solids only, no invisible obstacle retained.");
            // Fail closed on a grossly unexpected footprint loss. These generous
            // review limits are not a claim that smaller differences are harmless.
            if(total>220||maxLoss>12||maxFront>12)
                throw new InvalidOperationException("WALL06G: removal exceeds local review limits (220 u^2 / 12 u). Inspect reported section before retry; source retained.");
        }
        static void Bake(Scene scene,GameObject root,MeshFilter[] filters,RadarTerrainObstacle[] rocks)
        {
            bool Valid(Vector2[] e,Vector2[] f)=>e!=null&&f!=null&&e.Length>0&&e.Length%2==0&&f.Length>0&&f.Length%3==0&&
                !e.Concat(f).Any(p=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y));
            bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==rocks.Length&&Valid(edges,fill);
            if(!exact)WallRadarGridBake.Bake(filters,FlightY,out edges,out fill);
            if(!Valid(edges,fill))throw new InvalidOperationException("WALL06G: invalid radar output.");
            var snapshot=root.GetComponent<WallRadarSnapshot>();
            if(!snapshot)throw new InvalidOperationException("WALL06G: missing source snapshot.");
            snapshot.Configure(FlightY,edges,fill,rocks,filters,!exact);snapshot.enabled=true;EditorUtility.SetDirty(snapshot);
            Debug.Log($"WALL06G: radar rebaked for {rocks.Length} actual solids ({(exact?"exact":"radar-only grid")}).");
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL06G - Final local mesa")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06G: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)||File.Exists(Destination)||File.Exists(Destination+".meta"))
                throw new InvalidOperationException("WALL06G: missing WALL06E or partial output.");
            string previous=initial.path;bool copied=false,saved=false;Scene scene=default;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL06G: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var root=roots.Single(r=>r.name=="WALL06E - Short ramp clean shoulder");
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var group=root.transform.Cast<Transform>().Single(t=>t.name=="04 Front seam infill / local bridges");
                var rocks=roots.SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(rocks.Length!=28||filters.Length!=28||filters.Distinct().Count()!=28||rocks.Any(r=>!r.isActiveAndEnabled||!r.transform.IsChildOf(root.transform))||
                    filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)||!f.GetComponent<MeshRenderer>()||!f.GetComponent<MeshRenderer>().enabled)||
                    root.GetComponent<Wall06VisualDiagnostic>())throw new InvalidOperationException("WALL06G: expected clean 06E baseline with 28 visible solids.");
                var body=front.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name=="WALL06E_Front_04_05_06_CleanShoulder");
                var renderer=body.GetComponent<MeshRenderer>();
                if(body.sharedMesh.vertexCount!=2118||body.sharedMesh.subMeshCount!=4||renderer.sharedMaterials.Length!=4||renderer.sharedMaterials.Any(m=>!m))
                    throw new InvalidOperationException("WALL06G: unexpected accepted mesa mesh/materials.");
                var bridges=group.GetComponentsInChildren<MeshFilter>(true);
                if(bridges.Length!=5||group.childCount!=5)throw new InvalidOperationException("WALL06G: expected five retained WALL04 bridges.");
                var remove=Removed.Select(n=>bridges.Single(f=>f.sharedMesh.name==n)).ToArray();
                if(remove.Any(f=>!filters.Contains(f)||f.transform.parent!=group||f.transform.childCount!=0||!f.GetComponent<RadarTerrainObstacle>()||
                    f.GetComponents<Component>().Any(c=>!(c is Transform)&&!(c is MeshFilter)&&!(c is MeshRenderer)&&!(c is RadarTerrainObstacle))))
                    throw new InvalidOperationException("WALL06G: unexpected bridge object ownership.");
                var retained=filters.Except(remove).ToArray();var meshes=retained.Select(f=>f.sharedMesh).ToArray();
                var materials=retained.Select(f=>f.GetComponent<MeshRenderer>().sharedMaterials).ToArray();
                var matrices=retained.Select(f=>f.transform.localToWorldMatrix).ToArray();
                var casters=retained.Select(f=>f.GetComponent<MeshRenderer>().shadowCastingMode).ToArray();
                ReportRemoval(filters,remove);
                foreach(var f in remove)Object.DestroyImmediate(f.gameObject);
                var after=root.GetComponentsInChildren<RadarTerrainObstacle>();var afterFilters=after.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>()).ToArray();
                if(after.Length!=25||afterFilters.Length!=25||afterFilters.Distinct().Count()!=25||group.childCount!=2||
                    retained.Where((f,i)=>!f||!afterFilters.Contains(f)||f.sharedMesh!=meshes[i]||f.transform.localToWorldMatrix!=matrices[i]||
                        !f.GetComponent<MeshRenderer>().sharedMaterials.SequenceEqual(materials[i])||f.GetComponent<MeshRenderer>().shadowCastingMode!=casters[i]).Any())
                    throw new InvalidOperationException("WALL06G: retained geometry/render state changed.");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                root.name="WALL06G - Final local mesa";flight.ConfigureReviewName("WALL06G / FINAL LOCAL MESA 04-06");EditorUtility.SetDirty(flight);
                Bake(scene,root,afterFilters,after);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL06G: scene save failed.");
                saved=true;Selection.activeGameObject=body.gameObject;
                Debug.Log("WALL06G: removed actual WALL04 bridges 03/04/05; 25 retained bodies, original 06E mesh/materials/shadows and 02/07 bridges. No diagnostic component. Review contact and radar in Play.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                }
                throw;
            }
        }
    }
}
