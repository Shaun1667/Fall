using UnityEngine;

namespace Carrot.Player
{
    /// <summary>
    /// 토끼 · 우산 튜닝 값 (BALANCE.md 1번). 코드에는 기본값을 쓰지 않고 이 에셋(Tuning/PlayerTuning.asset)에서 읽는다.
    /// 이동 · 점프 · 중력 시작 값은 Pop에서 사용자가 "딱 좋다"고 한 값과 같다.
    /// </summary>
    [CreateAssetMenu(menuName = "Carrot Drop/Player Tuning", fileName = "PlayerTuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("이동 (Pop과 같음)")]
        [Tooltip("지상 목표 속도 (m/s)")]
        public float moveSpeed;
        [Tooltip("지상 가속/감속 (m/s^2)")]
        public float groundAccel;
        [Tooltip("우산을 접은 공중 A/D 가속 (m/s^2). 입력이 없으면 감속하지 않는다")]
        public float airAccel;

        [Header("점프 / 중력 (Pop과 같음)")]
        [Tooltip("점프 위쪽 속도 (m/s)")]
        public float jumpVelocity;
        [Tooltip("점프로 오르는 중에 Space를 떼면 위쪽 속도에 곱하는 값 (0~1). 작을수록 살짝 누른 숏점프가 낮다. 1이면 높이 조절 없음")]
        [Range(0f, 1f)] public float jumpCutMultiplier;
        [Tooltip("점프 · 점프대로 오르는 동안 점프대를 무시하다가, 위쪽 속도가 처음 속도의 이 비율 아래로 줄면(오르기 마지막 구간) 다시 작용. 0 = 내려올 때부터, 1 = 늘 작용 (2026-12-07 사용자)")]
        [Range(0f, 1f)] public float padReenableRiseFraction = 0.35f;
        [Tooltip("착지 직전에 누른 Space를 기억하는 시간 (s)")]
        public float jumpBufferTime;
        [Tooltip("발판을 벗어난 직후에도 점프를 허용하는 시간 (s). 이 안에 누른 Space는 우산이 아니라 점프")]
        public float coyoteTime;
        [Tooltip("중력 배율. 1 = 기본 중력")]
        public float gravityMultiplier;
        [Tooltip("점프 직후 바닥 판정을 무시하는 시간 (s)")]
        public float groundIgnoreAfterJump;
        [Tooltip("바닥으로 치는 최대 경사 (도)")]
        [Range(0f, 89f)] public float maxGroundSlope;

        [Header("우산 접음 (Closed)")]
        [Tooltip("접은 상태 최고 낙하 속도 (m/s)")]
        public float closedMaxFallSpeed;

        [Header("우산 폄 (Open)")]
        [Tooltip("편 상태 최고 낙하 속도 (m/s)")]
        public float openMaxFallSpeed;
        [Tooltip("접은 최고 속도에서 편 최고 속도까지 줄어드는 시간 (s)")]
        public float openSlowDownTime;
        [Tooltip("편 상태 A/D 없을 때 옆 속도가 줄어드는 감속 (m/s^2)")]
        public float openSideDrag;

        [Header("활강 (우산 폄 + A/D)")]
        [Tooltip("활강 옆 목표 속도 (m/s)")]
        public float glideSideSpeed;
        [Tooltip("활강 옆 가속 (m/s^2)")]
        public float glideAccel;
        [Tooltip("활강 중 최고 낙하 속도 (m/s) — 편 상태보다 조금 빠르게")]
        public float glideMaxFallSpeed;
        [Tooltip("활강 때 우산이 기우는 각도 (도, 보이는 것만)")]
        public float glideTiltDegrees;

        [Header("상승기류")]
        [Tooltip("상승기류 안에서 위쪽 속도로 맞추는 가속 (m/s^2). 오르는 속도는 기류마다 Updraft.riseSpeed")]
        public float updraftAccel;

        [Header("약한 발판 뚫기")]
        [Tooltip("우산을 접고 이 속도(m/s) 이상으로 떨어지면 약한 발판을 뚫는다")]
        public float breakThroughSpeed;
    }
}
