using System;
using System.Collections;
using System.Collections.Generic;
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
        public event Action<int> PagePicked, PageFlicked;   // P01 묶음: 누른 색인 탭 · 튕긴 쪽 (+1 다음 장)
        public event Action PageTaken;                      // P01 묶음: 이 요청서 맡기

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

        // 실험실 꼬리표 (시안 .lab-plate): 실험실 색 · 윗줄 밝은 색 · 3px 테두리, 꼬리표 역할. 잠기면 회색 + 자물쇠 (사무실 잠긴 문패와 같은 색)
        sealed class LabTag
        {
            public Image Plate, Hi;
            public GameObject Lock;
            public Text Name;
        }

        // P01 묶음의 색인 탭 한 장 (시안 .tab): 실험실 꼬리표 · 품목 · 약 n원 · 최저 n% (GameDesign 3.12 서류 단서), 긴급 장은 오른쪽 위에 긴급 도장
        sealed class IndexTab
        {
            public HorizontalLayoutGroup Row;
            public LayoutElement Size;
            public Image Plate, Seam;
            public VerticalLayoutGroup Inner;
            public LabTag Lab;
            public Text Item, Approx, Fee, LowWord, Low;
            public GameObject Urgent;
        }

        // P01 묶음 (GameDesign 3.11, 시안 Prototypes/screens/P01_request-pick.html 2판 D 색인 탭 — 보고 Docs/Reviews/2026-11-03_S2_Design_RequestPick.md 2·10장)
        const float TabShift = -130;        // 고르는 동안 문서+탭 덩어리를 왼쪽으로 (오른쪽 위 일차·일시정지와 겹치지 않게)
        const float FaxWidth = 792, TabTop = 106, TabW = 254, TabGap = 12;
        const int TabOverlap = 14;
        static readonly Color FaxBand = UiKit.Hex(0xe6e4dc), FaxTab = UiKit.Hex(0xd9dcdb), FaxLockedTab = UiKit.Hex(0xc1c6c7);
        static readonly Color FaxRule = UiKit.Hex(0x454b57);
        static readonly Color LockedTag = UiKit.Hex(0x3a4250), LockedTagHi = UiKit.Hex(0x4b5567);
        static readonly Color LockedCell = UiKit.Hex(0x272c36);
        static readonly string TakeKey = UiKit.HexOf(UiKit.Mix(UiKit.AccentInk, 0.55f, UiKit.Accent));
        static readonly float[] ShakeX = { 0, -16, 14, -9, 5, 0 };     // 잠긴 장의 맡기를 누르면 문서가 흔들린다 (시안 nudge — 0.36초 9계단)

        Doc request, verdict, result;
        Text reqNo, reqCount, reqPageNo, reqAgency, reqItem, reqQty, reqBudget, reqCriterion, reqFee, reqNoteGear, reqTakeText, reqLowest, reqFew;
        Image[] reqDots, reqDotRings;
        LabTag reqLab;
        Image reqLabCell;
        GameObject reqPager, reqNote, reqPickRow, reqCloseOnly, reqTakeLock, reqTakeStripes, reqTakeLockedEdge, reqUrgent, reqBids;
        Button reqTake;
        RectTransform reqTabs, reqBackSheets;
        IndexTab[] reqTabItems;
        int reqShownPage;
        CanvasGroup reqPaper;
        Coroutine reqFlash, reqShake;

        VerdictHead verHead, resHead;
        Text verScore, verFee, verWarn, verPolicyLabel, verPolicyText, verNext, verNote;
        ReasonRow[] verLines;

        Text resScore, resFee, resOk, resNote, resTotalNote;
        RectTransform resOkButton;

        // 0일차 결과 줄의 가리킴 자리: 요청서 결과(P04)의 아래 버튼 ("하루 정산으로" — 11/05 사용자)
        public RectTransform ResultButton => resOkButton;
        Total resTotal;

        // 0일차: 쌓이지 않는 값은 흐리게, 칸 띠 오른쪽에 그 말 (시안 4판 .cells.is-practice, GameDesign 3.10)
        const string PracticeNote = "연수라 쌓이지 않아요", PracticeTotalNote = "1일차부터 쌓여요";

        public bool RequestOpen => request.Root.activeSelf;
        public bool VerdictOpen => verdict.Root.activeSelf;
        public bool ResultOpen => result.Root.activeSelf;

        void BuildSheets()
        {
            BuildRequest();
            board = false;
            BuildVerdict();
            BuildResult();
        }

        // ---------- P01 구매요청서 ----------
        // 팩스마다 요청서 3장 묶음이 오고 한 장을 맡는다 (GameDesign 3.11). 고르는 동안은 문서 오른쪽에 장마다 색인 탭이 붙고(시안 2판 D), 맡으면 그 한 장만 남는다(taken).
        // 장을 바꿀 때 문서는 움직이지 않고 종이만 두 계단 깜빡인다. 0일차는 한 장을 맡은 채로 온다 (고르기 없음)

        void BuildRequest()
        {
            var d = request = BuildFaxDocument();
            reqPaper = d.Paper.gameObject.AddComponent<CanvasGroup>();

            // 수신 띠에는 실제 문서 번호와 묶음 내 위치를, 제목 줄에는 오늘 진행 건수를 찍는다.
            var meta = Bordered("Fax Receipt", d.Head, FaxBand, UiKit.PaperInk, 2);
            UiKit.HStack(meta, 16, new RectOffset(14, 14, 8, 8));
            UiKit.Size(meta, minH: 68);
            var mark = UiKit.Box("Fax Mark", meta, UiKit.Panel);
            UiKit.HStack(mark, 8, new RectOffset(8, 8, 2, 2));
            UiKit.Text(mark, "FAX /", TextRole.Code, UiKit.PanelInk, TextAnchor.MiddleLeft);
            UiKit.Text(mark, "수신", TextRole.Caption, UiKit.PanelInk, TextAnchor.MiddleLeft);
            reqNo = UiKit.Text(meta, "", TextRole.Code, UiKit.PaperMuted);
            UiKit.Spacer(meta);
            var pager = UiKit.Node("Pager", meta);
            reqPager = pager.gameObject;
            UiKit.HStack(pager, 6);
            reqDots = new Image[3];
            reqDotRings = new Image[3];
            for (var i = 0; i < reqDots.Length; i++)
            {
                reqDots[i] = UiKit.Box("Dot", pager, UiKit.Ledger.Paper);
                UiKit.Size(reqDots[i], prefW: 16, prefH: 16, minW: 16, minH: 16);
                reqDotRings[i] = UiKit.Ring("Edge", reqDots[i], UiKit.PaperMuted, 3);
                reqDotRings[i].gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiKit.Stretch(reqDotRings[i].rectTransform);
            }
            reqPageNo = UiKit.Text(pager, "", TextRole.Number, UiKit.PaperInk);
            var heading = UiKit.Node("Title Row", d.Head);
            UiKit.HStack(heading, 16, new RectOffset(0, 0, 2, 4));
            UiKit.Text(heading, "구매요청서", TextRole.Heading, UiKit.PaperInk);
            UiKit.Spacer(heading);
            reqCount = UiKit.Text(heading, "", TextRole.Body, UiKit.PaperMuted, TextAnchor.MiddleRight);

            var details = FaxSection(d.Content, "요청 내용", out var detailsHeader);
            var urgent = UiKit.Node("Urgent", detailsHeader);
            reqUrgent = urgent.gameObject;
            UiKit.HStack(urgent, 0, null, TextAnchor.MiddleRight);
            UiKit.Text(urgent, $"긴급 — 시험하면 {Minus}{Rules.UrgentDelay} · 넘긴 불량은 사고 ×2", TextRole.Caption,
                UiKit.Hex(0x922d22), TextAnchor.MiddleRight);
            var cells = BuildFaxDetails(details);
            reqAgency = cells[0];
            reqItem = cells[1];
            reqQty = cells[2];
            reqBudget = cells[3];

            var test = FaxSection(d.Content, "합격기준", out _);
            var key = UiKit.Node("Criterion", test);
            UiKit.VStack(key, 0, new RectOffset(16, 16, 8, 8), TextAnchor.MiddleLeft);
            UiKit.Size(key, minH: 78);
            reqCriterion = UiKit.Text(key, "", TextRole.Heading, UiKit.PaperInk);
            BuildLabBox(test);

            // 아래 버튼 — 고르는 동안: 이 요청서 맡기(노랑 + 아래 줄무늬, Enter) · 닫기 260(Esc). 맡은 뒤: 닫기 하나. 높이는 다른 문서 버튼과 같은 84 (Screens P01 결정 ①)
            var row = UiKit.Node("Pick", d.Foot);
            UiKit.HStack(row, 14);
            reqPickRow = row.gameObject;
            reqTakeText = FootButton(row, () => PageTaken?.Invoke(), out reqTake);
            UiKit.Size(reqTake, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            reqTakeStripes = Stripes((Image)reqTake.targetGraphic, 5).gameObject;
            reqTakeStripes.transform.SetAsFirstSibling();
            reqTakeLockedEdge = UiKit.Stretch(UiKit.Ring("Locked Edge", reqTake, UiKit.Hex(0x9a9e93), 4).rectTransform).gameObject;
            reqTakeLock = LockIcon(reqTake).gameObject;
            UiKit.Anchor((RectTransform)reqTakeLock.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 36));
            FootButton(row, () => RequestClosed?.Invoke(), out var close).text = "닫기" + Key("Esc");
            UiKit.Size(close, prefW: 260, prefH: 84, minW: 260, minH: 84);
            FootButton(d.Foot, () => RequestClosed?.Invoke(), out var closeOnly).text = "닫기" + Key("Esc");
            reqCloseOnly = closeOnly.gameObject;

            BuildIndexTabs(d);

            // 문서 위를 옆으로 튕기면 장이 넘어간다 (문서는 따라 움직이지 않는다)
            var box = d.Box.GetComponent<Image>();
            box.raycastTarget = true;
            var flick = box.gameObject.AddComponent<SheetFlick>();
            flick.Scale = () => scaler.scaleFactor;
            flick.Flicked += dir => { if (reqTabs.gameObject.activeSelf) PageFlicked?.Invoke(dir); };
            d.Root.SetActive(false);
        }

        Doc BuildFaxDocument()
        {
            var block = UiKit.Box("P01 Request", Slot(Layer.Sheet), UiKit.Dim, raycast: true);
            Cover(block.rectTransform);
            var d = new Doc
            {
                Root = block.gameObject, Group = block.gameObject.AddComponent<CanvasGroup>(),
                BaseMaxH = BoxH, MaxH = BoxH, Fit = true, BaseFit = true, Raise = true, Board = true
            };
            var box = UiKit.Box("Box", block, Color.clear);
            d.Box = UiKit.Anchor(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(FaxWidth, BoxH));
            reqBackSheets = UiKit.Stretch(UiKit.Node("Back Sheets", d.Box));
            BuildFaxBack(reqBackSheets, 24, UiKit.Hex(0xcfd1cf));
            BuildFaxBack(reqBackSheets, 12, FaxBand);
            var paper = Bordered("Paper", box, UiKit.Ledger.Paper, UiKit.PaperInk, 4);
            UiKit.HardShadow(paper, 8, 10);
            paper.GetComponent<Shadow>().effectColor = new Color32(28, 31, 39, 92);
            d.Paper = UiKit.Stretch(paper.rectTransform);
            d.PaperStack = UiKit.VStack(paper, 14, new RectOffset(32, 32, 26, 30));
            d.Head = UiKit.Node("Head", paper);
            UiKit.VStack(d.Head, 13);

            var area = UiKit.Node("Scroll Area", paper);
            d.View = UiKit.Size(area, minH: 0);
            d.View.flexibleHeight = 1;
            var view = UiKit.Box("Scroll", area, Color.clear, raycast: true);
            UiKit.Stretch(view.rectTransform);
            view.gameObject.AddComponent<RectMask2D>();
            d.Content = UiKit.Node("Content", view);
            d.Content.anchorMin = new Vector2(0, 1);
            d.Content.anchorMax = Vector2.one;
            d.Content.pivot = new Vector2(0.5f, 1);
            d.Content.anchoredPosition = Vector2.zero;
            d.Content.sizeDelta = Vector2.zero;
            UiKit.VStack(d.Content, 12);
            UiKit.FitHeight(d.Content);
            d.Scroll = area.gameObject.AddComponent<ScrollRect>();
            d.Scroll.content = d.Content;
            d.Scroll.viewport = view.rectTransform;
            d.Scroll.horizontal = false;
            d.Scroll.movementType = ScrollRect.MovementType.Clamped;
            d.Scroll.scrollSensitivity = ScrollStep;
            d.Scroll.verticalScrollbar = ScrollBar(view);
            d.Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            ((Image)d.Scroll.verticalScrollbar.targetGraphic).color = UiKit.PaperMuted;
            d.Scroll.verticalScrollbar.GetComponent<Image>().color = FaxBand;

            d.Foot = UiKit.Node("Foot", paper);
            UiKit.VStack(d.Foot, 14);
            UiKit.Line(d.Foot, UiKit.PaperInk, 2);
            return d;
        }

        static void BuildFaxBack(Component parent, float offset, Color fill)
        {
            var sheet = Bordered("Page", parent, fill, UiKit.PaperInk, 3);
            var rt = UiKit.Stretch(sheet.rectTransform);
            rt.offsetMin = rt.offsetMax = new Vector2(-offset, -offset);
            UiKit.HardShadow(sheet, 4, 6);
            sheet.GetComponent<Shadow>().effectColor = new Color32(22, 23, 16, 68);
        }

        static RectTransform FaxSection(Component parent, string title, out RectTransform header)
        {
            var section = Bordered(title, parent, UiKit.Ledger.Paper, UiKit.PaperInk, 4);
            UiKit.VStack(section, 0, new RectOffset(4, 4, 4, 4));
            var band = UiKit.Box("Band", section, FaxBand);
            header = band.rectTransform;
            UiKit.HStack(band, 12, new RectOffset(12, 12, 6, 6));
            UiKit.Text(band, title, TextRole.Label, UiKit.PaperInk, TextAnchor.MiddleLeft);
            UiKit.Spacer(band);
            UiKit.Line(section, UiKit.PaperInk, 2);
            return section.rectTransform;
        }

        static Text[] BuildFaxDetails(Component parent)
        {
            var labels = new[] { "수요기관", "품명·규격", "수량", "예정가격" };
            var values = new Text[labels.Length];
            for (var i = 0; i < values.Length; i += 2)
            {
                if (i > 0) UiKit.Line(parent, UiKit.Rule, 2);
                var row = UiKit.Node("Row", parent);
                UiKit.HStack(row, 0, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
                for (var j = i; j < i + 2; j++)
                {
                    if (j > i)
                    {
                        var rule = UiKit.Box("Column Rule", row, UiKit.Rule);
                        UiKit.Size(rule, prefW: 2, minW: 2);
                    }
                    var cell = UiKit.Node(labels[j], row);
                    UiKit.Size(cell, prefW: 0, flexW: 1);
                    UiKit.VStack(cell, 2, new RectOffset(15, 15, 8, 9));
                    UiKit.Text(cell, labels[j], TextRole.Caption, UiKit.PaperMuted);
                    values[j] = UiKit.Text(cell, "", j < 2 ? TextRole.BodyStrong : TextRole.Number, UiKit.PaperInk);
                }
            }
            return values;
        }

        // 사용할 실험실 · 예상 수수료 (시안 .labbox): 칸 띠 없는 어두운 칸 하나 — 4px 테두리, 두 단 1 : 1.25 사이 점선.
        // 그 아래 점선 뒤 "입찰 현황" 한 줄 — 서류 단서 두 값(최저 입찰가가 예정가격의 몇 % · 실적 10건 미만 업체 수, GameDesign 3.12. 0일차는 없다).
        // 잠긴 장은 실험실 단을 흐리게 하고 맨 아래에 "장비가 필요해요 — 상점에서 ○○" 한 줄. (3.11 의 "수수료 1.5배" 칩은 3.12 에서 뺐다)
        void BuildLabBox(Component parent)
        {
            UiKit.Line(parent, UiKit.PaperInk, 4);
            var box = UiKit.Box("Lab Box", parent, UiKit.Panel);
            UiKit.VStack(box, 0);
            var cols = UiKit.Node("Row", box);
            UiKit.HStack(cols, 0, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
            reqLabCell = UiKit.Box("Lab", cols, UiKit.Panel);
            reqLab = BuildLabTag(LabColumn(reqLabCell, "사용할 실험실", 1));
            UiKit.DottedLineV(cols, FaxRule, 2);
            var fee = LabColumn(UiKit.Node("Fee", cols), "예상 수수료", 1.25f);
            UiKit.Text(fee, "약", TextRole.Body, UiKit.PanelInk);
            reqFee = UiKit.Text(fee, "", TextRole.Number, UiKit.Accent);
            reqFee.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 입찰 현황: 작은 머리(Caption — 위 두 단의 머리와 같다) · 값 이름(Body) · 값(Number) 두 쌍
            var bids = UiKit.Node("Bids", box);
            reqBids = bids.gameObject;
            UiKit.VStack(bids, 0);
            UiKit.DottedLine(bids, FaxRule, 2);
            var row = UiKit.Node("Line", bids);
            UiKit.HStack(row, 8, new RectOffset(18, 18, 10, 2), TextAnchor.MiddleLeft);
            UiKit.Text(row, "입찰 현황", TextRole.Caption, UiKit.PanelMuted);
            UiKit.Size(UiKit.Node("Gap", row), prefW: 10, minW: 10);
            UiKit.Text(row, "최저 입찰가", TextRole.Body, UiKit.PanelInk);
            reqLowest = UiKit.Text(row, "", TextRole.Number, UiKit.PanelInk);
            reqLowest.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Size(UiKit.Node("Gap", row), prefW: 14, minW: 14);
            UiKit.Text(row, $"실적 {Rules.FewRecord}건 미만", TextRole.Body, UiKit.PanelInk);
            reqFew = UiKit.Text(row, "", TextRole.Number, UiKit.PanelInk);
            reqFew.horizontalOverflow = HorizontalWrapMode.Overflow;
            // 늘 보이는 짧은 설명 (11/04 사용자 3층 → 브레인 결정, Caption)
            var how = UiKit.Node("How", bids);
            UiKit.VStack(how, 0, new RectOffset(18, 18, 0, 13));
            UiKit.Text(how, "최저가가 낮을수록 · 실적 적은 업체가 많을수록 위험해요", TextRole.Caption, UiKit.PanelMuted);

            var note = UiKit.Node("Note", box);
            reqNote = note.gameObject;
            UiKit.VStack(note, 0);
            UiKit.DottedLine(note, FaxRule, 2);
            var line = UiKit.Node("Line", note);
            UiKit.HStack(line, 6, new RectOffset(18, 18, 9, 11), TextAnchor.MiddleLeft);
            UiKit.Text(line, "장비가 필요해요", TextRole.CaptionStrong, UiKit.PanelInk);
            UiKit.Text(line, "— 상점에서", TextRole.Caption, UiKit.PanelInk);
            reqNoteGear = UiKit.Text(line, "", TextRole.CaptionStrong, UiKit.Accent);
        }

        // 어두운 칸의 한 단: 작은 머리 + 값 줄 (값 줄을 돌려준다)
        static RectTransform LabColumn(Component col, string caption, float flex)
        {
            UiKit.VStack(col, 6, new RectOffset(18, 18, 12, 14));
            UiKit.Size(col, prefW: 0, flexW: flex, minW: 0);     // 두 단 폭을 1 : 1.25 그대로 (안의 꼬리표 폭이 나눔에 끼면 수수료 단이 좁아져 "약"이 줄 바뀐다)
            UiKit.Text(col, caption, TextRole.Caption, UiKit.PanelMuted);
            var value = UiKit.Node("Value", col);
            UiKit.HStack(value, 12, null, TextAnchor.MiddleLeft);
            return value;
        }

        static LabTag BuildLabTag(Component parent)
        {
            var t = new LabTag { Plate = UiKit.Plate("Lab Tag", parent, Labs.Color[Labs.Press], 3, 0) };
            UiKit.HStack(t.Plate, 10, new RectOffset(21, 21, 7, 7), TextAnchor.MiddleCenter);
            t.Hi = EdgeLine(t.Plate, Labs.Hi[Labs.Press], 6, true, 3);
            t.Lock = LockIcon(t.Plate).gameObject;
            t.Name = UiKit.Text(t.Plate, "", TextRole.Label, UiKit.Ink, TextAnchor.MiddleCenter);
            t.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        // 긴급 도장 (GameDesign 3.12 — 도장 꼴): 빨간 4px 테두리 · 옅게 깐 바탕 · 기울임, 작은 도장 역할(Label). 판정 도장(BuildStamp)의 작은 꼴
        static Image UrgentStamp(Component parent)
        {
            var fill = UiKit.Box("Urgent", parent, UiKit.Mix(UiKit.Fail, 0.12f, UiKit.Paper));
            UiKit.HStack(fill, 0, new RectOffset(14, 14, 5, 5), TextAnchor.MiddleCenter);
            var ring = UiKit.Ring("Ring", fill, UiKit.Fail, 4);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            UiKit.Text(fill, "긴급", TextRole.Label, UiKit.Fail, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            fill.rectTransform.localRotation = Quaternion.Euler(0, 0, 6);
            return fill;
        }

        static void SetLabTag(LabTag t, int lab, bool locked)
        {
            t.Plate.color = locked ? LockedTag : (Color)Labs.Color[lab];
            t.Hi.color = locked ? LockedTagHi : (Color)Labs.Hi[lab];
            t.Lock.SetActive(locked);
            t.Name.text = Labs.Names[lab];
            t.Name.color = locked ? UiKit.PanelMuted : UiKit.Ink;
        }

        // 자물쇠 8×9 도트 · 도트 1 = 4px (사무실 잠긴 문의 자물쇠와 같은 색 — 시안 lockIcon)
        static readonly string[] LockDots = { "..####..", ".#....#.", ".#....#.", "########", "#pppppp#", "#rr##rr#", "#rr##rr#", "#rrrrrr#", "########" };
        static Sprite lockSprite;

        static Image LockIcon(Component parent)
        {
            if (lockSprite == null)
            {
                int w = LockDots[0].Length, h = LockDots.Length;
                var px = new Color32[w * h];
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var ch = LockDots[y][x];
                    px[(h - 1 - y) * w + x] = ch == '#' ? (Color32)UiKit.Ink : ch == 'r' ? (Color32)UiKit.Hex(0xe24b4a) : ch == 'p' ? (Color32)UiKit.Hex(0xf09595) : new Color32(0, 0, 0, 0);
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Lock" };
                tex.SetPixels32(px);
                tex.Apply(false, true);
                lockSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            }
            var img = UiKit.Box("Lock", parent, Color.white);
            img.sprite = lockSprite;
            UiKit.Size(img, prefW: 32, prefH: 36, minW: 32, minH: 36);
            return img;
        }

        // 고른 탭은 앞장 오른쪽을 6px 덮고 다른 탭은 8px 떨어진다.
        void BuildIndexTabs(Doc d)
        {
            reqTabs = UiKit.Node("Tabs", d.Box);
            UiKit.Anchor(reqTabs, Vector2.one, new Vector2(0, 1), new Vector2(-6, -TabTop), new Vector2(TabW + TabOverlap, 0));
            UiKit.VStack(reqTabs, TabGap).childForceExpandWidth = false;
            UiKit.FitHeight(reqTabs);
            reqTabItems = new IndexTab[3];
            for (var k = 0; k < reqTabItems.Length; k++)
            {
                var t = reqTabItems[k] = new IndexTab();
                var row = UiKit.Node("Tab", reqTabs);
                t.Row = UiKit.HStack(row, 0, null, TextAnchor.UpperLeft);
                t.Plate = UiKit.Plate("Paper", row, FaxTab, 3, 0, raycast: true);
                UiKit.HardShadow(t.Plate, 5, 6);
                t.Plate.GetComponent<Shadow>().effectColor = new Color32(21, 25, 18, 112);
                t.Size = UiKit.Size(t.Plate, prefW: TabW, minW: TabW);
                // 왼쪽 테두리를 탭 바탕으로 덮는다 (상자에 붙는 쪽)
                t.Seam = UiKit.Box("Seam", t.Plate, FaxTab);
                t.Seam.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var sr = t.Seam.rectTransform;
                sr.anchorMin = Vector2.zero;
                sr.anchorMax = new Vector2(0, 1);
                sr.offsetMin = new Vector2(0, 3);
                sr.offsetMax = new Vector2(3, -3);
                t.Inner = UiKit.VStack(t.Plate, 4, new RectOffset(16, 19, 16, 20));
                t.Inner.childForceExpandWidth = false;
                t.Lab = BuildLabTag(t.Plate);
                t.Item = UiKit.Text(t.Plate, "", TextRole.BodyStrong, UiKit.PaperInk);
                var fee = UiKit.Node("Fee", t.Plate);
                UiKit.HStack(fee, 6, null, TextAnchor.MiddleLeft);
                t.Approx = UiKit.Text(fee, "약", TextRole.Body, UiKit.PaperInk);
                t.Fee = UiKit.Text(fee, "", TextRole.Number, UiKit.PaperInk);
                // 서류 단서 짧게: "최저 82%" (P01 입찰 현황의 최저 입찰가 — 값 줄과 같은 꼴)
                var low = UiKit.Node("Low", t.Plate);
                UiKit.HStack(low, 6, null, TextAnchor.MiddleLeft);
                t.LowWord = UiKit.Text(low, "최저", TextRole.Body, UiKit.PaperInk);
                t.Low = UiKit.Text(low, "", TextRole.Number, UiKit.PaperInk);
                // 긴급 장: 탭 오른쪽 위 모서리에 긴급 도장 (탭 테두리 밖으로 조금 나온다)
                var stamp = UrgentStamp(t.Plate);
                stamp.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiKit.FitBoth(stamp);
                UiKit.Anchor(stamp.rectTransform, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-26, -34), Vector2.zero);
                t.Urgent = stamp.gameObject;
                var page = k;
                Clickable(t.Plate, () => PagePicked?.Invoke(page));
            }
        }

        // 펼친 장 하나를 채운다. locked: 그 실험실 장비가 없다 · picking: 묶음에서 고르는 중 (아래 버튼 줄이 다르다)
        void FillRequest(Round round, int n, int of, bool locked, bool picking)
        {
            var s = round.Spec;
            reqCount.text = $"금일 {n}/{of}건";
            reqNo.text = round.DocNo;
            reqAgency.text = s.Agency;
            reqItem.text = s.Buy;
            reqQty.text = s.Qty;
            reqBudget.text = Rules.Won(s.Budget);
            reqCriterion.text = s.Criterion;

            reqUrgent.SetActive(round.Urgent);
            SetLabTag(reqLab, s.Lab, locked);
            reqLabCell.color = locked ? LockedCell : UiKit.Panel;
            reqFee.text = Rules.Won(Rules.ExpectedFee(round));
            reqFee.color = Practice ? UiKit.PanelMuted : UiKit.Accent;      // 0일차는 수수료가 쌓이지 않는다 (흐리게, GameDesign 3.10)
            reqBids.SetActive(true);                                        // 0일차도 1일차와 같은 모습 (0일차 묶음에서 단서를 배운다 — 11/05 브레인 결정)
            reqLowest.text = Rules.LowestPercent(round) + "%";
            reqFew.text = Rules.FewRecordCount(round) + "곳";
            reqNote.SetActive(locked);
            reqNoteGear.text = s.Lab == Labs.Heat ? "내열 토치" : "낙하 시험대";

            reqPickRow.SetActive(picking);
            reqCloseOnly.SetActive(!picking);
            reqBackSheets.gameObject.SetActive(picking);
            if (!picking) return;
            // 잠긴 장의 맡기는 흐린 회색에 "맡을 수 없어요" + 자물쇠 (업체 선정서의 "버튼 글자로 이유"와 같은 꼴 — Screens P01 결정 ③). 눌러도 된다 (문서가 흔들린다)
            var img = (Image)reqTake.targetGraphic;
            img.color = locked ? UiKit.Hex(0xdedfd6) : UiKit.Accent;
            img.GetComponent<Shadow>().enabled = !locked;
            reqTakeStripes.SetActive(!locked);
            reqTakeLockedEdge.SetActive(locked);
            reqTakeText.color = locked ? UiKit.Hex(0x4e5347) : UiKit.AccentInk;
            reqTakeText.text = locked ? "맡을 수 없어요" : "이 요청서 맡기" + Key("Enter", TakeKey);
            reqTakeText.rectTransform.anchoredPosition = new Vector2(locked ? 21 : 0, 0);
            reqTakeLock.SetActive(locked);
            if (locked) ((RectTransform)reqTakeLock.transform).anchoredPosition = new Vector2(-reqTakeText.preferredWidth / 2 - 5, 0);
        }

        // 맡은 요청서 한 장 (0일차는 처음부터 이 모양). n: 오늘 몇 번째 요청서, of: 오늘 몇 건. fresh: 창이 위에서 내려온다
        public void ShowRequest(Round round, int n, int of, bool fresh)
        {
            FillRequest(round, n, of, false, false);
            reqPager.SetActive(false);
            reqTabs.gameObject.SetActive(false);
            request.X = 0;
            OpenRequestDoc(fresh);
        }

        // 묶음에서 고르는 중: 펼친 장 page 와 장마다 색인 탭. locked[i]: i 장의 실험실 장비가 없다.
        // fresh: 팩스에서 열 때 (창이 위에서 내려온다). 아니면 장만 바꾼다 — 문서는 움직이지 않고 종이만 두 계단 깜빡인다 (시안 swap 0.16초)
        public void ShowBundle(Bundle b, int page, bool[] locked, int n, int of, bool fresh)
        {
            reqShownPage = page;
            FillRequest(b.Pages[page], n, of, locked[page], true);
            reqPager.SetActive(true);
            for (var i = 0; i < reqDots.Length; i++)
            {
                reqDots[i].gameObject.SetActive(i < b.Pages.Length);
                reqDots[i].color = i == page ? UiKit.Accent : UiKit.Ledger.Paper;
                reqDotRings[i].color = i == page ? UiKit.Edge : UiKit.PaperMuted;
            }
            reqPageNo.text = $"{page + 1}/{b.Pages.Length}";

            reqTabs.gameObject.SetActive(true);
            for (var k = 0; k < reqTabItems.Length; k++)
            {
                var t = reqTabItems[k];
                t.Row.gameObject.SetActive(k < b.Pages.Length);
                if (k >= b.Pages.Length) continue;
                var r = b.Pages[k];
                var s = r.Spec;
                var on = k == page;
                t.Row.padding = new RectOffset(on ? 0 : TabOverlap, 0, 0, 0);
                t.Size.preferredWidth = t.Size.minWidth = on ? TabW + TabOverlap : TabW;
                t.Inner.padding.left = on ? 30 : 16;
                t.Plate.color = t.Seam.color = on ? UiKit.Ledger.Paper : locked[k] ? FaxLockedTab : FaxTab;
                SetLabTag(t.Lab, s.Lab, locked[k]);
                t.Item.text = s.Short;
                t.Fee.text = Rules.Won(Rules.ExpectedFee(r));
                t.Low.text = Rules.LowestPercent(r) + "%";
                t.Item.color = t.Approx.color = t.Fee.color = t.LowWord.color = t.Low.color = locked[k] ? UiKit.PaperMuted : UiKit.PaperInk;
                t.Urgent.SetActive(r.Urgent);
            }
            request.X = TabShift;
            OpenRequestDoc(fresh);
            if (!fresh)
            {
                Sfx.Play("ui.click");     // 요청서를 넘김 — 딸깍 (11/10 사용자 3층 3차, 전 종이 소리)
                Restart(ref reqFlash, UiKit.Tween(0.16f, t => reqPaper.alpha = Mathf.Lerp(0.15f, 1, UiKit.Steps(t, 2))));
            }
        }

        // 0일차 대사의 가리킴 표시가 짚는 P01 자리 (GameDesign 3.10 — 11/05 브레인 결정). TakeOrTab: 맡을 장(첫 장)이 펼쳐져 있으면 맡기 버튼, 아니면 그 장의 탭
        public enum ReqPart { Tabs, Bids, Urgent, TakeOrTab }

        public void AddRequestPart(ReqPart p, int takePage, List<RectTransform> into)
        {
            switch (p)
            {
                case ReqPart.Tabs:
                    foreach (var t in reqTabItems) if (t.Row.gameObject.activeSelf) into.Add(t.Plate.rectTransform);
                    break;
                case ReqPart.Bids: into.Add((RectTransform)reqBids.transform); break;
                case ReqPart.Urgent: into.Add((RectTransform)reqUrgent.transform); break;
                default:
                    into.Add(reqShownPage == takePage ? (RectTransform)reqTake.transform : reqTabItems[takePage].Plate.rectTransform);
                    break;
            }
        }

        void OpenRequestDoc(bool animate)
        {
            if (reqFlash != null) StopCoroutine(reqFlash);
            reqPaper.alpha = 1;
            OpenDoc(request, animate, true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(reqTabs);
        }

        // 잠긴 장의 맡기를 누르면 문서가 살짝 옆으로 흔들린다 (−16 · +14 · −9 · +5 px, 0.36초 9계단)
        public void ShakeRequest()
        {
            Restart(ref reqShake, UiKit.Tween(0.36f, t =>
            {
                var s = UiKit.Steps(t, 9) * (ShakeX.Length - 1);
                var i = Mathf.Min(Mathf.FloorToInt(s), ShakeX.Length - 2);
                request.Box.anchoredPosition = new Vector2(request.X + Mathf.Lerp(ShakeX[i], ShakeX[i + 1], s - i), request.Y);
            }));
        }

        public void HideRequest() => request.Root.SetActive(false);

        // ---------- P03 판정서 ----------

        void BuildVerdict()
        {
            var d = verdict = NewDoc("P03 Verdict", Layer.Verdict, "판정서", SheetW, UiKit.Ledger.PopupMaxH, false, true);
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
            var d = result = NewDoc("P04 Result", Layer.Sheet, "요청서 결과", SheetW, UiKit.Ledger.PopupMaxH, true, true);
            d.Raise = true;
            resHead = BuildVerdictHead(d);

            Secbar(d.Content, "변화", out resNote);
            var cells = Cells(Block(d.Content), new[] { "평가 점수", "수수료" }, false, 2, true);
            resScore = cells[0];
            resFee = cells[1];

            // 종합 점수: 오늘 · 누적 · 직급과 다음 직급까지 막대 (하루 정산 S03 평가 칸과 같은 꼴, 경고는 없다)
            Secbar(d.Content, "종합 점수", out resTotalNote);
            resTotal = TotalPanel(Block(d.Content, bottom: 4), false);

            resOk = FootButton(d.Foot, () => ResultConfirmed?.Invoke(), out var ok);
            resOkButton = (RectTransform)ok.transform;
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
            // 도장이 찍히면 좋은 소식(계약 체결 · 납품 반려) · 나쁜 소식(감사 지적 · 경고)
            StampIn(resHead, r.Verdict.Tone == Tone.Fail || r.Verdict.Warning ? "result.bad" : "result.good");
        }

        public void HideResult() => result.Root.SetActive(false);

        // ---------- 서류 조각 ----------

        VerdictHead BuildVerdictHead(Doc d)
        {
            var h = new VerdictHead();
            // 문서 번호는 맨 위 줄 오른쪽 — 누름쇠와 같은 높이 (안 8 시안 .meta-line, T-059). 종이 위 여백은 24 로 줄인다
            UseMetaLine(d);
            // 시안은 번호 줄 아래를 −6 당기지만(.meta-line), 게임의 "오늘 n/m건"은 테두리 있는 칩이라 당기면 번호 글자를 덮는다 — 0 (의도한 차이)
            d.Head.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var metaLine = UiKit.Node("Meta Line", d.Head);
            UiKit.HStack(metaLine, 0, null, TextAnchor.UpperRight);
            UiKit.Spacer(metaLine);
            h.DocNo = UiKit.Text(metaLine, "", TextRole.Code, UiKit.PaperMuted, TextAnchor.UpperRight);
            var row = UiKit.Node("Item", d.Head);
            UiKit.HStack(row, 24, null, TextAnchor.MiddleLeft);
            var rows = UiKit.Node("Rows", row);
            UiKit.VStack(rows, 8, new RectOffset(0, 0, 4, 0));     // 품목 · 업체 줄 사이 8 · 위 4 (안 8 .phead dl, T-059)
            UiKit.Size(rows, flexW: 1, prefW: 0);
            h.Item = ItemRow(rows, "품목");
            h.Vendor = ItemRow(rows, "업체");

            // 도장은 8도 기울어 오른쪽 끝이 올라가므로 칩과 띄운다 (시안 14 — 제목 글꼴 도장이 넓어 겹쳐서 늘렸다)
            var side = UiKit.Node("Side", row);
            UiKit.VStack(side, 26, new RectOffset(0, 6, 0, 0), TextAnchor.UpperRight).childForceExpandWidth = false;
            var meta = UiKit.Node("Meta", side);
            UiKit.VStack(meta, 6, null, TextAnchor.UpperRight).childForceExpandWidth = false;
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
            UiKit.HStack(line, 14, new RectOffset(0, 0, 0, 10), TextAnchor.LowerLeft);     // 작은 이름과 값의 아래 끝(글자 바닥)을 맞춘다. 아래 10 (안 8 .phead dl div, T-059 — 전 위아래 6)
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
            // 목록 줄 위아래 9 (T-059 — 전 6). 안 8 시안은 12 지만, 게임 머리는 "오늘 n/m건" 칩 때문에 시안보다 18 높아 12 면 계약 체결 판정서도 8 넘쳐 넘김 막대가 뜬다 (의도한 차이)
            UiKit.HStack(row, 18, new RectOffset(0, 0, 9, 9), TextAnchor.LowerLeft);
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
            var fill = UiKit.Box("Stamp", parent, UiKit.Ledger.Paper);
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
            s.Fill.color = UiKit.Mix(c, 0.09f, UiKit.Ledger.Paper);     // 판정서 · 요청서 결과 도장 (장부 파일 종이 바탕, T-059)
        }

        // then: 도장이 찍힌 뒤 낼 소리 (요청서 결과의 좋은 · 나쁜 소식)
        void StampIn(VerdictHead h, string then = null)
        {
            if (h.Routine != null) StopCoroutine(h.Routine);
            h.Routine = StartCoroutine(StampIn(h.Stamp.Rt, then));
        }

        // 크게 기울어져 나타나 줄어들며 찍힌다 (압착실 시험 도장과 같은 움직임, ArtDirection 3.4). 창이 다 내려온 뒤 찍는다
        static IEnumerator StampIn(RectTransform rt, string then)
        {
            rt.localScale = Vector3.zero;
            yield return UiKit.Wait(0.2f);
            yield return UiKit.Tween(0.24f, t =>
            {
                var s = UiKit.Steps(t, 5);
                rt.localScale = Vector3.one * Mathf.Lerp(2.3f, 1, s);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16, 8, s));
            });
            Sfx.Play("judge.stamp");
            Haptics.Stamp();
            if (then != null) Sfx.Play(then);
        }

        // muted: 0일차처럼 쌓이지 않는 값이면 흐리게
        static void SetSigned(Text t, long n, string unit, bool muted = false)
        {
            t.text = (n > 0 ? "+" : n < 0 ? Minus : "") + Math.Abs(n).ToString("N0", CultureInfo.InvariantCulture) + unit;
            t.color = muted ? UiKit.PaperMuted : n > 0 ? UiKit.Pass : n < 0 ? UiKit.Fail : UiKit.PaperInk;
        }
    }
}
