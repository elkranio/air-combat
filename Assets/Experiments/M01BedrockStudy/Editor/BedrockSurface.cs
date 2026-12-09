using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01BedrockStudy
{
    // All modeling uses local X/Z about the ridge and absolute elevation.
    internal readonly struct Face
    {
        internal readonly Vector3 A, B, C;
        internal readonly Material Material;
        internal Face(Vector3 a, Vector3 b, Vector3 c, Material material)
        {
            A = a; B = b; C = c; Material = material;
        }
        internal Vector3 Normal => Vector3.Cross(B - A, C - A).normalized;
        internal float ProjectedArea => Vector3.Cross(B - A, C - A).y * .5f;

        internal bool Height(Vector2 p, out float height)
        {
            var ab = B - A; var ac = C - A;
            var dx = p.x - A.x; var dz = p.y - A.z;
            float det = ab.x * ac.z - ab.z * ac.x;
            height = 0;
            if (Mathf.Abs(det) < .000001f) return false;
            float u = (dx * ac.z - dz * ac.x) / det;
            float v = (ab.x * dz - ab.z * dx) / det;
            if (u < -.00003f || v < -.00003f || u + v > 1.00003f) return false;
            height = A.y + u * ab.y + v * ac.y;
            return true;
        }
    }

    internal static class Surface
    {
        internal const float Width = 90, Depth = 100, CoreX = 72, CoreZ = 80;
        internal static readonly Vector3 Origin = new Vector3(-936, 0, -625);
        internal static bool Inside(Vector3 p) => Mathf.Abs(p.x) <= Width && Mathf.Abs(p.z) <= Depth;
        internal static (Face face, float y) Sample(List<Face> faces, Vector3 p)
        {
            var xz = new Vector2(p.x,p.z);
            foreach (var face in faces)
                if (face.Height(xz, out var y)) return (face, y);
            throw new InvalidOperationException("Missing terrain at " + p);
        }

        // Cut the rectangular hole in the saved triangles. Exterior fragments
        // stay on their original planes, with their original material.
        internal static List<Face> Cut(List<Face> source, List<Face> interior = null, float w = Width, float d = Depth)
        {
            var result = new List<Face>();
            foreach (var f in source)
            {
                if (Outside(f.A,f.B,f.C,w,d)) { result.Add(f); continue; }
                var poly = new List<Vector3>{f.A,f.B,f.C};
                for (int side=0; side<4 && poly.Count>0; side++)
                {
                    var outer = Clip(poly, side, false,w,d);
                    for (int i=1;i+1<outer.Count;i++)
                    {
                        var fragment = new Face(outer[0],outer[i],outer[i+1],f.Material);
                        if (fragment.ProjectedArea > .000001f) result.Add(fragment);
                    }
                    poly = Clip(poly, side, true,w,d);
                }
                if(interior!=null)
                    for(int i=1;i+1<poly.Count;i++) Add(interior,poly[0],poly[i],poly[i+1],f.Material);
            }
            return result;
        }

        static bool Outside(Vector3 a,Vector3 b,Vector3 c,float w,float d)
        {
            for(int side=0;side<4;side++)
                if(Distance(a,side,w,d)<=0 && Distance(b,side,w,d)<=0 && Distance(c,side,w,d)<=0) return true;
            return false;
        }
        static float Distance(Vector3 p,int side,float w,float d)
        {
            switch(side) {
                case 0: return w+p.x;
                case 1: return w-p.x;
                case 2: return d+p.z;
                default: return d-p.z;
            }
        }
        static List<Vector3> Clip(List<Vector3> input,int side,bool inside,float w,float d)
        {
            var result = new List<Vector3>();
            var a=input[input.Count-1]; float da=Distance(a,side,w,d);
            foreach(var b in input)
            {
                float db=Distance(b,side,w,d);
                if(da*db<0)
                {
                    var p=Vector3.LerpUnclamped(a,b,da/(da-db));
                    if(side<2) p.x=side==0?-w:w;
                    else p.z=side==2?-d:d;
                    result.Add(p);
                }
                if(inside ? db>=0 : db<=0) result.Add(b);
                a=b; da=db;
            }
            return result;
        }

        // Invert the rejected cut only to recover its grass substrate. The
        // new control points and rock exposures are independent of this profile.
        internal static float Recover(Vector3 p)
        {
            float axis=-.24f*p.z+3*Mathf.Sin(p.z*.065f)+1.5f*Mathf.Sin(p.z*.14f);
            float u=p.x-axis;
            if(u<=-34 || u>=78 || Mathf.Abs(p.z)>=62) return p.y;
            float w=1-Mathf.SmoothStep(0,1,(Mathf.Abs(p.z)/62-.60f)/.40f);
            float shape=u<-9?.13f*Mathf.SmoothStep(0,1,(u+34)/25):
                u<14?Mathf.Lerp(.13f,1,(u+9)/23):
                u<25?Mathf.Lerp(1,.88f,(u-14)/11):.88f*(1-Mathf.SmoothStep(0,1,(u-25)/53));
            return Mathf.Min(36,p.y+16*shape*w);
        }

        internal static float Radius(Vector3 p)=>new Vector2(p.x/CoreX,p.z/CoreZ).magnitude;

        // Where the sculpt converges onto the saved hillside, resolve both
        // triangulations. Interpolate only the sculpt displacement over each
        // source plane. This avoids narrow stretched fans at a diagonal break.
        internal static List<Face> FitPeriphery(List<Face> core,List<Face> ground)
        {
            var result=new List<Face>();
            foreach(var tri in core)
            {
                if(Mathf.Max(Radius(tri.A),Radius(tri.B),Radius(tri.C))<.78f) {result.Add(tri);continue;}
                Vector3 Displacement(Vector3 p) {p.y-=Sample(ground,p).y;return p;}
                var delta=new Face(Displacement(tri.A),Displacement(tri.B),Displacement(tri.C),tri.Material);
                foreach(var f in ground)
                {
                    if(Mathf.Max(tri.A.x,tri.B.x,tri.C.x)<Mathf.Min(f.A.x,f.B.x,f.C.x) ||
                       Mathf.Min(tri.A.x,tri.B.x,tri.C.x)>Mathf.Max(f.A.x,f.B.x,f.C.x) ||
                       Mathf.Max(tri.A.z,tri.B.z,tri.C.z)<Mathf.Min(f.A.z,f.B.z,f.C.z) ||
                       Mathf.Min(tri.A.z,tri.B.z,tri.C.z)>Mathf.Max(f.A.z,f.B.z,f.C.z)) continue;
                    var poly=new List<Vector3>{tri.A,tri.B,tri.C};
                    var prev=f.C;
                    foreach(var next in new[]{f.A,f.B,f.C})
                    {
                        if(poly.Count==0) break;
                        float Side(Vector3 p)=>(next.z-prev.z)*(p.x-prev.x)-(next.x-prev.x)*(p.z-prev.z);
                        var cut=new List<Vector3>(); var a=poly.Last(); float da=Side(a);
                        foreach(var b in poly)
                        {
                            float db=Side(b);
                            if(da*db<0) cut.Add(Vector3.LerpUnclamped(a,b,da/(da-db)));
                            if(db>=0) cut.Add(b);
                            a=b; da=db;
                        }
                        poly=cut; prev=next;
                    }
                    var n=f.Normal; var dn=Vector3.Cross(delta.B-delta.A,delta.C-delta.A);
                    for(int i=0;i<poly.Count;i++)
                    {
                        var p=poly[i];
                        float dy=delta.A.y-(dn.x*(p.x-delta.A.x)+dn.z*(p.z-delta.A.z))/dn.y;
                        float bed=f.A.y-(n.x*(p.x-f.A.x)+n.z*(p.z-f.A.z))/n.y;
                        float r=Radius(p);
                        dy*=1-Mathf.SmoothStep(0,1,(r-.84f)/.075f);
                        p.y=Mathf.Lerp(p.y,bed+dy,Mathf.SmoothStep(0,1,(r-.78f)/.09f)); poly[i]=p;
                    }
                    for(int i=1;i+1<poly.Count;i++) Add(result,poly[0],poly[i],poly[i+1],tri.Material);
                }
            }
            return result;
        }

        // Keep the original triangulation beyond the sculpt's elliptical
        // footprint. Along this polygon the displacement is already zero.
        internal static List<Face> Embed(List<Face> core,List<Face> ground,Material turf)
        {
            var boundary=Enumerable.Range(0,12).Select(i=>{
                float angle=i*Mathf.PI/6;
                return new Vector2(.96f*CoreX*Mathf.Cos(angle),.96f*CoreZ*Mathf.Sin(angle));
            }).ToArray();
            List<Face> Partition(List<Face> faces,bool keepInside)
            {
                var result=new List<Face>();
                foreach(var f in faces)
                {
                    var mat=f.Material;
                    if(!keepInside && (mat.name.Contains("Stone") || mat.name.Contains("Bedrock"))) mat=turf;
                    float Side(int i,Vector3 p)
                    {
                        var a=boundary[i];var b=boundary[(i+1)%boundary.Length];
                        return (b.x-a.x)*(p.z-a.y)-(b.y-a.y)*(p.x-a.x);
                    }
                    bool rejected=false;
                    for(int i=0;i<boundary.Length;i++)
                        if(Side(i,f.A)<=0 && Side(i,f.B)<=0 && Side(i,f.C)<=0) { rejected=true;break; }
                    if(rejected) {if(!keepInside) result.Add(new Face(f.A,f.B,f.C,mat));continue;}
                    var poly=new List<Vector3>{f.A,f.B,f.C};
                    for(int i=0;i<boundary.Length && poly.Count>0;i++)
                    {
                        var inner=new List<Vector3>(); var outer=new List<Vector3>();
                        var a=poly.Last();float da=Side(i,a);
                        foreach(var b in poly)
                        {
                            float db=Side(i,b);
                            if(da*db<0)
                            {
                                var p=Vector3.LerpUnclamped(a,b,da/(da-db)); inner.Add(p);outer.Add(p);
                            }
                            if(db>=0) inner.Add(b);
                            if(db<=0) outer.Add(b);
                            da=db; a=b;
                        }
                        if(!keepInside) Emit(outer);
                        poly=inner;
                    }
                    if(keepInside) Emit(poly);
                    void Emit(List<Vector3> loop)
                    {
                        for(int k=1;k+1<loop.Count;k++) Add(result,loop[0],loop[k],loop[k+1],mat);
                    }
                }
                return result;
            }
            var interior=Partition(core,true);
            var result=FitPeriphery(interior,ground);
            result.AddRange(Partition(ground,false));
            return result;
        }

        internal static void Add(List<Face> faces,Vector3 a,Vector3 b,Vector3 c,Material m)
        {
            var f=new Face(a,b,c,m);
            if (Mathf.Abs(f.ProjectedArea)<.000001f) return;
            faces.Add(f.ProjectedArea>0?f:new Face(a,c,b,m));
        }
    }
}
