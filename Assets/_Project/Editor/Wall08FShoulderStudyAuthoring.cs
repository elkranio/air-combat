using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art-only A/B/C study. Keep the 08E obstacle, its cached source mesh and
    // radar snapshot intact. Each alternative is a separately baked, closed
    // render mesh outside the obstacle hierarchy, with no physics components.
    public static class Wall08FShoulderStudyAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall08EStepCollapseSandbox.unity";
        const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall08FShoulderStudySandbox.unity";
        const string EditorPath = "Assets/_Project/Editor/";
        const string Parent = "Assets/_Project/Art/Environment";
        const string Folder = "Wall08FShoulderStudy";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The source exporter emits one unique vertex triplet for every text
        // face in order, then partitions indices by deduplicated material.
        // Recover the exact source tag -> material mapping and reject mismatches.
        static Material[] ReadSourceTags(MeshFilter body,MeshRenderer renderer)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(EditorPath+"Wall08EStepCollapseGeometry.txt");
            if(!asset)throw new InvalidOperationException("WALL08F: missing accepted 08E text data.");
            var t=asset.text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);int at=0;
            if(t[at++]!="WALL08E")throw new InvalidOperationException("WALL08F: unexpected 08E header.");
            int nv=I(t[at++]),nf=I(t[at++]);
            var mesh=body.sharedMesh;var v=mesh.vertices;var mats=renderer.sharedMaterials;
            if(nv!=1263||nf!=2522||t.Length!=3+nv*3+nf*7||v.Length!=nf*3||mesh.subMeshCount!=mats.Length||mats.Any(m=>!m))
                throw new InvalidOperationException("WALL08F: unexpected 08E source layout.");
            var points=new Vector3[nv];for(int i=0;i<nv;i++)points[i]=new Vector3(F(t[at++]),F(t[at++]),F(t[at++]));
            var byFace=new Material[nf];
            for(int s=0;s<mats.Length;s++)
            {
                var idx=mesh.GetTriangles(s);
                for(int j=0;j<idx.Length;j+=3)
                {
                    int face=idx[j]/3;
                    if(face>=nf||idx[j]!=face*3||idx[j+1]!=face*3+1||idx[j+2]!=face*3+2||byFace[face])
                        throw new InvalidOperationException("WALL08F: source triangle order changed.");
                    byFace[face]=mats[s];
                }
            }
            var tags=new Material[26];
            for(int i=0;i<nf;i++)
            {
                for(int j=0;j<3;j++)
                    if((v[3*i+j]-points[I(t[at++])]).sqrMagnitude>1e-8f)
                        throw new InvalidOperationException("WALL08F: source geometry differs from accepted 08E at face "+i);
                int tag=I(t[at++]);at+=3;
                if(tag<0||tag>=tags.Length||!byFace[i]||(tags[tag]&&tags[tag]!=byFace[i]))
                    throw new InvalidOperationException("WALL08F: inconsistent source material tag.");
                tags[tag]=byFace[i];
            }
            return tags;
        }
        static float F(string s)=>float.Parse(s,NumberStyles.Float,Inv);
        static int I(string s)=>int.Parse(s,NumberStyles.Integer,Inv);
        static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y)&&!float.IsInfinity(v.z);
        static Mesh Build(string mode,Material[] tags,out Material[] materials)
        {
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>(EditorPath+"Wall08FShoulder"+mode+"Geometry.txt");
            if(!data)throw new InvalidOperationException("WALL08F: missing baked exterior data.");
            var tokens=data.text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);int at=0;
            if(tokens[at++]!="WALL08F"+mode)throw new InvalidOperationException("WALL08F: unexpected data header.");
            int nv=I(tokens[at++]),nf=I(tokens[at++]);
            if(nv!=1259||nf!=2514||tokens.Length!=3+nv*3+nf*7)throw new InvalidOperationException("WALL08F: invalid data size.");
            var points=new Vector3[nv];var weld=new HashSet<Vector3Int>();
            for(int i=0;i<nv;i++)
            {
                var p=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(!Finite(p)||!weld.Add(new Vector3Int(Mathf.RoundToInt(p.x/.001f),Mathf.RoundToInt(p.y/.001f),Mathf.RoundToInt(p.z/.001f))))
                    throw new InvalidOperationException("WALL08F: invalid or duplicate welded vertex "+i);
                points[i]=p;
            }
            var verts=new List<Vector3>(nf*3);var normals=new List<Vector3>(nf*3);
            var mats=new List<Material>();var indices=new List<List<int>>();
            var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;var used=new HashSet<int>();
            var neighbors=Enumerable.Range(0,nv).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<nf;i++)
            {
                int a=I(tokens[at++]),b=I(tokens[at++]),c=I(tokens[at++]),tag=I(tokens[at++]);
                var normal=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(a<0||b<0||c<0||a>=nv||b>=nv||c>=nv||a==b||b==c||a==c||tag<0||tag>=tags.Length||!tags[tag])
                    throw new InvalidOperationException("WALL08F: invalid face "+i);
                var p=points[a];var q=points[b];var r=points[c];var cross=Vector3.Cross(q-p,r-p);
                if(cross.sqrMagnitude<=1e-10f||!Finite(normal)||Mathf.Abs(normal.sqrMagnitude-1f)>.002f||Vector3.Dot(normal,cross.normalized)<.94f||
                    (Mathf.Min(p.y,Mathf.Min(q.y,r.y))>78.49f&&cross.normalized.y<-.00001f))
                    throw new InvalidOperationException("WALL08F: bad face geometry/normal "+i);
                volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int[] ids={a,b,c};
                for(int j=0;j<3;j++)
                {
                    int u=ids[j],v=ids[(j+1)%3];var key=u<v?(u,v):(v,u);edges.TryGetValue(key,out var e);
                    edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));used.Add(u);neighbors[u].Add(v);neighbors[v].Add(u);
                }
                int slot=mats.IndexOf(tags[tag]);if(slot<0){slot=mats.Count;mats.Add(tags[tag]);indices.Add(new List<int>());}
                foreach(int j in ids){indices[slot].Add(verts.Count);verts.Add(points[j]);normals.Add(normal.normalized);}
            }
            var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(0);seen.Add(0);
            while(queue.Count>0)foreach(int j in neighbors[queue.Dequeue()])if(seen.Add(j))queue.Enqueue(j);
            if(used.Count!=nv||seen.Count!=nv||volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0)||nv-edges.Count+nf!=2)
                throw new InvalidOperationException("WALL08F: exterior is not a single closed oriented genus-zero solid.");
            var mesh=new Mesh{name="WALL08F_Shoulder_"+mode};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateBounds();materials=mats.ToArray();return mesh;
        }

        static void EnableReviewOptions(Scene scene)
        {
            var session=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FlightSession>(true)).Single();
            var playerProperty=new SerializedObject(session).FindProperty("player");
            var jet=playerProperty?.objectReferenceValue as JetAssembly;
            if(!jet||jet.gameObject.scene!=scene||!jet.gameObject.activeInHierarchy||
                !jet.GetComponent<FlightController>()||!jet.GetComponent<Afterburner>()||EditorUtility.IsPersistent(jet))
                throw new InvalidOperationException("WALL08F: expected active scene-local FlightSession player with flight and boost.");
            // MissionCheats is an ordinary runtime MonoBehaviour. In Edit Mode
            // isActiveAndEnabled can be false before its runtime activation.
            // Author the actual enabled flag on the scene instance instead.
            var cheats=jet.GetComponent<MissionCheats>();
            if(!cheats)cheats=jet.gameObject.AddComponent<MissionCheats>();
            if(!cheats||cheats.gameObject.scene!=scene||EditorUtility.IsPersistent(cheats))
                throw new InvalidOperationException("WALL08F: could not resolve scene-local MissionCheats.");
            cheats.enabled=true;
            var so=new SerializedObject(cheats);
            foreach(string n in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
            {
                var p=so.FindProperty(n);if(p==null||p.propertyType!=SerializedPropertyType.Boolean)
                    throw new InvalidOperationException("WALL08F: missing cheat option "+n);
                p.boolValue=true;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if(PrefabUtility.IsPartOfPrefabInstance(cheats))PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
            EditorUtility.SetDirty(cheats);
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL08F - Shoulder study")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||SceneManager.sceneCount!=1||
                !initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL08F: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            string art=Parent+"/"+Folder;
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)||File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(art)||AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL08F: missing 08E or partial output; inspect before retrying.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;Scene scene=default;
            var generated=new List<Mesh>();
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL08F: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var root=roots.Single(r=>r.name=="WALL08E - Step collapse half trial");
                var rocks=roots.SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                if(rocks.Length!=1||!rocks[0].isActiveAndEnabled||!rocks[0].transform.IsChildOf(root.transform)||!root.GetComponent<WallRadarSnapshot>())
                    throw new InvalidOperationException("WALL08F: expected one accepted 08E obstacle and its snapshot.");
                var mf=rocks[0].GetComponentsInChildren<MeshFilter>(true).Single();var mr=mf.GetComponent<MeshRenderer>();
                if(!mf.sharedMesh||mf.sharedMesh.name!="WALL08E_StepCollapse_Exterior"||!mf.sharedMesh.isReadable||!mr||!mr.enabled)
                    throw new InvalidOperationException("WALL08F: missing visible accepted 08E body.");
                for(int i=0;i<16;i++)if(Mathf.Abs(mf.transform.localToWorldMatrix[i]-Matrix4x4.identity[i])>.0001f)
                    throw new InvalidOperationException("WALL08F: source transform differs from offline geometry.");
                var tags=ReadSourceTags(mf,mr);
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL08F: asset folder creation failed.");
                folder=true;
                // Sibling root, not a child of RadarTerrainObstacle. Keep all
                // source mesh/transform/hash references for 08E's baked radar.
                var review=new GameObject("WALL08F - Visual-only shoulder alternatives");
                SceneManager.MoveGameObjectToScene(review,scene);
                var variants=new List<MeshRenderer>();
                foreach(string mode in new[]{"A","B","C"})
                {
                    var mesh=Build(mode,tags,out var mats);generated.Add(mesh);
                    var go=new GameObject("Shoulder "+mode);go.transform.SetParent(review.transform,false);go.layer=mf.gameObject.layer;
                    var alt=go.AddComponent<MeshFilter>();alt.sharedMesh=mesh;
                    var renderer=go.AddComponent<MeshRenderer>();EditorUtility.CopySerialized(mr,renderer);
                    renderer.sharedMaterials=mats;renderer.enabled=false;
                    new Wall02MeshSculpt(alt,review.transform).Validate("WALL08F "+mode+" imported exterior");
                    AssetDatabase.CreateAsset(mesh,art+"/"+mesh.name+".asset");
                    if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL08F: variant save failed "+mode);
                    variants.Add(renderer);
                }
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var session=roots.SelectMany(r=>r.GetComponentsInChildren<FlightSession>(true)).Single();
                var jet=new SerializedObject(session).FindProperty("player").objectReferenceValue as JetAssembly;
                var controller=jet?jet.GetComponent<FlightController>():null;
                if(!controller)throw new InvalidOperationException("WALL08F: missing flight controller.");
                review.AddComponent<Wall08FShoulderReview>().Configure(mr,variants.ToArray(),controller);
                EnableReviewOptions(scene);
                flight.ConfigureReviewName("WALL08F / SHOULDER STUDY");EditorUtility.SetDirty(flight);
                if(rocks[0].GetComponentsInChildren<MeshFilter>(true).Length!=1||mf.sharedMesh.name!="WALL08E_StepCollapse_Exterior"||!mr.enabled)
                    throw new InvalidOperationException("WALL08F: source obstacle unexpectedly changed.");
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL08F: scene save failed.");
                saved=true;Selection.activeGameObject=review;
                Debug.Log("WALL08F: original 08E obstacle/radar unchanged. F6 A, F7 B, F8 C, F9 original, F5 freeze/resume. Scene-only cheats enabled (NoClip requires WALL Review Cheats Fix).",review);
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally {foreach(var mesh in generated)if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);}
        }
    }
}
