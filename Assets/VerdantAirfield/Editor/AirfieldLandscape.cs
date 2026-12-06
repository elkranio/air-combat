using System;
using UnityEngine;
using Random = System.Random;

namespace VerdantAirfield
{
    public static partial class AirfieldAuthoring
    {
        private static float GroundHeight(float x, float z)
        {
            float ridge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(82, 133, z));
            float banks = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(68, 127, -z));
            float side = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(132, 186, Mathf.Abs(x)));
            return ridge * (6 + 4 * Mathf.Cos(x * .042f) + 2 * Mathf.Sin(z * .17f + x * .095f))
                + banks * (2.5f + 2 * Mathf.Sin(x * .046f - z * .089f))
                + side * (5 + 2.8f * Mathf.Cos(z * .1f + x * .165f));
        }

        private static void BuildLandscape(Transform parent, Material[] palette)
        {
            var terrain = new AirfieldGeometry(palette);
            var random = new Random(2248);
            const int step = 12;
            const int nx = 46;
            const int nz = 36;
            var vertices = new Vector3[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float x = (i - nx / 2) * step + Range(random, -3.2f, 3.2f);
                float z = (j - nz / 2) * step + Range(random, -3.2f, 3.2f);
                vertices[i, j] = new Vector3(x, GroundHeight(x, z), z);
            }

            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                Vector3 a = vertices[i, j], b = vertices[i, j + 1];
                Vector3 c = vertices[i + 1, j + 1], d = vertices[i + 1, j];
                terrain.Face((int)TerrainTone((a + b + c) / 3), a, b, c);
                terrain.Face((int)TerrainTone((a + c + d) / 3), a, c, d);
            }
            Surface("Meadow and faceted terrain", parent, terrain, false);

            var north = new AirfieldGeometry(palette);
            var south = new AirfieldGeometry(palette);
            var west = new AirfieldGeometry(palette);
            var east = new AirfieldGeometry(palette);
            Grove(north, random, -108, 94, 37, 13, 36);
            Grove(north, random, -39, 105, 37, 17, 36);
            Grove(north, random, 33, 99, 36, 12, 38);
            Grove(north, random, 99, 94, 38, 17, 43);
            Grove(west, random, -143, 4, 17, 26, 28);
            Grove(west, random, -132, 67, 16, 20, 23);
            Grove(east, random, 145, 8, 14, 24, 23);
            Grove(east, random, 142, 60, 17, 20, 28);
            Grove(south, random, -111, -101, 46, 22, 38);
            Grove(south, random, -37, -116, 35, 18, 30);
            Grove(south, random, 49, -106, 33, 17, 33);
            Grove(south, random, 116, -94, 32, 19, 37);
            Surface("North ridge woodland", parent, north);
            Surface("West windbreak", parent, west);
            Surface("East windbreak", parent, east);
            Surface("South meadow woodland", parent, south);

            var detail = new AirfieldGeometry(palette);
            for (int i = 0; i < 145; i++)
            {
                float x = Range(random, -152, 152);
                float z = Range(random, -122, -62);
                if (Mathf.Abs(z + 74 + 6 * Mathf.Sin(x / 34)) < 4) continue;
                float y = GroundHeight(x, z);
                float radius = Range(random, .28f, .8f);
                detail.Loft((int)(i % 5 == 0 ? Tone.GrassDry : Tone.Fern), new[]
                {
                    AirfieldGeometry.Circle(new Vector3(x, y - .12f, z), radius, 5),
                    AirfieldGeometry.Circle(new Vector3(x + radius * .2f, y + radius * .63f, z), radius * .28f, 5),
                });
            }
            RockOutcrop(detail, random, -120, -78);
            RockOutcrop(detail, random, 103, -86);
            RockOutcrop(detail, random, 54, 95);
            Surface("Meadow shrubs and exposed stone", parent, detail);
        }

        private static Tone TerrainTone(Vector3 point)
        {
            float x = point.x, z = point.z;
            float zones = Mathf.Sin(x * .062f + z * .036f) + Mathf.Sin(z * .095f - x * .021f) * .55f
                + Mathf.Cos(x * .137f + z * .14f) * .19f;
            if (point.y > 4f) return zones > .18f ? Tone.Hill : Tone.Moss;
            if (z < -57 || z > 79 || Mathf.Abs(x) > 125)
                return zones > .67f ? Tone.MeadowLight : zones < -.62f ? Tone.MeadowDeep : Tone.Meadow;
            if (z > -25 && z < -10) return zones > .3f ? Tone.Verge : Tone.MeadowLight;
            return zones > .9f ? Tone.MeadowLight : zones < -1f ? Tone.MeadowDeep : Tone.Meadow;
        }

        private static void Grove(AirfieldGeometry geometry, Random random, float cx, float cz, float rx, float rz, int count)
        {
            var planted = new System.Collections.Generic.List<Vector2>();
            for (int attempt = 0; attempt < count * 5 && planted.Count < count; attempt++)
            {
                float angle = Range(random, 0, Mathf.PI * 2);
                float radius = Mathf.Sqrt(Range(random, 0, 1));
                float x = cx + Mathf.Cos(angle) * radius * rx;
                float z = cz + Mathf.Sin(angle) * radius * rz;
                Vector2 location = P(x, z);
                if (planted.Exists(p => (p - location).sqrMagnitude < 8f)) continue;
                if (z > -52 && z < 79 && Mathf.Abs(x) < 126) continue;
                planted.Add(location);
                float height = Range(random, 2.8f, 7.3f);
                var tree = new Vector3(x, GroundHeight(x, z) - .25f, z);
                float turn = Range(random, 0, Mathf.PI);
                geometry.Column((int)Tone.Bark, tree, height * .53f, height * .043f, height * .031f, 5);
                if (attempt % 4 == 0)
                {
                    geometry.Loft((int)Tone.Broadleaf, new[]
                    {
                        AirfieldGeometry.Circle(tree + Vector3.up * (height * .34f), height * .18f, 6, turn),
                        AirfieldGeometry.Circle(tree + Vector3.up * (height * .63f), height * .34f, 6, turn),
                        AirfieldGeometry.Circle(tree + new Vector3(height * .08f, height * .94f, 0), height * .16f, 6, turn),
                    }, (int)Tone.BroadleafTip, (ring, side) => (int)(ring == 1 && side % 3 != 0 ? Tone.BroadleafTip : Tone.Broadleaf));
                    continue;
                }

                for (int layer = 0; layer < 3; layer++)
                {
                    float baseY = height * (.2f + layer * .2f);
                    float spread = height * (.3f - layer * .055f);
                    geometry.Loft((int)Tone.Pine, new[]
                    {
                        AirfieldGeometry.Circle(tree + Vector3.up * baseY, spread, 6, turn),
                        AirfieldGeometry.Circle(tree + Vector3.up * (baseY + height * .4f), spread * .095f, 6, turn),
                    }, (int)Tone.PineTip, (ring, side) => (int)(side == 2 ? Tone.PineTip : side >= 4 ? Tone.PineDeep : Tone.Pine));
                }
            }
        }

        private static void RockOutcrop(AirfieldGeometry geometry, Random random, float x, float z)
        {
            for (int i = 0; i < 8; i++)
            {
                float px = x + Range(random, -6.5f, 6.5f);
                float pz = z + Range(random, -3.8f, 3.8f);
                float size = Range(random, .35f, 2.2f);
                float angle = Range(random, 0, 3);
                var center = new Vector3(px, GroundHeight(px, pz) - .45f, pz);
                geometry.Loft((int)Tone.Stone, new[]
                {
                    AirfieldGeometry.Circle(center, size * .72f, 5, angle),
                    AirfieldGeometry.Circle(center + Vector3.up * (.4f + size * .55f), size, 5, angle),
                    AirfieldGeometry.Circle(center + new Vector3(size * .24f, .4f + size * 1.15f, 0), size * .52f, 5, angle),
                }, (int)Tone.StoneLight);
            }
        }

        private static float Range(Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();
    }
}
