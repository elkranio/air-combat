#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirCombat
{
    [DefaultExecutionOrder(1150)]
    [DisallowMultipleComponent]
    public sealed class M01MassifLightDebug01 : MonoBehaviour
    {
        public const string ScenePath="Assets/_Project/Scenes/Sandboxes/M01MassifLightDebug01Sandbox.unity";
        static readonly string[] Names={"Original","No Shadows","Ambient Fill","Fill Light",
                                       "Alternate Sun","Albedo Only","Recommended"};
        static readonly Key[] Keys={Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7};

        [SerializeField] MeshRenderer rock;
        [SerializeField] Light sun;
        Light[] lights;
        LightShadows[] shadows;
        Transform fillTransform;
        Light fill;
        UniversalAdditionalLightData fillData;
        Material baseline,unlit;
        Quaternion sunRotation;
        Color sky,equator,ground;
        float ambientIntensity;
        AmbientMode ambientMode;
        uint rockLayers,localLayer;
        bool ready;
        public int CurrentMode{get;private set;}

        public void Configure(MeshRenderer renderer,Light key)
        {
            rock=renderer;sun=key;
        }

        void Start()
        {
            if(gameObject.scene.path!=ScenePath || !rock || !sun || rock.sharedMaterials.Length!=1)
            {
                Debug.LogError("MASSIF_LIGHT_DEBUG01: invalid isolated scene binding",this);
                enabled=false;
                return;
            }
            lights=gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).ToArray();
            shadows=lights.Select(l=>l.shadows).ToArray();
            baseline=rock.sharedMaterial;
            sunRotation=sun.transform.rotation;
            sky=RenderSettings.ambientSkyColor;equator=RenderSettings.ambientEquatorColor;
            ground=RenderSettings.ambientGroundColor;
            ambientMode=RenderSettings.ambientMode;ambientIntensity=RenderSettings.ambientIntensity;
            rockLayers=rock.renderingLayerMask;

            uint used=gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true))
                .Aggregate(0u,(mask,r)=>mask|r.renderingLayerMask);
            for(uint bit=128;bit>1;bit>>=1)
                if((used&bit)==0){localLayer=bit;break;}
            if(localLayer==0 || UniversalRenderPipeline.asset==null || !UniversalRenderPipeline.asset.useRenderingLayers)
            {
                Debug.LogError("MASSIF_LIGHT_DEBUG01: an unused URP rendering layer is required for local fill.",this);
                enabled=false;
                return;
            }

            var fillObject=new GameObject("MASSIF_LIGHT_DEBUG01 / local bounce");
            fillTransform=fillObject.transform;
            fillTransform.SetParent(transform,false);
            fill=fillObject.AddComponent<Light>();
            fill.type=LightType.Directional;
            fill.shadows=LightShadows.None;
            fill.renderMode=LightRenderMode.ForcePixel;
            fillData=fillObject.GetComponent<UniversalAdditionalLightData>() ??
                fillObject.AddComponent<UniversalAdditionalLightData>();
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader || !shader.isSupported)
            {
                Debug.LogError("MASSIF_LIGHT_DEBUG01: URP Unlit unavailable",this);
                Destroy(fillObject);
                enabled=false;
                return;
            }
            unlit=new Material(shader){name="MASSIF_LIGHT_DEBUG01 / original albedo",hideFlags=HideFlags.DontSave};
            var atlas=baseline.GetTexture("_BaseMap");
            unlit.SetTexture("_BaseMap",atlas);
            unlit.SetTextureScale("_BaseMap",baseline.GetTextureScale("_BaseMap"));
            unlit.SetTextureOffset("_BaseMap",baseline.GetTextureOffset("_BaseMap"));
            unlit.SetColor("_BaseColor",baseline.GetColor("_BaseColor"));
            ready=true;
            SetMode(1);
        }

        void Restore()
        {
            fill.enabled=false;
            rock.renderingLayerMask=rockLayers;
            rock.sharedMaterial=baseline;
            sun.transform.rotation=sunRotation;
            for(int i=0;i<lights.Length;i++)if(lights[i])lights[i].shadows=shadows[i];
            RenderSettings.ambientMode=ambientMode;
            RenderSettings.ambientIntensity=ambientIntensity;
            RenderSettings.ambientSkyColor=sky;
            RenderSettings.ambientEquatorColor=equator;
            RenderSettings.ambientGroundColor=ground;
        }

        void DirectionalFill(Vector3 toLight,float strength,bool local)
        {
            fillTransform.rotation=Quaternion.LookRotation(-toLight.normalized);
            fill.color=new Color(1f,.98f,.95f);
            fill.intensity=strength;
            fillData.renderingLayers=local?localLayer:1u;
            if(local)rock.renderingLayerMask=rockLayers|localLayer;
            fill.enabled=true;
        }

        public void SetMode(int mode)
        {
            if(!ready || mode<1 || mode>Names.Length)
                throw new InvalidOperationException("MASSIF_LIGHT_DEBUG01: select mode 1–7 in the running review.");
            Restore();
            switch(mode)
            {
                case 2:
                    foreach(var l in lights)if(l)l.shadows=LightShadows.None;
                    break;
                case 3:
                    RenderSettings.ambientSkyColor=new Color(.70f,.73f,.76f);
                    RenderSettings.ambientEquatorColor=new Color(.55f,.57f,.60f);
                    RenderSettings.ambientGroundColor=new Color(.43f,.44f,.46f);
                    break;
                case 4:
                    DirectionalFill(new Vector3(-.92f,.26f,.30f),.30f,false);
                    break;
                case 5:
                    sun.transform.rotation=Quaternion.LookRotation(-new Vector3(.10f,.92f,-.38f).normalized);
                    break;
                case 6:
                    rock.sharedMaterial=unlit;
                    break;
                case 7:
                    DirectionalFill(new Vector3(-.93f,.12f,-.35f),.27f,true);
                    break;
            }
            CurrentMode=mode;
        }

        void LateUpdate()
        {
            var keyboard=Keyboard.current;
            if(!ready || !Application.isFocused || keyboard==null)return;
            for(int i=0;i<Keys.Length;i++)
                if(keyboard[Keys[i]].wasPressedThisFrame){SetMode(i+1);return;}
            if(CurrentMode==6 && rock.sharedMaterial!=unlit)rock.sharedMaterial=unlit;
        }

        void OnGUI()
        {
            if(!ready)return;
            GUI.Box(new Rect(Screen.width-402,Screen.height-97,390,49),
                    $"MASSIF_LIGHT_DEBUG01 | {CurrentMode}  {Names[CurrentMode-1]}\n1–7 lighting  |  Q pause  |  Num 1–3 warning");
        }

        void OnDisable()
        {
            if(!ready)return;
            Restore();
            ready=false;
            if(unlit)Destroy(unlit);
            if(fillTransform)Destroy(fillTransform.gameObject);
        }
    }
}
#endif
