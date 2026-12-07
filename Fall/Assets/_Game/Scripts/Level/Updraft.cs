using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 상승기류 (기획서 5장 ✅): 트리거 영역. 우산을 편 토끼만 riseSpeed까지 위로 올린다 (접은 채로는 영향 없음).
    /// 기류 안에서도 우산을 접을 수 있다(2026-12-07 사용자) — 접으면 바로 떨어진다.
    /// 보이는 잎 · 바람 줄기는 자식 파티클이나 반투명 기둥으로.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Updraft : MonoBehaviour
    {
        [Tooltip("오르는 속도 (m/s)")]
        public float riseSpeed = 8f;

        void Reset() => GetComponent<Collider>().isTrigger = true;
        void Awake() => GetComponent<Collider>().isTrigger = true;
    }
}
