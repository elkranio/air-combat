using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class Mission04WaterMotion : MonoBehaviour
    {
        [SerializeField] private Vector2 baseTiling = new Vector2(32,32);
        [SerializeField] private Vector2 detailTiling = new Vector2(76,76);
        [SerializeField] private Vector2 baseSpeed = new Vector2(.025f,.055f);
        [SerializeField] private Vector2 detailSpeed = new Vector2(-.04f,.085f);
        private MeshRenderer target;
        private MaterialPropertyBlock block;
        private Vector2 a,b;
        private static readonly int BaseST = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int DetailST = Shader.PropertyToID("_DetailAlbedoMap_ST");
        private void OnEnable() { target = GetComponent<MeshRenderer>(); block = new MaterialPropertyBlock(); }
        private void Update()
        {
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            a += baseSpeed * Time.deltaTime; b += detailSpeed * Time.deltaTime;
            a = new Vector2(Mathf.Repeat(a.x,1),Mathf.Repeat(a.y,1));
            b = new Vector2(Mathf.Repeat(b.x,1),Mathf.Repeat(b.y,1));
            target.GetPropertyBlock(block);
            block.SetVector(BaseST,new Vector4(baseTiling.x,baseTiling.y,a.x,a.y));
            block.SetVector(DetailST,new Vector4(detailTiling.x,detailTiling.y,b.x,b.y));
            target.SetPropertyBlock(block);
        }
        private void OnDisable()
        {
            if (!target || block == null) return;
            target.GetPropertyBlock(block);
            block.SetVector(BaseST,new Vector4(baseTiling.x,baseTiling.y,0,0));
            block.SetVector(DetailST,new Vector4(detailTiling.x,detailTiling.y,0,0));
            target.SetPropertyBlock(block);
        }
    }
}
