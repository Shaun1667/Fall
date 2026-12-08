using Carrot.Level;
using Carrot.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Carrot.Game
{
    /// <summary>
    /// 주인공 그래픽(토끼 · 우산 · 황금 당근) 연결. `Assets/_Game/Resources/HeroArt.asset` 하나를 두고,
    /// 씬이 열릴 때마다 RabbitVisual · CarrotPickup을 찾아 그 아래에 프리팹을 만든다 — 씬 파일은 고치지 않는다.
    /// useHeroArt를 끄면 예전 그레이박스 그대로다. 에셋 · 프리팹은 메뉴 Carrot Drop/Setup/Build Hero Art가 만든다.
    /// 크기(rabbitScale · umbrellaScale · carrotScale)는 이 에셋에서 고치고, 실행 중 · 에디터 미리보기(Editor/HeroArtEditPreview) 모두 바로 따른다.
    /// </summary>
    public class HeroArt : ScriptableObject
    {
        public const string ResourceName = "HeroArt";

        [Tooltip("끄면 그레이박스 그대로 (Play를 누르지 않은 Scene · Game 뷰 미리보기도)")]
        public bool useHeroArt = true;
        [Tooltip("토끼 + 우산 (RabbitModelVisual이 루트에 붙은 프리팹)")]
        public GameObject rabbitModelPrefab;
        [Tooltip("황금 당근 + 빛 (GoldenCarrotVisual이 루트에 붙은 프리팹)")]
        public GameObject goldenCarrotPrefab;

        [Header("크기 (보이는 것만 — 캡슐 · 판정과 무관, Docs/BALANCE.md 4장)")]
        [Tooltip("토끼 모델 배율. 모델 키 1 m(귀 포함) × 1.6 → 1.6 m, 머리 꼭대기가 캡슐(1.2 m) 꼭대기쯤")]
        [Min(0.01f)] public float rabbitScale = 1.6f;
        [Tooltip("우산 배율. 1.5 → 편 지름 약 1.3 m, 접은 길이 약 1.75 m")]
        [Min(0.01f)] public float umbrellaScale = 1.5f;
        [Tooltip("황금 당근 모델 배율. 부모(1.2) × 1.7 → 키 약 2 m")]
        [Min(0.01f)] public float carrotScale = 1.7f;

        /// <summary>에셋 값이 바뀌었을 때 (에디터 미리보기가 듣는다)</summary>
        public static event System.Action Changed;

        static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _hooked = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!_hooked)
            {
                _hooked = true;
                SceneManager.sceneLoaded += (scene, mode) => AttachAll();
            }
            AttachAll();
        }

        /// <summary>에디터 미리보기 인스턴스 (저장하지 않는 것) — 실행 시 붙이는 것과 구분</summary>
        public static bool IsPreview(Component c) => c != null && (c.gameObject.hideFlags & HideFlags.DontSave) != 0;

        /// <summary>열린 씬의 토끼 · 황금 당근에 모델을 붙인다 (이미 붙었으면 건너뜀)</summary>
        public static void AttachAll()
        {
            var art = Resources.Load<HeroArt>(ResourceName);
            if (art == null || !art.useHeroArt) return;

            if (art.rabbitModelPrefab != null)
            {
                foreach (var legacy in FindObjectsByType<RabbitVisual>(FindObjectsSortMode.None))
                {
                    var player = legacy.player != null ? legacy.player : legacy.GetComponent<PlayerController>();
                    if (player == null) continue;
                    if (HasAttached<RabbitModelVisual>(player.transform)) continue;
                    var go = Instantiate(art.rabbitModelPrefab, player.transform, false);
                    go.name = art.rabbitModelPrefab.name + " (runtime)";
                    var vis = go.GetComponent<RabbitModelVisual>();
                    if (vis != null)
                    {
                        vis.SetScales(art.rabbitScale, art.umbrellaScale);
                        vis.Init(player, legacy);
                    }
                }
            }

            if (art.goldenCarrotPrefab != null)
            {
                foreach (var carrot in FindObjectsByType<CarrotPickup>(FindObjectsSortMode.None))
                {
                    if (HasAttached<GoldenCarrotVisual>(carrot.transform)) continue;
                    var go = Instantiate(art.goldenCarrotPrefab, carrot.transform, false);
                    go.name = art.goldenCarrotPrefab.name + " (runtime)";
                    var vis = go.GetComponent<GoldenCarrotVisual>();
                    if (vis != null) vis.SetScale(art.carrotScale);
                    var r = carrot.GetComponent<MeshRenderer>();
                    if (r != null) r.enabled = false;
                }
            }
        }

        // 에디터 미리보기가 남아 있으면 지우고, 실행용으로 붙은 것만 '이미 붙음'으로 센다
        static bool HasAttached<T>(Transform root) where T : Component
        {
            bool found = false;
            foreach (var v in root.GetComponentsInChildren<T>(true))
            {
                if (IsPreview(v)) { v.gameObject.SetActive(false); Destroy(v.gameObject); continue; }
                found = true;
            }
            return found;
        }

        /// <summary>열린 씬의 토끼 · 황금 당근 모델에 지금 크기 값을 넣는다</summary>
        public void ApplyScalesToAll()
        {
            foreach (var v in FindObjectsByType<RabbitModelVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                v.SetScales(rabbitScale, umbrellaScale);
            foreach (var v in FindObjectsByType<GoldenCarrotVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                v.SetScale(carrotScale);
        }

        void OnValidate()
        {
            if (Application.isPlaying) ApplyScalesToAll();
            Changed?.Invoke();
        }
    }
}
