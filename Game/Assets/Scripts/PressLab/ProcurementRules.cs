using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Jodal.PressLab
{
    // 시료 한 종류의 구매·시험 조건. 기관명·업체명·수치는 모두 예시 값이다.
    public sealed class SampleSpec
    {
        public string Key;
        public string Buy;          // 구매요청서 품명
        public string Qty;
        public long Budget;         // 예정가격 (원)
        public string Agency;       // 수요기관 (가상)
        public string Name;         // 시험의뢰서 품명
        public string Size;
        public string Test;         // 시험항목
        public float R;             // 합격기준 하중 (kN)
        public bool ShowMpa;        // 압축강도(MPa)로 함께 표기
        public string Criterion;    // 합격기준 문구
        public string[] VendorNames;
        public float Squash;        // 1.5R 에서 세로로 눌리는 비율
        public float Bulge;         // 1.5R 에서 옆으로 부푸는 비율
        public float Power;         // 파괴 때 조각이 옆으로 튀는 세기
    }

    public enum Issue { Lowball, Broker, Accident, Collude }

    public enum Tone { Pass, Fail, Warn }

    public sealed class Vendor
    {
        public string Role;
        public string Name;
        public string Terminal;     // 투찰 단말
        public bool Factory = true; // 직접생산
        public bool Accident;       // 중대재해 이력
        public int AccidentMonth;
        public bool Collude;
        public int Record;          // 납품 실적 (건)
        public double Rate;         // 예정가격 대비 입찰가 비율
        public long Bid;
        public float Claim;         // 업체 제시 성능 (kN)
        public float Breaking;      // 실제 파괴 하중 (kN)
    }

    public sealed class Round
    {
        public int Number;
        public SampleSpec Spec;
        public List<Vendor> Vendors;
        public Vendor Chosen;
        public string DocNo;

        public List<Issue> IssuesOf(Vendor v) => Rules.IssuesOf(v, Spec);

        public Vendor BestEligible() =>
            Vendors.Where(v => IssuesOf(v).Count == 0).OrderBy(v => v.Bid).FirstOrDefault();
    }

    public sealed class Verdict
    {
        public string Title;
        public Tone Tone;
        public int Delta;
        public bool Warning;
        public bool Contract;
        public long Fee;
        public readonly List<string> Lines = new List<string>();
        public string PolicyLabel;
        public string PolicyText;
    }

    public static class Rules
    {
        public const float KnPerMpa = 7.854f;   // Ø100 mm 공시체 단면적 기준
        public const double LowRate = 0.842;    // 물품 분야 낙찰하한율

        public static readonly SampleSpec Concrete = new SampleSpec
        {
            Key = "concrete",
            Buy = "레미콘 · 25-24-150",
            Qty = "300㎥",
            Budget = 27_600_000,
            Agency = "○○시 도로관리사업소",
            Name = "레미콘 공시체",
            Size = "Ø100×200 mm",
            Test = "공시체 압축강도 시험 (KS F 2405)",
            R = 24 * KnPerMpa,
            ShowMpa = true,
            Criterion = "압축강도 24 MPa 이상",
            VendorNames = new[] { "가람레미콘", "동해산업", "누리건자재", "한빛콘크리트", "미르레미콘" },
            Squash = 0.03f,
            Bulge = 0.015f,
            Power = 5.2f,
        };

        public static readonly SampleSpec[] Catalog = { Concrete };

        public static readonly string[] IssueNames = { "낙찰하한율 미만", "직접생산 미확인", "중대재해 이력", "담합 의심" };

        static readonly string[] IssuePolicy =
        {
            "너무 싸게 써낸 업체는 품질이 부실할 위험이 커서 낙찰받을 수 없어요. 물품 분야 낙찰하한율은 예정가격의 84.2%예요.",
            "직접 만든다고 입찰해 놓고 남의 제품을 사다 납품하는 건 불공정 조달행위예요. 조달청은 직접생산 위반을 조사하고 제재해요.",
            "조달청 2026년 업무계획에 따라 중대재해가 난 기업은 입찰 심사에서 감점되고 나라장터 쇼핑몰 등록에서도 배제돼요.",
            "같은 단말에서 거의 같은 금액으로 입찰한 업체들은 서로 짰을 가능성이 커요. 조달청은 입찰 데이터를 통계로 분석해 담합 징후를 찾아내요.",
        };
        const string PassPolicy = "조달청은 납품 전에 품질을 점검해요. 2026년 업무계획에서는 품질점검 대상을 단가계약 물품 전체(1,570개 품명)로 넓히기로 했어요.";
        const string FailPolicy = "업체가 서류에 적은 성능과 실제 성능은 다를 수 있어요. 그래서 납품 전 검사가 중요해요.";

        public static readonly string[] RuleChips = { "입찰가 예정가격의 84.2% 이상", "직접생산", "중대재해 없음", "담합 없음", "그중 최저가" };

        static readonly (string Name, int Min)[] Ranks =
        {
            ("주무관", 0), ("사무관", 40), ("서기관", 90), ("부이사관", 150), ("국장", 230),
        };

        public static int RankIndex(int score)
        {
            var idx = 0;
            for (var i = 0; i < Ranks.Length; i++) if (score >= Ranks[i].Min) idx = i;
            return idx;
        }

        public static string RankName(int score) => Ranks[RankIndex(score)].Name;

        public static string Won(long n) => n.ToString("N0", CultureInfo.InvariantCulture) + "원";

        public static string FormatPerf(float kn, SampleSpec s) =>
            s.ShowMpa ? $"{kn / KnPerMpa:F1} MPa" : $"{kn:F1} kN";

        public static string FormatLoad(float kn, SampleSpec s) =>
            s.ShowMpa ? $"{kn:F1} kN ({kn / KnPerMpa:F1} MPa)" : $"{kn:F1} kN";

        public static List<Issue> IssuesOf(Vendor v, SampleSpec s)
        {
            var list = new List<Issue>();
            if (v.Bid < s.Budget * LowRate) list.Add(Issue.Lowball);
            if (!v.Factory) list.Add(Issue.Broker);
            if (v.Accident) list.Add(Issue.Accident);
            if (v.Collude) list.Add(Issue.Collude);
            return list;
        }

        // 한 판의 판정. 점수 반영은 호출하는 쪽이 한다.
        public static Verdict Judge(Round round, bool passed)
        {
            var v = round.Chosen;
            var iss = round.IssuesOf(v);
            var best = round.BestEligible();
            var r = new Verdict();

            if (iss.Count > 0)
            {
                r.Title = "감사 지적"; r.Tone = Tone.Fail; r.Delta = -10; r.Warning = true;
                r.Lines.Add($"선정한 {v.Name}: {string.Join(", ", iss.Select(i => IssueNames[(int)i]))}");
                if (!passed) r.Lines.Add("게다가 시료도 합격기준에 못 미쳤어요");
                if (best != null) r.Lines.Add($"이번 건의 적격 최저가 업체는 {best.Name} ({Won(best.Bid)})였어요");
                r.PolicyLabel = "실제로는 · " + IssueNames[(int)iss[0]];
                r.PolicyText = IssuePolicy[(int)iss[0]];
            }
            else if (passed)
            {
                r.Title = "계약 체결"; r.Tone = Tone.Pass; r.Delta = 10; r.Contract = true;
                r.Fee = (long)Math.Round(v.Bid * 0.005 / 100, MidpointRounding.AwayFromZero) * 100;
                r.Lines.Add($"{v.Name} 시료가 합격기준을 통과했어요 (+10)");
                if (best == v) { r.Delta += 5; r.Lines.Add("적격 업체 중 최저가를 골라 예산을 아꼈어요 (+5)"); }
                else if (best != null) r.Lines.Add($"더 싼 적격 업체가 있었어요: {best.Name} ({Won(best.Bid)})");
                r.Lines.Add($"조달수수료 수입 +{Won(r.Fee)}");
                r.PolicyLabel = "실제로는";
                r.PolicyText = PassPolicy;
            }
            else
            {
                r.Title = "납품 반려"; r.Tone = Tone.Warn; r.Delta = 3;
                r.Lines.Add($"{v.Name} 시료가 기준 미달이라 납품을 반려했어요");
                r.Lines.Add("검사로 불량품을 걸러낸 건 잘한 일이에요 (+3)");
                r.PolicyLabel = "실제로는";
                r.PolicyText = FailPolicy;
            }
            return r;
        }
    }

    // 판마다 입찰 업체 3곳을 만든다. 앞의 세 판은 정해진 함정 조합으로, 그 뒤는 무작위로 섞는다.
    public static class RoundFactory
    {
        public static Round Make(int n, SampleSpec spec, Random rng)
        {
            var names = Shuffle(spec.VendorNames.ToList(), rng);
            var roles = RolesFor(n, rng);
            var vendors = roles.Select((role, i) => MakeVendor(role, spec, names[i], rng)).ToList();

            var ca = vendors.FirstOrDefault(v => v.Role == "colludeA");
            var cb = vendors.FirstOrDefault(v => v.Role == "colludeB");
            if (ca != null && cb != null)
            {
                var b = Range(rng, 0.872, 0.895);
                ca.Rate = b;
                cb.Rate = b + Range(rng, 0.0003, 0.0012);
                cb.Terminal = ca.Terminal;
                var honest = vendors.FirstOrDefault(v => v.Role == "honest");
                if (honest != null) honest.Rate = b + Range(rng, 0.012, 0.04);
            }
            foreach (var v in vendors)
                v.Bid = (long)Math.Round(spec.Budget * v.Rate / 1000, MidpointRounding.AwayFromZero) * 1000;

            return new Round
            {
                Number = n,
                Spec = spec,
                Vendors = Shuffle(vendors, rng),
                DocNo = $"No. QA-2026-{Int(rng, 1000, 9999)}",
            };
        }

        static string[] RolesFor(int n, Random rng)
        {
            string[][] script =
            {
                new[] { "honest", "lowball", "broker" },
                new[] { "honest", "accident", "lowball" },
                new[] { "honest", "colludeA", "colludeB" },
            };
            if (n >= 1 && n <= script.Length) return script[n - 1];

            string[] pool = { "lowball", "broker", "accident", "honest2", "collude" };
            var extra = pool[rng.Next(pool.Length)];
            if (extra == "collude") return script[2];
            var rest = Shuffle(pool.Where(p => p != extra && p != "collude").ToList(), rng);
            return new[] { "honest", extra, rest[0] };
        }

        static Vendor MakeVendor(string role, SampleSpec spec, string name, Random rng)
        {
            var R = spec.R;
            var v = new Vendor
            {
                Role = role,
                Name = name,
                Record = Int(rng, 6, 40),
                Terminal = $"PC-{rng.Next(0x1000, 0x10000):X}",
            };
            switch (role)
            {
                case "honest":
                    v.Rate = Range(rng, 0.865, 0.945); v.Claim = R * F(rng, 1.05, 1.22); v.Breaking = R * F(rng, 0.94, 1.4);
                    break;
                case "honest2":
                    v.Rate = Range(rng, 0.9, 0.985); v.Claim = R * F(rng, 1.05, 1.2); v.Breaking = R * F(rng, 0.98, 1.4);
                    break;
                case "lowball":
                    v.Rate = Range(rng, 0.7, 0.815); v.Claim = R * F(rng, 1.15, 1.35); v.Breaking = R * F(rng, 0.6, 0.92);
                    v.Record = Int(rng, 1, 5);
                    break;
                case "broker":
                    v.Rate = Range(rng, 0.85, 0.93); v.Factory = false; v.Claim = R * F(rng, 1.15, 1.35); v.Breaking = R * F(rng, 0.62, 1.0);
                    v.Record = Int(rng, 0, 3);
                    break;
                case "accident":
                    v.Rate = Range(rng, 0.85, 0.925); v.Accident = true; v.AccidentMonth = Int(rng, 2, 8);
                    v.Claim = R * F(rng, 1.08, 1.25); v.Breaking = R * F(rng, 1.0, 1.35);
                    v.Record = Int(rng, 20, 60);
                    break;
                default: // colludeA, colludeB
                    v.Rate = 0.9; v.Collude = true; v.Claim = R * F(rng, 1.08, 1.2); v.Breaking = R * F(rng, 1.0, 1.3);
                    break;
            }
            return v;
        }

        static double Range(Random rng, double a, double b) => a + rng.NextDouble() * (b - a);
        static float F(Random rng, double a, double b) => (float)Range(rng, a, b);
        static int Int(Random rng, int a, int b) => rng.Next(a, b + 1);

        static List<T> Shuffle<T>(List<T> list, Random rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}
