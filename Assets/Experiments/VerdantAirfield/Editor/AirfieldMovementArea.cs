using UnityEngine;

namespace VerdantAirfield
{
    public static partial class AirfieldAuthoring
    {
        private static void BuildMovementArea(Transform parent, Material[] palette)
        {
            var surfaces = new AirfieldGeometry(palette);
            Pad(surfaces, Tone.Shoulder, 0, -40, 232, 30, .11f);
            Pad(surfaces, Tone.Tarmac, 0, -40, 226, 26, .14f);
            Pad(surfaces, Tone.TarmacCool, 0, -39.5f, 226, 13, .15f);
            Pad(surfaces, Tone.TarmacWarm, -106, -40, 14, 26, .155f);
            Pad(surfaces, Tone.TarmacWarm, 106, -40, 14, 26, .155f);
            Vector2[] taxi = { P(-99, -32), P(-99, -23), P(-97, -18), P(-88, -9), P(-83, -7),
                P(83, -7), P(88, -9), P(97, -18), P(99, -23), P(99, -32) };
            surfaces.Path((int)Tone.Shoulder, 12, .102f, taxi);
            surfaces.Path((int)Tone.Tarmac, 9.5f, .124f, taxi);
            Pad(surfaces, Tone.Shoulder, -14, 23, 173, 50, .09f);
            Pad(surfaces, Tone.Concrete, -14, 23, 168, 48, .13f);
            Pad(surfaces, Tone.ConcreteLight, -14, 43, 168, 8, .14f);
            foreach (float x in new[] { -80f, 52f })
                Pad(surfaces, Tone.TarmacCool, x, -.85f, 12, 4.2f, .126f);
            Pad(surfaces, Tone.Concrete, -52, 57, 91, 23, .13f);
            Pad(surfaces, Tone.Concrete, 20, 57, 54, 23, .13f);
            Pad(surfaces, Tone.Concrete, 89, 39, 39, 34, .13f);
            Pad(surfaces, Tone.ConcreteLight, 98, 57, 47, 13, .14f);
            surfaces.Path((int)Tone.Shoulder, 7.2f, .13f, P(116, 55), P(124, 61), P(128, 69), P(128, 74));
            surfaces.Path((int)Tone.TarmacCool, 5.2f, .143f, P(116, 55), P(124, 61), P(128, 69), P(128, 74));
            Pad(surfaces, Tone.Shoulder, 5, 74, 248, 6, .11f);
            Pad(surfaces, Tone.TarmacWarm, 5, 74, 248, 4.7f, .13f);
            Surface("Asphalt concrete and shoulders", parent, surfaces, false);

            var markings = new AirfieldGeometry(palette);
            foreach (int side in new[] { -1, 1 })
            {
                Pad(markings, Tone.White, 0, -40 + 12 * side, 221, .31f, .176f);
                for (int stripe = 0; stripe < 8; stripe++)
                    Pad(markings, Tone.White, side * 107.5f, -40 + (stripe - 3.5f) * 2.25f, 6.7f, .88f, .18f);
                markings.FlightNumber((int)Tone.White, side < 0 ? "09" : "27", P(side * 97.4f, -40),
                    -side * Mathf.PI / 2f, .94f, .18f);
                foreach (float z in new[] { -45.4f, -34.6f })
                {
                    Pad(markings, Tone.White, side * 63, z, 7.4f, 1.24f, .178f);
                    Pad(markings, Tone.White, side * 77, z, 4.2f, .64f, .178f);
                }

                for (int i = 0; i < 10; i++)
                {
                    float x = side * (44 + i * 4.1f);
                    Pad(markings, Tone.Rubber, x, -42.4f + .2f * Mathf.Cos(i), 2.4f + i % 4, .11f, .16f);
                    Pad(markings, Tone.Rubber, x, -37.5f + .12f * Mathf.Sin(i), 3 + i % 3, .15f, .16f);
                }

                float a = side * 99;
                for (int i = 0; i < 7; i++)
                    Pad(markings, Tone.Yellow, a - 3.6f + i * 1.2f, -25, .6f, .32f, .185f);
                Pad(markings, Tone.Yellow, a, -24.2f, 7.8f, .28f, .185f);
            }

            for (int i = -10; i <= 10; i++)
                Pad(markings, Tone.White, i * 8, -40, 4.2f, .44f, .18f);
            markings.Path((int)Tone.Yellow, .34f, .188f, taxi);
            for (int x = -98; x < 71; x += 8)
                Pad(markings, Tone.Joint, x, 22.8f, .083f, 47.1f, .152f);
            for (int z = 2; z < 44; z += 8)
                Pad(markings, Tone.Joint, -14, z, 167.5f, .085f, .153f);
            Pad(markings, Tone.White, -14, 2.1f, 165, .25f, .178f);
            Pad(markings, Tone.Yellow, -14, 12, 150, .31f, .179f);
            for (int x = -80; x <= 52; x += 132)
                Line(markings, Tone.Yellow, x, -7, x, 12, .3f, .19f);
            for (int x = -76, bay = 0; x <= 50; x += 21, bay++)
            {
                Line(markings, Tone.Yellow, x, 12, x, 37, .25f, .181f);
                Pad(markings, Tone.Yellow, x, 35, 3.6f, .23f, .183f);
                Pad(markings, Tone.White, x, 18.5f, 4.6f, .26f, .182f);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float wingtip = x + edge * 8;
                    Line(markings, Tone.White, wingtip, 22, wingtip, 38, .19f, .182f);
                    Pad(markings, Tone.White, wingtip - edge * .75f, 38, 1.7f, .19f, .183f);
                }
                if (bay % 2 == 0) Pad(markings, Tone.ConcreteLight, x + 7, 15, 2.1f, 1.2f, .17f);
            }
            for (int i = 0; i < 7; i++)
                Line(markings, Tone.Yellow, 70 + i * .79f, 38, 70.53f + i * .79f, 39.3f, .24f, .181f);
            Surface("Runway stencil and apron paint", parent, markings, false);

            var lights = new AirfieldGeometry(palette);
            for (int x = -105; x <= 105; x += 10)
            {
                EdgeLight(lights, x, -54.4f, Tone.White);
                if (Mathf.Abs(x) != 95 && Mathf.Abs(x) != 105) EdgeLight(lights, x, -25.6f, Tone.White);
            }
            for (int x = -83; x <= 83; x += 8)
                EdgeLight(lights, x, -12.8f, Tone.BlueLight);
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = -4; i <= 4; i++)
                    EdgeLight(lights, side * 113.8f, -40 + i * 2.8f, Tone.GreenLight);
                for (int i = 0; i < 3; i++)
                {
                    float x = side * (119.4f + i * 4.2f);
                    Box(lights, Tone.Frame, x, .22f, -40, .42f, .42f, i == 1 ? 8f : 4.7f);
                    for (int j = -2; j <= 2; j++) EdgeLight(lights, x, -40 + j, Tone.Red);
                }
            }
            Surface("Runway edge and approach lighting", parent, lights);
        }

        private static void EdgeLight(AirfieldGeometry geometry, float x, float z, Tone lens)
        {
            geometry.Column((int)Tone.Frame, new Vector3(x, .12f, z), .33f, .26f, .13f, 5);
            geometry.Column((int)lens, new Vector3(x, .45f, z), .19f, .17f, .13f, 5);
        }
    }
}
