using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 컨베이어 발판 (기획서 5장): 발판은 가만히 있고, 위에 선 토끼를 한쪽으로 민다 (beltSpeed, +면 오른쪽).
    /// 보이는 화살표 무늬는 머티리얼 오프셋을 흘려 보여 준다(있으면).
    /// </summary>
    public class ConveyorPlatform : MonoBehaviour, ISurfaceMotion
    {
        [Tooltip("미는 속도 (m/s, +면 오른쪽)")]
        public float beltSpeed = 3f;

        Renderer _renderer;
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        MaterialPropertyBlock _block;
        float _scroll;

        void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        void Update()
        {
            if (_renderer == null) return;
            _scroll = Mathf.Repeat(_scroll - beltSpeed * Time.deltaTime / Mathf.Max(0.1f, transform.lossyScale.x), 1f);
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(1f, 1f, _scroll, 0f));
            _renderer.SetPropertyBlock(_block);
        }

        public Vector3 GetSurfaceVelocity(Vector3 point) => new Vector3(beltSpeed, 0f, 0f);
    }
}
