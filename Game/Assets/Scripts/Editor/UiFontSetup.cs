using System;
using System.Text;
using Jodal.PressLab.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Jodal.PressLab.EditorTools
{
    // 개발 쪽 임시 UI 글꼴(Assets/Fonts — IBM Plex Sans KR Regular·Bold, DotGothic16, T-042)의 임포트 설정과 글자 역할 측정.
    // 임포트 설정 (.meta 는 텍스트로 고치지 않고 이 메뉴로 만든다 — 배치모드에서는 -executeMethod Jodal.PressLab.EditorTools.UiFontSetup.Apply):
    // - 글꼴 데이터를 빌드에 넣는다 (웹 빌드에는 OS 글꼴이 없다 — 웹에서는 이 설정과 상관없이 늘 넣는다)
    // - 숫자 글꼴에 없는 글자(한글 등)는 본문 Regular 로 그린다: 숫자 글꼴의 대체 글꼴(Font Names · References to other fonts)에 본문 Regular 를 넣는다.
    //   대체 글꼴은 글꼴 에셋이 직접 가리키는 참조라 빌드에 함께 들어간다
    // - 본문 Regular 의 대체 글꼴에 본문 Bold 를 넣어, 서식 글자(<b>)도 같은 이름의 굵은 글꼴을 찾게 한다
    public static class UiFontSetup
    {
        public const string Folder = "Assets/Fonts";
        public const string Regular = Folder + "/font_ibmplexsanskr_regular.ttf";
        public const string Bold = Folder + "/font_ibmplexsanskr_bold.ttf";
        public const string Number = Folder + "/font_dotgothic16.ttf";
        const string BodyFamily = "IBM Plex Sans KR", NumberFamily = "DotGothic16";

        public static Font Load(string path) => AssetDatabase.LoadAssetAtPath<Font>(path);

        [MenuItem("Tools/조달 검수/UI 글꼴 임포트 설정")]
        public static void Apply()
        {
            Set(Bold, new[] { BodyFamily }, null);
            Set(Regular, new[] { BodyFamily }, Load(Bold));
            Set(Number, new[] { NumberFamily, BodyFamily }, Load(Regular));
        }

        // 바뀐 것이 있을 때만 다시 임포트한다. 임포터의 C# 속성(fontNames · fontReferences)은 .meta 에 남지 않아 직렬화 필드로 쓴다
        static void Set(string path, string[] names, Font fallback)
        {
            if (!(AssetImporter.GetAtPath(path) is TrueTypeFontImporter imp))
            {
                Debug.LogWarning($"글꼴이 없습니다: {path} (그 자리는 OS 글꼴로 돈다)");
                return;
            }
            var so = new SerializedObject(imp);
            var include = so.FindProperty("m_IncludeFontData");
            var nameList = so.FindProperty("m_FontNames");
            var refList = so.FindProperty("m_FallbackFontReferences");
            if (include == null || nameList == null || refList == null)
            {
                Debug.LogWarning($"글꼴 임포트 설정 필드를 찾지 못했습니다: {path}");
                return;
            }
            var refs = fallback != null ? new Object[] { fallback } : new Object[0];
            var same = include.boolValue && nameList.arraySize == names.Length && refList.arraySize == refs.Length;
            for (var i = 0; same && i < names.Length; i++) same = nameList.GetArrayElementAtIndex(i).stringValue == names[i];
            for (var i = 0; same && i < refs.Length; i++) same = refList.GetArrayElementAtIndex(i).objectReferenceValue == refs[i];
            if (same) return;
            include.boolValue = true;
            nameList.arraySize = names.Length;
            for (var i = 0; i < names.Length; i++) nameList.GetArrayElementAtIndex(i).stringValue = names[i];
            refList.arraySize = refs.Length;
            for (var i = 0; i < refs.Length; i++) refList.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            imp.SaveAndReimport();
            Debug.Log($"글꼴 임포트 설정: {path} — 대체 이름 {string.Join(", ", names)}, 대체 글꼴 {(fallback != null ? fallback.name : "없음")}");
        }

        // 역할마다 실제 글꼴로 잰 값을 로그에 적는다 (T-042 보고서 4절 — 줄 간격 환산, 상하 가운데 보정, 숫자 글꼴의 한글 대체, 서식 굵게).
        // 배치모드: -executeMethod Jodal.PressLab.EditorTools.UiFontSetup.Report
        [MenuItem("Tools/조달 검수/UI 글자 역할 측정값 로그")]
        public static void Report()
        {
            UiKit.TitleFont = LabRoomProtoSceneBuilder.FindFont();
            UiKit.BodyFont = Load(Regular);
            UiKit.BodyBoldFont = Load(Bold);
            UiKit.NumberFont = Load(Number);
            var go = new GameObject("Font Report", typeof(RectTransform));
            try
            {
                var sb = new StringBuilder("[T-042] 글자 역할 측정 (1080p px)\n");
                sb.AppendLine("역할 | 글꼴 | 크기 | 줄 간격 | lineSpacing | 두 줄 거리 (목표) | legacy 한 줄 높이 → 칸 높이 (목표) | Dy | Cut | 칸 가운데에서 글자 모양 가운데까지 (위 · 가운데 · 아래 맞춤) | 글자 모양 높이");
                foreach (TextRole role in Enum.GetValues(typeof(TextRole)))
                {
                    var probe = role >= TextRole.Number ? "0" : "가";      // UiKit 과 같다: 숫자 글꼴 역할(Number · NumberLarge · Code)은 '0'
                    var t = UiKit.Text(go.GetComponent<RectTransform>(), probe, role, Color.white);
                    var box = t.GetComponent<UiKit.TextBox>();
                    var dy = box.ShiftFor(TextAnchor.MiddleCenter);
                    var cut = 2 * (box.ShiftFor(TextAnchor.UpperCenter) - dy);
                    var size = UiKit.SizeOf(role);
                    var gen = new TextGenerator();
                    var s = Settings(t, TextAnchor.UpperLeft);
                    gen.Populate(probe + "\n" + probe, s);
                    var dist = gen.lineCount >= 2 ? gen.lines[0].topY - gen.lines[1].topY : -1;
                    var legacy = gen.GetPreferredHeight(probe, s);
                    var h = LayoutUtility.GetPreferredHeight(t.rectTransform);
                    // 레이아웃이 준 높이 h 의 칸에 맞춤별로 늘어놓고 TextBox 가 옮긴 뒤의 글자 모양 가운데 (0 이면 칸 가운데)
                    var off = new float[3];
                    float lo = 0, hi = 0;
                    for (var k = 0; k < 3; k++)
                    {
                        var a = k == 0 ? TextAnchor.UpperCenter : k == 1 ? TextAnchor.MiddleCenter : TextAnchor.LowerCenter;
                        s.textAnchor = a;
                        s.generationExtents = new Vector2(size * 8, h);
                        gen.Populate(probe, s);
                        UiKit.GlyphBounds(gen.verts, out lo, out hi);
                        off[k] = (lo + hi) / 2 + box.ShiftFor(a);
                    }
                    sb.AppendLine($"{role} | {t.font.name}{(t.fontStyle == FontStyle.Bold ? " (굵게 칠함)" : "")} | {size} | {UiKit.LineHeight(role) / size:0.##} | {t.lineSpacing:0.###} | " +
                                  $"{dist:0.#} ({UiKit.LineHeight(role):0.#}) | {legacy:0.#} → {h:0.#} ({UiKit.LineHeight(role):0.#}) | {dy:+0.#;-0.#;0} | {cut:0.#} | " +
                                  $"{off[0]:+0.#;-0.#;0} · {off[1]:+0.#;-0.#;0} · {off[2]:+0.#;-0.#;0} | {hi - lo:0.#}");
                }

                // 숫자 글꼴에 없는 한글: 숫자 글꼴 역할로 늘어놓은 '원'의 글자 네모가 본문 Regular 와 같은 크기면 본문 Regular 로 그려진 것이다 (OS 글꼴과도 비교)
                var number = UiKit.Text(go.GetComponent<RectTransform>(), "", TextRole.Number, Color.white);
                var ns = Settings(number, TextAnchor.UpperLeft);
                var bodySame = ns;
                bodySame.font = UiKit.BodyFont;
                bodySame.fontStyle = FontStyle.Normal;
                var osSame = ns;
                osSame.font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", ns.fontSize);
                sb.AppendLine($"숫자 글꼴 '원' 글자 네모 (가로 × 세로 · 앞으로 가는 폭): 숫자 역할 {Quad("원", ns)} · 본문 Regular 같은 크기 {Quad("원", bodySame)} · OS 맑은 고딕 같은 크기 {Quad("원", osSame)}");
                sb.AppendLine($"숫자 글꼴 '0' 글자 네모: 숫자 역할 {Quad("0", ns)} · 본문 Regular 같은 크기 {Quad("0", bodySame)}");
                sb.AppendLine($"숫자 글꼴 대체 이름 {string.Join(", ", number.font.fontNames)}");

                // 굵게: BodyStrong 은 Bold 파일 · 굵게 칠하지 않음. 서식 굵게(<b>)는 본문 Regular 에 걸어 폭이 Bold 파일과 같은지 본다 (영문은 굵기마다 폭이 다르다)
                var body = UiKit.Text(go.GetComponent<RectTransform>(), "", TextRole.Body, Color.white);
                var strong = UiKit.Text(go.GetComponent<RectTransform>(), "", TextRole.BodyStrong, Color.white);
                var bs = Settings(body, TextAnchor.UpperLeft);
                bs.richText = true;
                var g2 = new TextGenerator();
                const string latin = "Bold Weight 0123 kN MPa";
                var plain = g2.GetPreferredWidth(latin, bs);
                var tagged = g2.GetPreferredWidth("<b>" + latin + "</b>", bs);
                var file = g2.GetPreferredWidth(latin, Settings(strong, TextAnchor.UpperLeft));
                sb.AppendLine($"굵게: BodyStrong 글꼴 {strong.font.name} · 굵게 칠함 {strong.fontStyle == FontStyle.Bold} | 영문 폭: 본문 {plain:0.#} · 본문+<b> {tagged:0.#} · Bold 파일 {file:0.#}");

                // 줄 바꿈 (Screens 7.1 "띄어쓰기에서만"): 긴 한글 문장을 좁은 칸에 늘어놓아 낱말 가운데서 바뀐 줄을 센다
                var ws = Settings(body, TextAnchor.UpperLeft);
                ws.horizontalOverflow = HorizontalWrapMode.Wrap;
                foreach (var width in new[] { 240f, 360f, 480f })
                {
                    ws.generationExtents = new Vector2(width, 2000);
                    var text = Rules.AccidentPolicy;
                    g2.Populate(text, ws);
                    int lines = g2.lineCount, mid = 0;
                    var where = new StringBuilder();
                    for (var i = 1; i < g2.lineCount; i++)
                    {
                        var at = g2.lines[i].startCharIdx;
                        if (at <= 0 || at >= text.Length || text[at - 1] == ' ' || text[at - 1] == '\n' || text[at] == ' ') continue;
                        mid++;
                        where.Append($" '{text.Substring(Math.Max(0, at - 3), Math.Min(6, text.Length - Math.Max(0, at - 3)))}'");
                    }
                    sb.AppendLine($"줄 바꿈 (본문, 칸 {width}): {lines}줄 중 낱말 가운데서 바뀐 곳 {mid}{where}");
                }
                Debug.Log(sb.ToString());
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // 한 글자의 그려진 네모 가로 × 세로와 앞으로 가는 폭
        static string Quad(string ch, TextGenerationSettings s)
        {
            var gen = new TextGenerator();
            gen.Populate(ch, s);
            var v = gen.verts;
            if (v.Count < 4) return "없음";
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            for (var i = 0; i < 4; i++)
            {
                x0 = Mathf.Min(x0, v[i].position.x); x1 = Mathf.Max(x1, v[i].position.x);
                y0 = Mathf.Min(y0, v[i].position.y); y1 = Mathf.Max(y1, v[i].position.y);
            }
            return $"{x1 - x0:0.#}×{y1 - y0:0.#} · {gen.GetPreferredWidth(ch, s):0.#}";
        }

        static TextGenerationSettings Settings(Text t, TextAnchor anchor)
        {
            var s = t.GetGenerationSettings(new Vector2(t.fontSize * 8, t.fontSize * 8));
            s.scaleFactor = 1;
            s.textAnchor = anchor;
            s.pivot = new Vector2(0.5f, 0.5f);
            s.richText = false;
            s.horizontalOverflow = HorizontalWrapMode.Overflow;
            s.verticalOverflow = VerticalWrapMode.Overflow;
            s.generateOutOfBounds = true;
            return s;
        }
    }
}
