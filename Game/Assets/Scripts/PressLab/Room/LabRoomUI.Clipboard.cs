using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // P02 클립보드 · 업체 선정서 — 세로 클립보드 B 안 "업체마다 종이 한 장" (T-051, 11/05 사용자 결정).
    // 기준 그림: 시안 Prototypes/screens/P02_clipboard-vertical.html ?shot=b (open · picked), 보고 Docs/Reviews/2026-11-05_S2_Design_ClipboardVertical.md 1 · 2(B) · 4 · 8장.
    // 디자이너의 세로 클립보드 그림(1배 124×178)을 6배 정수로 놓는다 — 가로도 세로도 늘리지 않는다. 맨 위 종이에 제목 줄("업체 선정서" · 오늘 n/m건) ·
    // 요청서 요약 한 줄(품명·규격 · 예정가격 · 합격기준) · 업체 한 곳의 서류(갈색 머리: 이름 · n/3 · 선정 버튼, 여섯 줄 — 값은 한 줄씩) · 함정 체크리스트,
    // 집게 양옆 빈자리에 남은 시험 · 경고 칩, 클립보드 오른쪽 판 밑에 색인 탭 셋("세 업체 한눈에 · 예정가격 대비" — 업체 이름 · % 만. 입찰한 컴퓨터는 종이에만, 사용자),
    // 오른쪽 열에 "시험을 시작하면 남은 시험 −1" 과 버튼 넷(AI 분석 · 시험하기 · 시험 없이 승인 · 닫기, 높이 84).
    // 앞 장은 탭 누르기 · ←→(↑↓) · 클립보드를 옆으로 튕기기로 바꾸고, 업체를 고르면 그 장이 앞으로 온다. 장을 바꾸면 맨 위 종이가 오른쪽 아래 귀퉁이부터
    // 접혀 집게 너머로 넘어간다 (11/06 통합 중 사용자 결정 — 효과 초안 2안 "종이 귀퉁이부터 넘기기", 0.9초 · 30fps. 아래 "종이 넘기기")
    // 업체 수 · 칸 · 함정 · 판정 · 시험 횟수 규칙과 버튼 동작은 그대로다 (Screens P02 표 · T-041 구현 줄).
    // 디자이너 완성본이 오면: 그림은 clipboardArt 한 칸(씬 메뉴가 연결)에서만 불러온다 — 같은 파일명으로 덮어쓰면 그대로 들어오고,
    // 크기 · 종이 자리 · 집게 자리가 바뀌면 아래 "그림에 매인 값" 만 고친다
    public sealed partial class LabRoomUI
    {
        // 클립보드 그림 (Assets/Art/UI/ui_clipboard.png, 씬 메뉴가 연결). 비어 있으면 같은 크기의 판 · 종이를 코드로 그린다
        [SerializeField] Texture2D clipboardArt;

        // ---- 그림에 매인 값 (도트) ----
        const int ArtScale = 6;                                             // 1080p 에서 도트 1 = 6px (방과 같은 배율)
        static readonly Vector2Int ArtDots = new Vector2Int(124, 178);      // 그림이 없을 때의 크기
        static readonly RectInt PaperDots = new RectInt(7, 12, 108, 154);   // 맨 위 종이 (도트 7~114 × 12~165) → 648×924
        static readonly RectInt ClipDots = new RectInt(36, 12, 52, 13);     // 종이 위에 걸친 집게 (도트 36~87 × 12~24) — 종이를 두 장 겹쳐 그리므로 그 위에 다시 얹는다
        static readonly Color32 ArtPaper = new Color32(0xf7, 0xf6, 0xf1, 0xff);   // 그림의 맨 위 종이 색 (집게 줄 양 끝 밖의 종이 칸을 비울 때)
        const float PaperTop = 84, PaperSide = 18, PaperBottom = 18;        // 종이 글 여백 — 위는 집게(도트 8~24)가 덮는 자리 아래부터
        const float ZoneY = 5, ZoneLeftX = 10, ZoneLeftW = 152, ZoneRightX = 494, ZoneRightW = 144;    // 집게 양옆 빈자리의 칩 (종이 안 x 0~174 · 486~648)

        // ---- 화면 자리 (1080p px, 화면 왼쪽 위 기준 — 시안 B) ----
        const float BoardX = 370, BoardY = 6;                               // 클립보드 왼쪽 위
        const float TabTuck = 16, TabTop = 168, TabWidth = 340, TabSpace = 14;   // 색인 탭: 클립보드 오른쪽 끝에서 16 판 밑에 끼운다
        const float ActsGap = 40, ActsW = 400, ActsBottom = 40;             // 오른쪽 열: 클립보드 오른쪽 끝 + 40, 아래 끝 1040
        // 0일차: 대화창(아래 끝 1068, 높이 168 — 업체 선정서 줄은 모두 두 줄)이 오른쪽 열 아래를 덮는다 — 오른쪽 열만 대화창 바로 위로 올리고(위 끝 약 605, 색인 탭 아래),
        // 대화창 위 끝에 걸친 건너뛰기(왼쪽 끝 약 1547)에 닿지 않게 폭을 380 으로 줄인다. 클립보드 · 대화창은 그대로
        const float PracticeActsBottom = RoomUI.DialogTop + 8, PracticeActsW = 380;

        // ---- 종이 넘기기 (11/06 사용자 결정: 효과 초안 2안 · 넘김 0.9초 · 30fps — 초안 아티팩트 "업체 장 넘김 효과") ----
        // 접힌 선: 종이 오른쪽 끝에서 높이 Y, 왼쪽으로 갈수록 기울기 S 만큼 낮아진다. 키 값은 (종이 아래에서 올라온 몫, 기울기) — 처음엔 가팔라 오른쪽 아래 귀퉁이가 먼저 들리고,
        // 넘어갈수록 눕혀 종이 아래 끝 전체가 집게 쪽으로 올라간다. 키 사이는 천천히-빠르게-천천히(3차)로 잇고 초당 30장만 그린다
        const float FlipTime = 0.9f, FlipFps = 30;
        static readonly Vector2[] FlipKeys =
        {
            new Vector2(0, 0.9f), new Vector2(0.078f, 0.8f), new Vector2(0.227f, 0.6f), new Vector2(0.416f, 0.45f),
            new Vector2(0.617f, 0.32f), new Vector2(0.812f, 0.22f), new Vector2(0.974f, 0.12f),
        };
        static readonly Color PaperBack = UiKit.Hex(0xdcd9cf), PaperCrease = UiKit.Hex(0xb9b5a8);   // 종이 뒷면 · 접힌 자리 1도트 선
        static readonly Color FoldShade = new Color(10 / 255f, 12 / 255f, 16 / 255f, 0.4f);           // 들린 종이 밑 그림자 (3도트)

        // 함정 체크리스트 (Issue 순서). 그날까지 나온 것만 보인다 (Campaign.IssueDay)
        static readonly string[] TrapChecks =
        {
            "입찰가가 예정가격의 84.2%보다 낮음", "생산 방식이 유통 (직접생산 미확인)", "중대재해 이력 있음", "다른 업체와 같은 컴퓨터로 입찰 (담합)",
        };
        // 업체 서류 여섯 줄 (입찰가 줄은 가격 오른쪽에 예정가격 대비 % — 무엇의 % 인지는 줄 이름이 말한다)
        static readonly string[] RowNames = { "입찰가 · 예정가격 대비", "제시 성능", "생산 방식", "중대재해", "납품 실적", "입찰한 컴퓨터" };
        static readonly TextRole[] RowRoles = { TextRole.Number, TextRole.Number, TextRole.Body, TextRole.Body, TextRole.Number, TextRole.Number };

        // 시안 색: 디자이너 클립보드 맨 위 종이 색과 그 그림의 옅은 회색 (종이 위 점선)
        static readonly Color CbPaper = UiKit.Hex(0xf7f6f1), CbRule = UiKit.Hex(0xcfd1cf);
        static readonly Color ChosenFill = UiKit.Mix(UiKit.Pass, 0.08f, CbPaper);         // 고른 업체의 종이 (시안 --pick)
        static readonly Color Suspicious = UiKit.Mix(UiKit.Warn, 0.32f, CbPaper);         // AI 분석기가 표시한 줄 (시안 --ai)
        static readonly Color SuspiciousInk = UiKit.Mix(UiKit.Warn, 0.62f, UiKit.PaperInk);
        static readonly Color ChosenTab = UiKit.Mix(UiKit.Pass, 0.18f, UiKit.Rule);         // 고른 업체 탭이 앞 장이 아닐 때
        static readonly Color NthInk = UiKit.Mix(CbPaper, 0.7f, RoomUI.BoxEdge);
        static readonly Color BarSmall = UiKit.Mix(CbPaper, 0.78f, RoomUI.BoxEdge);       // 갈색 머리의 작은 글자 (칸 띠 small 과 같은 섞기)

        // 0일차 연수가 가리키는 업체 선정서의 자리 (DayZero — 가리킴 표시). 서류 줄(Bid ~ Computer)과 선정 버튼(PickRow)은 앞 장의 것.
        // Status 는 집게 왼쪽 "남은 시험" 칩, Warn 은 오른쪽 "경고" 칩, Tabs 는 색인 탭 셋
        public enum Part { Name, Budget, Criterion, Status, Bid, Perf, Make, Accident, Record, Computer, PickRow, Approve, Test, Warn, Tabs }

        sealed class VendorTab
        {
            public Image Plate;
            public Text Name, Pct;
            public GameObject Chosen, Ai;
        }

        // 종이 한 장 (제목 줄 · 요약 · 업체 서류 · 함정 체크리스트). 늘 보이는 종이(page — 누르기 · 0일차 가리킴은 이것)와,
        // 넘길 때만 그 위에 얹어 접힌 선 모양으로 가리는 종이(ghost — 넘어가는 장 · 되돌아오는 장) 두 장을 만든다
        sealed class PageView
        {
            public PolyGraphic Paper;
            public RectTransform Root, Checks;
            public Text Count, Name, Budget, Criterion, CheckDay, VName, VNth, PickText, BidRate;
            public readonly RectTransform[] Sums = new RectTransform[3];
            public GameObject CheckBar, Stamp;
            public Image SheetFill, PickImg;
            public Button Pick;
            public readonly Image[] RowFill = new Image[6];
            public readonly Text[] RowNote = new Text[6], RowValue = new Text[6];
        }

        GameObject clipGo;
        CanvasGroup clipGroup;
        RectTransform stage, board, tabCol, acts, testsChip, warnChip;
        Text clipTests, clipWarn, approveText, aiText, testText;
        GameObject testRule;
        PageView page, ghost;
        PolyGraphic foldShade, foldBack, foldCrease;
        VendorTab[] tabs;
        Button approve, aiButton, testButton;
        Coroutine clipRoutine, flipRoutine;
        int flipTo;

        // 지금 채운 상태 (앞 장을 바꿀 때 다시 그린다)
        Round shownRound;
        int shownChosen = -1, front;
        bool shownLocked;
        IReadOnlyList<Finding> shownMarks;

        static float PaperW => PaperDots.width * ArtScale;
        static float PaperH => PaperDots.height * ArtScale;

        public bool ClipboardOpen => clipGo.activeSelf;
        public int FrontSheet => front;

        // ---------- 만들기 ----------

        void BuildClipboard()
        {
            // 화면 전체를 막는 어두운 판 (뒤의 방 누르기로 넘어가지 않게, 펼침 창과 같다)
            var block = UiKit.Box("P02 Clipboard", hud.Slot(RoomUI.Layer.Window), UiKit.Dim, raycast: true);
            RoomUI.Cover(block.rectTransform);
            clipGo = block.gameObject;
            clipGroup = clipGo.AddComponent<CanvasGroup>();
            stage = UiKit.Node("Stage", block);
            UiKit.Anchor(stage, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RoomUI.RefW, RoomUI.RefH));

            var dots = clipboardArt != null ? new Vector2Int(clipboardArt.width, clipboardArt.height) : ArtDots;
            var size = (Vector2)dots * ArtScale;

            BuildTabs(BoardX + size.x - TabTuck);       // 탭이 먼저(뒤) — 클립보드 판 밑에 끼운다
            BuildBoard(size);
            BuildActs(BoardX + size.x + ActsGap);
            clipGo.SetActive(false);
        }

        // 클립보드 판 그림 · 종이 두 장 · 그 위에 다시 얹는 집게 · 집게 양옆 칩 · 넘어가는 종이 뒷면 (아래 → 위 순서)
        void BuildBoard(Vector2 size)
        {
            board = TopLeft(UiKit.Node("Board", stage), BoardX, BoardY, size.x, size.y);
            var art = UiKit.Box("Art", board, Color.white, raycast: true);
            UiKit.Stretch(art.rectTransform);
            if (clipboardArt != null)
                art.sprite = Sprite.Create(clipboardArt, new Rect(0, 0, clipboardArt.width, clipboardArt.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            else art.color = RoomUI.BoxEdge;    // 그림이 없을 때: 같은 크기의 갈색 판 (종이는 아래 종이 바탕이 그린다)
            // 클립보드를 옆으로 튕기면 장이 넘어간다 (P01 묶음과 같은 손맛)
            var flick = art.gameObject.AddComponent<SheetFlick>();
            flick.Scale = () => hud.Scale;
            flick.Flicked += TurnSheet;

            page = BuildPage("Paper", true);
            foldShade = PolyGraphic.Create("Fold Shade", board, FoldShade);           // 드러난 종이 위, 접힌 선 바로 아래 그림자
            PaperRect(foldShade.rectTransform);
            ghost = BuildPage("Turning Paper", false);
            ghost.Root.gameObject.SetActive(false);

            BuildClipOverlay();

            // 집게 양옆 빈자리: 남은 시험(9) · 경고(10) 작은 어두운 칩
            var px = PaperDots.x * ArtScale;
            var py = PaperDots.y * ArtScale;
            clipTests = Chip(px + ZoneLeftX, py + ZoneY, ZoneLeftW, "남은 시험", out testsChip);
            clipWarn = Chip(px + ZoneRightX, py + ZoneY, ZoneRightW, "경고", out warnChip);

            // 넘어가는 종이의 뒷면 · 접힌 자리 선은 집게 · 칩 위 (넘길 때 집게가 종이 너머로 비쳐 보이지 않게 — 11/06 사용자 "넘길때 클립 안보이게")
            foldBack = PolyGraphic.Create("Fold Back", board, PaperBack);
            PaperRect(foldBack.rectTransform);
            foldCrease = PolyGraphic.Create("Fold Crease", board, PaperCrease);
            PaperRect(foldCrease.rectTransform);
        }

        static RectTransform PaperRect(RectTransform rt) => TopLeft(rt, PaperDots.x * ArtScale, PaperDots.y * ArtScale, PaperW, PaperH);

        // 종이 위 집게만 따로 떼어 종이 두 장 위에 다시 얹는다 — 줄마다 집게 양 끝 밖의 종이 색 칸은 비운다 (그림을 읽지 못하면 얹지 않는다)
        void BuildClipOverlay()
        {
            if (clipboardArt == null) return;
            Color32[] src;
            try { src = clipboardArt.GetPixels32(); }
            catch (UnityException) { return; }      // Read/Write 가 꺼진 그림
            int w = ClipDots.width, h = ClipDots.height, aw = clipboardArt.width, ah = clipboardArt.height;
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var row = (ah - 1 - (ClipDots.y + y)) * aw + ClipDots.x;       // 텍스처는 아래 줄이 0
                int a = -1, b = -1;
                for (var x = 0; x < w; x++)
                    if (!SameColor(src[row + x], ArtPaper)) { if (a < 0) a = x; b = x; }
                for (var x = 0; x < w; x++)
                {
                    var c = src[row + x];
                    if (a < 0 || x < a || x > b) c.a = 0;
                    px[(h - 1 - y) * w + x] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Clipboard Clip" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var img = UiKit.Box("Clip", board, Color.white);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            TopLeft(img.rectTransform, ClipDots.x * ArtScale, ClipDots.y * ArtScale, w * ArtScale, h * ArtScale);
        }

        static bool SameColor(Color32 a, Color32 b) => a.a > 0 && a.r == b.r && a.g == b.g && a.b == b.b;

        // 종이 한 장. interactive: 늘 보이는 종이 (선정 버튼이 눌린다). 아니면 넘길 때만 쓰는 종이 — 접힌 선 모양 마스크로 가리고, 누르기를 받지 않는다
        PageView BuildPage(string name, bool interactive)
        {
            var p = new PageView { Paper = PolyGraphic.Create(name, board, CbPaper) };
            var root = p.Root = PaperRect(p.Paper.rectTransform);
            p.Paper.SetRect(PaperW, PaperH);
            UiKit.VStack(p.Paper, 10, new RectOffset(0, 0, (int)PaperTop, (int)PaperBottom));
            if (!interactive)
            {
                root.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var g = root.gameObject.AddComponent<CanvasGroup>();
                g.blocksRaycasts = false;
                g.interactable = false;
            }

            // 제목 줄: "업체 선정서"(제목) 왼쪽 · "오늘 n/m건" 칩 오른쪽
            var title = UiKit.Node("Title", Side(root));
            UiKit.HStack(title, 16, null, TextAnchor.MiddleLeft);
            UiKit.Size(title, minH: 52);
            UiKit.Text(title, "업체 선정서", TextRole.Heading, UiKit.PaperInk).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Spacer(title);
            var count = UiKit.Plate("Count", title, UiKit.Panel, 3, 0);
            UiKit.HStack(count, 0, new RectOffset(14 + 3, 14 + 3, 6 + 3, 6 + 3), TextAnchor.MiddleCenter);     // 시안 안쪽 여백 + 테두리 3
            p.Count = UiKit.Text(count, "", TextRole.Label, UiKit.Accent, TextAnchor.MiddleCenter);
            p.Count.horizontalOverflow = HorizontalWrapMode.Overflow;

            BuildSummary(p, Side(root));
            BuildSheet(p, Side(root), interactive);

            // 함정 체크리스트: 업체 서류와 같은 상자(4px 테두리 · 갈색 머리) — 요청서 요약 · 업체 서류와 좌우 끝을 맞춘다
            // (11/06 사용자 "함정 체크리스트 UI도 업체 UI박스처럼 박스형태로 바꿔 상단 UI하고 가로 정렬 맞게" — 시안 B 는 종이 폭 전체 칸 띠 + 항목). 0일차는 함정이 없어 뺀다
            var side = Side(root);
            p.CheckBar = side.gameObject;
            var trap = UiKit.Plate("Trap Checklist", side, CbPaper, 4, 0);
            UiKit.VStack(trap, 0, new RectOffset(4, 4, 4, 4));
            var bar = UiKit.Box("Head", trap, RoomUI.BoxEdge);
            UiKit.HStack(bar, 12, new RectOffset(14, 14, 8, 12), TextAnchor.MiddleLeft);
            RoomUI.EdgeLine(bar, UiKit.Edge, 4, false, 0);
            UiKit.Text(bar, "함정 체크리스트", TextRole.Label, CbPaper, TextAnchor.MiddleLeft).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Spacer(bar);
            p.CheckDay = UiKit.Text(bar, "", TextRole.Caption, BarSmall, TextAnchor.MiddleRight);
            p.CheckDay.horizontalOverflow = HorizontalWrapMode.Overflow;
            p.Checks = UiKit.Node("Checks", trap);
            UiKit.VStack(p.Checks, 6, new RectOffset(14, 14, 6, 8));
            return p;
        }

        // 종이 안 좌우 여백 18 칸
        static RectTransform Side(Component paper)
        {
            var b = UiKit.Node("Side", paper);
            UiKit.VStack(b, 0, new RectOffset((int)PaperSide, (int)PaperSide, 0, 0));
            return b;
        }

        // 요청서 요약 한 줄 (시안 .sum3 — P01 칸 표와 같은 꼴): 4px 테두리, 세 칸, 칸 사이 점선. 작은 이름 위 · 값 아래
        static void BuildSummary(PageView p, Component parent)
        {
            var box = UiKit.Box("Summary", parent, new Color(0, 0, 0, 0));
            var ring = UiKit.Ring("Edge", box, UiKit.PaperInk, 4);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            UiKit.HStack(box, 0, new RectOffset(4, 4, 4, 4), TextAnchor.UpperLeft).childForceExpandHeight = true;
            UiKit.Size(box).flexibleHeight = 0;     // 칸 높이를 맞추려고 켠 늘리기가 종이의 남는 높이를 끌어오지 않게
            // 칸 폭 1.05 : 1.03 : 1.1 (시안 1.12 : 0.98 : 1.1) — 게임 숫자 글꼴의 쉼표가 넓어(10/30 결정 ⑫) 예정가격 "39,000,000원" 이 한 줄에 들게 둘째 칸을 넓혔다
            p.Name = SumCell(p, box, "품명·규격", 1.05f, TextRole.BodyStrong, 0);
            UiKit.DottedLineV(box, CbRule, 4);
            p.Budget = SumCell(p, box, "예정가격", 1.03f, TextRole.Number, 1);
            p.Budget.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.DottedLineV(box, CbRule, 4);
            p.Criterion = SumCell(p, box, "합격기준", 1.1f, TextRole.BodyStrong, 2);
        }

        static Text SumCell(PageView p, Component parent, string key, float flex, TextRole role, int i)
        {
            var c = UiKit.Node(key, parent);
            UiKit.VStack(c, 2, new RectOffset(12, 12, 8, 9));
            UiKit.Size(c, prefW: 0, flexW: flex, minW: 0);
            p.Sums[i] = c;
            UiKit.Text(c, key, TextRole.Caption, UiKit.PaperMuted).horizontalOverflow = HorizontalWrapMode.Overflow;
            return UiKit.Text(c, "", role, UiKit.PaperInk);
        }

        // 업체 한 곳의 서류 (시안 .vs): 4px 테두리, 갈색 머리(이름 · n/3 · "선정" 도장 | 선정 버튼 236×68), 여섯 줄(이름 214 열 · 값 한 줄, 줄 사이 3px 점선).
        // AI 분석기가 표시한 줄은 주황으로 칠하고 줄 이름 아래에 "AI · 이유"
        void BuildSheet(PageView p, Component parent, bool interactive)
        {
            var s = p.SheetFill = UiKit.Plate("Vendor Sheet", parent, CbPaper, 4, 0);
            UiKit.VStack(s, 0, new RectOffset(4, 4, 4, 4));

            var head = UiKit.Box("Head", s, RoomUI.BoxEdge);
            UiKit.HStack(head, 12, new RectOffset(14, 4, 4, 8), TextAnchor.MiddleLeft);
            RoomUI.EdgeLine(head, UiKit.Edge, 4, false, 0);
            var who = UiKit.Node("Who", head);
            UiKit.HStack(who, 14, null, TextAnchor.MiddleLeft);
            p.VName = UiKit.Text(who, "", TextRole.Label, CbPaper);
            p.VName.horizontalOverflow = HorizontalWrapMode.Overflow;
            p.VNth = UiKit.Text(who, "", TextRole.Number, NthInk);
            p.VNth.horizontalOverflow = HorizontalWrapMode.Overflow;
            p.Stamp = PickStamp(who);
            UiKit.Spacer(head);
            p.Pick = UiKit.Button(head, "", TextRole.BodyStrong, UiKit.Panel, UiKit.PanelInk, 68, out p.PickText);
            p.PickText.horizontalOverflow = HorizontalWrapMode.Overflow;
            p.PickImg = (Image)p.Pick.targetGraphic;
            p.PickImg.pixelsPerUnitMultiplier = 2f / 4;
            UiKit.Size(p.Pick, prefW: 236, prefH: 68, minW: 236, minH: 68);
            if (interactive) p.Pick.onClick.AddListener(() => PickVendor?.Invoke(front));

            var rows = UiKit.Node("Rows", s);
            UiKit.VStack(rows, 0, new RectOffset(6, 6, 0, 0));
            for (var k = 0; k < RowNames.Length; k++)
            {
                if (k > 0) UiKit.DottedLine(rows, CbRule, 3);
                var row = p.RowFill[k] = UiKit.Box("Row", rows, new Color(0, 0, 0, 0));
                UiKit.HStack(row, 10, new RectOffset(8, 8, 5, 6), TextAnchor.UpperLeft);
                // 줄 이름(Caption)과 값의 첫 줄을 상하 가운데로 맞춘다 (시안 align-items: baseline)
                var lift = Mathf.Max(0, Mathf.RoundToInt((UiKit.LineHeight(RowRoles[k]) - UiKit.LineHeight(TextRole.Caption)) / 2));
                var dt = UiKit.Node("Name", row);
                UiKit.VStack(dt, 0, new RectOffset(0, 0, lift, 0));
                UiKit.Size(dt, prefW: 214, flexW: 0, minW: 214);
                UiKit.Text(dt, RowNames[k], TextRole.Caption, UiKit.PaperMuted);
                p.RowNote[k] = UiKit.Text(dt, "", TextRole.Tag, SuspiciousInk);
                var dd = UiKit.Node("Value", row);
                UiKit.HStack(dd, 14, null, TextAnchor.UpperLeft);
                UiKit.Size(dd, prefW: 0, flexW: 1, minW: 0);
                p.RowValue[k] = UiKit.Text(dd, "", RowRoles[k], UiKit.PaperInk);
                p.RowValue[k].horizontalOverflow = HorizontalWrapMode.Overflow;
                if (k == 0)
                {
                    p.BidRate = UiKit.Text(dd, "", TextRole.Number, UiKit.PaperMuted);
                    p.BidRate.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
        }

        // 고른 업체 이름 옆의 파란 "선정" 도장 (시안 .pick-stamp: 3px 테두리, 종이 바탕, 8도 기울임, 작은 도장 역할)
        static GameObject PickStamp(Component parent)
        {
            var img = UiKit.Box("Stamp", parent, CbPaper);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
            UiKit.HStack(img, 0, new RectOffset(11, 11, 7, 7), TextAnchor.MiddleCenter);
            var ring = UiKit.Ring("Edge", img, UiKit.Pass, 3);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            UiKit.Text(img, "선정", TextRole.Label, UiKit.Pass, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            img.gameObject.SetActive(false);
            return img.gameObject;
        }

        // 집게 옆 칩 (시안 .chip-st): 어두운 칸 · 3px 테두리 · 4px 그림자, 작은 이름(Tag) 위 · 값(숫자) 아래. (x, y): 클립보드 안 왼쪽 위
        Text Chip(float x, float y, float w, string key, out RectTransform rt)
        {
            var chip = UiKit.Plate(key, board, UiKit.Panel, 3, 4);
            rt = TopLeft(chip.rectTransform, x, y, w, 0);
            UiKit.VStack(chip, 2, new RectOffset(12 + 3, 12 + 3, 5 + 3, 7 + 3));     // 시안 안쪽 여백 + 테두리 3
            UiKit.FitHeight(chip);
            UiKit.Text(chip, key, TextRole.Tag, UiKit.PanelMuted).horizontalOverflow = HorizontalWrapMode.Overflow;
            var v = UiKit.Text(chip, "", TextRole.Number, UiKit.Accent);
            v.horizontalOverflow = HorizontalWrapMode.Overflow;
            return v;
        }

        // 색인 탭 셋 (시안 .tabs · .tab — P01 고르기 탭과 같은 꼴): 위에 "세 업체 한눈에 · 예정가격 대비", 탭마다 업체 이름(BodyStrong) · 예정가격 대비 %(Number) +
        // "선정" · "AI 표시" 꼬리표. 앞 장은 종이 색, 나머지는 회색(고른 업체는 옅은 파랑). 5px 테두리 · 8px 그림자, 왼쪽 16 은 판 밑
        void BuildTabs(float x)
        {
            tabCol = TopLeft(UiKit.Node("Tabs", stage), x, TabTop, TabWidth, 0);
            UiKit.VStack(tabCol, TabSpace);
            UiKit.FitHeight(tabCol);
            var cap = UiKit.Node("Caption", tabCol);
            UiKit.VStack(cap, 0, new RectOffset(30, 0, 0, 0));
            UiKit.Size(cap, prefH: UiKit.LineHeight(TextRole.Caption) - 4);     // 시안 margin-bottom −4
            UiKit.Text(cap, "세 업체 한눈에 · 예정가격 대비", TextRole.Caption, UiKit.PanelMuted).horizontalOverflow = HorizontalWrapMode.Overflow;

            tabs = new VendorTab[3];
            for (var i = 0; i < tabs.Length; i++)
            {
                var t = tabs[i] = new VendorTab { Plate = UiKit.Plate("Tab", tabCol, UiKit.Rule, 5, 8, raycast: true) };
                UiKit.VStack(t.Plate, 4, new RectOffset(34 + 5, 18 + 5, 12 + 5, 12 + 5)).childForceExpandWidth = false;     // 시안 안쪽 여백 + 테두리 5
                t.Name = UiKit.Text(t.Plate, "", TextRole.BodyStrong, UiKit.PaperInk);
                t.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                var vals = UiKit.Node("Values", t.Plate);
                UiKit.HStack(vals, 12, null, TextAnchor.MiddleLeft);
                UiKit.Size(vals, minH: 41);       // 꼬리표가 없어도 줄 높이는 같게
                t.Pct = UiKit.Text(vals, "", TextRole.Number, UiKit.PaperMuted);
                t.Pct.horizontalOverflow = HorizontalWrapMode.Overflow;
                var mark = UiKit.Ring("Chosen", vals, UiKit.Pass, 3);
                UiKit.HStack(mark, 0, new RectOffset(9, 9, 3, 3), TextAnchor.MiddleCenter);
                UiKit.Text(mark, "선정", TextRole.Label, UiKit.Pass, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
                t.Chosen = mark.gameObject;
                var ai = UiKit.Box("AI", vals, Suspicious);
                var edge = UiKit.Ring("Edge", ai, SuspiciousInk, 3);
                edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiKit.Stretch(edge.rectTransform);
                UiKit.HStack(ai, 0, new RectOffset(10, 10, 6, 6), TextAnchor.MiddleCenter);
                UiKit.Text(ai, "AI 표시", TextRole.Tag, SuspiciousInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
                t.Ai = ai.gameObject;
                var index = i;
                RoomUI.Clickable(t.Plate, () => ShowSheet(index));
            }
        }

        // 오른쪽 열: "시험을 시작하면 남은 시험 −1"(4) · AI 분석(5, 산 뒤에만) · 시험하기(7-1) · 시험 없이 승인(7) · 닫기(8). 아래 끝에 붙여 위로 쌓는다
        void BuildActs(float x)
        {
            acts = UiKit.Node("Buttons", stage);
            UiKit.Anchor(acts, Vector2.zero, Vector2.zero, new Vector2(x, ActsBottom), new Vector2(ActsW, 0));
            UiKit.VStack(acts, 14, new RectOffset(0, 0, 0, 7));     // 아래 7: 버튼 그림자
            UiKit.FitHeight(acts);
            var rule = UiKit.Text(acts, "시험을 시작하면 남은 시험 −1", TextRole.Caption, UiKit.PanelMuted, TextAnchor.MiddleCenter);
            testRule = rule.gameObject;
            aiText = RoomUI.FootButton(acts, () => AiPressed?.Invoke(), out aiButton);
            testText = RoomUI.FootButton(acts, () => TestPressed?.Invoke(), out testButton);
            approveText = RoomUI.FootButton(acts, () => ApprovePressed?.Invoke(), out approve);
            RoomUI.FootButton(acts, () => ClosePressed?.Invoke(), out _).text = "닫기" + Key("Esc");
        }

        // 화면(또는 부모) 왼쪽 위에서 (x, y) · w × h
        static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            UiKit.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        // ---------- 열기 · 닫기 ----------

        // 위에서 살짝 내려오며 나타난다 (펼침 창과 같은 0.28초 4계단)
        public void OpenClipboard()
        {
            hud.ReleaseTouch();
            EndFlip();
            clipGo.SetActive(true);
            acts.anchoredPosition = new Vector2(acts.anchoredPosition.x, hud.Practice ? PracticeActsBottom : ActsBottom);
            acts.sizeDelta = new Vector2(hud.Practice ? PracticeActsW : ActsW, acts.sizeDelta.y);
            Relayout();
            Restart(ref clipRoutine, UiKit.Tween(0.28f, t =>
            {
                var k = UiKit.Steps(t, 4);
                stage.anchoredPosition = new Vector2(0, 24 * (1 - k));
                clipGroup.alpha = Mathf.Lerp(0.3f, 1, k);
            }));
        }

        public void CloseClipboard()
        {
            EndFlip();
            clipGo.SetActive(false);
        }

        void Relayout()
        {
            if (!clipGo.activeInHierarchy) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(page.Root);
            if (ghost.Root.gameObject.activeSelf) LayoutRebuilder.ForceRebuildLayoutImmediate(ghost.Root);
            LayoutRebuilder.ForceRebuildLayoutImmediate(tabCol);
            LayoutRebuilder.ForceRebuildLayoutImmediate(acts);
            LayoutRebuilder.ForceRebuildLayoutImmediate(testsChip);
            LayoutRebuilder.ForceRebuildLayoutImmediate(warnChip);
        }

        // ---------- 장 넘기기 ----------

        // 앞 장을 한 장 앞(−1) · 뒤(+1)로 (←→ · ↑↓ · 튕기기). 끝 장에서 멈춘다
        public void TurnSheet(int dir) => ShowSheet(front + dir);

        // i 번째 업체의 장을 앞으로 (탭 누르기)
        public void ShowSheet(int i)
        {
            if (!ClipboardOpen || shownRound == null) return;
            i = Mathf.Clamp(i, 0, shownRound.Vendors.Count - 1);
            if (i == front) return;
            var from = front;
            front = i;
            FillTabs();
            Flip(from, i);
        }

        // from 장에서 to 장으로 넘긴다. 다음 장(뒤 번호): 지금 종이가 귀퉁이부터 접혀 집게 너머로 넘어가고 그 밑에서 다음 장이 드러난다.
        // 앞 장: 넘겼던 종이가 집게 너머에서 되돌아와 펴지며 덮는다. 넘기는 도중에 또 넘기면 남은 움직임을 건너뛰고 새로 넘긴다
        void Flip(int from, int to)
        {
            EndFlip();
            flipTo = to;
            var forward = to > from;
            if (forward)
            {
                FillSheet(ghost, from);     // 넘어가는 종이 = 지금 장, 그 밑(page)은 곧바로 다음 장
                FillSheet(page, to);
            }
            else FillSheet(ghost, to);      // 되돌아오는 종이 = 앞 장, 밑(page)은 다 덮일 때까지 지금 장
            ghost.Root.gameObject.SetActive(true);
            Relayout();
            flipRoutine = StartCoroutine(FlipRoutine(forward));
        }

        IEnumerator FlipRoutine(bool forward)
        {
            var t0 = Time.unscaledTime;
            var shown = -1;
            while (true)
            {
                var el = Time.unscaledTime - t0;
                var frame = Mathf.FloorToInt(el * FlipFps);         // 초당 30장만 그린다 (사용자 확정값)
                var t = el >= FlipTime ? 1 : Mathf.Min(1, frame / FlipFps / FlipTime);
                if (frame != shown || t >= 1)
                {
                    shown = frame;
                    var u = Ease(t);
                    DrawFold(KeyAt(forward ? u : 1 - u));
                }
                if (el >= FlipTime) break;
                yield return null;
            }
            flipRoutine = null;
            EndFlip();
        }

        // 넘기기를 끝낸다 (도중이면 남은 움직임을 건너뛴다): 밑 종이를 넘긴 장으로, 얹은 종이 · 그림자 · 뒷면을 걷는다
        void EndFlip()
        {
            if (flipRoutine != null) { StopCoroutine(flipRoutine); flipRoutine = null; }
            if (ghost == null || !ghost.Root.gameObject.activeSelf) return;
            ghost.Root.gameObject.SetActive(false);
            ghost.Paper.SetRect(PaperW, PaperH);
            foldShade.SetPoints(None);
            foldBack.SetPoints(None);
            foldCrease.SetPoints(None);
            if (shownRound != null) FillSheet(page, flipTo);
            Relayout();
        }

        static readonly List<Vector2> None = new List<Vector2>();

        // 천천히 시작해 빨라졌다가 천천히 끝난다 (3차)
        static float Ease(float t) => t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;

        // 넘김 진행 u (0 = 놓인 종이, 1 = 집게 너머로 넘어감)의 접힌 선: (오른쪽 끝 높이 Y, 기울기 S). 키 값 사이는 곧게 잇는다
        static Vector2 KeyAt(float u)
        {
            var n = FlipKeys.Length - 1;
            var x = Mathf.Clamp(u, 0, 1) * n;
            var k = Mathf.Min(n - 1, Mathf.FloorToInt(x));
            var v = Vector2.Lerp(FlipKeys[k], FlipKeys[k + 1], x - k);
            return new Vector2(PaperH * (1 - v.x), v.y);
        }

        readonly List<Vector2> keepPoly = new List<Vector2>(8), liftPoly = new List<Vector2>(8), flapPoly = new List<Vector2>(8),
            creasePoly = new List<Vector2>(8), shadePoly = new List<Vector2>(8), tmpPoly = new List<Vector2>(8);

        // 평면 접기: 접힌 선 위쪽은 종이에 남고(ghost 마스크), 아래쪽(들린 부분)은 그 선에 대해 뒤집어 뒷면으로 그린다.
        // 접힌 자리 1도트는 진하게, 드러난 종이의 접힌 선 바로 아래 3도트에는 그림자
        void DrawFold(Vector2 fold)
        {
            float Y = fold.x, s = fold.y, W = PaperW, H = PaperH;
            float F(Vector2 p) => p.y - (Y + s * (W - p.x));       // > 0 이면 들린 쪽
            Rect(tmpPoly, W, H);
            ClipHalf(tmpPoly, F, false, keepPoly);
            ClipHalf(tmpPoly, F, true, liftPoly);
            flapPoly.Clear();
            var c = -(Y + s * W);
            var dd = s * s + 1;
            foreach (var p in liftPoly)
            {
                var d = (s * p.x + p.y + c) / dd;
                flapPoly.Add(new Vector2(p.x - 2 * s * d, p.y - 2 * d));
            }
            ClipHalf(flapPoly, p => F(p) + ArtScale * 1.05f, true, creasePoly);
            ClipHalf(liftPoly, p => ArtScale * 3 - F(p), true, shadePoly);
            ghost.Paper.SetPoints(keepPoly.Count >= 3 ? keepPoly : None);
            foldBack.SetPoints(flapPoly.Count >= 3 ? flapPoly : None);
            foldCrease.SetPoints(creasePoly.Count >= 3 ? creasePoly : None);
            foldShade.SetPoints(shadePoly.Count >= 3 ? shadePoly : None);
        }

        static void Rect(List<Vector2> into, float w, float h)
        {
            into.Clear();
            into.Add(new Vector2(0, 0));
            into.Add(new Vector2(w, 0));
            into.Add(new Vector2(w, h));
            into.Add(new Vector2(0, h));
        }

        // 볼록 다각형을 반평면 하나로 자른다 (Sutherland–Hodgman). keepPositive: f > 0 쪽을 남긴다
        static void ClipHalf(List<Vector2> poly, System.Func<Vector2, float> f, bool keepPositive, List<Vector2> into)
        {
            into.Clear();
            for (var k = 0; k < poly.Count; k++)
            {
                Vector2 a = poly[k], b = poly[(k + 1) % poly.Count];
                float fa = f(a), fb = f(b);
                bool ina = keepPositive ? fa > 0 : fa <= 0, inb = keepPositive ? fb > 0 : fb <= 0;
                if (ina) into.Add(a);
                if (ina != inb) into.Add(a + (b - a) * (fa / (fa - fb)));
            }
        }

        // ---------- 채우기 ----------

        // 클립보드 내용을 지금 상태로 채운다. n·of: 오늘 몇 번째 요청서 · 오늘 몇 건, chosen: 고른 업체 번호(없으면 −1), locked: 첫 시험을 시작해 업체를 바꿀 수 없음,
        // aiUses: AI 분석기 오늘 남은 횟수(사지 않았으면 −1, 버튼이 없다), marks: 이 요청서에서 AI 분석기가 표시한 칸.
        // 열 때는 고른 업체(없으면 첫 업체)의 장이 앞, 열린 채 업체를 고르면 그 장으로 넘긴다.
        // 장비가 없는 실험실의 요청서는 맡을 수 없으므로 클립보드는 늘 장비가 있는 방에서 열린다 (T-047 · 11/05 덮개 걷기)
        public void FillClipboard(Round round, int n, int of, int chosen, bool locked, int day, int testsLeft, int testsPerDay, int warnings,
            int aiUses, IReadOnlyList<Finding> marks)
        {
            EndFlip();      // 넘기는 도중에 내용이 바뀌면(AI 분석 등) 남은 움직임은 건너뛴다
            var opening = !ClipboardOpen;
            var turnFrom = -1;
            if (opening) front = chosen >= 0 ? chosen : 0;
            else if (chosen >= 0 && chosen != shownChosen && chosen != front) { turnFrom = front; front = chosen; }
            shownRound = round;
            shownChosen = chosen;
            shownLocked = locked;
            shownMarks = marks;

            var practice = hud.Practice;    // 0일차: 시험 횟수·경고가 쌓이지 않아 "—", 함정 체크리스트와 "남은 시험 −1" 줄이 없다 (시안 4판)
            FillCommon(page, round, n, of, day, practice);
            FillCommon(ghost, round, n, of, day, practice);
            clipTests.text = practice ? "—" : $"{testsLeft}/{testsPerDay}회";
            clipTests.color = practice || testsLeft > 0 ? UiKit.Accent : UiKit.Fail;
            clipWarn.text = practice ? "—" : RoomUI.Dots(warnings, UiKit.PanelInk);
            clipWarn.color = practice ? UiKit.Accent : UiKit.PanelInk;
            testRule.SetActive(!practice);

            aiButton.gameObject.SetActive(aiUses >= 0);
            aiButton.interactable = aiUses > 0;
            aiText.text = aiUses > 0 ? $"AI 분석 · 남은 {aiUses}회" + Key("A") : "AI 분석 · 오늘 끝";
            approve.interactable = chosen >= 0;
            approveText.text = chosen >= 0 ? "시험 없이 승인" + Key("0") : "업체를 먼저 고르세요";

            // 시험하기: 업체를 고르고 남은 시험이 있으면 강조색 주 버튼. 아니면 흐리게 두되 눌리기는 한다 — 누르면 왜 못 하는지 알려 준다 (LabRoom.TestFromClipboard)
            var canTest = chosen >= 0 && (testsLeft > 0 || practice);
            ((Image)testButton.targetGraphic).color = canTest ? UiKit.Accent : UiKit.Panel;
            testText.color = canTest ? UiKit.AccentInk : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            testText.text = "시험하기" + (canTest ? Key("Enter") : "");

            FillTabs();
            if (turnFrom >= 0) Flip(turnFrom, front);       // 열린 채 고르면(1 · 2 · 3 포함) 그 장으로 넘긴다
            else
            {
                FillSheet(page, front);
                Relayout();
            }
        }

        // 종이마다 같은 것: 오늘 n/m건 · 요청서 요약 · 함정 체크리스트
        static void FillCommon(PageView p, Round round, int n, int of, int day, bool practice)
        {
            var spec = round.Spec;
            p.Count.text = $"오늘 {n}/{of}건";
            p.Name.text = spec.Buy;
            p.Budget.text = Rules.Won(spec.Budget);
            p.Criterion.text = KeepUnit(spec.Criterion);
            p.CheckBar.SetActive(!practice);
            p.CheckDay.text = $"{day}일차까지";
            RoomUI.Clear(p.Checks);
            for (var i = 0; i < TrapChecks.Length; i++)
                if (Campaign.IssueDay[i] <= day) Check(p.Checks, TrapChecks[i]);
        }

        // 종이 한 장의 업체 서류 (f 번째 업체)
        void FillSheet(PageView p, int f)
        {
            var round = shownRound;
            var v = round.Vendors[f];
            var picked = f == shownChosen;
            p.SheetFill.color = picked ? ChosenFill : CbPaper;
            p.VName.text = v.Name;
            p.VNth.text = $"{f + 1}/{round.Vendors.Count}";
            p.Stamp.SetActive(picked);

            p.Pick.interactable = picked || !shownLocked;     // 고른 업체 버튼은 흐려지지 않게 둔다 (눌러도 아무 일 없음)
            p.PickImg.color = picked ? UiKit.Accent : UiKit.Panel;
            p.PickText.color = picked ? UiKit.AccentInk : UiKit.PanelInk;
            p.PickText.text = picked ? "선정한 업체" : shownLocked ? "바꿀 수 없어요"
                : (shownChosen >= 0 ? "이 업체로 바꾸기" : "이 업체 선정") + Key((f + 1).ToString());

            // 값은 한 줄씩 — 입찰가 오른쪽에 예정가격 대비 %(숫자만, 흐린 색)
            p.RowValue[0].text = Rules.Won(v.Bid);
            p.BidRate.text = $"{v.Rate * 100:F1}%";
            p.RowValue[1].text = Rules.FormatPerf(v.Claim, round.Spec);
            p.RowValue[2].text = v.Factory ? "직접생산 (자체 공장)" : "유통 (외부 제품 구매)";
            p.RowValue[3].text = v.Accident ? $"1건 (2026년 {v.AccidentMonth}월)" : "없음";
            p.RowValue[4].text = $"{v.Record}건";
            p.RowValue[5].text = v.Terminal;

            // AI 분석기 (옛 씬 LabUI 와 같은 동작): 표시한 줄을 주황으로 칠하고 줄 이름 아래에 이유. 뒤쪽 장의 표시는 탭의 "AI 표시" 꼬리표가 알린다
            for (var k = 0; k < p.RowFill.Length; k++)
            {
                p.RowFill[k].color = new Color(0, 0, 0, 0);
                p.RowNote[k].gameObject.SetActive(false);
            }
            foreach (var m in shownMarks)
            {
                if (m.Vendor != f) continue;
                p.RowFill[m.Row].color = Suspicious;
                p.RowNote[m.Row].text = $"AI · {m.Note}";
                p.RowNote[m.Row].gameObject.SetActive(true);
            }
        }

        void FillTabs()
        {
            var round = shownRound;
            for (var i = 0; i < tabs.Length; i++)
            {
                var t = tabs[i];
                t.Plate.gameObject.SetActive(i < round.Vendors.Count);
                if (i >= round.Vendors.Count) continue;
                var v = round.Vendors[i];
                t.Plate.color = i == front ? CbPaper : i == shownChosen ? ChosenTab : UiKit.Rule;
                t.Name.text = v.Name;
                t.Pct.text = $"{v.Rate * 100:F1}%";
                t.Chosen.SetActive(i == shownChosen);
                var ai = false;
                foreach (var m in shownMarks) ai |= m.Vendor == i;
                t.Ai.SetActive(ai);
            }
        }

        // 좁은 칸에서 수치와 단위가 갈라지지 않게 ("24 MPa" · "90 kN" · "100 cm" — 시안 .nw). 줄은 그 앞 띄어쓰기에서 바뀐다
        static string KeepUnit(string s) => s.Replace(" MPa", " MPa").Replace(" kN", " kN").Replace(" cm", " cm");

        // 함정 체크리스트 한 줄 (시안 .checks li): 22px 네모 칸(4px 선) · 항목
        static void Check(Component parent, string text)
        {
            var row = UiKit.Node("Check", parent);
            UiKit.HStack(row, 12, null, TextAnchor.UpperLeft);
            var slot = UiKit.Node("Box", row);
            UiKit.VStack(slot, 0, new RectOffset(0, 0, 7, 0));
            UiKit.Size(slot, prefW: 22, flexW: 0, minW: 22);     // 세로 묶음의 늘리기(1)가 항목 글자 폭을 반으로 나눠 갖지 않게
            UiKit.Size(UiKit.Ring("Box", slot, UiKit.PaperInk, 4), prefW: 22, prefH: 22, minW: 22, minH: 22);
            UiKit.Size(UiKit.Text(row, text, TextRole.Body, UiKit.PaperInk), prefW: 0, flexW: 1);
        }

        // 0일차 가리킴 표시가 감쌀 자리 (DayZero) — 늘 보이는 종이(page)의 것
        public void AddPart(Part p, List<RectTransform> into)
        {
            switch (p)
            {
                case Part.Name: case Part.Budget: case Part.Criterion: into.Add(page.Sums[(int)p]); break;
                case Part.Status: into.Add(testsChip); break;
                case Part.Warn: into.Add(warnChip); break;
                case Part.PickRow: into.Add((RectTransform)page.Pick.transform); break;
                case Part.Approve: into.Add((RectTransform)approve.transform); break;
                case Part.Test: into.Add((RectTransform)testButton.transform); break;
                case Part.Tabs:
                    foreach (var t in tabs) if (t.Plate.gameObject.activeSelf) into.Add(t.Plate.rectTransform);
                    break;
                default: into.Add(page.RowFill[p - Part.Bid].rectTransform); break;
            }
        }
    }
}
