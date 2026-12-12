#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Sandbox-only GUI projection, deliberately not a mesh, collider, radar marker or saved object.
    public sealed class M01ChunkBoundsReview : MonoBehaviour
    {
        const string Sandbox="Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const float Height=78f,Margin=70f;
        Camera view;string chunk;Vector3[] ends;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoShow()
        {
            var s=SceneManager.GetActiveScene();if(s.path!=Sandbox)return;
            var root=s.GetRootGameObjects().SingleOrDefault(r=>r.name=="M01 / RIDGE_LAYOUT_CORRECT02");
            // Do not add diagnostic end bars to the art-first blind flight test.
            // Toggle Layout_06 explicitly via M01RidgeRework07Authoring.ToggleBounds().
            var trial=root?root.transform.Find("Layout_06"):null;
            var trialMesh=trial?trial.GetComponent<MeshFilter>():null;
            if(trialMesh&&trialMesh.sharedMesh&&trialMesh.sharedMesh.name=="Layout_06_ArtFirst")return;
            var longRidge=root?root.transform.Find("Layout_05"):null;
            var longMesh=longRidge?longRidge.GetComponent<MeshFilter>():null;
            if(longMesh&&longMesh.sharedMesh&&(longMesh.sharedMesh.name=="Layout_05_LongRidge"||longMesh.sharedMesh.name=="Layout_05_FlightReadability"||longMesh.sharedMesh.name=="Layout_05_CoherentFlank")){Show("Layout_05");return;}
            var western=root?root.transform.Find("Layout_04"):null;
            var westernMesh=western?western.GetComponent<MeshFilter>():null;
            if(westernMesh&&westernMesh.sharedMesh&&(westernMesh.sharedMesh.name=="Layout_04_WesternRidge"||westernMesh.sharedMesh.name=="Layout_04_BrokenMassif"||westernMesh.sharedMesh.name=="Layout_04_AngularRidge"||westernMesh.sharedMesh.name=="Layout_04_CrestPolish")){Show("Layout_04");return;}
            var bend=root?root.transform.Find("Layout_02G3"):null;
            var bendMesh=bend?bend.GetComponent<MeshFilter>():null;
            if(bendMesh&&bendMesh.sharedMesh&&bendMesh.sharedMesh.name=="Layout_02G3_BendPolish"){Show("Layout_02G3");return;}
            var next=root?root.transform.Find("Layout_07"):null;
            var nextMesh=next?next.GetComponent<MeshFilter>():null;
            if(nextMesh&&nextMesh.sharedMesh&&nextMesh.sharedMesh.name=="Layout_07_DiagonalCrest"){Show("Layout_07");return;}
            var target=root?root.transform.Find("Layout_08"):null;var mesh=target?target.GetComponent<MeshFilter>():null;
            if(mesh&&mesh.sharedMesh&&mesh.sharedMesh.name=="Layout_08_FlightPolish")Show("Layout_08");
        }
        static Camera ReviewCamera()
        {
            var s=SceneManager.GetActiveScene();
            if(!Application.isPlaying||s.path!=Sandbox)throw new InvalidOperationException("Chunk markers require mountain sandbox Play Mode.");
            return s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ArcadeCameraFollow>()).Single().GetComponent<Camera>();
        }
        public static void Show(string name)
        {
            var cam=ReviewCamera();var scene=cam.gameObject.scene;
            var rock=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>()).Single(r=>r.enabled&&r.name==name);
            rock.Slice(Height);var points=rock.Edges.ToArray();
            if(points.Length<2)throw new InvalidOperationException("No Y78 section for "+name);
            float south=points.Min(p=>p.y),north=points.Max(p=>p.y);
            var limits=new Vector3[4];
            for(int i=0;i<2;i++)
            {
                float z=i==0?north:south;var local=points.Where(p=>Mathf.Abs(p.y-z)<=55f).ToArray();
                limits[2*i]=new Vector3(local.Min(p=>p.x)-Margin,Height,z);
                limits[2*i+1]=new Vector3(local.Max(p=>p.x)+Margin,Height,z);
            }
            var overlay=cam.GetComponent<M01ChunkBoundsReview>();if(!overlay)overlay=cam.gameObject.AddComponent<M01ChunkBoundsReview>();
            overlay.view=cam;overlay.chunk=name;overlay.ends=limits;overlay.enabled=true;
            Debug.Log(name+" review bounds ON; Y78 north "+north+", south "+south);
        }
        public static void Toggle(string name)
        {
            var cam=ReviewCamera();var overlay=cam.GetComponent<M01ChunkBoundsReview>();
            if(overlay&&overlay.enabled&&overlay.chunk==name){overlay.enabled=false;Debug.Log(name+" review bounds OFF");}
            else Show(name);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!view||ends==null)return;
            var oldColor=GUI.color;var matrix=GUI.matrix;
            try
            {
                for(int i=0;i<2;i++)
                {
                    var a=view.WorldToScreenPoint(ends[2*i]);var b=view.WorldToScreenPoint(ends[2*i+1]);
                    if(a.z<=0||b.z<=0||Mathf.Max(a.x,b.x)<0||Mathf.Min(a.x,b.x)>Screen.width||Mathf.Max(a.y,b.y)<0||Mathf.Min(a.y,b.y)>Screen.height)continue;
                    Vector2 p=new Vector2(a.x,Screen.height-a.y),q=new Vector2(b.x,Screen.height-b.y),d=q-p;
                    GUI.color=i==0?new Color(.25f,1f,1f,.95f):new Color(1f,.65f,.2f,.95f);
                    GUI.matrix=matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,p);
                    GUI.DrawTexture(new Rect(p.x,p.y-1f,d.magnitude,2f),Texture2D.whiteTexture);GUI.matrix=matrix;
                    var label=Vector2.Lerp(p,q,.5f);GUI.Label(new Rect(Mathf.Clamp(label.x-75f,4f,Mathf.Max(4f,Screen.width-150f)),label.y-21f,150f,21f),chunk+(i==0?" NORTH":" SOUTH"));
                }
            }
            finally{GUI.matrix=matrix;GUI.color=oldColor;}
        }
    }
}
#endif
