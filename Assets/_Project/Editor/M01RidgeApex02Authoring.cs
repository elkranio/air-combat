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
    // Art trial: replace the old crown, not add another solid inside it.
    public static class M01RidgeApex02Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Ridge = "M01 / RIDGE_LAYOUT_CORRECT02";
        const string OldMass = "M01 / RIDGE_APEX_MASS01";
        const string Name = "M01 / RIDGE_APEX02A";
        const string Marker = "Previous massif was active";
        const string Art = Base + "Art/Environment/M01RidgeApex02A";
        const string MeshPath = Art + "/Apex02A.asset";
        const string Export = "Resources/Blender/M01_RIDGE_APEX02A";
        const string ShapePath = "Tools/Geometry/M01Apex02/shape.json";
        const string BArt = Base + "Art/Environment/M01RidgeApex02B";
        const string BMeshPath = BArt + "/Apex02B.asset";
        const string BExport = "Resources/Blender/M01_RIDGE_APEX02B";
        const string BShapePath = "Tools/Geometry/M01Apex02B/shape.json";
        const string BMenu = "Air Combat/Authoring/Missions/M01 RIDGE_APEX02B/";
        const string AtlasPath = "Resources/Blender/M01_RIDGE_APEX01/Layout_11_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_APEX02A/";
        const float FlightY = 78f;

        [Serializable] sealed class Point { public float x,z,fade,height; }
        [Serializable] sealed class Shape { public Point[] points; public int[] triangles,rim; }
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version=1; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene scene;
            public GameObject ridge, oldMass, newMass, left, right;
            public TacticalMapView view;
            public M01ChunkLayoutCorrect02Review review;
            public Material[] atlas;
            public MissionGroundSurface ground;
            public Transform player;
            public Rect bounds;
            public string mapPath,guid;
            public int count;
        }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("RIDGE_APEX02A: "+msg);}
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static Context Open()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode; finish imports/compilation");
            var s=SceneManager.GetActiveScene();Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved M01MountainAuthoringSandbox");
            var roots=s.GetRootGameObjects();var ridge=roots.SingleOrDefault(r=>r.name==Ridge);var old=roots.SingleOrDefault(r=>r.name==OldMass);var mass=roots.SingleOrDefault(r=>r.name==Name);
            Need(ridge&&ridge.activeInHierarchy&&ridge.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"missing current ridge");
            var left=ridge.transform.Find("Layout_10");var right=ridge.transform.Find("Layout_11");
            Need(left&&right&&left.localToWorldMatrix.Equals(Matrix4x4.identity)&&right.localToWorldMatrix.Equals(Matrix4x4.identity),"expected identity Layout_10/11");
            Need(ridge.GetComponentsInChildren<RadarTerrainObstacle>(true).Length==15,"expected fifteen known ridge obstacles");
            bool on=mass&&mass.activeSelf;
            Need(left.gameObject.activeSelf==!on&&right.gameObject.activeSelf==!on&&(!on||!old||!old.activeSelf),"unexpected partial crown switch");
            if(mass)
            {
                var path=AssetDatabase.GetAssetPath(mass.GetComponent<MeshFilter>().sharedMesh);
                Need(path==MeshPath||path==BMeshPath,"unexpected APEX02 mesh");
            }
            int expected=on?14:15+(old&&old.activeSelf?1:0);
            var obstacles=Active<RadarTerrainObstacle>(s);
            Need(obstacles.Length==expected&&obstacles.Count(o=>o.transform.IsChildOf(ridge.transform))==(on?13:15),"unexpected active obstacle hierarchy; inspect before modifying");
            var review=ridge.GetComponent<M01ChunkLayoutCorrect02Review>();Need(review&&review.enabled,"missing existing review");
            var atlas=Enumerable.Range(0,3).Select(i=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+"ABC"[i]+".mat")).ToArray();Need(atlas.All(m=>m),"missing approved ridge atlas");
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(s.path);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&!string.IsNullOrEmpty(guid)&&map.SourceSceneGuid==guid&&map.ObstacleCount==expected&&map.HasBakedTerrainSection&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"missing/stale isolated map");
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            var ground=Active<MissionGroundSurface>(s).Single();Need(player&&ground&&ground.Data&&ground.Data.IsValid,"missing player/F ground");
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"unexpected operation bounds");
            return new Context{scene=s,ridge=ridge,oldMass=old,newMass=mass,left=left.gameObject,right=right.gameObject,view=view,review=review,atlas=atlas,ground=ground,player=player,bounds=bounds,mapPath=mapPath,guid=guid,count=expected};
        }
        static float Ground(Context c,float x,float z)
        {
            Need(c.ground.Data.TrySample(new Vector3(x,0,z),out float h,out _,out _),"F ground sample missing at "+x+","+z);
            Need(h<70,"unexpected high F ground");return h;
        }
        static Mesh Build(Context c,out Data d,bool branching=false)
        {
            var shape=JsonUtility.FromJson<Shape>(File.ReadAllText(branching?BShapePath:ShapePath));
            Need(shape!=null&&shape.points!=null&&shape.points.Length>(branching?100:200)&&shape.triangles!=null&&shape.triangles.Length%3==0&&shape.rim!=null&&shape.rim.Length>20,"invalid authored shape");
            var atlas=JsonUtility.FromJson<Data>(File.ReadAllText(AtlasPath));
            Need(atlas!=null&&atlas.faces!=null&&atlas.cornerUV!=null&&atlas.cornerUV.Length==atlas.faces.Length*3,"invalid accepted atlas source");
            var pools=Enumerable.Range(0,3).Select(label=>Enumerable.Range(0,atlas.faces.Length).Where(i=>atlas.faces[i].label==label).ToArray()).ToArray();Need(pools.All(p=>p.Length>0),"atlas label missing");
            int n=shape.points.Length,r=shape.rim.Length;
            var verts=new List<Vector3>(n+r+1);float minGround=float.PositiveInfinity;
            foreach(var p in shape.points)
            {
                Need(p.x>=380&&p.x<=930&&p.z>=730&&p.z<=1330&&p.fade>=0&&p.fade<=1&&p.height<=181,"shape outside APEX02 envelope");
                float g=Ground(c,p.x,p.z);minGround=Mathf.Min(minGround,g);verts.Add(new Vector3(p.x,Mathf.Lerp(g-12,p.height,p.fade),p.z));
            }
            float bottom=minGround-40;var center=Vector3.zero;
            for(int i=0;i<r;i++)
            {
                int k=shape.rim[i];Need(k>=0&&k<n&&shape.points[k].fade<.00001f,"invalid buried rim");
                var p=verts[k];center+=p;verts.Add(new Vector3(p.x,bottom,p.z));var q=verts[shape.rim[(i+1)%r]];
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(XZ(p),XZ(q))/3f));
                for(int j=0;j<=steps;j++){var a=Vector3.Lerp(p,q,j/(float)steps);Need(a.y<Ground(c,a.x,a.z)-2,"exposed rim at "+a);}
            }
            center/=r;center.y=bottom;verts.Add(center);
            var faces=new List<Face>();var uvs=new List<Vector2>();
            void Add(int a,int b,int e,int label)
            {
                Need(a>=0&&a<verts.Count&&b>=0&&b<verts.Count&&e>=0&&e<verts.Count,"bad triangle index");
                var normal=Vector3.Cross(verts[b]-verts[a],verts[e]-verts[a]);Need(normal.sqrMagnitude>1e-8f,"degenerate triangle");
                int i=faces.Count;faces.Add(new Face{a=a,b=b,c=e,slot=0,parent=i,label=label});
                var pool=pools[label];int uv=pool[(int)(unchecked((uint)i*2654435761u+167u)%(uint)pool.Length)]*3;
                uvs.Add(atlas.cornerUV[uv]);uvs.Add(atlas.cornerUV[uv+1]);uvs.Add(atlas.cornerUV[uv+2]);
            }
            for(int i=0;i<shape.triangles.Length;i+=3)
            {
                int a=shape.triangles[i],b=shape.triangles[i+1],e=shape.triangles[i+2];
                var p=(verts[a]+verts[b]+verts[e])/3;
                var normal=Vector3.Cross(verts[b]-verts[a],verts[e]-verts[a]).normalized;Need(normal.y>0,"top must remain oriented height field");
                // Irregular snow line on exposed upper ridges; no uniform cap.
                float snow=153+5*Mathf.Sin(p.x*.035f+p.z*.016f)+3*Mathf.Cos(p.z*.043f);
                int label=p.y>snow&&normal.y>.18f?2:p.y>60||(p.y>39&&normal.y<.56f)?1:0;Add(a,b,e,label);
            }
            for(int i=0;i<r;i++){int j=(i+1)%r,a=shape.rim[i],b=shape.rim[j];Add(a,b,n+j,0);Add(a,n+j,n+i,0);Add(n+i,n+j,n+r,0);}
            d=new Data{vertices=verts.ToArray(),faces=faces.ToArray(),cornerUV=uvs.ToArray(),rim=Enumerable.Range(n,r).ToArray()};
            var flat=new Vector3[faces.Count*3];var indices=new int[flat.Length];
            for(int i=0;i<faces.Count;i++){var f=faces[i];flat[i*3]=verts[f.a];flat[i*3+1]=verts[f.b];flat[i*3+2]=verts[f.c];}
            for(int i=0;i<indices.Length;i++)indices[i]=i;
            var m=new Mesh{name=branching?"Apex02B_Massif":"Apex02A_Massif"};m.vertices=flat;m.uv=d.cornerUV;m.triangles=indices;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            Debug.Log($"RIDGE_APEX02{(branching?"B":"A")}: {faces.Count} triangles; maximum Y{m.bounds.max.y:F1}; base Y{bottom:F1}.");return m;
        }
        static Vector2[] Section(Context c,int count)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.scene,FlightY,out var edges,out var fill,out int n)&&n==count&&edges.Length>0&&fill.Length>0&&fill.Length%3==0,"Y78 union bake failed for "+count+" solids");return fill;
        }
        static float Cross(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 d)
        {float u=Cross(a,b,p),v=Cross(b,d,p),w=Cross(d,a,p);return (u>=-.001f&&v>=-.001f&&w>=-.001f)||(u<=.001f&&v<=.001f&&w<=.001f);}
        sealed class Grid
        {
            const float Step=20f;readonly Rect b;readonly int nx,nz;
            public readonly bool[] raw;
            public Grid(Rect bounds,Vector2[] fill)
            {
                b=bounds;nx=Mathf.FloorToInt(b.width/Step);nz=Mathf.FloorToInt(b.height/Step);raw=new bool[nx*nz];
                for(int i=0;i<fill.Length;i+=3)
                {
                    var a=fill[i];var c=fill[i+1];var d=fill[i+2];if(Mathf.Abs(Cross(a,c,d))<1e-5f)continue;
                    int x0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1),x1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.x,c.x,d.x)-b.xMin)/Step),0,nx-1);
                    int z0=Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1),z1=Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.y,c.y,d.y)-b.yMin)/Step),0,nz-1);
                    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)if(Inside(Point(z*nx+x),a,c,d))raw[z*nx+x]=true;
                }
            }
            public Vector2 Point(int k)=>new Vector2(b.xMin+(k%nx+.5f)*Step,b.yMin+(k/nx+.5f)*Step);
            public int Index(Vector2 p){if(!b.Contains(p))return -1;int x=Mathf.FloorToInt((p.x-b.xMin)/Step),z=Mathf.FloorToInt((p.y-b.yMin)/Step);return x>=0&&x<nx&&z>=0&&z<nz?z*nx+x:-1;}
            public bool[] Flood(Vector2 start,SurfaceToAirLauncher[] threats,int buffer)
            {
                var blocked=(bool[])raw.Clone();
                if(buffer>0)for(int k=0;k<raw.Length;k++)if(raw[k]){int x=k%nx,z=k/nx;for(int dz=-buffer;dz<=buffer;dz++)for(int dx=-buffer;dx<=buffer;dx++)if(x+dx>=0&&x+dx<nx&&z+dz>=0&&z+dz<nz)blocked[(z+dz)*nx+x+dx]=true;}
                if(threats.Length>0)for(int k=0;k<blocked.Length;k++)if(!blocked[k]){var p=Point(k);foreach(var t in threats){float r=t.RadarThreatRadius+Step*.71f;if((p-XZ(t.transform.position)).sqrMagnitude<r*r){blocked[k]=true;break;}}}
                var seen=new bool[raw.Length];var q=new Queue<int>();int seed=Index(start);Need(seed>=0&&!blocked[seed],"runway blocked in route check");seen[seed]=true;q.Enqueue(seed);
                void Visit(int k){if(!blocked[k]&&!seen[k]){seen[k]=true;q.Enqueue(k);}}
                while(q.Count>0){int k=q.Dequeue(),x=k%nx,z=k/nx;if(x>0)Visit(k-1);if(x<nx-1)Visit(k+1);if(z>0)Visit(k-nx);if(z<nz-1)Visit(k+nx);}return seen;
            }
            public bool Reaches(bool[] seen,Vector2 p){int i=Index(p);return i>=0&&seen[i];}
        }
        static bool InFill(Vector2 p,Vector2[] fill)
        {for(int i=0;i<fill.Length;i+=3)if(Mathf.Abs(Cross(fill[i],fill[i+1],fill[i+2]))>1e-5f&&Inside(p,fill[i],fill[i+1],fill[i+2]))return true;return false;}
        internal static void ValidateApex03Routes(Scene scene,TacticalMapView view,Transform player,Rect bounds,Vector2[] before,Vector2[] after)
        {
            Check(new Context{scene=scene,view=view,player=player,bounds=bounds},before,after,false,"RIDGE_APEX03");
        }
        static void Check(Context c,Vector2[] before,Vector2[] after,bool on,string label="RIDGE_APEX02A")
        {
            var a=new Grid(c.bounds,before);var b=new Grid(c.bounds,after);int changed=0;
            for(int i=0;i<a.raw.Length;i++)if(a.raw[i]!=b.raw[i]){changed++;var p=a.Point(i);Need(p.x>=350&&p.x<=950&&p.y>=710&&p.y<=1350,"section changed outside crown: "+p);}
            if(on)Need(changed>0,"replacement has no sampled section delta");
            foreach(float x in new[]{-265f,1429f})for(int k=-1;k<=1;k++)Need(InFill(new Vector2(x+k*8,c.bounds.yMin),after),"southern crossing opened");
            foreach(var p in new[]{new Vector2(600,-900),new Vector2(700,-450),new Vector2(650,0),new Vector2(670,500),new Vector2(640,1500),new Vector2(640,2100)})Need(!InFill(p,after),"valley/north passage blocked near "+p);
            // No temporarily invisible old walls: radar and flight use the same active meshes.
            var so=new SerializedObject(c.view);var recon=so.FindProperty("recon");var optional=so.FindProperty("optionalTarget").objectReferenceValue as Transform;
            Need(recon.arraySize==3&&optional,"unexpected map target bindings");
            var threats=Active<SurfaceToAirLauncher>(c.scene);Need(threats.Length==6&&threats.All(t=>t.RadarThreatRadius>0),"expected six actual SAMs");
            var start=XZ(c.player.position);var free=b.Flood(start,Array.Empty<SurfaceToAirLauncher>(),1);var safe=b.Flood(start,threats,1);var unbuffered=b.Flood(start,Array.Empty<SurfaceToAirLauncher>(),0);
            for(int i=0;i<recon.arraySize;i++){var t=recon.GetArrayElementAtIndex(i).objectReferenceValue as Transform;Need(t&&b.Reaches(free,XZ(t.position))&&b.Reaches(safe,XZ(t.position)),"Watcher route lost: "+i);}
            Need(b.Reaches(free,XZ(optional.position)),"optional target inaccessible");
            Need(!b.Reaches(unbuffered,new Vector2(650,0)),"ridge gap into valley");
            if(on)
            {
                // Local Y78 overlap between new massif and the two retained legs.
                foreach(var p in new[]{new Vector2(475,830),new Vector2(480,860),new Vector2(790,890),new Vector2(800,920),new Vector2(640,1240)})Need(InFill(p,after),"open crown attachment near "+p);
            }
            Debug.Log($"{label}: {changed} changed crown grid samples; both southern crossings, clear north and valley; Watchers reachable outside six SAMs, optional reachable. Sampled checks only.");
        }
        static void ApplyCamera(Context c)
        {
            var follow=Active<ArcadeCameraFollow>(c.scene).Single();var cam=follow.GetComponent<Camera>();Need(cam&&cam.orthographic,"expected orthographic flight camera");
            var so=new SerializedObject(follow);float pitch=so.FindProperty("pitch").floatValue,yaw=so.FindProperty("yaw").floatValue;
            var aircraft=so.FindProperty("aircraft").objectReferenceValue as Transform;if(!aircraft)aircraft=c.player;
            float old=cam.transform.position.y-aircraft.position.y;
            float lift=Mathf.Max(0,280f-old);var forward=Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
            Need(forward.y<-.5f,"unexpected camera pitch");cam.transform.position-=forward*(lift/-forward.y);
            float far=cam.farClipPlane;cam.farClipPlane=Mathf.Max(far,1600f);
            EditorUtility.SetDirty(cam);EditorUtility.SetDirty(cam.transform);
            Debug.Log($"RIDGE_APEX02A camera: initial relative height {old:F1} -> {cam.transform.position.y-aircraft.position.y:F1}, far {far:F1} -> {cam.farClipPlane:F1}, near {cam.nearClipPlane:F3}, orthographic size {cam.orthographicSize:F1}; fixed pitch/yaw and lead unchanged.");
        }
        static void ConfigureReview(Context c,bool on)
        {
            var list=c.ridge.GetComponentsInChildren<MeshRenderer>(false).ToList();if(c.oldMass&&c.oldMass.activeSelf)list.Add(c.oldMass.GetComponent<MeshRenderer>());if(on)list.Add(c.newMass.GetComponent<MeshRenderer>());
            c.review.Configure(list.ToArray(),c.atlas);c.review.SetLayoutLabel(on?(AssetDatabase.GetAssetPath(c.newMass.GetComponent<MeshFilter>().sharedMesh)==BMeshPath?"M01 / RIDGE_APEX02B (14 solids)":"M01 / RIDGE_APEX02A (14 solids)"):c.oldMass&&c.oldMass.activeSelf?"M01 / RIDGE_APEX_MASS01 (16 solids)":"");EditorUtility.SetDirty(c.review);
        }
        static void Switch(Context c,bool on)
        {
            c.left.SetActive(!on);c.right.SetActive(!on);if(c.oldMass)c.oldMass.SetActive(!on&&c.newMass.transform.Find(Marker)!=null);
            c.newMass.SetActive(on);ConfigureReview(c,on);
        }
        static int Expected(Context c,bool on)=>on?14:15+(c.oldMass&&c.newMass.transform.Find(Marker)!=null?1:0);
        static void SaveAndBake(Context c,int count)
        {
            EditorSceneManager.MarkSceneDirty(c.scene);Need(EditorSceneManager.SaveScene(c.scene),"scene save failed");
            MissionAutoMap.Refresh(c.view,true);var map=c.view.GeographyData;
            Need(map&&map.SourceSceneGuid==c.guid&&map.ObstacleCount==count&&map.HasBakedTerrainSection&&AssetDatabase.GetAssetPath(map)==c.mapPath,"isolated map rebake failed");
            if(c.scene.isDirty){Need(EditorSceneManager.SaveScene(c.scene),"map binding save failed");MissionAutoMap.Refresh(c.view,true);}
        }
        static string Backup(Context c,out byte[] scene,out byte[] map)
        {
            scene=File.ReadAllBytes(ScenePath);map=File.ReadAllBytes(c.mapPath);string folder="Library/TridentElite/RidgeApex02A/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(folder,"OriginalMap.asset"),map);return folder;
        }
        static void Restore(Context c,byte[] scene,byte[] map)
        {File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(c.mapPath,map);AssetDatabase.ImportAsset(c.mapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);}
        [MenuItem(Menu+"Install")]
        public static void Install()
        {
            var c=Open();if(c.newMass){Select(true);return;}
            Need(!AssetDatabase.IsValidFolder(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(Export),"partial outputs exist; inspect before retry");
            var before=Section(c,c.count);var backup=Backup(c,out var scene,out var map);Mesh mesh=null;bool folder=false,exportCreated=false;
            try
            {
                mesh=Build(c,out var data);c.newMass=new GameObject(Name);c.newMass.SetActive(false);
                if(c.oldMass&&c.oldMass.activeSelf)new GameObject(Marker).transform.SetParent(c.newMass.transform,false);
                var mf=c.newMass.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=c.newMass.AddComponent<MeshRenderer>();mr.sharedMaterial=c.atlas[2];mr.receiveShadows=true;
                c.newMass.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,c.newMass.transform).Validate("Apex02A closed exterior");
                Switch(c,true);Check(c,before,Section(c,14),true);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex02A")),"could not create art folder");folder=true;
                AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);Directory.CreateDirectory(Export);exportCreated=true;File.WriteAllText(Export+"/Apex02A_mesh.json",JsonUtility.ToJson(data));
                ApplyCamera(c);SaveAndBake(c,14);Selection.activeGameObject=c.newMass;
                Debug.Log("RIDGE_APEX02A INSTALLED: one new crown replaces Layout_10/11 + optional MASS01; other 13 meshes retained. Backup: "+backup);
            }
            catch
            {
                Restore(c,scene,map);if(folder)AssetDatabase.DeleteAsset(Art);if(exportCreated&&Directory.Exists(Export))Directory.Delete(Export,true);
                if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;
            }
        }
        [MenuItem(Menu+"Original crown")] public static void Original()=>Select(false);
        [MenuItem(Menu+"New massif")] public static void NewMassif()=>Select(true);
        public static void Select(bool on)
        {
            var c=Open();Need(c.newMass,"install APEX02A first");if(c.newMass.activeSelf==on){Debug.Log("RIDGE_APEX02A already "+(on?"ON":"OFF"));return;}
            var before=Section(c,c.count);var backup=Backup(c,out var scene,out var map);
            try{Switch(c,on);int count=Expected(c,on);Check(c,before,Section(c,count),on);SaveAndBake(c,count);Selection.activeGameObject=on?c.newMass:c.left;Debug.Log("RIDGE_APEX02A switched. Backup: "+backup);}
            catch{Restore(c,scene,map);throw;}
        }
        // A/B comparison uses the same scene object, obstacle, atlas and camera.
        // Never overwrite the original A asset. Both variants are authored independently.
        [MenuItem(BMenu+"Install branching massif")]
        public static void InstallB()
        {
            var c=Open();Need(c.newMass&&c.newMass.activeSelf,"show installed APEX02A first (New massif)");
            var mf=c.newMass.GetComponent<MeshFilter>();
            if(AssetDatabase.LoadAssetAtPath<Mesh>(BMeshPath)){SelectB(true);return;}
            Need(AssetDatabase.GetAssetPath(mf.sharedMesh)==MeshPath,"expected active A mesh");
            Need(!AssetDatabase.IsValidFolder(BArt)&&!File.Exists(BArt+".meta")&&!Directory.Exists(BExport),"partial B outputs exist; inspect before retry");
            var before=Section(c,14);var backup=Backup(c,out var scene,out var map);Mesh mesh=null;bool folder=false,exportCreated=false;
            try
            {
                mesh=Build(c,out var data,true);mf.sharedMesh=mesh;
                new Wall02MeshSculpt(mf,c.newMass.transform).Validate("Apex02B closed exterior");
                Check(c,before,Section(c,14),true);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex02B")),"could not create B art folder");folder=true;
                AssetDatabase.CreateAsset(mesh,BMeshPath);AssetDatabase.SaveAssetIfDirty(mesh);
                Directory.CreateDirectory(BExport);exportCreated=true;File.WriteAllText(BExport+"/Apex02B_mesh.json",JsonUtility.ToJson(data));
                ConfigureReview(c,true);SaveAndBake(c,14);Selection.activeGameObject=c.newMass;
                Debug.Log("RIDGE_APEX02B INSTALLED: explicit two-branch ridge topology. A, other 13 meshes and camera unchanged. Backup: "+backup);
            }
            catch
            {
                Restore(c,scene,map);if(folder)AssetDatabase.DeleteAsset(BArt);if(exportCreated&&Directory.Exists(BExport))Directory.Delete(BExport,true);
                if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;
            }
        }
        [MenuItem(BMenu+"Compare A")] public static void CompareA()=>SelectB(false);
        [MenuItem(BMenu+"Compare B")] public static void CompareB()=>SelectB(true);
        static void SelectB(bool branching)
        {
            var c=Open();Need(c.newMass&&c.newMass.activeSelf,"show installed APEX02 massif first");
            var mf=c.newMass.GetComponent<MeshFilter>();var target=AssetDatabase.LoadAssetAtPath<Mesh>(branching?BMeshPath:MeshPath);
            Need(target,"variant not installed");if(mf.sharedMesh==target){Debug.Log("APEX02 variant already active");return;}
            var before=Section(c,14);var backup=Backup(c,out var scene,out var map);
            try
            {
                mf.sharedMesh=target;new Wall02MeshSculpt(mf,c.newMass.transform).Validate("Apex02 variant closed exterior");
                Check(c,before,Section(c,14),true);ConfigureReview(c,true);SaveAndBake(c,14);Selection.activeGameObject=c.newMass;
                Debug.Log("APEX02 variant "+(branching?"B":"A")+" selected. Backup: "+backup);
            }
            catch{Restore(c,scene,map);throw;}
        }
        [MenuItem(Menu+"Camera clearance only")] public static void FixCamera()
        {
            var c=Open();var backup=Backup(c,out var scene,out var map);
            try{ApplyCamera(c);EditorSceneManager.MarkSceneDirty(c.scene);Need(EditorSceneManager.SaveScene(c.scene),"camera save failed");Debug.Log("APEX02A camera-only scene backup: "+backup);}
            catch{Restore(c,scene,map);throw;}
        }
        [MenuItem(Menu+"Capture massif")] public static void Capture()
        {
            ArtCapture.CapturePoint(600,1100,1f,1600,900,130f);
            ArtCapture.CapturePoint(700,980,1f,1600,900,130f);
            ArtCapture.CaptureOverview(360,710,950,1360,1600,1200);
        }
    }
}
