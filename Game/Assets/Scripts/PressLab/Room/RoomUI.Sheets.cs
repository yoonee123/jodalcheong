using System;
using System.Collections;
using System.Globalization;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 펼침 창 (Screens 5장): P01 구매요청서·P04 요청서 결과(사무실), P03 판정(실험실). 뒤의 방은 어둡게 하고 누르지 못하게 막는다.
    // 모양은 사무실 시안의 서류(.sheet: 종이, 5px 테두리, 10px 딱딱한 그림자, 점선 칸)다. P03 은 시안이 없어 같은 서류 틀에 Screens P03 칸을 맞췄다.
    public sealed partial class RoomUI
    {
        const float RequestW = 860, ResultW = 900, VerdictW = 1000;     // 시안 P01 860 · P04 900
        const float ItemKeyW = 90;      // 도장 옆 품목·업체 줄의 이름 칸 (시안 194 — OS 글꼴이 넓어 값이 꺾여서 줄였다)
        static readonly Color KeyFill = UiKit.Mix(UiKit.Accent, 0.24f, UiKit.Paper);   // 합격기준 칸 (시안 .keybox)
        static readonly string Muted = UiKit.HexOf(UiKit.PanelMuted);
        const string Minus = "−";

        public event Action RequestClosed, VerdictNext, ResultConfirmed;

        sealed class Sheet
        {
            public GameObject Root;
            public RectTransform Card;
            public CanvasGroup Group;
            public Text Count, DocNo;
            public Coroutine Routine;
        }

        sealed class Stamp
        {
            public RectTransform Rt;
            public Image Fill, Ring;
            public Text Word;
        }

        Sheet request, verdict, result;
        Text reqAgency, reqItem, reqQty, reqBudget, reqCriterion, reqLabName;
        Image reqLabTag;

        Text verItem, verVendor, verScore, verFee, verWarn, verPolicyLabel, verPolicyText, verNext;
        Text[] verLines;
        Stamp verStamp;
        Coroutine verStampRoutine;

        Text resItem, resVendor, resScore, resFee, resToday, resTotal, resRank, resRankText, resOk;
        Stamp resStamp;
        RectTransform resRankFill;

        public bool RequestOpen => request.Root.activeSelf;
        public bool VerdictOpen => verdict.Root.activeSelf;
        public bool ResultOpen => result.Root.activeSelf;

        void BuildSheets()
        {
            BuildRequest();
            BuildVerdict();
            BuildResult();
        }

        // ---------- P01 구매요청서 ----------

        void BuildRequest()
        {
            request = NewSheet("P01 Request", Layer.Sheet, "구매요청서", RequestW);
            var card = request.Card;
            var rows = Rows(card);
            reqAgency = Row(rows, "수요기관");
            reqItem = Row(rows, "품명·규격");
            reqQty = Row(rows, "수량", mono: true);
            reqBudget = Row(rows, "예정가격", mono: true);

            // 합격기준 · 시험 실험실 (노랗게 깐 칸)
            var key = Bordered("Criterion And Lab", card, KeyFill, UiKit.PaperInk, 5);
            UiKit.VStack(key, 8, new RectOffset(22, 22, 18, 20));
            UiKit.Label(key, "합격기준 · 시험 실험실", 26, UiKit.PaperMuted, bold: true);
            var line = UiKit.Node("Line", key);
            UiKit.HStack(line, 24, null, TextAnchor.MiddleLeft);
            reqCriterion = UiKit.Label(line, "", 46, UiKit.PaperInk, bold: true);     // 시안 52 — OS 글꼴이 시안 글꼴(Do Hyeon)보다 넓어 한 줄에 들게 줄였다
            UiKit.Size(reqCriterion, flexW: 1, prefW: 0);
            reqLabTag = UiKit.Plate("Lab", line, Labs.Color[0], 4, 5);
            UiKit.HStack(reqLabTag, 14, new RectOffset(14, 20, 10, 8), TextAnchor.MiddleLeft);
            var door = Bordered("Door", reqLabTag, UiKit.Rule, UiKit.Ink, 4);
            UiKit.Size(door, prefW: 22, prefH: 34, minW: 22, minH: 34);
            reqLabName = UiKit.Label(reqLabTag, "", 42, UiKit.Ink, bold: true);

            UiKit.Label(card, "기관명은 가상이고 일부 기준값은 예시입니다", 26, UiKit.PaperMuted);
            SheetButton(card, "닫기" + Key("Esc"), () => RequestClosed?.Invoke(), out _);
            request.Root.SetActive(false);
        }

        // n: 오늘 몇 번째 요청서, of: 오늘 몇 건, lab: 시험할 실험실 (Labs)
        public void ShowRequest(Round round, int n, int of, int lab)
        {
            var s = round.Spec;
            request.Count.text = $"오늘 {n}/{of}건";
            request.DocNo.text = round.DocNo;
            reqAgency.text = s.Agency;
            reqItem.text = s.Buy;
            reqQty.text = s.Qty;
            reqBudget.text = Rules.Won(s.Budget);
            reqCriterion.text = s.Criterion;
            reqLabName.text = Labs.Names[lab];
            reqLabTag.color = (Color)Labs.Color[lab];
            Open(request);
        }

        public void HideRequest() => request.Root.SetActive(false);

        // ---------- P03 판정 ----------

        void BuildVerdict()
        {
            verdict = NewSheet("P03 Verdict", Layer.Verdict, "판정", VerdictW);
            var card = verdict.Card;
            var item = UiKit.Node("Item", card);
            UiKit.HStack(item, 28, null, TextAnchor.MiddleLeft);
            var rows = Rows(item);
            UiKit.Size(rows, flexW: 1, prefW: 0);
            verItem = Row(rows, "품목", keyW: ItemKeyW);
            verVendor = Row(rows, "업체", keyW: ItemKeyW);
            verStamp = BuildStamp(item);

            var deltas = UiKit.Node("Deltas", card);
            UiKit.HStack(deltas, 16);
            verScore = Delta(deltas, "평가 점수", true);
            verFee = Delta(deltas, "수수료", true);
            verWarn = Delta(deltas, "경고", true);

            // 이유 (수수료 줄은 위 칸에 있어 뺀다)
            var lines = UiKit.Node("Reason", card);
            UiKit.VStack(lines, 6);
            verLines = new Text[4];
            for (var i = 0; i < verLines.Length; i++) verLines[i] = UiKit.Label(lines, "", 30, UiKit.PaperInk);

            // 정책 카드 "조달청에서는" (어두운 칸 — P04 종합 점수 칸과 같은 모양)
            var policy = UiKit.Plate("Policy", card, UiKit.Panel, 5, 0);
            UiKit.VStack(policy, 8, new RectOffset(26, 26, 20, 22));
            verPolicyLabel = UiKit.Label(policy, "", 26, UiKit.Accent, bold: true);
            verPolicyText = UiKit.Label(policy, "", 30, UiKit.PanelInk);

            SheetButton(card, "", () => VerdictNext?.Invoke(), out verNext);
            verdict.Root.SetActive(false);
        }

        // next: 다음 버튼 글자, hint: 그 옆 작은 글자
        public void ShowVerdict(RequestResult r, string next, string hint)
        {
            var v = r.Verdict;
            verdict.Count.text = $"오늘 {r.Number}/{r.Of}건";
            verdict.DocNo.text = r.DocNo;
            verItem.text = r.Item;
            verVendor.text = r.Vendor;
            SetStamp(verStamp, v);
            SetSigned(verScore, r.ScoreDelta, "점");
            SetSigned(verFee, r.FeeDelta, "원");
            verWarn.text = Warn(r.Warnings) + (v.Warning ? " +1" : "");
            verWarn.color = v.Warning ? UiKit.Fail : UiKit.PaperInk;

            var k = 0;
            foreach (var line in v.Lines)
            {
                if (k >= verLines.Length) break;
                if (line.StartsWith("수수료 수입") || line.StartsWith("재공고 비용")) continue;
                verLines[k++].text = "• " + line;
            }
            for (var i = 0; i < verLines.Length; i++) verLines[i].gameObject.SetActive(i < k);
            verPolicyLabel.text = v.PolicyLabel;
            verPolicyText.text = v.PolicyText;
            verNext.text = ButtonText(next, hint) + Key("Enter");
            Open(verdict);
            if (verStampRoutine != null) StopCoroutine(verStampRoutine);
            verStampRoutine = StartCoroutine(StampIn(verStamp.Rt));
        }

        public void HideVerdict() => verdict.Root.SetActive(false);

        // ---------- P04 요청서 결과 ----------

        void BuildResult()
        {
            result = NewSheet("P04 Result", Layer.Sheet, "요청서 결과", ResultW);
            var card = result.Card;
            var item = UiKit.Node("Item", card);
            UiKit.HStack(item, 28, null, TextAnchor.MiddleLeft);
            var rows = Rows(item);
            UiKit.Size(rows, flexW: 1, prefW: 0);
            resItem = Row(rows, "품목", keyW: ItemKeyW);
            resVendor = Row(rows, "업체", keyW: ItemKeyW);
            resStamp = BuildStamp(item);

            var deltas = UiKit.Node("Deltas", card);
            UiKit.HStack(deltas, 16);
            resScore = Delta(deltas, "평가 점수");
            resFee = Delta(deltas, "수수료");

            // 종합 점수: 오늘 · 누적 · 직급, 다음 직급까지 막대와 남은 점수
            var total = UiKit.Plate("Total", card, UiKit.Panel, 5, 0);
            UiKit.VStack(total, 16, new RectOffset(26, 26, 22, 24));
            UiKit.Label(total, "종합 점수", 26, UiKit.PanelMuted, bold: true);
            var tot = UiKit.Node("Columns", total);
            UiKit.HStack(tot, 16, null, TextAnchor.LowerLeft);
            resToday = Column(tot, "오늘", 64, UiKit.Accent, true);
            resTotal = Column(tot, "누적", 64, UiKit.Accent, true);
            resRank = Column(tot, "직급", 58, UiKit.PanelInk, false);

            var next = UiKit.Node("Next Rank", total);
            UiKit.VStack(next, 10);
            var bar = UiKit.Plate("Bar", next, UiKit.Panel2, 4, 0);
            UiKit.Size(bar, prefH: 28, minH: 28);
            var inner = UiKit.Stretch(UiKit.Node("Inner", bar));
            inner.offsetMin = new Vector2(4, 4);
            inner.offsetMax = new Vector2(-4, -4);
            resRankFill = UiKit.Stretch(UiKit.Box("Fill", inner, UiKit.Accent).rectTransform);
            resRankText = UiKit.Label(next, "", 28, UiKit.PanelMuted);

            SheetButton(card, "", () => ResultConfirmed?.Invoke(), out resOk);
            result.Root.SetActive(false);
        }

        // last: 그날 마지막 요청서면 버튼이 "하루 정산으로". 경고는 보이지 않는다 (경고는 P02·P03)
        public void ShowResult(RequestResult r, Career c, bool last)
        {
            var v = r.Verdict;
            result.Count.text = $"오늘 {r.Number}/{r.Of}건";
            result.DocNo.text = r.DocNo;
            resItem.text = r.Item;
            resVendor.text = r.Vendor;
            SetStamp(resStamp, v);
            SetSigned(resScore, r.ScoreDelta, "점");
            SetSigned(resFee, r.FeeDelta, "원");

            var unit = $"<size=28><color={Muted}>점</color></size>";
            resToday.text = Num(c.Score - c.Today.ScoreStart) + unit;
            resTotal.text = Num(c.Score) + unit;
            resRank.text = c.Rank;
            var span = Rules.RankSpan(c.Score);
            var f = span.NextName == null ? 1 : Mathf.Clamp01((c.Score - span.Min) / (float)(span.NextMin - span.Min));
            resRankFill.anchorMax = new Vector2(Mathf.Round(f * 50) / 50, 1);
            resRankText.text = span.NextName == null ? "가장 높은 직급이에요"
                : $"{span.NextName}까지 <color={UiKit.HexOf(UiKit.PanelInk)}>{span.NextMin - c.Score}점</color>";
            resOk.text = (last ? ButtonText("하루 정산으로", "오늘 요청서를 다 처리했어요") : ButtonText("확인", "다음 요청서가 팩스로 와요")) + Key("Enter");
            Open(result);
        }

        public void HideResult() => result.Root.SetActive(false);

        // ---------- 서류 틀 ----------

        Sheet NewSheet(string name, Layer layer, string title, float width)
        {
            var dim = UiKit.Box(name, Slot(layer), UiKit.Dim, raycast: true);
            Cover(dim.rectTransform);
            var s = new Sheet { Root = dim.gameObject, Group = dim.gameObject.AddComponent<CanvasGroup>() };

            var card = UiKit.Plate("Sheet", dim, UiKit.Paper, 5, 10);
            s.Card = card.rectTransform;
            UiKit.Anchor(s.Card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 0));
            UiKit.VStack(card, 20, new RectOffset(46, 46, 36, 40));
            UiKit.FitHeight(card);

            // 머리: 제목 | 오늘 n/m건 · 문서 번호, 아래 6px 줄
            var head = UiKit.Node("Head", card);
            UiKit.VStack(head, 16);
            var row = UiKit.Node("Title", head);
            UiKit.HStack(row, 24, null, TextAnchor.LowerLeft);
            UiKit.Label(row, title, 68, UiKit.PaperInk, bold: true);
            UiKit.Spacer(row);
            var meta = UiKit.Node("Meta", row);
            UiKit.VStack(meta, 8, null, TextAnchor.UpperRight).childForceExpandWidth = false;
            var count = UiKit.Plate("Count", meta, UiKit.Panel, 3, 0);
            UiKit.HStack(count, 0, new RectOffset(16, 16, 8, 6));
            s.Count = UiKit.Label(count, "", 34, UiKit.Accent, bold: true);
            s.DocNo = UiKit.Label(meta, "", 26, UiKit.PaperMuted, TextAnchor.UpperRight, mono: true);
            UiKit.Line(head, UiKit.PaperInk, 6);
            return s;
        }

        // 위에서 살짝 내려오며 나타난다 (시안 sheetIn: 0.28초, 4계단)
        void Open(Sheet s)
        {
            ReleaseTouch();
            s.Root.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(s.Card);
            if (s.Routine != null) StopCoroutine(s.Routine);
            s.Routine = StartCoroutine(UiKit.Tween(0.28f, t =>
            {
                var k = UiKit.Steps(t, 4);
                s.Card.anchoredPosition = new Vector2(0, 24 * (1 - k));
                s.Group.alpha = Mathf.Lerp(0.3f, 1, k);
            }));
        }

        static RectTransform Rows(Component parent)
        {
            var rows = UiKit.Node("Rows", parent);
            UiKit.VStack(rows, 0);
            return rows;
        }

        // 서류 한 줄: 이름 | 값, 아래 점선 (시안 .row, 이름 칸 5.4em = 194px). keyW: 도장 옆 좁은 줄은 이름 칸을 줄인다
        static Text Row(Component parent, string key, bool mono = false, float keyW = 194)
        {
            var row = UiKit.Node(key, parent);
            UiKit.VStack(row, 0);
            var line = UiKit.Node("Line", row);
            UiKit.HStack(line, 20, new RectOffset(0, 0, 12, 12), TextAnchor.MiddleLeft);
            UiKit.Size(UiKit.Label(line, key, 30, UiKit.PaperMuted), prefW: keyW, minW: keyW);
            var value = UiKit.Label(line, "", 36, UiKit.PaperInk, mono: mono);
            UiKit.Size(value, flexW: 1, prefW: 0);
            UiKit.DottedLine(row, UiKit.Rule, 4);
            return value;
        }

        // 변화 한 칸: 이름 … 값 (시안 .delta). stacked 면 이름 아래에 값 (P03 은 세 칸이라 한 줄에 들지 않는다)
        static Text Delta(Component parent, string label, bool stacked = false)
        {
            var box = Bordered(label, parent, UiKit.Paper, UiKit.PaperInk, 4);
            var pad = new RectOffset(18, 18, 12, 12);
            if (stacked) UiKit.VStack(box, 2, pad);
            else UiKit.HStack(box, 12, pad, TextAnchor.MiddleLeft);
            UiKit.Size(box, flexW: 1, prefW: 0);
            UiKit.Label(box, label, 28, UiKit.PaperMuted);
            if (!stacked) UiKit.Spacer(box);
            var value = UiKit.Label(box, "", 40, UiKit.PaperInk, stacked ? TextAnchor.UpperRight : TextAnchor.MiddleRight, mono: true);
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            return value;
        }

        static Text Column(Component parent, string label, int size, Color color, bool mono)
        {
            var col = UiKit.Node(label, parent);
            UiKit.VStack(col, 6);
            UiKit.Size(col, flexW: 1, prefW: 0);
            UiKit.Label(col, label, 26, UiKit.PanelMuted);
            return UiKit.Label(col, "", size, color, bold: !mono, mono: mono);
        }

        // 채운 칸에 테두리 고리를 덮는다 (테두리 색이 검정이 아닐 때)
        static Image Bordered(string name, Component parent, Color fill, Color edge, float border)
        {
            var img = UiKit.Box(name, parent, fill);
            var ring = UiKit.Ring("Edge", img, edge, border);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            return img;
        }

        // 판정 도장 (시안 .res-stamp: 6px 테두리, 옅게 깐 바탕, 8도 기울임)
        static Stamp BuildStamp(Component parent)
        {
            var fill = UiKit.Box("Stamp", parent, UiKit.Paper);
            UiKit.HStack(fill, 0, new RectOffset(22, 22, 14, 10), TextAnchor.MiddleCenter);
            var ring = UiKit.Ring("Ring", fill, UiKit.Pass, 6);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            var word = UiKit.Label(fill, "", 58, UiKit.Pass, TextAnchor.MiddleCenter, bold: true);
            word.horizontalOverflow = HorizontalWrapMode.Overflow;
            fill.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
            return new Stamp { Rt = fill.rectTransform, Fill = fill, Ring = ring, Word = word };
        }

        static void SetStamp(Stamp s, Verdict v)
        {
            var c = v.Tone == Tone.Pass ? UiKit.Pass : v.Tone == Tone.Fail ? UiKit.Fail : UiKit.Warn;
            s.Word.text = v.Title;
            s.Word.color = c;
            s.Ring.color = c;
            s.Fill.color = UiKit.Mix(c, 0.09f, UiKit.Paper);
        }

        // 크게 기울어져 나타나 줄어들며 찍힌다 (압착실 시험 도장과 같은 움직임, ArtDirection 3.4). 창이 다 내려온 뒤 찍는다
        static IEnumerator StampIn(RectTransform rt)
        {
            rt.localScale = Vector3.zero;
            yield return UiKit.Wait(0.2f);
            yield return UiKit.Tween(0.24f, t =>
            {
                var s = UiKit.Steps(t, 5);
                rt.localScale = Vector3.one * Mathf.Lerp(2.3f, 1, s);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16, 8, s));
            });
        }

        void SheetButton(Component parent, string label, Action onClick, out Text text)
        {
            var b = UiKit.Button(parent, label, 40, UiKit.Panel, UiKit.PanelInk, 104, out text);
            var img = (Image)b.targetGraphic;
            img.pixelsPerUnitMultiplier = 2f / 5;
            img.GetComponent<Shadow>().effectDistance = new Vector2(0, -8);
            b.onClick.AddListener(() => onClick());
        }

        static string ButtonText(string main, string small) => $"{main}<size=28><color={Muted}>   {small}</color></size>";

        static void SetSigned(Text t, long n, string unit)
        {
            t.text = (n > 0 ? "+" : n < 0 ? Minus : "") + Math.Abs(n).ToString("N0", CultureInfo.InvariantCulture) + unit;
            t.color = n > 0 ? UiKit.Pass : n < 0 ? UiKit.Fail : UiKit.PaperInk;
        }

        static string Num(int n) => (n < 0 ? Minus : "") + Mathf.Abs(n);

        static string Warn(int n) => new string('●', Mathf.Min(3, n)) + new string('○', Mathf.Max(0, 3 - n));
    }
}
