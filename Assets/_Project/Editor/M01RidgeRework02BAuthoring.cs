using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static partial class M01RidgeRework02Authoring
    {
        const string ArtB=Base+"Art/Environment/M01RidgeRework02B";
        const string TargetB=ArtB+"/Layout_08_FlightReadability.asset";
        const string OutJsonB="Resources/Blender/M01_RIDGE_REWORK02/Layout_08_FlightReadability_mesh.json";
        static Context OpenB()
        {
            var c=Open();var path=AssetDatabase.GetAssetPath(c.Filter.sharedMesh);
            Need(path==Target||path==TargetB,"select installed Broken Crest before B: "+path);return c;
        }
        static float DistanceSquared(Vector2 p,Vector2 a,Vector2 b)
        {
            var d=b-a;float t=d.sqrMagnitude>1e-12f?Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude):0;
            return (p-a-t*d).sqrMagnitude;
        }
        static void VerifySameBoundary(Context c,(Vector2[] edges,Vector2[] fill) a,(Vector2[] edges,Vector2[] fill) b)
        {
            // Same physical contour, not necessarily same tessellation of scan strips.
            var ga=new Grid(c.Bounds,a.fill);var gb=new Grid(c.Bounds,b.fill);
            Need(ga.raw.SequenceEqual(gb.raw),"B changed sampled collision occupancy");
            float worst=0;
            void Check(Vector2[] src,Vector2[] dst)
            {
                for(int i=0;i<src.Length;i+=2)
                {
                    var p=src[i];var q=src[i+1];int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(p,q)/2f));
                    for(int j=0;j<=n;j++)
                    {
                        var v=Vector2.Lerp(p,q,j/(float)n);float best=float.PositiveInfinity;
                        for(int k=0;k<dst.Length;k+=2){best=Mathf.Min(best,DistanceSquared(v,dst[k],dst[k+1]));if(best<1e-8f)break;}
                        worst=Mathf.Max(worst,best);Need(best<=.05f*.05f,"B changed physical section near "+v);
                    }
                }
            }
            Check(a.edges,b.edges);Check(b.edges,a.edges);
            Debug.Log("REWORK02B sampled union boundary deviation <= "+Mathf.Sqrt(worst)+"u; occupancy unchanged");
        }
        static Mesh BuildB(Context c)
        {
            var src=AssetDatabase.LoadAssetAtPath<Mesh>(Target);var a=Read(OutJson);var d=Read(OutJsonB);Match(src,a);
            Need(a.vertices.Length==1932&&a.faces.Length==3860&&d.vertices.Length>a.vertices.Length&&d.faces.Length>a.faces.Length&&d.rim.SequenceEqual(a.rim),"unexpected B topology");
            for(int i=0;i<a.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=d.vertices[i];Need(p.x==q.x&&p.z==q.z,"B moved XZ at "+i);
                if(i>=966||i/23<=5||i/23>=33||a.rim.Contains(i))Need(p.Equals(q),"B moved pinned vertex "+i);
            }
            var flat=new Vector3[d.faces.Length*3];var slots=Enumerable.Range(0,src.subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];Need(f.slot>=0&&f.slot<slots.Length&&f.label>=0&&f.label<=2,"bad face slot or label");int[] ids={f.a,f.b,f.c};
                Need(ids.All(k=>k>=0&&k<d.vertices.Length),"bad face index");
                for(int j=0;j<3;j++){int k=i*3+j;flat[k]=d.vertices[ids[j]];slots[f.slot].Add(k);}
                Need(Vector3.Cross(flat[i*3+1]-flat[i*3],flat[i*3+2]-flat[i*3]).sqrMagnitude>1e-10f,"collapsed face "+i);
            }
            var m=new Mesh{name="Layout_08_FlightReadability",indexFormat=flat.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:src.indexFormat};
            try
            {
                m.vertices=flat;m.uv=d.cornerUV;m.subMeshCount=slots.Length;
                for(int i=0;i<slots.Length;i++)m.SetTriangles(slots[i],i,false);
                m.RecalculateNormals();if(src.tangents.Length==src.vertexCount)m.RecalculateTangents();m.RecalculateBounds();Match(m,d);
                Need(Mathf.Abs(m.bounds.max.y-src.bounds.max.y)<.01f,"B changed crest height");return m;
            }
            catch{Object.DestroyImmediate(m);throw;}
        }
        public static void InstallB()
        {
            var c=OpenB();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(TargetB);
            if(existing){Match(existing,Read(OutJsonB));Switch(c,existing,true);return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target&&!AssetDatabase.IsValidFolder(ArtB),"unexpected B partial installation");
            var m=BuildB(c);bool folder=false;
            try{folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeRework02B"));Need(folder,"cannot create B art folder");AssetDatabase.CreateAsset(m,TargetB);AssetDatabase.SaveAssetIfDirty(m);Switch(c,m,true);}
            catch{if(folder)AssetDatabase.DeleteAsset(ArtB);if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);throw;}
        }
        public static void OriginalB(){var c=OpenB();var m=AssetDatabase.LoadAssetAtPath<Mesh>(Target);Match(m,Read(OutJson));Switch(c,m,true);}
        public static void RefinedB(){var c=OpenB();var m=AssetDatabase.LoadAssetAtPath<Mesh>(TargetB);Match(m,Read(OutJsonB));Switch(c,m,true);}
        public static void CaptureComparisonB()
        {
            OpenB();string output="E:/Unity/air-combat-reviews/RIDGE_REWORK02B/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");string[] names={"Overview","Top","BothChunks","SouthLobe","Neck","NorthLobe","UpperJoint","LowerJoint"};
            foreach(bool b in new[]{false,true})
            {
                if(b)RefinedB();else OriginalB();string path=Path.Combine(output,b?"FlightReadability":"BrokenCrest");Directory.CreateDirectory(path);var dirs=Capture();
                for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(path,$"{i+1:D2}_{names[i]}.png"));
            }
            Debug.Log("REWORK02B REVIEW: "+output);
        }
        [MenuItem(Menu+"Toggle B contour (Play Mode only)")]
        public static void ToggleContourB()
        {
            Need(EditorApplication.isPlaying&&SceneManager.GetActiveScene().path==ScenePath,"start mountain sandbox Play Mode");
            var scene=SceneManager.GetActiveScene();var camera=Active<ArcadeCameraFollow>(scene).Single().GetComponent<Camera>();
            var old=camera.GetComponent<M01FlightContourReview>();
            if(old){old.enabled=!old.enabled;Debug.Log("Y78 contour "+(old.enabled?"ON":"OFF"));return;}
            var rock=Active<RadarTerrainObstacle>(scene).Single(x=>x.name=="Layout_08");
            var overlay=camera.gameObject.AddComponent<M01FlightContourReview>();overlay.Initialize(camera,rock);
        }
    }
}
