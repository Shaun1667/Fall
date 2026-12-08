using UnityEngine;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// Pop KoreanUIFont와 같다: 이 오브젝트 아래 모든 UI Text에 한글이 나오는 OS 글꼴(맑은 고딕 등)을 실행 시 입힌다.
    /// 글꼴 파일을 프로젝트에 넣지 않으려고 OS 글꼴을 쓴다. 못 찾으면 원래 글꼴 그대로.
    /// 실행 중 코드로 만드는 UI(UIKit)도 GetFont()로 같은 글꼴을 쓴다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class KoreanUIFont : MonoBehaviour
    {
        public string[] osFontNames = { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial" };

        /// <summary>안드로이드 등에서 한글이 들어 있는 시스템 글꼴 이름 후보 (코드 고정, 씬 값과 무관)</summary>
        static readonly string[] extraFontNames =
        {
            "Noto Sans CJK KR", "NotoSansCJK", "Noto Sans CJK", "Noto Sans KR", "Noto Sans CJK JP",
            "Droid Sans Fallback", "DroidSansFallback", "NanumGothic"
        };

        static readonly string[] defaultNames = { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial" };

        static Font _font;

        /// <summary>한글 OS 글꼴 (한 번 만들어 같이 쓴다). 못 만들면 null.</summary>
        public static Font GetFont(string[] names = null)
        {
            if (_font == null)
            {
                try { _font = Font.CreateDynamicFontFromOSFont(BuildCandidates(names ?? defaultNames), 32); }
                catch { _font = null; }
            }
            return _font;
        }

        void Awake()
        {
            var f = GetFont(osFontNames);
            if (f == null) return;
            foreach (var t in GetComponentsInChildren<Text>(true)) t.font = f;
        }

        static string[] BuildCandidates(string[] names)
        {
            var list = new System.Collections.Generic.List<string>();
            string last = null;
            if (names != null)
            {
                foreach (var n in names)
                {
                    if (string.IsNullOrEmpty(n)) continue;
                    if (n == "Arial") { last = n; continue; } // 한글이 없는 Arial은 맨 뒤로
                    if (!list.Contains(n)) list.Add(n);
                }
            }
            foreach (var n in extraFontNames) if (!list.Contains(n)) list.Add(n);
            if (last != null) list.Add(last);
            return list.ToArray();
        }
    }
}
