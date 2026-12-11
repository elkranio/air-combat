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
    // ART03: inward-only macro mass study on the saved ART02 shell.
    public static partial class Mission01MountainLayoutAuthoring
    {
        const string MassScene = Base + "Scenes/Sandboxes/M01MountainMassSandbox.unity";
        const string MassArt = Base + "Art/Environment/M01MountainMassPreview";
        const string MassAsset = MassArt + "/Ridge_02_Mass.asset";

        static float MassSpineX(float z)
        {
            int i=Breaks[1],last=Breaks[2];
            while(i<last-1 && z>Stations[i+1].y)i++;
            return Mathf.LerpUnclamped(Stations[i].x,Stations[i+1].x,
                (z-Stations[i].y)/(Stations[i+1].y-Stations[i].y));
        }
        static float MassBump(float z,float center,float radius)
        {
            float t=(z-center)/radius;
            if(Mathf.Abs(t)>=1f)return 0f;
            float q=1f-t*t;return q*q;
        }
        static Vector3 MassWarp(Vector3 p)
        {
            // Three compact lobes, separated by the original narrow necks.
            // Z and Y stay fixed, with no displacement on the outside flank
            // at flight height. Upper crests can drift toward the valley.
            float width=85f*MassBump(p.z,-755f,67f)+125f*MassBump(p.z,-625f,85f)
                +92f*MassBump(p.z,-480f,64f);
            float side=p.x-MassSpineX(p.z);
            float crest=ContextSmooth((p.y-ContextPlane)/40f);
            float weight=ContextSmooth((side+32f*crest)/(105f+32f*crest));
            p.x+=width*weight;return p;
        }
        static Mesh MakeMassMesh(Mesh source)
        {
            Need(source&&source.isReadable&&source.subMeshCount==5&&source.vertexCount>2304,"ART03: invalid ART02 source mesh.");
            var v=source.vertices;var original=(Vector3[])v.Clone();var n=source.normals;
            Need(n.Length==v.Length,"ART03: missing source normals.");
            float maxShift=0;int shifted=0;
            for(int i=0;i<v.Length;i++)
            {
                v[i]=MassWarp(v[i]);float d=v[i].x-original[i].x;
                Need(d>=0f&&d<=126f&&v[i].y==original[i].y&&v[i].z==original[i].z,"ART03: warp escaped inward-only contract.");
                maxShift=Mathf.Max(maxShift,d);if(d>.1f)shifted++;
            }
            // Exact shared rims must not move, including buried cap vertices.
            // A joint plane is unchanged because the compact field ends before it.
            int fixedRim=0;
            foreach(var p in original)
            {
                if(ContextJointDistance(p)>.005f)continue;
                Need(MassWarp(p).Equals(p),"ART03: shared joint vertex moved.");fixedRim++;
            }
            Need(fixedRim>=16&&maxShift>80f,"ART03: expected intact rims and meaningful expansion.");
            var mesh=UnityEngine.Object.Instantiate(source);mesh.name="M01RIDGE_ART03 / Ridge 02 macro mass";
            mesh.vertices=v;
            for(int s=0;s<5;s++)
            {
                var t=source.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    int a=t[i],b=t[i+1],c=t[i+2];
                    if(v[a].Equals(original[a])&&v[b].Equals(original[b])&&v[c].Equals(original[c]))continue;
                    var face=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                    Need(face.sqrMagnitude>1e-10f,"ART03: collapsed face.");
                    n[a]=n[b]=n[c]=face.normalized;
                }
            }
            mesh.normals=n;mesh.RecalculateBounds();
            Debug.Log($"M01RIDGE_ART03: {shifted} shifted flat vertices, maximum inward shift {maxShift:F1}u, {fixedRim} fixed joint vertices; source topology/materials retained.");
            return mesh;
        }
        // Evaluate the actual triangle cross sections, not renderer bounds.
        static List<(Vector2 a,Vector2 b)> MassSlice(Mesh mesh,float h)
        {
            var v=mesh.vertices;var t=mesh.triangles;var result=new List<(Vector2,Vector2)>();
            for(int i=0;i<t.Length;i+=3)
            {
                Vector2 a=default,b=default;int count=0;
                for(int j=0;j<3;j++)
                {
                    var p=v[t[i+j]];var q=v[t[i+(j+1)%3]];
                    if((p.y>h)==(q.y>h))continue;
                    if(p.y>q.y){var temp=p;p=q;q=temp;}
                    var hit=Vector3.LerpUnclamped(p,q,(h-p.y)/(q.y-p.y));
                    if(count++==0)a=new Vector2(hit.x,hit.z);else b=new Vector2(hit.x,hit.z);
                }
                if(count==2&&(a-b).sqrMagnitude>1e-10f)result.Add((a,b));
            }
            return result;
        }
        static void MassCrossings(List<(Vector2 a,Vector2 b)> segments,float z,List<float> x)
        {
            x.Clear();foreach(var s in segments)
            {
                if((s.a.y>z)==(s.b.y>z))continue;
                x.Add(Mathf.LerpUnclamped(s.a.x,s.b.x,(z-s.a.y)/(s.b.y-s.a.y)));
            }
            x.Sort();
        }
        static void ValidateMassSlices(Mesh before,Mesh after)
        {
            var a=new List<float>();var b=new List<float>();float maxInner=0;int checkedLines=0;
            // Sample at non-grid Z values to avoid exact horizontal edges.
            // Outside flight boundary and number of filled intervals must stay.
            // This is a sampled check, not a proof of absence of all intersections.
            foreach(float h in new[]{12f,35f,ContextPlane,100f,130f,150f})
            {
                var old=MassSlice(before,h);var next=MassSlice(after,h);
                for(float z=before.bounds.min.z+.37f;z<before.bounds.max.z;z+=.5f)
                {
                    MassCrossings(old,z,a);MassCrossings(next,z,b);
                    Need(a.Count==b.Count&&a.Count%2==0,$"ART03: section interval count changed at Y{h:F3}, Z{z:F2}.");
                    if(a.Count==0)continue;
                    if(h==ContextPlane)
                    {
                        Need(Mathf.Abs(a[0]-b[0])<.03f,$"ART03: outside flight edge shifted at Z{z:F2}.");
                        // The exterior-connected interval must retain its old coverage.
                        // Small separate interior islands can translate with the mass.
                        Need(b[1]>=a[1]-.03f&&b[b.Count-1]>=a[a.Count-1]-.03f,
                            "ART03: main flight interval lost coverage or inside edge contracted.");
                        maxInner=Mathf.Max(maxInner,b[b.Count-1]-a[a.Count-1]);checkedLines++;
                    }
                }
            }
            Need(maxInner>55f&&checkedLines>500,"ART03: inadequate flight section expansion/check coverage.");
            Debug.Log($"M01RIDGE_ART03: {checkedLines} occupied Y78 scanlines retain outside edge and main interval; max inward section growth {maxInner:F1}u.");
        }

        [MenuItem("Air Combat/Authoring/Missions/M01RIDGE_ART03 - Macro mass")]
        public static void InstallRidge02Mass()
        {
            var initial=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"ART03: exit Play Mode and finish imports.");
            Need(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"ART03: open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(MassScene)){EditorSceneManager.OpenScene(MassScene,OpenSceneMode.Single);return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(ContextScene),"ART03: install ART02 first.");
            Need(!File.Exists(MassScene)&&!File.Exists(MassScene+".meta")&&!Directory.Exists(MassArt)&&!File.Exists(MassArt+".meta"),"ART03: partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;string mapPath=null;Mesh transient=null;
            try
            {
                Need(AssetDatabase.CopyAsset(ContextScene,MassScene),"ART03: scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(MassScene,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var parent=roots.Single(r=>r.name=="M01RIDGE_LAYOUT01 / Blockout only");
                Need(parent.transform.childCount==10,"ART03: expected ten ridge pieces.");
                var ridge=parent.transform.Cast<Transform>().Single(t=>t.name==Ridge02Name);
                var mf=ridge.GetComponent<MeshFilter>();
                Need(ridge.gameObject.activeInHierarchy&&ridge.position==Vector3.zero&&ridge.rotation==Quaternion.identity&&ridge.lossyScale==Vector3.one&&mf&&ridge.GetComponent<RadarTerrainObstacle>(),"ART03: unexpected ridge binding or transform.");
                var source=mf.sharedMesh;
                Need(AssetDatabase.GetAssetPath(source)==ContextArt+"/Ridge_02_Context.asset","ART03: wrong source mesh.");
                var launch=roots.SelectMany(r=>r.GetComponentsInChildren<Mission01LaunchSequence>(true)).Single();
                var view=roots.SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single();
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out _,out var oldFill,out int oldCount),"ART03: original union failed.");
                transient=MakeMassMesh(source);ValidateMassSlices(source,transient);mf.sharedMesh=transient;
                new Wall02MeshSculpt(mf,ridge).Validate("ART03 macro mass exterior");
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out _,out var newFill,out int newCount)&&newCount==oldCount&&ContextArea(newFill)>ContextArea(oldFill),"ART03: invalid or unexpanded union.");
                ValidateBarrier(scene,launch.OperationBounds);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainMassPreview")),"ART03: folder creation failed.");folder=true;
                AssetDatabase.CreateAsset(transient,MassAsset);transient=null;EditorUtility.SetDirty(mf);
                string guid=AssetDatabase.AssetPathToGUID(MassScene);
                string path=Base+"Generated/MissionMaps/"+scene.name+"_"+guid.Substring(0,8)+".asset";
                Need(!File.Exists(path)&&!File.Exists(path+".meta"),"ART03: map path occupied.");mapPath=path;
                MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.HasBakedTerrainSection,"ART03: invalid isolated map.");
                EditorUtility.SetDirty(view);EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene),"ART03: cannot save mass preview.");saved=true;
                Selection.activeGameObject=ridge.gameObject;
                Debug.Log("M01RIDGE_ART03: B saved; compare A=M01MountainContextSandbox. Ridge 02 only, all other meshes and production scene unchanged.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(transient)UnityEngine.Object.DestroyImmediate(transient);
                    if(copied)AssetDatabase.DeleteAsset(MassScene);
                    if(folder)AssetDatabase.DeleteAsset(MassArt);
                    if(mapPath!=null)AssetDatabase.DeleteAsset(mapPath);
                }
                throw;
            }
        }
    }
}
