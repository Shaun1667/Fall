using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 무너지는 발판 (기획서 5장 ✅): 토끼가 밟고 있는 시간이 standLimit만큼 쌓이면 무너진다.
    /// 밟은 시간은 발을 떼도 memoryTime 동안은 그대로 남아, 그 안에 다시 밟으면 이어서 쌓인다 (결정 2026-12-07, 사용자).
    /// memoryTime이 지나도록 안 밟으면 0. 무너진 뒤 respawnTime 뒤에 다시 생긴다. 쌓이는 동안 흔들려 알려 준다.
    /// </summary>
    public class CrumblingPlatform : MonoBehaviour, IStandable
    {
        [Tooltip("이만큼 밟으면 무너진다 (s)")]
        public float standLimit = 1f;
        [Tooltip("발을 뗀 뒤 밟은 시간이 남아 있는 시간 (s)")]
        public float memoryTime = 2f;
        [Tooltip("무너진 뒤 다시 생기는 시간 (s)")]
        public float respawnTime = 3f;
        [Tooltip("흔들림 크기 (m, 보이는 것만)")]
        public float shakeAmount = 0.06f;

        Collider[] _colliders;
        Renderer[] _renderers;
        Transform _visual;
        Vector3 _visualBase;
        float _accumulated;
        float _lastStoodTime = -999f;
        bool _stoodThisStep;
        bool _broken;
        float _brokenTime;

        public float Accumulated => _accumulated;
        public bool Broken => _broken;

        void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _visual = _renderers.Length > 0 ? _renderers[0].transform : null;
            if (_visual != null) _visualBase = _visual.localPosition;
        }

        public void OnStood(Vector3 worldPoint) => _stoodThisStep = true;

        void FixedUpdate()
        {
            float now = Time.fixedTime;
            if (_broken)
            {
                if (now - _brokenTime >= respawnTime) SetBroken(false);
                _stoodThisStep = false;
                return;
            }
            if (_stoodThisStep)
            {
                _accumulated += Time.fixedDeltaTime;
                _lastStoodTime = now;
                if (_accumulated >= standLimit) SetBroken(true);
            }
            else if (_accumulated > 0f && now - _lastStoodTime > memoryTime)
            {
                _accumulated = 0f;
            }
            _stoodThisStep = false;
        }

        void Update()
        {
            if (_visual == null) return;
            if (_broken || _accumulated <= 0f) { _visual.localPosition = _visualBase; return; }
            float k = Mathf.Clamp01(_accumulated / Mathf.Max(0.01f, standLimit));
            float s = shakeAmount * k / Mathf.Max(0.01f, _visual.lossyScale.x);
            _visual.localPosition = _visualBase + new Vector3(Mathf.Sin(Time.time * 60f) * s, 0f, 0f);
        }

        void SetBroken(bool broken)
        {
            _broken = broken;
            _brokenTime = Time.fixedTime;
            _accumulated = 0f;
            foreach (var c in _colliders) if (c != null) c.enabled = !broken;
            foreach (var r in _renderers) if (r != null) r.enabled = !broken;
        }
    }
}
