using Carrot.Game;
using Carrot.Player;
using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 황금 당근 (뽑으면 클리어). 트리거에 토끼가 닿으면 RunManager에 알리고 사라진다.
    /// 일반 당근 수집은 2026-12-07 사용자 "당근 먹는거 없어도 돼 빼줘"로 뺐다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CarrotPickup : MonoBehaviour
    {
        Vector3 _basePos;

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            _basePos = transform.position;
        }

        void Update()
        {
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2f + _basePos.x) * 0.15f);
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var run = RunManager.Instance;
            if (run != null)
            {
                run.Clear();
            }
            gameObject.SetActive(false);
        }
    }
}
