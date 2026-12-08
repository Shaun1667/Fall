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
    /// 한 판의 진행: 시간 · 깊이 · 구간 이름 표시 · 일시정지(PauseMenu, Esc) · 클리어(황금 당근).
    /// 체크포인트 · 게임 오버 없음 (기획서 8장). 혹시 맵 밖으로 빠지면(safetyY 아래) 시작 위치로 옮긴다 — 레벨 구멍 안전망일 뿐 규칙이 아니다.
    /// 화면은 Pop과 같은 모양을 실행 시 만든다(UIKit, 2026-12-07 사용자 "타이틀 · 엔딩 · 인게임 UI를 Pop과 같게") — Drop 씬은 고치지 않는다.
    ///  - HUD: 왼쪽 위 어두운 상자(Pop: 시간 46 굵게 + "최고 …") 아래에 같은 모양 상자 하나 더(깊이 · 당근밭까지 · 우산 상태)
    ///  - 클리어(황금 당근): Pop 클리어 화면 — "황금 당근!" · 새 기록! · 이번 기록 · 최고 기록 · [다시 하기] [타이틀로]
    ///  - 일시정지: PauseMenu (Pop과 같음). R = 일시정지 · 클리어 화면에서 처음부터.
    /// 기록은 ClearRecord(PlayerPrefs "CarrotDrop.BestMs").
    /// </summary>
    [DefaultExecutionOrder(-50)]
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
        [Tooltip("[타이틀로]가 여는 씬")]
        public string titleSceneName = "Title";

        float _time;
        bool _cleared;
        int _sectionIndex = -1;
        float _bannerTimer;

        // HUD
        Text _timerText;
        Text _hudBestText;
        Text _depthText;
        Text _leftText;
        Text _umbrellaText;
        Text _banner;
        CanvasGroup _bannerGroup;
        // 클리어 화면
        GameObject _clearPanel;
        Text _clearTimeText;
        Text _clearBestText;
        GameObject _newRecordLabel;
        PauseMenu _pause;

        public float ElapsedTime => _time;
        public bool Cleared => _cleared;
        /// <summary>이번 판이 최고 기록이었는가 (클리어 뒤)</summary>
        public bool LastWasNewRecord { get; private set; }
        /// <summary>클리어했을 때 (한 판에 한 번)</summary>
        public event Action RunCleared;

        void OnEnable() => Instance = this; // Play 중 스크립트를 다시 불러와도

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
            _hudBestText.text = "최고 " + ClearRecord.BestText;
        }

        /// <summary>클리어 (황금 당근). CarrotPickup이 부른다. 한 판에 한 번만.</summary>
        public void Clear()
        {
            if (_cleared) return;
            if (PauseMenu.IsPaused && _pause != null) _pause.Resume();
            _cleared = true;
            if (player != null) player.SetControlLocked(true);

            LastWasNewRecord = ClearRecord.Submit(_time);
            _timerText.text = ClearRecord.Format(_time);
            _clearTimeText.text = "이번 기록  " + ClearRecord.Format(_time);
            _clearBestText.text = "최고 기록  " + ClearRecord.BestText;
            _newRecordLabel.SetActive(LastWasNewRecord);
            _hudBestText.text = "최고 " + ClearRecord.BestText;
            _clearPanel.SetActive(true);
            RunCleared?.Invoke();

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            Debug.Log($"[CarrotDrop] 클리어 {ClearRecord.Format(_time)} (최고 {ClearRecord.BestText}{(LastWasNewRecord ? ", 새 기록" : "")})");
        }

        /// <summary>다시 하기: 지금 씬을 다시 불러온다</summary>
        public void Retry()
        {
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>타이틀로</summary>
        public void GoTitle()
        {
            Time.timeScale = 1f;
            GameInput.GameplayBlocked = false;
            SceneManager.LoadScene(titleSceneName);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if ((PauseMenu.IsPaused || _cleared) && kb != null && kb.rKey.wasPressedThisFrame)
            {
                Retry();
                return;
            }

            if (!_cleared && !PauseMenu.IsPaused) _time += Time.deltaTime;
            if (!_cleared) _timerText.text = ClearRecord.Format(_time);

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
            if (_bannerTimer > 0f)
            {
                float shown = sectionBannerTime - _bannerTimer;
                _bannerGroup.alpha = Mathf.Clamp01(Mathf.Min(shown / 0.25f, _bannerTimer / 0.5f));
            }

            float startY = startPoint != null ? startPoint.position.y : y;
            float depth = Mathf.Max(0f, startY - y);
            float left = Mathf.Max(0f, y - goalY);
            _depthText.text = $"깊이 {depth:0} m";
            _leftText.text = $"당근밭까지 {left:0} m";
            if (player.UmbrellaFlipped) { _umbrellaText.text = "우산 뒤집힘"; _umbrellaText.color = UIKit.NewRecordRed; }
            else if (player.UmbrellaLocked) { _umbrellaText.text = "우산 잠김(기류)"; _umbrellaText.color = UIKit.GoldSoft; }
            else if (player.UmbrellaOpen) { _umbrellaText.text = "우산 폄"; _umbrellaText.color = UIKit.Cream; }
            else { _umbrellaText.text = "우산 접음"; _umbrellaText.color = UIKit.Hint; }
        }

        // ───────────────────────── 화면 (Pop Mountain GameUI와 같은 자리 · 색 · 크기) ─────────────────────────

        void BuildHud()
        {
            UIKit.EnsureEventSystem();
            var canvas = UIKit.MakeCanvas(transform, "GameUI (runtime)", 10).transform;

            // HUD 상자 1 = Pop 그대로: 왼쪽 위 (24,-24), 250×92, 시간 46 굵게 · 최고 22 금색
            var hud = UIKit.Panel(canvas, "HUD", UIKit.HudBox);
            UIKit.Rect(hud.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(250f, 92f), new Vector2(0f, 1f));
            _timerText = UIKit.Label(hud.transform, "Timer", "00:00.00", 46, true, UIKit.Cream, TextAnchor.MiddleLeft);
            UIKit.Rect(_timerText.gameObject, new Vector2(0f, 0.38f), Vector2.one, new Vector2(4f, -2f), new Vector2(-28f, -4f), new Vector2(0.5f, 0.5f));
            _hudBestText = UIKit.Label(hud.transform, "Best", "최고 —:—", 22, false, new Color(1f, 0.85f, 0.45f, 0.95f), TextAnchor.MiddleLeft);
            UIKit.Rect(_hudBestText.gameObject, Vector2.zero, new Vector2(1f, 0.4f), new Vector2(4f, 3f), new Vector2(-28f, -6f), new Vector2(0.5f, 0.5f));

            // HUD 상자 2 (Carrot Drop): 같은 모양 · 같은 폭, 바로 아래 (간격 12) — 깊이 34 굵게 · 당근밭까지 22 금색 · 우산 22 (상태 색)
            var info = UIKit.Panel(canvas, "Depth", UIKit.HudBox);
            UIKit.Rect(info.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -128f), new Vector2(250f, 116f), new Vector2(0f, 1f));
            _depthText = UIKit.Label(info.transform, "DepthText", "깊이 0 m", 34, true, UIKit.Cream, TextAnchor.MiddleLeft);
            UIKit.Rect(_depthText.gameObject, new Vector2(0f, 0.62f), Vector2.one, new Vector2(4f, -2f), new Vector2(-28f, -4f), new Vector2(0.5f, 0.5f));
            _leftText = UIKit.Label(info.transform, "LeftText", "당근밭까지 0 m", 22, false, new Color(1f, 0.85f, 0.45f, 0.95f), TextAnchor.MiddleLeft);
            UIKit.Rect(_leftText.gameObject, new Vector2(0f, 0.33f), new Vector2(1f, 0.62f), new Vector2(4f, 0f), new Vector2(-28f, 0f), new Vector2(0.5f, 0.5f));
            _umbrellaText = UIKit.Label(info.transform, "UmbrellaText", "우산 접음", 22, false, UIKit.Hint, TextAnchor.MiddleLeft);
            UIKit.Rect(_umbrellaText.gameObject, Vector2.zero, new Vector2(1f, 0.33f), new Vector2(4f, 3f), new Vector2(-28f, -6f), new Vector2(0.5f, 0.5f));

            // 구간 이름 (Pop에는 없음 — Pop 제목 색 · 그림자로, 잠깐 나타났다 사라짐)
            _banner = UIKit.Label(canvas, "SectionBanner", "", 64, true, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.At(_banner.gameObject, 0.5f, 0.78f, 1400f, 100f);
            _bannerGroup = _banner.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _banner.gameObject.SetActive(false);

            BuildClearPanel(canvas);

            _pause = GetComponent<PauseMenu>();
            if (_pause == null) _pause = gameObject.AddComponent<PauseMenu>();
            _pause.BuildPanel(canvas);
        }

        /// <summary>
        /// Pop GameUI/ClearPanel 그대로: 전체 어둡게(검정 55 %) · 상자 680×560 · 제목(84 %, 96 굵게 금색) · 새 기록!(69 %, 34 굵게 빨강) ·
        /// 이번 기록(57 %, 44) · 최고 기록(45 %, 34 금색) · [다시 하기](27 %, 340×84 주황) · [타이틀로](11 %, 340×72 회청)
        /// </summary>
        void BuildClearPanel(Transform canvas)
        {
            var dim = UIKit.Panel(canvas, "ClearPanel", new Color(0f, 0f, 0f, 0.55f));
            UIKit.Fill(dim.gameObject);
            var box = UIKit.Panel(dim.transform, "Box", UIKit.DialogBox);
            UIKit.At(box.gameObject, 0.5f, 0.5f, 680f, 560f);

            var title = UIKit.Label(box.transform, "Title", "황금 당근!", 96, true, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.At(title.gameObject, 0.5f, 0.84f, 640f, 130f);
            var nr = UIKit.Label(box.transform, "NewRecord", "새 기록!", 34, true, UIKit.NewRecordRed, TextAnchor.MiddleCenter);
            UIKit.At(nr.gameObject, 0.5f, 0.69f, 400f, 50f);
            _newRecordLabel = nr.gameObject;
            _clearTimeText = UIKit.Label(box.transform, "RunTime", "이번 기록  00:00.00", 44, false, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.At(_clearTimeText.gameObject, 0.5f, 0.57f, 640f, 64f);
            _clearBestText = UIKit.Label(box.transform, "BestTime", "최고 기록  —:—", 34, false, UIKit.GoldSoft, TextAnchor.MiddleCenter);
            UIKit.At(_clearBestText.gameObject, 0.5f, 0.45f, 640f, 54f);

            var retry = UIKit.MakeButton(box.transform, "RetryButton", "다시 하기", UIKit.ButtonOrange, UIKit.ButtonDarkLabel, 0.27f, 340f, 84f);
            retry.onClick.AddListener(Retry);
            var toTitle = UIKit.MakeButton(box.transform, "TitleButton", "타이틀로", UIKit.ButtonSlate, UIKit.Cream, 0.11f, 340f, 72f);
            toTitle.onClick.AddListener(GoTitle);

            _clearPanel = dim.gameObject;
            _clearPanel.SetActive(false);
        }
    }
}
