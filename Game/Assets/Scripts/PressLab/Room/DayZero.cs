using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // 0일차 품질검사 연수 (T-045 — GameDesign 3.10, Screens 2.6). 대사 · 넘어가는 입력 · 입력 표시 · 가리킴 표시는 디자인 시안 4판
    // (Prototypes/screens/S01-P05-D0_title-tutorial.html 의 LINES · HINTS)을 그대로 옮기고, 통합 지시서 1-2 의 4 대로 시안 대사 12 를 둘로 나눴다 —
    // 업체 선정서의 "시험하기"는 창만 닫고(12), 감개 앞으로 걸어가 [E](12a) (11/03 사용자, Labs PR #80). 안내 캐릭터는 나르미(1-2 의 3).
    // 방·창·시험은 1~5일차 것을 그대로 쓰고 대화창(RoomUI.Tutorial)만 위에 얹는다. 줄마다:
    //  - 넘기는 줄은 누르기(대화창·방) · Enter · Space 로 다음 줄 (글자가 다 안 나왔으면 먼저 다 보인다)
    //  - 입력을 배우는 줄은 그 입력이 일어나야 넘어간다 — 방·창의 상태를 매 프레임 보고 안다 (팩스 범위에 섰다, P01 이 열렸다 …)
    //  - 그 줄이 쓰게 하는 것(Allow)만 된다. 방·창은 RoomGame.Lets 로 묻고, 막히면 대화창을 0.3초 흔든다 (Nudge)
    // 점수·수수료·경고·시험 횟수는 쌓이지 않는다 (Career.Practice · RoomGame.Judge). 판정서(P03)가 떠 있는 동안은 대화창을 숨긴다.
    // 규격 띠를 세 번 놓쳐(낮게든 넘겨서든 — 11/06 T-053) 시험 실패가 되면 "시험 실패" 대신 갈래 줄 → 새 안전모로 당기기 줄부터 (11/03 브레인 결정)
    public sealed class DayZero
    {
        public enum Need { Next, NearFax, UseFax, Flip, Take, CloseRequest, EnterLab, UseClip, Pick, TestButton, UseEquip, Haul, Drop, CloseVerdict, EnterOffice, CloseResult, Finish }

        // 그 줄에서 쓸 수 있는 것. Other 는 0일차에 쓰지 않는 것(책상 · 다른 실험실 문 · 시험 없이 승인 · 클립보드 닫기 · 시험 그만두기 …)이라 늘 막는다.
        // Flip · Take 는 P01 묶음의 장 바꾸기 · 맡기 (11/05)
        [System.Flags]
        public enum Act
        {
            None = 0, Walk = 1, Fax = 2, LabDoor = 4, Clip = 8, Equip = 16, OfficeDoor = 32,
            CloseRequest = 64, Pick = 128, TestButton = 256, Drop = 512, VerdictNext = 1024, ResultOk = 2048, Other = 4096,
            Flip = 8192, Take = 16384,
        }

        public sealed class Line
        {
            public string Id, Text;
            public Need Need;
            public Act Allow;
            public RoomUI.DialogHint Hint;
            public Narumi2D.Pose? Pose;
            public LabRoomUI.Part[][] Marks;    // 가리키는 칸 묶음 (묶음마다 상자 하나, 업체 선정서가 떠 있을 때)
            public RoomUI.ReqPart[][] ReqMarks; // 가리키는 P01 자리 묶음 (구매요청서 묶음이 떠 있을 때 — 11/05)
            public int ShowPage = -1;           // 이 줄로 넘어갈 때 펼칠 묶음의 장 (−1 이면 그대로)
            public bool ResultMark;             // 요청서 결과(P04)가 떠 있을 때 아래 버튼을 가리킨다 (11/05 사용자)
        }

        const float TypeRate = 40;      // 글자 흘림 40 글자/초 (시안 초기값)
        const float ShakeTime = 0.3f;

        // 입력 표시 (시안 HINTS — 12a 감개 줄은 지시서 1-2 의 4)
        static readonly RoomUI.DialogHint WalkHint = new RoomUI.DialogHint { Keys = new[] { "A", "D" }, Main = "걷기", Sub = "또는 바닥 누르기", Touch = "바닥 누르기" };
        static readonly RoomUI.DialogHint FaxHint = new RoomUI.DialogHint { Keys = new[] { "E" }, Main = "받기", Sub = "또는 팩스 누르기", Touch = "팩스 누르기" };
        static readonly RoomUI.DialogHint CloseHint = new RoomUI.DialogHint { Keys = new[] { "Esc" }, Main = "닫기", Sub = "또는 닫기 버튼", Touch = "닫기 누르기" };
        static readonly RoomUI.DialogHint DoorHint = new RoomUI.DialogHint { Keys = new[] { "E" }, Main = "들어가기", Sub = "문 앞에서 · 또는 문 누르기", Touch = "문 누르기" };
        static readonly RoomUI.DialogHint ClipHint = new RoomUI.DialogHint { Keys = new[] { "E" }, Main = "열기", Sub = "또는 클립보드 누르기", Touch = "클립보드 누르기" };
        static readonly RoomUI.DialogHint PickHint = new RoomUI.DialogHint { Main = "‘이 업체 선정’ 누르기", Sub = "", Touch = "‘이 업체 선정’ 누르기" };
        static readonly RoomUI.DialogHint TestHint = new RoomUI.DialogHint { Keys = new[] { "Enter" }, Main = "시험하기", Sub = "또는 시험하기 버튼", Touch = "‘시험하기’ 누르기" };
        static readonly RoomUI.DialogHint EquipHint = new RoomUI.DialogHint { Keys = new[] { "E" }, Main = "시작", Sub = "감개 앞에서 · 또는 감개 누르기", Touch = "감개 누르기" };
        static readonly RoomUI.DialogHint HoldHint = new RoomUI.DialogHint { Keys = new[] { "Space" }, Main = "누르고 있기", Sub = "또는 당기기 버튼", Touch = "당기기 누르고 있기", Hold = true };
        static readonly RoomUI.DialogHint ReleaseHint = new RoomUI.DialogHint { Keys = new[] { "Space" }, Main = "떼기", Sub = "게이지가 규격 띠에 들 때", Touch = "띠에서 손 떼기", Hold = true };
        // result 줄: P04 아래 버튼 글자("하루 정산으로" — 0일차는 그날 마지막 요청서)에 맞춘다 (11/05 사용자 결정, Screens 2.6 — 전 "확인 · 또는 확인 버튼")
        static readonly RoomUI.DialogHint SettleHint = new RoomUI.DialogHint { Keys = new[] { "Enter" }, Main = "하루 정산으로", Sub = "또는 하루 정산으로 버튼", Touch = "하루 정산으로 누르기" };
        // P01 묶음 (11/05): 장 바꾸기는 탭 누르기가 먼저(키는 ↑↓ · ←→ 보조 — 키 모양의 제목 글꼴에 화살표가 없어 다른 방법 줄에 적는다), 맡기는 Enter
        static readonly RoomUI.DialogHint FlipHint = new RoomUI.DialogHint { Main = "탭 누르기", Sub = "또는 ↑↓ 키", Touch = "탭 누르기" };
        static readonly RoomUI.DialogHint TakeHint = new RoomUI.DialogHint { Keys = new[] { "Enter" }, Main = "맡기", Sub = "또는 ‘이 요청서 맡기’", Touch = "‘이 요청서 맡기’ 누르기" };

        static LabRoomUI.Part[][] Mark(params LabRoomUI.Part[][] groups) => groups;
        static LabRoomUI.Part[] G(params LabRoomUI.Part[] parts) => parts;
        static RoomUI.ReqPart[][] Req(params RoomUI.ReqPart[] parts) => new[] { parts };

        // 대사 32 줄 (+갈래 하나). 문구는 시안 초안 그대로, 12 · 12a 는 지시서 초안, 묶음 줄(tabs ~ take)은 11/05 브레인 초안 ⚠
        static readonly Line[] Lines =
        {
            new Line { Id = "hello", Text = "어서 와요. 오늘은 품질검사 연수 날이에요.", Pose = Narumi2D.Pose.Wave },
            new Line { Id = "what", Text = "품질검사는 조달청이 사서 나눠 주는 물품이 기준에 맞는지 직접 시험해 보는 일이에요.", Pose = Narumi2D.Pose.Point },
            new Line { Id = "today", Text = "오늘은 요청서 한 건을 같이 처리해 봐요." },
            new Line { Id = "walk", Text = "먼저 팩스까지 걸어가 볼까요?", Need = Need.NearFax, Allow = Act.Walk | Act.Fax, Hint = WalkHint },
            new Line { Id = "fax", Text = "요청서가 왔어요. 팩스에서 받아 봐요.", Need = Need.UseFax, Allow = Act.Walk | Act.Fax, Hint = FaxHint },
            // 요청서 묶음 (11/05 사용자 "안내가 다 0일차에서 진행됐으면" → 브레인 결정): 넘기기 · 입찰 현황 · 시험 · 긴급 · 맡기
            new Line { Id = "tabs", Text = "요청서가 세 장 왔어요. 오른쪽 탭을 눌러 넘겨 봐요.", Need = Need.Flip, Allow = Act.Flip, Hint = FlipHint,
                ReqMarks = Req(RoomUI.ReqPart.Tabs) },
            new Line { Id = "bids", Text = "입찰 현황을 봐요. 최저가가 너무 낮거나 실적 적은 업체가 많으면, 수수료가 높아도 함정이나 불량이 섞였을 수 있어요.",
                ShowPage = 1, ReqMarks = Req(RoomUI.ReqPart.Bids) },
            new Line { Id = "testWhy", Text = "그런 건 시험으로 확인해야 안전해요. 시험은 하루 횟수가 정해져 있으니, 어느 요청서에 쓸지 생각하며 골라요." },
            new Line { Id = "urgent", Text = "이건 긴급 요청서예요. 수수료가 1.5배예요.", ShowPage = 2, ReqMarks = Req(RoomUI.ReqPart.Urgent) },
            new Line { Id = "urgent2", Text = "대신 시험하면 납기가 늦어 3점을 잃고, 시험 없이 넘겼다가 불량이면 다음 날 사고 벌점이 두 배예요.",
                ReqMarks = Req(RoomUI.ReqPart.Urgent) },
            new Line { Id = "take", Text = "오늘은 연습이니 안전모 요청서를 맡아 봐요.", Need = Need.Take, Allow = Act.Flip | Act.Take, Hint = TakeHint,
                ReqMarks = Req(RoomUI.ReqPart.TakeOrTab) },
            new Line { Id = "p01", Text = "안전모 100개 요청이에요. 아래에 합격기준과 시험할 실험실이 적혀 있어요." },
            new Line { Id = "close", Text = "다 읽었으면 닫아요.", Need = Need.CloseRequest, Allow = Act.CloseRequest, Hint = CloseHint },
            new Line { Id = "toLab", Text = "시험은 낙하실에서 해볼게요. 낙하실 문으로 들어가요.", Need = Need.EnterLab, Allow = Act.Walk | Act.LabDoor, Hint = DoorHint },
            new Line { Id = "lab", Text = "여기가 낙하실이에요. 벽에 걸린 클립보드에서 업체를 골라요.", Need = Need.UseClip, Allow = Act.Walk | Act.Clip, Hint = ClipHint },
            // 업체 선정서 칸 읽기 (4판): 칸마다 뜻을 짚고 그 칸을 가리킨다
            new Line { Id = "sheet1", Text = "맨 위는 요청서 요약이에요. 예정가격은 미리 정해 둔 구매 금액, 합격기준은 시험에서 넘어야 할 선이에요.",
                Marks = Mark(G(LabRoomUI.Part.Name, LabRoomUI.Part.Budget, LabRoomUI.Part.Criterion)) },
            // 세로 클립보드 B 안 (T-051): 남은 시험 · 경고는 집게 양옆 칩 둘, 업체는 한 장씩이라 % 를 견주는 줄 · 장을 넘겨야 하는 줄은 색인 탭도 짚는다
            new Line { Id = "sheet2", Text = "왼쪽 위는 남은 시험 횟수와 경고예요. 연수 날에는 줄거나 쌓이지 않아요.", Marks = Mark(G(LabRoomUI.Part.Status), G(LabRoomUI.Part.Warn)) },
            new Line { Id = "sheet3", Text = "아래는 업체 세 곳의 서류예요. 입찰가는 업체가 써낸 가격이고, %는 예정가격에 견준 비율이에요.",
                Marks = Mark(G(LabRoomUI.Part.Bid), G(LabRoomUI.Part.Tabs)) },
            new Line { Id = "sheet4", Text = "제시 성능은 업체가 서류에 적은 성능, 생산 방식은 직접 만드는지 사다 파는지예요.",
                Marks = Mark(G(LabRoomUI.Part.Perf, LabRoomUI.Part.Make)) },
            new Line { Id = "sheet5", Text = "중대재해는 일하다 난 큰 사고 기록, 납품 실적은 지금까지 납품한 건수, 입찰한 컴퓨터는 입찰서를 낸 컴퓨터예요.",
                Marks = Mark(G(LabRoomUI.Part.Accident, LabRoomUI.Part.Record, LabRoomUI.Part.Computer)) },
            // 고르는 법 (4판): 함정 하나하나의 조건은 말하지 않고 함정 체크리스트(1일차부터)를 가리킨다
            new Line { Id = "how1", Text = "고를 때는 탭으로 장을 넘기며 같은 줄끼리 세 업체를 견줘 봐요. 특히 입찰가·생산 방식·중대재해·입찰한 컴퓨터를 꼼꼼히 봐요.",
                Marks = Mark(G(LabRoomUI.Part.Bid), G(LabRoomUI.Part.Make, LabRoomUI.Part.Accident), G(LabRoomUI.Part.Computer), G(LabRoomUI.Part.Tabs)) },
            new Line { Id = "how2", Text = "서류 아래 함정 체크리스트(1일차부터)에 걸리는 업체는 빼고, 남은 곳 중 입찰가가 가장 싼 곳을 골라요.",
                Marks = Mark(G(LabRoomUI.Part.Bid), G(LabRoomUI.Part.Tabs)) },
            new Line { Id = "how3", Text = "제시 성능은 업체가 적은 값이에요. 합격기준을 넘어도 진짜인지는 시험으로 확인해요.",
                Marks = Mark(G(LabRoomUI.Part.Criterion), G(LabRoomUI.Part.Perf)) },
            new Line { Id = "pick", Text = "오늘은 세 곳 모두 걸리는 데가 없어요. 그중 가장 싼 곳을 골라 보세요.", Need = Need.Pick, Allow = Act.Pick, Hint = PickHint,
                Marks = Mark(G(LabRoomUI.Part.PickRow), G(LabRoomUI.Part.Tabs)) },
            // 11/17 사용자 3층 2차 "시험 없이 승인하는 버튼도 있어요. 하이라이팅 다시 추가하고, 뒤에 오늘은 시험해봐요 문장 빼기" (T-070 — 1차에서 뺀 가리킴을 되돌리고 뒷문장을 뺐다)
            new Line { Id = "approve", Text = "시험 없이 바로 승인하는 버튼도 있어요.", Allow = Act.Pick, Marks = Mark(G(LabRoomUI.Part.Approve)) },
            // 12 · 12a (지시서 1-2 의 4): 시험하기는 창만 닫는다 — 감개까지는 직접 걸어간다
            new Line { Id = "testBtn", Text = "‘시험하기’를 누르면 창이 닫혀요.", Need = Need.TestButton, Allow = Act.TestButton | Act.Pick, Hint = TestHint,
                Marks = Mark(G(LabRoomUI.Part.Test)) },
            new Line { Id = "toEquip", Text = "감개 앞으로 가서 시험을 시작해요.", Need = Need.UseEquip, Allow = Act.Walk | Act.Equip, Hint = EquipHint },
            new Line { Id = "hold", Text = "당기기를 누르고 있으면 추가 올라가요.", Need = Need.Haul, Allow = Act.Drop, Hint = HoldHint },
            new Line { Id = "release", Text = "규격 띠에서 손을 떼요. 넘기면 금이 가요.", Need = Need.Drop, Allow = Act.Drop, Hint = ReleaseHint },
            // 판정서(P03)가 떠 있는 동안은 대화창을 숨기고 그 다음만 기다린다 (11/03 브레인 결정)
            new Line { Id = "judge", Text = "", Need = Need.CloseVerdict, Allow = Act.VerdictNext },
            new Line { Id = "back", Text = "합격이에요! 이제 사무실로 돌아가요.", Need = Need.EnterOffice, Allow = Act.Walk | Act.OfficeDoor, Hint = DoorHint, Pose = Narumi2D.Pose.Joy },
            new Line { Id = "result", Text = "1일차부터는 여기서 점수와 수수료가 쌓여요.", Need = Need.CloseResult, Allow = Act.ResultOk, Hint = SettleHint,     // 11/05 사용자 확정값 (전 "실제 업무라면 …")
                ResultMark = true },
            new Line { Id = "end", Text = "오늘 연수는 여기까지예요. 내일부터는 혼자 해 봐요.", Need = Need.Finish, Pose = Narumi2D.Pose.Wave },
        };

        // 갈래: 규격 띠를 세 번 놓쳐 시험 실패가 됐을 때 (넘기면 새 안전모로 hold 줄부터)
        static readonly Line Retry = new Line { Id = "retry", Text = "괜찮아요. 새 안전모로 다시 해 봐요." };

        readonly RoomGame game;
        int index;
        int flipFrom;       // 장 바꾸기 줄에 들어올 때 펼쳐 있던 장
        bool retry;
        float typed, shake;
        List<RectTransform>[] marks;

        public DayZero(RoomGame game) => this.game = game;

        public Line Current => retry ? Retry : Lines[index];
        public int Index => index;
        public bool Retrying => retry;
        public static int Count => Lines.Length;
        public bool Typing => typed < Current.Text.Length;

        RoomUI Hud => game.Hud;
        LabRoom Lab => game.ActiveLab;

        // ---------- 흐름 ----------

        public void Begin()
        {
            retry = false;
            shake = 0;
            Go(0);
        }

        void Go(int i)
        {
            index = i;
            typed = 0;
            marks = null;
            // 걷기 줄에서 팩스가 울린다 (시안 walk 줄의 enter)
            if (Current.Id == "walk" && game.Now == RoomGame.Step.Waiting) game.NextRequest();
            if (Current.Need == Need.Flip) flipFrom = game.Page;
            if (Current.ShowPage >= 0) game.ShowTutorialPage(Current.ShowPage);
        }

        // 그 줄이 이것을 쓰게 하는가
        public bool Allows(Act a) => (Current.Allow & a) != 0;

        // 막혔다: 대화창을 0.3초 흔든다
        public void Nudge() => shake = ShakeTime;

        // "approve" 줄에서 시험 없이 승인을 눌렀다: 승인은 하지 않고(연수는 그대로 시험으로) 다음 줄(시험하기 안내)로 — 글자 흘림 중이어도 바로.
        // 그 줄이 아니면 false (지금처럼 막는다). 누름 소리는 버튼이 낸다
        // (11/17 사용자 3층 "0일차 승인 줄에서 시험 없이 승인 눌러도 다음 탭으로(시험하기 가이드)로 넘어가게 해주면 끝날듯" — 브레인 결정, T-070)
        public bool ApproveToNext()
        {
            if (retry || Current.Id != "approve") return false;
            Go(index + 1);
            return true;
        }

        // 누르기 · Enter · Space: 넘기는 줄이면 (글자를 다 보인 뒤) 다음 줄. 넘기는 줄이 아니면 false
        public bool PressNext()
        {
            var line = Current;
            if (line.Need != Need.Next && line.Need != Need.Finish) return false;
            Sfx.Play("ui.click");      // 연수 대화 넘기기
            if (Typing) { typed = line.Text.Length; return true; }
            if (line.Need == Need.Finish) { game.FinishTraining(); return true; }
            if (retry)
            {
                retry = false;
                Lab.RetryPractice();
                Go(System.Array.FindIndex(Lines, l => l.Id == "hold"));
                return true;
            }
            Go(index + 1);
            return true;
        }

        // 대화창을 눌렀다
        public void Pressed()
        {
            if (!PressNext()) Nudge();
        }

        // 방의 키보드 (방이 자기 키보드보다 먼저 부른다). Enter · Space 를 넘기기에 썼으면 true.
        // free: 지금 방을 걸을 수 있는 때 — 그 줄이 걷기를 막으면 걷기 키를 누르는 순간 흔든다
        public bool Keys(bool free)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            var next = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            if (next && PressNext()) return true;
            if (free && !Allows(Act.Walk) && (kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                Nudge();
            return false;
        }

        // 규격 띠를 세 번 놓쳤다 (LabRoom 이 시험 실패 대신 부른다)
        public void GaveUp()
        {
            retry = true;
            typed = 0;
            marks = null;
        }

        // 매 프레임 (RoomGame — 일시정지 중에는 부르지 않는다): 글자 흘림, 넘어가는 입력 보기, 대화창 그리기
        public void Tick(float dt)
        {
            shake = Mathf.Max(0, shake - dt);
            var line = Current;
            if (Typing) typed = Mathf.Min(line.Text.Length, typed + dt * TypeRate);
            if (!retry && Reached(line.Need)) Go(index + 1);
            Render(dt);
        }

        // 입력을 배우는 줄: 그 입력이 일어났는가 (방·창의 상태로 안다)
        bool Reached(Need n)
        {
            var where = game.Where;
            switch (n)
            {
                case Need.NearFax: return where == RoomGame.Place.Office && !game.Busy && game.Office.Near(OfficeRoom.Spot.Fax);
                case Need.UseFax: return Hud.RequestOpen;
                case Need.Flip: return Hud.RequestOpen && game.Picking && game.Page != flipFrom;
                case Need.Take: return game.Round != null;
                case Need.CloseRequest: return !Hud.RequestOpen && game.Now == RoomGame.Step.ToLab;
                case Need.EnterLab: return where == RoomGame.Place.Lab && !game.Busy;
                case Need.UseClip: return where == RoomGame.Place.Lab && Lab.UI.ClipboardOpen;
                case Need.Pick: return game.Round?.Chosen != null;
                case Need.TestButton: return where == RoomGame.Place.Lab && Lab.GoTest;
                case Need.UseEquip: return where == RoomGame.Place.Lab && Lab.CurrentPhase == LabRoom.Phase.Test;
                case Need.Haul: return where == RoomGame.Place.Lab && Lab.Test is DropTest d && d.Pulling;
                case Need.Drop: return Hud.VerdictOpen;
                case Need.CloseVerdict: return where == RoomGame.Place.Lab && !Hud.VerdictOpen && Lab.CurrentPhase == LabRoom.Phase.Done;
                case Need.EnterOffice: return where == RoomGame.Place.Office && !game.Busy;
                case Need.CloseResult: return where == RoomGame.Place.Office && !Hud.ResultOpen && game.Now == RoomGame.Step.Waiting;
                default: return false;
            }
        }

        // ---------- 대화창 ----------

        void Render(float dt)
        {
            var line = Current;
            var where = game.Where;
            var inLab = where == RoomGame.Place.Lab;
            var shown = where != RoomGame.Place.Day && !Hud.VerdictOpen && line.Text.Length > 0;
            Hud.ShowDialog(shown);
            if (!shown) return;

            var clip = inLab && Lab.UI.ClipboardOpen;
            var sheet = Hud.RequestOpen || Hud.ResultOpen || clip;
            var testing = inLab && Lab.UI.ConsoleOpen;
            // 결과를 기다리는 동안(시험 도장 · 직원 동작 · 방 바꾸기)은 입력 표시를 숨긴다 (시안 T.wait)
            var waiting = game.Busy || (inLab && Lab.CurrentPhase == LabRoom.Phase.Result);
            var view = new RoomUI.DialogView
            {
                Text = line.Text,
                Typed = Mathf.FloorToInt(typed),
                More = line.Need == Need.Next && !Typing,
                Finish = line.Need == Need.Finish,
                Hint = waiting ? null : line.Hint,
                Testing = testing,
                // 요청서 묶음은 왼쪽으로 130 옮겨 떠서 사무실 자리(그때 420)면 문서를 가린다 — 실험실 자리(210)로 (11/05). 사무실 자리도 T-030 에서 210 이 됐다
                NarumiX = testing ? RoomUI.NarumiTest : inLab || (Hud.RequestOpen && game.Picking) ? RoomUI.NarumiLab : RoomUI.NarumiOffice,
                Pose = PoseOf(line, sheet),
                Talking = Typing,
                Shake = shake,
            };
            Hud.SetDialog(view, dt);

            // 가리킴 표시: 업체 선정서가 떠 있을 때 그 줄이 짚는 칸
            if (clip && line.Marks != null)
            {
                if (marks == null)
                {
                    marks = new List<RectTransform>[line.Marks.Length];
                    for (var i = 0; i < marks.Length; i++)
                    {
                        marks[i] = new List<RectTransform>();
                        foreach (var p in line.Marks[i]) Lab.UI.AddPart(p, marks[i]);
                    }
                }
                Hud.SetMarks(marks);
            }
            // P01 묶음의 자리: 펼친 장에 따라 바뀌므로(맡기 줄 — 안전모 탭 → 맡기 버튼) 매 프레임 다시 모은다
            else if (Hud.RequestOpen && game.Picking && line.ReqMarks != null)
            {
                var groups = new List<RectTransform>[line.ReqMarks.Length];
                for (var i = 0; i < groups.Length; i++)
                {
                    groups[i] = new List<RectTransform>();
                    foreach (var p in line.ReqMarks[i]) Hud.AddRequestPart(p, Campaign.PracticeTake, groups[i]);
                }
                Hud.SetMarks(groups);
            }
            else if (Hud.ResultOpen && line.ResultMark) Hud.SetMarks(new[] { new List<RectTransform> { Hud.ResultButton } });
            else Hud.SetMarks(null);
        }

        // 나르미 자세 (시안 seniorPose): 펼침 창이 떠 있으면 팔(날개)을 내리고 칸을 짚는 줄만 가리킨다. 아니면 그 줄의 자세, 없으면 넘기는 줄은 보통 · 입력을 시키는 줄은 가리키기
        static Narumi2D.Pose PoseOf(Line line, bool sheet)
        {
            if (sheet) return line.Pose == Narumi2D.Pose.Joy ? Narumi2D.Pose.Joy : line.Marks != null || line.ReqMarks != null || line.ResultMark ? Narumi2D.Pose.Point : Narumi2D.Pose.Idle;
            return line.Pose ?? (line.Need == Need.Next || line.Need == Need.Finish ? Narumi2D.Pose.Idle : Narumi2D.Pose.Point);
        }
    }
}
