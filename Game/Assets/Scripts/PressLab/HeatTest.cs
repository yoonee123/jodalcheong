using UnityEngine;

namespace Jodal.PressLab
{
    // T03 내열 시험 (T-017, 시안 Prototypes/screens/R03-R04_labs.html 아티팩트 6판 — 10/30 사용자 "내열실은 픽스"). 움직이는 구역 따라가기:
    // 시도마다 불씨만 켠 채 시작하고 구역은 처음 자리에 멈춰 있다. 조준(불꽃 끝이 닿을 곳)을 ▲▼ 로 올려 흰 구역 상자 안(±5°)에 들이면 그때 불이 붙고
    // 가스 시간이 줄기 시작하며 구역이 움직인다 (11/06 사용자 3층 "흰색 네모안에 어느정도 도착한거같으면 그때부터 불 나오게 해. 그 때부터 시간 세는거야" → 브레인 결정.
    // 전에는 시험을 시작하면 바로 타서 올리는 동안 가스가 샜다). 그 뒤 옷 위를 위아래로 오가는 표시 구역을 제어반 ▲▼ 로 따라간다(불꽃 버튼 없음 — 손가락 하나).
    // 구역 안이면 가열 시간이 차고, 벗어나면 초당 0.4초씩 식는다. 불이 붙은 뒤 가스 7초(Gas) 안에 5초를 채우면 끝, 못 채우면 그 시도는 실패 — 한 시험에 3번 (GameDesign 3.3).
    // 맞음은 구역 가운데 ±3° (11/06 사용자 "추천대로", T-053 ⚠ — 전 ±4.5° · 가스 12초. 구역 그림 12×10 · 움직임은 그대로)
    // 가스가 떨어지면 (11/06 사용자 3층 "텍스트 UI 이외에 효과가 있어야" → 브레인 결정): 불꽃이 "피식" 꺼지며 연기, 1.6초 동안 토치가 안 타고 구역 · 가열 시간이 멈춘다,
    // 가스통 · 제어반 가스 숫자가 빨갛게 깜빡이고 직원이 움찔한다. 그동안 분사구(조준)가 맨 아래로 천천히 내려가고(사용자 "가스 떨어지면 맨 아래로 분사구 내리고"),
    // 그 뒤 가스 · 가열 시간을 채워 불씨부터 다시 — 다시 구역 상자에 들이면 불이 붙는다 (마지막 시도면 시험 실패)
    // 판정은 업체 방화복의 실제 성능(버티는 가열 시간 초)으로: 기준(5초) 이상이면 그을음만 남고 합격, 미만이면 가열 시간이 실제 성능에 닿는 순간 탄다 (브레인 ⚠ 초기안).
    // 겨눈 자리(조준 표시·불꽃 끝)는 ▲▼ 에 바로 따라오고, 직원 팔·토치는 16/초로 뒤따른다. 모든 값은 시안 맨 위 주석 HEAT 그대로 (초기값).
    public sealed class HeatTest : LabTest
    {
        const float ZoneHalf = 3f, ZoneMin = -40, ZoneMax = -14, ZoneSpeed = 18, ZoneAccel = 40, ZoneStart = -27;
        const float HoldMin = 0.5f, HoldMax = 1.2f;
        const float Gas = 7, Cool = 0.4f;     // 가스 (초) — 11/06 사용자 확정값 "시간 줄여버려" (전 9초, 그 전 12초)
        const float Reach = 20, FlameLen = 31;
        const float AimMin = -70, AimMax = 40, StartAng = 10, RestAng = 24, AimSlow = 12, AimFast = 45, AimRamp = 0.5f, Follow = 16;
        const float HoleR = 6, HoleTime = 0.5f;
        const float OutTime = 1.6f;             // 가스가 떨어진 뒤 쉬는 시간 — 불꽃 꺼짐 · 구역 · 가열 시간 멈춤 · 상태 글 (전부터 1.6초)
        const int OutBlinks = 3;                // 그동안 가스통 · 제어반 가스 숫자가 빨갛게 깜빡이는 횟수 (⚠ 11/06 초기값)
        const float SmokeTime = 0.8f;           // 꺼진 노즐에서 연기가 피어오르는 시간 (⚠ 11/06 초기값)
        const float LightHalf = 5f;             // 조준이 구역 가운데 이만큼 안이면 불이 붙는다 — 구역 상자 높이만큼, 맞음(±3°)보다 넓게 (⚠ 11/06 초기값)
        static readonly RectInt RoomEquip = new RectInt(146, 52, 103, 82);     // 가스통 걸이 ~ 시험 상자 오른쪽 끝 · 후드 (디자이너 그림 배경 196~298 — 아트 2차)
        const float Stand = 172;

        enum Phase { Idle, Loading, Ready, Done }

        [SerializeField] HeatBay2D bay;

        SampleSpec spec;
        float actual, need = 5;
        Phase phase;
        float pop, aimAng = StartAng, aimHoldT, ang = RestAng * Mathf.Deg2Rad, time, gasLeft = Gas, outT;
        float zoneAng = ZoneStart, zoneVel, zoneTarget = ZoneStart, zoneHold = 0.8f;
        float holeR, burnT = -1, emberT, flameT;
        Vector2Int hole;
        Vector2? tip;
        bool inZone, lit, ended, burning;     // burning: 이 시도에 불이 붙었다 (구역 상자에 들어 점화 — 가스가 떨어지면 다시 꺼진다)
        float lowerFrom;                      // 가스가 떨어진 순간의 조준 각도 (맨 아래로 내려가는 출발점)
        int aim;

        // 제어반이 읽는 것
        public float Time01 => Mathf.Clamp01(time / need);
        public float HeatTime => time;
        public float Need => need;
        public float GasLeft => gasLeft;
        public bool CanAim => !ended && phase == Phase.Ready && outT <= 0;     // 가스가 떨어져 쉬는 동안은 ▲▼ 도 쉰다
        public bool GasOut => outT > 0;                                         // 가스가 떨어져 쉬는 중
        public bool Burning => burning && outT <= 0 && !ended;                  // 불이 붙어 타는 중 (점화 전 · 쉬는 동안은 아님)
        // 가스 경고 깜빡임 (쉬는 동안 OutBlinks 번 켜졌다 꺼진다): 가스통 · 제어반 가스 숫자가 빨갛다
        public bool GasAlarm => outT > 0 && Mathf.Repeat(OutTime - outT, OutTime / OutBlinks) < OutTime / OutBlinks * 0.5f;
        public bool InZone => inZone;
        public int AimDir => aim;
        public float AimAngle => aimAng;    // 겨눈 각도 (도, 위가 −)
        public float ZoneAngle => zoneAng;  // 구역 가운데 각도

        public override int Lab => Labs.Heat;
        public override string Title => "내열 시험";
        public override RectInt Equip => RoomEquip;
        public override float StandX => Stand;
        public override bool CanQuit => spec != null && !ended && phase != Phase.Done;

        void Awake()
        {
            bay.Build();
            worker.Build(bay.Material, HeatBay2D.FloorY);
            cam.ReduceMotion = reduceMotion;
        }

        // −1 위로 · +1 아래로 · 0 멈춤 (제어반 ▲▼ 를 누르고 있는 동안)
        public override void SetAim(int dir) => aim = dir;

        public override void BeginTest(SampleSpec s, float actualSeconds)
        {
            ResetState();
            spec = s;
            need = s.R;
            actual = actualSeconds;
            phase = Phase.Loading;
            Status = "시료를 거는 중";
            if (preview != null) pop = 1;      // 업체를 고를 때 이미 걸어 둔 방화복 — 다시 튀어나오지 않게 (T-063)
            preview = null;
        }

        // 업체를 고른 순간 방화복을 걸어 보여 준다 (T-063). 시험 중 · 판정 뒤는 지금 그대로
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
            pop = 0; aimAng = StartAng; aimHoldT = 0; ang = RestAng * Mathf.Deg2Rad; time = 0; gasLeft = Gas; outT = 0;
            ResetZone();
            holeR = 0; burnT = -1; emberT = 0; flameT = 0;
            tip = null; inZone = lit = ended = false;
            aim = 0;
            Used = 0;
            Mood = null;
            flinchT = 0;
            CancelJudge();
            ResetTime();
            bay.ClearSoot();
            bay.Fx.Clear();
        }

        // 시도를 새로 시작할 때: 구역은 처음 자리, 가스 · 가열 시간을 채우고 불씨만 (점화 전)
        void ResetZone()
        {
            zoneAng = zoneTarget = ZoneStart;
            zoneVel = 0;
            zoneHold = 0.8f;
            gasLeft = Gas;
            time = 0;
            burning = false;
        }

        // 직원 앞어깨 (시험 자리에서 고정)
        static Vector2 Shoulder => new Vector2(Stand - 6 + 10, HeatBay2D.FloorY - 19 + 2);

        // 겨눈 각도(도, 위가 −)에서 불꽃 끝: 어깨에서 손·토치(20) + 불꽃(31). 불꽃 끝은 방화복 높이의 호를 그린다
        static Vector2 TipAt(float deg, out float rad)
        {
            rad = Mathf.Clamp(deg, AimMin, AimMax) * Mathf.Deg2Rad;
            return Shoulder + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (Reach + FlameLen);
        }

        // 구역은 목표 각도를 0.5~1.2초마다 새로 고르고, 그쪽으로 가속(40°/초²)해 최대 18°/초로 움직인다
        void MoveZone(float dt)
        {
            zoneHold -= dt;
            if (zoneHold <= 0) { zoneTarget = Random.Range(ZoneMin, ZoneMax); zoneHold = Random.Range(HoldMin, HoldMax); }
            var want = Mathf.Clamp((zoneTarget - zoneAng) * 2.5f, -ZoneSpeed, ZoneSpeed);
            zoneVel += Mathf.Clamp(want - zoneVel, -ZoneAccel * dt, ZoneAccel * dt);
            zoneAng = Mathf.Clamp(zoneAng + zoneVel * dt, ZoneMin, ZoneMax);
        }

        const string ReadyText = "불꽃이 구역을 따라가게 ▲▼로 겨누세요";
        const string LightText = "▲▼로 불꽃 끝을 흰 네모에 맞추면 불이 붙어요";     // 점화 전 (11/06 문구 초기안 ⚠)

        // ---------- 매 프레임 ----------

        void Update()
        {
            if (PauseState.On) return;      // 일시정지 (P05): 가열 시간·가스 시간·불꽃이 멈춘다
            var realDt = Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 1f / 20f);
            var dt = TickTime(realDt);
            if (spec != null) UpdateHeat(dt, realDt);
            if (Burning) Sfx.Loop("heat.torch", inZone ? 1 : SoundTable.TorchOut);     // 불이 붙어 타는 동안 분사음 (구역 안이면 조금 크게)
            bay.Fx.Update(dt, realDt);
            Render();
        }

        void UpdateHeat(float dt, float realDt)
        {
            var motion = reduceMotion ? 0.25f : 1;
            if (phase == Phase.Loading)
            {
                pop = Mathf.Min(1, pop + realDt / 0.32f);
                if (pop >= 1) { phase = Phase.Ready; ResetZone(); Status = LightText; }
            }
            // ▲▼: 누르고 있는 동안 겨눈 각도가 움직인다. 처음엔 느리게(12°/초) 0.5초에 걸쳐 빨라진다(45°/초) — 짧게 눌러 맞추고, 길게 눌러 따라잡는다
            if (aim != 0 && CanAim)
            {
                aimHoldT += realDt;
                var sp = AimSlow + (AimFast - AimSlow) * Mathf.Min(1, aimHoldT / AimRamp);
                aimAng = Mathf.Clamp(aimAng + aim * sp * realDt, AimMin, AimMax);
            }
            else aimHoldT = 0;
            // 점화: 불씨만 켠 채 조준이 구역 상자 안(±LightHalf)에 들면 불이 붙는다. 그 전에는 구역 · 가스 · 가열 시간이 모두 멈춰 있다
            if (phase == Phase.Ready && !ended && outT <= 0 && !burning && Mathf.Abs(aimAng - zoneAng) <= LightHalf) Light();
            // 불이 붙은 뒤에는 계속 탄다 (불꽃 버튼 없음). 가스가 떨어져 쉬는 동안은 꺼진다
            var firing = phase == Phase.Ready && !ended && outT <= 0 && burning;
            lit = firing;
            var t = TipAt(aimAng, out var a);
            var goal = phase == Phase.Done ? RestAng * Mathf.Deg2Rad : a;
            tip = null;
            inZone = false;
            if (firing && dt > 0)
            {
                MoveZone(dt);
                tip = t;
                inZone = Mathf.Abs(aimAng - zoneAng) <= ZoneHalf;
                if (bay.OnJacket(t.x, t.y))
                {
                    bay.AddSoot(t.x, t.y, dt * (inZone ? 1 : 0.5f));
                    if (Random.value < dt * 40 * motion) bay.Fx.Chips(t.x, t.y, 1, new[] { PixelLayer.Hex(0xffd36b), PixelLayer.Hex(0xfff1b8) }, 20, 60);
                }
                // 구역 안이면 가열 시간이 차고, 밖이면 조금씩 식는다
                time = inZone ? Mathf.Min(need, time + dt) : Mathf.Max(0, time - Cool * dt);
                gasLeft = Mathf.Max(0, gasLeft - dt);
                if (inZone && actual < need && time >= actual) Ignite();
                else if (time >= need) Pass();
                else if (gasLeft <= 0)
                {
                    // 가스가 떨어졌다: 그 시도는 실패. 불꽃이 꺼지고 쉬었다가(OutTime) 시도가 남으면 가스를 채워 다시
                    Used++;
                    cam.ShakeAtLeast(0.2f);
                    FlameOut(ang);
                    if (Used >= Tries) GiveUp();
                }
            }
            if (outT > 0)
            {
                // 쉬는 동안: 꺼진 노즐에서 연기가 조금 더 피어오르고 분사구(조준)가 맨 아래로 천천히 내려간다.
                // 끝나면 가스 · 가열 시간을 채우고 불씨부터 (구역은 처음 자리)
                if (OutTime - outT < SmokeTime && Random.value < realDt * 16 * motion) Smoke(ang, 1);
                outT = Mathf.Max(0, outT - realDt);
                if (!ended) aimAng = Mathf.Lerp(lowerFrom, AimMax, Mathf.SmoothStep(0, 1, 1 - outT / OutTime));
                if (outT <= 0 && !ended) ResetZone();
            }
            if (phase == Phase.Ready && !ended)
                Status = outT > 0 ? $"가스가 떨어졌어요. 가스를 채우고 다시 해요 (시도 {Used}/{Tries})"
                    : !burning ? LightText
                    : inZone ? "구역을 따라가는 중 · 가열 중이에요" : time > 0 ? "구역을 놓쳤어요 · 식고 있어요" : ReadyText;
            ang += (goal - ang) * Mathf.Min(1, realDt * Follow);
            if (burnT >= 0)
            {
                burnT += dt;
                holeR = HoleR * Mathf.Min(1, burnT / HoleTime);
                if (burnT < 1.0f && Random.value < dt * 14)
                    bay.Fx.AddDrip(hole.x + Random.Range(-Mathf.FloorToInt(holeR), Mathf.FloorToInt(holeR) + 1), hole.y + holeR, Random.Range(0f, 20f));
                if (burnT < 2.5f && Random.value < dt * 22 * motion)
                    bay.Fx.AddPart(hole.x + Random.Range(-3f, 3f), hole.y - 2, Random.Range(-6f, 6f), Random.Range(-22f, -10f), Random.Range(1.0f, 1.8f), PixelLayer.Hex(0x5d6872), 1, 3, -4, 0.8f, 0.55f);
            }
            emberT = Mathf.Max(0, emberT - dt);
            flameT = Mathf.Max(0, flameT - dt);
        }

        // 불이 붙는 순간: 노즐에서 불티 몇 개가 튀고 그때부터 가스 시간을 센다
        void Light()
        {
            burning = true;
            Sfx.Play("heat.ignite");
            var n = Nozzle(ang);
            bay.Fx.Chips(n.x, n.y, 4, new[] { PixelLayer.Hex(0xffd36b), PixelLayer.Hex(0xffb54a), PixelLayer.Hex(0xfff1b8) }, 20, 60);
        }

        // 가스가 떨어진 순간 (11/06 브레인 결정 — 사용자 3층): 불꽃이 "피식" 꺼지며 노즐에서 연기와 불티 몇 개, 직원 움찔, 쉬는 시간 시작
        void FlameOut(float rad)
        {
            lit = false;
            burning = false;
            lowerFrom = aimAng;
            tip = null;
            inZone = false;
            outT = OutTime;
            flinchT = 0.7f;
            Sfx.Play("heat.out");
            Smoke(rad, 10);
            var n = Nozzle(rad);
            bay.Fx.Chips(n.x, n.y, 3, new[] { PixelLayer.Hex(0xffb54a), PixelLayer.Hex(0xf08a50) }, 20, 50);
        }

        // 꺼진 노즐의 연기: 밝은 회색 점이 천천히 위로 피어오르며 커지고 흐려진다 (LabFx2D 입자 — 코드 도트). 토치(회색)와 섞이지 않게 밝은 색 · 2~3 도트
        void Smoke(float rad, int count)
        {
            var n = Nozzle(rad);
            for (var i = 0; i < count; i++)
                bay.Fx.AddPart(n.x + Random.Range(-2f, 2f), n.y + Random.Range(-2f, 1f), Random.Range(-9f, 9f), Random.Range(-26f, -12f),
                    Random.Range(0.8f, 1.4f), Random.value < 0.5f ? PixelLayer.Hex(0xc9d1d9) : PixelLayer.Hex(0xedf1f3), Random.Range(2, 4), 3, -6, 1.2f, 0.85f);
        }

        // 겨눈 각도(라디안)일 때 노즐 끝 (방 도트): 어깨에서 손 7 + 토치 13 — DrawWorker 와 같은 셈 (팔이 뒤따르는 중이면 조금 다르다).
        // 디자이너 자세면 그 칸의 토치 끝 바로 앞
        Vector2 Nozzle(float rad)
        {
            var u = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            return worker.Has(WorkerArt.Heat) ? ArtAt(ArtTip[ArtCel(rad)]) + u : Shoulder + u * Reach;
        }

        // 디자이너 장비 자세 (T-058): 내열 겨눔 3칸 — 위 −40° · 가운데 −27° · 아래 −14°, 표정은 한쪽 눈 조준 (11/17 사용자). 토치는 칸에 그려져 있고
        // 불꽃 · 호스는 코드가 그린다 (디자이너 "내열의 불꽃 · 호스는 게임 코드가 그려요"). 칸 좌표의 토치 끝 · 호스 끝은 통합이 디자이너 칸에서 읽었다.
        // 팔이 뒤따르는 각도(ang)가 경계를 넘으면 칸을 바꾼다 — ⚠ 경계는 이웃 두 칸 각도의 가운데 (통합이 정한 초기값)
        static readonly float[] ArtAimEdge = { -33.5f, -20.5f };
        static readonly Vector2Int[] ArtTip = { new Vector2Int(42, 22), new Vector2Int(44, 26), new Vector2Int(45, 30) };
        static readonly Vector2Int[] ArtHoseEnd = { new Vector2Int(32, 35), new Vector2Int(31, 36), new Vector2Int(30, 37) };

        static int ArtCel(float rad)
        {
            var d = rad * Mathf.Rad2Deg;
            return d < ArtAimEdge[0] ? 0 : d < ArtAimEdge[1] ? 1 : 2;
        }

        // 직원 칸 좌표 → 방 도트 (시험 자리에 선 직원 — Worker2D 칸의 왼쪽 위가 (Stand − 24, 바닥 − 48))
        static Vector2 ArtAt(Vector2Int p) => new Vector2(Stand - WorkerSprite.FootX + p.x, HeatBay2D.FloorY - WorkerSprite.Size + p.y);

        void Pass()
        {
            phase = Phase.Done;
            lit = false;
            ended = true;
            time = need;
            Status = "기준 시간을 버텨서 합격이에요. 그을음만 남았어요";
            RaiseJudged(true, $"{need:F1}초 가열 · 그을음만 남았어요");
        }

        // 기준 미달: 가열 시간이 실제 성능에 닿는 순간 불꽃 자리에서 탄다
        void Ignite()
        {
            var at = tip ?? TipAt(aimAng, out _);
            phase = Phase.Done;
            lit = false;
            ended = true;
            hole = new Vector2Int(Mathf.FloorToInt(Mathf.Clamp(at.x, 211, 230) + 0.5f), Mathf.FloorToInt(Mathf.Clamp(at.y, 87, 104) + 0.5f));
            burnT = 0; emberT = 1.5f; flameT = 1.2f;
            Sfx.Play("heat.burn");
            cam.AddShake(0.6f);
            bay.Fx.Flash(reduceMotion ? 0.12f : 0.3f);
            flinchT = 0.7f;
            bay.Fx.Chips(hole.x, hole.y, 14, new[] { PixelLayer.Hex(0xffd36b), PixelLayer.Hex(0xffb54a), PixelLayer.Hex(0xfff1b8) }, 40, 110);
            var t = time.ToString("F1");
            Status = $"{t}초 만에 타서 구멍이 났어요. 기준 미달이라 불합격이에요";
            JudgeLater(false, $"{t}초 · 타서 구멍이 났어요", 0.38f);
        }

        void GiveUp()
        {
            phase = Phase.Done;
            lit = false;
            ended = true;
            Status = $"{Tries}번 모두 가스가 떨어질 때까지 다 못 데웠어요. 시험 실패예요";
            RaiseGaveUp("시험 실패 — 구역을 따라가지 못했어요. 횟수는 돌아오지 않아요");
        }

        // ---------- 그리기 ----------

        void Render()
        {
            var motion = reduceMotion ? 0.25f : 1;
            bay.BeginFrame();
            var testing = spec != null;
            var holding = testing && AtEquip && !Mood.HasValue && phase != Phase.Idle;
            bay.DrawJacket(testing ? pop : preview != null ? 1 : 0);
            if (testing && pop >= 1) bay.DrawSoot(hole, holeR, emberT > 0, flameT, motion);
            if (testing && phase == Phase.Ready && !ended)
            {
                bay.DrawZone(TipAt(zoneAng, out _), inZone);
                bay.DrawAim(TipAt(aimAng, out _));
            }
            bay.DrawGasTank(!holding, GasAlarm);
            bay.DrawMonitor(MonitorLevel());
            var nozzle = DrawWorker(holding);
            if (nozzle.HasValue)
            {
                var u = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                if (lit && tip.HasValue) bay.DrawFlame(nozzle.Value, tip.Value, motion);
                else if (phase != Phase.Done && outT <= 0) bay.DrawPilot(nozzle.Value, u, UnityEngine.Time.unscaledTime);     // 가스가 떨어져 쉬는 동안은 불씨도 없다
            }
            bay.EndFrame();
        }

        // 열화상 화면 칸 (사용자 11/10 5번 "열화상 화면 그대로"): 불이 붙어 타는 동안 불꽃 끝이 방화복에 닿으면 그 높이를 칸으로 — 구역이 오가는 높이
        // (ZoneMin ~ ZoneMax 의 불꽃 끝)를 5칸(1 위 ~ 5 아래)으로 나누고 그 밖은 끝 칸. 불이 없거나(점화 전 · 가스 끊김 · 시험 밖) 옷에 닿지 않으면 꺼짐(0). 나누는 경계 ⚠ 초기값
        int MonitorLevel()
        {
            if (!lit || !tip.HasValue || !bay.OnJacket(tip.Value.x, tip.Value.y)) return 0;
            float top = TipAt(ZoneMin, out _).y, bottom = TipAt(ZoneMax, out _).y;
            return 1 + Mathf.Clamp(Mathf.FloorToInt((tip.Value.y - top) / (bottom - top) * 5), 0, 4);
        }

        // 직원 (시안 heatWorker): 토치를 들고 겨눈 자리로 팔을 든다. 구역 안이면 힘주기 2, 가열 시간 80% 부터 3, 60% 부터 땀. 타면 움찔("!").
        // 결과 뒤 기분이 정해져 있으면 토치를 내려놓고 그 자세. 노즐 자리(방 도트)를 돌려준다
        Vector2? DrawWorker(bool holding)
        {
            var motion = reduceMotion ? 0.25f : 1;
            var realDt = Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 1f / 20f);
            if (!holding)
            {
                worker.Draw(new WorkerLook { Pose = MoodPose() ?? WorkerPose.Idle, Eff = -1, Mark = Mark(flinchT > 0) }, motion, realDt);
                return null;
            }
            var eff = lit ? (inZone ? (time / need > 0.8f ? 3 : 2) : 1) : 0;
            if (worker.Has(WorkerArt.Heat))
            {
                var k = ArtCel(ang);
                var end = ArtAt(ArtHoseEnd[k]);
                bay.DrawHose(bay.HoseStart.x, bay.HoseStart.y, end.x, end.y, 20);     // 호스는 직원 뒤로 지나 칸 안 호스 끝에 닿는다
                worker.Draw(new WorkerLook
                {
                    Pose = flinchT > 0 ? WorkerPose.Flinch : eff == 3 ? WorkerPose.Push3 : eff == 2 ? WorkerPose.Push2 : eff == 1 ? WorkerPose.Push1 : WorkerPose.Hold,
                    Eff = eff, Sweat = time / need > 0.6f, Mark = Mark(flinchT > 0), Art = WorkerArt.Heat, Cel = k,
                }, motion, realDt);
                return Nozzle(ang);
            }
            var sh = Shoulder;
            float ux = Mathf.Cos(ang), uy = Mathf.Sin(ang);
            var hx = Mathf.RoundToInt(sh.x + ux * 7);
            var hy = Mathf.RoundToInt(sh.y + uy * 7);
            bay.DrawHose(bay.HoseStart.x, bay.HoseStart.y, hx - ux * 3, hy - uy * 3, 20);
            var front = new Vector2Int(hx, hy);
            var back = new Vector2Int(Mathf.RoundToInt(hx - ux * 3 - 1), Mathf.RoundToInt(hy - uy * 3 + 2));
            var a = ang;
            worker.Draw(new WorkerLook
            {
                Pose = flinchT > 0 ? WorkerPose.Flinch : eff == 3 ? WorkerPose.Push3 : eff == 2 ? WorkerPose.Push2 : eff == 1 ? WorkerPose.Push1 : WorkerPose.Hold,
                Eff = eff, Lean = 0, Front = front, Back = back, Sweat = time / need > 0.6f, Mark = Mark(flinchT > 0),
                Mid = (g, h1, h2) => HeatBay2D.DrawTorch(g, h2, a),
            }, motion, realDt);
            return new Vector2(hx + ux * 13, hy + uy * 13);
        }
    }
}
