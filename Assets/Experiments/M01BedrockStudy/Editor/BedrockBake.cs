using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01BedrockStudy
{
    public static class BedrockBake
    {
        public const string Root="Assets/Experiments/M01BedrockStudy/";
        public const string Working="Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";
        const string Original="Assets/Experiments/M01LandscapeWorking/Baked/F/";
        const string Palette="Assets/_Project/Art/Phase01VisualLock/Materials/";
        const string Patch="Western ridge surface";

        [MenuItem("Air Combat/Authoring/M01 Bedrock/Bake A")]
        public static void BakeA()=>Bake("A");
        [MenuItem("Air Combat/Authoring/M01 Bedrock/Bake B")]
        public static void BakeB()=>Bake("B");
        [MenuItem("Air Combat/Authoring/M01 Bedrock/Bake C")]
        public static void BakeC()=>Bake("C");

        public static void Bake(string id)
        {
            if(id!="A" && id!="B" && id!="C") throw new ArgumentOutOfRangeException(nameof(id));
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorUtility.scriptCompilationFailed || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Bake from one saved scene in Edit Mode after compilation.");
            string folder=Root+id+"/";
            string scenePath=folder+"Bedrock_"+id+".unity";
            if(!AssetDatabase.IsValidFolder(folder+"Meshes")) AssetDatabase.CreateFolder(folder.TrimEnd('/'),"Meshes");
            if(!AssetDatabase.IsValidFolder(folder+"Materials")) AssetDatabase.CreateFolder(folder.TrimEnd('/'),"Materials");
            var meshes=new Dictionary<(string,string),Mesh>();
            foreach(string path in Directory.GetFiles(Original,"*.asset"))
            {
                string name=Path.GetFileName(path);
                string copy=folder+"Meshes/"+name;
                Copy(Original+name,copy);
                foreach(var m in AssetDatabase.LoadAllAssetsAtPath(copy).OfType<Mesh>())
                    meshes.Add((name,m.name),m);
            }
            Copy(Working,scenePath);
            var scene=EditorSceneManager.OpenScene(scenePath);
            var reference=EditorSceneManager.OpenPreviewScene(Working);
            try
            {
                var source=Filters(reference);
                var targets=Filters(scene);
                var mats=new Dictionary<Material,Material>();
                Material Own(Material material)
                {
                    if(mats.TryGetValue(material,out var mapped)) return mapped;
                    string path=AssetDatabase.GetAssetPath(material);
                    string copy=folder+"Materials/"+Path.GetFileName(path);
                    Copy(path,copy);
                    return mats[material]=AssetDatabase.LoadAssetAtPath<Material>(copy);
                }
                Material ById(int n)=>Own(AssetDatabase.LoadAssetAtPath<Material>(
                    Directory.GetFiles(Palette,n.ToString("D3")+"_*.mat").Single().Replace('\\','/')));
                var grass=ById(6);
                Material Stone(string name,Color tint)
                {
                    string path=folder+"Materials/"+name+".mat";
                    if(!AssetDatabase.LoadMainAssetAtPath(path))
                    {
                        var stone=new Material(ById(28)){name=name};
                        stone.SetColor("_BaseColor",tint);
                        stone.SetColor("_Color",tint);
                        AssetDatabase.CreateAsset(stone,path);
                    }
                    return AssetDatabase.LoadAssetAtPath<Material>(path);
                }
                var palette=new Dictionary<char,Material>{{'g',grass},
                    {'d',Stone("Fracture",new Color(.345f,.395f,.408f))},
                    {'r',Stone("Exposed stone",new Color(.395f,.445f,.454f))},
                    {'w',Stone("Weathered stone",new Color(.419f,.461f,.448f))}};
                var originalFaces=new List<Face>();
                var interior=new List<Face>();
                var modified=new List<(MeshFilter target,List<Face> faces)>();
                var trees=new List<Vector3>();
                var localNature=new List<(MeshFilter src,MeshFilter dst)>();
                foreach(var pair in source)
                {
                    var src=pair.Value;
                    var dst=targets[pair.Key];
                    var srcMesh=src.sharedMesh;
                    string bank=Path.GetFileName(AssetDatabase.GetAssetPath(srcMesh));
                    dst.sharedMesh=meshes[(bank,srcMesh.name)];
                    var mr=src.GetComponent<MeshRenderer>();
                    dst.GetComponent<MeshRenderer>().sharedMaterials=mr.sharedMaterials.Select(Own).ToArray();
                    var bounds=mr.bounds;
                    bounds.Expand(new Vector3(1,0,1));
                    if(bounds.max.x<Surface.Origin.x-Surface.Width || bounds.min.x>Surface.Origin.x+Surface.Width ||
                       bounds.max.z<Surface.Origin.z-Surface.Depth || bounds.min.z>Surface.Origin.z+Surface.Depth) continue;
                    if(bank=="SW.asset")
                    {
                        var faces=Read(src,Own);
                        originalFaces.AddRange(faces);
                        modified.Add((dst,Surface.Cut(faces,interior)));
                    }
                    else if(bank=="SW_Nature.asset")
                    {
                        if(src.name.StartsWith("Bed ")) modified.Add((dst,Surface.Cut(Read(src,Own),null)));
                        else localNature.Add((src,dst));
                    }
                }
                var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(folder+"Shape.json"));
                var patch=new BedrockModels(palette).Build(id,plan);
                Vector3 Uncut(Vector3 p) {p.y=Surface.Recover(p);return p;}
                var uncut=originalFaces.Select(f=>new Face(Uncut(f.A),Uncut(f.B),Uncut(f.C),f.Material)).ToList();
                Vector3 Substrate(Vector3 p)
                {
                    float fade=Mathf.SmoothStep(0,1,Mathf.Min(Surface.Width-Mathf.Abs(p.x),Surface.Depth-Mathf.Abs(p.z))/5);
                    p.y=Mathf.Lerp(p.y,Surface.Sample(uncut,p).y,fade);
                    return p;
                }
                interior=interior.Select(f=>new Face(Substrate(f.A),Substrate(f.B),Substrate(f.C),f.Material)).ToList();
                patch=BedrockFinish.Finish(patch,interior,id,palette);
                patch=Surface.Embed(patch,interior,grass);
                var area=patch.Sum(f=>(double)f.ProjectedArea);
                float low=patch.Min(f=>Mathf.Min(f.A.y,f.B.y,f.C.y)), high=patch.Max(f=>Mathf.Max(f.A.y,f.B.y,f.C.y));
                if(Math.Abs(area-36000)>.05 || low < -12 || high>36)
                    throw new InvalidOperationException($"Invalid patch coverage or elevation: {area:F4}, {low}..{high}");
                int removed=0,grounded=0,shifted=0,natureTris=0;
                var specimens=localNature.ToDictionary(pair=>pair.src,pair=>Specimens(pair.src,Own));
                var reserved=specimens.Values.SelectMany(groups=>groups.Select(g=>g.root)).ToList();
                foreach(var pair in localNature)
                {
                    var faces=SeatNature(specimens[pair.src],originalFaces,patch,grass,trees,reserved,ref removed,ref grounded,ref shifted,ref natureTris);
                    modified.Add((pair.dst,faces));
                }
                // Shade the actual turf faces under the retained canopy, using the
                // same density radii and forest-bed palette as the woodland bake.
                var bed=ById(12); var deep=ById(13);
                for(int i=0;i<patch.Count;i++)
                {
                    var f=patch[i];
                    if(f.Material!=grass) continue;
                    var p=(f.A+f.B+f.C)/3; p.y=0;
                    int close=trees.Count(t=>(t-p).sqrMagnitude<324);
                    int core=trees.Count(t=>(t-p).sqrMagnitude<144);
                    if(close>=4 && core>=2) patch[i]=new Face(f.A,f.B,f.C,core>=7?deep:bed);
                }
                foreach(var item in modified) Store(item.target,item.faces);
                var land=targets.Values.First(f=>f.name.StartsWith("Ground ") && f.transform.parent.name=="SW").transform.parent;
                var node=land.Find(Patch);
                if(!node)
                {
                    node=new GameObject(Patch).transform;
                    node.SetParent(land,false); node.position=Surface.Origin;
                    node.gameObject.AddComponent<MeshFilter>(); node.gameObject.AddComponent<MeshRenderer>();
                }
                var filter=node.GetComponent<MeshFilter>();
                var patchPath=folder+"Meshes/Western ridge.asset";
                if(!AssetDatabase.LoadMainAssetAtPath(patchPath))
                    AssetDatabase.CreateAsset(new Mesh{name=Patch},patchPath);
                filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(patchPath);
                Store(filter,patch);
                filter.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach(var item in modified) AssetDatabase.SaveAssetIfDirty(item.target.sharedMesh);
                AssetDatabase.SaveAssetIfDirty(filter.sharedMesh);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scenePath);
                Debug.Log($"Bedrock {id}: footprint {area:F2}, {patch.Count} ground tris, {natureTris} nature tris at local roots, "+
                    $"{grounded} seated ({shifted} shifted), {removed} removed, {patch.Count(f=>f.Material!=grass && f.Material!=bed && f.Material!=deep)} rock faces, "+
                    $"Y {low:F2}..{high:F2}, {modified.Count} touching chunks + one patch renderer, {filter.GetComponent<MeshRenderer>().sharedMaterials.Length} patch materials.");
            }
            finally { EditorSceneManager.ClosePreviewScene(reference); }
        }

        static Dictionary<string,MeshFilter> Filters(Scene scene)
        {
            // Tile names are unique in the geography banks. On repeat bakes
            // resolve the target copies too, excluding the independent patch.
            return scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true))
                .Where(f=>f.sharedMesh && f.name!=Patch &&
                    (AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Original,StringComparison.Ordinal) ||
                     AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Root,StringComparison.Ordinal)))
                .ToDictionary(f=>f.name);
        }
        static void Copy(string from,string to)
        {
            if(!AssetDatabase.LoadMainAssetAtPath(to) && !AssetDatabase.CopyAsset(from,to))
                throw new IOException("Cannot copy "+from+" to "+to);
        }

        static List<Face> Read(MeshFilter filter,Func<Material,Material> own)
        {
            var mesh=filter.sharedMesh;
            var verts=mesh.vertices.Select(p=>filter.transform.TransformPoint(p)-Surface.Origin).ToArray();
            var mats=filter.GetComponent<MeshRenderer>().sharedMaterials;
            var faces=new List<Face>();
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                var m=own(mats[s]); var t=mesh.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3) faces.Add(new Face(verts[t[i]],verts[t[i+1]],verts[t[i+2]],m));
            }
            return faces;
        }

        static List<(Vector3 root,bool shrub,List<Face> faces)> Specimens(MeshFilter src,Func<Material,Material> own)
        {
            var mesh=src.sharedMesh;
            var v=mesh.vertices.Select(p=>src.transform.TransformPoint(p)-Surface.Origin).ToArray();
            var mats=src.GetComponent<MeshRenderer>().sharedMaterials;
            var ids=new int[v.Length/3];
            for(int s=0;s<mesh.subMeshCount;s++)
                foreach(var index in mesh.GetTriangles(s)) ids[index/3]=s;
            var names=mats.Select(m=>int.Parse(Path.GetFileName(AssetDatabase.GetAssetPath(m)).Substring(0,3))).ToArray();
            var mapped=mats.Select(own).ToArray();
            var groups=new List<(Vector3,bool,List<Face>)>();
            for(int start=0;start<ids.Length;)
            {
                // NATURE02 writes a complete specimen contiguously, bark last.
                // The Locked shrub has 16 fern triangles and no bark.
                int end=start;
                bool shrub=names[ids[start]]>=26;
                if(shrub) end+=16;
                else
                {
                    while(end<ids.Length && names[ids[end]]!=5) end++;
                    if(end==ids.Length) throw new InvalidDataException("Missing terminal bark faces");
                    while(end<ids.Length && names[ids[end]]==5) end++;
                }
                var specimen=v.Skip(start*3).Take((end-start)*3).ToArray();
                float foot=specimen.Min(p=>p.y);
                var roots=specimen.Where(p=>p.y<foot+.03f).Distinct().ToArray();
                var root=roots.Aggregate(Vector3.zero,(a,b)=>a+b)/roots.Length;
                root.y=0;
                var part=new List<Face>();
                for(int i=start;i<end;i++)
                    part.Add(new Face(v[3*i],v[3*i+1],v[3*i+2],mapped[ids[i]]));
                groups.Add((root,shrub,part));
                start=end;
            }
            return groups;
        }

        static List<Face> SeatNature(List<(Vector3 root,bool shrub,List<Face> faces)> groups,
            List<Face> before,List<Face> patch,Material turf,List<Vector3> trees,List<Vector3> reserved,
            ref int removed,ref int seated,ref int shifted,ref int localTris)
        {
            var result=new List<Face>();
            foreach(var group in groups)
            {
                var root=group.root;
                var position=root;
                var offset=Vector3.zero;
                if(Surface.Inside(root))
                {
                    bool Supports(Vector3 p)
                    {
                        if(!Surface.Inside(p)) return false;
                        var support=Surface.Sample(patch,p);
                        return support.face.Material==turf && support.face.Normal.y>(group.shrub?.76f:.82f);
                    }
                    if(!Supports(root))
                    {
                        // Only move failed roots a few metres into available soil.
                        // Reserve the original stand before trying any new position.
                        bool found=false;
                        float spacing=group.shrub?2.7f:4;
                        foreach(float radius in new[]{3.5f,5.5f})
                        {
                            for(int i=0;i<9;i++)
                            {
                                float angle=.13f*root.x+.17f*root.z+i*2.399963f;
                                var trial=root+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
                                if(reserved.Any(p=>(p-trial).sqrMagnitude<spacing*spacing) || !Supports(trial)) continue;
                                position=trial; reserved.Add(trial); found=true; break;
                            }
                            if(found) break;
                        }
                        if(!found) {removed++;continue;}
                        shifted++;
                    }
                    offset=position-root;
                    offset.y=Surface.Sample(patch,position).y-Surface.Sample(before,root).y;
                    seated++; localTris+=group.faces.Count;
                }
                if(!group.shrub) trees.Add(position);
                foreach(var f in group.faces) result.Add(new Face(f.A+offset,f.B+offset,f.C+offset,f.Material));
            }
            return result;
        }

        static void Store(MeshFilter target,List<Face> faces)
        {
            var mesh=target.sharedMesh;
            if(!AssetDatabase.GetAssetPath(mesh).StartsWith(Root,StringComparison.Ordinal))
                throw new InvalidOperationException("Attempt to write outside the study");
            var verts=new List<Vector3>(); var normals=new List<Vector3>();
            var sub=new Dictionary<Material,List<int>>();
            foreach(var face in faces)
            {
                if(!sub.TryGetValue(face.Material,out var indices)) sub.Add(face.Material,indices=new List<int>());
                int i=verts.Count;
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                verts.Add(target.transform.InverseTransformPoint(face.A+Surface.Origin));
                verts.Add(target.transform.InverseTransformPoint(face.B+Surface.Origin));
                verts.Add(target.transform.InverseTransformPoint(face.C+Surface.Origin));
                var n=target.transform.InverseTransformDirection(face.Normal);
                normals.Add(n); normals.Add(n); normals.Add(n);
            }
            mesh.Clear();
            mesh.indexFormat=verts.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.subMeshCount=sub.Count;
            int slot=0;
            foreach(var list in sub.Values) mesh.SetTriangles(list,slot++,false);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            target.GetComponent<MeshRenderer>().sharedMaterials=sub.Keys.ToArray();
        }
    }
}
