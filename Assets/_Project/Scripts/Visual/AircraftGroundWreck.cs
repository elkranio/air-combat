using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Ground review representation, separate from the air combat scale.
    // Prepare all geometry and renderers at bind; impact only reveals/repositions them.
    internal sealed class AircraftGroundWreck
    {
        private sealed class Fragment
        {
            internal Transform root;
            internal Vector3 velocity, spin;
            internal Bounds bounds;
            internal float floor;
            internal bool flying;
        }
        private readonly Transform body, left, right, tail;
        private readonly DamageTrailPool fx;
        private readonly IGroundImpactResponse groundResponse;
        private readonly CrashTerrainQuery terrain;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly Fragment[] sectionFragments = new Fragment[4];
        private readonly Fragment[] bodyFragments = new Fragment[5];
        private bool bodyLanded;
        private float revealDelay, smokeDebt, fireDebt;
        private float floor, slideRemaining;
        private AircraftSection bodyLost;
        private Vector3 bodyHeading;
        private sealed class FireZone
        {
            internal AircraftSection section;
            internal Vector3[] triangles, supports;
        }
        // Presentation-only random stream, independent of Unity gameplay random.
        private static readonly System.Random FireRandom = new System.Random();
        private readonly List<FireZone> fireZones = new List<FireZone>(7);
        private readonly Vector3[] fireSites = new Vector3[3];
        private int fireSiteCount;

        internal AircraftGroundWreck(Transform model, Transform owner, DamageTrailPool fx, MeshRenderer fallback, IGroundImpactResponse groundResponse = null, CrashTerrainQuery terrain = null)
        {
            this.fx = fx;
            this.groundResponse = groundResponse;
            this.terrain = terrain;
            var hull = Source(model, "Hull", fallback);
            var upper = Source(model, "Upper", fallback);
            var dark = Source(model, "Dark", fallback);
            body = Root(owner, model.name + " / CRASH01 crushed body");
            // Deliberately remodelled, not a rescaled intact RE01. Asymmetric, torn
            // planform, ~11.3-unit body length versus 17 airborne, with short wing stubs.
            Piece(body, "collapsed shell", Prism("crushed shell", new[] {
                P(-.75f,-5.7f),P(.55f,-5.2f),P(1.25f,-2.5f),P(1.35f,1.7f),
                P(.7f,3.8f),P(-.95f,3.5f),P(-1.35f,.6f),P(-1.1f,-3.3f)
            }, new[] {.35f,.48f,.9f,.75f,.63f,.9f,1.1f,.62f}, 1.18f, fireSection: AircraftSection.Body), hull, .68f);
            Piece(body, "folded nose", Prism("folded nose", new[] {
                P(-.83f,2.7f),P(.75f,2.9f),P(.96f,4.2f),P(.12f,5.6f),P(-1.02f,4.8f)
            }, new[] {.68f,.65f,.38f,.19f,.43f}, .84f, fireSection: AircraftSection.Body), upper, .58f);
            Piece(body, "exposed engine bed", Prism("exposed engine bed", new[] {
                P(-.72f,-3.65f),P(.72f,-3.25f),P(.84f,-.5f),P(-.65f,-.9f)
            }, new[] {1.05f,.92f,1.02f,.88f}, 1.28f, .52f, AircraftSection.Body), dark, .60f);
            left = Wing(body, upper, -1f, 5.85f);
            right = Wing(body, upper, 1f, 5.15f);
            tail = Root(body, "broken tail fins");
            for (int side = -1; side <= 1; side += 2)
            {
                Piece(tail, "folded fin", Prism("folded fin", new[] {
                    P(side*.45f,-3.7f), P(side*2.7f,-5.0f), P(side*2.2f,-5.9f), P(side*.5f,-5.2f)
                }, new[] {.52f,.25f,.48f,.8f}, .92f, fireSection: AircraftSection.Tail), upper, .66f);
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
            }, new[] {.65f,.24f,.55f,.15f,.34f}, .72f, fireSection: side < 0f ? AircraftSection.LeftWing : AircraftSection.RightWing), src, .65f);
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
                array[i] = new Fragment { root = t, bounds = t.GetComponent<MeshFilter>().sharedMesh.bounds };
            }
        }

        // Faceted irregular panel with a triangulated peaked roof and a flat base.
        // Mesh vertices are created once at bind; no imported mesh readability dependency.
        private Mesh Prism(string name, Vector2[] outline, float[] heights, float roof, float bottom = .025f,
            AircraftSection? fireSection = null)
        {
            var vertices = new List<Vector3>(outline.Length * 12);
            Vector2 avg = Vector2.zero;
            foreach (var p in outline) avg += p;
            avg /= outline.Length;
            Vector3 low = new Vector3(avg.x,bottom,avg.y), high = new Vector3(avg.x,roof,avg.y);
            Vector3 center = (low + high) * .5f;
            // Cache the actual authored roof triangles, only during bind.
            Vector3[] fireTriangles = fireSection.HasValue ? new Vector3[outline.Length * 3] : null;
            for (int i=0;i<outline.Length;i++)
            {
                int j = (i+1)%outline.Length;
                var a = new Vector3(outline[i].x,bottom,outline[i].y);
                var b = new Vector3(outline[j].x,bottom,outline[j].y);
                var c = new Vector3(a.x,heights[i],a.z);
                var d = new Vector3(b.x,heights[j],b.z);
                Face(vertices, low,b,a,center);
                Face(vertices, high,c,d,center);
                if (fireTriangles != null)
            {
                    fireTriangles[i*3] = high;
                    fireTriangles[i*3+1] = c;
                    fireTriangles[i*3+2] = d;
                }
                Face(vertices, a,b,d,center);
                Face(vertices, a,d,c,center);
            }
            var indices = new int[vertices.Count];
            for (int i=0;i<indices.Length;i++) indices[i]=i;
            var mesh = new Mesh { name = "CRASH01 / " + name, vertices = vertices.ToArray(),
                triangles = indices, uv = new Vector2[vertices.Count] };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            meshes.Add(mesh);
            if (fireTriangles != null)
            {
                var support = new Vector3[outline.Length+1];
                support[0] = low;
                for (int i=0;i<outline.Length;i++) support[i+1]=new Vector3(outline[i].x,bottom,outline[i].y);
                fireZones.Add(new FireZone { section = fireSection.Value, triangles = fireTriangles, supports = support });
            }
            return mesh;
        }
        private static void Face(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            if (Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3f-center) < 0f) { var t=b; b=c; c=t; }
            v.Add(a); v.Add(b); v.Add(c);
        }

        private bool IsWater(Vector3 p)
            => groundResponse is IGroundSurfaceQuery surface && surface.KindAt(p) == GroundSurfaceKind.Water;

        internal void LandSection(Vector3 position, Vector3 heading, Vector3 velocity, float groundY, AircraftSection kind)
        {
            floor = groundY;
            float y = terrain != null ? terrain.Height(position,floor) : floor;
            float lift = Mathf.Clamp(position.y-y,.45f,3.8f);
            position.y = y;
            if (IsWater(position))
            {
                // The airborne section is already hidden by its rig. No floating
                // metal fragments, ground fire or dry-land blast on the water.
                groundResponse.React(GroundImpactEvent.Crash(position, velocity, false));
                return;
            }
            bool wing = kind != AircraftSection.Tail;
            Scatter(sectionFragments, position, heading, velocity, wing ? 1f : .78f, wing ? 4 : 3, lift);
            if (fx != null) fx.EmitGroundCrash(position, velocity, false, lift);
            groundResponse?.React(GroundImpactEvent.Crash(position, velocity, false));
        }
        internal bool LandBody(Vector3 position, Vector3 heading, Vector3 velocity, float groundY, AircraftSection lost)
        {
            floor = groundY;
            position.y = terrain != null ? terrain.Height(position,floor) : floor;
            if (IsWater(position))
            {
                // Explicitly handled even if optional FX are unavailable: prevent
                // the legacy ground explosion fallback and persistent wreck fire.
                groundResponse.React(GroundImpactEvent.Crash(position, velocity, true));
                return true;
            }
            bodyLost=lost; bodyHeading=heading;
            body.SetPositionAndRotation(position, Heading(heading));
            slideRemaining = 0f;
            if (terrain != null)
            {
                FitBody(position);
                if (terrain.Normal(position,3f,floor).y < .7071068f) slideRemaining=.65f;
            }
            left.gameObject.SetActive(lost != AircraftSection.LeftWing);
            right.gameObject.SetActive(lost != AircraftSection.RightWing);
            tail.gameObject.SetActive(lost != AircraftSection.Tail);
            ChooseFireSites(lost);
            bodyLanded = true;
            smokeDebt = fireDebt = 1f;
            bool hasFx = fx != null && fx.HasCrashFx;
            revealDelay = hasFx ? .10f : 0f;
            body.gameObject.SetActive(!hasFx);
            Scatter(bodyFragments, position, heading, velocity, 1.25f, bodyFragments.Length);
            if (hasFx) fx.EmitGroundCrash(position, velocity, true);
            groundResponse?.React(GroundImpactEvent.Crash(position, velocity, true));
            return hasFx;
        }
        private void FitBody(Vector3 p)
        {
            p.y=terrain.Height(p,floor);
            body.SetPositionAndRotation(p,terrain.Align(p,bodyHeading,3f,floor));
            float raise=float.NegativeInfinity;
            foreach (var zone in fireZones)
            {
                if (!Retained(zone,bodyLost)) continue;
                foreach (Vector3 local in zone.supports)
                {
                    Vector3 world=body.TransformPoint(local);
                    raise=Mathf.Max(raise,terrain.Height(world,floor)-world.y);
                }
            }
            if (!float.IsNegativeInfinity(raise)) body.position += Vector3.up*(raise+.035f);
        }

        private static bool Retained(FireZone zone, AircraftSection lost)
            => zone.section == AircraftSection.Body || zone.section != lost;

        private void ChooseFireSites(AircraftSection lost)
        {
            fireSiteCount = 0;
            int wanted = FireRandom.Next(1, fireSites.Length + 1);
            int used = 0;
            // Sample different retained pieces without replacement. Try several
            // points per piece to keep separate plumes apart at gameplay scale.
            while (fireSiteCount < wanted)
            {
                int available = 0;
                for (int i = 0; i < fireZones.Count; i++)
                    if ((used & (1 << i)) == 0 && Retained(fireZones[i], lost)) available++;
                if (available == 0) break;
                int pick = FireRandom.Next(available);
                int index = 0;
                for (; index < fireZones.Count; index++)
                {
                    if ((used & (1 << index)) != 0 || !Retained(fireZones[index], lost)) continue;
                    if (pick-- == 0) break;
                }
                used |= 1 << index;
                var triangles = fireZones[index].triangles;
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    int start = FireRandom.Next(triangles.Length / 3) * 3;
                    float u = (float)FireRandom.NextDouble(), v = (float)FireRandom.NextDouble();
                    if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                    Vector3 a = triangles[start], b = triangles[start+1], c = triangles[start+2];
                    // Bias slightly away from the raw torn edge, still continuous.
                    Vector3 p = Vector3.Lerp(a + (b-a)*u + (c-a)*v, (a+b+c)/3f, .15f);
                    bool separated = true;
                    for (int j = 0; j < fireSiteCount; j++)
                        if (DamageTrailRegion.DistanceXZ(p, fireSites[j]) < 4f) { separated = false; break; }
                    if (!separated) continue;
                    // Where pieces overlap, put the source on the highest retained
                    // roof at this XZ rather than burying it in the engine or shell.
                    foreach (var zone in fireZones)
                    {
                        if (!Retained(zone, lost)) continue;
                        var roof = zone.triangles;
                        for (int j = 0; j < roof.Length; j += 3)
                        {
                            var projected = new DamageTrailRegion(roof[j], roof[j+1], roof[j+2]).Project(p);
                            if (DamageTrailRegion.DistanceXZ(p, projected) <= 1e-6f)
                                p.y = Mathf.Max(p.y, projected.y);
                        }
                    }
                    p.y += .06f;
                    fireSites[fireSiteCount++] = p;
                    break;
                }
            }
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
                f.floor = floor;
                if (terrain != null)
                {
                    float gap=terrain.BoxClearance(f.root,f.root.position,f.bounds,f.floor,out _);
                    if (gap<.05f) f.root.position+=Vector3.up*(.05f-gap);
                }
                f.flying = true;
                f.root.gameObject.SetActive(true);
            }
        }
        private void StepFragments(Fragment[] array, float dt)
        {
            foreach (Fragment f in array)
            {
                if (!f.flying || !f.root) continue;
                var t = f.root;
                Vector3 next = t.position + f.velocity*dt + Vector3.down*(14f*dt*dt);
                f.velocity += Vector3.down*(28f*dt);
                t.rotation *= Quaternion.Euler(f.spin*dt);
                if (terrain != null)
                {
                    float gap=terrain.BoxClearance(t,next,f.bounds,f.floor,out _);
                    if (gap<=0f)
                    {
                        if (IsWater(next)) { t.gameObject.SetActive(false); f.flying=false; f.velocity=Vector3.zero; continue; }
                        Vector3 heading=Vector3.ProjectOnPlane(t.forward,Vector3.up);
                        if (heading.sqrMagnitude<.01f) heading=f.velocity;
                        t.rotation=terrain.Align(next,heading,.55f,f.floor);
                        next.y=terrain.Height(next,f.floor);
                        float rest=terrain.BoxClearance(t,next,f.bounds,f.floor,out _);
                        next.y+=.035f-rest;
                        f.flying=false; f.velocity=Vector3.zero;
                    }
                    t.position=next;
                    continue;
                }
                if (next.y <= f.floor+.035f && f.velocity.y < 0f)
                {
                    next.y = f.floor+.035f;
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
            if (!bodyLanded || !body) return;
            if (revealDelay > 0f)
            {
                revealDelay -= dt;
                if (revealDelay > 0f) return;
                body.gameObject.SetActive(true);
            }
            if (terrain != null && slideRemaining>0f)
            {
                Vector3 p=body.position;
                Vector3 n=terrain.Normal(p,3f,floor);
                float step=Mathf.Min(dt,slideRemaining);
                slideRemaining-=step;
                if (n.y>=.7071068f) slideRemaining=0f;
                else
                {
                    Vector3 down=Vector3.ProjectOnPlane(Vector3.down,n).normalized;
                    p+=down*(11f*step);
                    if (!IsWater(p)) FitBody(p); else slideRemaining=0f;
                }
            }
            if (fx == null || !fx.HasCrashFx) return;
            smokeDebt = Mathf.Min(3f,smokeDebt+dt*4.5f);
            fireDebt = Mathf.Min(3f,fireDebt+dt*10f);
            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                for (int i = 0; i < fireSiteCount; i++) fx.EmitGroundSmoke(body.TransformPoint(fireSites[i]));
            }
            while (fireDebt >= 1f)
            {
                fireDebt -= 1f;
                for (int i = 0; i < fireSiteCount; i++) fx.EmitGroundFlame(body.TransformPoint(fireSites[i]));
            }
        }
        internal void Reset()
        {
            // The scene owner can be destroyed before its Watcher during exit.
            // Unity destroyed objects are false even if the C# reference exists.
            if (body) body.gameObject.SetActive(false);
            bodyLanded = false;
            fireSiteCount = 0;
            revealDelay = smokeDebt = fireDebt = slideRemaining = 0f;
            Hide(sectionFragments); Hide(bodyFragments);
        }
        private static void Hide(Fragment[] array)
        {
            foreach (Fragment f in array)
            {
                f.flying = false;
                f.velocity = Vector3.zero;
                if (f.root) f.root.gameObject.SetActive(false);
            }
        }
        internal void Dispose()
        {
            Reset();
            if (body) Object.Destroy(body.gameObject);
            foreach (var f in sectionFragments) if (f.root) Object.Destroy(f.root.gameObject);
            foreach (var f in bodyFragments) if (f.root) Object.Destroy(f.root.gameObject);
            foreach (var mesh in meshes) if (mesh) Object.Destroy(mesh);
            meshes.Clear();
        }
    }
}
