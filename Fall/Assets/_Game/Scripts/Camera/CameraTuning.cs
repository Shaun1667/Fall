using UnityEngine;

namespace Carrot.CameraSystem
{
    /// <summary>측면 추적 카메라 튜닝 값 (BALANCE.md 3번). Pop CameraTuning + 속도 앞보기.</summary>
    [CreateAssetMenu(menuName = "Carrot Drop/Camera Tuning", fileName = "CameraTuning")]
    public class CameraTuning : ScriptableObject
    {
        [Header("추적")]
        [Tooltip("토끼와의 Z 거리 (카메라는 -Z 쪽에서 +Z를 바라봄)")]
        public float distance;
        [Tooltip("토끼 위쪽 시야 여유 (m)")]
        public float offsetY;
        [Tooltip("추적 SmoothDamp 시간 (s)")]
        public float followSmoothTime;

        [Header("W/S 시점 이동 (Pop과 같음)")]
        [Tooltip("W/S로 이동할 수 있는 최대 거리 (m)")]
        public float lookDistance;
        [Tooltip("W/S를 누르는 동안 시점이 움직이는 속도 (m/s)")]
        public float lookSpeed;
        [Tooltip("W/S를 떼면 원위치로 돌아오는 SmoothDamp 시간 (s)")]
        public float lookReturnSmoothTime;

        [Header("속도 앞보기 (떨어질 때 아래, 솟을 때 위)")]
        [Tooltip("위아래 속도 1 m/s당 시점을 옮기는 거리 (m)")]
        public float leadPerSpeed;
        [Tooltip("앞보기 최대 거리 (m)")]
        public float maxLead;
        [Tooltip("앞보기 SmoothDamp 시간 (s)")]
        public float leadSmoothTime;
    }
}
