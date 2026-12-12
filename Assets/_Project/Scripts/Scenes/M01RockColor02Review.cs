#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace AirCombat
{
    [DefaultExecutionOrder(1100)]
    [DisallowMultipleComponent]
    public sealed class M01RockColor02Review : MonoBehaviour
    {
        public const string ScenePath="Assets/_Project/Scenes/Sandboxes/M01MassifEast02D2_ROCK_COLOR02Sandbox.unity";
        public const string DetailSignature="EE3E77F1770619C025EC5AE4669AE02391B751A65EFFBEBBC0F06172D4A18685";
        public const string OriginalSignature="733A02CFB9744D58E79E646F48C5CAE9027BEC9A1F9349A37A30B38A229A8758";
        const float Altitude=78;
        static readonly string[] Names={"Original","Detail C","A / Natural","B / Painterly","C / Art Directed"};

        [SerializeField] Mesh detail;
        Mesh original;
        MeshFilter filter;
        MeshRenderer rock;
        RadarTerrainObstacle obstacle;
        Material baseline,expected;
        readonly Material[] painted=new Material[3];
        readonly Texture2D[] atlases=new Texture2D[3];
        M01RockColor02Paint.Sample[] samples;
        int mode;
        bool ready;

        public void Configure(Mesh detailMesh)=>detail=detailMesh;

        public static string GeometrySignature(Mesh mesh)
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            void Write(Vector3 p){writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);}
            var points=mesh.vertices;var indices=mesh.GetTriangles(0);var normals=mesh.normals;
            writer.Write(points.Length);foreach(var p in points) Write(p);
            writer.Write(indices.Length);foreach(int i in indices) writer.Write(i);
            writer.Write(normals.Length);foreach(var p in normals) Write(p);
            Write(mesh.bounds.center);Write(mesh.bounds.extents);
            writer.Flush();
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-","");
        }

        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("ROCK_COLOR02: "+message);
        }

        Material Paint(int index)
        {
            if(painted[index])return painted[index];
            var source=baseline.GetTexture("_BaseMap");
            Need(source && baseline.GetTextureScale("_BaseMap")==Vector2.one &&
                 baseline.GetTextureOffset("_BaseMap")==Vector2.zero,"unexpected original atlas transform");
            samples??=M01RockColor02Paint.Raster(detail,source.width,source.height);
            Need(samples.Length>100,"visible atlas region missing");
            var texture=M01RockColor02Paint.Bake(source,samples,index);
            var material=new Material(baseline){name="ROCK_COLOR02 "+Names[index+2],hideFlags=HideFlags.DontSave};
            material.SetTexture("_BaseMap",texture);
            if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",texture);
            atlases[index]=texture;
            painted[index]=material;
            return material;
        }

        void Start()
        {
            try
            {
                Need(gameObject.scene.path==ScenePath,"wrong review scene");
                filter=GetComponent<MeshFilter>();rock=GetComponent<MeshRenderer>();obstacle=GetComponent<RadarTerrainObstacle>();
                Need(filter && rock && obstacle && filter.sharedMesh && detail && rock.sharedMaterials.Length==1 &&
                     filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected authoritative rock binding");
                original=filter.sharedMesh;
                baseline=expected=rock.sharedMaterial;
                Need(original.vertexCount==33240 && detail.vertexCount==34806 &&
                     GeometrySignature(original)==OriginalSignature && GeometrySignature(detail)==DetailSignature,
                     "control geometry differs from the verified live ROCK_DETAIL01");
                ready=true;
            }
            catch(Exception e){Debug.LogError(e);enabled=false;}
        }

        void Apply(int next)
        {
            var beforeMesh=filter.sharedMesh;
            var beforeMaterial=rock.sharedMaterial;
            var nextMesh=next==0?original:detail;
            bool swap=beforeMesh!=nextMesh;
            bool cached=TerrainSectionUnion.IsCached(gameObject.scene,Altitude);
            try
            {
                var nextMaterial=next<2?baseline:Paint(next-2);
                if(swap)
                {
                    filter.sharedMesh=nextMesh;
                    Need(obstacle.ReadGeometry(),"could not refresh live rock geometry");
                }
                Need(!cached || TerrainSectionUnion.IsCached(gameObject.scene,Altitude),"flight cache invalidated");
                rock.sharedMaterial=expected=nextMaterial;
                mode=next;
            }
            catch(Exception e)
            {
                filter.sharedMesh=beforeMesh;
                rock.sharedMaterial=expected=beforeMaterial;
                if(swap) obstacle.ReadGeometry();
                Debug.LogError(e);
            }
        }

        void LateUpdate()
        {
            if(!ready)return;
            var keyboard=Keyboard.current;
            bool atlasKey=keyboard!=null&&(keyboard.f5Key.wasPressedThisFrame ||
                keyboard.f6Key.wasPressedThisFrame || keyboard.f7Key.wasPressedThisFrame);
            if(rock.sharedMaterial && (rock.sharedMaterial!=expected || atlasKey))
            {
                if(rock.sharedMaterial!=expected)baseline=rock.sharedMaterial;
                ReleasePaint();
                Apply(0);
                return;
            }
            if(Application.isFocused && keyboard!=null && keyboard.eKey.wasPressedThisFrame)
                Apply((mode+1)%Names.Length);
        }

        void OnGUI()
        {
            if(!ready)return;
            GUI.Box(new Rect(Screen.width-360,Screen.height-104,350,44),
                $"ROCK_COLOR02 | {Names[mode]} | {filter.sharedMesh.vertexCount/3} tris\nE: cycle | Q: pause | F5–7: original atlas");
        }

        void ReleasePaint()
        {
            for(int i=0;i<painted.Length;i++)
            {
                if(painted[i]) Object.Destroy(painted[i]);
                if(atlases[i]) Object.Destroy(atlases[i]);
                painted[i]=null;atlases[i]=null;
            }
            samples=null;
        }

        void OnDisable()
        {
            ready=false;
            if(filter && original && filter.sharedMesh!=original)
            {
                filter.sharedMesh=original;
                if(obstacle && obstacle.isActiveAndEnabled) obstacle.ReadGeometry();
            }
            if(rock && baseline && rock.sharedMaterial==expected) rock.sharedMaterial=baseline;
            ReleasePaint();
        }
    }
}
#endif
