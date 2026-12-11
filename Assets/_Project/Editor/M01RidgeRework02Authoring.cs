using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Second individual ridge derivative. Accepted A5 and Layout_09B are read-only references.
    public static partial class M01RidgeRework02Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Source = Base + "Art/Environment/M01RidgeLayoutCorrect02/Layout_08.asset";
        const string Art = Base + "Art/Environment/M01RidgeRework02";
        const string Target = Art + "/Layout_08_BrokenCrest.asset";
        const string SrcJson = "Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_08_mesh.json";
        const string OutJson = "Resources/Blender/M01_RIDGE_REWORK02/Layout_08_BrokenCrest_mesh.json";
        const string Apex = Base + "Art/Environment/M01RidgeApex04D/A5_LeftRockyShoulder.asset";
        const string ApexJson = "Resources/Blender/M01_RIDGE_APEX04/A5_LeftRockyShoulder_mesh.json";
        const string Upper = Base + "Art/Environment/M01RidgeRework01B/Layout_09_RazorRidge.asset";
        const string UpperJson = "Resources/Blender/M01_RIDGE_REWORK01/Layout_09_RazorRidge_mesh.json";
        const string LowerAsset = Base + "Art/Environment/M01RidgeLayoutCorrect02/Layout_07.asset";
        const string LowerJson = "Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_07_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_REWORK02/";
        const float Y = 78f;
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public GameObject Ridge,Study; public MeshFilter Filter,ApexFilter,Lower,UpperFilter;
            public TacticalMapView View; public MissionGroundSurface Ground; public Transform Player;
            public M01ChunkLayoutCorrect02Review Review; public Material[] Atlas; public Rect Bounds;
            public Camera Camera; public string MapPath,Guid;
        }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("RIDGE_REWORK02: "+msg);}
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static string Hash(string path){using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream));}
        static Data Read(string path)
        {
            Need(File.Exists(path),"missing export: "+path);var d=JsonUtility.FromJson<Data>(File.ReadAllText(path));
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.rim!=null&&d.cornerUV?.Length==d.faces.Length*3,"invalid export: "+path);return d;
        }
        static void Match(Mesh mesh,Data d)
        {
            Need(mesh&&mesh.isReadable&&mesh.vertexCount==d.faces.Length*3&&mesh.uv.SequenceEqual(d.cornerUV),"native/JSON mismatch");
            var vertices=mesh.vertices;var slots=Enumerable.Range(0,mesh.subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int f=0;f<d.faces.Length;f++)
            {
                var face=d.faces[f];int[] ids={face.a,face.b,face.c};
                Need(face.slot>=0&&face.slot<slots.Length&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad face "+f);
                for(int j=0;j<3;j++){int k=f*3+j;Need(Vector3.Distance(vertices[k],d.vertices[ids[j]])<.001f,"native positions differ at face "+f);slots[face.slot].Add(k);}
            }
            for(int k=0;k<slots.Length;k++)Need(mesh.GetTriangles(k).SequenceEqual(slots[k]),"native indices differ");
        }
        // Earlier Layout_08 studies are valid saved bindings, not the sculpt source for this pass.
        static string BoundJson(string path)
        {
            if(path==Source)return SrcJson;
            if(path==Target)return OutJson;
            if(path==TargetB)return OutJsonB;
            if(path==TargetC)return OutJsonC;
            if(path==Base+"Art/Environment/M01RidgeSculpt01/Layout_08_A_Ribs.asset")return "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_A_Ribs_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeSculpt01/Layout_08_B_Peaks.asset")return "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_B_Peaks_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeSculpt01/Layout_08_C_UpperShoulders.asset")return "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_C_UpperShoulders_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeSculpt02/Layout_08_D_Buttresses.asset")return "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_D_Buttresses_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeSculpt02/Layout_08_E_DeepRibs.asset")return "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_E_DeepRibs_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeSculpt02/Layout_08_F_OffsetSpines.asset")return "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_F_OffsetSpines_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeDepth01/Layout_08_SourceSnapshot.asset")return "Resources/Blender/M01_RIDGE_DEPTH01/Layout_08_SourceSnapshot_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeDepth01/Layout_08_G_InnerShoulder.asset")return "Resources/Blender/M01_RIDGE_DEPTH01/Layout_08_G_InnerShoulder_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeDepth01/Layout_08_H_DeepMass.asset")return "Resources/Blender/M01_RIDGE_DEPTH01/Layout_08_H_DeepMass_mesh.json";
            if(path==Base+"Art/Environment/M01RidgeDepth01/Layout_08_I_BackMassif.asset")return "Resources/Blender/M01_RIDGE_DEPTH01/Layout_08_I_BackMassif_mesh.json";
            return null;
        }
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved M01MountainAuthoringSandbox in idle Edit Mode");
            var roots=s.GetRootGameObjects();var ridge=roots.Single(r=>r.name=="M01 / RIDGE_LAYOUT_CORRECT02");var study=roots.Single(r=>r.name=="M01 / RIDGE_APEX03");
            var crown=study.GetComponent<MeshFilter>();Need(ridge.activeInHierarchy&&study.activeInHierarchy&&crown&&AssetDatabase.GetAssetPath(crown.sharedMesh)==Apex,"select accepted APEX04D A5 first");
            Need(!ridge.transform.Find("Layout_10").gameObject.activeSelf&&!ridge.transform.Find("Layout_11").gameObject.activeSelf,"old crown enabled");
            var filter=ridge.transform.Find("Layout_08").GetComponent<MeshFilter>();var lower=ridge.transform.Find("Layout_07").GetComponent<MeshFilter>();var upper=ridge.transform.Find("Layout_09").GetComponent<MeshFilter>();
            Need(upper&&upper.gameObject.activeInHierarchy&&upper.transform.localToWorldMatrix.Equals(Matrix4x4.identity)&&AssetDatabase.GetAssetPath(upper.sharedMesh)==Upper,"select accepted Layout_09B first");
            Need(lower&&lower.transform.localToWorldMatrix.Equals(Matrix4x4.identity)&&AssetDatabase.GetAssetPath(lower.sharedMesh)==LowerAsset,"unexpected Layout_07 reference");
            Need(filter&&lower&&filter.gameObject.activeInHierarchy&&lower.gameObject.activeInHierarchy&&filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity)&&crown.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected chunk placement");
            var path=AssetDatabase.GetAssetPath(filter.sharedMesh);var boundJson=BoundJson(path);Need(boundJson!=null,"unexpected Layout_08 mesh: "+path);
            var obstacles=Active<RadarTerrainObstacle>(s);Need(obstacles.Length==14&&obstacles.Count(o=>o.transform.IsChildOf(ridge.transform))==13&&obstacles.Any(o=>o.gameObject==study),"unexpected obstacle hierarchy");
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(s.path);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&!string.IsNullOrEmpty(guid)&&map.SourceSceneGuid==guid&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&map.ObstacleCount==14&&map.HasBakedTerrainSection&&map.SectionAltitude==Y,"missing isolated Y78 map");
            var review=ridge.GetComponent<M01ChunkLayoutCorrect02Review>();var atlas="ABC".Select(c=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+c+".mat")).ToArray();
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;var ground=Active<MissionGroundSurface>(s).Single();var cam=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            Need(review&&review.enabled&&atlas.All(m=>m)&&player&&ground.Data&&ground.Data.IsValid&&cam&&cam.orthographic,"missing review/camera/player/ground");
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"operation bounds changed");
            Match(crown.sharedMesh,Read(ApexJson));Match(upper.sharedMesh,Read(UpperJson));Match(lower.sharedMesh,Read(LowerJson));
            Match(filter.sharedMesh,Read(boundJson));
            Debug.Log("RIDGE_REWORK02: validated Layout_08 binding "+path);
            return new Context{Scene=s,Ridge=ridge,Study=study,Filter=filter,ApexFilter=crown,Lower=lower,UpperFilter=upper,View=view,Ground=ground,Player=player,Review=review,Atlas=atlas,Camera=cam,Bounds=bounds,MapPath=mapPath,Guid=guid};
        }
        static Mesh Build(Context c)
        {
            var src=AssetDatabase.LoadAssetAtPath<Mesh>(Source);var a=Read(SrcJson);var d=Read(OutJson);Match(src,a);
            Need(a.vertices.Length==1932&&d.vertices.Length==1932&&a.faces.Length==3860&&d.faces.Length==3860&&a.rim.SequenceEqual(d.rim),"unexpected source/derived topology");
            for(int i=0;i<d.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=d.vertices[i];
                int row=(i%966)/23,col=i%23;
                if(row<=5||row>=33)Need(p.Equals(q),"attachment guard moved at "+i);
                if(col<=10)Need(p.x==q.x&&p.z==q.z,"west footprint moved at "+i);
                if(i<966){var ob=a.vertices[i+966];var nb=d.vertices[i+966];Need(Vector2.Distance(XZ(p-ob),XZ(q-nb))<.001f&&q.y>nb.y,"top/bottom relation changed at "+i);}
            }
            for(int i=0;i<d.rim.Length;i++)
            {
                var p=d.vertices[d.rim[i]];var q=d.vertices[d.rim[(i+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(XZ(p),XZ(q))/3f));
                for(int j=0;j<=steps;j++){var v=Vector3.Lerp(p,q,j/(float)steps);Need(c.Ground.Data.TrySample(v,out float h,out _,out _)&&v.y<h-2f,"rim not buried: "+v);}
            }
            var flat=new Vector3[d.faces.Length*3];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var old=a.faces[i];Need(f.a==old.a&&f.b==old.b&&f.c==old.c&&f.slot==old.slot&&f.parent==old.parent,"face changed at "+i);
                Need(f.label==old.label||(i<1804&&f.label>=1&&f.label<=2&&old.label>=1&&old.label<=2),"unexpected surface label");
                var delta=new Vector2((f.label%2-old.label%2)*.5f,-(f.label/2-old.label/2)*.5f);
                for(int j=0;j<3;j++)Need(Vector2.Distance(d.cornerUV[i*3+j],a.cornerUV[i*3+j]+delta)<.00001f,"UV changed beyond atlas tile");
                var p=flat[i*3]=d.vertices[f.a];var q=flat[i*3+1]=d.vertices[f.b];var r=flat[i*3+2]=d.vertices[f.c];
                var n=Vector3.Cross(q-p,r-p);Need(n.sqrMagnitude>1e-8f,"degenerate triangle "+i);if(i<1804)Need(n.y>1e-4f,"folded upper face "+i);else if(i<3608)Need(n.y< -1e-4f,"folded lower face "+i);
                if(i<1804&&Mathf.Max(f.a%23,f.b%23,f.c%23)<=10){var oa=a.vertices[f.a];var ob=a.vertices[f.b];var oc=a.vertices[f.c];if(Mathf.Min(oa.y,ob.y,oc.y)<=Y&&Mathf.Max(oa.y,ob.y,oc.y)>=Y)Need(p.Equals(oa)&&q.Equals(ob)&&r.Equals(oc),"west Y78 crossing face changed");}
            }
            var m=Object.Instantiate(src);m.name="Layout_08_BrokenCrest";m.vertices=flat;m.uv=d.cornerUV;m.RecalculateNormals();if(src.tangents.Length==src.vertexCount)m.RecalculateTangents();m.RecalculateBounds();Match(m,d);
            Need(m.bounds.max.y<205.1f&&m.bounds.max.y>src.bounds.max.y,"unexpected crest");return m;
        }
        static (Vector2[] edges,Vector2[] fill) Section(Context c)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,Y,out var edges,out var fill,out int n)&&n==14&&edges.Length>0&&fill.Length>0&&fill.Length%3==0,"Y78 union bake failed");return(edges,fill);
        }
        static bool Same(SerializedProperty p,Vector2[] v){if(p==null||p.arraySize!=v.Length)return false;for(int i=0;i<v.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(v[i]))return false;return true;}
        static float Cross(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 d){float u=Cross(a,b,p),v=Cross(b,d,p),w=Cross(d,a,p);return (u>=-.001f&&v>=-.001f&&w>=-.001f)||(u<=.001f&&v<=.001f&&w<=.001f);}
        static bool InFill(Vector2 p,Vector2[] fill){for(int i=0;i<fill.Length;i+=3)if(Mathf.Abs(Cross(fill[i],fill[i+1],fill[i+2]))>1e-5f&&Inside(p,fill[i],fill[i+1],fill[i+2]))return true;return false;}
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
            int Index(Vector2 p){if(!b.Contains(p))return -1;int x=Mathf.FloorToInt((p.x-b.xMin)/Step),z=Mathf.FloorToInt((p.y-b.yMin)/Step);return x>=0&&x<nx&&z>=0&&z<nz?z*nx+x:-1;}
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
        static bool Covers(MeshFilter filter,float x,float z)
        {
            var v=filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();var tri=filter.sharedMesh.triangles;var p=new Vector2(x,z);
            for(int i=0;i<tri.Length;i+=3){var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];var u=XZ(b-a);var w=XZ(c-a);var d=p-XZ(a);float det=u.x*w.y-u.y*w.x;if(det>=-.001f)continue;float s=(d.x*w.y-d.y*w.x)/det,t=(u.x*d.y-u.y*d.x)/det;if(s>=0&&t>=0&&s+t<=1&&a.y+s*(b.y-a.y)+t*(c.y-a.y)>Y+1)return true;}return false;
        }
        static void ValidateRoutes(Context c,Vector2[] before,Vector2[] after)
        {
            var a=new Grid(c.Bounds,before);var b=new Grid(c.Bounds,after);int changed=0;
            for(int i=0;i<a.raw.Length;i++)if(a.raw[i]!=b.raw[i]){changed++;var p=a.Point(i);Need(p.x>=160&&p.x<=530&&p.y>=-70&&p.y<=590,"section changed outside Layout_08: "+p);}
            foreach(float x in new[]{-265f,1429f})for(int k=-1;k<=1;k++)Need(InFill(new Vector2(x+k*8,c.Bounds.yMin),after),"southern crossing opened");
            foreach(var p in new[]{new Vector2(600,-900),new Vector2(700,-450),new Vector2(650,0),new Vector2(670,500),new Vector2(640,1500),new Vector2(640,2100)})Need(!InFill(p,after),"valley/north passage blocked near "+p);
            foreach(var join in new[]{(other:c.Lower,x:265f,z:40f),(other:c.UpperFilter,x:395f,z:435f)})
                for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){float x=join.x+dx*6,z=join.z+dz*6;Need(Covers(c.Filter,x,z)&&Covers(join.other,x,z),"open attachment near "+x+","+z);}
            var so=new SerializedObject(c.View);var recon=so.FindProperty("recon");var optional=so.FindProperty("optionalTarget").objectReferenceValue as Transform;
            Need(recon.arraySize==3&&optional,"unexpected map target bindings");var threats=Active<SurfaceToAirLauncher>(c.Scene);Need(threats.Length==6&&threats.All(t=>t.RadarThreatRadius>0),"expected six actual SAMs");
            var start=XZ(c.Player.position);var free=b.Flood(start,Array.Empty<SurfaceToAirLauncher>(),1);var safe=b.Flood(start,threats,1);var raw=b.Flood(start,Array.Empty<SurfaceToAirLauncher>(),0);
            for(int i=0;i<recon.arraySize;i++){var t=recon.GetArrayElementAtIndex(i).objectReferenceValue as Transform;Need(t&&b.Reaches(free,XZ(t.position))&&b.Reaches(safe,XZ(t.position)),"Watcher route lost "+i);}
            Need(b.Reaches(free,XZ(optional.position)),"optional target inaccessible");Need(!b.Reaches(raw,new Vector2(650,0)),"ridge gap into valley");
            Debug.Log("RIDGE_REWORK02: "+changed+" changed 20u grid samples; both joins, north/valley, south crossings and buffered actual routes verified (sampled).");
        }
        static void Switch(Context c,Mesh mesh,bool refined)
        {
            Need(mesh,"missing target mesh");var before=Section(c);byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(c.MapPath);
            string[] pinned={Apex,Apex+".meta",ApexJson,Upper,Upper+".meta",UpperJson,LowerAsset,LowerAsset+".meta",LowerJson,Source,Source+".meta",SrcJson};var prior=AssetDatabase.GetAssetPath(c.Filter.sharedMesh);
            if(prior!=Source&&prior!=Target)pinned=pinned.Concat(new[]{prior,prior+".meta",BoundJson(prior)}).Distinct().ToArray();
            if(prior==TargetB||AssetDatabase.GetAssetPath(mesh)==TargetB) pinned=pinned.Concat(new[]{Target,Target+".meta",OutJson}).Distinct().ToArray();
            if(prior==TargetC||AssetDatabase.GetAssetPath(mesh)==TargetC) pinned=pinned.Concat(new[]{TargetB,TargetB+".meta",OutJsonB}).Distinct().ToArray();
            var hashes=pinned.Select(Hash).ToArray();
            string backup="Library/TridentElite/RidgeRework02/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            File.WriteAllLines(Path.Combine(backup,"PinnedSources.txt"),pinned.Select((p,i)=>hashes[i]+" "+p));
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("RIDGE_REWORK02 closed exterior");
                float down=-c.Camera.transform.forward.y;Need(down>.5f,"unexpected camera pitch");float depth=(c.Camera.transform.position.y-c.Player.position.y-mesh.bounds.max.y+Y-c.Camera.orthographicSize*c.Camera.transform.up.y)/down;
                Need(depth>c.Camera.nearClipPlane+5,"crest risks clipping; existing camera unchanged");
                var after=Section(c);ValidateRoutes(c,before.fill,after.fill);
                var nextPath=AssetDatabase.GetAssetPath(mesh);
                if((prior==Target&&nextPath==TargetB)||(prior==TargetB&&nextPath==Target)||
                    (prior==TargetB&&nextPath==TargetC)||(prior==TargetC&&nextPath==TargetB)) VerifySameBoundary(c,before,after);
                c.Review.Configure(c.Ridge.GetComponentsInChildren<MeshRenderer>().Append(c.Study.GetComponent<MeshRenderer>()).ToArray(),c.Atlas);
                c.Review.SetLayoutLabel(nextPath==TargetC?"M01 / RIDGE_REWORK02C Flight Polish (14 solids)":nextPath==TargetB?"M01 / RIDGE_REWORK02B Flight Readability (14 solids)":refined?"M01 / RIDGE_REWORK02 Layout_08 Broken Crest (14 solids)":"M01 / RIDGE_REWORK01B Layout_09 accepted; Layout_08 original (14 solids)");EditorUtility.SetDirty(c.Review);
                EditorSceneManager.MarkSceneDirty(c.Scene);Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);
                var geo=c.View.GeographyData;var so=new SerializedObject(geo);
                Need(!c.Scene.isDirty&&AssetDatabase.GetAssetPath(geo)==c.MapPath&&geo.SourceSceneGuid==c.Guid&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection&&Same(so.FindProperty("terrainEdges"),after.edges)&&Same(so.FindProperty("terrainFill"),after.fill),"saved map differs from active section");
                Need(pinned.Select(Hash).SequenceEqual(hashes),"pinned source changed");Selection.activeGameObject=c.Filter.gameObject;Debug.Log("RIDGE_REWORK02 "+mesh.name+" selected; "+mesh.vertexCount/3+" facets; backup "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(c.MapPath,map);AssetDatabase.ImportAsset(c.MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install Layout_08 broken crest")] public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);if(existing){Match(existing,Read(OutJson));Switch(c,existing,true);return;}
            var prior=AssetDatabase.GetAssetPath(c.Filter.sharedMesh);
            Need(prior!=Target&&BoundJson(prior)!=null&&!AssetDatabase.IsValidFolder(Art),"partial outputs or wrong source; inspect before retry");
            var m=Build(c);bool folder=false;
            try{folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeRework02"));Need(folder,"asset folder creation failed");AssetDatabase.CreateAsset(m,Target);AssetDatabase.SaveAssetIfDirty(m);Switch(c,m,true);}
            catch{if(folder)AssetDatabase.DeleteAsset(Art);if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);throw;}
        }
        [MenuItem(Menu+"Original Layout_08")] public static void Original()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Source),false);
        [MenuItem(Menu+"Refined Layout_08")] public static void Refined()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Target),true);
        static string[] Capture()=>new[]{ArtCapture.CaptureFit("Layout_08"),ArtCapture.CaptureTop("Layout_08"),ArtCapture.CaptureOverview(155,-70,675,925,1600,1200),ArtCapture.CapturePoint(330,185,1,1600,900,130),ArtCapture.CapturePoint(335,270,1,1600,900,130),ArtCapture.CapturePoint(370,350,1,1600,900,130),ArtCapture.CapturePoint(395,435,1,1600,900,125),ArtCapture.CapturePoint(265,40,1,1600,900,110)};
        [MenuItem(Menu+"Capture before/after to review folder")] public static void CaptureComparison()
        {
            Open();string output="E:/Unity/air-combat-reviews/RIDGE_REWORK02/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");string[] names={"Overview","Top","BothChunks","SouthLobe","Neck","NorthLobe","UpperJoint","LowerJoint"};
            foreach(bool refined in new[]{false,true})
            {
                if(refined)Refined();else Original();string path=Path.Combine(output,refined?"Refined":"Original");Directory.CreateDirectory(path);var dirs=Capture();
                for(int i=0;i<dirs.Length;i++){var file=Directory.GetFiles(dirs[i],"*.png").Single();File.Copy(file,Path.Combine(path,$"{i+1:D2}_{names[i]}.png"));}
            }
            Debug.Log("RIDGE_REWORK02 REVIEW: "+output);
        }
    }
}
