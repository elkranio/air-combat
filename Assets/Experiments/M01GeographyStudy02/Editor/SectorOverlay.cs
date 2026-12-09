using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace M01GeographyStudy02
{
    [InitializeOnLoad]
    public static class SectorOverlay
    {
        private const string Menu="Air Combat/Authoring/M01 Geography Study 02/Show sector boundaries";
        private const string Preference="M01GeographyStudy02.SectorBoundaries";
        private static readonly Color Default=new Color(.91f,.92f,.62f,.78f);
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

        public static void Frame(string sector)
        {
            if(!GeographyAuthoring.IsStudy(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Open a Geography Study 02 scene.");
            int index=Array.IndexOf(GeographyLayout.SectorIds,sector);
            if(index<0) throw new ArgumentException("Expected SW, SE, NW or NE.",nameof(sector));
            var view=SceneView.lastActiveSceneView;
            if(!view) throw new InvalidOperationException("Open a Scene View first.");
            var rect=GeographyLayout.Sectors[index];
            active=sector;
            view.Frame(new Bounds(new Vector3(rect.center.x,30,rect.center.y),
                new Vector3(rect.width,85,rect.height)),false);
            view.Repaint();
        }

        private static void Draw(SceneView view)
        {
            if(Event.current.type!=EventType.Repaint || EditorApplication.isPlaying ||
                !EditorPrefs.GetBool(Preference,true) ||
                !GeographyAuthoring.IsStudy(SceneManager.GetActiveScene().path)) return;
            var previous=Handles.color;
            try
            {
                for(int i=0;i<GeographyLayout.Sectors.Length;i++)
                {
                    var rect=GeographyLayout.Sectors[i];
                    var id=GeographyLayout.SectorIds[i];
                    Handles.color=id==active ? new Color(1f,.77f,.31f,1f) : Default;
                    var a=new Vector3(rect.xMin,68,rect.yMin);
                    var b=new Vector3(rect.xMax,68,rect.yMin);
                    var c=new Vector3(rect.xMax,68,rect.yMax);
                    var d=new Vector3(rect.xMin,68,rect.yMax);
                    Handles.DrawAAPolyLine(2,a,b,c,d,a);
                    Handles.Label(new Vector3(rect.center.x,72,rect.center.y),id,EditorStyles.whiteBoldLabel);
                }
            }
            finally { Handles.color=previous; }
        }
    }
}
