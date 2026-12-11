using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Layout only: independent closed grey/green ridge proxies, not final RIDGE art.
    public static partial class Mission01MountainLayoutAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Missions/Mission01_FirstSortie.unity";
        const string Preview = Base + "Scenes/Sandboxes/M01MountainLayoutSandbox.unity";
        const string Art = Base + "Art/Environment/M01MountainLayoutPreview";
        const string Palette = Base + "Art/Environment/RidgePolishGreenBelt";
        const float FlightY = 78f;
        // X, Z, half-footprint width, crest Y. Follow the saved CL06 outside
        // contour, not the old filled plateau. Both southern tips are off-map.
        static readonly Vector4[] Stations = {
            new Vector4(-275,-1620,120,158), new Vector4(-263,-1360,130,148),
            new Vector4(-260,-1110,134,168), new Vector4(-223,-890,114,152),
            new Vector4(-150,-720,124,170), new Vector4(-57,-540,115,148),
            new Vector4(26,-350,120,164), new Vector4(157,-130,125,155),
            new Vector4(280,70,111,170), new Vector4(344,315,127,150),
            new Vector4(475,640,133,173), new Vector4(480,845,115,151),
            new Vector4(560,1050,103,166), new Vector4(640,1240,82,150),
            new Vector4(735,1050,102,168), new Vector4(810,840,115,149),
            new Vector4(915,610,127,172), new Vector4(1000,335,116,150),
            new Vector4(1080,115,131,166), new Vector4(1165,-180,128,154),
            new Vector4(1240,-430,115,171), new Vector4(1240,-610,130,149),
            new Vector4(1360,-790,124,165), new Vector4(1420,-1040,135,152),
            new Vector4(1430,-1345,122,169), new Vector4(1425,-1620,130,152)
        };
        // Ten independent pieces with matching cross sections at internal joints.
        static readonly int[] Breaks = {0,3,6,9,11,13,15,18,21,23,25};
        static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("M01RIDGE_LAYOUT01: " + message); }
        static Vector2 P(int i) => new Vector2(Stations[i].x, Stations[i].y);
        static Vector3[][] Sections()
        {
            var sections = new Vector3[Stations.Length][];
            for (int i=0;i<Stations.Length;i++)
            {
                Vector2 before = (P(i)-P(Mathf.Max(0,i-1))).normalized;
                Vector2 after = (P(Mathf.Min(Stations.Length-1,i+1))-P(i)).normalized;
                Vector2 tangent = (before+after).normalized;
                Need(tangent.sqrMagnitude>.9f,"degenerate station tangent.");
                Vector2 normal = new Vector2(-tangent.y,tangent.x);
                float w=Stations[i].z,h=Stations[i].w;
                Vector3 At(float x,float y) { Vector2 q=P(i)+normal*(x*w); return new Vector3(q.x,y,q.y); }
                sections[i] = new[]{At(-1,-55),At(-1,12),At(-.65f,64),At(-.20f,h-20),
                    At(.13f,h),At(.62f,72),At(1,12),At(1,-55)};
            }
            return sections;
        }
        static Mesh MakePiece(Vector3[][] rings,int first,int last,string name)
        {
            var tris = new List<(Vector3 a,Vector3 b,Vector3 c,int slot)>();
            void Tri(Vector3 a,Vector3 b,Vector3 c,int slot)
            { Need(Vector3.Cross(b-a,c-a).sqrMagnitude>.001f,"collapsed proxy face."); tris.Add((a,b,c,slot)); }
            int[] materials={0,0,2,3,2,0,0,0};
            for(int i=first;i<last;i++)for(int j=0;j<8;j++)
            {
                int k=(j+1)%8;var a=rings[i][j];var b=rings[i][k];var c=rings[i+1][k];var d=rings[i+1][j];
                Tri(a,b,c,materials[j]);Tri(a,c,d,materials[j]);
            }
            // Opposite winding at the two ends; coincident cap planes are
            // internal, while exposed side boundaries are identical vertices.
            for(int end=0;end<2;end++)
            {
                var r=rings[end==0?first:last];var center=(r[0]+r[7])*.5f+Vector3.up*35f;
                for(int j=0;j<8;j++)
                { int k=(j+1)%8;if(end==0)Tri(center,r[k],r[j],2);else Tri(center,r[j],r[k],2); }
            }
            var origin=rings[first][0];double volume=0;
            foreach(var t in tris)volume+=Vector3.Dot(t.a-origin,Vector3.Cross(t.b-origin,t.c-origin))/6.0;
            Need(Math.Abs(volume)>1,"zero proxy volume.");
            var v=new List<Vector3>();var n=new List<Vector3>();var sub=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            foreach(var t in tris)
            {
                var a=t.a;var b=volume>0?t.b:t.c;var c=volume>0?t.c:t.b;
                var normal=Vector3.Cross(b-a,c-a).normalized;int ix=v.Count;
                v.AddRange(new[]{a,b,c});n.AddRange(new[]{normal,normal,normal});sub[t.slot].AddRange(new[]{ix,ix+1,ix+2});
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.subMeshCount=5;
            for(int s=0;s<5;s++)mesh.SetTriangles(sub[s],s,false);mesh.RecalculateBounds();return mesh;
        }
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool InFill(Vector2 p,Vector2[] fill)
        {
            for(int i=0;i<fill.Length;i+=3)
            {
                var a=fill[i];var b=fill[i+1];var c=fill[i+2];
                if(Mathf.Abs(Cross(b-a,c-a))<.0001f)continue;
                float u=Cross(b-a,p-a),v=Cross(c-b,p-b),w=Cross(a-c,p-c);
                if((u>=-.05f&&v>=-.05f&&w>=-.05f)||(u<=.05f&&v<=.05f&&w<=.05f))return true;
            }
            return false;
        }
        static void ValidateBarrier(Scene scene,Rect bounds)
        {
            Need(P(0).y<bounds.yMin-150&&P(Stations.Length-1).y<bounds.yMin-150,"both legs must reach beyond south boundary.");
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out _,out var fill,out int solids)&&fill.Length>0,"Y78 union failed.");
            int probes=0;
            // Three lanes through the whole centerline, including every joint
            // and both off-map ends. This is sampled, not a proof of all routes.
            for(int i=0;i<Stations.Length-1;i++)
            {
                var a=P(i);var b=P(i+1);var d=(b-a).normalized;var n=new Vector2(-d.y,d.x);
                int count=Mathf.CeilToInt(Vector2.Distance(a,b)/5f);
                for(int j=0;j<=count;j++)for(int k=-1;k<=1;k++)
                {
                    var p=Vector2.Lerp(a,b,(float)j/count)+n*(k*8f);
                    // The extreme end caps end precisely at the first/last station;
                    // test inward of them instead of numerical boundary contact.
                    if((i==0&&j==0)||(i==Stations.Length-2&&j==count))continue;
                    Need(InFill(p,fill),$"unblocked ridge core at {p}; inspect join {i}.");probes++;
                }
                if((a.y-bounds.yMin)*(b.y-bounds.yMin)<0f)
                {
                    var p=Vector2.Lerp(a,b,(bounds.yMin-a.y)/(b.y-a.y));
                    for(int k=-2;k<=2;k++)Need(InFill(p+Vector2.right*(k*8f),fill),"south boundary crossing not blocked.");
                }
            }
            foreach(var p in new[]{new Vector2(600,-900),new Vector2(700,-450),new Vector2(650,0),new Vector2(670,500)})
                Need(!InFill(p,fill),"interior valley unexpectedly blocked at "+p);
            Debug.Log($"M01RIDGE_LAYOUT01: {probes} core samples blocked at Y78, both south crossings blocked, interior samples clear; {solids} active solids. Not a curved-route proof.");
        }
        [MenuItem("Air Combat/Authoring/Missions/M01RIDGE_LAYOUT01 - Mountain layout preview")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode and finish import/compile.");
            Need(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Preview)){EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved M01 missing.");
            Need(!File.Exists(Preview)&&!File.Exists(Preview+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            var mats=Enumerable.Range(0,5).Select(s=>AssetDatabase.LoadAssetAtPath<Material>(Palette+"/Slot_"+s+".mat")).ToArray();
            Need(mats.All(m=>m),"POLISH04 material bank missing. Install POLISH04 first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;string mapPath=null;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Preview),"copy of saved M01 failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var old=roots.Single(r=>r.name=="Mission01 / CL06 rock layout v3");
                var south=roots.Single(r=>r.name=="Mission01 / Southern massif extension");
                foreach(var name in new[]{"01 Main massif / outer wall","02 Main massif / plateau","09 Compact base debris (visual only)"})
                {
                    var child=old.transform.Cast<Transform>().Single(t=>t.name==name);Need(child.gameObject.activeSelf,"expected active old group: "+name);child.gameObject.SetActive(false);
                }
                south.SetActive(false);
                var launch=roots.SelectMany(r=>r.GetComponentsInChildren<Mission01LaunchSequence>(true)).Single();
                var view=roots.SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single();
                var bounds=launch.OperationBounds;
                Need(Mathf.Abs(bounds.yMin+1400f)<.01f,"operation bounds changed; replan south legs.");
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainLayoutPreview")),"mesh folder creation failed.");folder=true;
                var parent=new GameObject("M01RIDGE_LAYOUT01 / Blockout only");var rings=Sections();
                for(int i=0;i<Breaks.Length-1;i++)
                {
                    string name=$"Ridge {i+1:00} / layout proxy";var go=new GameObject(name);go.transform.SetParent(parent.transform,false);
                    var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=MakePiece(rings,Breaks[i],Breaks[i+1],name);
                    new Wall02MeshSculpt(mf,go.transform).Validate(name);
                    AssetDatabase.CreateAsset(mf.sharedMesh,Art+$"/Ridge_{i+1:00}.asset");
                    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=mats;mr.receiveShadows=true;
                    go.AddComponent<RadarTerrainObstacle>();
                }
                ValidateBarrier(scene,bounds);
                string guid=AssetDatabase.AssetPathToGUID(Preview);
                string candidateMap=Base+"Generated/MissionMaps/"+scene.name+"_"+guid.Substring(0,8)+".asset";
                Need(!File.Exists(candidateMap)&&!File.Exists(candidateMap+".meta"),"preview map path already exists.");
                mapPath=candidateMap;
                // Uses the copy's own scene GUID and map. Never overwrite M01 map.
                MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.HasBakedTerrainSection,"preview map binding invalid.");
                EditorUtility.SetDirty(view);EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene),"cannot save layout preview.");saved=true;
                Selection.activeGameObject=parent;
                Debug.Log("M01RIDGE_LAYOUT01: saved isolated playable blockout. Original M01, small R1-R6 groups, actors, F ground and approved ridge art unchanged. Inspect joints and actual gameplay routes before final sculpting.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Preview);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                    if(mapPath!=null)AssetDatabase.DeleteAsset(mapPath);
                }
                throw;
            }
        }
    }
}
