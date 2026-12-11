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
    // ART02: reversible local context study, not a promotion to M01.
    public static partial class Mission01MountainLayoutAuthoring
    {
        const string ContextScene = Base + "Scenes/Sandboxes/M01MountainContextSandbox.unity";
        const string ContextArt = Base + "Art/Environment/M01MountainContextPreview";
        const float ContextPlane = FlightY + .001f;

        static float ContextJointDistance(Vector3 p)
        {
            var xz = new Vector2(p.x,p.z);
            float d = float.PositiveInfinity;
            foreach(int i in new[]{Breaks[1],Breaks[2]})
            {
                var tangent=((P(i)-P(i-1)).normalized+(P(i+1)-P(i)).normalized).normalized;
                d=Mathf.Min(d,Mathf.Abs(Vector2.Dot(xz-P(i),tangent)));
            }
            return d;
        }
        static float ContextInside(Vector3 p,int piece)
        {
            var xz=new Vector2(p.x,p.z);float best=float.PositiveInfinity,side=0;
            for(int i=Breaks[piece];i<Breaks[piece+1];i++)
            {
                var a=P(i);var d=P(i+1)-a;
                var q=a+d*Mathf.Clamp01(Vector2.Dot(xz-a,d)/d.sqrMagnitude);
                float dist=(xz-q).sqrMagnitude;
                if(dist>=best)continue;
                best=dist;side=Cross(d.normalized,xz-q); // west positive, valley negative
            }
            return side;
        }
        static float ContextSmooth(float t)
        { t=Mathf.Clamp01(t);return t*t*(3f-2f*t); }
        static Vector3 ContextLower(Vector3 p)
        {
            // Fixed horizontal flight slice; both adjacent shells receive
            // exactly the same field on their common vertical rim.
            if(p.y<=ContextPlane)return p;
            float scale=Mathf.Lerp(.40f,1f,ContextSmooth(ContextJointDistance(p)/140f));
            p.y=ContextPlane+(p.y-ContextPlane)*scale;return p;
        }
        static List<Vector3> ContextClip(Vector3[] tri,bool upper)
        {
            var result=new List<Vector3>(4);
            for(int i=0;i<3;i++)
            {
                var a=tri[i];var b=tri[(i+1)%3];
                if(upper?a.y>=ContextPlane:a.y<=ContextPlane)result.Add(a);
                if((a.y<ContextPlane&&b.y>ContextPlane)||(a.y>ContextPlane&&b.y<ContextPlane))
                {
                    var lo=a.y<b.y?a:b;var hi=a.y<b.y?b:a;
                    var q=Vector3.LerpUnclamped(lo,hi,(ContextPlane-lo.y)/(hi.y-lo.y));q.y=ContextPlane;
                    result.Add(q);
                }
            }
            return result;
        }
        static Mesh MakeContextMesh(Mesh source,int piece)
        {
            Need(source&&source.isReadable&&source.subMeshCount==5,"ART02: invalid source shell.");
            var src=source.vertices;var verts=new List<Vector3>();var normals=new List<Vector3>();
            var sub=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            int changedGrass=0,split=0;float maxLower=0;
            void Emit(Vector3 a,Vector3 b,Vector3 c,int slot)
            {
                var cross=Vector3.Cross(b-a,c-a);Need(cross.sqrMagnitude>1e-10f,"ART02: collapsed context triangle.");
                var n=cross.normalized;int ix=verts.Count;verts.AddRange(new[]{a,b,c});normals.AddRange(new[]{n,n,n});
                sub[slot].AddRange(new[]{ix,ix+1,ix+2});
            }
            void EmitPoly(List<Vector3> poly,int slot)
            {
                for(int i=0;i<poly.Count;i++)
                { var p=poly[i];var q=ContextLower(p);maxLower=Mathf.Max(maxLower,p.y-q.y);poly[i]=q; }
                for(int j=1;j+1<poly.Count;j++)Emit(poly[0],poly[j],poly[j+1],slot);
            }
            for(int s=0;s<5;s++)
            {
                var indices=source.GetTriangles(s);
                for(int i=0;i<indices.Length;i+=3)
                {
                    var tri=new[]{src[indices[i]],src[indices[i+1]],src[indices[i+2]]};
                    var c=(tri[0]+tri[1]+tri[2])/3f;
                    var n=Vector3.Cross(tri[1]-tri[0],tri[2]-tri[0]).normalized;
                    int slot=s;
                    // Valley-facing exposed steep grass, not the low outer
                    // apron. Never recolor snow or add another material.
                    if((s==0||s==1||s==4)&&c.y>36f&&tri.Max(p=>p.y)>54f&&n.y>0f&&n.y<.65f&&
                        ContextInside(c,piece)<-12f&&(piece==1||tri.Any(p=>ContextJointDistance(p)<140f)))
                    { slot=2;changedGrass++; }
                    if(tri.Any(p=>p.y<ContextPlane)&&tri.Any(p=>p.y>ContextPlane))
                    {
                        split++;EmitPoly(ContextClip(tri,false),slot);EmitPoly(ContextClip(tri,true),slot);
                    }
                    else EmitPoly(new List<Vector3>(tri),slot);
                }
            }
            var mesh=new Mesh{name=$"M01RIDGE_ART02 / Ridge {piece+1:00} context"};
            mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=5;
            for(int s=0;s<5;s++)mesh.SetTriangles(sub[s],s,false);mesh.RecalculateBounds();
            Need(maxLower>5f,"ART02: saddle field did not affect ridge.");
            Debug.Log($"M01RIDGE_ART02: ridge {piece+1:00}, {verts.Count/3} faces, {split} split at Y78, {changedGrass} steep grass faces recolored, max crest cut {maxLower:F1}u.");
            return mesh;
        }
        static double ContextArea(Vector2[] fill)
        {
            double sum=0;for(int i=0;i<fill.Length;i+=3)sum+=Math.Abs((double)Cross(fill[i+1]-fill[i],fill[i+2]-fill[i]))*.5;
            return sum;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01RIDGE_ART02 - Local context B")]
        public static void InstallRidge02Context()
        {
            var initial=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"ART02: exit Play Mode and finish imports.");
            Need(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"ART02: open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ContextScene)){EditorSceneManager.OpenScene(ContextScene,OpenSceneMode.Single);return;}
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Preview)&&AssetDatabase.LoadAssetAtPath<Mesh>(Ridge02Asset),"ART02: install/save ART01 first.");
            Need(!File.Exists(ContextScene)&&!File.Exists(ContextScene+".meta")&&!Directory.Exists(ContextArt)&&!File.Exists(ContextArt+".meta"),"ART02: partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;string mapPath=null;
            var transient=new List<Mesh>();
            try
            {
                Need(AssetDatabase.CopyAsset(Preview,ContextScene),"ART02: scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(ContextScene,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var parent=roots.Single(r=>r.name=="M01RIDGE_LAYOUT01 / Blockout only");
                Need(parent.transform.childCount==10,"ART02: expected ten layout pieces.");
                var launch=roots.SelectMany(r=>r.GetComponentsInChildren<Mission01LaunchSequence>(true)).Single();
                var view=roots.SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single();
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out _,out var oldFill,out int oldCount),"ART02: original section failed.");
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MountainContextPreview")),"ART02: folder creation failed.");folder=true;
                for(int i=0;i<3;i++)
                {
                    string name=i==1?Ridge02Name:$"Ridge {i+1:00} / layout proxy";
                    var t=parent.transform.Cast<Transform>().Single(x=>x.name==name);
                    Need(t.gameObject.activeInHierarchy&&t.position==Vector3.zero&&t.rotation==Quaternion.identity&&t.lossyScale==Vector3.one,"ART02: unexpected source transform.");
                    var mf=t.GetComponent<MeshFilter>();
                    string expected=i==1?Ridge02Asset:Art+$"/Ridge_{i+1:00}.asset";
                    Need(mf&&t.GetComponent<RadarTerrainObstacle>()&&AssetDatabase.GetAssetPath(mf.sharedMesh)==expected,"ART02: unexpected source mesh.");
                    var m=MakeContextMesh(mf.sharedMesh,i);transient.Add(m);mf.sharedMesh=m;
                    new Wall02MeshSculpt(mf,t).Validate(name+" context closed exterior");
                    AssetDatabase.CreateAsset(m,ContextArt+$"/Ridge_{i+1:00}_Context.asset");transient.Remove(m);
                    EditorUtility.SetDirty(mf);
                }
                Need(TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out _,out var newFill,out int newCount)&&newCount==oldCount,"ART02: changed obstacle count or invalid section.");
                double oldArea=ContextArea(oldFill),newArea=ContextArea(newFill);
                Need(oldArea>0&&Math.Abs(newArea-oldArea)<=Math.Max(1,oldArea*.0001),$"ART02: Y78 area changed {oldArea:F2} -> {newArea:F2}.");
                ValidateBarrier(scene,launch.OperationBounds);
                string guid=AssetDatabase.AssetPathToGUID(ContextScene);
                string path=Base+"Generated/MissionMaps/"+scene.name+"_"+guid.Substring(0,8)+".asset";
                Need(!File.Exists(path)&&!File.Exists(path+".meta"),"ART02: context map path already exists.");mapPath=path;
                MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.HasBakedTerrainSection,"ART02: invalid separate map binding.");
                EditorUtility.SetDirty(view);EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene),"ART02: cannot save isolated context.");saved=true;
                Debug.Log($"M01RIDGE_ART02: B saved; Y78 area {oldArea:F2} -> {newArea:F2}. A is the unchanged M01MountainLayoutSandbox. No production changes.");
            }
            catch
            {
                if(!saved)
                {
                    if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    foreach(var m in transient)if(m)UnityEngine.Object.DestroyImmediate(m);
                    if(copied)AssetDatabase.DeleteAsset(ContextScene);
                    if(folder)AssetDatabase.DeleteAsset(ContextArt);
                    if(mapPath!=null)AssetDatabase.DeleteAsset(mapPath);
                }
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01RIDGE_ART02 - Open control A")]
        public static void OpenRidge02ContextControl()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&SceneManager.sceneCount==1&&!s.isDirty,"ART02: exit Play Mode, save work first.");
            EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);
        }
    }
}
