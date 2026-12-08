using UnityEngine;

namespace Carrot.Player
{
    /// <summary>
    /// 토끼 모델 · 우산 모델 (보이는 것만, PlayerController 상태만 읽는다). RabbitModel 프리팹 루트에 붙어 있고,
    /// HeroArt가 실행 시 Rabbit 아래에 프리팹을 만들어 Init을 부른다(씬은 고치지 않는다). 그레이박스 렌더러는 끄기만 한다.
    /// - Animator 상태(Locomotion · Air · Fall · Float · Flail · Land)를 코드에서 CrossFade로 고른다. 컨트롤러에는 전환이 없다.
    /// - 우산은 한 메시의 블렌드 셰이프(Closed · Flipped)로 펴고 접고 뒤집는다. 접으면 손에 들고, 펴거나 뒤집히면 머리 위로 올려 두 손(IK)으로 잡는다.
    /// - 예전 RabbitVisual은 그대로 돈다(빨간 X를 그린다). X가 새 우산을 따라가도록 그레이박스 Umbrella 위치만 옮겨 준다.
    /// 이동 · 물리 · 캡슐은 건드리지 않는다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class RabbitModelVisual : MonoBehaviour
    {
        [Header("참조 (프리팹 안)")]
        public Animator animator;
        [Tooltip("돌리는 뿌리 (모델의 부모). 바라보는 방향 · 착지 찌그러짐")]
        public Transform modelRoot;
        public Transform umbrella;
        public SkinnedMeshRenderer umbrellaRenderer;

        [Header("몸")]
        [Tooltip("옆을 볼 때 몸의 Y 회전 (도). 90 = 완전히 옆, 180 = 카메라 쪽. 왼쪽은 좌우 대칭")]
        public float sideYaw = 105f;
        [Tooltip("우산을 펴고 떠 있을 때의 Y 회전 (도)")]
        public float floatYaw = 135f;
        [Tooltip("돌아서는 속도 (도/s)")]
        public float turnSpeed = 900f;
        [Tooltip("Speed 파라미터가 따라가는 시간 (s)")]
        public float speedDamp = 0.04f;
        [Tooltip("상태 사이 섞는 시간 (s)")]
        public float crossFade = 0.12f;
        [Tooltip("이보다 빨리 떨어지면(m/s, 음수) 점프 자세 대신 낙하 자세")]
        public float fallVSpeed = -7f;
        [Tooltip("바닥 판정이 잠깐 끊겨도 이 시간 동안은 서 있는 것으로 본다 (s)")]
        public float airborneDelay = 0.06f;

        [Header("착지")]
        [Tooltip("공중에 이만큼 있다가 내리면 착지 동작 (s)")]
        public float landMinAirTime = 0.35f;
        [Tooltip("착지 동작 길이 (s). 움직이면 바로 끊긴다")]
        public float landTime = 0.28f;
        [Tooltip("착지 순간 납작해지는 정도 (0 = 없음)")]
        [Range(0f, 0.5f)] public float landSquash = 0.22f;
        public float landSquashTime = 0.22f;

        [Header("우산")]
        [Tooltip("펴고 접는 데 걸리는 시간 (s, 보이는 것만)")]
        public float morphTime = 0.1f;
        [Tooltip("편 우산 손잡이(손) 자리 (토끼 가운데 기준 m: x = 화면에서 바라보는 쪽, y = 위, z = 깊이(음수 = 카메라 쪽)). 얼굴을 가리지 않게 가슴 앞")]
        public Vector3 overheadGrip = new Vector3(0.36f, 0.16f, -0.1f);
        [Tooltip("접은 우산을 손에 들 때 뒤로 눕히는 각도 (도). 0 = 똑바로 위")]
        public float carryTilt = 55f;
        [Tooltip("접은 우산: 손 뼈에서 손잡이까지 (모델 기준 m: x 오른쪽 · y 위 · z 앞)")]
        public Vector3 carryOffset = new Vector3(0f, -0.02f, 0.05f);
        [Tooltip("활강 중 누른 쪽으로 기우는 각도 (도). 0 이하면 PlayerTuning.glideTiltDegrees")]
        public float glideTiltDegrees = 0f;
        [Tooltip("뒤집혔을 때 우산이 흔들리는 각도 (도) · 빠르기 (1/s)")]
        public float flipWobbleDegrees = 10f;
        public float flipWobbleRate = 17f;
        [Tooltip("뒤집힌 우산이 기운 각도 (도, 몸 뒤쪽으로)")]
        public float flipLean = 18f;
        [Tooltip("왼손도 손잡이를 잡는 정도 (떠 있을 때)")]
        [Range(0f, 1f)] public float leftHandHold = 1f;
        [Tooltip("왼손 자리: 오른손에서 손잡이 축을 따라 아래로 (m)")]
        public float leftHandDrop = 0.1f;
        [Tooltip("빨간 X 자리: 손잡이에서 우산 축을 따라 위로 (m)")]
        public float blockedXHeight = 0.85f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int JumpTId = Animator.StringToHash("JumpT");
        static readonly int Locomotion = Animator.StringToHash("Locomotion");
        static readonly int Air = Animator.StringToHash("Air");
        static readonly int Fall = Animator.StringToHash("Fall");
        static readonly int Float = Animator.StringToHash("Float");
        static readonly int Flail = Animator.StringToHash("Flail");
        static readonly int Land = Animator.StringToHash("Land");

        PlayerController _player;
        RabbitVisual _legacy;
        Transform _rightHand;
        int _state;
        float _facing = 1f;
        float _yaw;
        float _airTime, _landTimer, _squashTimer = 99f;
        float _open, _openVel, _flip, _flipVel, _tilt;
        bool _wasGrounded = true;
        int _closedShape = -1, _flippedShape = -1;
        Vector3 _gripWorld;
        Quaternion _overheadRot = Quaternion.identity;
        Vector3 _modelBaseScale = Vector3.one;

        /// <summary>지금 Animator 상태 이름 (확인용)</summary>
        public string StateName =>
            _state == Locomotion ? "Locomotion" : _state == Air ? "Air" : _state == Fall ? "Fall" :
            _state == Float ? "Float" : _state == Flail ? "Flail" : _state == Land ? "Land" : "?";
        /// <summary>우산 편 정도 0~1 · 뒤집힌 정도 0~1 (확인용)</summary>
        public float Open => _open;
        public float Flip => _flip;

        public void Init(PlayerController player, RabbitVisual legacy)
        {
            _player = player;
            _legacy = legacy;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                _rightHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                var relay = animator.GetComponent<RabbitIKRelay>();
                if (relay == null) relay = animator.gameObject.AddComponent<RabbitIKRelay>();
                relay.owner = this;
            }
            if (modelRoot != null) _modelBaseScale = modelRoot.localScale;
            if (umbrellaRenderer != null && umbrellaRenderer.sharedMesh != null)
            {
                _closedShape = umbrellaRenderer.sharedMesh.GetBlendShapeIndex("Closed");
                _flippedShape = umbrellaRenderer.sharedMesh.GetBlendShapeIndex("Flipped");
            }
            _yaw = sideYaw;
            _state = Locomotion;
            HideGraybox();
            ComputeOverhead(0f);
            ApplyUmbrella();
        }

        /// <summary>토끼 · 우산 크기 (HeroArt 에셋의 rabbitScale · umbrellaScale). 모델(Animator) · 우산 오브젝트의 로컬 배율만 바꾼다.</summary>
        public void SetScales(float rabbitScale, float umbrellaScale)
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null && rabbitScale > 0f) animator.transform.localScale = Vector3.one * rabbitScale;
            if (umbrella != null && umbrellaScale > 0f) umbrella.localScale = Vector3.one * umbrellaScale;
        }

        /// <summary>
        /// Play를 누르지 않은 에디터 미리보기용 한 장면: 오른쪽을 보고 Idle 첫 프레임, 우산은 접어 어깨에.
        /// Init과 달리 그레이박스 · 예전 RabbitVisual은 건드리지 않는다(씬 값을 바꾸지 않게). Update는 에디터에서 돌지 않는다.
        /// </summary>
        public void PoseStatic(PlayerController player, AnimationClip idle)
        {
            _player = player;
            _legacy = null;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                if (idle != null) idle.SampleAnimation(animator.gameObject, 0f);
                _rightHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            }
            if (umbrellaRenderer != null && umbrellaRenderer.sharedMesh != null)
            {
                _closedShape = umbrellaRenderer.sharedMesh.GetBlendShapeIndex("Closed");
                _flippedShape = umbrellaRenderer.sharedMesh.GetBlendShapeIndex("Flipped");
            }
            _facing = 1f;
            _yaw = sideYaw;
            _open = _flip = _tilt = 0f;
            if (modelRoot != null) modelRoot.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            ComputeOverhead(0f);
            ApplyUmbrella();
        }


        // 그레이박스(몸 · 귀 · 스카프 · 우산 · 막대)의 렌더러만 끈다. 오브젝트 · RabbitVisual은 그대로 둔다.
        void HideGraybox()
        {
            if (_player == null) return;
            foreach (var r in _player.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.IsChildOf(transform)) continue;
                r.enabled = false;
            }
        }

        void Update()
        {
            if (_player == null || animator == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 v = _player.Velocity;
            bool grounded = _player.IsGrounded;
            if (grounded) _airTime = 0f; else _airTime += dt;
            bool animGrounded = grounded || (_airTime < airborneDelay && v.y < 1f);

            if (Mathf.Abs(_player.MoveInput) > 0.01f) _facing = Mathf.Sign(_player.MoveInput);
            float moveSpeed = _player.tuning != null ? _player.tuning.moveSpeed : 6f;
            float jumpV = _player.tuning != null ? Mathf.Max(0.1f, _player.tuning.jumpVelocity) : 10f;
            // 달리기 동작은 입력이 아니라 실제 속도(서 있는 발판 기준)를 따른다 — 벽에 막히거나 움직이는 발판에 가만히 타고 있으면 서 있는 동작
            float speed = animGrounded ? Mathf.Min(_player.SurfaceRelativeSpeedX, moveSpeed) : 0f;
            if (speed < 0.15f) speed = 0f;

            // 착지: 공중에 오래 있다가 내린 순간
            if (animGrounded && !_wasGrounded)
            {
                if (_lastAirTime >= landMinAirTime)
                {
                    _landTimer = landTime;
                    _squashTimer = 0f;
                }
            }
            if (!animGrounded) _lastAirTime = _airTime;
            _wasGrounded = animGrounded;
            if (_landTimer > 0f)
            {
                _landTimer -= dt;
                if (!animGrounded || speed > 0.5f) _landTimer = 0f;
            }
            _squashTimer += dt;

            bool flipped = _player.UmbrellaFlipped;
            int want;
            if (animGrounded) want = _landTimer > 0f ? Land : Locomotion;
            else if (flipped) want = Flail;
            else if (_player.UmbrellaOpen) want = Float;
            else if (v.y < fallVSpeed) want = Fall;
            else if (_state == Fall && v.y < fallVSpeed * 0.5f) want = Fall;
            else want = Air;

            if (want != _state)
            {
                _state = want;
                if (want == Land) animator.CrossFadeInFixedTime(want, 0.05f, 0, 0f);
                else animator.CrossFadeInFixedTime(want, crossFade, 0);
            }
            animator.SetFloat(SpeedId, speed, speedDamp, dt);
            animator.SetFloat(JumpTId, Mathf.Clamp(Mathf.InverseLerp(jumpV, -jumpV, v.y), 0f, 0.999f));

            // 바라보는 방향: 카메라 쪽(180도)을 거쳐 돈다
            float baseYaw = _state == Float || _state == Flail ? floatYaw : sideYaw;
            float targetYaw = _facing > 0f ? baseYaw : 360f - baseYaw;
            _yaw = Mathf.MoveTowards(_yaw, targetYaw, turnSpeed * dt);

            _open = Mathf.SmoothDamp(_open, _player.UmbrellaOpen ? 1f : 0f, ref _openVel, morphTime);
            _flip = Mathf.SmoothDamp(_flip, flipped ? 1f : 0f, ref _flipVel, morphTime);
            float maxTilt = glideTiltDegrees > 0f ? glideTiltDegrees : (_player.tuning != null ? _player.tuning.glideTiltDegrees : 22f);
            float tiltTarget = _player.UmbrellaOpen ? -_player.MoveInput * maxTilt : 0f;
            _tilt = Mathf.MoveTowards(_tilt, tiltTarget, 120f * dt);

            ComputeOverhead(Time.time);
        }

        float _lastAirTime;

        // 머리 위 우산 자리 (뼈와 상관없이 토끼 기준). IK가 이 자리를 쓴다.
        void ComputeOverhead(float time)
        {
            if (_player == null) return;
            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            _gripWorld = _player.transform.position + new Vector3(_facing * overheadGrip.x, overheadGrip.y, overheadGrip.z);
            float wobble = _flip > 0.01f ? Mathf.Sin(time * flipWobbleRate) * flipWobbleDegrees * _flip : 0f;
            // 화면(Z축) 기울기: 활강 기울기 + 뒤집힘 흔들림. 뒤집히면 몸 뒤쪽으로 조금 눕는다.
            float lean = flipLean * _flip * _facing;
            _overheadRot = Quaternion.Euler(0f, 0f, _tilt + wobble + lean) * yawRot;
        }

        void LateUpdate()
        {
            if (_player == null) return;
            if (modelRoot != null)
            {
                modelRoot.localRotation = Quaternion.Euler(0f, _yaw, 0f);
                float k = landSquash > 0f && _squashTimer < landSquashTime
                    ? Mathf.Sin(Mathf.Clamp01(_squashTimer / landSquashTime) * Mathf.PI) * landSquash : 0f;
                modelRoot.localScale = Vector3.Scale(_modelBaseScale, new Vector3(1f + k * 0.5f, 1f - k, 1f + k * 0.5f));
            }
            ApplyUmbrella();
        }

        void ApplyUmbrella()
        {
            if (umbrella == null) return;
            float up = Mathf.Clamp01(Mathf.Max(_open, _flip));
            if (umbrellaRenderer != null)
            {
                if (_closedShape >= 0) umbrellaRenderer.SetBlendShapeWeight(_closedShape, 100f * (1f - up));
                if (_flippedShape >= 0) umbrellaRenderer.SetBlendShapeWeight(_flippedShape, 100f * Mathf.Clamp01(_flip));
            }

            Quaternion modelRot = modelRoot != null ? modelRoot.rotation : transform.rotation;
            Vector3 carryPos = _rightHand != null ? _rightHand.position + modelRot * carryOffset : _gripWorld;
            Quaternion carryRot = modelRot * Quaternion.Euler(-carryTilt, 0f, 0f);
            float s = Mathf.SmoothStep(0f, 1f, up);
            umbrella.SetPositionAndRotation(Vector3.Lerp(carryPos, _gripWorld, s), Quaternion.Slerp(carryRot, _overheadRot, s));

            // 빨간 X(RabbitVisual)가 새 우산 위에 뜨도록 그레이박스 우산 자리만 옮긴다
            if (_legacy != null && _legacy.umbrella != null)
                _legacy.umbrella.position = umbrella.position + umbrella.up * blockedXHeight;
        }

        /// <summary>Animator의 IK 단계 (RabbitIKRelay가 부른다): 우산을 든 만큼 손을 손잡이로</summary>
        public void OnIK()
        {
            if (animator == null || !animator.isHuman) return;
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Max(_open, _flip)));
            Vector3 axis = _overheadRot * Vector3.up;
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, up);
            animator.SetIKPosition(AvatarIKGoal.RightHand, _gripWorld);
            float left = up * leftHandHold * Mathf.Clamp01(_open);   // 뒤집히면 왼손은 놓고 허우적
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, left);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, _gripWorld - axis * leftHandDrop);
        }
    }

    /// <summary>Animator가 붙은 오브젝트에서 OnAnimatorIK를 받아 RabbitModelVisual로 넘긴다.</summary>
    public class RabbitIKRelay : MonoBehaviour
    {
        public RabbitModelVisual owner;
        void OnAnimatorIK(int layerIndex)
        {
            if (owner != null) owner.OnIK();
        }
    }
}
