using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 임시 UI 를 코드로 짜기 위한 도우미. 2D 시제품처럼 각진 테두리와 딱딱한 그림자를 쓴다.
    // 디자이너 시안이 들어오면 스프라이트·색만 바꾸거나 통째로 갈아 끼운다.
    public static class UiKit
    {
        // 시제품(Prototypes/press-test-lab-2d.html)의 색
        public static readonly Color Ink = Hex(0x11141a);     // 도트 외곽선 색 (사무실 시안 --ink)
        public static readonly Color Panel = Hex(0x1b1f28);
        public static readonly Color Panel2 = Hex(0x262c38);
        public static readonly Color PanelInk = Hex(0xeef1f4);
        public static readonly Color PanelMuted = Hex(0x929cab);
        public static readonly Color Edge = Hex(0x0a0c10);   // 테두리·그림자
        public static readonly Color Accent = Hex(0xf2c94c);
        public static readonly Color AccentInk = Hex(0x1e1a0e);
        public static readonly Color Paper = Hex(0xedf1f3);
        public static readonly Color PaperInk = Hex(0x1f262c);
        public static readonly Color PaperMuted = Hex(0x5d6872);
        public static readonly Color Rule = Hex(0xb9c3cb);
        public static readonly Color Pass = Hex(0x3d7dff);
        public static readonly Color Fail = Hex(0xff5543);
        public static readonly Color Warn = Hex(0xf0a020);
        public static readonly Color PassInk = Hex(0x1f5fd6);    // 종이 위의 파랑·빨강은 조금 진하게
        public static readonly Color FailInk = Hex(0xd4382a);
        public static readonly Color Dim = new Color(20 / 255f, 24 / 255f, 33 / 255f, 0.72f);

        public const float Border = 6, ShadowSize = 8;  // 1080p 기준 px

        // 한글 글꼴. 폰트 에셋이 지정되지 않으면 OS 글꼴을 쓴다 (웹 빌드에서는 OS 글꼴을 못 쓰므로 에셋이 필요하다).
        public static Font FontOverride;
        static Font body, mono;
        static readonly string[] BodyNames = { "Malgun Gothic", "Noto Sans KR", "Apple SD Gothic Neo", "NanumGothic", "Noto Sans CJK KR" };
        static readonly string[] MonoNames = { "Consolas", "Menlo", "Malgun Gothic", "Noto Sans KR", "Apple SD Gothic Neo" };

        public static Font Body
        {
            get
            {
                if (FontOverride != null) return FontOverride;
                if (body == null) body = Font.CreateDynamicFontFromOSFont(BodyNames, 32);
                return body;
            }
        }

        public static Font Mono
        {
            get
            {
                if (FontOverride != null) return FontOverride;
                if (mono == null) mono = Font.CreateDynamicFontFromOSFont(MonoNames, 32);
                return mono;
            }
        }

        // 제목 글꼴: 제목·제목 패·도장·명패에만 쓴다 (Screens 7장, 10/30 사용자 — 티몬 몬소리체, 시안의 Do Hyeon 자리). 본문·숫자는 위 글꼴 그대로.
        // 지정되지 않으면 Title 은 아무것도 바꾸지 않는다 (본문 글꼴 굵게로 남는다)
        public static Font TitleFont;

        // 글자를 제목 글꼴로 바꾼다. 제목 글꼴은 굵기가 하나(Black)라 굵게 칠하지 않는다
        public static Text Title(Text t)
        {
            if (TitleFont == null) return t;
            t.font = TitleFont;
            t.fontStyle = FontStyle.Normal;
            return t;
        }

        static Sprite framed, outline, dotted, dottedV, tail;

        // 9-slice: 테두리(검정)와 속(흰색)이 함께 든 판, 테두리만 있는 고리. 색은 Image.color 로 입힌다 (검은 테두리는 그대로 검다).
        public static Sprite Framed => framed != null ? framed : framed = MakeFrame(fill: true);
        public static Sprite Outline => outline != null ? outline : outline = MakeFrame(fill: false);

        // 점선 한 칸(켬·끔)과 아래를 향한 세모. 색은 Image.color 로 입힌다
        public static Sprite Dotted => dotted != null ? dotted : dotted = MakeDotted(false);
        public static Sprite DottedV => dottedV != null ? dottedV : dottedV = MakeDotted(true);
        public static Sprite Tail => tail != null ? tail : tail = MakeTail();

        static Sprite MakeDotted(bool vertical)
        {
            int w = vertical ? 1 : 2, h = vertical ? 2 : 1;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = vertical ? "UiDottedV" : "UiDotted" };
            tex.SetPixels32(new[] { new Color32(255, 255, 255, vertical ? (byte)0 : (byte)255), new Color32(255, 255, 255, vertical ? (byte)255 : (byte)0) });
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        // 20×10 계단 세모 (위가 넓다). 늘려 쓰면 도트처럼 계단이 진다
        static Sprite MakeTail()
        {
            const int w = 20, h = 10;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "UiTail" };
            var px = new Color32[w * h];
            for (var r = 0; r < h; r++)
            for (var x = 0; x < w; x++)
                px[(h - 1 - r) * w + x] = x >= r && x <= w - 1 - r ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1), 100, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeFrame(bool fill)
        {
            const int size = 8, edge = 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = fill ? "UiFramed" : "UiOutline",
            };
            var px = new Color32[size * size];
            var ink = (Color32)Edge;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var border = x < edge || y < edge || x >= size - edge || y >= size - edge;
                px[y * size + x] = fill ? (border ? ink : new Color32(255, 255, 255, 255))
                                        : (border ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * edge);
        }

        public static RectTransform Node(string name, Component parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            go.transform.SetParent(parent.transform, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Box(string name, Component parent, Color color, bool raycast = false)
        {
            var img = Node(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        // 검은 테두리(border px)와 딱딱한 그림자(shadow px)가 있는 판
        public static Image Plate(string name, Component parent, Color color, float border = Border, float shadow = ShadowSize, bool raycast = false)
        {
            var img = Box(name, parent, color, raycast);
            img.sprite = Framed;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2f / border;
            if (shadow > 0) HardShadow(img, shadow, shadow);
            return img;
        }

        // 테두리만 있는 판 (칩·자리표시)
        public static Image Ring(string name, Component parent, Color color, float border = 3)
        {
            var img = Box(name, parent, color);
            img.sprite = Outline;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2f / border;
            return img;
        }

        public static void HardShadow(Graphic g, float dx, float dy)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectDistance = new Vector2(dx, -dy);
            s.effectColor = Edge;
            s.useGraphicAlpha = true;
        }

        // 글자 둘레 여덟 방향에 px 만큼 딱딱한 외곽 (사무실 시안 안내 문구의 text-shadow)
        public static void HardOutline(Graphic g, float px, Color color)
        {
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4;
                var s = g.gameObject.AddComponent<Shadow>();
                s.effectDistance = new Vector2(Mathf.Round(Mathf.Cos(a)) * px, Mathf.Round(Mathf.Sin(a)) * px);
                s.effectColor = color;
                s.useGraphicAlpha = true;
            }
        }

        // 가로 점선 (CSS dotted 아래 테두리). thickness px 짜리 네모 점과 같은 폭의 틈
        public static Image DottedLine(Component parent, Color color, float thickness)
        {
            var img = Box("Dots", parent, color);
            img.sprite = Dotted;
            img.type = Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = 1 / thickness;
            Size(img, prefH: thickness, minH: thickness);
            return img;
        }

        // 세로 점선 (CSS dotted 왼쪽 테두리). 높이는 놓인 줄의 높이를 따른다
        public static Image DottedLineV(Component parent, Color color, float thickness)
        {
            var img = Box("Dots", parent, color);
            img.sprite = DottedV;
            img.type = Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = 1 / thickness;
            Size(img, prefW: thickness, minW: thickness);
            return img;
        }

        public static Text Label(Component parent, string text, int size, Color color, TextAnchor align = TextAnchor.UpperLeft,
            bool bold = false, bool mono = false, string name = "Text")
        {
            var t = Node(name, parent).gameObject.AddComponent<Text>();
            t.font = mono ? Mono : Body;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.lineSpacing = 1.1f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static VerticalLayoutGroup VStack(Component c, float spacing, RectOffset pad = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var g = c.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing;
            g.padding = pad ?? new RectOffset();
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = true; g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup HStack(Component c, float spacing, RectOffset pad = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var g = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.padding = pad ?? new RectOffset();
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = false;
            return g;
        }

        public static LayoutElement Size(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float minW = -1, float minH = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var e)) e = c.gameObject.AddComponent<LayoutElement>();
            e.preferredWidth = prefW; e.preferredHeight = prefH;
            e.flexibleWidth = flexW;
            e.minWidth = minW; e.minHeight = minH;
            return e;
        }

        public static void FitHeight(Component c)
        {
            var f = c.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public static void FitBoth(Component c)
        {
            var f = c.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public static RectTransform Spacer(Component parent)
        {
            var rt = Node("Spacer", parent);
            Size(rt, flexW: 1);
            return rt;
        }

        public static Image Line(Component parent, Color color, float thickness)
        {
            var img = Box("Line", parent, color);
            Size(img, prefH: thickness, minH: thickness);
            return img;
        }

        // 손가락으로 누르기 좋은 큰 버튼. 검은 테두리와 아래쪽 그림자가 있고, 누르면 색이 조금 어두워진다.
        public static Button Button(Component parent, string label, int size, Color bg, Color ink, float height, out Text text)
        {
            var img = Plate("Button", parent, bg, Border, 0, raycast: true);
            HardShadow(img, 0, 6);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            text = Label(img.transform, label, size, ink, TextAnchor.MiddleCenter, bold: true);
            Stretch(text.rectTransform);
            Size(img, prefH: height, minH: height);
            return b;
        }

        public static Color Hex(int rgb, float a = 1) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // CSS color-mix(in srgb, a t, b)
        public static Color Mix(Color a, float t, Color b) => Color.Lerp(b, a, t);

        // ---------- 움직임 (실제 시간 기준이라 히트스톱·슬로모션에 묶이지 않는다) ----------

        public static IEnumerator Tween(float duration, Action<float> step)
        {
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                step(t / duration);
                yield return null;
            }
            step(1);
        }

        public static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        // CSS steps(n, end) 처럼 계단식으로 움직인다
        public static float Steps(float t, int n) => t >= 1 ? 1 : Mathf.Floor(Mathf.Clamp01(t) * n) / n;
    }
}
