using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static partial class RockCanyonAnatomyAuthoring
    {
        private const string DirectionalScene = Root + "Scenes/Sandboxes/RockCanyonDirectionalSandbox.unity";
        private const string DirectionalFolder = "RockCanyonDirectional03B2";
        private const string DirectionalArt = Parent + "/" + DirectionalFolder;

        // The narrow coordinate runs ACROSS the slope. The shear follows the
        // dominant ribs, rather than imposing a world-vertical checkerboard.
        // Split shared edges only when the across-slope span warrants it.
        private static bool DirectionalEdge(Face f, Edge e, int variant)
        {
            float s=Along((e.A+e.B)*.5f);
            float lean=variant==0?.17f:.30f;
            float across=Mathf.Abs(Along(e.B)-Along(e.A)-lean*(e.B.y-e.A.y));
            float width=variant==0?9.5f+2.7f*Mathf.Sin(s*.043f):
                16f-8f*Mathf.Max(Tent(s-20,48),Tent(s-155,58));
            // No needless cuts through the buried underside or across the
            // unchanged far end. The flight-plane cut is still conforming.
            return across>width && (e.B-e.A).sqrMagnitude>16f;
        }
        private static List<Face> DirectionalRefine(List<Face> cut,int variant)
        {
            var faces=cut;
            for(int pass=0;pass<4;pass++)
                faces=RefineOnce(faces,pass,(f,e)=>DirectionalEdge(f,e,variant));
            return faces;
        }
        private static float LongRib(float s,float y,float centre,float lean,float width,float height,float amplitude)
        {
            // One coherent rib from the foot toward a crest, with a much
            // narrower cleft alongside it; no short horizontal bed bands.
            float axis=centre+lean*(y-62f)+1.4f*Mathf.Sin(y*.032f+centre*.03f);
            float envelope=Smooth(1,13,y)*(1-Smooth(height-16,height+6,y));
            return amplitude*envelope*(Tent(s-axis,width)-.64f*Tent(s-axis-width*.77f,width*.37f));
        }
        private static float DirectionalRelief(int variant,float s,float y)
        {
            if(variant==0) // E1: narrow, predominantly upright rib families.
                return LongRib(s,y,-21,.12f,15,144,11)+LongRib(s,y,16,.20f,21,153,13)
                    +LongRib(s,y,55,.13f,12,120,9)+LongRib(s,y,86,.23f,19,151,13)
                    +LongRib(s,y,124,.16f,10,117,-9)+LongRib(s,y,163,.22f,25,156,14)
                    +LongRib(s,y,208,.10f,13,137,10);
            // E2: a few broad tilted masses with elongated, clustered cuts.
            // Keep a quiet central plane rather than a row of identical ribs.
            return LongRib(s,y,-8,.34f,32,158,12)+LongRib(s,y,24,.29f,13,148,-9)
                +LongRib(s,y,49,.33f,17,145,8)+LongRib(s,y,94,.29f,39,158,6)
                +LongRib(s,y,151,.37f,34,159,13)+LongRib(s,y,174,.32f,11,151,-11)
                +LongRib(s,y,203,.24f,23,147,10);
        }
        private static List<Face> DirectionalShape(List<Face> refined,int side,int variant)
        {
            var result=new List<Face>(refined.Count);
            var cache=new Dictionary<Vector3,Vector3>();
            Vector3 Move(Vector3 p)
            {
                if(cache.TryGetValue(p,out var v))return v;
                float s=Along(p);v=p;
                if(p.y>0 && p.y!=FlightY && Sector(s)>0)
                {
                    float pin=Smooth(0,10,Mathf.Abs(p.y-FlightY))*Smooth(0,8,p.y);
                    float d=Mathf.Clamp(DirectionalRelief(variant,s+(side<0?8f:0),p.y),-11f,11f)*Sector(s)*pin;
                    // A radial displacement depending only on angle and Y
                    // keeps the original angular ordering, ground and Y78 cut.
                    v=p-new Vector3(p.x,0,p.z).normalized*(side*d);
                }
                cache.Add(p,v);return v;
            }
            foreach(var f in refined)Add(result,Move(f.A),Move(f.B),Move(f.C),MaterialSlot(f,variant));
            if(result.Count!=refined.Count)throw new InvalidOperationException("ROCK03B2: collapsed face.");
            return result;
        }
        private static List<Face> LightCaps(List<Face> e2,int side)
        {
            // E3 is E2 bit-for-bit in position and winding. Material assignment
            // alone adds broken pale crest patches; avoid a continuous snow line.
            var caps=new List<Face>(e2.Count);int light=0;
            foreach(var f in e2)
            {
                var p=f.Centre;float s=Along(p)+(side<0?7f:0);
                float threshold=121f+9f*Mathf.Sin(s*.037f)+7f*Mathf.Sin(s*.089f+side);
                threshold-=16f*Tent(s-22,27)+19f*Tent(s-167,32);
                int slot=f.Slot;
                if(Sector(Along(p))>.69f && p.y>threshold && Mathf.Min(f.A.y,Mathf.Min(f.B.y,f.C.y))>90f)
                {
                    slot=p.y>threshold+12f?4:3;light++;
                }
                caps.Add(new Face(f.A,f.B,f.C,slot));
            }
            if(light==0)throw new InvalidOperationException("ROCK03B2: no upper cap faces selected.");
            Debug.Log($"ROCK03B2: {light} pale crest faces on wall {side}.");
            return caps;
        }
        private static Material CapMaterial(Material source,string name,Color colour)
        {
            var m=new Material(source){name=name};
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",colour);
            if(m.HasProperty("_Color"))m.SetColor("_Color",colour);
            string path=DirectionalArt+"/"+name+".mat";
            AssetDatabase.CreateAsset(m,path);
            var asset=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!asset)throw new InvalidOperationException("ROCK03B2: cap material save failed.");
            return asset;
        }
        private static Mesh SaveDirectional(List<Face> faces,string name,int slots=3)
        {
            string path=DirectionalArt+"/"+name+".asset";
            var mesh=MeshFrom(faces,name,slots);AssetDatabase.CreateAsset(mesh,path);
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!saved||!EditorUtility.IsPersistent(saved))throw new InvalidOperationException("ROCK03B2: mesh save failed "+name);
            return saved;
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK03B2 - Directional facets and pale caps")]
        public static void InstallDirectional()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount!=1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK03B2: exit Play Mode and save the single open scene first.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(DirectionalScene))
            {EditorSceneManager.OpenScene(DirectionalScene,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))throw new InvalidOperationException("ROCK03B2: install ROCK03B first.");
            if(AssetDatabase.IsValidFolder(DirectionalArt)||Directory.Exists(DirectionalArt)||File.Exists(DirectionalScene)||File.Exists(DirectionalScene+".meta"))
                throw new InvalidOperationException("ROCK03B2: partial output exists; inspect before retrying.");
            string previous=initial.path;Scene scene=default;bool copied=false,folder=false,saved=false;
            try
            {
                if(!AssetDatabase.CopyAsset(ScenePath,DirectionalScene))throw new InvalidOperationException("ROCK03B2: copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(DirectionalScene,OpenSceneMode.Single);
                if(!scene.IsValid()||!scene.isLoaded||SceneManager.GetActiveScene()!=scene||SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("ROCK03B2: destination scene not active.");
                var roots=scene.GetRootGameObjects();
                var session=roots.Select(r=>r.GetComponent<RockCanyonLoopFlight>()).Single(r=>r);
                var old=session.GetComponent<RockCanyonAnatomyReview>();
                var walls=Names.Select(n=>roots.Single(r=>r&&r.name==n)).ToArray();
                var display=Names.Select(n=>roots.Single(r=>r&&r.name=="Anatomy render only / "+n).GetComponent<MeshFilter>()).ToArray();
                var originals=walls.Select(w=>w.GetComponent<MeshRenderer>()).ToArray();
                var assets=new Mesh[8];
                if(!old||!session.GetComponent<FlightSession>()||!RenderSettings.sun)
                    throw new InvalidOperationException("ROCK03B2: missing anatomy review, flight or lighting template.");
                for(int i=0;i<2;i++)
                {
                    var t=walls[i].transform;var f=walls[i].GetComponent<MeshFilter>();
                    if(!f||!f.sharedMesh||!EditorUtility.IsPersistent(f.sharedMesh)||!originals[i]||originals[i].sharedMaterials.Length!=3||
                        originals[i].sharedMaterials.Any(m=>!m)||!walls[i].GetComponent<RadarTerrainObstacle>()||
                        walls[i].GetComponentsInChildren<MeshFilter>(true).Length!=1||t.position!=Vector3.zero||t.rotation!=Quaternion.identity||t.lossyScale!=Vector3.one||
                        !display[i]||display[i].transform.parent||display[i].transform.position!=Vector3.zero||display[i].transform.rotation!=Quaternion.identity||
                        display[i].transform.lossyScale!=Vector3.one||!display[i].GetComponent<MeshRenderer>())
                        throw new InvalidOperationException("ROCK03B2: unexpected source wall/display binding "+Names[i]);
                    // D2 reference from the previous trial, not regenerated.
                    assets[i]=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/D2_"+(i==0?"Inner":"Outer")+".asset");
                    if(!assets[i]||!EditorUtility.IsPersistent(assets[i]))throw new InvalidOperationException("ROCK03B2: D2 reference missing.");
                }
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,DirectionalFolder)))
                    throw new InvalidOperationException("ROCK03B2: art folder creation failed.");
                folder=true;
                var pale=CapMaterial(originals[0].sharedMaterials[2],"Pale_Chalk",new Color(.82f,.83f,.80f));
                var ivory=CapMaterial(originals[0].sharedMaterials[2],"Pale_Crest",new Color(.95f,.95f,.91f));
                for(int i=0;i<2;i++)
                {
                    string suffix=i==0?"Inner":"Outer";int side=i==0?-1:1;
                    var source=Read(walls[i].GetComponent<MeshFilter>().sharedMesh);var cut=CutAtFlightPlane(source);
                    for(int v=0;v<2;v++)
                    {
                        string label=$"E{v+1}_{suffix}";
                        var faces=DirectionalShape(DirectionalRefine(cut,v),side,v);
                        ValidateClosed(faces,label);ValidateSection(source,faces,label);
                        assets[(v+1)*2+i]=SaveDirectional(faces,label);
                        if(v==1)
                        {
                            var cap=LightCaps(faces,side);
                            // Same face sequence and same geometry by construction.
                            assets[6+i]=SaveDirectional(cap,"E3_"+suffix,5);
                        }
                    }
                }
                Object.DestroyImmediate(old);
                var review=session.gameObject.AddComponent<RockCanyonDirectionalReview>();
                review.Configure(originals,display,assets,pale,ivory);
                EditorUtility.SetDirty(review);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("ROCK03B2: scene save failed.");
                saved=true;Selection.activeGameObject=session.gameObject;
                Debug.Log("ROCK03B2: Play / 0 D2 / 1 E1 / 2 E2 / 3 E3 pale caps / 4 bare original. Same trial sector and flight collision.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(DirectionalScene);
                    if(folder)AssetDatabase.DeleteAsset(DirectionalArt);
                }
                throw;
            }
        }
    }
}
