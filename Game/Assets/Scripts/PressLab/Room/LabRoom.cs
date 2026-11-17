using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // 실험실 하나 (R02 압착실 · R03 낙하실 · R04 내열실 — T-032, T-016·T-017). 세 실험실은 같은 틀이고 이 클래스가 그 틀이다:
    // 벽·바닥 · 사무실 문 · 클립보드(P02) · 장비 자리 · 걷기 · 시험 흐름(시작 → 손동작 → 판정 또는 시험 실패) · 결과 뒤 직원 동작 2초 · 판정서(P03).
    // 시험마다 다른 것(손동작·장비 그림·제어반 칸)은 LabTest(PressTest·DropTest·HeatTest)가 맡는다. 배치는 Figma 압착실(31:63)과 낙하·내열 시안의 같은 틀이다:
    // 바닥 y 134, 사무실 문 14,90, 클립보드 86,87, 장비는 그 오른쪽. 직원을 걸려 클립보드에서 업체를 고르고, 장비로 시험하거나 시험 없이 승인하면 판정서가 뜬다.
    // 판정을 닫으면 문으로 사무실(R01)에 돌아간다. 요청서·일차·점수는 RoomGame 이 갖고, 업체·판정 규칙은 Rules 다.
    // 0일차 연수(DayZero)에서는 그 줄이 쓰게 하는 것만 된다 (RoomGame.Lets — 막히면 대화창이 흔들린다). 시험 없이 승인 · 클립보드 닫기 · 시험 그만두기는 막고,
    // 규격 띠를 세 번 놓쳐 시험 실패가 되면 대화창의 갈래 줄로 새 안전모를 올려 다시 한다 (RetryPractice).
    // 좌표는 Figma 960×540 을 3으로 나눈 도트(320×180, 왼쪽 위 원점, 아래로 +y, 1유닛 = 1도트).
    public sealed class LabRoom : MonoBehaviour
    {
        public enum Phase { Walk, Clipboard, Test, Result, Verdict, Done }
        public enum Spot { None = -1, Door, Clipboard, Equip }

        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;

        public const int FloorY = 134;                                      // 바닥 선 (Figma y 402)
        static readonly RectInt Door = new RectInt(14, 90, 24, 44);         // 사무실 문
        static readonly RectInt Board = new RectInt(86, 87, 16, 22);        // 클립보드 (벽)
        static readonly int[] Lamps = { 120, 190, 260 };                    // 천장 조명: 오른쪽 위 일차 글자·장비를 피한다 (왼쪽 위 안내 문구가 있던 때의 자리 그대로)
        // 벽 아래 띠 윗줄: 실험실 어두운 색으로 세 방을 구분한다 (압착 노랑 · 낙하 청록 · 내열 주황 — 시안 보고 정할 것 6)
        static readonly int[] Band = { 0xa8770a, 0x2c7a73, 0xa84a1f };

        // 직원이 서는 자리 (발 가운데 x)
        const float DoorX = 26, BoardX = 94;
        const float StartX = 84;            // Figma 직원 상자 x 74~94
        const float MinX = 12;

        // 걷기·가까이 (초기값)
        const float WalkSpeed = 72;         // 도트/초. 문에서 장비 앞까지 2초쯤 (GameDesign 3.9 "걸음은 빠르게")
        const float Range = 16;             // ⚠ 물건 그림 상자 가로 범위에서 양옆 이만큼 안이면 머리 위에 [E] 가 뜨고 그 자리에서 연다 (초기값)
        const float Pad = 4;                // 물건을 누르는 판정을 손가락 크기로 넓힌다 (도트)
        const float BubbleBottom = FloorY - 41;     // 말풍선 몸통 아래 끝 (직원 머리 위 4도트, 사무실 시안과 같다)
        const float MoodTime = 2f;          // 결과 뒤 직원 기쁨·우울 동작 (10/30 사용자 "2초만", GameDesign 4장)
        const float SurpriseTime = 0.6f;    // ⚠ 미달 도장이 찍히는 순간의 놀람 (불량 적발) — 그 뒤 좌절 MoodTime (11/17 브레인 결정, T-058. 3층에서 사용자가 바꿀 수 있다)
        const float ConsoleLinger = 1.6f;   // 판정 뒤 부숴 본 결과를 보여 주고 제어반을 닫기까지 (초기값)

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        [SerializeField] int lab;               // Labs.Press · Drop · Heat
        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)
        [SerializeField] RoomGame game;
        [SerializeField] LabTest test;
        [SerializeField] Worker2D worker;
        [SerializeField] RoomUI hud;
        [SerializeField] LabRoomUI ui;
        // 디자이너 그림 (T-030 — 씬 메뉴가 연결한다. 압착실 11/05 넘김, 낙하실 · 내열실 아트 2차)
        [SerializeField] Texture2D background;  // 방 배경 420×200: spr_bg_lab_press (바닥 안전선 있는 판 — 11/05 사용자 결정 4) · spr_bg_lab_drop · spr_bg_lab_heat
        [SerializeField] Texture2D doorArt;     // spr_door 24×44 × 3칸: 닫힘 · 열림 · 잠김
        [SerializeField] Texture2D plateArt;    // spr_doorplate 24×12 × 3칸 (이 방의 실험실 색 칸)
        [SerializeField] Texture2D boardArt;    // spr_clipboard 16×22

        const string PlateText = "사무실";    // 사무실 문 문패 글자 (UI 글자, Label 역할 — 사무실의 문패와 같다)
        const int PlateSlot = 3;                // RoomUI 문패 글자 칸 (0~2 는 사무실 문 셋)
        static readonly RectInt Plate = new RectInt(Door.x, 74, Door.width, 12);     // 문과 같은 폭, 문 위 (넘김 문서 — 배경 (문 x, 84))

        PixelLayer doorLayer;
        DotSheet doorS;
        bool doorOpen;              // 사무실로 나가며 문을 열었다 (사무실 문처럼 지나갈 때만 열림 칸)

        Round round;                // 이 방이 맡은 요청서. 사무실에서 새 요청서를 받아 들어오면 바뀐다
        // 그만둔 시험은 이어서 한다 (11/17 사용자 3층 "실험 하다가 손 뗐다고 실험을 못하는게 아니잖아" — 브레인 덧붙임 6, T-066):
        // 이 요청서의 시험 횟수는 처음 시작할 때 한 번만 쓰고(paid), 그만둔 뒤 다시 시작하면 횟수를 더 쓰지 않고 쓴 시도(carried)를 잇는다.
        // 시도를 다 써 시험 실패가 나면 지금처럼 무효 — 다시 하려면 새 횟수 (11/06 사용자 "3번 안에 못 맞추면 시험 횟수가 까이게").
        // 그만둘 때 횟수를 돌려주지 않는 이유: 돌려주면 시도 2번을 놓친 뒤 그만두고 새로 시작해 시도 3번을 다시 받을 수 있다
        bool paid;
        int carried;
        int variant;                // 이 요청서의 시료 모습 번호 (보도블록 색 — 새 요청서를 맡을 때 한 번 고른다, LabTest.Variant)
        SampleSpec spec;
        Phase phase;
        bool locked;                // 첫 시험을 시작해 업체를 바꿀 수 없다 (GameDesign 3.2)
        bool atEquip;               // 직원이 장비 앞에 서 있다 (압착: 판정 뒤에도 걷기 전까지는 계속 돌려 부숴 볼 수 있다)
        bool goTest;                // 클립보드에서 시험하기를 눌렀다 — 장비로 갈 차례 (0일차 줄 넘김이 본다. 시험을 시작하거나 클립보드를 다시 열면 끝)
        RoomWalker walker;
        bool keyPull, autoPull;
        int keyAim, autoAim;
        Verdict lastVerdict;
        Coroutine resultRoutine;
        readonly List<Finding> marks = new List<Finding>();     // 이 요청서에서 AI 분석기가 표시한 칸

        public int Lab => lab;
        public Phase CurrentPhase => phase;
        public Round CurrentRound => round;
        public LabTest Test => test;
        public LabRoomUI UI => ui;
        public float FootX => walker.Foot;
        public bool Walking => walker.Walking;
        public bool Locked => locked;
        public bool GoTest => goTest;           // 클립보드의 시험하기로 창을 닫고 장비로 갈 차례다
        Career Career => game.Career;
        float MaxX => test.StandX + (lab == Labs.Press ? 4 : 0);    // 장비 앞까지만 걷는다 (압착실은 레버 앞 150 — T-032 그대로)
        RectInt Equip => test.Equip;

        void Awake()
        {
            walker = new RoomWalker(MinX, MaxX, WalkSpeed, StartX);
            BuildRoom();
            ui.PickVendor += i => { if (Active) ChooseVendor(i); };
            ui.ApprovePressed += () => { if (Active) ApproveWithoutTest(); };
            ui.ClosePressed += () => { if (Active) CloseClipboard(); };
            ui.QuitPressed += () => { if (Active) Quit(); };
            ui.AiPressed += () => { if (Active) UseAi(); };
            ui.TestPressed += () => { if (Active) TestFromClipboard(); };
            ui.Turned += d => { if (Active && CanUse) test.Turn(d); };
            ui.PullChanged += down => { if (Active && down && CanUse && !game.Lets(DayZero.Act.Drop)) game.Nudge(); };
            test.Judged += OnJudged;
            test.GaveUp += OnGaveUp;
        }

        // 클립보드·제어반 창은 세 방이 함께 쓰므로 지금 켜진 방만 받는다
        bool Active => isActiveAndEnabled;

        void OnApplicationFocus(bool focus)
        {
            if (!focus) ReleaseAll();
        }

        // ---------- 방 그림: 물건마다 층을 따로 둔다. 디자이너 그림이 연결된 방(세 실험실 — 아트 1차 · 2차)은 그림을 찍고, 아니면 코드 그림 ----------

        bool HasArt => background != null;

        void BuildRoom()
        {
            var bgS = DotSheet.Of(background);
            doorS = DotSheet.Of(doorArt, 3);
            if (bgS != null)
            {
                // 방 배경 420×200: 기본 화면 좌표 = 배경 좌표 − (50, 10)
                var room = PixelLayer.Create("Room", transform, Office2D.BgX, Office2D.BgY, bgS.W, bgS.H, 0, material);
                room.Blit(bgS, 0, Office2D.BgX, Office2D.BgY);
                room.Apply();

                doorLayer = PixelLayer.Create("Office Door", transform, Door.x, Door.y, Door.width, Door.height, 1, material);
                PaintArtDoor();

                var plate = PixelLayer.Create("Door Plate", transform, Plate.x, Plate.y, Plate.width, Plate.height, 1, material);
                plate.Blit(DotSheet.Of(plateArt, 3), lab, Plate.x, Plate.y);
                plate.Apply();

                var boardArtLayer = PixelLayer.Create("Clipboard", transform, Board.x, Board.y, Board.width, Board.height, 1, material);
                boardArtLayer.Blit(DotSheet.Of(boardArt), 0, Board.x, Board.y);
                boardArtLayer.Apply();
                return;
            }

            var codeRoom = PixelLayer.Create("Room", transform, 0, 0, W, H, 0, material);
            PressBay2D.PaintRoom(codeRoom, FloorY, Lamps, Band[lab]);
            codeRoom.Apply();

            var door = PixelLayer.Create("Office Door", transform, Door.x - 2, Door.y - 2, Door.width + 4, Door.height + 2, 1, material);
            PaintDoor(door);
            door.Apply();

            var board = PixelLayer.Create("Clipboard", transform, Board.x - 1, Board.y - 2, Board.width + 2, Board.height + 3, 1, material);
            PaintClipboard(board);
            board.Apply();
        }

        void PaintArtDoor()
        {
            doorLayer.Clear();
            doorLayer.Blit(doorS, doorOpen ? (int)Office2D.DoorState.Open : (int)Office2D.DoorState.Closed, Door.x, Door.y);
            doorLayer.Apply();
        }

        void SetDoorOpen(bool open)
        {
            if (doorLayer == null || doorOpen == open) return;
            doorOpen = open;
            PaintArtDoor();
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

        // 사무실 문으로 들어온다. 새 요청서면 이 방을 처음 상태로 돌린다 (업체·시험 기록은 요청서마다).
        // 장비가 없는 실험실의 요청서는 잠긴 장이라 맡을 수 없고(RoomGame.PageLocked) 맡은 요청서의 실험실 문만 열리므로, 여기 들어오면 장비는 늘 있다.
        // 그래서 장비 덮개는 걷었다 (11/05 사용자 결정, GameDesign 3.7 — 0일차는 장비 없이 연수: Career.Owns)
        public void Enter()
        {
            if (round != game.Round) ResetRound();
            ShowPreview();      // 앞서 고른 업체가 있으면 그 시료가 시험대에 있다 (T-063)
            walker.Place(DoorX, false);
            atEquip = false;
            test.Mood = null;
            SetDoorOpen(false);
            if (HasArt)
            {
                hud.SetPlate(PlateSlot, PlateText, Plate.center.x, Plate.center.y, false);
                hud.ShowPlate(PlateSlot, true);
            }
        }

        void ResetRound()
        {
            round = game.Round;
            spec = round?.Spec;
            variant = Random.Range(0, 720);     // 그림만 고르는 난수라 판의 난수(Career)와 따로 둔다. 720 은 색 수(6)로 나뉘는 아무 수
            locked = false;
            goTest = false;
            paid = false;
            carried = 0;
            marks.Clear();
            ReleaseAll();
            StopResult();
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
            atEquip = false;
            ui.HideConsole();
            ui.HideStamp();
            hud.HidePrompt();
            hud.HideBubble();
            hud.ShowPlate(PlateSlot, false);
            walker.Stop();
        }

        // ---------- 클립보드 (P02) ----------

        void OpenClipboard()
        {
            phase = Phase.Clipboard;
            goTest = false;
            hud.HideBubble();
            FillClipboard();
            ui.OpenClipboard();
        }

        // 닫기 버튼 · Esc · E. 0일차는 시험하기로만 닫는다 (막히면 대화창이 흔들린다)
        public void CloseClipboard()
        {
            if (phase != Phase.Clipboard) return;
            if (!game.Lets(DayZero.Act.Other)) { game.Nudge(); return; }
            ShutClipboard();
        }

        void ShutClipboard()
        {
            ui.CloseClipboard();
            phase = Phase.Walk;
        }

        void FillClipboard() => ui.FillClipboard(round, Career.RequestInDay, Career.Plan.Requests, round.Chosen != null ? round.Vendors.IndexOf(round.Chosen) : -1, locked,
            Career.Day, Career.TestsLeft, Career.TestsPerDay, Career.Warnings, Career.AiOwned ? Career.AiUses : -1, marks, paid);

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
            if (!game.Lets(DayZero.Act.Pick)) { game.Nudge(); return; }
            round.Chosen = round.Vendors[i];
            FillClipboard();
            ShowPreview();
        }

        // 고른 업체의 시료를 시험대에 올려 보여 준다 — 시험은 시작하지 않는다(시험 횟수 · 시작은 시험하기 뒤 StartTest).
        // 시험을 한 번이라도 시작했으면(시료가 깨졌거나 시험 중) 지금 그대로 둔다 (11/17 사용자 "업체 선정하면 바로 물품 보이게" — 브레인 덧붙임 4, T-063)
        void ShowPreview()
        {
            if (round == null || round.TestStarted) return;
            test.Variant = variant;
            test.Preview(round.Chosen != null ? spec : null);
        }

        // P02 "시험하기": 클립보드만 닫는다 — 직원은 걸어가지 않는다. 장비까지는 플레이어가 걸어가 누르고, 시험 횟수도 그때 준다.
        // 할 수 없으면 클립보드를 연 채 이유를 알린다 (11/03 사용자 "업체 선정하고 뭘 눌러야 할지 모르겠어" → "왜 자동으로 감개로 가지? 이거 없애" — "창만 닫기",
        // 브레인 승인 지시서 덧붙임)
        public void TestFromClipboard()
        {
            if (phase != Phase.Clipboard) return;
            if (!game.Lets(DayZero.Act.TestButton)) { game.Nudge(); return; }
            var why = round.Chosen == null ? "먼저 업체를 고르세요"
                : Career.TestsLeft <= 0 && !Career.Practice && !paid ? "오늘 시험 횟수를 다 썼어요" : null;     // 그만둔 시험은 횟수 없이 이어서 (T-066)
            if (why != null) { hud.Toast(why); return; }
            ShutClipboard();
            goTest = true;
        }

        // 0일차의 시험 없이 승인은 보이기만 하고 누르면 막는다 (연수는 시험해 보는 날 — 11/03 브레인 결정).
        // 다만 그 버튼을 소개하는 "approve" 줄에서 누르면 승인하지 않고 다음 줄로 넘어간다 (11/17 사용자 3층 — 브레인 결정, T-070)
        public void ApproveWithoutTest()
        {
            if (phase != Phase.Clipboard || round.Chosen == null) return;
            if (game.Training && game.Tutorial != null && game.Tutorial.ApproveToNext()) return;
            if (!game.Lets(DayZero.Act.Other)) { game.Nudge(); return; }
            ui.CloseClipboard();
            test.Preview(null);     // 시험 없이 승인은 시료를 올리지 않던 그대로 (T-063)
            round.Tested = false;
            lastVerdict = Rules.Judge(round, false, false);
            game.Judge(lastVerdict);
            OpenVerdict(round);
            // 뒤의 방에서 직원이 판정에 맞는 동작을 2초 한다 (Screens P03 연출)
            StopResult();
            resultRoutine = StartCoroutine(Mood(lastVerdict.Tone != Tone.Fail, () => { }));
        }

        // ---------- 시험 (T01·T02·T03) ----------

        void StartTest()
        {
            // 처음 시작할 때 1 줄고(시험 실패여도 돌아오지 않는다), 그만둔 시험을 다시 시작하면 더 쓰지 않는다 (T-066)
            if (!paid)
            {
                if (!Career.UseTest()) return;
                paid = true;
                carried = 0;
            }
            locked = true;
            round.Tested = true;
            round.TestStarted = true;           // 긴급 건은 이것으로 납기가 늦는다 (그만두고 시험 없이 승인해도 — GameDesign 3.12)
            ReleaseAll();
            StopResult();
            walker.Place(test.StandX, false);
            atEquip = true;
            test.Variant = variant;
            test.BeginTest(spec, round.Chosen.Breaking);
            test.ResumeUsed(carried);           // 그만두기 전에 쓴 시도를 잇는다 (시도 n/3)
            phase = Phase.Test;
            goTest = false;
            hud.HideBubble();
            ui.HideStamp();
            ui.ShowConsole(lab, ConsoleItem, Career.TestsLeft, Career.TestsPerDay);
        }

        string ConsoleItem => $"{spec.Name} · {spec.Size} · 합격기준 {spec.Criterion}";

        // 0일차 갈래 (규격 띠를 세 번 놓쳤을 때, 대화창 "새 안전모로 다시 해 봐요" 를 넘기면): 새 안전모를 올려 처음부터 (횟수는 줄지 않는다)
        public void RetryPractice()
        {
            if (!Career.Practice || round == null || round.Chosen == null) return;
            ui.HideStamp();
            StartTest();
        }

        // 압착 합격 뒤 부숴 보기: 판정서와 함께 닫힌 제어반을 장비 앞에서 다시 누르면 다시 연다.
        // 판정·시도·시험 횟수와 상관없다 (11/03 사용자 "다시 누르면 열기", 브레인 승인 지시서 덧붙임). 낙하·내열은 다시 열지 않는다
        void OpenBreak()
        {
            if (ui.ConsoleOpen) return;
            ReleaseAll();
            walker.Place(test.StandX, false);
            atEquip = true;
            hud.HideBubble();
            ui.ShowConsole(lab, ConsoleItem, Career.TestsLeft, Career.TestsPerDay);
            ui.SetResult(true);
        }

        // 결과 전에만 그만둔다. 시험 기록은 남지 않고 업체도 그대로 잠긴다. 부숴 보기 제어반은 닫기만 한다
        public void Quit()
        {
            if (phase == Phase.Done && ui.ConsoleOpen) { ReleaseAll(); ui.HideConsole(); return; }
            if (phase != Phase.Test || !test.CanQuit) return;
            if (!game.Lets(DayZero.Act.Other)) { game.Nudge(); return; }      // 0일차는 시험을 그만두지 않는다
            ReleaseAll();
            carried = test.Used;                // 다시 시작하면 횟수를 더 쓰지 않고 이 시도부터 (T-066)
            test.Clear();
            ui.HideConsole();
            phase = Phase.Walk;
            hud.Say("시험을 그만뒀어요. 장비에서 다시 시작하면 횟수를 더 쓰지 않고 이어서 해요");
        }

        // 판정이 났다: 점수·경고는 바로 반영하고, 시험 도장 → 직원 기쁨(합격)·우울(미달) 2초 → 판정서 (세 시험 모두)
        void OnJudged(bool pass, string caption)
        {
            if (phase != Phase.Test || round == null) return;
            phase = Phase.Result;
            ReleaseAll();
            paid = false;
            carried = 0;
            ui.SetResult(pass);
            ui.ShowStamp(pass, caption);
            lastVerdict = Rules.Judge(round, true, pass);
            game.Judge(lastVerdict);
            var r = round;
            resultRoutine = StartCoroutine(Mood(pass, () => OpenVerdict(r), !pass));
        }

        // 시도를 다 써서 시험 실패: 그 시험은 무효이고 시험 횟수는 돌아오지 않는다. 직원 우울 2초 뒤 방으로 (남은 횟수가 있으면 다시 시험할 수 있다)
        void OnGaveUp(string bubble)
        {
            if (phase != Phase.Test || round == null) return;
            phase = Phase.Result;
            ReleaseAll();
            paid = false;                       // 시험 실패는 무효 — 다시 하려면 새 횟수 (11/06 사용자, T-066 에서도 그대로)
            carried = 0;
            var r = round;
            resultRoutine = StartCoroutine(Mood(false, () =>
            {
                if (round != r) return;
                // 0일차: 시험 실패 대신 대화창의 갈래 줄 (제어반은 깨진 채 두고, 넘기면 새 안전모로 다시 — RetryPractice)
                if (game.Training) { game.Tutorial.GaveUp(); return; }
                test.Clear();
                ui.HideConsole();
                phase = Phase.Walk;
                hud.Say(bubble);
            }));
        }

        // 결과 뒤 직원 동작: 움찔이 끝나면 기쁨(음표)·우울을 2초만 하고 다음으로 (10/30 사용자 "2초만", GameDesign 4장).
        // surprise: 시험 판정이 미달이다 — 도장이 찍히는 지금 움찔을 끊고 0.6초 놀람(불량 적발) → 좌절 2초 (11/17 브레인 결정, T-058)
        IEnumerator Mood(bool joy, System.Action next, bool surprise = false)
        {
            if (surprise)
            {
                test.EndFlinch();
                test.Mood = WorkerPose.Surprise;
                test.StopCheer();
                yield return UiKit.Wait(SurpriseTime);
            }
            while (test.Flinching) yield return null;
            test.Mood = joy ? WorkerPose.Joy : WorkerPose.Sad;
            if (joy) test.Cheer(MoodTime);
            else test.StopCheer();
            yield return UiKit.Wait(MoodTime);
            test.Mood = null;
            test.StopCheer();
            resultRoutine = null;
            next();
        }

        void StopResult()
        {
            if (resultRoutine != null) StopCoroutine(resultRoutine);
            resultRoutine = null;
        }

        // 압착에서 합격 뒤 계속 돌려 부순 결과를 보여 주고 제어반을 닫는다 (제어반이 왼쪽 아래의 사무실 문을 가리기 때문이다)
        IEnumerator CloseConsoleLater(Round r)
        {
            yield return UiKit.Wait(ConsoleLinger);
            if (round == r && phase == Phase.Done && !test.StillGoing) ui.HideConsole();
        }

        // ---------- 판정 (P03) ----------

        void OpenVerdict(Round r)
        {
            if (round != r || phase == Phase.Verdict || phase == Phase.Done) return;
            phase = Phase.Verdict;
            ReleaseAll();
            ui.HideConsole();       // 시험이 끝나면 제어반은 늘 닫는다 (11/03 사용자). 압착 부숴 보기는 장비를 다시 눌러 연다 (OpenBreak)
            hud.HideBubble();
            hud.HidePrompt();
            game.ShowVerdict();
        }

        // 판정 창의 다음: 실험실로 돌아와 사무실로 갈 차례다. 압착은 합격했으면 장비를 다시 눌러 계속 돌려 부숴 볼 수 있다
        public void AfterVerdict()
        {
            phase = Phase.Done;
            test.Mood = null;
        }

        // ---------- 걷기와 물건 ----------

        static Spot HitTest(Vector2 dot, RectInt equip)
        {
            if (Inside(Door, dot)) return Spot.Door;
            if (Inside(Board, dot)) return Spot.Clipboard;
            if (Inside(equip, dot)) return Spot.Equip;
            return Spot.None;
        }

        static bool Inside(RectInt r, Vector2 p) =>
            p.x >= r.xMin - Pad && p.x <= r.xMax + Pad && p.y >= r.yMin - Pad && p.y <= r.yMax + Pad;

        // 물건 그림 상자 (범위를 재는 가로 폭)
        RectInt Box(Spot s) => s == Spot.Door ? Door : s == Spot.Clipboard ? Board : Equip;

        bool InRange(Spot s)
        {
            var b = Box(s);
            return walker.Foot >= b.xMin - Range && walker.Foot <= b.xMax + Range;
        }

        // 범위 안의 물건 중 상자 가운데가 가장 가까운 것 (0일차는 그 줄이 쓰게 하는 물건을 먼저 본다)
        Spot Nearby()
        {
            var best = Spot.None;
            var bestD = float.MaxValue;
            foreach (var s in new[] { Spot.Door, Spot.Clipboard, Spot.Equip })
            {
                if (!InRange(s)) continue;
                var d = Mathf.Abs(walker.Foot - Box(s).center.x) + (game.Lets(ActOf(s)) ? 0 : 1000);
                if (d < bestD) { best = s; bestD = d; }
            }
            return best;
        }

        // 0일차 연수에서 그 물건을 쓰는 것 (DayZero.Act)
        static DayZero.Act ActOf(Spot s) => s == Spot.Door ? DayZero.Act.OfficeDoor
            : s == Spot.Clipboard ? DayZero.Act.Clip
            : s == Spot.Equip ? DayZero.Act.Equip : DayZero.Act.Other;

        bool Free => (phase == Phase.Walk || phase == Phase.Done) && !game.Busy;

        // 시험 손동작을 받을 때: 시험 중, 또는 압착에서 판정 뒤 장비 앞에서 제어반을 다시 열었을 때 (부숴 보기)
        bool CanUse => phase == Phase.Test || (phase == Phase.Done && atEquip && ui.ConsoleOpen && test.StillGoing);

        // 바닥을 누르면 그 자리로 걷는다. 물건은 범위 안이면 그 자리에서 바로 열고, 밖이면 범위에 들 때까지만 걸어가 연다.
        // 시험 중에는 방을 누르는 입력을 시험에 넘긴다 (압착: 방의 밸브 핸들을 직접 돌리기 — 낙하·내열은 제어반만 쓴다)
        // 0일차에는 넘기는 줄이면 방을 눌러도 다음 줄이고, 그 줄이 쓰게 하지 않는 물건은 바닥처럼(걷기도 막히면 흔들기) 다룬다
        public void PointerDown(Vector2 dot)
        {
            if (game.Training && game.Tutorial.PressNext()) return;
            if (CanUse) { test.RoomDown(dot); return; }
            if (!Free) return;
            var s = HitTest(dot, Equip);
            if (s != Spot.None && game.Lets(ActOf(s))) UseOrGo(s);
            else if (game.Lets(DayZero.Act.Walk)) WalkTo(dot.x);
            else game.Nudge();
        }

        public void PointerDrag(Vector2 dot)
        {
            if (CanUse) { test.RoomDrag(dot); return; }
            if (Free && game.Lets(DayZero.Act.Walk)) walker.Drag(dot.x);
        }

        public void PointerUp() => test.RoomUp();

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
            if (s != Spot.None && !game.Lets(ActOf(s))) { game.Nudge(); return; }
            if (s != Spot.None) Sfx.Play("ui.click");     // 물건을 씀 — 마우스 · 터치 · E 모두 버튼과 같은 딸깍 (11/10 사용자 3층 3차 "상호작용은 다 딸깍")
            switch (s)
            {
                case Spot.Door:
                    SetDoorOpen(true);      // 지나갈 때만 열림 칸 (사무실 문과 같다)
                    game.GoToOffice();
                    break;
                case Spot.Clipboard:
                    if (phase == Phase.Done) hud.Say("이 요청서는 끝났어요");
                    else OpenClipboard();
                    break;
                case Spot.Equip:
                    if (phase == Phase.Done && test.StillGoing) OpenBreak();
                    else if (phase == Phase.Done) hud.Say("이 요청서는 끝났어요");
                    else if (round.Chosen == null) hud.Say("먼저 업체를 골라야 해요");
                    else if (Career.TestsLeft <= 0 && !Career.Practice && !paid) hud.Say("오늘 시험 횟수를 다 썼어요");
                    else StartTest();
                    break;
            }
        }

        void Walk(float dt)
        {
            var arrived = walker.Step(dt, Free && game.Lets(DayZero.Act.Walk), out var moved);
            if (moved && atEquip && phase != Phase.Test && phase != Phase.Result) LeaveEquip();
            if (arrived != RoomWalker.None) Use((Spot)arrived);
            var testing = phase == Phase.Test || phase == Phase.Result;
            test.AtEquip = atEquip && (testing || ui.ConsoleOpen);     // 판정 뒤 제어반이 닫혀 있으면 장비에서 손을 뗀다
            worker.FootX = walker.Foot - test.ArtOffset.x;
            worker.FaceLeft = walker.FaceLeft && !testing;
            worker.Walking = walker.Walking && !testing;
        }

        // 장비 앞을 떠나면 더는 손동작을 받지 않는다 (판정 뒤 부숴 보기는 거기서 끝)
        void LeaveEquip()
        {
            atEquip = false;
            ReleaseAll();
            test.Mood = null;
            if (phase == Phase.Done) ui.HideConsole();
        }

        void ReleaseAll()
        {
            keyPull = autoPull = false;
            keyAim = autoAim = 0;
            ui.ReleaseHold();
            hud.ReleaseTouch();
            test.RoomUp();
            test.SetHeld(false);
            test.SetAim(0);
        }

        // 테스트·디버그용 손동작 (자동 플레이): 낙하 당기기 · 내열 겨누기 (−1 위 · +1 아래). 압착 핸들은 Test.Turn 을 바로 부른다
        public void SetPull(bool on) => autoPull = on;

        public void SetAimInput(int dir) => autoAim = dir;

        // 테스트·디버그용: 서 있는 자리에서 바로 그 물건을 쓴다 (걷지 않고)
        public void UseNow(Spot s)
        {
            if (!Free) return;
            walker.SetFoot(s == Spot.Door ? DoorX : s == Spot.Clipboard ? BoardX : test.StandX);
            Use(s);
        }

        // ---------- 매 프레임 ----------

        void Update()
        {
            if (PauseState.On) return;      // 일시정지: 걷기·손동작·제어반을 멈춘다 (시험도 같은 값으로 멈춘다)
            ReadKeyboard();
            Walk(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f));
            // 손동작 입력: 낙하 당기기는 제어반 버튼·Space, 내열 겨누기는 ▲▼·↑↓(W·S). 압착 핸들은 포인터로만 (Turned·방 누르기).
            // 0일차는 그 줄이 손동작을 시킬 때만
            if (CanUse || phase == Phase.Result) Sfx.DuckBgm();     // 시험 중(결과 동작까지)에는 배경음을 작게
            var use = CanUse && game.Lets(DayZero.Act.Drop);
            test.SetHeld(use && (ui.PullDown || keyPull || autoPull));
            var aim = ui.AimDown != 0 ? ui.AimDown : keyAim != 0 ? keyAim : autoAim;
            test.SetAim(use ? aim : 0);
            UpdateHud();
            if (ui.ConsoleOpen)
            {
                if (phase == Phase.Done) ui.UpdateConsole(test, true, "닫기");     // 압착 부숴 보기
                else ui.UpdateConsole(test, phase == Phase.Test && test.CanQuit);
            }
            // 압착: 판정 뒤 계속 돌려 부순 시료가 깨지면 잠깐 보여 주고 제어반을 닫는다
            if (phase == Phase.Done && ui.ConsoleOpen && !test.StillGoing && resultRoutine == null)
                resultRoutine = StartCoroutine(CloseAfterBreak(round));
        }

        IEnumerator CloseAfterBreak(Round r)
        {
            yield return CloseConsoleLater(r);
            resultRoutine = null;
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null || game.Busy) return;
            if (game.Training && game.Tutorial.Keys(Free)) return;     // 0일차: 넘기는 줄의 Enter · Space
            var space = kb.spaceKey.wasPressedThisFrame;
            var use = kb.eKey.wasPressedThisFrame;
            var esc = kb.escapeKey.wasPressedThisFrame;
            var enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;

            switch (phase)
            {
                case Phase.Clipboard:
                    if (esc || use) { if (use) Sfx.Play("ui.click"); CloseClipboard(); }     // E 는 버튼과 같은 딸깍 (11/10 사용자 3층 2차)
                    else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ChooseVendor(0);
                    else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ChooseVendor(1);
                    else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ChooseVendor(2);
                    // 0(시험 없이 승인)은 쓰지 않는다 — 디자이너 메모 "단축키를 쓰고 싶으면 0 말고 다른 걸로" · 11/17 사용자 (T-057). 버튼으로만
                    else if (kb.aKey.wasPressedThisFrame) UseAi();
                    else if (enter) TestFromClipboard();
                    // 업체 장 넘기기 (T-051 B 안 — P01 묶음과 같은 ←↑ 앞 장 · →↓ 다음 장, 끝 장에서 멈춘다)
                    else if (kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) ui.TurnSheet(-1);
                    else if (kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) ui.TurnSheet(1);
                    break;

                case Phase.Test:
                    // 키보드는 보조: 낙하 Space 누르고 있기 = 당기기, 내열 ↑↓·W·S = 겨누기, Esc = 일시정지(아래). 압착 핸들은 키보드로 돌리지 않는다 (10/30 사용자)
                    keyPull = lab == Labs.Drop && kb.spaceKey.isPressed;
                    keyAim = lab != Labs.Heat ? 0
                        : (kb.downArrowKey.isPressed || kb.sKey.isPressed ? 1 : 0) - (kb.upArrowKey.isPressed || kb.wKey.isPressed ? 1 : 0);
                    // Esc = 일시정지 (다른 화면과 같게 — 11/17 사용자 3층, T-066). 그만두기는 제어반 버튼으로만
                    if (esc) game.OpenPause();
                    break;

                // Esc 는 클립보드 · 부숴 보기 제어반이 열려 있으면 그것을 닫고, 그 밖(시험 중 포함 — T-066)은 일시정지 (11/03 사용자, Screens P05). P03 은 Esc 로 닫지 않는다
                case Phase.Verdict:
                    if (enter) game.VerdictNext();
                    else if (esc) game.OpenPause();
                    break;

                case Phase.Result:
                    if (esc) game.OpenPause();
                    break;

                default:
                    if (esc && phase == Phase.Done && ui.ConsoleOpen) Quit();
                    else if (esc) game.OpenPause();
                    else if (use || space)
                    {
                        var s = Nearby();
                        if (s != Spot.None) { walker.Stop(); Use(s); }     // 딸깍은 Use 가 낸다
                        else game.Nudge();
                    }
                    break;
            }
        }

        void UpdateHud()
        {
            hud.SetDay(Career.Day);

            // 머리 위 [E] 는 지금 할 수 있는 물건이 범위 안에 있을 때만: 말풍선·제어반이 떠 있으면 숨기고, 판정 뒤에는 사무실 문
            // (압착 합격 뒤에는 부숴 보기용 장비도)에만 띄운다
            var near = Free && hud.Bubble == null && !ui.ConsoleOpen ? Nearby() : Spot.None;
            if (phase == Phase.Done && near != Spot.Door && !(near == Spot.Equip && test.StillGoing)) near = Spot.None;
            if (!game.Lets(ActOf(near))) near = Spot.None;      // 0일차는 그 줄이 쓰게 하는 물건에만
            if (near != Spot.None) hud.ShowPrompt(walker.Foot, BubbleBottom);
            else hud.HidePrompt();
            hud.PlaceBubble(walker.Foot, BubbleBottom);
        }
    }
}
