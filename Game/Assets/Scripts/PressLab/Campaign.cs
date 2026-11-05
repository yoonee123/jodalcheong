using System;
using System.Collections.Generic;
using System.Linq;

namespace Jodal.PressLab
{
    // 하루 진행표 한 줄 (GameDesign 5.1). 요청 수·시험 횟수·업체 배치는 초기값이다.
    public sealed class DayPlan
    {
        public int Day;
        public string Title;
        public string[] Intro;          // 옛 한 화면 씬의 아침 브리핑: 오늘 새로 나오는 규칙·함정
        // 걷는 방의 아침 브리핑(S02) 유의사항: 새 함정을 직접 말하지 않는 귀띔 한 줄 (GameDesign 5.1, 시안 문구 초기안).
        // 핵심 문구는 <b>…</b> 로 감싼다 — 그 부분만 굵은 본문 글꼴로 그려진다(크기·글꼴 계열은 본문 그대로, GameDesign 3.12 T-049)
        public string Hint;
        public int Requests;            // 그날 맡는 건수
        public int[][] Bundles;         // 팩스 한 번에 오는 요청서 3장의 실험실 (Labs). 그날 k번째 묶음 — 모자라면 마지막 줄을 되풀이한다
        public SampleSpec First;        // 그날 첫 묶음의 첫 장 품목 (1일차 레미콘 — 아침 일보의 "급히 필요" 기사, GameDesign 3.8). null 이면 정하지 않는다
        // 그날 k번째 묶음 업체 배치의 바탕 (5.1 T-013 배치). 함정 수는 장마다 위험이 정하고, 이 배치의 함정은 둘째 함정·낮음의 함정 하나로 먼저 쓴다
        // (RoundFactory.RolesFor, GameDesign 3.12). null 이면 무작위
        public string[][] Roles;
    }

    // 1~5일차. 팩스가 울릴 때마다 요청서 3장 묶음이 오고 플레이어가 1장을 맡는다 (11/03 사용자 결정 — GameDesign 3.11, T-047).
    // 묶음 구성은 3.11 표(⚠ 초기안): 앞 일차는 압착 위주에 낙하 장이 가끔, 뒤로 갈수록 낙하·내열이 늘어난다. 압착 장은 묶음마다 1장 이상이다
    public static class Campaign
    {
        const int P = Labs.Press, D = Labs.Drop, H = Labs.Heat;

        public const int AiUsesPerDay = 2;      // AI 분석기 하루 사용 횟수 (초기값)

        // 함정(Issue 순서: 하한율·브로커·중대재해·담합)이 처음 나오는 일차 (GameDesign 3.2). 클립보드 체크리스트는 그날까지 나온 것만 보인다
        public static readonly int[] IssueDay = { 1, 2, 3, 4 };

        public static readonly DayPlan[] Days =
        {
            new DayPlan
            {
                Day = 1, Title = "업체 선정과 압착 시험", Requests = 2,
                Intro = new[]
                {
                    "구매요청서의 합격기준을 읽고, 입찰 업체 3곳 중 규칙에 맞는 최저가 업체를 고르세요.",
                    "새 함정 · 너무 싼 입찰가: 예정가격의 84.2%보다 낮게 써낸 업체는 낙찰받을 수 없어요.",
                    "고른 업체의 물품은 유압 프레스로 시험해요. 버튼을 누르고 있으면 가압돼요.",
                    "시험은 하루 2회까지 할 수 있어요. 남은 횟수는 다음 날로 넘어가지 않아요.",
                },
                Hint = "요즘 <b>터무니없이 싼 견적</b>이 자주 들어온다고 하네요. 싸게 사면 다 좋은 걸까요?",
                Bundles = new[] { new[] { P, P, P }, new[] { P, P, D } },
                First = Rules.Concrete,
                Roles = new[]
                {
                    new[] { "honest", "lowball", "honest2" },
                    new[] { "honest", "honest2", "lowball" },
                },
            },
            new DayPlan
            {
                Day = 2, Title = "직접생산 미확인", Requests = 3,
                Intro = new[]
                {
                    "새 함정 · 직접생산 미확인: 생산 방식이 '유통(외부 제품 구매)'인 업체는 공장 없이 남의 제품을 납품하는 입찰브로커일 수 있어요.",
                    "요청서는 3건인데 시험은 2회예요. 한 건은 시험 없이 승인해야 해요.",
                    "시험 없이 승인한 물품이 기준 미달이면 다음 날 아침 사고 소식이 오고, 계약이 취소되며 경고를 받아요.",
                },
                Hint = "어디서 만들었는지 모를 물건이 섞여 들어온다는 얘기가 돌아요. <b>업체가 직접 만드는지</b> 궁금해지네요.",
                Bundles = new[] { new[] { P, P, D }, new[] { P, P, H }, new[] { P, P, D } },     // 압착 2 + 낙하 또는 내열 1 (묶음마다 번갈아)
                Roles = new[]
                {
                    new[] { "honest", "broker", "lowball" },
                    new[] { "honest", "broker", "honest2" },
                    new[] { "honest", "lowball", "broker" },
                },
            },
            new DayPlan
            {
                Day = 3, Title = "중대재해 이력", Requests = 3,
                Intro = new[]
                {
                    "새 함정 · 중대재해 이력: 가격과 성능이 좋아 보여도 중대재해를 낸 업체는 고를 수 없어요.",
                },
                Hint = "값도 싸고 성능도 좋은 업체가 있다면, <b>서류 끝 칸까지</b> 한 번 더 읽어 보래요.",
                Bundles = new[] { new[] { P, P, D }, new[] { P, D, H }, new[] { P, P, H } },
                Roles = new[]
                {
                    new[] { "honest", "accident", "lowball" },
                    new[] { "honest", "accident", "broker" },
                    new[] { "honest", "accident", "honest2" },
                },
            },
            new DayPlan
            {
                Day = 4, Title = "담합", Requests = 3,
                Intro = new[]
                {
                    "새 함정 · 담합: 같은 컴퓨터로 입찰하고 입찰가가 거의 같은 두 업체는 서로 짰다고 의심해요.",
                },
                Hint = "<b>입찰가가 이상하리만큼 비슷한 업체들</b>이 있다는 말이 돌아요.",
                Bundles = new[] { new[] { P, D, H } },
                Roles = new[]
                {
                    new[] { "honest", "colludeA", "colludeB" },
                    new[] { "honest", "accident", "broker" },
                    new[] { "honest", "colludeA", "colludeB" },
                },
            },
            new DayPlan
            {
                Day = 5, Title = "종합", Requests = 4,
                Intro = new[]
                {
                    "마지막 날이에요. 지금까지 나온 함정이 모두 섞여 나와요.",
                },
                Hint = "마지막 날이에요. 지금까지 본 <b>수상한 점이 한꺼번에</b> 섞여 올지도 몰라요.",
                Bundles = new[] { new[] { P, D, H } },
            },
        };

        public static int LastDay => Days.Length;

        // 0일차 품질검사 연수 (GameDesign 3.10, T-045): 요청서 한 건 — 안전모 100개 · 낙하실. 업체 셋 모두 함정 없음(직접생산 · 중대재해 없음 · 컴퓨터 다름,
        // 입찰가 84.2% 이상)이고 실제 성능이 기준 이상이라 결과는 늘 합격이다. 값은 디자인 시안 4판 D0 그대로 (모두 예시 — 보고 6장)
        public static readonly SampleSpec PracticeHelmet = new SampleSpec
        {
            Key = "helmet-practice",
            Lab = Labs.Drop,
            Buy = "안전모 · 일반 작업용",
            Qty = "100개",
            Budget = 3_000_000,
            Agency = Rules.Helmet.Agency,
            Name = Rules.Helmet.Name,
            Size = Rules.Helmet.Size,
            Test = Rules.Helmet.Test,
            R = 100,
            Criterion = "100 cm 낙하에 깨짐·금 없음",      // 다른 안전모와 같은 한 줄 꼴 (11/05 브레인 결정 — 전 "100 cm에서 떨어뜨려 깨짐·금 없음")
            VendorNames = new[] { "튼튼안전", "한빛보호구", "다솜세이프" },
            Short = Rules.Helmet.Short,
            NewsTitle = Rules.Helmet.NewsTitle, NewsSub = Rules.Helmet.NewsSub, NewsBody = Rules.Helmet.NewsBody,
            GoodTitle = Rules.Helmet.GoodTitle, GoodSub = Rules.Helmet.GoodSub, GoodBody = Rules.Helmet.GoodBody,
        };

        // 0일차도 요청서 3장 묶음으로 온다 (11/05 사용자 "안내가 다 0일차에서 진행됐으면" → 브레인 결정, GameDesign 3.10): 맡을 장은 안전모 하나(첫 장),
        // 나머지 둘은 고르기 · 단서 · 긴급을 보여 주는 장이라 맡을 수 없다 (RoomGame.TakePage — 대화창이 흔들린다). 맡는 건수는 1건
        public static readonly DayPlan Practice = new DayPlan
        {
            Day = 0, Title = "품질검사 연수", Requests = 1, Hint = "",
        };

        public const int PracticeTake = 0;      // 0일차 묶음에서 맡을 장 (안전모)

        // 0일차 묶음: ① 안전모 — 위험 낮음, 맡을 장(값은 디자인 시안 4판 그대로) ② 보도블록 — 위험 높음, 나쁜 단서(최저 79% · 실적 10건 미만 2곳)
        // ③ 레미콘 — 긴급(위험 보통). ②③ 은 보여 주기만 해 업체 값은 예시다 (통합 초기안 ⚠)
        public static Round[] PracticeBundle() => new[] { PracticeRound(), PracticeBlock(), PracticeConcrete() };

        static Vendor V(string role, string name, long bid, long budget, float claim, float breaking, int record, string pc) => new Vendor
        {
            Role = role, Name = name, Bid = bid, Rate = bid / (double)budget,
            Claim = claim, Breaking = breaking, Record = record, Terminal = pc,
        };

        // 0일차의 맡는 요청서 (최저가는 다솜세이프 — 다른 곳을 골라도 판정서 이유 줄이 "더 싼 적격 업체"를 알려 준다)
        public static Round PracticeRound()
        {
            var b = PracticeHelmet.Budget;
            return new Round
            {
                Number = 1,
                Risk = Risk.Low,
                Spec = PracticeHelmet,
                Vendors = new List<Vendor>
                {
                    V("honest", "튼튼안전", 2_760_000, b, 120, 120, 14, "PC-4D21"),
                    V("honest", "한빛보호구", 2_835_000, b, 110, 110, 21, "PC-8A03"),
                    V("honest", "다솜세이프", 2_694_000, b, 105, 105, 9, "PC-1C7F"),
                },
                DocNo = "No. QA-2026-0001",
            };
        }

        static Round PracticeBlock()
        {
            var s = Rules.Block;
            var broker = V("broker", "새벽콘크리트", 34_320_000, s.Budget, s.R * 1.25f, s.R * 0.9f, 2, "PC-6B12");
            broker.Factory = false;
            return new Round
            {
                Number = 1,
                Risk = Risk.High,
                Spec = s,
                Vendors = new List<Vendor>
                {
                    V("honest", "다온블록", 33_930_000, s.Budget, s.R * 1.12f, s.R * 1.1f, 14, "PC-2E40"),
                    V("lowball", "한결건자재", 30_810_000, s.Budget, s.R * 1.3f, s.R * 0.8f, 3, "PC-9A77"),
                    broker,
                },
                DocNo = "No. QA-2026-0002",
            };
        }

        static Round PracticeConcrete()
        {
            var s = Rules.Concrete;
            var accident = V("accident", "누리건자재", 24_150_000, s.Budget, s.R * 1.15f, s.R * 1.2f, 31, "PC-3C58");
            accident.Accident = true;
            accident.AccidentMonth = 5;
            return new Round
            {
                Number = 1,
                Risk = Risk.Mid,
                Urgent = true,
                Spec = s,
                Vendors = new List<Vendor>
                {
                    V("honest", "가람레미콘", 24_564_000, s.Budget, s.R * 1.1f, s.R * 1.15f, 18, "PC-7D04"),
                    V("honest2", "동해산업", 25_668_000, s.Budget, s.R * 1.12f, s.R * 1.2f, 25, "PC-5F19"),
                    accident,
                },
                DocNo = "No. QA-2026-0003",
            };
        }

        public static DayPlan Plan(int day) => day <= 0 ? Practice : Days[Math.Min(day, Days.Length) - 1];

        public static int TotalRequests => Days.Sum(d => d.Requests);
    }

    // 팩스 한 번에 오는 요청서 묶음 (GameDesign 3.11): 플레이어가 한 장을 맡고, 나머지 두 장은 다른 팀이 맡는다 (사라진다, 불이익 없음).
    // 세 장은 위험이 서로 다르고(3.12 — 함정 수 · 불량 확률 · 수수료), 그날 긴급 장이 섞이는 묶음도 있다. 0일차 묶음은 정해 둔 세 장이다 (Campaign.PracticeBundle)
    public sealed class Bundle
    {
        public Round[] Pages;
        public Round Taken;     // 맡은 장 (고르는 동안 null)
    }

    // 요청서 한 건의 판정 (하루 정산 처리 내역의 도장). Cancel 은 시험 없이 승인한 계약이 사고로 취소된 것
    public enum Outcome { Contract, Reject, Audit, Cancel }

    // 하루 정산 처리 내역 한 줄 (요청서마다)
    public sealed class LedgerLine
    {
        public Round Round;
        public Outcome Outcome;
        public int Points;      // 그 요청서로 실제로 바뀐 평가 점수 (계약이 취소되면 취소까지 더한 값)
    }

    // 하루 정산에 쓰는 그날의 기록
    public sealed class DayLedger
    {
        public int ScoreStart, WarnStart;
        public int Requests, Contracts, Caught, Audits, Untested;
        public long Income;     // 계약 수수료
        public long ReTender;   // 재공고 비용
        public long Clawback;   // 사고로 회수된 수수료 (아침 사고 소식과 5일차 정산의 사고)
        public readonly List<LedgerLine> Lines = new List<LedgerLine>();
    }

    // 시험 없이 통과시킨 불량이 돌아온 사고 소식 한 건 (아침 일보 기사, 5일차는 정산의 일보 오림)
    public sealed class AccidentReport
    {
        public Round Round;
        public string Title, Sub, Body;     // 큰 제목 · 작은 제목 · 본문 (SampleSpec.News*, 긴급 건이면 본문 끝에 UrgentNews 한 줄)
        public string Item, Vendor;         // 계약 취소 칸: 짧은 품목 이름 · 업체
        public bool Urgent;                 // 긴급 요청서였다 (벌점 두 배 — GameDesign 3.12)
        public int Points;      // 실제로 잃은 평가 점수 (그날 받은 점수 + 10, 긴급 건은 + 20. 0 아래로는 내려가지 않는다)
        public long Clawback;   // 회수한 조달수수료
        public int Warnings;    // 이 사고 뒤 경고 수
    }

    // 상점 장비 (S04 칸 순서)와 그 칸의 상태
    public enum Gear { Tests, Ai, Drop, Heat }
    public enum GearState { Buy, Poor, Owned, Soon }

    // 한 판(1~5일차) 동안의 진행 상태: 일차, 평가 점수, 경고, 조달수수료, 누적 기록.
    public sealed class Career
    {
        public const int BaseTests = 2;         // 하루 시험 횟수 (초기값). 정답 업체가 불량일지는 요청서의 위험이 정한다 (Rules.RiskOf — GameDesign 3.12, 전에는 15건 중 4건 고정)
        // 사고 소식 본문 끝에 붙는 긴급 건 한 줄 (GameDesign 3.12, 문구 통합 초기안 ⚠)
        public const string UrgentNews = "긴급 요청 건이라 벌점이 두 배다.";
        // 상점 가격 (초기값, 하루 수입 3건 ≈ 38만 원 기준): 시험 횟수 +1 은 살 때마다 10만 원씩 오른다
        public const long TestPriceBase = 200_000, TestPriceStep = 100_000, AiPrice = 250_000;
        // 낙하 시험대·내열 토치 (초기값, 10/29 브레인 ⚠ 확인 필요). 처음 열리는 상점(1일차 정산 뒤)부터, 어느 것을 먼저 사도 된다. 한 번 사면 계속 쓴다
        public const long DropPrice = 300_000, HeatPrice = 300_000;

        sealed class Pending
        {
            public Round Round;
            public int Points;
            public long Fee;
        }

        readonly Random rng;
        readonly bool pressOnly;    // 옛 한 화면 씬(PressLabGame)은 압착실뿐이라 낙하·내열 장 자리도 압착 품목으로 채운다
        readonly List<Pending> pending = new List<Pending>();
        int urgentBundle = -1;      // 오늘 긴급 장이 섞이는 묶음 (그날 몇 번째 묶음, 0부터. 없으면 −1)

        public int Day { get; private set; }
        public int RequestInDay { get; private set; }   // 오늘 지금 몇 번째 요청서인지 (1부터)
        public int Serial { get; private set; }         // 전체 몇 번째 요청서인지
        public int Score { get; private set; }
        public int Warnings { get; private set; }
        public long Fee { get; private set; }
        public int Processed { get; private set; }
        public int Contracts { get; private set; }
        public int Caught { get; private set; }
        public int Audits { get; private set; }
        public int Accidents { get; private set; }
        public int ExtraTests { get; private set; }     // 상점에서 산 시험 횟수
        public int TestsPerDay => BaseTests + ExtraTests;
        public int TestsLeft { get; private set; }
        public bool AiOwned { get; private set; }
        public int AiUses { get; private set; }
        public bool DropOwned { get; private set; }     // 낙하 시험대 (사면 낙하실 장을 맡을 수 있다 — 잠긴 장이 풀린다)
        public bool HeatOwned { get; private set; }     // 내열 토치
        public long ShopSpent { get; private set; }
        public long TestPrice => TestPriceBase + TestPriceStep * ExtraTests;
        public DayLedger Today { get; private set; } = new DayLedger();
        public DayLedger Yesterday { get; private set; }    // 아침 일보에 쓴다 (1일차는 없다)

        public DayPlan Plan => Campaign.Plan(Day);
        public SampleSpec FirstItem => Plan.First;      // 오늘 첫 묶음의 첫 장 품목 (1일차 아침 일보, GameDesign 3.8)
        // 0일차 연수: 점수·수수료·경고·시험 횟수가 쌓이지 않고, 낙하 시험대를 사기 전이지만 쓸 수 있다 (GameDesign 3.10).
        // 연수가 끝나면 이 기록은 버리고 1일차는 새 Career 로 시작한다 (RoomGame)
        public bool Practice => Day == 0;
        public bool DayDone => RequestInDay >= Plan.Requests;
        public bool LastDay => Day >= Campaign.LastDay;
        public bool Dismissed => Warnings >= 3;
        public string Rank => Rules.RankName(Score);

        public Career(Random rng, bool pressOnly = false)
        {
            this.rng = rng;
            this.pressOnly = pressOnly;
        }

        // 아침: 그날 기록을 새로 열고 시험 횟수를 채운다 (남은 횟수는 넘어가지 않는다). 전날의 사고 소식은 ResolveAccidents 로 따로 받는다.
        // 2일차부터는 그날 묶음 중 하나에 긴급 장이 섞인다 (GameDesign 3.12 ⚠ 하루 1장)
        public void StartDay(int day)
        {
            Day = day;
            RequestInDay = 0;
            TestsLeft = TestsPerDay;
            AiUses = AiOwned ? Campaign.AiUsesPerDay : 0;
            Yesterday = day > 1 ? Today : null;
            Today = new DayLedger { ScoreStart = Score, WarnStart = Warnings };
            urgentBundle = day >= Rules.UrgentFromDay ? rng.Next(Plan.Requests) : -1;
        }

        // 그날 k번째 묶음의 품목 (GameDesign 3.11 묶음 구성표): 압착 장은 압착 품목 셋 중 겹치지 않게, 낙하 장은 안전모, 내열 장은 방화복.
        // 장 순서는 섞되 첫 장은 지금 맡을 수 있는 실험실의 장이다("묶음을 열면 첫 장은 열린 실험실의 장"). 그날 첫 묶음의 첫 장 품목을 정해 둔 날(1일차 레미콘)은 그 품목
        List<SampleSpec> BundleItems(int k)
        {
            var labs = Plan.Bundles[Math.Min(k, Plan.Bundles.Length - 1)];
            var press = RoundFactory.Shuffle(Rules.Catalog.ToList(), rng);
            var first = k == 0 ? Plan.First : null;
            if (first != null && press.Remove(first)) press.Insert(0, first);     // 정해 둔 첫 장은 압착 품목이다
            var p = 0;
            var list = RoundFactory.Shuffle(labs.Select(lab => pressOnly || lab == Labs.Press ? press[p++] : lab == Labs.Drop ? Rules.Helmet : Rules.Jacket).ToList(), rng);
            var front = first != null && list.Contains(first) ? list.IndexOf(first) : list.FindIndex(s => Owns(s.Lab));
            (list[0], list[front]) = (list[front], list[0]);
            return list;
        }

        // 그 실험실 장비가 있는가 (압착 프레스는 처음부터 있다)
        public bool Owns(int lab) => Practice || (lab == Labs.Drop ? DropOwned : lab == Labs.Heat ? HeatOwned : true);

        public bool UseTest()
        {
            if (Practice) return true;      // 연수는 시험 횟수가 줄지 않는다
            if (TestsLeft <= 0) return false;
            TestsLeft--;
            return true;
        }

        public int PendingCount => pending.Count;

        public bool UseAi()
        {
            if (!AiOwned || AiUses <= 0) return false;
            AiUses--;
            return true;
        }

        // 상점: 조달수수료로 장비를 산다. 돈이 모자라거나 이미 있으면 false
        public bool BuyExtraTest()
        {
            var price = TestPrice;
            if (Fee < price) return false;
            Fee -= price;
            ShopSpent += price;
            ExtraTests++;
            return true;
        }

        public bool BuyAi()
        {
            if (AiOwned || Fee < AiPrice) return false;
            Fee -= AiPrice;
            ShopSpent += AiPrice;
            AiOwned = true;
            return true;
        }

        // 낙하 시험대·내열 토치: 한 번 사면 계속 쓴다 (GameDesign 3.7)
        bool BuyLabGear(int lab)
        {
            var price = lab == Labs.Drop ? DropPrice : HeatPrice;
            if (Owns(lab) || Fee < price) return false;
            Fee -= price;
            ShopSpent += price;
            if (lab == Labs.Drop) DropOwned = true; else HeatOwned = true;
            return true;
        }

        // 걷는 방의 상점(S04) 칸: 가격과 상태
        public long PriceOf(Gear g) => g == Gear.Tests ? TestPrice : g == Gear.Ai ? AiPrice : g == Gear.Drop ? DropPrice : HeatPrice;

        public GearState StateOf(Gear g)
        {
            if ((g == Gear.Ai && AiOwned) || (g == Gear.Drop && DropOwned) || (g == Gear.Heat && HeatOwned)) return GearState.Owned;
            return Fee >= PriceOf(g) ? GearState.Buy : GearState.Poor;
        }

        public bool Buy(Gear g) => g == Gear.Tests ? BuyExtraTest() : g == Gear.Ai ? BuyAi() : BuyLabGear(g == Gear.Drop ? Labs.Drop : Labs.Heat);

        // 팩스로 오는 다음 묶음 (GameDesign 3.12): 세 장의 위험은 낮음 · 보통 · 높음이 하나씩(1일차 첫 묶음은 낮음 · 낮음 · 보통 ⚠)이고 장마다 섞는다.
        // 장마다 위험대로 함정 업체를 넣고(RoundFactory.RolesFor — 그날 새 함정은 보통·높음 장에 꼭), 정답 업체가 불량일지도 위험의 확률로 정한다
        // (첫 요청서 — 1일차 첫 건은 불량이 아니다). 오늘 긴급이 섞이는 묶음이면 맡을 수 있는 장 하나가 긴급이 되고 그 장이 보통 위험이다
        public Bundle NextBundle()
        {
            RequestInDay++;
            Serial++;
            if (Practice) return new Bundle { Pages = Campaign.PracticeBundle() };     // 0일차 묶음 — 맡기는 안전모만 (11/05)
            var k = RequestInDay - 1;
            var items = BundleItems(k);
            var risks = RoundFactory.Shuffle(Day == 1 && k == 0 ? new List<Risk> { Risk.Low, Risk.Low, Risk.Mid } : new List<Risk> { Risk.Low, Risk.Mid, Risk.High }, rng);
            var urgent = -1;
            if (k == urgentBundle)
            {
                var open = Enumerable.Range(0, items.Count).Where(i => pressOnly || Owns(items[i].Lab)).ToList();
                urgent = open[rng.Next(open.Count)];
                var mid = risks.IndexOf(Risk.Mid);
                (risks[urgent], risks[mid]) = (risks[mid], risks[urgent]);
            }
            var baseRoles = Plan.Roles != null && k < Plan.Roles.Length ? Plan.Roles[k] : null;
            var pages = items.Select((s, i) =>
            {
                var risk = risks[i];
                var defective = Serial > 1 && rng.NextDouble() < Rules.RiskOf(risk).Defect;
                var r = RoundFactory.Make(Serial, s, RoundFactory.RolesFor(risk, Day, baseRoles, rng), defective, rng, risk);
                r.Day = Day;
                r.Urgent = i == urgent;
                return r;
            }).ToArray();
            return new Bundle { Pages = pages };
        }

        // 옛 한 화면 씬(PressLabGame)은 고르지 않고 묶음의 첫 장을 맡는다 (압착 장)
        public Round NextRound() => NextBundle().Pages[0];

        // 판정을 반영한다. 직급이 올랐으면 true
        public bool Apply(Round round, Verdict v)
        {
            var before = Rules.RankIndex(Score);
            var score0 = Score;
            Processed++;
            Today.Requests++;
            if (v.Contract && !round.Tested)
            {
                Today.Untested++;
                pending.Add(new Pending { Round = round, Points = v.Delta, Fee = v.Fee });
            }
            if (v.Warning) Warnings++;
            if (v.Contract) { Contracts++; Today.Contracts++; }
            if (v.Caught) { Caught++; Today.Caught++; }
            if (v.Audit) { Audits++; Today.Audits++; }
            if (v.Fee > 0) { Fee += v.Fee; Today.Income += v.Fee; }
            else if (v.Fee < 0)
            {
                var paid = Math.Min(Fee, -v.Fee);     // 조달수수료는 0 아래로 내려가지 않는다
                Fee -= paid;
                Today.ReTender += paid;
            }
            Score = Math.Max(0, Score + v.Delta);
            Today.Lines.Add(new LedgerLine
            {
                Round = round,
                Outcome = v.Audit ? Outcome.Audit : v.Caught ? Outcome.Reject : Outcome.Contract,
                Points = Score - score0,
            });
            return Rules.RankIndex(Score) > before;
        }

        // 아침 일보에 실을 어제 요청서 한 건 (GameDesign 3.8, 10/30 브레인): 어제 계약 체결한 요청서 중 마지막 건,
        // 계약이 없으면 납품 반려의 마지막 건, 둘 다 없으면(감사 지적만 있었거나 1일차) null. 사고 소식이 있는 날은 쓰지 않는다
        public LedgerLine MorningStory()
        {
            if (Yesterday == null) return null;
            LedgerLine reject = null;
            for (var i = Yesterday.Lines.Count - 1; i >= 0; i--)
            {
                var line = Yesterday.Lines[i];
                if (line.Outcome == Outcome.Contract) return line;
                if (reject == null && line.Outcome == Outcome.Reject) reject = line;
            }
            return reject;
        }

        static LedgerLine LineOf(DayLedger d, Round r) => d?.Lines.Find(l => l.Round == r);

        // 시험 없이 승인한 건 중 실제로 기준에 못 미친 것이 사고 소식으로 돌아온다:
        // 그 계약을 취소해 그날 받은 점수와 수수료를 되돌리고, −10(긴급 건은 −20 — GameDesign 3.12)과 경고 1회를 더한다 (10/26 결정).
        // 그 요청서의 처리 내역 줄은 "계약 취소"가 된다 (5일차는 그날 정산에서 보인다).
        public List<AccidentReport> ResolveAccidents()
        {
            var list = new List<AccidentReport>();
            foreach (var p in pending)
            {
                if (!p.Round.ChosenDefective) continue;
                var spec = p.Round.Spec;
                var vendor = p.Round.Chosen.Name;
                var score0 = Score;
                var back = Math.Min(Fee, p.Fee);
                Score = Math.Max(0, Score - (p.Points + Rules.PenaltyOf(p.Round)));
                Fee -= back;
                Today.Clawback += back;
                Warnings++;
                Contracts--;
                Accidents++;
                var line = LineOf(Today, p.Round) ?? LineOf(Yesterday, p.Round);
                if (line != null)
                {
                    line.Outcome = Outcome.Cancel;
                    line.Points -= score0 - Score;
                }
                list.Add(new AccidentReport
                {
                    Round = p.Round,
                    Title = spec.NewsTitle,
                    Sub = string.Format(spec.NewsSub, spec.Agency, vendor),
                    Body = p.Round.Urgent ? spec.NewsBody + "\n" + UrgentNews : spec.NewsBody,
                    Item = spec.Short,
                    Vendor = vendor,
                    Urgent = p.Round.Urgent,
                    Points = score0 - Score,
                    Clawback = back,
                    Warnings = Warnings,
                });
            }
            pending.Clear();
            return list;
        }
    }
}
