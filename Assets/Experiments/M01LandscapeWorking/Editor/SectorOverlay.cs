using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace M01GeographyStudy02
{
    // Decoration/review grid only. The original relief banks and their GUIDs remain untouched.
    internal static class DecorationGrid
    {
        internal static readonly float[] X={-2000,-1040,-240,560,1360,2160,3200};
        internal static readonly float[] Z={3200,2040,1240,440,-360,-1160,-2000};
        internal const int Columns=6, Rows=6;

        internal static string Id(int col,int row)=>$"{(char)('A'+col)}{row+1}";
        internal static string Canonical(string id)
        {
            switch(id?.Trim().ToUpperInvariant())
            {
                case "SW":return "B5";
                case "NW":return "B4";
                case "NE":return "C4";
                case "SE":return "C5";
            }
            var s=id?.Trim().ToUpperInvariant();
            if(s==null || s.Length!=2 || s[0]<'A' || s[0]>'F' || s[1]<'1' || s[1]>'6')
                throw new ArgumentException("Expected A1 through F6 (or legacy SW/NW/NE/SE).",nameof(id));
            return s;
        }
        internal static string StorageId(string id)
        {
            var s=Canonical(id);
            switch(s)
            {
                case "B5":return "SW";
                case "B4":return "NW";
                case "C4":return "NE";
                case "C5":return "SE";
                default:return s;
            }
        }
        internal static bool IsLegacy(string id)=>Array.IndexOf(GeographyLayout.SectorIds,StorageId(id))>=0;
        internal static Rect Area(string id)
        {
            var s=Canonical(id);int c=s[0]-'A',r=s[1]-'1';
            return Rect.MinMaxRect(X[c],Z[r+1],X[c+1],Z[r]);
        }
        internal static Transform Ground(Transform root,string id)
        {
            string key=IsLegacy(id)?StorageId(id):"Country";
            var land=root.Find(key);
            if(!land) throw new InvalidOperationException("Missing saved F terrain bank: "+key);
            return land;
        }
    }

    [InitializeOnLoad]
    public static class SectorOverlay
    {
        private const string Menu="Air Combat/Authoring/M01 Landscape Working/Show sector boundaries";
        private const string Preference="M01GeographyStudy02.SectorBoundaries";
        private static readonly Color Default=new Color(.91f,.92f,.62f,.72f);
        private static readonly Color Selected=new Color(1f,.77f,.31f,1f);
        private static readonly Color Baked=new Color(.57f,1f,.64f,1f);
        private static readonly Color Partial=new Color(1f,.78f,.36f,1f);
        private static string active;

        static SectorOverlay() => SceneView.duringSceneGui+=Draw;

        [MenuItem(Menu)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(Preference,!EditorPrefs.GetBool(Preference,true));
            SceneView.RepaintAll();
        }

        [MenuItem(Menu,true)]
        private static bool ValidateToggle()
        {
            UnityEditor.Menu.SetChecked(Menu,EditorPrefs.GetBool(Preference,true));
            return GeographyAuthoring.IsStudy(SceneManager.GetActiveScene().path);
        }

        private static SceneView PrepareView()
        {
            if(!GeographyAuthoring.IsStudy(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Open Mission01_Landscape_Working first.");
            var view=SceneView.lastActiveSceneView;
            if(!view) view=EditorWindow.GetWindow<SceneView>();
            EditorPrefs.SetBool(Preference,true);
            return view;
        }

        [MenuItem("Air Combat/Authoring/M01 Landscape Working/Frame entire decoration grid")]
        public static void FrameAll()
        {
            var view=PrepareView();active=null;
            var rect=GeographyLayout.Area;
            view.LookAt(new Vector3(rect.center.x,30,rect.center.y),Quaternion.Euler(90,0,0),4000f,true,true);
            view.Repaint();
        }

        public static void Frame(string sector)
        {
            var view=PrepareView();active=DecorationGrid.Canonical(sector);
            var rect=DecorationGrid.Area(active);
            view.LookAt(new Vector3(rect.center.x,30,rect.center.y),Quaternion.Euler(90,0,0),
                Mathf.Max(rect.width,rect.height)*.77f,true,true);
            view.Repaint();
        }

        private static bool HasContent(Transform parent,string name)
        {
            var root=parent?parent.Find(name):null;
            return root && root.gameObject.activeInHierarchy && root.childCount>0;
        }

        private static void Draw(SceneView view)
        {
            if(Event.current.type!=EventType.Repaint || EditorApplication.isPlaying ||
                !EditorPrefs.GetBool(Preference,true) ||
                !GeographyAuthoring.IsStudy(SceneManager.GetActiveScene().path)) return;
            Transform anchors=null;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if(root.name==GeographyAuthoring.AnchorRoot) { anchors=root.transform;break; }
            var previous=Handles.color;var previousDepth=Handles.zTest;
            try
            {
                Handles.zTest=CompareFunction.Always;
                Handles.color=Default;
                const float y=72;
                var xs=DecorationGrid.X;var zs=DecorationGrid.Z;
                foreach(float x in xs) Handles.DrawAAPolyLine(1.6f,new Vector3(x,y,zs[0]),new Vector3(x,y,zs[zs.Length-1]));
                foreach(float z in zs) Handles.DrawAAPolyLine(1.6f,new Vector3(xs[0],y,z),new Vector3(xs[xs.Length-1],y,z));
                if(active!=null)
                {
                    var r=DecorationGrid.Area(active);Handles.color=Selected;
                    var a=new Vector3(r.xMin,y,r.yMin);var b=new Vector3(r.xMax,y,r.yMin);
                    var c=new Vector3(r.xMax,y,r.yMax);var d=new Vector3(r.xMin,y,r.yMax);
                    Handles.DrawAAPolyLine(3,a,b,c,d,a);
                }
                var style=new GUIStyle(EditorStyles.whiteBoldLabel){alignment=TextAnchor.MiddleCenter,fontSize=12};
                for(int row=0;row<DecorationGrid.Rows;row++)
                for(int col=0;col<DecorationGrid.Columns;col++)
                {
                    var id=DecorationGrid.Id(col,row);var key=DecorationGrid.StorageId(id);
                    var rect=DecorationGrid.Area(id);var parent=anchors?anchors.Find(key):null;
                    bool nature=HasContent(parent,key+" Baked nature"),stones=HasContent(parent,key+" Authored stone compositions");
                    string mark=nature&&stones?"N+S":nature?"N":stones?"S":"--";
                    string label=id+(id!=key?" / "+key:"")+"  "+mark;
                    style.normal.textColor=nature&&stones?Baked:nature||stones?Partial:Color.white;
                    Handles.color=Color.white;
                    Handles.Label(new Vector3(rect.center.x,y+3,rect.center.y),label,style);
                }
            }
            finally { Handles.color=previous;Handles.zTest=previousDepth; }
        }
    }
}
