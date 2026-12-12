using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Layout-only derived art. The original source/native meshes remain untouched.
    public static class Mission01MountainLayoutCorrect02Authoring
    {
        const string Base = "Assets/_Project/";
        const string Workbench = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string OldRoot = "M01 / Custom mountain chunks";
        const string NewRoot = "M01 / RIDGE_LAYOUT_CORRECT02";
        const string Art = Base + "Art/Environment/M01RidgeLayoutCorrect02";
        const string Exports = "Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/";
        const float FlightY = 78f, SourceMin = -1810f, SourceMax = 2960f;
        static readonly string[] OldNames = {
            "CHUNK02 / stepped alpine relief", "CHUNK04 / southern continuation",
            "CHUNK05 / southern extension", "CHUNK06 / southern extension",
            "CHUNK07 / northern extension", "CHUNK08 / northern extension",
            "CHUNK09 / northern extension", "CHUNK10 / northern extension", "CHUNK11 / northern extension",
            "CHUNK12 / northern extension", "CHUNK13 / northern extension", "CHUNK14 / northern extension",
            "CHUNK15 / northern extension", "CHUNK16 / northern extension", "CHUNK17 / northern extension"
        };
        // South -> north in source coordinates, not creation order.
        static readonly int[] Order = {3,2,1,0,4,5,6,7,8,9,10,11,12,13,14};
        static readonly int[] SourceAxis = {
            -158,-155,-154,-154,-155,-155,-152,-149,-147,-145,-150,-156,-160,-165,-170,-174,-177,-180,-186,-191,
            -188,-183,-174,-166,-159,-151,-141,-135,-130,-138,-141,-136,-131,-127,-133,-138,-145,-154,-155,-139,
            -105,-60,-50,-45,-45,-44,-51,-66,-81,-98,-114,-113,-104,-94,-90,-82,-68,-57,-46,-31,
            -22,-16,-9,0,6,5,-5,-10,-9,7,16,23,35,58,75,82,85,88,87,77,
            61,45,32,16,-1,-15,-28,-45,-68,-87,-97,-104,-112,-118,-128,-142,-154,-162,-164,-165,
            -165,-164,-162,-151,-131,-112,-93,-77,-59,-44,-29,-12,6,17,21,31,44,53,59,72,
            91,104,112,121,126,123,113,102,97,90,77,52,27,3,-10,-25,-40,-53,-69,-81,
            -85,-78,-68,-61,-52,-48,-45,-56,-66,-74,-82,-93,-104,-107,-104,-100,-100,-94,-78,-54,
            -38,-29,-16,-1,12,25,41,57,71,76,76,77,84,97,106,112,121,133,141,147,
            151,158,159,155,144,131,120,113
        };
        // Actual historical station route. Omit the two stations immediately next to the
        // crown to make a rounded, non-folding turn instead of a needle-shaped hairpin.
        static readonly Vector2[] Stations = {
            new Vector2(-275,-1620), new Vector2(-263,-1360), new Vector2(-260,-1110),
            new Vector2(-223,-890), new Vector2(-150,-720), new Vector2(-57,-540),
            new Vector2(26,-350), new Vector2(157,-130), new Vector2(280,70),
            new Vector2(344,315), new Vector2(475,640), new Vector2(480,845),
            new Vector2(640,1240), new Vector2(810,840), new Vector2(915,610),
            new Vector2(1000,335), new Vector2(1080,115), new Vector2(1165,-180),
            new Vector2(1240,-430), new Vector2(1240,-610), new Vector2(1360,-790),
            new Vector2(1420,-1040), new Vector2(1430,-1345), new Vector2(1425,-1620)
        };
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        struct Sample { public Vector2 p,t; public float s,k,limit; }
        struct Threat { public Vector2 p; public float r; public string name; }
        static void Need(bool b, string msg) { if (!b) throw new InvalidOperationException("RIDGE_LAYOUT_CORRECT02: " + msg); }
        static Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);
        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        static string Hash(string p) { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(p))).Replace("-",""); }
        static string MeshPath(int i)
        {
            string n = i == 0 ? "02G3" : (i+3).ToString("00");
            string folder = i==0 ? "M01MountainChunk02G3" : i==1 ? "M01MountainChunk04" : i<=3 ? "M01MountainSouth" : i<=5 ? "M01MountainNorth" : "M01MountainNorthComplete";
            return Base+"Art/Environment/"+folder+"/Chunk"+n+".asset";
        }
        static string SourcePath(int i)
        {
            string n = i==0 ? "02g3" : (i+3).ToString("00");
            string folder = i==0 ? "M01_MOUNTAIN_CHUNK02G3" : i==1 ? "M01_MOUNTAIN_CHUNK04" : i<=3 ? "M01_MOUNTAIN_CHUNK05_06" : i<=5 ? "M01_MOUNTAIN_CHUNK07_08" : "M01_RIDGE_NORTH_COMPLETE";
            return "Resources/Blender/"+folder+"/chunk"+n+"_mesh.json";
        }
        static string DerivedName(int i) => "Layout_"+(i==0?"02G3":(i+3).ToString("00"));
        static float Axis(float z)
        {
            float f=Mathf.Clamp((z+1750f)/25f,0f,SourceAxis.Length-1f);
            int i=Mathf.Min(Mathf.FloorToInt(f),SourceAxis.Length-2);
            return Mathf.Lerp(SourceAxis[i],SourceAxis[i+1],f-i);
        }
        sealed class Route
        {
            readonly Sample[] samples;
            public float Length => samples[samples.Length-1].s;
            public Route()
            {
                var list=new List<Sample>();var tangents=new Vector2[Stations.Length];
                for(int i=0;i<Stations.Length;i++)
                {
                    var a=i==0?Vector2.zero:(Stations[i]-Stations[i-1]).normalized;
                    var b=i==Stations.Length-1?Vector2.zero:(Stations[i+1]-Stations[i]).normalized;
                    tangents[i]=(a+b).normalized;
                }
                tangents[12]=Vector2.right*1.28f;
                float arc=0;
                for(int i=0;i<Stations.Length-1;i++)
                {
                    var a=Stations[i];var b=Stations[i+1];float length=Vector2.Distance(a,b);
                    var u=tangents[i]*length;var v=tangents[i+1]*length;
                    const int steps=64;
                    for(int j=0;j<=steps;j++)
                    {
                        if(i>0&&j==0)continue;
                        float t=j/(float)steps,t2=t*t,t3=t2*t;
                        var p=(2*t3-3*t2+1)*a+(t3-2*t2+t)*u+(-2*t3+3*t2)*b+(t3-t2)*v;
                        var d=(6*t2-6*t)*a+(3*t2-4*t+1)*u+(-6*t2+6*t)*b+(3*t2-2*t)*v;
                        var dd=(12*t-6)*a+(6*t-4)*u+(-12*t+6)*b+(6*t-2)*v;
                        Need(d.sqrMagnitude>1,"degenerate route tangent");
                        if(list.Count>0)arc+=Vector2.Distance(list[list.Count-1].p,p);
                        list.Add(new Sample{p=p,t=d.normalized,s=arc,k=Mathf.Abs(Cross(d,dd))/Mathf.Pow(d.magnitude,3)});
                    }
                }
                samples=list.ToArray();
                // Bound lateral displacement before tight turns, not source core width.
                // Compression is monotonic (never clamp vertices onto one another).
                for(int i=0;i<samples.Length;i++)
                {
                    float k=samples[i].k;
                    for(int j=i-1;j>=0&&samples[i].s-samples[j].s<=80;j--)k=Mathf.Max(k,samples[j].k);
                    for(int j=i+1;j<samples.Length&&samples[j].s-samples[i].s<=80;j++)k=Mathf.Max(k,samples[j].k);
                    samples[i].limit=Mathf.Min(2000f,.68f/Mathf.Max(k,0.00001f));
                }
                Need(Length>6000&&Length<6400,"unexpected target arc length: "+Length);
            }
            public Sample At(float s)
            {
                s=Mathf.Clamp(s,0,Length);int lo=0,hi=samples.Length-1;
                while(hi-lo>1){int m=(hi+lo)/2;if(samples[m].s<=s)lo=m;else hi=m;}
                float a=Mathf.InverseLerp(samples[lo].s,samples[hi].s,s);
                return new Sample{p=Vector2.Lerp(samples[lo].p,samples[hi].p,a),t=Vector2.Lerp(samples[lo].t,samples[hi].t,a).normalized,limit=Mathf.Lerp(samples[lo].limit,samples[hi].limit,a),s=s};
            }
            public Vector2 Map(Vector3 p)
            {
                float arc=(p.z-SourceMin)/(SourceMax-SourceMin)*Length;
                // Source endpoints are min/max of actual vertex exports; permit only
                // sub-unit float noise outside these limits (no longitudinal clamp folds).
                Need(arc>=-1f&&arc<=Length+1f,"source vertex outside known chain: "+p);
                var q=At(arc);float x=p.x-Axis(p.z),l=q.limit;
                float offset=x/Mathf.Sqrt(1f+x*x/(l*l));
                return q.p+new Vector2(q.t.y,-q.t.x)*offset;
            }
        }
        static Data ReadAndMatch(Mesh mesh,int i,string path=null)
        {
            path=path??SourcePath(i);
            var d=JsonUtility.FromJson<Data>(File.ReadAllText(path));
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.rim!=null&&d.rim.Length>20&&d.cornerUV?.Length==d.faces.Length*3,"invalid export: "+path);
            Need(mesh&&mesh.isReadable&&mesh.vertexCount==d.faces.Length*3&&mesh.uv.SequenceEqual(d.cornerUV),"native/JSON mismatch: "+OldNames[i]);
            var vertices=mesh.vertices;var slots=Enumerable.Range(0,mesh.subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int f=0;f<d.faces.Length;f++)
            {
                var face=d.faces[f];int[] ids={face.a,face.b,face.c};
                Need(face.slot>=0&&face.slot<slots.Length&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad face: "+OldNames[i]);
                for(int j=0;j<3;j++){int k=f*3+j;Need(vertices[k].Equals(d.vertices[ids[j]]),"native positions differ: "+OldNames[i]);slots[face.slot].Add(k);}
            }
            for(int k=0;k<slots.Length;k++)Need(mesh.GetTriangles(k).SequenceEqual(slots[k]),"native indices differ: "+OldNames[i]);
            return d;
        }
        static Mesh Derive(Mesh source,Data data,Route route,Func<Vector3,float> ground,int i)
        {
            var v=data.vertices;
            for(int k=0;k<v.Length;k++)
            {
                var p=v[k];var q=route.Map(p);var dst=new Vector3(q.x,p.y,q.y);
                float h0=ground(p),h1=ground(dst);
                Need(h0<70&&h1<70,"F ground too close to cruise height at "+dst);
                // Keep cruise-plane and every vertex above it at the original height.
                // The buried skirt follows the real destination F height, plus 5u margin.
                float w=Mathf.Clamp01((FlightY-p.y)/(FlightY-h0));
                dst.y+=(h1-h0-5f)*w;v[k]=dst;
            }
            for(int j=0;j<data.rim.Length;j++)
            {
                int k=data.rim[j],l=data.rim[(j+1)%data.rim.Length];
                Need(k>=0&&l>=0&&k<v.Length&&l<v.Length,"invalid rim index");
                var a=v[k];var b=v[l];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(XZ(a),XZ(b))/3f));
                for(int t=0;t<=steps;t++){var p=Vector3.Lerp(a,b,t/(float)steps);Need(p.y<ground(p)-2f,"unburied rim: "+OldNames[i]+" / "+p);}
            }
            var flat=new Vector3[data.faces.Length*3];
            for(int f=0;f<data.faces.Length;f++)
            {
                var face=data.faces[f];int j=3*f;flat[j]=v[face.a];flat[j+1]=v[face.b];flat[j+2]=v[face.c];
                Need(Vector3.Cross(flat[j+1]-flat[j],flat[j+2]-flat[j]).sqrMagnitude>1e-8f,"collapsed triangle: "+OldNames[i]+" / "+f);
            }
            var m=UnityEngine.Object.Instantiate(source);m.name=DerivedName(i);m.vertices=flat;
            m.RecalculateNormals();if(source.tangents.Length==source.vertexCount)m.RecalculateTangents();m.RecalculateBounds();
            Need(m.uv.SequenceEqual(source.uv)&&m.subMeshCount==source.subMeshCount,"derived UV/slot mismatch");
            for(int j=0;j<m.subMeshCount;j++)Need(m.GetTriangles(j).SequenceEqual(source.GetTriangles(j)),"derived index mismatch");
            return m;
        }
        static bool InTriangle(Vector2 p,Vector2 a,Vector2 b,Vector2 c)
        {
            if(Mathf.Abs(Cross(b-a,c-a))<.0001f)return false;
            float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
            return (u>=-.05f&&v>=-.05f&&w>=-.05f)||(u<=.05f&&v<=.05f&&w<=.05f);
        }
        static bool InFill(Vector2 p,Vector2[] fill)
        {for(int i=0;i<fill.Length;i+=3)if(InTriangle(p,fill[i],fill[i+1],fill[i+2]))return true;return false;}
        static Vector2[] Section(Scene s,int count)
        {
            bool ok=TerrainSectionUnion.TryBakeForAuthoring(s,FlightY,out var edges,out var fill,out int n);
            Need(ok&&n==count&&edges.Length>0&&fill.Length>0&&fill.Length%3==0,$"section failed: ok={ok}, active={n}, edges={edges.Length}, fill={fill.Length}");return fill;
        }
        // Authoring-only conservative 20u grid. Triangle rasterization + one-cell terrain
        // buffer; four-neighbour reachability is stronger than a handful of point probes,
        // but is not a continuous swept-aircraft/turn-radius proof.
        sealed class Grid
        {
            const float Step=20f;readonly Rect b;readonly int nx,nz;readonly bool[] rock;
            public Grid(Rect bounds,Vector2[] fill,bool bufferTerrain=true)
            {
                b=bounds;nx=Mathf.FloorToInt(b.width/Step);nz=Mathf.FloorToInt(b.height/Step);rock=new bool[nx*nz];
                var raw=new bool[rock.Length];
                for(int i=0;i<fill.Length;i+=3)
                {
                    var a=fill[i];var c=fill[i+1];var d=fill[i+2];
                    int x0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1),x1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1);
                    int z0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1),z1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)if(InTriangle(Point(x,z),a,c,d))raw[z*nx+x]=true;
                }
                if(!bufferTerrain){rock=raw;return;}
                for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)if(raw[z*nx+x])
                    for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)if(x+dx>=0&&x+dx<nx&&z+dz>=0&&z+dz<nz)rock[(z+dz)*nx+x+dx]=true;
            }
            Vector2 Point(int x,int z)=>new Vector2(b.xMin+(x+.5f)*Step,b.yMin+(z+.5f)*Step);
            public int Index(Vector2 p)
            {
                if(!b.Contains(p))return -1;
                int x=Mathf.FloorToInt((p.x-b.xMin)/Step),z=Mathf.FloorToInt((p.y-b.yMin)/Step);
                return x>=0&&x<nx&&z>=0&&z<nz?z*nx+x:-1;
            }
            public bool[] Flood(Vector2 start,Threat[] threats)
            {
                var blocked=(bool[])rock.Clone();
                if(threats.Length>0)for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
                {
                    var p=Point(x,z);foreach(var t in threats)if((p-t.p).sqrMagnitude<(t.r+Step*.71f)*(t.r+Step*.71f)){blocked[z*nx+x]=true;break;}
                }
                var seen=new bool[rock.Length];var q=new Queue<int>();int seed=Index(start);
                if(seed<0||blocked[seed])return seen;seen[seed]=true;q.Enqueue(seed);
                void Visit(int k){if(!blocked[k]&&!seen[k]){seen[k]=true;q.Enqueue(k);}}
                while(q.Count>0){int k=q.Dequeue(),x=k%nx,z=k/nx;if(x>0)Visit(k-1);if(x<nx-1)Visit(k+1);if(z>0)Visit(k-nx);if(z<nz-1)Visit(k+nx);}
                return seen;
            }
            public bool Reaches(bool[] seen,Vector2 p){int i=Index(p);return i>=0&&seen[i];}
        }
        internal static void VerifyRetainedRoute(Scene scene, Rect bounds, Vector2[] fill, TacticalMapView view)
        {
            CheckAccess(scene, bounds, fill, view, true);
        }

        static void CheckLayout(Scene s,Route route,Rect bounds,Vector2[] fill,TacticalMapView view,bool sharpenApex=false)
        {
            int probes=0;
            for(float a=0;a<=route.Length;a+=8f)
            {
                var q=route.At(a);if(q.p.y<bounds.yMin-45f)continue;
                var n=new Vector2(q.t.y,-q.t.x);
                for(int k=-1;k<=1;k++){var p=q.p+n*(k*6f);if(sharpenApex)p=SharpenApex(p);Need(InFill(p,fill),"unblocked ridge core near "+p);probes++;}
            }
            CheckAccess(s,bounds,fill,view,false);
            Debug.Log($"RIDGE_LAYOUT_CORRECT02: {probes} historical ridge core probes passed.");
        }

        static void CheckAccess(Scene s,Rect bounds,Vector2[] fill,TacticalMapView view,bool checkUnbufferedValley)
        {
            // Explicit southern crossings and north passage; no artificial north wall.
            foreach(float x in new[]{-265f,1429f})for(int k=-1;k<=1;k++)
                Need(InFill(new Vector2(x+k*8f,bounds.yMin),fill),"southern crossing open near X="+x);
            foreach(var p in new[]{new Vector2(600,-900),new Vector2(700,-450),new Vector2(650,0),new Vector2(670,500),new Vector2(640,1500),new Vector2(640,2100)})
                Need(!InFill(p,fill),"valley/north passage blocked: "+p);
            var so=new SerializedObject(view);
            var player=so.FindProperty("player").objectReferenceValue as Transform;
            var recon=so.FindProperty("recon");var optional=so.FindProperty("optionalTarget").objectReferenceValue as Transform;
            Need(player&&recon.arraySize==3&&optional,"unexpected M01 map actor bindings");
            var targets=Enumerable.Range(0,recon.arraySize).Select(i=>recon.GetArrayElementAtIndex(i).objectReferenceValue as Transform).ToArray();
            Need(targets.All(t=>t),"missing recon target");
            var threats=Active<SurfaceToAirLauncher>(s).Select(t=>new Threat{p=XZ(t.transform.position),r=t.RadarThreatRadius,name=t.name}).ToArray();
            Need(threats.Length==6&&threats.All(t=>t.r>0),"expected six actual SAMs");
            var grid=new Grid(bounds,fill);var start=XZ(player.position);
            var free=grid.Flood(start,Array.Empty<Threat>());var safe=grid.Flood(start,threats);
            foreach(var t in targets){var p=XZ(t.position);Need(grid.Reaches(free,p),"no terrain-clear route from runway to "+t.name+" "+p);Need(grid.Reaches(safe,p),"no sampled SAM-clear route to "+t.name+" "+p);}
            Need(grid.Reaches(free,XZ(optional.position)),"optional target inaccessible through terrain");
            Need(!grid.Reaches(free,new Vector2(650,0)),"interior valley has an unintended access gap");
            if(checkUnbufferedValley)
            {
                var raw=new Grid(bounds,fill,false);
                Need(!raw.Reaches(raw.Flood(start,Array.Empty<Threat>()),new Vector2(650,0)),"unbuffered valley accessible through a ridge gap");
            }
            Debug.Log($"M01 route: both south crossings, open north, isolated valley; 20u grid reaches all actual Watchers outside all six SAM circles and optional target terrain-only. Return is the reverse connected route; flight/turn tests still required. Player {start}; SAMs "+string.Join("; ",threats.Select(t=>$"{t.name} {t.p} R{t.r}")));
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 RIDGE_LAYOUT_CORRECT02 - Install")]
        public static void Install()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode and wait for compilation/imports");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open one clean saved M01MountainAuthoringSandbox scene");
            var roots=s.GetRootGameObjects();var old=roots.SingleOrDefault(r=>r.name==OldRoot);var installed=roots.SingleOrDefault(r=>r.name==NewRoot);
            Need(old&&old.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"original root missing or transformed");
            if(installed&&installed.activeInHierarchy&&!old.activeInHierarchy){Debug.Log("RIDGE_LAYOUT_CORRECT02 already installed; inspect Tab map and fly.");return;}
            Need(old.activeInHierarchy&&!installed&&!Directory.Exists(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(Exports),"partial or non-baseline layout found; no changes made");
            var src=OldNames.Select(n=>old.transform.Cast<Transform>().SingleOrDefault(t=>t.name==n)).ToArray();
            Need(src.All(t=>t&&t.gameObject.activeInHierarchy&&t.localToWorldMatrix.Equals(Matrix4x4.identity)),"expected all fifteen original chunks with identity transforms; no changes made");
            var active=Active<RadarTerrainObstacle>(s);Need(active.Length==15&&src.All(t=>active.Any(o=>o.transform==t)),"expected original fifteen active terrain obstacles");
            var meshes=src.Select(t=>t.GetComponent<MeshFilter>().sharedMesh).ToArray();
            for(int i=0;i<15;i++)Need(AssetDatabase.GetAssetPath(meshes[i])==MeshPath(i),"unexpected source asset: "+OldNames[i]);
            var paths=Enumerable.Range(0,15).SelectMany(i=>new[]{MeshPath(i),SourcePath(i)}).ToArray();var hashes=paths.Select(Hash).ToArray();
            var data=Enumerable.Range(0,15).Select(i=>ReadAndMatch(meshes[i],i)).ToArray();
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(Workbench);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==15&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated original map");
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"operation bounds changed");
            var bank=Active<MissionGroundSurface>(s).Single().Data;Need(bank&&bank.IsValid,"missing valid F ground");
            float Ground(Vector3 p){Need(bank.TrySample(p,out float h,out _,out _),"F sample missing at "+p);return h;}
            var mats=Enumerable.Range(0,3).Select(i=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+"ABC"[i]+".mat")).ToArray();Need(mats.All(m=>m),"missing E atlas materials");
            var route=new Route();var derived=new Mesh[15];var renderers=new MeshRenderer[15];
            var sceneBytes=File.ReadAllBytes(Workbench);var mapBytes=File.ReadAllBytes(mapPath);
            string backup="Library/TridentElite/RidgeLayoutCorrect02_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),sceneBytes);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),mapBytes);
            bool saved=false,folder=false,exportFolder=false,mapTouched=false;GameObject parent=null;
            try
            {
                // Build and validate every closed solid before replacing the active layout.
                parent=new GameObject(NewRoot);parent.SetActive(false);
                foreach(int i in Order)
                {
                    var mesh=derived[i]=Derive(meshes[i],data[i],route,Ground,i);
                    var go=new GameObject(DerivedName(i));go.transform.SetParent(parent.transform,false);
                    var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=renderers[i]=go.AddComponent<MeshRenderer>();mr.sharedMaterials=src[i].GetComponent<MeshRenderer>().sharedMaterials;mr.receiveShadows=true;
                    go.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,go.transform).Validate(go.name+" closed exterior");
                }
                old.SetActive(false);parent.SetActive(true);
                var fill=Section(s,15);CheckLayout(s,route,bounds,fill,view);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeLayoutCorrect02")),"cannot create derived art folder");folder=true;
                Directory.CreateDirectory(Exports);exportFolder=true;
                for(int i=0;i<15;i++)
                {
                    AssetDatabase.CreateAsset(derived[i],Art+"/"+DerivedName(i)+".asset");AssetDatabase.SaveAssetIfDirty(derived[i]);
                    File.WriteAllText(Exports+DerivedName(i)+"_mesh.json",JsonUtility.ToJson(data[i]));
                }
                parent.AddComponent<M01ChunkLayoutCorrect02Review>().Configure(renderers,mats);
                EditorSceneManager.MarkSceneDirty(s);mapTouched=true;MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.ObstacleCount==15&&view.GeographyData.HasBakedTerrainSection&&AssetDatabase.GetAssetPath(view.GeographyData)==mapPath,"isolated map rebake failed");
                Need(paths.Select(Hash).SequenceEqual(hashes),"original assets/exports changed");
                Need(EditorSceneManager.SaveScene(s),"save failed");saved=true;Selection.activeGameObject=parent;
                Debug.Log($"RIDGE_LAYOUT_CORRECT02 INSTALLED: 15 derived chunks; source meshes/exports unchanged; target arc {route.Length:F0}u; backup {backup}. Review Tab map before judging art.");
            }
            catch(Exception original)
            {
                if(!saved)try
                {
                    // Restore the exact on-disk input, including a partial map bake, then
                    // reopen instead of leaving a dirty or missing-mesh scene active.
                    if(parent)UnityEngine.Object.DestroyImmediate(parent);
                    if(old)old.SetActive(true);
                    if(mapTouched){File.WriteAllBytes(mapPath,mapBytes);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}
                    if(!File.ReadAllBytes(Workbench).SequenceEqual(sceneBytes))File.WriteAllBytes(Workbench,sceneBytes);
                    EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);
                    if(folder)Need(AssetDatabase.DeleteAsset(Art),"could not remove derived assets");
                    if(exportFolder)Directory.Delete(Exports,true);
                    foreach(var mesh in derived)if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);
                }
                catch(Exception rollback){throw new InvalidOperationException("Layout failed: "+original+"\nRollback failed: "+rollback+"\nBackup: "+backup,original);}
                throw;
            }
        }
        // A local, strictly monotone XZ warp. X stays fixed; the shoulders move south,
        // while the centre of the crown and all geometry below Z900 stay in place.
        static Vector2 SharpenApex(Vector2 p)
        {
            float t=Mathf.Clamp01((p.y-900f)/300f);
            float d=p.x-640f;
            float soft=Mathf.Sqrt(d*d+144f)-12f;
            float drop=Mathf.Min(d<0?115f:135f,soft*(d<0?1.05f:1.30f));
            return new Vector2(p.x,p.y-t*t*(3f-2f*t)*drop);
        }
        const string ApexArt=Base+"Art/Environment/M01RidgeApex01";
        const string ApexExports="Resources/Blender/M01_RIDGE_APEX01/";
        static string ApexPath(int i)=>ApexArt+"/"+DerivedName(i)+".asset";
        static bool ApexAffected(int i)=>i>=6&&i<=9; // Layout_09 through Layout_12
        static Mesh DeriveApex(Mesh source,Data data,Func<Vector3,float> ground,int i)
        {
            var v=data.vertices;int moved=0;
            for(int j=0;j<v.Length;j++)
            {
                var p=v[j];var q=SharpenApex(XZ(p));
                if(q.Equals(XZ(p)))continue;
                moved++;
                var dst=new Vector3(q.x,p.y,q.y);
                float h0=ground(p),h1=ground(dst);
                Need(h0<70&&h1<70,"apex F ground too close to Y78: "+dst);
                // Blend the extra burial margin with movement to avoid a skirt discontinuity.
                float w=Mathf.Clamp01((FlightY-p.y)/(FlightY-h0));
                dst.y+=(h1-h0-4f*Mathf.Clamp01(Mathf.Abs(q.y-p.z)/12f))*w;
                v[j]=dst;
            }
            Need(moved>0,"no affected vertices in "+DerivedName(i));
            for(int j=0;j<data.rim.Length;j++)
            {
                int k=data.rim[j],l=data.rim[(j+1)%data.rim.Length];
                Need(k>=0&&l>=0&&k<v.Length&&l<v.Length,"invalid apex rim index");
                var a=v[k];var b=v[l];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(XZ(a),XZ(b))/3f));
                for(int t=0;t<=steps;t++){var p=Vector3.Lerp(a,b,t/(float)steps);Need(p.y<ground(p)-2f,"apex rim not buried: "+DerivedName(i)+" / "+p);}
            }
            var original=source.vertices;var flat=new Vector3[data.faces.Length*3];
            var normals=source.normals;Need(normals.Length==flat.Length,"expected flat source normals");
            for(int f=0;f<data.faces.Length;f++)
            {
                var face=data.faces[f];int j=3*f;flat[j]=v[face.a];flat[j+1]=v[face.b];flat[j+2]=v[face.c];
                if(flat[j].Equals(original[j])&&flat[j+1].Equals(original[j+1])&&flat[j+2].Equals(original[j+2]))continue;
                var n=Vector3.Cross(flat[j+1]-flat[j],flat[j+2]-flat[j]);
                Need(n.sqrMagnitude>1e-8f,"collapsed apex triangle: "+DerivedName(i)+" / "+f);
                normals[j]=normals[j+1]=normals[j+2]=n.normalized;
            }
            var m=UnityEngine.Object.Instantiate(source);m.name=DerivedName(i)+"_Apex01";m.vertices=flat;m.normals=normals;
            if(source.tangents.Length==source.vertexCount)m.RecalculateTangents();m.RecalculateBounds();
            Need(m.uv.SequenceEqual(source.uv)&&m.subMeshCount==source.subMeshCount,"apex UV/slot mismatch");
            for(int j=0;j<m.subMeshCount;j++)Need(m.GetTriangles(j).SequenceEqual(source.GetTriangles(j)),"apex index mismatch");
            Debug.Log("RIDGE_APEX01: "+DerivedName(i)+" moved "+moved+" unique vertices.");return m;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 RIDGE_APEX01 - Sharpen installed route")]
        public static void InstallApex()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode and wait for compilation/imports");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==Workbench,"open one clean saved M01MountainAuthoringSandbox scene");
            var roots=s.GetRootGameObjects();var old=roots.SingleOrDefault(r=>r.name==OldRoot);var parent=roots.SingleOrDefault(r=>r.name==NewRoot);
            Need(old&&!old.activeInHierarchy&&parent&&parent.activeInHierarchy&&parent.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"install CORRECT02 first; expected original root inactive");
            var review=parent.GetComponent<M01ChunkLayoutCorrect02Review>();Need(review&&review.enabled,"missing CORRECT02 review controller");
            var children=Enumerable.Range(0,15).Select(i=>parent.transform.Cast<Transform>().SingleOrDefault(t=>t.name==DerivedName(i))).ToArray();
            Need(children.All(t=>t&&t.gameObject.activeInHierarchy&&t.localToWorldMatrix.Equals(Matrix4x4.identity)),"unexpected CORRECT02 hierarchy");
            var active=Active<RadarTerrainObstacle>(s);Need(active.Length==15&&children.All(t=>active.Any(o=>o.transform==t)),"expected 15 CORRECT02 obstacles");
            var filters=children.Select(t=>t.GetComponent<MeshFilter>()).ToArray();Need(filters.All(f=>f&&f.sharedMesh),"missing CORRECT02 mesh filter");
            var paths=filters.Select(f=>AssetDatabase.GetAssetPath(f.sharedMesh)).ToArray();
            if(Enumerable.Range(0,15).All(i=>paths[i]==(ApexAffected(i)?ApexPath(i):Art+"/"+DerivedName(i)+".asset")))
            {Debug.Log("RIDGE_APEX01 already installed; review Tab and flight.");return;}
            Need(Enumerable.Range(0,15).All(i=>paths[i]==Art+"/"+DerivedName(i)+".asset")&&!Directory.Exists(ApexArt)&&!File.Exists(ApexArt+".meta")&&!Directory.Exists(ApexExports),"partial or non-CORRECT02 input; no changes made");
            var data=Enumerable.Range(0,15).Select(i=>ReadAndMatch(filters[i].sharedMesh,i,Exports+DerivedName(i)+"_mesh.json")).ToArray();
            for(int i=0;i<15;i++)Need(data[i].vertices.Any(p=>!SharpenApex(XZ(p)).Equals(XZ(p)))==ApexAffected(i),"unexpected apex support: "+DerivedName(i));
            var protectedPaths=paths.Concat(Enumerable.Range(0,15).Select(i=>Exports+DerivedName(i)+"_mesh.json")).ToArray();var hashes=protectedPaths.Select(Hash).ToArray();
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(Workbench);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&map.ObstacleCount==15&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"invalid isolated CORRECT02 map");
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"operation bounds changed");
            var bank=Active<MissionGroundSurface>(s).Single().Data;Need(bank&&bank.IsValid,"missing valid F ground");
            float Ground(Vector3 p){Need(bank.TrySample(p,out float h,out _,out _),"F sample missing at "+p);return h;}
            var route=new Route();var derived=new Mesh[15];
            var sceneBytes=File.ReadAllBytes(Workbench);var mapBytes=File.ReadAllBytes(mapPath);
            string backup="Library/TridentElite/RidgeApex01_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),sceneBytes);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),mapBytes);
            bool saved=false,folder=false,exportFolder=false,mapTouched=false;
            try
            {
                for(int i=0;i<15;i++)if(ApexAffected(i))
                {
                    var mesh=derived[i]=DeriveApex(filters[i].sharedMesh,data[i],Ground,i);
                    filters[i].sharedMesh=mesh;
                    new Wall02MeshSculpt(filters[i],filters[i].transform).Validate(DerivedName(i)+" apex closed exterior");
                }
                CheckLayout(s,route,bounds,Section(s,15),view,true);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex01")),"cannot create apex art folder");folder=true;
                Directory.CreateDirectory(ApexExports);exportFolder=true;
                for(int i=0;i<15;i++)if(ApexAffected(i))
                {
                    AssetDatabase.CreateAsset(derived[i],ApexPath(i));AssetDatabase.SaveAssetIfDirty(derived[i]);
                    File.WriteAllText(ApexExports+DerivedName(i)+"_mesh.json",JsonUtility.ToJson(data[i]));
                }
                Need(Enumerable.Range(0,15).All(i=>AssetDatabase.GetAssetPath(filters[i].sharedMesh)==(ApexAffected(i)?ApexPath(i):paths[i])),"unexpected mesh reference change");
                EditorSceneManager.MarkSceneDirty(s);mapTouched=true;MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.ObstacleCount==15&&view.GeographyData.HasBakedTerrainSection&&AssetDatabase.GetAssetPath(view.GeographyData)==mapPath,"isolated apex map rebake failed");
                Need(protectedPaths.Select(Hash).SequenceEqual(hashes),"CORRECT02 source assets/exports changed");
                review.MarkApexReview();EditorUtility.SetDirty(review);EditorSceneManager.MarkSceneDirty(s);
                Need(EditorSceneManager.SaveScene(s),"apex save failed");saved=true;Selection.activeGameObject=parent;
                Debug.Log("RIDGE_APEX01 INSTALLED: Layout_09–12 derived; other eleven mesh bindings unchanged. Backup: "+backup);
            }
            catch(Exception original)
            {
                if(!saved)try
                {
                    if(mapTouched){File.WriteAllBytes(mapPath,mapBytes);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}
                    if(!File.ReadAllBytes(Workbench).SequenceEqual(sceneBytes))File.WriteAllBytes(Workbench,sceneBytes);
                    EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);
                    if(folder)Need(AssetDatabase.DeleteAsset(ApexArt),"could not remove apex assets");
                    if(exportFolder)Directory.Delete(ApexExports,true);
                    foreach(var mesh in derived)if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);
                }
                catch(Exception rollback){throw new InvalidOperationException("Apex failed: "+original+"\nRollback failed: "+rollback+"\nBackup: "+backup,original);}
                throw;
            }
        }
    }
}
