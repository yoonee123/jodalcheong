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
    // 앞 장은 탭 누르기 · ←→(↑↓) · 클립보드를 옆으로 튕기기로 바꾸고, 업체를 고르면 그 장이 앞으로 온다. 장을 바꾸면 집게가 들리고 지금 종이가 집게 밑을 지나 위로 빠진 뒤
    // 다음 종이가 내려와 집게에 물린다 (11/06 통합 중 사용자 결정 — 효과 초안 6안 "집게째 위로", 1.02초 · 40fps. 아래 "종이 갈아 끼우기")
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
        static readonly RectInt ClipDots = new RectInt(36, 12, 52, 13);     // 종이에 걸친 집게 물림쇠 (도트 36~87 × 12~24) — 종이를 그 위에 그리므로 집게를 떼어 다시 얹는다
        // 종이 위 끝보다 위의 집게 고리 · 가로대 (도트 줄 0~11): 줄마다 집게가 차지한 x 처음~끝. 갈아 끼울 때 종이가 이 밑으로 빠지고 들어온다.
        // 판 테두리 · 종이 테두리와 같은 색 칸이 있어 그림에서 가르지 못하므로 적어 둔다 (물림쇠는 종이 색이 아닌 칸으로 가른다)
        static readonly Vector2Int[] ClipTopSpans =
        {
            new Vector2Int(58, 65), new Vector2Int(57, 66),
            new Vector2Int(56, 67), new Vector2Int(56, 67), new Vector2Int(56, 67), new Vector2Int(56, 67), new Vector2Int(56, 67), new Vector2Int(56, 67),
            new Vector2Int(43, 80), new Vector2Int(43, 80), new Vector2Int(43, 80), new Vector2Int(43, 80),
        };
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

        // ---- 종이 갈아 끼우기 (11/06 사용자 결정: 효과 초안 1안을 고친 6안 "집게째 위로" · 40fps — 초안 아티팩트 "업체 장 넘김 효과") ----
        // ① 집게 물림쇠가 2도트 들린다 ② 지금 종이가 점점 빨라지며 위로 빠지고 흐려진다 ③ 다음 종이가 위에서 내려와 천천히 자리를 잡는다 ④ 물림쇠가 닫히며 1도트 눌렸다 돌아온다.
        // 집게(고리 · 가로대 · 물림쇠)는 늘 종이 위 — 종이가 집게 밑을 지나간다 (1안은 물림쇠만 위라 빠지는 종이가 고리 · 가로대를 덮었다, 사용자 "연결부가 보이는게 별로").
        // 단계마다 (시간 초, 키 값 px — 위가 −). 시간은 사용자가 "두 배로" 뒤 "딱 그 중간으로" 맞춘 값 (모두 1.02초). 초당 40장만 그린다 (사용자 확정값)
        const float SwapFps = 40;
        const float ClipUpTime = 0.18f, PaperOutTime = 0.33f, PaperInTime = 0.33f, ClipDownTime = 0.18f;
        static readonly float[] ClipUpKeys = { 0, -6, -12 }, PaperOutKeys = { 0, -48, -150, -330 }, PaperInKeys = { -330, -300, -120, -24, 0 }, ClipDownKeys = { -12, 6, 0 };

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

        // 맨 위 종이 한 장 (제목 줄 · 요약 · 업체 서류 · 함정 체크리스트). 갈아 끼울 때 통째로 위로 빠졌다 내려온다
        sealed class PageView
        {
            public RectTransform Root, Checks;
            public CanvasGroup Group;
            public Vector2 Home;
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
        RectTransform stage, board, tabCol, acts, testsChip, warnChip, clipJaw;
        Vector2 clipJawHome;
        Text clipTests, clipWarn, approveText, aiText, testText;
        GameObject testRule;
        PageView page;
        VendorTab[] tabs;
        Button approve, aiButton, testButton;
        Coroutine clipRoutine, swapRoutine;
        int swapTo = -1;        // 갈아 끼우는 중인 장 (−1 이면 아님)
        bool swapped;           // 그 장 내용을 종이에 이미 채웠다

        // 지금 채운 상태 (앞 장을 바꿀 때 다시 그린다)
        Round shownRound;
        int shownChosen = -1, front;
        bool shownLocked;
        IReadOnlyList<Finding> shownMarks;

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

        // 클립보드 판 그림 · 맨 위 종이 · 그 위에 다시 얹는 집게 · 집게 양옆 칩 (아래 → 위 순서)
        void BuildBoard(Vector2 size)
        {
            board = TopLeft(UiKit.Node("Board", stage), BoardX, BoardY, size.x, size.y);
            var art = UiKit.Box("Art", board, Color.white, raycast: true);
            UiKit.Stretch(art.rectTransform);
            if (clipboardArt != null)
                art.sprite = Sprite.Create(clipboardArt, new Rect(0, 0, clipboardArt.width, clipboardArt.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            else
            {
                // 그림이 없을 때: 같은 크기의 갈색 판 + 종이 (자리를 지키는 대체 그림)
                art.color = RoomUI.BoxEdge;
                TopLeft(UiKit.Box("Paper Fallback", board, CbPaper).rectTransform, PaperDots.x * ArtScale, PaperDots.y * ArtScale, PaperDots.width * ArtScale, PaperDots.height * ArtScale);
            }
            // 클립보드를 옆으로 튕기면 장이 넘어간다 (P01 묶음과 같은 손맛)
            var flick = art.gameObject.AddComponent<SheetFlick>();
            flick.Scale = () => hud.Scale;
            flick.Flicked += TurnSheet;

            page = BuildPage();
            BuildClip();

            // 집게 양옆 빈자리: 남은 시험(9) · 경고(10) 작은 어두운 칩
            var px = PaperDots.x * ArtScale;
            var py = PaperDots.y * ArtScale;
            clipTests = Chip(px + ZoneLeftX, py + ZoneY, ZoneLeftW, "남은 시험", out testsChip);
            clipWarn = Chip(px + ZoneRightX, py + ZoneY, ZoneRightW, "경고", out warnChip);
        }

        // 집게를 그림에서 떼어 종이 위에 다시 얹는다 — 고리 · 가로대(가만히)와 그 위의 물림쇠(갈아 끼울 때 들렸다 닫힌다).
        // 종이가 집게 전체의 밑으로 지나가므로 빠지고 들어오는 종이가 집게를 가르지 않는다. 그림을 읽지 못하면 얹지 않는다 (종이가 집게 아래쪽을 덮어 보인다)
        void BuildClip()
        {
            if (clipboardArt == null) return;
            Color32[] src;
            try { src = clipboardArt.GetPixels32(); }
            catch (UnityException) { return; }      // Read/Write 가 꺼진 그림
            var top = new RectInt(ClipDots.x, 0, ClipDots.width, ClipTopSpans.Length);
            ClipPiece("Clip Top", src, top, y => ClipTopSpans[y]);
            clipJaw = ClipPiece("Clip Jaw", src, ClipDots, y => PaperlessSpan(src, y));
            clipJawHome = clipJaw.anchoredPosition;
        }

        // 그림의 dots 칸을 떼어 판 위 같은 자리에 얹는다. 줄마다 span(그림 줄) 의 x 처음~끝(도트) 밖은 비운다
        RectTransform ClipPiece(string name, Color32[] src, RectInt dots, System.Func<int, Vector2Int> span)
        {
            int w = dots.width, h = dots.height, aw = clipboardArt.width, ah = clipboardArt.height;
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var row = (ah - 1 - (dots.y + y)) * aw + dots.x;       // 텍스처는 아래 줄이 0
                var s = span(dots.y + y);
                for (var x = 0; x < w; x++)
                {
                    var c = src[row + x];
                    if (dots.x + x < s.x || dots.x + x > s.y) c.a = 0;
                    px[(h - 1 - y) * w + x] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Clipboard " + name };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var img = UiKit.Box(name, board, Color.white);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            return TopLeft(img.rectTransform, dots.x * ArtScale, dots.y * ArtScale, w * ArtScale, h * ArtScale);
        }

        // 종이에 걸친 줄 y 에서 집게 칸: 물림쇠 자리 안 종이 색이 아닌 칸의 처음~끝 (없으면 빈 줄)
        Vector2Int PaperlessSpan(Color32[] src, int y)
        {
            var row = (clipboardArt.height - 1 - y) * clipboardArt.width;
            int a = -1, b = -2;
            for (var x = ClipDots.x; x < ClipDots.xMax; x++)
                if (!SameColor(src[row + x], ArtPaper)) { if (a < 0) a = x; b = x; }
            return new Vector2Int(a, b);
        }

        static bool SameColor(Color32 a, Color32 b) => a.a > 0 && a.r == b.r && a.g == b.g && a.b == b.b;

        // 맨 위 종이 (종이 색 바탕 — 위로 빠질 때 판 · 방을 가린다)
        PageView BuildPage()
        {
            var bg = UiKit.Box("Paper", board, CbPaper);
            var p = new PageView { Root = TopLeft(bg.rectTransform, PaperDots.x * ArtScale, PaperDots.y * ArtScale, PaperDots.width * ArtScale, PaperDots.height * ArtScale) };
            p.Home = p.Root.anchoredPosition;
            p.Group = bg.gameObject.AddComponent<CanvasGroup>();
            UiKit.VStack(bg, 10, new RectOffset(0, 0, (int)PaperTop, (int)PaperBottom));

            // 제목 줄: "업체 선정서"(제목) 왼쪽 · "오늘 n/m건" 칩 오른쪽
            var title = UiKit.Node("Title", Side(bg));
            UiKit.HStack(title, 16, null, TextAnchor.MiddleLeft);
            UiKit.Size(title, minH: 52);
            UiKit.Text(title, "업체 선정서", TextRole.Heading, UiKit.PaperInk).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Spacer(title);
            var count = UiKit.Plate("Count", title, UiKit.Panel, 3, 0);
            UiKit.HStack(count, 0, new RectOffset(14 + 3, 14 + 3, 6 + 3, 6 + 3), TextAnchor.MiddleCenter);     // 시안 안쪽 여백 + 테두리 3
            p.Count = UiKit.Text(count, "", TextRole.Label, UiKit.Accent, TextAnchor.MiddleCenter);
            p.Count.horizontalOverflow = HorizontalWrapMode.Overflow;

            BuildSummary(p, Side(bg));
            BuildSheet(p, Side(bg));

            // 함정 체크리스트: 업체 서류와 같은 상자(4px 테두리 · 갈색 머리) — 요청서 요약 · 업체 서류와 좌우 끝을 맞춘다
            // (11/06 사용자 "함정 체크리스트 UI도 업체 UI박스처럼 박스형태로 바꿔 상단 UI하고 가로 정렬 맞게" — 시안 B 는 종이 폭 전체 칸 띠 + 항목). 0일차는 함정이 없어 뺀다
            var side = Side(bg);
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
        void BuildSheet(PageView p, Component parent)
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
            p.Pick.onClick.AddListener(() => PickVendor?.Invoke(front));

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
            EndSwap();
            Sfx.Play("ui.paper");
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
            EndSwap();
            clipGo.SetActive(false);
        }

        void Relayout()
        {
            if (!clipGo.activeInHierarchy) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(page.Root);
            LayoutRebuilder.ForceRebuildLayoutImmediate(tabCol);
            LayoutRebuilder.ForceRebuildLayoutImmediate(acts);
            LayoutRebuilder.ForceRebuildLayoutImmediate(testsChip);
            LayoutRebuilder.ForceRebuildLayoutImmediate(warnChip);
        }

        // ---------- 장 넘기기 (종이 갈아 끼우기) ----------

        // 앞 장을 한 장 앞(−1) · 뒤(+1)로 (←→ · ↑↓ · 튕기기). 끝 장에서 멈춘다
        public void TurnSheet(int dir) => ShowSheet(front + dir);

        // i 번째 업체의 장을 앞으로 (탭 누르기)
        public void ShowSheet(int i)
        {
            if (!ClipboardOpen || shownRound == null) return;
            i = Mathf.Clamp(i, 0, shownRound.Vendors.Count - 1);
            if (i == front) return;
            front = i;
            Sfx.Play("ui.click");     // 업체 장 넘김 — 딸깍 (11/10 사용자 3층 3차, 전 종이 소리)
            FillTabs();
            Swap(i);
        }

        // 종이를 to 번째 업체의 장으로 갈아 끼운다 (앞 장 · 뒤 장 모두 같은 모습). 갈아 끼우는 도중에 또 넘기면 남은 움직임을 건너뛰고 새로 시작한다
        void Swap(int to)
        {
            EndSwap();
            swapTo = to;
            swapped = false;
            swapRoutine = StartCoroutine(SwapRoutine());
        }

        IEnumerator SwapRoutine()
        {
            var total = ClipUpTime + PaperOutTime + PaperInTime + ClipDownTime;
            var t0 = Time.unscaledTime;
            var shown = -1;
            while (true)
            {
                var el = Time.unscaledTime - t0;
                var frame = Mathf.FloorToInt(el * SwapFps);         // 초당 40장만 그린다 (사용자 확정값)
                if (frame != shown || el >= total)
                {
                    shown = frame;
                    PoseSwap(el >= total ? total : frame / SwapFps);
                }
                if (el >= total) break;
                yield return null;
            }
            swapRoutine = null;
            EndSwap();
        }

        // 갈아 끼우기 시작에서 t 초 뒤의 모습
        void PoseSwap(float t)
        {
            float clipY = 0, paperY = 0, alpha = 1;
            if (t < ClipUpTime) clipY = Keys(ClipUpKeys, EaseOut(t / ClipUpTime));                     // ① 집게가 들린다
            else if ((t -= ClipUpTime) < PaperOutTime)                                                    // ② 지금 종이가 위로 빠진다
            {
                clipY = ClipUpKeys[ClipUpKeys.Length - 1];
                paperY = Keys(PaperOutKeys, EaseIn(t / PaperOutTime));
                alpha = 1 - 0.5f * Mathf.Clamp01((-paperY - 150) / 180);
            }
            else if ((t -= PaperOutTime) < PaperInTime)                                                    // ③ 다음 종이가 내려와 자리를 잡는다
            {
                PutNext();
                clipY = ClipUpKeys[ClipUpKeys.Length - 1];
                paperY = Keys(PaperInKeys, EaseOut(t / PaperInTime));
            }
            else                                                                                           // ④ 집게가 닫히며 1도트 눌린다
            {
                PutNext();
                clipY = Keys(ClipDownKeys, EaseOut(Mathf.Clamp01((t - PaperInTime) / ClipDownTime)));
            }
            page.Root.anchoredPosition = page.Home + new Vector2(0, -paperY);
            page.Group.alpha = alpha;
            if (clipJaw != null) clipJaw.anchoredPosition = clipJawHome + new Vector2(0, -clipY);
        }

        // 종이에 다음 장 내용을 채운다 (빠져나간 뒤 한 번)
        void PutNext()
        {
            if (swapped) return;
            swapped = true;
            FillSheet(page, swapTo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(page.Root);
        }

        // 갈아 끼우기를 끝낸다 (도중이면 남은 움직임을 건너뛴다): 종이를 넘긴 장으로 채우고 제자리에
        void EndSwap()
        {
            if (swapRoutine != null) { StopCoroutine(swapRoutine); swapRoutine = null; }
            if (page == null || swapTo < 0) return;
            if (shownRound != null) PutNext();      // 아직 빠지는 중이었으면 여기서 다음 장으로
            swapTo = -1;
            page.Root.anchoredPosition = page.Home;
            page.Group.alpha = 1;
            if (clipJaw != null) clipJaw.anchoredPosition = clipJawHome;
        }

        // 키 값 사이를 곧게 잇는다 (u 0~1)
        static float Keys(float[] keys, float u)
        {
            var n = keys.Length - 1;
            var x = Mathf.Clamp01(u) * n;
            var k = Mathf.Min(n - 1, Mathf.FloorToInt(x));
            return Mathf.Lerp(keys[k], keys[k + 1], x - k);
        }

        static float EaseOut(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
        static float EaseIn(float t) => Mathf.Pow(Mathf.Clamp01(t), 3);

        // ---------- 채우기 ----------

        // 클립보드 내용을 지금 상태로 채운다. n·of: 오늘 몇 번째 요청서 · 오늘 몇 건, chosen: 고른 업체 번호(없으면 −1), locked: 첫 시험을 시작해 업체를 바꿀 수 없음,
        // aiUses: AI 분석기 오늘 남은 횟수(사지 않았으면 −1, 버튼이 없다), marks: 이 요청서에서 AI 분석기가 표시한 칸.
        // 열 때는 고른 업체(없으면 첫 업체)의 장이 앞, 열린 채 업체를 고르면 그 장으로 갈아 끼운다.
        // 장비가 없는 실험실의 요청서는 맡을 수 없으므로 클립보드는 늘 장비가 있는 방에서 열린다 (T-047 · 11/05 덮개 걷기)
        public void FillClipboard(Round round, int n, int of, int chosen, bool locked, int day, int testsLeft, int testsPerDay, int warnings,
            int aiUses, IReadOnlyList<Finding> marks)
        {
            EndSwap();      // 갈아 끼우는 도중에 내용이 바뀌면(AI 분석 등) 남은 움직임은 건너뛴다
            var opening = !ClipboardOpen;
            var turn = false;
            if (opening) front = chosen >= 0 ? chosen : 0;
            else if (chosen >= 0 && chosen != shownChosen && chosen != front) { front = chosen; turn = true; }
            shownRound = round;
            shownChosen = chosen;
            shownLocked = locked;
            shownMarks = marks;

            var practice = hud.Practice;    // 0일차: 시험 횟수·경고가 쌓이지 않아 "—", 함정 체크리스트와 "남은 시험 −1" 줄이 없다 (시안 4판)
            FillCommon(page, round, n, of, day, practice);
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
            if (turn) Swap(front);      // 열린 채 고르면(1 · 2 · 3 포함) 그 장으로 갈아 끼운다
            else FillSheet(page, front);
            Relayout();
        }

        // 오늘 n/m건 · 요청서 요약 · 함정 체크리스트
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

        // 종이의 업체 서류 (f 번째 업체)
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

        // 0일차 가리킴 표시가 감쌀 자리 (DayZero)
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
