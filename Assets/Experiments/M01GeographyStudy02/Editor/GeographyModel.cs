using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace M01GeographyStudy02
{
    [Serializable]
    internal sealed class Landform
    {
        public string name;
        public float x,z,width,length,yaw,height,plateau;
        private float cos,sin;

        internal void Prepare()
        {
            if(width<=0 || length<=0 || plateau<0 || plateau>=.85f)
                throw new InvalidDataException($"Invalid landform {name}.");
            cos=Mathf.Cos(yaw*Mathf.Deg2Rad);
            sin=Mathf.Sin(yaw*Mathf.Deg2Rad);
        }

        internal float Sample(Vector2 p)
        {
            var dx=p.x-x;
            var dz=p.y-z;
            if(Mathf.Abs(dx)>width+length || Mathf.Abs(dz)>width+length) return 0;
            var u=(dx*cos-dz*sin)/width;
            var v=(dx*sin+dz*cos)/length;
            var r2=u*u+v*v;
            if(r2>=1) return 0;
            float t=(Mathf.Sqrt(r2)-plateau)/(1f-plateau);
            return height*(1f-Mathf.SmoothStep(0f,1f,t));
        }
    }

    [Serializable]
    internal sealed class Ridgeline
    {
        public string name;
        public float width,oppositeWidth;
        public float[] spine; // Repeated world X, world Z, height.
        private Segment[] segments;
        private Rect extent;

        internal void Prepare()
        {
            if(spine==null || spine.Length<6 || spine.Length%3!=0 || width<=0 || oppositeWidth<=0)
                throw new InvalidDataException($"Invalid ridgeline {name}.");
            segments=new Segment[spine.Length/3-1];
            var min=new Vector2(spine[0],spine[1]);
            var max=min;
            for(int i=0;i<segments.Length;i++)
            {
                var a=new Vector2(spine[i*3],spine[i*3+1]);
                var b=new Vector2(spine[i*3+3],spine[i*3+4]);
                segments[i]=new Segment(a,b,spine[i*3+2],spine[i*3+5]);
                min=Vector2.Min(min,b);
                max=Vector2.Max(max,b);
            }
            float padding=Mathf.Max(width,oppositeWidth);
            extent=Rect.MinMaxRect(min.x-padding,min.y-padding,max.x+padding,max.y+padding);
        }

        internal float Sample(Vector2 p)
        {
            if(!extent.Contains(p)) return 0;
            float distance=float.PositiveInfinity, height=0, side=0;
            foreach(var segment in segments)
            {
                float t=Mathf.Clamp01(Vector2.Dot(p-segment.Start,segment.Axis)*segment.InvLengthSquared);
                var delta=p-(segment.Start+t*segment.Axis);
                if(delta.sqrMagnitude>=distance) continue;
                distance=delta.sqrMagnitude;
                height=Mathf.Lerp(segment.HeightA,segment.HeightB,t);
                side=Vector2.Dot(delta,segment.Normal);
            }
            float offset=Mathf.Sqrt(distance)/(side<0 ? width : oppositeWidth);
            return height*(1f-Mathf.SmoothStep(0,1,offset));
        }

        internal void AddSamples(Rect rect,float spacing,Action<Vector2> add)
        {
            if(!extent.Overlaps(rect)) return;
            foreach(var s in segments)
            {
                // Crest, both shoulders and toes establish a local direction for the triangulation.
                int steps=Mathf.CeilToInt(s.Axis.magnitude/spacing);
                foreach(float fraction in new[]{-.74f,-.41f,-.18f,0f,.20f,.45f,.77f})
                {
                    var shift=s.Normal*fraction*(fraction<0 ? width : oppositeWidth);
                    var start=s.Start+shift;
                    var end=start+s.Axis;
                    if(Mathf.Max(start.x,end.x)<rect.xMin || Mathf.Min(start.x,end.x)>rect.xMax ||
                        Mathf.Max(start.y,end.y)<rect.yMin || Mathf.Min(start.y,end.y)>rect.yMax) continue;
                    for(int i=0;i<=steps;i++) add(start+s.Axis*((float)i/steps));
                }
            }
        }

        private readonly struct Segment
        {
            internal readonly Vector2 Start,Axis,Normal;
            internal readonly float HeightA,HeightB,InvLengthSquared;

            internal Segment(Vector2 a,Vector2 b,float h0,float h1)
            {
                Start=a;
                Axis=b-a;
                if(Axis.sqrMagnitude<.01f) throw new InvalidDataException("A ridgeline has repeated points.");
                Normal=new Vector2(Axis.y,-Axis.x).normalized;
                InvLengthSquared=1f/Axis.sqrMagnitude;
                HeightA=h0;
                HeightB=h1;
            }
        }
    }

    [Serializable]
    internal sealed class Density
    {
        public float x,z,radius,spacing;
    }

    [Serializable]
    internal sealed class LocalControl
    {
        public float x,z,radius,height;
    }

    [Serializable]
    internal sealed class GeographyPlan
    {
        public int seed;
        public float spacing=23;
        public float minHeight=-15,maxHeight=60;
        // Opt-in per plan; zero preserves the historical D/E clamp.
        public float heightCompressionStart;
        // F-COLOR01: muted high meadow instead of broad bright verge caps.
        public bool softHighMeadow;
        public Landform[] masses=Array.Empty<Landform>();
        public Ridgeline[] ridges=Array.Empty<Ridgeline>();
        public Density[] density=Array.Empty<Density>();
    }

    [Serializable]
    internal sealed class SectorEdit
    {
        public float feather=90;
        public Landform[] masses=Array.Empty<Landform>();
        public Ridgeline[] ridges=Array.Empty<Ridgeline>();
        public LocalControl[] controls=Array.Empty<LocalControl>();
        public Density[] density=Array.Empty<Density>();
        public BedrockCut[] bedrock=Array.Empty<BedrockCut>();
    }

    // Authored east-facing erosion of an existing ridge, not an additive rock mesh.
    [Serializable]
    internal sealed class BedrockCut
    {
        public string name;
        public float x,z,halfLength,depth,lean;
        private static readonly float[] CrossSections={-34,-22,-9,3,14,25,44,65,78};

        internal void Validate(Rect sector)
        {
            if(halfLength<24 || halfLength>100 || depth<3 || depth>18 || Mathf.Abs(lean)>.6f ||
               !sector.Contains(new Vector2(x-Mathf.Abs(lean)*halfLength-45,z-halfLength-12)) ||
               !sector.Contains(new Vector2(x+Mathf.Abs(lean)*halfLength+90,z+halfLength+12)))
                throw new InvalidDataException("Invalid or boundary-crossing bedrock cut: "+name);
        }

        private float Axis(float worldZ)
        {
            float dz=worldZ-z;
            return x+lean*dz+3f*Mathf.Sin(dz*.065f)+1.5f*Mathf.Sin(dz*.14f);
        }
        private float Weight(float worldZ)
        {
            float a=Mathf.Abs(worldZ-z)/halfLength;
            return 1f-Mathf.SmoothStep(0f,1f,(a-.60f)/.40f);
        }
        internal float Sample(Vector2 p)
        {
            float w=Weight(p.y);
            if(w<=0) return 0;
            float u=p.x-Axis(p.y);
            if(u<=-34 || u>=78) return 0;
            // Lower the crest gently, cut a steep face, then recover gradually at the toe.
            float shape;
            if(u<-9) shape=.13f*Mathf.SmoothStep(0f,1f,(u+34)/25f);
            else if(u<14) shape=Mathf.Lerp(.13f,1f,(u+9)/23f);
            else if(u<25) shape=Mathf.Lerp(1f,.88f,(u-14)/11f);
            else shape=.88f*(1f-Mathf.SmoothStep(0f,1f,(u-25)/53f));
            return -depth*shape*w;
        }
        internal void AddSamples(Rect rect,Action<Vector2> add)
        {
            if(!rect.Overlaps(Rect.MinMaxRect(x-110,z-halfLength,x+140,z+halfLength))) return;
            int count=Mathf.CeilToInt(2*halfLength/12f);
            for(int i=0;i<=count;i++)
            {
                float worldZ=Mathf.Lerp(z-halfLength,z+halfLength,i/(float)count);
                float axis=Axis(worldZ);
                foreach(float u in CrossSections) add(new Vector2(axis+u,worldZ));
            }
        }
        // Slots in GeographyMesh.MaterialIds. Only the exposed descending face is stone.
        internal int MaterialSlot(Vector3 p,Vector3 normal,float exposure)
        {
            float w=Weight(p.z);
            if(w<.18f || p.y<2f || normal.x<.12f) return -1;
            float u=p.x-Axis(p.z);
            float breakLine=2.5f*Mathf.Sin((p.z-z)*.12f);
            if(w>.45f && u>-8+breakLine && u<17+breakLine && normal.y<.955f && normal.x>.23f)
                return normal.y<.90f && exposure>.83f ? 5 : 4;
            if(u>-16+breakLine && u<29+breakLine && normal.y<.985f) return 6;
            return -1;
        }
    }

    [Serializable]
    internal sealed class Transition
    {
        public float width=85;
        // [distance from start, height delta] pairs along the shared border.
        public float[] profile={0,0,800,0};

        internal void Validate()
        {
            if(width<20 || width>230 || profile==null || profile.Length<4 || profile.Length%2!=0 ||
                profile[0]!=0 || profile[profile.Length-2]!=800)
                throw new InvalidDataException("A transition requires a width of 20–230 and a profile spanning 0–800.");
            for(int i=2;i<profile.Length;i+=2)
                if(profile[i]<=profile[i-2]) throw new InvalidDataException("Transition distances must increase.");
        }

        internal float Sample(Vector2 p,Vector2 start,Vector2 end)
        {
            var axis=(end-start).normalized;
            var offset=p-start;
            var along=Vector2.Dot(offset,axis);
            var cross=Mathf.Abs(offset.x*axis.y-offset.y*axis.x);
            if(along<=0 || along>=800 || cross>=width) return 0;
            int i=2;
            while(profile[i]<along) i+=2;
            var height=Mathf.Lerp(profile[i-1],profile[i+1],Mathf.InverseLerp(profile[i-2],profile[i],along));
            var ends=Mathf.SmoothStep(0,1,Mathf.Min(along,800-along)/55f);
            return height*ends*(1f-Mathf.SmoothStep(0,1,cross/width));
        }
    }

    [Serializable]
    internal sealed class AppliedGeography
    {
        public GeographyPlan geography;
        public SectorEdit[] sectors = Enumerable.Range(0,4).Select(_=>new SectorEdit()).ToArray();
        public Transition[] seams = Enumerable.Range(0,4).Select(_=>new Transition()).ToArray();

        internal void Prepare()
        {
            if(geography==null || geography.spacing<14 || geography.spacing>32 ||
                geography.minHeight>0 || geography.maxHeight<0 || geography.maxHeight>66 ||
                sectors.Length!=4 || seams.Length!=4)
                throw new InvalidDataException("Check geography bounds, sample spacing and sector data.");
            PrepareRegion(geography.masses,geography.ridges,geography.density);
            foreach(var sector in sectors)
            {
                if(sector.feather<24 || sector.feather>230 || sector.controls.Any(c=>c.radius<12))
                    throw new InvalidDataException("Sector feather must be 24–230 and control radii at least 12.");
                PrepareRegion(sector.masses,sector.ridges,sector.density);
                foreach(var cut in sector.bedrock ?? Array.Empty<BedrockCut>())
                    cut.Validate(GeographyLayout.Sectors[Array.IndexOf(sectors,sector)]);
            }
            foreach(var edge in seams) edge.Validate();
        }

        private static void PrepareRegion(IEnumerable<Landform> masses,IEnumerable<Ridgeline> ridges,IEnumerable<Density> density)
        {
            foreach(var mass in masses) mass.Prepare();
            foreach(var ridge in ridges) ridge.Prepare();
            if(density.Any(d=>d.radius<24 || d.spacing<10 || d.spacing>32))
                throw new InvalidDataException("Density needs a radius of at least 24 and spacing of 10–32.");
        }
    }

    internal static class GeographyLayout
    {
        internal const int TileSize=260;
        internal const int SectorSize=800;
        internal static readonly Rect Area=Rect.MinMaxRect(-2000,-2000,3200,3200);
        internal static readonly string[] SectorIds={"SW","SE","NW","NE"};
        internal static readonly string[] SeamIds={"SW-SE","NW-NE","SW-NW","SE-NE"};
        internal static readonly Rect[] Sectors={
            new Rect(-1040,-1160,800,800), new Rect(-240,-1160,800,800),
            new Rect(-1040,-360,800,800), new Rect(-240,-360,800,800)
        };
        internal static readonly (Vector2 start,Vector2 end)[] Seams={
            (new Vector2(-240,-1160),new Vector2(-240,-360)),
            (new Vector2(-240,-360),new Vector2(-240,440)),
            (new Vector2(-1040,-360),new Vector2(-240,-360)),
            (new Vector2(-240,-360),new Vector2(560,-360))
        };

        internal static int Owner(Vector2 p)
        {
            for(int i=0;i<Sectors.Length;i++) if(Sectors[i].Contains(p)) return i;
            return -1;
        }

        internal static IEnumerable<Rect> Tiles()
        {
            var x=Enumerable.Range(0,21).Select(i=>Area.xMin+i*TileSize)
                .Concat(new[]{-1040f,-240f,560f}).Distinct().OrderBy(i=>i).ToArray();
            var z=Enumerable.Range(0,21).Select(i=>Area.yMin+i*TileSize)
                .Concat(new[]{-1160f,-360f,440f}).Distinct().OrderBy(i=>i).ToArray();
            for(int j=1;j<z.Length;j++)
                for(int i=1;i<x.Length;i++)
                    yield return Rect.MinMaxRect(x[i-1],z[j-1],x[i],z[j]);
        }

        internal static Vector3 Origin(Rect rect)=>new Vector3(rect.xMin,0,rect.yMin);
        internal static string TileName(Rect rect)=>$"Ground {rect.xMin:0} {rect.yMin:0}";
        internal static string BankName(Rect rect)
        {
            int sector=Owner(rect.center);
            return sector<0 ? "Country" : SectorIds[sector];
        }

        internal static Rect Band(int seam,float width)
        {
            var (a,b)=Seams[seam];
            return a.x==b.x ? Rect.MinMaxRect(a.x-width,a.y,a.x+width,b.y):
                Rect.MinMaxRect(a.x,a.y-width,b.x,a.y+width);
        }
    }
}
