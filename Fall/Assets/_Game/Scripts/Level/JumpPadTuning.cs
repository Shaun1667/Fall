using System;
using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 점프대 1~7단계 점프력 (2026-12-07 사용자 "점프대 종류도 1단계부터 7단계까지 … 각 단계별 점프력은 내가 한번에 조절할 수 있도록").
    /// 에셋 Assets/_Game/Tuning/JumpPadTuning.asset — 씬의 JumpPadManager 인스펙터에서 바로 고친다(씬을 다시 만들어도 값은 에셋에 남는다).
    /// 값은 BALANCE.md 2번.
    /// </summary>
    [CreateAssetMenu(menuName = "Carrot Drop/Jump Pad Tuning", fileName = "JumpPadTuning")]
    public class JumpPadTuning : ScriptableObject
    {
        public const int LevelCount = 7;

        [Serializable]
        public struct Level
        {
            [Tooltip("튀어 오르는 높이 (m)")]
            public float height;
            [Tooltip("점프대 색 (단계 구분)")]
            public Color color;
            [Tooltip("이 단계로 튕긴 뒤, 오르는 시간 중 처음 몇 %(0~1) 동안 다른 점프대를 무시하는가. 0 = 바로 다른 점프대에 튕김, 1 = 꼭대기까지 무시 (2026-12-07 사용자)")]
            [Range(0f, 1f)] public float ignoreRiseShare;
        }

        public const float DefaultIgnoreRiseShare = 0.65f; // 예전 PlayerTuning.padReenableRiseFraction 0.35와 같은 느낌

        [SerializeField, HideInInspector] int dataVersion;

        [Tooltip("모든 단계 높이에 곱하는 배율 — 한 번에 전체를 세게 · 약하게")]
        public float heightScale = 1f;

        [Tooltip("1단계(약함) → 7단계(셈). 높을수록 높게")]
        public Level[] levels = new Level[LevelCount];

        /// <summary>단계(1~7)의 높이 (m), 배율 포함</summary>
        public float Height(int level)
        {
            if (levels == null || levels.Length == 0) return 0f;
            int i = Mathf.Clamp(level, 1, levels.Length) - 1;
            return Mathf.Max(0f, levels[i].height * heightScale);
        }

        /// <summary>단계(1~7)로 튕긴 뒤 다른 점프대를 무시하는 오르기 시간 비율 (0~1)</summary>
        public float IgnoreRiseShare(int level)
        {
            if (levels == null || levels.Length == 0) return DefaultIgnoreRiseShare;
            return Mathf.Clamp01(levels[Mathf.Clamp(level, 1, levels.Length) - 1].ignoreRiseShare);
        }

        // 무시 구간 필드가 생기기 전 에셋: 모든 단계를 기본값으로 채운다 (빈 값 0이면 무시가 사라지므로)
        void OnEnable()
        {
            if (dataVersion >= 1 || levels == null) return;
            for (int i = 0; i < levels.Length; i++) levels[i].ignoreRiseShare = DefaultIgnoreRiseShare;
            dataVersion = 1;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public Color ColorOf(int level)
        {
            if (levels == null || levels.Length == 0) return Color.white;
            return levels[Mathf.Clamp(level, 1, levels.Length) - 1].color;
        }

        static readonly float[] DefaultHeights = { 3f, 5f, 8f, 11f, 15f, 22f, 36f };

        // 단계 색: 1단계 연한 노랑 → 7단계 진한 빨강 (2026-12-07 사용자 "1단계는 연한 노란색 7단계는 진한 빨간색으로 그라데이션")
        static readonly Color[] GradientKeys =
        {
            new Color(1f, 0.95f, 0.55f), // 1 연노랑
            new Color(1f, 0.85f, 0.3f), // 2 노랑
            new Color(1f, 0.68f, 0.15f), // 3 귤색
            new Color(1f, 0.5f, 0.1f), // 4 주황
            new Color(0.95f, 0.3f, 0.08f), // 5 다홍
            new Color(0.8f, 0.12f, 0.06f), // 6 빨강
            new Color(0.55f, 0.02f, 0.03f), // 7 진한 빨강
        };

        /// <summary>단계(1~7)의 기본 그라데이션 색</summary>
        public static Color GradientColor(int level) => GradientKeys[Mathf.Clamp(level, 1, LevelCount) - 1];

        /// <summary>모든 단계 색을 기본 그라데이션으로 (높이는 그대로)</summary>
        public void ResetColorsToGradient()
        {
            for (int i = 0; i < levels.Length; i++) levels[i].color = GradientColor(i + 1);
        }

#if UNITY_EDITOR
        /// <summary>빌더가 처음 만들 때만 (BALANCE 2번 시작 값)</summary>
        public void EditorInit()
        {
            heightScale = 1f;
            levels = new Level[LevelCount];
            for (int i = 0; i < LevelCount; i++) levels[i] = new Level { height = DefaultHeights[i], color = GradientColor(i + 1), ignoreRiseShare = DefaultIgnoreRiseShare };
            dataVersion = 1;
        }
#endif
    }
}
