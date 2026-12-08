using System;
using UnityEngine;

namespace Carrot.Game
{
    /// <summary>
    /// 소리 한 벌 (Assets/_Game/Resources/SoundSet.asset). 클립 · 소리마다 볼륨 · 전체/음악/효과/환경/UI 볼륨 · 몇 가지 판정 값.
    /// SoundManager가 실행 시 읽는다 — 씬은 고치지 않는다 (HeroArt · LevelArt와 같은 방식). useSound를 끄면 소리 없음.
    /// 실행 중에 값을 고치면 다음 재생부터 바로 따른다. 클립 출처 · 프롬프트는 Assets/_Game/Audio/SOUNDS.md.
    /// </summary>
    public class SoundSet : ScriptableObject
    {
        public const string ResourceName = "SoundSet";

        [Serializable]
        public class Sfx
        {
            [Tooltip("여러 개면 무작위로 하나")]
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 2f)] public float volume = 1f;
            [Tooltip("음높이 무작위 폭 (± 비율)")]
            [Range(0f, 0.3f)] public float pitchJitter = 0.04f;

            public AudioClip Pick()
            {
                if (clips == null || clips.Length == 0) return null;
                return clips.Length == 1 ? clips[0] : clips[UnityEngine.Random.Range(0, clips.Length)];
            }
        }

        [Serializable]
        public class Loop
        {
            public AudioClip clip;
            [Range(0f, 2f)] public float volume = 1f;
        }

        [Serializable]
        public class Spatial
        {
            public AudioClip clip;
            [Range(0f, 2f)] public float volume = 1f;
            [Tooltip("이 거리 안(토끼 ↔ 오브젝트 가장 가까운 점, XY)이면 최대 크기 (m)")]
            public float innerRadius = 3f;
            [Tooltip("이 거리 밖이면 안 들림 (m)")]
            public float outerRadius = 18f;
            [Tooltip("같은 종류 중 가까운 몇 개만 소리 낸다")]
            [Min(1)] public int maxVoices = 2;
        }

        [Tooltip("끄면 소리 전부 없음")]
        public bool useSound = true;

        [Header("볼륨 (0~1)")]
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.55f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Range(0f, 1f)] public float ambienceVolume = 0.5f;
        [Range(0f, 1f)] public float uiVolume = 0.8f;

        [Header("음악")]
        public AudioClip titleMusic;
        public AudioClip gameplayMusic;
        public AudioClip clearMusic;
        [Tooltip("음악이 바뀔 때 크로스페이드 (s)")]
        public float musicFade = 1.2f;
        [Tooltip("일시정지 중 음악 크기 배율")]
        [Range(0f, 1f)] public float musicPausedScale = 0.4f;
        [Tooltip("클리어 팡파르 뒤 엔딩 음악을 시작하기까지 (s)")]
        public float clearMusicDelay = 2.8f;

        [Header("구간 환경음 (RunManager.sections 순서: 구름 마을 · 숲 · 협곡 · 폭포 동굴 · 뿌리 동굴 · 당근밭)")]
        public Loop[] sectionAmbience = Array.Empty<Loop>();
        [Tooltip("구간이 바뀔 때 크로스페이드 (s)")]
        public float ambienceFade = 2.5f;

        [Header("토끼")]
        public Sfx footstep = new Sfx();
        [Tooltip("발소리 간격 (s)")]
        public float footstepInterval = 0.27f;
        public Sfx jump = new Sfx();
        public Sfx landSoft = new Sfx();
        public Sfx landHard = new Sfx();
        [Tooltip("우산을 접고 이 속도(m/s) 이상으로 떨어져 착지하면 세게 착지")]
        public float hardLandingSpeed = 13f;
        [Tooltip("이 속도(m/s)보다 느린 착지는 소리 없음")]
        public float minLandingSpeed = 1.5f;
        public Sfx umbrellaOpen = new Sfx();
        public Sfx umbrellaClose = new Sfx();
        public Sfx umbrellaFlip = new Sfx();
        [Tooltip("접고 떨어지는 바람 — 크기는 낙하 속도에 따라")]
        public Loop fallWind = new Loop();
        [Tooltip("이 낙하 속도(m/s)에서 0, fallWindFullSpeed에서 최대")]
        public float fallWindMinSpeed = 4f;
        public float fallWindFullSpeed = 18f;
        [Tooltip("우산 편 채 떠 있을 때 바람")]
        public Loop glideWind = new Loop();

        [Header("장치")]
        public Sfx jumpPad = new Sfx();
        [Tooltip("점프대 단계 1 · 7의 음높이 (그 사이는 고르게)")]
        public float jumpPadPitchLevel1 = 0.8f;
        public float jumpPadPitchLevel7 = 1.45f;
        public Sfx crumbleShake = new Sfx();
        public Sfx crumbleCollapse = new Sfx();
        public Sfx platformRespawn = new Sfx();
        public Sfx leafBreak = new Sfx();
        public Sfx blinkChime = new Sfx();
        [Tooltip("깜빡이 발판 나타날 때 · 사라질 때 음높이")]
        public float blinkPitchOn = 1.25f;
        public float blinkPitchOff = 0.85f;
        public Sfx seesawCreak = new Sfx();
        public Sfx thornScrape = new Sfx();
        [Tooltip("장치 한 번 소리(무너짐 · 깜빡임 · 시소 …)가 들리는 거리 (m, 이 안은 최대, 밖으로 갈수록 작아져 2배에서 0)")]
        public float deviceHearRadius = 9f;

        [Header("자리 소리 (오브젝트에 붙는 반복음)")]
        public Spatial wheel = new Spatial();
        public Spatial conveyor = new Spatial();
        public Spatial updraft = new Spatial();
        public Spatial crosswind = new Spatial();
        public Spatial waterfall = new Spatial();
        public Spatial hive = new Spatial();
        public Spatial carrot = new Spatial();
        [Tooltip("자리 소리의 좌우 폭 (0 = 가운데만, 1 = 끝까지)")]
        [Range(0f, 1f)] public float spatialPanWidth = 0.6f;

        [Header("클리어 · UI")]
        public Sfx carrotPickup = new Sfx();
        public Sfx clearFanfare = new Sfx();
        public Sfx newRecord = new Sfx();
        [Tooltip("새 기록 징글을 팡파르 뒤 얼마 만에 (s)")]
        public float newRecordDelay = 1.4f;
        public Sfx buttonHover = new Sfx();
        public Sfx buttonClick = new Sfx();
        public Sfx pause = new Sfx();
        public Sfx sectionChime = new Sfx();
    }
}
