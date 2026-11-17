using System;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 하루 앞뒤 독립 화면 S02~S06 (Screens 3장, T-040). 모양은 하루 앞뒤 화면 시안(Prototypes/screens/S02-S06_day.html, 사용자 피드백 3회차까지)의 CSS 를 옮겼다:
    // 다섯 화면 모두 A4 세로 상자 하나(1080p 기준 760×1024 — 갈색 테두리 · 안쪽 테두리 · 네 귀퉁이 금색 못 · 위 가운데 제목 패)에 종이를 넣고,
    // 종이는 머리(고정) · 가운데(갈색 칸 띠로 나눔, 길면 위아래로 넘겨 읽기) · 아래(버튼, 늘 보임) 셋으로 나눈다.
    // 독립 화면에는 오른쪽 위 일차·일시정지와 방 글자가 없다 (Screens 2.1). 뒤의 방 그림과 직원은 Day2D 가 그린다.
    // 같은 문서 상자(Doc)를 펼침 창 P01~P04 도 쓴다 (T-041, 시안 Prototypes/screens/P01-P04_popups.html) — 그때는 뒤의 방을 어둡게 덮는다.
    // 이 파일은 공통 틀과 S02 아침 브리핑·S03 하루 정산, RoomUI.Shop.cs 는 S04 상점, RoomUI.End.cs 는 S05 인사위원회·S06 엔딩.
    public sealed partial class RoomUI
    {
        internal const float BoxW = 760, BoxH = 1024;
        // 넘겨 읽기: 마우스 휠 한 칸에 넘기는 양의 배수 (초기값 — Input System UI 모듈이 휠 한 칸을 6 으로 보내 1080p 기준 약 72px)
        const float ScrollStep = 12;

        // 시안 색 (아티팩트 직원 머리·목재 보관함·안전모 챙 색과 시안이 새로 만든 신문 종이색)
        internal static readonly Color BoxBrown = UiKit.Hex(0x4a3426), BoxEdge = UiKit.Hex(0x7a5531);
        static readonly Color PlaqueWood = UiKit.Hex(0xcf9d62), PlaqueHi = UiKit.Hex(0xe0b47a), Gold = UiKit.Hex(0xd4a72c);
        static readonly Color NewsPaper = UiKit.Hex(0xe9e3d2), NewsLine = UiKit.Hex(0xb3a888);
        static readonly Color HintFill = UiKit.Hex(0xf7d65c);     // 유의사항 쪽지 진한 노랑 (디자이너 11/14 쪽지 A — 11/17 사용자 "노란색으로", T-057). 전에는 Mix(Accent 26%, Paper)
        static readonly Color PolicyFill = UiKit.Mix(UiKit.Rule, 0.35f, UiKit.Ledger.Paper);     // 정책 카드 · 상점 이름 칸 (장부 파일 종이 바탕, T-059)
        static readonly Color HintBand = UiKit.Mix(HintFill, 0.7f, UiKit.Warn);                 // 쪽지 위 끈끈이 띠 12 (시안 .hint — note 70% · warn)
        internal static readonly Color SecSmall = UiKit.Mix(UiKit.Paper, 0.78f, BoxEdge);
        static readonly Color ScrollTrack = UiKit.Mix(UiKit.Rule, 0.55f, UiKit.Paper);

        public event Action DayNext;            // 지금 화면의 아래 주 버튼 (Enter): 업무 시작·다음 소식·인사위원회로 / 상점으로·엔딩 보기 / 다음 날 / 다시 하기

        // 문서 상자 하나 (독립 화면 S02~S06, 펼침 창 P01~P04)
        internal sealed class Doc
        {
            public GameObject Root;
            public RectTransform Box, Paper, Head, Content, Foot;
            public ScrollRect Scroll;
            public LayoutElement View;      // 가운데 넘겨 읽는 칸. 내용 높이에 맞추는 문서(Fit)는 그 높이를 여기에 적는다
            public CanvasGroup Group;
            public Coroutine Routine;
            public float MaxH;
            public bool Fit;                // 상자 높이를 내용에 맞춘다 (MaxH 까지, 넘으면 넘겨 읽기). 아니면 늘 MaxH
            public float BaseMaxH;          // 만들 때의 MaxH · Fit (0일차에 바꿨다가 되돌린다)
            public bool BaseFit;
            public float Y;                 // 상자 가운데의 화면 가운데에서 위로 (1080p px)
            public float X;                 // 상자 가운데의 화면 가운데에서 오른쪽으로 (P01 묶음은 오른쪽 색인 탭과 한 덩어리로 왼쪽으로 옮긴다)
            public bool Raise;              // 0일차에는 대화창 위로 올린다 (P01·P02·P04 — 가운데 y 489, 내용 높이, 최대 910. P03 은 그대로)
            public bool Board;              // 옛 갈색 보드 (P01 구매요청서만 — 디자이너 새 그림 T-071 이 오면 바꾼다). 아니면 장부 파일 (T-059)
            public float Chrome;            // 상자 높이 − 종이 높이 (Fit 문서가 내용에 맞출 때): 보드 위 60 · 아래 26, 장부 파일 위 78 · 아래 18
            public VerticalLayoutGroup PaperStack;
        }

        // 0일차 펼침 창 자리 (Screens 2.6, 시안 4판): 가운데 y 489, 최대 높이 910 — 버튼 줄이 대화창 위에 보이고 아래 틀만 대화창에 덮인다.
        // 게임의 업체 선정서는 표가 시안보다 조금 높아(938) 910 이면 표 아래 끝이 넘겨 읽기가 된다 — 최대 940 까지 두고, 그만큼 가운데를 내리되
        // 제목 패가 화면 위로 나가지 않게 상자 위 끝을 26 아래에 둔다 (버튼 줄 아래 12px 가 대화창에 걸린다)
        const float PracticeCenter = 489, PracticeTop = 26, PracticeMaxH = 940;
        // 장부 파일(T-059)은 상자 위 끝이 탭 위 끝이다 (보드는 제목 패가 상자 위로 24 나갔다) — 보이는 위 끝 · 아래 끝을 보드와 같게 24 올리고 24 늘린다
        const float PlaqueRise = 24;

        Doc current;

        Doc brief;
        Text briefDay, briefStats, briefTag, briefTagDay, briefHint, briefOut, briefCount, newsTitle, newsSub, newsBody, briefGo;
        GameObject briefHintBlock, briefOutBlock, briefNewsBar, briefNewsBlock, briefCellsBlock, briefPolicyBlock;
        Text[] briefCells;

        Doc ledger;
        Text ledgerDay, ledgerNo, ledgerCount, ledgerNext;
        Total ledgerTotal;
        RectTransform ledgerLines, ledgerMoney;

        public bool DayOpen => current != null && current.Root.activeSelf;
        public ScrollRect DayScroll => current?.Scroll;

        void BuildDayScreens()
        {
            secPad = DaySecPad;
            BuildBriefing();
            BuildSettlement();
            BuildShop();
            BuildCommittee();
            BuildEnding();
            secPad = SheetSecPad;
        }

        // 칸 띠 위아래 여백: 펼침 창 10(띠 55) · 하루 화면 15(띠 65 — 디자이너 11/14 확정 그림, T-057). 하루 화면을 만드는 동안만 15
        const int SheetSecPad = 10, DaySecPad = 15;
        static int secPad = SheetSecPad;

        // 독립 화면에서는 방 글자(문패·[E]·말풍선)와 오른쪽 위 일차·일시정지를 숨긴다 (Screens 2.1)
        public void SetRoomMode(bool room)
        {
            Slot(Layer.Room).gameObject.SetActive(room);
            Slot(Layer.Corner).gameObject.SetActive(room);
        }

        public void HideDay()
        {
            if (current != null) current.Root.SetActive(false);
            current = null;
        }

        // ---------- S02 아침 브리핑 ----------

        void BuildBriefing()
        {
            var d = brief = NewDay("S02 Briefing", "아침 브리핑");
            briefDay = HeadTitle(d, "오늘 할 일", TextRole.Caption, out briefStats);

            briefTag = Secbar(d.Content, "유의사항", out briefTagDay);
            // 유의사항: 규칙을 적지 않고 귀띔만 하는 노란 쪽지 (시안 .hint, 0.6° 기울임). 판단 근거는 실험실 클립보드의 함정 체크리스트
            var hb = Block(d.Content, 24, 24, 2, 6);
            briefHintBlock = hb.gameObject;
            // 안 8 붙임쪽지 (T-059): 테두리 없이 진한 노랑 + 위 끈끈이 띠 12, 옅은 그림자 6 (시안 rgba(28,31,39,.35) — 선형 색 공간이라 알파 0.57).
            // 기울이지 않는다 (10/30 사용자 확정값 · 11/17 "유의사항은 똑바로"). 전에는 테 4 · 먹 그림자 3 (T-057)
            var hint = UiKit.Box("Hint", hb, HintFill);
            var hintShadow = hint.gameObject.AddComponent<Shadow>();
            hintShadow.effectDistance = new Vector2(6, -6);
            hintShadow.effectColor = new Color(28 / 255f, 31 / 255f, 39 / 255f, 0.57f);
            UiKit.VStack(hint, 0, new RectOffset(20, 20, 18, 19));     // 시안 .hint 옆 20 (글 격자 폭 그대로 — 둘레 Block 24)
            EdgeLine(hint, HintBand, 12, true, 0);      // 위 끈끈이 띠 12
            briefHint = UiKit.Text(hint, "", TextRole.Body, UiKit.PaperInk);
            // 사고로 경고 3회: 유의사항 자리에 인사위원회 회부 (시안 .rule-line)
            var ob = Block(d.Content);
            briefOutBlock = ob.gameObject;
            briefOut = UiKit.Text(ob, "", TextRole.Body, UiKit.PaperInk);

            Secbar(d.Content, "오늘의 일보", out briefCount);
            briefNewsBar = BarOf(briefCount);
            BuildNews(d.Content);
            var cb = Block(d.Content);
            briefCellsBlock = cb.gameObject;
            briefCells = Cells(cb, new[] { "계약 취소", "평가 점수", "수수료", "경고" }, false);
            for (var i = 1; i < briefCells.Length; i++) UiKit.Apply(briefCells[i], TextRole.Number);      // 점수 · 금액 · 경고 점 (시안 dd.mono)
            var pb = Block(d.Content, bottom: 4);
            briefPolicyBlock = pb.gameObject;
            Policy(pb, out var label, out var text);
            label.text = Rules.AccidentPolicyLabel;
            text.text = Rules.AccidentPolicy;

            briefGo = FootButton(d.Foot, () => DayNext?.Invoke(), out _);
            d.Root.SetActive(false);
        }

        // 정책 카드 "조달청에서는" (시안 .policy: 4px 테두리, 옅은 회색 칸, 작은 머리 · 본문). S02 사고 소식과 P03 판정서
        static void Policy(Component parent, out Text label, out Text text)
        {
            var policy = UiKit.Plate("Policy", parent, PolicyFill, 4, 0);
            UiKit.VStack(policy, 6, new RectOffset(20, 20, 16, 18));     // 안 8 여백 (시안 .doc.p8 .policy)
            label = UiKit.Text(policy, "", TextRole.CaptionStrong, UiKit.PaperMuted);
            text = UiKit.Text(policy, "", TextRole.Body, UiKit.PaperInk);
        }

        // 가상 신문 "검수일보" (시안 .news): 누런 종이, 제호 두 줄 밑줄, 큰 제목 · 작은 제목 · 본문, −1° 기울임, 테이프 두 조각
        void BuildNews(Component parent)
        {
            var nb = Block(parent, 30, 30, 12, 4);
            briefNewsBlock = nb.gameObject;
            var paper = UiKit.Plate("News", nb, NewsPaper, 4, 3);     // 그림자 6 → 3 (디자이너 11/14, T-057)
            UiKit.VStack(paper, 6, new RectOffset(26, 26, 18, 20));
            paper.rectTransform.localRotation = Quaternion.Euler(0, 0, 1);
            var mast = UiKit.Node("Mast", paper);
            UiKit.HStack(mast, 12, null, TextAnchor.LowerLeft);
            // 신문 제호 (Screens 7.1 Title). 칸 폭에 딱 맞는 한 줄이라, 배치 때 픽셀 맞춤으로 폭이 조금 모자라 두 줄로 재지 않게 줄을 바꾸지 않는다
            UiKit.Text(mast, "검수일보", TextRole.Title, UiKit.PaperInk).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Spacer(mast);
            UiKit.Text(mast, "가상 기사 · 기관·업체는 가상입니다", TextRole.Caption, UiKit.PaperMuted, TextAnchor.LowerRight);
            var rule = UiKit.Node("Rule", paper);
            UiKit.VStack(rule, 4, new RectOffset(0, 0, 0, 2));
            UiKit.Line(rule, UiKit.PaperInk, 3);
            UiKit.Line(rule, UiKit.PaperInk, 3);
            newsTitle = UiKit.Text(paper, "", TextRole.Heading, UiKit.PaperInk);
            var sub = UiKit.Node("Sub", paper);
            UiKit.VStack(sub, 6);
            newsSub = UiKit.Text(sub, "", TextRole.CaptionStrong, UiKit.PaperInk);
            UiKit.Line(sub, NewsLine, 2);
            newsBody = UiKit.Text(paper, "", TextRole.Caption, UiKit.PaperInk);
            Tape(paper, new Vector2(0, 1), new Vector2(20, 6), 24);
            Tape(paper, new Vector2(1, 1), new Vector2(-20, 6), -24);
        }

        static void Tape(Component parent, Vector2 corner, Vector2 pos, float angle)
        {
            var t = UiKit.Box("Tape", parent, new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.45f));
            t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(t.rectTransform, corner, new Vector2(0.5f, 0.5f), pos, new Vector2(64, 24));
            t.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        // news: 오늘 아침의 사고 소식 (한 장에 한 건, page 번째). 없으면 어제의 좋은 소식(계약 체결 마지막 건) 또는 불량을 걸렀다는 기사,
        // 1일차는 첫 요청서의 수요기관이 그 물품을 급히 찾는다는 기사(11/03 사용자), 모두 없으면 일보 없음 (GameDesign 3.8)
        // fresh: 처음 띄울 때 (창이 내려오고 맨 위로). 다음 소식으로 넘길 때는 맨 위로만
        public void ShowBriefing(Career c, IReadOnlyList<AccidentReport> news, int page, bool fresh)
        {
            var n = news.Count;
            page = Mathf.Clamp(page, 0, Mathf.Max(0, n - 1));
            var last = page >= n - 1;
            var fired = c.Dismissed;     // 사고로 경고 3회: 오늘 업무를 시작하지 못한다
            briefDay.text = $"{c.Day}일차";
            briefStats.text = fired ? "업무를 시작하지 못해요"
                : $"요청서 {c.Plan.Requests}건 · 시험 {c.TestsPerDay}회" + (c.AiOwned ? $" · AI 분석 {Campaign.AiUsesPerDay}회" : "");

            briefTag.text = fired ? "경고 3회" : "유의사항";
            briefTagDay.text = fired ? "" : $"{c.Day}일차";
            briefHintBlock.SetActive(!fired);
            briefOutBlock.SetActive(fired);
            briefHint.text = c.Plan.Hint;
            briefOut.text = UiKit.Sized("<b>인사위원회 회부</b>", TextRole.Label) + "   오늘 업무를 시작하지 못하고 인사위원회로 가요";

            var story = n == 0 ? c.MorningStory() : null;
            var urgent = n == 0 && c.Day == 1 && !string.IsNullOrEmpty(c.FirstItem?.UrgentTitle) ? c.FirstItem : null;
            var paper = n > 0 || story != null || urgent != null;
            briefNewsBar.SetActive(paper);
            briefNewsBlock.SetActive(paper);
            briefCellsBlock.SetActive(n > 0);
            briefPolicyBlock.SetActive(n > 0 && last);
            if (n > 0)
            {
                var a = news[page];
                briefCount.text = n > 1 ? $"사고 {page + 1}/{n}" : "사고 1건";
                SetNews(a.Title, a.Sub, a.Body, UiKit.PaperInk);
                briefCells[0].text = $"{a.Item} · {a.Vendor}";
                briefCells[1].text = $"{Minus}{a.Points}점";
                briefCells[1].color = UiKit.Fail;
                briefCells[2].text = Minus + Rules.Won(a.Clawback);
                briefCells[2].color = UiKit.Fail;
                briefCells[3].text = Dots(a.Warnings, UiKit.PaperInk);
            }
            else if (story != null)
            {
                var s = story.Round.Spec;
                var vendor = story.Round.Chosen.Name;
                briefCount.text = "좋은 소식";
                if (story.Outcome == Outcome.Contract) SetNews(s.GoodTitle, string.Format(s.GoodSub, s.Agency, vendor), s.GoodBody, UiKit.Pass);
                else SetNews(Rules.RejectTitle, string.Format(Rules.RejectSub, s.Agency, vendor, s.Short), string.Format(Rules.RejectBody, s.Agency, vendor, s.Short), UiKit.Pass);
            }
            else if (urgent != null)
            {
                briefCount.text = "급한 요청";
                SetNews(urgent.UrgentTitle, string.Format(urgent.UrgentSub, urgent.Agency), urgent.UrgentBody, UiKit.Pass);     // 큰 제목은 좋은 소식과 같은 파랑
            }
            if (n > 0) Sfx.Play("news");     // 사고 소식 (한 장에 한 건 — 장마다)
            briefGo.text = (n > 0 && !last ? $"다음 소식 ({page + 1}/{n})" : fired ? "인사위원회로" : "업무 시작") + Key("Enter");
            OpenDay(brief, fresh, true);
        }

        void SetNews(string title, string sub, string body, Color titleColor)
        {
            newsTitle.text = title;
            newsTitle.color = titleColor;
            newsSub.text = sub;
            newsBody.text = body;
        }

        // ---------- S03 하루 정산 ----------

        void BuildSettlement()
        {
            var d = ledger = NewDay("S03 Settlement", "하루 정산");
            ledgerDay = HeadTitle(d, "하루 정산서", TextRole.Code, out ledgerNo);

            // 평가: 오늘 · 누적 · 경고 · 직급 + 다음 직급 막대 (P04 종합 점수 칸과 같은 꼴, 시안 .total)
            Secbar(d.Content, "평가", out _);
            ledgerTotal = TotalPanel(Block(d.Content), true);

            Secbar(d.Content, "처리 내역", out ledgerCount);
            ledgerLines = Block(d.Content);
            Secbar(d.Content, "수입 · 지출", out _);
            ledgerMoney = Block(d.Content, bottom: 4);

            ledgerNext = FootButton(d.Foot, () => DayNext?.Invoke(), out _);
            d.Root.SetActive(false);
        }

        // 평가 칸 (시안 .total): 어두운 판에 오늘 · 누적 · (경고) · 직급 칸과 다음 직급까지 막대. S03 평가와 P04 종합 점수가 같은 꼴이다
        sealed class Total
        {
            public Text Today, Sum, Warn, Rank, BarText;
            public RectTransform Fill;
        }

        // 값은 칸 안의 큰 값(NumberLarge), 직급은 제목 글꼴(Heading), 경고 점은 줄 안 숫자(Number) — 시안 .evals b · b.rank · b.dots
        static Total TotalPanel(Component parent, bool warn)
        {
            var v = new Total();
            var total = UiKit.Plate("Total", parent, UiKit.Panel, 4, 0);
            // 하루 정산(warn)은 디자이너 11/14 S03 그림대로 판 위아래 여백 +4 · 줄 사이 14 (P04 종합 점수는 그대로)
            UiKit.VStack(total, warn ? 14 : 10, warn ? new RectOffset(22, 22, 22, 24) : new RectOffset(22, 22, 18, 20));
            var evals = UiKit.Node("Evals", total);
            UiKit.HStack(evals, 10, null, TextAnchor.UpperLeft);
            v.Today = Eval(evals, "오늘", TextRole.NumberLarge);
            v.Sum = Eval(evals, "누적", TextRole.NumberLarge);
            if (warn)
            {
                // 작은 경고 점은 큰 값과 같은 높이의 칸 가운데에 (시안 b.dots 의 padding-top 이 맞추던 것)
                v.Warn = Eval(evals, "경고", TextRole.Number, TextAnchor.MiddleLeft);
                UiKit.Size(v.Warn, minH: UiKit.LineHeight(TextRole.NumberLarge));
                v.Warn.color = UiKit.PanelInk;
            }
            v.Rank = Eval(evals, "직급", warn ? TextRole.Label : TextRole.Heading);     // 하루 정산의 직급은 Label (디자이너 11/14 S03 "직급 줄임", T-057). P04 는 그대로
            if (warn)
            {
                // 작아진 직급 글자의 아래 끝을 같은 줄 큰 값(오늘 · 누적)의 아래 끝에 맞춘다 (겹쳐 보기 1회차 — 10px 위에 떠 있었다)
                v.Rank.alignment = TextAnchor.LowerLeft;
                UiKit.Size(v.Rank, minH: UiKit.LineHeight(TextRole.NumberLarge));
            }
            v.Rank.color = UiKit.PanelInk;
            var bar = UiKit.Plate("Bar", total, UiKit.Panel2, 4, 0);
            UiKit.Size(bar, prefH: 28, minH: 28);
            var inner = UiKit.Stretch(UiKit.Node("Inner", bar));
            inner.offsetMin = new Vector2(4, 4);
            inner.offsetMax = new Vector2(-4, -4);
            v.Fill = UiKit.Stretch(UiKit.Box("Fill", inner, UiKit.Accent).rectTransform);
            v.BarText = UiKit.Text(total, "", TextRole.Caption, UiKit.PanelMuted);
            return v;
        }

        static Text Eval(Component parent, string label, TextRole role, TextAnchor align = TextAnchor.UpperLeft)
        {
            var col = UiKit.Node(label, parent);
            UiKit.VStack(col, 2);
            // 칸 폭은 내용(값 글자) 폭에 남는 폭을 똑같이 더한다 — 넷이 같은 폭이면 직급 "부이사관"이 넘친다 (10/30 브레인 결정)
            UiKit.Size(col, flexW: 1);
            UiKit.Text(col, label, TextRole.Caption, UiKit.PanelMuted);
            var v = UiKit.Text(col, "", role, UiKit.Accent, align);
            v.horizontalOverflow = HorizontalWrapMode.Overflow;
            return v;
        }

        // 오늘 점수(오늘 처음부터 바뀐 만큼) · 누적 · 경고(오늘 받은 수) · 직급 · 다음 직급까지
        static void SetTotal(Total v, Career c)
        {
            var t = c.Today;
            var today = c.Score - t.ScoreStart;
            var unit = UiKit.Sized($"<color={Muted}> 점</color>", TextRole.Caption);
            v.Today.text = Signed(today) + unit;
            v.Today.color = today < 0 ? UiKit.Fail : UiKit.Accent;
            v.Sum.text = c.Score + unit;
            if (v.Warn != null) v.Warn.text = Dots(c.Warnings, UiKit.PanelInk, c.Warnings - t.WarnStart);
            v.Rank.text = c.Rank;
            var span = Rules.RankSpan(c.Score);
            var f = span.NextName == null ? 1 : Mathf.Clamp01((c.Score - span.Min) / (float)(span.NextMin - span.Min));
            v.Fill.anchorMax = new Vector2(Mathf.Round(f * 50) / 50, 1);
            v.BarText.text = span.NextName == null ? $"<color={UiKit.HexOf(UiKit.PanelInk)}><b>가장 높은 직급이에요</b></color>"
                : $"{span.NextName}까지 <color={UiKit.HexOf(UiKit.PanelInk)}><b>{span.NextMin - c.Score}점</b></color>";
        }

        // morning: 오늘 아침의 사고 소식 — 그 점수가 "오늘"에 들어가므로 처리 내역 맨 위에 한 줄씩 적어 합이 맞게 한다 (T-041, 브레인 결정)
        // late: 5일차 정산에서 드러난 사고 (그 사고로 취소된 처리 내역 줄 바로 아래에 일보 오림을 붙인다, 정책 카드는 없다 — GameDesign 3.8)
        public void ShowSettlement(Career c, IReadOnlyList<AccidentReport> morning, IReadOnlyList<AccidentReport> late)
        {
            var t = c.Today;
            ledgerDay.text = $"{c.Day}일차";
            ledgerNo.text = $"No. ST-2026-{c.Day:00}";
            SetTotal(ledgerTotal, c);

            // 처리 내역: 아침 사고 줄, 그 아래 요청서마다 번호 · 품목 · 업체 · 판정 도장 · 점수 (이유는 판정 P03 에서 봤다 — 설명 문구 없음, 10/30 사용자)
            Clear(ledgerLines);
            ledgerCount.text = $"{t.Lines.Count}건";
            foreach (var a in morning) MorningRow(ledgerLines, a);
            for (var i = 0; i < t.Lines.Count; i++)
            {
                var line = t.Lines[i];
                LedgerRow(ledgerLines, i + 1, line);
                if (line.Outcome != Outcome.Cancel) continue;
                foreach (var a in late)
                    if (a.Round == line.Round) LedgerClip(ledgerLines, a.Title);
            }

            Clear(ledgerMoney);
            MoneyRow(ledgerMoney, "계약 수수료", "+" + Rules.Won(t.Income), UiKit.Pass, 0);
            MoneyRow(ledgerMoney, "재공고 비용", t.ReTender > 0 ? Minus + Rules.Won(t.ReTender) : "0원", t.ReTender > 0 ? UiKit.Fail : UiKit.PaperInk, 0);
            MoneyRow(ledgerMoney, "사고 회수", t.Clawback > 0 ? Minus + Rules.Won(t.Clawback) : "0원", t.Clawback > 0 ? UiKit.Fail : UiKit.PaperInk, 2);   // 합계 바로 앞 줄은 점선 없이 (10/30 사용자 확정값)
            var sum = t.Income - t.ReTender - t.Clawback;
            MoneyRow(ledgerMoney, "합계", (sum >= 0 ? "+" : Minus) + Rules.Won(Math.Abs(sum)), sum >= 0 ? UiKit.Pass : UiKit.Fail, 1);
            MoneyRow(ledgerMoney, "보유 수수료", Rules.Won(c.Fee), UiKit.PaperInk, 2);

            // 좋은 소식 · 나쁜 소식 (사고가 있었거나 오늘 경고를 받았거나 오늘 점수가 줄었다)
            Sfx.Play(morning.Count > 0 || late.Count > 0 || c.Warnings > t.WarnStart || c.Score < t.ScoreStart ? "result.bad" : "result.good");
            ledgerNext.text = (c.Dismissed ? "인사위원회로" : c.LastDay ? "엔딩 보기" : "상점으로") + Key("Enter");
            OpenDay(ledger, true, true);
        }

        static readonly string[] OutcomeNames = { "계약 체결", "납품 반려", "감사 지적", "계약 취소" };
        static readonly Color[] OutcomeColors = { UiKit.Pass, UiKit.Warn, UiKit.Fail, UiKit.Fail };

        // 처리 내역 한 줄 (시안 .lines li): 번호 · 품목 · 업체 · 판정 도장 · 점수, 아래 점선
        static void LedgerRow(Component parent, int n, LedgerLine l) =>
            LedgerRow(parent, n.ToString(), $"{l.Round.Spec.Short} · {l.Round.Chosen.Name}", OutcomeNames[(int)l.Outcome], OutcomeColors[(int)l.Outcome], l.Points);

        // 아침 사고 줄: "아침 사고 · 품목 계약 취소" · 사고 도장 · 잃은 점수 (번호 칸은 비운다 — 오늘 처리한 요청서가 아니다)
        static void MorningRow(Component parent, AccidentReport a) =>
            LedgerRow(parent, "", $"아침 사고 · {a.Item} 계약 취소", "사고", UiKit.Fail, -a.Points);

        static void LedgerRow(Component parent, string n, string what, string stamp, Color tone, int points)
        {
            var wrap = UiKit.Node("Line", parent);
            UiKit.VStack(wrap, 0);
            var row = UiKit.Node("Row", wrap);
            UiKit.HStack(row, 12, new RectOffset(0, 0, 12, 12), TextAnchor.MiddleLeft);     // 줄 간격 70 → 86 (디자이너 11/14 S03, T-057)
            UiKit.Size(UiKit.Text(row, n, TextRole.Code, UiKit.PaperMuted), prefW: 26, minW: 26);
            UiKit.Size(UiKit.Text(row, what, TextRole.Body, UiKit.PaperInk), prefW: 0, flexW: 1);
            Tag(row, stamp, tone, 12, 7);
            var pts = UiKit.Text(row, Signed(points), TextRole.Number, points >= 0 ? UiKit.Pass : UiKit.Fail, TextAnchor.MiddleRight);
            UiKit.Size(pts, prefW: 62, minW: 62);
            UiKit.DottedLine(wrap, UiKit.Rule, 4);
        }

        // 5일차 납품 뒤 사고: 취소된 줄 바로 아래에 붙인 일보 오림 (아침 일보와 같은 신문 종이, 제목만, −0.6° 기울임)
        static void LedgerClip(Component parent, string title)
        {
            var b = Block(parent, 42, 4, 4, 10);
            var clip = UiKit.Plate("Clip", b, NewsPaper, 3, 2);      // 그림자 4 → 2 (그림자 절반 — T-057)
            UiKit.HStack(clip, 12, new RectOffset(17, 17, 10, 10), TextAnchor.MiddleLeft);
            clip.rectTransform.localRotation = Quaternion.Euler(0, 0, 0.6f);
            UiKit.Text(clip, "검수일보", TextRole.Label, UiKit.PaperInk);     // 오림의 작은 제호 — Title(64)은 한 줄 오림에 들지 않아 꼬리표 크기로 둔다 (보고서 "브레인이 정할 것")
            Tag(clip, "납품 뒤 사고", UiKit.Fail, 8, 4);
            var t = UiKit.Text(clip, title, TextRole.Label, UiKit.PaperInk);
            UiKit.Size(t, prefW: 0, flexW: 1);
        }

        // 수입·지출 한 줄 (시안 .money): kind 0 보통(아래 점선) · 1 합계(위 굵은 선, 아래 두 줄) · 2 선 없음(합계 바로 앞 줄 · 보유 수수료)
        static void MoneyRow(Component parent, string key, string value, Color color, int kind)
        {
            var wrap = UiKit.Node(key, parent);
            UiKit.VStack(wrap, 0, new RectOffset(0, 0, kind == 1 ? 4 : 0, 0));     // 합계 위 굵은 선을 앞 줄과 조금 띄운다 (10/30 사용자 확정값)
            if (kind == 1) UiKit.Line(wrap, UiKit.PaperInk, 4);
            var row = UiKit.Node("Row", wrap);
            UiKit.HStack(row, 16, new RectOffset(0, 0, 5, 5), TextAnchor.LowerLeft);
            UiKit.Text(row, key, kind == 1 ? TextRole.BodyStrong : TextRole.Body, kind == 1 ? UiKit.PaperInk : UiKit.PaperMuted);
            UiKit.Spacer(row);
            UiKit.Text(row, value, kind == 1 ? TextRole.NumberLarge : TextRole.Number, color, TextAnchor.LowerRight);     // 시안 .money dd · .sum dd
            if (kind == 0) UiKit.DottedLine(wrap, UiKit.Rule, 4);
            if (kind != 1) return;
            var dbl = UiKit.Node("Double", wrap);
            UiKit.VStack(dbl, 2);
            UiKit.Line(dbl, UiKit.PaperInk, 3);
            UiKit.Line(dbl, UiKit.PaperInk, 3);
        }

        // ---------- 상자 틀 (시안 .box · .plaque · .paper · .scroll · .foot) ----------

        // 독립 화면: 장부 파일 760×1020, 뒤는 Day2D 가 어둡게 그린 방
        Doc NewDay(string name, string plaque) => NewDoc(name, Layer.Day, plaque, UiKit.Ledger.W, UiKit.Ledger.DayH, false, false);

        // 지금 짓는 문서가 옛 갈색 보드인가 (P01 구매요청서를 짓는 동안만 — 칸 띠 · 칸 바탕이 보드 모양을 따른다)
        static bool board;

        // 문서 안 종이색 칸의 바탕 (장부 파일 종이 #f7f6f1, 보드는 옛 종이색)
        internal static Color DocFill => board ? UiKit.Paper : UiKit.Ledger.Paper;

        // 문서 상자 하나. width × maxH (1080p 기준), fit 이면 높이를 내용에 맞춘다(maxH 까지). dim 이면 뒤의 방을 어둡게 덮는다 (펼침 창, Screens 5장).
        // 재질은 장부 파일(안 8, T-059). isBoard 면 옛 갈색 보드 (P01 구매요청서만)
        internal Doc NewDoc(string name, Layer layer, string plaque, float width, float maxH, bool fit, bool dim, bool isBoard = false)
        {
            // 화면 전체를 막는 판 (뒤의 방 누르기 판으로 넘어가지 않게)
            var block = UiKit.Box(name, Slot(layer), dim ? UiKit.Dim : new Color(0, 0, 0, 0), raycast: true);
            Cover(block.rectTransform);
            var d = new Doc { Root = block.gameObject, Group = block.gameObject.AddComponent<CanvasGroup>(), MaxH = maxH, Fit = fit, BaseMaxH = maxH, BaseFit = fit, Board = isBoard };
            // 하루 화면(S02~S06)만 디자이너 11/14 확정 그림의 간격 · 그림자 (T-057): 상자 그림자 12 → 6, 칸 사이 12 → 16, 아래 줄 선 위아래 10 → 16, 넘김 막대는 상자 밖.
            // 펼침 창(P01~P05)은 일시정지 그림(pause.png)이 상자 12 · 칸 띠 56 그대로라 지금 값 — 장부 파일은 모두 안 8 값 하나 (그림자 12 · 칸 사이 16)
            var day = layer == Layer.Day;
            var gap = isBoard ? (day ? 16 : 12) : UiKit.Ledger.Gap;

            var box = isBoard ? BoardFrame(d, block, plaque, width, maxH, day) : LedgerFrame(d, block, plaque, width, maxH);
            var paper = d.Paper.GetComponent<Image>();
            const int inner = 24;       // 머리 · 칸 · 아래 줄의 옆 여백 (Block 기본값) — 장부 파일은 종이 쪽 여백에서 그만큼 뺀다
            var side = isBoard ? 4 : 4 + UiKit.Ledger.PadSide - inner;
            d.PaperStack = UiKit.VStack(paper, isBoard ? 14 : gap,
                isBoard ? new RectOffset(4, 4, 24, 26) : new RectOffset(side, side, 4 + UiKit.Ledger.PadTop, 4 + UiKit.Ledger.PadBottom));

            d.Head = UiKit.Node("Head", paper);
            UiKit.VStack(d.Head, 6, new RectOffset(inner, inner, 0, 0));

            // 넘김 칸: 자리(Area — 레이아웃 · 넘기기) 안에 가리는 창(Scroll — RectMask2D). 하루 화면의 막대는 가리는 창 밖(상자 바깥 오른쪽)에 두므로 한 겹 감싼다
            var area = UiKit.Node("Scroll Area", paper);
            d.View = UiKit.Size(area, minH: 0);
            d.View.flexibleHeight = 1;
            var view = UiKit.Box("Scroll", area, new Color(0, 0, 0, 0), raycast: true);
            UiKit.Stretch(view.rectTransform);
            view.gameObject.AddComponent<RectMask2D>();
            d.Content = UiKit.Node("Content", view);
            d.Content.anchorMin = new Vector2(0, 1);
            d.Content.anchorMax = Vector2.one;
            d.Content.pivot = new Vector2(0.5f, 1);
            d.Content.anchoredPosition = Vector2.zero;
            d.Content.sizeDelta = Vector2.zero;
            UiKit.VStack(d.Content, gap, isBoard ? new RectOffset(0, 0, 2, 6) : new RectOffset(0, 0, 4, 4));
            UiKit.FitHeight(d.Content);
            d.Scroll = area.gameObject.AddComponent<ScrollRect>();
            d.Scroll.content = d.Content;
            d.Scroll.viewport = view.rectTransform;
            d.Scroll.horizontal = false;
            d.Scroll.movementType = ScrollRect.MovementType.Clamped;
            d.Scroll.scrollSensitivity = ScrollStep;
            d.Scroll.verticalScrollbar = day ? OuterScrollBar(area, isBoard ? 30 : UiKit.Ledger.PaperSide + side) : ScrollBar(view);
            d.Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            d.Foot = UiKit.Node("Foot", paper);
            UiKit.VStack(d.Foot, isBoard ? (day ? 16 : 10) : gap, new RectOffset(inner, inner, 0, 0));
            UiKit.Line(d.Foot, UiKit.PaperInk, 4);

            // 제목이 맨 위 (탭 · 제목 패가 종이를 덮는다)
            d.Box.Find("Title").SetAsLastSibling();
            return d;
        }

        // 옛 갈색 보드 (P01 구매요청서만): 갈색 판, 6px 바깥선, 안쪽 6px 테두리, 네 귀퉁이 금색 못 12×12, 12px 딱딱한 그림자 (하루 화면 6),
        // 위 가운데 제목 패. 종이는 상자 안쪽 여백 위 54 · 옆과 아래 20 (바깥선 6 포함 60 · 26)
        RectTransform BoardFrame(Doc d, Image block, string plaque, float width, float maxH, bool day)
        {
            var box = UiKit.Plate("Box", block, BoxBrown, 6, day ? 6 : 12);
            d.Box = box.rectTransform;
            UiKit.Anchor(d.Box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, maxH));
            Fill(UiKit.Ring("Edge", box, BoxEdge, 6).rectTransform, 6);
            foreach (var c in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var nail = UiKit.Box("Nail", box, Gold);
                UiKit.Anchor(nail.rectTransform, c, c, new Vector2(c.x > 0 ? -20 : 20, c.y > 0 ? -20 : 20), new Vector2(12, 12));
            }
            var paper = UiKit.Plate("Paper", box, UiKit.Paper, 4, 0);
            var prt = d.Paper = UiKit.Stretch(paper.rectTransform);
            prt.offsetMin = new Vector2(26, 26);
            prt.offsetMax = new Vector2(-26, -60);
            d.Chrome = 86;

            // 제목 패: 상자 위 가운데, 위 끝에 걸침 (밝은 나무색, 위·아래 안쪽 4px 줄, 아래 그림자 3 — 디자이너 11/14 "버튼 입체감" 절반, T-057)
            var plate = UiKit.Plate("Title", box, PlaqueWood, 5, 0);
            UiKit.HardShadow(plate, 0, 3);
            UiKit.Anchor(plate.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 24), Vector2.zero);
            // 상하 가운데는 글자 역할이 맞춘다 (UiKit) — 위아래 여백을 같게 둔다
            UiKit.HStack(plate, 0, new RectOffset(49, 49, 15, 15), TextAnchor.MiddleCenter);
            UiKit.FitBoth(plate);
            EdgeLine(plate, PlaqueHi, 4, true, 5);
            EdgeLine(plate, BoxEdge, 4, false, 5);
            UiKit.Text(plate, plaque, TextRole.Heading, UiKit.Ink, TextAnchor.MiddleCenter);
            return d.Box;
        }

        // 장부 파일 (안 8, T-059 — 값은 UiKit.Ledger): 상자 = 탭을 포함한 문서 전체 (위 끝 = 탭 위 끝).
        // 뒤에서부터 그림자(파일 · 탭 · 곡선) → 노란 파일(테 4, 안쪽 왼쪽 빛 · 아래 그늘 8) → 종이(테 4) → 누름쇠 둘 → 탭 · 곡선(파일 위 테를 덮는다)
        RectTransform LedgerFrame(Doc d, Image block, string plaque, float width, float maxH)
        {
            var box = d.Box = UiKit.Node("Box", block);
            UiKit.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, maxH));
            d.Chrome = UiKit.Ledger.PaperTop + UiKit.Ledger.PaperBottom;
            const float line = UiKit.Ledger.Line, fileTop = UiKit.Ledger.FileTop, shadow = UiKit.Ledger.Shadow;

            // 탭 글자 폭으로 탭 폭을 정한다 (제목은 바뀌지 않는다). 탭 = 테 4 + 왼쪽 34 + 글자 + 오른쪽 26 (오른쪽 테 없음 — 곡선이 잇는다)
            var probe = UiKit.Text(box, plaque, TextRole.Heading, UiKit.Ink);
            var tabW = Mathf.Ceil(line + UiKit.Ledger.TabPadLeft + probe.preferredWidth + UiKit.Ledger.TabPadRight);
            DestroyImmediate(probe.gameObject);
            var curveX = tabW - UiKit.Ledger.CurveOverlap;

            // 딱딱한 그림자 12 (문서 모양 그대로 — 파일 · 탭 · 곡선. 겹치는 자리는 파일이 덮는다)
            var fileShadow = UiKit.Box("Shadow", box, UiKit.Ledger.ShadowColor).rectTransform;
            UiKit.Stretch(fileShadow);
            fileShadow.offsetMin = new Vector2(shadow, -shadow);
            fileShadow.offsetMax = new Vector2(shadow, -fileTop - shadow);
            TopLeft(UiKit.Box("Shadow Tab", box, UiKit.Ledger.ShadowColor).rectTransform, shadow, shadow, tabW, UiKit.Ledger.TabH);
            var curveShadow = UiKit.Box("Shadow Curve", box, UiKit.Ledger.ShadowColor);
            curveShadow.sprite = UiKit.Ledger.Curve;
            TopLeft(curveShadow.rectTransform, curveX + shadow, shadow, UiKit.Ledger.CurveW, UiKit.Ledger.TabH);

            // 파일: 노랑 · 테 4, 안쪽 왼쪽 8 빛 · 아래 8 그늘 (시안 inset box-shadow — 아래 그늘이 위)
            var file = UiKit.Plate("File", box, UiKit.Ledger.File, line, 0);
            var frt = UiKit.Stretch(file.rectTransform);
            frt.offsetMax = new Vector2(0, -fileTop);
            var hi = UiKit.Box("Light", file, UiKit.Ledger.FileHi).rectTransform;
            hi.anchorMin = Vector2.zero;
            hi.anchorMax = new Vector2(0, 1);
            hi.offsetMin = new Vector2(line, line);
            hi.offsetMax = new Vector2(line + UiKit.Ledger.FileInset, -line);
            var shade = UiKit.Box("Shade", file, UiKit.Ledger.FileShade).rectTransform;
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(1, 0);
            shade.offsetMin = new Vector2(line, line);
            shade.offsetMax = new Vector2(-line, line + UiKit.Ledger.FileInset);

            // 종이: 파일 안 위 78 · 옆 18 · 아래 18, 테 4
            var paper = UiKit.Plate("Paper", box, UiKit.Ledger.Paper, line, 0);
            var prt = d.Paper = UiKit.Stretch(paper.rectTransform);
            prt.offsetMin = new Vector2(UiKit.Ledger.PaperSide, UiKit.Ledger.PaperBottom);
            prt.offsetMax = new Vector2(-UiKit.Ledger.PaperSide, -UiKit.Ledger.PaperTop);

            // 누름쇠 둘: 가운데 264 폭, 문서 위 102 (구멍은 가운데 쪽)
            var pinX = (width - UiKit.Ledger.PinW * 2 - UiKit.Ledger.PinGap) / 2;
            var pins = UiKit.Node("Pins", box);
            UiKit.Stretch(pins);
            foreach (var right in new[] { false, true })
            {
                var pin = UiKit.Box(right ? "Pin R" : "Pin L", pins, Color.white);
                pin.sprite = right ? UiKit.Ledger.PinRight : UiKit.Ledger.PinLeft;
                TopLeft(pin.rectTransform, pinX + (right ? UiKit.Ledger.PinW + UiKit.Ledger.PinGap : 0), UiKit.Ledger.PinTop, UiKit.Ledger.PinW, UiKit.Ledger.PinH);
            }

            // 탭: 문서 왼쪽 위, 높이 76 (파일 위 테를 8 덮는다). 테는 위 · 왼쪽만 4, 안쪽 왼쪽 8 빛. 제목은 Heading — 여백 위 14 · 왼쪽 34
            var title = UiKit.Node("Title", box);
            UiKit.Stretch(title);
            var tab = UiKit.Box("Tab", title, UiKit.Ledger.File).rectTransform;
            TopLeft(tab, 0, 0, tabW, UiKit.Ledger.TabH);
            TopLeft(UiKit.Box("Light", tab, UiKit.Ledger.FileHi).rectTransform, line, line, UiKit.Ledger.FileInset, UiKit.Ledger.TabH - line);
            TopLeft(UiKit.Box("Edge Top", tab, UiKit.Edge).rectTransform, 0, 0, tabW, line);
            TopLeft(UiKit.Box("Edge Left", tab, UiKit.Edge).rectTransform, 0, 0, line, UiKit.Ledger.TabH);
            var text = UiKit.Text(tab, plaque, TextRole.Heading, UiKit.Ink);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            TopLeft(text.rectTransform, line + UiKit.Ledger.TabPadLeft, line + UiKit.Ledger.TabPadTop, tabW, UiKit.LineHeight(TextRole.Heading));
            // 곡선 조각: 탭 오른쪽 끝에서 4 안으로 겹쳐 파일 윗변으로 내려간다
            var curve = UiKit.Box("Curve", title, Color.white);
            curve.sprite = UiKit.Ledger.Curve;
            TopLeft(curve.rectTransform, curveX, 0, UiKit.Ledger.CurveW, UiKit.Ledger.TabH);
            return box;
        }

        // 부모의 왼쪽 위에서 (x, y) 아래로, w × h
        static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            UiKit.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        // 문서 번호 줄이 있는 문서 (P03 · P04): 종이 위 여백 24 — 번호 줄이 누름쇠 높이에 온다 (시안 .meta-line)
        static void UseMetaLine(Doc d)
        {
            if (d.Board) return;
            d.PaperStack.padding.top = 4 + UiKit.Ledger.PadTopMeta;
        }

        // 갈색 스크롤 막대 (시안 scrollbar-color: --box-edge 손잡이, --rule 55% 바탕). 넘길 것이 없으면 숨는다
        static Scrollbar ScrollBar(Image view)
        {
            var track = UiKit.Box("Scrollbar", view, ScrollTrack, raycast: true);
            var rt = track.rectTransform;
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(1, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(14, 0);
            var area = UiKit.Stretch(UiKit.Node("Area", track));
            var handle = UiKit.Box("Handle", area, BoxEdge, raycast: true);
            UiKit.Stretch(handle.rectTransform);
            var sb = track.gameObject.AddComponent<Scrollbar>();
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            sb.direction = Scrollbar.Direction.BottomToTop;
            var nav = sb.navigation;
            nav.mode = Navigation.Mode.None;
            sb.navigation = nav;
            return sb;
        }

        // 하루 화면의 넘김 막대 (디자이너 11/14 S03 "스크롤 막대 창 밖"): 상자 바깥선에서 16 띄운 폭 20 — 반투명 흰 홈 · 테두리 3,
        // 손잡이는 제목 패 나무색(위 3px 밝은 줄 · 테두리 3). 세로 범위는 넘김 칸과 같다. 넘길 것이 없으면 숨는다.
        // 모양은 스크롤 표시 시안(T-060)을 고르면 다시 바꾼다 (11/17 사용자). area 의 오른쪽 끝 = 상자 바깥선 − 30 (종이 26 + 종이 안 여백 4)
        static Scrollbar OuterScrollBar(RectTransform area, float fromBox)
        {
            float boxGap = fromBox + 16, w = 20;
            var track = UiKit.Box("Scrollbar", area, new Color(1, 1, 1, 0.05f), raycast: true);     // 홈은 흰색 5% (디자이너 그림 #464b53 — 겹쳐 보기 1회차, 전 15%)
            track.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = track.rectTransform;
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(boxGap, 0);
            rt.sizeDelta = new Vector2(w, 0);
            UiKit.Stretch(UiKit.Ring("Edge", track, UiKit.Edge, 3).rectTransform);
            var area2 = UiKit.Stretch(UiKit.Node("Area", track));
            var handle = UiKit.Plate("Handle", area2, PlaqueWood, 3, 0, raycast: true);
            UiKit.Stretch(handle.rectTransform);
            EdgeLine(handle, PlaqueHi, 3, true, 3);
            var sb = track.gameObject.AddComponent<Scrollbar>();
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            sb.direction = Scrollbar.Direction.BottomToTop;
            var nav = sb.navigation;
            nav.mode = Navigation.Mode.None;
            sb.navigation = nav;
            return sb;
        }

        // 머리의 큰 일차 글자 역할: Hero(120) → Title(64) — 디자이너 11/14 S02 · S03 그림 (T-057)
        const TextRole HeadRole = TextRole.Title;

        // 머리 (시안 .head): 큰 일차 글자 | 오른쪽에 작은 이름 · 아래 줄 (metaRole: 문서 번호는 Code, 오늘 할 일 수는 Caption)
        Text HeadTitle(Doc d, string kicker, TextRole metaRole, out Text meta)
        {
            var row = UiKit.Node("Row", d.Head);
            UiKit.HStack(row, 16, null, TextAnchor.LowerLeft);
            var big = UiKit.Text(row, "", HeadRole, UiKit.PaperInk);
            UiKit.Spacer(row);
            // 두 줄을 큰 일차 글자 모양의 위·아래 끝에 맞춘다 (10/30 사용자 확정). 오른쪽 칸을 큰 글자 줄 높이로 두고 위 줄은 위에, 아래 줄은 아래에 붙인 뒤,
            // 줄 칸 끝에서 글자 모양 끝까지의 거리 차이(UiKit.InkInset)만큼 띄운다 — 글꼴이 바뀌어도 숫자를 다시 맞추지 않는다
            var m = UiKit.Node("Meta", row);
            var top = Mathf.Max(0, Mathf.RoundToInt(UiKit.InkInset(HeadRole) - UiKit.InkInset(TextRole.CaptionStrong)));
            var bottom = Mathf.Max(0, Mathf.RoundToInt(UiKit.InkInset(HeadRole) - UiKit.InkInset(metaRole)));
            UiKit.VStack(m, 0, new RectOffset(0, 0, top, bottom), TextAnchor.UpperRight).childForceExpandWidth = false;
            // 아래 Gap 이 늘어나는 칸이라도 머리 줄은 늘어나지 않는다 — 종이의 남는 높이는 가운데 넘김 칸이 갖는다
            UiKit.Size(m, minH: UiKit.LineHeight(HeadRole)).flexibleHeight = 0;
            UiKit.Text(m, kicker, TextRole.CaptionStrong, UiKit.PaperMuted, TextAnchor.UpperRight);
            UiKit.Size(UiKit.Node("Gap", m)).flexibleHeight = 1;
            meta = UiKit.Text(m, "", metaRole, UiKit.PaperMuted, TextAnchor.UpperRight);
            return big;
        }

        // 칸 띠 (시안 .secbar): 왼쪽 이름(칸 띠 역할) · 오른쪽 작은 글자. 두 글자의 상하 가운데는 글자 역할이 맞춘다.
        // 장부 파일(안 8): 미색 띠, 위 4 · 아래 2 먹, 여백 위 12 · 아래 10 · 옆 14, 먹 글자 — 종이 안 글 격자(칸과 같은 옆 여백 24)에 맞춘다.
        // 띠를 숨기거나 꾸밀 때는 small 의 부모(띠)가 아니라 그 위 Section 을 다룬다 (BarOf)
        internal static Text Secbar(Component parent, string title, out Text small)
        {
            if (board) return BoardSecbar(parent, title, out small);
            var wrap = UiKit.Node("Section", parent);
            UiKit.VStack(wrap, 0, new RectOffset(24, 24, 0, 0));
            var bar = UiKit.Box("Band", wrap, UiKit.Ledger.Band);
            UiKit.HStack(bar, 12, new RectOffset(UiKit.Ledger.BarPadSide, UiKit.Ledger.BarPadSide,
                UiKit.Ledger.BarTop + UiKit.Ledger.BarPadTop, UiKit.Ledger.BarBottom + UiKit.Ledger.BarPadBottom), TextAnchor.MiddleLeft);
            EdgeLine(bar, UiKit.Edge, UiKit.Ledger.BarTop, true, 0);
            EdgeLine(bar, UiKit.Edge, UiKit.Ledger.BarBottom, false, 0);
            var t = UiKit.Text(bar, title, TextRole.Label, UiKit.PaperInk, TextAnchor.MiddleLeft);
            UiKit.Spacer(bar);
            small = UiKit.Text(bar, "", TextRole.Caption, UiKit.PaperMuted, TextAnchor.MiddleRight);
            return t;
        }

        // 칸 띠 한 줄 전체 (숨길 때)
        internal static GameObject BarOf(Text small) => small.transform.parent.parent.gameObject;

        // 옛 갈색 칸 띠 (P01 구매요청서): 종이 폭 전체, 위아래 4px 검은 선, 종이색 글자
        static Text BoardSecbar(Component parent, string title, out Text small)
        {
            var bar = UiKit.Box("Section", parent, BoxEdge);
            UiKit.HStack(bar, 12, new RectOffset(24, 24, secPad, secPad), TextAnchor.MiddleLeft);
            EdgeLine(bar, UiKit.Edge, 4, true, 0);
            EdgeLine(bar, UiKit.Edge, 4, false, 0);
            var t = UiKit.Text(bar, title, TextRole.Label, UiKit.Paper, TextAnchor.MiddleLeft);
            UiKit.Spacer(bar);
            small = UiKit.Text(bar, "", TextRole.Caption, SecSmall, TextAnchor.MiddleRight);
            return t;
        }

        // 칸 띠 사이의 내용 (종이 안쪽 여백 24px, 시안 .scroll padding)
        internal static RectTransform Block(Component parent, int left = 24, int right = 24, int top = 0, int bottom = 0, float spacing = 0)
        {
            var b = UiKit.Node("Block", parent);
            UiKit.VStack(b, spacing, new RectOffset(left, right, top, bottom));
            return b;
        }

        // 칸 (시안 .cells): 4px 테두리, 칸 사이 점선, cols 칸씩 줄을 짓는다 (기본 두 칸씩 두 줄, .three 는 한 줄 세 칸).
        // 칸 이름은 Caption, 값은 보통 줄 값(BodyStrong) · record 근무 기록과 delta 바뀐 값(P03·P04 변화)은 칸 안의 큰 값(NumberLarge). 값 글자를 돌려준다
        // (숫자 칸 하나만 숫자로 바꿀 때는 UiKit.Apply(값, TextRole.Number))
        internal static Text[] Cells(Component parent, string[] keys, bool record, int cols = 2, bool delta = false)
        {
            var box = UiKit.Plate("Cells", parent, DocFill, 4, 0);
            UiKit.VStack(box, 0, new RectOffset(4, 4, 4, 4));
            var values = new Text[keys.Length];
            for (var r = 0; r * cols < keys.Length; r++)
            {
                if (r > 0) UiKit.DottedLine(box, UiKit.Rule, 4);
                var row = UiKit.Node("Row", box);
                UiKit.HStack(row, 0, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
                for (var c = 0; c < cols && r * cols + c < keys.Length; c++)
                {
                    var i = r * cols + c;
                    if (c > 0) UiKit.DottedLineV(row, UiKit.Rule, 4);
                    var cell = UiKit.Node(keys[i], row);
                    // 근무 기록(S05 · S06)은 칸을 높이고 값을 오른쪽에 (디자이너 11/14 확정 그림, T-057)
                    // 장부 파일(안 8)은 모든 칸 여백 위 14 · 옆 16 · 아래 15, 줄 사이 6 (시안 .doc.p8 .cells > div)
                    if (board) UiKit.VStack(cell, record ? 6 : 2, record ? new RectOffset(14, 18, 14, 15) : new RectOffset(14, 14, 9, 10));
                    else UiKit.VStack(cell, 6, new RectOffset(16, 16, 14, 15));
                    UiKit.Size(cell, prefW: 0, flexW: 1);
                    UiKit.Text(cell, keys[i], TextRole.Caption, UiKit.PaperMuted);
                    values[i] = UiKit.Text(cell, "", record || delta ? TextRole.NumberLarge : TextRole.BodyStrong, UiKit.PaperInk,
                        record ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
                    if (delta) values[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
            return values;
        }

        // 판정 도장 꼴의 꼬리표 (시안 .tag): 4px 테두리와 글자가 같은 색, 꼬리표 역할. 위아래 여백은 같게 (상하 가운데는 글자 역할이 맞춘다)
        internal static void Tag(Component parent, string text, Color color, int padX, int padY)
        {
            var ring = UiKit.Ring("Tag", parent, color, 4);
            UiKit.HStack(ring, 0, new RectOffset(padX + 4, padX + 4, padY + 4, padY + 4), TextAnchor.MiddleCenter);
            UiKit.Text(ring, text, TextRole.Label, color, TextAnchor.MiddleCenter);
        }

        // 아래 버튼 (시안 .sheet-btn: 높이 84, 5px 테두리, 7px 그림자, 보통 버튼 글자)
        internal static Text FootButton(Component parent, Action onClick, out Button button)
        {
            button = UiKit.Button(parent, "", TextRole.BodyStrong, UiKit.Panel, UiKit.PanelInk, 84, out var text);
            var img = (Image)button.targetGraphic;
            img.pixelsPerUnitMultiplier = 2f / 5;
            img.GetComponent<Shadow>().effectDistance = new Vector2(0, -4);     // 디자이너 11/14 "버튼 입체감" 7 → 4 (T-057)
            button.onClick.AddListener(() => onClick());
            return text;
        }

        // 판의 위·아래 끝에 붙는 선 (레이아웃 밖). inset: 판 테두리 안쪽으로 들인 만큼
        internal static Image EdgeLine(Component parent, Color color, float thickness, bool top, float inset)
        {
            var line = UiKit.Box("Edge", parent, color);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = line.rectTransform;
            rt.anchorMin = new Vector2(0, top ? 1 : 0);
            rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 1 : 0);
            rt.anchoredPosition = new Vector2(0, top ? -inset : inset);
            rt.sizeDelta = new Vector2(-2 * inset, thickness);
            return line;
        }

        static RectTransform Fill(RectTransform rt, float px)
        {
            UiKit.Stretch(rt);
            rt.offsetMin = new Vector2(px, px);
            rt.offsetMax = new Vector2(-px, -px);
            return rt;
        }

        // 독립 화면을 띄운다 (한 번에 하나)
        void OpenDay(Doc d, bool animate, bool top)
        {
            if (current != null && current != d) current.Root.SetActive(false);
            current = d;
            OpenDoc(d, animate, top);
        }

        // 문서를 띄운다. animate: 상자가 위에서 살짝 내려오며 나타난다 (0.28초 4계단). top: 넘겨 읽기를 맨 위로
        internal void OpenDoc(Doc d, bool animate, bool top)
        {
            ReleaseTouch();
            d.Root.SetActive(true);
            PlaceDoc(d);
            FitDoc(d);
            if (d.Raise && Practice) d.Y = RefH / 2 - Mathf.Max(PracticeCenter, PracticeTop - (d.Board ? 0 : PlaqueRise) + d.Box.sizeDelta.y / 2);
            if (top)
            {
                d.Scroll.StopMovement();
                d.Scroll.verticalNormalizedPosition = 1;
            }
            if (d.Routine != null) StopCoroutine(d.Routine);
            d.Box.anchoredPosition = new Vector2(d.X, d.Y);
            d.Group.alpha = 1;
            if (!animate) return;
            Sfx.Play("ui.paper");      // 펼침 창이 열림 · 서류가 내려옴
            d.Routine = StartCoroutine(UiKit.Tween(0.28f, t =>
            {
                var k = UiKit.Steps(t, 4);
                d.Box.anchoredPosition = new Vector2(d.X, d.Y + 24 * (1 - k));
                d.Group.alpha = Mathf.Lerp(0.3f, 1, k);
            }));
        }

        // 0일차면 올리는 문서(Raise)를 대화창 위 자리 · 내용 높이로, 아니면 만든 때의 자리 · 높이로
        void PlaceDoc(Doc d)
        {
            var up = d.Raise && Practice;
            d.Y = 0;
            d.MaxH = up ? PracticeMaxH + (d.Board ? 0 : PlaqueRise) : d.BaseMaxH;
            d.Fit = up || d.BaseFit;
            if (d.Fit) return;
            d.View.preferredHeight = -1;
            d.Box.sizeDelta = new Vector2(d.Box.sizeDelta.x, d.MaxH);
        }

        // 내용이 바뀐 뒤 레이아웃을 다시 잡는다. Fit 문서는 상자 높이를 내용에 맞춘다 (종이 위 60 · 아래 26 여백 포함, MaxH 까지).
        // 상자(Box)에는 레이아웃을 정하는 요소가 없어 다시 잡기가 그 아래로 내려가지 않는다 — 종이(Paper)부터 잡아야 가운데 칸 폭이 정해지고, 그다음 내용 높이를 잰다
        internal void FitDoc(Doc d)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(d.Paper);
            LayoutRebuilder.ForceRebuildLayoutImmediate(d.Content);
            if (!d.Fit) return;
            d.View.preferredHeight = LayoutUtility.GetPreferredHeight(d.Content);
            LayoutRebuilder.ForceRebuildLayoutImmediate(d.Paper);
            var h = LayoutUtility.GetPreferredHeight(d.Paper) + d.Chrome;
            // 넘치면 가운데 칸은 남는 높이만 가져가 넘겨 읽는다 (머리·아래 버튼은 줄지 않게)
            if (h > d.MaxH) { d.View.preferredHeight = -1; h = d.MaxH; }
            d.Box.sizeDelta = new Vector2(d.Box.sizeDelta.x, Mathf.Ceil(h));     // 내리면 가운데 칸이 모자라 스크롤 막대가 뜬다
            LayoutRebuilder.ForceRebuildLayoutImmediate(d.Paper);
        }

        // 다시 채우는 칸의 아이를 지운다 (Destroy 는 프레임 끝이라 먼저 꺼서 레이아웃에서 뺀다)
        internal static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        // 경고 ●○○ (시안 .dots: 찬 칸 빨강, 빈 칸은 글자색 45%) + 오늘 받은 수
        internal static string Dots(int n, Color ink, int plus = 0)
        {
            n = Mathf.Clamp(n, 0, 3);
            var s = $"<color={UiKit.HexOf(UiKit.Fail)}>{new string('●', n)}</color><color=#{ColorUtility.ToHtmlStringRGBA(new Color(ink.r, ink.g, ink.b, 0.45f))}>{new string('○', 3 - n)}</color>";
            if (plus > 0) s += UiKit.Sized($"<color={UiKit.HexOf(UiKit.Fail)}> +{plus}</color>", TextRole.Caption);
            return s;
        }

        static string Signed(int n) => (n > 0 ? "+" : n < 0 ? Minus : "") + Mathf.Abs(n);
    }
}
