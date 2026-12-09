using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01BedrockStudy
{
    // Round the authored planes while retaining the different control cages.
    // Rock contact is a contour on the welded skin, cut into its triangles.
    internal static class BedrockFinish
    {
        sealed class Knot
        {
            public Vector3 point;
            public float exposure;
            public readonly HashSet<int> neighbours=new HashSet<int>();
            public float total,weight;
        }
        struct Panel { public int a,b,c; public float rock; }
        static bool Border(Vector3 p)=>Mathf.Abs(p.x)>=Surface.CoreX-.001f || Mathf.Abs(p.z)>=Surface.CoreZ-.001f;
        internal static List<Face> Finish(List<Face> cage,List<Face> baseline,string id,Dictionary<char,Material> palette)
        {
            var points=new List<Knot>(); var panels=new List<Panel>();
            var lookup=new Dictionary<Vector3Int,int>();
            int Index(Vector3 p)
            {
                var key=Vector3Int.RoundToInt(p*1000);
                if(lookup.TryGetValue(key,out var i)) return i;
                lookup[key]=points.Count; points.Add(new Knot{point=p}); return points.Count-1;
            }
            foreach(var face in cage)
            {
                var panel=new Panel{a=Index(face.A),b=Index(face.B),c=Index(face.C),rock=face.Material==palette['g']?0:1};
                panels.Add(panel);
                foreach(var (a,b,c) in Corners(panel))
                {
                    float angle=Vector3.Angle(points[b].point-points[a].point,points[c].point-points[a].point);
                    points[a].total+=angle*panel.rock;
                    points[a].weight+=angle;
                }
            }
            foreach(var p in points) p.exposure=p.total/p.weight;
            for(int pass=0;pass<2;pass++)
            {
                var edges=new Dictionary<(int,int),List<(int opposite,float rock)>>();
                foreach(var p in panels)
                    foreach(var (a,b,c) in Corners(p))
                    {
                        var key=a<b?(a,b):(b,a);
                        if(!edges.TryGetValue(key,out var list)) edges.Add(key,list=new List<(int,float)>());
                        list.Add((c,p.rock));
                        points[a].neighbours.Add(b); points[b].neighbours.Add(a);
                    }
                var refined=points.Select(p=>new Knot{point=p.point,exposure=p.exposure}).ToList();
                float rounding=id=="C"?.77f:id=="A"?.50f:.24f;
                for(int i=0;i<points.Count;i++)
                {
                    var p=points[i];
                    if(Border(p.point)) continue;
                    var avg=p.neighbours.Aggregate(Vector3.zero,(v,j)=>v+points[j].point)/p.neighbours.Count;
                    refined[i].point=Vector3.Lerp(p.point,avg,.32f*rounding);
                }
                var mids=new Dictionary<(int,int),int>();
                foreach(var e in edges)
                {
                    var (i,j)=e.Key;
                    var mid=(points[i].point+points[j].point)*.5f;
                    if(pass==1 && Surface.Radius(mid)>.78f) continue;
                    if(e.Value.Count==2)
                    {
                        var opposite=(points[e.Value[0].opposite].point+points[e.Value[1].opposite].point)*.5f;
                        mid=Vector3.Lerp(mid,opposite,.25f*rounding);
                    }
                    float ex=(points[i].exposure+points[j].exposure)*.5f;
                    if(pass==0) ex=Mathf.Lerp(ex,e.Value.Average(v=>v.rock),.40f);
                    mids[e.Key]=refined.Count;
                    refined.Add(new Knot{point=mid,exposure=ex});
                }
                int Mid(int a,int b)=>mids.TryGetValue(a<b?(a,b):(b,a),out int value)?value:-1;
                var finer=new List<Panel>();
                foreach(var p in panels)
                {
                    int ab=Mid(p.a,p.b),bc=Mid(p.b,p.c),ca=Mid(p.c,p.a);
                    void Sub(int a,int b,int c)=>finer.Add(new Panel{a=a,b=b,c=c,rock=p.rock});
                    if(ab>=0 && bc>=0 && ca>=0)
                    { Sub(p.a,ab,ca); Sub(ab,p.b,bc); Sub(ca,bc,p.c); Sub(ab,bc,ca); }
                    else if(ab<0 && bc<0 && ca<0) finer.Add(p);
                    else
                    {
                        // Rotate to a split edge followed by an unsplit edge.
                        int a=p.a,b=p.b,c=p.c,split=ab,previous=ca;
                        if(bc>=0 && ca<0) {a=p.b;b=p.c;c=p.a;split=bc;previous=ab;}
                        if(ca>=0 && ab<0) {a=p.c;b=p.a;c=p.b;split=ca;previous=bc;}
                        Sub(split,b,c);
                        if(previous<0) Sub(a,split,c);
                        else { Sub(a,split,previous); Sub(previous,split,c); }
                    }
                }
                panels=finer; points=refined;
            }

            foreach(var k in points)
            {
                var p=k.point;
                // Bring the exposures onto the open shoulder, clear of the main grove.
                float falloff=Mathf.Max(0,1-p.x*p.x/(72*72))*Mathf.Max(0,1-p.z*p.z/(80*80));
                p.x+=(id=="C"?22:id=="A"?14:0)*falloff;
                float detail=Mathf.PerlinNoise(p.x*.081f+31,p.z*.063f+20)-.5f;
                float joint=Mathf.Abs(Mathf.Sin(p.z*.19f+p.x*.047f+detail*.85f));
                p.y+=k.exposure*(detail*1.35f-.65f*Mathf.Pow(1-joint,5));
                var reference=Surface.Sample(baseline,p);
                // Let the existing hillside supply the long backslope and valley floor.
                // Compress excavation on high ground so the foot opens to the west.
                float substrate=reference.y;
                float lowering=substrate-p.y;
                if(lowering>0)
                {
                    float depth=id=="B"?13:10;
                    p.y=substrate-depth*(1-Mathf.Exp(-lowering/depth));
                }
                float radius=new Vector2(p.x/72,p.z/80).magnitude;
                float blend=1-Mathf.SmoothStep(0,1,(radius-.60f)/.30f);
                p.y=Mathf.Lerp(substrate,p.y,blend);
                k.point=p;
                k.exposure+=detail*.23f+.045f*Mathf.Sin(p.x*.19f+p.z*.12f);
            }

            var result=new List<Face>();
            foreach(var p in panels)
            {
                var a=points[p.a]; var b=points[p.b]; var c=points[p.c];
                var center=(a.point+b.point+c.point)/3;
                var normal=Vector3.Cross(b.point-a.point,c.point-a.point).normalized;
                float fracture=Mathf.PerlinNoise(center.x*.042f+15,center.z*.057f+24);
                var stone=palette[normal.y<.63f && fracture<.54f?'d':normal.y>.87f && fracture>.4f?'w':'r'];
                float threshold=id=="B"?.35f:.47f;
                var knots=new[]{a,b,c};
                Emit(true,stone); Emit(false,palette['g']);
                void Emit(bool rock,Material mat)
                {
                    var polygon=new List<Vector3>(4);
                    var last=knots[2];
                    foreach(var k in knots)
                    {
                        if((last.exposure<threshold)!=(k.exposure<threshold))
                            polygon.Add(Vector3.LerpUnclamped(last.point,k.point,(threshold-last.exposure)/(k.exposure-last.exposure)));
                        if(rock==(k.exposure>=threshold)) polygon.Add(k.point);
                        last=k;
                    }
                    for(int i=1;i+1<polygon.Count;i++) Surface.Add(result,polygon[0],polygon[i],polygon[i+1],mat);
                }
            }
            return result;
        }
        static IEnumerable<(int,int,int)> Corners(Panel p)
        {
            yield return (p.a,p.b,p.c); yield return (p.b,p.c,p.a); yield return (p.c,p.a,p.b);
        }
    }
}
