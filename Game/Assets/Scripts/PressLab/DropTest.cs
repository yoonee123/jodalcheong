using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // T02 낙하 시험 (T-016, 시안 Prototypes/screens/R03-R04_labs.html 아티팩트 6판 — 10/30 사용자 확정). 손가락 하나:
    // 제어반 버튼을 누르고 있으면 직원이 줄을 당겨 추가 일정하게 오르고(25 cm/초), 손을 떼는 순간 그 높이에서 떨어진다.
    // 30 cm 부터 팔이 떨려 추·게이지가 출렁인다(100 cm 에서 ±4 cm — 규격 띠 ±3 cm 보다 크다). 규격 띠(100 ±3 cm)를 지나는 순간 떼야 한다.
    // 띠 밖에서 떼면 — 낮게("툭")든 넘겨(금)든 — 시도 하나. 3번 안에 띠에 못 맞추면 시험 실패 (11/06 사용자 "3번 안에 지점에 못 맞추면 시험 횟수가 까이게", GameDesign 3.3 · T-053):
    //  - 띠보다 낮게 떼면 "툭" 하고 다시 당긴다. 세 번째가 낮으면 "툭" 뒤 시험 실패
    //  - 띠를 넘겨 떼면 안전모에 금이 간다(넘김 금 1·2갈래). 세 번째가 넘기면 깨져 시험 실패
    //  - 띠 안에서 떼면 판정: 업체 안전모의 실제 성능(버티는 높이 cm)이 기준 이상이면 합격, 기준의 80% 이상이면 금, 그 아래면 깨짐 (브레인 ⚠ 초기안)
    //    넘김 금은 판정에 넣지 않는다 — 넘김 금이 남은 채 합격이면 "규격 낙하는 버텼어요"
    // 입력에 대한 반응(추·게이지)은 바로 일어나고, 직원 손·몸 젖힘은 뒤따른다. 모든 값은 시안 맨 위 주석 DROP 그대로 (초기값).
    public sealed class DropTest : LabTest
    {
        const float Tol = 1.2f;                 // 규격 ±3 cm (도트)
        const float Haul = 10;                  // 당기기 25 cm/초 (도트/초)
        const float TremFrom = 12, TremAmp = 1.6f, TremMax = 2.6f, TremF1 = 1.7f, TremF2 = 2.9f;   // 팔 떨림: 30 cm 부터, 100 cm 에서 ±4 cm, 최대 ±6.5 cm
        const float Gravity = 900, PreSlow = 6, PreScale = 0.3f, Follow = 14;
        const float CrackRatio = 0.8f;          // 실제/기준이 이만큼 이상이면 금, 아래면 깨짐 (⚠ 초기안)
        static readonly RectInt RoomEquip = new RectInt(172, 10, 77, 124);     // 감개 ~ 시험대 오른쪽 끝 (디자이너 그림 배경 222~298 — 아트 2차)
        const float Stand = 162;

        public static int SpecCm => Mathf.RoundToInt(DropBay2D.Spec * DropBay2D.Cm);     // 100
        public static int TolCm => Mathf.RoundToInt(Tol * DropBay2D.Cm);                // 3
        public static int MaxCm => Mathf.RoundToInt(DropBay2D.Max * DropBay2D.Cm);       // 150

        enum Phase { Idle, Loading, Ready, Haul, Fall, Bounce, Rise, Done }
        enum Helmet { Ok, Crack, Broken }

        [SerializeField] DropBay2D bay;

        SampleSpec spec;
        float actual;
        Phase phase, next;
        Helmet helmet;
        float reelNext;                 // 다음 감개 끼릭 높이 (cm, 소리 — SoundTable.ReelStepCm 마다)
        float h = DropBay2D.Rest, hb = DropBay2D.Rest, tremA, tph, vel, pop, haulT, squash, crackT, dmgT = 1, pull, relT, bAmp, bDur, bt, dropH;
        bool valid, pre, bigHit, held, ended;
        List<Vector2Int> cracks;
        readonly List<List<Vector2Int>> dmg = new List<List<Vector2Int>>();

        // 제어반이 읽는 것
        public int HeightCm => Mathf.RoundToInt(h * DropBay2D.Cm);
        public float Fill => Mathf.Clamp01(h / DropBay2D.Max);
        public bool InBand => phase == Phase.Haul && BandNow();
        public bool CanPull => !ended && (phase == Phase.Ready || phase == Phase.Haul);
        public bool Pulling => phase == Phase.Haul;
        public bool Held => held;

        public override int Lab => Labs.Drop;
        public override string Title => "낙하 시험";
        public override RectInt Equip => RoomEquip;
        public override float StandX => Stand;
        public override bool CanQuit => spec != null && !ended && phase != Phase.Done;

        void Awake()
        {
            bay.Build();
            worker.Build(bay.Material, DropBay2D.FloorY);
            cam.ReduceMotion = reduceMotion;
        }

        public override void SetHeld(bool on) => held = on;

        public override void BeginTest(SampleSpec s, float actualCm)
        {
            ResetState();
            spec = s;
            actual = actualCm;
            phase = Phase.Loading;
            Status = "시료를 올리는 중";
            if (preview != null) pop = 1;      // 업체를 고를 때 이미 올려 둔 안전모 — 다시 튀어나오지 않게 (T-063)
            preview = null;
        }

        // 업체를 고른 순간 추가 안전모를 받침에 올려 보여 준다 (T-063). 시험 중 · 판정 뒤는 지금 그대로
        SampleSpec preview;

        public override void Preview(SampleSpec s)
        {
            if (spec != null) return;
            preview = s;
        }

        public override void Clear()
        {
            ResetState();
            spec = null;
            preview = null;
            phase = Phase.Idle;
        }

        void ResetState()
        {
            h = hb = DropBay2D.Rest;
            tremA = vel = pop = haulT = squash = crackT = pull = relT = bAmp = bDur = bt = dropH = 0;
            dmgT = 1;
            valid = pre = bigHit = held = ended = false;
            helmet = Helmet.Ok;
            cracks = null;
            dmg.Clear();
            Used = 0;
            Mood = null;
            flinchT = 0;
            CancelJudge();
            ResetTime();
            bay.Fx.Clear();
        }

        bool BandNow() => Mathf.Abs(Mathf.RoundToInt(h * DropBay2D.Cm) - SpecCm) <= TolCm;

        // 팔 떨림: 폭은 당긴 높이에 비례하고, 두 떨림(1.7·2.9 Hz)을 섞어 고르지 않게 흔들린다
        static float TremAmpOf(float b) => Mathf.Min(TremMax, Mathf.Max(0, (b - TremFrom) / (DropBay2D.Spec - TremFrom)) * TremAmp);

        static float TremWave(float t, float ph) =>
            0.65f * Mathf.Sin(2 * Mathf.PI * TremF1 * t + ph) + 0.35f * Mathf.Sin(2 * Mathf.PI * TremF2 * t + ph * 1.7f + 1.3f);

        const string ReadyText = "당기기를 누르고 있으면 추가 올라가요. 규격 높이 띠에서 손을 떼세요";

        // ---------- 매 프레임 ----------

        void Update()
        {
            if (PauseState.On) return;      // 일시정지 (P05): 추·안전모·연출이 그 자리에 멈춘다
            var realDt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            var dt = TickTime(realDt) * (pre ? PreScale : 1);
            if (spec != null) UpdateDrop(dt, realDt);
            bay.Fx.Update(dt, realDt);
            Render(realDt);
        }

        void UpdateDrop(float dt, float realDt)
        {
            if (phase == Phase.Loading)
            {
                pop = Mathf.Min(1, pop + realDt / 0.32f);
                if (pop >= 1) { phase = Phase.Ready; Status = ReadyText; }
            }
            // 당기기: 누르고 있는 동안 추가 일정하게 오르고 팔 떨림이 그 위에 얹힌다 (추·게이지는 바로, 직원 손은 뒤따른다). 떼면 그 높이에서 떨어진다
            var pulling = held && !ended;
            if (pulling && phase == Phase.Ready) { phase = Phase.Haul; haulT = 0; hb = h; tph = Random.Range(0, Mathf.PI * 2); reelNext = hb * DropBay2D.Cm + SoundTable.ReelStepCm; }
            if (phase == Phase.Haul)
            {
                if (!pulling) Release();
                else
                {
                    haulT += realDt;
                    hb = Mathf.Min(DropBay2D.Max, hb + Haul * realDt);
                    var cm = hb * DropBay2D.Cm;
                    if (cm >= reelNext)
                    {
                        reelNext += SoundTable.ReelStepCm;
                        Sfx.Play("drop.reel", pitch: 1 + SoundTable.ReelRise * cm / (DropBay2D.Max * DropBay2D.Cm));
                    }
                    tremA = TremAmpOf(hb);
                    h = Mathf.Clamp(hb + tremA * TremWave(haulT, tph), 0, DropBay2D.Max);
                }
            }
            else tremA = Mathf.Max(0, tremA - realDt * 6);

            if (phase == Phase.Fall)
            {
                vel += Gravity * dt;
                h -= vel * dt;
                if (valid && !pre && h <= PreSlow) pre = true;
                if (h <= 0) Impact();
            }
            else if (phase == Phase.Bounce)
            {
                bt += dt;
                h = bAmp * Mathf.Sin(Mathf.Min(1, bt / bDur) * Mathf.PI);
                if (bt >= bDur) { h = 0; phase = next; }
            }
            else if (phase == Phase.Rise)
            {
                h = Mathf.Min(DropBay2D.Rest, h + 40 * dt);
                if (h >= DropBay2D.Rest) phase = Phase.Ready;
            }

            var holding = phase == Phase.Ready || phase == Phase.Haul || phase == Phase.Rise;
            pull += ((holding ? h / DropBay2D.Max : 0) - pull) * Mathf.Min(1, realDt * Follow);
            squash = Mathf.Max(0, squash - realDt);
            relT = Mathf.Max(0, relT - realDt);
            if (helmet == Helmet.Crack) crackT = Mathf.Min(1, crackT + realDt / 0.15f);
            dmgT = Mathf.Min(1, dmgT + realDt / 0.15f);
            if (phase == Phase.Haul)
                Status = hb >= DropBay2D.Max ? "더 올라가지 않아요. 손을 떼면 떨어져요"
                    : tremA > 0.6f ? "팔이 떨려요 · 띠를 지나는 순간에 손을 떼세요" : "당기는 중 · 규격 높이 띠에서 손을 떼세요";
        }

        // 떼는 순간 그 높이에서 떨어진다 (다음 프레임을 기다리지 않음). 거의 안 올리고 떼면 아무 일 없음
        void Release()
        {
            if (h - DropBay2D.Rest < 0.4f) { phase = Phase.Ready; h = DropBay2D.Rest; Status = ReadyText; return; }
            valid = BandNow();
            dropH = h;
            vel = 0;
            pre = false;
            phase = Phase.Fall;
            relT = 0.25f;
            Sfx.Play("drop.release");
            Status = $"{HeightCm} cm에서 놓았어요";
        }

        // 띠 밖에서 뗐을 때: 시도 하나 (낮게든 넘겨서든). 낮으면 "툭" 하고 안전모에 짧은 금(11/12 — 아트 적용 2차 3부) 뒤 다시, 넘기면 안전모에 금.
        // 세 번째도 띠 밖이면 시험 실패 — 넘겨서면 깨지고, 낮게면 "툭" · 금 뒤 실패 (11/06, T-053). 금은 어느 쪽이든 판정에 넣지 않는다
        void Miss()
        {
            var cm = Mathf.RoundToInt(dropH * DropBay2D.Cm);
            var high = cm > SpecCm;
            bt = 0;
            Used++;
            var last = Used >= Tries;
            if (high)
            {
                Sfx.Play("drop.impact");
                if (!last) Sfx.Play("drop.crack");
                bigHit = true;
                flinchT = 0.7f;
                if (last)
                {
                    helmet = Helmet.Broken;
                    dmg.Clear();
                    ShatterFx();
                    phase = Phase.Done;
                    ended = true;
                    Status = $"{cm} cm · 세 번 놓쳐서 안전모가 깨졌어요. 시험 실패예요";
                    RaiseGaveUp("시험 실패 — 안전모가 깨졌어요. 횟수는 돌아오지 않아요");
                    return;
                }
                // 넘김 금: 넘길 때마다 한 갈래씩 (왼쪽 → 오른쪽)
                var first = dmg.Count == 0;
                dmg.Add(DropBay2D.Branch(first ? -1 : 1, first ? 0 : 1));
                dmgT = 0;
                squash = 0.08f;
                bay.Fx.Puff(bay.HitX, bay.HelmetTop + 1, 14, PixelLayer.Hex(0xd0ccc4), 10);
                bay.Fx.Chips(bay.HitX, bay.HelmetTop + 1, 8, new[] { PixelLayer.Hex(0xe9edf0), PixelLayer.Hex(0xc9d1d9) }, 40, 100);
                Hitstop(0.06f);
                cam.AddShake(0.8f);
                bay.Fx.Flash(reduceMotion ? 0.12f : 0.3f);
                phase = Phase.Bounce; bAmp = 2; bDur = 0.16f; next = Phase.Rise;
                Status = $"{cm} cm · 너무 높아서 안전모에 금이 갔어요 (시도 {Used}/{Tries})";
                return;
            }
            Sfx.Play("drop.short");
            // 낮게 떼도 안전모에 금 (11/12 사용자 "합격점 밑에서 손 뗄 때도 모자에 크랙가게" — 아트 적용 2차 3부, 브레인 전달):
            // 넘김 금과 같은 꼴로 한 갈래씩(같은 목록 — 왼쪽 → 오른쪽 번갈아), 넘김 금보다 짧게(⚠). "툭" 연출은 그대로이고 금 소리를 더한다. 판정에는 넣지 않는다
            Sfx.Play("drop.crack");
            var firstLow = dmg.Count == 0;
            dmg.Add(DropBay2D.Branch(dmg.Count % 2 == 0 ? -1 : 1, firstLow ? 0 : 1, true));
            dmgT = 0;
            cam.ShakeAtLeast(0.25f);
            bay.Fx.Puff(bay.HitX, bay.HelmetTop, 6, PixelLayer.Hex(0xd0ccc4), 6);
            phase = Phase.Bounce; bAmp = 2; bDur = 0.18f;
            if (last)
            {
                // "툭" 하고 멈춘 뒤 시험 실패 (튀어 오르는 것은 그대로 보인다)
                next = Phase.Done;
                ended = true;
                bigHit = false;
                flinchT = 0.5f;
                Status = $"{cm} cm · 규격 높이를 세 번 놓쳤어요. 시험 실패예요";
                RaiseGaveUp("시험 실패 — 규격 높이를 세 번 놓쳤어요. 횟수는 돌아오지 않아요");
                return;
            }
            next = Phase.Rise;
            Status = $"{cm} cm · 낮아서 금이 갔어요. 다시 당겨요 (시도 {Used}/{Tries})";     // ⚠ 문구 초기안 (전 "높이가 모자라요. 다시 당기세요" — 같은 길이)
        }

        void ShatterFx()
        {
            Sfx.Play("drop.shatter");
            bay.Shatter();
            bay.Fx.Puff(bay.HitX, bay.HelmetTop + 4, 40, PixelLayer.Hex(0xd0ccc4), 13);
            bay.Fx.Chips(bay.HitX, bay.HelmetTop + 4, 26, new[] { PixelLayer.Hex(0xe9edf0), PixelLayer.Hex(0xc9d1d9), PixelLayer.Hex(0xffffff) }, 60, 160);
            Hitstop(0.085f);
            cam.AddShake(1.4f);
            bay.Fx.Flash(reduceMotion ? 0.2f : 0.75f);
            Slow(0.2f, 0.45f, 0.7f);
        }

        // 추가 안전모에 닿았다: 띠 안에서 뗐으면 판정
        void Impact()
        {
            h = 0;
            pre = false;
            if (!valid) { Miss(); return; }
            var cm = Mathf.RoundToInt(dropH * DropBay2D.Cm);
            var pass = actual >= spec.R;
            var crack = !pass && actual / spec.R >= CrackRatio;
            Sfx.Play("drop.impact");
            if (crack) Sfx.Play("drop.crack");
            Hitstop(0.085f);
            flinchT = 0.7f;
            bigHit = true;
            if (pass)
            {
                squash = 0.12f;
                bay.Fx.Puff(bay.HitX, bay.HelmetTop + 1, 14, PixelLayer.Hex(0xd0ccc4), 12);
                cam.AddShake(0.5f);
                bay.Fx.Flash(reduceMotion ? 0.1f : 0.25f);
                Slow(0.4f, 0.2f, 0.3f);
                bAmp = 4; bDur = 0.22f;
            }
            else if (crack)
            {
                helmet = Helmet.Crack;
                cracks = DropBay2D.Cracks();
                crackT = 0;
                squash = 0.08f;
                bay.Fx.Puff(bay.HitX, bay.HelmetTop + 1, 18, PixelLayer.Hex(0xd0ccc4), 12);
                bay.Fx.Chips(bay.HitX, bay.HelmetTop + 1, 10, new[] { PixelLayer.Hex(0xe9edf0), PixelLayer.Hex(0xc9d1d9) }, 50, 120);
                cam.AddShake(0.8f);
                bay.Fx.Flash(reduceMotion ? 0.15f : 0.4f);
                Slow(0.3f, 0.3f, 0.4f);
                bAmp = 2; bDur = 0.16f;
            }
            else
            {
                helmet = Helmet.Broken;
                ShatterFx();
                bAmp = 0;
            }
            phase = bAmp > 0 ? Phase.Bounce : Phase.Done;
            bt = 0;
            next = Phase.Done;
            ended = true;
            // 넘김 금은 판정과 따로다 (시험을 잘못해서 생긴 것) — 금이 남은 채 합격이면 "규격 낙하는 버텼어요" (⚠ 문구 초기안)
            var cap = pass ? (dmg.Count > 0 ? "규격 낙하는 버텼어요" : "멀쩡해요") : crack ? "금이 갔어요" : "깨졌어요";
            Status = pass
                ? (dmg.Count > 0 ? $"{cm} cm 규격 낙하는 버텨서 합격이에요. 넘김 금은 판정에 넣지 않아요" : $"{cm} cm에서 떨어뜨려도 멀쩡해서 합격이에요")
                : $"{cm} cm 낙하에 {cap}. 기준 미달이라 불합격이에요";
            JudgeLater(pass, $"{cm} cm 낙하 · {cap}", 0.38f);
        }

        // ---------- 그리기 ----------

        void Render(float realDt)
        {
            bay.BeginFrame();
            var testing = spec != null;
            var holdingDraw = testing && AtEquip && !Mood.HasValue && flinchT <= 0
                && (phase == Phase.Ready || phase == Phase.Haul || phase == Phase.Rise || phase == Phase.Loading);
            bay.DrawSpecMark(h, testing && phase != Phase.Loading);
            bay.DrawHelmet(testing && helmet != Helmet.Broken ? pop : !testing && preview != null ? 1 : 0, squash > 0, dmg, dmgT, helmet == Helmet.Crack ? cracks : null, crackT);
            // 시험 밖에서 추는 쉬는 자리(디자이너 그림 60 cm ⚠ — 코드 그림은 Rest)에 있고, 시료를 올리는 동안 시험 시작 높이(Rest 15 cm)로 내려온다 (아트 2차)
            var drawH = !testing ? bay.IdleH : phase == Phase.Loading ? Mathf.Lerp(bay.IdleH, h, pop) : h;
            bay.DrawWeight(drawH);
            bay.DrawPulleys();
            if (testing) bay.DrawReelSpin(drawH);
            // 디자이너 자세(T-058)는 고리에 걸린 손잡이를 그 자리에서 쥔다 — 손잡이는 걸린 그대로 그리고 주먹이 그 위를 덮는다 (디자이너 "방 안 모습")
            if (!holdingDraw || worker.Has(WorkerArt.Drop)) bay.DrawHandleHanging();
            DrawWorker(realDt, holdingDraw);
            bay.EndFrame();
        }

        // 직원 (시안 dropWorker): 줄을 잡고 선다 → 당기는 동안 높이만큼 손이 가슴까지 내려오고(힘주기 1·2·3) 팔 떨림만큼 손이 떨린다 →
        // 손을 떼면 두 손이 벌어지고 → 충돌에 움찔("!"). 결과 뒤 기분이 정해져 있으면 그 자세
        void DrawWorker(float realDt, bool holdingDraw)
        {
            var motion = reduceMotion ? 0.25f : 1;
            var look = new WorkerLook { Pose = Mood ?? WorkerPose.Idle, Eff = -1, Mark = Mark(false) };
            if (spec != null)
            {
                if (flinchT > 0) { look.Pose = WorkerPose.Flinch; look.Mark = bigHit ? WorkerMark.Alarm : WorkerMark.None; }
                else if (Mood.HasValue) { }
                else if (holdingDraw)
                {
                    var hauling = phase == Phase.Haul;
                    var eff = hauling ? (pull < 0.34f ? 1 : pull < 0.67f ? 2 : 3) : 1;
                    var shiver = hauling ? h - hb : 0;
                    var jit = hauling && tremA > 1 && Random.value < 0.5f * motion ? 1 : 0;
                    var lean = -Mathf.RoundToInt(pull * 3) - jit;
                    float bx = StandX - 6 + lean, by = DropBay2D.FloorY - 19;
                    var front = new Vector2Int(Mathf.RoundToInt(bx + 14 - pull * 4), Mathf.RoundToInt(by - 7 + pull * 12 + shiver));
                    var back = new Vector2Int(front.x - 3, Mathf.RoundToInt(front.y + 3 - shiver * 0.5f));
                    look = new WorkerLook
                    {
                        Pose = eff == 3 ? WorkerPose.Push3 : eff == 2 ? WorkerPose.Push2 : WorkerPose.Push1, Eff = eff,
                        Lean = lean, Front = front, Back = back, Sweat = tremA > 0.8f, Mark = WorkerMark.None,
                        Mid = (g, h1, h2) => DropBay2D.DrawGrip(g, h1 - (h2 - h1), h2 + (h2 - h1)),    // 감개 줄 손잡이: 두 손 밖으로 나오게
                    };
                    // 디자이너 자세 (T-058): 손잡이 쥠 → 당기는 동안 당김(손 한 칸 아래). 표정은 줄 당기기(디자이너 "기본"), 힘주기 2 · 3 이면 이악물기.
                    // 줄은 방 배경 · 걸린 손잡이 그대로라 코드 줄을 긋지 않는다
                    if (worker.Has(WorkerArt.Drop))
                    {
                        look.Art = WorkerArt.Drop;
                        look.Cel = (hauling ? 2 : 0) + (eff >= 2 ? 1 : 0);
                    }
                    else bay.DrawRopeHeld(front);
                }
                else if (relT > 0)
                {
                    float bx = StandX - 6, by = DropBay2D.FloorY - 19;
                    look = new WorkerLook
                    {
                        Pose = WorkerPose.Flinch, Eff = 0, Lean = 0,
                        Back = new Vector2Int(Mathf.RoundToInt(bx - 2), Mathf.RoundToInt(by - 5)), Front = new Vector2Int(Mathf.RoundToInt(bx + 16), Mathf.RoundToInt(by - 6)),
                        Art = WorkerArt.Emote, Cel = WorkerEmote.RopeLet,       // 줄 놓기 움츠림 (디자이너 표정 칸, T-058)
                    };
                }
                else if (phase == Phase.Bounce && next == Phase.Rise) look.Sweat = true;
            }
            worker.Draw(look, motion, realDt);
        }
    }
}
