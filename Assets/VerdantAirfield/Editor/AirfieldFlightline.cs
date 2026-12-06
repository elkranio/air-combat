using UnityEngine;

namespace VerdantAirfield
{
    public static partial class AirfieldAuthoring
    {
        private static void BuildFlightline(Transform parent, Material[] palette)
        {
            GameObject jet = Prefab("Parked interceptor", Interceptor(palette));
            Place(jet, parent, "Interceptor 01", -76, 29, 180);
            Place(jet, parent, "Interceptor 02", -55, 29, 180);
            Place(jet, parent, "Interceptor 03", -13, 29, 180);
            Place(jet, parent, "Interceptor 04", 8, 29, 180);
            Place(jet, parent, "Interceptor 05", 50, 29, 180);
            Place(jet, parent, "Interceptor 06  Maintenance", -81, 52.7f, 180);

            GameObject tractor = Prefab("Tow tractor", TowTractor(palette));
            Place(tractor, parent, "West tow tractor", -45, 37, 92);
            Place(tractor, parent, "East tow tractor", 64, 32, -40);
            Place(tractor, parent, "Service tow tractor", 102, 52, 164);

            var equipment = new AirfieldGeometry(palette);
            foreach (float x in new[] { -76, -55, -13, 8, 50 })
            {
                Box(equipment, Tone.Orange, x - 1.24f, .29f, 29.7f, .42f, .21f, .29f);
                Box(equipment, Tone.Orange, x + 1.24f, .29f, 29.7f, .42f, .21f, .29f);
            }
            Pallets(equipment, -90, 43);
            Pallets(equipment, -26, 43);
            Pallets(equipment, 60, 44);
            Pallets(equipment, 101, 43);
            for (int i = 0; i < 4; i++) Box(equipment, Tone.Orange, 71.8f, .5f, 26 + i * 2.8f, .32f, .85f, .32f);
            for (int i = 0; i < 4; i++) Box(equipment, Tone.Frame, 101 + i * 3, .46f, 53.1f, 1.6f, .62f, .4f);
            Surface("Chocks cargo and airside barriers", parent, equipment);

            var wind = new AirfieldGeometry(palette);
            const float wx = 77, wz = -62;
            wind.Column((int)Tone.Concrete, new Vector3(wx, .03f, wz), .23f, 1.6f, 1.45f);
            wind.Column((int)Tone.Frame, new Vector3(wx, .22f, wz), 6.2f, .13f, .1f, 6);
            wind.Column((int)Tone.White, new Vector3(wx, 4.85f, wz), .77f, .146f, .146f, 6);
            var rings = new Vector3[6][];
            for (int i = 0; i < rings.Length; i++)
            {
                float radius = .72f - i * .086f;
                var center = new Vector3(wx + .35f + i * .78f, 6.1f - .108f * i * i, wz + .12f * i);
                rings[i] = new Vector3[8];
                for (int side = 0; side < 8; side++)
                {
                    float a = side * Mathf.PI / 4;
                    rings[i][side] = center + new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * radius;
                }
            }
            wind.Loft((int)Tone.Orange, rings, panel: (i, _) => (int)(i % 2 == 0 ? Tone.Orange : Tone.White), close: false);
            Surface("Windsock and mast", parent, wind);
        }

        private static AirfieldGeometry Interceptor(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Vector3[] Hull(float z, float y, float width, float height)
            {
                return new[]
                {
                    new Vector3(-width, y, z), new Vector3(-width * .71f, y - height * .71f, z),
                    new Vector3(0, y - height, z), new Vector3(width * .71f, y - height * .71f, z),
                    new Vector3(width, y, z), new Vector3(width * .71f, y + height * .71f, z),
                    new Vector3(0, y + height, z), new Vector3(-width * .71f, y + height * .71f, z),
                };
            }
            g.Loft((int)Tone.Jet, new[]
            {
                Hull(-6.25f, 1.41f, .69f, .56f), Hull(-5.4f, 1.44f, .88f, .71f),
                Hull(-2.2f, 1.54f, 1.02f, .8f), Hull(1.0f, 1.57f, 1.02f, .74f),
                Hull(3.35f, 1.58f, .64f, .57f), Hull(5.1f, 1.5f, .35f, .32f),
                Hull(6.7f, 1.4f, .085f, .075f),
            }, (int)Tone.JetDark, (ring, panel) => (int)(ring > 4 || panel < 4 ? Tone.JetDark : panel == 6 ? Tone.JetLight : Tone.Jet));
            g.Loft((int)Tone.Canopy, new[]
            {
                Hull(.25f, 2.31f, .64f, .16f), Hull(1.35f, 2.52f, .59f, .41f),
                Hull(2.58f, 2.43f, .49f, .31f), Hull(3.45f, 2.02f, .25f, .16f)
            }, (int)Tone.GlassDark, (_, side) => (int)(side is 5 or 6 ? Tone.Glass : Tone.Canopy));
            g.Loft((int)Tone.Tire, new[] { Hull(-6.39f, 1.41f, .48f, .4f), Hull(-6.19f, 1.41f, .62f, .49f) });

            foreach (int side in new[] { -1, 1 })
            {
                Vector3[] Intake(float z, float x, float radius) => new[]
                {
                    new Vector3(x - radius, 1.16f, z), new Vector3(x + radius, 1.16f, z),
                    new Vector3(x + radius * .9f, 1.84f, z), new Vector3(x - radius, 2.0f, z),
                };
                g.Loft((int)Tone.Jet, new[] { Intake(-3.3f, side * .94f, .32f),
                    Intake(-.55f, side * 1.12f, .46f), Intake(1.43f, side * .95f, .38f) }, (int)Tone.JetDark);

                Vector3[] Wing(float lift) => new[]
                {
                    new Vector3(side * .68f, 1.56f + lift, 1.13f), new Vector3(side * 2.15f, 1.51f + lift, -.42f),
                    new Vector3(side * 5.2f, 1.43f + lift, -2.72f), new Vector3(side * 5.12f, 1.43f + lift, -3.48f),
                    new Vector3(side * .68f, 1.56f + lift, -3.15f),
                };
                // Split the root glove from the convex main wing so the leading edge stays sharp.
                Vector3[] MainWing(float lift)
                {
                    Vector3[] profile = Wing(lift);
                    return new[] { profile[0], profile[2], profile[3], profile[4] };
                }
                g.Loft((int)Tone.JetDark, new[] { MainWing(-.13f), MainWing(.04f) }, (int)Tone.Jet);
                Vector3[] Glove(float lift)
                {
                    Vector3[] profile = Wing(lift);
                    return new[] { profile[0], profile[1], profile[2] };
                }
                g.Loft((int)Tone.JetDark, new[] { Glove(-.13f), Glove(.04f) }, (int)Tone.Jet);
                Box(g, Tone.Flash, side * 4.94f, 1.48f, -3.12f, .36f, .19f, .79f);
                Box(g, side == 1 ? Tone.GreenLight : Tone.Red, side * 5.21f, 1.46f, -2.98f, .14f, .16f, .27f);

                Vector3[] Tailplane(float lift) => new[]
                {
                    new Vector3(side * .54f, 1.56f + lift, -3.95f), new Vector3(side * 2.53f, 1.42f + lift, -5.49f),
                    new Vector3(side * 2.43f, 1.42f + lift, -6.31f), new Vector3(side * .54f, 1.56f + lift, -5.95f)
                };
                g.Loft((int)Tone.JetDark, new[] { Tailplane(-.08f), Tailplane(.05f) }, (int)Tone.JetLight);
                Wheel(g, side * 1.27f, -1.23f, .48f);
            }

            Vector3[] Fin(float x) => new[]
            {
                new Vector3(x, 1.91f, -2.05f), new Vector3(x, 4.28f, -4.7f),
                new Vector3(x, 4.14f, -5.59f), new Vector3(x, 1.91f, -6.08f),
            };
            g.Loft((int)Tone.JetDark, new[] { Fin(-.13f), Fin(.13f) }, (int)Tone.JetLight);
            g.Beam((int)Tone.Flash, new Vector3(0, 4.23f, -4.71f), new Vector3(0, 4.09f, -5.55f), .22f);
            Wheel(g, 0, 3.64f, .34f);
            return g;
        }

        private static void Wheel(AirfieldGeometry geometry, float x, float z, float radius)
        {
            geometry.Beam((int)Tone.JetLight, new Vector3(x, radius * 1.12f, z), new Vector3(x * .58f, 1.42f, z + .16f), .16f);
            Vector3[] Rim(float side)
            {
                Vector3[] ring = AirfieldGeometry.Circle(Vector3.zero, radius, 9);
                for (int i = 0; i < ring.Length; i++)
                    ring[i] = new Vector3(x + side, radius + .01f + ring[i].x, z + ring[i].z);
                return ring;
            }
            geometry.Loft((int)Tone.Tire, new[] { Rim(-radius * .39f), Rim(radius * .39f) });
        }

        private static AirfieldGeometry TowTractor(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Box(g, Tone.Frame, 0, .64f, 0, 2.75f, .71f, 4.55f);
            Box(g, Tone.Equipment, 0, 1.13f, .12f, 2.66f, .64f, 4.44f, Tone.Orange);
            Box(g, Tone.GlassDark, 0, 1.98f, .45f, 2.15f, 1.17f, 1.89f, Tone.Frame);
            Box(g, Tone.Equipment, 0, 2.59f, .45f, 2.27f, .17f, 2.03f, Tone.RoofLight);
            Box(g, Tone.Orange, -.68f, 2.79f, .28f, .18f, .24f, .2f);
            foreach (int side in new[] { -1, 1 })
            {
                Box(g, Tone.White, side * .93f, 1.14f, 2.39f, .42f, .23f, .1f);
                Wheel(g, side * 1.24f, -1.39f, .55f);
                Wheel(g, side * 1.24f, 1.39f, .55f);
            }
            return g;
        }

        private static void Pallets(AirfieldGeometry geometry, float x, float z)
        {
            for (int i = 0; i < 3; i++)
            {
                float px = x + i * 1.83f;
                float pz = z + (i == 1 ? .35f : 0);
                Box(geometry, Tone.Frame, px, .29f, pz, 1.7f, .19f, 1.46f);
                Box(geometry, i == 1 ? Tone.Equipment : Tone.Door, px, .77f, pz, 1.56f, .77f, 1.3f, Tone.RoofLight);
                Box(geometry, Tone.Frame, px, .82f, pz, .084f, .8f, 1.35f);
            }
        }
    }
}
