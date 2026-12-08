using System.Collections.Generic;
using Carrot.Level;
using Carrot.Player;
using UnityEngine;

namespace Carrot.Game
{
    /// <summary>
    /// 한 판 안의 소리 (SoundManager가 RunManager가 있는 씬마다 하나 만든다 — 씬과 함께 사라진다, 씬 파일은 그대로).
    /// 기존 스크립트는 고치지 않고 듣기만 한다:
    /// - 토끼: PlayerController 이벤트(Jumped · Landed · UmbrellaOpened/Closed · Bounced · UmbrellaFlippedEvent)와 속도 · 바닥 상태.
    /// - 장치: 공개 상태를 매 프레임 본다(CrumblingPlatform.Accumulated/Broken · WeakPlatform.Broken · BlinkingPlatform.Solid · 시소 각도).
    /// - 자리 소리: 바퀴(Spin 회전 발판) · 컨베이어 · 상승기류 · 옆바람 · 폭포 · 벌집 · 황금 당근에 반복음을 붙이고, 토끼와의 XY 거리로 크기 · 좌우를 정한다.
    /// - 구간: RunManager.sections로 지금 구간을 셈 → 환경음 크로스페이드, 더 깊은 구간에 처음 들어가면 차임.
    /// - 클리어: RunManager.RunCleared.
    /// </summary>
    [DefaultExecutionOrder(-200)] // 토끼보다 먼저 FixedUpdate — 착지 전 낙하 속도를 기록
    public class SceneSounds : MonoBehaviour
    {
        enum Kind { Wheel, Conveyor, Updraft, Crosswind, Waterfall, Hive, Carrot }

        class Emitter
        {
            public Kind kind;
            public Transform target;
            public Collider collider;
            public AudioSource source;
            public float level;
            public float want;
            public float pan;
        }

        SoundManager _mgr;
        RunManager _run;
        PlayerController _player;

        // 토끼
        AudioSource _fallWind, _glideWind;
        float _fallLevel, _glideLevel;
        readonly float[] _vyHistory = new float[12];
        int _vyIndex;
        float _stepTimer;
        bool _pendingClose;
        int _blockCloseFrame = -1;
        float _lastLandTime = -1f, _lastOpenTime = -1f, _lastCloseTime = -1f;

        // 장치
        JumpPad[] _pads;
        UmbrellaHazard[] _hazards;
        CrumblingPlatform[] _crumbles; bool[] _crumbleActive; bool[] _crumbleBroken; float[] _crumbleShakeTime;
        WeakPlatform[] _weaks; bool[] _weakBroken;
        BlinkingPlatform[] _blinks; bool[] _blinkSolid;
        SeesawPlatform[] _seesaws; float[] _seesawAngle; float[] _seesawCreakTime;
        readonly List<Emitter> _emitters = new List<Emitter>();
        readonly List<Emitter> _sortBuf = new List<Emitter>();

        // 구간
        int _sectionIndex = -1;
        int _deepestSection = -1;

        SoundSet Set => _mgr != null ? _mgr.Set : null;

        void Start()
        {
            _mgr = SoundManager.Instance;
            _run = RunManager.Instance != null ? RunManager.Instance : FindFirstObjectByType<RunManager>();
            _player = _run != null && _run.player != null ? _run.player : FindFirstObjectByType<PlayerController>();
            if (_mgr == null || Set == null) { enabled = false; return; }

            if (_player != null)
            {
                _player.Jumped += OnJumped;
                _player.Landed += OnLanded;
                _player.UmbrellaOpened += OnUmbrellaOpened;
                _player.UmbrellaClosed += OnUmbrellaClosed;
                _player.Bounced += OnBounced;
                _player.UmbrellaFlippedEvent += OnFlipped;
                _player.Teleported += OnTeleported;
            }
            if (_run != null) _run.RunCleared += OnCleared;

            _fallWind = NewLoopSource("FallWind", Set.fallWind.clip);
            _glideWind = NewLoopSource("GlideWind", Set.glideWind.clip);

            _pads = FindObjectsByType<JumpPad>(FindObjectsSortMode.None);
            _hazards = FindObjectsByType<UmbrellaHazard>(FindObjectsSortMode.None);

            _crumbles = FindObjectsByType<CrumblingPlatform>(FindObjectsSortMode.None);
            _crumbleActive = new bool[_crumbles.Length];
            _crumbleBroken = new bool[_crumbles.Length];
            _crumbleShakeTime = new float[_crumbles.Length];
            _weaks = FindObjectsByType<WeakPlatform>(FindObjectsSortMode.None);
            _weakBroken = new bool[_weaks.Length];
            _blinks = FindObjectsByType<BlinkingPlatform>(FindObjectsSortMode.None);
            _blinkSolid = new bool[_blinks.Length];
            for (int i = 0; i < _blinks.Length; i++) _blinkSolid[i] = _blinks[i].Solid;
            _seesaws = FindObjectsByType<SeesawPlatform>(FindObjectsSortMode.None);
            _seesawAngle = new float[_seesaws.Length];
            _seesawCreakTime = new float[_seesaws.Length];
            for (int i = 0; i < _seesaws.Length; i++) _seesawAngle[i] = _seesaws[i].transform.eulerAngles.z;

            BuildEmitters();
        }

        void OnDestroy()
        {
            if (_player != null)
            {
                _player.Jumped -= OnJumped;
                _player.Landed -= OnLanded;
                _player.UmbrellaOpened -= OnUmbrellaOpened;
                _player.UmbrellaClosed -= OnUmbrellaClosed;
                _player.Bounced -= OnBounced;
                _player.UmbrellaFlippedEvent -= OnFlipped;
                _player.Teleported -= OnTeleported;
            }
            if (_run != null) _run.RunCleared -= OnCleared;
        }

        AudioSource NewLoopSource(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.clip = clip;
            s.volume = 0f;
            return s;
        }

        // ───────── 자리 소리 ─────────

        void BuildEmitters()
        {
            foreach (var r in FindObjectsByType<RotatingPlatform>(FindObjectsSortMode.None))
                if (r.mode == RotatingPlatform.Mode.Spin) AddEmitter(Kind.Wheel, r.transform);
            foreach (var c in FindObjectsByType<ConveyorPlatform>(FindObjectsSortMode.None)) AddEmitter(Kind.Conveyor, c.transform);
            foreach (var u in FindObjectsByType<Updraft>(FindObjectsSortMode.None)) AddEmitter(Kind.Updraft, u.transform);
            foreach (var a in FindObjectsByType<AirCurrent>(FindObjectsSortMode.None))
                AddEmitter(a.IsWaterfall ? Kind.Waterfall : Kind.Crosswind, a.transform);
            foreach (var h in _hazards)
                if (IsHive(h)) AddEmitter(Kind.Hive, h.transform);
            foreach (var c in FindObjectsByType<CarrotPickup>(FindObjectsSortMode.None)) AddEmitter(Kind.Carrot, c.transform);
        }

        static bool IsHive(Component c)
        {
            for (var t = c.transform; t != null; t = t.parent)
                if (t.name.IndexOf("hive", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        SoundSet.Spatial Config(Kind k)
        {
            var s = Set;
            switch (k)
            {
                case Kind.Wheel: return s.wheel;
                case Kind.Conveyor: return s.conveyor;
                case Kind.Updraft: return s.updraft;
                case Kind.Crosswind: return s.crosswind;
                case Kind.Waterfall: return s.waterfall;
                case Kind.Hive: return s.hive;
                default: return s.carrot;
            }
        }

        void AddEmitter(Kind kind, Transform target)
        {
            var cfg = Config(kind);
            if (cfg == null || cfg.clip == null) return;
            var go = new GameObject("Sound " + kind + " (runtime)");
            go.transform.SetParent(target, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f; // 크기 · 좌우는 토끼와의 XY 거리로 직접 (옆 카메라)
            s.dopplerLevel = 0f;
            s.clip = cfg.clip;
            s.volume = 0f;
            s.priority = 64;
            _emitters.Add(new Emitter { kind = kind, target = target, collider = target.GetComponentInChildren<Collider>(), source = s });
        }

        void UpdateEmitters(Vector3 listener, float dt)
        {
            float ch = _mgr.ChannelVolume(SoundManager.Channel.Sfx);
            foreach (var e in _emitters)
            {
                e.want = 0f;
                if (e.target == null || e.source == null || !e.target.gameObject.activeInHierarchy) continue;
                var cfg = Config(e.kind);
                Vector3 p = e.collider != null ? e.collider.bounds.ClosestPoint(new Vector3(listener.x, listener.y, e.collider.bounds.center.z)) : e.target.position;
                Vector2 d = (Vector2)(p - listener);
                float inner = Mathf.Max(0f, cfg.innerRadius), outer = Mathf.Max(inner + 0.5f, cfg.outerRadius);
                float att = 1f - Mathf.Clamp01((d.magnitude - inner) / (outer - inner));
                e.want = att * att;
                e.pan = Mathf.Clamp(d.x / outer, -1f, 1f) * Set.spatialPanWidth;
            }
            // 종류마다 가까운 maxVoices개만
            foreach (Kind k in System.Enum.GetValues(typeof(Kind)))
            {
                _sortBuf.Clear();
                foreach (var e in _emitters) if (e.kind == k && e.want > 0f) _sortBuf.Add(e);
                int max = Config(k).maxVoices;
                if (_sortBuf.Count > max)
                {
                    _sortBuf.Sort((a, b) => b.want.CompareTo(a.want));
                    for (int i = max; i < _sortBuf.Count; i++) _sortBuf[i].want = 0f;
                }
            }
            foreach (var e in _emitters)
            {
                if (e.source == null) continue;
                e.level = Mathf.MoveTowards(e.level, e.want, dt * 1.5f);
                var cfg = Config(e.kind);
                e.source.volume = Mathf.Clamp01(e.level * cfg.volume * ch);
                e.source.panStereo = e.pan;
                if (e.level > 0.001f)
                {
                    if (!e.source.isPlaying && e.source.isActiveAndEnabled)
                    {
                        if (e.source.clip != null) e.source.time = Random.Range(0f, e.source.clip.length * 0.9f);
                        e.source.Play();
                    }
                }
                else if (e.source.isPlaying) e.source.Stop();
            }
        }

        // ───────── 토끼 이벤트 ─────────

        Vector3 Listener => _player != null ? _player.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);

        void OnJumped() => _mgr.Play(Set.jump, SoundManager.Channel.Sfx);

        void OnLanded()
        {
            float minVy = 0f;
            foreach (var v in _vyHistory) minVy = Mathf.Min(minVy, v);
            System.Array.Clear(_vyHistory, 0, _vyHistory.Length);
            float speed = -minVy;
            if (speed < Set.minLandingSpeed || Time.time - _lastLandTime < 0.12f) return;
            _lastLandTime = Time.time;
            bool open = _player.UmbrellaOpen; // Landed는 우산을 접기 전에 불린다
            if (!open && speed >= Set.hardLandingSpeed)
                _mgr.Play(Set.landHard, SoundManager.Channel.Sfx, 1f, Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(Set.hardLandingSpeed, 22f, speed)));
            else
                _mgr.Play(Set.landSoft, SoundManager.Channel.Sfx, open ? 1.08f : 1f, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(Set.minLandingSpeed, Set.hardLandingSpeed, speed)));
        }

        void OnUmbrellaOpened()
        {
            if (Time.time - _lastOpenTime < 0.08f) return;
            _lastOpenTime = Time.time;
            _pendingClose = false;
            _mgr.Play(Set.umbrellaOpen, SoundManager.Channel.Sfx);
        }

        // 착지 · 점프대 · 뒤집힘 때도 접히므로, 같은 프레임에 그런 일이 없을 때만 Update에서 소리 낸다
        void OnUmbrellaClosed() => _pendingClose = true;

        void OnBounced()
        {
            _blockCloseFrame = Time.frameCount;
            int level = 3;
            var pad = Nearest(_pads);
            if (pad != null) level = pad.level;
            float t = Mathf.InverseLerp(1f, JumpPadTuning.LevelCount, level);
            _mgr.Play(Set.jumpPad, SoundManager.Channel.Sfx, Mathf.Lerp(Set.jumpPadPitchLevel1, Set.jumpPadPitchLevel7, t));
        }

        void OnFlipped()
        {
            _blockCloseFrame = Time.frameCount;
            _mgr.Play(Set.umbrellaFlip, SoundManager.Channel.Sfx);
            var h = Nearest(_hazards);
            if (h == null || !IsHive(h)) _mgr.Play(Set.thornScrape, SoundManager.Channel.Sfx);
        }

        void OnTeleported(Vector3 _) => System.Array.Clear(_vyHistory, 0, _vyHistory.Length);

        void OnCleared() => _mgr.OnCleared(_run != null && _run.LastWasNewRecord);

        T Nearest<T>(T[] list) where T : Component
        {
            if (list == null || _player == null) return null;
            Vector3 p = _player.transform.position;
            T best = null;
            float bestD = float.MaxValue;
            foreach (var c in list)
            {
                if (c == null) continue;
                var col = c.GetComponentInChildren<Collider>();
                Vector3 q = col != null ? col.bounds.ClosestPoint(p) : c.transform.position;
                float d = (q - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        // ───────── 매 프레임 ─────────

        void FixedUpdate()
        {
            if (_player == null) return;
            _vyHistory[_vyIndex] = _player.Velocity.y;
            _vyIndex = (_vyIndex + 1) % _vyHistory.Length;
        }

        void Update()
        {
            if (_mgr == null || Set == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 listener = Listener;

            if (_player != null) UpdatePlayer(dt);
            UpdateDevices(listener);
            UpdateEmitters(listener, dt);
            UpdateSection();
        }

        void UpdatePlayer(float dt)
        {
            var s = Set;
            if (_pendingClose)
            {
                _pendingClose = false;
                if (!_player.IsGrounded && _blockCloseFrame != Time.frameCount && Time.time - _lastCloseTime > 0.08f)
                {
                    _lastCloseTime = Time.time;
                    _mgr.Play(s.umbrellaClose, SoundManager.Channel.Sfx);
                }
            }

            bool grounded = _player.IsGrounded;
            bool paused = PauseMenu.IsPaused;
            // 발소리
            if (grounded && !paused && !_player.ControlLocked && Mathf.Abs(_player.MoveInput) > 0.2f)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = Mathf.Max(0.08f, s.footstepInterval);
                    _mgr.Play(s.footstep, SoundManager.Channel.Sfx);
                }
            }
            else _stepTimer = 0.06f;

            // 바람: 접고 떨어질 때(속도에 따라) · 펴고 떠 있을 때
            float ch = _mgr.ChannelVolume(SoundManager.Channel.Sfx);
            float fallSpeed = -_player.Velocity.y;
            float fallWant = !grounded && !_player.UmbrellaOpen
                ? Mathf.Clamp01((fallSpeed - s.fallWindMinSpeed) / Mathf.Max(0.1f, s.fallWindFullSpeed - s.fallWindMinSpeed)) : 0f;
            float glideWant = !grounded && _player.UmbrellaOpen ? 0.6f + 0.4f * Mathf.Abs(_player.MoveInput) : 0f;
            _fallLevel = Mathf.MoveTowards(_fallLevel, fallWant, dt * (fallWant > _fallLevel ? 2.5f : 4f));
            _glideLevel = Mathf.MoveTowards(_glideLevel, glideWant, dt * 3f);
            SetLoop(_fallWind, _fallLevel * s.fallWind.volume * ch, 0.9f + 0.25f * _fallLevel);
            SetLoop(_glideWind, _glideLevel * s.glideWind.volume * ch, 1f);
        }

        void SetLoop(AudioSource src, float volume, float pitch)
        {
            if (src == null || src.clip == null) return;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch;
            if (volume > 0.001f) { if (!src.isPlaying) src.Play(); }
            else if (src.isPlaying) src.Stop();
        }

        void UpdateDevices(Vector3 listener)
        {
            var s = Set;
            for (int i = 0; i < _crumbles.Length; i++)
            {
                var c = _crumbles[i];
                if (c == null) continue;
                bool active = c.Accumulated > 0f && !c.Broken;
                if (active && !_crumbleActive[i] && Time.time - _crumbleShakeTime[i] > 0.8f)
                {
                    _crumbleShakeTime[i] = Time.time;
                    _mgr.PlayAt(s.crumbleShake, c.transform.position, listener);
                }
                _crumbleActive[i] = active;
                if (c.Broken != _crumbleBroken[i])
                {
                    _crumbleBroken[i] = c.Broken;
                    _mgr.PlayAt(c.Broken ? s.crumbleCollapse : s.platformRespawn, c.transform.position, listener);
                }
            }
            for (int i = 0; i < _weaks.Length; i++)
            {
                var w = _weaks[i];
                if (w == null || w.Broken == _weakBroken[i]) continue;
                _weakBroken[i] = w.Broken;
                if (w.Broken) _mgr.PlayAt(s.leafBreak, w.transform.position, listener);
                else _mgr.PlayAt(s.platformRespawn, w.transform.position, listener, 1.15f, 0.6f);
            }
            for (int i = 0; i < _blinks.Length; i++)
            {
                var b = _blinks[i];
                if (b == null || b.Solid == _blinkSolid[i]) continue;
                _blinkSolid[i] = b.Solid;
                _mgr.PlayAt(s.blinkChime, b.transform.position, listener, b.Solid ? s.blinkPitchOn : s.blinkPitchOff, 0.8f);
            }
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            for (int i = 0; i < _seesaws.Length; i++)
            {
                var w = _seesaws[i];
                if (w == null) continue;
                float a = w.transform.eulerAngles.z;
                float speed = Mathf.Abs(Mathf.DeltaAngle(_seesawAngle[i], a)) / dt;
                _seesawAngle[i] = a;
                if (speed > 12f && Time.time - _seesawCreakTime[i] > 1.1f)
                {
                    _seesawCreakTime[i] = Time.time;
                    _mgr.PlayAt(s.seesawCreak, w.transform.position, listener, Random.Range(0.9f, 1.1f));
                }
            }
        }

        void UpdateSection()
        {
            if (_run == null || _player == null || _run.sections == null) return;
            float y = _player.transform.position.y;
            int idx = -1;
            for (int i = 0; i < _run.sections.Length; i++)
                if (y <= _run.sections[i].topY) idx = i;
            if (idx < 0) idx = 0;
            if (idx == _sectionIndex) return;
            _sectionIndex = idx;
            _mgr.SetAmbience(idx);
            if (idx > _deepestSection)
            {
                _deepestSection = idx;
                _mgr.Play(Set.sectionChime, SoundManager.Channel.Ui);
            }
        }
    }
}
