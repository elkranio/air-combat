using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Context = AirCombat.Mission01MountainChunk01Authoring.Context;
using Tri = AirCombat.Mission01MountainChunk01Authoring.Tri;
using MeshData = AirCombat.Mission01MountainChunk01Authoring.MeshData;

namespace AirCombat
{
    // Same physical location, independent asset bank; only one variant may be active.
    public static class Mission01MountainChunk02Authoring
    {
        const string Base="Assets/_Project/";
        const string Workbench=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art=Base+"Art/Environment/M01MountainChunk02";
        const string Files="Resources/Blender/M01_MOUNTAIN_CHUNK02/";
        const string Old="CHUNK01 / Blender alpine study", New="CHUNK02 / stepped alpine relief";
        const float OX=-150f,OZ=-720f;
        static readonly string[] Names={"Grass","Rock","Snow"};
        [Serializable] class Palette { public string grass,source; }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("M01_MOUNTAIN_CHUNK02: "+msg);}
        static T One<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single(t=>t.gameObject.activeInHierarchy);
        static Scene Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode.");
            Need(!EditorApplication.isCompiling,"scripts still compiling; retry after compile.");
            Need(!EditorApplication.isUpdating,"asset import still running; retry after import.");
            Need(SceneManager.sceneCount==1&&s.IsValid()&&s.isLoaded&&!string.IsNullOrEmpty(s.path),"open exactly one saved scene.");
            Need(!s.isDirty,"resolve unsaved edits in "+s.path+" before retrying.");
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Workbench),"missing saved workbench.");
            s=s.path==Workbench?s:EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);
            foreach(var name in new[]{"Mission01 / CL06 rock layout v3","Mission01 / Southern massif extension"})
                Need(!s.GetRootGameObjects().Single(r=>r.name==name).activeSelf,"legacy mountains must remain disabled.");
            return s;
        }
        static GameObject Root(Scene s)
        {
            var r=s.GetRootGameObjects().Single(g=>g.name=="M01 / Custom mountain chunks");
            Need(r.activeInHierarchy&&r.transform.position==Vector3.zero&&r.transform.rotation==Quaternion.identity&&r.transform.lossyScale==Vector3.one,"unexpected workbench root transform.");
            var children=r.transform.Cast<Transform>().ToArray();
            Need(children.Length>=1&&children.Length<=2&&children.Count(t=>t.name==Old)==1&&children.All(t=>t.name==Old||t.name==New)&&children.Count(t=>t.gameObject.activeSelf)==1,"expected installed CHUNK01 and at most one CHUNK02, exactly one active.");
            return r;
        }
        // Transform.Find treats '/' as a hierarchy separator. These authored
        // object names contain literal slashes, so compare direct child names.
        static Transform ChildByName(Transform parent,string name) =>
            parent.Cast<Transform>().SingleOrDefault(t=>t.name==name);
        static Palette SampleGrass(MissionGroundSurface surface)
        {
            var weights=new Dictionary<Material,double>();
            foreach(var filter in surface.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();var mesh=filter.sharedMesh;
                if(!renderer||!renderer.enabled||!filter.gameObject.activeInHierarchy||!mesh||!mesh.isReadable)continue;
                var bounds=renderer.bounds;
                if(bounds.max.x<OX-320||bounds.min.x>OX+320||bounds.max.z<OZ-320||bounds.min.z>OZ+320)continue;
                var mats=renderer.sharedMaterials;var vertices=mesh.vertices;var matrix=filter.transform.localToWorldMatrix;
                for(int i=0;i<vertices.Length;i++)vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    if(sub>=mats.Length||!mats[sub]||!mats[sub].HasProperty("_BaseColor"))continue;
                    var mat=mats[sub];var c=mat.GetColor("_BaseColor");
                    if(c.g<=c.r||c.g<=c.b)continue;
                    var indices=mesh.GetTriangles(sub);double area=0;
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        var a=vertices[indices[i]];var b=vertices[indices[i+1]];var d=vertices[indices[i+2]];var p=(a+b+d)/3;
                        if((p.x-OX)*(p.x-OX)+(p.z-OZ)*(p.z-OZ)>320*320)continue;
                        var n=Vector3.Cross(b-a,d-a);if(n.y<=0||n.normalized.y<.92f)continue;area+=n.y*.5;
                    }
                    if(area>0){weights.TryGetValue(mat,out var w);weights[mat]=w+area;}
                }
            }
            Need(weights.Count>0,"no local shallow green F material found; inspect source palette.");
            var chosen=weights.OrderByDescending(p=>p.Value).ThenBy(p=>AssetDatabase.GetAssetPath(p.Key),StringComparer.Ordinal).First().Key;
            return new Palette{grass=ColorUtility.ToHtmlStringRGB(chosen.GetColor("_BaseColor")),source=AssetDatabase.GetAssetPath(chosen)};
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02 - Export Blender context")]
        public static void Prepare()
        {
            var s=Open();Root(s);Need(!File.Exists(Files+"M01_Mountain_Chunk02.blend"),"editable CHUNK02 already exists; preserve it.");
            var surface=One<MissionGroundSurface>(s);var data=surface.Data;Need(data&&data.IsValid,"missing authoritative F bank.");
            var bank=new SerializedObject(data);var vp=bank.FindProperty("vertices");var tp=bank.FindProperty("triangles");
            Need(vp!=null&&tp!=null&&tp.arraySize%3==0,"missing F triangle arrays.");
            var verts=new Vector3[vp.arraySize];for(int i=0;i<verts.Length;i++)verts[i]=vp.GetArrayElementAtIndex(i).vector3Value;
            var list=new List<Tri>();for(int i=0;i<tp.arraySize;i+=3)
            {
                var a=verts[tp.GetArrayElementAtIndex(i).intValue];var b=verts[tp.GetArrayElementAtIndex(i+1).intValue];var c=verts[tp.GetArrayElementAtIndex(i+2).intValue];
                if(Mathf.Min(a.x,b.x,c.x)>OX+420||Mathf.Max(a.x,b.x,c.x)<OX-420||Mathf.Min(a.z,b.z,c.z)>OZ+420||Mathf.Max(a.z,b.z,c.z)<OZ-420)continue;
                list.Add(new Tri{a=a,b=b,c=c});
            }
            Need(list.Count>0,"empty local F excerpt.");
            var cam=new SerializedObject(One<ArcadeCameraFollow>(s));var launch=new SerializedObject(One<Mission01LaunchSequence>(s));
            var flight=launch.FindProperty("flight").objectReferenceValue as FlightController;Need(flight&&flight.Visual,"player visual missing.");
            var pts=new List<Vector3>();foreach(var r in flight.Visual.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy))
            {
                var b=r.localBounds;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    pts.Add(flight.transform.InverseTransformPoint(r.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)))));
            }
            Need(pts.Count>0,"no Lynx renderer bounds.");
            var sun=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Single(l=>l.enabled&&l.gameObject.activeInHierarchy&&l.type==LightType.Directional);
            var ctx=new Context{ground=list.ToArray(),pitch=cam.FindProperty("pitch").floatValue,yaw=cam.FindProperty("yaw").floatValue,orthoSize=cam.FindProperty("orthographicSize").floatValue,flightY=launch.FindProperty("cruiseAltitude").floatValue,
                jetWidth=pts.Max(p=>p.x)-pts.Min(p=>p.x),jetLength=pts.Max(p=>p.z)-pts.Min(p=>p.z),sunForward=sun.transform.forward,sunIntensity=sun.intensity,sunColor=sun.color};
            Need(Mathf.Abs(ctx.flightY-78)<.01f&&ctx.jetWidth>0&&ctx.jetLength>0,"invalid M01 scale context.");
            var palette=SampleGrass(surface);Directory.CreateDirectory(Files);File.WriteAllText(Files+"context.json",JsonUtility.ToJson(ctx,true));File.WriteAllText(Files+"palette.json",JsonUtility.ToJson(palette,true));
            Debug.Log($"CHUNK02: {list.Count} real F triangles; grass #{palette.grass} from {palette.source}. No scene changes.");
        }
        static bool InFill(Vector2 p,Vector2[] fill)
        {
            float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            for(int i=0;i<fill.Length;i+=3){var a=fill[i];var b=fill[i+1];var c=fill[i+2];if(Mathf.Abs(Cross(b-a,c-a))<.0001f)continue;float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);if((u>=-.05f&&v>=-.05f&&w>=-.05f)||(u<=.05f&&v<=.05f&&w<=.05f))return true;}return false;
        }
        static string MapPath(Scene s,TacticalMapView view,out string guid)
        {
            var map=view.GeographyData;guid=AssetDatabase.AssetPathToGUID(Workbench);string path=AssetDatabase.GetAssetPath(map);
            Need(map&&map.SourceSceneGuid==guid&&path==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(path),"not an isolated workbench map.");return path;
        }
        static void Bake(Scene s,TacticalMapView view,string guid)
        {
            int active=s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count(r=>r.gameObject.activeInHierarchy&&r.enabled);
            Need(active==1,"exactly one active obstacle required.");
            Need(TerrainSectionUnion.TryBakeForAuthoring(s,78f,out _,out var fill,out int count)&&count==1&&fill.Length>0,"invalid or empty Y78 section.");
            int blocked=0;for(int x=-60;x<=60;x+=8)for(int z=-60;z<=60;z+=8)if(InFill(new Vector2(OX+x,OZ+z),fill))blocked++;Need(blocked>30,"insufficient local flight-altitude mountain mass.");
            EditorSceneManager.MarkSceneDirty(s);MissionAutoMap.Refresh(view,true);Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.ObstacleCount==1&&view.GeographyData.HasBakedTerrainSection,"invalid workbench map.");
            Debug.Log($"CHUNK02 review: {blocked} local blocked Y78 samples; full mission barrier intentionally unfinished.");
        }
        static void Restore(string path,byte[] oldMap)
        {
            EditorSceneManager.OpenScene(Workbench,OpenSceneMode.Single);File.WriteAllBytes(path,oldMap);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK02 - Import Blender mesh")]
        public static void Install()
        {
            var s=Open();var parent=Root(s);var old=ChildByName(parent.transform,Old);var existing=ChildByName(parent.transform,New);
            Need(old,"CHUNK01 direct child missing.");
            if(existing){Select02();return;}
            Need(File.Exists(Files+"chunk02_mesh.json"),"run the Blender builder first.");
            var d=JsonUtility.FromJson<MeshData>(File.ReadAllText(Files+"chunk02_mesh.json"));Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.uv!=null&&d.rim!=null&&d.vertices.Length==d.uv.Length&&d.faces.Length>=3000&&d.faces.Length<10000&&d.rim.Length>20,"invalid Blender mesh export.");
            var bank=One<MissionGroundSurface>(s).Data;foreach(int i in d.rim)Need(i>=0&&i<d.vertices.Length,"invalid rim index.");
            for(int i=0;i<d.rim.Length;i++)
            {
                var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(a.x-b.x,a.z-b.z).magnitude/3f));
                for(int j=0;j<=steps;j++){var p=Vector3.Lerp(a,b,(float)j/steps);Need(bank.TrySample(p,out float h,out _,out _)&&p.y<h-2f,"rim not buried in current F ground at "+p);}
            }
            var view=One<TacticalMapView>(s);string mapPath=MapPath(s,view,out string guid);byte[] oldMap=File.ReadAllBytes(mapPath);var created=new List<string>();bool saved=false;Mesh mesh=null;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var sub=Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray();
                foreach(var f in d.faces)
                {
                    Need(f.slot>=0&&f.slot<3&&new[]{f.a,f.b,f.c}.All(i=>i>=0&&i<d.vertices.Length),"invalid face.");
                    var a=d.vertices[f.a];var b=d.vertices[f.b];var c=d.vertices[f.c];var normal=Vector3.Cross(b-a,c-a);Need(normal.sqrMagnitude>1e-8f,"collapsed Blender face.");normal.Normalize();int j=v.Count;
                    v.AddRange(new[]{a,b,c});n.AddRange(new[]{normal,normal,normal});uv.AddRange(new[]{d.uv[f.a],d.uv[f.b],d.uv[f.c]});sub[f.slot].AddRange(new[]{j,j+1,j+2});
                }
                mesh=new Mesh{name="M01 CHUNK02 Blender exterior"};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=3;for(int i=0;i<3;i++)mesh.SetTriangles(sub[i],i,false);mesh.RecalculateBounds();
                var go=new GameObject(New);go.transform.SetParent(parent.transform,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                new Wall02MeshSculpt(mf,go.transform).Validate("CHUNK02 Blender exterior");
                string meshPath=Art+"/Chunk02.asset";Need(!File.Exists(meshPath)&&!File.Exists(meshPath+".meta"),"mesh output already exists.");AssetDatabase.CreateAsset(mesh,meshPath);created.Add(meshPath);
                var shader=Shader.Find("Universal Render Pipeline/Lit");Need(shader,"URP Lit missing.");var variants=new Material[3][];
                for(int k=0;k<3;k++)
                {
                    variants[k]=new Material[3];for(int i=0;i<3;i++)
                    {
                        string stem="ABC"[k]+"_"+Names[i];string texPath=Art+"/"+stem+".png";var ti=AssetImporter.GetAtPath(texPath) as TextureImporter;Need(ti!=null,"missing Blender texture "+texPath);
                        ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Trilinear;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();
                        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);Need(tex,"cannot load texture.");string path=Art+"/"+stem+".mat";Need(!File.Exists(path)&&!File.Exists(path+".meta"),"material output already exists.");
                        var mat=new Material(shader){name=stem};mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",tex);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",.07f);AssetDatabase.CreateAsset(mat,path);created.Add(path);variants[k][i]=mat;
                    }
                }
                var mr=go.AddComponent<MeshRenderer>();mr.receiveShadows=true;go.AddComponent<M01Chunk02NoiseReview>().Configure(mr,variants[0],variants[1],variants[2]);go.AddComponent<RadarTerrainObstacle>();
                old.gameObject.SetActive(false);Bake(s,view,guid);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=go;
                Debug.Log($"CHUNK02: imported {d.faces.Length} Blender triangles; CHUNK01 preserved inactive. F5/F6/F7: 0/6/12%.");
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try
                    {
                        Restore(mapPath,oldMap);
                        foreach(var path in created)
                            Need(AssetDatabase.DeleteAsset(path),"rollback could not delete "+path);
                        if(mesh&&!AssetDatabase.Contains(mesh))UnityEngine.Object.DestroyImmediate(mesh);
                    }
                    catch(Exception rollback)
                    {
                        throw new InvalidOperationException("CHUNK02 install failed: "+original+"\nRollback also failed: "+rollback+"\nInspect the saved workbench and generated CHUNK02 assets before retrying.",original);
                    }
                }
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK review - Select CHUNK01")]
        public static void Select01()=>Select(Old);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK review - Select CHUNK02")]
        public static void Select02()=>Select(New);
        static void Select(string name)
        {
            var s=Open();var root=Root(s);var target=ChildByName(root.transform,name);Need(target,"requested variant is not installed.");
            if(target.gameObject.activeSelf){Selection.activeGameObject=target.gameObject;return;}
            var view=One<TacticalMapView>(s);string path=MapPath(s,view,out string guid);byte[] oldMap=File.ReadAllBytes(path);bool saved=false;
            try
            {
                foreach(Transform t in root.transform)t.gameObject.SetActive(t==target);
                Bake(s,view,guid);Need(EditorSceneManager.SaveScene(s),"save failed.");saved=true;Selection.activeGameObject=target.gameObject;
            }
            catch(Exception original)
            {
                if(!saved)
                {
                    try{Restore(path,oldMap);}
                    catch(Exception rollback)
                    {throw new InvalidOperationException("CHUNK selection failed: "+original+"\nRollback also failed: "+rollback,original);}
                }
                throw;
            }
        }
    }
}
