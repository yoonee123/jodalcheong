using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 글자 역할 (Docs/Design/Screens.md 7.1 — 시안 CSS 의 .t-hero … .t-code 와 같은 이름·같은 값). 값은 UiKit.Spec 한 곳에
    public enum TextRole { Hero, Title, Heading, Label, Body, BodyStrong, Caption, CaptionStrong, Tag, Dialog, Number, NumberLarge, Code }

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
        public static readonly Color Point = Hex(0x3e6e4a);   // 가리킴 색 (0일차 연수의 창 안 표시 — 시안 4판의 선배 조끼색, Screens 2.6)

        public const float Border = 6, ShadowSize = 8;  // 1080p 기준 px
        // 버튼 아래 그림자 (1080p px). 디자이너 11/14 "버튼 입체감" — 그림자를 줄인다 6 → 3 (T-057)
        public const float ButtonShadow = 3;

        // OS 한글 글꼴: 글꼴 파일이 없을 때만 쓴다 (웹 빌드에는 OS 글꼴이 없다)
        static Font osBody, osMono;
        static readonly string[] BodyNames = { "Malgun Gothic", "Noto Sans KR", "Apple SD Gothic Neo", "NanumGothic", "Noto Sans CJK KR" };
        static readonly string[] MonoNames = { "Consolas", "Menlo", "Malgun Gothic", "Noto Sans KR", "Apple SD Gothic Neo" };
        static Font OsBody => osBody != null ? osBody : osBody = Font.CreateDynamicFontFromOSFont(BodyNames, 32);
        static Font OsMono => osMono != null ? osMono : osMono = Font.CreateDynamicFontFromOSFont(MonoNames, 32);

        // 옛 한 화면 씬(LabUI)의 글꼴: 지정하면 OS 글꼴 대신 쓴다. 옛 Label·Button(크기 숫자)만 쓴다
        public static Font FontOverride;
        static Font Body => FontOverride != null ? FontOverride : OsBody;
        static Font Mono => FontOverride != null ? FontOverride : OsMono;

        // ---------- 글자 역할 (정본 Docs/Design/Screens.md 7.1, T-042) ----------
        // 새 게임 쪽(Room/) 글자는 모두 이 역할 중 하나로 그린다 — 자리마다 크기·글꼴·굵기를 정하지 않는다. 색과 맞춤(왼쪽·가운데)은 역할이 아니다.

        // 역할의 글꼴 파일 (Screens 7장 글꼴 줄): 제목 = 티몬 몬소리체(Art/Fonts, 디자이너), 본문 = IBM Plex Sans KR Regular·Bold, 숫자 = DotGothic16 (Fonts, 임시).
        // RoomUI 가 실행할 때 넣는다(씬 메뉴가 찾아 연결). 없는 자리는 지금처럼 OS 글꼴로 돈다: 제목 → 본문 굵게, 굵게 → 본문 + 굵게 칠하기, 숫자 → OS 고정폭.
        // 숫자 글꼴에 없는 글자(한글 등)는 글꼴 임포트 설정의 대체 글꼴(본문 Regular)로 그려진다 (Editor/UiFontSetup)
        public static Font TitleFont, BodyFont, BodyBoldFont, NumberFont;

        enum Face { Display, Body, BodyBold, Data }

        readonly struct RoleSpec
        {
            public readonly Face Face;
            public readonly int Size;       // 1080p px
            public readonly float Line;     // 줄 간격 = 줄 사이 거리 ÷ 크기 (시안 CSS line-height)

            public RoleSpec(Face face, int size, float line)
            {
                Face = face;
                Size = size;
                Line = line;
            }
        }

        // Screens 7.1 의 값 그대로 — 표의 값은 여기 한 곳에만 적는다. 크기는 모두 ⚠ 초기값 (통합 즉석 조정 대상, 바인딩 H8 — 바꾸면 그 역할의 모든 글자가 바뀐다)
        static RoleSpec Spec(TextRole role) => role switch
        {
            TextRole.Hero => new RoleSpec(Face.Display, 120, 1.0f),           // 아주 큰 글자 — 하루 앞뒤 화면 머리의 일차, 엔딩·인사위원회의 큰 글자
            TextRole.Title => new RoleSpec(Face.Display, 64, 1.0f),           // 제목 패 밖의 큰 화면 제목 (게임 제목, 신문 제호 등)
            TextRole.Heading => new RoleSpec(Face.Display, 46, 1.05f),        // 제목 패 글자, 판정 낱말·도장, 제목체 큰 버튼, P01 합격기준 칸
            TextRole.Label => new RoleSpec(Face.Display, 32, 1.1f),           // 칸 띠·표 머리, 꼬리표, 명패, 작은 도장
            TextRole.Body => new RoleSpec(Face.Body, 26, 1.35f),              // 문장, 줄 내용, 말풍선
            TextRole.BodyStrong => new RoleSpec(Face.BodyBold, 26, 1.35f),    // 줄 값, 강조, 문서 아래 버튼 글자
            TextRole.Caption => new RoleSpec(Face.Body, 21, 1.3f),            // 설명·안내·작은 글, 가상 표기
            TextRole.CaptionStrong => new RoleSpec(Face.BodyBold, 21, 1.3f),  // 칸 머리의 작은 글, 키 이름
            TextRole.Tag => new RoleSpec(Face.BodyBold, 17, 1.1f),            // 표의 얇은 이름 띠 (P02 업체 표)
            TextRole.Dialog => new RoleSpec(Face.Body, 39, 1.3f),             // 0일차 연수 대화창의 대사 (Body 의 1.5배, 11/03 사용자)
            TextRole.Number => new RoleSpec(Face.Data, 28, 1.15f),            // 금액·점수·횟수·백분율 (줄 안). 숫자·기호·단위만 — 한글 문구는 본문 역할로
            TextRole.NumberLarge => new RoleSpec(Face.Data, 44, 1.0f),        // 칸 안의 큰 값 (점수 변화, 종합 점수)
            TextRole.Code => new RoleSpec(Face.Data, 21, 1.2f),               // 문서 번호, 키 표시
            _ => new RoleSpec(Face.Body, 26, 1.35f),
        };

        public static int SizeOf(TextRole role) => Spec(role).Size;

        // 한 줄의 칸 높이 (1080p px) = 크기 × 줄 간격
        public static float LineHeight(TextRole role)
        {
            var r = Spec(role);
            return r.Size * r.Line;
        }

        // 한 줄 칸의 위(아래) 끝에서 글자 모양 위(아래) 끝까지 (1080p px). 상하 가운데 보정 뒤라 위아래가 같다.
        // 크기가 다른 두 글자의 모양 끝을 맞출 때 쓴다 (예: 큰 일차 글자 옆 두 줄)
        public static float InkInset(TextRole role) => (LineHeight(role) - MetricOf(role).Ink) / 2;

        // 새 글자 하나
        public static Text Text(Component parent, string text, TextRole role, Color color, TextAnchor align = TextAnchor.UpperLeft, string name = "Text")
        {
            var t = Node(name, parent).gameObject.AddComponent<Text>();
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return Apply(t, role);
        }

        // 이미 만든 글자를 역할로 바꾼다 (글꼴 · 크기 · 굵기 · 줄 간격 · 줄 칸 높이 · 상하 가운데 보정)
        public static Text Apply(Text t, TextRole role)
        {
            var r = Spec(role);
            var font = FontOf(r.Face, out var style);
            var m = Measured(font, r.Size, style, r.Line, Probe(r.Face));
            t.font = font;
            t.fontSize = r.Size;
            t.fontStyle = style;
            t.lineSpacing = m.Spacing;
            if (!t.TryGetComponent<TextBox>(out var box)) box = t.gameObject.AddComponent<TextBox>();
            box.Set(m.Dy, m.Cut);
            t.SetVerticesDirty();
            return t;
        }

        // 글자 한 줄 안의 한 부분만 다른 역할의 크기로 (단위 · 키 표시 · 오늘 받은 경고 수). legacy Text 는 한 글자 상자 안에서 글꼴을 바꾸지 못해
        // 글꼴·굵기는 둘레 글자를 따른다 — 숫자 글꼴 글자 안의 한글은 대체 글꼴(본문 Regular)로 그려진다
        public static string Sized(string s, TextRole role) => $"<size={Spec(role).Size}>{s}</size>";

        // 굵게는 Bold 글꼴 파일로 그린다(굵게 칠하지 않는다). 파일이 없을 때만 OS 글꼴을 굵게 칠한다 (지금처럼)
        static Font FontOf(Face face, out FontStyle style)
        {
            style = FontStyle.Normal;
            if (face == Face.Display && TitleFont != null) return TitleFont;
            if (face == Face.Data) return NumberFont != null ? NumberFont : OsMono;
            if (face == Face.Body) return BodyFont != null ? BodyFont : OsBody;
            if (BodyBoldFont != null) return BodyBoldFont;     // 굵은 본문 (제목 글꼴이 없으면 제목도)
            style = FontStyle.Bold;
            return BodyFont != null ? BodyFont : OsBody;
        }

        // 상하 가운데를 잴 때 쓰는 글자: 숫자 글꼴은 '0', 나머지는 '가'
        static char Probe(Face face) => face == Face.Data ? '0' : '가';

        // 역할 하나를 그 글꼴로 잰 값: legacy lineSpacing, 상하 가운데 보정 Dy(px, 위가 +), 글자 모양 높이 Ink(px),
        // 줄 칸 덜어내기 Cut(px) = legacy 한 줄 높이 − 크기 × 줄 간격
        struct Metric
        {
            public float Spacing, Dy, Ink, Cut;
        }

        static readonly Dictionary<(Font, int, FontStyle, float, char), Metric> metrics = new Dictionary<(Font, int, FontStyle, float, char), Metric>();

        static Metric MetricOf(TextRole role)
        {
            var r = Spec(role);
            var font = FontOf(r.Face, out var style);
            return Measured(font, r.Size, style, r.Line, Probe(r.Face));
        }

        static Metric Measured(Font font, int size, FontStyle style, float line, char probe)
        {
            var key = (font, size, style, line, probe);
            if (!metrics.TryGetValue(key, out var m)) metrics[key] = m = Measure(font, size, style, line, probe);
            return m;
        }

        // 글꼴마다 한 번, 실제로 늘어놓아(TextGenerator) 잰다.
        // 1) 줄 간격: legacy 의 줄 사이 거리는 글꼴의 줄 높이 × lineSpacing 이라 글꼴마다 다르다. lineSpacing 1 로 두 줄을 늘어놓아 거리 d 를 재고
        //    lineSpacing = 크기 × 줄 간격 ÷ d 로 둔다 → 줄 사이 거리가 크기 × 줄 간격(시안 CSS line-height)이 된다
        // 2) 줄 칸: legacy 의 한 줄 높이는 lineSpacing 과 상관없이 글꼴의 줄 높이라 시안 줄 칸보다 크다(크기 × 1.25~1.45). 그 차이를 Cut 으로 두고
        //    TextBox 가 레이아웃 높이에서 덜어낸다 → n 줄 글자의 칸 높이 = n × 크기 × 줄 간격 (시안과 같다)
        // 3) 상하 가운데: 그 lineSpacing 으로 probe 한 글자를 가운데 맞춤으로 늘어놓고, 글자 모양(글리프 상자) 위아래의 가운데가 칸 가운데에서
        //    벗어난 만큼을 Dy 로 둔다 → TextBox 가 그려진 글자를 옮긴다. 칸(레이아웃)은 그대로다
        static Metric Measure(Font font, int size, FontStyle style, float line, char probe)
        {
            var m = new Metric { Spacing = line, Dy = 0, Ink = size * 0.75f, Cut = 0 };
            if (font == null) return m;
            var gen = new TextGenerator();
            var s = new TextGenerationSettings
            {
                font = font, fontSize = size, fontStyle = style, lineSpacing = 1, scaleFactor = 1, color = Color.white,
                richText = false, textAnchor = TextAnchor.UpperLeft, pivot = new Vector2(0.5f, 0.5f),
                generationExtents = new Vector2(size * 8, size * 8), horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true, updateBounds = false, alignByGeometry = false,
            };
            if (gen.Populate(probe + "\n" + probe, s) && gen.lineCount >= 2)
            {
                var d = gen.lines[0].topY - gen.lines[1].topY;
                if (d > 0.5f) m.Spacing = size * line / d;
            }
            s.lineSpacing = m.Spacing;
            m.Cut = gen.GetPreferredHeight(probe.ToString(), s) - size * line;
            s.textAnchor = TextAnchor.MiddleCenter;
            if (gen.Populate(probe.ToString(), s) && GlyphBounds(gen.verts, out var lo, out var hi))
            {
                m.Dy = -(lo + hi) / 2;
                m.Ink = hi - lo;
            }
            return m;
        }

        // 그려진 글자 네모(4점씩)의 위아래 끝. 크기가 없는 네모(공백)는 뺀다 (에디터의 글꼴 측정 메뉴도 쓴다)
        public static bool GlyphBounds(IList<UIVertex> verts, out float lo, out float hi)
        {
            lo = float.MaxValue;
            hi = float.MinValue;
            for (var i = 0; i + 3 < verts.Count; i += 4)
            {
                float y0 = float.MaxValue, y1 = float.MinValue, x0 = float.MaxValue, x1 = float.MinValue;
                for (var k = 0; k < 4; k++)
                {
                    var p = verts[i + k].position;
                    y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                }
                if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) continue;
                lo = Mathf.Min(lo, y0);
                hi = Mathf.Max(hi, y1);
            }
            return hi > lo;
        }

        // 역할 글자의 칸과 글자 위치 (Apply 가 붙인다).
        // - 레이아웃 높이: legacy 의 높이에서 Cut 을 덜어 시안 줄 칸(n × 크기 × 줄 간격)으로 둔다 (다른 레이아웃 값은 Text 그대로)
        // - 그리기: legacy 는 글자 묶음(칸보다 Cut 만큼 크다)을 맞춤에 따라 칸 위·가운데·아래에 붙이므로, 위 맞춤은 Cut/2 올리고 아래 맞춤은 Cut/2 내린 뒤
        //   Dy 만큼 옮긴다 → 맞춤과 상관없이 줄마다 글자 모양의 위아래 가운데가 그 줄 칸 가운데에 온다. 화면 픽셀에 맞춰 반올림해 흐려지지 않게 한다
        public sealed class TextBox : BaseMeshEffect, ILayoutElement
        {
            float dy, cut;

            public void Set(float glyphDy, float lineCut)
            {
                dy = glyphDy;
                cut = lineCut;
                if (graphic != null) graphic.SetVerticesDirty();
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
            }

            // 그 맞춤에서 그려진 글자를 옮기는 양 (1080p px, 위가 +)
            public float ShiftFor(TextAnchor align)
            {
                var row = (int)align / 3;      // 0 위 · 1 가운데 · 2 아래
                return dy + (row == 0 ? cut / 2 : row == 2 ? -cut / 2 : 0);
            }

            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive() || !(graphic is Text t)) return;
                var shift = ShiftFor(t.alignment);
                if (shift == 0) return;
                var scale = t.canvas != null ? t.canvas.scaleFactor : 1;
                shift = Mathf.Round(shift * scale) / scale;
                var v = new UIVertex();
                for (var i = 0; i < vh.currentVertCount; i++)
                {
                    vh.PopulateUIVertex(ref v, i);
                    v.position.y += shift;
                    vh.SetUIVertex(v, i);
                }
            }

            protected override void OnEnable()
            {
                base.OnEnable();
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
            }

            protected override void OnDisable()
            {
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
                base.OnDisable();
            }

            public float preferredHeight => graphic is Text t ? Mathf.Max(0, t.preferredHeight - cut) : -1;
            public float minWidth => -1;
            public float preferredWidth => -1;
            public float flexibleWidth => -1;
            public float minHeight => -1;
            public float flexibleHeight => -1;
            public int layoutPriority => 1;
            public void CalculateLayoutInputHorizontal() { }
            public void CalculateLayoutInputVertical() { }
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

        // 바탕만 반투명한 판 — 테두리와 그림자는 불투명 (디자이너 11/14 시험 창 "바탕 반투명", T-057).
        // Plate 색에 알파를 주면 Framed 스프라이트의 테두리와 HardShadow(useGraphicAlpha)까지 옅어지므로 셋을 따로 그린다:
        // 바탕(스프라이트 없는 네모, color 의 알파) + 불투명 테두리(Ring) + 판 밖 L 자 그림자(오른쪽 · 아래 — 판 뒤에 깔면 반투명 바탕 속으로 비친다)
        public static Image GlassPlate(string name, Component parent, Color color, float border = Border, float shadow = ShadowSize, bool raycast = false)
        {
            var img = Box(name, parent, color, raycast);
            var edge = Ring("Edge", img, Edge, border);
            Detach(Stretch(edge.rectTransform));
            if (shadow > 0)
            {
                var right = Detach(Box("Shadow R", img, Edge).rectTransform);
                right.anchorMin = new Vector2(1, 0);
                right.anchorMax = Vector2.one;
                right.offsetMin = new Vector2(0, -shadow);
                right.offsetMax = new Vector2(shadow, -shadow);
                var bottom = Detach(Box("Shadow B", img, Edge).rectTransform);
                bottom.anchorMin = Vector2.zero;
                bottom.anchorMax = new Vector2(1, 0);
                bottom.offsetMin = new Vector2(shadow, -shadow);
                bottom.offsetMax = new Vector2(shadow, 0);
            }
            return img;
        }

        // 레이아웃(VStack · HStack)이 자리를 잡지 않는 자식 (테두리 · 그림자 · 장식)
        static RectTransform Detach(RectTransform rt)
        {
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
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

        // 옛 한 화면 씬(LabUI)만 쓴다. 새 게임 쪽(Room/)은 Text(…, TextRole, …)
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

        // 손가락으로 누르기 좋은 큰 버튼. 검은 테두리와 아래쪽 그림자가 있고, 누르면 색이 조금 어두워진다. 글자는 역할로
        public static Button Button(Component parent, string label, TextRole role, Color bg, Color ink, float height, out Text text)
        {
            var b = ButtonPlate(parent, bg, height);
            text = Text(b, label, role, ink, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return b;
        }

        // 옛 한 화면 씬(LabUI)의 버튼 (글자 크기 숫자)
        public static Button Button(Component parent, string label, int size, Color bg, Color ink, float height, out Text text)
        {
            var b = ButtonPlate(parent, bg, height);
            text = Label(b, label, size, ink, TextAnchor.MiddleCenter, bold: true);
            Stretch(text.rectTransform);
            return b;
        }

        static Button ButtonPlate(Component parent, Color bg, float height)
        {
            var img = Plate("Button", parent, bg, Border, 0, raycast: true);
            HardShadow(img, 0, ButtonShadow);
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => Sfx.Play("ui.click"));     // 버튼 누름 소리 (손가락 · 마우스 — 키보드 보조 키는 소리 없음)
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
            Size(img, prefH: height, minH: height);
            return b;
        }

        // ---------- 가리킴 표시 (0일차 연수, Screens 2.6) ----------
        // 11/05 사용자 3층 "가이드 초록색 띠가 별로" → 초안 다섯 중 B "스포트라이트": 짚는 칸만 밝게 두고 나머지 화면을 어둡게(SpotlightDim — 구멍 = 이 상자 자리),
        // 칸 둘레에 강조색 선. 전에는 가리킴 색(초록) 3px 테두리 + 같은 색 8% 바탕(11/03 확정값). 디자이너 그림이 오면 이 상자와 덮개를 갈아 끼운다.
        // 자리는 PlaceMark 가 칸의 실제 자리로 맞춘다
        // 덮개 (⚠ 화면에서 검정 약 60% — 초안 B). 이 프로젝트는 선형 색 공간이라 알파 0.6 은 눈에 34% 쯤만 어둡다(종이 237 → 157) — 0.85 면 종이 237 → 약 100 으로 초안과 같다
        public static readonly Color SpotlightShade = new Color(0, 0, 0, 0.85f);
        public const float SpotlightLine = 3;                                        // 칸 둘레 선 (⚠ 3px, 강조색)

        public static RectTransform PointMark(Component parent)
        {
            var ring = Ring("Point Mark", parent, Accent, SpotlightLine);
            var rt = ring.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            ring.gameObject.SetActive(false);
            return rt;
        }

        static void Inset(RectTransform rt, float px)
        {
            Stretch(rt);
            rt.offsetMin = new Vector2(px, px);
            rt.offsetMax = new Vector2(-px, -px);
        }

        static readonly Vector3[] corners = new Vector3[4];

        // 가리킴 표시를 targets 를 모두 감싸는 자리로 옮긴다 — 칸 둘레 좌우 px · 위아래 py (위아래는 옆 줄 글자에 걸리지 않게 좁게).
        // 창이 내려오는 동안에도 칸을 따라가게 매 프레임 부른다. 보이는 칸이 없으면 숨긴다
        public static void PlaceMark(RectTransform mark, IReadOnlyList<RectTransform> targets, float px = 12, float py = 4)
        {
            var parent = (RectTransform)mark.parent;
            float l = float.MaxValue, b = float.MaxValue, r = float.MinValue, t = float.MinValue;
            var any = false;
            foreach (var target in targets)
            {
                if (target == null || !target.gameObject.activeInHierarchy) continue;
                target.GetWorldCorners(corners);
                foreach (var c in corners)
                {
                    var p = parent.InverseTransformPoint(c);
                    l = Mathf.Min(l, p.x); r = Mathf.Max(r, p.x);
                    b = Mathf.Min(b, p.y); t = Mathf.Max(t, p.y);
                }
                any = true;
            }
            if (mark.gameObject.activeSelf != any) mark.gameObject.SetActive(any);
            if (!any) return;
            var pr = parent.rect;
            mark.anchoredPosition = new Vector2(Mathf.Round(l - pr.xMin - px), Mathf.Round(t - pr.yMax + py));
            mark.sizeDelta = new Vector2(Mathf.Round(r - l + px * 2), Mathf.Round(t - b + py * 2));
        }

        // 도트 그림 한 장 (줄마다 '#' 은 ink, 'o' 는 fill, 나머지는 비움 — 시안 ICONS 와 같은 꼴). 아이콘·손가락 그림에 쓴다
        public static Sprite DotSprite(string[] rows, Color ink, Color fill, string name = "Dots") =>
            DotSprite(rows, ch => ch == '#' ? ink : ch == 'o' ? fill : (Color?)null, name);

        // 도트 그림 한 장 — 글자마다 색 (null 이면 비움). 위 줄부터
        public static Sprite DotSprite(string[] rows, Func<char, Color?> color, string name = "Dots")
        {
            int w = rows[0].Length, h = rows.Length;
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var c = color(rows[y][x]);
                px[(h - 1 - y) * w + x] = c.HasValue ? (Color32)c.Value : new Color32(0, 0, 0, 0);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        // ---------- 종이 문서 — 안 8 장부 파일 (T-059) ----------
        // 노란 장부 파일 위에 종이 한 장, 제목은 파일 왼쪽 위 탭, 종이 맨 위에 납작한 누름쇠 둘. 값은 시안(Prototypes/screens/paper-docs.html ?plan=8,
        // 보고 Docs/Reviews/2026-11-17_S2_Design_PaperDocs.md 2.1)을 여기 한 곳에 옮겼다 — 펼침 창 · 하루 화면 · 설정 창이 모두 따른다.
        // 그림 파일 없이 코드로 그린다 (브레인 결정 2 — 디자이너 그림이 오면 바꿔 끼운다). 먹(테)은 게임의 Edge 그대로
        public static class Ledger
        {
            // 문서 전체 (탭 포함, 1080p px): 폭 760, 하루 화면 높이 1020, 펼침 창은 내용 높이 · 최대 1064 (전 1024 — 위아래 8 남음)
            public const float W = 760, DayH = 1020, PopupMaxH = 1064;
            // 파일은 문서 위 68 부터 (탭 높이 76 이 파일 위 테를 8 덮는다). 탭 여백 위 14 · 왼쪽 34 · 오른쪽 26, 테는 위 · 왼쪽만 4
            public const float FileTop = 68, TabH = 76, TabPadTop = 14, TabPadLeft = 34, TabPadRight = 26, Line = 4, FileInset = 8;
            // 곡선 조각 64×76 은 탭 오른쪽 끝에서 4 안으로 겹친다 — 맞닿게만 두면 줄여 볼 때 이음매가 회색 세로선으로 보인다 (11/17 사용자 "얇은 회색 선은 지워서")
            public const float CurveW = 64, CurveOverlap = 4;
            // 종이: 문서 안 위 78 · 옆 18 · 아래 18. 종이 안 여백(테 4 안쪽) 위 58 · 옆 28 · 아래 24 — 문서 번호 줄이 있으면 위 24 (그 줄이 누름쇠 높이에 온다)
            public const float PaperTop = 78, PaperSide = 18, PaperBottom = 18;
            public const int PadTop = 58, PadTopMeta = 24, PadSide = 28, PadBottom = 24;
            // 누름쇠: 264×24 가운데, 문서 위 102. 16×4 도트 두 장을 6배로 (96×24, 사이 72)
            public const float PinTop = 102, PinW = 96, PinH = 24, PinGap = 72;
            public const float Shadow = 12;     // 딱딱한 그림자 (탭 · 곡선까지 문서 모양 그대로)
            public const int Gap = 16;          // 칸 사이 · 종이 안 덩어리 사이 · 아래 버튼 줄 위
            // 칸 띠: 위 4 · 아래 2 먹, 여백 위 12 · 아래 10 · 옆 14. 종이 안 글 격자에 맞춘다 (바깥으로 내밀지 않음)
            public const int BarTop = 4, BarBottom = 2, BarPadTop = 12, BarPadBottom = 10, BarPadSide = 14;

            // ⚠ #f5cf63 · #e0a93a 는 팔레트 v2 에 없다 — 디자이너가 직접 만든 안 8 이라 그대로 쓴다 (브레인 결정 1, 팔레트에 넣을지 디자이너 확인)
            public static readonly Color File = Hex(0xf5cf63), FileHi = Hex(0xfbe58a), FileShade = Hex(0xe0a93a);
            public static readonly Color Paper = Hex(0xf7f6f1), Band = Hex(0xe6e4dc);
            // 시안 rgba(8,10,14,.6). 이 프로젝트는 선형 색 공간이라 같은 진하기가 알파 약 0.8 (밝기 82 바탕에서 시안 #25 와 같다)
            public static readonly Color ShadowColor = new Color(8 / 255f, 10 / 255f, 14 / 255f, 0.8f);

            static Sprite curve, pinL, pinR;

            // 탭 곡선: 시안 SVG(채움 M0 0 H8 C36 0 30 70 64 70 V76 H0 Z · 먹 선 M0 2 H8 C36 2 30 70 64 70, 4px)를 1 도트 = 4px 계단으로 (16×19).
            // 도트가 테 두께(4)와 같다. 17 줄(y 68~72)의 오른쪽 끝이 파일 위 테로 이어진다
            static readonly string[] CurveDots =
            {
                "KKKK............",
                "YYYKKK..........",
                "YYYYYK..........",
                "YYYYYKK.........",
                "YYYYYYK.........",
                "YYYYYYKK........",
                "YYYYYYYK........",
                "YYYYYYYKK.......",
                "YYYYYYYYK.......",
                "YYYYYYYYK.......",
                "YYYYYYYYKK......",
                "YYYYYYYYYK......",
                "YYYYYYYYYKK.....",
                "YYYYYYYYYYK.....",
                "YYYYYYYYYYKK....",
                "YYYYYYYYYYYKK...",
                "YYYYYYYYYYYYKK..",
                "YYYYYYYYYYYYYKKK",
                "YYYYYYYYYYYYYYYY",
            };

            // 누름쇠 왼쪽 한 장 (시안 data URI 픽셀 그대로 — 구멍은 가운데 쪽, 쇠 띠는 바깥쪽). 오른쪽 장은 좌우 거울
            static readonly string[] PinDots =
            {
                ".aaaaaaaaaaaaee.",
                "accccccccccccdke",
                "accccccccccccdke",
                ".aaaaaaaaaaaaee.",
            };

            static Color? CurveColor(char ch) => ch == 'K' ? Edge : ch == 'Y' ? File : (Color?)null;

            static Color? PinColor(char ch) => ch switch
            {
                'a' => Hex(0x868d96), 'c' => Hex(0xcfd1cf), 'd' => Hex(0xaeb3b8), 'k' => Hex(0x3a3f4a), 'e' => Hex(0x5e6570), _ => (Color?)null,
            };

            public static Sprite Curve => curve != null ? curve : curve = DotSprite(CurveDots, CurveColor, "Ledger Tab Curve");
            public static Sprite PinLeft => pinL != null ? pinL : pinL = DotSprite(PinDots, PinColor, "Ledger Pin L");
            public static Sprite PinRight => pinR != null ? pinR : pinR = DotSprite(Mirror(PinDots), PinColor, "Ledger Pin R");

            static string[] Mirror(string[] rows)
            {
                var m = new string[rows.Length];
                for (var i = 0; i < rows.Length; i++)
                {
                    var c = rows[i].ToCharArray();
                    Array.Reverse(c);
                    m[i] = new string(c);
                }
                return m;
            }
        }

        public static Color Hex(int rgb, float a = 1) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // CSS color-mix(in srgb, a t, b)
        public static Color Mix(Color a, float t, Color b) => Color.Lerp(b, a, t);

        // ---------- 움직임 (실제 시간 기준이라 히트스톱·슬로모션에 묶이지 않는다. 일시정지(P05) 동안은 멈춘다 — PauseState) ----------

        static float Dt => PauseState.On ? 0 : Time.unscaledDeltaTime;

        public static IEnumerator Tween(float duration, Action<float> step)
        {
            for (var t = 0f; t < duration; t += Dt)
            {
                step(t / duration);
                yield return null;
            }
            step(1);
        }

        public static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Dt) yield return null;
        }

        // CSS steps(n, end) 처럼 계단식으로 움직인다
        public static float Steps(float t, int n) => t >= 1 ? 1 : Mathf.Floor(Mathf.Clamp01(t) * n) / n;
    }
}
