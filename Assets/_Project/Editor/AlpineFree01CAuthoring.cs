using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Single lower-profile derivative of corrected A, not B Moderate/Steep.
    public static class AlpineFree01CAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = AlpineFree01AReview.ScenePath;
        const string Study = AlpineFree01CReview.ScenePath;
        const string Art = Base + "Art/Environment/AlpineFree01C";
        const string MeshPath = Art + "/Alpine01C.asset";
        const string Corrected = Base + "Art/Environment/AlpineFree01B/Alpine01B_Original.asset";
        const string SourceMesh = Base + "Art/Environment/AlpineFree01A/Alpine01A.asset";
        const string Menu = "Air Combat/Authoring/ALPINE_FREE01C/";
        const int Triangles = 80784;
        // Monotone C1 remap. Bury the diffuse low skirt rather than extending
        // it, accelerate the rise below flight altitude, retain the crown.
        static readonly float[] Input = { -12, 0, 18, 30, 45, 60, 78, 95, 110 };
        static readonly float[] Output = { -12, -10, -6, 2, 27, 53, 78, 98, 110 };
        static readonly float[] Slope = { .12f, .18f, .35f, 1.1f, 1.75f, 1.65f, 1.25f, 1f, 1f };
        static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("ALPINE_FREE01C: " + message); }
        static Scene Clean()
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && s.IsValid() && s.isLoaded &&
                !s.isDirty && !string.IsNullOrEmpty(s.path) && PrefabStageUtility.GetCurrentPrefabStage() == null,
                "open one clean saved scene in idle Edit Mode");
            return s;
        }
        static T One<T>(Scene s) where T : Component => s.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        static float Profile(float y, out float gradient)
        {
            gradient = 1f;
            if (y <= Input[0] || y >= Input[Input.Length-1]) return y;
            int i = 0;
            while (y > Input[i+1]) i++;
            float w = Input[i+1]-Input[i], t = (y-Input[i])/w, t2=t*t, t3=t2*t;
            float a=Output[i], b=Output[i+1], m=Slope[i], n=Slope[i+1];
            gradient = ((6*t2-6*t)*(a-b))/w + (3*t2-4*t+1)*m + (3*t2-2*t)*n;
            return (2*t3-3*t2+1)*a+(t3-2*t2+t)*w*m+(-2*t3+3*t2)*b+(t3-t2)*w*n;
        }
        static Mesh Build(Mesh source)
        {
            Need(source && source.isReadable && source.subMeshCount == 3 && source.vertexCount == Triangles*3 &&
                Enumerable.Range(0,3).Sum(i => (long)source.GetIndexCount(i)) == Triangles*3L, "corrected A mesh missing or changed; install B first");
            for (float y=-11.99f; y<110; y+=.05f)
            { Profile(y,out float d); Need(d>0f,"nonmonotone lower profile"); }
            var mesh=Object.Instantiate(source); mesh.name="ALPINE_FREE01C / Short foothills";
            try
            {
                var v=mesh.vertices; var n=mesh.normals;
                Need(n.Length==v.Length,"missing source normals");
                for(int i=0;i<v.Length;i++)
                {
                    var p=v[i]; if(p.y<=-12f || p.y>=110f) continue;
                    p.y=Profile(p.y,out float d); v[i]=p;
                    var normal=n[i]; n[i]=new Vector3(normal.x*d,normal.y,normal.z*d).normalized;
                }
                for(int k=0;k<3;k++)
                {
                    var indices=mesh.GetTriangles(k);
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        var a=v[indices[i]];var b=v[indices[i+1]];var c=v[indices[i+2]];
                        Need(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-8f,"degenerate triangle");
                    }
                }
                mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();return mesh;
            }
            catch { Object.DestroyImmediate(mesh);throw; }
        }
        [MenuItem(Menu+"Install or open")]
        public static void Install()
        {
            string previous=Clean().path;
            if(File.Exists(Study)){Open();VerifySaved();return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"saved A scene missing");
            Need(!File.Exists(Study+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial outputs; inspect before retry");
            Need(!EditorBuildSettings.scenes.Any(x=>x.path==Study),"review scene must not be in build");
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Corrected);Need(source,"install B corrected Original mesh first");
            bool folder=false,copied=false,saved=false;
            try
            {
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","AlpineFree01C")),"art folder creation failed");folder=true;
                var mesh=Build(source);
                try {AssetDatabase.CreateAsset(mesh,MeshPath);AssetDatabase.SaveAssetIfDirty(mesh);}
                finally {if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);}
                // No transient asset survives a scene open. The source A is not saved or edited.
                Need(AssetDatabase.CopyAsset(Source,Study),"scene copy failed");copied=true;
                var scene=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                var root=scene.GetRootGameObjects().Single(r=>r.name=="ALPINE_FREE01A / mountain district");
                var filter=root.GetComponent<MeshFilter>();var renderer=root.GetComponent<MeshRenderer>();
                Need(filter&&renderer&&AssetDatabase.GetAssetPath(filter.sharedMesh)==SourceMesh&&
                    root.transform.position==AlpineFree01AReview.Center&&root.transform.rotation==Quaternion.identity&&
                    root.transform.localScale==Vector3.one&&renderer.sharedMaterials.Length==3&&
                    renderer.sharedMaterials.All(m=>m),"unexpected A source binding");
                filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);Need(filter.sharedMesh,"mesh reload failed");
                root.name="ALPINE_FREE01C / mountain district";
                var rock=root.AddComponent<RadarTerrainObstacle>();
                var player=One<JetAssembly>(scene);var follow=One<ArcadeCameraFollow>(scene);var session=One<FlightSession>(scene);
                var aReview=One<AlpineFree01AReview>(scene);Object.DestroyImmediate(aReview);
                var cheats=player.GetComponent<MissionCheats>();Need(cheats,"review cheats missing");
                var props=new SerializedObject(cheats);var noClip=props.FindProperty("noClip");Need(noClip!=null,"missing noClip property");
                noClip.boolValue=false;props.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var unionEdges,out var fill,out int count)&&
                    count==1&&unionEdges.Length>0&&fill.Length>0,"invalid Y78 union");
                var exact=rock.CopyExactOutlineForAuthoring(78f);
                Need(exact.Length>0&&exact.Length%2==0,"invalid exact outline");
                var review=session.gameObject.AddComponent<AlpineFree01CReview>();
                review.Configure(player.transform,follow,rock,filter,exact,fill);
                session.gameObject.name="ALPINE_FREE01C / flight session";
                EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"cannot save C scene");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);VerifySaved();saved=true;
                Debug.Log($"ALPINE_FREE01C installed: one mesh, {exact.Length/2} exact outline segments, {fill.Length/3} baked radar triangles. F1-F6, N, Q, R; collision and Dotted on.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied&&File.Exists(Study))AssetDatabase.DeleteAsset(Study);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
        [MenuItem(Menu+"Open saved study")]
        public static void Open(){Clean();Need(File.Exists(Study),"install first");EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);}
        [MenuItem(Menu+"Verify saved study")]
        public static void VerifySaved()
        {
            var scene=Clean();Need(scene.path==Study,"wrong scene");
            var rock=One<RadarTerrainObstacle>(scene);var filter=rock.GetComponent<MeshFilter>();var mesh=filter.sharedMesh;
            Need(rock.enabled&&rock.gameObject.activeInHierarchy&&mesh&&AssetDatabase.GetAssetPath(mesh)==MeshPath&&
                mesh.vertexCount==Triangles*3&&mesh.subMeshCount==3&&Enumerable.Range(0,3).Sum(i=>(long)mesh.GetIndexCount(i))==Triangles*3L&&
                !rock.GetComponentsInChildren<Collider>(true).Any(),"invalid isolated mesh or obstacle");
            Need(One<AlpineFree01CReview>(scene).HasSavedSection(rock,filter)&&One<ArcadeCameraFollow>(scene)&&One<FlightSession>(scene),"invalid saved review bindings");
        }
    }
}
