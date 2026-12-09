using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    // Offline/editor-only survey. Never moves the player, changes the saved camera,
    // enters Play Mode, edits assets, or writes generated captures into Assets.
    public static class LandscapeAtlasAuthoring
    {
        private const int Width=1600, Height=900, ThumbW=400, ThumbH=225;
        private const int OverviewSize=3072;
        private const float Overlap=.20f;
        private const string OutputRoot="Library/M01Atlas01";
        private const string Menu="Air Combat/Authoring/M01 Landscape Working/Atlas/";
        private static Job active;
        private static string last="No atlas run in this domain.";

        [MenuItem(Menu+"01 Test (B5 and B3)")]
        public static void Test()=>Begin(true);
        [MenuItem(Menu+"02 Capture full map")]
        public static void CaptureAll()=>Begin(false);
        [MenuItem(Menu+"03 Status")]
        public static void Status()=>Debug.Log(active!=null ? active.Progress : last);
        [MenuItem(Menu+"04 Stop")]
        public static void Stop() { if(active!=null) Finish("STOPPED"); }

        private static string F(float value)=>value.ToString("0.###",CultureInfo.InvariantCulture);
        private static MonoBehaviour FindScript(Scene scene,string type)
        {
            return scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MonoBehaviour>(true))
                .Single(b=>b && b.GetType().Name==type);
        }
        private static float ReadFloat(MonoBehaviour obj,string property)
        {
            var p=new SerializedObject(obj).FindProperty(property);
            if(p==null || p.propertyType!=SerializedPropertyType.Float) throw new InvalidOperationException("Missing camera/flight field: "+property);
            return p.floatValue;
        }
        private static Scene RequireScene()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || !GeographyAuthoring.IsStudy(scene.path) || scene.isDirty)
                throw new InvalidOperationException("Open and save Mission01_Landscape_Working in Edit Mode; finish compilation first.");
            return scene;
        }
        // Same saved follow settings and initial player/rig offset that Initialize() uses.
        private sealed class Pose
        {
            public readonly Camera source;
            public readonly float pitch,yaw,size,cameraY,cruiseY;
            public readonly Quaternion rotation;
            public readonly Vector3 right,north;
            public readonly float sin,cot;
            public Pose(Scene scene)
            {
                var follow=FindScript(scene,"ArcadeCameraFollow");
                var flight=FindScript(scene,"FlightSession");
                var launch=FindScript(scene,"Mission01LaunchSequence");
                source=follow.GetComponent<Camera>();
                if(!source) throw new InvalidOperationException("Missing gameplay camera.");
                var playerField=new SerializedObject(flight).FindProperty("player");
                var player=playerField==null?null:playerField.objectReferenceValue as Component;
                if(!player) throw new InvalidOperationException("FlightSession player reference missing.");
                pitch=ReadFloat(follow,"pitch");yaw=ReadFloat(follow,"yaw");size=ReadFloat(follow,"orthographicSize");
                cruiseY=ReadFloat(launch,"cruiseAltitude");
                cameraY=cruiseY+Mathf.Max(20f,source.transform.position.y-player.transform.position.y);
                if(pitch<40f || pitch>80f || size<=0 || cameraY<=0) throw new InvalidOperationException("Unexpected gameplay projection.");
                rotation=Quaternion.Euler(pitch,yaw,0);
                right=rotation*Vector3.right;
                north=Vector3.ProjectOnPlane(rotation*Vector3.forward,Vector3.up).normalized;
                sin=Mathf.Sin(pitch*Mathf.Deg2Rad);cot=Mathf.Cos(pitch*Mathf.Deg2Rad)/sin;
            }
            public Vector3 Ground(float u,float v)=>right*u+north*v;
            public Vector3 Position(Vector3 ground)=>ground-rotation*Vector3.forward*(cameraY/sin);
        }
        private sealed class Shot
        {
            public int id,row,col;
            public string cell;
            public Vector3 ground;
            public string File=>$"{cell}_{id:D4}_R{row:D2}_C{col:D2}.jpg";
        }
        private static string Cell(Vector3 ground)
        {
            // Outer overscan centers are assigned to their nearest edge sector.
            float x=Mathf.Clamp(ground.x,DecorationGrid.X[0]+.01f,DecorationGrid.X[6]-.01f);
            float z=Mathf.Clamp(ground.z,DecorationGrid.Z[6]+.01f,DecorationGrid.Z[0]-.01f);
            for(int r=0;r<6;r++) for(int c=0;c<6;c++)
                if(DecorationGrid.Area(DecorationGrid.Id(c,r)).Contains(new Vector2(x,z))) return DecorationGrid.Id(c,r);
            throw new InvalidOperationException("Survey sector assignment failed.");
        }
        // Equal world-space steps; the first/last viewport reaches the region edge.
        // An additional unit of padding avoids roundoff cracks in the coverage.
        private static float[] Axis(float lo,float hi,float span)
        {
            lo-=1;hi+=1;
            if(hi-lo<=span) return new[]{(lo+hi)*.5f};
            int count=Mathf.CeilToInt((hi-lo-span)/(span*(1-Overlap)))+1;
            return Enumerable.Range(0,count).Select(i=>Mathf.Lerp(lo+span*.5f,hi-span*.5f,i/(float)(count-1))).ToArray();
        }
        private static List<Shot> Plan(Pose pose,Rect map,float minY,float maxY,bool test)
        {
            if(test)
            {
                return new[]{"B5","B3"}.Select((cell,i)=>{
                    var c=cell=="B5" ? new Vector2(-620,-900) : new Vector2(-940,800);
                    return new Shot{id=i+1,row=1,col=i+1,cell=cell,ground=new Vector3(c.x,0,c.y)};
                }).ToList();
            }
            float u0=float.PositiveInfinity,u1=float.NegativeInfinity,v0=u0,v1=u1;
            // Project the whole ground/relief bounding box into gameplay screen axes.
            // Screen vertical coordinate divided by sin(pitch) = north dot XZ + Y*cot(pitch).
            foreach(float x in new[]{map.xMin,map.xMax}) foreach(float z in new[]{map.yMin,map.yMax})
            foreach(float y in new[]{minY,maxY})
            {
                var p=new Vector3(x,0,z);float u=Vector3.Dot(p,pose.right),v=Vector3.Dot(p,pose.north)+y*pose.cot;
                u0=Mathf.Min(u0,u);u1=Mathf.Max(u1,u);v0=Mathf.Min(v0,v);v1=Mathf.Max(v1,v);
            }
            var xs=Axis(u0,u1,2*pose.size*Width/Height);
            var zs=Axis(v0,v1,2*pose.size/pose.sin).Reverse().ToArray();
            var shots=new List<Shot>();
            for(int r=0;r<zs.Length;r++) for(int c=0;c<xs.Length;c++)
            {
                var ground=pose.Ground(xs[c],zs[r]);
                shots.Add(new Shot{id=shots.Count+1,row=r+1,col=c+1,cell=Cell(ground),ground=ground});
            }
            if(shots.Count>2500) throw new InvalidOperationException("Unexpected atlas size: "+shots.Count+". Inspect scene bounds.");
            return shots;
        }
        private static void Begin(bool test)
        {
            if(active!=null) throw new InvalidOperationException("Atlas already running. Call Status or Stop.");
            var scene=RequireScene();
            Job job=null;
            try
            {
                job=new Job(scene,test);active=job;
                EditorApplication.update+=Tick;
                AssemblyReloadEvents.beforeAssemblyReload+=Stop;
                Debug.Log(job.Progress+". Local editor job started; no Play Mode. "+job.folder);
            }
            catch {if(job!=null) job.Dispose();throw;}
        }
        private static void Tick()
        {
            var job=active;if(job==null)return;
            if(EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene()!=job.scene)
            {Finish("STOPPED: scene or editor mode changed");return;}
            try {if(job.Step()) Finish("COMPLETE");}
            catch(Exception e){Debug.LogException(e);Finish("FAILED: "+e.Message);}
        }
        private static void Finish(string reason)
        {
            var job=active;if(job==null)return;
            active=null;EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Stop;
            try {job.WriteStatus(reason);}
            finally {job.Dispose();}
            last=reason+" — "+job.Progress+" — "+job.folder;
            Debug.Log(last);
        }
        public static void FramePoint(float x,float z)
        {
            RequireScene();var view=SceneView.lastActiveSceneView;
            if(!view)view=EditorWindow.GetWindow<SceneView>();
            var pose=new Pose(SceneManager.GetActiveScene());
            view.LookAt(new Vector3(x,0,z),pose.rotation,pose.size,true,true);view.Repaint();
        }
        private sealed class Job:IDisposable
        {
            internal readonly Scene scene;
            internal readonly string folder;
            private readonly Pose pose;
            private readonly Rect map;
            private readonly float groundMin,groundMax,artMax;
            private readonly bool test;
            private readonly List<Shot> shots;
            private readonly List<Shot> completed=new List<Shot>();
            private readonly List<Shot[]> pages=new List<Shot[]>();
            private GameObject cameraObject;
            private Camera camera;
            private RenderTexture target;
            private Texture2D readback;
            private int cursor,pageCursor;
            private bool overviewDone,pagesReady;
            internal string Progress=>$"M01 ATLAS01: {cursor}/{shots.Count} gameplay frames, {pageCursor}/{pages.Count} review sheets";
            private string Review=>Path.Combine(folder,"review");
            private string Index=>Path.Combine(Review,"index.csv");
            internal Job(Scene scene,bool test)
            {
                this.scene=scene;this.test=test;pose=new Pose(scene);map=GeographyLayout.Area;
                var roots=scene.GetRootGameObjects();
                var land=roots.Single(r=>r.name==GeographyAuthoring.LandRoot);
                var ground=land.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).Select(r=>r.bounds).ToArray();
                if(ground.Length==0) throw new InvalidOperationException("Missing baked ground.");
                groundMin=ground.Min(b=>b.min.y);groundMax=ground.Max(b=>b.max.y);
                // Include tall authored obstacles in the survey projection extent. Keep actual
                // gameplay clipping; the separate overhead overview shows the inaccessible tops.
                var art=roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.enabled)
                    .Select(r=>r.bounds).Where(b=>map.Overlaps(Rect.MinMaxRect(b.min.x,b.min.z,b.max.x,b.max.z))).ToArray();
                artMax=Mathf.Max(groundMax,art.Max(b=>b.max.y));
                shots=Plan(pose,map,groundMin,artMax,test);
                folder=Path.GetFullPath(Path.Combine(OutputRoot,DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture)+(test?"_test":"_full")));
                Directory.CreateDirectory(Path.Combine(folder,"gameplay"));Directory.CreateDirectory(Review);
                File.WriteAllText(Index,"id,sector,row,col,ground_x,ground_z,camera_x,camera_y,camera_z,file\n");
                File.WriteAllText(Path.Combine(OutputRoot,"latest.txt"),folder);
                var info=$"Scene: {scene.path}\nMode: {(test?"TEST":"FULL")}\nFrame count: {shots.Count}\nResolution: {Width}x{Height}\nPitch: {F(pose.pitch)}\nYaw: {F(pose.yaw)}\nOrthographic half-size: {F(pose.size)}\nCruise altitude: {F(pose.cruiseY)}\nCamera altitude: {F(pose.cameraY)}\nGround Y: {F(groundMin)}..{F(groundMax)}\nHighest mesh Y: {F(artMax)}\nGround footprint: {F(2*pose.size*Width/Height)} x {F(2*pose.size/pose.sin)}\nOverlap: at least 20% (full run)\nNear/far: {F(pose.source.nearClipPlane)} / {F(pose.source.farClipPlane)}\nX/Z map: -2000..3200\nSector label = ground center (edge overscan clamped).\nEditor snapshot, not simulation; moving gameplay actors are not reproduced.\n";
                File.WriteAllText(Path.Combine(Review,"settings.txt"),info);
                float nearest=(pose.cameraY-groundMax)/pose.sin-Mathf.Cos(pose.pitch*Mathf.Deg2Rad)*pose.size/pose.sin;
                float farthest=(pose.cameraY-groundMin)/pose.sin+Mathf.Cos(pose.pitch*Mathf.Deg2Rad)*pose.size/pose.sin;
                if(nearest<pose.source.nearClipPlane || farthest>pose.source.farClipPlane)
                    Debug.LogWarning("Atlas: gameplay clip range may clip elevated/low terrain; camera settings retained. See overview.");
                try
                {
                    cameraObject=new GameObject("M01 Atlas temporary camera"){hideFlags=HideFlags.HideAndDontSave};
                    camera=cameraObject.AddComponent<Camera>();camera.CopyFrom(pose.source);camera.enabled=false;
                    camera.targetTexture=null;camera.rect=new Rect(0,0,1,1);camera.orthographic=true;camera.orthographicSize=pose.size;
                    var sourceData=pose.source.GetUniversalAdditionalCameraData();
                    var data=camera.GetUniversalAdditionalCameraData();EditorUtility.CopySerialized(sourceData,data);
                    data.renderType=CameraRenderType.Base;data.cameraStack?.Clear();data.volumeTrigger=camera.transform;
                    data.allowXRRendering=false;
                    // No AudioListener, follow scripts, gameplay or overlay camera stack.
                    WriteStatus("RUNNING");
                }
                catch {Dispose();throw;}
            }
            internal void WriteStatus(string reason)=>File.WriteAllText(Path.Combine(Review,"status.txt"),reason+"\n"+Progress+"\n");
            internal bool Step()
            {
                if(!overviewDone)
                {
                    var center=map.center;
                    camera.transform.SetPositionAndRotation(new Vector3(center.x,artMax+200,center.y),Quaternion.Euler(90,0,0));
                    camera.orthographicSize=map.height*.5f;camera.nearClipPlane=.3f;camera.farClipPlane=artMax-groundMin+500;
                    Render(OverviewSize,OverviewSize,Path.Combine(Review,"overview.png"),true);
                    camera.orthographicSize=pose.size;camera.nearClipPlane=pose.source.nearClipPlane;camera.farClipPlane=pose.source.farClipPlane;
                    overviewDone=true;WriteStatus("RUNNING");return false;
                }
                if(cursor<shots.Count)
                {
                    var s=shots[cursor];var position=pose.Position(s.ground);
                    camera.transform.SetPositionAndRotation(position,pose.rotation);
                    Render(Width,Height,Path.Combine(folder,"gameplay",s.File),false);
                    File.AppendAllText(Index,$"{s.id:D4},{s.cell},{s.row},{s.col},{F(s.ground.x)},{F(s.ground.z)},{F(position.x)},{F(position.y)},{F(position.z)},gameplay/{s.File}\n");
                    completed.Add(s);cursor++;
                    if(cursor%20==0 || cursor==shots.Count){WriteStatus("RUNNING");Debug.Log(Progress);}
                    return false;
                }
                if(!pagesReady)
                {
                    foreach(var g in completed.GroupBy(s=>s.cell).OrderBy(g=>g.Key,StringComparer.Ordinal))
                    {
                        var arr=g.OrderBy(s=>s.row).ThenBy(s=>s.col).ToArray();
                        for(int i=0;i<arr.Length;i+=12) pages.Add(arr.Skip(i).Take(12).ToArray());
                    }
                    pagesReady=true;WriteStatus("RUNNING");return false;
                }
                if(pageCursor<pages.Count)
                {
                    var page=pages[pageCursor];BuildSheet(page,pageCursor+1);pageCursor++;return false;
                }
                WriteHtml();return true;
            }
            private void EnsureBuffers(int w,int h)
            {
                if(target && target.width==w && target.height==h)return;
                ReleaseBuffers();
                target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){hideFlags=HideFlags.HideAndDontSave,antiAliasing=1};
                if(!target.Create())throw new InvalidOperationException("Could not allocate render target.");
                readback=new Texture2D(w,h,TextureFormat.RGB24,false,false){hideFlags=HideFlags.HideAndDontSave};
            }
            private void Render(int w,int h,string path,bool png)
            {
                EnsureBuffers(w,h);camera.aspect=(float)w/h;
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(camera,request))throw new InvalidOperationException("Current render pipeline does not support a URP single-camera request.");
                var old=RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera,request);
                    RenderTexture.active=target;readback.ReadPixels(new Rect(0,0,w,h),0,0,false);readback.Apply(false,false);
                    File.WriteAllBytes(path,png?readback.EncodeToPNG():readback.EncodeToJPG(94));
                }
                finally {RenderTexture.active=old;}
            }
            private void BuildSheet(Shot[] page,int pageNumber)
            {
                const int cols=4,pad=8,bar=24;
                int rows=(page.Length+cols-1)/cols,w=cols*(ThumbW+pad)+pad,h=rows*(ThumbH+bar+pad)+pad;
                var output=new Texture2D(w,h,TextureFormat.RGB24,false,false);
                var input=new Texture2D(2,2,TextureFormat.RGB24,false,false);
                try
                {
                    var pixels=Enumerable.Repeat(new Color32(24,30,27,255),w*h).ToArray();
                    for(int i=0;i<page.Length;i++)
                    {
                        if(!input.LoadImage(File.ReadAllBytes(Path.Combine(folder,"gameplay",page[i].File))) || input.width!=Width || input.height!=Height)
                            throw new IOException("Invalid capture dimensions: "+page[i].File);
                        var src=input.GetPixels32();int x0=pad+i%cols*(ThumbW+pad),y0=h-pad-(i/cols+1)*(ThumbH+bar)-i/cols*pad;
                        for(int y=0;y<ThumbH;y++)for(int x=0;x<ThumbW;x++)
                        {
                            // 4x4 box average; exact source dimensions are fixed for the survey.
                            int r=0,g=0,b=0;for(int dy=0;dy<4;dy++)for(int dx=0;dx<4;dx++)
                            {var p=src[(y*4+dy)*input.width+x*4+dx];r+=p.r;g+=p.g;b+=p.b;}
                            pixels[(y0+bar+y)*w+x0+x]=new Color32((byte)(r/16),(byte)(g/16),(byte)(b/16),255);
                        }
                        DrawNumber(pixels,w,x0+7,y0+4,page[i].id.ToString("D4",CultureInfo.InvariantCulture));
                    }
                    output.SetPixels32(pixels);output.Apply(false,false);
                    File.WriteAllBytes(Path.Combine(Review,$"{page[0].cell}_sheet_{pageNumber:D2}.jpg"),output.EncodeToJPG(93));
                }
                finally {Object.DestroyImmediate(input);Object.DestroyImmediate(output);}
            }
            private void WriteHtml()
            {
                var html=new StringBuilder("<!doctype html><meta charset='utf-8'><title>M01 Atlas</title><style>body{font:16px sans-serif;background:#202520;color:#fff;max-width:1450px;margin:auto}a{color:#b4ed9f}img{max-width:100%}svg{max-width:900px;width:100%;height:auto}section{margin:2em 0}article{display:inline-block;width:24%;vertical-align:top}small{display:block}</style><h1>M01 ATLAS01</h1><p>North up overview. Frame IDs on contact sheets correspond to index.csv. Click a sector or an individual image.</p><svg viewBox='0 0 5200 5200' xmlns='http://www.w3.org/2000/svg'><image href='overview.png' width='5200' height='5200'/>");
                for(int r=0;r<6;r++)for(int c=0;c<6;c++)
                {
                    var id=DecorationGrid.Id(c,r);var rect=DecorationGrid.Area(id);float x=rect.xMin-map.xMin,y=map.yMax-rect.yMax;
                    html.Append($"<a href='#{id}'><rect x='{F(x)}' y='{F(y)}' width='{F(rect.width)}' height='{F(rect.height)}' fill='transparent' stroke='white' stroke-width='5'/><text x='{F(x+rect.width*.5f)}' y='{F(y+rect.height*.5f)}' text-anchor='middle' font-size='100' fill='white' font-weight='bold'>{id}</text></a>");
                }
                html.Append("</svg><p><a href='index.csv'>Coordinate index</a> | <a href='settings.txt'>Camera settings</a></p>");
                foreach(var group in completed.GroupBy(s=>s.cell).OrderBy(g=>g.Key,StringComparer.Ordinal))
                {
                    html.Append($"<section id='{group.Key}'><h2>{group.Key}</h2>");
                    foreach(var path in Directory.GetFiles(Review,group.Key+"_sheet_*.jpg").OrderBy(p=>p,StringComparer.Ordinal))
                    {var file=Path.GetFileName(path);html.Append($"<a href='{file}'><img loading='lazy' src='{file}'></a>");}
                    foreach(var s in group)
                        html.Append($"<article><a href='../gameplay/{s.File}'><img loading='lazy' src='../gameplay/{s.File}'></a><small>#{s.id:D4} X {F(s.ground.x)}, Z {F(s.ground.z)}</small></article>");
                    html.Append("</section>");
                }
                File.WriteAllText(Path.Combine(Review,"index.html"),html.ToString());
            }
            private void ReleaseBuffers()
            {
                if(readback){Object.DestroyImmediate(readback);readback=null;}
                if(target){target.Release();Object.DestroyImmediate(target);target=null;}
            }
            public void Dispose()
            {
                ReleaseBuffers();if(cameraObject){Object.DestroyImmediate(cameraObject);cameraObject=null;}
            }
        }
        private static readonly string[] Digits={"111101101101111","010110010010111","111001111100111","111001111001111","101101111001001","111100111001111","111100111101111","111001001001001","111101111101111","111101111001111"};
        private static void DrawNumber(Color32[] pixels,int w,int x,int y,string text)
        {
            const int scale=3;var color=new Color32(242,246,236,255);
            foreach(char ch in text)
            {
                var glyph=Digits[ch-'0'];
                for(int r=0;r<5;r++)for(int c=0;c<3;c++)if(glyph[r*3+c]=='1')
                    for(int dy=0;dy<scale;dy++)for(int dx=0;dx<scale;dx++)
                        pixels[(y+(4-r)*scale+dy)*w+x+c*scale+dx]=color;
                x+=4*scale;
            }
        }
    }
}
