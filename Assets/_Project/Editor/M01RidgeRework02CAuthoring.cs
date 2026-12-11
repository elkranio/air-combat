using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static partial class M01RidgeRework02Authoring
    {
        const string ArtC=Base+"Art/Environment/M01RidgeRework02C";
        const string TargetC=ArtC+"/Layout_08_FlightPolish.asset";
        const string OutJsonC="Resources/Blender/M01_RIDGE_REWORK02/Layout_08_FlightPolish_mesh.json";
        static Context OpenC()
        {
            var c=Open();var path=AssetDatabase.GetAssetPath(c.Filter.sharedMesh);
            Need(path==TargetB||path==TargetC,"select FlightReadability B before C: "+path);return c;
        }
        static Mesh BuildC()
        {
            var src=AssetDatabase.LoadAssetAtPath<Mesh>(TargetB);var a=Read(OutJsonB);var d=Read(OutJsonC);Match(src,a);
            Need(a.vertices.Length==d.vertices.Length&&a.faces.Length==d.faces.Length&&a.rim.SequenceEqual(d.rim),"C changed topology");
            float h=78f+.001f;
            for(int i=0;i<a.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=d.vertices[i];Need(p.x==q.x&&p.z==q.z,"C moved XZ at "+i);
                if(i>=966||i/23<=5||i/23>=33||p.y<=h+10||a.rim.Contains(i))Need(p.Equals(q),"C moved protected point "+i);
                Need((p.y>h)==(q.y>h),"C crossed flight plane "+i);
            }
            var flat=new Vector3[d.faces.Length*3];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var old=a.faces[i];Need(f.a==old.a&&f.b==old.b&&f.c==old.c&&f.slot==old.slot&&f.parent==old.parent,"C changed indices "+i);
                int[] ids={f.a,f.b,f.c};Need(ids.All(k=>k>=0&&k<d.vertices.Length),"bad face indices");
                float lo=ids.Min(k=>a.vertices[k].y),hi=ids.Max(k=>a.vertices[k].y);
                if(lo<=h&&hi>=h)Need(ids.All(k=>a.vertices[k].Equals(d.vertices[k])),"C moved section face "+i);
                Need(f.label==old.label||(f.label>=0&&f.label<=1&&old.label>=0&&old.label<=1&&hi<65f),"unexpected surface label");
                var delta=new Vector2((f.label%2-old.label%2)*.5f,-(f.label/2-old.label/2)*.5f);
                for(int j=0;j<3;j++){int k=i*3+j;flat[k]=d.vertices[ids[j]];Need(Vector2.Distance(d.cornerUV[k],a.cornerUV[k]+delta)<.00001f,"unexpected atlas UV change "+i);}
                var n=Vector3.Cross(flat[i*3+1]-flat[i*3],flat[i*3+2]-flat[i*3]);Need(n.sqrMagnitude>1e-10f,"collapsed C face "+i);
            }
            var m=Object.Instantiate(src);m.name="Layout_08_FlightPolish";
            try
            {
                m.vertices=flat;m.uv=d.cornerUV;m.RecalculateNormals();if(src.tangents.Length==src.vertexCount)m.RecalculateTangents();m.RecalculateBounds();Match(m,d);
                Need(Mathf.Abs(m.bounds.max.y-src.bounds.max.y)<.01f,"C changed crest");return m;
            }
            catch{Object.DestroyImmediate(m);throw;}
        }
        [MenuItem(Menu+"Install C flight polish")]
        public static void InstallC()
        {
            var c=OpenC();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(TargetC);
            if(existing){Match(existing,Read(OutJsonC));Switch(c,existing,true);return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==TargetB&&!AssetDatabase.IsValidFolder(ArtC),"unexpected C partial installation");
            var m=BuildC();bool folder=false;
            try{folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeRework02C"));Need(folder,"cannot create C art folder");AssetDatabase.CreateAsset(m,TargetC);AssetDatabase.SaveAssetIfDirty(m);Switch(c,m,true);}
            catch{if(folder)AssetDatabase.DeleteAsset(ArtC);if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);throw;}
        }
        public static void OriginalC(){var c=OpenC();var m=AssetDatabase.LoadAssetAtPath<Mesh>(TargetB);Match(m,Read(OutJsonB));Switch(c,m,true);}
        public static void RefinedC(){var c=OpenC();var m=AssetDatabase.LoadAssetAtPath<Mesh>(TargetC);Match(m,Read(OutJsonC));Switch(c,m,true);}
        public static void CaptureComparisonC()
        {
            OpenC();string output="E:/Unity/air-combat-reviews/RIDGE_REWORK02C/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");string[] names={"Overview","Top","BothChunks","SouthLobe","Neck","NorthLobe","UpperJoint","LowerJoint"};
            foreach(bool b in new[]{false,true})
            {
                if(b)RefinedC();else OriginalC();string path=Path.Combine(output,b?"FlightPolish":"FlightReadability");Directory.CreateDirectory(path);var dirs=Capture();
                for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(path,$"{i+1:D2}_{names[i]}.png"));
            }
            Debug.Log("REWORK02C REVIEW: "+output);
        }
        [MenuItem(Menu+"Toggle Layout_08 end markers (Play Mode)")]
        public static void ToggleBoundsC(){M01ChunkBoundsReview.Toggle("Layout_08");}
        // Reusable for subsequent chunks. Only active sandbox obstacles are accepted.
        public static void ShowChunkBounds(string chunk){M01ChunkBoundsReview.Show(chunk);}
    }
}
