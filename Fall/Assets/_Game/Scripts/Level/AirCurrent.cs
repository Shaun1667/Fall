using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 옆바람 · 폭포 (기획서 3 · 7장): 트리거 영역. 우산을 편 토끼에게만 acceleration을 더한다 (접으면 영향 없음).
    /// 폭포는 아래쪽 acceleration + extraFallSpeed(편 우산의 최고 낙하 속도를 이만큼 올림)로 "짓누른다".
    /// 폭포 안에서는 우산과 상관없이 점프도 약해진다(waterfallJumpScale). 접은 채로도 더 빨리 떨어진다(waterfallClosed*).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AirCurrent : MonoBehaviour
    {
        [Tooltip("편 우산에 더하는 가속 (m/s^2). 옆바람 = x, 폭포 = -y")]
        public Vector3 acceleration = new Vector3(-6f, 0f, 0f);
        [Tooltip("편 우산 최고 낙하 속도에 더하는 값 (m/s). 폭포용")]
        public float extraFallSpeed;
        [Tooltip("아래로 미는 바람(폭포, acceleration.y < 0) 안에서 점프 속도에 곱하는 값 — 점프 높이는 이 값의 제곱 (2026-12-07 사용자 \"폭포에서는 점프도 잘 안되게\")")]
        [Range(0f, 1f)] public float waterfallJumpScale = 0.55f;

        [Tooltip("폭포 안에서 우산을 접었을 때 중력에 곱하는 값 (2026-12-07 사용자 \"폭포 안에서는 일반 낙하속도도 빨라지게\")")]
        public float waterfallClosedGravityScale = 1.5f;
        [Tooltip("폭포 안에서 우산을 접었을 때 최고 낙하 속도에 더하는 값 (m/s)")]
        public float waterfallClosedExtraFallSpeed = 8f;

        public bool IsWaterfall => acceleration.y < 0f;
        public float ClosedGravityScale => IsWaterfall ? waterfallClosedGravityScale : 1f;
        public float ClosedExtraFallSpeed => IsWaterfall ? waterfallClosedExtraFallSpeed : 0f;

        /// <summary>이 바람 안에서 점프 속도에 곱하는 값. 폭포(아래로 미는 바람)만 1보다 작다.</summary>
        public float JumpScale => acceleration.y < 0f ? waterfallJumpScale : 1f;

        void Reset() => GetComponent<Collider>().isTrigger = true;
        void Awake() => GetComponent<Collider>().isTrigger = true;
    }
}
