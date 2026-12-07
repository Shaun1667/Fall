using Carrot.Input;
using Carrot.Player;
using UnityEngine;

namespace Carrot.CameraSystem
{
    /// <summary>
    /// 측면 고정 시점 카메라 (Pop CameraFollow와 같은 방식). 회전 없이 -Z 쪽에서 +Z를 바라보며 토끼를 SmoothDamp로 따라간다.
    /// W/S를 누르는 동안 시점이 위/아래로 lookDistance까지 움직이고, 떼면 부드럽게 원위치.
    /// 떨어지는 속도가 빠를수록 조금 아래를, 솟을 때는 조금 위를 비춘다 (기획서 2장 🆕).
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public CameraTuning tuning;

        Vector3 _followVelocity;
        float _lookOffset;
        float _lookReturnVelocity;
        float _lead;
        float _leadVelocity;
        float _appliedLook;
        PlayerController _player;
        int _snapFrames;

        public float LookOffset => _lookOffset;

        void Start()
        {
            transform.rotation = Quaternion.identity;
            _player = target != null ? target.GetComponent<PlayerController>() : null;
            if (_player != null) _player.Teleported += OnTeleported;
            SnapToTarget();
        }

        void OnDestroy()
        {
            if (_player != null) _player.Teleported -= OnTeleported;
        }

        void OnTeleported(Vector3 _)
        {
            _snapFrames = 2;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null || tuning == null) return;
            _followVelocity = Vector3.zero;
            _lead = 0f;
            _leadVelocity = 0f;
            _appliedLook = _lookOffset;
            transform.position = target.position + new Vector3(0f, tuning.offsetY + _lookOffset, -tuning.distance);
        }

        void LateUpdate()
        {
            if (target == null || tuning == null) return;
            float dt = Time.deltaTime;

            float look = GameInput.LookY;
            if (Mathf.Abs(look) > 0.01f)
            {
                _lookReturnVelocity = 0f;
                _lookOffset = Mathf.MoveTowards(_lookOffset, look * tuning.lookDistance, tuning.lookSpeed * dt);
            }
            else _lookOffset = Mathf.SmoothDamp(_lookOffset, 0f, ref _lookReturnVelocity, tuning.lookReturnSmoothTime);

            if (_snapFrames > 0)
            {
                _snapFrames--;
                SnapToTarget();
                return;
            }

            float vy = _player != null && !_player.IsGrounded ? _player.Velocity.y : 0f;
            float leadTarget = Mathf.Clamp(vy * tuning.leadPerSpeed, -tuning.maxLead, tuning.maxLead);
            _lead = Mathf.SmoothDamp(_lead, leadTarget, ref _leadVelocity, tuning.leadSmoothTime);

            Vector3 followPos = target.position + new Vector3(0f, tuning.offsetY + _lead, -tuning.distance);
            Vector3 current = transform.position - new Vector3(0f, _appliedLook, 0f);
            Vector3 smoothed = Vector3.SmoothDamp(current, followPos, ref _followVelocity, tuning.followSmoothTime);
            _appliedLook = _lookOffset;
            transform.SetPositionAndRotation(smoothed + new Vector3(0f, _appliedLook, 0f), Quaternion.identity);
        }
    }
}
