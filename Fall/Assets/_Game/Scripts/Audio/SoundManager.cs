using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// 소리 관리 (실행 시 스스로 생김, 씬이 바뀌어도 남음). Resources/SoundSet.asset을 읽는다 — 씬 파일은 고치지 않는다.
    /// - 한 번 소리: AudioSource 풀(2D, 좌우 팬은 직접). 장치 소리는 토끼와의 거리(XY)로 크기를 정한다 — 옆에서 보는 카메라라 카메라 거리 대신.
    /// - 음악 2채널 크로스페이드: Title → titleMusic, 한 판(RunManager가 있는 씬) → gameplayMusic(구간이 바뀌어도 이어짐, 다시 하기도 이어짐), 클리어 → clearMusic.
    /// - 환경음 2채널 크로스페이드: 구간마다 SoundSet.sectionAmbience[구간].
    /// - 버튼: 씬의 모든 Button에 UIButtonSound(올리기 · 누르기)를 붙인다. 일시정지: 효과음 멈춤(AudioListener.pause), 음악은 작게, UI 소리는 그대로.
    /// - 한 판 안의 토끼 · 장치 소리는 SceneSounds(씬마다 하나)가 맡는다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class SoundManager : MonoBehaviour
    {
        public enum Channel { Sfx, Ui, Ambience }

        public static SoundManager Instance { get; private set; }

        SoundSet _set;
        public SoundSet Set => _set;

        const int PoolSize = 16;
        readonly List<AudioSource> _pool = new List<AudioSource>();
        readonly float[] _poolStart = new float[PoolSize];

        readonly AudioSource[] _music = new AudioSource[2];
        readonly float[] _musicLevel = new float[2];
        readonly float[] _musicTarget = new float[2];
        int _musicActive;
        AudioClip _musicClip;

        readonly AudioSource[] _amb = new AudioSource[2];
        readonly float[] _ambLevel = new float[2];
        readonly float[] _ambTarget = new float[2];
        readonly float[] _ambClipVolume = new float[2];
        int _ambActive;
        int _ambIndex = -1;

        static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _hooked = false;
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var set = Resources.Load<SoundSet>(SoundSet.ResourceName);
            if (set == null) return;
            if (Instance == null)
            {
                var go = new GameObject("SoundManager (runtime)");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<SoundManager>();
                Instance._set = set;
                Instance.Build();
            }
            if (!_hooked)
            {
                _hooked = true;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            Instance.OnScene();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null) Instance.OnScene();
        }

        void Build()
        {
            for (int i = 0; i < PoolSize; i++) _pool.Add(NewSource("OneShot " + i, false));
            for (int i = 0; i < 2; i++)
            {
                _music[i] = NewSource("Music " + i, true);
                _music[i].ignoreListenerPause = true; // 일시정지 중에도 (작게) 흐른다
                _music[i].priority = 0;
                _amb[i] = NewSource("Ambience " + i, true);
                _amb[i].priority = 10;
            }
            PauseMenu.PausedChanged += OnPausedChanged;
        }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        void OnDestroy()
        {
            PauseMenu.PausedChanged -= OnPausedChanged;
            if (Instance == this) Instance = null;
        }

        bool Enabled => _set != null && _set.useSound;

        public float ChannelVolume(Channel c)
        {
            if (!Enabled) return 0f;
            float v = _set.masterVolume;
            switch (c)
            {
                case Channel.Ui: return v * _set.uiVolume;
                case Channel.Ambience: return v * _set.ambienceVolume;
                default: return v * _set.sfxVolume;
            }
        }

        // ───────── 씬 ─────────

        void OnScene()
        {
            AudioListener.pause = PauseMenu.IsPaused;
            var run = FindFirstObjectByType<RunManager>();
            if (run != null)
            {
                PlayMusic(_set.gameplayMusic);
                if (FindFirstObjectByType<SceneSounds>() == null)
                    new GameObject("SceneSounds (runtime)").AddComponent<SceneSounds>();
            }
            else
            {
                if (FindFirstObjectByType<TitleScreen>() != null) PlayMusic(_set.titleMusic);
                SetAmbience(-1);
            }
            StopAllCoroutines();
            StartCoroutine(HookButtonsSoon());
        }

        IEnumerator HookButtonsSoon()
        {
            HookButtons();
            yield return null;
            HookButtons();
            yield return new WaitForSecondsRealtime(0.5f);
            HookButtons();
        }

        static void HookButtons()
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b.GetComponent<UIButtonSound>() == null) b.gameObject.AddComponent<UIButtonSound>();
        }

        void OnPausedChanged(bool paused)
        {
            AudioListener.pause = paused;
            if (Enabled) Play(_set.pause, Channel.Ui, paused ? 1f : 0.85f);
        }

        // ───────── 한 번 소리 ─────────

        /// <summary>한 번 소리. pan -1(왼쪽) ~ 1(오른쪽)</summary>
        public void Play(SoundSet.Sfx sfx, Channel channel, float pitch = 1f, float volume = 1f, float pan = 0f)
        {
            if (!Enabled || sfx == null) return;
            var clip = sfx.Pick();
            if (clip == null) return;
            float v = sfx.volume * volume * ChannelVolume(channel);
            if (v <= 0.001f) return;
            var src = FreeSource(out int idx);
            src.clip = clip;
            src.volume = Mathf.Clamp01(v);
            src.pitch = Mathf.Max(0.05f, pitch * (1f + Random.Range(-sfx.pitchJitter, sfx.pitchJitter)));
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.ignoreListenerPause = channel == Channel.Ui;
            src.Play();
            _poolStart[idx] = Time.unscaledTime;
        }

        /// <summary>월드 자리의 한 번 소리: listener(보통 토끼)와 XY 거리로 작아지고 좌우로 팬</summary>
        public void PlayAt(SoundSet.Sfx sfx, Vector3 position, Vector3 listener, float pitch = 1f, float volume = 1f)
        {
            if (!Enabled) return;
            float r = Mathf.Max(0.5f, _set.deviceHearRadius);
            Vector2 d = (Vector2)(position - listener);
            float att = 1f - Mathf.Clamp01((d.magnitude - r) / r);
            if (att <= 0.01f) return;
            float pan = Mathf.Clamp(d.x / (2f * r), -1f, 1f) * _set.spatialPanWidth;
            Play(sfx, Channel.Sfx, pitch, volume * att * att, pan);
        }

        AudioSource FreeSource(out int index)
        {
            int oldest = 0;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].isPlaying) { index = i; return _pool[i]; }
                if (_poolStart[i] < _poolStart[oldest]) oldest = i;
            }
            index = oldest;
            return _pool[oldest];
        }

        public void PlayDelayed(SoundSet.Sfx sfx, Channel channel, float delay)
        {
            StartCoroutine(PlayDelayedCo(sfx, channel, delay));
        }

        IEnumerator PlayDelayedCo(SoundSet.Sfx sfx, Channel channel, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Play(sfx, channel);
        }

        // ───────── 음악 · 환경음 ─────────

        /// <summary>음악을 바꾼다 (같은 곡이면 그대로 이어짐). null이면 끈다.</summary>
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == _musicClip && (clip == null || _music[_musicActive].isPlaying)) return;
            _musicTarget[_musicActive] = 0f;
            _musicClip = clip;
            if (clip == null) return;
            int next = 1 - _musicActive;
            var s = _music[next];
            s.clip = clip;
            s.loop = loop;
            s.time = 0f;
            s.Play();
            _musicLevel[next] = 0f;
            _musicTarget[next] = 1f;
            _musicActive = next;
        }

        public void PlayMusicDelayed(AudioClip clip, float delay) => StartCoroutine(PlayMusicDelayedCo(clip, delay));

        IEnumerator PlayMusicDelayedCo(AudioClip clip, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            PlayMusic(clip);
        }

        /// <summary>구간 환경음 (index = RunManager.sections 순서). -1이면 끈다.</summary>
        public void SetAmbience(int index)
        {
            if (index == _ambIndex) return;
            _ambIndex = index;
            _ambTarget[_ambActive] = 0f;
            if (_set == null || index < 0 || _set.sectionAmbience == null || _set.sectionAmbience.Length == 0) return;
            var loop = _set.sectionAmbience[Mathf.Min(index, _set.sectionAmbience.Length - 1)];
            if (loop == null || loop.clip == null) return;
            int next = 1 - _ambActive;
            var s = _amb[next];
            s.clip = loop.clip;
            s.time = Random.Range(0f, loop.clip.length * 0.9f);
            s.Play();
            _ambLevel[next] = 0f;
            _ambTarget[next] = 1f;
            _ambClipVolume[next] = loop.volume;
            _ambActive = next;
        }

        /// <summary>클리어: 당근 · 팡파르 → (새 기록이면 징글) → 엔딩 음악</summary>
        public void OnCleared(bool newRecord)
        {
            if (!Enabled) return;
            Play(_set.carrotPickup, Channel.Sfx);
            Play(_set.clearFanfare, Channel.Ui);
            _musicTarget[_musicActive] = 0f; // 팡파르 동안 음악을 빼 둔다
            _musicClip = null;
            if (newRecord) PlayDelayed(_set.newRecord, Channel.Ui, _set.newRecordDelay);
            PlayMusicDelayed(_set.clearMusic, _set.clearMusicDelay);
        }

        void Update()
        {
            if (_set == null) return;
            float dt = Time.unscaledDeltaTime;
            float musicVol = Enabled ? _set.masterVolume * _set.musicVolume * (PauseMenu.IsPaused ? _set.musicPausedScale : 1f) : 0f;
            float mStep = dt / Mathf.Max(0.05f, _set.musicFade);
            for (int i = 0; i < 2; i++)
            {
                _musicLevel[i] = Mathf.MoveTowards(_musicLevel[i], _musicTarget[i], mStep);
                _music[i].volume = _musicLevel[i] * musicVol;
                if (_musicLevel[i] <= 0f && _musicTarget[i] <= 0f && _music[i].isPlaying) _music[i].Stop();
            }
            float ambVol = ChannelVolume(Channel.Ambience);
            float aStep = dt / Mathf.Max(0.05f, _set.ambienceFade);
            for (int i = 0; i < 2; i++)
            {
                _ambLevel[i] = Mathf.MoveTowards(_ambLevel[i], _ambTarget[i], aStep);
                _amb[i].volume = _ambLevel[i] * ambVol * _ambClipVolume[i];
                if (_ambLevel[i] <= 0f && _ambTarget[i] <= 0f && _amb[i].isPlaying) _amb[i].Stop();
            }
        }
    }
}
