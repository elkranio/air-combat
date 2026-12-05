using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // AS01: shared local-space seating layout for the static structure and crowd.
    // Front faces +Z; no physics, flight or course dependencies.
    public static class AirshowGrandstandGeometry
    {
        public const int Rows = 9, SeatsPerBank = 9, Banks = 3;
        public const int StructureMaterials = 7;
        public const float RowDepth = 2.35f, SeatPitch = 1.65f, BankGap = 2.2f;
        public const float Width = Banks * SeatsPerBank * SeatPitch + (Banks - 1) * BankGap + 2.8f;
        public const float Depth = Rows * RowDepth;
        public static float Deck(int row) => .65f + row * .88f;
        public static float RowZ(int row) => Depth * .5f - (row + .5f) * RowDepth;
        public static float BankX(int bank) => (bank - 1) * (SeatsPerBank * SeatPitch + BankGap);
        public static Vector3 Seat(int row, int bank, int seat) => new Vector3(
            BankX(bank) + (seat - (SeatsPerBank - 1) * .5f) * SeatPitch, Deck(row), RowZ(row));

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int>[] triangles;
            internal Builder(int materials)
            {
                triangles = new List<int>[materials];
                for (int i = 0; i < materials; i++) triangles[i] = new List<int>();
            }
            // Flat normals; Unity's front face is clockwise when viewed externally.
            internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int first = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int i = 0; i < 4; i++) normals.Add(n);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                var t = triangles[material];
                t.Add(first); t.Add(first + 1); t.Add(first + 2);
                t.Add(first); t.Add(first + 2); t.Add(first + 3);
            }
            internal void Box(Vector3 center, Vector3 size, int material, Quaternion rotation = default)
            {
                if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f) rotation = Quaternion.identity;
                Vector3 p(int x, int y, int z) => center + rotation * Vector3.Scale(size * .5f, new Vector3(x, y, z));
                Face(p(-1,-1,1), p(1,-1,1), p(1,1,1), p(-1,1,1), material);
                Face(p(1,-1,-1), p(-1,-1,-1), p(-1,1,-1), p(1,1,-1), material);
                Face(p(1,-1,1), p(1,-1,-1), p(1,1,-1), p(1,1,1), material);
                Face(p(-1,-1,-1), p(-1,-1,1), p(-1,1,1), p(-1,1,-1), material);
                Face(p(-1,1,1), p(1,1,1), p(1,1,-1), p(-1,1,-1), material);
                Face(p(-1,-1,-1), p(1,-1,-1), p(1,-1,1), p(-1,-1,1), material);
            }
            internal void Beam(Vector3 a, Vector3 b, float thickness, int material)
            {
                Vector3 d = b - a;
                Box((a + b) * .5f, new Vector3(thickness, d.magnitude, thickness), material,
                    Quaternion.FromToRotation(Vector3.up, d.normalized));
            }
            internal Mesh Finish(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(vertices); m.SetNormals(normals); m.SetUVs(0, uv);
                m.subMeshCount = triangles.Length;
                for (int i = 0; i < triangles.Length; i++) m.SetTriangles(triangles[i], i, false);
                m.RecalculateBounds(); return m;
            }
        }

        // 0 concrete, 1 steel, 2 navy, 3 orange, 4 seat, 5 white, 6 silver.
        public static Mesh BuildStructure()
        {
            var b = new Builder(StructureMaterials);
            void box(float x, float y, float z, float w, float h, float d, int mat) =>
                b.Box(new Vector3(x,y,z), new Vector3(w,h,d), mat);
            box(0,.15f,0,Width+.9f,.3f,Depth+2.6f,0);
            for (int r = 0; r < Rows; r++)
            {
                float y = Deck(r), z = RowZ(r);
                box(0,y*.5f,z,Width,y,RowDepth,0);
                box(0,y-.13f,z+RowDepth*.5f-.06f,Width,.18f,.12f,1);
                for (int bank = 0; bank < Banks; bank++)
                {
                    float x = BankX(bank), w = SeatsPerBank * SeatPitch - .38f;
                    // Continuous segmented benches, open rows visible from the game camera.
                    box(x,y+.34f,z-.48f,w,.13f,.64f,4);
                    box(x,y+.65f,z-.80f,w,.48f,.12f,2);
                    for (int j = -1; j <= 1; j++) box(x+j*w*.42f,y+.15f,z-.48f,.20f,.30f,.42f,1);
                    if (r % 2 == 0)
                        for (int s = 0; s < SeatsPerBank-1; s++)
                            box(x+(s-(SeatsPerBank-2)*.5f)*SeatPitch,y+.411f,z-.48f,.036f,.012f,.63f,6);
                }
                // Half-rise aisle treads let the public walk the tiered banks.
                if (r > 0)
                    for (int aisle = -1; aisle <= 1; aisle += 2)
                    {
                        float x = aisle * (SeatsPerBank * SeatPitch + BankGap) * .5f;
                        box(x,y-.66f,z+RowDepth*.5f+.31f,BankGap-.28f,.44f,.62f,0);
                        box(x,y-.43f,z+RowDepth*.5f+.31f,BankGap-.28f,.045f,.10f,6);
                    }
                // Exterior cladding and thin side railings, with continuous sloped handrail.
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (Width*.5f-.10f);
                    box(x,y*.5f,z,.18f,y,RowDepth-.02f,2);
                    box(x,y+.52f,z,.10f,1.04f,.10f,6);
                    if (r > 0) b.Beam(new Vector3(x,Deck(r-1)+1.04f,RowZ(r-1)), new Vector3(x,y+1.04f,z), .10f,6);
                }
            }
            float front = Depth*.5f+.10f, rear = -Depth*.5f;
            // Front apron fascia with repeated blue-and-orange airshow panels.
            box(0,.49f,front,Width,.72f,.24f,2);
            box(0,.82f,front+.14f,Width,.10f,.06f,3);
            for (int bank = 0; bank < Banks; bank++)
            {
                float x = BankX(bank);
                // Small stylised trident-like three-prong event mark; no text texture.
                box(x,.49f,front+.145f,.12f,.40f,.025f,5);
                box(x-.24f,.56f,front+.145f,.10f,.26f,.025f,5);
                box(x+.24f,.56f,front+.145f,.10f,.26f,.025f,5);
                box(x,.37f,front+.145f,.56f,.085f,.025f,5);
            }
            // A narrow service walkway canopy behind the seating, not over the crowd.
            float backY = Deck(Rows-1);
            box(0,backY*.5f,rear-1.10f,Width,backY,2.2f,0);
            box(0,backY+.49f,rear-2.16f,Width,.98f,.15f,2);
            for (int i = 0; i <= 6; i++)
            {
                float x = Mathf.Lerp(-Width*.5f+.4f,Width*.5f-.4f,i/6f);
                box(x,backY+1.65f,rear-1.86f,.24f,3.3f,.24f,1);
            }
            box(0,backY+3.38f,rear-1.30f,Width+.45f,.20f,2.65f,5);
            box(0,backY+3.26f,rear+.01f,Width+.45f,.19f,.15f,2);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side*(Width*.5f-1.0f);
                box(x,backY+4.40f,rear-1.86f,.08f,2.15f,.08f,6);
                box(x+.65f,backY+5.02f,rear-1.86f,1.30f,.72f,.07f,side < 0 ? 2 : 3);
            }
            return b.Finish("AS01 / grandstand structure");
        }

        // Shared unit octagonal prism. Faceted silhouette, no extra geometry per instance.
        public static Mesh BuildSpectatorPart()
        {
            var b = new Builder(1);
            var ring = new[] { new Vector2(-.32f,.5f), new Vector2(.32f,.5f),
                new Vector2(.5f,.32f), new Vector2(.5f,-.32f), new Vector2(.32f,-.5f),
                new Vector2(-.32f,-.5f), new Vector2(-.5f,-.32f), new Vector2(-.5f,.32f) };
            Vector3 p(int i,float y) => new Vector3(ring[i%8].x,y,ring[i%8].y);
            for (int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                b.Face(p(i,-.5f),p(j,-.5f),p(j,.5f),p(i,.5f),0);
            }
            // Each cap is three quads, no fan duplicate vertices or zero-area triangles.
            b.Face(p(0,.5f),p(1,.5f),p(2,.5f),p(7,.5f),0);
            b.Face(p(7,.5f),p(2,.5f),p(3,.5f),p(6,.5f),0);
            b.Face(p(6,.5f),p(3,.5f),p(4,.5f),p(5,.5f),0);
            b.Face(p(7,-.5f),p(2,-.5f),p(1,-.5f),p(0,-.5f),0);
            b.Face(p(6,-.5f),p(3,-.5f),p(2,-.5f),p(7,-.5f),0);
            b.Face(p(5,-.5f),p(4,-.5f),p(3,-.5f),p(6,-.5f),0);
            return b.Finish("AS01 / instanced spectator part");
        }
    }
}
