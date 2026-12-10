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
        const string NaturalDestination = "Assets/_Project/Scenes/Sandboxes/Wall06BNaturalPlateauSandbox.unity";
        const string NaturalFolder = "Wall06BNaturalPlateau";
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

        // Both caps follow the same shallow plane in massif coordinates. The small
        // height separation prevents coplanar overlap / z-fighting between closed solids.
        static float PlateauY(float x,float z,bool high) =>
            110.5f+.055f*(x-36f)+.010f*(z+77f)+(high ? .14f : -.14f);

        static Vector2[] ShoulderPolygon(float[,] profile,Vector3 center)
        {
            var polygon=new Vector2[profile.GetLength(0)];
            for(int i=0;i<polygon.Length;i++)
            {
                float a=profile[i,0]*Mathf.Deg2Rad,r=profile[i,4];
                polygon[i]=new Vector2(center.x+r*Mathf.Cos(a),center.z+r*Mathf.Sin(a));
            }
            return polygon;
        }

        // Positive inside the other chunk. Reduce the bevel towards the join, rather
        // than adding a cap over the two independent overlapping solids.
        static float SignedDepth(Vector2 p,Vector2[] polygon)
        {
            bool inside=false;float distance=float.PositiveInfinity;
            for(int i=0;i<polygon.Length;i++)
            {
                Vector2 a=polygon[i],b=polygon[(i+1)%polygon.Length],d=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);
                distance=Mathf.Min(distance,(p-(a+t*d)).magnitude);
                if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside?distance:-distance;
        }

        static Mesh Build(MeshFilter filter, Transform root, float[,] profile, Vector3 center,
            float top, string name, out string report, bool natural=false)
        {
            var matrix=root.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            if(matrix.determinant<=0 || (matrix.MultiplyPoint3x4(Vector3.zero)-center).sqrMagnitude>.0001f ||
                !filter.sharedMesh || !filter.sharedMesh.isReadable || filter.sharedMesh.subMeshCount!=1)
                throw new InvalidOperationException("WALL06A: source pair no longer matches the saved baseline");
            var inverse=matrix.inverse;
            int n=profile.GetLength(0);
            var points=new List<Vector3>(5*n+2);
            bool high=center.x>36f;
            var neighbor=natural?ShoulderPolygon(high?Profile05:Profile04,
                high?new Vector3(0,0,-76):new Vector3(72,0,-79)):null;
            for(int ring=0;ring<5;ring++)
                for(int i=0;i<n;i++)
                {
                    float a=profile[i,0]*Mathf.Deg2Rad;
                    float width=4.5f,depth=4.5f;
                    if(natural && ring>=3)
                    {
                        // Smooth deterministic variation around the perimeter; width and
                        // depth differ so the bevel angle is not constant. No tiny noise.
                        float phase=high ? .5f : 2.1f;
                        width=2.25f+.57f*Mathf.Sin(3f*a+phase)+.36f*Mathf.Cos(5f*a-phase);
                        depth=2.10f+.68f*Mathf.Cos(2f*a+phase)+.35f*Mathf.Sin(5f*a+phase);
                        float r=profile[i,4];
                        var outer=new Vector2(center.x+r*Mathf.Cos(a),center.z+r*Mathf.Sin(a));
                        float join=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((SignedDepth(outer,neighbor)+7f)/18f));
                        width=Mathf.Lerp(width,.38f,join);depth=Mathf.Lerp(depth,.24f,join);
                    }
                    float radius=ring==4 ? profile[i,4]-width : profile[i,ring+1];
                    float x=radius*Mathf.Cos(a),z=radius*Mathf.Sin(a);
                    // A broad, nearly planar summit; the narrow, inward-sloping shoulder
                    // is part of the same mesh. No rim extrusion, separate shell or crown.
                    float y=ring==0?0f:ring==1?38f:ring==2?78.5f:
                        top+.014f*x+.010f*z-(ring==3?4.5f:0f);
                    if(natural && ring>=3)y=PlateauY(center.x+x,center.z+z,high)-(ring==3?depth:0f);
                    points.Add(center+new Vector3(x,y,z));
                }
            int bottom=points.Count;points.Add(center);
            int summit=points.Count;points.Add(center+Vector3.up*(natural?PlateauY(center.x,center.z,high):top));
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
            if(natural)
            {
                // Keep all geometry in this same closed mesh. Slot 0 = original wall
                // and bottom, slot 1 = shoulder, slot 2 = plateau. Flat normals retained.
                var wall=new List<int>();var bevel=new List<int>();var roof=new List<int>();
                for(int i=0;i<faces.Count;i+=3)
                {
                    var target=i<18*n?wall:i<24*n?bevel:((i-24*n)%6==0?wall:roof);
                    target.Add(i);target.Add(i+1);target.Add(i+2);
                }
                mesh.subMeshCount=3;
                mesh.SetTriangles(wall,0,false);mesh.SetTriangles(bevel,1,false);mesh.SetTriangles(roof,2,false);
            }
            else mesh.SetTriangles(Enumerable.Range(0,faces.Count).ToArray(),0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            report=$"{filter.sharedMesh.name}: {n} profile corners, {faces.Count/3} faces; summit center Y{points[summit].y:F1}; closed volume {volume:F0}.";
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

        static Material Tone(Material source,float multiplier,string name)
        {
            if(!source || !source.HasProperty("_BaseColor"))
                throw new InvalidOperationException("WALL06B: expected URP base color material");
            var material=new Material(source){name=name};
            Color c=source.GetColor("_BaseColor");
            material.SetColor("_BaseColor",new Color(c.r*multiplier,c.g*multiplier,c.b*multiplier,c.a));
            return material;
        }

        [MenuItem("Air Combat/Authoring/Rocks/WALL06A - Clean local mesa pair")]
        public static void Install() => InstallVariant(false);

        [MenuItem("Air Combat/Authoring/Rocks/WALL06B - Natural plateau pair")]
        public static void InstallNatural() => InstallVariant(true);

        static void InstallVariant(bool natural)
        {
            string source=natural?Destination:Source;
            string destination=natural?NaturalDestination:Destination;
            string artFolder=natural?NaturalFolder:Folder;
            string art=Parent+"/"+artFolder;
            string label=natural?"WALL06B":"WALL06A";
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06A: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(destination)) { EditorSceneManager.OpenScene(destination,OpenSceneMode.Single);return; }
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(source)||File.Exists(destination)||File.Exists(destination+".meta")||
                Directory.Exists(art)||AssetDatabase.IsValidFolder(art)) throw new InvalidOperationException(label+": missing source or partial output");
            string previous=initial.path;
            bool copied=false,folder=false,saved=false; Scene scene=default;var meshes=new List<Mesh>();var materials=new List<Material>();
            try
            {
                if(!AssetDatabase.CopyAsset(source,destination))throw new InvalidOperationException("WALL06A: scene copy failed");
                copied=true;scene=EditorSceneManager.OpenScene(destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name.StartsWith(natural?"WALL06A - Clean local mesa pair":"WALL04 - Local seam infill",StringComparison.Ordinal));
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var rocks=root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(rocks.Length!=30||filters.Length!=30||filters.Distinct().Count()!=30||front.GetComponentsInChildren<MeshFilter>(true).Length!=9||
                    filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL06A: expected saved WALL04RF 25 chunks and 5 bridges");
                var pair=(natural?new[]{"WALL06A_Front_04","WALL06A_Front_05"}:new[]{"WALL03A_Front_04","WALL03A_Front_05"}).Select(n=>front.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name==n)).ToArray();
                var original=filters.Select(f=>f.sharedMesh).ToArray();
                var reports=new List<string>();
                // The old sliver triangles are deliberately NOT used as editable topology.
                // Rebuild just the pair, preserving the original baseline as an A/B reference.
                for(int i=0;i<2;i++)
                {
                    var mesh=Build(pair[i],root.transform,i==0?Profile04:Profile05,
                        i==0?new Vector3(72,0,-79):new Vector3(0,0,-76),
                        i==0?113f:108f,$"{label}_Front_{i+4:00}",out string report,natural);
                    meshes.Add(mesh);reports.Add(report);pair[i].sharedMesh=mesh;
                    new Wall02MeshSculpt(pair[i],root.transform).Validate(label+" clean mesh");
                    if(natural)
                    {
                        // A and B have identical indexed vertex ordering. The entire
                        // base and the flight-section neighborhood must be unchanged.
                        int n=(i==0?Profile04:Profile05).GetLength(0);
                        var old=original[Array.IndexOf(filters,pair[i])].vertices;
                        var current=mesh.vertices;
                        if(old.Length!=current.Length)throw new InvalidOperationException(label+": source vertex count changed");
                        for(int k=0;k<old.Length;k++)
                        {
                            // Lower two strips plus bottom fan; third strip is allowed
                            // to change above the Y78.5 ring only.
                            if(k<12*n || (k>=24*n && (k-24*n)%6<3))
                                if((old[k]-current[k]).sqrMagnitude>1e-8f)
                                    throw new InvalidOperationException(label+": lower geometry changed");
                        }
                    }
                }
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,artFolder)))throw new InvalidOperationException("WALL06A: art folder creation failed");
                folder=true;
                for(int i=0;i<2;i++)
                {
                    AssetDatabase.CreateAsset(meshes[i],art+"/"+meshes[i].name+".asset");
                    if(natural)
                    {
                        var renderer=pair[i].GetComponent<MeshRenderer>();
                        if(!renderer||renderer.sharedMaterials.Length!=1)
                            throw new InvalidOperationException(label+": unexpected source material slots");
                        var side=renderer.sharedMaterial;
                        var shoulder=Tone(side,.82f,$"{label}_Shoulder_{i+4:00}");materials.Add(shoulder);
                        var roof=Tone(side,.86f,$"{label}_Plateau_{i+4:00}");materials.Add(roof);
                        AssetDatabase.CreateAsset(shoulder,art+"/"+shoulder.name+".mat");
                        AssetDatabase.CreateAsset(roof,art+"/"+roof.name+".mat");
                        renderer.sharedMaterials=new[]{side,shoulder,roof};EditorUtility.SetDirty(renderer);
                    }
                    EditorUtility.SetDirty(pair[i]);
                    if(!EditorUtility.IsPersistent(meshes[i]))throw new InvalidOperationException("WALL06A: mesh save failed");
                }
                if(filters.Where((f,i)=>!pair.Contains(f)&&f.sharedMesh!=original[i]).Any())throw new InvalidOperationException("WALL06A: unrelated mesh changed");
                root.name=natural?"WALL06B - Natural plateau pair":"WALL06A - Clean local mesa pair";
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                flight.ConfigureReviewName(natural?"WALL06B / NATURAL PLATEAU 04-05":"WALL06A / CLEAN MESA 04-05");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();
                BakeRadar(scene,root,filters,rocks);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL06A: scene save failed");
                saved=true;Selection.activeGameObject=root;
                Debug.Log(label+": two local replacement solids; source scene unchanged. Art review only.\n"+string.Join("\n",reports));
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(destination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally
            {
                foreach(var m in meshes)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m);
                foreach(var m in materials)if(m&&!EditorUtility.IsPersistent(m))Object.DestroyImmediate(m);
            }
        }

        const string UnifiedDestination = "Assets/_Project/Scenes/Sandboxes/Wall06CUnifiedPlateauSandbox.unity";
        const string UnifiedFolder = "Wall06CUnifiedPlateau";

        [MenuItem("Air Combat/Authoring/Rocks/WALL06C - Unified plateau pair")]
        public static void InstallUnified()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06C: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(UnifiedDestination))
            { EditorSceneManager.OpenScene(UnifiedDestination,OpenSceneMode.Single);return; }
            string art=Parent+"/"+UnifiedFolder;
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(NaturalDestination)||File.Exists(UnifiedDestination)||File.Exists(UnifiedDestination+".meta")||
                Directory.Exists(art)||AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL06C: missing saved WALL06B or partial output.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;Scene scene=default;
            Mesh mesh=null;Material shoulder=null,roof=null;
            try
            {
                if(!AssetDatabase.CopyAsset(NaturalDestination,UnifiedDestination))throw new InvalidOperationException("WALL06C: scene copy failed");
                copied=true;scene=EditorSceneManager.OpenScene(UnifiedDestination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name=="WALL06B - Natural plateau pair");
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var oldRocks=root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                var oldFilters=oldRocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(oldRocks.Length!=30||oldFilters.Length!=30||oldFilters.Distinct().Count()!=30||
                    oldRocks.Any(r=>!r.isActiveAndEnabled)||oldFilters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL06C: expected 30 active saved WALL06B bodies.");
                var pair=new[]{"WALL06B_Front_04","WALL06B_Front_05"}.Select(n=>front.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name==n)).ToArray();
                var pairRocks=pair.Select(f=>f.GetComponentInParent<RadarTerrainObstacle>()).ToArray();
                if(pairRocks.Any(r=>!r||r.transform.parent!=front||r.GetComponentsInChildren<MeshFilter>(true).Length!=1)||pairRocks[0]==pairRocks[1])
                    throw new InvalidOperationException("WALL06C: unexpected pair ownership");
                var centers=new[]{new Vector3(72,0,-79),new Vector3(0,0,-76)};
                for(int i=0;i<2;i++)
                {
                    var mat=root.transform.worldToLocalMatrix*pair[i].transform.localToWorldMatrix;
                    if((mat.MultiplyPoint3x4(Vector3.zero)-centers[i]).sqrMagnitude>.0001f||mat.determinant<=0||
                        pair[i].sharedMesh.vertexCount!=(i==0?810:660)||pair[i].sharedMesh.subMeshCount!=3)
                        throw new InvalidOperationException("WALL06C: source pair no longer matches authored WALL06B");
                }
                var oldRenderers=pair.Select(f=>f.GetComponent<MeshRenderer>()).ToArray();
                if(oldRenderers.Any(r=>!r||r.sharedMaterials.Length!=3||r.sharedMaterials.Any(m=>!m)))
                    throw new InvalidOperationException("WALL06C: expected retained WALL06B materials");
                var sides=oldRenderers.Select(r=>r.sharedMaterials[0]).ToArray();
                var retained=oldFilters.Where(f=>!pair.Contains(f)).ToArray();
                var retainedMeshes=retained.Select(f=>f.sharedMesh).ToArray();
                // The two old solids are replaced by their actual exterior union, not by
                // two overlapping caps or by a visual-only shell. Keep all other bodies.
                var go=new GameObject("04-05 / Unified local mesa");go.transform.SetParent(front,false);
                var toLocal=go.transform.worldToLocalMatrix*root.transform.localToWorldMatrix;
                mesh=new Mesh{name="WALL06C_Front_04_05_Union"};
                var vertices=new List<Vector3>();var normals=new List<Vector3>();
                var slots=Enumerable.Range(0,4).Select(_=>new List<int>()).ToArray();
                var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;
                for(int i=0;i<UnifiedFaces.GetLength(0);i++)
                {
                    int a=UnifiedFaces[i,0],b=UnifiedFaces[i,1],c=UnifiedFaces[i,2],slot=UnifiedFaces[i,3];
                    Vector3 p=UnifiedPoints[a],q=UnifiedPoints[b],r=UnifiedPoints[c];
                    Vector3 cross=Vector3.Cross(q-p,r-p);
                    if(cross.sqrMagnitude<=1e-10f||a==b||b==c||a==c)throw new InvalidOperationException("WALL06C: degenerate union face");
                    volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                    for(int j=0;j<3;j++)
                    {
                        int u=UnifiedFaces[i,j],v=UnifiedFaces[i,(j+1)%3];var key=u<v?(u,v):(v,u);
                        edges.TryGetValue(key,out var e);edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));
                    }
                    Vector3 lp=toLocal.MultiplyPoint3x4(p),lq=toLocal.MultiplyPoint3x4(q),lr=toLocal.MultiplyPoint3x4(r);
                    // All top triangles lie on one analytic plane and get one exact normal;
                    // avoid tiny normal discontinuities from independent float triangulation.
                    Vector3 normal=slot==3?toLocal.inverse.transpose.MultiplyVector(new Vector3(-.0546875f,1f,-.009765625f)).normalized:
                        Vector3.Cross(lq-lp,lr-lp).normalized;
                    foreach(var vertex in new[]{lp,lq,lr}) { slots[slot].Add(vertices.Count);vertices.Add(vertex);normals.Add(normal); }
                }
                if(volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0))throw new InvalidOperationException("WALL06C: union is not closed/oriented");
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.subMeshCount=4;
                for(int i=0;i<4;i++)mesh.SetTriangles(slots[i],i,false);
                mesh.RecalculateBounds();
                var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mr=go.AddComponent<MeshRenderer>();
                shoulder=Tone(sides[0],.865f,"WALL06C_Shoulder");roof=Tone(sides[0],.920f,"WALL06C_Plateau");
                mr.sharedMaterials=new[]{sides[0],sides[1],shoulder,roof};
                mr.shadowCastingMode=oldRenderers[0].shadowCastingMode;mr.receiveShadows=oldRenderers[0].receiveShadows;
                go.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(mf,root.transform).Validate("WALL06C actual imported local union");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,UnifiedFolder)))throw new InvalidOperationException("WALL06C: art folder creation failed");
                folder=true;
                AssetDatabase.CreateAsset(mesh,art+"/"+mesh.name+".asset");
                AssetDatabase.CreateAsset(shoulder,art+"/"+shoulder.name+".mat");
                AssetDatabase.CreateAsset(roof,art+"/"+roof.name+".mat");
                if(!EditorUtility.IsPersistent(mesh)||!EditorUtility.IsPersistent(shoulder)||!EditorUtility.IsPersistent(roof))
                    throw new InvalidOperationException("WALL06C: asset save failed");
                // Delete only the copied instances, after validating their replacement.
                // No mesh/material asset from B (or earlier) is changed or deleted.
                foreach(var rock in pairRocks)Object.DestroyImmediate(rock.gameObject);
                var rocks=root.GetComponentsInChildren<RadarTerrainObstacle>();
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>()).ToArray();
                if(rocks.Length!=29||filters.Length!=29||filters.Distinct().Count()!=29||
                    retained.Where((f,i)=>!f||f.sharedMesh!=retainedMeshes[i]||!filters.Contains(f)).Any())
                    throw new InvalidOperationException("WALL06C: unrelated body changed");
                root.name="WALL06C - Unified plateau pair";
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                flight.ConfigureReviewName("WALL06C / UNIFIED PLATEAU 04-05");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();BakeRadar(scene,root,filters,rocks);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL06C: scene save failed");
                saved=true;Selection.activeGameObject=go;
                Debug.Log($"WALL06C: one closed exterior for 04/05, {UnifiedPoints.Length} welded points, {UnifiedFaces.GetLength(0)} triangles, 29 active obstacles; 28 other bodies untouched. Common plane, no internal overlapping roof. Art review only.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(UnifiedDestination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally
            {
                if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);
                if(shoulder&&!EditorUtility.IsPersistent(shoulder))Object.DestroyImmediate(shoulder);
                if(roof&&!EditorUtility.IsPersistent(roof))Object.DestroyImmediate(roof);
            }
        }

        // Offline local CGAL union of two cleaned source solids. Root-local XYZ, no added crown.
        static readonly Vector3[] UnifiedPoints = {
            new Vector3(28.2958984f, 0f, -136.862305f),
            new Vector3(28.2916546f, 0f, -136.845093f),
            new Vector3(28.2777252f, 0.873063385f, -136.886383f),
            new Vector3(33.3642578f, 38f, -154.542969f),
            new Vector3(27.8132992f, 33.9012222f, -138.43042f),
            new Vector3(27.6783752f, 38f, -138.402649f),
            new Vector3(34.2109375f, 0f, -152.888672f),
            new Vector3(57.6191406f, 37.9999962f, -164.298828f),
            new Vector3(57.9335938f, 0f, -162.430664f),
            new Vector3(84.1933594f, 38.0000038f, -165.333984f),
            new Vector3(83.921875f, 0f, -163.414062f),
            new Vector3(102.713867f, 37.9999962f, -159.388672f),
            new Vector3(102.205078f, 0f, -158.057617f),
            new Vector3(120.675781f, 38f, -144.492188f),
            new Vector3(120.020508f, 0f, -143.611328f),
            new Vector3(140.115234f, 37.9999962f, -128.408203f),
            new Vector3(138.993164f, 0f, -127.594727f),
            new Vector3(156.351562f, 37.9999962f, -106.634766f),
            new Vector3(154.854492f, 0f, -106.144531f),
            new Vector3(160.108398f, 38f, -92.4111328f),
            new Vector3(158.543945f, 0f, -92.1728516f),
            new Vector3(157.169922f, 37.9999962f, -65.5488281f),
            new Vector3(158.023438f, 0f, -65.4140625f),
            new Vector3(140.395508f, 37.9999962f, -37.3027344f),
            new Vector3(141.099609f, 0f, -36.8730469f),
            new Vector3(132.333984f, 38f, -33.6455078f),
            new Vector3(134.167969f, 0f, -32.2666016f),
            new Vector3(118.008789f, 38.0000038f, -29.9941406f),
            new Vector3(119.763672f, 0f, -28.1240234f),
            new Vector3(120.53125f, 38f, -18.15625f),
            new Vector3(118.756836f, 0f, -20.3808594f),
            new Vector3(111.414062f, 38f, -2.46191406f),
            new Vector3(111.623047f, 0f, -2.05566406f),
            new Vector3(101.230469f, 38f, 6.25878906f),
            new Vector3(101.493164f, 0f, 7.02246094f),
            new Vector3(83.6689453f, 38f, 7.2734375f),
            new Vector3(83.7734375f, 0f, 8.04785156f),
            new Vector3(71.6425781f, 38f, 0.938476562f),
            new Vector3(71.6337891f, 0f, 2.90820312f),
            new Vector3(43.2539062f, 38f, -16.5439453f),
            new Vector3(42.8056641f, 0f, -15.5693359f),
            new Vector3(40.2087059f, 17.2464237f, -18.0021534f),
            new Vector3(41.2928123f, 38.0000038f, -17.93787f),
            new Vector3(39.6547012f, 7.92362356f, -18.078661f),
            new Vector3(39.1838455f, 0f, -18.1436863f),
            new Vector3(32.4707031f, 78.5f, -156.290039f),
            new Vector3(27.1034908f, 72.1186523f, -139.736969f),
            new Vector3(26.8942776f, 78.5f, -139.679077f),
            new Vector3(27.6509209f, 39.1910477f, -138.450684f),
            new Vector3(57.3056641f, 78.5f, -166.15625f),
            new Vector3(84.4765625f, 78.5f, -167.342773f),
            new Vector3(103.227539f, 78.5f, -160.734375f),
            new Vector3(121.366211f, 78.5f, -145.421875f),
            new Vector3(142.336914f, 78.5f, -130.019531f),
            new Vector3(157.930664f, 78.5f, -107.152344f),
            new Vector3(160.933594f, 78.5f, -92.5371094f),
            new Vector3(156.270508f, 78.5f, -65.6904297f),
            new Vector3(139.645508f, 78.5f, -37.7597656f),
            new Vector3(130.398438f, 78.5f, -35.0996094f),
            new Vector3(115.87793f, 78.5f, -32.2636719f),
            new Vector3(123.522461f, 78.5f, -14.4052734f),
            new Vector3(111.193359f, 78.5f, -2.890625f),
            new Vector3(100.954102f, 78.5f, 5.45214844f),
            new Vector3(83.5585938f, 78.5f, 6.45800781f),
            new Vector3(71.6523438f, 78.5f, -1.140625f),
            new Vector3(43.8350563f, 78.3454208f, -17.5025883f),
            new Vector3(43.8455391f, 78.5f, -17.5043755f),
            new Vector3(43.6962814f, 75.7494202f, -17.503336f),
            new Vector3(42.5820961f, 53.8505249f, -17.5562458f),
            new Vector3(41.6491852f, 42.3823929f, -17.8322868f),
            new Vector3(32.7666016f, 108.204895f, -155.711914f),
            new Vector3(27.1935825f, 104.366631f, -139.114044f),
            new Vector3(27.23489f, 108.276619f, -139.015442f),
            new Vector3(26.904829f, 79.6399689f, -139.654495f),
            new Vector3(57.4140625f, 109.873085f, -165.514648f),
            new Vector3(84.3857422f, 111.003532f, -166.698242f),
            new Vector3(102.996094f, 111.557144f, -160.126953f),
            new Vector3(120.978516f, 112.32695f, -144.900391f),
            new Vector3(141.810547f, 113.709976f, -129.637695f),
            new Vector3(157.313477f, 114.747131f, -106.949219f),
            new Vector3(160.291016f, 114.870026f, -92.4394531f),
            new Vector3(155.62793f, 114.68383f, -65.7919922f),
            new Vector3(138.748047f, 114.754715f, -38.3066406f),
            new Vector3(129.264648f, 114.505173f, -35.9521484f),
            new Vector3(115.432617f, 114.094582f, -32.7373047f),
            new Vector3(123.117188f, 114.754318f, -14.9140625f),
            new Vector3(110.895508f, 114.139122f, -3.46875f),
            new Vector3(100.743164f, 113.503906f, 4.83789062f),
            new Vector3(83.4355469f, 112.384613f, 5.54492188f),
            new Vector3(71.6552734f, 111.646271f, -1.79101562f),
            new Vector3(44f, 110.57653f, -18.1630859f),
            new Vector3(43.8210258f, 89.4299164f, -17.7742271f),
            new Vector3(43.8083878f, 110.572144f, -18.3001022f),
            new Vector3(34.0068359f, 109.646011f, -153.287109f),
            new Vector3(28.2891922f, 109.271629f, -138.13443f),
            new Vector3(28.5317497f, 109.496361f, -137.950623f),
            new Vector3(27.3000088f, 108.325615f, -139.001022f),
            new Vector3(27.2917595f, 108.318245f, -139.007797f),
            new Vector3(57.8623047f, 110.857178f, -162.853516f),
            new Vector3(83.984375f, 112.275902f, -163.860352f),
            new Vector3(101.99707f, 113.322952f, -157.513672f),
            new Vector3(119.617188f, 114.427605f, -143.069336f),
            new Vector3(140.379883f, 115.704376f, -128.599609f),
            new Vector3(155.268555f, 116.736572f, -106.279297f),
            new Vector3(157.69043f, 117.008041f, -92.0429688f),
            new Vector3(152.461914f, 116.973579f, -66.2919922f),
            new Vector3(136.416992f, 116.355545f, -39.7275391f),
            new Vector3(127.227539f, 115.874908f, -37.4833984f),
            new Vector3(113.839844f, 115.172546f, -34.4345703f),
            new Vector3(121.692383f, 115.775169f, -16.7001953f),
            new Vector3(109.841797f, 115.23632f, -5.51464844f),
            new Vector3(99.984375f, 114.776718f, 2.62304688f),
            new Vector3(83.125f, 113.860878f, 3.25390625f),
            new Vector3(71.6650391f, 113.163116f, -4.02148438f),
            new Vector3(44.6435547f, 111.533615f, -19.5615234f),
            new Vector3(43.8475533f, 110.604897f, -18.3331966f),
            new Vector3(43.8128319f, 110.576729f, -18.3038807f),
            new Vector3(44.1814613f, 111.272392f, -19.3947086f),
            new Vector3(44.2401009f, 111.509071f, -19.8159275f),
            new Vector3(-60.2148438f, 0f, -52.890625f),
            new Vector3(-20.4794922f, 0f, -138.136719f),
            new Vector3(5.33300781f, 0f, -143.323242f),
            new Vector3(-13.4248047f, 0f, 1.02929688f),
            new Vector3(-40.4912109f, 0f, -6.13378906f),
            new Vector3(2.59863281f, 0f, 1.06738281f),
            new Vector3(27.4746094f, 0f, -9.54785156f),
            new Vector3(-60.8476562f, 0f, -48.4746094f),
            new Vector3(-61.1845703f, 0f, -26.4492188f),
            new Vector3(-63.4824219f, 0f, -31.640625f),
            new Vector3(-77.5097656f, 0f, -101.818359f),
            new Vector3(-79.2119141f, 0f, -66.2314453f),
            new Vector3(-82.7412109f, 0f, -73.8066406f),
            new Vector3(-84.3457031f, 0f, -85.5917969f),
            new Vector3(-34.8769531f, 0f, -134.782227f),
            new Vector3(-54.6621094f, 105.924683f, -37.8046875f),
            new Vector3(-56.6210938f, 105.892357f, -30.1445312f),
            new Vector3(-50.5722656f, 105.998749f, -53.1230469f),
            new Vector3(-18.2490234f, 107.002319f, -131.368164f),
            new Vector3(-30.7607422f, 106.352493f, -127.844727f),
            new Vector3(-54.0986328f, 105.785255f, -55.2373047f),
            new Vector3(-70.9853516f, 104.428093f, -99.6455078f),
            new Vector3(-77.3125f, 104.333008f, -73.9501953f),
            new Vector3(-75.9257812f, 104.480263f, -66.6367188f),
            new Vector3(-78.7539062f, 104.146698f, -84.9560547f),
            new Vector3(28.1835938f, 110.747986f, -7.83398438f),
            new Vector3(-13.1289062f, 108.558655f, -0.671875f),
            new Vector3(2.58007812f, 109.429276f, 0.509765625f),
            new Vector3(-37.6142578f, 107.117798f, -11.0976562f),
            new Vector3(5.05273438f, 108.194412f, -139.787109f),
            new Vector3(-83.1201172f, 38f, -85.453125f),
            new Vector3(-76.3847656f, 38f, -101.444336f),
            new Vector3(-33.9423828f, 38f, -133.206055f),
            new Vector3(-19.9306641f, 38.0000038f, -136.470703f),
            new Vector3(5.29394531f, 37.9999962f, -142.826172f),
            new Vector3(28.0996094f, 38.0000038f, -8.03710938f),
            new Vector3(2.6484375f, 37.9999962f, 2.54492188f),
            new Vector3(-13.6826172f, 38f, 2.50683594f),
            new Vector3(-39.9267578f, 37.9999962f, -7.10742188f),
            new Vector3(-60.3466797f, 38.0000038f, -27.1269531f),
            new Vector3(-60.9638672f, 38.0000038f, -33.4003906f),
            new Vector3(-57.6162109f, 38f, -49.9365234f),
            new Vector3(-58.5878906f, 38f, -53.5146484f),
            new Vector3(-78.7832031f, 38f, -66.2851562f),
            new Vector3(-81.6308594f, 38f, -73.8359375f),
            new Vector3(-81.828125f, 78.5f, -85.3056641f),
            new Vector3(-75.1972656f, 78.5f, -101.047852f),
            new Vector3(-32.9560547f, 78.5f, -131.543945f),
            new Vector3(-19.3515625f, 78.5f, -134.713867f),
            new Vector3(5.25292969f, 78.5f, -142.302734f),
            new Vector3(29.1875f, 78.5f, -5.40625f),
            new Vector3(2.70117188f, 78.5f, 4.10546875f),
            new Vector3(-13.7929688f, 78.5f, 3.14160156f),
            new Vector3(-39.3320312f, 78.5f, -8.13378906f),
            new Vector3(-59.4667969f, 78.5f, -27.8398438f),
            new Vector3(-58.3056641f, 78.5f, -35.2578125f),
            new Vector3(-53.4941406f, 78.5f, -51.8017578f),
            new Vector3(-56.8710938f, 78.5f, -54.1728516f),
            new Vector3(-78.8662109f, 78.5f, -66.2744141f),
            new Vector3(-80.4599609f, 78.5f, -73.8671875f),
            new Vector3(-80.9287109f, 102.772423f, -85.203125f),
            new Vector3(-73.0771484f, 102.894791f, -100.341797f),
            new Vector3(-32.4160156f, 104.997421f, -130.634766f),
            new Vector3(-19.1484375f, 105.463593f, -134.09668f),
            new Vector3(5.20117188f, 105.794647f, -141.654297f),
            new Vector3(28.9384766f, 108.87352f, -6.00683594f),
            new Vector3(2.67871094f, 107.525948f, 3.45605469f),
            new Vector3(-13.6816406f, 106.623871f, 2.50195312f),
            new Vector3(-39.0058594f, 104.69796f, -8.69628906f),
            new Vector3(-58.3828125f, 103.310913f, -28.71875f),
            new Vector3(-56.5087891f, 103.440796f, -36.5136719f),
            new Vector3(-52.6679688f, 103.918785f, -52.1757812f),
            new Vector3(-56.2646484f, 103.851677f, -54.40625f),
            new Vector3(-78.2216797f, 103.030312f, -66.3544922f),
            new Vector3(-79.5761719f, 102.963699f, -73.890625f),
        };
        // Oriented triangle indices + material slot (04 wall, 05 wall, bevel, roof).
        static readonly int[,] UnifiedFaces = {
            { 0, 1, 2, 0 },
            { 3, 4, 5, 0 },
            { 3, 2, 4, 0 },
            { 2, 3, 0, 0 },
            { 3, 6, 0, 0 },
            { 7, 6, 3, 0 },
            { 7, 8, 6, 0 },
            { 9, 8, 7, 0 },
            { 9, 10, 8, 0 },
            { 9, 11, 10, 0 },
            { 11, 12, 10, 0 },
            { 11, 13, 12, 0 },
            { 13, 14, 12, 0 },
            { 13, 15, 14, 0 },
            { 15, 16, 14, 0 },
            { 15, 17, 16, 0 },
            { 17, 18, 16, 0 },
            { 17, 19, 18, 0 },
            { 19, 20, 18, 0 },
            { 20, 19, 21, 0 },
            { 22, 20, 21, 0 },
            { 22, 21, 23, 0 },
            { 24, 22, 23, 0 },
            { 24, 23, 25, 0 },
            { 26, 24, 25, 0 },
            { 26, 25, 27, 0 },
            { 28, 26, 27, 0 },
            { 29, 28, 27, 0 },
            { 28, 29, 30, 0 },
            { 30, 29, 31, 0 },
            { 32, 30, 31, 0 },
            { 32, 31, 33, 0 },
            { 34, 32, 33, 0 },
            { 34, 33, 35, 0 },
            { 36, 34, 35, 0 },
            { 36, 35, 37, 0 },
            { 36, 37, 38, 0 },
            { 38, 37, 39, 0 },
            { 38, 39, 40, 0 },
            { 41, 39, 42, 0 },
            { 39, 41, 40, 0 },
            { 40, 41, 43, 0 },
            { 40, 43, 44, 0 },
            { 45, 46, 47, 0 },
            { 46, 45, 48, 0 },
            { 3, 48, 45, 0 },
            { 48, 3, 5, 0 },
            { 49, 3, 45, 0 },
            { 49, 7, 3, 0 },
            { 50, 7, 49, 0 },
            { 50, 9, 7, 0 },
            { 50, 51, 9, 0 },
            { 51, 11, 9, 0 },
            { 51, 52, 11, 0 },
            { 52, 13, 11, 0 },
            { 52, 53, 13, 0 },
            { 53, 15, 13, 0 },
            { 53, 54, 15, 0 },
            { 54, 17, 15, 0 },
            { 54, 55, 17, 0 },
            { 55, 19, 17, 0 },
            { 19, 55, 56, 0 },
            { 21, 19, 56, 0 },
            { 21, 56, 57, 0 },
            { 23, 21, 57, 0 },
            { 23, 57, 58, 0 },
            { 25, 23, 58, 0 },
            { 25, 58, 59, 0 },
            { 27, 25, 59, 0 },
            { 60, 27, 59, 0 },
            { 60, 29, 27, 0 },
            { 29, 60, 61, 0 },
            { 31, 29, 61, 0 },
            { 31, 61, 62, 0 },
            { 33, 31, 62, 0 },
            { 33, 62, 63, 0 },
            { 35, 33, 63, 0 },
            { 35, 63, 64, 0 },
            { 35, 64, 37, 0 },
            { 65, 64, 66, 0 },
            { 64, 65, 37, 0 },
            { 67, 37, 65, 0 },
            { 37, 67, 39, 0 },
            { 68, 39, 67, 0 },
            { 39, 68, 69, 0 },
            { 39, 69, 42, 0 },
            { 70, 71, 72, 0 },
            { 71, 70, 73, 0 },
            { 45, 73, 70, 0 },
            { 73, 45, 47, 0 },
            { 70, 74, 45, 0 },
            { 74, 49, 45, 0 },
            { 74, 75, 49, 0 },
            { 75, 50, 49, 0 },
            { 76, 50, 75, 0 },
            { 76, 51, 50, 0 },
            { 77, 51, 76, 0 },
            { 77, 52, 51, 0 },
            { 78, 52, 77, 0 },
            { 78, 53, 52, 0 },
            { 79, 53, 78, 0 },
            { 79, 54, 53, 0 },
            { 80, 54, 79, 0 },
            { 80, 55, 54, 0 },
            { 55, 80, 81, 0 },
            { 56, 55, 81, 0 },
            { 56, 81, 82, 0 },
            { 57, 56, 82, 0 },
            { 57, 82, 83, 0 },
            { 58, 57, 83, 0 },
            { 58, 83, 84, 0 },
            { 59, 58, 84, 0 },
            { 85, 59, 84, 0 },
            { 85, 60, 59, 0 },
            { 60, 85, 86, 0 },
            { 61, 60, 86, 0 },
            { 61, 86, 87, 0 },
            { 62, 61, 87, 0 },
            { 62, 87, 88, 0 },
            { 63, 62, 88, 0 },
            { 63, 88, 89, 0 },
            { 63, 89, 64, 0 },
            { 64, 89, 90, 0 },
            { 91, 64, 90, 0 },
            { 64, 91, 66, 0 },
            { 91, 90, 92, 0 },
            { 93, 94, 95, 2 },
            { 94, 93, 96, 2 },
            { 93, 97, 96, 2 },
            { 93, 72, 97, 2 },
            { 72, 93, 70, 2 },
            { 93, 98, 70, 2 },
            { 98, 74, 70, 2 },
            { 98, 99, 74, 2 },
            { 99, 75, 74, 2 },
            { 100, 75, 99, 2 },
            { 100, 76, 75, 2 },
            { 101, 76, 100, 2 },
            { 101, 77, 76, 2 },
            { 102, 77, 101, 2 },
            { 102, 78, 77, 2 },
            { 103, 78, 102, 2 },
            { 103, 79, 78, 2 },
            { 104, 79, 103, 2 },
            { 104, 80, 79, 2 },
            { 80, 104, 105, 2 },
            { 81, 80, 105, 2 },
            { 81, 105, 106, 2 },
            { 82, 81, 106, 2 },
            { 82, 106, 107, 2 },
            { 83, 82, 107, 2 },
            { 83, 107, 108, 2 },
            { 84, 83, 108, 2 },
            { 109, 84, 108, 2 },
            { 109, 85, 84, 2 },
            { 85, 109, 110, 2 },
            { 86, 85, 110, 2 },
            { 86, 110, 111, 2 },
            { 87, 86, 111, 2 },
            { 87, 111, 112, 2 },
            { 88, 87, 112, 2 },
            { 88, 112, 113, 2 },
            { 88, 113, 89, 2 },
            { 89, 113, 114, 2 },
            { 89, 114, 90, 2 },
            { 90, 115, 116, 2 },
            { 90, 117, 115, 2 },
            { 114, 117, 90, 2 },
            { 117, 114, 118, 2 },
            { 90, 116, 92, 2 },
            { 119, 120, 1, 1 },
            { 1, 120, 121, 1 },
            { 119, 122, 123, 1 },
            { 122, 119, 124, 1 },
            { 124, 119, 125, 1 },
            { 126, 123, 127, 1 },
            { 119, 123, 126, 1 },
            { 44, 28, 30, 0 },
            { 126, 127, 128, 1 },
            { 125, 119, 44, 1 },
            { 1, 44, 119, 1 },
            { 44, 1, 28, 0 },
            { 14, 28, 1, 0 },
            { 16, 28, 14, 0 },
            { 129, 119, 130, 1 },
            { 129, 130, 131, 1 },
            { 129, 131, 132, 1 },
            { 20, 28, 16, 0 },
            { 119, 129, 133, 1 },
            { 24, 28, 22, 0 },
            { 28, 24, 26, 0 },
            { 120, 119, 133, 1 },
            { 20, 16, 18, 0 },
            { 8, 1, 0, 0 },
            { 22, 28, 20, 0 },
            { 8, 0, 6, 0 },
            { 1, 8, 10, 0 },
            { 1, 10, 14, 0 },
            { 14, 10, 12, 0 },
            { 32, 36, 38, 0 },
            { 36, 32, 34, 0 },
            { 30, 38, 40, 0 },
            { 30, 40, 44, 0 },
            { 38, 30, 32, 0 },
            { 110, 112, 111, 3 },
            { 112, 110, 113, 3 },
            { 108, 110, 109, 3 },
            { 110, 108, 113, 3 },
            { 113, 108, 114, 3 },
            { 114, 108, 118, 3 },
            { 95, 118, 108, 3 },
            { 105, 108, 107, 3 },
            { 118, 134, 135, 3 },
            { 105, 107, 106, 3 },
            { 118, 136, 134, 3 },
            { 137, 118, 95, 3 },
            { 108, 105, 102, 3 },
            { 118, 137, 136, 3 },
            { 138, 136, 137, 3 },
            { 136, 138, 139, 3 },
            { 102, 105, 104, 3 },
            { 140, 139, 138, 3 },
            { 102, 104, 103, 3 },
            { 141, 139, 140, 3 },
            { 108, 102, 101, 3 },
            { 139, 141, 142, 3 },
            { 141, 140, 143, 3 },
            { 108, 101, 95, 3 },
            { 100, 95, 101, 3 },
            { 99, 95, 100, 3 },
            { 95, 98, 93, 3 },
            { 95, 99, 98, 3 },
            { 144, 145, 146, 3 },
            { 144, 147, 145, 3 },
            { 118, 147, 144, 3 },
            { 147, 118, 135, 3 },
            { 137, 95, 148, 3 },
            { 149, 150, 132, 1 },
            { 150, 129, 132, 1 },
            { 150, 151, 129, 1 },
            { 151, 133, 129, 1 },
            { 151, 152, 133, 1 },
            { 152, 120, 133, 1 },
            { 152, 153, 120, 1 },
            { 153, 121, 120, 1 },
            { 153, 4, 121, 1 },
            { 4, 153, 5, 1 },
            { 2, 121, 4, 1 },
            { 121, 2, 1, 1 },
            { 41, 42, 154, 1 },
            { 125, 41, 154, 1 },
            { 41, 125, 43, 1 },
            { 43, 125, 44, 1 },
            { 125, 154, 155, 1 },
            { 125, 155, 124, 1 },
            { 124, 155, 156, 1 },
            { 122, 124, 156, 1 },
            { 122, 156, 157, 1 },
            { 122, 157, 123, 1 },
            { 123, 157, 158, 1 },
            { 123, 158, 127, 1 },
            { 158, 159, 127, 1 },
            { 127, 159, 128, 1 },
            { 159, 160, 128, 1 },
            { 160, 126, 128, 1 },
            { 160, 161, 126, 1 },
            { 161, 119, 126, 1 },
            { 119, 161, 162, 1 },
            { 119, 162, 130, 1 },
            { 130, 162, 163, 1 },
            { 130, 163, 131, 1 },
            { 131, 163, 149, 1 },
            { 131, 149, 132, 1 },
            { 164, 165, 149, 1 },
            { 165, 150, 149, 1 },
            { 165, 166, 150, 1 },
            { 166, 151, 150, 1 },
            { 166, 167, 151, 1 },
            { 167, 152, 151, 1 },
            { 167, 168, 152, 1 },
            { 168, 153, 152, 1 },
            { 168, 46, 153, 1 },
            { 46, 168, 47, 1 },
            { 48, 153, 46, 1 },
            { 153, 48, 5, 1 },
            { 67, 169, 68, 1 },
            { 65, 169, 67, 1 },
            { 169, 65, 66, 1 },
            { 154, 68, 169, 1 },
            { 68, 154, 69, 1 },
            { 69, 154, 42, 1 },
            { 154, 169, 170, 1 },
            { 154, 170, 155, 1 },
            { 155, 170, 171, 1 },
            { 156, 155, 171, 1 },
            { 156, 171, 172, 1 },
            { 156, 172, 157, 1 },
            { 157, 172, 173, 1 },
            { 157, 173, 158, 1 },
            { 173, 174, 158, 1 },
            { 158, 174, 159, 1 },
            { 174, 175, 159, 1 },
            { 175, 160, 159, 1 },
            { 175, 176, 160, 1 },
            { 160, 176, 161, 1 },
            { 161, 176, 177, 1 },
            { 162, 161, 177, 1 },
            { 162, 177, 178, 1 },
            { 162, 178, 163, 1 },
            { 163, 178, 164, 1 },
            { 163, 164, 149, 1 },
            { 179, 180, 164, 1 },
            { 180, 165, 164, 1 },
            { 180, 181, 165, 1 },
            { 181, 166, 165, 1 },
            { 181, 182, 166, 1 },
            { 182, 167, 166, 1 },
            { 182, 183, 167, 1 },
            { 183, 168, 167, 1 },
            { 183, 71, 168, 1 },
            { 72, 183, 97, 1 },
            { 71, 183, 72, 1 },
            { 73, 168, 71, 1 },
            { 168, 73, 47, 1 },
            { 116, 184, 92, 1 },
            { 184, 116, 115, 1 },
            { 184, 91, 92, 1 },
            { 91, 169, 66, 1 },
            { 169, 91, 184, 1 },
            { 169, 184, 185, 1 },
            { 170, 169, 185, 1 },
            { 170, 185, 186, 1 },
            { 170, 186, 171, 1 },
            { 171, 186, 187, 1 },
            { 171, 187, 172, 1 },
            { 172, 187, 188, 1 },
            { 172, 188, 173, 1 },
            { 188, 189, 173, 1 },
            { 189, 174, 173, 1 },
            { 189, 190, 174, 1 },
            { 190, 175, 174, 1 },
            { 175, 190, 191, 1 },
            { 175, 191, 176, 1 },
            { 176, 191, 192, 1 },
            { 176, 192, 177, 1 },
            { 177, 192, 193, 1 },
            { 177, 193, 178, 1 },
            { 178, 193, 179, 1 },
            { 178, 179, 164, 1 },
            { 143, 140, 179, 2 },
            { 140, 180, 179, 2 },
            { 140, 138, 180, 2 },
            { 138, 181, 180, 2 },
            { 138, 137, 181, 2 },
            { 137, 182, 181, 2 },
            { 137, 148, 182, 2 },
            { 148, 183, 182, 2 },
            { 148, 94, 183, 2 },
            { 94, 148, 95, 2 },
            { 97, 94, 96, 2 },
            { 94, 97, 183, 2 },
            { 117, 118, 144, 2 },
            { 115, 144, 184, 2 },
            { 144, 115, 117, 2 },
            { 184, 144, 146, 2 },
            { 185, 184, 146, 2 },
            { 185, 146, 145, 2 },
            { 185, 145, 186, 2 },
            { 186, 145, 147, 2 },
            { 186, 147, 187, 2 },
            { 187, 147, 135, 2 },
            { 187, 135, 188, 2 },
            { 135, 134, 188, 2 },
            { 134, 189, 188, 2 },
            { 134, 136, 189, 2 },
            { 136, 190, 189, 2 },
            { 190, 136, 139, 2 },
            { 190, 139, 191, 2 },
            { 191, 139, 142, 2 },
            { 191, 142, 192, 2 },
            { 142, 141, 192, 2 },
            { 192, 141, 193, 2 },
            { 141, 143, 193, 2 },
            { 193, 143, 179, 2 },
        };
    }
}
