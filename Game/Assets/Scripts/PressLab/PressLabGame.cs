using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab
{
    // 한 판의 흐름: 구매요청서 → 업체 선정 → 압축 시험 → 도장 → 판정·점수. 경고 3회면 인사위원회로 끝난다.
    // 기준 시제품: Prototypes/press-test-lab.html
    public sealed class PressLabGame : MonoBehaviour
    {
        public const float Gravity = 22f;

        public enum Phase { Select, Test, Result, Over }
        public enum PressState { Idle, Loading, Ready, Contact, Broken }

        [SerializeField] PressRig press;
        [SerializeField] LabCamera cam;
        [SerializeField] LabUI ui;
        [SerializeField] BreakEffects fx;
        [SerializeField] Material concreteMaterial;
        [SerializeField] int seed;              // 0 이면 판마다 다르게
        [SerializeField] bool reduceMotion;

        System.Random rng;
        PhysicsMaterial fragmentMaterial;
        readonly List<Rigidbody> fragments = new List<Rigidbody>();

        Round round;
        Specimen specimen;
        SampleSpec spec;
        int typeIndex = -1;
        float load, ramY = PressRig.RamRest, ramVel, afterSlam;
        bool passed, slammed, firstContact, pointerHeld, keyHeld;
        float hitstop, slowT = -1;

        public Phase CurrentPhase { get; private set; }
        public PressState State { get; private set; }
        public float Load => load;
        public bool Passed => passed;
        public Round CurrentRound => round;
        public int Score { get; private set; }
        public int Warnings { get; private set; }
        public int Contracts { get; private set; }
        public int RoundNo { get; private set; }
        public long Fee { get; private set; }
        public int FragmentCount => fragments.Count;
        public bool Holding { get; private set; }

        void Awake()
        {
            Physics.gravity = Vector3.down * Gravity;
            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            fragmentMaterial = new PhysicsMaterial("Fragment")
            {
                dynamicFriction = 0.45f, staticFriction = 0.45f, bounciness = 0.16f,
                frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Average,
            };
            cam.ReduceMotion = reduceMotion;

            ui.PickVendor += ChooseVendor;
            ui.HoldChanged += down => { pointerHeld = down; RefreshHolding(); };
            ui.FinishPressed += FinishTest;
            ui.ResultNextPressed += AfterResult;
            ui.RestartPressed += Restart;
        }

        void Start()
        {
            UpdateMeta();
            NewRound();
        }

        void OnDisable() => Time.timeScale = 1;

        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            keyHeld = false;
            ui.ReleaseHold();
            RefreshHolding();
        }

        // ---------- 진행 ----------

        void NewRound()
        {
            RoundNo++;
            typeIndex = (typeIndex + 1) % Rules.Catalog.Length;
            spec = Rules.Catalog[typeIndex];
            round = RoundFactory.Make(RoundNo, spec, rng);
            ClearFragments();
            RemoveSpecimen();
            load = 0; passed = false; State = PressState.Idle;
            keyHeld = false;
            ui.ReleaseHold();
            ui.SetVerdictMark(null);
            ui.HideStamp();
            ui.SetOrder("구매요청서", new[]
            {
                ("수요기관", spec.Agency, false),
                ("품명", spec.Buy, false),
                ("수량", $"{spec.Qty} · 예정가격 {Rules.Won(spec.Budget)}", false),
                ("합격기준", spec.Criterion, true),
            }, round.DocNo);
            ui.ShowVendors(round);
            SetPhase(Phase.Select);
        }

        public void ChooseVendor(int i)
        {
            if (CurrentPhase != Phase.Select || round == null || i < 0 || i >= round.Vendors.Count) return;
            var v = round.Chosen = round.Vendors[i];
            ui.SetOrder("시험의뢰서", new[]
            {
                ("품명", $"{spec.Name} · {spec.Size}", false),
                ("시험항목", spec.Test, false),
                ("합격기준", spec.Criterion, true),
                ("납품업체", $"{v.Name} (가상)\n업체 제시값 {Rules.FormatPerf(v.Claim, spec)}", false),
            });
            ui.SetResultText("시료를 올리는 중");
            State = PressState.Loading;
            SetPhase(Phase.Test);
        }

        void SpawnSpecimen()
        {
            specimen = Specimen.BuildConcrete(press.transform, new Vector3(0, PressRig.PlatenTop, 0), concreteMaterial, rng);
            load = 0; passed = false; slammed = false; firstContact = true;
            State = PressState.Ready;
            ui.SetResultText("가압 버튼을 누르고 있으면 램이 내려와 시료를 누릅니다");
        }

        bool CanFinish => CurrentPhase == Phase.Test && (State == PressState.Broken || (passed && State != PressState.Loading));

        void OnPass()
        {
            passed = true;
            ui.ShowStamp(true, $"기준 {Rules.FormatLoad(spec.R, spec)} 도달");
            ui.SetResultText("기준 하중을 버텨서 합격이에요. 계속 누르면 부서질 때까지 시험합니다");
        }

        void Break()
        {
            State = PressState.Broken;
            slammed = false; afterSlam = 0.12f; ramVel = 0;
            var breaking = round.Chosen.Breaking;
            load = breaking;

            var center = specimen.transform.position + Vector3.up * (specimen.BaseHeight * specimen.SquashY * 0.5f);
            var height = specimen.BaseHeight;
            fragments.AddRange(specimen.Shatter(spec.Power, fragmentMaterial, rng));
            specimen = null;

            hitstop = reduceMotion ? 0 : 0.085f;
            slowT = 0;
            cam.AddShake(0.75f);
            cam.Punch();
            ui.Flash(reduceMotion ? 0.2f : 0.65f);
            fx.Play(center, height);
            RefreshHolding();

            if (!passed)
            {
                ui.SetResultText($"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준 미달이라 불합격이에요");
                StartCoroutine(FailStampLater(breaking));
            }
            else
            {
                ui.SetResultText($"파괴 하중 {Rules.FormatLoad(breaking, spec)}, 기준의 {Mathf.RoundToInt(breaking / spec.R * 100)}%까지 버텼어요");
            }
        }

        IEnumerator FailStampLater(float breaking)
        {
            for (var t = 0f; t < 0.38f; t += Time.unscaledDeltaTime) yield return null;
            if (State == PressState.Broken && CurrentPhase == Phase.Test)
                ui.ShowStamp(false, $"파괴 {Rules.FormatLoad(breaking, spec)} < 기준");
        }

        public void FinishTest()
        {
            if (!CanFinish) return;
            var verdict = Rules.Judge(round, passed);
            var prevRank = Rules.RankIndex(Score);
            if (verdict.Warning) Warnings++;
            if (verdict.Contract) { Contracts++; Fee += verdict.Fee; }
            Score = Mathf.Max(0, Score + verdict.Delta);
            UpdateMeta();

            keyHeld = false;
            ui.ReleaseHold();
            ui.HideStamp();
            ui.ShowResult(verdict, $"처리 {RoundNo}건 · 계약 {Contracts}건 · 누적 수수료 {Rules.Won(Fee)}", Warnings >= 3);
            SetPhase(Phase.Result);

            if (Rules.RankIndex(Score) > prevRank) StartCoroutine(PromotionLater());
        }

        IEnumerator PromotionLater()
        {
            for (var t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) yield return null;
            ui.Toast($"{Rules.RankName(Score)}(으)로 승진했어요");
        }

        public void AfterResult()
        {
            if (CurrentPhase != Phase.Result) return;
            if (Warnings >= 3)
            {
                ui.ShowGameOver($"경고 3회로 인사위원회에 회부돼 권고사직 처리됐어요. 처리 {RoundNo}건, 계약 {Contracts}건, " +
                                $"최종 직급 {Rules.RankName(Score)}, 누적 수수료 {Rules.Won(Fee)}.");
                CurrentPhase = Phase.Over;
                return;
            }
            NewRound();
        }

        public void Restart()
        {
            ui.HideGameOver();
            RoundNo = 0; Score = 0; Warnings = 0; Fee = 0; Contracts = 0; typeIndex = -1;
            UpdateMeta();
            NewRound();
        }

        void SetPhase(Phase p)
        {
            CurrentPhase = p;
            ui.ShowDock(p == Phase.Select ? Dock.Select : p == Phase.Test ? Dock.Test : Dock.Result);
            RefreshHolding();
        }

        void UpdateMeta() => ui.SetMeta(Score, Warnings);

        void RefreshHolding()
        {
            var allowed = CurrentPhase == Phase.Test && specimen != null &&
                          (State == PressState.Ready || State == PressState.Contact);
            Holding = allowed && (pointerHeld || keyHeld);
        }

        // 테스트·디버그용: 키보드나 버튼 없이 가압을 켜고 끈다
        public void SetHolding(bool on)
        {
            keyHeld = on;
            RefreshHolding();
        }

        void ClearFragments()
        {
            foreach (var rb in fragments)
            {
                if (rb == null) continue;
                Destroy(rb.GetComponent<MeshFilter>().sharedMesh);
                Destroy(rb.gameObject);
            }
            fragments.Clear();
        }

        void RemoveSpecimen()
        {
            if (specimen != null) Destroy(specimen.gameObject);
            specimen = null;
        }

        // ---------- 매 프레임 ----------

        void Update()
        {
            var realDt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            UpdateTimeScale(realDt);
            ReadKeyboard();
            UpdatePress(Time.deltaTime);
            UpdateSpecimen(realDt);
            UpdateHud();
            cam.FreeArea = ui.FreeArea;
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

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (ui.OverlayOpen)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Restart();
                return;
            }
            if (kb.spaceKey.wasPressedThisFrame) { keyHeld = true; RefreshHolding(); }
            if (kb.spaceKey.wasReleasedThisFrame) { keyHeld = false; RefreshHolding(); }

            if (CurrentPhase == Phase.Select)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ChooseVendor(0);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ChooseVendor(1);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ChooseVendor(2);
            }
            else if (CurrentPhase == Phase.Test)
            {
                if (kb.nKey.wasPressedThisFrame) FinishTest();
            }
            else if (CurrentPhase == Phase.Result)
            {
                if (kb.nKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) AfterResult();
            }
        }

        void UpdatePress(float dt)
        {
            var R = spec.R;
            switch (State)
            {
                case PressState.Idle:
                    ramVel = 1.6f;
                    ramY = Mathf.Min(PressRig.RamRest, ramY + ramVel * dt);
                    if (ramY >= PressRig.RamRest) ramVel = 0;
                    break;

                case PressState.Ready:
                {
                    var top = PressRig.PlatenTop + specimen.BaseHeight * specimen.SquashY;
                    if (Holding && specimen.Popped)
                    {
                        ramVel = -2.8f;
                        ramY += ramVel * dt;
                        if (ramY <= top)
                        {
                            ramY = top; ramVel = 0;
                            State = PressState.Contact;
                            cam.AddShake(0.08f);
                            if (firstContact)
                            {
                                ui.SetResultText($"가압 중이에요. {Rules.FormatLoad(R, spec)}까지 버티면 합격");
                                firstContact = false;
                            }
                        }
                    }
                    else
                    {
                        ramVel = 1.6f;
                        ramY = Mathf.Min(PressRig.RamRest, ramY + ramVel * dt);
                        if (ramY >= PressRig.RamRest) ramVel = 0;
                    }
                    break;
                }

                case PressState.Contact:
                {
                    // 누르고 있으면 하중이 점점 빨리 오르고, 손을 떼면 빠지기 시작한다
                    if (Holding) load += R * (0.18f + 0.5f * load / R) * dt;
                    else load = Mathf.Max(0, load - R * 0.9f * dt);
                    var c = Mathf.Clamp01(load / (1.5f * R));
                    specimen.SquashY = 1 - spec.Squash * c;
                    ramY = PressRig.PlatenTop + specimen.BaseHeight * specimen.SquashY;
                    ramVel = 0;
                    var breaking = round.Chosen.Breaking;
                    if (!passed && load >= R && load < breaking) OnPass();
                    if (load >= breaking) Break();
                    else if (load <= 0 && !Holding) State = PressState.Ready;
                    break;
                }

                case PressState.Broken:
                    // 파편이 옆으로 빠질 틈을 잠깐 준 뒤 램이 가압판까지 떨어지고, 다음 요청서까지 내려가 있다
                    if (slammed) load = Mathf.Max(0, load - R * 1.2f * dt);
                    else if (afterSlam > 0) afterSlam -= dt;
                    else
                    {
                        ramVel -= 30 * dt;
                        ramY += ramVel * dt;
                        if (ramY <= PressRig.PlatenTop + 0.02f)
                        {
                            ramY = PressRig.PlatenTop + 0.02f; ramVel = 0; slammed = true;
                            cam.AddShake(0.35f);
                        }
                    }
                    break;

                case PressState.Loading:
                    ramVel = 3.4f;
                    ramY = Mathf.Min(PressRig.RamRest, ramY + ramVel * dt);
                    if (ramY >= PressRig.PlatenTop + 1.7f) { ClearFragments(); SpawnSpecimen(); }
                    break;
            }
            press.RamY = ramY;
            RefreshHolding();
        }

        void UpdateSpecimen(float realDt)
        {
            if (specimen == null) return;
            var c = Mathf.Clamp01(load / (1.5f * spec.R));
            var jitter = Vector2.zero;
            var r = load / round.Chosen.Breaking;
            if (State == PressState.Contact && Holding && r > 0.8f)
            {
                var k = (r - 0.8f) / 0.2f * (reduceMotion ? 0.25f : 1f);
                jitter = new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 0.02f * k;
            }
            specimen.Animate(realDt, c, spec.Bulge, jitter);
        }

        void UpdateHud()
        {
            float tremor = 0;
            if (State == PressState.Contact && round?.Chosen != null)
            {
                var r = load / round.Chosen.Breaking;
                tremor = Holding ? 0.012f + 0.05f * r * r * r : 0.004f;
            }
            cam.Tremor = tremor;

            if (CurrentPhase != Phase.Test) return;
            var f = Mathf.Clamp01(load / (1.5f * spec.R));
            var sub = spec.ShowMpa
                ? $"{load / Rules.KnPerMpa:F1} MPa · 기준 {spec.R / Rules.KnPerMpa:F1} MPa"
                : $"기준 {spec.R:F1} kN";
            ui.SetReadout(load, f, sub, passed);
            press.SetGauge(f);
            var holdable = State == PressState.Ready || State == PressState.Contact;
            ui.SetConsole(holdable && specimen != null, Holding, CanFinish, State == PressState.Broken);
        }
    }
}
