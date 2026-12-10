using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // ROCK02B: isolated comparison, based on the saved and accepted A scene.
    public static class RockRidgeReadabilityAuthoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/RockRidgeReview02A.unity";
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/RockRidgeReview02B.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string Folder = "RockRidgeReview02B";
        private const string Art = Parent + "/" + Folder;
        private static readonly string[] OldNames = { "R1 / Long ridge", "R2 / Broken bend", "R3 / Canyon gate", "R4 / Anchor ridge" };
        private static readonly string[] Names = { "R1B / Lower long ridge", "R2B / Broad broken bend", "R3M / Medium canyon", "R3T / Tight canyon" };
        private static readonly string[] MeshNames = { "R1B", "R2B", "R3M_Left", "R3M_Right", "R3T_Left", "R3T_Right" };

        [MenuItem("Air Combat/Authoring/Rocks/ROCK02B - Readability and scale")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK02B: use one clean saved scene in Edit Mode after compilation.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log("ROCK02B: opened existing saved review; no assets overwritten."); return;
            }
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)) throw new InvalidOperationException("ROCK02B: install ROCK02A first.");
            if (AssetDatabase.IsValidFolder(Art) || Directory.Exists(Art) || File.Exists(ScenePath))
                throw new InvalidOperationException("ROCK02B: partial output exists; inspect before retrying.");
            string initialPath = initial.path;
            bool copied = false, folder = false, saved = false;
            Scene review = default;
            var meshes = new Mesh[6];
            try
            {
                if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new InvalidOperationException("ROCK02B: copy failed.");
                copied = true;
                review = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                if (!review.IsValid() || !review.isLoaded || SceneManager.GetActiveScene() != review || SceneManager.sceneCount != 1)
                    throw new InvalidOperationException("ROCK02B: could not open destination copy.");
                var roots = review.GetRootGameObjects();
                var controller = roots.Select(r => r.GetComponent<RockRidgeReview>()).Single(c => c);
                var camera = controller.GetComponent<Camera>();
                var items = OldNames.Select(n => roots.Single(r => r && r.name == n).transform).ToArray();
                if (!camera || !RenderSettings.sun || roots.Length != 8)
                    throw new InvalidOperationException("ROCK02B: unexpected ROCK02A layout.");
                // All native objects are obtained AFTER opening the destination. Never
                // keep unsaved meshes through a scene change, or search deleted roots.
                var r1 = Child(items[0], "Continuous ridge").GetComponent<MeshFilter>();
                var r2 = Child(items[1], "Continuous ridge").GetComponent<MeshFilter>();
                var left = Child(items[2], "Left canyon wall").GetComponent<MeshFilter>();
                var right = Child(items[2], "Right canyon wall").GetComponent<MeshFilter>();
                foreach (var f in new[] { r1, r2, left, right })
                    if (!f || !f.sharedMesh || !f.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterials.Length != 3 ||
                        !EditorUtility.IsPersistent(f.sharedMesh))
                        throw new InvalidOperationException("ROCK02B: original rock mesh or palette missing.");
                Vector3 fourthPosition = items[3].position;
                Transform obsolete = items[3];
                // Clone the intact canyon composition before any root is removed.
                var tight = Object.Instantiate(items[2].gameObject).transform;
                tight.position = fourthPosition;
                var tightLeft = Child(tight, "Left canyon wall").GetComponent<MeshFilter>();
                var tightRight = Child(tight, "Right canyon wall").GetComponent<MeshFilter>();
                if (!tightLeft || !tightRight || tight.gameObject.scene != review)
                    throw new InvalidOperationException("ROCK02B: canyon copy failed.");
                items[3] = tight;
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent, Folder)))
                    throw new InvalidOperationException("ROCK02B: cannot create art folder.");
                folder = true;
                for (int i = 0; i < meshes.Length; i++)
                {
                    meshes[i] = Build(i);
                    string path = Art + "/" + MeshNames[i] + ".asset";
                    AssetDatabase.CreateAsset(meshes[i], path);
                    meshes[i] = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!meshes[i] || !EditorUtility.IsPersistent(meshes[i])) throw new InvalidOperationException("ROCK02B: mesh not persisted " + path);
                }
                r1.sharedMesh = meshes[0]; r2.sharedMesh = meshes[1];
                BindWall(left, meshes[2], -104); BindWall(right, meshes[3], 104);
                BindWall(tightLeft, meshes[4], -92); BindWall(tightRight, meshes[5], 92);
                ValidatePass(left, right, 70, 105, "medium");
                ValidatePass(tightLeft, tightRight, 55, 80, "tight");

                // Honest scale anchors: aircraft stays at Y78, trees keep original size.
                var markers = new[] { new Vector3(0,78,-205), new Vector3(0,78,-245), new Vector3(-5,78,-150), new Vector3(-5,78,-150) };
                for (int i = 0; i < items.Length; i++)
                {
                    items[i].name = Names[i];
                    Child(items[i], "Lynx / Y78 scale reference").localPosition = markers[i];
                    // Clusters, not the old ruler-like evenly spaced line of pines.
                    for (int t = 0; t < 12; t++)
                    {
                        var tree = Child(items[i], "Reference pine " + t);
                        if (i < 2)
                        {
                            float x = new[] {-248f,-238f,-226f,-212f,-73f,-62f,-48f,108f,123f,137f,256f,270f}[t];
                            float z = (i == 0 ? -151f : -199f) - (t % 4) * 9f;
                            tree.localPosition = new Vector3(x,0,z);
                        }
                        else tree.localPosition = new Vector3((t%2==0?-1:1)*(262+(t%3)*9),0,-250+t*43);
                    }
                }
                Object.DestroyImmediate(obsolete.gameObject);
                camera.name = "ROCK02B ridge camera";
                controller.Configure(camera, items, Names, markers, "ROCK02B");
                EditorUtility.SetDirty(controller);
                var currentRoots = review.GetRootGameObjects();
                if (currentRoots.Length != 8 || items.Any(t => !t || t.parent || t.gameObject.scene != review) ||
                    currentRoots.Any(r => !r)) throw new InvalidOperationException("ROCK02B: unexpected destination ownership.");
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.MarkSceneDirty(review) || !EditorSceneManager.SaveScene(review))
                    throw new InvalidOperationException("ROCK02B: save failed.");
                saved = true;
                Selection.activeGameObject = camera.gameObject;
                Debug.Log("ROCK02B: two rescaled ridges, medium/tight canyon. Play: 0/1–4/G/WASD/R. Original scenes unchanged.");
            }
            catch
            {
                if (!saved)
                {
                    if (review.IsValid() && review.isLoaded && SceneManager.GetActiveScene() == review)
                        EditorSceneManager.OpenScene(initialPath, OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(ScenePath);
                    if (folder) AssetDatabase.DeleteAsset(Art);
                    foreach (var mesh in meshes) if (mesh && !EditorUtility.IsPersistent(mesh)) Object.DestroyImmediate(mesh);
                }
                throw;
            }
        }

        private static Transform Child(Transform parent, string exactName)
            => parent.Cast<Transform>().Single(t => t && t.name == exactName);

        private static void BindWall(MeshFilter filter, Mesh mesh, float x)
        {
            filter.sharedMesh = mesh;
            filter.transform.localPosition = new Vector3(x,0,0);
            filter.transform.localRotation = Quaternion.Euler(0,90,0);
            filter.transform.localScale = Vector3.one;
        }

        // Preserve the irregular authored topology and palette. Stretch ridge
        // length, compress upper mass (but keep crest above Y78), broaden the foot.
        // Canyon walls instead retreat from the corridor near the ground, reducing
        // the discrepancy between the visible meadow and actual flight-plane gap.
        private static Vector3 Point(int index, Vector3 p)
        {
            if (index < 2)
            {
                float y = p.y;
                p.x *= index == 0 ? 1.12f : 1.08f;
                p.z *= 1f + (index == 0 ? .14f : .10f) * Mathf.Clamp01(1f-y/55f);
                float low = index == 0 ? .90f : .94f, high = index == 0 ? .65f : .72f;
                if (y >= 0f) p.y = y <= 100f ? y*low : 100f*low+(y-100f)*high;
            }
            else
            {
                bool medium = index < 4;
                p.y *= medium ? .84f : .90f;
                float retreat = (medium ? 19f : 24f)*Mathf.Clamp01(1f-p.y/78f);
                p.z += index%2 == 0 ? -retreat : retreat;
            }
            return p;
        }

        private static Mesh Build(int index)
        {
            int source = index < 2 ? index : 2 + index%2;
            var p = RockRidge02Geometry.Points[source].Select(v => Point(index,v)).ToArray();
            var f = RockRidge02Geometry.Faces[source];
            var v = new List<Vector3>(f.Length/4*3); var n = new List<Vector3>(v.Capacity);
            var sub = Enumerable.Range(0,3).Select(_ => new List<int>()).ToArray();
            var edges = new Dictionary<(int,int),int>(); double volume = 0;
            void Edge(int a,int b) { var key=(a,b); edges.TryGetValue(key,out int count); edges[key]=count+1; }
            for (int i=0;i<f.Length;i+=4)
            {
                int a=f[i],b=f[i+1],c=f[i+2],slot=f[i+3];
                Vector3 normal=Vector3.Cross(p[b]-p[a],p[c]-p[a]);
                if (normal.sqrMagnitude < .000001f) throw new InvalidOperationException("ROCK02B: degenerate face.");
                volume += Vector3.Dot(p[a],Vector3.Cross(p[b],p[c]))/6.0;
                normal.Normalize(); Edge(a,b); Edge(b,c); Edge(c,a);
                foreach(int j in new[]{a,b,c}) { sub[slot].Add(v.Count); v.Add(p[j]); n.Add(normal); }
            }
            if (volume<=0 || edges.Any(e=>e.Value!=1 || !edges.TryGetValue((e.Key.Item2,e.Key.Item1),out int opposite) || opposite!=1))
                throw new InvalidOperationException("ROCK02B: invalid closed oriented topology.");
            var mesh = new Mesh { name="ROCK02B_"+MeshNames[index] };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.subMeshCount=sub.Length;
            for(int i=0;i<sub.Length;i++) mesh.SetTriangles(sub[i],i,false);
            mesh.RecalculateBounds(); return mesh;
        }

        // Sample actual triangle-plane intersections, not renderer bounds.
        // Editor-only; no extra runtime collision or guide graphics.
        private static List<(Vector3 a,Vector3 b)> Slice(MeshFilter filter, float y)
        {
            var verts = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            var tris=filter.sharedMesh.triangles; var result=new List<(Vector3,Vector3)>();
            for(int i=0;i<tris.Length;i+=3)
            {
                var hits=new List<Vector3>(3);
                for(int j=0;j<3;j++)
                {
                    Vector3 a=verts[tris[i+j]],b=verts[tris[i+(j+1)%3]];
                    if ((a.y-y)*(b.y-y)<0f) hits.Add(Vector3.LerpUnclamped(a,b,(y-a.y)/(b.y-a.y)));
                    else if (Mathf.Abs(a.y-y)<.00001f) hits.Add(a);
                }
                if(hits.Count==2 && (hits[0]-hits[1]).sqrMagnitude>.000001f) result.Add((hits[0],hits[1]));
            }
            return result;
        }
        private static float Inner(List<(Vector3 a,Vector3 b)> segments,float z,bool left)
        {
            float x=left?float.NegativeInfinity:float.PositiveInfinity;
            foreach(var s in segments)
            {
                if(z<Mathf.Min(s.a.z,s.b.z) || z>Mathf.Max(s.a.z,s.b.z) || Mathf.Abs(s.a.z-s.b.z)<.00001f) continue;
                float sample=Mathf.LerpUnclamped(s.a.x,s.b.x,(z-s.a.z)/(s.b.z-s.a.z));
                x=left?Mathf.Max(x,sample):Mathf.Min(x,sample);
            }
            if(float.IsInfinity(x)) throw new InvalidOperationException("ROCK02B: missing section intersection.");
            return x;
        }
        private static void ValidatePass(MeshFilter left,MeshFilter right,float minGround,float minFlight,string label)
        {
            float center=left.transform.parent.position.z;
            foreach(float y in new[]{0f,78f})
            {
                var a=Slice(left,y); var b=Slice(right,y); float min=float.PositiveInfinity,max=0;
                for(int z=-290;z<=290;z+=2)
                {
                    float gap=Inner(b,center+z,false)-Inner(a,center+z,true);
                    min=Mathf.Min(min,gap);max=Mathf.Max(max,gap);
                }
                if(min < (y==0f?minGround:minFlight)) throw new InvalidOperationException("ROCK02B: narrow " + label + " slice " + min);
                Debug.Log($"ROCK02B {label} Y{y}: sampled clear width {min:F1}..{max:F1} units (before aircraft radius).");
            }
        }
    }
}
