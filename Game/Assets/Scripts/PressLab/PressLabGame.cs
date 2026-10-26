using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab
{
    // 한 건의 흐름: 구매요청서 → 업체 선정 → 압착 시험 → 도장 → 판정·점수. 경고 3회면 인사위원회로 끝난다.
    // 기준 시제품: Prototypes/press-test-lab-2d.html
    public sealed class PressLabGame : MonoBehaviour
    {
        public enum Phase { Select, Test, Result, Over }

        [SerializeField] PressTest test;
        [SerializeField] LabUI ui;
        [SerializeField] int seed;              // 0 이면 판마다 다르게

        System.Random rng;
        Round round;
        SampleSpec spec;
        int typeIndex = -1;
        bool pointerHeld, keyHeld;

        public Phase CurrentPhase { get; private set; }
        public Round CurrentRound => round;
        public PressTest Test => test;
        public int Score { get; private set; }
        public int Warnings { get; private set; }
        public int Contracts { get; private set; }
        public int RoundNo { get; private set; }
        public long Fee { get; private set; }

        void Awake()
        {
            rng = seed != 0 ? new System.Random(seed) : new System.Random();

            ui.PickVendor += ChooseVendor;
            ui.HoldChanged += down => { pointerHeld = down; test.SetHeld(pointerHeld || keyHeld); };
            ui.FinishPressed += FinishTest;
            ui.ResultNextPressed += AfterResult;

            test.FirstContact += () => ui.SetResultText($"가압 중이에요. {Rules.FormatLoad(spec.R, spec)}까지 버티면 합격");
            test.SampleReady += () => ui.SetResultText("가압 버튼을 누르고 있으면 주무관이 레버를 당겨 시료를 누릅니다");
            test.Passing += OnPass;
            test.Broke += OnBreak;
        }

        void Start()
        {
            UpdateMeta();
            NewRound();
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
        }

        // ---------- 진행 ----------

        void NewRound()
        {
            RoundNo++;
            typeIndex = (typeIndex + 1) % Rules.Catalog.Length;
            spec = Rules.Catalog[typeIndex];
            round = RoundFactory.Make(RoundNo, spec, ScriptedRoles(RoundNo), false, rng);
            test.Clear();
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

        // 앞의 세 건은 함정을 하나씩 소개하는 조합, 그 뒤는 무작위
        static string[] ScriptedRoles(int n)
        {
            string[][] script =
            {
                new[] { "honest", "lowball", "broker" },
                new[] { "honest", "accident", "lowball" },
                new[] { "honest", "colludeA", "colludeB" },
            };
            return n >= 1 && n <= script.Length ? script[n - 1] : null;
        }

        public void ChooseVendor(int i)
        {
            if (CurrentPhase != Phase.Select || round == null || i < 0 || i >= round.Vendors.Count) return;
            var v = round.Chosen = round.Vendors[i];
            round.Tested = true;
            ui.SetOrder("시험의뢰서", new[]
            {
                ("품명", $"{spec.Name} · {spec.Size}", false),
                ("시험항목", spec.Test, false),
                ("합격기준", spec.Criterion, true),
                ("납품업체", $"{v.Name} (가상)\n업체 제시값 {Rules.FormatPerf(v.Claim, spec)}", false),
            });
            ui.SetResultText("시료를 올리는 중");
            test.Begin(spec, v.Breaking);
            SetPhase(Phase.Test);
        }

        void OnPass()
        {
            ui.ShowStamp(true, $"기준 {Rules.FormatLoad(spec.R, spec)} 도달");
            ui.SetResultText("기준 하중을 버텨서 합격이에요. 계속 누르면 부서질 때까지 시험합니다");
        }

        void OnBreak()
        {
            var breaking = test.Load;
            if (!test.Passed)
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
            if (test.Current == PressTest.State.Broken && CurrentPhase == Phase.Test)
                ui.ShowStamp(false, $"파괴 {Rules.FormatLoad(breaking, spec)} < 기준");
        }

        public void FinishTest()
        {
            if (CurrentPhase != Phase.Test || !test.CanFinish) return;
            var verdict = Rules.Judge(round, true, test.Passed);
            var prevRank = Rules.RankIndex(Score);
            if (verdict.Warning) Warnings++;
            if (verdict.Contract) Contracts++;
            Fee = System.Math.Max(0, Fee + verdict.Fee);
            Score = Mathf.Max(0, Score + verdict.Delta);
            UpdateMeta();

            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
            ui.HideStamp();
            ui.ShowResult(verdict, $"처리 {RoundNo}건 · 계약 {Contracts}건 · 누적 수수료 {Rules.Won(Fee)}",
                Warnings >= 3 ? "인사위원회로" : "다음 요청서");
            test.Mood = verdict.Tone == Tone.Fail ? WorkerPose.Sad : WorkerPose.Joy;
            if (verdict.Tone != Tone.Fail) test.Cheer(1.2f);
            SetPhase(Phase.Result);

            if (Rules.RankIndex(Score) > prevRank) StartCoroutine(PromotionLater());
        }

        IEnumerator PromotionLater()
        {
            for (var t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) yield return null;
            ui.Toast($"{Rules.RankName(Score)}(으)로 승진했어요");
            test.Cheer(1.2f);
        }

        public void AfterResult()
        {
            if (CurrentPhase != Phase.Result) return;
            if (Warnings >= 3)
            {
                ShowCommittee();
                return;
            }
            NewRound();
        }

        void ShowCommittee()
        {
            CurrentPhase = Phase.Over;
            ui.ShowDock(Dock.None);
            test.Mood = WorkerPose.Sad;
            var s = ui.OpenSheet(860);
            s.Title("인사위원회 회부", UiKit.FailInk);
            s.Para($"경고 3회로 인사위원회에 회부돼 권고사직 처리됐어요.");
            s.Rule();
            s.Row("처리", $"{RoundNo}건");
            s.Row("계약", $"{Contracts}건");
            s.Row("최종 직급", Rules.RankName(Score), true);
            s.Row("누적 조달수수료", Rules.Won(Fee));
            s.AddButton("처음부터 다시", Restart, primary: true);
            s.Done();
        }

        public void Restart()
        {
            ui.CloseSheet();
            RoundNo = 0; Score = 0; Warnings = 0; Fee = 0; Contracts = 0; typeIndex = -1;
            UpdateMeta();
            NewRound();
        }

        void SetPhase(Phase p)
        {
            CurrentPhase = p;
            ui.ShowDock(p == Phase.Select ? Dock.Select : p == Phase.Test ? Dock.Test : p == Phase.Result ? Dock.Result : Dock.None);
        }

        void UpdateMeta() => ui.SetMeta(Score, Warnings, Fee);

        // 테스트·디버그용: 키보드나 버튼 없이 가압을 켜고 끈다
        public void SetHolding(bool on)
        {
            keyHeld = on;
            test.SetHeld(pointerHeld || keyHeld);
        }

        // ---------- 매 프레임 ----------

        void Update()
        {
            ReadKeyboard();
            UpdateHud();
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            if (ui.SheetOpen)
            {
                if (enter) ui.PressPrimary();
                return;
            }
            if (kb.spaceKey.wasPressedThisFrame) SetHolding(true);
            if (kb.spaceKey.wasReleasedThisFrame) SetHolding(false);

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
                if (kb.nKey.wasPressedThisFrame || enter) AfterResult();
            }
        }

        void UpdateHud()
        {
            if (CurrentPhase != Phase.Test || spec == null) return;
            var load = test.Load;
            var sub = spec.ShowMpa
                ? $"{load / Rules.KnPerMpa:F1} MPa · 기준 {spec.R / Rules.KnPerMpa:F1} MPa"
                : $"기준 {spec.R:F1} kN";
            ui.SetReadout(load, Mathf.Clamp01(load / (1.5f * spec.R)), "kN", sub, test.Passed);
            var holdable = test.Current == PressTest.State.Ready || test.Current == PressTest.State.Contact;
            ui.SetConsole(holdable, test.Holding, test.CanFinish, test.Current == PressTest.State.Broken);
        }
    }
}
