using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    // Independent, repeatable editor bake. Uses the actual saved F surface,
    // not the old TerrainData or the analytic height before triangulation.
    public static partial class SectorNatureAuthoring
    {
        private const string Package=GeographyAuthoring.Package;
        private const string ScenePath=GeographyAuthoring.WorkingScene;
        private const string Locked="Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Palette="Assets/_Project/Art/Phase01VisualLock/Materials";
        private const string RootName="SW Baked nature";
        private static readonly Rect Area=GeographyLayout.Sectors[0];

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Bake F SW nature")]
        public static void BakeSW()=>BakeNature("SW");

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Bake F NW nature")]
        public static void BakeNW()=>BakeNature("NW");

        private static Rect SectorArea(string sector)=>DecorationGrid.Area(sector);

        public static void BakeNature(string sector)
        {
            sector=DecorationGrid.StorageId(sector);
            var area=SectorArea(sector);
            string planPath=Package+"Drafts/F/"+sector+"_Nature.json";
            string bankPath=Package+"Baked/F/"+sector+"_Nature.asset";
            string rootName=sector+" Baked nature";
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Use one saved scene in Edit Mode after compilation.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();
            var land=DecorationGrid.Ground(roots.Single(r=>r.name==GeographyAuthoring.LandRoot).transform,sector);
            var anchors=roots.Single(r=>r.name==GeographyAuthoring.AnchorRoot).transform;
            var parent=anchors.Find(sector);
            if(!parent && DecorationGrid.IsLegacy(sector)) throw new InvalidOperationException("Expected existing F sector anchors.");
            var previous=parent?parent.Find(rootName):null;
            // Own only this subtree; never remove manually placed anchors or unrelated children.
            if(previous && (previous.GetComponentsInChildren<Collider>(true).Length!=0 ||
                previous.GetComponentsInChildren<MonoBehaviour>(true).Length!=0))
                throw new InvalidOperationException("Unexpected gameplay component in generated nature root.");
            var plan=JsonUtility.FromJson<NaturePlan>(File.ReadAllText(planPath));
            if(plan==null || plan.groves==null || plan.props==null) throw new InvalidDataException(planPath);
            if(!DecorationGrid.IsLegacy(sector) && (plan.integratedBedrock || (plan.outcrops!=null && plan.outcrops.Length>0)))
                throw new InvalidDataException("New decoration sectors support vegetation and stone props only.");
            var surface=new Surface(land,DecorationGrid.IsLegacy(sector)?(Rect?)null:area);
            var guard=new Protection(roots,area);
            // Preserve independently authored STONES02 meshes when revising forest shape.
            var stoneRoot=parent?parent.Find(sector+" Authored stone compositions"):null;
            var stoneBounds=stoneRoot ? stoneRoot.GetComponentsInChildren<MeshRenderer>()
                .Where(r=>r.enabled).Select(r=>{
                    var b=r.bounds;
                    return Rect.MinMaxRect(b.min.x-4.5f,b.min.z-4.5f,b.max.x+4.5f,b.max.z+4.5f);
                }).ToArray() : Array.Empty<Rect>();
            var materials=AssetDatabase.FindAssets("t:Material",new[]{Palette}).Select(AssetDatabase.GUIDToAssetPath)
                .ToDictionary(p=>int.Parse(Path.GetFileName(p).Substring(0,3)),AssetDatabase.LoadAssetAtPath<Material>);
            var reference=EditorSceneManager.OpenPreviewScene(Locked);
            Dictionary<string,Buffer> chunks;
            try
            {
                var nature=reference.GetRootGameObjects().Single(r=>r.name=="01  Terrain and woodland").transform;
                var models=new Specimens(nature.Find("North ridge woodland").GetComponent<MeshFilter>().sharedMesh,
                    nature.Find("Meadow shrubs and exposed stone").GetComponent<MeshFilter>().sharedMesh);
                chunks=Compose(plan,surface,guard,models,stoneBounds,area,sector);
            }
            finally { EditorSceneManager.ClosePreviewScene(reference); }
            if(chunks.Count==0) throw new InvalidOperationException("No nature generated; previous bake retained.");
            var staged=new List<(string name,Mesh mesh,int[] ids,Vector3 origin,bool bed)>();
            try
            {
                foreach(var item in chunks.OrderBy(p=>p.Key,StringComparer.Ordinal))
                {
                    var data=item.Value.Build(item.Key);
                    if(data.ids.Any(id=>!materials.ContainsKey(id))) throw new InvalidOperationException("Locked material missing.");
                    staged.Add((item.Key,data.mesh,data.ids,item.Value.origin,item.Value.bed));
                }
                var bank=AssetDatabase.LoadAssetAtPath<TerrainMeshBank>(bankPath);
                if(!bank)
                {
                    if(AssetDatabase.LoadMainAssetAtPath(bankPath)) throw new InvalidOperationException("Unexpected asset at "+bankPath);
                    bank=ScriptableObject.CreateInstance<TerrainMeshBank>();
                    AssetDatabase.CreateAsset(bank,bankPath);
                }
                var old=AssetDatabase.LoadAllAssetsAtPath(bankPath).OfType<Mesh>().ToDictionary(m=>m.name);
                if(!parent)
                {
                    parent=new GameObject(sector).transform;
                    parent.SetParent(anchors,false);
                }
                var root=previous ? previous : new GameObject(rootName).transform;
                if(!previous) root.SetParent(parent,false);
                if(root.position!=Vector3.zero || root.rotation!=Quaternion.identity || root.lossyScale!=Vector3.one)
                    throw new InvalidOperationException("Generated nature root must have identity world transform.");
                var keep=new List<Mesh>();
                foreach(var item in staged)
                {
                    var mesh=item.mesh;
                    if(old.TryGetValue(item.name,out var persistent))
                    {
                        persistent.Clear();
                        persistent.indexFormat=mesh.indexFormat;
                        persistent.vertices=mesh.vertices;
                        persistent.normals=mesh.normals;
                        persistent.subMeshCount=mesh.subMeshCount;
                        for(int i=0;i<mesh.subMeshCount;i++) persistent.SetTriangles(mesh.GetTriangles(i),i,false);
                        persistent.bounds=mesh.bounds;
                        EditorUtility.SetDirty(persistent);
                    }
                    else { persistent=mesh; AssetDatabase.AddObjectToAsset(persistent,bank); }
                    keep.Add(persistent);
                    var node=root.Find(item.name);
                    if(!node) { node=new GameObject(item.name).transform; node.SetParent(root,false); }
                    node.position=item.origin;
                    if(!node.TryGetComponent<MeshFilter>(out var filter)) filter=node.gameObject.AddComponent<MeshFilter>();
                    if(!node.TryGetComponent<MeshRenderer>(out var renderer)) renderer=node.gameObject.AddComponent<MeshRenderer>();
                    filter.sharedMesh=persistent;
                    renderer.sharedMaterials=item.ids.Select(id=>materials[id]).ToArray();
                    renderer.shadowCastingMode=item.bed ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                }
                var keys=new HashSet<string>(staged.Select(x=>x.name));
                foreach(Transform child in root.Cast<Transform>().ToArray())
                    if(!keys.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
                // Retain obsolete subassets (GUID/local ID safety on future iterations).
                bank.SaveTiles(keep.ToArray());
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save F scene.");
                Debug.Log($"F-{sector}-NATURE: {staged.Count} renderers, {keep.Sum(m=>m.vertexCount):N0} vertices / {keep.Sum(m=>m.triangles.Length/3):N0} triangles. Ground unchanged.");
            }
            finally
            {
                foreach(var item in staged) if(item.mesh && !EditorUtility.IsPersistent(item.mesh)) Object.DestroyImmediate(item.mesh);
            }
        }

        private static Dictionary<string,Buffer> Compose(NaturePlan plan,Surface surface,Protection guard,Specimens art,Rect[] stoneBounds,Rect area,string sector)
        {
            var result=new Dictionary<string,Buffer>();
            var random=new System.Random(plan.seed);
            var trees=new List<Vector2>();
            var occupied=new List<Vector2>();
            var liveRoots=new List<Vector2>();
            bool erosion=!plan.integratedBedrock && plan.outcrops!=null && plan.outcrops.Length>0;
            bool hideLegacyRocks=plan.hideLegacyRocks || erosion || plan.integratedBedrock;
            float R()=> (float)random.NextDouble();
            bool Clear(Vector2 p,float spacing)=>occupied.All(q=>(q-p).sqrMagnitude>=spacing*spacing);
            bool Valid(Vector2 p,float slope,out float y)
            {
                y=0;
                return WithinNatureBounds(plan,area,p) && !guard.Excluded(p) && !stoneBounds.Any(r=>r.Contains(p)) && surface.Sample(p,out y,out var normal) && normal.y>=slope;
            }
            Buffer Tile(Vector2 p,bool bed,string layer=null)
            {
                int x=Mathf.FloorToInt((p.x-area.xMin)/160f), z=Mathf.FloorToInt((p.y-area.yMin)/160f);
                string key=$"{(layer ?? (bed?"Bed":"Nature"))} {x:D2}-{z:D2}";
                if(!result.TryGetValue(key,out var b)) result.Add(key,b=new Buffer(new Vector3(area.xMin+x*160,0,area.yMin+z*160),bed));
                return b;
            }
            bool Spawn(string kind,Vector2 p,float scale,float yaw,float treeSpacing=5.5f)
            {
                bool tree=kind=="pine" || kind=="broadleaf";
                if(!Valid(p,tree ? .92f : .82f,out float y) || !Clear(p,tree ? treeSpacing : 2.7f)) return false;
                var model=art.Get(kind,random);
                float max=model.Max(f=>Mathf.Max(f.a.y,f.b.y,f.c.y));
                if(y+max*scale>50f) return false;
                var origin=new Vector3(p.x,y-.22f,p.y);
                var q=Quaternion.Euler(0,yaw,0);
                // Keep NATURE02's random stream and spacing reservations intact.
                // The old standalone rock entries become invisible legacy markers.
                if(!hideLegacyRocks || kind!="rock")
                {
                    var buffer=Tile(p,false);
                    foreach(var f in model) buffer.Add(origin+q*(f.a*scale),origin+q*(f.b*scale),origin+q*(f.c*scale),f.id);
                    liveRoots.Add(p);
                }
                occupied.Add(p);
                if(tree) trees.Add(p);
                return true;
            }
            int explicitCount=0;
            foreach(var p in plan.props)
            {
                if(p.scale<=0 || p.scale>3) throw new InvalidDataException("Invalid prop scale.");
                if(Spawn(p.kind,new Vector2(p.x,p.z),p.scale,p.yaw)) explicitCount++;
                else Debug.Log($"{sector} nature: skipped {p.kind} at {p.x}, {p.z} (clearance, slope or height).");
            }
            // The manually positioned grove ellipses contain a tight core and an irregular fringe.
            // No independent per-pixel noise or scattering over the whole sector.
            foreach(var g in plan.groves)
            {
                if(g.width<=0 || g.length<=0 || g.count<0 || g.count>300) throw new InvalidDataException(g.name);
                int placed=0, shrubs=0;
                var rotation=Quaternion.Euler(0,g.yaw,0);
                for(int attempt=0;placed<g.count && attempt<g.count*45;attempt++)
                {
                    float angle=R()*Mathf.PI*2;
                    // Dense lobes have a compact canopy; satellite groves remain loose.
                    bool satellite=g.count<=12;
                    bool core=!satellite && R()<.84f;
                    float radius=core ? Mathf.Sqrt(R())*.58f : Mathf.Lerp(satellite?0f:.53f,1f,Mathf.Sqrt(R()));
                    radius*=.87f+.13f*Mathf.Sin(3*angle+g.phase);
                    var v=rotation*new Vector3(Mathf.Cos(angle)*g.width*radius,0,Mathf.Sin(angle)*g.length*radius);
                    var p=new Vector2(g.x+v.x,g.z+v.z);
                    // Leave occasional small openings on the edge; dense cores remain contiguous.
                    if(!core && Mathf.Sin(angle*2+g.phase)>.72f && R()<.65f) continue;
                    float spacing=core?4f:satellite?5.5f:8f;
                    if(!Valid(p,.92f,out float y) || y<g.minY || y>g.maxY || !Clear(p,spacing)) continue;
                    if(!Spawn(R()<g.broadleaf?"broadleaf":"pine",p,Mathf.Lerp(.82f,1.30f,R()),R()*360,spacing)) continue;
                    placed++;
                    if(!core && R()<.48f)
                    {
                        var s=p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Lerp(3.2f,6f,R());
                        if(Spawn("shrub",s,Mathf.Lerp(.9f,1.5f,R()),R()*360)) shrubs++;
                    }
                }
                Debug.Log($"{sector} nature / {g.name}: {placed}/{g.count} trees, {shrubs} edge shrubs.");
            }
            // Author the forest outline as a curved, variable-width path, not a row of ellipses.
            // The seeded population is baked into the same spatial groups as existing groves.
            foreach(var belt in plan.belts ?? Array.Empty<ForestBelt>())
            {
                var segments=BuildForestBelt(belt,area);
                float total=segments[segments.Count-1].end;
                int placed=0,shrubs=0;
                for(int attempt=0;placed<belt.count && attempt<belt.count*55;attempt++)
                {
                    float pick=R()*total;
                    int index=0;
                    while(index<segments.Count-1 && pick>segments[index].end) index++;
                    var segment=segments[index];
                    float begin=index==0?0:segments[index-1].end;
                    float t=Mathf.Clamp01((pick-begin)/(segment.end-begin));
                    float across=R()*2f-1f;
                    bool core=Mathf.Abs(across)<.62f;
                    var axis=Vector2.Lerp(segment.a,segment.b,t);
                    float width=Mathf.Lerp(segment.wa,segment.wb,t);
                    // Slowly changing edge shape; avoid regular straight strips and a hard canopy wall.
                    width*=.9f+.10f*Mathf.Sin(axis.x*.051f+axis.y*.034f+belt.phase);
                    var p=axis+segment.side*(width*across);
                    float density=Mathf.Lerp(segment.da,segment.db,t);
                    if(R()>density*(core?1f:.52f)) continue;
                    float opening=1f;
                    foreach(var gap in belt.openings ?? Array.Empty<ForestOpening>())
                    {
                        float d=Vector2.Distance(p,new Vector2(gap.x,gap.z));
                        opening=Mathf.Min(opening,Mathf.SmoothStep(0f,1f,(d-gap.radius*.65f)/(gap.radius*.35f)));
                    }
                    if(opening<1f && R()>=opening) continue;
                    float spacing=core?4.6f:7.5f;
                    if(!Valid(p,.92f,out float y) || y<belt.minY || y>belt.maxY || !Clear(p,spacing)) continue;
                    if(!Spawn(R()<belt.broadleaf?"broadleaf":"pine",p,Mathf.Lerp(.82f,1.30f,R()),R()*360f,spacing)) continue;
                    placed++;
                    if(!core && R()<.35f)
                    {
                        var edge=p+segment.side*(Mathf.Sign(across)*Mathf.Lerp(3.2f,6f,R()));
                        if(Spawn("shrub",edge,Mathf.Lerp(.9f,1.5f,R()),R()*360f)) shrubs++;
                    }
                }
                Debug.Log($"{sector} forest belt / {belt.name}: {placed}/{belt.count} trees, {shrubs} edge shrubs.");
            }
            // Sculpt exposed bedrock over the actual triangulated ground. Each source
            // face is locally subdivided; its interpolated Y is the exact base height.
            // Negative outer offsets bury the rim instead of placing a floating boulder.
            if(erosion)
            {
                foreach(var o in plan.outcrops)
                {
                    if(o.length<=0 || o.width<=0 || o.relief<=0 || o.relief>7 || o.length>80 || o.width>40)
                        throw new InvalidDataException("Invalid outcrop: "+o.name);
                    var center=new Vector2(o.x,o.z);
                    float angle=o.yaw*Mathf.Deg2Rad, co=Mathf.Cos(angle), si=Mathf.Sin(angle);
                    float reach=Mathf.Max(o.length,o.width)*1.25f;
                    var nearby=liveRoots.Where(p=>(p-center).sqrMagnitude<(reach+10)*(reach+10)).ToArray();
                    int count=0;
                    foreach(var f in surface.faces)
                    {
                        var lo=Vector3.Min(f.a,Vector3.Min(f.b,f.c));
                        var hi=Vector3.Max(f.a,Vector3.Max(f.b,f.c));
                        if(hi.x<o.x-reach || lo.x>o.x+reach || hi.z<o.z-reach || lo.z>o.z+reach) continue;
                        // Shared interpolation on source edges, deterministic world-space profile.
                        const int steps=4;
                        var grid=new Vector3[steps+1,steps+1];
                        var heights=new float[steps+1,steps+1];
                        for(int i=0;i<=steps;i++) for(int j=0;j<=steps-i;j++)
                        {
                            var p=f.a+(f.b-f.a)*(i/(float)steps)+(f.c-f.a)*(j/(float)steps);
                            float d=Offset(p);
                            heights[i,j]=d;
                            grid[i,j]=p+Vector3.up*d;
                        }
                        for(int i=0;i<steps;i++) for(int j=0;j<steps-i;j++)
                        {
                            Emit(i,j,i+1,j,i,j+1);
                            if(i+j<steps-1) Emit(i+1,j,i+1,j+1,i,j+1);
                        }
                        void Emit(int i,int j,int k,int l,int m,int n)
                        {
                            float h0=heights[i,j], h1=heights[k,l], h2=heights[m,n];
                            float maxHeight=Mathf.Max(h0,h1,h2), minHeight=Mathf.Min(h0,h1,h2);
                            if(maxHeight<=.20f) return;
                            var a=grid[i,j];var b=grid[k,l];var c=grid[m,n];
                            var mid=(a+b+c)/3f;
                            var p=new Vector2(mid.x,mid.z);
                            if(guard.Excluded(p) || guard.Excluded(new Vector2(a.x,a.z)) ||
                                guard.Excluded(new Vector2(b.x,b.z)) || guard.Excluded(new Vector2(c.x,c.z))) return;
                            var normal=Vector3.Cross(b-a,c-a).normalized;
                            if(normal.y<0) { var t=b;b=c;c=t;normal=-normal; }
                            bool transition=maxHeight<.85f || minHeight<.10f;
                            int material;
                            if(transition)
                                material=normal.y>.92f ? 12 : 13;
                            else
                                // Restrained light stone on sunward angled facets; no white cap.
                                material=normal.y<.96f && Vector3.Dot(normal,new Vector3(.534f,.707f,-.464f))>.81f?29:28;
                            Tile(p,false,"Outcrop").Add(a,b,c,material);
                            count++;
                        }
                    }
                    Debug.Log($"{sector} erosion / {o.name}: {count} triangles.");

                    float Offset(Vector3 p)
                    {
                        var pos=new Vector2(p.x,p.z);
                        if(pos.x<=area.xMin+12 || pos.x>=area.xMax-12 || pos.y<=area.yMin+12 || pos.y>=area.yMax-12 || guard.Excluded(pos)) return -.42f;
                        float dx=p.x-o.x,dz=p.z-o.z;
                        float u=(co*dx-si*dz)/o.length;
                        float v=(si*dx+co*dz)/o.width;
                        // A broken, elongated exposure, with tapering ends and asymmetric cross-section.
                        v-=.15f*Mathf.Sin(3.2f*u+o.phase);
                        float radius=Mathf.Sqrt(u*u+v*v);
                        float rim=1f+.10f*Mathf.Sin(9f*u+o.phase)+.07f*Mathf.Cos(7f*v-3f*u);
                        float edge=rim-radius;
                        if(edge<=0) return -.42f;
                        float clearance=1f;
                        foreach(var r in nearby)
                        {
                            float distance=Vector2.Distance(pos,r);
                            if(distance<3.8f) return -.42f;
                            if(distance<8f) clearance=Mathf.Min(clearance,Mathf.SmoothStep(0f,1f,(distance-3.8f)/4.2f));
                        }
                        float apron=Mathf.SmoothStep(0f,1f,edge/.78f);
                        float core=Mathf.SmoothStep(0f,1f,(edge-.18f)/.46f);
                        float ledge=Mathf.Lerp(.70f,1f,Mathf.SmoothStep(0f,1f,(v+.3f)/.8f));
                        float facet=.82f+.18f*Mathf.Sin(5.5f*u+2.7f*v+o.phase);
                        float shoulder=Mathf.Lerp(.16f,o.relief*ledge*facet,core);
                        float height=Mathf.Lerp(-.42f,shoulder,apron*clearance);
                        // Preserve the approved Y36 budget even over high ground.
                        float room=36f-p.y;
                        if(height>0) height=room<=0 ? -.42f : room*(1f-Mathf.Exp(-height/room));
                        return height;
                    }
                }
            }
            // Use exact baked triangles, lifted slightly to avoid coplanar depth fighting.
            // Actual tree density controls bed placement, not a solid ellipse/height mask.
            foreach(var f in surface.faces)
            {
                // Forest Bed must not paint over exposed terrain stone or thin soil.
                if(f.id==28 || f.id==100) continue;
                var center=(f.a+f.b+f.c)/3f;
                var p=new Vector2(center.x,center.z);
                // Country triangles may straddle a decoration boundary. Assign each bed face once by centroid.
                if(!area.Contains(p)) continue;
                if(guard.Excluded(p) || guard.Excluded(new Vector2(f.a.x,f.a.z)) ||
                   guard.Excluded(new Vector2(f.b.x,f.b.z)) || guard.Excluded(new Vector2(f.c.x,f.c.z))) continue;
                int close=0,core=0;
                foreach(var tree in trees)
                {
                    float d=(tree-p).sqrMagnitude;
                    if(d<18f*18f) close++;
                    if(d<12f*12f) core++;
                }
                if(close<4 || core<2) continue;
                var lift=Vector3.up*.16f;
                Tile(p,true).Add(f.a+lift,f.b+lift,f.c+lift,core>=7?13:12);
            }
            Debug.Log($"{sector} nature: {trees.Count} total trees; {explicitCount}/{plan.props.Length} explicit markers accepted; hide legacy rocks: {hideLegacyRocks}.");
            return result;
        }

        // Preserve the historic 12-unit setback except in deliberately matched woodland windows.
        // Both cells retain 3.5 units of clearance: separate ownership and no cross-border root collisions.
        private static bool WithinNatureBounds(NaturePlan plan,Rect area,Vector2 p)
        {
            float west=12f,east=12f,north=12f,south=12f;
            if(plan.seams!=null)
                foreach(var seam in plan.seams)
                {
                    if(seam==null) continue;
                    if(seam.side=="west" && Mathf.Abs(p.y-seam.center)<seam.halfWidth) west=3.5f;
                    if(seam.side=="east" && Mathf.Abs(p.y-seam.center)<seam.halfWidth) east=3.5f;
                    if(seam.side=="north" && Mathf.Abs(p.x-seam.center)<seam.halfWidth) north=3.5f;
                    if(seam.side=="south" && Mathf.Abs(p.x-seam.center)<seam.halfWidth) south=3.5f;
                }
            return p.x>area.xMin+west && p.x<area.xMax-east && p.y>area.yMin+south && p.y<area.yMax-north;
        }
        [Serializable] private sealed class SeamGate { public string side; public float center,halfWidth; }
        [Serializable] private sealed class NaturePlan { public int seed; public Grove[] groves; public ForestBelt[] belts; public Prop[] props; public Outcrop[] outcrops; public bool integratedBedrock; public bool hideLegacyRocks; public SeamGate[] seams; }
        [Serializable] private sealed class ForestBelt
        {
            public string name; public ForestKnot[] knots; public ForestOpening[] openings;
            public int count; public float broadleaf,minY,maxY,phase;
        }
        [Serializable] private sealed class ForestKnot { public float x,z,width,density; }
        [Serializable] private sealed class ForestOpening { public float x,z,radius; }
        private readonly struct BeltSegment
        {
            internal readonly Vector2 a,b,side;
            internal readonly float wa,wb,da,db,end;
            internal BeltSegment(Vector2 a,Vector2 b,float wa,float wb,float da,float db,float end)
            {
                this.a=a;this.b=b;this.wa=wa;this.wb=wb;this.da=da;this.db=db;this.end=end;
                var dir=(b-a).normalized;side=new Vector2(-dir.y,dir.x);
            }
        }
        private static List<BeltSegment> BuildForestBelt(ForestBelt belt,Rect area)
        {
            if(belt==null || string.IsNullOrWhiteSpace(belt.name) || belt.knots==null || belt.knots.Length<2 || belt.knots.Length>32 ||
               belt.count<1 || belt.count>600 || belt.broadleaf<0 || belt.broadleaf>1 || belt.minY>belt.maxY)
                throw new InvalidDataException("Invalid forest belt.");
            foreach(var k in belt.knots)
                if(k==null || k.width<4 || k.width>110 || k.density<=0 || k.density>1 || !area.Contains(new Vector2(k.x,k.z)))
                    throw new InvalidDataException("Invalid forest knot: "+belt.name);
            foreach(var gap in belt.openings ?? Array.Empty<ForestOpening>())
                if(gap==null || gap.radius<3 || gap.radius>80)
                    throw new InvalidDataException("Invalid forest opening: "+belt.name);
            Vector2 Point(int i)
            {
                var k=belt.knots[Mathf.Clamp(i,0,belt.knots.Length-1)];return new Vector2(k.x,k.z);
            }
            var result=new List<BeltSegment>();
            float end=0f;
            for(int i=0;i<belt.knots.Length-1;i++)
            {
                var p0=Point(i-1);var p1=Point(i);var p2=Point(i+1);var p3=Point(i+2);
                if(Vector2.Distance(p1,p2)<2f) throw new InvalidDataException("Repeated forest knot: "+belt.name);
                var k0=belt.knots[i];var k1=belt.knots[i+1];
                // Catmull-Rom centerline; widths and density are independently editable at each knot.
                int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(p1,p2)/6f),4,32);
                Vector2 a=p1;
                for(int j=1;j<=steps;j++)
                {
                    float t=j/(float)steps,prev=(j-1)/(float)steps;
                    var b=.5f*((2f*p1)+(-p0+p2)*t+(2f*p0-5f*p1+4f*p2-p3)*t*t+(-p0+3f*p1-3f*p2+p3)*t*t*t);
                    float length=Vector2.Distance(a,b);
                    if(length>.001f)
                    {
                        float wa=Mathf.Lerp(k0.width,k1.width,prev),wb=Mathf.Lerp(k0.width,k1.width,t);
                        float da=Mathf.Lerp(k0.density,k1.density,prev),db=Mathf.Lerp(k0.density,k1.density,t);
                        end+=length*(wa+wb)*.5f;
                        result.Add(new BeltSegment(a,b,wa,wb,da,db,end));
                    }
                    a=b;
                }
            }
            if(result.Count==0 || end<=0) throw new InvalidDataException("Empty forest belt: "+belt.name);
            return result;
        }
        [Serializable] private sealed class Outcrop { public string name; public float x,z,length,width,yaw,relief,phase; }
        [Serializable] private sealed class Grove { public string name; public float x,z,width,length,yaw,phase,broadleaf,minY,maxY; public int count; }
        [Serializable] private sealed class Prop { public string kind; public float x,z,scale,yaw; }
        private readonly struct Face
        {
            internal readonly Vector3 a,b,c; internal readonly int id;
            internal Face(Vector3 a,Vector3 b,Vector3 c,int id=0) { this.a=a;this.b=b;this.c=c;this.id=id; }
        }
        private sealed class Specimens
        {
            private readonly List<Face[]> pine=new List<Face[]>(), broadleaf=new List<Face[]>();
            private readonly Face[] shrub,rock;
            internal Specimens(Mesh woodland,Mesh props)
            {
                // Same specimen extraction as the successful M01LandscapeStudy A/B/C bake.
                var bark=woodland.GetTriangles(5).Distinct().OrderBy(i=>i).ToArray();
                var starts=new List<int>{bark[0]};
                for(int i=1;i<bark.Length;i++) if(bark[i]!=bark[i-1]+1) starts.Add(bark[i]);
                starts.Add(woodland.vertexCount);
                for(int i=0;i<starts.Count-1 && (pine.Count<3 || broadleaf.Count<3);i++)
                {
                    var faces=Extract(woodland,starts[i],starts[i+1],0);
                    var pool=faces.Any(f=>f.id==3 || f.id==4)?broadleaf:pine;
                    if(pool.Count<3 && faces.Length>=30) pool.Add(faces);
                }
                shrub=Extract(props,30,60,26); rock=Extract(props,3930,3980,26);
                if(pine.Count!=3 || broadleaf.Count!=3 || shrub.Length==0 || rock.Length==0)
                    throw new InvalidOperationException("Locked specimen layout changed.");
            }
            internal Face[] Get(string kind,System.Random r)
            {
                switch(kind) { case "pine":return pine[r.Next(pine.Count)]; case "broadleaf":return broadleaf[r.Next(broadleaf.Count)];
                    case "shrub":return shrub; case "rock":return rock; default:throw new InvalidDataException(kind); }
            }
            private static Face[] Extract(Mesh mesh,int begin,int end,int first)
            {
                var all=mesh.vertices;
                var range=all.Skip(begin).Take(end-begin).ToArray();
                var origin=new Vector3((range.Min(v=>v.x)+range.Max(v=>v.x))*.5f,range.Min(v=>v.y),(range.Min(v=>v.z)+range.Max(v=>v.z))*.5f);
                var result=new List<Face>();
                for(int slot=0;slot<mesh.subMeshCount;slot++)
                {
                    var t=mesh.GetTriangles(slot);
                    for(int i=0;i<t.Length;i+=3)
                        if(t[i]>=begin && t[i]<end && t[i+1]>=begin && t[i+1]<end && t[i+2]>=begin && t[i+2]<end)
                            result.Add(new Face(all[t[i]]-origin,all[t[i+1]]-origin,all[t[i+2]]-origin,first+slot));
                }
                return result.ToArray();
            }
        }
        private sealed class Surface
        {
            internal readonly List<Face> faces=new List<Face>();
            private readonly Dictionary<Vector2Int,List<Face>> bins=new Dictionary<Vector2Int,List<Face>>();
            private static Vector2Int Key(float x,float z)=>new Vector2Int(Mathf.FloorToInt(x/32f),Mathf.FloorToInt(z/32f));
            internal Surface(Transform land,Rect? clip=null)
            {
                foreach(var f in land.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=f.GetComponent<MeshRenderer>();
                    if(clip.HasValue)
                    {
                        var bounds=renderer.bounds;
                        if(!clip.Value.Overlaps(Rect.MinMaxRect(bounds.min.x,bounds.min.z,bounds.max.x,bounds.max.z))) continue;
                    }
                    var mesh=f.sharedMesh;
                    var v=mesh.vertices.Select(f.transform.TransformPoint).ToArray();
                    var materials=renderer.sharedMaterials;
                    for(int slot=0;slot<mesh.subMeshCount;slot++)
                    {
                        var path=AssetDatabase.GetAssetPath(materials[slot]);
                        int id=path.EndsWith("/BedrockThinSoil.mat",StringComparison.Ordinal) ? 100 :
                            (Path.GetFileName(path).StartsWith("028_",StringComparison.Ordinal) ||
                             Path.GetFileName(path).StartsWith("029_",StringComparison.Ordinal)) ? 28 : 0;
                        var t=mesh.GetTriangles(slot);
                        for(int i=0;i<t.Length;i+=3)
                        {
                            var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                            var min=Vector3.Min(a,Vector3.Min(b,c));var max=Vector3.Max(a,Vector3.Max(b,c));
                            if(clip.HasValue && !clip.Value.Overlaps(Rect.MinMaxRect(min.x,min.z,max.x,max.z))) continue;
                            var face=new Face(a,b,c,id); faces.Add(face);
                            var lo=Key(min.x,min.z);var hi=Key(max.x,max.z);
                            for(int z=lo.y;z<=hi.y;z++) for(int x=lo.x;x<=hi.x;x++)
                            { var k=new Vector2Int(x,z);if(!bins.TryGetValue(k,out var list)) bins.Add(k,list=new List<Face>());list.Add(face); }
                        }
                    }
                }
                if(faces.Count==0) throw new InvalidOperationException("Sector terrain is empty.");
            }
            internal bool Sample(Vector2 p,out float y,out Vector3 normal)
            {
                y=0;normal=Vector3.up;
                if(!bins.TryGetValue(Key(p.x,p.y),out var list)) return false;
                foreach(var f in list)
                {
                    var u=f.b-f.a;var v=f.c-f.a;float d=u.x*v.z-u.z*v.x;
                    if(Mathf.Abs(d)<.00001f) continue;
                    float x=p.x-f.a.x,z=p.y-f.a.z;
                    float b=(x*v.z-z*v.x)/d,c=(u.x*z-u.z*x)/d;
                    if(b<-.00001f || c<-.00001f || b+c>1.00001f) continue;
                    y=f.a.y+b*u.y+c*v.y;normal=Vector3.Cross(u,v).normalized;
                    return f.id!=28; // No vegetation roots on exposed stone.
                }
                return false;
            }
        }
        private sealed class Protection
        {
            private readonly Transform airfield; private readonly Rect field;
            private readonly List<Rect> excluded=new List<Rect>();
            internal Protection(GameObject[] roots):this(roots,Area) {}
            internal Protection(GameObject[] roots,Rect area)
            {
                airfield=roots.Single(r=>r.name=="Mission01 / Airfield").transform.GetChild(0);
                field=new GroundPads(roots).AirfieldLocalBounds;
                foreach(var root in roots.Where(r=>r.name.Contains("CL06") || r.name.Contains("massif extension") ||
                    r.name.Contains("ENV04") || r.name.Contains("Objectives")))
                    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
                    {
                        var b=renderer.bounds;
                        var rect=Rect.MinMaxRect(b.min.x-10,b.min.z-10,b.max.x+10,b.max.z+10);
                        if(area.Overlaps(rect)) excluded.Add(rect);
                    }
            }
            internal bool Excluded(Vector2 p)
            {
                var q=airfield.InverseTransformPoint(new Vector3(p.x,0,p.y));
                return (q.x>=field.xMin-30 && q.x<=field.xMax+30 && q.z>=field.yMin-100 && q.z<=field.yMax+100) ||
                    excluded.Any(r=>r.Contains(p));
            }
        }
        private sealed class Buffer
        {
            internal readonly Vector3 origin; internal readonly bool bed;
            private readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            private readonly SortedDictionary<int,List<int>> sub=new SortedDictionary<int,List<int>>();
            internal Buffer(Vector3 origin,bool bed) { this.origin=origin;this.bed=bed; }
            internal void Add(Vector3 a,Vector3 b,Vector3 c,int id)
            {
                var normal=Vector3.Cross(b-a,c-a).normalized;
                if(!sub.TryGetValue(id,out var indices)) sub.Add(id,indices=new List<int>());
                indices.Add(v.Count);indices.Add(v.Count+1);indices.Add(v.Count+2);
                v.Add(a-origin);v.Add(b-origin);v.Add(c-origin);n.Add(normal);n.Add(normal);n.Add(normal);
            }
            internal (Mesh mesh,int[] ids) Build(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(v);mesh.SetNormals(n);mesh.subMeshCount=sub.Count;
                int i=0;foreach(var list in sub.Values) mesh.SetTriangles(list,i++,false);
                mesh.RecalculateBounds();return (mesh,sub.Keys.ToArray());
            }
        }
    }
}
