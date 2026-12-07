using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 도는 발판 (기획서 5장).
    /// Spin = 가운데 축(Z)으로 계속 회전 (풍차 날개 · 물레방아 · 도는 원판).
    /// Flip = holdTime 동안 가만히 있다가 flipTime 동안 180° 뒤집힘 (뒤집히는 발판). 뒤집히기 전 warnTime 동안 흔들려 알려 준다.
    /// 키네마틱 Rigidbody + MoveRotation. 위에 선 토끼는 회전 점속도(ω × r)로 함께 움직인다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class RotatingPlatform : MonoBehaviour, ISurfaceMotion
    {
        public enum Mode { Spin, Flip }

        public Mode mode = Mode.Spin;
        [Tooltip("Spin: 초당 각도 (도, +면 반시계)")]
        public float degreesPerSecond = 30f;
        [Tooltip("Flip: 뒤집히기 전 가만히 있는 시간 (s)")]
        public float holdTime = 2.5f;
        [Tooltip("Flip: 180° 도는 데 걸리는 시간 (s)")]
        public float flipTime = 0.5f;
        [Tooltip("Flip: 뒤집히기 직전 흔들리는 시간 (s)")]
        public float warnTime = 0.6f;
        [Tooltip("박자 어긋남 (0~1)")]
        [Range(0f, 1f)] public float phase;

        Rigidbody _rb;
        Quaternion _base;
        float _omegaZ; // rad/s, 이번 스텝

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _base = transform.rotation;
            _rb.rotation = _base * Quaternion.Euler(0f, 0f, AngleAt(Time.fixedTime));
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float a0 = AngleAt(Time.fixedTime);
            float a1 = AngleAt(Time.fixedTime + dt);
            _omegaZ = Mathf.DeltaAngle(a0, a1) * Mathf.Deg2Rad / dt;
            _rb.MoveRotation(_base * Quaternion.Euler(0f, 0f, a1));
        }

        /// <summary>시각 t의 Z 각도 (도)</summary>
        public float AngleAt(float t)
        {
            if (mode == Mode.Spin)
            {
                float cycle = Mathf.Abs(degreesPerSecond) > 0.01f ? 360f / Mathf.Abs(degreesPerSecond) : 1f;
                return degreesPerSecond * (t + phase * cycle);
            }
            float period = holdTime + flipTime;
            if (period <= 0.01f) return 0f;
            float local = Mathf.Repeat(t + phase * period * 2f, period * 2f); // 두 번 뒤집혀야 제자리
            int half = local < period ? 0 : 1;
            float inHalf = local - half * period;
            float baseAngle = half * 180f;
            if (inHalf < holdTime)
            {
                // 뒤집히기 직전 흔들림 (보이는 경고, 각도 ±3°)
                float warnStart = holdTime - warnTime;
                if (inHalf > warnStart && warnTime > 0f)
                    return baseAngle + Mathf.Sin((inHalf - warnStart) * 40f) * 3f;
                return baseAngle;
            }
            float k = Mathf.Clamp01((inHalf - holdTime) / Mathf.Max(0.01f, flipTime));
            k = k * k * (3f - 2f * k);
            return baseAngle + 180f * k;
        }

        public Vector3 GetSurfaceVelocity(Vector3 point)
        {
            Vector3 r = point - _rb.position;
            return new Vector3(-_omegaZ * r.y, _omegaZ * r.x, 0f);
        }
    }
}
