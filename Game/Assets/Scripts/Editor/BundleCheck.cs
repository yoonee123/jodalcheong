using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Jodal.PressLab.EditorTools
{
    // 묶음 검사 (T-054 — T-048 통합의 "2,000판 묶음 30,000개" 셈과 같은 꼴): 게임의 규칙 코드(Career.NextBundle · RoundFactory)를 그대로 불러
    // 1~5일차 묶음을 만들고, 한 묶음 세 장의 예상 수수료 순서가 위험 순서(낮음 < 보통 < 긴급 < 높음, 같은 위험끼리는 묻지 않는다 — GameDesign 3.12 11/06)인지 센다.
    // 낙하 시험대 · 내열 토치는 판마다 사는 날을 무작위로(2~5일차 아침 또는 끝까지 안 삼) 정해 잠긴 장이 섞이게 한다. 위험 구성 · 긴급 · 함정 첫 등장 · 1일차 첫 건도 같이 본다.
    // 또 품목 다섯 가지로 만들 수 있는 모든 세 장 × 맡을 수 있는 장의 모든 꼴(잠김)을 긴급 있음 · 없음으로 돌려 순서가 깨지는 꼴이 없는지 본다.
    // 결과는 콘솔과 Game/Temp/Balance/ 에 마크다운으로 남는다 (git 밖)
    public static class BundleCheck
    {
        public const int Runs = 2000;
        public const int Seed = 20261106;
        const string OutDir = "Temp/Balance";
        static readonly string[] Traps = { "lowball", "broker", "accident", "collude" };

        [MenuItem("Tools/조달 검수/검사: 묶음 수수료 순서 (2,000판 묶음 3만 개)")]
        static void Menu()
        {
            var md = Report(Runs, Seed);
            Directory.CreateDirectory(OutDir);
            var path = $"{OutDir}/bundle_{System.DateTime.Now:yyyyMMdd_HHmmss}.md";
            File.WriteAllText(path, md, new UTF8Encoding(false));
            Debug.Log($"묶음 검사 → Game/{path}\n{md}");
        }

        static void SetOwned(Career c, string prop, bool on) => typeof(Career).GetProperty(prop).SetValue(c, on);

        static string TrapOf(string role) => role.StartsWith("collude") ? "collude" : role;

        public static string Report(int runs, int seed)
        {
            int bundles = 0, orderBad = 0, mixBad = 0, urgentBad = 0, urgentDayBad = 0, urgentOffMid = 0, urgentFallback = 0, freshMissing = 0, firstBad = 0, locked = 0;
            var firstSeen = Traps.ToDictionary(t => t, t => 99);
            var fees = new Dictionary<string, List<long>> { ["낮음"] = new List<long>(), ["보통"] = new List<long>(), ["긴급"] = new List<long>(), ["높음"] = new List<long>() };
            var pairs = new Dictionary<string, int>();     // 이웃한 위험 사이 예상 수수료 차이가 가장 작았던 값 (원)

            for (var run = 0; run < runs; run++)
            {
                var rng = new System.Random(seed + run);
                var c = new Career(rng);
                // 2 · 3 · 4 · 5일차 아침에 사거나(각 20%), 끝까지 안 산다(20%)
                int dropDay = 2 + rng.Next(5), heatDay = 2 + rng.Next(5);
                for (var day = 1; day <= Campaign.LastDay; day++)
                {
                    SetOwned(c, "DropOwned", day >= dropDay);
                    SetOwned(c, "HeatOwned", day >= heatDay);
                    c.StartDay(day);
                    var urgentToday = 0;
                    for (var k = 0; k < c.Plan.Requests; k++)
                    {
                        var b = c.NextBundle();
                        var pages = b.Pages;
                        bundles++;
                        if (pages.Any(p => !c.Owns(p.Spec.Lab))) locked++;

                        // 위험 구성
                        var mix = string.Join(",", pages.Select(p => p.Risk).OrderBy(r => r));
                        var want = day == 1 && k == 0 ? "Low,Low,Mid" : "Low,Mid,High";
                        if (mix != want) mixBad++;

                        // 예상 수수료 순서 = 위험 순서 (잠긴 장 포함, 같은 위험끼리는 묻지 않는다)
                        var bad = false;
                        foreach (var p in pages)
                        foreach (var q in pages)
                        {
                            if (p == q) continue;
                            int rp = Rules.FeeRank(p.Risk, p.Urgent), rq = Rules.FeeRank(q.Risk, q.Urgent);
                            if (rp < rq && Rules.ExpectedFee(p) >= Rules.ExpectedFee(q)) bad = true;
                            if (rp + 1 == rq || (rp < rq && !pages.Any(x => { var rx = Rules.FeeRank(x.Risk, x.Urgent); return rx > rp && rx < rq; })))
                            {
                                var key = $"{RankName(rp)} → {RankName(rq)}";
                                var gap = (int)(Rules.ExpectedFee(q) - Rules.ExpectedFee(p));
                                pairs[key] = pairs.TryGetValue(key, out var g) ? Mathf.Min(g, gap) : gap;
                            }
                        }
                        if (bad) orderBad++;
                        foreach (var p in pages) fees[RankName(Rules.FeeRank(p.Risk, p.Urgent))].Add(Rules.ExpectedFee(p));

                        // 긴급: 보통 위험 · 맡을 수 있는 장. 보통 자리(예정가격 가운데) 장이 아니면 따로 센다
                        var urg = pages.Where(p => p.Urgent).ToList();
                        urgentToday += urg.Count;
                        foreach (var u in urg)
                        {
                            if (u.Risk != Risk.Mid || !c.Owns(u.Spec.Lab)) urgentBad++;
                            var rest = pages.Where(p => p != u).Select(p => p.Spec.Budget).ToList();
                            if (!(u.Spec.Budget >= rest.Min() && u.Spec.Budget <= rest.Max())) urgentOffMid++;
                            var lo = pages.First(p => p.Risk == Risk.Low);
                            var hi = pages.First(p => p.Risk == Risk.High);
                            if (!(Rules.ExpectedFee(lo) < Rules.ExpectedFee(u) && Rules.ExpectedFee(u) < Rules.ExpectedFee(hi))) urgentFallback++;
                        }

                        // 함정 첫 등장 · 그날 새 함정은 보통 · 높음 장에 꼭
                        foreach (var p in pages)
                        foreach (var v in p.Vendors)
                        {
                            var t = TrapOf(v.Role);
                            if (firstSeen.ContainsKey(t)) firstSeen[t] = Mathf.Min(firstSeen[t], day);
                        }
                        if (day <= Traps.Length)
                        {
                            var fresh = Traps[day - 1];
                            foreach (var p in pages.Where(p => p.Risk != Risk.Low))
                                if (!p.Vendors.Any(v => TrapOf(v.Role) == fresh)) freshMissing++;
                        }

                        // 1일차 첫 묶음 첫 장: 레미콘, 불량 아님
                        if (day == 1 && k == 0)
                        {
                            var f = pages[0];
                            var best = f.BestEligible();
                            if (f.Spec != Rules.Concrete || best == null || best.Breaking < f.Spec.R) firstBad++;
                        }
                    }
                    if (day >= Rules.UrgentFromDay ? urgentToday != 1 : urgentToday != 0) urgentDayBad++;
                }
            }

            // 게임에서 나올 수 있는 모든 꼴: 묶음의 실험실 구성(압착 셋 · 압착 둘 + 낙하 또는 내열 · 압착 + 낙하 + 내열 — Campaign.Days 의 Bundles)마다
            // 압착 품목은 서로 다르게(순서 있음), 낙하 시험대 · 내열 토치 있음 · 없음 4꼴, 긴급 있음 · 없음, 무작위(같은 예정가격 · 긴급 장 고르기) 20번
            var items = new[] { Rules.Concrete, Rules.Block, Rules.Crate, Rules.Helmet, Rules.Jacket };
            var shapes = Campaign.Days.SelectMany(dp => dp.Bundles).Select(bl => string.Join(",", bl.OrderBy(x => x))).Distinct()
                .Select(s => s.Split(',').Select(int.Parse).ToArray()).ToList();
            int combos = 0, comboBad = 0;
            var badList = new List<string>();
            var erng = new System.Random(seed);
            foreach (var shape in shapes)
            {
                var presses = shape.Count(l => l == Labs.Press);
                var pressSets = Perms(Rules.Catalog, presses);
                foreach (var ps in pressSets)
                for (var own = 0; own < 4; own++)
                for (var urgentOn = 0; urgentOn < 2; urgentOn++)
                for (var rep = 0; rep < 20; rep++)
                {
                    var p = 0;
                    var list = shape.Select(l => l == Labs.Press ? ps[p++] : l == Labs.Drop ? Rules.Helmet : Rules.Jacket).ToArray();
                    bool dropOn = (own & 1) != 0, heatOn = (own & 2) != 0;
                    bool Open(int i) => list[i].Lab == Labs.Press || (list[i].Lab == Labs.Drop ? dropOn : heatOn);
                    var risks = RoundFactory.RisksFor(list, false, urgentOn == 1, Open, erng, out var u);
                    combos++;
                    var f = Enumerable.Range(0, 3).Select(i => (rank: Rules.FeeRank(risks[i], i == u), fee: Rules.FeeAt(list[i].Budget, Rules.RateOf(risks[i], i == u)))).ToList();
                    var ok = f.All(x => f.All(y => x.rank >= y.rank || x.fee < y.fee)) && (urgentOn == 0 || (u >= 0 && Open(u)));
                    if (ok) continue;
                    comboBad++;
                    var s = $"{string.Join(" · ", list.Select(x => x.Short))} / 낙하 {(dropOn ? "있음" : "없음")} · 내열 {(heatOn ? "있음" : "없음")} / 긴급 {(urgentOn == 1 ? "있음" : "없음")}";
                    if (!badList.Contains(s)) badList.Add(s);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine($"묶음 검사 — {runs}판 · 시드 {seed}~{seed + runs - 1} · 묶음 {bundles:N0}개 (잠긴 장이 섞인 묶음 {locked:N0})");
            sb.AppendLine($"예정가격: {string.Join(" · ", items.Select(s => $"{s.Short} {s.Budget:N0}원(기본 수수료 {Rules.FeeAt(s.Budget, Rules.BaseRate):N0})"))}");
            sb.AppendLine();
            sb.AppendLine("| 검사 | 결과 |");
            sb.AppendLine("|---|---|");
            sb.AppendLine($"| 예상 수수료 순서가 위험 순서와 어긋난 묶음 (낮음 < 보통 < 긴급 < 높음, 잠긴 장 포함) | {orderBad} |");
            sb.AppendLine($"| 위험 구성이 다른 묶음 (1일차 첫 묶음 낮음 · 낮음 · 보통, 그 밖 낮음 · 보통 · 높음) | {mixBad} |");
            sb.AppendLine($"| 긴급 장이 보통이 아니거나 잠긴 장 | {urgentBad} |");
            sb.AppendLine($"| 긴급이 하루 1장이 아닌 날 (2~5일차) · 1일차 긴급 | {urgentDayBad} |");
            sb.AppendLine($"| 긴급 장이 예정가격 가운데 장이 아닌 묶음 (보통 자리 장이 잠겨 다른 장이 긴급) | {urgentOffMid} |");
            sb.AppendLine($"| 그중 낮음 < 긴급 < 높음을 못 지킨 묶음 | {urgentFallback} |");
            sb.AppendLine($"| 보통 · 높음 장에 그날 새 함정이 빠진 장 (1~4일차) | {freshMissing} |");
            sb.AppendLine($"| 함정 첫 등장 일차 (하한율 · 브로커 · 중대재해 · 담합) | {string.Join(" · ", Traps.Select(t => firstSeen[t]))} |");
            sb.AppendLine($"| 1일차 첫 묶음 첫 장이 레미콘이 아니거나 불량 | {firstBad} |");
            sb.AppendLine($"| 게임에서 나올 수 있는 모든 꼴 {combos:N0}번(구성 {shapes.Count} · 장비 4꼴 · 긴급 있음/없음 · 20번씩) 중 순서가 깨진 것 | {comboBad} |");
            sb.AppendLine();
            sb.AppendLine("| 위험 | 장 수 | 예상 수수료 최소 · 평균 · 최대 |");
            sb.AppendLine("|---|---|---|");
            foreach (var kv in fees)
                if (kv.Value.Count > 0)
                    sb.AppendLine($"| {kv.Key} | {kv.Value.Count:N0} | {kv.Value.Min():N0} · {kv.Value.Average():N0} · {kv.Value.Max():N0} |");
            sb.AppendLine();
            sb.AppendLine("이웃한 위험 사이 예상 수수료 차이의 최소값: " + string.Join(" · ", pairs.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value:N0}원")));
            if (badList.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("순서가 깨진 꼴:");
                foreach (var s in badList.Take(30)) sb.AppendLine($"- {s}");
            }
            return sb.ToString();
        }

        static string RankName(int r) => r == 0 ? "낮음" : r == 1 ? "보통" : r == 2 ? "긴급" : "높음";

        // 목록에서 k 개를 서로 다르게 고르는 순열
        static List<SampleSpec[]> Perms(SampleSpec[] pool, int k)
        {
            var all = new List<SampleSpec[]>();
            void Go(List<SampleSpec> cur)
            {
                if (cur.Count == k) { all.Add(cur.ToArray()); return; }
                foreach (var s in pool.Where(s => !cur.Contains(s)))
                {
                    cur.Add(s);
                    Go(cur);
                    cur.RemoveAt(cur.Count - 1);
                }
            }
            Go(new List<SampleSpec>());
            return all;
        }
    }
}
