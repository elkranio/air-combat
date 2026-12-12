#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Editor-only transient art review. The saved POLISH02 scene/mesh/map and
    // existing shared materials are never written. No extra renderer or collider.
    [DefaultExecutionOrder(1100)]
    [DisallowMultipleComponent]
    public sealed class M01RockColor01Review : MonoBehaviour
    {
        const string Study = "Assets/_Project/Scenes/Sandboxes/M01MassifEast02D2_POLISH02Sandbox.unity";
        const string SourceName = "MASSIF_EAST02D2_POLISH02_Exterior";
        const int FaceCount = 11080;
        const int Tiles = 4;
        static readonly string[] Names = { "Original atlas", "A / Restrained", "B / Mineral contrast", "C / Mineral + vegetation" };
        // IDs from the committed POLISH02 flat export, in triangle order. Assign
        // contiguous planes, not a random color to individual triangles.
        static readonly int[][] Groups = {
            new[] {3554,3557,3561,3562,3563,3564,3604,3605,3606,3607,3608,3609,3610,3712,3713,3714,3715,3716,3717,3718},
            Span(3457,3476).Concat(Span(3504,3522)).Concat(Span(3764,3778)).ToArray(),
            new[] {3523,3524,3525,3526,3569,3571,3572,3611,3612,3613,3614,3663,3665,3666,3667,3668,3677,3678,3679,3680,3681,3682,3683,3684},
            new[] {3565,3566,3567,3568,3570,3625,3626,3627,3628,3629,3630,3631,3632,3656,3657,3658,3659,3660,3661,3662,3672,3673,3674,3675,3676,3719,3720,3721,3722,3723,3724,3725,3726,3727,3728},
            new[] {3729,3730,3731,3732},
            new[] {3558,3559,3560}
        };
        // All three are existing upward-facing high facets, not new shelves.
        static readonly int[] GrassFaces = {3524,3614,3666};
        static readonly string[] RefHex = {"#898078", "#A18D7E", "#BDA58C", "#706B69", "#535661", "#A17B5E"};
        static readonly Color GrassEdge=Hex("#535A39"), GrassDark=Hex("#798044"), GrassLight=Hex("#92954F");
        static readonly Vector2[] Triangle = {new Vector2(.12f,.12f), new Vector2(.88f,.12f), new Vector2(.50f,.88f)};
        static readonly Vector2[][] GrassShapes = {
            new[] {new Vector2(.25f,.31f),new Vector2(.34f,.43f),new Vector2(.39f,.42f),new Vector2(.46f,.58f),new Vector2(.53f,.53f),new Vector2(.62f,.48f),new Vector2(.69f,.32f),new Vector2(.55f,.34f),new Vector2(.45f,.28f),new Vector2(.38f,.34f)},
            new[] {new Vector2(.30f,.29f),new Vector2(.43f,.55f),new Vector2(.48f,.51f),new Vector2(.54f,.68f),new Vector2(.59f,.50f),new Vector2(.67f,.33f),new Vector2(.57f,.37f),new Vector2(.47f,.31f),new Vector2(.40f,.35f)},
            new[] {new Vector2(.27f,.25f),new Vector2(.33f,.36f),new Vector2(.40f,.34f),new Vector2(.46f,.51f),new Vector2(.53f,.43f),new Vector2(.61f,.48f),new Vector2(.72f,.24f),new Vector2(.59f,.29f),new Vector2(.51f,.22f),new Vector2(.40f,.30f)}
        };

        MeshFilter filter;
        MeshRenderer rock;
        Mesh originalMesh, reviewMesh;
        Material originalMaterial, paletteMaterial;
        Texture2D paletteAtlas;
        Vector2[][] modeUV;
        int mode, tileW, tileH, atlasW, atlasH;
        bool ready;

        static int[] Span(int a,int b) => Enumerable.Range(a,b-a+1).ToArray();
        static Color Hex(string hex)
        {
            if(!ColorUtility.TryParseHtmlString(hex,out var c)) throw new InvalidOperationException("Invalid palette color "+hex);
            return c;
        }
        static void Need(bool condition,string message)
        {
            if(!condition) throw new InvalidOperationException("ROCK_COLOR01: "+message);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach(SceneManager.GetActiveScene());
        }
        static void OnSceneLoaded(Scene scene,LoadSceneMode _) => Attach(scene);
        static void Attach(Scene scene)
        {
            if(!Application.isPlaying || scene.path!=Study || M01RockDetail01Review.EnabledFor(scene)) return;
            var obstacles=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>())
                .Where(o=>o.enabled && o.gameObject.activeInHierarchy).ToArray();
            if(obstacles.Length!=1)
            {
                Debug.LogError("ROCK_COLOR01: expected one active obstacle in saved POLISH02");
                return;
            }
            var go=obstacles[0].gameObject;
            if(!go.GetComponent<M01RockColor01Review>()) go.AddComponent<M01RockColor01Review>();
        }

        void Start()
        {
            try
            {
                Need(gameObject.scene.path==Study,"wrong review scene");
                filter=GetComponent<MeshFilter>();rock=GetComponent<MeshRenderer>();
                Need(filter && rock && filter.sharedMesh && rock.sharedMaterials.Length==1,"invalid rock binding");
                originalMesh=filter.sharedMesh;originalMaterial=rock.sharedMaterial;
                Need(originalMesh.name==SourceName && originalMesh.vertexCount==FaceCount*3 && originalMesh.subMeshCount==1,"unexpected POLISH02 mesh; refusing face IDs");
                Need(originalMesh.isReadable && originalMaterial && originalMaterial.HasProperty("_BaseMap"),"unreadable mesh or missing atlas property");
                var indices=originalMesh.GetTriangles(0);
                Need(indices.Length==FaceCount*3 && indices.SequenceEqual(Enumerable.Range(0,indices.Length)),"flat triangle order changed");
                var verts=originalMesh.vertices;var uv=originalMesh.uv;
                Need(uv.Length==verts.Length,"missing source UV");
                var faces=new HashSet<int>();
                foreach(var group in Groups)foreach(int face in group)
                {
                    Need(face>=0 && face<FaceCount && faces.Add(face),"bad or duplicate authored face ID "+face);
                    for(int j=0;j<3;j++)
                    {
                        int k=face*3+j;
                        Need(verts[k].y>78.001f && uv[k].x>.5f && uv[k].y>.5f,"face outside upper rock "+face);
                    }
                }
                foreach(int face in GrassFaces)
                {
                    int k=face*3;
                    var n=Vector3.Cross(verts[k+1]-verts[k],verts[k+2]-verts[k]).normalized;
                    Need(Groups[2].Contains(face) && n.y>.78f && Mathf.Min(verts[k].y,verts[k+1].y,verts[k+2].y)>150,"grass facet changed "+face);
                }
                var source=originalMaterial.GetTexture("_BaseMap");
                Need(source,"missing base atlas");
                BuildAtlas(source,uv);
                paletteMaterial=new Material(originalMaterial){name="ROCK_COLOR01 / transient",hideFlags=HideFlags.DontSave};
                paletteMaterial.SetTexture("_BaseMap",paletteAtlas);
                if(paletteMaterial.HasProperty("_MainTex"))paletteMaterial.SetTexture("_MainTex",paletteAtlas);
                paletteMaterial.SetTextureScale("_BaseMap",Vector2.one);
                paletteMaterial.SetTextureOffset("_BaseMap",Vector2.zero);
                BuildUV(uv,verts);
                reviewMesh=Instantiate(originalMesh);
                reviewMesh.name=SourceName+" / ROCK_COLOR01 transient";
                reviewMesh.hideFlags=HideFlags.DontSave;
                Need(reviewMesh.vertices.SequenceEqual(verts) && reviewMesh.GetTriangles(0).SequenceEqual(indices),"clone geometry differs");
                // The one authoritative obstacle keeps identical positions, index
                // order, normals and bounds. Only UV0 of this Play clone changes.
                filter.sharedMesh=reviewMesh;
                ready=true;
                Apply(2);
                Debug.Log($"ROCK_COLOR01: {faces.Count} authored rock faces, {GrassFaces.Length} optional grass facets. F9 cycles Original/A/B/C; F5–7 return to original atlas.");
            }
            catch(Exception e)
            {
                Debug.LogError(e);
                Release();enabled=false;
            }
        }

        void BuildAtlas(Texture source,Vector2[] uv)
        {
            // Preserve a resampled copy of the F7 texture in the left half;
            // paint tiles live in the right half. No read/write import change.
            int limit=Mathf.Min(2048,SystemInfo.maxTextureSize/2);
            Need(limit>=128,"texture size unsupported");
            int w=Mathf.Clamp(source.width,128,limit)/Tiles*Tiles;
            int h=Mathf.Clamp(source.height,128,limit)/Tiles*Tiles;
            tileW=w/Tiles;tileH=h/Tiles;atlasW=w*2;atlasH=h;
            paletteAtlas=new Texture2D(atlasW,h,TextureFormat.RGBA32,true,false){
                name="ROCK_COLOR01 atlas / transient",hideFlags=HideFlags.DontSave,
                filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=source.anisoLevel};
            var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var prev=RenderTexture.active;bool oldSrgb=GL.sRGBWrite;
            try
            {
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,rt);RenderTexture.active=rt;
                paletteAtlas.ReadPixels(new Rect(0,0,w,h),0,0,false);
            }
            finally {RenderTexture.active=prev;GL.sRGBWrite=oldSrgb;RenderTexture.ReleaseTemporary(rt);}
            // Relative hue/value calibration against the actual existing rock
            // atlas, not a direct use of already-lit reference screenshot RGB.
            Color neutral=Color.clear;
            int[] samples={3554,3557,3561,3605,3609,3713};
            foreach(int face in samples)
            {
                var p=(uv[face*3]+uv[face*3+1]+uv[face*3+2])/3f;
                neutral+=paletteAtlas.GetPixel(Mathf.Clamp((int)(p.x*w),0,w-1),Mathf.Clamp((int)(p.y*h),0,h-1));
            }
            neutral/=samples.Length;neutral.a=1f;
            Need(neutral.r>.08f && neutral.g>.08f && neutral.b>.08f,"atlas calibration read invalid");
            var target=new Color[6];var reference=Hex(RefHex[0]);
            for(int i=0;i<target.Length;i++)
            {
                var c=Hex(RefHex[i]);
                target[i]=new Color(Mathf.Clamp01(neutral.r*c.r/reference.r),Mathf.Clamp01(neutral.g*c.g/reference.g),Mathf.Clamp01(neutral.b*c.b/reference.b),1f);
            }
            var right=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int tile=(y/tileH)*Tiles+x/tileW;
                Color c=neutral;
                if(tile<6)c=Color.Lerp(neutral,target[tile],.50f);
                else if(tile<12)c=target[tile-6];
                else if(tile<15)
                {
                    var p=new Vector2((x%tileW+.5f)/tileW,(y%tileH+.5f)/tileH);
                    c=GrassPixel(p,tile-12,target[2]);
                }
                right[y*w+x]=c;
            }
            paletteAtlas.SetPixels32(w,0,w,h,right);
            paletteAtlas.Apply(true,true);
        }

        static Color GrassPixel(Vector2 p,int variant,Color rockColor)
        {
            var poly=GrassShapes[variant];bool inside=false;float dist=10f;
            for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
            {
                var a=poly[j];var b=poly[i];var ab=b-a;
                float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude);
                dist=Mathf.Min(dist,Vector2.Distance(p,a+t*ab));
                if((a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            if(!inside)return rockColor;
            // Dark, irregular perimeter and two muted interior mineral greens;
            // no speckle and no green coloring of a full facet or flight contour.
            if(dist<.035f)return GrassEdge;
            return p.x+.32f*p.y<.56f ? GrassDark : GrassLight;
        }

        Vector2 TileUV(int tile,Vector2 local)
        {
            return new Vector2((atlasW*.5f+(tile%Tiles+local.x)*tileW)/atlasW,
                ((tile/Tiles+local.y)*tileH)/atlasH);
        }
        void BuildUV(Vector2[] original,Vector3[] verts)
        {
            var remapped=original.Select(p=>new Vector2(p.x*.5f,p.y)).ToArray();
            modeUV=new[]{original,(Vector2[])remapped.Clone(),(Vector2[])remapped.Clone(),(Vector2[])remapped.Clone()};
            for(int g=0;g<Groups.Length;g++)foreach(int face in Groups[g])for(int j=0;j<3;j++)
            {
                int k=face*3+j;
                modeUV[1][k]=TileUV(g,new Vector2(.5f,.5f));
                modeUV[2][k]=modeUV[3][k]=TileUV(g+6,new Vector2(.5f,.5f));
            }
            for(int i=0;i<GrassFaces.Length;i++)
            {
                int start=GrassFaces[i]*3;
                // Highest corner is the top of the paint patch. Keep the two
                // remaining corners ordered consistently in world Z.
                var k=Enumerable.Range(start,3).OrderBy(n=>verts[n].y).ToArray();
                if(verts[k[0]].z>verts[k[1]].z){int t=k[0];k[0]=k[1];k[1]=t;}
                for(int j=0;j<3;j++)modeUV[3][k[j]]=TileUV(12+i,Triangle[j]);
            }
        }

        void Apply(int next)
        {
            mode=next;
            reviewMesh.uv=modeUV[mode];
            rock.sharedMaterial=mode==0?originalMaterial:paletteMaterial;
        }
        void LateUpdate()
        {
            if(!ready)return;
            // The existing F5/F6/F7 review changes the material in Update.
            // Honor its choice and return to the exact original UVs.
            if(rock.sharedMaterial!=paletteMaterial && rock.sharedMaterial!=originalMaterial && rock.sharedMaterial)
            {
                originalMaterial=rock.sharedMaterial;Apply(0);
            }
            var k=Keyboard.current;
            if(k==null || !Application.isFocused)return;
            if(k.f5Key.wasPressedThisFrame || k.f6Key.wasPressedThisFrame || k.f7Key.wasPressedThisFrame)
            {
                if(rock.sharedMaterial!=paletteMaterial && rock.sharedMaterial)originalMaterial=rock.sharedMaterial;
                Apply(0);return;
            }
            if(k.f9Key.wasPressedThisFrame)Apply((mode+1)%Names.Length);
        }
        void OnGUI()
        {
            if(!ready)return;
            GUI.Box(new Rect(Screen.width-340,Screen.height-104,330,44),
                "ROCK_COLOR01 | "+Names[mode]+"\nF9: cycle | F5–7: original atlas");
        }
        void Release()
        {
            ready=false;
            if(filter && reviewMesh && filter.sharedMesh==reviewMesh)filter.sharedMesh=originalMesh;
            if(rock && paletteMaterial && rock.sharedMaterial==paletteMaterial)rock.sharedMaterial=originalMaterial;
            if(reviewMesh)Object.Destroy(reviewMesh);
            if(paletteMaterial)Object.Destroy(paletteMaterial);
            if(paletteAtlas)Object.Destroy(paletteAtlas);
            reviewMesh=null;paletteMaterial=null;paletteAtlas=null;
        }
        void OnDestroy()=>Release();
    }
}
#endif
