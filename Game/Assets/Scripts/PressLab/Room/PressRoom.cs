using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // R02 압착실 (T-032). 배치는 Figma 압착실 화면(파일 1UDk6dTBqeYUvAtZYgyNLe, 프레임 31:63 "R02-lab-press 1"),
    // 그림체는 아티팩트 "조달 압축시험실 2D" (PressBay2D·Worker2D·UiKit). 직원을 걸려 클립보드(P02)에서 업체를 고르고,
    // 프레스(T01)로 시험하거나 시험 없이 승인하면 판정(P03)이 뜬다. 판정을 닫으면 사무실 문이 빛나고, 문으로 사무실(R01)에 돌아간다.
    // 요청서·일차·점수는 RoomGame 이 갖고, 업체·판정 규칙(Rules)·압착 시험(PressTest)은 2D 시험실 것을 그대로 쓴다.
    // 좌표는 Figma 960×540 을 3으로 나눈 도트(320×180, 왼쪽 위 원점, 아래로 +y, 1유닛 = 1도트).
    public sealed class PressRoom : MonoBehaviour
    {
        public enum Phase { Walk, Clipboard, Test, Verdict, Done }
        public enum Spot { None = -1, Door, Clipboard, Press }

        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;

        // Figma 상자 (도트)
        public const int FloorY = 134;                                      // 바닥 선 (Figma y 402)
        static readonly RectInt Door = new RectInt(14, 90, 24, 44);         // 사무실 문
        static readonly RectInt DoorFrame = new RectInt(13, 89, 26, 45);    // 문틀 상자 (빛남 테두리를 이 둘레에 그린다)
        static readonly RectInt Board = new RectInt(86, 87, 16, 22);        // 클립보드 (벽)
        static readonly RectInt PressArea = new RectInt(156, 18, 116, 116); // 레버와 프레스: 누르면 시험하러 간다

        // 프레스·직원 그림은 2D 시험실 좌표로 그린다. 그 오브젝트를 이만큼 옮겨 Figma 자리에 놓는다 (크라운 x 208→184, 바닥 144→134)
        public static readonly Vector2Int BayOffset = new Vector2Int(-24, -10);
        public const int LeverX = 188;      // 레버 축 (시험실 좌표). Figma 레버 상자 x 160~164 에 맞춘다

        // 직원이 서는 자리 (발 가운데 x). 프레스 자리는 2D 시험실에서 직원과 레버 사이 거리(18)를 그대로 둔다
        const float DoorX = 26, BoardX = 94;
        static readonly float PressX = Worker2D.X - (PressBay2D.DefaultLeverX - LeverX) + BayOffset.x;  // 146
        const float StartX = 84;            // Figma 직원 상자 x 74~94
        const float MinX = 12, MaxX = 150;  // 프레스 앞까지만 걷는다

        // 걷기·가까이 (초기값)
        const float WalkSpeed = 72;         // 도트/초. 문에서 프레스 앞까지 2초쯤 (GameDesign 3.9 "걸음은 빠르게")
        const float Range = 16;             // ⚠ 물건 그림 상자 가로 범위에서 양옆 이만큼 안이면 머리 위에 [E] 가 뜨고 그 자리에서 연다 (초기값, 지시서 6-2)
        const float Pad = 4;                // 물건을 누르는 판정을 손가락 크기로 넓힌다 (도트)
        const float BubbleBottom = FloorY - 41;     // 말풍선 몸통 아래 끝 (직원 머리 위 4도트, 사무실 시안과 같다)
        const float VerdictDelay = 0.8f;    // 시험 도장을 보여 준 뒤 판정 창(P03)이 뜨기까지 (초기값). 그동안은 계속 누를 수 있다
        const float ConsoleLinger = 1.6f;   // 판정 뒤 부숴 본 결과(파괴 하중)를 보여 주고 제어반을 닫기까지 (초기값)
        static readonly int[] Lamps = { 120, 190, 260 };    // 천장 조명: 왼쪽 위 안내 문구·오른쪽 위 일차 글자·프레스 실린더를 피한다

        // 방 그림 색 (아티팩트 팔레트)
        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)
        [SerializeField] RoomGame game;
        [SerializeField] PressTest test;
        [SerializeField] Worker2D worker;
        [SerializeField] RoomUI hud;
        [SerializeField] PressRoomUI ui;

        Round round;                // 이 방이 맡은 요청서. 사무실에서 새 요청서를 받아 들어오면 바뀐다
        SampleSpec spec;
        Phase phase;
        bool locked;                // 첫 시험을 시작해 업체를 바꿀 수 없다 (GameDesign 3.2)
        bool atPress;               // 직원이 레버 앞에 서 있다 (판정 뒤에도 걷기 전까지는 계속 눌러 부숴 볼 수 있다)
        RoomWalker walker;
        bool keyHeld, pointerHeld, buttonHeld;
        PixelLayer doorGlow;
        Verdict lastVerdict;
        readonly List<Finding> marks = new List<Finding>();     // 이 요청서에서 AI 분석기가 표시한 칸

        public Phase CurrentPhase => phase;
        public Round CurrentRound => round;
        public PressTest Test => test;
        public PressRoomUI UI => ui;
        public float FootX => walker.Foot;
        public bool Walking => walker.Walking;
        public bool Locked => locked;
        public bool DoorGlowing => doorGlow.Renderer.enabled;
        Career Career => game.Career;

        void Awake()
        {
            walker = new RoomWalker(MinX, MaxX, WalkSpeed, StartX);
            BuildRoom();

            ui.HoldChanged += down => buttonHeld = down;
            ui.PickVendor += ChooseVendor;
            ui.ApprovePressed += ApproveWithoutTest;
            ui.ClosePressed += CloseClipboard;
            ui.QuitPressed += Quit;
            ui.AiPressed += UseAi;

            test.SampleReady += () => ui.SetStatus("가압 버튼을 누르고 있으면 직원이 레버를 당겨 시료를 누릅니다");
            test.FirstContact += () => ui.SetStatus($"가압 중이에요. {Rules.FormatLoad(spec.R, spec)}까지 버티면 합격");
            test.Passing += OnPass;
            test.Broke += OnBreak;
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            ReleaseAll();
        }

        // ---------- 방 그림: 물건마다 층을 따로 둔다 (디자이너 그림이 오면 층 단위로 스프라이트로 바꾼다) ----------

        void BuildRoom()
        {
            var room = PixelLayer.Create("Room", transform, 0, 0, W, H, 0, material);
            PressBay2D.PaintRoom(room, FloorY, Lamps);
            room.Apply();

            var door = PixelLayer.Create("Office Door", transform, Door.x - 2, Door.y - 2, Door.width + 4, Door.height + 2, 1, material);
            PaintDoor(door);
            door.Apply();

            // 판정(P03)을 닫으면 빛난다 (Screens 2.4). 빛남은 코드가 그린다 (ArtRequests 1장)
            var b = PixelLayer.GlowBounds(DoorFrame);
            doorGlow = PixelLayer.Create("Office Door Glow", transform, b.x, b.y, b.width, b.height, 1, material);
            doorGlow.Glow(DoorFrame.x, DoorFrame.y, DoorFrame.width, DoorFrame.height);
            doorGlow.Apply();
            doorGlow.Renderer.enabled = false;

            var board = PixelLayer.Create("Clipboard", transform, Board.x - 1, Board.y - 2, Board.width + 2, Board.height + 3, 1, material);
            PaintClipboard(board);
            board.Apply();
        }

        // 사무실 문: 문틀, 문짝 두 칸, 작은 창, 손잡이, 바닥 그림자 (아티팩트 벽·금속 색)
        static void PaintDoor(PixelLayer g)
        {
            var r = Door;
            g.OR(r.x - 1, r.y - 1, r.width + 2, r.height + 1, C(0x3d475a));                // 문틀
            g.R(r.x, r.y, r.width, r.height, C(0x4b5567));                                  // 문짝
            g.R(r.x, r.y, r.width, 1, C(0x5a6578));
            g.OR(r.x + 6, r.y + 5, r.width - 12, 8, C(0x9fc4dc));                           // 창
            g.R(r.x + 7, r.y + 6, 3, 2, C(0xd9ecf5));
            g.OR(r.x + 4, r.y + 18, r.width - 8, 9, C(0x435064));                           // 아래 판넬
            g.OR(r.x + 4, r.y + 30, r.width - 8, 10, C(0x435064));
            g.OR(r.x + r.width - 6, r.y + 22, 3, 2, C(0xd99f0c));                           // 손잡이
            g.R(r.x - 1, r.y + r.height, r.width + 2, 1, C(0x000000, 0.35f));
        }

        // 클립보드: 나무 판, 금속 집게, 꽂힌 서류 (아티팩트 팔레트·시험 기록표 색)
        static void PaintClipboard(PixelLayer g)
        {
            var r = Board;
            g.OR(r.x, r.y, r.width, r.height, C(0x8a6640));
            g.R(r.x, r.y, r.width, 1, C(0xa57d4f));
            g.R(r.x + 2, r.y + 3, r.width - 4, r.height - 5, C(0xe9edf0));                 // 서류
            for (var i = 0; i < 4; i++) g.R(r.x + 4, r.y + 7 + i * 3, r.width - 8, 1, C(0x9aa5b1));
            g.R(r.x + 4, r.y + 7, 5, 1, C(0x3d7dff)); g.R(r.x + 4, r.y + 10, 7, 1, C(0x3d7dff));
            g.OR(r.x + 5, r.y - 1, r.width - 10, 3, C(0xc9d1d9));                           // 집게
            g.R(r.x + 6, r.y - 1, r.width - 12, 1, C(0xeef2f5));
        }

        // ---------- 방에 들어오고 나가기 (RoomGame 이 부른다) ----------

        // 사무실 문으로 들어온다. 새 요청서면 이 방을 처음 상태로 돌린다 (업체·시험 기록은 요청서마다)
        public void Enter()
        {
            if (round != game.Round) ResetRound();
            walker.Place(DoorX, false);
            atPress = false;
            test.Mood = null;
        }

        void ResetRound()
        {
            round = game.Round;
            spec = round?.Spec;
            locked = false;
            marks.Clear();
            ReleaseAll();
            test.Clear();
            test.Mood = null;
            test.StopCheer();
            ui.HideStamp();
            ui.HideConsole();
            ui.CloseClipboard();
            phase = Phase.Walk;
        }

        public void Leave()
        {
            ReleaseAll();
            atPress = false;
            ui.HideConsole();
            ui.HideStamp();
            hud.HidePrompt();
            hud.HideBubble();
            walker.Stop();
        }

        // ---------- 클립보드 (P02) ----------

        void OpenClipboard()
        {
            phase = Phase.Clipboard;
            hud.HideBubble();
            FillClipboard();
            ui.OpenClipboard();
        }

        public void CloseClipboard()
        {
            if (phase != Phase.Clipboard) return;
            ui.CloseClipboard();
            phase = Phase.Walk;
        }

        void FillClipboard() => ui.FillClipboard(round, round.Chosen != null ? round.Vendors.IndexOf(round.Chosen) : -1, locked,
            Career.Day, Career.TestsLeft, Career.TestsPerDay, Career.Warnings, Career.AiOwned ? Career.AiUses : -1, marks);

        // AI 분석기 (상점에서 산 뒤, 하루 2회): 함정 업체의 단서 칸 중 아직 표시하지 않은 하나를 노랗게 칠하고 이유를 붙인다.
        // 미리 정한 규칙(Rules.Findings)으로 동작하고 생성형 AI 를 부르지 않는다. 옛 씬 PressLabGame.UseAi 와 같다 (GameDesign 3.2)
        public void UseAi()
        {
            if (phase != Phase.Clipboard || !Career.AiOwned) return;
            var left = Rules.Findings(round).FindAll(f => !marks.Exists(m => m.Vendor == f.Vendor && m.Row == f.Row));
            if (left.Count == 0) { hud.Toast("더 표시할 수상한 칸이 없어요"); return; }
            if (!Career.UseAi()) return;
            marks.Add(left[Random.Range(0, left.Count)]);
            FillClipboard();
        }

        // 고른 업체는 첫 시험을 시작하기 전까지 바꿀 수 있다
        public void ChooseVendor(int i)
        {
            if (phase != Phase.Clipboard || locked || i < 0 || i >= round.Vendors.Count) return;
            round.Chosen = round.Vendors[i];
            FillClipboard();
        }

        public void ApproveWithoutTest()
        {
            if (phase != Phase.Clipboard || round.Chosen == null) return;
            ui.CloseClipboard();
            round.Tested = false;
            ShowVerdict(Rules.Judge(round, false, false), false);
        }

        // ---------- 압착 시험 (T01) ----------

        void StartTest()
        {
            if (!Career.UseTest()) return;      // 시작할 때 1 줄고, 그만둬도 돌아오지 않는다
            locked = true;
            round.Tested = true;
            ReleaseAll();
            walker.Place(PressX, false);
            atPress = true;
            test.Begin(spec, round.Chosen.Breaking);
            phase = Phase.Test;
            hud.HideBubble();
            ui.ShowConsole($"{spec.Name} · {spec.Size} · 합격기준 {spec.Criterion}", Career.TestsLeft, Career.TestsPerDay);
            ui.SetStatus("시료를 올리는 중");
        }

        // 결과 전에만 그만둔다. 시험 기록은 남지 않고 업체도 그대로 잠긴다
        public void Quit()
        {
            if (phase != Phase.Test || test.Passed || test.Current == PressTest.State.Broken) return;
            ReleaseAll();
            test.Clear();
            ui.HideConsole();
            phase = Phase.Walk;
            hud.Say("시험을 그만뒀어요. 횟수는 돌아오지 않아요");
        }

        void OnPass()
        {
            if (phase != Phase.Test) return;
            ui.ShowStamp(true, $"기준 {Rules.FormatLoad(spec.R, spec)} 도달");
            ui.SetStatus("기준 하중을 버텨서 합격이에요. 계속 누르면 부서질 때까지 눌러 볼 수 있어요");
            ShowVerdict(Rules.Judge(round, true, true), true);
        }

        void OnBreak()
        {
            var breaking = test.Load;
            if (phase == Phase.Test && !test.Passed)
            {
                ui.SetStatus($"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준 미달이라 불합격이에요");
                StartCoroutine(FailLater(round, breaking));
            }
            else if (test.Passed)
            {
                ui.SetStatus($"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준의 {Mathf.RoundToInt(breaking / spec.R * 100)}%까지 버텼어요");
                if (phase == Phase.Done) StartCoroutine(CloseConsoleLater(round));
            }
        }

        // 판정 뒤 부숴 보기가 끝나면 제어반을 닫는다. 제어반이 왼쪽 아래의 사무실 문(빛남)을 가리기 때문이다
        IEnumerator CloseConsoleLater(Round r)
        {
            yield return UiKit.Wait(ConsoleLinger);
            if (round == r && phase == Phase.Done) ui.HideConsole();
        }

        // 조각이 흩어지는 걸 잠깐 보여 준 뒤 불합격 도장과 판정
        IEnumerator FailLater(Round r, float breaking)
        {
            yield return UiKit.Wait(0.38f);
            if (phase != Phase.Test || round != r) yield break;
            ui.ShowStamp(false, $"파괴 {Rules.FormatLoad(breaking, spec)} < 기준");
            ShowVerdict(Rules.Judge(round, true, false), true);
        }

        // ---------- 판정 (P03) ----------

        // 점수·경고는 바로 반영하고, 시험했으면 도장을 잠깐 보여 준 뒤 판정 창을 띄운다
        void ShowVerdict(Verdict v, bool tested)
        {
            game.Judge(v);
            lastVerdict = v;
            StartCoroutine(OpenVerdict(round, tested ? VerdictDelay : 0));
        }

        IEnumerator OpenVerdict(Round r, float delay)
        {
            if (delay > 0) yield return UiKit.Wait(delay);
            if (round != r || phase == Phase.Verdict || phase == Phase.Done) yield break;
            phase = Phase.Verdict;
            ReleaseAll();
            var stillPressing = atPress && test.Passed && test.Current != PressTest.State.Broken;
            if (!stillPressing) ui.HideConsole();
            // 뒤의 방에서 직원이 결과에 맞는 동작을 한다 (Screens P03 연출)
            test.Mood = lastVerdict.Tone == Tone.Fail ? WorkerPose.Sad : WorkerPose.Joy;
            if (lastVerdict.Tone != Tone.Fail) test.Cheer(1.2f);
            else test.StopCheer();
            hud.HideBubble();
            hud.HidePrompt();
            game.ShowVerdict();
        }

        // 판정 창의 다음: 실험실로 돌아와 사무실 문이 빛난다. 레버 앞에서 제어반이 열려 있으면 계속 눌러 부숴 볼 수 있다
        public void AfterVerdict()
        {
            phase = Phase.Done;
            if (ui.ConsoleOpen) test.Mood = null;
        }

        // ---------- 걷기와 물건 ----------

        static float StandX(Spot s) => s == Spot.Door ? DoorX : s == Spot.Clipboard ? BoardX : s == Spot.Press ? PressX : 0;

        static Spot HitTest(Vector2 dot)
        {
            if (Inside(Door, dot)) return Spot.Door;
            if (Inside(Board, dot)) return Spot.Clipboard;
            if (Inside(PressArea, dot)) return Spot.Press;
            return Spot.None;
        }

        static bool Inside(RectInt r, Vector2 p) =>
            p.x >= r.xMin - Pad && p.x <= r.xMax + Pad && p.y >= r.yMin - Pad && p.y <= r.yMax + Pad;

        // 물건 그림 상자 (범위를 재는 가로 폭). 프레스는 레버와 프레스를 함께 덮는 상자다
        static RectInt Box(Spot s) => s == Spot.Door ? Door : s == Spot.Clipboard ? Board : PressArea;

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
            foreach (var s in new[] { Spot.Door, Spot.Clipboard, Spot.Press })
            {
                if (!InRange(s)) continue;
                var d = Mathf.Abs(walker.Foot - Box(s).center.x);
                if (d < bestD) { best = s; bestD = d; }
            }
            return best;
        }

        bool Free => (phase == Phase.Walk || phase == Phase.Done) && !game.Busy;

        // 바닥을 누르면 그 자리로 걷는다. 물건은 범위 안이면 그 자리에서 바로 열고, 밖이면 범위에 들 때까지만 걸어가 연다 (시험 중에는 방을 누르는 것도 가압)
        public void PointerDown(Vector2 dot)
        {
            if (phase == Phase.Test) { pointerHeld = true; return; }
            if (!Free) return;
            var s = HitTest(dot);
            if (s == Spot.None) WalkTo(dot.x);
            else UseOrGo(s);
        }

        public void PointerDrag(Vector2 dot)
        {
            if (Free) walker.Drag(dot.x);
        }

        public void PointerUp() => pointerHeld = false;

        public void WalkTo(float x) => walker.WalkTo(x);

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

        // 물건과 상호작용한다. 지금 할 수 없으면 직원이 말풍선으로 이유를 말한다 (Screens 2.3, 문구는 초기안)
        void Use(Spot s)
        {
            switch (s)
            {
                case Spot.Door:
                    game.GoToOffice();
                    break;
                case Spot.Clipboard:
                    if (phase == Phase.Done) hud.Say("이 요청서는 끝났어요");
                    else OpenClipboard();
                    break;
                case Spot.Press:
                    if (phase == Phase.Done) hud.Say("이 요청서는 끝났어요");
                    else if (round.Chosen == null) hud.Say("먼저 업체를 골라야 해요");
                    else if (Career.TestsLeft <= 0) hud.Say("오늘 시험 횟수를 다 썼어요");
                    else StartTest();
                    break;
            }
        }

        void Walk(float dt)
        {
            var arrived = walker.Step(dt, Free, out var moved);
            if (moved && atPress && phase != Phase.Test) LeavePress();
            if (moved && test.Mood == WorkerPose.Joy) test.Mood = null;     // 팔을 든 채 걷지 않게
            if (arrived != RoomWalker.None) Use((Spot)arrived);
            var walking = walker.Walking && phase != Phase.Test;
            worker.FootX = walker.Foot - BayOffset.x;
            worker.FaceLeft = walker.FaceLeft && phase != Phase.Test;
            worker.Walking = walking;
        }

        // 레버 앞을 떠나면 더는 누를 수 없다 (판정 뒤 부숴 보기는 거기서 끝)
        void LeavePress()
        {
            atPress = false;
            ReleaseAll();
            test.Mood = null;
            if (phase == Phase.Done) ui.HideConsole();
        }

        void ReleaseAll()
        {
            keyHeld = pointerHeld = buttonHeld = false;
            ui.ReleaseHold();
            hud.ReleaseTouch();
            test.SetHeld(false);
        }

        bool CanPress => phase == Phase.Test || (phase == Phase.Done && atPress && ui.ConsoleOpen);

        // 테스트·디버그용: 키보드나 버튼 없이 가압을 켜고 끈다
        public void SetHolding(bool on) => keyHeld = on;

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
            ReadKeyboard();
            Walk(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f));
            test.SetHeld((keyHeld || pointerHeld || buttonHeld) && CanPress);
            doorGlow.Renderer.enabled = phase == Phase.Done;
            UpdateHud();
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null || game.Busy) return;
            if (kb.spaceKey.wasReleasedThisFrame) keyHeld = false;
            var space = kb.spaceKey.wasPressedThisFrame;
            var use = kb.eKey.wasPressedThisFrame;
            var esc = kb.escapeKey.wasPressedThisFrame;
            var enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            switch (phase)
            {
                case Phase.Clipboard:
                    if (esc || use) CloseClipboard();
                    else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ChooseVendor(0);
                    else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ChooseVendor(1);
                    else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ChooseVendor(2);
                    else if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) ApproveWithoutTest();
                    else if (kb.aKey.wasPressedThisFrame) UseAi();
                    break;

                case Phase.Test:
                    if (space) keyHeld = true;
                    if (esc) Quit();
                    break;

                case Phase.Verdict:
                    if (enter) game.VerdictNext();
                    break;

                default:
                    if (space && CanPress) keyHeld = true;
                    else if (use || space)
                    {
                        var s = Nearby();
                        if (s != Spot.None) { walker.Stop(); Use(s); }
                    }
                    break;
            }
        }

        void UpdateHud()
        {
            hud.SetDay(Career.Day);
            hud.SetGuide(phase == Phase.Done || phase == Phase.Verdict ? "사무실로 돌아가세요"
                : phase == Phase.Test ? "누르고 있으면 가압돼요"
                : round.Chosen == null ? "클립보드에서 업체를 고르세요!"
                : "시험하거나 시험 없이 승인하세요");

            // 머리 위 [E] 는 지금 할 수 있는 물건이 범위 안에 있을 때만: 말풍선·제어반이 떠 있으면 숨기고, 판정 뒤에는 클립보드·프레스에 띄우지 않는다
            var near = Free && hud.Bubble == null && !ui.ConsoleOpen ? Nearby() : Spot.None;
            if (phase == Phase.Done && near != Spot.Door) near = Spot.None;
            if (near != Spot.None) hud.ShowPrompt(walker.Foot, BubbleBottom);
            else hud.HidePrompt();
            hud.PlaceBubble(walker.Foot, BubbleBottom);

            if (!ui.ConsoleOpen || spec == null) return;
            var load = test.Load;
            var sub = spec.ShowMpa
                ? $"{load / Rules.KnPerMpa:F1} MPa · 기준 {spec.R / Rules.KnPerMpa:F1} MPa"
                : $"기준 {spec.R:F1} kN";
            ui.SetReadout(load, Mathf.Clamp01(load / (1.5f * spec.R)), "kN", sub, test.Passed);
            var holdable = test.Current == PressTest.State.Ready || test.Current == PressTest.State.Contact;
            ui.SetConsole(holdable && CanPress, test.Holding, phase == Phase.Test && !test.Passed && test.Current != PressTest.State.Broken);
        }
    }
}
