using UnityEngine;

namespace Carrot.Level
{
    /// <summary>
    /// 움직이는 발판 (기획서 5장): 좌우 · 위아래로 오가거나(PingPong, 시작 위치 ↔ 시작 + offset) 원을 그리며 돈다(Circle, 관람차 — 발판은 기울지 않음).
    /// 키네마틱 Rigidbody를 FixedUpdate에서 MovePosition으로 옮기고, 위에 선 토끼는 GetSurfaceVelocity로 함께 움직인다.
    /// 박자는 Time.fixedTime + phase로 정해져 매번 같다 (외워서 깰 수 있게).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MovingPlatform : MonoBehaviour, ISurfaceMotion
    {
        public enum Mode { PingPong, Circle }

        public Mode mode = Mode.PingPong;
        [Tooltip("PingPong: 시작 위치에서 반대쪽 끝까지의 거리 (월드, z 무시). Circle: x = 반지름")]
        public Vector3 offset = new Vector3(8f, 0f, 0f);
        [Tooltip("PingPong: 가는 시간 + 돌아오는 시간 (멈춤 제외, s). Circle: 원 한 바퀴 시간 (s)")]
        public float period = 6f;
        [Tooltip("박자 어긋남 (0~1, 한 바퀴(멈춤 포함) 중 시작 위치) — 여러 개를 엇갈리게 할 때")]
        [Range(0f, 1f)] public float phase;
        [Tooltip("Circle: 시계 방향으로 도는가")]
        public bool clockwise;

        [Header("PingPong 타이밍 (2026-12-07 사용자: Inspector에서 정하게)")]
        [Tooltip("시작 위치에서 멈춰 있는 시간 (s)")]
        [Min(0f)] public float waitAtStart;
        [Tooltip("반대쪽 끝(시작 + offset)에서 멈춰 있는 시간 (s)")]
        [Min(0f)] public float waitAtEnd;
        [Tooltip("가는 시간 : 돌아오는 시간 비율 (0.5 = 같음, 0.2 = 빨리 가고 천천히 돌아옴). 두 시간의 합 = period")]
        [Range(0.05f, 0.95f)] public float goShare = 0.5f;
        [Tooltip("끝에서 부드럽게 느려지는가 (끄면 일정한 속도)")]
        public bool smooth = true;

        /// <summary>한 바퀴 전체 시간 = period(가고 오는 시간) + 양 끝에서 멈추는 시간</summary>
        public float CycleTime => mode == Mode.PingPong ? period + waitAtStart + waitAtEnd : period;

        Rigidbody _rb;
        Vector3 _origin;
        Vector3 _velocity;

        public Vector3 Origin => _origin;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _origin = transform.position;
            _rb.position = Evaluate(Time.fixedTime);
            transform.position = _rb.position;
        }

        void FixedUpdate()
        {
            Vector3 next = Evaluate(Time.fixedTime + Time.fixedDeltaTime);
            _velocity = (next - _rb.position) / Time.fixedDeltaTime;
            _rb.MovePosition(next);
        }

        /// <summary>시각 t의 위치</summary>
        public Vector3 Evaluate(float t)
        {
            float cycle = CycleTime;
            float p = cycle > 0.01f ? Mathf.Repeat(t / cycle + phase, 1f) : 0f;
            if (mode == Mode.Circle)
            {
                float a = p * Mathf.PI * 2f * (clockwise ? -1f : 1f);
                float r = Mathf.Max(0.1f, offset.x);
                // 시작(p=0)은 원의 맨 아래
                return _origin + new Vector3(Mathf.Sin(a) * r, r - Mathf.Cos(a) * r, 0f);
            }
            // 시작에서 멈춤 → 가기 → 끝에서 멈춤 → 돌아오기 (기다림이 0이고 goShare 0.5 · smooth면 예전 코사인 움직임과 같다)
            float tc = p * cycle;
            float goT = Mathf.Max(0.01f, period * goShare), backT = Mathf.Max(0.01f, period - goT);
            float k;
            if (tc < waitAtStart) k = 0f;
            else if ((tc -= waitAtStart) < goT) k = Ease(tc / goT);
            else if ((tc -= goT) < waitAtEnd) k = 1f;
            else k = 1f - Ease(Mathf.Clamp01((tc - waitAtEnd) / backT));
            Vector3 o = offset; o.z = 0f;
            return _origin + o * k;
        }

        float Ease(float x) => smooth ? 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI) : x;

        public Vector3 GetSurfaceVelocity(Vector3 point) => _velocity;
    }
}
