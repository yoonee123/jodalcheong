using System;
using UnityEngine;

namespace Jodal.PressLab
{
    // 실험실 시험 셋(압착 PressTest · 낙하 DropTest · 내열 HeatTest)의 공통 틀 (T-016·T-017·T-044).
    // 걷는 방(Room/LabRoom)은 이 틀로만 시험을 다룬다: 시작(BeginTest) → 손동작(시험마다 다르다) →
    // 판정(Judged: 합격인가와 시험 도장 아래 글) 또는 시도를 다 써서 시험 실패(GaveUp — 그 시험은 무효, GameDesign 3.3) → 치우기(Clear).
    // 시험마다 다른 것은 손동작·그림·제어반 칸이고, 같은 것은 시간 연출(히트스톱·슬로모션)·직원 기분·상태 한 줄·시도 수다.
    // 판정은 손동작이 아니라 업체 물품의 실제 성능(actual)과 합격기준으로만 한다 — 손동작은 시험이 제대로 됐는지만 바꾼다.
    public abstract class LabTest : MonoBehaviour
    {
        public const int Tries = 3;     // 한 시험에 시도 (압착 과부하·벗어남 · 내열 가스 다 씀 · 낙하 띠 밖, GameDesign 3.3 ⚠ 초기값)

        [SerializeField] protected Worker2D worker;
        [SerializeField] protected PixelCamera cam;
        [SerializeField] protected bool reduceMotion;

        float hitstop, slowT = -1, slowScale = 1, slowHold, slowRamp = 1;
        float judgeT = -1;
        bool judgePass;
        string judgeCap;
        protected float flinchT, cheerT;
        float flinchSeen;

        public WorkerPose? Mood { get; set; }       // 판정 뒤 직원 반응. null 이면 시험 상황대로 움직인다
        public bool ReduceMotion => reduceMotion;
        public WorkerPose Pose => worker.Pose;
        public bool Flinching => flinchT > 0;
        public string Status { get; protected set; } = "";  // 제어반 상태 한 줄
        public int Used { get; protected set; }             // 이 시험에서 실패한 시도 수 (낙하는 띠 밖에서 뗀 수 — 11/06 T-053)
        // 그만둔 시험을 다시 시작할 때 앞서 쓴 시도를 잇는다 (BeginTest 뒤에 — 브레인 덧붙임 6, T-066)
        public void ResumeUsed(int used) => Used = Mathf.Clamp(used, 0, Tries - 1);

        public event Action<bool, string> Judged;   // 판정이 났다: 합격인가, 시험 도장 아래 글
        public event Action<string> GaveUp;         // 시도를 다 써서 시험 실패: 직원 말풍선 글

        public void Cheer(float seconds) => cheerT = Mathf.Max(cheerT, seconds);

        public void StopCheer() => cheerT = 0;

        // 움찔을 여기서 끝낸다 (미달 도장 순간의 놀람이 움찔 뒤끝을 대신한다 — LabRoom.Mood, 11/17 브레인 결정)
        public void EndFlinch() => flinchT = 0;

        // ---------- 걷는 방이 쓰는 것 ----------

        public abstract int Lab { get; }
        public abstract string Title { get; }       // 제어반 머리 ("압착 시험")
        public abstract RectInt Equip { get; }      // 장비 상자 (방 도트): 누르면 시험하러 간다
        public abstract float StandX { get; }       // 시험할 때 직원이 서는 자리 (방 도트, 발 가운데)
        public virtual Vector2Int ArtOffset => Vector2Int.zero;     // 그림 좌표 + ArtOffset = 방 도트 (직원도 그림 좌표로 그린다)
        public abstract bool CanQuit { get; }       // 결과 전에만 그만둘 수 있다
        public virtual bool StillGoing => false;    // 판정 뒤에도 장비 앞에서 계속 해 볼 수 있다 (압착: 합격 뒤 부숴 보기)
        public bool AtEquip { get; set; } = true;   // 직원이 장비 앞에 있다. 판정 뒤 걸어가면 false — 장비에서 손을 뗀다
        // 요청서마다 정한 시료 모습 번호 (압착 보도블록 여섯 색 — 아트 적용 2차 2부, 11/12 사용자 결정 "요청서마다 무작위, 같은 요청서는 다시 시험해도 같은 색").
        // 걷는 방(LabRoom)이 요청서를 맡을 때 한 번 정하고 시험을 시작하기 전에 넣는다. 그림만 바꾸고 판정과는 상관없다
        public int Variant { get; set; }

        // actual: 업체 물품의 실제 성능 (그 품목 단위 — 압착 kN · 낙하 cm · 내열 초)
        public abstract void BeginTest(SampleSpec spec, float actual);
        // 업체를 고른 순간 그 시료를 시험대에 올려 보여 준다 — 시험은 시작하지 않는다(시험 횟수 · 시작은 BeginTest). null 이면 내린다.
        // 시험 중 · 판정 뒤에는 아무것도 하지 않는다 (11/17 사용자 "업체 선정하면 바로 물품 보이게" — 브레인 덧붙임 4, T-063)
        public virtual void Preview(SampleSpec spec) { }
        public abstract void Clear();

        // 입력 (시험마다 쓰는 것만 받는다). 방 누르기는 방 도트, 돌리기는 시계 방향 라디안
        public virtual void RoomDown(Vector2 dot) { }
        public virtual void RoomDrag(Vector2 dot) { }
        public virtual void RoomUp() { }
        public virtual void Turn(float radians) { }
        public virtual void SetHeld(bool on) { }
        public virtual void SetAim(int dir) { }

        protected virtual void OnDisable() => Time.timeScale = 1;

        // ---------- 판정·실패 알리기 ----------

        protected void RaiseJudged(bool pass, string caption)
        {
            if (pass) Sfx.Play("judge.pass");     // 합격 (기준 도달) — 도장 소리는 도장이 찍힐 때 (LabRoomUI)
            Judged?.Invoke(pass, caption);
        }

        // 조각이 흩어지는 걸 잠깐 보여 준 뒤 판정할 때 (불합격 도장은 0.38초 뒤, 아티팩트)
        protected void JudgeLater(bool pass, string caption, float seconds)
        {
            judgePass = pass;
            judgeCap = caption;
            judgeT = seconds;
        }

        protected void RaiseGaveUp(string bubble)
        {
            Sfx.Play("judge.fail");               // 시험 실패 (시도를 다 씀)
            GaveUp?.Invoke(bubble);
        }

        protected void CancelJudge() => judgeT = -1;

        // ---------- 시간 연출: 히트스톱(아주 짧게 멈춤) → 슬로모션 → 원래 속도 ----------

        protected void Hitstop(float seconds)
        {
            if (!reduceMotion) hitstop = Mathf.Max(hitstop, seconds);
        }

        // scale 배로 hold 초 돌다가 ramp 초에 걸쳐 원래 속도로 (아티팩트 파괴: 0.2 · 0.45 · 0.7)
        protected void Slow(float scale, float hold, float ramp)
        {
            slowT = 0;
            slowScale = scale;
            slowHold = hold;
            slowRamp = ramp;
        }

        protected void ResetTime()
        {
            hitstop = 0;
            slowT = -1;
            Time.timeScale = 1;
        }

        // 매 프레임 처음에 부른다. realDt 는 실제 시간(손이 하는 일), 돌려주는 값은 연출 시간
        protected float TickTime(float realDt)
        {
            // 직원 움찔 소리: 지난 프레임 뒤에 움찔이 새로 걸렸다 (파괴 · 낙하 충돌 · 가스 끊김 · 탐 — 시험마다 flinchT 를 걸면 여기서 한 번)
            if (flinchT > flinchSeen + 0.001f) Sfx.Play("worker.startle");
            if (hitstop > 0) { hitstop -= realDt; Time.timeScale = 0; }
            else if (slowT < 0) Time.timeScale = 1;
            else
            {
                slowT += realDt;
                var s = slowT < slowHold ? slowScale : Mathf.Min(1, slowScale + (slowT - slowHold) / slowRamp * (1 - slowScale));
                if (reduceMotion) s = Mathf.Max(s, 0.6f);
                if (s >= 1) { s = 1; slowT = -1; }
                Time.timeScale = s;
            }
            flinchT = Mathf.Max(0, flinchT - realDt);
            flinchSeen = flinchT;
            cheerT = Mathf.Max(0, cheerT - realDt);
            if (judgeT >= 0)
            {
                judgeT -= realDt;
                if (judgeT < 0) RaiseJudged(judgePass, judgeCap);
            }
            return realDt * Time.timeScale;
        }

        // 결과 뒤 기분이 정해져 있으면 그 자세, 아니면 null (시험마다 자기 연기로)
        protected WorkerPose? MoodPose() => flinchT > 0 ? WorkerPose.Flinch : Mood;

        protected WorkerMark Mark(bool alarm) => alarm ? WorkerMark.Alarm : cheerT > 0 ? WorkerMark.Note : WorkerMark.None;
    }
}
