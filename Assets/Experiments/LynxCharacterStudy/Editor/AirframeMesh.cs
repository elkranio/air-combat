using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LynxCharacterStudy
{
    // Geometry is sculpted in the established chassis frame, +Z nose and +Y roof.
    internal sealed class AirframeMesh
    {
        internal enum Paint { Hull, Wing, Dark, Glass, Mark }
        readonly List<Vector3>[] vertices=Enumerable.Range(0,5).Select(_=>new List<Vector3>()).ToArray();

        void Triangle(Paint paint,Vector3 a,Vector3 b,Vector3 c)
        {
            if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-12f) throw new InvalidOperationException("Collapsed facet");
            var list=vertices[(int)paint]; list.Add(a);list.Add(b);list.Add(c);
        }
        static Vector3 Centre(Vector3[] ring)=>ring.Aggregate(Vector3.zero,(a,b)=>a+b)/ring.Length;

        void Shell(Vector3[][] rings,Func<int,int,Paint> skin,Paint start,Paint end,bool closeStart=true,bool closeEnd=true)
        {
            var first=rings[0];var last=rings.Last();
            var capNormal=Vector3.Cross(first[1]-first[0],first[2]-first[0]);
            bool reverse=Vector3.Dot(capNormal,Centre(last)-Centre(first))<0;
            void Emit(Paint m,Vector3 a,Vector3 b,Vector3 c)
            {
                if(reverse) Triangle(m,a,c,b); else Triangle(m,a,b,c);
            }
            for(int j=0;j<first.Length;j++)
            {
                int k=(j+1)%first.Length;
                if(closeStart) Emit(start,Centre(first),first[k],first[j]);
                if(closeEnd) Emit(end,Centre(last),last[j],last[k]);
                for(int i=0;i<rings.Length-1;i++)
                {
                    var r=rings[i];var s=rings[i+1];var m=skin(i,j);
                    Emit(m,r[j],r[k],s[k]); Emit(m,r[j],s[k],s[j]);
                }
            }
        }

        // Sections are (Z, half breadth, keel Y, roof Y). The chine separates
        // broad roof facets from the narrow lower skin in a banking view.
        static Vector3[] Section(float x,Vector4 p)
        {
            float mid=Mathf.Lerp(p.z,p.w,.43f);
            Vector3 V(float h,float y)=>new Vector3(x+h*p.y,y,p.x);
            return new[]{V(1,mid),V(.63f,Mathf.Lerp(mid,p.w,.8f)),V(.16f,p.w),V(-.16f,p.w),
                V(-.63f,Mathf.Lerp(mid,p.w,.8f)),V(-1,mid),V(-.55f,p.z),V(.55f,p.z)};
        }
        internal void Body(float x,Paint m,params Vector4[] profile)
        {
            Shell(profile.Select(p=>Section(x,p)).ToArray(),(i,j)=>m,m,m);
        }
        internal void Cockpit(float z,float length,float width,float baseY,float rise)
        {
            Vector4 P(float t,float w,float y)=>new Vector4(z+t*length,width*w,baseY-.15f,baseY+y*rise);
            var shape=new[]{P(-.52f,.18f,.18f),P(-.33f,.92f,.84f),P(-.05f,1,1),P(.26f,.76f,.83f),P(.5f,.07f,.13f)};
            Shell(shape.Select(p=>Section(0,p)).ToArray(),(i,j)=>i==0?Paint.Hull:Paint.Glass,Paint.Hull,Paint.Glass);
        }
        // Each blade is lofted across span. Stations specify X, Y, leading and trailing Z.
        // A broad cambered upper facet and a thin trailing edge survive the side view.
        internal void Blade(float thickness,int accentBay,params Vector4[] stations)
        {
            var dir=stations.Last()-stations.First();
            var up=new Vector3(-dir.y,dir.x,0).normalized;
            if(up.y<0)up=-up;
            var rings=stations.Select((p,i)=>{
                var lead=new Vector3(p.x,p.y,p.z);var trail=new Vector3(p.x,p.y,p.w);
                float t=thickness*Mathf.Lerp(1,.31f,i/(float)(stations.Length-1));
                return new[]{lead,Vector3.Lerp(lead,trail,.35f)+up*t,trail,Vector3.Lerp(lead,trail,.5f)-up*t*.58f};
            }).ToArray();
            Shell(rings,(i,j)=>i==accentBay?Paint.Mark:Paint.Wing,Paint.Wing,accentBay==rings.Length-2?Paint.Mark:Paint.Wing);
        }
        internal void Exhaust(float sign,float shoulder,float inletZ,float radius,float height)
        {
            // An annular exit and recessed graphite throat surround each stock flame origin.
            float x=sign*1.3f;
            Vector3[] Ring(float z,float cx,float w,float h,float y)=>Enumerable.Range(0,8).Select(i=>{
                float a=(i+.5f)*Mathf.PI/4;
                return new Vector3(cx+w*Mathf.Cos(a),y+h*Mathf.Sin(a),z);
            }).ToArray();
            var exit=Ring(-6.19f,x,radius*.84f,height*.82f,-.16f);
            var lip=Ring(-6.19f,x,radius*.64f,height*.61f,-.16f);
            var throat=Ring(-5.85f,x,radius*.52f,height*.48f,-.16f);
            var outer=new[]{exit,Ring(-5.75f,x,radius,height,-.14f),
                Ring(-3.85f,x+sign*.09f,radius*1.10f,height*1.23f,-.06f),
                Ring(inletZ-.36f,sign*shoulder,radius*.87f,height*.99f,-.075f),
                Ring(inletZ,sign*shoulder,radius*.77f,height*.82f,-.10f)};
            Shell(outer,(i,j)=>i==0?Paint.Dark:Paint.Hull,Paint.Dark,Paint.Dark,false,true);
            for(int j=0;j<8;j++)
            {
                int k=(j+1)%8;
                Triangle(Paint.Wing,exit[j],lip[j],lip[k]);Triangle(Paint.Wing,exit[j],lip[k],exit[k]);
                Triangle(Paint.Dark,lip[j],throat[j],throat[k]);Triangle(Paint.Dark,lip[j],throat[k],lip[k]);
                Triangle(Paint.Dark,Centre(throat),throat[k],throat[j]);
            }
        }
        // Raised shoulder lip folds over a dark, forward-facing inlet.
        internal void Scoop(float sign)
        {
            Vector3 V(float x,float y,float z)=>new Vector3(sign*x,y,z);
            var aft=new[]{V(.88f,.32f,-3.45f),V(.98f,.54f,-3.45f),V(1.40f,.38f,-3.72f),V(1.46f,.22f,-3.72f)};
            var lip=new[]{V(.91f,.40f,.85f),V(1.01f,.69f,1.18f),V(1.59f,.51f,.70f),V(1.70f,.25f,.37f)};
            Shell(new[]{aft,lip},(i,j)=>Paint.Hull,Paint.Hull,Paint.Dark);
        }
        internal void Mounts()
        {
            foreach(float s in new[]{-1f,1f})
                Body(s*1.35f,Paint.Dark,new Vector4(-.95f,.19f,-.31f,-.01f),
                    new Vector4(.85f,.22f,-.32f,.03f),new Vector4(2.28f,.09f,-.20f,-.04f));
            Body(0,Paint.Dark,new Vector4(-.70f,.21f,-.5f,-.28f),new Vector4(1.7f,.17f,-.71f,-.25f),
                new Vector4(2.1f,.10f,-.55f,-.22f));
        }
        internal Mesh[] Bake(string name)
        {
            return vertices.Select((list,i)=>{
                var m=new Mesh{name=name+"_"+(Paint)i};
                m.SetVertices(list);m.SetTriangles(Enumerable.Range(0,list.Count).ToArray(),0);
                m.RecalculateNormals();m.RecalculateBounds();return m;
            }).ToArray();
        }
    }
}
