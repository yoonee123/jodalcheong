using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // R01 사무실 (T-032). 배치·그림·상태·문구는 사무실 시안(Prototypes/screens/R01_office.html, 10/29 사용자 확인)과 같다: 왼쪽부터 팩스 · 책상 · 문 문 문.
    // 새 요청서가 오면 팩스가 울리고 빛난다 → 직원이 자동으로 걸어가 받는다(그동안 다른 입력은 받지 않는다) → P01 이 열린다 → 닫으면 그 실험실 문이 빛난다.
    // 받은 요청서는 책상에 놓여 언제든 다시 본다. 실험실에서 판정을 마치고 돌아오면 P04 요청서 결과가 뜬다 (Screens R01).
    // 이동은 압착실과 같다: 바닥을 누르면 그 자리로 걷는다. 물건은 범위 안이면 그 자리에서 바로 쓰고, 범위 밖이면 범위에 들 때까지만 걸어가 쓴다 (지시서 6-2).
    // 키보드 A·D(←→)·E(Space) 는 보조.
    public sealed class OfficeRoom : MonoBehaviour
    {
        public enum Spot { None = -1, Fax, Desk, Door0, Door1, Door2 }

        const int FloorY = Office2D.FloorY;

        // 직원이 서는 자리 (발 가운데 x, 시안 표): 팩스 앞 58 · 책상 앞 132 · 가운데(시작) 156 · 문 앞은 문 x − 12
        const float FaxX = 58, DeskX = 132, StartX = 156;
        static readonly float[] DoorX = { 182, 230, 278 };
        const float MinX = 50, MaxX = 304;          // 캐비닛 오른쪽부터 내열실 문 너머까지

        // 걷기·팩스 (초기값)
        const float WalkSpeed = 72;                 // 압착실과 같다 (GameDesign 3.9 "걸음은 빠르게")
        const float AutoSpeed = 110;                // 팩스로 자동으로 걸어가는 속도. 이동은 짧게 (Screens R01 예외, 초기안)
        const float FirstWait = 1.0f;               // 하루를 시작하고 팩스가 울리기까지
        const float NextWait = 1.2f;                // 요청서 결과(P04)를 닫고 다음 팩스가 울리기까지
        const float RingTime = 0.8f;                // 팩스가 울린 뒤 직원이 걸어가기까지
        const float TakeTime = 0.25f;               // 팩스 앞에 닿아 요청서를 받는 동안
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
        bool taking;                // 팩스 앞에 닿아 요청서를 받는 중
        int opening = -1;           // 지나가려고 연 문

        public float FootX => walker.Foot;
        public bool Walking => walker.Walking;
        public bool AutoWalking => walker.Auto;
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
            walker.Place(fromLab ? DoorX[game.Lab] : StartX, fromLab);
            opening = -1;
            taking = false;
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
            taking = false;
            opening = -1;
        }

        public void WaitForFax() => timer = NextWait;

        // ---------- 팩스 시간표 ----------

        void Tick(float dt)
        {
            if (game.Busy || hud.SheetOpen) return;
            switch (game.Now)
            {
                case RoomGame.Step.Waiting:
                    timer -= dt;
                    if (timer <= 0) { game.NextRequest(); timer = RingTime; }
                    break;
                case RoomGame.Step.Ringing:
                    timer -= dt;
                    if (timer <= 0) Fetch();
                    break;
                case RoomGame.Step.Fetching:
                    if (!taking) break;
                    timer -= dt;
                    if (timer <= 0) { taking = false; game.Receive(); }
                    break;
            }
        }

        // 직원이 자동으로 팩스로 걸어간다 (그동안 다른 입력을 받지 않는다)
        void Fetch()
        {
            game.StartFetching();
            hud.HideBubble();
            walker.AutoTo((int)Spot.Fax, FaxX, AutoSpeed);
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

        // 범위 안의 물건 중 상자 가운데가 가장 가까운 것
        Spot Nearby()
        {
            var best = Spot.None;
            var bestD = float.MaxValue;
            for (var s = Spot.Fax; s <= Spot.Door2; s++)
            {
                if (!InRange(s)) continue;
                var d = Mathf.Abs(walker.Foot - Box(s).center.x);
                if (d < bestD) { best = s; bestD = d; }
            }
            return best;
        }

        bool HasPaper => game.Now >= RoomGame.Step.Reading;     // 받은 요청서가 책상에 있다 (P04 를 닫을 때까지)
        bool Free => !game.Busy && !walker.Auto && !hud.SheetOpen && game.Now != RoomGame.Step.Fetching;

        // 물건을 쓴다. 지금 할 수 없으면 직원이 말풍선으로 이유를 말한다 (Screens 2.3·R01 예외, 문구는 초기안)
        void Use(Spot s)
        {
            switch (s)
            {
                case Spot.Fax:
                    if (game.Now == RoomGame.Step.Ringing) Fetch();       // 울리는 팩스를 먼저 누르면 바로 받으러 간다
                    else if (game.Now == RoomGame.Step.Fetching) { taking = true; timer = TakeTime; }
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

        public void PointerDown(Vector2 dot)
        {
            if (!Free) return;
            var s = HitTest(dot);
            if (s == Spot.None) walker.WalkTo(dot.x);
            else UseOrGo(s);
        }

        public void PointerDrag(Vector2 dot)
        {
            if (Free) walker.Drag(dot.x);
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
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            clock += dt;
            Tick(dt);
            ReadKeyboard();
            var arrived = walker.Step(dt, Free, out _);
            if (arrived != RoomWalker.None) Use((Spot)arrived);
            DrawWorker(dt);
            UpdateArt();
            UpdateHud();
        }

        void DrawWorker(float dt)
        {
            worker.FootX = walker.Foot;
            worker.FaceLeft = walker.FaceLeft;
            worker.Walking = walker.Walking;
            worker.Draw(WorkerPose.Idle, Vector2Int.zero, false, false, 1, dt);
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null || game.Busy) return;
            var use = kb.eKey.wasPressedThisFrame;
            var space = kb.spaceKey.wasPressedThisFrame;
            var esc = kb.escapeKey.wasPressedThisFrame;
            var enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            if (hud.RequestOpen) { if (esc || use || enter) game.CloseRequest(); return; }
            if (hud.ResultOpen) { if (enter || use) game.ConfirmResult(); return; }
            if (!Free || !(use || space)) return;
            var s = Nearby();
            if (s != Spot.None) { walker.Stop(); Use(s); }
        }

        // 물건 상태는 요청서 단계에서 정해진다 (시안의 장면과 같다)
        void UpdateArt()
        {
            var now = game.Now;
            var ring = now == RoomGame.Step.Ringing;
            var waiting = now == RoomGame.Step.Fetching && !taking;     // 받은 요청서가 나와 있다
            art.SetFax(ring ? Office2D.FaxState.Ring : waiting ? Office2D.FaxState.Glow : Office2D.FaxState.Idle, Mathf.FloorToInt(clock / RingFrame) % 2);
            art.SetFaxGlow(ring || waiting);
            art.SetDesk(HasPaper, Labs.Color[game.Lab]);
            for (var i = 0; i < 3; i++)
            {
                // 이번 요청서의 실험실 문만 열린다. 낙하실·내열실은 1·2일차 요청서가 모두 압착이라 늘 잠김이다
                var state = i != game.Lab ? Office2D.DoorState.Locked : opening == i ? Office2D.DoorState.Open : Office2D.DoorState.Closed;
                art.SetDoor(i, state);
                art.SetDoorGlow(i, i == game.Lab && now == RoomGame.Step.ToLab && opening != i);
                var p = Office2D.Plate(i);
                hud.SetPlate(i, Labs.Names[i], p.center.x, p.center.y, state == Office2D.DoorState.Locked);
            }
        }

        void UpdateHud()
        {
            hud.SetDay(game.Career.Day);
            var now = game.Now;
            hud.SetGuide(now == RoomGame.Step.ToLab ? RoomUI.Accent(Labs.Names[game.Lab]) + "로 가세요"
                : now >= RoomGame.Step.Judged || (now == RoomGame.Step.Waiting && game.Round != null) ? "다음 요청서를 기다리세요"
                : "팩스에서 요청서를 받으세요");

            // 머리 위 [E] 는 범위 안의 물건을 지금 쓸 수 있을 때만 띄운다 (말풍선이 떠 있으면 숨긴다)
            var near = Free && hud.Bubble == null ? Nearby() : Spot.None;
            var usable = near == Spot.Fax ? now == RoomGame.Step.Ringing
                : near == Spot.Desk ? HasPaper
                : near >= Spot.Door0 && near - Spot.Door0 == game.Lab && now == RoomGame.Step.ToLab;
            if (usable) hud.ShowPrompt(walker.Foot, BubbleBottom);
            else hud.HidePrompt();
            hud.PlaceBubble(walker.Foot, BubbleBottom);
        }
    }
}
