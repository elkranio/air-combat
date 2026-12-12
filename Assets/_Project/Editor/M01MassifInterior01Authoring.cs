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
    // Additive art-first study. No source ridge, external route, collider proxy,
    // locked asset or campaign edit. The new closed meshes are real obstacles.
    public static class M01MassifInterior01Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Art = Base + "Art/Environment/M01MassifInterior01";
        const string Parent = "M01 / MASSIF_INTERIOR01";
        const string Menu = "Air Combat/Authoring/Missions/M01 MASSIF_INTERIOR01/";
        const float Y = 78.001f;
        const int Columns = 13;
        static readonly string[] Names = { "Interior_West", "Interior_East" };
        [Serializable] sealed class Face { public int a,b,c,label; }
        [Serializable] sealed class Export { public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; }
        struct Row { public float z, west, east, westRoot, eastRoot, westH, eastH, guide; }
        struct Tri { public Vector3 a,b,c; public float lo,hi; }
        sealed class Context
        {
            public Scene Scene; public TacticalMapView Map; public BakedGroundSurface Ground;
            public Rect Bounds; public RadarTerrainObstacle[] Rocks; public Material Mat;
        }
        static void Need(bool ok,string message)
        { if (!ok) throw new InvalidOperationException("MASSIF_INTERIOR01: "+message); }
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        static Context Open(int count)
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&
                PrefabStageUtility.GetCurrentPrefabStage()==null&&SceneManager.sceneCount==1&&s.path==ScenePath&&s.isLoaded&&!s.isDirty,
                "open the clean saved mountain sandbox in Edit Mode");
            var rocks=Active<RadarTerrainObstacle>(s);
            Need(rocks.Length==count,"unexpected number of active rock solids: "+rocks.Length);
            var map=Active<TacticalMapView>(s).Single();
            Need(map.GeographyData&&AssetDatabase.GetAssetPath(map.GeographyData)==MapPath&&
                map.GeographyData.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&map.GeographyData.ObstacleCount==count&&
                map.GeographyData.HasBakedTerrainSection,"expected isolated saved sandbox map");
            var ground=Active<MissionGroundSurface>(s).Single().Data;
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_C.mat");
            Need(ground&&ground.IsValid&&mat,"missing F ground or existing Faces_C material");
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            Need(bounds==Rect.MinMaxRect(-1100,-1400,2200,2550),"operation bounds changed");
            return new Context{Scene=s,Map=map,Ground=ground,Bounds=bounds,Rocks=rocks,Mat=mat};
        }
        static List<Tri> Read(Context c,bool east)
        {
            var result=new List<Tri>();
            foreach(var rock in c.Rocks)
            {
                if(!rock.name.StartsWith("Layout_",StringComparison.Ordinal)) continue;
                string suffix=rock.name.Substring(7);
                bool isEast=int.TryParse(suffix,out int id)&&id>=12&&id<=17;
                if(isEast!=east) continue;
                var f=rock.GetComponent<MeshFilter>();
                Need(f&&f.sharedMesh&&f.sharedMesh.isReadable,"missing source mesh "+rock.name);
                var v=f.sharedMesh.vertices; var m=f.transform.localToWorldMatrix;
                for(int i=0;i<v.Length;i++) v[i]=m.MultiplyPoint3x4(v[i]);
                var t=f.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=v[t[i]];var b=v[t[i+1]];var d=v[t[i+2]];
                    result.Add(new Tri{a=a,b=b,c=d,lo=Mathf.Min(a.z,b.z,d.z),hi=Mathf.Max(a.z,b.z,d.z)});
                }
            }
            Need(result.Count>1000,"could not resolve "+(east?"east":"west")+" ridge chain");
            return result;
        }
        static bool Inner(List<Tri> ts,float z,bool east,out float x)
        {
            x=east?float.PositiveInfinity:float.NegativeInfinity;
            var cuts=new Vector3[3]; bool found=false;
            foreach(var t in ts)
            {
                if(z<t.lo||z>t.hi)continue;
                int n=0;
                void Cut(Vector3 a,Vector3 b)
                {
                    if((a.y>Y)==(b.y>Y))return;
                    cuts[n++]=Vector3.LerpUnclamped(a,b,(Y-a.y)/(b.y-a.y));
                }
                Cut(t.a,t.b);Cut(t.b,t.c);Cut(t.c,t.a);
                if(n!=2)continue;
                var p=cuts[0];var q=cuts[1];
                if(z<Mathf.Min(p.z,q.z)||z>Mathf.Max(p.z,q.z)||Mathf.Abs(p.z-q.z)<1e-6f)continue;
                float at=Mathf.LerpUnclamped(p.x,q.x,(z-p.z)/(q.z-p.z));
                x=east?Mathf.Min(x,at):Mathf.Max(x,at);found=true;
            }
            return found;
        }
        static float Top(List<Tri> ts,float x,float z)
        {
            float y=float.NegativeInfinity;
            foreach(var t in ts)
            {
                if(z<t.lo||z>t.hi)continue;
                var b=t.b-t.a;var d=t.c-t.a;
                float det=b.x*d.z-b.z*d.x;
                if(Mathf.Abs(det)<1e-6f)continue;
                float dx=x-t.a.x,dz=z-t.a.z;
                float u=(dx*d.z-dz*d.x)/det,v=(b.x*dz-b.z*dx)/det;
                if(u>=-1e-5f&&v>=-1e-5f&&u+v<=1.00001f)y=Mathf.Max(y,t.a.y+u*b.y+v*d.y);
            }
            return y;
        }
        static float Guide(float z)
        {
            // Preserve the existing isolated-valley validation probes in this
            // art-first atom. This is NOT a claimed playable interior route.
            if(z<-900)return 600;
            if(z<-450)return Mathf.Lerp(600,700,(z+900)/450);
            if(z<0)return Mathf.Lerp(700,650,(z+450)/450);
            if(z<500)return Mathf.Lerp(650,670,z/500);
            return 670;
        }
        static bool Root(List<Tri> ts,float edge,float z,bool east,out float x,out float h)
        {
            x=edge;h=float.NegativeInfinity;
            float sign=east?1:-1;
            for(int i=0;i<8;i++)
            {
                float p=edge+sign*(18+8*i),y=Top(ts,p,z);
                if(y>96){x=p;h=Mathf.Min(115,y-9);return true;}
            }
            return false;
        }
        static List<Row> Rows(Context c)
        {
            var west=Read(c,false);var east=Read(c,true);var rows=new List<Row>();
            // Fixed Z rows plus nonperiodic stagger, no dependence on editor RNG.
            for(int k=0;k<=66;k++)
            {
                float z=-1500+k*34.7f+(k==0||k==66?0:4*Mathf.Sin(k*1.73f));
                if(!Inner(west,z,false,out float w)||!Inner(east,z,true,out float e)||e-w<100||
                    !Root(west,w,z,false,out float wr,out float wh)||!Root(east,e,z,true,out float er,out float eh))
                {
                    if(z>450&&rows.Count>45)break;
                    throw new InvalidOperationException("MASSIF_INTERIOR01: no continuous measured inner section at Z="+z);
                }
                rows.Add(new Row{z=z,west=w,east=e,westRoot=wr,eastRoot=er,westH=wh,eastH=eh,guide=Guide(z)});
            }
            Need(rows.Count>45,"insufficient inner section coverage");
            Debug.Log($"MASSIF_INTERIOR01 measured {rows.Count} cross-sections Z {rows[0].z:F1}..{rows[rows.Count-1].z:F1}; inner gaps {rows.Min(r=>r.east-r.west):F1}..{rows.Max(r=>r.east-r.west):F1}u");
            return rows;
        }
        static float Ground(Context c,float x,float z)
        {
            Need(c.Ground.TrySample(new Vector3(x,0,z),out float h,out _,out _)&&!float.IsNaN(h)&&!float.IsInfinity(h),"missing F ground sample");
            return h;
        }
        static float Smooth(float x) {x=Mathf.Clamp01(x);return x*x*(3-2*x);}
        static float Peak(float z,float center,float width) { float t=(z-center)/width; return Mathf.Exp(-t*t); }
        static float Envelope(float z,bool east)
        {
            // Distinct, broad secondary masses with calm saddles. No mirrored
            // motif, no random triangle noise or equal repeated peak spacing.
            return east? 98+41*Peak(z,-1190,185)+25*Peak(z,-690,135)+36*Peak(z,-205,235)+29*Peak(z,330,160)-13*Peak(z,-920,80)
                       : 96+35*Peak(z,-1370,180)+37*Peak(z,-845,210)+23*Peak(z,-350,110)+40*Peak(z,135,205)-13*Peak(z,-590,100);
        }
        static float Profile(float u,float root,float peak,float ground,float z,bool east)
        {
            // Two unequal broad shoulders in cross-section; their crest and
            // diagonal ribs drift longitudinally. Lower than the outer ridges.
            float ridge=.24f+.065f*Mathf.Sin(z*.0063f+(east?1.3f:0));
            float second=.53f+.065f*Mathf.Sin(z*.0047f+(east?2.2f:1));
            float a=u<ridge?Mathf.Lerp(root,peak,Smooth(u/ridge)):
                Mathf.Lerp(peak,ground+3,Smooth((u-ridge)/(1-ridge)));
            float rib=Peak(u,second,.13f)*(8+9*Mathf.Sin(z*.009f+u*5+(east?2:0)));
            return a+rib*Smooth(u/.14f)*Smooth((1-u)/.15f);
        }
        static Mesh Build(Context c,List<Row> rows,bool east,Export atlas)
        {
            int n=rows.Count*Columns;
            var v=new Vector3[n*2];var ground=new float[n];
            float dir=east?-1:1;
            for(int k=0;k<rows.Count;k++)
            {
                var r=rows[k];float edge=east?r.east:r.west,root=east?r.eastRoot:r.westRoot;
                float rootH=east?r.eastH:r.westH;
                float gap=r.east-r.west;
                float endT=Smooth(k/5f)*Smooth((rows.Count-1-k)/5f);
                float widthFactor=.42f+.04f*Mathf.Sin(r.z*.0046f+(east?1.8f:0))+.025f*Mathf.Sin(r.z*.011f+(east?0:1.6f));
                float safe=dir*(r.guide-edge)-45;
                float extend=Mathf.Max(6,Mathf.Min(gap*widthFactor,Mathf.Max(6,safe)));
                extend*=Mathf.Lerp(.16f,1,endT);
                float end=edge+dir*extend;
                float peak=Mathf.Lerp(rootH,Envelope(r.z,east),endT);
                for(int j=0;j<Columns;j++)
                {
                    float u=j/(float)(Columns-1);
                    if(j>0&&j<Columns-1)u+=.019f*Mathf.Sin(k*1.71f+j*2.39f+(east?1.9f:0));
                    float x=Mathf.Lerp(root,end,u),z=r.z;
                    float g=Ground(c,x,z);int i=k*Columns+j;ground[i]=g;
                    float h=Profile(u,rootH,peak,g,z,east);
                    // Irregular but coherent facets; pin the buried root and toe.
                    if(j>0&&j<Columns-1)h+=4.5f*Mathf.Sin(z*.023f+u*10)*Mathf.Sin(u*Mathf.PI)*endT;
                    h=Mathf.Max(h,g+3);
                    if(j==0)Need(h<=rootH+.01f,"root would protrude through original at "+x+","+z);
                    if(Mathf.Abs(h-Y)<.035f)h+=.06f;
                    v[i]=new Vector3(x,h,z);
                    v[i+n]=new Vector3(x,-120,z);
                    Need(g>-117,"bottom not buried at "+x+","+z);
                }
            }
            var top=new List<(int a,int b,int c)>();
            void TopFace(int a,int b,int d)
            {
                float y=Vector3.Cross(v[b]-v[a],v[d]-v[a]).y;
                Need(Mathf.Abs(y)>.01f,"folded grid cell");
                top.Add(y>0?(a,b,d):(a,d,b));
            }
            for(int k=0;k<rows.Count-1;k++)for(int j=0;j<Columns-1;j++)
            {
                int a=k*Columns+j,b=a+1,d=a+Columns,e=d+1;
                if(((k+j)&1)==0){TopFace(a,b,e);TopFace(a,e,d);}else{TopFace(a,b,d);TopFace(b,e,d);}
            }
            var boundary=new Dictionary<(int,int),(int a,int b,int count)>();
            void Edge(int a,int b){var key=(Math.Min(a,b),Math.Max(a,b));if(boundary.TryGetValue(key,out var old))boundary[key]=(old.a,old.b,old.count+1);else boundary.Add(key,(a,b,1));}
            var flat=new List<Vector3>();var uv=new List<Vector2>();
            var rock=new List<int>();var grass=new List<int>();
            for(int i=0;i<atlas.faces.Length;i++)
            {
                var f=atlas.faces[i];if(f.label==1)rock.Add(i);else if(f.label==0)grass.Add(i);
            }
            Need(rock.Count>20&&grass.Count>20&&atlas.cornerUV.Length==atlas.faces.Length*3,"atlas samples missing");
            void FaceOut(int a,int b,int d,bool green)
            {
                Need(Vector3.Cross(v[b]-v[a],v[d]-v[a]).sqrMagnitude>1e-8f,"degenerate face");
                var pool=green?grass:rock;
                int f=pool[(int)((uint)(flat.Count/3*7919+(east?97:23))%(uint)pool.Count)];
                var center=(atlas.cornerUV[f*3]+atlas.cornerUV[f*3+1]+atlas.cornerUV[f*3+2])/3;
                for(int j=0;j<3;j++)uv.Add(Vector2.Lerp(center,atlas.cornerUV[3*f+j],.58f));
                flat.Add(v[a]);flat.Add(v[b]);flat.Add(v[d]);
            }
            foreach(var t in top)
            {
                Edge(t.a,t.b);Edge(t.b,t.c);Edge(t.c,t.a);
                bool green=new[]{t.a,t.b,t.c}.All(i=>v[i].y<Y-5&&v[i].y-ground[i]<22);
                FaceOut(t.a,t.b,t.c,green);FaceOut(t.a+n,t.c+n,t.b+n,true);
            }
            foreach(var b in boundary.Values)
            {
                Need(b.count==1||b.count==2,"invalid top grid adjacency");if(b.count!=1)continue;
                // Reverse top boundary direction; close to buried bottom.
                bool green=Mathf.Max(v[b.a].y,v[b.b].y)<Y-5;
                FaceOut(b.b,b.a,b.a+n,green);FaceOut(b.b,b.a+n,b.b+n,green);
            }
            var mesh=new Mesh{name=Names[east?1:0]+"_MASSIF_INTERIOR01",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(flat);mesh.SetUVs(0,uv);mesh.SetTriangles(Enumerable.Range(0,flat.Count).ToArray(),0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            Need(mesh.bounds.max.y<157,"secondary massif too high");
            return mesh;
        }
        static void Section(Context c,int count,out Vector2[] edges,out Vector2[] fill)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,78,out edges,out fill,out int actual)&&actual==count&&edges.Length>0&&fill.Length>0,"exact Y78 union failed");
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,fill,c.Map);
        }
        static void Compare(Context c,int count,Vector2[] edges,Vector2[] fill)
        {
            var data=c.Map.GeographyData;
            Need(!c.Scene.isDirty&&data&&AssetDatabase.GetAssetPath(data)==MapPath&&data.ObstacleCount==count&&data.SectionAltitude==78&&data.HasBakedTerrainSection,
                "saved map identity or altitude differs from live section");
            // MissionMapData's runtime accessors are internal to Assembly-CSharp;
            // compare the same serialized fields as EAST_RIDGE_POLISH01.
            var so=new SerializedObject(data);
            bool Same(string key,Vector2[] points)
            {
                var p=so.FindProperty(key);
                if(p==null||p.arraySize!=points.Length)return false;
                for(int i=0;i<points.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(points[i]))return false;
                return true;
            }
            Need(Same("terrainEdges",edges)&&Same("terrainFill",fill),"saved map differs from exact live section");
        }
        [MenuItem(Menu+"Install")]
        public static void Install()
        {
            var c=Open(14);M01EastRidgePolish01Authoring.VerifySaved();
            Need(!c.Scene.GetRootGameObjects().Any(r=>r.name==Parent)&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"existing or partial interior assets; inspect first");
            var atlas=JsonUtility.FromJson<Export>(File.ReadAllText("Resources/Blender/M01_EAST_RIDGE_POLISH01/Layout_12_mesh.json"));
            Need(atlas!=null&&atlas.faces!=null&&atlas.cornerUV!=null,"missing source atlas export");
            var rows=Rows(c);
            byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(MapPath);
            string backup="Library/TridentElite/MassifInterior01/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            var meshes=new Mesh[2];GameObject root=null;bool folder=false,saved=false;
            try
            {
                meshes[0]=Build(c,rows,false,atlas);meshes[1]=Build(c,rows,true,atlas);
                root=new GameObject(Parent);root.SetActive(false);
                for(int i=0;i<2;i++)
                {
                    var go=new GameObject(Names[i]);go.transform.SetParent(root.transform,false);
                    var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=meshes[i];
                    go.AddComponent<MeshRenderer>().sharedMaterial=c.Mat;
                    go.AddComponent<RadarTerrainObstacle>();
                    new Wall02MeshSculpt(mf,go.transform).Validate(go.name);
                }
                root.SetActive(true);Section(c,16,out var edges,out var fill);
                folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifInterior01"));Need(folder,"cannot create independent asset folder");
                for(int i=0;i<2;i++){AssetDatabase.CreateAsset(meshes[i],Art+"/"+Names[i]+".asset");AssetDatabase.SaveAssetIfDirty(meshes[i]);}
                EditorSceneManager.MarkSceneDirty(c.Scene);Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");
                MissionAutoMap.Refresh(c.Map,true);Compare(c,16,edges,fill);saved=true;
                Selection.activeGameObject=root;
                Debug.Log($"MASSIF_INTERIOR01 installed: {meshes.Sum(m=>m.triangles.Length/3)} new triangles, 16 solids, exact map, retained route. Backup {backup}. Art acceptance pending.");
            }
            catch
            {
                if(root)Object.DestroyImmediate(root);
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(MapPath,map);
                AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(folder)Need(AssetDatabase.DeleteAsset(Art),"rollback could not remove independent assets; backup "+backup);
                throw;
            }
            finally { if(!saved)foreach(var m in meshes)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m); }
        }
        [MenuItem(Menu+"Verify saved")]
        public static void VerifySaved()
        {
            var c=Open(16);
            var root=c.Scene.GetRootGameObjects().Single(r=>r.name==Parent);
            Need(root.transform.childCount==2,"unexpected interior children");
            foreach(string name in Names)
            {
                var f=root.transform.Find(name).GetComponent<MeshFilter>();
                Need(f&&AssetDatabase.GetAssetPath(f.sharedMesh)==Art+"/"+name+".asset","interior mesh binding changed");
                new Wall02MeshSculpt(f,f.transform).Validate(name);
            }
            Section(c,16,out var edges,out var fill);Compare(c,16,edges,fill);
            Debug.Log("MASSIF_INTERIOR01 verified: exact 16-solid section, saved map and retained routes.");
        }
    }
}
