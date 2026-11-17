using System;
using UnityEngine;

namespace Jodal.PressLab
{
    // 압착 시험 한 번: 시료 올리기 → 가압 → 기준 도달(합격) → 파괴 하중에서 조각난다.
    // 입력에 대한 반응(하중·램)은 이 프레임에 바로 일어나고, 직원·레버·핸들은 그 뒤를 따라온다 (FR-13). 기준 시제품: Prototypes/press-test-lab-2d.html
    // 가압 규칙은 둘이다:
    //  - 레버 (옛 한 화면 씬 PressLabGame): 누르고 있는 동안 하중이 오른다
    //  - 밸브 핸들 (걷는 압착실, PressBay2D.Valve — T-044, 시안 Prototypes/screens/T01_press_pump.html 6판 확정): 방의 밸브 핸들이나 제어반 핸들을
    //    원을 그리며 돌린다. 돌리는 빠르기(바퀴/초)가 가압 속도이고, 바늘이 초록 띠 안에 있는 동안만 하중이 오른다(띠 안 5초면 기준).
    //    느리면(회색) 하중이 새고, 조금 빠르면(주황) 멈추고, 너무 빠르면(빨강) 과부하가 쌓여 0.8초면 그 시도는 실패 — 한 시험에 3번 (GameDesign 3.3·4장).
    //    시료에 닿은 뒤 처음 초록 띠에 든 뒤로 띠 밖(회색 — 손을 뗀 것 포함 · 주황 · 빨강)이 이어서 1.5초면 그 시도도 실패 — 하중이 빠지고 시료를 다시 올린다
    //    (11/06 사용자 "느리거나 빨랐을 때 실패만 추가", T-053. 초록 띠 ±25% · 과부하 0.8초는 그대로)
    public sealed class PressTest : LabTest
    {
        public enum State { Idle, Loading, Ready, Contact, Broken, Over }
        public enum Zone { Slow, Good, Fast, Over }

        // 밸브 핸들 값 (시안 맨 위 주석 TUNE·CRANK 그대로, 모두 초기값 — 사용자가 시안에서 해 보고 정했다)
        public const float Target = 0.5f;       // 목표 속도 (바퀴/초)
        public const float Width = 0.25f;       // 띠 폭 (목표 속도의 비율): 초록 0.375~0.625 · 주황 ~0.75 · 빨강 그 위
        public const float RiseTime = 5f;       // 띠 안에서 기준 하중까지 걸리는 초
        public const float Leak = 0.10f;        // 느리면 초당 기준의 이만큼 샌다
        public const float Smooth = 0.25f;      // 가압 속도를 고르게 하는 시간 상수 (초)
        public const float OverTime = 0.8f, OverCool = 0.8f;    // 빨강이면 초당 1 차고 아니면 초당 0.8 빠진다. 0.8초면 그 시도 실패
        public const float DriftTime = 1.5f;    // 처음 초록 띠에 든 뒤로 띠 밖이 이만큼 이어지면 그 시도 실패 (⚠ 11/06 초기값 — 통합 3층에서 사용자가 해 보고 정한다)
        public const float RamAtTarget = 32;    // 목표 속도로 돌릴 때 램이 내려오는 도트/초 (시료에 닿기 전)
        const float Follow = 14;                // 방 핸들이 제어반 핸들을 뒤따르는 빠르기 (/초)
        const float ReloadWait = 1.3f;          // 과부하 뒤 시료를 다시 올리기까지

        public static float BandLo => Target * (1 - Width);
        public static float BandHi => Target * (1 + Width);
        public static float BandOver => Target * (1 + 2 * Width);
        public static float BandMax => Mathf.Max(Target * 2, Target * (1 + 3 * Width));    // 계기 끝

        // 걷는 압착실 자리 (Figma 31:63, 방 도트): 레버·밸브와 프레스를 함께 덮는 상자, 시험할 때 직원 자리 (2D 시험실의 직원~레버 거리 18 그대로)
        public static readonly Vector2Int RoomOffset = new Vector2Int(-24, -10);     // 이 시험장 그림을 이만큼 옮겨 Figma 자리에 놓는다
        public const int RoomLeverX = 188;                                            // 레버(밸브) 축 (시험장 좌표)
        static readonly RectInt RoomEquip = new RectInt(156, 18, 116, 116);

        [SerializeField] PressBay2D bay;

        SampleSpec spec;
        float breaking;
        float ramTop = PressBay2D.RamRest, ramVel, afterSlam, leverP;
        bool slammed, firstContact, held, ended;
        float rate, turnAcc, turnAvg, spanAvg = 1f / 60, uiAng, roomAng, pacer, over, approach, overT, drift;
        bool steady, drifted;
        bool previewed;     // 업체를 고른 순간 미리 올린 시료가 시험대에 있다 (Preview — T-063)
        string previewKey;      // steady: 이 시료로 초록 띠에 한 번 들었다 · drifted: 마지막 실패가 벗어남이다 (아니면 과부하)
        float valveClick;                    // 밸브 딸깍까지 남은 바퀴 (소리 — SoundTable.ValveStep 마다)
        float redT;                          // 가압 속도가 빨강 칸에 이어서 있은 시간 (경고음)
        int lastEff;                         // 지난 프레임의 힘주기 단계 (오르면 직원 힘주는 소리)

        public State Current { get; private set; }
        public float Load { get; private set; }
        public bool Passed { get; private set; }
        public bool Holding { get; private set; }
        public SampleSpec Spec => spec;
        public int FragmentCount => bay.FragmentCount;
        public float Gauge => spec != null && bay.HasSample ? Mathf.Clamp01(Load / (1.5f * spec.R)) : 0;
        public bool CanFinish => Current == State.Broken || (Passed && (Current == State.Ready || Current == State.Contact));

        // 밸브 핸들 (제어반 계기·핸들이 읽는다)
        public bool Valve => bay.Valve;
        public float Rate => rate;                          // 가압 속도 (바퀴/초)
        public Zone RateZone => rate < BandLo ? Zone.Slow : rate <= BandHi ? Zone.Good : rate <= BandOver ? Zone.Fast : Zone.Over;
        public float OverFill => Mathf.Clamp01(over / OverTime);
        public float DriftFill => Mathf.Clamp01(drift / DriftTime);     // 벗어남 막대 (초록 띠 밖이 이어진 시간)
        public float WheelAngle => uiAng;                   // 제어반 핸들 각도 (라디안, 시계 방향 +) — 손가락을 바로 따른다
        public float PacerPhase => pacer;                   // 속도 안내 점 (0~1 바퀴)
        public bool CanTurn => Valve && spec != null && !ended && (Current == State.Ready || Current == State.Contact) && bay.SamplePopped;

        public event Action SampleReady, FirstContact, Passing, Broke;

        public override int Lab => Labs.Press;
        public override string Title => "압착 시험";
        public override RectInt Equip => RoomEquip;
        // 146. 디자이너 장비 자세가 있으면 3 오른쪽 149 (디자이너 "서는 자리 199" = 방 배경 x 199 — 바퀴를 쥔 손이 바퀴에 닿는 자리, T-058)
        public override float StandX => Worker2D.X - (PressBay2D.DefaultLeverX - RoomLeverX) + RoomOffset.x + (worker.Has(WorkerArt.Press) ? ArtStandShift : 0);
        const int ArtStandShift = 3;
        const float TurnSwap = 0.25f;       // ⚠ 디자이너 자세: 바퀴가 이만큼(바퀴) 돌 때마다 쥠 ↔ 돌림을 바꾼다 (통합이 정한 초기값)
        public override Vector2Int ArtOffset => RoomOffset;
        public override bool CanQuit => spec != null && !ended && !Passed && Current != State.Broken && Current != State.Over;
        public override bool StillGoing => Passed && Current != State.Broken;

        void Awake()
        {
            bay.Build();
            worker.Build(bay.Material);
            cam.ReduceMotion = reduceMotion;
        }

        public void Begin(SampleSpec s, float breakingLoad)
        {
            spec = s;
            breaking = breakingLoad;
            Load = 0; Passed = false; Mood = null; ended = false;
            Used = 0; rate = 0; turnAcc = 0; turnAvg = 0; over = 0; drift = 0; steady = false; drifted = false;
            CancelJudge();
            Current = State.Loading;
            Status = "시료를 올리는 중";
        }

        public override void BeginTest(SampleSpec s, float actual) => Begin(s, actual);

        public override void Preview(SampleSpec s)
        {
            if (Current != State.Idle) return;      // 시험 중 · 판정 뒤는 지금 그대로
            if (s == null)
            {
                if (previewed) bay.RemoveSample();
                previewed = false;
                return;
            }
            if (previewed && bay.HasSample && previewKey == s.Key) return;     // 이미 올려 둔 그 시료 (다시 튀어나오지 않게)
            bay.ClearDebris();
            bay.SpawnSample(s.Key, Variant);        // 시험할 때와 같은 시료 모습 (보도블록 색도 같다)
            previewed = true;
            previewKey = s.Key;
        }

        public override void Clear()
        {
            bay.RemoveSample();
            bay.ClearDebris();
            previewed = false;
            spec = null;
            Load = 0; Passed = false; ended = false;
            rate = 0; turnAcc = 0; turnAvg = 0; over = 0; drift = 0; steady = false;
            CancelJudge();
            ResetTime();
            Current = State.Idle;
        }

        public override void SetHeld(bool on) => held = on;

        void RefreshHolding() =>
            Holding = !Valve && held && spec != null && bay.HasSample && (Current == State.Ready || Current == State.Contact);

        // ---------- 밸브 핸들 돌리기 ----------

        // 시계 방향만 돈다 (반대로 돌리면 헛돈다 — 래칫). 제어반 핸들은 손가락을 바로 따른다
        public override void Turn(float radians)
        {
            if (!CanTurn || radians <= 0) return;
            uiAng += radians;
            turnAcc += radians / (Mathf.PI * 2);
            // 래칫 딸깍: 1/8 바퀴마다 (한 프레임에 여러 칸을 넘어도 한 번 — 표의 최소 간격)
            valveClick -= radians / (Mathf.PI * 2);
            if (valveClick > 0) return;
            valveClick = Mathf.Repeat(valveClick, SoundTable.ValveStep);
            if (valveClick <= 0) valveClick += SoundTable.ValveStep;
            Sfx.Play("press.valve");
        }

        // 방의 밸브 핸들은 직접 잡아 돌리지 않는다 — 돌리는 조작은 제어반 핸들에서만, 방 밸브는 직원이 따라 돌리는 그림 (디자이너 11/14 "밸브는 여기서만 돌림" ·
        // "직원이 따라 돌리기만", 11/17 사용자 "제어반만" — 브레인 결정, T-057. 전에는 방 어디를 눌러도 밸브 가운데 기준 각도로 돌았다)

        // ---------- 매 프레임 ----------

        void Update()
        {
            if (PauseState.On) return;      // 일시정지 (P05, 걷는 방만): 하중·핸들·연출이 멈춘다
            var realDt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            var dt = TickTime(realDt);

            RefreshHolding();
            if (Valve) UpdateValve(dt, realDt);
            else UpdatePress(dt);
            RefreshHolding();

            var r = spec != null ? Load / breaking : 0;
            var pushing = Valve ? rate > Target * 0.3f : Holding;
            Sound(r, pushing, realDt);
            var jitter = Current == State.Contact && pushing && r > 0.8f && !reduceMotion ? (UnityEngine.Random.value < 0.5f ? -1 : 1) : 0;
            bay.AnimateSample(realDt, spec != null ? Mathf.Clamp01(Load / (1.5f * spec.R)) : 0, jitter);
            bay.UpdateFragments(dt);

            leverP += ((Holding ? 1 : 0) - leverP) * Mathf.Min(1, realDt * 14);
            if (Current == State.Contact && pushing && r > 0.8f) cam.ShakeAtLeast(0.18f);

            var crack = Current == State.Contact || Current == State.Ready ? Mathf.Clamp01((r - 0.5f) / 0.45f) : 0;
            if (Valve)
            {
                bay.ValveAngle = roomAng;
                // 방 밸브 둘레의 초록 속도 안내 점은 그리지 않는다 — 디자이너 11/14 "방 밸브 초록 점 없음" (T-057). 안내 점은 제어반 핸들에만
                bay.PacerPhase = -1;
            }
            bay.Render(ramTop, Gauge, leverP, crack);
            if (Valve) DrawValveWorker(realDt);
            else worker.Draw(PoseNow(), bay.Knob, Holding, cheerT > 0, reduceMotion ? 0.25f : 1, realDt);

            // 직원 힘주는 소리: 힘주기 단계가 2 · 3 으로 오를 때 (표의 최소 간격 0.8초)
            var eff = worker.Pose == WorkerPose.Push3 ? 3 : worker.Pose == WorkerPose.Push2 ? 2 : worker.Pose == WorkerPose.Push1 ? 1 : 0;
            if (eff > lastEff && eff >= 2) Sfx.Play("press.grunt");
            lastEff = eff;
        }

        // 가압 소리 (시제품 updateAudio): 시료에 닿아 가압하는 동안 유압 웅웅(하중 비율에 따라 높고 크게), 하중 35% 부터 삐걱이 점점 잦게.
        // 하중이 빠지거나(느림) 끝나면 웅웅을 부르지 않는다 — Sfx 가 0.1초에 걸쳐 줄인다
        void Sound(float r, bool pushing, float realDt)
        {
            if (spec == null || Current != State.Contact) return;
            var pumping = Valve ? RateZone != Zone.Slow : Holding;
            if (pumping) Sfx.Loop("press.hum", Mathf.Lerp(SoundTable.HumLow, SoundTable.HumHigh, r), 1 + SoundTable.HumRise * Mathf.Clamp01(r));
            if (pushing && r > SoundTable.CreakFrom && UnityEngine.Random.value < realDt * SoundTable.CreakRate * r * r * r)
                Sfx.Play("press.creak", PressBay2D.LookOf(spec.Key).Wood ? 1 : 0, SoundTable.CreakVolume(r));
        }

        WorkerPose PoseNow()
        {
            if (flinchT > 0) return WorkerPose.Flinch;
            if (Mood.HasValue) return Mood.Value;
            if (spec != null && Current != State.Idle)
            {
                if (Current == State.Broken) return Passed ? WorkerPose.Joy : WorkerPose.Sad;
                if (Holding)
                {
                    if (Current != State.Contact) return WorkerPose.Push1;
                    var r = Load / spec.R;
                    return r >= 1 ? WorkerPose.Push3 : r >= 0.55f ? WorkerPose.Push2 : WorkerPose.Push1;
                }
            }
            return WorkerPose.Idle;
        }

        // 밸브 핸들 직원 (시안 poseNow·drawWorker): 시험 중에는 앞손으로 손잡이를, 뒷손으로 왼쪽 테두리를 잡고 있다.
        // 돌리는 동안 하중에 따라 힘주기 1·2·3, 과부하가 쌓이면 힘주기 3 과 땀. 결과 뒤 기분이 정해져 있으면 그 자세
        void DrawValveWorker(float realDt)
        {
            var look = new WorkerLook { Pose = WorkerPose.Idle, Eff = -1, Jitter = true, Mark = Mark(flinchT > 0) };
            var mood = MoodPose();
            if (mood.HasValue) look.Pose = mood.Value;
            else if (spec != null && AtEquip && (Current == State.Ready || Current == State.Contact || Current == State.Loading))
            {
                look.Pose = rate < Target * 0.2f || Current == State.Loading ? WorkerPose.Hold
                    : over > 0.3f ? WorkerPose.Push3
                    : Current != State.Contact ? WorkerPose.Push1
                    : Load / spec.R >= 1 ? WorkerPose.Push3 : Load / spec.R >= 0.55f ? WorkerPose.Push2 : WorkerPose.Push1;
                var c = bay.ValveCenter;
                look.Front = new Vector2Int(bay.Grip.x - 1, bay.Grip.y);
                look.Back = new Vector2Int(c.x - PressBay2D.ValveR - 1, c.y + 2);
                look.Sweat = over > 0.2f;
                // 디자이너 자세 (T-058): 바퀴를 쥐고 있다가, 돌리는 동안 쥠 ↔ 돌림(손 한 칸 아래)을 번갈아. 표정은 힘주기 단계 — 잡고만 있으면 힘주기 1 결심(디자이너 "기본")
                if (worker.Has(WorkerArt.Press))
                {
                    var turning = look.Pose != WorkerPose.Hold;
                    var down = turning && Mathf.FloorToInt(roomAng / (Mathf.PI * 2) / TurnSwap) % 2 != 0;
                    var face = look.Pose == WorkerPose.Push3 ? 2 : look.Pose == WorkerPose.Push2 ? 1 : 0;
                    look.Art = WorkerArt.Press;
                    look.Cel = (down ? 3 : 0) + face;
                }
            }
            worker.Draw(look, reduceMotion ? 0.25f : 1, realDt);
        }

        // ---------- 밸브 핸들 규칙 (시안 updatePress) ----------

        void UpdateValve(float dt, float realDt)
        {
            // 이번 프레임에 돌린 바퀴 → 가압 속도 (0.25초 시간 상수로 고르게, 손이 하는 일이라 실제 시간).
            // 속도는 자르지 않은 프레임 시간으로 잰다 — 1/20초로 자른 시간으로 나누면 느린 프레임(폰 웹 빌드 등)에서 속도가 부풀어 과부하가 난다
            // 돌린 양과 지난 시간을 따로 고르게 해 나눈다 — 입력이 한 프레임 늦게 들어오거나 프레임 시간이 들쭉날쭉해도 속도가 튀지 않는다
            var turns = turnAcc;
            turnAcc = 0;
            // 프레임마다 같은 무게로 고르게 한다 (평균 프레임 시간은 최근 20 프레임쯤) — 프레임 시간이 고르면 시안의 0.25초 고르기와 같다
            var spanDt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            spanAvg += (spanDt - spanAvg) * 0.05f;
            turnAvg += (turns - turnAvg) * (1 - Mathf.Exp(-spanAvg / Smooth));
            rate = turnAvg / spanAvg;
            // 방 핸들은 제어반 핸들을 14/초로 뒤따른다
            roomAng = roomAng + (uiAng - roomAng) * Mathf.Min(1, realDt * Follow);
            if (CanTurn) pacer = (pacer + spanDt * Target) % 1;     // 안내 점도 실제 시간으로 (느린 프레임에서 목표보다 느리게 돌지 않게)

            var pumping = Current == State.Ready || Current == State.Contact;
            // 빨강 칸에 들면 경고음 한 번 — 바늘이 한두 프레임 튀는 것에는 울리지 않게 빨강이 SoundTable.OverloadHold 초 이어질 때 (나가면 다시)
            if (pumping && !Passed && !ended && RateZone == Zone.Over)
            {
                var before = redT;
                redT += realDt;
                if (before < SoundTable.OverloadHold && redT >= SoundTable.OverloadHold) Sfx.Play("press.overload");
            }
            else redT = 0;
            if (pumping && !Passed && !ended)
            {
                if (RateZone == Zone.Over) over += realDt;
                else over = Mathf.Max(0, over - OverCool * realDt);
                if (over >= OverTime) { Overload(); return; }
                // 벗어남: 시료에 닿은 뒤 처음 초록 띠에 들면 세기 시작한다. 띠 안이면 0 으로, 밖이면 쌓인다
                if (Current == State.Contact)
                {
                    if (RateZone == Zone.Good) { steady = true; drift = 0; }
                    else if (steady) drift += realDt;
                    if (drift >= DriftTime) { Drift(); return; }
                }
            }

            switch (Current)
            {
                case State.Idle:
                    ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 60 * dt);
                    break;

                case State.Loading:
                    Reload(dt);
                    break;

                case State.Ready:
                {
                    // 램은 속도와 상관없이 돌린 만큼 내려온다 (목표 속도면 32도트/초)
                    var contactTop = PressBay2D.PlatenTop - bay.SampleHeight - PressBay2D.RamH;
                    if (bay.SamplePopped) approach += turns * RamAtTarget / Target;
                    var target = Mathf.Min(contactTop, PressBay2D.RamRest + approach);
                    ramTop = Mathf.Min(target, ramTop + 120 * dt);
                    if (ramTop >= contactTop - 0.01f)
                    {
                        ramTop = contactTop;
                        Current = State.Contact;
                        approach = 0;
                        cam.ShakeAtLeast(0.3f);
                        Sfx.Play("press.contact");
                        Haptics.Contact();
                        if (firstContact) { firstContact = false; FirstContact?.Invoke(); }
                    }
                    else if (bay.SamplePopped && !ended) Status = Ready;
                    break;
                }

                case State.Contact:
                {
                    // 초록 띠 안일 때만 정해진 빠르기(기준까지 5초)로 오른다 — 빨리 돌린다고 더 빨리 오르지 않는다. 회색이면 새고, 주황·빨강이면 멈춘다
                    var R = spec.R;
                    var zone = RateZone;
                    if (zone == Zone.Good) Load += R / RiseTime * dt;
                    else if (zone == Zone.Slow && !Passed) Load = Mathf.Max(0, Load - Leak * R * dt);    // 합격한 뒤에는 새지 않는다 (도장의 "도달"과 숫자가 어긋나지 않게)
                    ramTop = PressBay2D.PlatenTop - bay.SampleHeight - PressBay2D.RamH;
                    if (!Passed && Load >= R && Load < breaking) Pass();
                    if (Load >= breaking) Break();
                    else if (!Passed && !ended)
                        Status = zone == Zone.Good ? "알맞은 속도예요 · 이대로 고르게 돌려요"
                            : zone == Zone.Slow ? (Load > 0 ? "너무 느려요 · 압력이 새고 있어요" : Ready)
                            : zone == Zone.Fast ? "조금 빨라요 · 압력이 멈췄어요" : "너무 빨라요 · 과부하!";
                    break;
                }

                case State.Broken:
                    Fall(dt);
                    break;

                case State.Over:
                    ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 60 * dt);
                    Load = Mathf.Max(0, Load - spec.R * 2 * dt);     // 벗어남이면 하중이 빠진다 (과부하는 이미 0)
                    overT -= realDt;
                    if (overT > 0) break;
                    if (Used >= Tries)
                    {
                        ended = true;
                        Current = State.Idle;
                        RaiseGaveUp(drifted ? "시험 실패 — 가압이 고르지 않았어요. 횟수는 돌아오지 않아요" : "시험 실패 — 과부하로 시료가 튀었어요. 횟수는 돌아오지 않아요");
                    }
                    else
                    {
                        Current = State.Loading;
                        rate = 0; turnAvg = 0;
                        Status = "시료를 다시 올리는 중";
                    }
                    break;
            }
        }

        const string Ready = "핸들을 시계 방향으로 돌리세요. 바늘이 초록 띠 안에 있는 동안만 압력이 올라가요";

        // 너무 빨리 돌려 빨강이 0.8초 쌓였다: 그 시도는 실패. 시료가 옆으로 튀어 떨어지고 프레스가 김을 뿜는다
        void Overload()
        {
            Current = State.Over;
            Used++;
            drifted = false;
            Load = 0; over = 0; drift = 0; steady = false; rate = 0; turnAcc = 0; turnAvg = 0;
            overT = ReloadWait;
            bay.ThrowSample(reduceMotion);
            Sfx.Play("press.vent");
            cam.AddShake(0.7f);
            flinchT = 0.7f;
            Status = Used >= Tries ? "과부하로 시료가 튀었어요. 시험 실패예요" : $"과부하로 시료가 튀었어요. 시료를 다시 올려요 (시도 {Used}/{Tries})";
        }

        // 초록 띠 밖(느림 · 조금 빠름)이 1.5초 이어졌다: 그 시도는 실패. 하중이 빠지고 램이 올라간 뒤 시료를 다시 올린다 (과부하와 같은 흐름, 시료는 튀지 않는다)
        void Drift()
        {
            Current = State.Over;
            Used++;
            drifted = true;
            over = 0; drift = 0; steady = false; rate = 0; turnAcc = 0; turnAvg = 0;
            overT = ReloadWait;
            Sfx.Play("press.vent");
            cam.ShakeAtLeast(0.25f);
            flinchT = 0.5f;
            // 상태 한 줄이 두 줄로 넘어가지 않게 과부하 문구와 같은 길이로 (제어반 높이가 출렁이지 않게)
            Status = Used >= Tries ? "가압이 고르지 않아요. 시험 실패예요" : $"가압이 고르지 않아요. 시료를 다시 올려요 (시도 {Used}/{Tries})";
        }

        void Pass()
        {
            Passed = true;
            Passing?.Invoke();
            if (!Valve) { cheerT = 0.9f; return; }
            Status = "기준 하중을 버텨서 합격이에요. 계속 돌리면 부서질 때까지 눌러 볼 수 있어요";
            RaiseJudged(true, $"기준 {Rules.FormatLoad(spec.R, spec)} 도달");
        }

        // ---------- 레버 규칙 (옛 한 화면 씬) ----------

        void UpdatePress(float dt)
        {
            switch (Current)
            {
                case State.Idle:
                    ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 60 * dt);
                    break;

                case State.Ready:
                {
                    var contactTop = PressBay2D.PlatenTop - bay.SampleHeight - PressBay2D.RamH;
                    if (Holding && bay.SamplePopped)
                    {
                        ramTop += 85 * dt;
                        if (ramTop >= contactTop)
                        {
                            ramTop = contactTop;
                            Current = State.Contact;
                            cam.ShakeAtLeast(0.3f);
                            Sfx.Play("press.contact");
                            Haptics.Contact();
                            if (firstContact) { firstContact = false; FirstContact?.Invoke(); }
                        }
                    }
                    else ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 55 * dt);
                    break;
                }

                case State.Contact:
                {
                    // 누르고 있으면 하중이 점점 빨리 오르고, 손을 떼면 빠지기 시작한다
                    var R = spec.R;
                    if (Holding) Load += R * (0.18f + 0.5f * Load / R) * dt;
                    else Load = Mathf.Max(0, Load - R * 0.9f * dt);
                    ramTop = PressBay2D.PlatenTop - bay.SampleHeight - PressBay2D.RamH;
                    if (!Passed && Load >= R && Load < breaking) Pass();
                    if (Load >= breaking) Break();
                    else if (Load <= 0 && !Holding) Current = State.Ready;
                    break;
                }

                case State.Broken:
                    Fall(dt);
                    break;

                case State.Loading:
                    Reload(dt);
                    break;
            }
        }

        // 램을 올리고 새 시료를 올린다 (시료는 0.32초에 걸쳐 튀어나온다)
        void Reload(float dt)
        {
            ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 140 * dt);
            if (ramTop > PressBay2D.RamRest + 0.5f) return;
            // 업체를 고를 때 미리 올린 시료가 있으면 그대로 쓴다 (다시 튀어나오지 않게 — T-063)
            if (!(previewed && bay.HasSample))
            {
                bay.ClearDebris();
                bay.SpawnSample(spec.Key, Variant);     // 보도블록 색은 요청서마다 (LabRoom 이 정한다 — 다시 시험해도 같다)
            }
            previewed = false;
            Load = 0; Passed = false; slammed = false; firstContact = true; approach = 0; drift = 0; steady = false;
            Current = State.Ready;
            SampleReady?.Invoke();
        }

        // 파편이 옆으로 빠질 틈을 잠깐 준 뒤 램이 가압판까지 떨어지고, 다음 시험까지 내려가 있다
        void Fall(float dt)
        {
            if (slammed) Load = Mathf.Max(0, Load - spec.R * 1.2f * dt);
            else if (afterSlam > 0) afterSlam -= dt;
            else
            {
                ramVel += 900 * dt;
                ramTop += ramVel * dt;
                var floorTop = PressBay2D.PlatenTop - PressBay2D.RamH;
                if (ramTop >= floorTop)
                {
                    ramTop = floorTop; ramVel = 0; slammed = true;
                    Sfx.Play("press.slam");
                    Haptics.Slam();
                    cam.AddShake(0.55f);
                    bay.KickPlatenPieces();
                }
            }
        }

        void Break()
        {
            Current = State.Broken;
            slammed = false; afterSlam = 0.14f; ramVel = 0;
            Load = breaking;
            bay.Shatter(reduceMotion);
            Sfx.Play("press.break", PressBay2D.LookOf(spec.Key).Wood ? 1 : 0);
            Haptics.Break();
            Hitstop(0.085f);
            Slow(0.2f, 0.45f, 0.7f);
            cam.AddShake(1.1f);
            flinchT = 0.7f;
            Broke?.Invoke();
            if (!Valve) return;
            if (!Passed)
            {
                ended = true;
                Status = $"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준 미달이라 불합격이에요";
                JudgeLater(false, $"파괴 {Rules.FormatLoad(breaking, spec)} < 기준", 0.38f);
            }
            else Status = $"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준의 {Mathf.RoundToInt(breaking / spec.R * 100)}%까지 버텼어요";
        }
    }
}
