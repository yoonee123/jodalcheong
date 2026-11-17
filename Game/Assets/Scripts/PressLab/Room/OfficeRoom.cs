using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // R01 사무실 (T-032). 상태·문구는 사무실 시안(Prototypes/screens/R01_office.html, 10/29 사용자 확인)과 같고, 그림·배치는 디자이너 그림(11/05, T-030)이다:
    // 왼쪽부터 책상 · 팩스(받침 캐비닛 위) · 문 문 문.
    // 새 요청서가 오면 팩스가 울린다(흔들림·울림 표시) → 플레이어가 직원을 걸려 팩스를 쓰면 받는다 → P01 이 열린다 → 닫으면 그 실험실로 간다.
    // 자동 이동과 물건 빛남은 없다 (10/30 사용자: "직접 가서 상호작용하게 해 어차피 울리는 건 보이니까", "노란 하이라이트는 다 빼").
    // 왼쪽 위 안내 문구도 없다 (11/03 사용자 — 0일차 연수가 가르친다). 갈 곳은 팩스 울림과 요청서의 사용할 실험실 칸이 알려 준다 (문은 늘 닫힌 그림 — 11/04).
    // 받은 요청서는 책상에 놓여 언제든 다시 본다. 실험실에서 판정을 마치고 돌아오면 P04 요청서 결과가 뜬다 (Screens R01).
    // 이동은 압착실과 같다: 바닥을 누르면 그 자리로 걷는다. 물건은 범위 안이면 그 자리에서 바로 쓰고, 범위 밖이면 범위에 들 때까지만 걸어가 쓴다 (지시서 6-2).
    // 키보드 A·D(←→)·E(Space) 는 보조.
    // 0일차 연수(DayZero)에서는 그 줄이 쓰게 하는 것만 된다 (RoomGame.Lets — 막히면 대화창이 흔들린다). 팩스는 시간표 대신 걷기 줄에서 울린다.
    // 타이틀(S01) 뒤에는 이 방을 그대로 깐다 (ShowTitle — 문은 모두 닫힘, 팩스 조용함, 책상 비움, 직원은 책상 앞)
    public sealed class OfficeRoom : MonoBehaviour
    {
        public enum Spot { None = -1, Fax, Desk, Door0, Door1, Door2 }

        const int FloorY = Office2D.FloorY;

        // 직원이 서는 자리 (발 가운데 x): 팩스 오른쪽 옆 122 · 책상과 캐비닛 사이 75 · 가운데(시작) 156 · 문 앞은 문 x − 12
        // (11/05 디자이너 배치 — 책상이 맨 왼쪽, 팩스가 가운데로 옮겨 T-030 에서 함께 옮겼다. 팩스는 전처럼 물건 오른쪽 옆, 책상은 책상과 캐비닛 사이)
        const float FaxX = 122, DeskX = 75, StartX = 156;
        static readonly float[] DoorX = { 182, 230, 278 };
        const float MinX = 30, MaxX = 304;          // 책상 앞부터 내열실 문 너머까지 (⚠ 초기값)

        // 걷기·팩스 (초기값)
        const float WalkSpeed = 72;                 // 압착실과 같다 (GameDesign 3.9 "걸음은 빠르게")
        // 팩스가 울리기까지: 하루를 시작하고 · 요청서 결과(P04)를 닫고. ⚠ 11/17 사용자 3층 "팩스 울리는 속도가 너무 늦어. 플레이어가 이미 팩스에 도달했는데
        // 안 울릴 때가 많아" → 1.0 · 1.2초에서 줄였다 (즉석 조정 — 가장 가까운 걸음, 시작 자리 156 → 팩스 122 가 0.47초라 그보다 짧게)
        const float FirstWait = 0.3f;
        const float NextWait = 0.3f;
        const float RingFrame = 0.16f;              // 울림 두 프레임이 바뀌는 간격 (시안)
        const float Range = 16;                     // ⚠ 물건 그림 상자 가로 범위에서 양옆 이만큼 안이면 쓸 수 있다 (초기값, 압착실과 같다)
        const float Pad = 4;                        // 물건을 누르는 판정 여유 (압착실과 같다)
        const float BubbleBottom = FloorY - 41;     // 말풍선 몸통 아래 끝 = 직원 머리 위 4도트 (시안 93)

        [SerializeField] RoomGame game;
        [SerializeField] Office2D art;
        [SerializeField] Worker2D worker;
        [SerializeField] RoomUI hud;

        RoomWalker walker;
        float timer, clock;
        int opening = -1;           // 지나가려고 연 문

        public float FootX => walker.Foot;
        public bool Walking => walker.Walking;
        public Office2D Art => art;

        void Awake()
        {
            walker = new RoomWalker(MinX, MaxX, WalkSpeed, StartX);
            art.Build();
            worker.Build(art.Material);
        }

        // ---------- 방에 들어오고 나가기 (RoomGame 이 부른다) ----------

        // fromLab: 실험실 문으로 돌아왔다 (그 문 앞에서 왼쪽을 본다). 아니면 하루 시작 자리
        public void Enter(bool fromLab)
        {
            title = false;      // 타이틀 뒤에서 걷던 중이어도 하루 시작 자리로
            walker.Place(fromLab ? DoorX[game.Lab] : StartX, fromLab);
            opening = -1;
            hud.ShowPlates(true);
            UpdateArt();
            DrawWorker(0);
        }

        // 화면이 다 밝아진 뒤: 판정을 마치고 돌아왔으면 요청서 결과(P04)
        public void Entered()
        {
            if (game.Now == RoomGame.Step.Judged) game.ShowResult();
        }

        public void Leave()
        {
            walker.Stop();
            hud.HidePrompt();
            hud.HideBubble();
            hud.ShowPlates(false);
        }

        public void ResetDay()
        {
            timer = FirstWait;
            opening = -1;
        }

        public void WaitForFax() => timer = NextWait;

        // 타이틀 뒤 사무실 (시안 S01): 문 셋 모두 닫힘(문패 글자 그대로), 팩스 조용함, 책상 비움, 직원은 책상 앞에서 오른쪽을 본다
        // (11/12 T-055 — 팩스 앞은 가운데 메뉴 뒤라 직원이 가렸다. 시작을 누르면 Enter 가 하루 시작 자리로 옮긴다.
        //  문패 글자는 방 글자 층에 있어 타이틀에서 비어 보였다 — 그 층은 RoomUI.ShowTitle 이 켠다)
        public void ShowTitle()
        {
            walker.Place(DeskX, false);
            title = true;
            titlePhase = TitlePhase.Rest;       // 책상 앞에 서 있다가 걷기 시작한다
            titleT = TitleRestMax;
            titleRight = false;
            opening = -1;
            hud.HidePrompt();
            hud.HideBubble();
            art.SetFax(Office2D.FaxState.Idle, 0);
            art.SetDesk(false);
            for (var i = 0; i < 3; i++)
            {
                art.SetDoor(i, Office2D.DoorState.Closed);
                var p = Office2D.Plate(i);
                hud.SetPlate(i, Labs.Names[i], p.center.x, p.center.y, false);
            }
            hud.ShowPlates(true);
            DrawWorker(0);
        }

        // ---------- 타이틀 뒤 직원 (T-074 — 브레인 덧붙임 3 · 8-2) ----------
        // 11/17 사용자 "타이틀 배경에 있는 플레이어 캐릭터 좌우로 왔다갔다 걸어다니게" · "걷다가 보이는곳에 캐릭터 멈춰세우고 … 정장 애니메이션 재생하면 딱 좋을거 같아"
        // · 멈춤 동작 "1 사진의 3번째, 2사진의 5번째만 빼고(빨간 얼굴, 권고 사직) 순서 섞어서 1번씩 애니메이션 재생하면 될거같아".
        // 메뉴(제목판 · 버튼)에 가려지지 않는 왼쪽(책상 앞 75)과 오른쪽(제목판 오른쪽 끝 1456px = 도트 243 에 몸 반 폭을 더한 바깥, 낙하실 문 앞) 사이를
        // 평소 걸음(72)으로 오간다. 가운데 메뉴 뒤는 지나가기만 한다. 멈추면 정장 표정 · 동작 14칸 중 힘주기 3 안간힘 · 짐 상자를 뺀 12칸을 섞은 순서로
        // 하나씩 보여 주고(12칸을 다 쓰면 다시 섞는다 — 바퀴 이음에서 같은 칸이 연달아 나오지 않게), 대기 칸으로 쉬었다가 반대쪽으로 걷는다.
        // 값은 ⚠ 브레인 기본값 (3층에서 사용자가 바꿀 수 있다 — 즉석 조정 D). 걷기 칸 · 발먼지 · 걸음소리는 하루와 같다
        const float TitleLeftX = DeskX, TitleRightX = 264;
        const float TitleEmoteTime = 1.2f, TitleRestMin = 1f, TitleRestMax = 2f;
        static readonly int[] TitleEmotes =
        {
            WorkerEmote.Force1, WorkerEmote.Force2, WorkerEmote.RopePull, WorkerEmote.RopeLet, WorkerEmote.Flinch, WorkerEmote.Surprise,
            WorkerEmote.Joy1, WorkerEmote.Joy2, WorkerEmote.Sad1, WorkerEmote.Sad2, WorkerEmote.Torch1, WorkerEmote.Torch2,
        };

        enum TitlePhase { Walk, Emote, Rest }

        bool title;
        TitlePhase titlePhase;
        float titleT;
        bool titleRight;        // 지금 가는(간) 쪽이 오른쪽인가
        int titleCel = -1, titleLast = -1;
        readonly System.Collections.Generic.List<int> titleBag = new System.Collections.Generic.List<int>();

        // 다음 표정 칸: 섞은 12칸에서 하나씩. 다 쓰면 다시 섞고, 새 바퀴의 첫 칸이 방금 칸이면 다른 칸과 바꾼다
        int NextTitleEmote()
        {
            if (titleBag.Count == 0)
            {
                titleBag.AddRange(TitleEmotes);
                for (var i = titleBag.Count - 1; i > 0; i--)
                {
                    var j = Random.Range(0, i + 1);
                    (titleBag[i], titleBag[j]) = (titleBag[j], titleBag[i]);
                }
                if (titleBag[0] == titleLast)
                {
                    var j = Random.Range(1, titleBag.Count);
                    (titleBag[0], titleBag[j]) = (titleBag[j], titleBag[0]);
                }
            }
            titleLast = titleBag[0];
            titleBag.RemoveAt(0);
            return titleLast;
        }

        void TitleTick(float dt)
        {
            switch (titlePhase)
            {
                case TitlePhase.Walk:
                    walker.Step(dt, true, out _, keys: false);
                    if (!walker.Going)
                    {
                        titlePhase = TitlePhase.Emote;
                        titleT = TitleEmoteTime;
                        titleCel = NextTitleEmote();
                    }
                    break;
                case TitlePhase.Emote:
                    titleT -= dt;
                    if (titleT <= 0)
                    {
                        titlePhase = TitlePhase.Rest;
                        titleT = Random.Range(TitleRestMin, TitleRestMax);
                    }
                    break;
                default:
                    titleT -= dt;
                    if (titleT <= 0)
                    {
                        titleRight = !titleRight;
                        titlePhase = TitlePhase.Walk;
                        walker.WalkTo(titleRight ? TitleRightX : TitleLeftX);
                    }
                    break;
            }
            if (titlePhase != TitlePhase.Walk) walker.Step(0, false, out _, keys: false);     // 걷기 칸을 멈춤 → 서 있음으로
            worker.Quiet = true;        // 11/17 사용자 "타이틀 직원은 걷는 소리 빼" — 발먼지는 그대로
            worker.FootX = walker.Foot;
            worker.FaceLeft = walker.FaceLeft;
            worker.Walking = walker.Walking;
            if (titlePhase == TitlePhase.Emote && worker.Has(WorkerArt.Emote))
                worker.Draw(new WorkerLook { Pose = WorkerPose.Idle, Eff = 0, Art = WorkerArt.Emote, Cel = titleCel }, 1, dt);
            else worker.Draw(WorkerPose.Idle, Vector2Int.zero, false, false, 1, dt);
        }

        // 0일차 연수: 직원이 그 물건의 범위 안에 서 있다 (팩스까지 걷기 줄)
        public bool Near(Spot s) => InRange(s);

        // ---------- 팩스 시간표: 기다렸다가 울린다. 울린 팩스는 플레이어가 받을 때까지 계속 울린다 (0일차는 걷기 줄에서 울린다 — DayZero) ----------

        void Tick(float dt)
        {
            if (game.Training || game.Busy || hud.SheetOpen || game.Now != RoomGame.Step.Waiting) return;
            timer -= dt;
            if (timer <= 0) game.NextRequest();
        }

        // ---------- 물건 ----------

        static float StandX(Spot s) => s == Spot.Fax ? FaxX : s == Spot.Desk ? DeskX : s >= Spot.Door0 ? DoorX[s - Spot.Door0] : 0;

        static Spot HitTest(Vector2 dot)
        {
            if (Inside(Office2D.Fax, dot)) return Spot.Fax;
            if (Inside(Office2D.Desk, dot)) return Spot.Desk;
            for (var i = 0; i < 3; i++)
            {
                // 문패를 눌러도 그 문이다
                var d = Office2D.Door(i);
                var p = Office2D.Plate(i);
                if (Inside(new RectInt(p.x, p.y, p.width, d.yMax - p.y), dot)) return Spot.Door0 + i;
            }
            return Spot.None;
        }

        static bool Inside(RectInt r, Vector2 p) =>
            p.x >= r.xMin - Pad && p.x <= r.xMax + Pad && p.y >= r.yMin - Pad && p.y <= r.yMax + Pad;

        // 물건 그림 상자 (범위를 재는 가로 폭)
        static RectInt Box(Spot s) => s == Spot.Fax ? Office2D.Fax : s == Spot.Desk ? Office2D.Desk : Office2D.Door(s - Spot.Door0);

        bool InRange(Spot s)
        {
            var b = Box(s);
            return walker.Foot >= b.xMin - Range && walker.Foot <= b.xMax + Range;
        }

        // 범위 안의 물건 중 상자 가운데가 가장 가까운 것. 0일차는 그 줄이 쓰게 하는 물건을 먼저 본다 (낙하실 문 앞은 압착실 문과 거리가 같다 — 시안)
        Spot Nearby()
        {
            var best = Spot.None;
            var bestD = float.MaxValue;
            for (var s = Spot.Fax; s <= Spot.Door2; s++)
            {
                if (!InRange(s)) continue;
                var d = Mathf.Abs(walker.Foot - Box(s).center.x) + (game.Lets(ActOf(s)) ? 0 : 1000);
                if (d < bestD) { best = s; bestD = d; }
            }
            return best;
        }

        // 0일차 연수에서 그 물건을 쓰는 것 (DayZero.Act)
        DayZero.Act ActOf(Spot s) => s == Spot.Fax ? DayZero.Act.Fax
            : s >= Spot.Door0 && s - Spot.Door0 == game.Lab ? DayZero.Act.LabDoor
            : DayZero.Act.Other;

        bool HasPaper => game.Round != null && game.Now >= RoomGame.Step.Reading;     // 맡은 요청서 한 장이 책상에 있다 (P04 를 닫을 때까지 — 묶음의 다른 장은 놓이지 않는다)
        bool Free => !game.Busy && !hud.SheetOpen;

        // 물건을 쓴다. 지금 할 수 없으면 직원이 말풍선으로 이유를 말한다 (Screens 2.3·R01 예외, 문구는 초기안)
        void Use(Spot s)
        {
            if (s != Spot.None && !game.Lets(ActOf(s))) { game.Nudge(); return; }
            if (s != Spot.None) Sfx.Play("ui.click");     // 물건을 씀 — 마우스 · 터치 · E 모두 버튼과 같은 딸깍 (11/10 사용자 3층 3차 "상호작용은 다 딸깍")
            switch (s)
            {
                case Spot.Fax:
                    if (game.Now == RoomGame.Step.Ringing) { hud.HideBubble(); game.Receive(); }   // 울리는 팩스를 쓰면 그 자리에서 받는다
                    else hud.Say("아직 새 요청서가 없어요");
                    break;
                case Spot.Desk:
                    if (HasPaper) game.OpenRequest();
                    else hud.Say("아직 받은 요청서가 없어요");
                    break;
                case Spot.None:
                    break;
                default:
                    var i = s - Spot.Door0;
                    if (game.Now != RoomGame.Step.ToLab) hud.Say("먼저 요청서를 받아야 해요");
                    else if (i != game.Lab) hud.Say($"이번 요청서는 {Labs.Names[game.Lab]}에서 시험해요");
                    else
                    {
                        opening = i;
                        game.GoToLab();
                    }
                    break;
            }
        }

        // 0일차에는 넘기는 줄이면 방을 눌러도 다음 줄이고, 그 줄이 쓰게 하지 않는 물건은 바닥처럼(걷기도 막히면 흔들기) 다룬다
        public void PointerDown(Vector2 dot)
        {
            if (game.Training && game.Tutorial.PressNext()) return;
            if (!Free) return;
            var s = HitTest(dot);
            if (s != Spot.None && game.Lets(ActOf(s))) UseOrGo(s);
            else if (game.Lets(DayZero.Act.Walk)) walker.WalkTo(dot.x);
            else game.Nudge();
        }

        public void PointerDrag(Vector2 dot)
        {
            if (Free && game.Lets(DayZero.Act.Walk)) walker.Drag(dot.x);
        }

        public void PointerUp() { }

        // 범위 안이면 걷지 않고 바로 쓰고, 밖이면 범위에 들 때까지만 걷는다
        public void UseOrGo(Spot s)
        {
            if (InRange(s)) { walker.Stop(); Use(s); }
            else GoTo(s);
        }

        public void GoTo(Spot s)
        {
            var b = Box(s);
            walker.GoTo((int)s, b.xMin - Range, b.xMax + Range);
        }

        // 테스트·디버그용: 서 있는 자리에서 바로 그 물건을 쓴다 (걷지 않고)
        public void UseNow(Spot s)
        {
            if (!Free) return;
            walker.SetFoot(StandX(s));
            Use(s);
        }

        // ---------- 매 프레임 ----------

        void Update()
        {
            // 일시정지 동안은 멈추고, 타이틀 뒤에 깔린 동안은 직원만 저절로 오간다 (T-074)
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            if (title && game.Where == RoomGame.Place.Day && game.Showing == RoomGame.DayScreen.Title)
            {
                TitleTick(dt);
                return;
            }
            if (PauseState.On || game.Where != RoomGame.Place.Office) return;
            clock += dt;
            Tick(dt);
            ReadKeyboard();
            var arrived = walker.Step(dt, Free && game.Lets(DayZero.Act.Walk), out _);
            if (arrived != RoomWalker.None) Use((Spot)arrived);
            DrawWorker(dt);
            UpdateArt();
            UpdateHud();
        }

        void DrawWorker(float dt)
        {
            worker.Quiet = false;       // 하루 사무실에서는 걸음소리 (타이틀 뒤만 끈다)
            worker.FootX = walker.Foot;
            worker.FaceLeft = walker.FaceLeft;
            worker.Walking = walker.Walking;
            worker.Draw(WorkerPose.Idle, Vector2Int.zero, false, false, 1, dt);
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null || game.Busy) return;
            if (game.Training && game.Tutorial.Keys(Free)) return;     // 0일차: 넘기는 줄의 Enter · Space
            var use = kb.eKey.wasPressedThisFrame;
            var space = kb.spaceKey.wasPressedThisFrame;
            var esc = kb.escapeKey.wasPressedThisFrame;
            var enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            if (hud.RequestOpen)
            {
                // 묶음에서 고르는 중: ↑↓·←→ 장 바꾸기 · Enter 맡기 · Esc 닫기 (시안 2판 D). 맡은 요청서는 Esc·E·Enter 로 닫는다
                if (!game.Picking) { if (esc || use || enter) { if (use) Sfx.Play("ui.click"); game.CloseRequest(); } }     // E 는 버튼과 같은 딸깍 (11/10 사용자 3층 2차)
                else if (esc) game.CloseRequest();
                else if (enter) game.TakePage();
                else if (kb.upArrowKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) game.TurnPage(-1);
                else if (kb.downArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) game.TurnPage(1);
                return;
            }
            if (esc) { game.OpenPause(); return; }      // 닫을 것이 없으면 일시정지 (P04 는 Esc 로 닫지 않는다 — Screens P05)
            if (hud.ResultOpen) { if (enter || use) { if (use) Sfx.Play("ui.click"); game.ConfirmResult(); } return; }
            if (!Free || !(use || space)) return;
            var s = Nearby();
            if (s != Spot.None) { walker.Stop(); Use(s); }     // 딸깍은 Use 가 낸다
            else game.Nudge();
        }

        // 물건 상태는 요청서 단계에서 정해진다 (시안의 장면과 같다)
        void UpdateArt()
        {
            var now = game.Now;
            // 팩스: 울림 → 받아서 묶음을 고르는 동안은 "요청서 나옴" 칸 (맡으면 책상에 쌓이고, 고르지 않고 닫으면 다시 울린다)
            var fax = now == RoomGame.Step.Ringing ? Office2D.FaxState.Ring
                : now == RoomGame.Step.Reading && game.Picking ? Office2D.FaxState.Paper : Office2D.FaxState.Idle;
            art.SetFax(fax, Mathf.FloorToInt(clock / RingFrame) % 2);
            art.SetDesk(HasPaper);
            for (var i = 0; i < 3; i++)
            {
                // 문은 늘 닫힌 칸 · 문패 색 그대로이고, 맡은 요청서의 실험실 문만 지나갈 때 열림 칸. 잠김 칸은 쓰지 않는다
                // (11/04 사용자 — 판정 뒤 보이던 잠금 표시가 팩스가 울리면 사라지는 게 어색하다 → 브레인 결정). 못 들어가는 문은 누르면 직원 말풍선이 알려 준다 (Use)
                art.SetDoor(i, opening == i ? Office2D.DoorState.Open : Office2D.DoorState.Closed);
                var p = Office2D.Plate(i);
                hud.SetPlate(i, Labs.Names[i], p.center.x, p.center.y, false);
            }
        }

        void UpdateHud()
        {
            hud.SetDay(game.Career.Day);
            var now = game.Now;

            // 머리 위 [E] 는 범위 안의 물건을 지금 쓸 수 있을 때만 띄운다 (말풍선이 떠 있으면 숨긴다). 0일차는 그 줄이 쓰게 하는 물건만
            var near = Free && hud.Bubble == null ? Nearby() : Spot.None;
            var usable = game.Lets(ActOf(near)) && (near == Spot.Fax ? now == RoomGame.Step.Ringing
                : near == Spot.Desk ? HasPaper
                : near >= Spot.Door0 && near - Spot.Door0 == game.Lab && now == RoomGame.Step.ToLab);
            if (usable) hud.ShowPrompt(walker.Foot, BubbleBottom);
            else hud.HidePrompt();
            hud.PlaceBubble(walker.Foot, BubbleBottom);
        }
    }
}
