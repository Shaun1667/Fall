using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 깜빡이는 발판 (기획서 5장 ✅): visibleTime 보임 → warnTime 깜빡임(경고) → hiddenTime 사라짐, 반복.
    /// 사라지면 콜라이더도 꺼져 위의 토끼는 떨어진다. phase로 발판마다 박자를 어긋나게 둔다.
    /// offbeat = 완전 엇박 (2026-12-07 사용자 "깜빡이는 발판이랑 완전 엇박으로 작동하는 깜빡이는 점프대"): 같은 시간 · phase의 보통 발판이
    /// 사라지는 순간 나타나고(hiddenTime 동안, 끝 warnTime은 깜빡임), 발판이 다시 나타나는 순간 사라진다.
    /// </summary>
    public class BlinkingPlatform : MonoBehaviour
    {
        [Tooltip("보이는 시간 (s)")]
        public float visibleTime = 2f;
        [Tooltip("사라지기 전 깜빡이는 시간 (s)")]
        public float warnTime = 0.5f;
        [Tooltip("사라져 있는 시간 (s)")]
        public float hiddenTime = 1.5f;
        [Tooltip("박자 어긋남 (0~1)")]
        [Range(0f, 1f)] public float phase;
        [Tooltip("깜빡임 빠르기 (초당 번)")]
        public float blinkRate = 8f;
        [Tooltip("완전 엇박: 같은 시간 · phase의 보통 깜빡이 발판이 사라져 있는 동안만 나타난다")]
        public bool offbeat;

        Collider[] _colliders;
        Renderer[] _renderers;
        bool _solid = true;

        /// <summary>지금 밟을 수 있는가</summary>
        public bool Solid => _solid;

        void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        void FixedUpdate()
        {
            float pt = PhaseTime(Time.fixedTime);
            bool solid = offbeat ? pt >= visibleTime + warnTime : pt < visibleTime + warnTime;
            if (solid == _solid) return;
            _solid = solid;
            foreach (var c in _colliders) if (c != null) c.enabled = solid;
        }

        void Update()
        {
            float t = PhaseTime(Time.time);
            bool show;
            if (offbeat)
            {
                float period = visibleTime + warnTime + hiddenTime;
                if (t < visibleTime + warnTime) show = false;
                else if (t < period - warnTime) show = true;
                else show = Mathf.Repeat((t - (period - warnTime)) * blinkRate, 1f) < 0.5f;
            }
            else if (t < visibleTime) show = true;
            else if (t < visibleTime + warnTime) show = Mathf.Repeat((t - visibleTime) * blinkRate, 1f) < 0.5f;
            else show = false;
            foreach (var r in _renderers) if (r != null && r.enabled != show) r.enabled = show;
        }

        float PhaseTime(float t)
        {
            float period = visibleTime + warnTime + hiddenTime;
            return period > 0.01f ? Mathf.Repeat(t + phase * period, period) : 0f;
        }
    }
}
