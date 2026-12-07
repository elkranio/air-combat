using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // Pooled scenery sampled from the director's clock. Holding, replaying and
    // scrubbing show the same polygons and light accents at the same time.
    internal sealed class BulwarkSequenceEffects
    {
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material white, cyan, gold, ember, soot, ash;
        private readonly MeshRenderer[] fire = new MeshRenderer[7], smoke = new MeshRenderer[11];
        private readonly LineRenderer[] wakes = new LineRenderer[4];
        private readonly Burst[] bursts = new Burst[4];
        private readonly Light spill;

        private sealed class Burst
        {
            public readonly Transform Root;
            public readonly MeshRenderer Core;
            public readonly MeshRenderer[] Clouds = new MeshRenderer[6];
            public readonly LineRenderer[] Glints = new LineRenderer[9];

            public Burst(BulwarkSequenceEffects fx, string name, bool cool)
            {
                Root = new GameObject(name).transform;
                Root.SetParent(fx.root.transform, false);
                Core = fx.Shape(Root, "Core", fx.white);
                for (int i = 0; i < Clouds.Length; i++)
                    Clouds[i] = fx.Shape(Root, "Facet", cool ? fx.cyan : fx.gold);
                for (int i = 0; i < Glints.Length; i++)
                    Glints[i] = MakeLine(Root, "Glint", i % 3 == 0 ? fx.white : cool ? fx.cyan : fx.gold);
            }
        }

        public BulwarkSequenceEffects(Transform stage, Shader paint)
        {
            root = new GameObject("C04c.3 / sampled effects");
            root.transform.SetParent(stage, false);
            mesh = CreateFacet();
            white = Paint(paint, "White", new Color(1f, .97f, .84f));
            cyan = Paint(paint, "Ion blue", new Color(.43f, .86f, .98f));
            gold = Paint(paint, "Gold", new Color(1f, .65f, .13f));
            ember = Paint(paint, "Ember", new Color(.96f, .24f, .055f));
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            soot = Paint(lit ? lit : paint, "Soot", new Color(.18f, .20f, .22f));
            ash = Paint(lit ? lit : paint, "Ash", new Color(.31f, .34f, .36f));
            for (int i = 0; i < bursts.Length; i++)
                bursts[i] = new Burst(this, i == 0 ? "Release flare" : "Scenic cue " + i, i == 0);
            for (int i = 0; i < wakes.Length; i++)
                wakes[i] = MakeLine(root.transform, "Wake " + i, i == 0 ? gold : cyan);
            for (int i = 0; i < fire.Length; i++)
                fire[i] = Shape(root.transform, "Fire", i >= 5 ? white : i % 2 == 0 ? ember : gold);
            for (int i = 0; i < smoke.Length; i++)
                smoke[i] = Shape(root.transform, "Smoke", i < 4 ? soot : ash);
            spill = new GameObject("Local flash spill", typeof(Light)).GetComponent<Light>();
            spill.transform.SetParent(root.transform, false);
            spill.type = LightType.Point;
            spill.color = new Color(1f, .57f, .18f);
            spill.range = 25f;
            root.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (root && root.activeSelf != visible) root.SetActive(visible);
        }

        public void SampleWake(int index, Vector3 position, Vector3 direction, float intensity)
        {
            var line = wakes[index];
            line.enabled = intensity > 0f;
            if (!line.enabled) return;
            line.SetPosition(0, position);
            line.SetPosition(1, position - direction * (index == 0 ? 13f : 7f) * intensity);
            line.startWidth = (index == 0 ? .8f : .45f) * intensity;
            line.endWidth = .02f;
        }

        public void SampleBurst(int index, Vector3 origin, float age, float size)
        {
            var burst = bursts[index];
            bool ground = index == 3;
            float life = ground ? .78f : index == 0 ? .27f : .46f;
            burst.Root.gameObject.SetActive(age >= 0f && age < life);
            if (!burst.Root.gameObject.activeSelf) return;
            burst.Root.localPosition = origin;
            float u = age / life;
            float opening = 1f - Mathf.Exp(-age * 34f);
            float tail = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1f, u));
            float hot = 1f - Mathf.Clamp01(age / (ground ? .23f : .16f));
            Place(burst.Core, hot > 0f, Vector3.right * (size * .40f),
                new Vector3(.84f, 1.06f, 1.55f) * size * (.34f + opening) * hot, age * 160f);
            for (int i = 0; i < burst.Clouds.Length; i++)
            {
                Vector3 ray = Ray(i, index);
                var facet = burst.Clouds[i];
                bool luminous = age < (i % 3 == 0 ? .08f : .16f);
                facet.sharedMaterial = index == 0 ? cyan : luminous ? (i % 3 == 0 ? ember : gold) : i % 2 == 0 ? soot : ash;
                float mass = (.18f + opening * (.34f + i % 3 * .05f)) * tail * size;
                Vector3 center = ray * size * (.12f + .54f * opening + u * .94f) +
                    Vector3.up * (ground ? 7f : 2f) * age;
                Place(facet, true, center, new Vector3(.84f, 1f, i % 2 == 0 ? 1.2f : .8f) * mass, 29f * i + age * 110f);
            }
            for (int i = 0; i < burst.Glints.Length; i++)
            {
                var line = burst.Glints[i];
                Vector3 ray = Ray(i, index + 3);
                float front = size * (.52f + .55f * opening + u * (1.48f + i % 3 * .38f));
                line.enabled = u < .73f;
                if (!line.enabled) continue;
                Vector3 layer = Vector3.right * (size * .28f);
                line.SetPosition(0, layer + ray * (front - size * .43f * tail));
                line.SetPosition(1, layer + ray * front);
                line.startWidth = .12f * tail;
                line.endWidth = (ground ? .72f : .44f) * tail;
            }
        }

        public void SampleAftermath(Vector3 origin, float age)
        {
            spill.enabled = age >= 0f && age < .24f;
            if (spill.enabled)
            {
                spill.transform.localPosition = origin + new Vector3(3f, 3f, 0f);
                spill.intensity = 9f * (1f - age / .24f);
            }
            for (int i = 0; i < fire.Length; i++)
            {
                float flicker = .66f + .2f * Mathf.Sin(age * (21f + i * 2f) + i * 2.4f);
                var center = origin + new Vector3(i >= 5 ? 2f : (i % 3 - 1) * 1.25f,
                    i >= 5 ? .3f : .8f + flicker * .9f, (i % 5 - 2) * 1.28f);
                var size = new Vector3(1.38f, 4.9f * flicker, 1.28f) * (i >= 5 ? .58f : 1f);
                Place(fire[i], age >= 0f, center, size, i * 21f);
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                float born = i * .109f;
                float u = Mathf.Repeat(Mathf.Max(0f, age - born), 1.4f) / 1.4f;
                Vector3 drift = new Vector3(-3.3f * u + (i % 3 - 1) * .75f,
                    1.6f + 17f * u, .7f + 15f * u + Mathf.Sin(i * 2f) * 1.7f);
                float mass = (1.25f + 3.6f * u) * Mathf.SmoothStep(0f, 1f, 1f - u * u);
                Place(smoke[i], age >= born && mass > .04f, origin + drift,
                    new Vector3(1.1f, 1f, 1.28f) * mass, i * 37f + u * 68f);
            }
        }

        private static Vector3 Ray(int i, int cue)
        {
            float angle = i * 2.399963f + cue * .63f;
            return new Vector3((i % 3 - 1) * .32f, Mathf.Sin(angle), Mathf.Cos(angle));
        }

        private static void Place(MeshRenderer part, bool active, Vector3 pos, Vector3 size, float angle)
        {
            part.enabled = active;
            if (!active) return;
            part.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(angle * .65f, angle, -angle * .24f));
            part.transform.localScale = size;
        }

        private MeshRenderer Shape(Transform parent, string name, Material paint)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static LineRenderer MakeLine(Transform parent, string name, Material paint)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>();
            line.sharedMaterial = paint;
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static Material Paint(Shader shader, string name, Color color)
        {
            var paint = new Material(shader) { name = "C04c.3 / " + name };
            paint.SetColor("_BaseColor", color);
            return paint;
        }

        private static Mesh CreateFacet()
        {
            const float p = 1.618034f;
            var vertices = new[] {
                new Vector3(-1,p,0), new Vector3(1,p,0), new Vector3(-1,-p,0), new Vector3(1,-p,0),
                new Vector3(0,-1,p), new Vector3(0,1,p), new Vector3(0,-1,-p), new Vector3(0,1,-p),
                new Vector3(p,0,-1), new Vector3(p,0,1), new Vector3(-p,0,-1), new Vector3(-p,0,1)
            };
            for (int i = 0; i < vertices.Length; i++) vertices[i] *= .48f;
            int[] faces = {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var corners = new Vector3[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                corners[i] = vertices[faces[i]];
                faces[i] = i;
            }
            var mesh = new Mesh { name = "C04c.3 / effect facet", vertices = corners, triangles = faces };
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Dispose()
        {
            if (root)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            Object.Destroy(mesh);
            foreach (var paint in new[] { white, cyan, gold, ember, soot, ash }) Object.Destroy(paint);
        }
    }
}
