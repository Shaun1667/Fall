using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// 시작 화면 (Pop TitleScreen과 같다): [시작] → Drop, [종료] → 게임 끝(에디터에서는 Play 멈춤), 최고 기록 표시.
    /// 화면 배치는 Pop Title.unity와 같은 자리 · 색 · 크기 (BuildUI, 메뉴 Carrot Drop/Setup/Build Title Scene이 씬에 만들어 저장).
    /// 버튼 참조가 비어 있으면 실행 시 BuildUI로 만든다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        public string gameSceneName = "Drop";
        public Button startButton;
        public Button quitButton;
        public Text bestText;

        public const string TitleText = "Fall";
        public const string SubtitleText = "우산 하나로, 저 아래 황금 당근까지";
        public const string ControlsText = "A/D 이동   Space 점프   공중에서 Space 꾹 우산   W/S 시점   Esc 일시정지";

        void Awake()
        {
            if (startButton == null && quitButton == null) BuildUI(transform, this);
            UIKit.EnsureEventSystem();
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
        }

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (bestText != null) bestText.text = "최고 기록  " + ClearRecord.BestText;
        }

        public void StartGame() => SceneManager.LoadScene(gameSceneName);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Pop Title.unity의 TitleUI 아래 그대로: 바닥 띠(아래 16 %) · 제목(77 %) · 부제(59.5 %) · 최고 기록(50 %) · [시작](38 %) · [종료](27 %) · 조작 안내(8 %).
        /// root = Canvas가 붙을 오브젝트(없으면 붙인다).
        /// </summary>
        public static void BuildUI(Transform root, TitleScreen target)
        {
            if (root.GetComponent<Canvas>() == null)
            {
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                root.gameObject.AddComponent<GraphicRaycaster>();
            }

            var ground = UIKit.Panel(root, "Ground", UIKit.TitleGround);
            ground.raycastTarget = false;
            UIKit.Rect(ground.gameObject, Vector2.zero, new Vector2(1f, 0.16f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

            var title = UIKit.Label(root, "Title", TitleText, 160, true, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.At(title.gameObject, 0.5f, 0.77f, 1400f, 230f);

            var sub = UIKit.Label(root, "Subtitle", SubtitleText, 44, false, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.At(sub.gameObject, 0.5f, 0.595f, 1400f, 70f);

            var best = UIKit.Label(root, "BestTime", "최고 기록  —:—", 36, false, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.At(best.gameObject, 0.5f, 0.5f, 900f, 56f);

            var start = UIKit.MakeButton(root, "StartButton", "시작", UIKit.ButtonOrange, UIKit.ButtonDarkLabel, 0.38f, 360f, 96f);
            var quit = UIKit.MakeButton(root, "QuitButton", "종료", UIKit.ButtonSlate, UIKit.Cream, 0.27f, 360f, 80f);

            var hint = UIKit.Label(root, "ControlsHint", ControlsText, 26, false, UIKit.Hint, TextAnchor.MiddleCenter);
            UIKit.At(hint.gameObject, 0.5f, 0.08f, 1600f, 44f);

            if (target != null)
            {
                target.startButton = start;
                target.quitButton = quit;
                target.bestText = best;
            }
        }
    }
}
