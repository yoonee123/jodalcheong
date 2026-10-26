using System;
using UnityEngine;

namespace Jodal.PressLab
{
    // 압착 시험 한 번: 시료 올리기 → 누르고 있으면 램이 내려와 가압 → 기준 도달(합격) → 파괴 하중에서 조각난다.
    // 입력(누르기)에 대한 반응은 이 프레임에 바로 일어나고, 직원·레버는 그 뒤를 따라온다 (FR-13).
    // 기준 시제품: Prototypes/press-test-lab-2d.html
    public sealed class PressTest : MonoBehaviour
    {
        public enum State { Idle, Loading, Ready, Contact, Broken }

        [SerializeField] PressBay2D bay;
        [SerializeField] Worker2D worker;
        [SerializeField] PixelCamera cam;
        [SerializeField] bool reduceMotion;

        SampleSpec spec;
        float breaking;
        float ramTop = PressBay2D.RamRest, ramVel, afterSlam, leverP, hitstop, slowT = -1, flinchT, cheerT;
        bool slammed, firstContact, held;

        public State Current { get; private set; }
        public float Load { get; private set; }
        public bool Passed { get; private set; }
        public bool Holding { get; private set; }
        public SampleSpec Spec => spec;
        public WorkerPose? Mood { get; set; }       // 판정 뒤 직원 반응. null 이면 시험 상황대로 움직인다
        public bool ReduceMotion => reduceMotion;
        public int FragmentCount => bay.FragmentCount;
        public WorkerPose Pose => worker.Pose;
        public float Gauge => spec != null && bay.HasSample ? Mathf.Clamp01(Load / (1.5f * spec.R)) : 0;
        public bool CanFinish => Current == State.Broken || (Passed && (Current == State.Ready || Current == State.Contact));

        public event Action SampleReady, FirstContact, Passing, Broke;

        void Awake()
        {
            bay.Build();
            worker.Build(bay.Material);
            cam.ReduceMotion = reduceMotion;
        }

        void OnDisable() => Time.timeScale = 1;

        public void Begin(SampleSpec s, float breakingLoad)
        {
            spec = s;
            breaking = breakingLoad;
            Load = 0; Passed = false; Mood = null;
            Current = State.Loading;
        }

        public void Clear()
        {
            bay.RemoveSample();
            bay.ClearDebris();
            spec = null;
            Load = 0; Passed = false;
            Current = State.Idle;
        }

        public void SetHeld(bool on) => held = on;

        public void Cheer(float seconds) => cheerT = Mathf.Max(cheerT, seconds);

        public void StopCheer() => cheerT = 0;

        void RefreshHolding() =>
            Holding = held && spec != null && bay.HasSample && (Current == State.Ready || Current == State.Contact);

        void Update()
        {
            var realDt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            UpdateTimeScale(realDt);
            var dt = realDt * Time.timeScale;

            RefreshHolding();
            UpdatePress(dt);
            RefreshHolding();

            var r = spec != null ? Load / breaking : 0;
            var jitter = Current == State.Contact && Holding && r > 0.8f && !reduceMotion ? (UnityEngine.Random.value < 0.5f ? -1 : 1) : 0;
            bay.AnimateSample(realDt, spec != null ? Mathf.Clamp01(Load / (1.5f * spec.R)) : 0, jitter);
            bay.UpdateFragments(dt);

            leverP += ((Holding ? 1 : 0) - leverP) * Mathf.Min(1, realDt * 14);
            flinchT = Mathf.Max(0, flinchT - realDt);
            cheerT = Mathf.Max(0, cheerT - realDt);
            if (Current == State.Contact && Holding && r > 0.8f) cam.ShakeAtLeast(0.18f);

            var crack = Current == State.Contact || Current == State.Ready ? Mathf.Clamp01((r - 0.5f) / 0.45f) : 0;
            bay.Render(ramTop, Gauge, leverP, crack);
            worker.Draw(PoseNow(), bay.Knob, Holding, cheerT > 0, reduceMotion ? 0.25f : 1, realDt);
        }

        // 파괴 순간: 아주 짧게 멈췄다가(히트스톱) 느리게(0.2배) 돌다가 원래 속도로 돌아온다
        void UpdateTimeScale(float realDt)
        {
            if (hitstop > 0) { hitstop -= realDt; Time.timeScale = 0; return; }
            if (slowT < 0) { Time.timeScale = 1; return; }
            slowT += realDt;
            var s = slowT < 0.45f ? 0.2f : Mathf.Min(1, 0.2f + (slowT - 0.45f) / 0.7f * 0.8f);
            if (reduceMotion) s = Mathf.Max(s, 0.6f);
            if (s >= 1) { s = 1; slowT = -1; }
            Time.timeScale = s;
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
                    if (!Passed && Load >= R && Load < breaking) { Passed = true; cheerT = 0.9f; Passing?.Invoke(); }
                    if (Load >= breaking) Break();
                    else if (Load <= 0 && !Holding) Current = State.Ready;
                    break;
                }

                case State.Broken:
                    // 파편이 옆으로 빠질 틈을 잠깐 준 뒤 램이 가압판까지 떨어지고, 다음 시험까지 내려가 있다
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
                            cam.AddShake(0.55f);
                            bay.KickPlatenPieces();
                        }
                    }
                    break;

                case State.Loading:
                    ramTop = Mathf.Max(PressBay2D.RamRest, ramTop - 140 * dt);
                    if (ramTop <= PressBay2D.RamRest + 0.5f)
                    {
                        bay.ClearDebris();
                        bay.SpawnSample(spec.Key);
                        Load = 0; Passed = false; slammed = false; firstContact = true;
                        Current = State.Ready;
                        SampleReady?.Invoke();
                    }
                    break;
            }
        }

        void Break()
        {
            Current = State.Broken;
            slammed = false; afterSlam = 0.14f; ramVel = 0;
            Load = breaking;
            bay.Shatter(reduceMotion);
            hitstop = reduceMotion ? 0 : 0.085f;
            slowT = 0;
            cam.AddShake(1.1f);
            flinchT = 0.7f;
            Broke?.Invoke();
        }
    }
}
