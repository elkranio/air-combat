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
    // ART01: one real, derived alpine shell in the approved layout preview.
    public static partial class Mission01MountainLayoutAuthoring
    {
        const string Ridge02Asset = Art + "/Ridge_02_Art01.asset";
        const string Ridge02Name = "Ridge 02 / ART01 alpine";
        const float ArtCutX = 155f;
        const float ArtInset = .13f;
        struct ArtFace
        {
            public Vector3 a,b,c;
            public int slot;
            public ArtFace(Vector3 a,Vector3 b,Vector3 c,int slot)
            { this.a=a;this.b=b;this.c=c;this.slot=slot; }
        }
        static Vector3Int ArtKey(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x*1000f),Mathf.RoundToInt(p.y*1000f),Mathf.RoundToInt(p.z*1000f));
        static List<Vector3> ArtClip(List<Vector3> poly,float x,bool keepGreater)
        {
            var result=new List<Vector3>();
            if(poly.Count==0)return result;
            var a=poly[poly.Count-1];bool aIn=keepGreater?a.x>=x:a.x<=x;
            foreach(var b in poly)
            {
                bool bIn=keepGreater?b.x>=x:b.x<=x;
                if(aIn!=bIn)
                {
                    // Canonical endpoint order on every source edge, including
                    // flat-shaded duplicates and material boundaries.
                    var lo=a.x<b.x?a:b;var hi=a.x<b.x?b:a;
                    var q=Vector3.LerpUnclamped(lo,hi,(x-lo.x)/(hi.x-lo.x));q.x=x;result.Add(q);
                }
                if(bIn)result.Add(b);
                a=b;aIn=bIn;
            }
            return result;
        }
        static float ArtAngle(float y,float z)
        { return Mathf.Repeat(Mathf.Atan2(y-20f,z)+Mathf.PI*2f,Mathf.PI*2f); }
        static Mesh MakeRidge02Art(Mesh source,Vector3[][] rings)
        {
            Need(source&&source.isReadable&&source.subMeshCount==5&&source.vertexCount>2304,"ART01 needs the saved POLISH04 derived mesh.");
            int first=Breaks[1],last=Breaks[2];
            var cumulative=new float[last-first+1];
            for(int i=1;i<cumulative.Length;i++)cumulative[i]=cumulative[i-1]+Vector2.Distance(P(first+i-1),P(first+i));
            float length=cumulative[cumulative.Length-1];
            // Same station frame as the blockout. Map only the interior; the
            // two actual proxy rim rings will be retained bit-for-bit.
            (Vector2 center,Vector2 normal,float width) Frame(float u)
            {
                float d=Mathf.Clamp01(u)*length;int j=0;
                while(j<cumulative.Length-2&&d>cumulative[j+1])j++;
                float t=(d-cumulative[j])/(cumulative[j+1]-cumulative[j]);
                int i=first+j;
                Vector2 N(int k) { var a=rings[k][7]-rings[k][0];return new Vector2(a.x,a.z).normalized; }
                return (Vector2.Lerp(P(i),P(i+1),t),Vector2.Lerp(N(i),N(i+1),t).normalized,Mathf.Lerp(Stations[i].z,Stations[i+1].z,t));
            }
            Vector3 Warp(Vector3 p)
            {
                float u=Mathf.Lerp(ArtInset,1f-ArtInset,(p.x+ArtCutX)/(2f*ArtCutX));var f=Frame(u);
                Vector2 q=f.center+f.normal*(p.z*f.width/144f);
                return new Vector3(q.x,p.y,q.y);
            }
            var triangles=new List<ArtFace>();
            void Emit(Vector3 a,Vector3 b,Vector3 c,int slot)
            { Need(Vector3.Cross(b-a,c-a).sqrMagnitude>1e-10f,"ART01 collapsed face.");triangles.Add(new ArtFace(a,b,c,slot)); }
            var cutEnds=new[]{new Dictionary<Vector3Int,Vector3>(),new Dictionary<Vector3Int,Vector3>()};
            var src=source.vertices;
            for(int s=0;s<5;s++)
            {
                var t=source.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    var poly=ArtClip(new List<Vector3>{src[t[i]],src[t[i+1]],src[t[i+2]]},-ArtCutX,true);
                    poly=ArtClip(poly,ArtCutX,false);
                    if(poly.Count<3)continue;
                    foreach(var p in poly)
                    {
                        int end=p.x==-ArtCutX?0:p.x==ArtCutX?1:-1;
                        if(end>=0)cutEnds[end][ArtKey(p)]=p;
                    }
                    for(int j=1;j+1<poly.Count;j++)Emit(Warp(poly[0]),Warp(poly[j]),Warp(poly[j+1]),s);
                }
            }
            int coreFaces=triangles.Count;
            // Radially ordered single loops; the closed topology validator
            // below rejects any source whose actual boundary is not this loop.
            Vector3[] CoreRing(int end)=>cutEnds[end].Values.OrderBy(p=>ArtAngle(p.y,p.z)).Select(Warp).ToArray();
            Vector3[] ProxyRing(int station)
            {
                var n=rings[station][7]-rings[station][0];n.y=0;n.Normalize();
                var c=new Vector3(P(station).x,0,P(station).y);
                return rings[station].OrderBy(p=>ArtAngle(p.y,Vector3.Dot(p-c,n))).ToArray();
            }
            float[] Angles(Vector3[] ring,float u)
            {
                var f=Frame(u);var a=ring.Select(p=>ArtAngle(p.y,Vector2.Dot(new Vector2(p.x,p.z)-f.center,f.normal))).ToArray();
                for(int i=1;i<a.Length;i++)Need(a[i]>=a[i-1]-1e-5f,"ART01 unordered section.");
                return a;
            }
            // Merge angular breakpoints into a single annular strip. No
            // duplicated coplanar side geometry, no hidden gameplay proxy.
            void Join(Vector3[] a,float ua,Vector3[] b,float ub)
            {
                var aa=Angles(a,ua);var bb=Angles(b,ub);int i=0,j=0;
                // Both loops start at their first positive angle. Begin at
                // their preceding (last) vertex so no angular wedge is lost.
                while(i<a.Length||j<b.Length)
                {
                    var pa=a[(i+a.Length-1)%a.Length];var pb=b[(j+b.Length-1)%b.Length];
                    bool advanceA=j==b.Length||(i<a.Length&&aa[i]<=bb[j]);
                    Vector3 c=advanceA?a[i++]:b[j++];
                    float y=(pa.y+pb.y+c.y)/3f;
                    int slot=y>=129f?3:y>=55f?2:0;
                    Emit(pa,pb,c,slot);
                }
            }
            var start=ProxyRing(first);var finish=ProxyRing(last);
            var left=CoreRing(0);var right=CoreRing(1);
            Need(left.Length>=12&&right.Length>=12&&coreFaces>250,"ART01 unexpected source cut topology.");
            Join(start,0f,left,ArtInset);Join(right,1f-ArtInset,finish,1f);
            // End caps use the exact original proxy cross-section and center.
            // Ascending angle in Y/Z has outward normal along -spine.
            void Cap(Vector3[] r,int station,bool atStart)
            {
                var c=(rings[station][0]+rings[station][7])*.5f+Vector3.up*35f;
                for(int i=0;i<r.Length;i++)
                { var a=r[i];var b=r[(i+1)%r.Length];if(atStart)Emit(c,a,b,2);else Emit(c,b,a,2); }
            }
            Cap(start,first,true);Cap(finish,last,false);
            var verts=new List<Vector3>();var normals=new List<Vector3>();var subs=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            foreach(var t in triangles)
            {
                int i=verts.Count;var n=Vector3.Cross(t.b-t.a,t.c-t.a).normalized;
                verts.AddRange(new[]{t.a,t.b,t.c});normals.AddRange(new[]{n,n,n});subs[t.slot].AddRange(new[]{i,i+1,i+2});
            }
            var mesh=new Mesh{name="M01RIDGE_ART01 / Ridge 02"};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=5;
            for(int s=0;s<5;s++)mesh.SetTriangles(subs[s],s,false);mesh.RecalculateBounds();
            Debug.Log($"M01RIDGE_ART01: {coreFaces} actual POLISH04 core faces plus {triangles.Count-coreFaces} seam/cap faces; length {length:F0}u.");
            return mesh;
        }
        [MenuItem("Air Combat/Authoring/Missions/M01RIDGE_ART01 - Ridge 02 alpine")]
        public static void InstallRidge02Art()
        {
            var initial=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"ART01: exit Play Mode and finish imports.");
            Need(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"ART01: open one clean saved scene.");
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Preview),"ART01: install layout preview first.");
            var scene=initial.path==Preview?initial:EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);
            var parent=scene.GetRootGameObjects().Single(r=>r.name=="M01RIDGE_LAYOUT01 / Blockout only");
            var existing=parent.transform.Cast<Transform>().SingleOrDefault(t=>t.name==Ridge02Name);
            if(existing)
            {
                Need(AssetDatabase.GetAssetPath(existing.GetComponent<MeshFilter>().sharedMesh)==Ridge02Asset,"ART01: existing ridge has unexpected asset.");
                Selection.activeGameObject=existing.gameObject;return;
            }
            Need(!File.Exists(Ridge02Asset)&&!File.Exists(Ridge02Asset+".meta"),"ART01: partial output exists; inspect first.");
            Need(parent.transform.childCount==10,"ART01: expected ten layout pieces.");
            // Transform.Find interprets slash characters as hierarchy separators.
            var ridge=parent.transform.Cast<Transform>().SingleOrDefault(t=>t.name=="Ridge 02 / layout proxy");
            Need(ridge,"ART01: exact Ridge 02 proxy child not found.");
            Need(ridge.gameObject.activeInHierarchy,"ART01: proxy is inactive.");
            Need(ridge.position==Vector3.zero&&ridge.rotation==Quaternion.identity&&ridge.lossyScale==Vector3.one,
                $"ART01: unexpected proxy transform: position {ridge.position}, rotation {ridge.rotation}, scale {ridge.lossyScale}.");
            var mf=ridge.GetComponent<MeshFilter>();var mr=ridge.GetComponent<MeshRenderer>();
            Need(mf&&mr&&ridge.GetComponent<RadarTerrainObstacle>()&&AssetDatabase.GetAssetPath(mf.sharedMesh)==Art+"/Ridge_02.asset","ART01: unexpected old proxy.");
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Palette+"/Ridge_Grammar.asset");
            var roots=scene.GetRootGameObjects();var launch=roots.SelectMany(r=>r.GetComponentsInChildren<Mission01LaunchSequence>(true)).Single();
            var view=roots.SelectMany(r=>r.GetComponentsInChildren<TacticalMapView>(true)).Single();
            string mapPath=AssetDatabase.GetAssetPath(view.GeographyData);
            string guid=AssetDatabase.AssetPathToGUID(Preview);
            Need(mapPath==Base+"Generated/MissionMaps/"+scene.name+"_"+guid.Substring(0,8)+".asset"&&File.Exists(mapPath),"ART01: expected isolated map asset.");
            byte[] oldMap=File.ReadAllBytes(mapPath);bool mapTouched=false,created=false,saved=false;Mesh mesh=null;
            try
            {
                mesh=MakeRidge02Art(source,Sections());mf.sharedMesh=mesh;
                new Wall02MeshSculpt(mf,ridge).Validate("ART01 closed alpine exterior");
                ValidateBarrier(scene,launch.OperationBounds);
                AssetDatabase.CreateAsset(mesh,Ridge02Asset);created=true;
                ridge.name=Ridge02Name;EditorUtility.SetDirty(mf);
                mapTouched=true;MissionAutoMap.Refresh(view,true);
                Need(view.GeographyData&&view.GeographyData.SourceSceneGuid==guid&&view.GeographyData.HasBakedTerrainSection,"ART01: invalid map binding.");
                EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene),"ART01: cannot save preview.");saved=true;
                Selection.activeGameObject=ridge.gameObject;
                Debug.Log("M01RIDGE_ART01: Ridge 02 replaced; all other layout pieces unchanged. Barrier and isolated map validated. Review the real joins and terrain seating in flight.");
            }
            catch
            {
                if(!saved)
                {
                    EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);
                    if(mapTouched){File.WriteAllBytes(mapPath,oldMap);AssetDatabase.ImportAsset(mapPath,ImportAssetOptions.ForceUpdate);}
                    if(created)AssetDatabase.DeleteAsset(Ridge02Asset);else if(mesh)UnityEngine.Object.DestroyImmediate(mesh);
                }
                throw;
            }
        }
    }
}
