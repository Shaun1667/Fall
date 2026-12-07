using UnityEngine;

namespace Carrot.Player
{
    /// <summary>
    /// 떨어질 자리 표시 (기획서 2 · 12장): 공중에 있는 동안 토끼 바로 아래 바닥에 작은 원판을 놓는다. 땅 위에서는 숨긴다.
    /// 트리거(상승기류 · 바람 영역)는 무시한다.
    /// </summary>
    public class LandingMarker : MonoBehaviour
    {
        public PlayerController player;
        public Transform marker;
        [Tooltip("최대 탐지 거리 (m)")]
        public float maxDistance = 80f;

        void LateUpdate()
        {
            if (player == null || marker == null) return;
            if (player.IsGrounded)
            {
                if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                return;
            }
            Vector3 origin = player.transform.position + Vector3.down * 0.9f;
            if (Physics.Raycast(origin, Vector3.down, out var hit, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
                marker.position = hit.point + Vector3.up * 0.03f;
            }
            else if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        }
    }
}
