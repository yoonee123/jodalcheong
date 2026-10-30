#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Text;
using Jodal.PressLab.Room;
using UnityEngine;

namespace Jodal.PressLab.Dev
{
    // 시험용 자동 플레이. 에디터나 개발 빌드에서 Game 오브젝트에 붙이면 공개 메서드만으로 한 판을 끝까지 몬다.
    // 옛 한 화면 씬(PressLabGame)과 걷는 방 씬(RoomGame) 둘 다 쓴다. 걷는 방에서는 걷지 않고 물건 앞으로 옮겨 바로 쓴다(UseNow).
    // 사람이 누르는 것처럼 실제 프레임을 기다리며 누르고 있기 때문에 한 건에 몇 초 걸린다. 씬에는 넣지 않는다.
    public sealed class AutoPilot : MonoBehaviour
    {
        public enum Pick { Best, Trap }

        public Pick pick = Pick.Best;
        public bool neverTest;          // 시험 없이 승인만 한다
        public bool shop = true;        // 상점에서 AI 분석기, 이어서 시험 횟수를 산다
        public bool useAi = true;       // AI 분석기가 있으면 업체를 고르기 전에 쓴다
        public bool waitOnScreens;      // 걷는 방: 독립 화면(S02~S06)마다 멈추고 go 가 켜지면 넘어간다 (화면을 찍어 보려고)
        public bool go;
        public bool done;
        public readonly StringBuilder Log = new StringBuilder();

        PressLabGame game;
        RoomGame room;

        void Start()
        {
            room = GetComponent<RoomGame>();
            if (room != null) { StartCoroutine(RunRoom()); return; }
            game = GetComponent<PressLabGame>();
            StartCoroutine(Run());
        }

        // 걷는 방 한 판: 아침 브리핑 → [사무실 요청서 → 압착실 업체 선정 → 시험 또는 시험 없이 승인 → 판정 → 사무실 결과] → 정산 → 상점 → … → 엔딩·인사위원회
        IEnumerator RunRoom()
        {
            var guard = 0;
            while (guard++ < 6000)
            {
                yield return new WaitForSecondsRealtime(0.15f);
                if (room.Busy) continue;
                var c = room.Career;
                var hud = room.Hud;
                var press = room.Press;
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
                            case RoomGame.DayScreen.Briefing:
                                Log.Append($"[{c.Day}일차 아침] 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee} 사고 {room.News.Count}건 (쪽 {room.NewsPage + 1})\n");
                                room.DayPrimary();
                                break;
                            case RoomGame.DayScreen.Settlement:
                                Log.Append($"[{c.Day}일차 정산] 처리 {c.Today.Lines.Count} 수입 {c.Today.Income} 재공고 {c.Today.ReTender} 회수 {c.Today.Clawback} 직급 {c.Rank} 경고 {c.Warnings}\n");
                                room.DayPrimary();
                                break;
                            case RoomGame.DayScreen.Shop:
                                var buy = !c.AiOwned && c.Fee >= Career.AiPrice ? Gear.Ai : Gear.Tests;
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
                        if (hud.RequestOpen) room.CloseRequest();
                        else if (hud.ResultOpen) room.ConfirmResult();
                        else if (room.Now == RoomGame.Step.Ringing) room.Office.UseNow(OfficeRoom.Spot.Fax);
                        else if (room.Now == RoomGame.Step.ToLab) room.Office.UseNow(OfficeRoom.Spot.Door0 + room.Lab);
                        break;

                    case RoomGame.Place.Press:
                    {
                        if (hud.VerdictOpen)
                        {
                            press.SetHolding(false);
                            Log.Append($"→ {room.Last.Verdict.Title} 점수 {c.Score} 경고 {c.Warnings} 수수료 {c.Fee}\n");
                            room.VerdictNext();
                            break;
                        }
                        var r = press.CurrentRound;
                        var test = !neverTest && c.TestsLeft > 0;
                        switch (press.CurrentPhase)
                        {
                            case PressRoom.Phase.Walk:
                                press.UseNow(r.Chosen == null || !test ? PressRoom.Spot.Clipboard : PressRoom.Spot.Press);
                                break;
                            case PressRoom.Phase.Clipboard:
                                if (r.Chosen == null)
                                {
                                    if (useAi && c.AiOwned && c.AiUses > 0 && pick == Pick.Best) { press.UseAi(); Log.Append("(AI) "); }
                                    var target = pick == Pick.Best ? r.BestEligible() : r.Vendors.Find(v => r.IssuesOf(v).Count > 0) ?? r.BestEligible();
                                    Log.Append($"  {c.Day}-{c.RequestInDay} {r.Spec.Key}: {target.Name}({target.Role}) ");
                                    press.ChooseVendor(r.Vendors.IndexOf(target));
                                }
                                else if (test) press.CloseClipboard();
                                else
                                {
                                    Log.Append($"시험 없이 승인(불량 {(r.ChosenDefective ? "예" : "아니오")}) ");
                                    press.ApproveWithoutTest();
                                }
                                break;
                            case PressRoom.Phase.Test:
                                press.SetHolding(true);
                                break;
                            case PressRoom.Phase.Done:
                                press.SetHolding(false);
                                press.UseNow(PressRoom.Spot.Door);
                                break;
                        }
                        break;
                    }
                }
            }
            Log.Append("[중단: 너무 오래 걸림]\n");
            done = true;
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
