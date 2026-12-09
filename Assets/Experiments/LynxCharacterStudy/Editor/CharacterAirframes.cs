using System.Linq;
using UnityEngine;
using static LynxCharacterStudy.AirframeMesh.Paint;

namespace LynxCharacterStudy
{
    internal static class CharacterAirframes
    {
        internal static readonly string[] Names={"Shrike","Halcyon","Vesper","Trident","Crosswind"};
        static Vector4 P(float a,float b,float c,float d)=>new Vector4(a,b,c,d);
        static void Pair(AirframeMesh m,float profile,int mark,params Vector4[] stations)
        {
            m.Blade(profile,mark,stations);
            m.Blade(profile,mark,stations.Select(p=>P(-p.x,p.y,p.z,p.w)).ToArray());
        }
        internal static Mesh[] Build(int i)
        {
            var m=new AirframeMesh();
            switch(i)
            {
                case 0: Shrike(m);break;
                case 1: Halcyon(m);break;
                case 2: Vesper(m);break;
                case 3: Trident(m);break;
                case 4: Crosswind(m);break;
            }
            m.Mounts();return m.Bake(Names[i]);
        }

        // Pinched waist, wings springing forward from an aft yoke, split rudder.
        static void Shrike(AirframeMesh m)
        {
            m.Body(0,Hull,P(-5.65f,.34f,-.29f,.22f),P(-3.7f,1.52f,-.41f,.47f),P(-1.6f,1.26f,-.49f,.65f),
                P(.75f,.86f,-.52f,.55f),P(2.85f,.81f,-.38f,.46f),P(5.2f,.43f,-.18f,.25f),P(7.23f,.028f,-.003f,.065f));
            m.Cockpit(2.35f,4.2f,.62f,.39f,.48f);
            Pair(m,.15f,2,P(.67f,.06f,-.85f,-4.55f),P(2.02f,.06f,-.30f,-3.45f),
                P(4.09f,.23f,2.1f,-.6f),P(4.94f,.32f,2.87f,1.23f));
            Pair(m,.105f,-1,P(.9f,.06f,-3.85f,-5.71f),P(2.25f,.2f,-4.18f,-5.8f),P(3.13f,.26f,-4.96f,-5.92f));
            Pair(m,.10f,-1,P(1.34f,.19f,-2.9f,-5.42f),P(1.93f,1.48f,-4.42f,-5.72f),
                P(2.12f,1.67f,-4.97f,-5.67f));
            foreach(float s in new[]{-1f,1f})m.Exhaust(s,1.10f,1.62f,.54f,.39f);
        }

        // Closed diamond: high forward rail and lower return spar meet at the tip.
        static void Halcyon(AirframeMesh m)
        {
            m.Body(0,Hull,P(-5.78f,.51f,-.29f,.31f),P(-3,1.25f,-.46f,.64f),P(-.6f,1.16f,-.5f,.69f),
                P(2.9f,1.04f,-.42f,.51f),P(5.1f,.42f,-.20f,.22f),P(7.26f,.025f,-.012f,.056f));
            m.Cockpit(2.01f,4.55f,.62f,.44f,.42f);
            Pair(m,.16f,2,P(.76f,.27f,3.98f,1.21f),P(2.2f,.31f,2.76f,1.06f),
                P(4.22f,.33f,.92f,-.37f),P(5.06f,.32f,.11f,-1.03f));
            Pair(m,.115f,2,P(.83f,-.08f,-3.31f,-5.78f),P(2.23f,-.06f,-2.34f,-4.67f),
                P(4.22f,.16f,-.77f,-2.06f),P(5.06f,.32f,-.16f,-1.04f));
            m.Blade(.135f,-1,P(0,.35f,-2.35f,-5.52f),P(0,1.72f,-4.16f,-5.31f),P(0,1.85f,-4.7f,-5.36f));
            foreach(float s in new[]{-1f,1f})m.Exhaust(s,1.02f,.68f,.63f,.38f);
        }

        // Tailless scalloped mantle, broad central diamond and recessed twin outlets.
        static void Vesper(AirframeMesh m)
        {
            m.Body(0,Hull,P(-5.93f,.17f,-.2f,.13f),P(-4.42f,1.91f,-.37f,.42f),P(-1.55f,2.28f,-.49f,.63f),
                P(1.65f,1.55f,-.48f,.52f),P(4.3f,.62f,-.25f,.30f),P(7.25f,.03f,-.008f,.061f));
            m.Cockpit(2.66f,3.74f,.60f,.40f,.38f);
            Pair(m,.23f,-1,P(.60f,.09f,4.28f,-5.23f),P(1.83f,.11f,2.86f,-5.68f),P(2.63f,.09f,1.84f,-3.68f),
                P(3.58f,.01f,.52f,-3.11f),P(4.38f,-.12f,-.74f,-3.54f),P(5.08f,-.23f,-2.36f,-4.39f));
            Pair(m,.095f,0,P(5.02f,-.22f,-2.23f,-4.31f),P(5.35f,-.10f,-3.06f,-4.58f));
            foreach(float s in new[]{-1f,1f})m.Exhaust(s,1.16f,.99f,.69f,.37f);
        }

        // Two long shoulder lances braced by a single aft sail. Each changes
        // width and elevation along its length, leaving daylight beside the nose.
        static void Trident(AirframeMesh m)
        {
            m.Body(0,Hull,P(-4.94f,.29f,-.27f,.23f),P(-3.18f,1.47f,-.42f,.5f),P(-.62f,1.03f,-.51f,.69f),
                P(2.9f,.68f,-.40f,.5f),P(5.14f,.38f,-.19f,.24f),P(7.26f,.023f,-.008f,.058f));
            m.Cockpit(.99f,4.27f,.62f,.48f,.50f);
            foreach(float s in new[]{-1f,1f})
            {
                m.Exhaust(s,1.69f,.96f,.53f,.36f);
                m.Body(s*2.08f,Hull,P(-3.66f,.32f,-.18f,.34f),P(-1.6f,.63f,-.34f,.52f),P(.76f,.53f,-.30f,.50f),
                    P(3.25f,.30f,-.11f,.29f),P(5.05f,.036f,.07f,.13f));
            }
            Pair(m,.16f,2,P(.62f,.13f,1.65f,-4.9f),P(2.1f,.10f,.77f,-5.38f),P(3.72f,.06f,-1.42f,-4.68f),P(4.83f,.02f,-2.9f,-4.31f));
            Pair(m,.115f,-1,P(1.34f,.09f,-2.8f,-5.56f),P(2.54f,.99f,-4.55f,-5.78f),P(2.81f,1.18f,-5.23f,-5.73f));
        }

        // Oblique full-span blade. The cockpit, exhausts and live mounts stay on
        // the chassis axes. A low offset dorsal sail echoes the diagonal in roll.
        static void Crosswind(AirframeMesh m)
        {
            m.Body(0,Hull,P(-5.86f,.38f,-.32f,.24f),P(-3.64f,1.42f,-.44f,.47f),P(-1.15f,1.32f,-.54f,.72f),
                P(1.84f,.99f,-.47f,.61f),P(4.36f,.59f,-.29f,.37f),P(7.25f,.026f,-.008f,.063f));
            m.Cockpit(1.94f,4.42f,.67f,.48f,.46f);
            m.Blade(.17f,0,P(-4.96f,.29f,4.10f,2.75f),P(-4.18f,.26f,3.82f,1.56f),
                P(-1.34f,.16f,2.12f,-.62f),P(1.14f,.11f,.72f,-2.38f),P(4.24f,.08f,-1.20f,-3.77f),P(5.04f,.10f,-1.84f,-3.90f));
            Pair(m,.11f,-1,P(.74f,.04f,-3.47f,-5.7f),P(2.46f,.14f,-4.1f,-5.73f),P(3.16f,.2f,-4.94f,-5.65f));
            m.Blade(.13f,-1,P(-.34f,.35f,-2.12f,-5.44f),P(-.70f,1.43f,-3.88f,-5.55f),P(-.85f,1.64f,-4.57f,-5.40f));
            foreach(float s in new[]{-1f,1f})m.Exhaust(s,1.13f,1.68f,.63f,.38f);
        }
    }
}
