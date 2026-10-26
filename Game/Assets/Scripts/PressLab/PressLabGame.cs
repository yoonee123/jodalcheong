using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab
{
    // 하루 흐름: 아침 브리핑 → 요청서마다 [구매요청서 → 업체 선정 → 압착 시험 → 도장 → 판정] → 하루 정산 → 다음 날.
    // 5일차 정산 뒤 엔딩, 경고 3회면 그 판정 직후 인사위원회로 끝난다. 기준: GameDesign 2장·3장·5.1, Prototypes/press-test-lab-2d.html
    public sealed class PressLabGame : MonoBehaviour
    {
        public enum Phase { Briefing, Select, Test, Result, Settlement, Ending, Committee }

        [SerializeField] PressTest test;
        [SerializeField] LabUI ui;
        [SerializeField] int seed;              // 0 이면 판마다 다르게

        System.Random rng;
        Career career;
        Round round;
        SampleSpec spec;
        bool pointerHeld, keyHeld;

        public Phase CurrentPhase { get; private set; }
        public Round CurrentRound => round;
        public Career Career => career;
        public PressTest Test => test;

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

        void Start() => NewCareer();

        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
        }

        // ---------- 하루 ----------

        public void NewCareer()
        {
            career = new Career(rng);
            BeginDay(1);
        }

        void BeginDay(int day)
        {
            career.StartDay(day);
            round = null;
            ResetBay();
            test.Mood = null;
            SetPhase(Phase.Briefing);
            UpdateMeta();

            var plan = career.Plan;
            var s = ui.OpenSheet(940);
            s.Kicker($"{day}일차 아침 · {career.Rank}");
            s.Title($"{day}일차 · {plan.Title}", UiKit.PaperInk);
            s.Rule();
            s.Bullets(plan.Intro);
            s.Para($"오늘 요청서 {plan.Requests}건", 26, UiKit.PaperMuted, bold: true);
            s.AddButton("업무 시작", StartWork, primary: true);
            s.Done();
        }

        public void StartWork()
        {
            if (CurrentPhase != Phase.Briefing) return;
            ui.CloseSheet();
            NextRequest();
        }

        void NextRequest()
        {
            round = career.NextRound();
            spec = round.Spec;
            ResetBay();
            test.Mood = null;
            ui.SetOrder("구매요청서", new[]
            {
                ("수요기관", spec.Agency, false),
                ("품명", spec.Buy, false),
                ("수량", $"{spec.Qty} · 예정가격 {Rules.Won(spec.Budget)}", false),
                ("합격기준", spec.Criterion, true),
            }, round.DocNo);
            ui.ShowVendors(round);
            SetPhase(Phase.Select);
            UpdateMeta();
        }

        void ResetBay()
        {
            test.Clear();
            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
            ui.SetVerdictMark(null);
            ui.HideStamp();
        }

        // ---------- 요청서 한 건 ----------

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
            ShowVerdict(Rules.Judge(round, true, test.Passed));
        }

        void ShowVerdict(Verdict verdict)
        {
            var promoted = career.Apply(verdict);
            UpdateMeta();

            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
            ui.HideStamp();
            var next = career.Dismissed ? "인사위원회로" : career.DayDone ? "하루 정산" : "다음 요청서";
            ui.ShowResult(verdict, $"{career.Day}일차 {career.RequestInDay}/{career.Plan.Requests}건 · 누적 계약 {career.Contracts}건 · 수수료 {Rules.Won(career.Fee)}", next);
            test.Mood = verdict.Tone == Tone.Fail ? WorkerPose.Sad : WorkerPose.Joy;
            if (verdict.Tone != Tone.Fail) test.Cheer(1.2f);
            SetPhase(Phase.Result);

            if (promoted) StartCoroutine(PromotionLater());
        }

        IEnumerator PromotionLater()
        {
            for (var t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) yield return null;
            ui.Toast($"{career.Rank}(으)로 승진했어요");
            test.Cheer(1.2f);
        }

        public void AfterResult()
        {
            if (CurrentPhase != Phase.Result) return;
            if (career.Dismissed) ShowCommittee();          // 3번째 경고는 그 판정 직후 바로 인사위원회 (10/26)
            else if (career.DayDone) ShowSettlement();
            else NextRequest();
        }

        // ---------- 하루 정산 ----------

        void ShowSettlement()
        {
            SetPhase(Phase.Settlement);
            ResetBay();
            var d = career.Today;
            var s = ui.OpenSheet(900);
            s.Kicker($"{career.Day}일차 정산");
            s.Title("하루 정산", UiKit.PaperInk);
            s.Rule();
            s.Row("처리한 요청서", $"{d.Requests}건");
            s.Row("  계약 · 반려 · 감사 지적", $"{d.Contracts} · {d.Caught} · {d.Audits}");
            s.Row("조달수수료 수입", "+" + Rules.Won(d.Income), color: UiKit.PassInk);
            if (d.ReTender > 0) s.Row("재공고 비용", "−" + Rules.Won(d.ReTender), color: UiKit.FailInk);
            var delta = career.Score - d.ScoreStart;
            s.Row("오늘 평가 점수", $"{(delta >= 0 ? "+" : "−")}{Mathf.Abs(delta)}점 (누적 {career.Score}점)");
            s.Row("경고", Warn(career.Warnings) + (career.Warnings > d.WarnStart ? $"  (+{career.Warnings - d.WarnStart})" : ""));
            s.Rule(3);
            s.Row("직급", career.Rank, strong: true);
            s.Row("보유 조달수수료", Rules.Won(career.Fee), strong: true);
            if (career.LastDay) s.AddButton("엔딩 보기", AfterSettlement, primary: true);
            else s.AddButton($"{career.Day + 1}일차 시작", AfterSettlement, primary: true);
            s.Done();
        }

        public void AfterSettlement()
        {
            if (CurrentPhase != Phase.Settlement) return;
            ui.CloseSheet();
            if (career.Dismissed) ShowCommittee();
            else if (career.LastDay) ShowEnding();
            else BeginDay(career.Day + 1);
        }

        // ---------- 끝 ----------

        void ShowEnding()
        {
            SetPhase(Phase.Ending);
            test.Mood = WorkerPose.Joy;
            test.Cheer(2f);
            var s = ui.OpenSheet(900);
            s.Kicker($"{Campaign.LastDay}일 근무 끝");
            s.Title($"최종 직급 · {career.Rank}", UiKit.PassInk);
            s.Rule();
            Record(s);
            s.AddButton("처음부터 다시", Restart, primary: true);
            s.Done();
        }

        void ShowCommittee()
        {
            SetPhase(Phase.Committee);
            test.Mood = WorkerPose.Sad;
            var s = ui.OpenSheet(900);
            s.Kicker($"{career.Day}일차 · 경고 3회");
            s.Title("인사위원회 회부", UiKit.FailInk);
            s.Para("경고가 3회 쌓여 인사위원회에 회부됐고, 권고사직 처리됐어요.");
            s.Rule();
            Record(s);
            s.AddButton("처음부터 다시", Restart, primary: true);
            s.Done();
        }

        void Record(Sheet s)
        {
            s.Row("처리한 요청서", $"{career.Processed}건");
            s.Row("계약 체결", $"{career.Contracts}건");
            s.Row("불량 적발 (납품 반려)", $"{career.Caught}건");
            s.Row("감사 지적", $"{career.Audits}건");
            s.Row("평가 점수", $"{career.Score}점");
            s.Row("누적 조달수수료", Rules.Won(career.Fee), strong: true);
        }

        public void Restart()
        {
            if (CurrentPhase != Phase.Ending && CurrentPhase != Phase.Committee) return;
            ui.CloseSheet();
            NewCareer();
        }

        // ---------- 공통 ----------

        static string Warn(int n) => new string('●', Mathf.Min(3, n)) + new string('○', Mathf.Max(0, 3 - n));

        void SetPhase(Phase p)
        {
            CurrentPhase = p;
            ui.ShowDock(p == Phase.Select ? Dock.Select : p == Phase.Test ? Dock.Test : p == Phase.Result ? Dock.Result : Dock.None);
        }

        void UpdateMeta()
        {
            var plan = career.Plan;
            var day = $"{career.Day}일차 · {Mathf.Max(1, career.RequestInDay)}/{plan.Requests}건";
            ui.SetMeta(career.Score, career.Warnings, career.Fee, day);
        }

        // 테스트·디버그용: 키보드나 버튼 없이 가압을 켜고 끈다
        public void SetHolding(bool on)
        {
            keyHeld = on;
            test.SetHeld(pointerHeld || keyHeld);
        }

        // 테스트·디버그용: 지금 덮개의 주 버튼(Enter)을 누른다
        public void PressPrimary() => ui.PressPrimary();

        // ---------- 매 프레임 ----------

        void Update()
        {
            ReadKeyboard();
            UpdateConsole();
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

        void UpdateConsole()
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
