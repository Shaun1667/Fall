using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 씬의 모든 점프대 세기를 한곳에서 (단계 1~7 → 높이). 인스펙터에서 단계별 높이 · 색 · 전체 배율을 고치면
    /// 실행 중에도 다음 튕김부터 바로 바뀐다. 값은 tuning 에셋에 저장된다.
    /// 매니저가 없으면 점프대는 자기 fallbackHeight를 쓴다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class JumpPadManager : MonoBehaviour
    {
        public static JumpPadManager Instance { get; private set; }

        [Tooltip("단계별 높이 · 색 (Assets/_Game/Tuning/JumpPadTuning.asset)")]
        public JumpPadTuning tuning;

        void OnEnable() => Instance = this;
        void OnDisable() { if (Instance == this) Instance = null; }

        static JumpPadManager Find()
        {
            if (Instance != null) return Instance;
#if UNITY_2023_1_OR_NEWER
            Instance = FindAnyObjectByType<JumpPadManager>();
#else
            Instance = FindObjectOfType<JumpPadManager>();
#endif
            return Instance;
        }

        /// <summary>단계 높이 (m). 매니저 · 튜닝이 없으면 false</summary>
        public static bool TryHeight(int level, out float height)
        {
            var m = Find();
            if (m != null && m.tuning != null) { height = m.tuning.Height(level); return true; }
            height = 0f;
            return false;
        }

        /// <summary>단계로 튕긴 뒤 다른 점프대를 무시하는 오르기 시간 비율. 매니저 · 튜닝이 없으면 기본값</summary>
        public static float IgnoreRiseShare(int level)
        {
            var m = Find();
            return m != null && m.tuning != null ? m.tuning.IgnoreRiseShare(level) : JumpPadTuning.DefaultIgnoreRiseShare;
        }

        /// <summary>씬의 점프대마다 단계 색을 칠한다 (인스펙터에서 색을 바꿨을 때)</summary>
        public void ApplyColors()
        {
            if (tuning == null) return;
#if UNITY_2023_1_OR_NEWER
            var pads = FindObjectsByType<JumpPad>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var pads = FindObjectsOfType<JumpPad>(true);
#endif
            foreach (var p in pads) p.ApplyLevelColor();
        }
    }
}
