using System;
using System.Collections.Generic;
using UnityEngine;

namespace M01LandscapeStudy
{
    internal sealed class SurfaceIndex
    {
        private readonly Dictionary<Vector2Int,List<Face>> bins = new Dictionary<Vector2Int,List<Face>>();
        private static Vector2Int Key(float x,float z) => new Vector2Int(Mathf.FloorToInt(x/32),Mathf.FloorToInt(z/32));

        internal void Add(Face triangle)
        {
            var a=triangle.A; var b=triangle.B; var c=triangle.C;
            var min=Key(Mathf.Min(a.x,b.x,c.x),Mathf.Min(a.z,b.z,c.z));
            var max=Key(Mathf.Max(a.x,b.x,c.x),Mathf.Max(a.z,b.z,c.z));
            for(int z=min.y;z<=max.y;z++)
                for(int x=min.x;x<=max.x;x++)
                {
                    var key=new Vector2Int(x,z);
                    if(!bins.TryGetValue(key,out var list)) bins.Add(key,list=new List<Face>());
                    list.Add(triangle);
                }
        }

        internal (float height,float slope) Sample(Vector2 p)
        {
            if(bins.TryGetValue(Key(p.x,p.y),out var list))
                foreach(var f in list)
                {
                    var a=f.A;
                    var b=f.B-a;
                    var c=f.C-a;
                    var det=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(det)<.00001f) continue;
                    var u=((p.x-a.x)*c.z-(p.y-a.z)*c.x)/det;
                    var v=(b.x*(p.y-a.z)-b.z*(p.x-a.x))/det;
                    if(u>=-.00001f && v>=-.00001f && u+v<=1.00001f)
                        return (a.y+u*b.y+v*c.y,1f-Mathf.Abs(Vector3.Cross(b,c).normalized.y));
                }
            throw new InvalidOperationException($"Terrain does not cover {p}.");
        }
    }

    internal sealed class ChunkMesh
    {
        private readonly List<Vector3> vertices=new List<Vector3>();
        private readonly List<Vector3> normals=new List<Vector3>();
        private readonly SortedDictionary<int,List<int>> submeshes=new SortedDictionary<int,List<int>>();

        internal void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,int material)
        {
            int start=vertices.Count;
            if(!submeshes.TryGetValue(material,out var part)) submeshes.Add(material,part=new List<int>());
            part.Add(start); part.Add(start+1); part.Add(start+2);
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
        }

        internal (Mesh mesh, int[] materials) Build(string name,Vector3 origin)
        {
            var mesh=new Mesh {name=name};
            if(vertices.Count>ushort.MaxValue) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            for(int i=0;i<vertices.Count;i++) vertices[i]-=origin;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount=submeshes.Count;
            var materials=new int[submeshes.Count];
            var slot=0;
            foreach(var pair in submeshes)
            {
                mesh.SetTriangles(pair.Value,slot,false);
                materials[slot++]=pair.Key;
            }
            mesh.RecalculateBounds();
            return (mesh,materials);
        }
    }

    internal static class SurfaceTiles
    {
        private const float Step=200;
        private const int Count=8;
        private static Rect Area => LandscapeTopology.Footprint;
        internal static Vector2Int Tile(Vector3 p) => new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt((p.x-Area.xMin)/Step),0,Count-1),
            Mathf.Clamp(Mathf.FloorToInt((p.z-Area.yMin)/Step),0,Count-1));
        internal static Vector3 Origin(Vector2Int p) => new Vector3(Area.xMin+p.x*Step,0,Area.yMin+p.y*Step);

        internal static Dictionary<Vector2Int,ChunkMesh> Split(IEnumerable<Face> faces, Func<Face,int> material)
        {
            var chunks=new Dictionary<Vector2Int,ChunkMesh>();
            foreach(var f in faces)
            {
                var min=Tile(Vector3.Min(f.A,Vector3.Min(f.B,f.C)));
                var max=Tile(Vector3.Max(f.A,Vector3.Max(f.B,f.C)));
                var slot=material(f);
                var normal=Vector3.Cross(f.B-f.A,f.C-f.A).normalized;
                for(int z=min.y;z<=max.y;z++)
                    for(int x=min.x;x<=max.x;x++)
                    {
                        var tile=new Vector2Int(x,z);
                        var origin=Origin(tile);
                        var polygon=new List<Vector3>{f.A,f.B,f.C};
                        if(x>0) polygon=Clip(polygon,origin.x,0,true);
                        if(x<Count-1) polygon=Clip(polygon,origin.x+Step,0,false);
                        if(z>0) polygon=Clip(polygon,origin.z,2,true);
                        if(z<Count-1) polygon=Clip(polygon,origin.z+Step,2,false);
                        for(int i=1;i<polygon.Count-1;i++)
                        {
                            var a=polygon[0]; var b=polygon[i]; var c=polygon[i+1];
                            if(Mathf.Abs(Vector3.Cross(b-a,c-a).y)<.00001f) continue;
                            if(!chunks.TryGetValue(tile,out var chunk)) chunks.Add(tile,chunk=new ChunkMesh());
                            chunk.Face(a,b,c,normal,slot);
                        }
                    }
            }
            return chunks;
        }

        private static List<Vector3> Clip(List<Vector3> polygon,float limit,int axis,bool keepHigher)
        {
            var output=new List<Vector3>(polygon.Count+1);
            if(polygon.Count==0) return output;
            var previous=polygon[polygon.Count-1];
            foreach(var p in polygon)
            {
                var a=(previous[axis]-limit)*(keepHigher?1f:-1f);
                var b=(p[axis]-limit)*(keepHigher?1f:-1f);
                if((a>=0)!=(b>=0))
                {
                    // Snap the split axis, including when a point is evaluated from the adjacent tile.
                    var split=Vector3.LerpUnclamped(previous,p,a/(a-b));
                    split[axis]=limit;
                    output.Add(split);
                }
                if(b>=0) output.Add(p);
                previous=p;
            }
            return output;
        }
    }
}
