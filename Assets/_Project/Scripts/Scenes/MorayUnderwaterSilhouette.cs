using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Runtime-only art overlay for the opaque MoraySandbox water. No collider.
    // A union mask is rasterized once from the closed exterior mesh projection,
    // rather than alpha-blending overlapping triangles of the original hull.
    internal sealed class MorayUnderwaterSilhouette
    {
        private const int Width = 128, Height = 256;
        private readonly float waterY;
        private GameObject visual;
        private Material material;
        private Texture2D mask;
        private Mesh quad;
        internal bool Ready => visual && material;

        internal MorayUnderwaterSilhouette(Transform model, Transform left, Transform right, float waterline)
        {
            waterY = waterline;
            var shader = Shader.Find("AirCombat/MorayUnderwaterReview");
            if (!shader)
            {
                Debug.LogWarning("SUB08: underwater review shader missing.");
                return;
            }
            var vertices = new List<Vector2>();
            var indices = new List<int>();
            foreach (Transform part in new[] { model, left, right })
            {
                var filter = part.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable)
                {
                    Debug.LogWarning("SUB08: cannot read silhouette mesh " + part.name);
                    return;
                }
                var source = filter.sharedMesh;
                int offset = vertices.Count;
                foreach (Vector3 v in source.vertices)
                {
                    Vector3 p = model.InverseTransformPoint(part.TransformPoint(v));
                    vertices.Add(new Vector2(p.x,p.z));
                }
                foreach (int i in source.triangles) indices.Add(offset+i);
            }
            if (vertices.Count == 0) return;
            Vector2 min = vertices[0], max = vertices[0];
            foreach (Vector2 p in vertices) { min = Vector2.Min(min,p); max = Vector2.Max(max,p); }
            min -= Vector2.one * .5f; max += Vector2.one * .5f;
            Vector2 span = max-min;
            var projected = new Vector2[vertices.Count];
            for (int i=0;i<vertices.Count;i++)
                projected[i] = new Vector2((vertices[i].x-min.x)/span.x*Width, (vertices[i].y-min.y)/span.y*Height);
            var filled = new bool[Width*Height];
            for (int i=0;i<indices.Count;i+=3)
                Raster(projected[indices[i]],projected[indices[i+1]],projected[indices[i+2]],filled);
            // Small symmetric filter softens the mask edge without erasing fins.
            var pixels = new Color32[filled.Length];
            for (int y=0;y<Height;y++)
                for (int x=0;x<Width;x++)
                {
                    int sum=0, weight=0;
                    for (int dy=-1;dy<=1;dy++)
                        for (int dx=-1;dx<=1;dx++)
                        {
                            int px=x+dx, py=y+dy;
                            int w=(dx==0?2:1)*(dy==0?2:1);
                            weight+=w;
                            if (px>=0 && px<Width && py>=0 && py<Height && filled[py*Width+px]) sum+=w;
                        }
                    pixels[y*Width+x]=new Color32(255,255,255,(byte)(255*sum/weight));
                }
            mask = new Texture2D(Width,Height,TextureFormat.RGBA32,true,true) { name="Moray / footprint mask", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            mask.SetPixels32(pixels); mask.Apply(true,false);
            material = new Material(shader) { name="Moray / underwater review runtime" };
            material.SetTexture("_Mask",mask);
            material.SetColor("_Tint",new Color32(16,35,48,255));
            quad = new Mesh { name="Moray / footprint quad" };
            quad.vertices = new[] { new Vector3(min.x,0,min.y),new Vector3(min.x,0,max.y),new Vector3(max.x,0,max.y),new Vector3(max.x,0,min.y) };
            quad.uv = new[] { Vector2.zero,Vector2.up,Vector2.one,Vector2.right };
            quad.triangles = new[] { 0,1,2,0,2,3 }; quad.RecalculateBounds();
            visual = new GameObject("SUB08 / underwater silhouette",typeof(MeshFilter),typeof(MeshRenderer));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(visual, model.gameObject.scene);
            visual.GetComponent<MeshFilter>().sharedMesh=quad;
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            visual.SetActive(false);
        }

        private static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
        private static void Raster(Vector2 a,Vector2 b,Vector2 c,bool[] filled)
        {
            float area=Cross(b-a,c-a);
            if (Mathf.Abs(area)<.00001f) return;
            int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))),0,Width-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))),0,Width-1);
            int y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))),0,Height-1);
            int y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))),0,Height-1);
            for (int y=y0;y<=y1;y++)
                for (int x=x0;x<=x1;x++)
                {
                    var p=new Vector2(x+.5f,y+.5f);
                    float e0=Cross(b-a,p-a)/area, e1=Cross(c-b,p-b)/area, e2=Cross(a-c,p-c)/area;
                    if (e0>=-.00001f && e1>=-.00001f && e2>=-.00001f) filled[y*Width+x]=true;
                }
        }

        internal void Sample(Transform model,float strength)
        {
            if (!Ready || !model) return;
            visual.SetActive(strength>.001f);
            if (strength<=.001f) return;
            visual.transform.SetPositionAndRotation(new Vector3(model.position.x,waterY+.035f,model.position.z),model.rotation);
            visual.transform.localScale=model.lossyScale;
            material.SetFloat("_Opacity",.72f*Mathf.Clamp01(strength));
        }

        internal void Dispose()
        {
            if (visual) Object.Destroy(visual);
            if (material) Object.Destroy(material);
            if (mask) Object.Destroy(mask);
            if (quad) Object.Destroy(quad);
        }
    }
}
