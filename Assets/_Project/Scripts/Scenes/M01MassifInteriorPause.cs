#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // The seven-zone overlay requires 14 solids and disables itself in the
    // additive interior study. Keep only the already accepted Q review pause.
    [DefaultExecutionOrder(-1000)]
    public sealed class M01MassifInteriorPause : MonoBehaviour
    {
        const string Sandbox="Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
            Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
        }
        static void Loaded(Scene s,LoadSceneMode mode)
        {
            if(!Application.isPlaying||s.path!=Sandbox)return;
            bool installed=false;
            foreach(var root in s.GetRootGameObjects())
            {
                if(root.GetComponent<M01MassifInteriorPause>())return;
                if(root.name=="M01 / MASSIF_INTERIOR01"&&root.activeInHierarchy)installed=true;
            }
            if(!installed)return;
            var go=new GameObject("MASSIF_INTERIOR01 / Q review pause");
            SceneManager.MoveGameObjectToScene(go,s);go.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            go.AddComponent<M01MassifInteriorPause>();
        }
        bool Paused=>MissionPause.IsOwnedBy(this,MissionPause.Reason.VisualReview);
        void Update()
        {
            var k=Keyboard.current;if(k==null||!Application.isFocused||!k.qKey.wasPressedThisFrame)return;
            if(Paused)MissionPause.Release(this);
            else if(Time.timeScale>0)MissionPause.TryAcquire(this,MissionPause.Reason.VisualReview);
        }
        void OnDisable()=>MissionPause.Release(this);
        void OnDestroy()=>MissionPause.Release(this);
        void OnGUI(){if(Paused)GUI.Label(new Rect(Screen.width*.5f-100,8,200,24),"REVIEW PAUSED / Q resume");}
    }
}
#endif
