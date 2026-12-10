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

        const string RampDestination = "Assets/_Project/Scenes/Sandboxes/Wall06DPlateauRampSandbox.unity";
        const string RampFolder = "Wall06DPlateauRamp";

        [MenuItem("Air Combat/Authoring/Rocks/WALL06D - Unified three-chunk plateau ramp")]
        public static void InstallRamp()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06D: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(RampDestination))
            { EditorSceneManager.OpenScene(RampDestination,OpenSceneMode.Single);return; }
            string art=Parent+"/"+RampFolder;
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(UnifiedDestination)||File.Exists(RampDestination)||File.Exists(RampDestination+".meta")||
                Directory.Exists(art)||AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL06D: missing saved WALL06C or partial output.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;Scene scene=default;
            Mesh mesh=null;Material roof=null;
            try
            {
                if(!AssetDatabase.CopyAsset(UnifiedDestination,RampDestination))throw new InvalidOperationException("WALL06D: scene copy failed");
                copied=true;scene=EditorSceneManager.OpenScene(RampDestination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var root=roots.Single(r=>r.name=="WALL06C - Unified plateau pair");
                var front=root.transform.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var oldRocks=root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                var oldFilters=oldRocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(oldRocks.Length!=29||oldFilters.Length!=29||oldFilters.Distinct().Count()!=29||
                    oldRocks.Any(r=>!r.isActiveAndEnabled)||oldFilters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)))
                    throw new InvalidOperationException("WALL06D: expected 29 active saved WALL06C bodies.");
                var sourceFilters=new[]{"WALL06C_Front_04_05_Union","WALL03A_Front_06"}.Select(n=>front.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh.name==n)).ToArray();
                var sourceRocks=sourceFilters.Select(f=>f.GetComponentInParent<RadarTerrainObstacle>()).ToArray();
                if(sourceRocks.Any(r=>!r||r.transform.parent!=front||r.GetComponentsInChildren<MeshFilter>(true).Length!=1)||sourceRocks[0]==sourceRocks[1])
                    throw new InvalidOperationException("WALL06D: unexpected source ownership");
                var expected=new[]{Matrix4x4.identity, Matrix4x4.TRS(new Vector3(-72,0,-73),new Quaternion(0,.5641748f,0,.82565546f),new Vector3(1.081f,1.02f,1.151f))};
                for(int i=0;i<2;i++)
                {
                    var mat=root.transform.worldToLocalMatrix*sourceFilters[i].transform.localToWorldMatrix;
                    for(int j=0;j<16;j++)if(Mathf.Abs(mat[j]-expected[i][j])>.002f)
                        throw new InvalidOperationException("WALL06D: source transform no longer matches authored geometry");
                }
                if(sourceFilters[0].sharedMesh.vertexCount!=1152||sourceFilters[0].sharedMesh.subMeshCount!=4||
                    sourceFilters[1].sharedMesh.vertexCount!=2358||sourceFilters[1].sharedMesh.subMeshCount!=1)
                    throw new InvalidOperationException("WALL06D: unexpected source mesh layout");
                var oldRenderers=sourceFilters.Select(f=>f.GetComponent<MeshRenderer>()).ToArray();
                if(oldRenderers.Any(r=>!r||r.sharedMaterials.Any(m=>!m))||oldRenderers[0].sharedMaterials.Length!=4||oldRenderers[1].sharedMaterials.Length!=1)
                    throw new InvalidOperationException("WALL06D: unexpected source material layout");
                var accepted=oldRenderers[0].sharedMaterials;
                var retained=oldFilters.Where(f=>!sourceFilters.Contains(f)).ToArray();
                var retainedMeshes=retained.Select(f=>f.sharedMesh).ToArray();
                var go=new GameObject("04-06 / Unified plateau with ramp");go.transform.SetParent(front,false);
                var toLocal=go.transform.worldToLocalMatrix*root.transform.localToWorldMatrix;
                mesh=new Mesh{name="WALL06D_Front_04_05_06_Ramp"};
                var vertices=new List<Vector3>();var normals=new List<Vector3>();
                var slots=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
                var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;
                for(int i=0;i<RampFaces.GetLength(0);i++)
                {
                    int a=RampFaces[i,0],b=RampFaces[i,1],c=RampFaces[i,2],slot=RampFaces[i,3];
                    Vector3 p=RampPoints[a],q=RampPoints[b],r=RampPoints[c];
                    Vector3 cross=Vector3.Cross(q-p,r-p);
                    if(cross.sqrMagnitude<=1e-10f||a==b||b==c||a==c)throw new InvalidOperationException("WALL06D: degenerate ramp face");
                    volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                    for(int j=0;j<3;j++)
                    {
                        int u=RampFaces[i,j],v=RampFaces[i,(j+1)%3];var key=u<v?(u,v):(v,u);
                        edges.TryGetValue(key,out var e);edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));
                    }
                    Vector3 lp=toLocal.MultiplyPoint3x4(p),lq=toLocal.MultiplyPoint3x4(q),lr=toLocal.MultiplyPoint3x4(r);
                    // Each of the two shelves and the ramp is an analytic plane. Keep
                    // facets sharp at the two intentional slope changes, not at arbitrary
                    // triangle edges. No smooth shading and no coplanar overlap.
                    float x=(p.x+q.x+r.x)/3f;
                    float slope=.0546875f-(x>-66f&&x<-22f?16f/44f:0f);
                    Vector3 normal=slot==4?toLocal.inverse.transpose.MultiplyVector(new Vector3(-slope,1f,-.009765625f)).normalized:
                        Vector3.Cross(lq-lp,lr-lp).normalized;
                    foreach(var vertex in new[]{lp,lq,lr}) { slots[slot].Add(vertices.Count);vertices.Add(vertex);normals.Add(normal); }
                }
                if(volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0))throw new InvalidOperationException("WALL06D: ramp union is not closed/oriented");
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.subMeshCount=5;
                for(int i=0;i<5;i++)mesh.SetTriangles(slots[i],i,false);
                mesh.RecalculateBounds();
                var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mr=go.AddComponent<MeshRenderer>();
                // +3.5% relative to the accepted C roof. Keep C shoulder and all wall colors.
                roof=Tone(accepted[3],1.035f,"WALL06D_Plateau");
                mr.sharedMaterials=new[]{accepted[0],accepted[1],oldRenderers[1].sharedMaterial,accepted[2],roof};
                mr.shadowCastingMode=oldRenderers[0].shadowCastingMode;mr.receiveShadows=oldRenderers[0].receiveShadows;
                go.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(mf,root.transform).Validate("WALL06D actual imported ramp union");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,RampFolder)))throw new InvalidOperationException("WALL06D: art folder creation failed");
                folder=true;
                AssetDatabase.CreateAsset(mesh,art+"/"+mesh.name+".asset");
                AssetDatabase.CreateAsset(roof,art+"/"+roof.name+".mat");
                if(!EditorUtility.IsPersistent(mesh)||!EditorUtility.IsPersistent(roof))throw new InvalidOperationException("WALL06D: asset save failed");
                // Replace only the copied unified pair and 06. The original C scene
                // and all source assets (including legacy 06) remain untouched.
                foreach(var rock in sourceRocks)Object.DestroyImmediate(rock.gameObject);
                var rocks=root.GetComponentsInChildren<RadarTerrainObstacle>();
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>()).ToArray();
                if(rocks.Length!=28||filters.Length!=28||filters.Distinct().Count()!=28||
                    retained.Where((f,i)=>!f||f.sharedMesh!=retainedMeshes[i]||!filters.Contains(f)).Any())
                    throw new InvalidOperationException("WALL06D: unrelated body changed");
                root.name="WALL06D - Unified plateau ramp";
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                flight.ConfigureReviewName("WALL06D / PLATEAU RAMP 04-06");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();BakeRadar(scene,root,filters,rocks);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL06D: scene save failed");
                saved=true;Selection.activeGameObject=go;
                Debug.Log($"WALL06D: closed exterior 04/05/06, {RampPoints.Length} welded points, {RampFaces.GetLength(0)} triangles, 28 active obstacles; 27 other bodies untouched. 44-unit ramp, +16 elevation offset, no roof overlap. Art review only.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(RampDestination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally
            {
                if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);
                if(roof&&!EditorUtility.IsPersistent(roof))Object.DestroyImmediate(roof);
            }
        }

        // Offline CGAL exterior union of 04/05/06, using sampled original 06
        // cross sections at Y0.1/38/78/94. Subdivision at X=-66/-22 then
        // piecewise vertical ramp deformation above the flight section.
        // Slot order: walls 04, 05, 06; shoulder; all three roof regions.
        static readonly Vector3[] RampPoints = {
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
            new Vector3(-110.969727f, 0f, -17.7626953f),
            new Vector3(-125.920898f, 0f, -24.9599609f),
            new Vector3(-101.821289f, 0f, -24.1435547f),
            new Vector3(-59.8574219f, 0f, -4.05566406f),
            new Vector3(-87.0244141f, 0f, -10.9824219f),
            new Vector3(-51.0165062f, 0f, -122.303055f),
            new Vector3(-40.085186f, 0f, -6.02633524f),
            new Vector3(27.4746094f, 0f, -9.54785156f),
            new Vector3(-140.427734f, 0f, -44.1044922f),
            new Vector3(-20.4794922f, 0f, -138.136719f),
            new Vector3(-133.830078f, 0f, -29.9902344f),
            new Vector3(-140.983398f, 0f, -53.8652344f),
            new Vector3(-136.651367f, 0f, -77.21875f),
            new Vector3(-132.894531f, 0f, -93.0039062f),
            new Vector3(-131.051758f, 0f, -100.495117f),
            new Vector3(-117.874023f, 0f, -126.125f),
            new Vector3(-93.203125f, 0f, -138.451172f),
            new Vector3(-108.804688f, 0f, -133.09082f),
            new Vector3(-59.1308594f, 0f, -132.220703f),
            new Vector3(-85.9101562f, 0f, -140.880859f),
            new Vector3(-66.7822266f, 0f, -139.264648f),
            new Vector3(-13.4248047f, 0f, 1.02929688f),
            new Vector3(2.59863281f, 0f, 1.06738281f),
            new Vector3(5.33300781f, 0f, -143.323242f),
            new Vector3(-34.8769531f, 0f, -134.782227f),
            new Vector3(-30.8159657f, 110.723656f, -8.20296669f),
            new Vector3(-52.6201172f, 116.393761f, -117.387695f),
            new Vector3(-99.8876953f, 119.553894f, -27.3105469f),
            new Vector3(-18.2490234f, 107.002319f, -131.368164f),
            new Vector3(-44.2248116f, 113.7901f, -118.405823f),
            new Vector3(-30.7607422f, 109.538216f, -127.844727f),
            new Vector3(-132.491211f, 117.130646f, -92.8710938f),
            new Vector3(-140.103516f, 117.09288f, -54.109375f),
            new Vector3(-135.921875f, 117.571312f, -28.5351562f),
            new Vector3(-142.541016f, 117.066002f, -43.2119141f),
            new Vector3(-136.395508f, 117.070145f, -77.2021484f),
            new Vector3(-130.331055f, 117.177597f, -100.160156f),
            new Vector3(-115.727539f, 117.746948f, -123.638672f),
            new Vector3(-60.5976562f, 118.779465f, -125.472656f),
            new Vector3(-84.8876953f, 119.313843f, -135.891602f),
            new Vector3(-67.2402344f, 120.302841f, -133.443359f),
            new Vector3(-107.639648f, 118.115524f, -131.188477f),
            new Vector3(-92.5644531f, 118.888268f, -136.480469f),
            new Vector3(28.1835938f, 110.747986f, -7.83398438f),
            new Vector3(-13.1289062f, 108.558655f, -0.671875f),
            new Vector3(2.58007812f, 109.429276f, 0.509765625f),
            new Vector3(-86.9453125f, 120.417953f, -11.3076172f),
            new Vector3(-60.0361328f, 119.781799f, -5.06835938f),
            new Vector3(-32.8203125f, 111.3507f, -7.40332031f),
            new Vector3(-127.164062f, 118.095985f, -23.8525391f),
            new Vector3(-111.455078f, 119.021263f, -17.0742188f),
            new Vector3(5.05273438f, 108.194412f, -139.787109f),
            new Vector3(-50.6710396f, 38.0000038f, -120.68718f),
            new Vector3(-33.9423828f, 38f, -133.206055f),
            new Vector3(-50.6874084f, 23.3947868f, -121.142265f),
            new Vector3(-50.9031334f, 17.6906586f, -121.320534f),
            new Vector3(-19.9306641f, 38.0000038f, -136.470703f),
            new Vector3(5.29394531f, 37.9999962f, -142.826172f),
            new Vector3(28.0996094f, 38.0000038f, -8.03710938f),
            new Vector3(2.6484375f, 37.9999962f, 2.54492188f),
            new Vector3(-13.6826172f, 38f, 2.50683594f),
            new Vector3(-35.5433693f, 31.7148533f, -5.76161957f),
            new Vector3(-35.8047943f, 37.9999962f, -5.59738541f),
            new Vector3(-38.673317f, 8.68784809f, -5.90943861f),
            new Vector3(-49.3024521f, 78.5f, -119.742645f),
            new Vector3(-32.9560547f, 78.5f, -131.543945f),
            new Vector3(-49.4187126f, 63.1475372f, -120.133995f),
            new Vector3(-50.4817047f, 41.0565948f, -120.64772f),
            new Vector3(-19.3515625f, 78.5f, -134.713867f),
            new Vector3(5.25292969f, 78.5f, -142.302734f),
            new Vector3(29.1875f, 78.5f, -5.40625f),
            new Vector3(2.70117188f, 78.5f, 4.10546875f),
            new Vector3(-13.7929688f, 78.5f, 3.14160156f),
            new Vector3(-32.9126625f, 68.3639297f, -5.47072315f),
            new Vector3(-32.9622536f, 78.5f, -5.32155848f),
            new Vector3(-35.2076721f, 42.739048f, -5.52422857f),
            new Vector3(-32.4160156f, 108.785057f, -130.634766f),
            new Vector3(-48.6244202f, 101.899155f, -119.425262f),
            new Vector3(-47.6806183f, 113.424629f, -119.273949f),
            new Vector3(-47.8761253f, 113.60746f, -119.116821f),
            new Vector3(-48.9741402f, 89.2749634f, -119.60965f),
            new Vector3(-19.1484375f, 105.463593f, -134.09668f),
            new Vector3(5.20117188f, 105.794647f, -141.654297f),
            new Vector3(28.9384766f, 108.87352f, -6.00683594f),
            new Vector3(2.67871094f, 107.525948f, 3.45605469f),
            new Vector3(-13.6816406f, 106.623871f, 2.50195312f),
            new Vector3(-32.7956429f, 101.353935f, -5.7804842f),
            new Vector3(-32.7644196f, 109.08696f, -5.93635654f),
            new Vector3(-32.9599113f, 79.8514175f, -5.35194492f),
            new Vector3(-44.7473869f, 113.481407f, -118.754311f),
            new Vector3(-44.6353874f, 113.570221f, -118.645439f),
            new Vector3(-31.2192707f, 110.33828f, -7.46373177f),
            new Vector3(-30.8919449f, 110.62059f, -8.00911236f),
            new Vector3(-32.0083046f, 109.208122f, -6.04344797f),
            new Vector3(-31.9341087f, 109.244514f, -6.0858984f),
            new Vector3(-31.4513569f, 109.478554f, -6.35853529f),
            new Vector3(-134.300781f, 38f, -93.4658203f),
            new Vector3(-138.146484f, 38f, -77.3164062f),
            new Vector3(-132.415039f, 38f, -101.129883f),
            new Vector3(-117.908203f, 38f, -126.165039f),
            new Vector3(-109.108398f, 38f, -133.585938f),
            new Vector3(-93.3779297f, 37.9999962f, -138.990234f),
            new Vector3(-85.7099609f, 38f, -139.907227f),
            new Vector3(-66.8896484f, 38f, -137.898438f),
            new Vector3(-59.5908203f, 38.0000038f, -130.103516f),
            new Vector3(-51.1787109f, 38f, -120.688477f),
            new Vector3(-59.6630859f, 38f, -2.94824219f),
            new Vector3(-87.4287109f, 38f, -9.3125f),
            new Vector3(-101.710938f, 38f, -24.3251953f),
            new Vector3(-112.068359f, 38f, -16.2041016f),
            new Vector3(-127.442383f, 38f, -23.6044922f),
            new Vector3(-135.813477f, 38f, -28.6103516f),
            new Vector3(-142.623047f, 38f, -43.1767578f),
            new Vector3(-141.902344f, 38f, -53.609375f),
            new Vector3(-135.783203f, 78.5f, -93.953125f),
            new Vector3(-139.849609f, 78.5f, -77.4277344f),
            new Vector3(-133.412109f, 78.5f, -101.594727f),
            new Vector3(-117.945312f, 78.5f, -126.207031f),
            new Vector3(-109.428711f, 78.5f, -134.108398f),
            new Vector3(-93.5625f, 78.5f, -139.560547f),
            new Vector3(-85.5f, 78.5f, -138.878906f),
            new Vector3(-67.0117188f, 78.5f, -136.344727f),
            new Vector3(-60.0771484f, 78.5f, -127.867188f),
            new Vector3(-51.6484375f, 78.5f, -119.613281f),
            new Vector3(-59.4570312f, 78.5f, -1.77929688f),
            new Vector3(-87.8564453f, 78.5f, -7.54882812f),
            new Vector3(-101.59375f, 78.5f, -24.5166016f),
            new Vector3(-113.229492f, 78.5f, -14.5595703f),
            new Vector3(-129.047852f, 78.5f, -22.1738281f),
            new Vector3(-137.90625f, 78.5f, -27.1542969f),
            new Vector3(-144.94043f, 78.5f, -42.1992188f),
            new Vector3(-142.874023f, 78.5f, -53.3408203f),
            new Vector3(-139.201172f, 115.653214f, -77.3847656f),
            new Vector3(-135.166016f, 115.404495f, -93.75f),
            new Vector3(-132.823242f, 115.409859f, -101.320312f),
            new Vector3(-117.520508f, 116.092484f, -125.714844f),
            new Vector3(-109.088867f, 116.32859f, -133.554688f),
            new Vector3(-93.3623047f, 116.660439f, -138.942383f),
            new Vector3(-85.3671875f, 116.864357f, -138.233398f),
            new Vector3(-67.09375f, 117.641235f, -135.3125f),
            new Vector3(-60.2148438f, 116.126427f, -127.232422f),
            new Vector3(-51.9091797f, 114.321289f, -119.017578f),
            new Vector3(-32.0126953f, 109.570457f, -6.05078125f),
            new Vector3(-59.5693359f, 117.525764f, -2.41894531f),
            new Vector3(-87.703125f, 118.224434f, -8.18066406f),
            new Vector3(-101.254883f, 117.126968f, -25.0712891f),
            new Vector3(-112.854492f, 116.619377f, -15.0908203f),
            new Vector3(-128.5625f, 116.054138f, -22.6064453f),
            new Vector3(-137.373047f, 115.827988f, -27.5253906f),
            new Vector3(-144.341797f, 115.781578f, -42.4521484f),
            new Vector3(-142.24707f, 115.941437f, -53.5136719f),
            new Vector3(-66f, 0f, -6.99608517f),
            new Vector3(-66f, 0f, -5.62183475f),
            new Vector3(-66f, 0f, -93.353569f),
            new Vector3(-66f, 0f, -116.941376f),
            new Vector3(-66f, 0f, -118.220367f),
            new Vector3(-66f, 0f, -123.159592f),
            new Vector3(-66f, 0f, -128.038406f),
            new Vector3(-66f, 0f, -133.476791f),
            new Vector3(-66f, 0f, -134.442108f),
            new Vector3(-66f, 0f, -138.544525f),
            new Vector3(-66f, 121.498672f, -17.9360619f),
            new Vector3(-66f, 120.776466f, -91.8898468f),
            new Vector3(-66f, 120.567574f, -113.280708f),
            new Vector3(-66f, 120.556427f, -114.421547f),
            new Vector3(-66f, 120.514519f, -118.713013f),
            new Vector3(-66f, 120.450264f, -125.292938f),
            new Vector3(-66f, 120.42588f, -127.789932f),
            new Vector3(-66f, 120.385201f, -131.955154f),
            new Vector3(-66f, 121.574715f, -10.1490812f),
            new Vector3(-66f, 121.610832f, -6.45116282f),
            new Vector3(-66f, 38f, -136.948318f),
            new Vector3(-66f, 4.1333518f, -138.268173f),
            new Vector3(-66f, 8.46597958f, -5.22682905f),
            new Vector3(-66f, 38f, -4.40074873f),
            new Vector3(-66f, 78.5f, -135.107895f),
            new Vector3(-66f, 43.2889175f, -136.588455f),
            new Vector3(-66f, 47.1030312f, -3.98229837f),
            new Vector3(-66f, 78.5f, -3.10854483f),
            new Vector3(-66f, 117.734871f, -134.027756f),
            new Vector3(-66f, 84.6181183f, -134.988358f),
            new Vector3(-66f, 87.7951126f, -3.26211953f),
            new Vector3(-66f, 119.48938f, -3.73592663f),
            new Vector3(-66f, 118.163643f, -133.655762f),
            new Vector3(-66f, 119.99427f, -4.50690985f),
            new Vector3(-22f, 0f, -6.9690156f),
            new Vector3(-22f, 0f, -80.6198425f),
            new Vector3(-22f, 0f, -88.7960815f),
            new Vector3(-22f, 0f, -137.348328f),
            new Vector3(-22f, 0f, -1.24011636f),
            new Vector3(-22f, 0f, -137.782455f),
            new Vector3(-22f, 107.165649f, -93.6373367f),
            new Vector3(-22f, 106.815468f, -129.496368f),
            new Vector3(-22f, 106.807503f, -130.311844f),
            new Vector3(-22f, 108.000511f, -8.14783192f),
            new Vector3(-22f, 108.036629f, -4.44915771f),
            new Vector3(-22f, 107.986649f, -9.56700611f),
            new Vector3(-22f, 38.0000038f, -135.988556f),
            new Vector3(-22f, 32.7388458f, -136.236938f),
            new Vector3(-22f, 35.6086807f, -0.639071822f),
            new Vector3(-22f, 12.2956018f, -1.60348856f),
            new Vector3(-22f, 37.9999962f, -0.540147662f),
            new Vector3(-22f, 2.95066857f, -1.32731771f),
            new Vector3(-22f, 78.5f, -134.096771f),
            new Vector3(-22f, 71.1486816f, -134.440186f),
            new Vector3(-22f, 74.1491394f, -0.555194974f),
            new Vector3(-22f, 51.1330109f, -0.94361943f),
            new Vector3(-22f, 78.5f, -0.481768817f),
            new Vector3(-22f, 39.8311882f, -0.596405268f),
            new Vector3(-22f, 105.363403f, -133.352615f),
            new Vector3(-22f, 99.89505f, -133.569489f),
            new Vector3(-22f, 102.977463f, -1.10254002f),
            new Vector3(-22f, 105.991257f, -1.17638385f),
            new Vector3(-22f, 87.0276794f, -0.711742222f),
            new Vector3(-22f, 78.9989014f, -0.495222688f),
            new Vector3(-22f, 106.471481f, -131.173981f),
            new Vector3(-22f, 107.787369f, -4.00244331f),
            new Vector3(-22f, 106.795547f, -2.2249198f),
            new Vector3(-22f, 107.973595f, -4.33618736f),
            new Vector3(-22f, 106.144951f, -1.37675154f),
            new Vector3(-22f, 106.17189f, -1.41186476f),
            new Vector3(-22f, 106.351341f, -1.64581859f),
        };
        static readonly int[,] RampFaces = {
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
            { 93, 94, 95, 3 },
            { 94, 93, 96, 3 },
            { 93, 97, 96, 3 },
            { 93, 72, 97, 3 },
            { 72, 93, 70, 3 },
            { 93, 98, 70, 3 },
            { 98, 74, 70, 3 },
            { 98, 99, 74, 3 },
            { 99, 75, 74, 3 },
            { 100, 75, 99, 3 },
            { 100, 76, 75, 3 },
            { 101, 76, 100, 3 },
            { 101, 77, 76, 3 },
            { 102, 77, 101, 3 },
            { 102, 78, 77, 3 },
            { 103, 78, 102, 3 },
            { 103, 79, 78, 3 },
            { 104, 79, 103, 3 },
            { 104, 80, 79, 3 },
            { 80, 104, 105, 3 },
            { 81, 80, 105, 3 },
            { 81, 105, 106, 3 },
            { 82, 81, 106, 3 },
            { 82, 106, 107, 3 },
            { 83, 82, 107, 3 },
            { 83, 107, 108, 3 },
            { 84, 83, 108, 3 },
            { 109, 84, 108, 3 },
            { 109, 85, 84, 3 },
            { 85, 109, 110, 3 },
            { 86, 85, 110, 3 },
            { 86, 110, 111, 3 },
            { 87, 86, 111, 3 },
            { 87, 111, 112, 3 },
            { 88, 87, 112, 3 },
            { 88, 112, 113, 3 },
            { 88, 113, 89, 3 },
            { 89, 113, 114, 3 },
            { 89, 114, 90, 3 },
            { 90, 115, 116, 3 },
            { 90, 117, 115, 3 },
            { 114, 117, 90, 3 },
            { 117, 114, 118, 3 },
            { 90, 116, 92, 3 },
            { 119, 120, 121, 2 },
            { 121, 270, 271, 2 },
            { 121, 271, 123, 2 },
            { 270, 122, 271, 2 },
            { 272, 270, 121, 2 },
            { 272, 124, 122, 2 },
            { 272, 122, 270, 2 },
            { 304, 125, 124, 1 },
            { 304, 124, 305, 1 },
            { 304, 305, 126, 1 },
            { 122, 124, 125, 1 },
            { 305, 124, 306, 0 },
            { 126, 305, 306, 0 },
            { 126, 306, 44, 0 },
            { 127, 121, 120, 2 },
            { 307, 306, 124, 1 },
            { 307, 128, 44, 1 },
            { 307, 44, 306, 1 },
            { 127, 120, 129, 2 },
            { 28, 44, 1, 0 },
            { 44, 28, 30, 0 },
            { 121, 127, 130, 2 },
            { 121, 130, 131, 2 },
            { 14, 28, 1, 0 },
            { 132, 121, 131, 2 },
            { 16, 28, 14, 0 },
            { 272, 121, 132, 2 },
            { 272, 132, 273, 2 },
            { 272, 273, 124, 2 },
            { 274, 273, 132, 2 },
            { 274, 132, 133, 2 },
            { 274, 124, 273, 2 },
            { 20, 28, 16, 0 },
            { 24, 28, 22, 0 },
            { 134, 275, 274, 2 },
            { 134, 274, 133, 2 },
            { 275, 124, 274, 2 },
            { 135, 276, 275, 2 },
            { 135, 275, 134, 2 },
            { 276, 124, 275, 2 },
            { 135, 134, 136, 2 },
            { 276, 135, 277, 2 },
            { 124, 276, 277, 2 },
            { 124, 277, 137, 2 },
            { 138, 278, 277, 2 },
            { 138, 277, 135, 2 },
            { 278, 137, 277, 2 },
            { 279, 278, 138, 2 },
            { 279, 138, 139, 2 },
            { 279, 137, 278, 2 },
            { 304, 308, 125, 1 },
            { 304, 126, 140, 1 },
            { 304, 140, 308, 1 },
            { 140, 126, 141, 1 },
            { 32, 36, 38, 0 },
            { 36, 32, 34, 0 },
            { 30, 38, 40, 0 },
            { 30, 40, 44, 0 },
            { 38, 30, 32, 0 },
            { 44, 128, 1, 1 },
            { 1, 128, 142, 1 },
            { 28, 24, 26, 0 },
            { 309, 307, 124, 1 },
            { 309, 124, 143, 1 },
            { 309, 128, 307, 1 },
            { 20, 16, 18, 0 },
            { 8, 1, 0, 0 },
            { 22, 28, 20, 0 },
            { 8, 0, 6, 0 },
            { 1, 8, 10, 0 },
            { 1, 10, 14, 0 },
            { 14, 10, 12, 0 },
            { 280, 281, 146, 4 },
            { 280, 144, 145, 4 },
            { 280, 145, 281, 4 },
            { 147, 118, 95, 4 },
            { 101, 103, 102, 4 },
            { 310, 311, 148, 4 },
            { 310, 118, 147, 4 },
            { 310, 147, 311, 4 },
            { 148, 311, 312, 4 },
            { 148, 312, 149, 4 },
            { 311, 147, 312, 4 },
            { 108, 95, 118, 4 },
            { 100, 95, 101, 4 },
            { 99, 95, 100, 4 },
            { 95, 98, 93, 4 },
            { 95, 99, 98, 4 },
            { 110, 112, 111, 4 },
            { 112, 110, 113, 4 },
            { 108, 110, 109, 4 },
            { 110, 108, 113, 4 },
            { 113, 108, 114, 4 },
            { 114, 108, 118, 4 },
            { 105, 101, 108, 4 },
            { 145, 144, 148, 4 },
            { 105, 108, 107, 4 },
            { 105, 107, 106, 4 },
            { 282, 150, 146, 4 },
            { 282, 146, 281, 4 },
            { 282, 281, 145, 4 },
            { 146, 151, 152, 4 },
            { 101, 105, 103, 4 },
            { 152, 151, 153, 4 },
            { 103, 105, 104, 4 },
            { 146, 154, 151, 4 },
            { 146, 150, 154, 4 },
            { 95, 108, 101, 4 },
            { 150, 282, 283, 4 },
            { 150, 283, 155, 4 },
            { 282, 145, 283, 4 },
            { 283, 284, 156, 4 },
            { 283, 156, 155, 4 },
            { 283, 145, 284, 4 },
            { 285, 156, 284, 4 },
            { 157, 285, 284, 4 },
            { 157, 284, 145, 4 },
            { 286, 158, 156, 4 },
            { 286, 156, 285, 4 },
            { 286, 285, 157, 4 },
            { 158, 286, 287, 4 },
            { 158, 287, 159, 4 },
            { 286, 157, 287, 4 },
            { 156, 158, 160, 4 },
            { 160, 158, 161, 4 },
            { 162, 163, 164, 4 },
            { 313, 144, 314, 4 },
            { 162, 313, 314, 4 },
            { 162, 314, 163, 4 },
            { 315, 144, 313, 4 },
            { 118, 315, 313, 4 },
            { 118, 313, 162, 4 },
            { 310, 148, 144, 4 },
            { 310, 144, 315, 4 },
            { 310, 315, 118, 4 },
            { 288, 280, 146, 4 },
            { 288, 146, 165, 4 },
            { 288, 144, 280, 4 },
            { 144, 166, 167, 4 },
            { 289, 288, 165, 4 },
            { 289, 166, 144, 4 },
            { 289, 144, 288, 4 },
            { 146, 168, 169, 4 },
            { 168, 146, 152, 4 },
            { 147, 95, 170, 4 },
            { 171, 172, 173, 1 },
            { 174, 172, 143, 1 },
            { 172, 174, 173, 1 },
            { 174, 143, 124, 1 },
            { 172, 316, 317, 1 },
            { 172, 317, 143, 1 },
            { 316, 175, 317, 1 },
            { 317, 309, 143, 1 },
            { 317, 175, 128, 1 },
            { 317, 128, 309, 1 },
            { 175, 176, 128, 1 },
            { 176, 142, 128, 1 },
            { 176, 4, 142, 1 },
            { 4, 176, 5, 1 },
            { 2, 142, 4, 1 },
            { 142, 2, 1, 1 },
            { 41, 42, 177, 1 },
            { 126, 41, 177, 1 },
            { 41, 126, 43, 1 },
            { 43, 126, 44, 1 },
            { 126, 177, 178, 1 },
            { 126, 178, 141, 1 },
            { 141, 178, 179, 1 },
            { 140, 141, 179, 1 },
            { 318, 180, 319, 1 },
            { 179, 318, 319, 1 },
            { 179, 319, 140, 1 },
            { 180, 318, 320, 1 },
            { 180, 320, 181, 1 },
            { 318, 179, 320, 1 },
            { 182, 321, 319, 1 },
            { 182, 319, 180, 1 },
            { 321, 140, 319, 1 },
            { 308, 321, 182, 1 },
            { 308, 182, 125, 1 },
            { 308, 140, 321, 1 },
            { 183, 184, 185, 1 },
            { 172, 185, 184, 1 },
            { 172, 186, 185, 1 },
            { 186, 172, 171, 1 },
            { 184, 322, 323, 1 },
            { 184, 323, 172, 1 },
            { 322, 187, 323, 1 },
            { 323, 316, 172, 1 },
            { 323, 187, 175, 1 },
            { 323, 175, 316, 1 },
            { 187, 188, 175, 1 },
            { 188, 176, 175, 1 },
            { 188, 46, 176, 1 },
            { 46, 188, 47, 1 },
            { 48, 176, 46, 1 },
            { 176, 48, 5, 1 },
            { 67, 189, 68, 1 },
            { 65, 189, 67, 1 },
            { 189, 65, 66, 1 },
            { 177, 68, 189, 1 },
            { 68, 177, 69, 1 },
            { 69, 177, 42, 1 },
            { 177, 189, 190, 1 },
            { 177, 190, 178, 1 },
            { 178, 190, 191, 1 },
            { 179, 178, 191, 1 },
            { 324, 192, 325, 1 },
            { 191, 324, 325, 1 },
            { 191, 325, 179, 1 },
            { 192, 324, 326, 1 },
            { 192, 326, 193, 1 },
            { 324, 191, 326, 1 },
            { 194, 327, 325, 1 },
            { 194, 325, 192, 1 },
            { 327, 179, 325, 1 },
            { 320, 327, 194, 1 },
            { 320, 194, 181, 1 },
            { 320, 179, 327, 1 },
            { 195, 196, 197, 1 },
            { 195, 197, 198, 1 },
            { 184, 196, 195, 1 },
            { 184, 199, 196, 1 },
            { 199, 184, 183, 1 },
            { 195, 328, 329, 1 },
            { 195, 329, 184, 1 },
            { 328, 200, 329, 1 },
            { 329, 322, 184, 1 },
            { 329, 200, 187, 1 },
            { 329, 187, 322, 1 },
            { 200, 201, 187, 1 },
            { 201, 188, 187, 1 },
            { 201, 71, 188, 1 },
            { 72, 201, 97, 1 },
            { 71, 201, 72, 1 },
            { 73, 188, 71, 1 },
            { 188, 73, 47, 1 },
            { 116, 202, 92, 1 },
            { 202, 116, 115, 1 },
            { 202, 91, 92, 1 },
            { 91, 189, 66, 1 },
            { 189, 91, 202, 1 },
            { 189, 202, 203, 1 },
            { 190, 189, 203, 1 },
            { 190, 203, 204, 1 },
            { 190, 204, 191, 1 },
            { 205, 330, 331, 1 },
            { 205, 331, 206, 1 },
            { 330, 204, 331, 1 },
            { 330, 205, 332, 1 },
            { 204, 330, 332, 1 },
            { 204, 332, 191, 1 },
            { 207, 333, 332, 1 },
            { 207, 332, 205, 1 },
            { 333, 191, 332, 1 },
            { 326, 333, 207, 1 },
            { 326, 207, 193, 1 },
            { 326, 191, 333, 1 },
            { 148, 208, 209, 3 },
            { 208, 148, 149, 3 },
            { 195, 208, 149, 3 },
            { 208, 195, 198, 3 },
            { 149, 312, 334, 3 },
            { 149, 334, 195, 3 },
            { 312, 147, 334, 3 },
            { 334, 328, 195, 3 },
            { 334, 147, 200, 3 },
            { 334, 200, 328, 3 },
            { 147, 170, 200, 3 },
            { 170, 201, 200, 3 },
            { 170, 94, 201, 3 },
            { 94, 170, 95, 3 },
            { 97, 94, 96, 3 },
            { 94, 97, 201, 3 },
            { 117, 118, 162, 3 },
            { 115, 162, 202, 3 },
            { 162, 115, 117, 3 },
            { 202, 162, 164, 3 },
            { 203, 202, 164, 3 },
            { 203, 164, 163, 3 },
            { 203, 163, 204, 3 },
            { 335, 210, 336, 3 },
            { 163, 335, 336, 3 },
            { 163, 336, 204, 3 },
            { 335, 337, 211, 3 },
            { 335, 211, 210, 3 },
            { 335, 163, 337, 3 },
            { 211, 337, 314, 3 },
            { 211, 314, 144, 3 },
            { 337, 163, 314, 3 },
            { 331, 338, 212, 3 },
            { 331, 212, 206, 3 },
            { 331, 204, 338, 3 },
            { 338, 339, 213, 3 },
            { 338, 213, 212, 3 },
            { 338, 204, 339, 3 },
            { 339, 340, 214, 3 },
            { 339, 214, 213, 3 },
            { 339, 204, 340, 3 },
            { 214, 340, 336, 3 },
            { 214, 336, 210, 3 },
            { 340, 204, 336, 3 },
            { 215, 131, 216, 2 },
            { 215, 132, 131, 2 },
            { 217, 132, 215, 2 },
            { 217, 133, 132, 2 },
            { 218, 133, 217, 2 },
            { 218, 134, 133, 2 },
            { 219, 134, 218, 2 },
            { 219, 136, 134, 2 },
            { 220, 136, 219, 2 },
            { 220, 135, 136, 2 },
            { 221, 135, 220, 2 },
            { 221, 138, 135, 2 },
            { 221, 222, 138, 2 },
            { 222, 139, 138, 2 },
            { 290, 291, 139, 2 },
            { 290, 139, 222, 2 },
            { 290, 223, 291, 2 },
            { 291, 279, 139, 2 },
            { 291, 223, 137, 2 },
            { 291, 137, 279, 2 },
            { 224, 137, 223, 2 },
            { 174, 137, 224, 2 },
            { 137, 174, 124, 2 },
            { 224, 173, 174, 2 },
            { 173, 224, 171, 2 },
            { 225, 180, 181, 2 },
            { 180, 225, 182, 2 },
            { 122, 182, 225, 2 },
            { 182, 122, 125, 2 },
            { 292, 293, 226, 2 },
            { 292, 122, 225, 2 },
            { 292, 225, 293, 2 },
            { 123, 271, 292, 2 },
            { 123, 292, 226, 2 },
            { 271, 122, 292, 2 },
            { 123, 226, 227, 2 },
            { 123, 227, 121, 2 },
            { 121, 227, 228, 2 },
            { 119, 121, 228, 2 },
            { 119, 228, 229, 2 },
            { 120, 119, 229, 2 },
            { 120, 229, 230, 2 },
            { 129, 120, 230, 2 },
            { 129, 230, 231, 2 },
            { 127, 129, 231, 2 },
            { 232, 127, 231, 2 },
            { 130, 127, 232, 2 },
            { 216, 130, 232, 2 },
            { 216, 131, 130, 2 },
            { 233, 216, 234, 2 },
            { 233, 215, 216, 2 },
            { 235, 215, 233, 2 },
            { 235, 217, 215, 2 },
            { 236, 217, 235, 2 },
            { 236, 218, 217, 2 },
            { 237, 218, 236, 2 },
            { 237, 219, 218, 2 },
            { 238, 219, 237, 2 },
            { 238, 220, 219, 2 },
            { 239, 220, 238, 2 },
            { 239, 221, 220, 2 },
            { 239, 240, 221, 2 },
            { 240, 222, 221, 2 },
            { 294, 295, 222, 2 },
            { 294, 222, 240, 2 },
            { 294, 241, 295, 2 },
            { 295, 290, 222, 2 },
            { 295, 241, 223, 2 },
            { 295, 223, 290, 2 },
            { 242, 223, 241, 2 },
            { 242, 224, 223, 2 },
            { 224, 185, 186, 2 },
            { 185, 224, 242, 2 },
            { 185, 242, 183, 2 },
            { 186, 171, 224, 2 },
            { 243, 192, 193, 2 },
            { 192, 243, 194, 2 },
            { 225, 194, 243, 2 },
            { 194, 225, 181, 2 },
            { 296, 297, 244, 2 },
            { 296, 225, 243, 2 },
            { 296, 243, 297, 2 },
            { 226, 293, 296, 2 },
            { 226, 296, 244, 2 },
            { 293, 225, 296, 2 },
            { 226, 244, 245, 2 },
            { 226, 245, 227, 2 },
            { 227, 245, 246, 2 },
            { 228, 227, 246, 2 },
            { 228, 246, 247, 2 },
            { 229, 228, 247, 2 },
            { 229, 247, 248, 2 },
            { 230, 229, 248, 2 },
            { 230, 248, 249, 2 },
            { 231, 230, 249, 2 },
            { 250, 231, 249, 2 },
            { 232, 231, 250, 2 },
            { 234, 232, 250, 2 },
            { 234, 216, 232, 2 },
            { 251, 252, 234, 2 },
            { 252, 233, 234, 2 },
            { 252, 253, 233, 2 },
            { 253, 235, 233, 2 },
            { 253, 254, 235, 2 },
            { 254, 236, 235, 2 },
            { 254, 255, 236, 2 },
            { 255, 237, 236, 2 },
            { 255, 256, 237, 2 },
            { 256, 238, 237, 2 },
            { 256, 257, 238, 2 },
            { 257, 239, 238, 2 },
            { 257, 258, 239, 2 },
            { 258, 240, 239, 2 },
            { 298, 299, 240, 2 },
            { 298, 240, 258, 2 },
            { 298, 259, 299, 2 },
            { 299, 294, 240, 2 },
            { 299, 259, 241, 2 },
            { 299, 241, 294, 2 },
            { 260, 241, 259, 2 },
            { 260, 242, 241, 2 },
            { 260, 199, 242, 2 },
            { 199, 260, 196, 2 },
            { 196, 260, 197, 2 },
            { 199, 183, 242, 2 },
            { 213, 214, 261, 2 },
            { 212, 213, 261, 2 },
            { 261, 206, 212, 2 },
            { 262, 205, 206, 2 },
            { 205, 262, 207, 2 },
            { 262, 206, 261, 2 },
            { 207, 243, 193, 2 },
            { 243, 207, 262, 2 },
            { 300, 301, 263, 2 },
            { 300, 243, 262, 2 },
            { 300, 262, 301, 2 },
            { 297, 300, 263, 2 },
            { 297, 263, 244, 2 },
            { 297, 243, 300, 2 },
            { 244, 263, 264, 2 },
            { 244, 264, 245, 2 },
            { 245, 264, 265, 2 },
            { 245, 265, 246, 2 },
            { 246, 265, 266, 2 },
            { 246, 266, 247, 2 },
            { 247, 266, 267, 2 },
            { 247, 267, 248, 2 },
            { 248, 267, 268, 2 },
            { 248, 268, 249, 2 },
            { 268, 269, 249, 2 },
            { 269, 250, 249, 2 },
            { 269, 251, 250, 2 },
            { 251, 234, 250, 2 },
            { 154, 150, 251, 3 },
            { 150, 252, 251, 3 },
            { 150, 155, 252, 3 },
            { 155, 253, 252, 3 },
            { 155, 156, 253, 3 },
            { 156, 254, 253, 3 },
            { 156, 160, 254, 3 },
            { 160, 255, 254, 3 },
            { 160, 161, 255, 3 },
            { 161, 256, 255, 3 },
            { 161, 158, 256, 3 },
            { 158, 257, 256, 3 },
            { 158, 159, 257, 3 },
            { 159, 258, 257, 3 },
            { 287, 302, 258, 3 },
            { 287, 258, 159, 3 },
            { 287, 157, 302, 3 },
            { 302, 298, 258, 3 },
            { 302, 157, 259, 3 },
            { 302, 259, 298, 3 },
            { 145, 259, 157, 3 },
            { 145, 260, 259, 3 },
            { 145, 209, 260, 3 },
            { 209, 145, 148, 3 },
            { 198, 209, 208, 3 },
            { 209, 198, 260, 3 },
            { 260, 198, 197, 3 },
            { 211, 144, 167, 3 },
            { 214, 167, 261, 3 },
            { 210, 167, 214, 3 },
            { 167, 210, 211, 3 },
            { 261, 167, 166, 3 },
            { 262, 261, 166, 3 },
            { 303, 289, 165, 3 },
            { 303, 262, 166, 3 },
            { 303, 166, 289, 3 },
            { 301, 303, 165, 3 },
            { 301, 165, 263, 3 },
            { 301, 262, 303, 3 },
            { 263, 165, 146, 3 },
            { 263, 146, 264, 3 },
            { 264, 146, 169, 3 },
            { 264, 169, 265, 3 },
            { 265, 169, 168, 3 },
            { 265, 168, 266, 3 },
            { 266, 168, 152, 3 },
            { 266, 152, 267, 3 },
            { 267, 152, 153, 3 },
            { 267, 153, 268, 3 },
            { 153, 151, 268, 3 },
            { 151, 269, 268, 3 },
            { 151, 154, 269, 3 },
            { 154, 251, 269, 3 },
        };
    }
}
