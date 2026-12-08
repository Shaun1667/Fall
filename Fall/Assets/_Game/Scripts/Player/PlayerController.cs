using System;
using Carrot.Input;
using Carrot.Level;
using UnityEngine;

namespace Carrot.Player
{
    /// <summary>
    /// 토끼. Rigidbody 캡슐, 측면 한 평면(XY)에서 움직인다 (Pop PlayerController와 같은 바닥 판정 · 점프 버퍼 · 코요테).
    /// 입력은 Update에서 읽고 물리는 FixedUpdate에서 적용한다. 중력은 직접 넣는다(useGravity 끔, × gravityMultiplier).
    ///
    /// 우산 (기획서 2 · 4 · 5장, 2026-12-07 사용자 결정):
    /// - 공중에서 Space를 누르고 있는 동안 펴지고, 떼면 접힌다.
    /// - 점프(또는 점프대)할 때 누르고 있던 Space로는 펴지지 않는다 — 한 번 떼야 다시 펼 수 있다(_umbrellaArmed).
    ///   땅 위에서 누르고 있던 Space도 같다.
    /// - 편 채 A/D = 활강 (옆으로 빠르게, 조금 더 빨리 떨어짐). 따로 누르는 키 없음.
    /// - 상승기류(Updraft) 안에서도 Space를 떼면 우산이 접힌다(2026-12-07 사용자 — 전에는 기류 안에서 잠김). 편 동안만 기류가 올린다.
    /// - 가시 · 벌집(UmbrellaHazard)에 닿으면 우산이 뒤집혀(UmbrellaFlipped) 착지할 때까지 펼 수 없다.
    /// - 기절 · 낙사 · 체크포인트 없음. 어떤 속도로 착지해도 정상 착지.
    /// 점프대(JumpPad)는 우산 상태와 상관없이 정한 높이로 튀어 오르게 한다 — 윗면을 밟거나 옆 · 아래에서 닿아도. 발판은 위에서만 단단하다 — 아래 · 옆에서 뚫고 지나가고 위에서 떨어지면 선다(바깥 벽 Wall_ 제외).
    /// 접은 채 breakThroughSpeed 이상으로 떨어지면 약한 발판(WeakPlatform)을 뚫는다.
    /// 서 있는 발판이 ISurfaceMotion이면 그 표면 속도를 이동에 더해 함께 움직이고, IStandable이면 OnStood를 알린다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        public PlayerTuning tuning;

        Rigidbody _rb;
        CapsuleCollider _col;
        PhysicsMaterial _noFriction;

        // 입력 (Update에서 채움)
        float _moveInput;
        bool _jumpHeld;
        float _jumpBufferTimer;
        bool _controlLocked;

        // 바닥 판정 (지난 물리 스텝의 접촉)
        bool _groundContactThisStep;
        Vector3 _groundNormalThisStep = Vector3.up;
        Collider _groundColliderThisStep;
        Vector3 _groundPointThisStep;
        bool _isGrounded;
        Vector3 _groundNormal = Vector3.up;
        Collider _groundCollider;
        Collider _lastGroundCollider; // 코요테 점프 때도 밟고 있던 발판을 알게
        Vector3 _groundPoint;
        float _surfaceVelocityX; // 서 있는 발판의 X 속도 (마지막 물리 스텝, 공중이면 0) — 보이는 것(달리기 동작)용
        float _coyoteTimer;
        float _groundIgnoreTimer;

        // 트리거 · 장치 (지난 물리 스텝)
        JumpPad _padThisStep;
        JumpPad _sidePad;          // 옆 · 아래에서 닿은 점프대 (다음 스텝에 튕김)
        JumpPad _lastSidePad;      // 같은 점프대에 연달아 튕기지 않게
        float _lastSidePadTime = -1f;
        const float SidePadCooldown = 0.4f;
        float _riseReenableSpeed; // 위쪽 속도가 이 값 아래로 줄면 다른 점프대가 다시 작용 (내려오거나 착지하면 0 = 늘 작용)
        Updraft _updraftThisStep;
        Vector3 _currentAccelThisStep;
        float _currentJumpScaleThisStep = 1f; // 폭포 안 점프 약화 (가장 센 것)
        float _currentExtraFallThisStep;
        bool _noUmbrellaThisStep;                   // 이번 스텝 우산 금지 영역 안 (blockWhileInside 가시)
        bool _inNoUmbrellaZone;                     // 마지막 스텝 결과 — 보이는 모습(UmbrellaFlipped)용, 나가면 바로 풀림
        float _currentClosedGravityThisStep = 1f;   // 폭포 안 접은 우산 중력 배율
        float _currentClosedExtraFallThisStep;      // 폭포 안 접은 우산 최고 낙하 속도 더하기
        bool _inUpdraft;

        // 우산
        bool _umbrellaOpen;
        bool _umbrellaArmed;
        bool _umbrellaFlipped;
        bool _bouncing;
        bool _jumpRising; // 점프로 오르는 중 (Space를 떼면 깎을 수 있음)

        PlayerState _state = PlayerState.Falling;

        public PlayerState State => _state;
        public bool IsGrounded => _isGrounded;
        public Vector3 Velocity => _rb != null ? _rb.linearVelocity : Vector3.zero;
        public Rigidbody Body => _rb;
        /// <summary>A/D 입력 (-1~1)</summary>
        public float MoveInput => _moveInput;
        public bool UmbrellaOpen => _umbrellaOpen;
        /// <summary>가시 · 벌집으로 우산이 뒤집혔는가 (착지하면 풀림)</summary>
        // 우산 금지 가시 안에서는 착지해도 뒤집힌 모습 그대로 (2026-12-07 사용자 "땅에 한번 착지하면 우산이 접힌 모습으로 나와")
        public bool UmbrellaFlipped => _umbrellaFlipped || _inNoUmbrellaZone;
        /// <summary>기류 안 우산 잠금은 없앴다(2026-12-07) — HUD · 색 코드가 쓰던 이름이라 늘 false로 둔다.</summary>
        public bool UmbrellaLocked => false;
        /// <summary>활강 중인가 (편 우산 + A/D)</summary>
        public bool Gliding => _umbrellaOpen && !_isGrounded && Mathf.Abs(_moveInput) > 0.01f;
        public bool ControlLocked => _controlLocked;
        /// <summary>서 있는 발판을 기준으로 한 좌우 속력 (m/s, 0 이상). 벽에 막혀 있거나 움직이는 발판에 가만히 타고 있으면 0. 보이는 것만 읽는다.</summary>
        public float SurfaceRelativeSpeedX => Mathf.Abs(Velocity.x - _surfaceVelocityX);

        public event Action<PlayerState, PlayerState> StateChanged;
        public event Action Jumped;
        public event Action Landed;
        public event Action UmbrellaOpened;
        public event Action UmbrellaClosed;
        public event Action Bounced;
        public event Action UmbrellaFlippedEvent;
        public event Action<Vector3> Teleported;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<CapsuleCollider>();
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.sleepThreshold = 0f;
            _noFriction = new PhysicsMaterial("RabbitNoFriction (runtime)")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            _col.sharedMaterial = _noFriction;
        }

        void Update()
        {
            if (tuning == null || GameInput.GameplayBlocked) return;
            if (_controlLocked)
            {
                _moveInput = 0f;
                _jumpHeld = false;
                _jumpBufferTimer = 0f;
                return;
            }
            _moveInput = GameInput.MoveX;
            _jumpHeld = GameInput.JumpHeld;
            if (GameInput.JumpPressed) _jumpBufferTimer = tuning.jumpBufferTime;
            else if (_jumpBufferTimer > 0f) _jumpBufferTimer -= Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (tuning == null) return;
            float dt = Time.fixedDeltaTime;
            float g = -Physics.gravity.y * tuning.gravityMultiplier;

            // 1) 바닥 판정 확정
            bool wasGrounded = _isGrounded;
            if (_groundIgnoreTimer > 0f)
            {
                _groundIgnoreTimer -= dt;
                _isGrounded = false;
            }
            else _isGrounded = _groundContactThisStep;
            _groundNormal = _isGrounded ? _groundNormalThisStep : Vector3.up;
            _groundCollider = _isGrounded ? _groundColliderThisStep : null;
            if (_groundCollider != null) _lastGroundCollider = _groundCollider;
            _groundPoint = _groundPointThisStep;
            _groundContactThisStep = false;
            _groundColliderThisStep = null;
            _groundNormalThisStep = Vector3.up;
            if (_isGrounded) _coyoteTimer = tuning.coyoteTime;
            else if (_coyoteTimer > 0f) _coyoteTimer -= dt;

            JumpPad pad = _isGrounded ? _padThisStep : null; // 튕긴 직후(바닥 무시 중) 남은 접촉으로 두 번 튕기지 않게
            _padThisStep = null;
            // 옆(· 아래)에서 점프대에 닿아도 튕긴다 (2026-12-07 사용자 "점프대에 옆에서 닿았을 때에도 작동하게")
            if (pad == null && _sidePad != null) pad = _sidePad;
            _sidePad = null;
            Updraft updraft = _updraftThisStep;
            _updraftThisStep = null;
            Vector3 currentAccel = _currentAccelThisStep;
            float currentExtraFall = _currentExtraFallThisStep;
            _currentAccelThisStep = Vector3.zero;
            _currentExtraFallThisStep = 0f;
            float closedGravity = _currentClosedGravityThisStep, closedExtraFall = _currentClosedExtraFallThisStep;
            _currentClosedGravityThisStep = 1f; _currentClosedExtraFallThisStep = 0f;
            float jumpScale = _currentJumpScaleThisStep;
            _currentJumpScaleThisStep = 1f;
            bool noUmbrella = _noUmbrellaThisStep; // 우산 금지 영역 (UmbrellaHazard.blockWhileInside) 안
            _noUmbrellaThisStep = false;
            _inNoUmbrellaZone = noUmbrella;
            _inUpdraft = updraft != null;

            if (_isGrounded)
            {
                if (!wasGrounded) Landed?.Invoke();
                _bouncing = false;
                _umbrellaFlipped = false; // 착지하면 뒤집힘이 풀린다
                if (_umbrellaOpen) SetUmbrella(false);
                if (_jumpHeld) _umbrellaArmed = false; // 땅에서 누른 Space는 펴기로 이어지지 않는다
            }
            if (!_jumpHeld) _umbrellaArmed = true;

            Vector3 v = _rb.linearVelocity;

            // 2) 서 있는 발판
            Vector3 surf = Vector3.zero;
            if (_isGrounded && _groundCollider != null)
            {
                var motion = _groundCollider.GetComponentInParent<ISurfaceMotion>();
                if (motion != null) surf = motion.GetSurfaceVelocity(_groundPoint);
                var standable = _groundCollider.GetComponentInParent<IStandable>();
                standable?.OnStood(_groundPoint);
            }

            _surfaceVelocityX = surf.x;

            // 3) 점프대 (우산 상태와 상관없이 정한 높이로)
            //    이전 점프 · 튕김으로 아직 힘차게 오르는 중이면 점프대가 작용하지 않는다 — 덮어쓰지 않게.
            //    다만 오르기 마지막 구간과 내려올 때는 다시 작용. 무시 구간은 점프대 단계별(JumpPadManager 인스펙터 "무시 구간"), 일반 점프는 PlayerTuning.padReenableRiseFraction
            //    (2026-12-07 사용자 "이전 점프의 힘이 남아있으면 점프대 작용이 안되도록" · "끝까지 적용하지는 말고 끝에 어느정도는 다른 발판 적용이 되도록").
            //    상승기류로 오르는 것은 점프가 아니라 해당 없음.
            if (_isGrounded || v.y <= 0f) _riseReenableSpeed = 0f;
            if (pad != null && _riseReenableSpeed > 0f && v.y > _riseReenableSpeed) pad = null;
            if (pad != null)
            {
                v.y = pad.LaunchSpeed(g);
                // 오르는 시간 중 처음 share 동안 무시 → 속도가 처음의 (1 - share) 아래로 줄면 다시 작용 (중력이 일정하면 속도는 시간에 비례해 준다)
                // share 1(100 %)이면 0이 되어 "늘 작용"으로 읽히므로 아주 작은 양수로 — 꼭대기(vy ≤ 0)까지 무시
                _riseReenableSpeed = Mathf.Max(1e-4f, v.y * (1f - JumpPadManager.IgnoreRiseShare(pad.level)));
                Launch();
                Bounced?.Invoke();
                pad.NotifyBounced();
                _bouncing = true;
                _jumpRising = false;
            }
            // 4) 점프 (버퍼 + 코요테)
            else if (_jumpBufferTimer > 0f && (_isGrounded || _coyoteTimer > 0f))
            {
                v.y = tuning.jumpVelocity * jumpScale + Mathf.Max(0f, surf.y); // 폭포 안에서는 약하게
                _riseReenableSpeed = v.y * tuning.padReenableRiseFraction;
                Launch();
                _jumpRising = true;
                // 잎사귀(약한 발판)에서 점프하면 잎사귀가 사라진다 (2026-12-07 사용자 "leaf의 경우 점프하면 사라지게")
                var from = _groundCollider != null ? _groundCollider : _lastGroundCollider;
                if (from != null) from.GetComponentInParent<WeakPlatform>()?.Break();
                Jumped?.Invoke();
            }
            // 4a) 점프 높이 조절: 오르는 중에 Space를 떼면 위쪽 속도를 jumpCutMultiplier배로 깎는다
            //     (꾹 누르면 롱점프, 살짝 누르면 숏점프 — 2026-12-07 사용자). 점프대에는 쓰지 않는다.
            else if (_jumpRising)
            {
                if (_isGrounded || v.y <= 0f) _jumpRising = false;
                else if (!_jumpHeld)
                {
                    v.y *= tuning.jumpCutMultiplier;
                    _jumpRising = false;
                }
            }

            // 5) 우산 펴기 / 접기 (공중만)
            if (!_isGrounded)
            {
                // 상승기류 안에서도 Space를 떼면 접힌다 (2026-12-07 사용자 "상승기류 에서도 우산 접을 수 있게" — 전에는 기류 안에서 잠김)
                bool want = !_umbrellaFlipped && !noUmbrella && _jumpHeld && _umbrellaArmed;
                if (want != _umbrellaOpen) SetUmbrella(want);
            }

            // 6) 좌우
            if (_isGrounded)
            {
                float rel = v.x - surf.x;
                rel = Mathf.MoveTowards(rel, _moveInput * tuning.moveSpeed, tuning.groundAccel * dt);
                v.x = rel + surf.x;
                if (surf.y < 0f && v.y > surf.y) v.y = surf.y; // 내려가는 발판에서 뜨지 않게
            }
            else if (_umbrellaOpen)
            {
                if (Mathf.Abs(_moveInput) > 0.01f)
                    v.x = Mathf.MoveTowards(v.x, _moveInput * tuning.glideSideSpeed, tuning.glideAccel * dt);
                else
                    v.x = Mathf.MoveTowards(v.x, 0f, tuning.openSideDrag * dt);
            }
            else if (Mathf.Abs(_moveInput) > 0.01f)
            {
                float target = _moveInput * tuning.moveSpeed;
                bool sameDirFaster = Mathf.Sign(v.x) == Mathf.Sign(target) && Mathf.Abs(v.x) >= Mathf.Abs(target);
                if (!sameDirFaster) v.x = Mathf.MoveTowards(v.x, target, tuning.airAccel * dt);
            }

            // 7) 위아래: 상승기류 / 중력 / 바람 / 낙하 속도 제한
            if (!_isGrounded && _umbrellaOpen && _inUpdraft)
            {
                v.y = Mathf.MoveTowards(v.y, updraft.riseSpeed, tuning.updraftAccel * dt);
            }
            else
            {
                // 우산을 펴서 최고 낙하 속도까지 줄이는 동안은 중력을 더하지 않는다 — 그래야 openSlowDownTime(0.3초) 안에 정확히 줄어든다
                float openLimit = (Mathf.Abs(_moveInput) > 0.01f ? tuning.glideMaxFallSpeed : tuning.openMaxFallSpeed) + currentExtraFall;
                bool slowing = !_isGrounded && _umbrellaOpen && v.y < -openLimit;
                if (!slowing) v.y -= g * (_umbrellaOpen ? 1f : closedGravity) * dt; // 폭포 안 접은 우산은 더 세게
            }
            if (!_isGrounded && _umbrellaOpen) v += currentAccel * dt;

            if (!_isGrounded)
            {
                float maxFall;
                if (_umbrellaOpen)
                {
                    maxFall = (Mathf.Abs(_moveInput) > 0.01f ? tuning.glideMaxFallSpeed : tuning.openMaxFallSpeed) + currentExtraFall;
                    if (v.y < -maxFall)
                    {
                        float decel = (tuning.closedMaxFallSpeed - tuning.openMaxFallSpeed) / Mathf.Max(0.01f, tuning.openSlowDownTime);
                        v.y = Mathf.MoveTowards(v.y, -maxFall, decel * dt);
                    }
                }
                else
                {
                    maxFall = tuning.closedMaxFallSpeed + closedExtraFall;
                    if (v.y < -maxFall) v.y = -maxFall;
                }
            }

            // 8) 약한 발판 뚫기 (접은 채 빠르게 떨어질 때, 닿기 전에 미리 깬다)
            if (!_umbrellaOpen && v.y <= -tuning.breakThroughSpeed) BreakWeakBelow(-v.y * dt + 0.3f);

            v.z = 0f;
            _rb.linearVelocity = v;

            if (_bouncing && v.y <= 0f) _bouncing = false;

            // 9) 발판은 위에서만 단단하다 — 아래 · 옆에서는 뚫고 지나가고, 위에서 떨어지면 그 위에 선다
            //    (2026-12-07 사용자 "그냥 무조건 아래에서는 위로 뚫고 올라갈 수 있게 해줘 위에서는 아래로 못내려가고" · "옆에서도 뚫리게 해줘").
            //    바깥 벽(이름 Wall_)과 지금 밟고 있는 발판은 그대로.
            if (v.y > 0.01f) PassThroughAbove(v.y * dt * 2f + 0.2f);
            PassThroughSides(Mathf.Abs(v.x) * dt + 0.15f);
            RestorePassThrough(v.y);

            UpdateState();
        }

        // ---- 한쪽 발판: 아래 · 옆에서 뚫고 지나가기, 위에서는 선다 ----
        readonly System.Collections.Generic.List<Collider> _passThrough = new System.Collections.Generic.List<Collider>();
        readonly RaycastHit[] _upHits = new RaycastHit[16];

        /// <summary>토끼 위쪽에 있는 단단한 콜라이더(밑면이 토끼 가운데보다 위 — 바깥 벽 · 발밑 점프대는 제외)와의 충돌을 잠시 끈다.</summary>
        void PassThroughAbove(float distance)
        {
            float half = _col.height * 0.5f - _col.radius;
            Vector3 c = _rb.position + _col.center;
            Vector3 p1 = c + Vector3.up * half, p2 = c - Vector3.up * half;
            int n = Physics.CapsuleCastNonAlloc(p1, p2, _col.radius * 0.98f, Vector3.up, _upHits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var other = _upHits[i].collider;
                if (other == null || other == _col || other.isTrigger || _passThrough.Contains(other)) continue;
                if (other.attachedRigidbody == _rb) continue;
                // 옆 벽 · 발밑은 그대로. 기운(회전한) 발판은 바운딩 박스 밑이 토끼보다 낮아도 실제로는 머리 위에서 닿으므로,
                // 캐스트가 닿은 점이 몸 가운데보다 위면 뚫는다 (2026-12-07 사용자 "7단계 무시구간 100인데 중간에 자꾸 멈춰" — 기운 점프대 밑면에 부딪혀 미끄러짐)
                var hit = _upHits[i];
                bool above = hit.distance > 0f ? hit.point.y > c.y : other.bounds.min.y >= c.y;
                if (!above) continue;
                Physics.IgnoreCollision(_col, other, true);
                _passThrough.Add(other);
            }
        }

        readonly Collider[] _sideHits = new Collider[24];

        /// <summary>
        /// 토끼 발 자리(가운데 · 양옆)에서 그 발판의 윗면 높이. 발 자리 위에 발판이 없으면(옆에 있음) 발판 맨 위 높이.
        /// 기운 시소도 토끼가 선 자리의 실제 윗면을 쓴다.
        /// </summary>
        float SurfaceTopAt(Collider other) => SurfaceTopAt(other, out _);

        float SurfaceTopAt(Collider other, out bool overSurface)
        {
            Bounds b = other.bounds;
            float best = float.NegativeInfinity;
            float x = _rb.position.x, z = _rb.position.z, r = _col.radius * 0.7f;
            for (int k = -1; k <= 1; k++)
            {
                var ray = new Ray(new Vector3(x + k * r, b.max.y + 0.5f, z), Vector3.down);
                if (other.Raycast(ray, out var hit, b.size.y + 1f) && hit.point.y > best) best = hit.point.y;
            }
            overSurface = !float.IsNegativeInfinity(best);
            return overSurface ? best : b.max.y;
        }

        /// <summary>발이 그 발판 윗면보다 아래면(아래 · 옆에서 다가옴) 뚫고 지나갈 대상. 바깥 벽 · 밟고 있는 발판 · 오목 메시는 제외.</summary>
        bool ShouldPass(Collider other, float feet)
        {
            if (other == null || other == _col || other.isTrigger) return false;
            if (other.attachedRigidbody == _rb) return false;
            if (other == _groundCollider) return false;
            if (other.name.StartsWith("Wall_")) return false;
            if (other is MeshCollider mc && !mc.convex) return false;
            return feet < SurfaceTopAt(other) - PassBelowTop;
        }

        const float PassBelowTop = 0.1f;   // 발이 윗면보다 이만큼 아래여야 뚫는다 (위에서 내려앉는 건 막지 않게)
        const float PassAboveClear = 0.3f; // 오르며 뚫은 발판은 발이 윗면보다 이만큼 위에 가야 충돌을 되돌린다
        const float LandAssist = 0.35f;    // 뚫던 발판에서 발이 윗면보다 이만큼 아래까지면, 오르기가 끝날 때 윗면에 올려 세운다

        /// <summary>옆 · 아래에서 닿을 듯한 발판(윗면이 발보다 높은 것)과의 충돌을 끈다.</summary>
        void PassThroughSides(float margin)
        {
            float half = _col.height * 0.5f - _col.radius;
            Vector3 c = _rb.position + _col.center;
            float feet = c.y - _col.height * 0.5f;
            Vector3 p1 = c + Vector3.up * half, p2 = c - Vector3.up * half;
            int n = Physics.OverlapCapsuleNonAlloc(p1, p2, _col.radius + margin, _sideHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var other = _sideHits[i];
                if (!ShouldPass(other, feet)) continue;
                CheckSidePad(other, p1, p2);
                if (_passThrough.Contains(other)) continue;
                Physics.IgnoreCollision(_col, other, true);
                _passThrough.Add(other);
            }
        }

        /// <summary>옆 · 아래에서 실제로 닿은(몸 캡슐과 0.05 m 안) 점프대면 다음 스텝에 튕기게 한다. 같은 점프대는 SidePadCooldown 동안 한 번만.</summary>
        void CheckSidePad(Collider other, Vector3 p1, Vector3 p2)
        {
            var pad = other.GetComponentInParent<JumpPad>();
            if (pad == null) return;
            if (pad == _lastSidePad && Time.fixedTime - _lastSidePadTime < SidePadCooldown) return;
            Vector3 mid = (p1 + p2) * 0.5f;
            Vector3 cp = other.ClosestPoint(mid);
            // 캡슐 선분에서 cp까지 거리
            Vector3 seg = p1 - p2;
            float t = Mathf.Clamp01(Vector3.Dot(cp - p2, seg) / Mathf.Max(1e-6f, seg.sqrMagnitude));
            float dist = (cp - (p2 + seg * t)).magnitude;
            if (dist > _col.radius + 0.05f) return;
            _sidePad = pad;
            _lastSidePad = pad;
            _lastSidePadTime = Time.fixedTime;
        }

        /// <summary>
        /// 꺼 둔 충돌을 되돌린다.
        /// - 발이 윗면 높이 이상이면 되돌린다 → 그 위에 선다.
        /// - 오르기가 끝났는데(vy ≤ 2) 발이 윗면보다 LandAssist 안쪽 아래면, 윗면에 올려 세우고 되돌린다
        ///   (꼭대기에서 발이 살짝 덜 올라가 발판 속에 남아 아래로 빠지던 현상 — 2026-12-07 사용자 "가끔씩 발판을 뚫고 아래로 추락").
        /// - 그 밖에 발판 속이거나 아직 옆 · 아래에 붙어 있으면 그대로, 멀어지면 되돌린다.
        /// </summary>
        void RestorePassThrough(float vy)
        {
            if (_passThrough.Count == 0) return;
            float half = _col.height * 0.5f - _col.radius;
            Vector3 c = _rb.position + _col.center;
            float feet = c.y - _col.height * 0.5f;
            for (int i = _passThrough.Count - 1; i >= 0; i--)
            {
                var other = _passThrough[i];
                if (other == null) { _passThrough.RemoveAt(i); continue; }
                float top = SurfaceTopAt(other, out bool footOverSurface);
                bool overTop = feet >= top - 0.02f;
                // 빠르게 오르며 막 지나친 발판은 발이 윗면보다 PassAboveClear만큼 오를 때까지(또는 오르기가 끝날 때까지) 그대로 둔다.
                // 바로 되돌리면 윗면과 닿아 '착지'로 읽히고, 그 발판이 점프대면 무시 구간이 풀려 튕기던 문제 (2026-12-07 사용자 "7단계 무시구간 100인데 중간에 자꾸 멈춰")
                if (overTop && vy > 0.01f && feet < top + PassAboveClear) continue;
                bool inside = Physics.ComputePenetration(_col, _rb.position, _rb.rotation,
                    other, other.transform.position, other.transform.rotation, out _, out _);
                if (!overTop && inside && vy <= 2f && feet >= top - LandAssist && footOverSurface)
                {
                    // 윗면에 올려 세움
                    var pos = _rb.position; pos.y += top - feet + 0.01f; _rb.position = pos;
                    var vel = _rb.linearVelocity; if (vel.y < 0f) vel.y = 0f; _rb.linearVelocity = vel;
                    overTop = true; inside = false;
                }
                if (!overTop)
                {
                    if (inside) continue;
                    if (vy > 0.01f) continue; // 아직 오르는 중 — 머리 위 발판을 지나갈 때까지 그대로
                    // 아직 옆 · 아래에 붙어 있으면(윗면이 발보다 높고 가까움) 그대로
                    Vector3 p1 = c + Vector3.up * half, p2 = c - Vector3.up * half;
                    bool near = Physics.CheckCapsule(p1, p2, _col.radius + 0.2f, 1 << other.gameObject.layer, QueryTriggerInteraction.Ignore)
                                && (other.ClosestPoint(c) - c).sqrMagnitude < Mathf.Pow(_col.radius + _col.height, 2f);
                    if (near && feet < top - PassBelowTop) continue;
                }
                Physics.IgnoreCollision(_col, other, false);
                _passThrough.RemoveAt(i);
            }
        }

        void ClearPassThrough()
        {
            foreach (var other in _passThrough)
                if (other != null) Physics.IgnoreCollision(_col, other, false);
            _passThrough.Clear();
        }

        void Launch()
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _groundIgnoreTimer = tuning.groundIgnoreAfterJump;
            _isGrounded = false;
            _umbrellaArmed = false; // 누르고 있던 Space로는 펴지지 않는다
            if (_umbrellaOpen) SetUmbrella(false);
        }

        void SetUmbrella(bool open)
        {
            if (_umbrellaOpen == open) return;
            _umbrellaOpen = open;
            if (open) UmbrellaOpened?.Invoke();
            else UmbrellaClosed?.Invoke();
        }

        void UpdateState()
        {
            PlayerState s;
            if (_isGrounded) s = PlayerState.Grounded;
            else if (_bouncing) s = PlayerState.Bounced;
            else if (_umbrellaOpen && _inUpdraft) s = PlayerState.Lifted;
            else if (_umbrellaOpen) s = PlayerState.Floating;
            else s = PlayerState.Falling;
            if (s == _state) return;
            var prev = _state;
            _state = s;
            StateChanged?.Invoke(prev, s);
        }

        readonly RaycastHit[] _hits = new RaycastHit[8];

        void BreakWeakBelow(float distance)
        {
            float r = _col.radius * 0.9f;
            Vector3 bottom = _rb.position + _col.center + Vector3.down * (_col.height * 0.5f - _col.radius);
            int n = Physics.SphereCastNonAlloc(bottom + Vector3.up * 0.05f, r, Vector3.down, _hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var weak = _hits[i].collider.GetComponentInParent<WeakPlatform>();
                if (weak != null) weak.Break();
            }
        }

        void OnCollisionEnter(Collision c) => EvaluateContacts(c);
        void OnCollisionStay(Collision c) => EvaluateContacts(c);

        void EvaluateContacts(Collision c)
        {
            if (tuning == null || c.collider == null || c.collider.isTrigger) return;
            float minUp = Mathf.Cos(tuning.maxGroundSlope * Mathf.Deg2Rad);
            int n = c.contactCount;
            for (int i = 0; i < n; i++)
            {
                var cp = c.GetContact(i);
                if (cp.normal.y < minUp) continue;
                if (!_groundContactThisStep || cp.normal.y > _groundNormalThisStep.y)
                {
                    _groundNormalThisStep = cp.normal;
                    _groundColliderThisStep = c.collider;
                    _groundPointThisStep = cp.point;
                }
                _groundContactThisStep = true;
                if (_padThisStep == null)
                {
                    var pad = c.collider.GetComponentInParent<JumpPad>();
                    if (pad != null) _padThisStep = pad;
                }
            }
        }

        void OnTriggerStay(Collider other)
        {
            var hazard = other.GetComponentInParent<UmbrellaHazard>();
            if (hazard != null && hazard.blockWhileInside) _noUmbrellaThisStep = true;
            var up = other.GetComponentInParent<Updraft>();
            if (up != null && (_updraftThisStep == null || up.riseSpeed > _updraftThisStep.riseSpeed))
                _updraftThisStep = up;
            var current = other.GetComponentInParent<AirCurrent>();
            if (current != null)
            {
                _currentAccelThisStep += current.acceleration;
                _currentExtraFallThisStep = Mathf.Max(_currentExtraFallThisStep, current.extraFallSpeed);
                _currentClosedGravityThisStep = Mathf.Max(_currentClosedGravityThisStep, current.ClosedGravityScale);
                _currentClosedExtraFallThisStep = Mathf.Max(_currentClosedExtraFallThisStep, current.ClosedExtraFallSpeed);
                _currentJumpScaleThisStep = Mathf.Min(_currentJumpScaleThisStep, current.JumpScale);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<UmbrellaHazard>() != null) FlipUmbrella();
        }

        /// <summary>가시 · 벌집: 우산이 뒤집혀 착지할 때까지 펼 수 없다.</summary>
        public void FlipUmbrella()
        {
            if (_isGrounded) return;
            bool first = !_umbrellaFlipped;
            _umbrellaFlipped = true;
            if (_umbrellaOpen) SetUmbrella(false);
            if (first) UmbrellaFlippedEvent?.Invoke();
        }

        /// <summary>조작 잠금 (클리어 뒤). 물리는 그대로.</summary>
        public void SetControlLocked(bool locked)
        {
            _controlLocked = locked;
            if (!locked) return;
            _moveInput = 0f;
            _jumpHeld = false;
            _jumpBufferTimer = 0f;
        }

        /// <summary>순간이동 (디버그 · 안전망). 속도 0, 우산 접음, 뒤집힘 해제.</summary>
        public void Teleport(Vector3 position)
        {
            if (_rb == null) return;
            position.z = 0f;
            _rb.linearVelocity = Vector3.zero;
            _rb.position = position;
            transform.position = position;
            _isGrounded = false;
            _groundContactThisStep = false;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _groundIgnoreTimer = 0f;
            _bouncing = false;
            _jumpRising = false;
            _umbrellaFlipped = false;
            SetUmbrella(false);
            ClearPassThrough();
            Teleported?.Invoke(position);
        }
    }
}
