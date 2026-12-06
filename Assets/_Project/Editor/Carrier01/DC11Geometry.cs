using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    internal sealed class DC11Geometry
    {
        internal const float DeckY = 22f;
        internal const float WellHalfWidth = 27f, WellHalfLength = 39f;
        internal readonly List<Part> Parts = new();
        internal readonly Dictionary<string, Finish> Palette = new();
        internal readonly List<(string name, string parent, Vector3 position)> Sockets = new();

        internal readonly struct Finish
        {
            internal readonly string Hex;
            internal readonly float Smoothness, Metal;
            internal Finish(string hex, float smoothness, float metal)
            { Hex = hex; Smoothness = smoothness; Metal = metal; }
        }

        internal sealed class Part
        {
            internal readonly string Name;
            internal readonly Vector3 Pivot;
            internal readonly List<Vector3> Vertices = new();
            internal readonly Dictionary<string, List<int>> Slots = new();

            internal Part(string name, Vector3 pivot) { Name = name; Pivot = pivot; }

            internal void Polygon(string paint, Vector3 normal, params Vector3[] points)
            {
                if (!Slots.TryGetValue(paint, out var slot)) Slots.Add(paint, slot = new List<int>());
                for (int i = 1; i + 1 < points.Length; i++)
                {
                    Vector3 a = points[0], b = points[i], c = points[i + 1];
                    Vector3 cross = Vector3.Cross(b - a, c - a);
                    if (cross.sqrMagnitude < 0.00000001f)
                        throw new InvalidOperationException($"{Name}: zero-area {paint} face at {a}, {b}, {c}.");
                    if (Vector3.Dot(cross, normal) < 0f) (b, c) = (c, b);
                    int next = Vertices.Count;
                    Vertices.Add(a - Pivot); Vertices.Add(b - Pivot); Vertices.Add(c - Pivot);
                    slot.Add(next); slot.Add(next + 1); slot.Add(next + 2);
                }
            }
        }

        // Stations run stern to bow. Each supplies the port and starboard
        // outer edge individually so the two designs can use different sheer.
        internal readonly struct Station
        {
            internal readonly float Z, Port, Starboard;
            internal Station(float z, float port, float starboard)
            { Z = z; Port = port; Starboard = starboard; }
        }

        internal readonly struct Level
        {
            internal readonly float Y, Width, SternInset, BowInset;
            internal readonly string Paint;
            internal Level(float y, float width, string paint, float sternInset = 0f, float bowInset = 0f)
            { Y = y; Width = width; Paint = paint; SternInset = sternInset; BowInset = bowInset; }
        }

        internal void Color(string name, string hex, float smoothness = .2f, float metal = .06f) =>
            Palette.Add(name, new Finish(hex, smoothness, metal));

        internal Part Add(string name, Vector3 pivot = default)
        {
            var part = new Part(name, pivot);
            Parts.Add(part);
            return part;
        }

        internal void Socket(string name, Vector3 position, string parent = "") =>
            Sockets.Add((name, parent, position));

        internal static Vector2 P(float x, float z) => new Vector2(x, z);
        internal static Vector3 V(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        internal static Vector2[] Octagon(float x, float z, float w, float l, float cutX, float cutZ)
        {
            float left = x - w / 2f, right = x + w / 2f, aft = z - l / 2f, fore = z + l / 2f;
            return new[] { P(left + cutX, aft), P(right - cutX, aft), P(right, aft + cutZ),
                P(right, fore - cutZ), P(right - cutX, fore), P(left + cutX, fore),
                P(left, fore - cutZ), P(left, aft + cutZ) };
        }

        internal static Vector2[] Inset(Vector2[] outline, float x, float z, float scaleX, float scaleZ,
            float shiftX = 0f, float shiftZ = 0f)
        {
            var result = new Vector2[outline.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = P(x + (outline[i].x - x) * scaleX + shiftX, z + (outline[i].y - z) * scaleZ + shiftZ);
            return result;
        }

        internal static void Flat(Part mesh, string paint, float y, params Vector2[] outline)
        {
            var face = new Vector3[outline.Length];
            for (int i = 0; i < outline.Length; i++) face[i] = V(outline[i], y);
            mesh.Polygon(paint, Vector3.up, face);
        }

        internal static void Belt(Part mesh, string paint, Vector2[] lower, float low, Vector2[] upper, float high)
        {
            Vector2 center = Vector2.zero;
            foreach (var p in lower) center += p;
            center /= lower.Length;
            for (int i = 0; i < lower.Length; i++)
            {
                int next = (i + 1) % lower.Length;
                Vector2 side = (lower[i] + lower[next]) * .5f - center;
                mesh.Polygon(paint, V(side, 0), V(lower[i], low), V(lower[next], low),
                    V(upper[next], high), V(upper[i], high));
            }
        }

        internal static void Solid(Part mesh, string sides, string top, Vector2[] lower, float low,
            Vector2[] upper, float high)
        {
            Belt(mesh, sides, lower, low, upper, high);
            Flat(mesh, top, high, upper);
        }

        internal static void Box(Part mesh, string paint, float x, float y, float z, float width, float height, float length)
        {
            var footprint = new[] { P(x-width*.5f,z-length*.5f), P(x+width*.5f,z-length*.5f),
                P(x+width*.5f,z+length*.5f), P(x-width*.5f,z+length*.5f) };
            Solid(mesh, paint, paint, footprint, y, footprint, y + height);
        }

        internal static void Line(Part mesh, string paint, float y, Vector2 a, Vector2 b, float width)
        {
            var delta = (b-a).normalized;
            Vector2 side = P(-delta.y, delta.x) * (width*.5f);
            Flat(mesh, paint, y, a-side, b-side, b+side, a+side);
        }

        internal static void Outline(Part mesh, string paint, float y, Vector2[] outer, Vector2[] inner)
        {
            for (int i = 0; i < outer.Length; i++)
            {
                int next = (i+1) % outer.Length;
                Flat(mesh, paint, y, outer[i], outer[next], inner[next], inner[i]);
            }
        }

        internal static Station Sample(Station[] profile, float z)
        {
            for (int i = 1; i < profile.Length; i++)
            {
                var b = profile[i];
                if (b.Z < z) continue;
                var a = profile[i-1];
                float t = Mathf.InverseLerp(a.Z, b.Z, z);
                return new Station(z, Mathf.Lerp(a.Port, b.Port, t), Mathf.Lerp(a.Starboard, b.Starboard, t));
            }
            return profile[profile.Length-1];
        }

        internal void Hull(Station[] profile, Level[] levels)
        {
            var part = Add("Hull");
            for (int row = 1; row < levels.Length; row++)
            {
                Level a = levels[row-1], b = levels[row];
                for (int i = 1; i < profile.Length; i++)
                {
                    Station aft=profile[i-1], fore=profile[i];
                    foreach (int side in new[] {-1,1})
                    {
                        part.Polygon(b.Paint, Vector3.right*side,
                            Edge(aft, a, side), Edge(fore, a, side), Edge(fore, b, side), Edge(aft, b, side));
                    }
                }
                foreach (int end in new[] {0,profile.Length-1})
                {
                    Station stop=profile[end];
                    part.Polygon(b.Paint, end==0 ? Vector3.back : Vector3.forward,
                        Edge(stop,a,-1),Edge(stop,a,1),Edge(stop,b,1),Edge(stop,b,-1));
                }
            }
            Level keel = levels[0];
            for (int i = 1; i < profile.Length; i++)
                part.Polygon(keel.Paint, Vector3.down, Edge(profile[i-1],keel,-1), Edge(profile[i-1],keel,1),
                    Edge(profile[i],keel,1), Edge(profile[i],keel,-1));
        }

        internal static Vector3 Edge(Station station, Level level, int side)
        {
            float middle = (station.Starboard + station.Port) * .5f;
            float z = station.Z + Mathf.InverseLerp(-93f,-130f,station.Z)*level.SternInset
                - Mathf.InverseLerp(85f,140f,station.Z)*level.BowInset;
            return new Vector3(Mathf.LerpUnclamped(middle, side < 0 ? station.Port : station.Starboard, level.Width),
                level.Y, z);
        }

        internal void Deck(Station[] profile, string bow, string stern, string port, string starboard)
        {
            var fore = Add("Deck_Bow"); var aft = Add("Deck_Stern");
            var left = Add("Deck_Port"); var right = Add("Deck_Starboard");
            var cuts = new SortedSet<float> { -WellHalfLength, WellHalfLength };
            foreach (var station in profile) cuts.Add(station.Z);
            float z = profile[0].Z;
            foreach (float next in cuts)
            {
                if (next <= z) continue;
                Station a = Sample(profile,z), b = Sample(profile,next);
                if (next <= -WellHalfLength) DeckStrip(aft, stern, a, b, a.Port, a.Starboard, b.Port, b.Starboard);
                else if (z >= WellHalfLength) DeckStrip(fore, bow, a, b, a.Port, a.Starboard, b.Port, b.Starboard);
                else
                {
                    DeckStrip(left, port, a,b,a.Port,-WellHalfWidth,b.Port,-WellHalfWidth);
                    DeckStrip(right,starboard,a,b,WellHalfWidth,a.Starboard,WellHalfWidth,b.Starboard);
                }
                z = next;
            }
        }

        private static void DeckStrip(Part part, string paint, Station a, Station b, float x0, float x1, float x2, float x3) =>
            Flat(part, paint, DeckY, P(x0,a.Z),P(x1,a.Z),P(x3,b.Z),P(x2,b.Z));

        // Raised lip sits outside the shaft. X/Z bounds and six socket slots
        // stay the same between variants for a fair lift comparison.
        internal void Lift(bool assault)
        {
            float w=WellHalfWidth, l=WellHalfLength;
            var well = Add("Lift_Well");
            var mouth = new[] { P(-w,-l),P(w,-l),P(w,l),P(-w,l) };
            for(int i=0;i<4;i++)
            {
                Vector2 a=mouth[i], b=mouth[(i+1)%4];
                Vector3 normal = V(-(a+b),0);
                well.Polygon("Well", normal, V(a,9.3f), V(b,9.3f),V(b,DeckY),V(a,DeckY));
                for (int j=1; j<=6; j++)
                {
                    Vector2 inset=(a+b).normalized * -.055f;
                    Vector2 start=Vector2.Lerp(a,b,(j-.22f)/7f)+inset;
                    Vector2 end=Vector2.Lerp(a,b,(j+.22f)/7f)+inset;
                    well.Polygon("Guide",normal,V(start,16.9f),V(end,16.9f),V(end,17.55f),V(start,17.55f));
                }
            }
            Flat(well,"Well",9.3f,mouth);
            var frame = Add("Lift_Collar");
            // Four straight lip segments keep every part of the travel aperture free.
            foreach(int side in new[] {-1,1})
            {
                Line(frame, "Rim",22.048f,P(side*27.65f,-39),P(side*27.65f,39),1.2f);
                Line(frame, "Rim",22.048f,P(-27f,side*39.65f),P(27f,side*39.65f),1.2f);
                for (int j=0;j<7;j++)
                {
                    float z=-32f+j*10.7f;
                    Line(frame, assault ? "Ivory" : "Guide",22.065f,P(side*27.8f,z),P(side*29.45f,z+1.4f),.54f);
                }
            }
            var platform = Add("GroupLift",new Vector3(0,DeckY,0));
            var edge = Octagon(0,0,51.2f,75.2f, assault ? 3f : 1.8f, assault ? 3f : 1.8f);
            var baseEdge = Inset(edge,0,0,.98f,.986f);
            Solid(platform,"Rim","Platform",baseEdge,20.15f,edge,DeckY);
            Outline(platform,"LiftEdge",22.034f,Inset(edge,0,0,.973f,.98f),Inset(edge,0,0,.925f,.948f));
            int number=1;
            foreach (float z in new[] {-18f,18f})
                foreach(float x in new[] {-15.7f,0f,15.7f})
                {
                    ParkingBay(platform,x,z,number,assault);
                    Socket($"VTOL_{number:00}",new Vector3(x,0,z),"GroupLift");
                    number++;
                }
            Socket("LiftLower",new Vector3(0,14f,0));
        }

        internal static void DeckEdge(Part mesh, Station[] profile, int side, float start, float stop, float inset,
            float width, string paint)
        {
            var cuts = new SortedSet<float> { start, stop };
            foreach (var station in profile)
                if (station.Z > start && station.Z < stop) cuts.Add(station.Z);
            float z = start;
            foreach (float next in cuts)
            {
                if (next <= z) continue;
                Station a=Sample(profile,z), b=Sample(profile,next);
                float x=(side<0 ? a.Port : a.Starboard)-side*inset;
                float y=(side<0 ? b.Port : b.Starboard)-side*inset;
                Flat(mesh,paint,22.075f,P(x,z),P(x-side*width,z),P(y-side*width,next),P(y,next));
                z=next;
            }
        }

        internal static void SideInset(Part mesh, Station[] profile, int side, float start, float stop,
            float bottom, float top, float lowWidth, float highWidth, string paint, float offset=.09f)
        {
            Station a=Sample(profile,start), b=Sample(profile,stop);
            var low=new Level(bottom,lowWidth,paint); var high=new Level(top,highWidth,paint);
            Vector3 n=Vector3.right*side;
            mesh.Polygon(paint,n,Edge(a,low,side)+n*offset,Edge(b,low,side)+n*offset,
                Edge(b,high,side)+n*offset,Edge(a,high,side)+n*offset);
        }

        private static void ParkingBay(Part part, float x, float z, int number, bool assault)
        {
            Flat(part,"Bay",22.014f,Octagon(x,z,13.2f,19f,1.7f,1.7f));
            foreach(int side in new[] {-1,1})
                foreach(int end in new[] {-1,1})
                {
                    Vector2 corner=P(x+side*6.05f,z+end*8.15f);
                    Line(part, "Guide",22.035f,corner,corner+P(-side*2.7f,0),.38f);
                    Line(part, "Guide",22.035f,corner+P(0,-end*.29f),corner+P(0,-end*2.7f),.38f);
                }
            Number(part,assault ? "Ivory" : "Guide",22.04f,x-1.6f,z-12.4f,1.02f,number);
        }

        private static readonly string[] Digits = { "abcdef","bc","abged","abgcd","fgbc","afgcd","afgecd","abc","abcdefg","abfgcd" };
        internal static void Number(Part part,string paint,float y,float x,float z,float scale,int number)
        {
            Vector2[] origins = {P(0,2),P(1,2),P(1,1),P(0,0),P(0,1),P(0,2),P(0,1)};
            Vector2[] deltas = {P(1,0),P(0,-1),P(0,-1),P(1,0),P(0,-1),P(0,-1),P(1,0)};
            string value=number.ToString("00");
            for(int j=0;j<value.Length;j++)
            {
                foreach(char ch in Digits[value[j]-'0'])
                {
                    int i=ch-'a';
                    Vector2 a=P(x+j*1.6f*scale,z)+origins[i]*scale;
                    Vector2 d=deltas[i]*scale;
                    Line(part,paint,y,a+d*.085f,a+d*.915f,.19f*scale);
                }
            }
        }
    }
}
