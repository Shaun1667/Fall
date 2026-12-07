using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 약한 발판 (잎사귀 · 거미줄 · 얇은 얼음, 기획서 4장): 우산을 접고 breakThroughSpeed 이상으로 떨어지면 뚫린다.
    /// 느리게(편 우산) 내려앉으면 선다. 뚫린 뒤 respawnTime 뒤에 다시 생긴다 (갇히지 않게, 다시 올라와도 같은 길).
    /// 잎사귀 위에서 점프하면 사라지고(PlayerController), 계속 밟고 있으면 standBreakTime 뒤 부서진다
    /// (2026-12-07 사용자 "leaf의 경우 점프하면 사라지게" · "잎사귀 그냥 밟고 있으면 1.5초 뒤에 부숴지게").
    /// </summary>
    public class WeakPlatform : MonoBehaviour, IStandable
    {
        [Tooltip("뚫린 뒤 다시 생기는 시간 (s)")]
        public float respawnTime = 4f;
        [Tooltip("계속 밟고 있으면 부서지기까지 시간 (s), 0이면 안 부서짐")]
        public float standBreakTime = 1.5f;

        Collider[] _colliders;
        Renderer[] _renderers;
        bool _broken;
        float _brokenTime;
        float _standStart = -1f;
        float _lastStood = -1f;

        public bool Broken => _broken;

        void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        public void Break()
        {
            if (_broken) return;
            Set(true);
        }

        public void OnStood(Vector3 worldPoint)
        {
            if (_broken || standBreakTime <= 0f) return;
            float now = Time.fixedTime;
            // 한 물리 스텝 넘게 끊겼으면 새로 밟은 것
            if (_lastStood < 0f || now - _lastStood > Time.fixedDeltaTime * 1.5f) _standStart = now;
            _lastStood = now;
            if (now - _standStart >= standBreakTime) Break();
        }

        void FixedUpdate()
        {
            if (_broken && Time.fixedTime - _brokenTime >= respawnTime) Set(false);
        }

        void Set(bool broken)
        {
            _broken = broken;
            _brokenTime = Time.fixedTime;
            _lastStood = -1f;
            foreach (var c in _colliders) if (c != null) c.enabled = !broken;
            foreach (var r in _renderers) if (r != null) r.enabled = !broken;
        }
    }
}
