using System;
using Carrot.Input;
using Carrot.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// 한 판 중 Esc 일시정지 (Pop PauseMenu와 같다). RunManager가 실행 시 붙이고 화면(BuildPanel)을 만든다 — Drop 씬은 고치지 않는다.
    /// Esc → 일시정지 화면(어두운 배경, "일시정지", [돌아가기] [게임 종료]). Esc 다시 · [돌아가기] → 계속.
    /// 일시정지 중: Time.timeScale 0(들어가기 전 값을 기억했다가 되돌림), 타이머 멈춤(RunManager), 게임 조작 입력 무시(GameInput.GameplayBlocked), 커서 보임.
    /// 클리어 뒤 · 조작 잠금 중 · timeScale이 이미 0이면 Esc는 아무것도 안 한다.
    /// </summary>
    [DefaultExecutionOrder(-60)] // PlayerController보다 먼저: 같은 프레임의 입력부터 막는다
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        /// <summary>지금 일시정지 중인가</summary>
        public static bool IsPaused { get; private set; }
        /// <summary>일시정지 바뀜 (true = 멈춤)</summary>
        public static event Action<bool> PausedChanged;

        /// <summary>일시정지 들어가기 직전 Time.timeScale (일시정지 중에만 뜻 있음)</summary>
        public static float TimeScaleBeforePause { get; private set; } = 1f;

        [Header("일시정지 화면")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button quitButton;

        RunManager _run;
        PlayerController _player;
        bool _prevCursorVisible;
        CursorLockMode _prevCursorLock;
        bool _wired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPaused = false;
            TimeScaleBeforePause = 1f;
            PausedChanged = null;
            Instance = null;
        }

        void OnEnable() => Instance = this;

        void Awake()
        {
            Instance = this;
            _run = GetComponent<RunManager>();
            if (_run == null) _run = FindFirstObjectByType<RunManager>();
            Wire();
        }

        /// <summary>패널 · 버튼을 넣은 뒤 부른다 (두 번 불러도 한 번만 연결)</summary>
        public void Wire()
        {
            if (pausePanel != null) pausePanel.SetActive(IsPaused);
            if (_wired || resumeButton == null) return;
            _wired = true;
            resumeButton.onClick.AddListener(Resume);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        }

        void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();
        }

        void OnDisable()
        {
            if (IsPaused) Resume();
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!GameInput.PausePressed) return;
            if (IsPaused) Resume();
            else if (CanPause) Pause();
        }

        /// <summary>지금 일시정지할 수 있는가: 한 판 진행 중, 클리어 전, 조작 잠금 아님, 시간이 흐르는 중</summary>
        public bool CanPause
        {
            get
            {
                if (IsPaused) return false;
                if (Time.timeScale <= 0f) return false;
                if (_run != null && _run.Cleared) return false;
                if (_player == null) _player = FindFirstObjectByType<PlayerController>();
                if (_player != null && _player.ControlLocked) return false;
                return true;
            }
        }

        public void Pause()
        {
            if (!CanPause) return;
            TimeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
            IsPaused = true;
            GameInput.GameplayBlocked = true;

            _prevCursorVisible = Cursor.visible;
            _prevCursorLock = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (pausePanel != null) pausePanel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            PausedChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            GameInput.GameplayBlocked = false;
            Time.timeScale = TimeScaleBeforePause;

            Cursor.visible = _prevCursorVisible;
            Cursor.lockState = _prevCursorLock;

            if (pausePanel != null) pausePanel.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            PausedChanged?.Invoke(false);
        }

        /// <summary>[게임 종료]: 게임을 끝낸다(에디터에서는 Play 멈춤)</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Pop Mountain GameUI/PausePanel과 같은 화면: 전체 어둡게(검정 60 %) · 가운데 상자 600×440 ·
        /// "일시정지"(78 %, 84 굵게 금색) · [돌아가기](45 %, 340×84 주황) · [게임 종료](20 %, 340×72 회청) · 안내(5 %).
        /// </summary>
        public void BuildPanel(Transform canvas)
        {
            var dim = UIKit.Panel(canvas, "PausePanel", new Color(0f, 0f, 0f, 0.6f));
            UIKit.Fill(dim.gameObject);
            var box = UIKit.Panel(dim.transform, "Box", UIKit.DialogBox);
            UIKit.At(box.gameObject, 0.5f, 0.5f, 600f, 440f);

            var title = UIKit.Label(box.transform, "Title", "일시정지", 84, true, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.At(title.gameObject, 0.5f, 0.78f, 560f, 120f);
            resumeButton = UIKit.MakeButton(box.transform, "ResumeButton", "돌아가기", UIKit.ButtonOrange, UIKit.ButtonDarkLabel, 0.45f, 340f, 84f);
            quitButton = UIKit.MakeButton(box.transform, "QuitButton", "게임 종료", UIKit.ButtonSlate, UIKit.Cream, 0.2f, 340f, 72f);
            var hint = UIKit.Label(box.transform, "Hint", "Esc 계속하기   R 처음부터", 24, false, new Color(0.85f, 0.88f, 0.82f, 0.7f), TextAnchor.MiddleCenter);
            UIKit.At(hint.gameObject, 0.5f, 0.05f, 400f, 34f);

            pausePanel = dim.gameObject;
            Wire();
        }
    }
}
