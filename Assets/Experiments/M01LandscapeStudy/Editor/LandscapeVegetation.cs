using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace M01LandscapeStudy
{
    internal sealed class LandscapeVegetation
    {
        private readonly List<Face[]> pines=new List<Face[]>();
        private readonly List<Face[]> broadleaves=new List<Face[]>();
        private readonly Face[] shrub;
        private readonly Face[] stone;

        internal LandscapeVegetation(Mesh woodland,Mesh meadowProps)
        {
            // The locked mesh appends each tree as one vertex range, starting with its trunk.
            var bark=woodland.GetTriangles(5).Distinct().OrderBy(i=>i).ToArray();
            var starts=new List<int>{bark[0]};
            for(int i=1;i<bark.Length;i++)
                if(bark[i]!=bark[i-1]+1) starts.Add(bark[i]);
            starts.Add(woodland.vertexCount);
            for(int i=0;i<starts.Count-1 && (pines.Count<3 || broadleaves.Count<3);i++)
            {
                var part=Extract(woodland,starts[i],starts[i+1],0);
                var broad=part.Any(t=>t.Material==3 || t.Material==4);
                var bucket=broad ? broadleaves : pines;
                if(bucket.Count<3 && part.Length>=30) bucket.Add(part);
            }
            if(pines.Count!=3 || broadleaves.Count!=3)
                throw new InvalidOperationException("The locked woodland layout changed. Review the specimen ranges.");
            shrub=Extract(meadowProps,30,60,26);
            stone=Extract(meadowProps,3930,3980,26);
        }

        private static Face[] Extract(Mesh mesh,int begin,int end,int firstMaterial)
        {
            var all=mesh.vertices;
            var range=all.Skip(begin).Take(end-begin).ToArray();
            var origin=new Vector3(.5f*(range.Min(p=>p.x)+range.Max(p=>p.x)),
                range.Min(p=>p.y),.5f*(range.Min(p=>p.z)+range.Max(p=>p.z)));
            var faces=new List<Face>();
            for(int slot=0;slot<mesh.subMeshCount;slot++)
            {
                var index=mesh.GetTriangles(slot);
                for(int i=0;i<index.Length;i+=3)
                    if(index[i]>=begin && index[i]<end && index[i+1]>=begin && index[i+1]<end &&
                       index[i+2]>=begin && index[i+2]<end)
                        faces.Add(new Face(all[index[i]]-origin,all[index[i+1]]-origin,
                            all[index[i+2]]-origin,slot+firstMaterial));
            }
            return faces.ToArray();
        }

        internal (Dictionary<Vector2Int,ChunkMesh> chunks,int trees,int smallProps) Place(
            LandscapePlan plan,SurfaceIndex surface,Func<Vector2,bool> excluded)
        {
            var chunks=new Dictionary<Vector2Int,ChunkMesh>();
            var random=new System.Random(plan.seed+201);
            float Value()=> (float)random.NextDouble();
            var roots=new List<Vector2>();
            var trees=0;
            var smallProps=0;
            foreach(var grove in plan.groves)
                for(int placed=0,attempt=0;placed<grove.count && attempt<grove.count*12;attempt++)
                {
                    var angle=Value()*2f*Mathf.PI;
                    var radial=Mathf.Sqrt(Value())*(.87f+.13f*Mathf.Sin(angle*3.1f));
                    var p=grove.Position(angle,radial);
                    if(!Appropriate(p) || roots.Any(x=>(p-x).sqrMagnitude<31)) continue;
                    var pool=Value()<.28f ? broadleaves : pines;
                    var size=Mathf.Lerp(.75f,1.23f,Value());
                    Spawn(pool[random.Next(pool.Count)],p,size,Value()*360f);
                    roots.Add(p);
                    trees++;
                    placed++;
                    if(radial>.44f && Value()<.59f)
                    {
                        var q=p+new Vector2(3.2f+Value()*3,Value()*10-5);
                        if(Appropriate(q)) { Spawn(shrub,q,1.05f+Value()*.62f,Value()*360); smallProps++; }
                    }
                    if(radial>.57f && Value()<.065f)
                    {
                        var q=p+new Vector2(-4f-Value()*4,Value()*10-5);
                        if(Appropriate(q)) { Spawn(stone,q,.75f+Value()*.9f,Value()*360); smallProps++; }
                    }
                }
            foreach(var item in plan.props ?? Array.Empty<LandscapePlan.Plant>())
            {
                var p=new Vector2(item.x,item.z);
                if(!Appropriate(p)) continue;
                switch(item.kind)
                {
                    case "pine": Spawn(pines[0],p,item.scale,item.yaw); trees++; break;
                    case "broadleaf": Spawn(broadleaves[0],p,item.scale,item.yaw); trees++; break;
                    case "rock": Spawn(stone,p,item.scale,item.yaw); smallProps++; break;
                    case "shrub": Spawn(shrub,p,item.scale,item.yaw); smallProps++; break;
                    default: throw new InvalidOperationException($"Unknown nature specimen {item.kind}.");
                }
            }
            return (chunks,trees,smallProps);

            bool Appropriate(Vector2 p)
            {
                var a=LandscapeTopology.Footprint;
                return p.x>a.xMin+100 && p.x<a.xMax-100 && p.y>a.yMin+100 && p.y<a.yMax-100 &&
                    !excluded(p) && surface.Sample(p).slope<.34f;
            }

            void Spawn(Face[] model,Vector2 p,float scale,float yaw)
            {
                var location=new Vector3(p.x,surface.Sample(p).height-.18f,p.y);
                var tile=SurfaceTiles.Tile(location);
                if(!chunks.TryGetValue(tile,out var mesh)) chunks.Add(tile,mesh=new ChunkMesh());
                var rotation=Quaternion.Euler(0,yaw,0);
                foreach(var f in model)
                {
                    var a=rotation*(f.A*scale);
                    var b=rotation*(f.B*scale);
                    var c=rotation*(f.C*scale);
                    mesh.Face(location+a,location+b,location+c,Vector3.Cross(b-a,c-a).normalized,f.Material);
                }
            }
        }
    }
}
