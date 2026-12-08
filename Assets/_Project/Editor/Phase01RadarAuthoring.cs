using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // RADAR01: permanent two-mesh art prefab, authored only in the locked review scene.
    public static class Phase01RadarAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Art = "Assets/_Project/Art/AirfieldRadar";
        private const string Prefab = "Assets/_Project/Prefabs/AirfieldRadar.prefab";
        private const string InstanceName = "R01  Airfield surveillance radar";
        private const string Palette = "Assets/_Project/Art/Phase01VisualLock/Materials/";
        private const int Concrete = 0, Wall = 1, Shade = 2, Teal = 3, LightTeal = 4, Frame = 5, Orange = 6, Dark = 7;
        private static readonly string[] MaterialFiles = {
            "041_Concrete__VISUAL02_.mat", "043_Wall__VISUAL02_.mat", "044_WallShade__VISUAL02_.mat",
            "045_Roof__VISUAL02_.mat", "046_RoofLight__VISUAL02_.mat", "036_Frame.mat",
            "052_Orange.mat", "047_Door.mat"
        };

        [MenuItem("Air Combat/Authoring/Phase 01/Install airfield radar (RADAR01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("RADAR01: stop Play Mode and finish compilation first.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("RADAR01: explicitly save or discard changes and close additive scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("RADAR01: locked scene missing; complete VISUAL_LOCK01 first.");
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().Single(r => r.name == "03  Hangars and flight operations").transform;
            var terrain = scene.GetRootGameObjects().Single(r => r.name == "01  Terrain and woodland").transform;
            if (root.Find(InstanceName) || AssetDatabase.IsValidFolder(Art) || AssetDatabase.LoadMainAssetAtPath(Prefab))
                throw new InvalidOperationException("RADAR01: output already exists; refusing to overwrite the radar or its assets.");
            var materials = MaterialFiles.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Palette + n)).ToArray();
            if (materials.Any(m => !m)) throw new InvalidOperationException("RADAR01: approved palette incomplete.");
            var ground = terrain.Find("Meadow and faceted terrain").GetComponent<MeshFilter>();
            // Airfield-local coordinates; inherit the existing +30 degree root yaw.
            var site = new Vector3(65f, 0f, 59f);
            var world = root.TransformPoint(site);
            site.y = root.InverseTransformPoint(new Vector3(world.x, SurfaceY(ground, world), world.z)).y;
            var body = BuildBody();
            var head = BuildHead();
            GameObject temp = null, instance = null;
            bool saved = false, artCreated = false, prefabCreated = false;
            try
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
                    throw new InvalidOperationException("RADAR01: expected production Prefabs folder.");
                var folder = AssetDatabase.CreateFolder("Assets/_Project/Art", "AirfieldRadar");
                artCreated = !string.IsNullOrEmpty(folder);
                if (!artCreated || AssetDatabase.GUIDToAssetPath(folder) != Art)
                    throw new InvalidOperationException("RADAR01: cannot create mesh folder.");
                AssetDatabase.CreateAsset(body, Art + "/Radar_Pedestal.asset");
                AssetDatabase.CreateAsset(head, Art + "/Radar_Antenna.asset");
                temp = new GameObject("AirfieldRadar");
                Attach(temp.transform, "Foundation and drive", body, materials, Vector3.zero);
                var moving = Attach(temp.transform, "Rotating antenna", head, materials, new Vector3(0, 11.6f, 0));
                moving.transform.localRotation = Quaternion.Euler(0, 18f, 0);
                moving.AddComponent<AirfieldRadarSweep>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(temp, Prefab);
                prefabCreated = AssetDatabase.LoadMainAssetAtPath(Prefab) != null;
                if (!prefab) throw new InvalidOperationException("RADAR01: prefab save failed.");
                Object.DestroyImmediate(temp); temp = null;
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                if (!instance) throw new InvalidOperationException("RADAR01: prefab placement failed.");
                instance.name = InstanceName;
                instance.transform.localPosition = site;
                instance.transform.localRotation = Quaternion.identity;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("RADAR01: scene save failed.");
                saved = true;
                Selection.activeGameObject = instance;
                Debug.Log($"RADAR01: installed at {site}; {body.vertexCount + head.vertexCount} vertices, 2 meshes. Antenna rotates every 7 seconds in Play Mode.", instance);
            }
            catch
            {
                if (temp) Object.DestroyImmediate(temp);
                if (!saved)
                {
                    if (instance) Object.DestroyImmediate(instance);
                    if (prefabCreated) AssetDatabase.DeleteAsset(Prefab);
                    if (artCreated) AssetDatabase.DeleteAsset(Art);
                    if (body && !AssetDatabase.Contains(body)) Object.DestroyImmediate(body);
                    if (head && !AssetDatabase.Contains(head)) Object.DestroyImmediate(head);
                    // Do not save an unsuccessful edit or silently discard any scene state.
                }
                throw;
            }
        }

        private static GameObject Attach(Transform parent, string name, Mesh mesh, Material[] materials, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        // Ground mesh is intentionally queried without adding physics colliders to the scene.
        private static float SurfaceY(MeshFilter ground, Vector3 world)
        {
            if (!ground || !ground.sharedMesh || !ground.sharedMesh.isReadable)
                throw new InvalidOperationException("RADAR01: expected readable locked terrain mesh.");
            var local = ground.transform.InverseTransformPoint(world);
            var v = ground.sharedMesh.vertices;
            float best = float.NegativeInfinity;
            for (int s = 0; s < ground.sharedMesh.subMeshCount; ++s)
            {
                var ix = ground.sharedMesh.GetTriangles(s);
                for (int i = 0; i < ix.Length; i += 3)
                {
                    Vector3 a = v[ix[i]], b = v[ix[i+1]], c = v[ix[i+2]];
                    float det = (b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                    if (Mathf.Abs(det) < .00001f) continue;
                    float u = ((b.z-c.z)*(local.x-c.x)+(c.x-b.x)*(local.z-c.z))/det;
                    float w = ((c.z-a.z)*(local.x-c.x)+(a.x-c.x)*(local.z-c.z))/det;
                    float t = 1-u-w;
                    if (u >= -.0001f && w >= -.0001f && t >= -.0001f)
                        best = Mathf.Max(best, a.y*u+b.y*w+c.y*t);
                }
            }
            if (float.IsNegativeInfinity(best)) throw new InvalidOperationException("RADAR01: site outside terrain.");
            local.y = best;
            return ground.transform.TransformPoint(local).y;
        }

        private static Mesh BuildBody()
        {
            var b = new Model();
            // Chamfered concrete hardstand, sunken lower edge and raised plinth.
            b.Chamfer(new Vector3(0,.12f,0), 11.2f,9.2f,.55f,.65f,Concrete,Shade);
            b.Chamfer(new Vector3(0,.62f,.35f), 5.2f,5.1f,.55f,.46f,Concrete,Wall);
            b.Frustum(0,.35f,.895f,1.08f,2.4f,2.0f,8,Shade,Wall);
            b.Frustum(0,.35f,1.08f,5.0f,2.0f,1.35f,8,Wall,Wall);
            b.Frustum(0,.35f,5.0f,9.95f,1.35f,1.10f,8,Wall,Wall);
            b.Frustum(0,.35f,9.95f,10.48f,1.65f,1.65f,8,Frame,Teal);
            b.Frustum(0,0,10.48f,11.50f,1.30f,1.30f,10,Teal,LightTeal);
            b.Frustum(0,0,11.50f,11.7f,1.48f,1.48f,10,Dark,Frame);
            // Four structural buttresses and visible maintenance seam.
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i*90+45, 0);
                b.Beam(q*new Vector3(2.2f,1.05f,0)+new Vector3(0,0,.35f),
                    q*new Vector3(1.0f,7.2f,0)+new Vector3(0,0,.35f), .38f,.46f,Shade);
                b.Box(q*new Vector3(2.18f,1.00f,0)+new Vector3(0,0,.35f),new Vector3(.65f,.2f,.7f),q,Frame);
            }
            b.Box(new Vector3(0,2.05f,-1.45f), new Vector3(1.20f,1.90f,.14f),Quaternion.identity,Dark);
            b.Box(new Vector3(.40f,2.05f,-1.55f),new Vector3(.12f,.28f,.12f),Quaternion.identity,Orange);
            // Ladder is geometry, not a texture; robust silhouette at game distance.
            for (int sign = -1; sign <= 1; sign += 2)
                b.Beam(new Vector3(sign*.43f,1.2f,2.20f),new Vector3(sign*.43f,10.1f,1.66f),.14f,.14f,Frame);
            for (int i = 0; i < 13; i++)
            {
                float y = 1.65f+i*.65f;
                float z = Mathf.Lerp(2.20f,1.66f,(y-1.2f)/8.9f);
                b.Box(new Vector3(0,y,z),new Vector3(.94f,.13f,.15f),Quaternion.identity,Frame);
            }
            // Equipment cabinet, sloped cap, vent rows, warning stripe and conduit.
            b.Chamfer(new Vector3(-3.55f,.68f,-.5f),2.6f,2.4f,.35f,.2f,Shade,Concrete);
            b.Chamfer(new Vector3(-3.55f,1.65f,-.5f),2.2f,2.0f,1.7f,.17f,Teal,LightTeal);
            b.Chamfer(new Vector3(-3.55f,2.58f,-.5f),2.36f,2.16f,.19f,.18f,LightTeal,Teal);
            b.Box(new Vector3(-3.55f,1.68f,-1.53f),new Vector3(1.65f,1.35f,.12f),Quaternion.identity,Shade);
            for (int i=0;i<4;i++) b.Box(new Vector3(-3.55f,1.90f+i*.16f,-1.61f),new Vector3(1.2f,.07f,.09f),Quaternion.identity,Dark);
            b.Box(new Vector3(-2.87f,1.52f,-1.63f),new Vector3(.12f,.28f,.12f),Quaternion.identity,Orange);
            b.Beam(new Vector3(-2.5f,.95f,-.45f),new Vector3(-1.5f,.95f,-.45f),.18f,.18f,Frame);
            // Small safety bollards around the equipment side, not a decorative fence.
            foreach (float x in new[]{-4.9f,4.9f})
            {
                b.Frustum(x,-3.35f,.40f,1.58f,.17f,.17f,8,Frame,Orange);
                b.Frustum(x,-3.35f,1.58f,1.90f,.19f,.19f,8,Orange,Orange);
            }
            return b.Finish("Radar_Pedestal");
        }

        private static Vector3 Panel(float x, float y)
        {
            // Shallow curved panel in plan; tiny backward rake for a readable 3D silhouette.
            return new Vector3(x,y,.0175f*x*x-.14f*(y-2.7f));
        }

        private static Mesh BuildHead()
        {
            var b = new Model();
            b.Frustum(0,0,0,.45f,1.26f,1.26f,10,Frame,LightTeal);
            b.Chamfer(new Vector3(0,.88f,0),3.7f,2.9f,1.02f,.35f,Teal,LightTeal);
            // Twin yokes and their diagonal supports on the back of the antenna.
            foreach (int side in new[]{-1,1})
            {
                b.Beam(new Vector3(side*1.25f,1.03f,-.90f),new Vector3(side*3.1f,3.55f,-.65f),.55f,.65f,Frame);
                b.Beam(new Vector3(side*.9f,1.16f,.9f),new Vector3(side*3.1f,2.0f,.65f),.45f,.48f,Teal);
            }
            float[] x = {-8,-6.2f,-4.1f,-2.05f,0,2.05f,4.1f,6.2f,8};
            // Rounded/chamfered antenna corners, thick exterior framing and five open slats.
            for (int i=0;i<x.Length-1;i++)
            {
                float a=x[i], c=x[i+1];
                float lowA=Mathf.Abs(a)>7.9f?1.90f:1.45f, lowC=Mathf.Abs(c)>7.9f?1.90f:1.45f;
                float hiA=Mathf.Abs(a)>7.9f?4.70f:5.15f, hiC=Mathf.Abs(c)>7.9f?4.70f:5.15f;
                b.Beam(Panel(a,lowA),Panel(c,lowC),.35f,.40f,Teal);
                b.Beam(Panel(a,hiA),Panel(c,hiC),.38f,.42f,LightTeal);
                for (int row=0;row<5;row++)
                {
                    float y=2.04f+row*.65f;
                    b.Beam(Panel(a,y),Panel(c,y),.22f,.36f,row%2==0?Teal:LightTeal);
                }
                // Back chord gives the curved reflector genuine thickness.
                b.Beam(Panel(a,3.35f)+Vector3.back*.64f,Panel(c,3.35f)+Vector3.back*.64f,.30f,.38f,Frame);
            }
            for (int i=0;i<x.Length;i++)
            {
                float a=x[i]; bool end=i==0||i==x.Length-1;
                float low=end?1.90f:1.45f, hi=end?4.70f:5.15f;
                b.Beam(Panel(a,low),Panel(a,hi),end ? .38f : .23f, end ? .40f : .28f, end ? LightTeal : Frame);
                if (!end && i%2==0)
                {
                    var back=Panel(a,3.35f)+Vector3.back*.64f;
                    b.Beam(back,Panel(a,low),.22f,.22f,Frame);
                    b.Beam(back,Panel(a,hi),.22f,.22f,Frame);
                }
            }
            // Readable solid feed housing and a forward feed bar, rather than a flat fence.
            b.Chamfer(new Vector3(0,3.33f,-.67f),1.6f,1.12f,1.15f,.19f,Teal,LightTeal);
            foreach (int side in new[]{-1,1})
                b.Beam(Panel(side*3.1f,3.35f),new Vector3(side*.9f,3.35f,2.6f),.26f,.26f,Frame);
            b.Beam(new Vector3(-2.7f,3.35f,2.6f),new Vector3(2.7f,3.35f,2.6f),.32f,.48f,LightTeal);
            b.Box(new Vector3(0,3.35f,2.77f),new Vector3(1.05f,.58f,.48f),Quaternion.identity,Teal);
            foreach (int side in new[]{-1,1})
                b.Box(Panel(side*7.7f,3.35f)+Vector3.forward*.18f,new Vector3(.32f,.62f,.23f),Quaternion.identity,Orange);
            return b.Finish("Radar_Antenna");
        }

        // Flat-shaded, outward-facing geometry. Material slots match the approved palette.
        // No primitive GameObjects, hidden colliders, textures or runtime mesh generation.
        private sealed class Model
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] triangles = Enumerable.Range(0, MaterialFiles.Length).Select(_=>new List<int>()).ToArray();
            private void Face(int mat, Vector3 center, params Vector3[] p)
            {
                var normal=Vector3.Cross(p[1]-p[0],p[2]-p[0]);
                if (Vector3.Dot(normal,p[0]-center)<0) Array.Reverse(p);
                int start=vertices.Count;
                vertices.AddRange(p);
                for(int i=1;i<p.Length-1;i++) { triangles[mat].Add(start); triangles[mat].Add(start+i); triangles[mat].Add(start+i+1); }
            }
            private void Rings(Vector3[] lo, Vector3[] hi, int side, int top)
            {
                Vector3 center=(lo.Aggregate(Vector3.zero,(a,p)=>a+p)+hi.Aggregate(Vector3.zero,(a,p)=>a+p))/(lo.Length*2);
                Face(side,center,(Vector3[])lo.Clone()); Face(top,center,(Vector3[])hi.Clone());
                for(int i=0;i<lo.Length;i++) {int j=(i+1)%lo.Length;Face(side,center,lo[i],lo[j],hi[j],hi[i]);}
            }
            internal void Box(Vector3 center, Vector3 size, Quaternion rotation,int mat)
            {
                Vector3 h=size*.5f;
                Vector3[] lo={new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,-h.y,h.z),new Vector3(-h.x,-h.y,h.z)};
                var hi=lo.Select(p=>p+Vector3.up*size.y).ToArray();
                Rings(lo.Select(p=>center+rotation*p).ToArray(),hi.Select(p=>center+rotation*p).ToArray(),mat,mat);
            }
            internal void Beam(Vector3 a,Vector3 c,float width,float depth,int mat)
            {
                Vector3 d=c-a;
                if (d.sqrMagnitude<.000001f) return;
                Box((a+c)*.5f,new Vector3(width,d.magnitude+.06f,depth),Quaternion.FromToRotation(Vector3.up,d.normalized),mat);
            }
            internal void Frustum(float x,float z,float y0,float y1,float r0,float r1,int sides,int side,int top)
            {
                var lo=new Vector3[sides];var hi=new Vector3[sides];
                for(int i=0;i<sides;i++) {float a=(i+.5f)*Mathf.PI*2/sides;lo[i]=new Vector3(x+Mathf.Cos(a)*r0,y0,z+Mathf.Sin(a)*r0);hi[i]=new Vector3(x+Mathf.Cos(a)*r1,y1,z+Mathf.Sin(a)*r1);}
                Rings(lo,hi,side,top);
            }
            internal void Chamfer(Vector3 center,float width,float depth,float height,float cut,int side,int top)
            {
                float x=width*.5f,z=depth*.5f,y=height*.5f;
                Vector3[] lo={new Vector3(-x+cut,-y,-z),new Vector3(x-cut,-y,-z),new Vector3(x,-y,-z+cut),new Vector3(x,-y,z-cut),new Vector3(x-cut,-y,z),new Vector3(-x+cut,-y,z),new Vector3(-x,-y,z-cut),new Vector3(-x,-y,-z+cut)};
                var hi=lo.Select(p=>center+p+Vector3.up*height).ToArray();
                Rings(lo.Select(p=>center+p).ToArray(),hi,side,top);
            }
            internal Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name};
                mesh.SetVertices(vertices);
                mesh.subMeshCount=triangles.Length;
                for(int i=0;i<triangles.Length;i++) mesh.SetTriangles(triangles[i],i,false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
