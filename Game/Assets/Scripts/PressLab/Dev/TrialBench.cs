#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Jodal.PressLab.Room;
using UnityEngine;

namespace Jodal.PressLab.Dev
{
    // 시험 손맛 벤치 (T-053 — 한 번 시험의 난이도): 세 시험을 사람 손을 흉내 낸 자동 손(보고 반응하기까지의 지연 · 판단 흔들림)으로
    // 여러 번 해 보고 한 시험(시도 3번)이 성공한 비율을 센다. 자동 플레이(AutoPilot)는 늘 정확히 해서 시험 실패를 세지 못한다.
    // 걷는 방 씬의 Play 중 Game 오브젝트에 붙이면 실험실 셋을 켜고 LabRoom 을 잠시 끈 채(방 흐름 없이) 세 시험을 동시에 돈다 —
    // 시험(LabTest)에 바로 BeginTest 하고 손을 넣는다. 물품은 늘 합격이라 판정(Judged)이면 성공, 시험 실패(GaveUp)면 실패.
    // 사람 손 모델(아래 값)은 실제 사람과 다르다 — 비율은 값끼리 견주는 데 쓰고, 느낌은 사용자가 3층에서 본다. 결과는 Log, 끝나면 done
    public sealed class TrialBench : MonoBehaviour
    {
        public int trials = 20;
        public bool press = true, drop = true, heat = true;     // 돌릴 시험 (끈 시험은 건너뛴다)
        public int seed = 20261106;
        // 낙하: 눈으로 본 높이가 문턱(θ)을 넘으면 떼기로 하고, 손이 그만큼 늦게 뗀다. 당기는 빠르기(25 cm/초)만큼은 미리 떼고(평균 보정), 팔 떨림은 못 읽는다
        public float seeDelay = 0.10f;          // 눈으로 보기까지 (초)
        public float handDelay = 0.12f, handJitter = 0.04f;     // 떼기로 한 뒤 손이 떼기까지 (초, 평균 · 흔들림)
        public float aimJitterCm = 2.5f;        // 문턱의 흔들림 (cm)
        // 압착: 목표 빠르기로 돌리되 빠르기가 천천히 흔들리고(σ · 상관 시간), 바늘을 보고(지연) 고친다. 가끔 손을 고쳐 잡느라 잠깐 멈춘다
        public float rateSigma = 0.2f, rateTau = 0.8f, rateSeeDelay = 0.3f, rateGain = 1.5f;
        public float regripEvery = 4f, regripMin = 0.15f, regripMax = 0.35f;
        // 내열: 구역과 조준을 보고(지연) ▲▼ 를 누르거나 뗀다. 구역이 움직이는 방향은 보고 그만큼 앞질러 겨눈다(본 빠르기 × 지연)
        public float heatSeeDelay = 0.25f, heatDeadband = 1.5f;
        public bool heatPredict = true;

        public string outFile;      // 정해 두면 끝날 때 Log 를 이 파일에 쓴다 (예 "Temp/Balance/bench.txt")
        public bool done;
        public readonly StringBuilder Log = new StringBuilder();
        public readonly int[] Passed = new int[3], Failed = new int[3], Tries = new int[3];

        RoomGame room;
        System.Random rng;
        int running;

        void Start()
        {
            room = GetComponent<RoomGame>();
            rng = new System.Random(seed);
            for (var i = 0; i < 3; i++)
            {
                if (!(i == Labs.Press ? press : i == Labs.Drop ? drop : heat)) continue;
                var lr = room.LabRoomOf(i);
                lr.gameObject.SetActive(true);
                lr.enabled = false;     // 방의 손동작 전달(LabRoom.Update)을 멈추고 이 벤치가 시험에 바로 손을 넣는다
                lr.Test.gameObject.SetActive(true);
                lr.Test.AtEquip = true;
                running++;
                StartCoroutine(Run(i, lr.Test));
            }
        }

        float Gauss(float mean, float sd)
        {
            var u1 = 1 - rng.NextDouble();
            var u2 = rng.NextDouble();
            return mean + sd * (float)(System.Math.Sqrt(-2 * System.Math.Log(u1)) * System.Math.Sin(2 * System.Math.PI * u2));
        }

        float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        IEnumerator Run(int lab, LabTest t)
        {
            var spec = lab == Labs.Press ? Rules.Concrete : lab == Labs.Drop ? Rules.Helmet : Rules.Jacket;
            var actual = lab == Labs.Press ? spec.R * 1.25f : lab == Labs.Drop ? 120f : 8f;
            int? outcome = null;
            var causes = new List<string>();
            t.Judged += (pass, cap) => outcome = 1;
            t.GaveUp += _ => outcome = 0;
            for (var n = 0; n < trials; n++)
            {
                outcome = null;
                causes.Clear();
                t.Clear();
                yield return null;
                t.BeginTest(spec, actual);
                var used = 0;
                var hand = lab == Labs.Press ? PressHand((PressTest)t, () => outcome != null) : lab == Labs.Drop ? DropHand((DropTest)t, () => outcome != null) : HeatHand((HeatTest)t, () => outcome != null);
                var guard = 0f;
                while (outcome == null && guard < 90)
                {
                    if (t.Used != used) { used = t.Used; causes.Add(t.Status); }
                    hand.MoveNext();
                    guard += Time.unscaledDeltaTime;
                    yield return null;
                }
                t.SetHeld(false);
                t.SetAim(0);
                var ok = outcome == 1;
                if (ok) Passed[lab]++; else Failed[lab]++;
                Tries[lab] += ok ? t.Used + 1 : t.Used;
                Log.Append($"[{Labs.Names[lab]} {n + 1}] {(ok ? "성공" : outcome == 0 ? "시험 실패" : "시간 넘김")} · 실패한 시도 {t.Used}{(causes.Count > 0 ? " · " + string.Join(" / ", causes) : "")}\n");
                var wait = 0f;
                while (wait < 0.6f) { wait += Time.unscaledDeltaTime; yield return null; }
            }
            t.Clear();
            Log.Append($"== {Labs.Names[lab]}: 성공 {Passed[lab]}/{trials}\n");
            if (--running > 0) yield break;
            done = true;
            if (string.IsNullOrEmpty(outFile)) yield break;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outFile));
            System.IO.File.WriteAllText(outFile, Log.ToString(), new UTF8Encoding(false));
        }

        // ---------- 낙하 ----------

        IEnumerator DropHand(DropTest d, System.Func<bool> over)
        {
            var seen = new Queue<(float t, int cm)>();
            float clock = 0, wait = Range(0.3f, 0.8f), theta = 0, letAt = -1;
            var pulling = false;
            while (!over())
            {
                clock += Time.unscaledDeltaTime;
                seen.Enqueue((clock, d.HeightCm));
                while (seen.Count > 1 && seen.Peek().t < clock - seeDelay) seen.Dequeue();
                if (!pulling)
                {
                    d.SetHeld(false);
                    if (d.CanPull && !d.Pulling)
                    {
                        wait -= Time.unscaledDeltaTime;
                        if (wait <= 0)
                        {
                            pulling = true;
                            letAt = -1;
                            theta = Gauss(DropTest.SpecCm - 25 * (seeDelay + handDelay), aimJitterCm);
                        }
                    }
                }
                else
                {
                    d.SetHeld(true);
                    if (letAt < 0 && seen.Peek().cm >= theta) letAt = clock + Mathf.Max(0.03f, Gauss(handDelay, handJitter));
                    if (letAt >= 0 && clock >= letAt)
                    {
                        d.SetHeld(false);
                        pulling = false;
                        wait = Range(0.4f, 0.9f);
                    }
                }
                yield return null;
            }
        }

        // ---------- 압착 ----------

        IEnumerator PressHand(PressTest p, System.Func<bool> over)
        {
            var seen = new Queue<(float t, float rate)>();
            float clock = 0, e = 0, c = 0, nextGrip = Range(regripEvery * 0.5f, regripEvery * 1.5f), gripUntil = -1;
            while (!over())
            {
                var dt = Time.unscaledDeltaTime;
                clock += dt;
                seen.Enqueue((clock, p.Rate));
                while (seen.Count > 1 && seen.Peek().t < clock - rateSeeDelay) seen.Dequeue();
                if (p.CanTurn)
                {
                    // 빠르기의 천천한 흔들림 (OU) + 본 바늘로 고치기
                    e += -e / rateTau * dt + rateSigma * Mathf.Sqrt(2 * dt / rateTau) * Gauss(0, 1);
                    c = Mathf.Clamp(c + rateGain * (PressTest.Target - seen.Peek().rate) / PressTest.Target * dt, -0.3f, 0.3f);
                    if (clock >= nextGrip && gripUntil < 0) gripUntil = clock + Range(regripMin, regripMax);
                    if (gripUntil >= 0 && clock >= gripUntil) { gripUntil = -1; nextGrip = clock + Range(regripEvery * 0.5f, regripEvery * 1.5f); }
                    var r = gripUntil >= 0 ? 0 : Mathf.Max(0, PressTest.Target * (1 + e + c));
                    p.Turn(Mathf.PI * 2 * r * dt);
                }
                else c = 0;
                yield return null;
            }
        }

        // ---------- 내열 ----------

        IEnumerator HeatHand(HeatTest h, System.Func<bool> over)
        {
            var seen = new Queue<(float t, float zone, float aim)>();
            float clock = 0, lastZone = 0, lastT = -1, vel = 0;
            while (!over())
            {
                clock += Time.unscaledDeltaTime;
                seen.Enqueue((clock, h.ZoneAngle, h.AimAngle));
                while (seen.Count > 1 && seen.Peek().t < clock - heatSeeDelay) seen.Dequeue();
                var s = seen.Peek();
                // 본 구역의 빠르기 (0.1초쯤으로 고르게) — 그만큼 앞질러 겨눈다
                if (lastT >= 0 && s.t > lastT) vel += ((s.zone - lastZone) / (s.t - lastT) - vel) * Mathf.Min(1, (s.t - lastT) / 0.1f);
                lastZone = s.zone;
                lastT = s.t;
                var diff = s.zone + (heatPredict ? vel * heatSeeDelay : 0) - h.AimAngle;
                h.SetAim(!h.CanAim || Mathf.Abs(diff) < heatDeadband ? 0 : diff > 0 ? 1 : -1);
                yield return null;
            }
            h.SetAim(0);
        }
    }
}
#endif
