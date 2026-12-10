using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // ROCK03A: two watertight continuous ridges around a closed, tilted oval.
    // All geometry is baked in the Editor; the scenario reuses mission rock sweeps.
    public static class RockCanyonLoopAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockRidgeReview02B.unity";
        private const string ScenePath = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string Parent = Root + "Art/Environment";
        private const string Folder = "RockCanyonLoop03A";
        private const string Art = Parent + "/" + Folder;
        private const int Stations = 112;
        private const int Profile = 9;
        private const float Altitude = 78f;
        private const float Tau = Mathf.PI * 2f;
        private static readonly Quaternion Tilt = Quaternion.Euler(0, -26f, 0);
        private static readonly string[] OldNames = { "R1B / Lower long ridge", "R2B / Broad broken bend", "R3M / Medium canyon", "R3T / Tight canyon" };

        private static float Angle(int i)
        {
            float t = Tau * i / Stations;
            return t + .009f * Mathf.Sin(17f*t) + .004f * Mathf.Sin(31f*t);
        }
        private static Vector3 Centre(float t) => Tilt * new Vector3(530f*Mathf.Cos(t), 0, 330f*Mathf.Sin(t));
        private static float HalfGap(float t) => 56f + 15f*Mathf.Sin(2*t+.45f) + 11f*Mathf.Sin(3*t-1.1f) + 3f*Mathf.Sin(7*t);
        private static float Width(float t, int side) => (side < 0 ? 116f : 153f) + 15f*Mathf.Sin(3*t+side) + 10f*Mathf.Sin(9*t+.8f*side);
        private static float Crest(float t, int side) => 135f + 14f*Mathf.Sin(5*t+side) + 9f*Mathf.Sin(11*t+.8f*side) + 5f*Mathf.Sin(23*t+side);

        // The contour travels from the canyon foot up its wall, over the broken
        // crest, then down the far side and under the buried base. Radial ordering
        // is fixed so adjacent angular cells cannot fold over one another.
        private static Vector3 Point(float t, int side, int j)
        {
            Vector3 p = Centre(t), radial = p.normalized;
            float w = Width(t,side), h = Crest(t,side), gap = HalfGap(t);
            float q = Mathf.Sin(13*t+side), r = Mathf.Sin(19*t+.7f*side);
            float d, y;
            switch (j)
            {
                case 0: d=0; y=0; break;
                case 1: d=.045f+.015f*q; y=17f+5f*r; break;
                case 2: d=.10f+.025f*r; y=49f+10f*q; break;
                case 3: d=.17f+.035f*q; y=92f+9f*r; break;
                case 4: d=.49f+.065f*r; y=h; break;
                case 5: d=.68f+.055f*q; y=h*.79f+9f*r; break;
                case 6: d=.86f+.036f*r; y=h*.37f+6f*q; break;
                case 7: d=1; y=-4; break;
                default: d=0; y=-4; break;
            }
            // Avoid an exact y=0 contour ambiguity in the section validator.
            if (j==0) y=.4f;
            Vector3 v = p + radial * (side * (gap+w*d));
            v.y = y;
            return v;
        }

        private sealed class Wall
        {
            public Vector3[] Points;
            public List<int>[] Slots;
        }
        private static Wall Geometry(int side)
        {
            var wall = new Wall { Points = new Vector3[Stations*Profile], Slots = Enumerable.Range(0,3).Select(_=>new List<int>()).ToArray() };
            for(int i=0;i<Stations;i++) for(int j=0;j<Profile;j++) wall.Points[i*Profile+j]=Point(Angle(i),side,j);
            var edges = new Dictionary<(int,int),int>();
            double volume=0;
            void Edge(int a,int b) { var key=a<b?(a,b):(b,a); edges.TryGetValue(key,out int n); edges[key]=n+1; }
            void Tri(int a,int b,int c,int slot)
            {
                var p=wall.Points[a]; var q=wall.Points[b]; var r=wall.Points[c];
                if(Vector3.Cross(q-p,r-p).sqrMagnitude<.000001f) throw new InvalidOperationException("ROCK03A: degenerate triangle.");
                Edge(a,b); Edge(b,c); Edge(c,a);
                volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                wall.Slots[slot].Add(a); wall.Slots[slot].Add(b); wall.Slots[slot].Add(c);
            }
            for(int i=0;i<Stations;i++) for(int j=0;j<Profile;j++)
            {
                int a=i*Profile+j,b=((i+1)%Stations)*Profile+j,c=((i+1)%Stations)*Profile+(j+1)%Profile,d=i*Profile+(j+1)%Profile;
                int slot=j==0||j>=6?0:j==3||j==4?2:1;
                if((i*7+j*3)%5<2) { Tri(a,b,d,slot); Tri(b,c,d,slot); }
                else { Tri(a,b,c,slot); Tri(a,c,d,slot); }
            }
            if(edges.Values.Any(n=>n!=2)||Math.Abs(volume)<1) throw new InvalidOperationException("ROCK03A: wall not closed.");
            if(volume<0) foreach(var list in wall.Slots) for(int i=0;i<list.Count;i+=3) { int tmp=list[i+1];list[i+1]=list[i+2];list[i+2]=tmp; }
            return wall;
        }
        private static Mesh Build(Wall wall,string name)
        {
            var vertices=new List<Vector3>(); var normals=new List<Vector3>(); var indices=new List<int>[3];
            for(int s=0;s<3;s++)
            {
                indices[s]=new List<int>(); var source=wall.Slots[s];
                for(int i=0;i<source.Count;i+=3)
                {
                    Vector3 a=wall.Points[source[i]],b=wall.Points[source[i+1]],c=wall.Points[source[i+2]];
                    Vector3 normal=Vector3.Cross(b-a,c-a).normalized; int k=vertices.Count;
                    vertices.Add(a);vertices.Add(b);vertices.Add(c);normals.Add(normal);normals.Add(normal);normals.Add(normal);
                    indices[s].Add(k);indices[s].Add(k+1);indices[s].Add(k+2);
                }
            }
            var mesh=new Mesh{name=name,subMeshCount=3}; mesh.SetVertices(vertices);mesh.SetNormals(normals);
            for(int s=0;s<3;s++) mesh.SetTriangles(indices[s],s,false);
            mesh.RecalculateBounds(); return mesh;
        }

        private static List<(Vector2,Vector2)> Slice(Wall wall,float y)
        {
            var edges=new List<(Vector2,Vector2)>();
            foreach(var list in wall.Slots) for(int i=0;i<list.Count;i+=3)
            {
                Vector2 a=default,b=default; int n=0;
                for(int j=0;j<3;j++)
                {
                    var p=wall.Points[list[i+j]];var q=wall.Points[list[i+(j+1)%3]];
                    if((p.y>y)==(q.y>y)) continue;
                    if(p.y>q.y){var temp=p;p=q;q=temp;}
                    var hit=Vector3.LerpUnclamped(p,q,(y-p.y)/(q.y-p.y));
                    if(n++==0)a=new Vector2(hit.x,hit.z);else b=new Vector2(hit.x,hit.z);
                }
                if(n==2&&(a-b).sqrMagnitude>1e-10f)edges.Add((a,b));
            }
            return edges;
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        private static float NearestRadial(List<(Vector2,Vector2)> edges,Vector2 dir,bool outer)
        {
            float best=outer?float.PositiveInfinity:float.NegativeInfinity;
            foreach(var edge in edges)
            {
                Vector2 d=edge.Item2-edge.Item1; float den=Cross(dir,d);
                if(Mathf.Abs(den)<1e-6f)continue;
                float r=Cross(edge.Item1,d)/den, u=Cross(edge.Item1,dir)/den;
                if(r<0||u<-.00001f||u>1.00001f)continue;
                best=outer?Mathf.Min(best,r):Mathf.Max(best,r);
            }
            return best;
        }
        private static void Validate(Wall inner,Wall outer,float y,float minimum)
        {
            var a=Slice(inner,y+.001f);var b=Slice(outer,y+.001f);
            float low=float.PositiveInfinity,high=0,clear=float.PositiveInfinity;
            for(int i=0;i<1440;i++)
            {
                Vector3 p=Centre(Tau*i/1440f); Vector2 c=new Vector2(p.x,p.z); Vector2 dir=c.normalized;
                float left=NearestRadial(a,dir,false),right=NearestRadial(b,dir,true),gap=right-left;
                if(float.IsInfinity(left)||float.IsInfinity(right)||float.IsNaN(gap)||gap<minimum||left>=c.magnitude||right<=c.magnitude)
                    throw new InvalidOperationException($"ROCK03A: invalid corridor at y={y}, sample={i}, gap={gap}.");
                low=Mathf.Min(low,gap);high=Mathf.Max(high,gap);
                // Actual Euclidean distance to both flight-section contours, not just radial width.
                foreach(var edges in new[]{a,b}) foreach(var e in edges)
                {
                    Vector2 d=e.Item2-e.Item1;
                    float t=Mathf.Clamp01(Vector2.Dot(c-e.Item1,d)/d.sqrMagnitude);
                    clear=Mathf.Min(clear,(c-e.Item1-d*t).magnitude);
                }
            }
            if(clear<minimum*.30f) throw new InvalidOperationException("ROCK03A: centreline too close to a wall.");
            Debug.Log($"ROCK03A Y{y}: radial gap {low:F1}–{high:F1}; minimum centreline clearance {clear:F1}.");
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK03A - Closed canyon flight sandbox")]
        public static void Install()
        {
            Scene initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03A: exit Play Mode and open one clean saved scene after compile.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) { EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single); return; }
            if(AssetDatabase.IsValidFolder(Art)||Directory.Exists(Art)||File.Exists(ScenePath)||File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("ROCK03A: partial output exists; inspect it first.");
            Require<SceneAsset>(Source); Require<GameObject>(Root+"Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            Require<GameObject>(Root+"Prefabs/Camera/ArcadeCameraRig.prefab"); Require<GameObject>(Root+"Prefabs/UI/CombatHUD.prefab");
            // Pure managed geometry can survive a scene change. No transient Mesh objects do.
            Wall inner=Geometry(-1),outer=Geometry(1); Validate(inner,outer,0,65); Validate(inner,outer,Altitude,90);
            string previous=initial.path; Scene scene=default; bool copied=false,folder=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,ScenePath)) throw new InvalidOperationException("ROCK03A: could not copy the lighting template.");
                copied=true; scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03A: destination not active.");
                var roots=scene.GetRootGameObjects();
                var old=roots.Select(o=>o.GetComponent<RockRidgeReview>()).Single(c=>c);
                var oldCamera=old.GetComponent<Camera>();
                var floor=roots.Single(o=>o.name=="Isolated Locked meadow");
                var groups=OldNames.Select(n=>roots.Single(o=>o.name==n)).ToArray();
                var rock=groups[0].transform.Cast<Transform>().Single(t=>t.name=="Continuous ridge").GetComponent<MeshRenderer>();
                if(!oldCamera||!RenderSettings.sun||!rock||rock.sharedMaterials.Length!=3||rock.sharedMaterials.Any(m=>!m))
                    throw new InvalidOperationException("ROCK03A: unexpected source scene or palette.");
                var palette=rock.sharedMaterials;
                var oldData=oldCamera.GetUniversalAdditionalCameraData(); LayerMask volumeMask=oldData.volumeLayerMask; bool post=oldData.renderPostProcessing;
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder))) throw new InvalidOperationException("ROCK03A: art folder creation failed.");
                folder=true;
                // Persist immediately in the active destination scene.
                AddWall(inner,"Inner ridge",palette); AddWall(outer,"Outer ridge",palette);
                var player=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Root+"Prefabs/Aircraft/PlayerLynx_Combat.prefab"),scene);
                var rig=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Root+"Prefabs/Camera/ArcadeCameraRig.prefab"),scene);
                var hud=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Root+"Prefabs/UI/CombatHUD.prefab"),scene);
                if(!player||!rig||!hud||!player.GetComponent<JetAssembly>()||!player.GetComponent<FlightController>()||!player.GetComponent<Afterburner>()||
                    !player.GetComponent<PlayerHitPoints>()||!player.GetComponent<AircraftRadar>()||!rig.GetComponent<CombatCameraRig>()||!hud.GetComponent<CombatHud>())
                    throw new InvalidOperationException("ROCK03A: shared flight prefab bindings missing.");
                float start=-Mathf.PI*.5f;
                Vector3 p=Centre(start);p.y=Altitude; Vector3 forward=(Centre(start+.001f)-Centre(start-.001f)).normalized;
                player.transform.SetPositionAndRotation(p,Quaternion.LookRotation(forward,Vector3.up));
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                foreach(var c in player.GetComponentsInChildren<MonoBehaviour>(true))
                    if(c is ITriggeredWeapon || c is PlayerWeaponTrigger || c is MissionCheats)
                    { c.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(c); }
                rig.transform.position=p+Vector3.up*244f; PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                var camera=rig.GetComponent<Camera>();var data=camera.GetUniversalAdditionalCameraData();
                data.volumeLayerMask=volumeMask;data.renderPostProcessing=post;
                PrefabUtility.RecordPrefabInstancePropertyModifications(data);
                var sessionRoot=new GameObject("ROCK03A flight session");
                var encounter=sessionRoot.AddComponent<RockCanyonLoopFlight>();
                var guide=CreateGuide(); encounter.Configure(guide);
                var session=sessionRoot.AddComponent<FlightSession>();
                session.Configure(player.GetComponent<JetAssembly>(),rig.GetComponent<CombatCameraRig>(),2000f);
                session.ConfigureHud(hud.GetComponent<CombatHud>(),Array.Empty<RadarAirContact>(),false);
                // Remove only comparison objects from the copied scene; no stale root searches afterward.
                foreach(var group in groups) Object.DestroyImmediate(group);
                Object.DestroyImmediate(oldCamera.gameObject);
                floor.transform.localScale=new Vector3(245,1,245);
                AssetDatabase.SaveAssets();
                if(SceneManager.GetActiveScene()!=scene || scene.GetRootGameObjects().Any(o=>o.GetComponent<RockRidgeReview>()))
                    throw new InvalidOperationException("ROCK03A: unexpected destination ownership.");
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("ROCK03A: save failed.");
                saved=true;Selection.activeGameObject=sessionRoot;
                Debug.Log("ROCK03A: Play starts in the canyon at Y78. WASD / G optional centreline / R reset. Existing missions untouched.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene) EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied) AssetDatabase.DeleteAsset(ScenePath);
                    if(folder) AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
        private static void AddWall(Wall wall,string name,Material[] palette)
        {
            string path=Art+"/"+name.Replace(' ','_')+".asset";
            var mesh=Build(wall,name);AssetDatabase.CreateAsset(mesh,path);mesh=Require<Mesh>(path);
            var go=new GameObject(name);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=palette;
            go.AddComponent<RadarTerrainObstacle>();
        }
        private static LineRenderer CreateGuide()
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) throw new InvalidOperationException("ROCK03A: missing URP Unlit shader.");
            var material=new Material(shader){name="Optional canyon centreline"};material.SetColor("_BaseColor",new Color(.15f,.85f,.95f));
            AssetDatabase.CreateAsset(material,Art+"/Guide.mat");
            var go=new GameObject("Optional flight-plane guide (G)");var line=go.AddComponent<LineRenderer>();
            line.sharedMaterial=Require<Material>(Art+"/Guide.mat");line.useWorldSpace=true;line.loop=true;line.positionCount=Stations*2;
            line.startWidth=line.endWidth=1.1f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            for(int i=0;i<line.positionCount;i++){Vector3 p=Centre(Tau*i/line.positionCount);p.y=Altitude-.15f;line.SetPosition(i,p);}
            line.enabled=false;return line;
        }
        private static T Require<T>(string path) where T:Object
        { var a=AssetDatabase.LoadAssetAtPath<T>(path);if(!a)throw new InvalidOperationException("ROCK03A: missing "+path);return a; }
    }
}
