#if UNITY_EDITOR
using UnityEngine;

namespace AirCombat
{
    // Created only by an editor command in Play Mode. Never serialized or shipped.
    public sealed class M01FlightContourReview : MonoBehaviour
    {
        Camera view; Vector2[] edges; const float Height=78f;
        public void Initialize(Camera camera,RadarTerrainObstacle rock)
        {
            view=camera;rock.Slice(Height);edges=rock.Edges.ToArray();
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!view||edges==null)return;
            var oldColor=GUI.color;var matrix=GUI.matrix;
            GUI.color=new Color(.2f,1f,.95f,.95f);
            for(int i=0;i+1<edges.Length;i+=2)
            {
                var a=view.WorldToScreenPoint(new Vector3(edges[i].x,Height,edges[i].y));
                var b=view.WorldToScreenPoint(new Vector3(edges[i+1].x,Height,edges[i+1].y));
                if(a.z<=0||b.z<=0)continue;
                if(Mathf.Max(a.x,b.x)<0||Mathf.Min(a.x,b.x)>Screen.width||Mathf.Max(a.y,b.y)<0||Mathf.Min(a.y,b.y)>Screen.height)continue;
                Vector2 p=new Vector2(a.x,Screen.height-a.y),q=new Vector2(b.x,Screen.height-b.y),d=q-p;
                GUI.matrix=matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,p);
                GUI.DrawTexture(new Rect(p.x,p.y-1.25f,d.magnitude,2.5f),Texture2D.whiteTexture);
            }
            GUI.matrix=matrix;GUI.color=oldColor;
            GUI.Label(new Rect(12,Screen.height-98,470,25),"Layout_08: Y78 obstacle edge (aircraft sweep radius is additional)");
        }
    }
}
#endif
