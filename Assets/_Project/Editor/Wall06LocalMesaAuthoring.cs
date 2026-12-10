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
    // WALL06A: clean local replacement meshes, original WALL04RF is read-only.
    public static class Wall06LocalMesaAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity";
        const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall06ALocalMesaSandbox.unity";
        const string Parent = "Assets/_Project/Art/Environment";
        const string Folder = "Wall06ALocalMesa";
        const string Art = Parent + "/" + Folder;
        const float FlightY = 78f;

        // Source measurements: the saved WALL04RF central pair (WALL03A_Front_04/05),
        // sampled on actual triangle sections at Y0.1, 38, 78 and 94 in massif coordinates.
        // Angle, radius at each height. Y78 outline simplified to 0.30-unit chord tolerance.
        // This is a new clean closed solid for a shape review, not a production collision bake.
        static readonly float[,] Profile04 = {
            { -165.6722f, 82.836f, 83.396f, 83.988f, 83.416f },
            { -148.4704f, 78.652f, 80.696f, 82.853f, 82.885f },
            { -142.9569f, 72.358f, 74.239f, 76.223f, 77.536f },
            { -131.8824f, 68.107f, 69.339f, 70.639f, 71.856f },
            { -127.0639f, 72.513f, 73.825f, 75.209f, 75.444f },
            { -117.0869f, 82.991f, 84.85f, 86.812f, 87.083f },
            { -99.57f, 84.608f, 86.503f, 88.386f, 88.756f },
            { -81.9613f, 85.252f, 87.191f, 89.219f, 89.592f },
            { -69.0899f, 84.631f, 86.056f, 87.497f, 87.987f },
            { -53.3795f, 80.502f, 81.6f, 82.758f, 83.804f },
            { -35.9555f, 82.762f, 84.148f, 86.892f, 87.35f },
            { -18.1394f, 87.188f, 88.763f, 90.425f, 90.872f },
            { -8.6547f, 87.541f, 89.123f, 89.958f, 89.425f },
            { 8.975f, 87.09f, 86.226f, 85.315f, 84.81f },
            { 31.3688f, 80.929f, 80.104f, 79.226f, 78.175f },
            { 36.9333f, 77.774f, 75.48f, 73.059f, 71.64f },
            { 46.8071f, 69.784f, 67.219f, 64.106f, 65.005f },
            { 51.4229f, 74.983f, 77.828f, 82.626f, 82.44f },
            { 62.7532f, 86.547f, 86.09f, 85.608f, 85.04f },
            { 71.0758f, 90.938f, 90.13f, 89.278f, 88.685f },
            { 82.2971f, 87.84f, 87.059f, 86.236f, 85.315f },
            { 90.256f, 81.909f, 79.939f, 77.86f, 77.311f },
            { 114.7143f, 69.827f, 68.754f, 67.621f, 67.144f },
            { 130.7628f, 68.916f, 67.857f, 66.739f, 66.044f },
            { 144.3045f, 72.525f, 71.323f, 69.511f, 68.612f },
            { 166.317f, 78.828f, 77.792f, 76.699f, 75.707f },
            { 176.2916f, 83.137f, 82.045f, 80.91f, 80.36f },
        };
        static readonly float[,] Profile05 = {
            { -173.512f, 84.889f, 83.656f, 82.356f, 81.45f },
            { -161.577f, 81.697f, 80.511f, 79.259f, 77.025f },
            { -120.6817f, 68.35f, 66.518f, 64.585f, 63.528f },
            { -108.2417f, 65.425f, 63.671f, 61.821f, 61.584f },
            { -85.4705f, 67.534f, 67.036f, 66.51f, 66.255f },
            { -63.7237f, 67.374f, 68.965f, 70.437f, 70.214f },
            { -46.557f, 68.848f, 70.136f, 70.933f, 71.114f },
            { -23.1242f, 67.751f, 69.812f, 71.978f, 72.161f },
            { -3.2218f, 69.525f, 71.604f, 73.716f, 73.542f },
            { 18.0824f, 71.904f, 74.213f, 76.454f, 76.974f },
            { 21.904f, 71.835f, 74.142f, 76.152f, 76.432f },
            { 44.6823f, 70.703f, 72.003f, 73.397f, 73.667f },
            { 67.5374f, 71.908f, 73.543f, 76.39f, 76.853f },
            { 88.0688f, 77.111f, 78.59f, 80.151f, 80.368f },
            { 99.8864f, 78.19f, 79.69f, 80.335f, 79.735f },
            { 120.0944f, 80.752f, 79.626f, 78.44f, 77.855f },
            { 140.9973f, 78.733f, 77.655f, 76.523f, 75.127f },
            { 145.0556f, 77.445f, 74.373f, 71.13f, 68.938f },
            { 155.6601f, 66.784f, 63.237f, 58.713f, 57.806f },
            { 159.0037f, 64.497f, 62.755f, 60.916f, 60.942f },
            { 172.97f, 79.812f, 79.38f, 79.464f, 79.001f },
            { 178.4814f, 82.77f, 81.66f, 80.488f, 79.604f },
        };

        static Mesh Build(MeshFilter filter, Transform root, float[,] profile, Vector3 center,
            float top, string name, out string report)
        {
            var matrix=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            if(matrix.determinant<=0 || (matrix.MultiplyPoint3x4(Vector3.zero)-center).sqrMagnitude>.0001f ||
                !filter.sharedMesh || !filter.sharedMesh.isReadable || filter.sharedMesh.subMeshCount!=1)
                throw new InvalidOperationException("WALL06A: source pair no longer matches the saved baseline");
            var inverse=matrix.inverse;
            int n=profile.GetLength(0);
            var points=new List<Vector3>(5*n+2);
            for(int ring=0;ring<5;ring++)
                for(int i=0;i<n;i++)
                {
                    float a=profile[i,0]*Mathf.Deg2Rad;
                    float radius=ring==4 ? profile[i,4]-4.5f : profile[i,ring+1];
                    float x=radius*Mathf.Cos(a),z=radius*Mathf.Sin(a);
                    // A broad, nearly planar summit; the narrow, inward-sloping shoulder
                    // is part of the same mesh. No rim extrusion, separate shell or crown.
                    float y=ring==0?0f:ring==1?38f:ring==2?78.5f:
                        top+.014f*x+.010f*z-(ring==3?4.5f:0f);
                    points.Add(center+new Vector3(x,y,z));
                }
            int bottom=points.Count;points.Add(center);
            int summit=points.Count;points.Add(center+Vector3.up*top);
            var faces=new List<int>();
            void Triangle(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
            for(int ring=0;ring<4;ring++)
                for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n,a=ring*n+i,b=ring*n+j,c=(ring+1)*n+i,d=(ring+1)*n+j;
                    Triangle(a,c,d);Triangle(a,d,b);
                }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                Triangle(bottom,i,j);Triangle(summit,4*n+j,4*n+i);
            }
            // Validate indexed geometry before flat-shading. Use the same nondegeneracy,
            // edge orientation and volume requirements as the retained authoring helper.
            var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;
            for(int i=0;i<faces.Count;i+=3)
            {
                int a=faces[i],b=faces[i+1],c=faces[i+2];
                Vector3 p=points[a]-center,q=points[b]-center,r=points[c]-center;
                if(a==b||b==c||c==a||Vector3.Cross(q-p,r-p).sqrMagnitude<=1e-10f)
                    throw new InvalidOperationException("WALL06A: degenerate generated face");
                volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                for(int k=0;k<3;k++)
                {
                    int u=faces[i+k],v=faces[i+(k+1)%3];var key=u<v?(u,v):(v,u);
                    edges.TryGetValue(key,out var e);edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));
                }
            }
            if(volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0))
                throw new InvalidOperationException("WALL06A: invalid generated closed solid");
            var mesh=new Mesh{name=name};
            mesh.vertices=faces.Select(i=>inverse.MultiplyPoint3x4(points[i])).ToArray();
            mesh.SetTriangles(Enumerable.Range(0,faces.Count).ToArray(),0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            report=$"{filter.sharedMesh.name}: {n} profile corners, {faces.Count/3} faces; summit center Y{top:F1}; closed volume {volume:F0}.";
            return mesh;
        }

        static void BakeRadar(Scene scene, GameObject root, MeshFilter[] filters, RadarTerrainObstacle[] rocks)
        {
            bool Valid(Vector2[] e,Vector2[] f)=>e!=null&&f!=null&&e.Length>0&&e.Length%2==0&&f.Length>0&&f.Length%3==0&&
                !e.Concat(f).Any(p=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y));
            bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==rocks.Length&&Valid(edges,fill);
            if(!exact) WallRadarGridBake.Bake(filters,FlightY,out edges,out fill);
            if(!Valid(edges,fill))throw new InvalidOperationException("WALL06A: radar bake failed");
            var snapshot=root.GetComponent<WallRadarSnapshot>();
            if(!snapshot)throw new InvalidOperationException("WALL06A: missing retained radar snapshot");
            snapshot.Configure(FlightY,edges,fill,rocks,filters,!exact);
            snapshot.enabled=true;EditorUtility.SetDirty(snapshot);
            Debug.Log("WALL06A: rebuilt derived radar snapshot, "+(exact?"exact":"radar-only grid"));
        }

        [MenuItem("Air Combat/Authoring/Rocks/WALL06A - Clean local mesa pair")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06A: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)) { EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return; }
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)||File.Exists(Destination)||File.Exists(Destination+".meta")||
                Directory.Exists(Art)||AssetDatabase.IsValidFolder(Art)) throw new InvalidOperationException("WALL06A: missing source or partial output");
            string previous=initial.path;
            bool copied=false,folder=false,saved=false; Scene scene=default;var meshes=new List<Mesh>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL06A: scene copy failed");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name.StartsWith("WALL04 - Local seam infill",StringComparison.Ordinal));
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var rocks=root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(rocks.Length!=30||filters.Length!=30||filters.Distinct().Count()!=30||front.GetComponentsInChildren<MeshFilter>(true).Length!=9||
                    filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL06A: expected saved WALL04RF 25 chunks and 5 bridges");
                var pair=new[]{"WALL03A_Front_04","WALL03A_Front_05"}.Select(n=>front.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name==n)).ToArray();
                var original=filters.Select(f=>f.sharedMesh).ToArray();
                var reports=new List<string>();
                // The old sliver triangles are deliberately NOT used as editable topology.
                // Rebuild just the pair, preserving the original baseline as an A/B reference.
                for(int i=0;i<2;i++)
                {
                    var mesh=Build(pair[i],root.transform,i==0?Profile04:Profile05,
                        i==0?new Vector3(72,0,-79):new Vector3(0,0,-76),
                        i==0?113f:108f,$"WALL06A_Front_{i+4:00}",out string report);
                    meshes.Add(mesh);reports.Add(report);pair[i].sharedMesh=mesh;
                    new Wall02MeshSculpt(pair[i],root.transform).Validate("WALL06A clean mesh");
                }
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL06A: art folder creation failed");
                folder=true;
                for(int i=0;i<2;i++)
                {
                    AssetDatabase.CreateAsset(meshes[i],Art+"/"+meshes[i].name+".asset");
                    EditorUtility.SetDirty(pair[i]);
                    if(!EditorUtility.IsPersistent(meshes[i]))throw new InvalidOperationException("WALL06A: mesh save failed");
                }
                if(filters.Where((f,i)=>!pair.Contains(f)&&f.sharedMesh!=original[i]).Any())throw new InvalidOperationException("WALL06A: unrelated mesh changed");
                root.name="WALL06A - Clean local mesa pair";
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                flight.ConfigureReviewName("WALL06A / CLEAN MESA 04-05");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                BakeRadar(scene,root,filters,rocks);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL06A: scene save failed");
                saved=true;Selection.activeGameObject=root;
                Debug.Log("WALL06A: two clean local replacement solids; WALL04RF unchanged. Approximate lower shape, art review only.\n"+string.Join("\n",reports));
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
            finally {foreach(var m in meshes)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m);}
        }
    }
}
