using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 가시 덩굴 · 벌집 (기획서 5장 ✅): 트리거. 닿으면 우산이 뒤집혀 착지할 때까지 펼 수 없다 (PlayerController.FlipUmbrella).
    /// 단단한 벽이 아니라 지나가는 영역이다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UmbrellaHazard : MonoBehaviour
    {
        [Tooltip("켜면 이 영역 안에 있는 동안은 착지해도 · 언제든 우산을 펼 수 없다 (2026-12-07 사용자 \"Thorns_-18_45 가시 안에서는 항상 우산을 못펼치게\")")]
        public bool blockWhileInside;

        void Reset() => GetComponent<Collider>().isTrigger = true;
        void Awake() => GetComponent<Collider>().isTrigger = true;
    }
}
