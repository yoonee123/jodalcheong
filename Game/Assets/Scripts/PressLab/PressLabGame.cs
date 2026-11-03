using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab
{
    // 하루 흐름: 아침 브리핑(전날 사고 소식) → 요청서마다 [구매요청서 → 업체 선정 → 시험 고르기 → 압착 시험 또는 시험 없이 승인 → 판정]
    // → 하루 정산 → 다음 날. 5일차 정산 뒤 엔딩, 경고 3회면 그 판정 직후 인사위원회로 끝난다.
    // 기준: GameDesign 2장·3장·5.1, Prototypes/press-test-lab-2d.html
    public sealed class PressLabGame : MonoBehaviour
    {
        public enum Phase { Briefing, Select, Choose, Test, Result, Settlement, Shop, Ending, Committee }
        public enum ShopItem { ExtraTest, AiAnalyzer }

        [SerializeField] PressTest test;
        [SerializeField] LabUI ui;
        [SerializeField] int seed;              // 0 이면 판마다 다르게

        System.Random rng;
        Career career;
        Round round;
        SampleSpec spec;
        bool pointerHeld, keyHeld;
        readonly HashSet<int> revealed = new HashSet<int>();    // 이 요청서에서 AI 분석기가 이미 표시한 칸

        public Phase CurrentPhase { get; private set; }
        public Round CurrentRound => round;
        public Career Career => career;
        public PressTest Test => test;

        void Awake()
        {
            rng = seed != 0 ? new System.Random(seed) : new System.Random();

            ui.PickVendor += ChooseVendor;
            ui.HoldChanged += down => { pointerHeld = down; test.SetHeld(pointerHeld || keyHeld); };
            ui.PressTestPressed += ChoosePress;
            ui.ApprovePressed += ApproveWithoutTest;
            ui.AiPressed += UseAi;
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
            career = new Career(rng, pressOnly: true);
            BeginDay(1);
        }

        void BeginDay(int day)
        {
            career.StartDay(day);
            var accidents = career.ResolveAccidents();     // 어제 시험 없이 통과시킨 불량이 오늘 아침 돌아온다
            round = null;
            ResetBay();
            test.Mood = accidents.Count > 0 ? WorkerPose.Sad : (WorkerPose?)null;
            SetPhase(Phase.Briefing);
            UpdateMeta();

            var plan = career.Plan;
            var s = ui.OpenSheet(980);
            s.Kicker($"{day}일차 아침 · {career.Rank}");
            if (accidents.Count > 0)
            {
                s.Title("사고 소식", UiKit.FailInk);
                AccidentNews(s, accidents);
                s.Rule(3);
                s.Para($"{day}일차 · {plan.Title}", 30, bold: true);
            }
            else
            {
                s.Title($"{day}일차 · {plan.Title}", UiKit.PaperInk);
                s.Rule();
            }
            s.Bullets(plan.Intro);
            s.Para($"오늘 요청서 {plan.Requests}건 · 시험 {career.TestsPerDay}회" + (career.AiOwned ? $" · AI 분석 {career.AiUses}회" : ""),
                26, UiKit.PaperMuted, bold: true);
            if (career.Dismissed) s.AddButton("인사위원회로", StartWork, primary: true);
            else s.AddButton("업무 시작", StartWork, primary: true);
            s.Done();
        }

        // 가상 신문 헤드라인과 계약 취소 내역, 이어서 "조달청에서는" 카드 (품질점검 확대, 10/26 결정)
        static void AccidentNews(Sheet s, List<AccidentReport> accidents)
        {
            foreach (var a in accidents)
                s.News("가상 기사 · 기관·업체는 가상입니다", $"{a.Title}\n<size=24>{a.Sub}</size>",
                    $"시험 없이 승인한 계약 취소: 평가 −{a.Points}점 · 수수료 −{Rules.Won(a.Clawback)} 회수 · 경고 +1");
            s.Policy(Rules.AccidentPolicyLabel, Rules.AccidentPolicy);
        }

        public void StartWork()
        {
            if (CurrentPhase != Phase.Briefing) return;
            ui.CloseSheet();
            if (career.Dismissed) ShowCommittee();          // 사고 소식으로 3번째 경고를 받으면 바로 인사위원회
            else NextRequest();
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
            revealed.Clear();
            ui.SetAi(career.AiOwned, career.AiUses);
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
            ui.SetOrder("시험의뢰서", new[]
            {
                ("품명", $"{spec.Name} · {spec.Size}", false),
                ("시험항목", spec.Test, false),
                ("합격기준", spec.Criterion, true),
                ("납품업체", $"{v.Name} (가상)\n업체 제시값 {Rules.FormatPerf(v.Claim, spec)}", false),
            });
            ui.ShowChoice(career.TestsLeft, career.TestsPerDay);
            SetPhase(Phase.Choose);
        }

        // AI 분석기: 함정 업체의 단서 칸 중 아직 표시하지 않은 하나를 표시한다 (미리 정한 규칙, 생성형 AI 호출 없음)
        public void UseAi()
        {
            if (CurrentPhase != Phase.Select || !career.AiOwned) return;
            var left = Rules.Findings(round).FindAll(f => !revealed.Contains(f.Vendor * 10 + f.Row));
            if (left.Count == 0) { ui.Toast("더 표시할 수상한 칸이 없어요"); return; }
            if (!career.UseAi()) return;
            var pick = left[rng.Next(left.Count)];
            revealed.Add(pick.Vendor * 10 + pick.Row);
            ui.MarkSuspicious(pick.Vendor, pick.Row, pick.Note);
            ui.SetAi(true, career.AiUses);
            UpdateMeta();
        }

        // 압착 시험을 고른다: 하루 시험 횟수가 1 줄어든다
        public void ChoosePress()
        {
            if (CurrentPhase != Phase.Choose || !career.UseTest()) return;
            round.Tested = true;
            ui.SetResultText("시료를 올리는 중");
            test.Begin(spec, round.Chosen.Breaking);
            SetPhase(Phase.Test);
            UpdateMeta();
        }

        // 시험 없이 승인: 그날은 계약 체결로 보이고, 실제로 기준 미달이면 다음 날 아침 사고 소식으로 돌아온다
        public void ApproveWithoutTest()
        {
            if (CurrentPhase != Phase.Choose) return;
            round.Tested = false;
            ShowVerdict(Rules.Judge(round, false, false));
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
            var promoted = career.Apply(round, verdict);
            UpdateMeta();

            keyHeld = false;
            ui.ReleaseHold();
            test.SetHeld(false);
            ui.HideStamp();
            var next = career.Dismissed ? "인사위원회로" : career.DayDone ? "하루 정산" : "다음 요청서";
            ui.ShowResult(verdict, $"{career.Day}일차 {career.RequestInDay}/{career.Plan.Requests}건 · 누적 계약 {career.Contracts}건 · 수수료 {Rules.Won(career.Fee)}", next);
            test.Mood = verdict.Tone == Tone.Fail ? WorkerPose.Sad : WorkerPose.Joy;
            if (verdict.Tone != Tone.Fail) test.Cheer(1.2f);
            else test.StopCheer();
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
            // 마지막 날은 다음 날 아침이 없으므로 시험 없이 통과시킨 불량이 정산에서 바로 드러난다
            var accidents = career.LastDay ? career.ResolveAccidents() : new List<AccidentReport>();
            if (accidents.Count > 0) test.Mood = WorkerPose.Sad;
            UpdateMeta();
            var d = career.Today;
            var s = ui.OpenSheet(accidents.Count > 0 ? 980 : 900);
            s.Kicker($"{career.Day}일차 정산");
            s.Title("하루 정산", UiKit.PaperInk);
            if (accidents.Count > 0)
            {
                s.Para("납품 뒤 사고 소식", 26, UiKit.FailInk, bold: true);
                AccidentNews(s, accidents);
            }
            s.Rule();
            s.Row("처리한 요청서", $"{d.Requests}건");
            s.Row("  계약 · 반려 · 감사 지적", $"{d.Contracts} · {d.Caught} · {d.Audits}");
            if (d.Untested > 0 && !career.LastDay) s.Row("  시험 없이 승인", $"{d.Untested}건 (결과는 내일 아침)");
            s.Row("수수료 수입", "+" + Rules.Won(d.Income), color: UiKit.PassInk);
            if (d.ReTender > 0) s.Row("재공고 비용", "−" + Rules.Won(d.ReTender), color: UiKit.FailInk);
            if (d.Clawback > 0) s.Row("사고로 회수된 수수료", "−" + Rules.Won(d.Clawback), color: UiKit.FailInk);
            var delta = career.Score - d.ScoreStart;
            s.Row("오늘 평가 점수", $"{(delta >= 0 ? "+" : "−")}{Mathf.Abs(delta)}점 (누적 {career.Score}점)");
            s.Row("경고", Warn(career.Warnings) + (career.Warnings > d.WarnStart ? $"  (+{career.Warnings - d.WarnStart})" : ""));
            s.Rule(3);
            s.Row("직급", career.Rank, strong: true);
            s.Row("보유 수수료", Rules.Won(career.Fee), strong: true);
            s.Para("수수료 요율은 게임 값이에요 (실제 요율 아님)", 19, UiKit.PaperMuted);
            if (career.Dismissed) s.AddButton("인사위원회로", AfterSettlement, primary: true);
            else if (career.LastDay) s.AddButton("엔딩 보기", AfterSettlement, primary: true);
            else s.AddButton("상점으로", AfterSettlement, primary: true);
            s.Done();
        }

        public void AfterSettlement()
        {
            if (CurrentPhase != Phase.Settlement) return;
            ui.CloseSheet();
            if (career.Dismissed) ShowCommittee();
            else if (career.LastDay) ShowEnding();
            else ShowShop();
        }

        // ---------- 상점 (1일차 정산 뒤부터 매일, 10/26) ----------

        void ShowShop()
        {
            SetPhase(Phase.Shop);
            var s = ui.OpenSheet(1180);
            s.Kicker($"{career.Day}일차 정산 뒤 · 상점");
            s.Title("장비 구입", UiKit.PaperInk);
            s.Row("보유 수수료", Rules.Won(career.Fee), strong: true);
            s.Rule(3);
            s.Item("시험 횟수 +1", $"하루 시험 횟수가 1회 늘어요 (지금 하루 {career.TestsPerDay}회). 여러 번 살 수 있어요",
                Rules.Won(career.TestPrice), "구입", career.Fee >= career.TestPrice, () => Buy(ShopItem.ExtraTest));
            s.Item("AI 분석기", $"업체 서류의 수상한 칸을 하루 {Campaign.AiUsesPerDay}회 표시해요. 정해진 규칙으로 동작해요",
                career.AiOwned ? "—" : Rules.Won(Career.AiPrice), career.AiOwned ? "보유 중" : "구입",
                !career.AiOwned && career.Fee >= Career.AiPrice, () => Buy(ShopItem.AiAnalyzer));
            s.Item("낙하 시험대", "낙하·충격 시험을 열어요 (안전모 등)", "—", "준비 중", false, null);
            s.Item("내열 토치", "내열·화재 시험을 열어요 (방화복 등)", "—", "준비 중", false, null);
            if (career.AiOwned) s.Policy("조달청에서는 · 조달행정 AI", Rules.AiPolicy);
            s.AddButton($"{career.Day + 1}일차 시작", LeaveShop, primary: true);
            s.Done();
        }

        public bool Buy(ShopItem item)
        {
            if (CurrentPhase != Phase.Shop) return false;
            var ok = item == ShopItem.ExtraTest ? career.BuyExtraTest() : career.BuyAi();
            if (!ok) return false;
            ui.Toast(item == ShopItem.ExtraTest ? $"하루 시험 횟수가 {career.TestsPerDay}회가 됐어요" : "AI 분석기를 들였어요");
            test.Cheer(1f);
            UpdateMeta();
            ShowShop();
            return true;
        }

        public void LeaveShop()
        {
            if (CurrentPhase != Phase.Shop) return;
            ui.CloseSheet();
            BeginDay(career.Day + 1);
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
            // 공문 형식으로 사유·결과·기록을 담담하게 (GameDesign 3.6). 짐 상자를 들고 나가는 직원 연출은 스프라이트와 함께 넣는다
            s.Kicker($"인사위원회 통지 · {career.Day}일차");
            s.Title("권고사직", UiKit.FailInk);
            s.Para($"사유: 경고 3회 (감사 지적 {career.Audits}건, 납품 뒤 사고 {career.Accidents}건)");
            s.Row("결과", "권고사직", strong: true, color: UiKit.FailInk);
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
            s.Row("납품 뒤 사고", $"{career.Accidents}건");
            s.Row("평가 점수", $"{career.Score}점");
            s.Row("장비", $"하루 시험 {career.TestsPerDay}회" + (career.AiOwned ? " · AI 분석기" : ""));
            s.Row("누적 수수료", Rules.Won(career.Fee), strong: true);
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
            ui.ShowDock(p == Phase.Select ? Dock.Select : p == Phase.Choose ? Dock.Choice : p == Phase.Test ? Dock.Test
                : p == Phase.Result ? Dock.Result : Dock.None);
        }

        void UpdateMeta()
        {
            var plan = career.Plan;
            var day = $"{career.Day}일차 · {Mathf.Max(1, career.RequestInDay)}/{plan.Requests}건";
            ui.SetMeta(career.Score, career.Warnings, career.Fee, day, $"시험 {career.TestsLeft}/{career.TestsPerDay}회",
                career.AiOwned ? $"AI {career.AiUses}회" : null);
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
                else if (kb.aKey.wasPressedThisFrame) UseAi();
            }
            else if (CurrentPhase == Phase.Choose)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ChoosePress();
                else if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) ApproveWithoutTest();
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
