using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 시소 발판 (기획서 5장): 토끼가 올라선 쪽으로 기울어지고, 내려가면 천천히 수평으로 돌아온다.
    /// 기울기 = 가운데에서 떨어진 거리 비율 × maxAngle. 키네마틱 Rigidbody + MoveRotation, 위의 토끼는 회전 점속도로 함께 움직인다.
    /// 2026-12-07 사용자 "시소는 지금보다 각도가 더 기울어지게 하고 … 서서히 기울어지게": 최대 28° → 40°,
    /// 일정 속도로 바로 기울던 것을 SmoothDamp로 — 천천히 기울기 시작해 빨라졌다가 목표 앞에서 느려진다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SeesawPlatform : MonoBehaviour, ISurfaceMotion, IStandable
    {
        [Tooltip("최대 기울기 (도)")]
        public float maxAngle = 40f;
        [Tooltip("올라섰을 때 목표 기울기까지 걸리는 대략의 시간 (s) — 클수록 서서히")]
        public float tiltSmoothTime = 0.9f;
        [Tooltip("기우는 최고 속도 (도/s)")]
        public float tiltMaxSpeed = 60f;
        [Tooltip("아무도 없을 때 수평으로 돌아오는 대략의 시간 (s)")]
        public float returnSmoothTime = 1.4f;
        [Tooltip("수평으로 돌아오는 최고 속도 (도/s)")]
        public float returnMaxSpeed = 25f;

        Rigidbody _rb;
        Quaternion _base;
        float _angle;
        float _omegaZ;
        float _angVel; // SmoothDamp 속도 (도/s)
        float _halfLength = 1f;
        bool _stoodThisStep;
        Vector3 _standPoint;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _base = transform.rotation;
            _halfLength = Mathf.Max(0.5f, transform.lossyScale.x * 0.5f);
        }

        public void OnStood(Vector3 worldPoint)
        {
            _stoodThisStep = true;
            _standPoint = worldPoint;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float target = 0f;
            float smooth = returnSmoothTime, maxSpeed = returnMaxSpeed;
            if (_stoodThisStep)
            {
                // 가운데에서 오른쪽이면 오른쪽이 내려가게 (Z 음수 회전)
                float side = Mathf.Clamp((_standPoint.x - _rb.position.x) / _halfLength, -1f, 1f);
                target = -side * maxAngle;
                smooth = tiltSmoothTime; maxSpeed = tiltMaxSpeed;
            }
            _stoodThisStep = false;
            float next = Mathf.SmoothDamp(_angle, target, ref _angVel, Mathf.Max(0.01f, smooth), maxSpeed, dt);
            _omegaZ = (next - _angle) * Mathf.Deg2Rad / dt;
            _angle = next;
            _rb.MoveRotation(_base * Quaternion.Euler(0f, 0f, _angle));
        }

        public Vector3 GetSurfaceVelocity(Vector3 point)
        {
            Vector3 r = point - _rb.position;
            return new Vector3(-_omegaZ * r.y, _omegaZ * r.x, 0f);
        }
    }
}
