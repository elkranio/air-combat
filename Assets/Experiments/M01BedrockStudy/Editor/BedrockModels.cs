using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01BedrockStudy
{
    [Serializable] internal sealed class Course
    {
        public Vector3[] points;
        public string first, second;
    }
    [Serializable] internal sealed class Block
    {
        public Vector2 site, drift;
        public float lift, bevel, dip;
        public bool exposed;
    }
    [Serializable] internal sealed class Plan
    {
        public Course[] contours, sections;
        public Vector3 summit;
        public Block[] blocks;
        public float jointShear, jointStretch;
    }

    internal sealed class BedrockModels
    {
        readonly Dictionary<char,Material> palette;
        readonly List<Face> faces = new List<Face>();
        internal BedrockModels(Dictionary<char,Material> palette) { this.palette=palette; }
        internal List<Face> Build(string id,Plan plan)
        {
            switch(id)
            {
                case "A": Contours(plan); break;
                case "B": Beds(plan); break;
                case "C": JointedDome(plan); break;
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
            return faces;
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,char m)=>Surface.Add(faces,a,b,c,palette[m]);

        // Closed, independently sculpted contour cages. Each pair of face codes
        // belongs to a particular bay of the cage; the contact can cross a bay.
        void Contours(Plan plan)
        {
            var rings=plan.contours;
            for(int j=0;j<rings.Length;j++)
            {
                var ring=rings[j];
                for(int i=0;i<ring.points.Length;i++)
                {
                    int k=(i+1)%ring.points.Length;
                    var a=ring.points[i]; var b=ring.points[k];
                    if(j+1==rings.Length) Tri(a,b,plan.summit,ring.first[i]);
                    else
                    {
                        var inner=rings[j+1].points;
                        Quad(a,b,inner[k],inner[i],ring.first[i],ring.second[i],(i+j)%3==0);
                    }
                }
            }
        }

        // Sections cut across the strike. Each column gives independently
        // positioned bed toes, lips and landings; strata pinch into meadow.
        void Beds(Plan plan)
        {
            for(int i=0;i+1<plan.sections.Length;i++)
            {
                var section=plan.sections[i];
                var next=plan.sections[i+1];
                for(int j=0;j+1<section.points.Length;j++)
                    Quad(section.points[j],next.points[j],next.points[j+1],section.points[j+1],
                        section.first[j],section.second[j],(i+2*j)%3==1);
            }
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,char one,char two,bool flip)
        {
            if(flip) { Tri(a,b,d,one); Tri(b,c,d,two); }
            else { Tri(a,b,c,one); Tri(a,c,d,two); }
        }

        // A joint diagram partitions one continuous dome. Each cell has
        // a weathered crown and tilted planes meeting its neighbours at an
        // identical seam elevation. No intersecting boulder solids.
        void JointedDome(Plan plan)
        {
            Vector2 Metric(Vector2 p)=>new Vector2((p.x+plan.jointShear*p.y)*plan.jointStretch,p.y);
            float Floor(Vector2 p)
            {
                float east=Mathf.SmoothStep(0,1,(p.x+66)/136);
                float backbone=4.8f*Mathf.Exp(-Mathf.Pow((p.x-.42f*p.y)/45,2)-Mathf.Pow(p.y/47,2));
                return 14+15*east+2.6f*Mathf.Sin(p.y*.026f+p.x*.018f)+backbone;
            }
            foreach(var block in plan.blocks)
            {
                var cell=new List<Vector2>{new Vector2(-72,-80),new Vector2(72,-80),new Vector2(72,80),new Vector2(-72,80)};
                foreach(var other in plan.blocks.Where(b=>b!=block))
                {
                    var delta=Metric(other.site)-Metric(block.site);
                    var midpoint=(Metric(other.site)+Metric(block.site))*.5f;
                    var cut=new List<Vector2>();
                    var a=cell.Last();
                    float da=Vector2.Dot(Metric(a)-midpoint,delta);
                    foreach(var b in cell)
                    {
                        float db=Vector2.Dot(Metric(b)-midpoint,delta);
                        if(da*db<0) cut.Add(Vector2.LerpUnclamped(a,b,da/(da-db)));
                        if(db<=0) cut.Add(b);
                        a=b; da=db;
                    }
                    cell=cut;
                }
                var centre=cell.Aggregate(Vector2.zero,(sum,p)=>sum+p)/cell.Count;
                var crown=Vector2.Lerp(centre,block.site,.35f);
                Vector3 Point(Vector2 p,float h)=>new Vector3(p.x,h,p.y);
                var edge=cell.Select(p=>Point(p,Floor(p))).ToArray();
                var shoulder=cell.Select(p=>{
                    var q=Vector2.Lerp(p,crown,block.bevel);
                    q+=block.drift;
                    return Point(q,Mathf.Min(35.6f,Floor(q)+block.lift+(q.y-crown.y)*block.dip));
                }).ToArray();
                var top=Point(crown+block.drift,Mathf.Min(36,Floor(crown)+block.lift+1.6f));
                for(int i=0;i<cell.Count;i++)
                {
                    int k=(i+1)%cell.Count;
                    var mid=(cell[i]+cell[k])*.5f-centre;
                    bool lee=mid.y<0 || mid.x<0;
                    char wall=block.exposed && lee?(mid.y < -5?'d':'r'):'g';
                    char cap=block.exposed && (mid.y < 3 || mid.x < -5)?'w':'g';
                    Quad(edge[i],edge[k],shoulder[k],shoulder[i],wall,wall=='d'?'r':wall,i%2==0);
                    Tri(shoulder[i],shoulder[k],top,cap);
                }
            }
        }
    }
}
