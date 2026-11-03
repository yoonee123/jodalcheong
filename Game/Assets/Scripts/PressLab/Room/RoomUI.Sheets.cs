using System;
using System.Collections;
using System.Globalization;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 펼침 창 (Screens 5장): P01 구매요청서·P04 요청서 결과(사무실), P03 판정서(실험실). 뒤의 방은 어둡게 하고 누르지 못하게 막는다.
    // 모양은 펼침 창 넷 시안(Prototypes/screens/P01-P04_popups.html 2판~, 보고 Docs/Reviews/2026-10-30_S2_Design_Popups.md 3·8장)이다:
    // 하루 앞뒤 화면과 같은 문서 상자(Doc — 갈색 상자 · 위 가운데 제목 패 · 갈색 칸 띠 · 아래 고정 버튼 줄)에 폭 760, P01·P04 는 내용 높이에 맞추고 P03 은 A4 세로 1024.
    // 버튼 안 작은 안내 글자는 없다 (설명 문구 줄이기, 시안 보고 3장). P02 클립보드는 PressRoomUI 가 같은 틀로 만든다.
    public sealed partial class RoomUI
    {
        const float SheetW = BoxW;
        static readonly string Muted = UiKit.HexOf(UiKit.PanelMuted);
        const string Minus = "−";

        public event Action RequestClosed, VerdictNext, ResultConfirmed;

        sealed class Stamp
        {
            public RectTransform Rt;
            public Image Fill, Ring;
            public Text Word;
        }

        // P03·P04 머리 (시안 .vhead): 품목·업체 줄 | 오른쪽에 문서 번호 · 오늘 n/m건, 그 아래 판정 도장
        sealed class VerdictHead
        {
            public Text Item, Vendor, DocNo, Count;
            public Stamp Stamp;
            public Coroutine Routine;
        }

        // P03 이유 한 줄 (시안 .reasons li): 문장 | 줄 끝 점수
        sealed class ReasonRow
        {
            public GameObject Root;
            public Text Text, Points;
        }

        Doc request, verdict, result;
        Text reqNo, reqCount, reqAgency, reqItem, reqQty, reqBudget, reqLabBar, reqCriterion;

        VerdictHead verHead, resHead;
        Text verScore, verFee, verWarn, verPolicyLabel, verPolicyText, verNext, verNote;
        ReasonRow[] verLines;

        Text resScore, resFee, resOk, resNote, resTotalNote;
        Total resTotal;

        // 0일차: 쌓이지 않는 값은 흐리게, 칸 띠 오른쪽에 그 말 (시안 4판 .cells.is-practice, GameDesign 3.10)
        const string PracticeNote = "연수라 쌓이지 않아요", PracticeTotalNote = "1일차부터 쌓여요";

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
            var d = request = NewDoc("P01 Request", Layer.Sheet, "구매요청서", SheetW, BoxH, true, true);
            d.Raise = true;
            // 머리: 문서 번호 | 오늘 n/m건
            var meta = UiKit.Node("Meta", d.Head);
            UiKit.HStack(meta, 16, null, TextAnchor.MiddleLeft);
            reqNo = UiKit.Text(meta, "", TextRole.Code, UiKit.PaperMuted);
            UiKit.Spacer(meta);
            reqCount = Count(meta);

            Secbar(d.Content, "요청 내용", out _);
            // 값은 줄 값(BodyStrong), 수량·예정가격은 숫자(Number) — 시안 dd · dd.mono
            var cells = Cells(Block(d.Content), new[] { "수요기관", "품명·규격", "수량", "예정가격" }, false);
            reqAgency = cells[0];
            reqItem = cells[1];
            reqQty = UiKit.Apply(cells[2], TextRole.Number);
            reqBudget = UiKit.Apply(cells[3], TextRole.Number);

            // 합격기준 · 실험실 이름 (시안 2판: 시험할 실험실은 칸 띠에 이름으로, 칸 안에는 합격기준만 크게 — 4px 테두리, 노란 바탕 없음).
            // 실험실 색 꼬리표와 가상 문구 줄은 뺐다 (10/30 사용자 — 가상 표기는 타이틀 S01 한 줄, GameDesign 3.5)
            reqLabBar = Secbar(d.Content, "", out _);
            var key = Bordered("Criterion", Block(d.Content, bottom: 4), UiKit.Paper, UiKit.PaperInk, 4);
            UiKit.VStack(key, 0, new RectOffset(20, 20, 15, 15));
            reqCriterion = UiKit.Text(key, "", TextRole.Heading, UiKit.PaperInk);
            FootButton(d.Foot, () => RequestClosed?.Invoke(), out _).text = "닫기" + Key("Esc");
            d.Root.SetActive(false);
        }

        // n: 오늘 몇 번째 요청서, of: 오늘 몇 건, lab: 시험할 실험실 (Labs)
        public void ShowRequest(Round round, int n, int of, int lab)
        {
            var s = round.Spec;
            reqCount.text = $"오늘 {n}/{of}건";
            reqNo.text = round.DocNo;
            reqAgency.text = s.Agency;
            reqItem.text = s.Buy;
            reqQty.text = s.Qty;
            reqBudget.text = Rules.Won(s.Budget);
            reqCriterion.text = s.Criterion;
            reqLabBar.text = $"합격기준 · {Labs.Names[lab]}";
            OpenDoc(request, true, true);
        }

        public void HideRequest() => request.Root.SetActive(false);

        // ---------- P03 판정서 ----------

        void BuildVerdict()
        {
            var d = verdict = NewDoc("P03 Verdict", Layer.Verdict, "판정서", SheetW, BoxH, false, true);
            verHead = BuildVerdictHead(d);

            // 변화: 실제로 바뀐 평가 점수 · 수수료 · 경고 (한 줄 세 칸, 값은 줄 안 숫자 역할) — 위 두 칸 + 아래 경고 줄은 보통 합격에서도 넘김이 생겨 되돌렸다 (10/30 통합 겹쳐 보기 뒤 브레인 결정)
            Secbar(d.Content, "변화", out verNote);
            var cells = Cells(Block(d.Content), new[] { "평가 점수", "수수료", "경고" }, false, 3, true);
            foreach (var c in cells) UiKit.Apply(c, TextRole.Number);
            verScore = cells[0];
            verFee = cells[1];
            verWarn = cells[2];

            // 이유: 판정 줄 중 수수료 줄을 뺀 것 (수수료는 위 변화 칸에 있다)
            Secbar(d.Content, "이유", out _);
            var lines = Block(d.Content);
            verLines = new ReasonRow[4];
            for (var i = 0; i < verLines.Length; i++) verLines[i] = ReasonLine(lines);

            Policy(Block(d.Content, bottom: 4), out verPolicyLabel, out verPolicyText);
            verNext = FootButton(d.Foot, () => VerdictNext?.Invoke(), out _);
            d.Root.SetActive(false);
        }

        // next: 다음 버튼 글자 ("다음", 세 번째 경고면 "인사위원회로")
        public void ShowVerdict(RequestResult r, string next)
        {
            var v = r.Verdict;
            SetHead(verHead, r);
            SetSigned(verScore, r.ScoreDelta, "점", Practice);
            SetSigned(verFee, r.FeeDelta, "원", Practice);
            verWarn.text = Dots(r.Warnings, Practice ? UiKit.PaperMuted : UiKit.PaperInk, v.Warning && !Practice ? 1 : 0);
            verNote.text = Practice ? PracticeNote : "";

            var k = 0;
            foreach (var line in v.Lines)
            {
                if (line.Fee) continue;
                if (k >= verLines.Length) break;
                var row = verLines[k++];
                row.Text.text = line.Text;
                var p = line.Points ?? 0;
                row.Points.text = line.Points.HasValue ? Signed(p) : "";
                row.Points.color = p >= 0 ? UiKit.Pass : UiKit.Fail;
            }
            for (var i = 0; i < verLines.Length; i++) verLines[i].Root.SetActive(i < k);
            verPolicyLabel.text = v.PolicyLabel;
            verPolicyText.text = v.PolicyText;
            verNext.text = next + Key("Enter");
            OpenDoc(verdict, true, true);
            StampIn(verHead);
        }

        public void HideVerdict() => verdict.Root.SetActive(false);

        // ---------- P04 요청서 결과 ----------

        void BuildResult()
        {
            var d = result = NewDoc("P04 Result", Layer.Sheet, "요청서 결과", SheetW, BoxH, true, true);
            d.Raise = true;
            resHead = BuildVerdictHead(d);

            Secbar(d.Content, "변화", out resNote);
            var cells = Cells(Block(d.Content), new[] { "평가 점수", "수수료" }, false, 2, true);
            resScore = cells[0];
            resFee = cells[1];

            // 종합 점수: 오늘 · 누적 · 직급과 다음 직급까지 막대 (하루 정산 S03 평가 칸과 같은 꼴, 경고는 없다)
            Secbar(d.Content, "종합 점수", out resTotalNote);
            resTotal = TotalPanel(Block(d.Content, bottom: 4), false);

            resOk = FootButton(d.Foot, () => ResultConfirmed?.Invoke(), out _);
            d.Root.SetActive(false);
        }

        // last: 그날 마지막 요청서면 버튼이 "하루 정산으로". 경고는 보이지 않는다 (경고는 P02·P03)
        public void ShowResult(RequestResult r, Career c, bool last)
        {
            SetHead(resHead, r);
            SetSigned(resScore, r.ScoreDelta, "점", Practice);
            SetSigned(resFee, r.FeeDelta, "원", Practice);
            resNote.text = Practice ? PracticeNote : "";
            resTotalNote.text = Practice ? PracticeTotalNote : "";
            SetTotal(resTotal, c);
            resOk.text = (last ? "하루 정산으로" : "확인") + Key("Enter");
            OpenDoc(result, true, true);
            StampIn(resHead);
        }

        public void HideResult() => result.Root.SetActive(false);

        // ---------- 서류 조각 ----------

        VerdictHead BuildVerdictHead(Doc d)
        {
            var h = new VerdictHead();
            var row = UiKit.Node("Item", d.Head);
            UiKit.HStack(row, 24, null, TextAnchor.MiddleLeft);
            var rows = UiKit.Node("Rows", row);
            UiKit.VStack(rows, 0);
            UiKit.Size(rows, flexW: 1, prefW: 0);
            h.Item = ItemRow(rows, "품목");
            h.Vendor = ItemRow(rows, "업체");

            // 도장은 8도 기울어 오른쪽 끝이 올라가므로 칩과 띄운다 (시안 14 — 제목 글꼴 도장이 넓어 겹쳐서 늘렸다)
            var side = UiKit.Node("Side", row);
            UiKit.VStack(side, 26, new RectOffset(0, 6, 0, 0), TextAnchor.UpperRight).childForceExpandWidth = false;
            var meta = UiKit.Node("Meta", side);
            UiKit.VStack(meta, 6, null, TextAnchor.UpperRight).childForceExpandWidth = false;
            h.DocNo = UiKit.Text(meta, "", TextRole.Code, UiKit.PaperMuted, TextAnchor.UpperRight);
            h.Count = Count(meta);
            h.Stamp = BuildStamp(side);
            return h;
        }

        static void SetHead(VerdictHead h, RequestResult r)
        {
            h.Count.text = $"오늘 {r.Number}/{r.Of}건";
            h.DocNo.text = r.DocNo;
            h.Item.text = r.Item;
            h.Vendor.text = r.Vendor;
            SetStamp(h.Stamp, r.Verdict);
        }

        // 품목·업체 한 줄 (시안 .rows div: 이름 3em | 값, 아래 점선)
        static Text ItemRow(Component parent, string key)
        {
            var wrap = UiKit.Node(key, parent);
            UiKit.VStack(wrap, 0);
            var line = UiKit.Node("Line", wrap);
            UiKit.HStack(line, 14, new RectOffset(0, 0, 6, 6), TextAnchor.LowerLeft);     // 작은 이름과 값의 아래 끝(글자 바닥)을 맞춘다
            var k = UiKit.Text(line, key, TextRole.Caption, UiKit.PaperMuted);
            UiKit.Size(k, prefW: 66, minW: 66);
            var value = UiKit.Text(line, "", TextRole.BodyStrong, UiKit.PaperInk);
            UiKit.Size(value, flexW: 1, prefW: 0);
            UiKit.DottedLine(wrap, UiKit.Rule, 4);
            return value;
        }

        // 이유 한 줄: 문장 | 줄 끝 점수, 아래 점선
        static ReasonRow ReasonLine(Component parent)
        {
            var wrap = UiKit.Node("Reason", parent);
            UiKit.VStack(wrap, 0);
            var row = UiKit.Node("Row", wrap);
            UiKit.HStack(row, 18, new RectOffset(0, 0, 6, 6), TextAnchor.LowerLeft);
            var text = UiKit.Text(row, "", TextRole.Body, UiKit.PaperInk);
            UiKit.Size(text, flexW: 1, prefW: 0);
            var pts = UiKit.Text(row, "", TextRole.Number, UiKit.PaperInk, TextAnchor.LowerRight);     // 시안 .reasons b
            UiKit.DottedLine(wrap, UiKit.Rule, 4);
            return new ReasonRow { Root = wrap.gameObject, Text = text, Points = pts };
        }

        // 오늘 n/m건 칩 (시안 .count: 어두운 칸 · 3px 테두리 · 강조색 글자, 꼬리표 역할)
        static Text Count(Component parent)
        {
            var chip = UiKit.Plate("Count", parent, UiKit.Panel, 3, 0);
            UiKit.HStack(chip, 0, new RectOffset(14, 14, 7, 7), TextAnchor.MiddleCenter);
            return UiKit.Text(chip, "", TextRole.Label, UiKit.Accent, TextAnchor.MiddleCenter);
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

        // 판정 도장 (시안 .vstamp: 6px 테두리, 옅게 깐 바탕, 8도 기울임, 판정 낱말 역할)
        static Stamp BuildStamp(Component parent)
        {
            var fill = UiKit.Box("Stamp", parent, UiKit.Paper);
            UiKit.HStack(fill, 0, new RectOffset(26, 26, 16, 16), TextAnchor.MiddleCenter);
            var ring = UiKit.Ring("Ring", fill, UiKit.Pass, 6);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            var word = UiKit.Text(fill, "", TextRole.Heading, UiKit.Pass, TextAnchor.MiddleCenter);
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

        void StampIn(VerdictHead h)
        {
            if (h.Routine != null) StopCoroutine(h.Routine);
            h.Routine = StartCoroutine(StampIn(h.Stamp.Rt));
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

        // muted: 0일차처럼 쌓이지 않는 값이면 흐리게
        static void SetSigned(Text t, long n, string unit, bool muted = false)
        {
            t.text = (n > 0 ? "+" : n < 0 ? Minus : "") + Math.Abs(n).ToString("N0", CultureInfo.InvariantCulture) + unit;
            t.color = muted ? UiKit.PaperMuted : n > 0 ? UiKit.Pass : n < 0 ? UiKit.Fail : UiKit.PaperInk;
        }
    }
}
