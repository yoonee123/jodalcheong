#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using System.Text;
using Jodal.PressLab.Room;
using UnityEngine;

namespace Jodal.PressLab.Dev
{
    // 시험용 자동 플레이. 에디터나 개발 빌드에서 Game 오브젝트에 붙이면 공개 메서드만으로 한 판을 끝까지 몬다.
    // 옛 한 화면 씬(PressLabGame)과 걷는 방 씬(RoomGame) 둘 다 쓴다. 걷는 방에서는 걷지 않고 물건 앞으로 옮겨 바로 쓴다(UseNow).
    // 사람이 하는 것처럼 실제 프레임마다 손동작을 넣기 때문에 한 건에 몇 초 걸린다. 씬에는 넣지 않는다.
    // 걷는 방의 시험 셋 (T-016·T-017·T-044): 압착은 목표 속도(0.5 바퀴/초)로 밸브 핸들을 돌리고, 낙하는 당기다가 규격 띠에서 떼고
    // (처음 dropOvers 번은 일부러 띠를 넘겨 넘김 금을 낸다), 내열은 구역을 따라 겨눈다.
    // 걷는 방은 타이틀(S01)에서 시작한다 (T-028·T-045): training 이면 시작 → 0일차 연수를 대화창이 시키는 대로 끝까지 하고 1일차로,
    // 아니면 연수 건너뛰기로 바로 1일차. 그 뒤 1~5일차는 같다 (세 시험을 모두 쓴다)
    public sealed class AutoPilot : MonoBehaviour
    {
        public enum Pick { Best, Trap }
        // 묶음에서 맡을 장 (GameDesign 3.12 밸런스 표): Even (가) 덜 맡은 실험실의 장(같으면 예상 수수료가 큰 장) · MaxFee (나) 늘 예상 수수료가 가장 큰 장 ·
        // TestFirst (다) 남은 시험이 있으면 예상 수수료가 가장 큰 장, 없으면 단서가 가장 좋은 장(실적 적은 업체가 가장 적고, 같으면 최저 입찰가가 가장 높고, 같으면 수수료가 큰 장)
        public enum PagePick { Even, MaxFee, TestFirst }

        public bool training = true;    // 걷는 방: 타이틀에서 시작 → 0일차 연수 (끄면 연수 건너뛰기)
        public Pick pick = Pick.Best;
        public PagePick pagePick = PagePick.Even;
        public bool neverTest;          // 시험 없이 승인만 한다
        public bool shop = true;        // 상점에서 낙하 시험대 · 내열 토치 · AI 분석기, 이어서 시험 횟수를 산다
        public bool useAi = true;       // AI 분석기가 있으면 업체를 고르기 전에 쓴다
        public bool waitOnScreens;      // 걷는 방: 독립 화면(S02~S06)마다 멈추고 go 가 켜지면 넘어간다 (화면을 찍어 보려고)
        public int dropOvers = 1;       // 낙하 시험마다 처음 이만큼은 띠를 넘겨 뗀다 (넘김 금 · 시도 하나 — 3이면 시험 실패)
        public int dropShorts;          // 낙하 시험마다 (넘기기 전에) 처음 이만큼은 띠보다 낮게(60 cm 쯤) 뗀다 ("툭" · 시도 하나 — 11/06 T-053. 넘김과 합쳐 3이면 시험 실패)
        public float pressRate = PressTest.Target;     // 압착 핸들 빠르기 (바퀴/초). 0.85 넘게 주면 과부하
        public bool heatFollow = true;  // 끄면 내열 구역을 따라가지 않아 가스가 떨어진다 (시도 실패). 불을 붙일 때(구역 상자에 들이기 — 11/06)까지는 따라간다
        public float labActual;         // 0 이 아니면 낙하·내열 요청서에서 고른 업체의 실제 성능을 기준의 이 배로 바꾼다 (미달 모습 확인용: 0.75 → 깨짐·탐)
        public string shotDir;          // 정해 두면 장면마다 화면을 찍는다 (P01 묶음 · 시험 중 2.5초 · 판정 · 결과 동작 · 시험 실패 말풍선) — 예 "Temp/Shots"
        public bool go;
        public bool done;
        public readonly StringBuilder Log = new StringBuilder();

        PressLabGame game;
        RoomGame room;
        int overs, shorts, shots;
        float testT = -1;
        bool letGo;
        readonly System.Collections.Generic.HashSet<Round> gaveUp = new System.Collections.Generic.HashSet<Round>();   // 시험 실패한 요청서는 다시 시험하지 않는다
        readonly System.Collections.Generic.HashSet<Bundle> shotBundle = new System.Collections.Generic.HashSet<Bundle>();
        readonly System.Collections.Generic.HashSet<(RequestResult, bool)> shotDoc = new System.Collections.Generic.HashSet<(RequestResult, bool)>();     // 찍은 판정서(false) · 요청서 결과(true)

        void Start()
        {
            room = GetComponent<RoomGame>();
            if (room != null)
            {
                for (var i = 0; i < 3; i++)
                {
                    var t = room.LabRoomOf(i).Test;
                    var name = Labs.Names[i];
                    var key = i;
                    t.Judged += (pass, cap) =>
                    {
                        Log.Append($"[{name} {(pass ? "합격" : "불합격")} · {cap}] ");
                        Shot($"lab{key}_{(pass ? "pass" : "fail")}_stamp", 0.3f);
                        Shot($"lab{key}_{(pass ? "pass" : "fail")}_mood", 1.6f);
                    };
                    t.GaveUp += _ =>
                    {
                        Log.Append($"[{name} 시험 실패 · 시도 {t.Used}] ");
                        gaveUp.Add(room.ActiveLab.CurrentRound);
                        Shot($"lab{key}_gaveup_mood", 1.2f);
                        Shot($"lab{key}_gaveup_bubble", 3.1f);
                    };
                }
                StartCoroutine(RunRoom());
                return;
            }
            game = GetComponent<PressLabGame>();
            StartCoroutine(Run());
        }

        void Shot(string name, float delay)
        {
            if (!string.IsNullOrEmpty(shotDir)) StartCoroutine(ShotLater($"{shots++:00}_{name}", delay));
        }

        IEnumerator ShotLater(string name, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            System.IO.Directory.CreateDirectory(shotDir);
            ScreenCapture.CaptureScreenshot($"{shotDir}/{name}.png");
            Log.Append($"(찍음 {name}) ");
        }

        // 시험 중 손동작 (매 프레임)
        void Drive(LabRoom lab)
        {
            switch (lab.Test)
            {
                case PressTest p:
                    p.Turn(Mathf.PI * 2 * pressRate * Time.unscaledDeltaTime);
                    break;
                case DropTest d:
                    if (!d.CanPull) { lab.SetPull(false); letGo = false; break; }
                    if (letGo) { if (!d.Pulling) letGo = false; break; }     // 손을 뗀 것을 시험이 받을 때까지 기다린다
                    if (!d.Pulling) { lab.SetPull(true); break; }
                    var low = shorts < dropShorts;
                    var over = !low && overs < dropOvers;
                    var release = low ? d.HeightCm >= 60 : over ? d.HeightCm > DropTest.SpecCm + DropTest.TolCm + 4 : d.InBand;
                    if (release) { lab.SetPull(false); letGo = true; if (low) shorts++; else if (over) overs++; }
                    break;
                case HeatTest h:
                    var diff = (heatFollow || !h.Burning ? h.ZoneAngle : 30) - h.AimAngle;
                    lab.SetAimInput(Mathf.Abs(diff) < 1.5f ? 0 : diff > 0 ? 1 : -1);
                    break;
            }
        }

        // 걷는 방 한 판: 아침 브리핑 → [사무실 요청서 → 그 실험실에서 업체 선정 → 시험 또는 시험 없이 승인 → 판정 → 사무실 결과] → 정산 → 상점 → … → 엔딩·인사위원회
        IEnumerator RunRoom()
        {
            // 끝없이 돌지 않게 세는 수는 시험 밖 걸음(0.15초씩)만 센다 — 시험 중 매 프레임까지 세면 에디터가 빠를 때(수백 fps) 한 판이 끝나기 전에 멈춘다
            var guard = 0;
            while (guard < 20000)
            {
                var testing = room.Where == RoomGame.Place.Lab && room.ActiveLab.CurrentPhase == LabRoom.Phase.Test;
                if (testing)
                {
                    if (testT < 0) { testT = 0; Shot($"lab{room.ActiveLab.Lab}_testing", 2.5f); }
                    Drive(room.ActiveLab);
                    yield return null;
                    continue;
                }
                guard++;
                testT = -1;
                yield return new WaitForSecondsRealtime(0.15f);
                if (room.Busy || room.Paused) continue;
                if (room.Training)
                {
                    // 찍을 때는 0일차 판정서 · 요청서 결과도 도장이 다 찍힌 뒤 한 장 찍고 넘긴다 (대화창 위로 올린 자리 — 종이 문서 겹쳐 보기, T-059)
                    var doc = room.Hud.VerdictOpen ? (bool?)false : room.Hud.ResultOpen ? true : null;
                    if (doc.HasValue && !string.IsNullOrEmpty(shotDir) && shotDoc.Add((room.Last, doc.Value)))
                    {
                        Shot(doc.Value ? "d0_p04" : "d0_p03", 1.0f);
                        yield return new WaitForSecondsRealtime(1.4f);
                        continue;
                    }
                    DriveTraining();
                    continue;
                }
                var c = room.Career;
                var hud = room.Hud;
                switch (room.Where)
                {
                    case RoomGame.Place.Day:
                        if (waitOnScreens)
                        {
                            if (!go) continue;
                            go = false;
                        }
                        switch (room.Showing)
                        {
                            case RoomGame.DayScreen.Title:
                                Log.Append(training ? "[타이틀] 시작 → 0일차 연수\n" : "[타이틀] 연수 건너뛰기 → 1일차\n");
                                if (training) room.StartGame();
                                else room.SkipTraining();
                                break;
                            case RoomGame.DayScreen.Briefing:
                                Log.Append($"[{c.Day}일차 아침] 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee} 사고 {room.News.Count}건{string.Concat(room.News.Select(a => $" ({a.Item}{(a.Urgent ? " 긴급" : "")} −{a.Points}점)"))} (쪽 {room.NewsPage + 1})\n");
                                room.DayPrimary();
                                break;
                            case RoomGame.DayScreen.Settlement:
                                Log.Append($"[{c.Day}일차 정산] 처리 {c.Today.Lines.Count} 수입 {c.Today.Income} 재공고 {c.Today.ReTender} 회수 {c.Today.Clawback} 직급 {c.Rank} 경고 {c.Warnings}\n");
                                room.DayPrimary();
                                break;
                            case RoomGame.DayScreen.Shop:
                                var buy = !c.DropOwned && c.Fee >= Career.DropPrice ? Gear.Drop
                                    : !c.HeatOwned && c.Fee >= Career.HeatPrice ? Gear.Heat
                                    : !c.AiOwned && c.Fee >= Career.AiPrice ? Gear.Ai : Gear.Tests;
                                room.PickGear(buy);
                                if (shop && room.BuyGear()) Log.Append($"  [상점] {buy} 구입 → 시험 {c.TestsPerDay}회 AI {c.AiOwned} 수수료 {c.Fee}\n");
                                else room.DayPrimary();
                                break;
                            default:
                                Log.Append($"[끝: {room.Showing}] {c.Day}일차, 직급 {c.Rank}, 점수 {c.Score}, 처리 {c.Processed} 계약 {c.Contracts} 적발 {c.Caught} 감사 {c.Audits} 사고 {c.Accidents} 수수료 {c.Fee}\n");
                                done = true;
                                yield break;
                        }
                        break;

                    case RoomGame.Place.Office:
                        if (hud.RequestOpen && room.Picking)
                        {
                            // 찍을 때는 묶음이 다 내려온 뒤 한 장 찍고 고른다
                            if (!string.IsNullOrEmpty(shotDir) && shotBundle.Add(room.Bundle))
                            {
                                Shot($"p01_{c.Day}-{c.RequestInDay}", 0.4f);
                                yield return new WaitForSecondsRealtime(0.7f);
                                break;
                            }
                            PickPage();
                        }
                        else if (hud.RequestOpen) room.CloseRequest();
                        else if (hud.ResultOpen)
                        {
                            // 찍을 때는 도장이 다 찍힌 뒤 한 장 찍고 넘긴다 (P04 — 종이 문서 겹쳐 보기, T-059)
                            if (!string.IsNullOrEmpty(shotDir) && shotDoc.Add((room.Last, true)))
                            {
                                Shot($"p04_{c.Day}-{c.RequestInDay}", 1.0f);
                                yield return new WaitForSecondsRealtime(1.4f);
                                break;
                            }
                            room.ConfirmResult();
                        }
                        else if (room.Now == RoomGame.Step.Ringing) room.Office.UseNow(OfficeRoom.Spot.Fax);
                        else if (room.Now == RoomGame.Step.ToLab) room.Office.UseNow(OfficeRoom.Spot.Door0 + room.Lab);
                        break;

                    case RoomGame.Place.Lab:
                    {
                        var lab = room.ActiveLab;
                        if (hud.VerdictOpen)
                        {
                            // 찍을 때는 도장이 다 찍힌 뒤 한 장 찍고 넘긴다 (P03 — 종이 문서 겹쳐 보기, T-059)
                            if (!string.IsNullOrEmpty(shotDir) && shotDoc.Add((room.Last, false)))
                            {
                                Shot($"p03_{c.Day}-{c.RequestInDay}", 1.0f);
                                yield return new WaitForSecondsRealtime(1.4f);
                                break;
                            }
                            Log.Append($"→ {room.Last.Verdict.Title} {room.Last.ScoreDelta:+0;-0;0}점 [{string.Join(" / ", room.Last.Verdict.Lines.Where(l => !l.Fee).Select(l => l.Text + (l.Points.HasValue ? $" {l.Points:+0;-0}" : "")))}] 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee}\n");
                            room.VerdictNext();
                            break;
                        }
                        var r = lab.CurrentRound;
                        var test = !neverTest && c.TestsLeft > 0 && !gaveUp.Contains(r);
                        switch (lab.CurrentPhase)
                        {
                            case LabRoom.Phase.Walk:
                                overs = 0;
                                shorts = 0;
                                lab.UseNow(r.Chosen == null || !test ? LabRoom.Spot.Clipboard : LabRoom.Spot.Equip);
                                break;
                            case LabRoom.Phase.Clipboard:
                                if (r.Chosen == null)
                                {
                                    if (useAi && c.AiOwned && c.AiUses > 0 && pick == Pick.Best) { lab.UseAi(); Log.Append("(AI) "); }
                                    var target = pick == Pick.Best ? r.BestEligible() : r.Vendors.Find(v => r.IssuesOf(v).Count > 0) ?? r.BestEligible();
                                    Log.Append($"  {c.Day}-{c.RequestInDay} {r.Spec.Key}({Labs.Names[lab.Lab]}):{target.Name}({target.Role}, 실제 {target.Breaking:F1}) ");
                                    if (labActual > 0 && lab.Lab != Labs.Press) target.Breaking = r.Spec.R * labActual;
                                    lab.ChooseVendor(r.Vendors.IndexOf(target));
                                }
                                else if (test) lab.CloseClipboard();
                                else
                                {
                                    Log.Append($"시험 없이 승인(불량 {(r.ChosenDefective ? "예" : "아니오")}) ");
                                    lab.ApproveWithoutTest();
                                }
                                break;
                            case LabRoom.Phase.Done:
                                lab.UseNow(LabRoom.Spot.Door);
                                break;
                        }
                        break;
                    }
                }
            }
            Log.Append("[중단: 너무 오래 걸림]\n");
            done = true;
        }

        // 묶음에서 한 장 맡기 (GameDesign 3.11 · 3.12). (가) Even: 맡을 수 있는 장 중 이 판에서 덜 맡은 실험실의 장, 같으면 예상 수수료가 큰 장 —
        // 장비를 산 뒤에는 낙하·내열 장을 번갈아 골라 한 판에 세 시험을 모두 쓴다. (나) MaxFee: 맡을 수 있는 장 중 예상 수수료가 가장 큰 장.
        // 묶음 구성(실험실 · 품목 · 위험 · 긴급 · 단서 · 불량 · 잠김)을 기록에 남긴다
        readonly int[] labTaken = new int[3];

        void PickPage()
        {
            var b = room.Bundle;
            var c = room.Career;
            var best = -1;
            for (var i = 0; i < b.Pages.Length; i++)
            {
                if (room.PageLocked(i)) continue;
                if (best < 0) { best = i; continue; }
                long fee = Rules.ExpectedFee(b.Pages[i]), bestFee = Rules.ExpectedFee(b.Pages[best]);
                if (pagePick == PagePick.MaxFee || (pagePick == PagePick.TestFirst && c.TestsLeft > 0)) { if (fee > bestFee) best = i; continue; }
                if (pagePick == PagePick.TestFirst)
                {
                    int few = Rules.FewRecordCount(b.Pages[i]), bestFew = Rules.FewRecordCount(b.Pages[best]);
                    int low = Rules.LowestPercent(b.Pages[i]), bestLow = Rules.LowestPercent(b.Pages[best]);
                    if (few < bestFew || (few == bestFew && (low > bestLow || (low == bestLow && fee > bestFee)))) best = i;
                    continue;
                }
                int lab = b.Pages[i].Spec.Lab, bestLab = b.Pages[best].Spec.Lab;
                if (labTaken[lab] < labTaken[bestLab] || (labTaken[lab] == labTaken[bestLab] && fee > bestFee)) best = i;
            }
            labTaken[b.Pages[best].Spec.Lab]++;
            Log.Append($"  [묶음 {c.Day}-{c.RequestInDay}] {string.Join(" · ", b.Pages.Select((p, i) => Page(p, room.PageLocked(i))))} → {best + 1}장\n");
            room.SelectPage(best);
            room.TakePage();
        }

        static string Page(Round p, bool locked) =>
            $"{Labs.Names[p.Spec.Lab]} {p.Spec.Short} {Rules.RiskOf(p.Risk).Name}{(p.Urgent ? " 긴급" : "")} 약{Rules.ExpectedFee(p) / 1000}천 " +
            $"최저{Rules.LowestPercent(p)}% 실적적음{Rules.FewRecordCount(p)} [{string.Join(",", p.Vendors.Select(v => v.Role))}]{(p.BestEligible() != null && p.BestEligible().Breaking < p.Spec.R ? " 불량" : "")}{(locked ? "(잠김)" : "")}";

        string lastLine;

        // 0일차 연수 한 걸음: 그 줄이 시키는 입력을 한다 (넘기는 줄은 대화창 누르기 — 글자를 다 보인 뒤 다음 줄). 걷지 않고 물건 앞으로 옮겨 쓴다 (UseNow).
        // 낙하 시험 손동작은 위의 Drive 가 한다 (dropOvers 를 3 으로 두면 띠를 세 번 넘겨 깨지는 갈래, dropShorts 를 3 으로 두면 세 번 낮게 놓치는 갈래를 지나간다)
        void DriveTraining()
        {
            var t = room.Tutorial;
            var line = t.Current;
            if (line.Id != lastLine)
            {
                lastLine = line.Id;
                Log.Append($"[0일차 {(t.Retrying ? "갈래" : (t.Index + 1).ToString())} {line.Id}] ");
                Shot($"d0_{line.Id}", 0.6f);
            }
            var lab = room.ActiveLab;
            switch (line.Need)
            {
                case DayZero.Need.Next:
                case DayZero.Need.Finish:
                    if (line.Need == DayZero.Need.Finish && !t.Typing) Log.Append("→ 1일차로\n");
                    t.PressNext();
                    break;
                case DayZero.Need.NearFax:
                case DayZero.Need.UseFax: room.Office.UseNow(OfficeRoom.Spot.Fax); break;
                case DayZero.Need.Flip: room.TurnPage(1); break;                // 묶음 넘기기 (11/05)
                case DayZero.Need.Take:                                          // 안전모 장으로 돌아와 맡기
                    if (room.Page != Campaign.PracticeTake) room.SelectPage(Campaign.PracticeTake);
                    else room.TakePage();
                    break;
                case DayZero.Need.CloseRequest: room.CloseRequest(); break;
                case DayZero.Need.EnterLab: room.Office.UseNow(OfficeRoom.Spot.Door0 + room.Lab); break;
                case DayZero.Need.UseClip: lab.UseNow(LabRoom.Spot.Clipboard); break;
                case DayZero.Need.Pick:
                    var r = lab.CurrentRound;
                    var target = pick == Pick.Best ? r.BestEligible() : r.Vendors[0];
                    Log.Append($"({target.Name}) ");
                    lab.ChooseVendor(r.Vendors.IndexOf(target));
                    break;
                case DayZero.Need.TestButton: lab.TestFromClipboard(); break;
                case DayZero.Need.UseEquip: lab.UseNow(LabRoom.Spot.Equip); break;
                case DayZero.Need.CloseVerdict:
                    Log.Append($"→ {room.Last.Verdict.Title} {room.Last.ScoreDelta:+0;-0}점 (쌓이지 않음: 점수 {room.Career.Score} 경고 {room.Career.Warnings} 수수료 {room.Career.Fee} 남은 시험 {room.Career.TestsLeft}) ");
                    room.VerdictNext();
                    break;
                case DayZero.Need.EnterOffice: lab.UseNow(LabRoom.Spot.Door); break;
                case DayZero.Need.CloseResult: room.ConfirmResult(); break;
            }
        }

        IEnumerator Run()
        {
            var guard = 0;
            while (guard++ < 2000)
            {
                yield return new WaitForSecondsRealtime(0.15f);
                var c = game.Career;
                switch (game.CurrentPhase)
                {
                    case PressLabGame.Phase.Briefing:
                        Log.Append($"[{c.Day}일차 아침] 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee} 사고 누적 {c.Accidents}\n");
                        game.PressPrimary();
                        break;

                    case PressLabGame.Phase.Select:
                    {
                        var r = game.CurrentRound;
                        if (c.AiOwned && c.AiUses > 0 && pick == Pick.Best) { game.UseAi(); Log.Append("(AI) "); }
                        var target = pick == Pick.Best ? r.BestEligible() : r.Vendors.Find(v => r.IssuesOf(v).Count > 0) ?? r.BestEligible();
                        var i = r.Vendors.IndexOf(target);
                        Log.Append($"  {c.Day}-{c.RequestInDay} {r.Spec.Key}: {target.Name}({target.Role}) ");
                        game.ChooseVendor(i);
                        break;
                    }

                    case PressLabGame.Phase.Choose:
                        if (!neverTest && c.TestsLeft > 0) game.ChoosePress();
                        else
                        {
                            Log.Append($"시험 없이 승인(불량 {(game.CurrentRound.ChosenDefective ? "예" : "아니오")}) ");
                            game.ApproveWithoutTest();
                        }
                        break;

                    case PressLabGame.Phase.Test:
                        game.SetHolding(true);
                        if (game.Test.CanFinish && game.Test.Current == PressTest.State.Broken)
                        {
                            yield return new WaitForSecondsRealtime(0.6f);
                            game.SetHolding(false);
                            Log.Append($"시험 {(game.Test.Passed ? "합격" : "불합격")} ");
                            game.FinishTest();
                        }
                        break;

                    case PressLabGame.Phase.Result:
                        Log.Append($"→ 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee}\n");
                        game.AfterResult();
                        break;

                    case PressLabGame.Phase.Settlement:
                        Log.Append($"[{c.Day}일차 정산] 수입 {c.Today.Income} 재공고 {c.Today.ReTender} 직급 {c.Rank}\n");
                        game.PressPrimary();
                        break;

                    case PressLabGame.Phase.Shop:
                        if (shop && (game.Buy(PressLabGame.ShopItem.AiAnalyzer) || game.Buy(PressLabGame.ShopItem.ExtraTest)))
                            Log.Append($"  [상점] 구입 → 시험 {c.TestsPerDay}회 AI {c.AiOwned} 수수료 {c.Fee}\n");
                        else game.LeaveShop();
                        break;

                    case PressLabGame.Phase.Ending:
                    case PressLabGame.Phase.Committee:
                        Log.Append($"[끝: {game.CurrentPhase}] {c.Day}일차, 직급 {c.Rank}, 점수 {c.Score}, 처리 {c.Processed} 계약 {c.Contracts} 적발 {c.Caught} 감사 {c.Audits} 수수료 {c.Fee}\n");
                        done = true;
                        yield break;
                }
            }
            Log.Append("[중단: 너무 오래 걸림]\n");
            done = true;
        }
    }
}
#endif
