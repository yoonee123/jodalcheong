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
        public static readonly DayPlan[] Days =
        {
            new DayPlan
            {
                Day = 1, Title = "업체 선정과 압착 시험", Requests = 2,
                Intro = new[]
                {
                    "구매요청서의 합격기준을 읽고, 입찰 업체 3곳 중 규칙에 맞는 최저가 업체를 고르세요.",
                    "새 함정 · 낙찰하한율: 예정가격의 84.2% 미만으로 써낸 업체는 낙찰받을 수 없어요.",
                    "고른 업체의 물품은 유압 프레스로 시험해요. 버튼을 누르고 있으면 가압돼요.",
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
                    "새 함정 · 담합: 투찰 단말이 같고 입찰가가 거의 같은 두 업체는 서로 짰다고 의심해요.",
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
        public int Requests, Contracts, Caught, Audits;
        public long Income;     // 계약 수수료
        public long ReTender;   // 재공고 비용
    }

    // 한 판(1~5일차) 동안의 진행 상태: 일차, 평가 점수, 경고, 조달수수료, 누적 기록.
    public sealed class Career
    {
        readonly Random rng;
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
        public DayLedger Today { get; private set; } = new DayLedger();

        public DayPlan Plan => Campaign.Plan(Day);
        public bool DayDone => RequestInDay >= Plan.Requests;
        public bool LastDay => Day >= Campaign.LastDay;
        public bool Dismissed => Warnings >= 3;
        public string Rank => Rules.RankName(Score);

        public Career(Random rng) => this.rng = rng;

        public void StartDay(int day)
        {
            Day = day;
            RequestInDay = 0;
            Today = new DayLedger { ScoreStart = Score, WarnStart = Warnings };
            items = Plan.Items != null ? Plan.Items.ToList() : MixedItems(Plan.Requests);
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
            return RoundFactory.Make(Serial, spec, roles, false, rng);
        }

        // 판정을 반영한다. 직급이 올랐으면 true
        public bool Apply(Verdict v)
        {
            var before = Rules.RankIndex(Score);
            Processed++;
            Today.Requests++;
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
    }
}
