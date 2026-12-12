#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Mineral glazes on the existing rock atlas. The authoring strokes are in
    // world units and cross any number of facets. The UV raster only locates
    // surface samples. It does not choose a tint per triangle.
    static class M01RockColor02Paint
    {
        readonly struct Glaze
        {
            readonly float x, band, width, length, slant;
            readonly Vector3 tint;

            public Glaze(float x,float band,float width,float length,float slant,float r,float g,float b)
            {
                this.x=x;this.band=band;this.width=width;this.length=length;this.slant=slant;
                tint=new Vector3(r,g,b);
            }

            public Vector3 At(Vector3 p)
            {
                float v=p.z+.78f*(p.y-78)-band;
                float u=(p.x-x-slant*v)/width;
                float r=u*u+v*v/(length*length);
                float support=Mathf.Max(0,1-r);
                return tint*(support*support);
            }
        }

        // A: almost the original mineral gray. A little warmth through the
        // main mass, a weak gray-blue thread crossing the subsidiary volume.
        static readonly Glaze[] Natural =
        {
            new(1163,281,55,106,-.16f,3.8f,1.9f,-1.7f),
            new(1193,224,40,115,.13f,-2.1f,-.2f,2.4f),
            new(1136,194,44,74,-.08f,-1.4f,.1f,2.0f)
        };

        // B: buff silicate across the broad diagonal mass. Slate-gray
        // returns taper into it, with a second smaller band lower down.
        static readonly Glaze[] Painterly =
        {
            new(1157,279,61,115,-.19f,9.2f,4.9f,-1.7f),
            new(1202,253,57,99,.29f,-4.2f,.4f,4.1f),
            new(1217,313,42,99,-.22f,7.1f,4.7f,.4f),
            new(1163,168,67,113,-.21f,5.5f,3.8f,-.8f),
            new(1125,231,44,114,.18f,-2.9f,.2f,3.6f)
        };

        // C: a cooler mushroom-gray body and a cream/feldspar focal return.
        // Keep the edge by the aircraft and the upper left quieter.
        static readonly Glaze[] Directed =
        {
            new(1162,255,86,145,-.12f,-2.4f,-1.7f,1.9f),
            new(1206,234,43,91,-.16f,13.0f,10.4f,6.0f),
            new(1136,223,56,109,.21f,-3.9f,-1.1f,2.8f),
            new(1158,174,55,80,-.28f,4.7f,2.5f,2.5f),
            new(1210,301,43,78,-.20f,-2.7f,-2.0f,.9f)
        };

        public readonly struct Sample
        {
            public readonly int Pixel;
            public readonly Vector3 Point;
            public Sample(int pixel,Vector3 point){Pixel=pixel;Point=point;}
        }

        static float Roll(float a,float b,float value)
        {
            float t=Mathf.Clamp01((value-a)/(b-a));
            return t*t*(3-2*t);
        }

        static float Envelope(Vector3 p) =>
            Roll(1098,1141,p.x)*(1-Roll(1230,1255,p.x)) *
            Roll(93,143,p.y)*(1-Roll(319,401,p.y)) *
            Roll(-73,-7,p.z)*(1-Roll(210,308,p.z));

        public static Sample[] Raster(Mesh mesh,int width,int height)
        {
            var points=mesh.vertices;
            var uv=mesh.uv;
            var indices=mesh.GetTriangles(0);
            var samples=new Dictionary<int,Vector3>();
            var scale=new Vector2(width,height);
            for(int i=0;i<indices.Length;i+=3)
            {
                int ia=indices[i],ib=indices[i+1],ic=indices[i+2];
                Vector3 a=points[ia],b=points[ib],c=points[ic];
                if(Mathf.Max(a.y,b.y,c.y)<=93 || Mathf.Min(a.y,b.y,c.y)>=401 ||
                   Mathf.Max(a.x,b.x,c.x)<=1098 || Mathf.Min(a.x,b.x,c.x)>=1255 ||
                   Mathf.Max(a.z,b.z,c.z)<=-73 || Mathf.Min(a.z,b.z,c.z)>=308 ||
                   uv[ia].x<=.5f || uv[ib].x<=.5f || uv[ic].x<=.5f ||
                   uv[ia].y<=.5f || uv[ib].y<=.5f || uv[ic].y<=.5f ||
                   Vector3.Cross(b-a,c-a).y<=0) continue;
                Vector2 pa=Vector2.Scale(uv[ia],scale),pb=Vector2.Scale(uv[ib],scale),pc=Vector2.Scale(uv[ic],scale);
                Vector2 e=pb-pa,f=pc-pa;
                float det=e.x*f.y-e.y*f.x;
                if(Mathf.Abs(det)<1e-5f) continue;
                int x0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(pa.x,pb.x,pc.x)-.5f));
                int x1=Mathf.Min(width-1,Mathf.FloorToInt(Mathf.Max(pa.x,pb.x,pc.x)-.5f));
                int y0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(pa.y,pb.y,pc.y)-.5f));
                int y1=Mathf.Min(height-1,Mathf.FloorToInt(Mathf.Max(pa.y,pb.y,pc.y)-.5f));
                for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                {
                    Vector2 q=new Vector2(x+.5f,y+.5f)-pa;
                    float u=(q.x*f.y-q.y*f.x)/det,v=(e.x*q.y-e.y*q.x)/det;
                    if(u<0 || v<0 || u+v>1) continue;
                    Vector3 p=a+u*(b-a)+v*(c-a);
                    if(Envelope(p)>0) samples[x+y*width]=p;
                }
            }
            var result=new Sample[samples.Count];
            int next=0;
            foreach(var pair in samples)result[next++]=new Sample(pair.Key,pair.Value);
            return result;
        }

        public static Texture2D Bake(Texture source,Sample[] samples,int variant)
        {
            // Keep the source atlas dimensions, sampler and original base-color
            // signal. Only the selected rock texels receive a signed sRGB glaze.
            var target=new Texture2D(source.width,source.height,TextureFormat.RGBA32,source.mipmapCount>1,false)
            {
                name=$"ROCK_COLOR02 {variant} / local atlas",hideFlags=HideFlags.DontSave,
                wrapModeU=source.wrapModeU,wrapModeV=source.wrapModeV,
                filterMode=source.filterMode,anisoLevel=source.anisoLevel,mipMapBias=source.mipMapBias
            };
            var previous=RenderTexture.active;
            bool previousSrgb=GL.sRGBWrite;
            var temp=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,temp);
                RenderTexture.active=temp;
                target.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                var pixels=target.GetPixels32();
                var glazes=variant==0?Natural:variant==1?Painterly:Directed;
                foreach(var sample in samples)
                {
                    Vector3 tint=Vector3.zero;
                    foreach(var glaze in glazes)tint+=glaze.At(sample.Point);
                    tint*=Envelope(sample.Point);
                    var p=pixels[sample.Pixel];
                    pixels[sample.Pixel]=new Color32(Add(p.r,tint.x),Add(p.g,tint.y),Add(p.b,tint.z),p.a);
                }
                target.SetPixels32(pixels);
                target.Apply(true,true);
                return target;
            }
            catch
            {
                Object.Destroy(target);
                throw;
            }
            finally
            {
                GL.sRGBWrite=previousSrgb;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(temp);
            }
        }

        static byte Add(byte value,float offset)=>(byte)Mathf.Clamp(Mathf.RoundToInt(value+offset),0,255);
    }
}
#endif
