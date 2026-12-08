using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Carrot.Game
{
    /// <summary>
    /// 레벨 그래픽(발판 · 장치 · 바람/폭포 효과 · 구간 배경) 연결. `Assets/_Game/Resources/LevelArt.asset` 하나를 두고,
    /// 씬이 열릴 때마다 그레이박스 상자를 찾아 그 위에 겹쳐 그린다 — 씬 파일 · 콜라이더 · 규칙은 건드리지 않는다 (LevelArtRuntime).
    /// 그레이박스 렌더러는 Renderer.forceRenderingOff로만 숨긴다. useLevelArt를 끄면 예전 그레이박스 그대로다.
    /// 에셋 · 재질 · 프리팹은 메뉴 Carrot Drop/Setup/Build Level Art가 만든다. Play를 누르지 않은 미리보기는 Editor/LevelArtEditPreview.
    /// 값 설명 · 시작 값은 Docs/BALANCE.md 5장.
    /// </summary>
    public class LevelArt : ScriptableObject
    {
        public const string ResourceName = "LevelArt";

        // 스킨 이름 (skins의 key). 구간 발판은 sections[i].ledgeSkin이 고른다
        public const string Pad = "Pad", Blink = "Blink", Crumble = "Crumble", Leaf = "Leaf", Conveyor = "Conveyor",
            Mover = "Mover", Seesaw = "Seesaw", Spinner = "Spinner", Flip = "Flip", Wall = "Wall";

        [Header("스위치")]
        [Tooltip("끄면 그레이박스 그대로 (Play를 누르지 않은 미리보기도)")]
        public bool useLevelArt = true;
        [Tooltip("발판 · 점프대 · 장치 · 가시 · 바퀴")]
        public bool platforms = true;
        [Tooltip("상승기류 · 옆바람 · 폭포 효과")]
        public bool effects = true;
        [Tooltip("구간 배경 (하늘색 · 배경 그림 · 배경 소품). 켜면 그레이박스 배경 벽(Backdrop_*)을 숨긴다")]
        public bool backgrounds = true;

        [Serializable]
        public class Skin
        {
            [Tooltip("이름 — 장치는 정해진 이름(Pad · Blink · Crumble · Leaf · Conveyor · Mover · Seesaw · Spinner · Flip · Wall), 발판은 구간의 ledgeSkin")]
            public string key;
            [Tooltip("몸통 재질 (타일 텍스처)")]
            public Material body;
            [Tooltip("윗면 띠 재질 (없으면 띠 없음)")]
            public Material cap;
            [Tooltip("텍스처 한 장이 덮는 길이 (m)")]
            [Min(0.1f)] public float tile = 2f;
            [Tooltip("윗면 띠 두께 (m). 띠 윗면 = 콜라이더 윗면 — 높이는 바뀌지 않는다")]
            [Min(0f)] public float capHeight = 0.18f;
            [Tooltip("윗면 띠가 옆 · 앞으로 튀어나오는 길이 (m, 보이는 것만)")]
            [Min(0f)] public float capOverhang = 0.07f;
        }

        [Header("발판 · 장치 스킨")]
        public Skin[] skins = new Skin[0];

        [Serializable]
        public class Section
        {
            public string name;
            [Tooltip("구간 위쪽 높이 (m). 아래쪽 = 다음 구간의 topY")]
            public float topY;
            [Tooltip("이 구간의 돌 · 발판 스킨 이름")]
            public string ledgeSkin;
            [Tooltip("이 구간 가운데의 하늘(맨 뒤) 색. 구간 사이는 섞인다")]
            public Color skyColor = Color.gray;
            [Tooltip("배경 그림 (16:9, 좌우는 거울 반복)")]
            public Texture2D backdrop;
            [Tooltip("배경 그림에 곱하는 색")]
            public Color backdropTint = Color.white;
            [Tooltip("배경 소품 그림 (투명 배경). 구간 안에 흩어 놓는다")]
            public Texture2D[] props = new Texture2D[0];
        }

        [Header("구간 (위 → 아래)")]
        public Section[] sections = new Section[0];
        [Tooltip("맨 아래 구간의 아래쪽 높이 (m)")]
        public float mapBottom = -6f;

        [Header("점프대")]
        [Tooltip("단계 색(JumpPadTuning)을 얼마나 밝혀서 칠하나 (0 = 그대로, 1 = 흰색). 무늬가 어두워 보일 때")]
        [Range(0f, 1f)] public float padColorLift = 0.1f;
        [Tooltip("켜면 점프대 몸통(옆 · 아래)을 그 구간의 발판 스킨으로 그리고, 단계 색은 윗면 띠에만 칠한다. 끄면 예전처럼 몸통 전체가 단계 색")]
        public bool padBodyFromSection = false;
        [Tooltip("점프대 윗면 띠 두께 (m). 옆에서 보이는 단계 색 띠 — 띠 윗면 = 콜라이더 윗면")]
        [Min(0.02f)] public float padBandHeight = 0.25f;
        [Tooltip("윗면 띠가 옆 · 앞으로 튀어나오는 길이 (m, 보이는 것만)")]
        [Min(0f)] public float padBandOverhang = 0.08f;
        [Tooltip("윗면에 화살표 무늬를 그릴지 (끄면 단계 색만)")]
        public bool padArrows = true;
        [Tooltip("점프대 화살표 간격: 무늬 한 장(화살표 8개, 엇갈린 4 × 4칸)이 덮는 길이 (m). 클수록 화살표가 크고 사이가 넓다, 작을수록 촘촘. 몸통 전체 · 윗면 띠 모두 이 값")]
        [Min(0.2f)] public float padArrowTile = 3f;
        [Tooltip("점프대 화살표가 위로 흐르는 빠르기 (m/s, 0 = 멈춤). 옆면은 위(+Y)로, 윗면은 화면 안쪽(+Z)으로 흐른다. 보이는 것만")]
        [Min(0f)] public float padArrowScrollSpeed = 0.7f;
        [Tooltip("Play를 누르지 않은 미리보기에서도 흐르는 무늬(화살표 · 바람 · 폭포)가 움직이게 에디터 화면을 계속 다시 그린다 (초당 약 20번). 끄면 Scene 뷰의 Always Refresh를 켰을 때만 움직인다")]
        public bool animateEditPreview = true;
        [Tooltip("윗면 띠에 단계 색 위로 곱하는 색 (흰색 = 단계 색 그대로)")]
        public Color padTopTint = Color.white;

        [Header("가시 (UmbrellaHazard 상자)")]
        public GameObject thornsPrefab;
        [Tooltip("가시 덤불 사이 간격 (m)")]
        [Min(0.5f)] public float thornSpacing = 3f;
        [Tooltip("덤불 크기 = 간격 × 이 값")]
        [Min(0.1f)] public float thornSize = 1.35f;

        [Header("바퀴 (WheelHub)")]
        public GameObject wheelPrefab;
        [Tooltip("바퀴 지름 = 그레이박스 원판 지름 × 이 값")]
        [Min(0.1f)] public float wheelScale = 1f;
        [Tooltip("바퀴 색 배율 (뒤에 있는 장식 — 발판과 헷갈리지 않게 어둡게)")]
        public Color wheelTint = new Color(0.45f, 0.44f, 0.5f);

        [Header("바람 · 폭포 효과")]
        [Tooltip("흐르는 줄무늬 재질 (CarrotDrop/FlowFx)")]
        public Material windMaterial;
        [Tooltip("상승기류 재질 (휘어 오르는 바람 줄기 — CarrotDrop/FlowFx의 _Sway). 없으면 windMaterial")]
        public Material updraftMaterial;
        public Material waterMaterial;
        public Color updraftColor = new Color(0.8f, 1f, 0.95f, 0.5f);
        public Color crosswindColor = new Color(1f, 1f, 1f, 0.5f);
        public Color waterColor = new Color(0.45f, 0.75f, 1f, 0.6f);
        [Tooltip("줄무늬가 흐르는 빠르기 (m/s) — 보이는 것만, 실제 세기와 무관")]
        public float updraftFlowSpeed = 5f;
        public float crosswindFlowSpeed = 7f;
        public float waterFlowSpeed = 9f;
        [Tooltip("폭포를 토끼 앞에도 한 겹 더 그릴 때의 진하기 (0 = 안 그림). 토끼가 물속에 있는 느낌")]
        [Range(0f, 1f)] public float waterFrontAlpha = 0.18f;

        [Header("배경")]
        [Tooltip("배경 재질 (CarrotDrop/Backdrop)")]
        public Material backdropMaterial;
        [Tooltip("배경 그림까지의 깊이 (m, 플레이 면 z = 0 뒤). 멀수록 느리게 흐른다")]
        public float backdropZ = 24f;
        [Tooltip("구간 경계에서 위아래 그림이 겹쳐 섞이는 높이 (m)")]
        public float backdropOverlap = 9f;
        [Tooltip("배경 밝기 (1 = 그림 그대로). 발판보다 어둡게")]
        [Range(0f, 1.5f)] public float backdropBrightness = 0.72f;
        [Tooltip("배경 채도 낮추기 (0 = 그대로, 1 = 흑백)")]
        [Range(0f, 1f)] public float backdropDesaturate = 0.35f;
        [Tooltip("배경 그림을 하늘색으로 물들이는 정도 (안개)")]
        [Range(0f, 1f)] public float backdropHaze = 0.25f;
        [Tooltip("하늘(맨 뒤 색 판)까지의 깊이 (m)")]
        public float skyZ = 90f;
        [Tooltip("배경 소품 깊이 범위 (m). 플레이 면(z -2 ~ 2)보다 반드시 뒤")]
        public Vector2 propZ = new Vector2(7f, 16f);
        [Tooltip("구간마다 놓는 배경 소품 수")]
        [Min(0)] public int propsPerSection = 7;
        [Tooltip("배경 소품 높이 범위 (m)")]
        public Vector2 propHeight = new Vector2(9f, 16f);
        [Tooltip("배경 소품 색 배율 (어둡게)")]
        public Color propTint = new Color(0.55f, 0.56f, 0.62f, 1f);
        [Tooltip("배경 소품 놓는 자리 난수 씨앗")]
        public int propSeed = 7;

        /// <summary>에셋 값이 바뀌었을 때 (에디터 미리보기가 듣는다)</summary>
        public static event Action Changed;

        public Skin FindSkin(string key)
        {
            if (skins == null) return null;
            foreach (var s in skins) if (s != null && s.key == key) return s;
            return null;
        }

        public float SectionBottom(int i) => i + 1 < sections.Length ? sections[i + 1].topY : mapBottom;

        /// <summary>높이 y가 드는 구간 번호 (범위 밖이면 가까운 쪽)</summary>
        public int SectionIndex(float y)
        {
            if (sections == null || sections.Length == 0) return -1;
            for (int i = 0; i < sections.Length; i++)
                if (y > SectionBottom(i)) return i;
            return sections.Length - 1;
        }

        static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _hooked = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!_hooked)
            {
                _hooked = true;
                SceneManager.sceneLoaded += (scene, mode) => LevelArtRuntime.Build(scene, false);
            }
            LevelArtRuntime.Build(SceneManager.GetActiveScene(), false);
        }

        void OnValidate()
        {
            if (Application.isPlaying) LevelArtRuntime.RebuildSoon();
            Changed?.Invoke();
        }
    }
}
