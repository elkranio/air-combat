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
    // Full lower green belt experiment; preserve the saved accepted reference and POLISH03.
    public static partial class RidgeTreesAuthoring
    {
        const string BeltScene = Base + "Scenes/Sandboxes/RidgePolishGreenBeltSandbox.unity";
        const string BeltArt = Parent + "/RidgePolishGreenBelt";
        static void BRequire(bool good,string why)
        { if(!good) throw new InvalidOperationException("RIDGE_POLISH04: "+why); }

        static Mesh MakeGreenBelt(Mesh source,Surface ground)
        {
            var src=source.vertices;var normal=source.normals;
            BRequire(source.vertexCount==2304&&source.subMeshCount==5&&normal.Length==src.Length&&source.uv.Length==0&&source.colors.Length==0,"unexpected source channels/topology.");
            var faces=new List<GrammarFace>();var edges=new Dictionary<(Vector3Int,Vector3Int),GrammarEdge>();
            for(int s=0;s<5;s++)
            {
                var t=source.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=src[t[i]];var b=src[t[i+1]];var c=src[t[i+2]];
                    var f=new GrammarFace{p=new[]{a,b,c},n=new[]{normal[t[i]],normal[t[i+1]],normal[t[i+2]]},slot=s};
                    // All lower green materials on both sides and both ends.
                    // Do not touch the section at Y78, upper silhouette, buried bottom,
                    // stone/snow, or tiny/steep facets that cannot support this grammar.
                    f.patch=(s==0||s==1||s==4)&&f.p.All(q=>q.y<72f&&q.y>=-10f)&&Vector3.Cross(b-a,c-a).normalized.y>.30f&&GOrient(a,b,c)>50f;
                    faces.Add(f);
                    for(int e=0;e<3;e++)
                    {
                        var u=f.p[e];var v=f.p[(e+1)%3];var key=REdge(u,v);
                        if(!edges.TryGetValue(key,out var edge))
                        { if(RCompare(RKey(u),RKey(v))>0){var swap=u;u=v;v=swap;}edges.Add(key,edge=new GrammarEdge{a=u,b=v}); }
                        edge.uses.Add(f);
                    }
                }
            }
            BRequire(faces.Count==768&&edges.Values.All(e=>e.uses.Count==2),"unexpected closed source shell.");
            var candidates=faces.Where(f=>f.patch).ToArray();
            BRequire(candidates.Length>=100,"unexpected lower green belt coverage.");
            var seen=new HashSet<GrammarFace>();var components=new List<List<GrammarFace>>();
            foreach(var seed in candidates)if(seen.Add(seed))
            {
                var component=new List<GrammarFace>();var queue=new Queue<GrammarFace>();queue.Enqueue(seed);
                while(queue.Count>0)
                {
                    var f=queue.Dequeue();component.Add(f);
                    for(int i=0;i<3;i++)foreach(var neighbor in edges[REdge(f.p[i],f.p[(i+1)%3])].uses)
                        if(neighbor.patch&&neighbor.slot==seed.slot&&seen.Add(neighbor))queue.Enqueue(neighbor);
                }
                components.Add(component);
            }
            var vp=new List<Vector3>();var vn=new List<Vector3>();var sub=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            void Emit(Vector3[] p,Vector3[] n,int slot)
            { int start=vp.Count;vp.AddRange(p);vn.AddRange(n);sub[slot].AddRange(new[]{start,start+1,start+2}); }
            var replaced=new HashSet<GrammarFace>();int produced=0,allFlips=0,allShifted=0;float deepest=0f;
            foreach(var patch in components)
            {
                var membership=new HashSet<GrammarFace>(patch);
                // The original material interfaces are exact, even between two green slots.
                var localEdges=new Dictionary<(Vector3Int,Vector3Int),GrammarEdge>();
                foreach(var f in patch)for(int j=0;j<3;j++)
                {
                    var k=REdge(f.p[j],f.p[(j+1)%3]);if(localEdges.ContainsKey(k))continue;
                    var e=edges[k];var copy=new GrammarEdge{a=e.a,b=e.b};copy.uses.AddRange(e.uses);localEdges.Add(k,copy);
                }
                List<GrammarFace> output=null;int flips=0,shifted=0;float maxCut=0f;
                foreach(float strength in new[]{1f,.75f,.5f,.3f})
                {
                    foreach(var e in localEdges.Values)e.inserted=Array.Empty<int>();
                    output=RemeshBeltComponent(patch,localEdges,ground,strength,out flips,out shifted,out maxCut);
                    if(output!=null){if(strength<1f)Debug.Log($"RIDGE_POLISH04: slot {patch[0].slot}, {patch.Count} faces, cut strength reduced to {strength:F2} for safe ground seating.");break;}
                }
                if(output==null)
                {
                    Debug.Log($"RIDGE_POLISH04: kept {patch.Count} slot {patch[0].slot} original faces (no useful safely seated relief).");continue;
                }
                foreach(var f in patch)replaced.Add(f);
                foreach(var f in output)Emit(f.p,f.n,f.slot);
                produced+=output.Count;allFlips+=flips;allShifted+=shifted;deepest=Mathf.Max(deepest,maxCut);
            }
            foreach(var f in faces)if(!replaced.Contains(f))Emit(f.p,f.n,f.slot);
            BRequire(replaced.Count>=50&&replaced.Count(f=>f.p.Average(p=>p.z)<-50f)>=15&&replaced.Count(f=>f.p.Average(p=>p.z)>50f)>=15&&produced>=replaced.Count*3&&allShifted>=20,"insufficient belt relief; inspect source ground.");
            var mesh=new Mesh{name="RIDGE_POLISH04 / full lower green belt"};mesh.SetVertices(vp);mesh.SetNormals(vn);mesh.subMeshCount=5;
            for(int s=0;s<5;s++)mesh.SetTriangles(sub[s],s,false);mesh.RecalculateBounds();
            BRequire((mesh.bounds.min-source.bounds.min).sqrMagnitude<.0001f&&(mesh.bounds.max-source.bounds.max).sqrMagnitude<.0001f,"silhouette bounds changed.");
            foreach(int s in new[]{2,3})
            {
                var old=source.GetTriangles(s);var cur=mesh.GetTriangles(s);
                BRequire(old.Select(i=>src[i]).SequenceEqual(cur.Select(i=>vp[i]))&&old.Select(i=>normal[i]).SequenceEqual(cur.Select(i=>vn[i])),"rock/snow geometry changed.");
            }
            Debug.Log($"RIDGE_POLISH04: {replaced.Count}/{candidates.Length} eligible green faces replaced with {produced}, {allFlips} edge flips, {allShifted} shifted samples, max cut {deepest:F2}u; total {vp.Count/3} faces. Original rock/snow and Y78 crossing faces unchanged.");
            return mesh;
        }

        static List<GrammarFace> RemeshBeltComponent(List<GrammarFace> patch,Dictionary<(Vector3Int,Vector3Int),GrammarEdge> edges,Surface ground,float strength,out int flipCount,out int shiftedCount,out float deepestCut)
        {
            var membership=new HashSet<GrammarFace>(patch);
            var boundary=edges.Values.Where(e=>e.uses.Count(membership.Contains)==1).ToArray();
            var locked=new HashSet<Vector3Int>(boundary.SelectMany(e=>new[]{RKey(e.a),RKey(e.b)}));
            BRequire(boundary.Length>=3,"missing patch boundary.");

            var points=new List<Vector3>();var original=new List<Vector3>();var ids=new Dictionary<Vector3Int,int>();
            int AddPoint(Vector3 p,bool fixedVertex)
            {
                var key=RKey(p);if(ids.TryGetValue(key,out int id))return id;
                float cut=0f;
                if(!fixedVertex&&ground.Sample(new Vector2(p.x,p.z),out float floor,out _))
                {
                    float clearance=p.y-floor;
                    float distance=boundary.Min(e=>GSegmentDistance(p,e.a,e.b));
                    // Two elongated cross-slope folds share one coherent field.
                    // No per-face noise, outward extrusion, or new ground apron.
                    float x=p.x+(p.z>0f?24f:0f),z=-Mathf.Abs(p.z);
                    float d1=z-(-118f+.12f*x+4f*Mathf.Sin(x*.055f));
                    float d2=z-(-94f-.13f*x+3f*Mathf.Sin(x*.042f));
                    float field=.25f+.75f*Mathf.Max(GSwale(d1,10f),.82f*GSwale(d2,12f));
                    cut=strength*GrammarCut*field*RSmooth(0f,13f,distance)*RSmooth(3f,14f,clearance)*(1f-RSmooth(52f,64f,p.y));
                    cut=Mathf.Clamp(cut,0f,Mathf.Max(0f,clearance-2f));
                }
                id=points.Count;ids.Add(key,id);original.Add(p);p.y-=cut;points.Add(p);return id;
            }
            // Original patch rim and all interfaces with other material slots
            // remain exactly the original edges, with no T junctions.
            foreach(var f in patch)foreach(var p in f.p)AddPoint(p,locked.Contains(RKey(p)));
            foreach(var e in edges.Values.Where(e=>e.uses.All(membership.Contains)))
            {
                int pieces=Mathf.Clamp(Mathf.CeilToInt(GDistance(e.a,e.b)/1.10f),1,3);
                var inserted=new List<int>();
                for(int i=1;i<pieces;i++)inserted.Add(AddPoint(Vector3.LerpUnclamped(e.a,e.b,(float)i/pieces),false));
                e.inserted=inserted.ToArray();
            }
            var tris=new List<GrammarTri>();
            GrammarTri Oriented(int a,int b,int c)
            { return GOrient(points[a],points[b],points[c])>0f?new GrammarTri(a,b,c):new GrammarTri(a,c,b); }
            Vector3[] Vertices(GrammarTri t)=>new[]{points[t.a],points[t.b],points[t.c]};
            foreach(var f in patch)
            {
                var rim=new List<int>();
                for(int i=0;i<3;i++)
                {
                    var a=f.p[i];var b=f.p[(i+1)%3];var e=edges[REdge(a,b)];rim.Add(ids[RKey(a)]);
                    rim.AddRange(RKey(a)==RKey(e.a)?e.inserted:e.inserted.Reverse().ToArray());
                }
                // Interior samples are in contour-oriented X/Z metric. The
                // local fan is just a constrained seed; interior edges are
                // subsequently optimized, including across old facet borders.
                int center=AddPoint((f.p[0]+f.p[1]+f.p[2])/3f,false);
                int first=tris.Count;
                for(int i=0;i<rim.Count;i++)tris.Add(Oriented(rim[i],rim[(i+1)%rim.Count],center));
                var a0=f.p[0];var b0=f.p[1];var c0=f.p[2];
                int rowMin=Mathf.CeilToInt(f.p.Min(q=>q.z)/8.5f),rowMax=Mathf.FloorToInt(f.p.Max(q=>q.z)/8.5f);
                for(int row=rowMin;row<=rowMax;row++)
                {
                    float offset=(row%2==0?0f:9f)+2.7f;
                    int colMin=Mathf.CeilToInt((f.p.Min(q=>q.x)-offset)/18f),colMax=Mathf.FloorToInt((f.p.Max(q=>q.x)-offset)/18f);
                    for(int col=colMin;col<=colMax;col++)
                    {
                        var p=new Vector3(col*18f+offset,0f,row*8.5f+1.3f);
                        if(!GInside(a0,b0,c0,p,.08f)||points.Any(q=>GDistance(q,p)<.48f))continue;
                        p.y=GHeight(a0,b0,c0,p);
                        int index=-1;
                        for(int i=first;i<tris.Count;i++)
                        { var t=tris[i];if(GInside(points[t.a],points[t.b],points[t.c],p,.12f)){index=i;break;} }
                        if(index<0)continue;var old=tris[index];int v=AddPoint(p,false);
                        tris[index]=Oriented(old.a,old.b,v);tris.Add(Oriented(old.b,old.c,v));tris.Add(Oriented(old.c,old.a,v));
                    }
                }
            }
            // Safe retriangulation across internal edges. A flip is accepted
            // only if the two new triangles cover the same convex quad,
            // improve minimum shape quality and remain below the old surface
            // everywhere. Thus old plane boundaries can disappear without a
            // bulge or a bridge across a deep drainage cut.
            var bounds=patch.Select(f=>(face:f,minX:f.p.Min(p=>p.x),maxX:f.p.Max(p=>p.x),minZ:f.p.Min(p=>p.z),maxZ:f.p.Max(p=>p.z))).ToArray();
            IEnumerable<GrammarFace> Nearby(Vector3[] v)
            {
                float minX=v.Min(p=>p.x),maxX=v.Max(p=>p.x),minZ=v.Min(p=>p.z),maxZ=v.Max(p=>p.z);
                foreach(var b in bounds)if(b.minX<=maxX&&b.maxX>=minX&&b.minZ<=maxZ&&b.maxZ>=minZ)yield return b.face;
            }
            bool Safe(GrammarTri t)
            {
                var v=Vertices(t);
                if(GOrient(v[0],v[1],v[2])<.01f)return false;
                foreach(var f in Nearby(v))
                {
                    var polygon=GOverlap(v,f.p);
                    foreach(var q in polygon)
                    {
                        float oldY=GHeight(f.p[0],f.p[1],f.p[2],q),newY=GHeight(v[0],v[1],v[2],q);
                        float d=oldY-newY;
                        if(d<-.002f||d>GrammarCut+.002f)return false;
                        // Near the floor, avoid creating a new exposed seam.
                        if(d>.03f&&ground.Sample(new Vector2(q.x,q.z),out float floor,out _)&&newY<floor+.5f)return false;
                    }
                }
                return true;
            }
            (int,int) E(int a,int b)=>a<b?(a,b):(b,a);
            int flips=0;
            for(int pass=0;pass<8;pass++)
            {
                var uses=new Dictionary<(int,int),List<int>>();
                for(int i=0;i<tris.Count;i++)for(int j=0;j<3;j++)
                { var t=tris[i];var k=E(t.At(j),t.At((j+1)%3));if(!uses.TryGetValue(k,out var u))uses.Add(k,u=new List<int>());u.Add(i); }
                var changed=new HashSet<int>();int round=0;
                foreach(var entry in uses.OrderBy(x=>x.Key.Item1).ThenBy(x=>x.Key.Item2))
                {
                    var u=entry.Value;if(u.Count!=2||u.Any(changed.Contains))continue;
                    int i=u[0],j=u[1],a=entry.Key.Item1,b=entry.Key.Item2;
                    var t=tris[i];var s=tris[j];int c=Enumerable.Range(0,3).Select(t.At).Single(k=>k!=a&&k!=b),d=Enumerable.Range(0,3).Select(s.At).Single(k=>k!=a&&k!=b);
                    if(c==d||uses.ContainsKey(E(c,d)))continue;
                    if(GOrient(points[c],points[d],points[a])*GOrient(points[c],points[d],points[b])>=-.001f)continue;
                    var v=Oriented(c,d,a);var w=Oriented(d,c,b);
                    float Quality(GrammarTri x)=>GQuality(points[x.a],points[x.b],points[x.c]);
                    if(Mathf.Min(Quality(v),Quality(w))<Mathf.Min(Quality(t),Quality(s))+.025f)continue;
                    if(!Safe(v)||!Safe(w))continue;
                    tris[i]=v;tris[j]=w;changed.Add(i);changed.Add(j);round++;flips++;
                }
                if(round==0)break;
            }
            // Validate every overlap for the final patch, including initial
            // subdivisions. Allow existing near-ground source overlap, but
            // never a new outward displacement. All exterior faces unchanged.
            double patchArea=patch.Sum(f=>(double)GOrient(f.p[0],f.p[1],f.p[2])*.5);
            double newArea=0;float maxCut=0;int shifted=0;
            for(int i=0;i<points.Count;i++){float d=original[i].y-points[i].y;BRequire(d>=-.002f&&d<=GrammarCut+.002f,"point escaped cut limit.");maxCut=Mathf.Max(maxCut,d);if(d>.2f)shifted++;}
            foreach(var t in tris)
            {
                var v=Vertices(t);BRequire(GOrient(v[0],v[1],v[2])>.01f,"degenerate projected facet.");newArea+=GOrient(v[0],v[1],v[2])*.5;
                double covered=0;
                foreach(var f in Nearby(v))
                {
                    var poly=GOverlap(v,f.p);
                    for(int k=1;k+1<poly.Count;k++)covered+=Math.Abs((double)GOrient(poly[0],poly[k],poly[k+1]))*.5;
                    foreach(var q in poly)
                    {
                        float delta=GHeight(f.p[0],f.p[1],f.p[2],q)-GHeight(v[0],v[1],v[2],q);
                        BRequire(delta>=-.003f&&delta<=GrammarCut+.003f,"final triangle outside source envelope.");
                    }
                }
                BRequire(Math.Abs(covered-GOrient(v[0],v[1],v[2])*.5)<.05,"triangle escaped patch or overlaps source faces.");
            }
            BRequire(Math.Abs(newArea-patchArea)<.05&&tris.Count>=patch.Count*3,"invalid component coverage.");
            flipCount=flips;shiftedCount=shifted;deepestCut=maxCut;
            if(shifted<1||maxCut<.35f)return null;
            // Every final triangle has been compared with all intersecting source faces.
            // Reject new exposed ground seams in the edited patch (old intersections remain allowed).
            foreach(var t in tris)
            {
                var v=Vertices(t);
                foreach(var f in Nearby(v))foreach(var q in GOverlap(v,f.p))
                {
                    float oldY=GHeight(f.p[0],f.p[1],f.p[2],q),newY=GHeight(v[0],v[1],v[2],q);
                    if(oldY-newY>.03f&&ground.Sample(new Vector2(q.x,q.z),out float floor,out _)&&newY<floor+.5f)
                    {
                        // Preserve the component rather than author a seam; logged by caller.
                        // A broad coverage minimum above prevents a mostly unchanged output.
                        return null;
                    }
                }
            }
            var result=new List<GrammarFace>();
            foreach(var t in tris)
            {var v=Vertices(t);var n=Vector3.Cross(v[1]-v[0],v[2]-v[0]).normalized;result.Add(new GrammarFace{p=v,n=new[]{n,n,n},slot=patch[0].slot});}
            return result;
        }


        [MenuItem("Air Combat/Authoring/Rocks/RIDGE_POLISH04 - Full green belt")]
        public static void InstallGreenBelt()
        {
            var initial=SceneManager.GetActiveScene();
            BRequire(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode and wait for compile/import.");
            BRequire(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(BeltScene)){EditorSceneManager.OpenScene(BeltScene,OpenSceneMode.Single);return;}
            BRequire(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved RIDGE_ACCEPT01 source missing.");
            BRequire(!File.Exists(BeltScene)&&!File.Exists(BeltScene+".meta")&&!Directory.Exists(BeltArt)&&!File.Exists(BeltArt+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                BRequire(AssetDatabase.CopyAsset(Source,BeltScene),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(BeltScene,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var ridge=roots.Single(r=>r.name=="RIDGE / Accepted 09A");var mf=ridge.GetComponent<MeshFilter>();var mr=ridge.GetComponent<MeshRenderer>();
                BRequire(mf&&mr&&ridge.GetComponent<RadarTerrainObstacle>()&&ridge.transform.position==Vector3.zero&&ridge.transform.rotation==Quaternion.identity&&ridge.transform.localScale==Vector3.one,"unexpected accepted ridge.");
                var floor=roots.Single(r=>r.name.EndsWith(" / Saved M01 F ground excerpt",StringComparison.Ordinal));
                var ground=new Surface();foreach(var f in floor.GetComponentsInChildren<MeshFilter>(false))ground.Add(f,false);
                var player=roots.Single(r=>r.GetComponent<JetAssembly>()).GetComponent<MissionCheats>();
                var probes=roots.Select(r=>r.GetComponent<RidgeAcceptedProbes>()).Single(r=>r);
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var snapshot=roots.SelectMany(r=>r.GetComponentsInChildren<WallRadarSnapshot>(true)).Single();
                BRequire(player&&player.enabled&&probes&&flight&&snapshot,"missing review components.");
                var props=new SerializedObject(player);var noClip=props.FindProperty("noClip");BRequire(noClip!=null&&!noClip.boolValue,"expected normal collision enabled.");
                // All references are resolved BEFORE removing the snapshot root.
                Object.DestroyImmediate(snapshot.gameObject);
                BRequire(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"RidgePolishGreenBelt")),"art folder creation failed.");folder=true;
                var source=mf.sharedMesh;string path=BeltArt+"/Ridge_Control.asset";
                BRequire(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path),"control copy failed.");mf.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                BRequire(mf.sharedMesh&&mf.sharedMesh.vertices.SequenceEqual(source.vertices)&&mf.sharedMesh.normals.SequenceEqual(source.normals),"control copy mismatch.");
                for(int s=0;s<5;s++)BRequire(mf.sharedMesh.GetTriangles(s).SequenceEqual(source.GetTriangles(s)),"control indices changed.");
                var mats=mr.sharedMaterials;
                for(int s=0;s<mats.Length;s++)
                { string target=BeltArt+"/Slot_"+s+".mat";BRequire(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(mats[s]),target),"material copy failed.");mats[s]=AssetDatabase.LoadAssetAtPath<Material>(target);BRequire(mats[s],"material missing."); }
                mr.sharedMaterials=mats;ridge.name="RIDGE_POLISH04 / A bare control";
                var relief=new GameObject("RIDGE_POLISH04 / B full green belt");var filter=relief.AddComponent<MeshFilter>();
                filter.sharedMesh=MakeGreenBelt(mf.sharedMesh,ground);AssetDatabase.CreateAsset(filter.sharedMesh,BeltArt+"/Ridge_Grammar.asset");
                var renderer=relief.AddComponent<MeshRenderer>();renderer.sharedMaterials=mats;renderer.receiveShadows=mr.receiveShadows;renderer.shadowCastingMode=mr.shadowCastingMode;
                relief.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(mf,ridge.transform).Validate("POLISH04 control");new Wall02MeshSculpt(filter,relief.transform).Validate("POLISH04 grass grammar exterior");
                ridge.SetActive(false);relief.SetActive(false);AssetDatabase.SaveAssets();
                var shapes=new[]{BakeHierarchy(ridge,scene),BakeHierarchy(relief,scene)};
                BRequire(EdgeSignature(shapes[0].edges).SequenceEqual(EdgeSignature(shapes[1].edges)),"exact Y78 outline changed.");
                BRequire(Math.Abs(FillArea(shapes[0].fill)-FillArea(shapes[1].fill))<.05,"Y78 radar fill area changed.");
                BRequire(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()==2,"unexpected obstacle count.");
                ridge.SetActive(true);probes.Configure(shapes[0].obstacle,player);EditorUtility.SetDirty(probes);
                flight.ConfigureReviewName("RIDGE / FULL GREEN BELT");EditorUtility.SetDirty(flight);
                var review=new GameObject("RIDGE_POLISH04 / Comparison").AddComponent<RidgeGreenBeltReview>();review.Configure(shapes,probes,player);EditorUtility.SetDirty(review);
                BRequire(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated grammar review.");saved=true;
                Selection.activeGameObject=relief;Debug.Log("RIDGE_POLISH04: A/B saved, identical exact Y78 outline and fill area. F5 original, F6 full green belt. No props. Accepted and prior studies unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(BeltScene);if(folder)AssetDatabase.DeleteAsset(BeltArt);}
                throw;
            }
        }
    }
}
