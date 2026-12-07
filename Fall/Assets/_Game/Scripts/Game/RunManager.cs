using System;
using Carrot.Input;
using Carrot.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// 한 판의 진행: 시간 · 당근 수 · 깊이 · 구간 이름 표시 · 일시정지(Esc) · 클리어(황금 당근).
    /// 체크포인트 · 게임 오버 없음 (기획서 8장). 혹시 맵 밖으로 빠지면(safetyY 아래) 시작 위치로 옮긴다 — 레벨 구멍 안전망일 뿐 규칙이 아니다.
    /// HUD는 실행 시 만든다 (그레이박스 단계). 글꼴은 OS의 맑은 고딕.
    /// </summary>
    public class RunManager : MonoBehaviour
    {
        [Serializable]
        public struct Section
        {
            public string name;
            [Tooltip("구간 맨 위 y. 토끼가 이 아래로 내려오면 이 구간")]
            public float topY;
        }

        public static RunManager Instance { get; private set; }

        public PlayerController player;
        [Tooltip("시작 위치 (깊이 0)")]
        public Transform startPoint;
        [Tooltip("황금 당근 y (남은 깊이 계산)")]
        public float goalY;
        [Tooltip("이 아래로 빠지면 시작 위치로 (맵 구멍 안전망)")]
        public float safetyY = -20f;
        [Tooltip("위에서 아래 순서")]
        public Section[] sections = Array.Empty<Section>();
        [Tooltip("구간 이름을 보여 주는 시간 (s)")]
        public float sectionBannerTime = 2.5f;

        float _time;
        bool _cleared;
        bool _paused;
        int _sectionIndex = -1;
        float _bannerTimer;

        Text _hud;
        Text _banner;
        Text _center;
        Font _font;

        public float ElapsedTime => _time;
        public bool Cleared => _cleared;

        void Awake()
        {
            Instance = this;
            BuildHud();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = false;
        }

        void Start()
        {
            if (player != null && startPoint != null) player.Teleport(startPoint.position);
        }

        public void Clear()
        {
            if (_cleared) return;
            _cleared = true;
            if (player != null) player.SetControlLocked(true);
            int best = PlayerPrefs.GetInt("CarrotDrop.BestMs", 0);
            int ms = Mathf.RoundToInt(_time * 1000f);
            bool record = best == 0 || ms < best;
            if (record) PlayerPrefs.SetInt("CarrotDrop.BestMs", ms);
            _center.text = $"황금 당근을 찾았다!\n\n{FormatTime(_time)}" +
                           (record ? "\n최고 기록!" : $"\n최고 기록 {FormatTime(best / 1000f)}") +
                           "\n\nR 다시 하기";
            _center.gameObject.SetActive(true);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (GameInput.PausePressed && !_cleared) SetPaused(!_paused);
            if ((_paused || _cleared) && kb != null && kb.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                GameInput.GameplayBlocked = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            if (!_cleared && !_paused) _time += Time.deltaTime;

            if (player == null) return;
            float y = player.transform.position.y;
            if (y < safetyY && startPoint != null) player.Teleport(startPoint.position);

            int idx = -1;
            for (int i = 0; i < sections.Length; i++)
                if (y <= sections[i].topY) idx = i;
            if (idx != _sectionIndex && idx >= 0)
            {
                bool deeper = idx > _sectionIndex;
                _sectionIndex = idx;
                if (deeper || _bannerTimer <= 0f)
                {
                    _banner.text = sections[idx].name;
                    _bannerTimer = sectionBannerTime;
                }
            }
            if (_bannerTimer > 0f) _bannerTimer -= Time.unscaledDeltaTime;
            _banner.gameObject.SetActive(_bannerTimer > 0f);

            float startY = startPoint != null ? startPoint.position.y : y;
            float depth = Mathf.Max(0f, startY - y);
            float left = Mathf.Max(0f, y - goalY);
            string umbrella = player.UmbrellaFlipped ? "우산 뒤집힘" : player.UmbrellaLocked ? "우산 잠김(기류)" : player.UmbrellaOpen ? "우산 폄" : "우산 접음";
            _hud.text = $"깊이 {depth:0} m   (당근밭까지 {left:0} m)\n시간 {FormatTime(_time)}\n{umbrella}";
        }

        void SetPaused(bool paused)
        {
            _paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            GameInput.GameplayBlocked = paused;
            _center.text = "일시정지\n\nEsc 계속   R 처음부터";
            _center.gameObject.SetActive(paused);
        }

        static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            float s = t - m * 60f;
            return $"{m:00}:{s:00.00}";
        }

        void BuildHud()
        {
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 32);
            var canvasGo = new GameObject("HUD (runtime)");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _hud = MakeText(canvasGo.transform, "Stats", TextAnchor.UpperLeft, 30, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(900f, 160f));
            _banner = MakeText(canvasGo.transform, "SectionBanner", TextAnchor.MiddleCenter, 56, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1400f, 100f));
            _banner.gameObject.SetActive(false);
            _center = MakeText(canvasGo.transform, "CenterPanel", TextAnchor.MiddleCenter, 48, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 600f));
            _center.gameObject.SetActive(false);
        }

        Text MakeText(Transform parent, string name, TextAnchor anchor, int size, Vector2 anchorPos, Vector2 offset, Vector2 box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchorPos;
            rt.pivot = anchorPos;
            rt.anchoredPosition = offset;
            rt.sizeDelta = box;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = Color.white;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }
    }
}
