#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // POLISH02-only, transient art comparison. Original boundary edges remain
    // exact; nested faces are small relief, not a new mountain profile.
    [DefaultExecutionOrder(1100)]
    [DisallowMultipleComponent]
    public sealed class M01RockDetail01Review : MonoBehaviour
    {
        const string Study="Assets/_Project/Scenes/Sandboxes/M01MassifEast02D2_POLISH02Sandbox.unity";
        const string SourceName="MASSIF_EAST02D2_POLISH02_Exterior";
        const string Pref="AirCombat.M01.RockDetail01.Review";
        const string Menu="Air Combat/Authoring/Missions/M01 MASSIF_EAST02D/";
        const int FaceCount=11080;
        const float Altitude=78f;
        static readonly string[] Names={"Original", "A / x2 local", "B / x3 local", "C / x4 local"};
        MeshFilter filter;
        RadarTerrainObstacle obstacle;
        Mesh original;
        readonly Mesh[] meshes=new Mesh[4];
        int mode, localCount;
        bool ready;

        internal static bool EnabledFor(Scene scene)=>scene.path==Study && EditorPrefs.GetBool(Pref,true);
        [MenuItem(Menu+"Use ROCK_DETAIL01 next Play")]
        static void UseDetail()=>SelectReview(true);
        [MenuItem(Menu+"Use ROCK_COLOR01 next Play")]
        static void UseColor()=>SelectReview(false);
        static void SelectReview(bool detail)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before choosing a review study.");
            EditorPrefs.SetBool(Pref,detail);
            Debug.Log(detail?"ROCK_DETAIL01 selected for next Play":"ROCK_COLOR01 selected for next Play");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded-=OnSceneLoaded;
            SceneManager.sceneLoaded+=OnSceneLoaded;
            Attach(SceneManager.GetActiveScene());
        }
        static void OnSceneLoaded(Scene scene,LoadSceneMode _)=>Attach(scene);
        static void Attach(Scene scene)
        {
            if(!Application.isPlaying || !EnabledFor(scene))return;
            var rocks=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>())
                .Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if(rocks.Length!=1){Debug.LogError("ROCK_DETAIL01: expected one active rock");return;}
            var go=rocks[0].gameObject;
            if(!go.GetComponent<M01RockDetail01Review>())go.AddComponent<M01RockDetail01Review>();
        }
        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("ROCK_DETAIL01: "+message);
        }

        readonly struct Corner
        {
            public readonly Vector3 P;
            public readonly Vector2 UV;
            public Corner(Vector3 p,Vector2 uv){P=p;UV=uv;}
        }
        sealed class Plan
        {
            public int Face;
            public float Area;
            public Corner[][] First,Second;
        }
        static Vector3 Normal(Corner[] t)=>Vector3.Cross(t[1].P-t[0].P,t[2].P-t[0].P);
        static float Edge2(Corner[] t,int k)=>(t[(k+1)%3].P-t[k].P).sqrMagnitude;
        static float Quality(Corner[] t)=>Normal(t).magnitude/Mathf.Max(Edge2(t,0),Edge2(t,1),Edge2(t,2));
        static float MinY(Corner[] t)=>Mathf.Min(t[0].P.y,t[1].P.y,t[2].P.y);
        static float MaxY(Corner[] t)=>Mathf.Max(t[0].P.y,t[1].P.y,t[2].P.y);
        static Vector3 Center(Corner[] t)=>(t[0].P+t[1].P+t[2].P)/3f;
        static Corner[] Face(Vector3[] p,Vector2[] uv,int face)=>new[]{
            new Corner(p[3*face],uv[3*face]),new Corner(p[3*face+1],uv[3*face+1]),new Corner(p[3*face+2],uv[3*face+2])};

        // Deliberately unequal barycentric fan. No perimeter split: a child
        // triangle always retains its parent's edge exactly. Coherent broad
        // signed field, not random displacement or per-face color.
        static Corner[][] Split(Corner[] t,Corner[] root,bool second)
        {
            var n=Normal(t);var rootN=Normal(root).normalized;
            int k=0;
            for(int j=1;j<3;j++)if(Edge2(t,j)>Edge2(t,k))k=j;
            var a=t[k];var b=t[(k+1)%3];var c=t[(k+2)%3];
            Vector3 p=.39f*a.P+.27f*b.P+.34f*c.P;
            Vector2 uv=.39f*a.UV+.27f*b.UV+.34f*c.UV;
            var center=Center(t);
            float inradius=n.magnitude/(Mathf.Sqrt(Edge2(t,0))+Mathf.Sqrt(Edge2(t,1))+Mathf.Sqrt(Edge2(t,2)));
            float field=.65f*Mathf.Sin(center.z*.051f+center.y*.018f)+.35f*Mathf.Sin(center.z*.083f-center.y*.027f);
            float amp=Mathf.Min(second ? .55f : 1.15f,inradius*(second ? .085f : .13f))*
                (field>=0f?1f:-1f)*(.35f+.65f*Mathf.Abs(field));
            float minQuality=Mathf.Min(.045f,.65f*Quality(t));
            float minDot=Mathf.Cos(10f*Mathf.Deg2Rad);
            for(int attempt=0;attempt<8;attempt++)
            {
                var q=new Corner(p+n.normalized*amp,uv);
                var children=new[]{new[]{t[0],t[1],q},new[]{t[1],t[2],q},new[]{t[2],t[0],q}};
                if(children.All(child=>{
                    var cn=Normal(child);
                    return cn.y>.10f*n.y && Quality(child)>=minQuality &&
                        Vector3.Dot(cn.normalized,rootN)>minDot && MinY(child)>90f && MaxY(child)<390f;
                }))return children;
                amp*=.65f;
            }
            return null;
        }

        static List<Plan> MakePlans(Vector3[] p,Vector2[] uv)
        {
            var plans=new List<Plan>();
            // Fixed local outer-wall face range from committed POLISH02.
            // Leave all crest, inner slopes, underside and flight band alone.
            for(int i=3454;i<=3778;i++)
            {
                var t=Face(p,uv,i);var n=Normal(t);var c=Center(t);
                if(MinY(t)<=90f || MaxY(t)>=390f || c.x<1130f || c.z< -50f || c.z>210f ||
                    n.x<=0f || n.y<=0f || n.magnitude<90f || Quality(t)<.07f ||
                    t.Any(v=>v.UV.x<=.5f || v.UV.y<=.5f))continue;
                var first=Split(t,t,false);if(first==null)continue;
                int largest=0;
                for(int j=1;j<3;j++)if(Normal(first[j]).sqrMagnitude>Normal(first[largest]).sqrMagnitude)largest=j;
                var extra=Split(first[largest],t,true);
                var second=extra==null?null:first.SelectMany((f,j)=>j==largest?extra:new[]{f}).ToArray();
                plans.Add(new Plan{Face=i,Area=n.magnitude,First=first,Second=second});
            }
            return plans.OrderByDescending(x=>x.Area).ThenBy(x=>x.Face).ToList();
        }

        static Vector3[] Crossing(Vector3[] p,float h)
        {
            var result=new List<Vector3>();
            for(int i=0;i<p.Length;i+=3)
            {
                float min=Mathf.Min(p[i].y,p[i+1].y,p[i+2].y),max=Mathf.Max(p[i].y,p[i+1].y,p[i+2].y);
                if(min<=h && max>=h){result.Add(p[i]);result.Add(p[i+1]);result.Add(p[i+2]);}
            }
            return result.ToArray();
        }
        static void CheckClosed(Vector3[] p)
        {
            var edges=new Dictionary<(Vector3,Vector3),int>();
            for(int i=0;i<p.Length;i+=3)
            {
                Need(Vector3.Cross(p[i+1]-p[i],p[i+2]-p[i]).sqrMagnitude>1e-8f,"degenerate triangle");
                for(int j=0;j<3;j++)
                {
                    var key=(p[i+j],p[i+(j+1)%3]);
                    Need(!edges.ContainsKey(key),"duplicate directed edge");
                    edges.Add(key,1);
                }
            }
            foreach(var edge in edges.Keys)Need(edges.ContainsKey((edge.Item2,edge.Item1)),"open edge");
        }
        static Mesh Build(Mesh original,int variant,Vector3[] p,Vector2[] uv,List<Plan> plans)
        {
            int half=plans.Count/2;
            var selected=(variant==1?plans.Take(half):plans).ToDictionary(x=>x.Face);
            var extra=variant==3?new HashSet<int>(plans.Where(x=>x.Second!=null).Take(half).Select(x=>x.Face)):new HashSet<int>();
            Need(variant!=3 || extra.Count==half,"too few safe secondary folds");
            var pos=new List<Vector3>(p.Length+plans.Count*12);
            var tex=new List<Vector2>(pos.Capacity);
            for(int i=0;i<FaceCount;i++)
            {
                if(selected.TryGetValue(i,out var plan))
                {
                    foreach(var tri in extra.Contains(i)?plan.Second:plan.First)
                        foreach(var corner in tri){pos.Add(corner.P);tex.Add(corner.UV);}
                }
                else for(int j=0;j<3;j++){pos.Add(p[i*3+j]);tex.Add(uv[i*3+j]);}
            }
            int expected=FaceCount+2*selected.Count+2*extra.Count;
            var points=pos.ToArray();
            Need(points.Length==expected*3,"unexpected triangle count");
            Need(Crossing(p,Altitude).SequenceEqual(Crossing(points,Altitude)) &&
                 Crossing(p,Altitude+.001f).SequenceEqual(Crossing(points,Altitude+.001f)),"protected crossing changed");
            CheckClosed(points);
            var mesh=new Mesh{name=SourceName+" / ROCK_DETAIL01 "+Names[variant],hideFlags=HideFlags.DontSave};
            try
            {
                if(points.Length>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices=points;mesh.uv=tex.ToArray();
                mesh.SetTriangles(Enumerable.Range(0,points.Length).ToArray(),0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                Need(mesh.bounds.Equals(original.bounds),"global bounds changed");
                return mesh;
            }
            catch
            {
                if(Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
                throw;
            }
        }

        public static Mesh BuildCurrentC(Mesh source)
        {
            Need(source && source.name==SourceName && source.isReadable && source.subMeshCount==1 &&
                 source.vertexCount==FaceCount*3,"unexpected POLISH02 source");
            var points=source.vertices;
            var uv=source.uv;
            Need(source.GetTriangles(0).SequenceEqual(Enumerable.Range(0,points.Length)) &&
                 uv.Length==points.Length,"flat source order changed");
            CheckClosed(points);
            return Build(source,3,points,uv,MakePlans(points,uv));
        }
        void Start()
        {
            try
            {
                Need(EnabledFor(gameObject.scene),"wrong review scene");
                obstacle=GetComponent<RadarTerrainObstacle>();filter=GetComponent<MeshFilter>();
                Need(obstacle && filter && filter.sharedMesh && GetComponentsInChildren<MeshFilter>().Length==1 &&
                     filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected rock binding");
                original=filter.sharedMesh;meshes[0]=original;
                Need(original.name==SourceName && original.isReadable && original.subMeshCount==1 &&
                     original.vertexCount==FaceCount*3,"unexpected POLISH02 source");
                var indices=original.GetTriangles(0);var p=original.vertices;var uv=original.uv;
                Need(indices.SequenceEqual(Enumerable.Range(0,p.Length)) && uv.Length==p.Length,"flat source order changed");
                CheckClosed(p);
                var plans=MakePlans(p,uv);localCount=plans.Count;
                Need(localCount>=120 && localCount<=250,"local face selection unexpectedly changed");
                for(int i=1;i<=3;i++)meshes[i]=Build(original,i,p,uv,plans);
                ready=true;mode=0;
                Debug.Log($"ROCK_DETAIL01: {localCount} eligible parent faces, whole mesh faces: {string.Join(" / ",meshes.Select(m=>(m.vertexCount/3).ToString()))}. E cycles Original/A/B/C; original atlas retained.");
            }
            catch(Exception e){Debug.LogError(e);Release();enabled=false;}
        }
        void Apply(int next)
        {
            var previous=filter.sharedMesh;
            bool cached=TerrainSectionUnion.IsCached(gameObject.scene,Altitude);
            try
            {
                filter.sharedMesh=meshes[next];
                // The obstacle's world-triangle cache is also used for weapons.
                // Refresh it, not just the renderer. No enable/disable, revision
                // change or global union rebuild; exact flight triangles retained.
                Need(obstacle.ReadGeometry(),"could not refresh live rock geometry");
                Need(!cached || TerrainSectionUnion.IsCached(gameObject.scene,Altitude),"baked flight cache invalidated");
                mode=next;
                Debug.Log("ROCK_DETAIL01: "+Names[mode]+" / "+(meshes[mode].vertexCount/3)+" triangles");
            }
            catch(Exception e){filter.sharedMesh=previous;obstacle.ReadGeometry();Debug.LogError(e);}
        }
        void LateUpdate()
        {
            var k=Keyboard.current;
            if(!ready || !Application.isFocused || k==null)return;
            if(k.eKey.wasPressedThisFrame)Apply((mode+1)%Names.Length);
        }
        void OnGUI()
        {
            if(!ready)return;
            GUI.Box(new Rect(Screen.width-350,Screen.height-104,340,44),
                $"ROCK_DETAIL01 | {Names[mode]} | {meshes[mode].vertexCount/3} tris\nE: cycle | Q: pause | F5–7: original atlas");
        }
        void Release()
        {
            ready=false;
            if(filter && original && filter.sharedMesh!=original)
            {
                filter.sharedMesh=original;
                if(obstacle && obstacle.isActiveAndEnabled)obstacle.ReadGeometry();
            }
            for(int i=1;i<meshes.Length;i++)if(meshes[i]){Object.Destroy(meshes[i]);meshes[i]=null;}
        }
        void OnDestroy()=>Release();
    }
}
#endif
