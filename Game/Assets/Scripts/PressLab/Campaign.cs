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
        public string[] Intro;          // 아침 브리핑: 오늘 새로 나오는 규칙·함정
        public int Requests;
        public SampleSpec[] Items;      // 요청서마다 품목. null 이면 압착 품목을 섞어 낸다
        public string[][] Roles;        // 요청서마다 업체 역할 조합. null 이면 무작위
    }

    // 1~5일차. M1 에서는 압착 품목 3종만 나온다 (안전모·방화복은 낙하·내열 시험과 함께 T-016·T-017 에서 넣는다, 10/26 결정).
    public static class Campaign
    {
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
                Items = new[] { Rules.Concrete, Rules.Block },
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
                Items = new[] { Rules.Crate, Rules.Concrete, Rules.Block },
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
            },
        };

        public static int LastDay => Days.Length;

        public static DayPlan Plan(int day) => Days[Math.Max(1, Math.Min(day, Days.Length)) - 1];

        public static int TotalRequests => Days.Sum(d => d.Requests);
    }

    // 하루 정산에 쓰는 그날의 기록
    public sealed class DayLedger
    {
        public int ScoreStart, WarnStart;
        public int Requests, Contracts, Caught, Audits, Untested;
        public long Income;     // 계약 수수료
        public long ReTender;   // 재공고 비용
        public long Clawback;   // 사고로 회수된 수수료
    }

    // 시험 없이 통과시킨 불량이 돌아온 사고 소식 한 건
    public sealed class AccidentReport
    {
        public string Headline;
        public string Vendor;
        public int Points;      // 잃은 평가 점수 (그날 받은 점수 + 10)
        public long Clawback;   // 회수한 조달수수료
    }

    // 한 판(1~5일차) 동안의 진행 상태: 일차, 평가 점수, 경고, 조달수수료, 누적 기록.
    public sealed class Career
    {
        public const int BaseTests = 2;         // 하루 시험 횟수 (초기값)
        public const int DefectCount = 4;       // 정답 업체의 물품이 기준에 못 미치는 요청서 수: 15건 중 4건 ≈ 27% (초기값 20~30%)
        // 상점 가격 (초기값, 하루 수입 3건 ≈ 38만 원 기준): 시험 횟수 +1 은 살 때마다 10만 원씩 오른다
        public const long TestPriceBase = 200_000, TestPriceStep = 100_000, AiPrice = 250_000;

        sealed class Pending
        {
            public Round Round;
            public int Points;
            public long Fee;
        }

        readonly Random rng;
        readonly bool[] defects;
        readonly List<Pending> pending = new List<Pending>();
        List<SampleSpec> items = new List<SampleSpec>();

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
        public long ShopSpent { get; private set; }
        public long TestPrice => TestPriceBase + TestPriceStep * ExtraTests;
        public DayLedger Today { get; private set; } = new DayLedger();

        public DayPlan Plan => Campaign.Plan(Day);
        public bool DayDone => RequestInDay >= Plan.Requests;
        public bool LastDay => Day >= Campaign.LastDay;
        public bool Dismissed => Warnings >= 3;
        public string Rank => Rules.RankName(Score);

        public Career(Random rng)
        {
            this.rng = rng;
            // 불량 건은 첫 요청서(조작을 처음 배우는 건)를 빼고 고르게 흩는다
            defects = new bool[Campaign.TotalRequests];
            var slots = RoundFactory.Shuffle(Enumerable.Range(1, defects.Length - 1).ToList(), rng);
            foreach (var i in slots.Take(DefectCount)) defects[i] = true;
        }

        // 아침: 그날 기록을 새로 열고 시험 횟수를 채운다 (남은 횟수는 넘어가지 않는다). 전날의 사고 소식은 ResolveAccidents 로 따로 받는다
        public void StartDay(int day)
        {
            Day = day;
            RequestInDay = 0;
            TestsLeft = TestsPerDay;
            AiUses = AiOwned ? Campaign.AiUsesPerDay : 0;
            Today = new DayLedger { ScoreStart = Score, WarnStart = Warnings };
            items = Plan.Items != null ? Plan.Items.ToList() : MixedItems(Plan.Requests);
        }

        public bool UseTest()
        {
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

        // 압착 품목 3종을 한 바퀴씩 섞어 n 개를 고른다 (같은 품목이 몰리지 않게)
        List<SampleSpec> MixedItems(int n)
        {
            var list = new List<SampleSpec>();
            while (list.Count < n)
                list.AddRange(RoundFactory.Shuffle(Rules.Catalog.ToList(), rng));
            return list.Take(n).ToList();
        }

        public Round NextRound()
        {
            RequestInDay++;
            Serial++;
            var i = RequestInDay - 1;
            var spec = items[i % items.Count];
            var roles = Plan.Roles != null && i < Plan.Roles.Length ? Plan.Roles[i] : null;
            return RoundFactory.Make(Serial, spec, roles, Serial - 1 < defects.Length && defects[Serial - 1], rng);
        }

        // 판정을 반영한다. 직급이 올랐으면 true
        public bool Apply(Round round, Verdict v)
        {
            var before = Rules.RankIndex(Score);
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
            return Rules.RankIndex(Score) > before;
        }

        // 시험 없이 승인한 건 중 실제로 기준에 못 미친 것이 사고 소식으로 돌아온다:
        // 그 계약을 취소해 그날 받은 점수와 수수료를 되돌리고, −10 과 경고 1회를 더한다 (10/26 결정).
        public List<AccidentReport> ResolveAccidents()
        {
            var list = new List<AccidentReport>();
            foreach (var p in pending)
            {
                if (!p.Round.ChosenDefective) continue;
                var spec = p.Round.Spec;
                var vendor = p.Round.Chosen.Name;
                var lost = p.Points + 10;
                var back = Math.Min(Fee, p.Fee);
                Score = Math.Max(0, Score - lost);
                Fee -= back;
                Today.Clawback += back;
                Warnings++;
                Contracts--;
                Accidents++;
                list.Add(new AccidentReport
                {
                    Headline = string.Format(spec.Headline, spec.Agency, vendor),
                    Vendor = vendor,
                    Points = lost,
                    Clawback = back,
                });
            }
            pending.Clear();
            return list;
        }
    }
}
