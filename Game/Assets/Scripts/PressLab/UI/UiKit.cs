using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 임시 UI 를 코드로 짜기 위한 도우미. 디자이너 시안이 들어오면 스프라이트·색만 바꾸거나 통째로 갈아 끼운다.
    public static class UiKit
    {
        public static readonly Color Panel = Hex(0x1b2026);
        public static readonly Color PanelInk = Hex(0xe8edf1);
        public static readonly Color PanelMuted = Hex(0x8c99a4);
        public static readonly Color Track = new Color(1, 1, 1, 0.1f);
        public static readonly Color Accent = Hex(0xf2bf1d);
        public static readonly Color AccentInk = Hex(0x1d1a10);
        public static readonly Color Paper = Hex(0xf6f8f9);
        public static readonly Color PaperInk = Hex(0x1f262c);
        public static readonly Color PaperMuted = Hex(0x5f6b75);
        public static readonly Color Rule = Hex(0xc3cbd2);
        public static readonly Color Pass = Hex(0x1f5fd6);
        public static readonly Color Fail = Hex(0xd4382a);
        public static readonly Color Warn = Hex(0xc77a00);
        public static readonly Color Chip = new Color(27 / 255f, 32 / 255f, 38 / 255f, 0.78f);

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

        static Sprite rounded, ring;

        // 9-slice 둥근 사각형
        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(fill: true);
        public static Sprite Ring => ring != null ? ring : ring = MakeRounded(fill: false);

        static Sprite MakeRounded(bool fill)
        {
            const int size = 64, radius = 24, stroke = 6;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = fill ? "UiRounded" : "UiRing" };
            var px = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                var cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                var outer = Mathf.Clamp01(radius - d + 0.5f);
                var a = fill ? outer : outer * Mathf.Clamp01(d - (radius - stroke) + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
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

        public static Image Box(string name, Component parent, Color color, Sprite sprite = null, bool raycast = false)
        {
            var img = Node(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2; }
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

        public static Button Button(Component parent, string label, int size, Color bg, Color ink, float height, out Text text)
        {
            var img = Box("Button", parent, bg, Rounded, raycast: true);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1, 1, 1, 0.35f);
            colors.colorMultiplier = 1;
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
    }
}
