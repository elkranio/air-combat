using System;
using System.Collections.Generic;
using UnityEngine;

namespace M01LandscapeStudy
{
    [Serializable]
    internal sealed class LandscapePlan
    {
        public int seed;
        public float spacing = 21f;
        public Mass[] masses;
        public Stroke[] strokes;
        public Grove[] groves;
        public Plant[] props;

        [Serializable]
        internal struct Plant
        {
            public string kind;
            public float x,z,scale,yaw;
        }

        [Serializable]
        internal struct Mass
        {
            public string name;
            public float x, z, width, length, yaw, height;

            public float Sample(Vector2 p)
            {
                var rad = yaw * Mathf.Deg2Rad;
                var dx = p.x-x;
                var dz = p.y-z;
                var u = (dx * Mathf.Cos(rad) - dz * Mathf.Sin(rad)) / width;
                var v = (dx * Mathf.Sin(rad) + dz * Mathf.Cos(rad)) / length;
                return height * Mathf.Exp(-2f*(u*u+v*v));
            }
        }

        [Serializable]
        internal sealed class Stroke
        {
            public string name;
            public float width;
            public float eastWidth;
            public float[] spine; // x, z, elevation relative to the surrounding meadow
            public int Count => spine.Length/3;
            public Vector2 Point(int i) => new Vector2(spine[i*3],spine[i*3+1]);
            public float Elevation(int i) => spine[i*3+2];

            public (float distance, float height, float side) Nearest(Vector2 p)
            {
                var distance = float.PositiveInfinity;
                float height = 0, side = 0;
                for (int i=1;i<Count;i++)
                {
                    var a = Point(i-1);
                    var axis = Point(i)-a;
                    var t = Mathf.Clamp01(Vector2.Dot(p-a,axis)/axis.sqrMagnitude);
                    var delta = p-(a+t*axis);
                    var gap = delta.sqrMagnitude;
                    if (gap >= distance) continue;
                    distance = gap;
                    height = Mathf.Lerp(Elevation(i-1),Elevation(i),t);
                    side = axis.y*delta.x-axis.x*delta.y;
                }
                return (Mathf.Sqrt(distance),height,side);
            }

            public float Sample(Vector2 p, bool profile)
            {
                var (gap,height,side) = Nearest(p);
                var t = Mathf.Clamp01(gap/(side>0 && eastWidth>0 ? eastWidth : width));
                // B has a steep shoulder that breaks to a flatter talus.
                var section = profile
                    ? (t<.24f ? Mathf.Lerp(1f,.77f,t/.24f) :
                       t<.69f ? Mathf.Lerp(.77f,.18f,(t-.24f)/.45f) :
                       Mathf.Lerp(.18f,0f,(t-.69f)/.31f))
                    : 1f-Mathf.SmoothStep(0f,1f,t);
                return height*section;
            }
        }

        [Serializable]
        internal struct Grove
        {
            public string name;
            public float x, z, width, length, yaw;
            public int count;

            public Vector2 Position(float angle, float radius)
            {
                var u=Mathf.Cos(angle)*width*radius;
                var v=Mathf.Sin(angle)*length*radius;
                var rad=yaw*Mathf.Deg2Rad;
                return new Vector2(x+u*Mathf.Cos(rad)+v*Mathf.Sin(rad),z-u*Mathf.Sin(rad)+v*Mathf.Cos(rad));
            }

            public float Weight(Vector2 p)
            {
                var rad=yaw*Mathf.Deg2Rad;
                var dx=p.x-x;
                var dz=p.y-z;
                var u=(dx*Mathf.Cos(rad)-dz*Mathf.Sin(rad))/width;
                var v=(dx*Mathf.Sin(rad)+dz*Mathf.Cos(rad))/length;
                return Mathf.Clamp01(1f-u*u-v*v);
            }
        }

        public float Height(Vector2 p, char mode)
        {
            float value=0;
            foreach(var mass in masses) value+=mass.Sample(p);
            foreach(var stroke in strokes) value+=stroke.Sample(p,mode=='B');
            return Mathf.Clamp(value,-17f,58f);
        }
    }

    internal readonly struct Face
    {
        internal readonly Vector3 A,B,C;
        internal readonly int Material;
        internal Face(Vector3 a,Vector3 b,Vector3 c,int material=-1)
        { A=a; B=b; C=c; Material=material; }
        internal Vector3 Center => (A+B+C)/3f;
    }
}
