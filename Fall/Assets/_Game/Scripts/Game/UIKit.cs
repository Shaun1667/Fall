using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>
    /// Pop의 uGUI 모양(Title.unity · Mountain.unity GameUI)을 그대로 코드로 만드는 도우미.
    /// 색 · 글자 크기 · 상자 크기는 Pop 씬 값을 옮긴 것이다 (2026-12-07 사용자 "타이틀 · 엔딩 · 인게임 UI를 Pop과 같게").
    /// 기준 해상도 1920×1080, 가로세로 0.5. 글자는 그림자(검정 45 %, 2,-2). 상자는 둥근 모서리 9-slice(Pop의 UISprite와 같은 모양을 실행 시 그림).
    /// </summary>
    public static class UIKit
    {
        // Pop 색
        public static readonly Color Cream = new Color(0.97f, 0.95f, 0.9f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.3f, 1f);
        public static readonly Color GoldSoft = new Color(1f, 0.85f, 0.45f, 1f);
        public static readonly Color NewRecordRed = new Color(1f, 0.45f, 0.35f, 1f);
        public static readonly Color Hint = new Color(0.85f, 0.88f, 0.82f, 0.8f);
        public static readonly Color ButtonOrange = new Color(0.93f, 0.63f, 0.22f, 1f);
        public static readonly Color ButtonSlate = new Color(0.3f, 0.36f, 0.44f, 1f);
        public static readonly Color ButtonDarkLabel = new Color(0.18f, 0.1f, 0.03f, 1f);
        public static readonly Color DialogBox = new Color(0.08f, 0.1f, 0.14f, 0.86f);
        public static readonly Color HudBox = new Color(0.05f, 0.06f, 0.08f, 0.55f);
        public static readonly Color TitleBackground = new Color(0.16f, 0.22f, 0.2f, 1f);
        public static readonly Color TitleGround = new Color(0.1f, 0.14f, 0.12f, 1f);
        static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.45f);

        static Sprite _rounded;

        /// <summary>에디터에서 씬에 저장할 UI를 만들 때(타이틀 씬 빌더)만: 저장되는 에셋(Pop과 같은 기본 UISprite · LegacyRuntime 글꼴)을 쓰게 한다. 실행 중에는 null.</summary>
        public static Sprite SpriteOverride;
        public static Font FontOverride;

        /// <summary>한글 OS 글꼴 (KoreanUIFont와 같은 후보). 못 찾으면 기본 글꼴.</summary>
        public static Font Font
        {
            get
            {
                if (FontOverride != null) return FontOverride;
                var f = KoreanUIFont.GetFont();
                return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>둥근 모서리 상자 (32×32, 반지름 6, 테두리 10 — 9-slice)</summary>
        public static Sprite Rounded
        {
            get
            {
                if (SpriteOverride != null) return SpriteOverride;
                if (_rounded != null) return _rounded;
                const int n = 32;
                const float r = 6f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "UIKit.Rounded", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
                _rounded.name = "UIKit.Rounded";
                _rounded.hideFlags = HideFlags.DontSave;
                return _rounded;
            }
        }

        public static Canvas MakeCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>버튼이 눌리도록 EventSystem이 없으면 만든다 (Input System UI 모듈)</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>가운데 기준 점 앵커(Pop 씬 대부분: x 0.5, y 비율)</summary>
        public static RectTransform At(GameObject go, float ax, float ay, float w, float h)
            => Rect(go, new Vector2(ax, ay), new Vector2(ax, ay), Vector2.zero, new Vector2(w, h), new Vector2(0.5f, 0.5f));

        public static RectTransform Fill(GameObject go)
            => Rect(go, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

        public static Image Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, bool bold, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = ShadowColor;
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>Pop 버튼: 둥근 상자 + 굵은 42 글자, 마우스 올리면 1.08배 밝게 · 누르면 0.8</summary>
        public static Button MakeButton(Transform parent, string name, string label, Color fill, Color labelColor, float ay, float w, float h)
        {
            var img = Panel(parent, name, fill);
            img.raycastTarget = true;
            At(img.gameObject, 0.5f, ay, w, h);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.1f;
            b.colors = cb;
            var t = Label(img.transform, "Label", label, 42, true, labelColor, TextAnchor.MiddleCenter);
            Fill(t.gameObject);
            return b;
        }
    }
}
