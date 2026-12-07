using UnityEngine;

namespace VerdantAirfield
{
    public static partial class AirfieldAuthoring
    {
        private static void BuildFacilities(Transform parent, Material[] palette)
        {
            Place(Prefab("Maintenance hangar", MainHangar(palette)), parent, "H01  Maintenance hangar", -77, 59);
            GameObject shelter = Prefab("Arched aircraft shelter", Shelter(palette));
            Place(shelter, parent, "H02  West shelter", -38, 58);
            Place(shelter, parent, "H03  East shelter", -12, 58, 0, .92f);
            Place(Prefab("Operations building", Operations(palette)), parent, "Airfield operations", 28, 57);
            Place(Prefab("Control tower", Tower(palette)), parent, "Control tower", 86, 38);

            var service = new AirfieldGeometry(palette);
            Box(service, Tone.Concrete, 110, .24f, 60, 19, .45f, 11, Tone.ConcreteLight);
            for (int i = 0; i < 2; i++)
            {
                float x = 106 + i * 6.4f;
                service.Column((int)Tone.Equipment, new Vector3(x, .42f, 60.5f), 3.2f, 2.67f, 2.67f, 12);
                service.Column((int)Tone.RoofLight, new Vector3(x, 3.62f, 60.5f), .48f, 2.67f, 1.92f, 12);
                service.Column((int)Tone.Frame, new Vector3(x, 4.1f, 60.5f), .33f, .54f, .52f);
                service.Beam((int)Tone.Frame, new Vector3(x, .56f, 57.8f), new Vector3(x, 3.98f, 57.8f), .16f);
            }
            Box(service, Tone.Frame, 109.2f, .68f, 57.1f, 7.3f, .28f, .28f);
            Box(service, Tone.WallShade, 116.9f, 1.15f, 58.2f, 1.85f, 1.8f, 2.2f);
            Box(service, Tone.Orange, 116.9f, 2.12f, 58.2f, 2, .19f, 2.35f);
            Surface("Fuel farm and pump cabinet", parent, service);

            var floodlights = new AirfieldGeometry(palette);
            Floodlight(floodlights, -96, 38.8f);
            Floodlight(floodlights, 68, 43.5f);
            Surface("Apron floodlight masts", parent, floodlights);

            var boundary = new AirfieldGeometry(palette);
            Fence(boundary, P(-120, 81), P(-54, 81));
            Fence(boundary, P(-54, 81), P(56, 81));
            Fence(boundary, P(56, 81), P(120, 81));
            Fence(boundary, P(-120, 81), P(-123, 32));
            Fence(boundary, P(120, 81), P(123, 81));
            Fence(boundary, P(133, 81), P(136, 71));
            Fence(boundary, P(136, 71), P(132, 28));
            Surface("Perimeter fencing and access gate", parent, boundary);
        }

        private static void Floodlight(AirfieldGeometry geometry, float x, float z)
        {
            Box(geometry, Tone.ConcreteLight, x, .36f, z, 1.17f, .48f, 1.17f);
            geometry.Column((int)Tone.Frame, new Vector3(x, .55f, z), 7.6f, .22f, .12f, 6);
            Box(geometry, Tone.Frame, x, 8.07f, z, 3.08f, .22f, .27f);
            for (int i = -1; i <= 1; i++)
            {
                Box(geometry, Tone.Frame, x + i * 1.04f, 8.22f, z - .12f, .68f, .37f, .51f);
                Box(geometry, Tone.White, x + i * 1.04f, 8.19f, z - .39f, .53f, .22f, .05f);
            }
        }

        private static AirfieldGeometry MainHangar(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Box(g, Tone.ConcreteLight, 0, .1f, 0, 34, .2f, 25);
            Box(g, Tone.Wall, -15.6f, 4.3f, .3f, 2.6f, 8.4f, 23);
            Box(g, Tone.WallShade, 15.6f, 4.3f, .3f, 2.6f, 8.4f, 23);
            Box(g, Tone.WallShade, 0, 4.3f, 11.4f, 30, 8.4f, 1.4f);
            Box(g, Tone.Interior, 0, 4, 10.61f, 27, 7.6f, .15f);
            Box(g, Tone.Interior, 0, .24f, -.3f, 28.5f, .13f, 22.8f);
            Box(g, Tone.Wall, 0, 7.55f, -11.1f, 28.7f, 1.9f, 1.2f);
            Box(g, Tone.Frame, 0, 6.69f, -11.65f, 28.7f, .36f, .38f);

            for (int i = 0; i < 5; i++)
            {
                float x = 5.3f + i * 1.9f;
                Box(g, Tone.Door, x, 3.4f, -11.02f + i * .12f, 1.95f, 6.55f, .28f);
                Box(g, Tone.RoofLight, x + .82f, 3.4f, -11.19f + i * .12f, .14f, 6.52f, .09f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 16;
                Box(g, Tone.Frame, x, .58f, -.05f, 2.65f, .86f, 24.05f);
                for (int i = 0; i < 5; i++)
                    Box(g, Tone.RoofSeam, side * 16.95f, 4.25f, -10.6f + i * 5.42f, .34f, 8.5f, .4f);
                Box(g, Tone.RoofLight, side * 17.2f, 8.35f, 0, .45f, .47f, 25.2f);
                Box(g, Tone.GlassDark, side * 15.1f, 5.3f, -11.42f, 1.1f, .6f, .14f);
                Box(g, Tone.Orange, side * 14.45f, 1.4f, -11.75f, .28f, 2.3f, .27f);
            }

            Vector3[] RoofRing(float z) => new[]
            {
                new Vector3(-17.2f, 8.42f, z), new Vector3(17.2f, 8.42f, z),
                new Vector3(17.2f, 8.86f, z), new Vector3(0, 11.8f, z),
                new Vector3(-17.2f, 8.86f, z),
            };
            g.Loft((int)Tone.Roof, new[] { RoofRing(-12.55f), RoofRing(12.55f) }, (int)Tone.WallShade,
                (_, side) => (int)(side == 2 ? Tone.Roof : side == 3 ? Tone.RoofLight : Tone.RoofSeam));
            for (int i = 0; i <= 8; i++)
            {
                float z = -12.4f + i * 3.1f;
                g.Beam((int)Tone.RoofSeam, new Vector3(-17.2f, 8.88f, z), new Vector3(0, 11.86f, z), .12f);
                g.Beam((int)Tone.RoofSeam, new Vector3(0, 11.86f, z), new Vector3(17.2f, 8.88f, z), .12f);
            }
            Box(g, Tone.Frame, 0, 11.82f, 0, .8f, .29f, 24.9f);
            for (int z = -8; z <= 8; z += 8)
            {
                Box(g, Tone.Frame, -5.8f, 10.85f, z, 3.2f, .63f, 2);
                Box(g, Tone.GlassLight, -5.8f, 11.2f, z, 2.8f, .14f, 1.65f);
            }
            Box(g, Tone.Equipment, -9.5f, 1, -8.2f, 2.4f, 1.8f, 1.7f);
            Box(g, Tone.Orange, -9.5f, 1.96f, -8.2f, 2.5f, .18f, 1.74f);
            return g;
        }

        private static AirfieldGeometry Shelter(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Box(g, Tone.ConcreteLight, 0, .12f, 0, 22.8f, .22f, 23);
            Vector3[] Section(float z, float extra)
            {
                return new[]
                {
                    new Vector3(-10.5f - extra, .34f, z), new Vector3(10.5f + extra, .34f, z),
                    new Vector3(10.5f + extra, 5.3f, z), new Vector3(7.7f + extra, 8.05f + extra, z),
                    new Vector3(3.35f, 9.16f + extra, z), new Vector3(-3.35f, 9.16f + extra, z),
                    new Vector3(-7.7f - extra, 8.05f + extra, z), new Vector3(-10.5f - extra, 5.3f, z),
                };
            }
            g.Loft((int)Tone.WallShade, new[] { Section(-10.5f, 0), Section(10.5f, 0) }, (int)Tone.Wall,
                (_, side) => (int)(side == 4 ? Tone.RoofLight : side is 2 or 3 or 5 or 6 ? Tone.Roof : Tone.WallShade));
            for (int i = 0; i < 4; i++)
            {
                Vector3[] rib = Section(-10.7f + i * 6.55f, .17f);
                for (int edge = 1; edge < 7; edge++)
                    g.Beam((int)Tone.RoofSeam, rib[edge], rib[edge + 1], .23f);
            }
            Box(g, Tone.Frame, 0, 3.55f, -10.62f, 16.6f, 6.67f, .24f);
            for (int i = 0; i < 8; i++)
                Box(g, i % 3 == 0 ? Tone.RoofLight : Tone.Door, -7.1f + i * 2.03f, 3.41f, -10.79f, 1.93f, 6.31f, .15f);
            Box(g, Tone.Wall, 0, 6.79f, -10.93f, 17.1f, .43f, .4f);
            Box(g, Tone.Orange, 0, 6.8f, -11.16f, 3.37f, .23f, .09f);
            for (int side = -1; side <= 1; side += 2)
                Box(g, Tone.Orange, side * 8.63f, 1.12f, -11.2f, .26f, 1.8f, .24f);
            return g;
        }

        private static AirfieldGeometry Operations(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Box(g, Tone.ConcreteLight, 0, .18f, -.7f, 35, .29f, 19.3f);
            Box(g, Tone.Wall, -2, 2.35f, .3f, 26, 4.35f, 13);
            Box(g, Tone.WallShade, 13, 1.9f, 2.3f, 8, 3.43f, 10.2f);
            Box(g, Tone.Frame, -2, .56f, .26f, 26.2f, .65f, 13.2f);
            Box(g, Tone.Roof, -2, 4.64f, .3f, 26.8f, .46f, 13.7f, Tone.RoofLight);
            Box(g, Tone.Roof, 13, 3.75f, 2.3f, 8.5f, .44f, 10.8f);
            Box(g, Tone.Frame, -4.7f, 3.68f, -7.5f, 18, .24f, 2.6f, Tone.Roof);
            for (int x = -13; x <= 8; x += 3)
            {
                Box(g, Tone.GlassDark, x, 2.45f, -6.32f, 2.2f, 1.35f, .17f);
                Box(g, Tone.GlassLight, x, 2.96f, -6.43f, 2.14f, .23f, .1f);
            }
            Box(g, Tone.Door, 8, 1.52f, -6.46f, 1.42f, 2.47f, .24f);
            for (int x = -12; x <= 8; x += 20) Box(g, Tone.Frame, x, 1.96f, -8.63f, .25f, 3.39f, .26f);
            for (int x = -10; x < 7; x += 8)
            {
                Box(g, Tone.Frame, x, 5.05f, 4.1f, 4.2f, .62f, 2.7f);
                for (int i = -1; i <= 1; i++) Box(g, Tone.RoofLight, x + i * 1.2f, 5.41f, 4.1f, .55f, .14f, 2.3f);
            }
            g.Beam((int)Tone.Frame, new Vector3(6, 4.88f, 5.4f), new Vector3(6, 7.6f, 5.4f), .13f);
            g.Beam((int)Tone.Frame, new Vector3(5, 7.2f, 5.4f), new Vector3(7, 7.2f, 5.4f), .1f);
            return g;
        }

        private static AirfieldGeometry Tower(Material[] palette)
        {
            var g = new AirfieldGeometry(palette);
            Box(g, Tone.ConcreteLight, 0, .16f, 0, 14.4f, .29f, 13.3f);
            Box(g, Tone.WallShade, 0, 1.3f, 0, 10.5f, 2.4f, 8.4f);
            Box(g, Tone.Roof, 0, 2.56f, 0, 10.7f, .31f, 8.6f);
            Box(g, Tone.Wall, 0, 6.34f, .6f, 6.5f, 8.2f, 5.7f);
            Box(g, Tone.WallShade, 2.47f, 6.5f, -2.31f, 1.52f, 8.1f, .3f);
            Box(g, Tone.Door, -2.7f, 1.31f, -4.3f, 1.86f, 2.02f, .23f);
            for (int i = 0; i < 3; i++)
                Box(g, Tone.GlassDark, -.61f, 4.25f + i * 1.9f, -2.32f, 2.8f, .49f, .16f);

            const float octagon = .3926991f;
            Vector3[] Ring(float y, float radius) => AirfieldGeometry.Circle(new Vector3(0, y, .6f), radius, 8, octagon);
            g.Loft((int)Tone.WallShade, new[] { Ring(9.8f, 3.5f), Ring(11.02f, 5.85f), Ring(11.44f, 5.85f) },
                (int)Tone.Frame, (row, _) => (int)(row == 0 ? Tone.WallShade : Tone.Frame));
            g.Loft((int)Tone.Glass, new[] { Ring(11.44f, 4.93f), Ring(13.87f, 5.63f) }, (int)Tone.Frame,
                (_, i) => (int)(i is 3 or 4 or 7 ? Tone.GlassLight : i < 3 ? Tone.GlassDark : Tone.Glass));
            Vector3[] sill = Ring(11.44f, 4.97f), header = Ring(13.91f, 5.67f);
            for (int i = 0; i < sill.Length; i++)
                g.Beam((int)Tone.Frame, sill[i], header[i], .18f);
            g.Loft((int)Tone.Frame, new[] { Ring(13.84f, 5.79f), Ring(14.25f, 5.79f), Ring(14.66f, 4.88f) },
                (int)Tone.RoofLight);
            Box(g, Tone.RoofSeam, 1.33f, 14.91f, 1.19f, 2.65f, .52f, 2.1f);
            g.Column((int)Tone.Frame, new Vector3(0, 14.65f, .6f), 3.06f, .18f, .08f, 5);
            g.Beam((int)Tone.Frame, new Vector3(-1.28f, 16.5f, .6f), new Vector3(1.28f, 16.5f, .6f), .12f);
            g.Column((int)Tone.Orange, new Vector3(0, 17.69f, .6f), .37f, .21f, .14f, 6);
            for (int i = 0; i < sill.Length; i++)
            {
                Vector3[] catwalk = Ring(11.46f, 5.81f);
                Vector3 top = catwalk[i] + Vector3.up * .86f;
                g.Beam((int)Tone.Frame, catwalk[i], top, .095f);
                g.Beam((int)Tone.Frame, top, catwalk[(i + 1) % catwalk.Length] + Vector3.up * .86f, .105f);
            }
            return g;
        }

        private static void Fence(AirfieldGeometry geometry, Vector2 start, Vector2 end)
        {
            int count = Mathf.CeilToInt(Vector2.Distance(start, end) / 5.5f);
            for (int i = 0; i <= count; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, (float)i / count);
                float y = GroundHeight(point.x, point.y);
                Box(geometry, Tone.Frame, point.x, y + .95f, point.y, .24f, 2.05f, .24f);
                if (i == count) continue;
                Vector2 next = Vector2.Lerp(start, end, (i + 1f) / count);
                foreach (float height in new[] { .64f, 1.75f })
                    geometry.Beam((int)Tone.WallShade, new Vector3(point.x, y + height, point.y),
                        new Vector3(next.x, GroundHeight(next.x, next.y) + height, next.y), .12f);
            }
        }
    }
}
