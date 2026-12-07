using UnityEngine;

namespace Carrot.Player
{
    /// <summary>
    /// 그레이박스 토끼 · 우산 모양 (보이는 것만, PlayerController 상태만 읽는다).
    /// 몸은 이동 방향을 바라보고(body x 스케일 뒤집기), 우산은 펴면 넓고 납작하게 · 접으면 가는 막대로,
    /// 활강 중에는 누른 쪽으로 기울고, 못 펴는 동안(뒤집힘 · 우산 금지 가시 안)은 우산 위에 빨간 X가 뜬다(flipUpsideDown을 켜면 예전처럼 뒤집혀 붉게). 상승기류에서 잠기면 노란 테두리 색.
    /// </summary>
    public class RabbitVisual : MonoBehaviour
    {
        public PlayerController player;
        public Transform body;
        public Transform umbrella;
        public Renderer umbrellaRenderer;
        [Tooltip("편 우산 크기 (로컬 스케일)")]
        public Vector3 openScale = new Vector3(2.2f, 0.45f, 2.2f);
        [Tooltip("접은 우산 크기 (로컬 스케일)")]
        public Vector3 closedScale = new Vector3(0.35f, 0.9f, 0.35f);
        [Tooltip("펴고 접는 데 걸리는 시간 (s, 보이는 것만)")]
        public float morphTime = 0.12f;
        public float glideTiltDegrees = 22f;
        public Color normalColor = new Color(1f, 0.82f, 0.2f);
        public Color lockedColor = new Color(1f, 0.6f, 0.1f);
        public Color flippedColor = new Color(0.85f, 0.2f, 0.2f);

        [Header("못 펴는 표시 (2026-12-07 사용자 \"안펼쳐지는 모습을 우산에 빨간색으로 X표시 하는걸로\")")]
        [Tooltip("뒤집힘 · 우산 금지 가시 안: 우산 위에 빨간 X를 띄운다")]
        public bool showBlockedX = true;
        [Tooltip("예전 모습(위아래 뒤집기 + 붉은 우산)도 함께 쓸지")]
        public bool flipUpsideDown;
        public Color blockedXColor = new Color(0.95f, 0.08f, 0.08f);
        [Tooltip("X 크기 (m, 한 획 길이)")]
        public float blockedXSize = 1.1f;
        [Tooltip("X 획 두께 (m)")]
        public float blockedXThickness = 0.16f;
        [Tooltip("우산 중심에서 X 위치 (로컬)")]
        public Vector3 blockedXOffset = new Vector3(0f, 0f, -0.6f);

        Transform _x;
        Renderer[] _xRenderers;

        float _open;
        float _openVel;
        float _tilt;
        float _facing = 1f;
        MaterialPropertyBlock _block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void LateUpdate()
        {
            if (player == null) return;
            float dt = Time.deltaTime;

            if (Mathf.Abs(player.MoveInput) > 0.01f) _facing = Mathf.Sign(player.MoveInput);
            if (body != null)
            {
                var s = body.localScale;
                s.x = Mathf.Abs(s.x) * _facing;
                body.localScale = s;
            }

            if (umbrella == null) return;
            _open = Mathf.SmoothDamp(_open, player.UmbrellaOpen ? 1f : 0f, ref _openVel, morphTime);
            umbrella.localScale = Vector3.Lerp(closedScale, openScale, _open);

            float tiltTarget = player.UmbrellaOpen ? -player.MoveInput * glideTiltDegrees : 0f;
            _tilt = Mathf.MoveTowards(_tilt, tiltTarget, 120f * dt);
            bool blocked = player.UmbrellaFlipped;
            float flip = blocked && flipUpsideDown ? 180f : 0f;
            umbrella.localRotation = Quaternion.Euler(0f, 0f, _tilt + flip);

            if (umbrellaRenderer != null)
            {
                _block ??= new MaterialPropertyBlock();
                Color c = blocked && flipUpsideDown ? flippedColor : player.UmbrellaLocked ? lockedColor : normalColor;
                umbrellaRenderer.GetPropertyBlock(_block);
                _block.SetColor(BaseColor, c);
                umbrellaRenderer.SetPropertyBlock(_block);
            }

            UpdateBlockedX(blocked && showBlockedX);
        }

        /// <summary>우산 위 빨간 X (획 두 개, 실행 시 만든다). 우산 크기 · 기울기를 따르지 않고 화면에 똑바로.</summary>
        void UpdateBlockedX(bool show)
        {
            if (_x == null)
            {
                if (!show) return;
                _x = new GameObject("BlockedX (runtime)").transform;
                _x.SetParent(transform, false);
                _xRenderers = new Renderer[2];
                for (int i = 0; i < 2; i++)
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = "Stroke" + i;
                    Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(_x, false);
                    bar.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 45f : -45f);
                    var r = bar.GetComponent<Renderer>();
                    if (umbrellaRenderer != null) r.sharedMaterial = umbrellaRenderer.sharedMaterial;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _xRenderers[i] = r;
                }
            }
            _x.gameObject.SetActive(show);
            if (!show) return;
            _x.position = umbrella.position + blockedXOffset;
            _x.rotation = Quaternion.identity;
            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < _xRenderers.Length; i++)
            {
                _xRenderers[i].transform.localScale = new Vector3(blockedXSize, blockedXThickness, blockedXThickness);
                _xRenderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColor, blockedXColor);
                _xRenderers[i].SetPropertyBlock(_block);
            }
        }
    }
}
