using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 황금 당근 모델 + 빛 (보이는 것만). GoldenCarrotVisual 프리팹 루트에 붙어 있고, HeroArt가 실행 시 GoldenCarrot 아래에 만든다.
    /// 돌기 · 위아래 흔들림은 CarrotPickup이 부모를 움직여서 한다. 여기서는 후광(카메라를 보는 판) · 조명 밝기만 숨 쉬듯 바꾼다.
    /// </summary>
    public class GoldenCarrotVisual : MonoBehaviour
    {
        [Tooltip("카메라를 보는 후광 판 (Additive)")]
        public Transform halo;
        public Renderer haloRenderer;
        public Light glowLight;
        [Tooltip("후광 지름 (m)")]
        public float haloSize = 5f;
        [Tooltip("숨 쉬는 폭 (0~1) · 빠르기 (1/s)")]
        [Range(0f, 1f)] public float pulse = 0.18f;
        public float pulseRate = 2.2f;
        public Color haloColor = new Color(1f, 0.82f, 0.25f, 0.75f);
        public float lightIntensity = 14f;
        [Tooltip("후광이 도는 속도 (도/s)")]
        public float haloSpin = 20f;
        [Tooltip("후광을 카메라 반대쪽으로 미는 거리 (m). 당근 모델 뒤에 깔리게")]
        public float haloBack = 1.2f;

        [Tooltip("당근 모델 (비어 있으면 자식 'Model'). 크기는 HeroArt 에셋의 carrotScale")]
        public Transform model;

        MaterialPropertyBlock _block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        float _spin;

        /// <summary>당근 모델 크기 (HeroArt 에셋의 carrotScale)</summary>
        public void SetScale(float carrotScale)
        {
            if (model == null) model = transform.Find("Model");
            if (model != null && carrotScale > 0f) model.localScale = Vector3.one * carrotScale;
        }

        /// <summary>Play를 누르지 않은 에디터 미리보기용 한 장면 (후광은 주어진 카메라 쪽을 본다)</summary>
        public void PoseStatic(Transform facing)
        {
            _spin = 0f;
            Apply(1f, 0f, facing);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            Apply(1f + Mathf.Sin(Time.time * pulseRate) * pulse, Time.deltaTime, cam != null ? cam.transform : null);
        }

        void Apply(float k, float dt, Transform cam)
        {
            if (halo != null)
            {
                _spin += haloSpin * dt;
                Quaternion face = cam != null ? cam.rotation : Quaternion.identity;
                halo.rotation = face * Quaternion.Euler(0f, 0f, _spin);
                halo.position = transform.position + face * Vector3.forward * haloBack;
                Vector3 parentScale = halo.parent != null ? halo.parent.lossyScale : Vector3.one;
                float s = haloSize * k / Mathf.Max(0.0001f, parentScale.x);
                halo.localScale = new Vector3(s, s, s);
            }
            if (haloRenderer != null)
            {
                _block ??= new MaterialPropertyBlock();
                haloRenderer.GetPropertyBlock(_block);
                var c = haloColor; c.a *= Mathf.Clamp01(0.75f + (k - 1f) * 1.5f);
                _block.SetColor(BaseColor, c);
                haloRenderer.SetPropertyBlock(_block);
            }
            if (glowLight != null) glowLight.intensity = lightIntensity * k;
        }
    }
}
