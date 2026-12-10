using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Flat-ground review representation, separate from the air combat scale.
    // Prepare all geometry and renderers at bind; impact only reveals/repositions them.
    internal sealed class AircraftGroundWreck
    {
        private sealed class Fragment
        {
            internal Transform root;
            internal Vector3 velocity, spin;
            internal bool flying;
        }
        private readonly Transform body, left, right, tail;
        private readonly DamageTrailPool fx;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly Fragment[] sectionFragments = new Fragment[4];
        private readonly Fragment[] bodyFragments = new Fragment[5];
        private bool bodyLanded;
        private float revealDelay, smokeDebt, fireDebt;
        private float floor;
        private static readonly Vector3[] FireSites = {
            new Vector3(-.25f,1.15f,-1.7f), new Vector3(.35f,.85f,2.7f)
        };

        internal AircraftGroundWreck(Transform model, Transform owner, DamageTrailPool fx, MeshRenderer fallback)
        {
            this.fx = fx;
            var hull = Source(model, "Hull", fallback);
            var upper = Source(model, "Upper", fallback);
            var dark = Source(model, "Dark", fallback);
            body = Root(owner, model.name + " / CRASH01 crushed body");
            // Deliberately remodelled, not a rescaled intact RE01. Asymmetric, torn
            // planform, ~11.3-unit body length versus 17 airborne, with short wing stubs.
            Piece(body, "collapsed shell", Prism("crushed shell", new[] {
                P(-.75f,-5.7f),P(.55f,-5.2f),P(1.25f,-2.5f),P(1.35f,1.7f),
                P(.7f,3.8f),P(-.95f,3.5f),P(-1.35f,.6f),P(-1.1f,-3.3f)
            }, new[] {.35f,.48f,.9f,.75f,.63f,.9f,1.1f,.62f}, 1.18f), hull, .68f);
            Piece(body, "folded nose", Prism("folded nose", new[] {
                P(-.83f,2.7f),P(.75f,2.9f),P(.96f,4.2f),P(.12f,5.6f),P(-1.02f,4.8f)
            }, new[] {.68f,.65f,.38f,.19f,.43f}, .84f), upper, .58f);
            Piece(body, "exposed engine bed", Prism("exposed engine bed", new[] {
                P(-.72f,-3.65f),P(.72f,-3.25f),P(.84f,-.5f),P(-.65f,-.9f)
            }, new[] {1.05f,.92f,1.02f,.88f}, 1.28f, .52f), dark, .60f);
            left = Wing(body, upper, -1f, 5.85f);
            right = Wing(body, upper, 1f, 5.15f);
            tail = Root(body, "broken tail fins");
            for (int side = -1; side <= 1; side += 2)
            {
                Piece(tail, "folded fin", Prism("folded fin", new[] {
                    P(side*.45f,-3.7f), P(side*2.7f,-5.0f), P(side*2.2f,-5.9f), P(side*.5f,-5.2f)
                }, new[] {.52f,.25f,.48f,.8f}, .92f), upper, .66f);
            }
            tail.gameObject.SetActive(true);
            // Three reusable angular panel shapes: skin, folded strip and dark core.
            var panel = Prism("torn panel", new[] { P(-.9f,-.6f),P(.85f,-.45f),P(.72f,.4f),P(-.2f,.77f),P(-.8f,.3f) },
                new[] {.17f,.27f,.15f,.38f,.14f}, .35f);
            var strip = Prism("folded strip", new[] { P(-.32f,-.95f),P(.37f,-.7f),P(.22f,.95f),P(-.44f,.42f) },
                new[] {.18f,.24f,.4f,.55f}, .56f);
            var core = Prism("broken core", new[] { P(-.55f,-.45f),P(.62f,-.3f),P(.08f,.65f) },
                new[] {.35f,.48f,.22f}, .67f);
            Prepare(sectionFragments, owner, model.name + " / section scrap", panel, strip, core, upper, dark);
            Prepare(bodyFragments, owner, model.name + " / body scrap", panel, strip, core, upper, dark);
        }

        private Transform Wing(Transform parent, MeshRenderer src, float side, float span)
        {
            return Piece(parent, side < 0f ? "left torn wing" : "right torn wing", Prism("torn wing", new[] {
                P(side*.9f,1.5f),P(side*span,.55f),P(side*(span-.65f),-.15f),
                P(side*(span-.2f),-1.05f),P(side*1.1f,-1.8f)
            }, new[] {.65f,.24f,.55f,.15f,.34f}, .72f), src, .65f);
        }

        private static MeshRenderer Source(Transform model, string name, MeshRenderer fallback)
        {
            var child = model.Find(name);
            var renderer = child ? child.GetComponent<MeshRenderer>() : null;
            return renderer ? renderer : fallback;
        }
        private static Vector2 P(float x, float z) => new Vector2(x,z);
        private static Transform Root(Transform owner, string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(owner, false);
            return go.transform;
        }
        private static Transform Piece(Transform parent, string name, Mesh mesh, MeshRenderer source, float scorch)
        {
            var go = new GameObject(name);
            go.layer = source.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var material = source.sharedMaterial;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.lightProbeUsage = source.lightProbeUsage;
            renderer.reflectionProbeUsage = source.reflectionProbeUsage;
            // Per-renderer scorch; never mutate production livery materials.
            if (material)
            {
                var block = new MaterialPropertyBlock();
                foreach (string key in new[] { "_BaseColor", "_Color" })
                    if (material.HasProperty(key))
                    {
                        Color c = material.GetColor(key);
                        block.SetColor(key, new Color(c.r*scorch,c.g*scorch,c.b*scorch,c.a));
                    }
                renderer.SetPropertyBlock(block);
            }
            return go.transform;
        }
        private void Prepare(Fragment[] array, Transform owner, string label, Mesh panel, Mesh strip, Mesh core,
            MeshRenderer upper, MeshRenderer dark)
        {
            for (int i = 0; i < array.Length; i++)
            {
                var t = Piece(owner, label + " " + i, i%3==0 ? panel : i%3==1 ? strip : core,
                    i%3==2 ? dark : upper, i%3==2 ? .72f : .65f);
                t.gameObject.SetActive(false);
                array[i] = new Fragment { root = t };
            }
        }

        // Faceted irregular panel with a triangulated peaked roof and a flat base.
        // Mesh vertices are created once at bind; no imported mesh readability dependency.
        private Mesh Prism(string name, Vector2[] outline, float[] heights, float roof, float bottom = .025f)
        {
            var vertices = new List<Vector3>(outline.Length * 12);
            Vector2 avg = Vector2.zero;
            foreach (var p in outline) avg += p;
            avg /= outline.Length;
            Vector3 low = new Vector3(avg.x,bottom,avg.y), high = new Vector3(avg.x,roof,avg.y);
            Vector3 center = (low + high) * .5f;
            for (int i=0;i<outline.Length;i++)
            {
                int j = (i+1)%outline.Length;
                var a = new Vector3(outline[i].x,bottom,outline[i].y);
                var b = new Vector3(outline[j].x,bottom,outline[j].y);
                var c = new Vector3(a.x,heights[i],a.z);
                var d = new Vector3(b.x,heights[j],b.z);
                Face(vertices, low,b,a,center);
                Face(vertices, high,c,d,center);
                Face(vertices, a,b,d,center);
                Face(vertices, a,d,c,center);
            }
            var indices = new int[vertices.Count];
            for (int i=0;i<indices.Length;i++) indices[i]=i;
            var mesh = new Mesh { name = "CRASH01 / " + name, vertices = vertices.ToArray(),
                triangles = indices, uv = new Vector2[vertices.Count] };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }
        private static void Face(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            if (Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3f-center) < 0f) { var t=b; b=c; c=t; }
            v.Add(a); v.Add(b); v.Add(c);
        }

        internal void LandSection(Vector3 position, Vector3 heading, Vector3 velocity, float groundY, AircraftSection kind)
        {
            floor = groundY;
            float lift = Mathf.Clamp(position.y-floor,.45f,3.8f);
            position.y = floor;
            bool wing = kind != AircraftSection.Tail;
            Scatter(sectionFragments, position, heading, velocity, wing ? 1f : .78f, wing ? 4 : 3, lift);
            if (fx != null) fx.EmitGroundCrash(position, velocity, false, lift);
        }
        internal bool LandBody(Vector3 position, Vector3 heading, Vector3 velocity, float groundY, AircraftSection lost)
        {
            floor = groundY;
            position.y = floor;
            body.SetPositionAndRotation(position, Heading(heading));
            left.gameObject.SetActive(lost != AircraftSection.LeftWing);
            right.gameObject.SetActive(lost != AircraftSection.RightWing);
            tail.gameObject.SetActive(lost != AircraftSection.Tail);
            bodyLanded = true;
            smokeDebt = fireDebt = 1f;
            bool hasFx = fx != null && fx.HasCrashFx;
            revealDelay = hasFx ? .10f : 0f;
            body.gameObject.SetActive(!hasFx);
            Scatter(bodyFragments, position, heading, velocity, 1.25f, bodyFragments.Length);
            if (hasFx) fx.EmitGroundCrash(position, velocity, true);
            return hasFx;
        }
        private static Quaternion Heading(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction,Vector3.up) : Quaternion.identity;
        }
        private void Scatter(Fragment[] array, Vector3 p, Vector3 heading, Vector3 impactVelocity, float scale, int count, float lift = .45f)
        {
            Quaternion yaw = Heading(heading);
            Vector3 carry = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(impactVelocity,Vector3.up)*.06f,4.5f);
            for (int i=0;i<count;i++)
            {
                Fragment f = array[i];
                Vector3 dir = yaw * Quaternion.Euler(0f,31f+i*137.5f,0f) * Vector3.forward;
                f.root.SetPositionAndRotation(p + dir*(.55f + i*.27f)*scale + Vector3.up*(lift+i*.12f),
                    yaw*Quaternion.Euler(12f+i*27f,47f+i*83f,15f-i*24f));
                f.root.localScale = Vector3.one * scale * (i==0 ? 1.45f : i==1 ? 1.14f : .72f+i*.06f);
                f.velocity = dir*(5.2f+i*.75f)*scale + carry + Vector3.up*(4.4f+i*.65f);
                f.spin = new Vector3(110f+i*41f,60f+i*35f,(i%2==0?1f:-1f)*150f);
                f.flying = true;
                f.root.gameObject.SetActive(true);
            }
        }
        private void StepFragments(Fragment[] array, float dt)
        {
            foreach (Fragment f in array)
            {
                if (!f.flying) continue;
                var t = f.root;
                Vector3 next = t.position + f.velocity*dt + Vector3.down*(14f*dt*dt);
                f.velocity += Vector3.down*(28f*dt);
                t.rotation *= Quaternion.Euler(f.spin*dt);
                if (next.y <= floor+.035f && f.velocity.y < 0f)
                {
                    next.y = floor+.035f;
                    Vector3 flat = Vector3.ProjectOnPlane(t.forward,Vector3.up);
                    t.rotation = Heading(flat.sqrMagnitude > .01f ? flat : f.velocity);
                    f.flying = false;
                    f.velocity = Vector3.zero;
                }
                t.position = next;
            }
        }
        internal void Tick(float dt)
        {
            StepFragments(sectionFragments,dt);
            StepFragments(bodyFragments,dt);
            if (!bodyLanded) return;
            if (revealDelay > 0f)
            {
                revealDelay -= dt;
                if (revealDelay > 0f) return;
                body.gameObject.SetActive(true);
            }
            if (fx == null || !fx.HasCrashFx) return;
            smokeDebt = Mathf.Min(3f,smokeDebt+dt*4.5f);
            fireDebt = Mathf.Min(3f,fireDebt+dt*10f);
            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                foreach (var p in FireSites) fx.EmitGroundSmoke(body.TransformPoint(p));
            }
            while (fireDebt >= 1f)
            {
                fireDebt -= 1f;
                foreach (var p in FireSites) fx.EmitGroundFlame(body.TransformPoint(p));
            }
        }
        internal void Reset()
        {
            body.gameObject.SetActive(false);
            bodyLanded = false;
            revealDelay = smokeDebt = fireDebt = 0f;
            Hide(sectionFragments); Hide(bodyFragments);
        }
        private static void Hide(Fragment[] array)
        {
            foreach (Fragment f in array)
            { f.flying = false; f.velocity = Vector3.zero; f.root.gameObject.SetActive(false); }
        }
        internal void Dispose()
        {
            Reset();
            Object.Destroy(body.gameObject);
            foreach (var f in sectionFragments) Object.Destroy(f.root.gameObject);
            foreach (var f in bodyFragments) Object.Destroy(f.root.gameObject);
            foreach (var mesh in meshes) Object.Destroy(mesh);
            meshes.Clear();
        }
    }
}
