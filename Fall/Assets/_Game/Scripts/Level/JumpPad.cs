using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 점프대 (기획서 5장 ✅): 윗면을 밟으면 우산 상태와 상관없이 튀어 오른다.
    /// 세기는 단계(1~7) — 높이는 씬의 JumpPadManager(튜닝 에셋)가 정한다. 단계가 높을수록 높이 (BALANCE.md 2번).
    /// 판정은 PlayerController가 바닥 접촉으로 한다. 여기는 높이와 눌리는 모양만.
    /// </summary>
    public class JumpPad : MonoBehaviour
    {
        [Tooltip("세기 단계 1(약함) ~ 7(셈). 높이는 JumpPadManager에서")]
        [Range(1, JumpPadTuning.LevelCount)]
        public int level = 3;

        [Tooltip("JumpPadManager가 없을 때만 쓰는 높이 (m)")]
        public float height = 8f;

        Vector3 _baseScale;
        float _squash;

        void Awake() => _baseScale = transform.localScale;

        void Start() => ApplyLevelColor();

#if UNITY_EDITOR
        // 인스펙터에서 단계를 바꾸면 색도 바로 (씬에 JumpPadManager가 있을 때)
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) ApplyLevelColor(); };
#endif

        /// <summary>단계 색을 이 점프대에만 칠한다 (재질은 그대로, MaterialPropertyBlock). 매니저 · 튜닝이 없으면 재질 색 그대로</summary>
        public void ApplyLevelColor()
        {
            var mgr = JumpPadManager.Instance != null ? JumpPadManager.Instance : FindAnyObjectByType<JumpPadManager>();
            if (mgr == null || mgr.tuning == null) return;
            var mpb = new MaterialPropertyBlock();
            Color c = mgr.tuning.ColorOf(level);
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>지금 튀어 오르는 높이 (m)</summary>
        public float Height => JumpPadManager.TryHeight(level, out float h) ? h : height;

        /// <summary>중력 가속도 g (m/s^2, 양수)에서 Height까지 오르는 위쪽 속도</summary>
        public float LaunchSpeed(float g) => Mathf.Sqrt(2f * Mathf.Max(0.01f, g) * Mathf.Max(0f, Height));

        public void NotifyBounced() => _squash = 1f;

        void Update()
        {
            if (_squash <= 0f) return;
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 5f);
            float k = Mathf.Sin(_squash * Mathf.PI) * 0.25f;
            transform.localScale = new Vector3(_baseScale.x * (1f + k * 0.3f), _baseScale.y * (1f - k), _baseScale.z);
        }
    }
}
