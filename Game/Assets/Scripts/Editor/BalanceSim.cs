using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Jodal.PressLab.EditorTools
{
    // 밸런스 셈 (T-018 — T-047 · T-048 통합 보고 4장과 같은 셈): 게임의 규칙 코드(Career · RoundFactory · Rules.Judge)를 그대로 부르고 손동작만 뺀 판을
    // 여러 번 돌려 직급 분포를 센다. 판단은 자동 플레이(Dev/AutoPilot)와 같다 — 묶음에서 맡을 장(PagePick, AutoPilot.PickPage 와 같은 규칙) · 정답(적격 최저가) 업체 ·
    // 시험 횟수가 남았으면 시험(시험하면 실제 성능대로 결과가 난다 — 자동 플레이도 시험을 실패하지 않는다) · 상점은 낙하 시험대 → 내열 토치 → AI 분석기 → 시험 횟수 +1 순으로
    // 살 수 있는 만큼. 아침 사고 · 5일차 정산 사고 · 경고 3회 인사위원회도 게임(RoomGame)과 같은 때 본다.
    // 결과는 콘솔과 Game/Temp/Balance/ 에 마크다운으로 남는다 (git 밖). 다음 밸런스 때 다시 쓴다
    public static class BalanceSim
    {
        // AutoPilot.PagePick 과 같은 뜻: (가) Even 덜 맡은 실험실의 장(같으면 예상 수수료가 큰 장) · (나) MaxFee 늘 예상 수수료가 가장 큰 장 ·
        // (다) TestFirst 남은 시험이 있으면 예상 수수료가 가장 큰 장, 없으면 단서가 가장 좋은 장
        public enum PagePick { Even, MaxFee, TestFirst }

        public sealed class Run
        {
            public bool Dismissed;
            public int Score, Warnings, Accidents, Day;
            public long Fee;
            public long Income;     // 5일 수입 합 (그날 계약 수수료의 합 — 재공고 · 사고 회수 · 상점은 빼지 않는다)
        }

        public const int Runs = 400;
        public const int Seed = 20261105;
        const string OutDir = "Temp/Balance";

        [MenuItem("Tools/조달 검수/밸런스: 직급 분포 400판 ((가)·(다))")]
        static void Menu()
        {
            var md = Report(Runs, Seed, PagePick.Even, PagePick.TestFirst);
            Directory.CreateDirectory(OutDir);
            var path = $"{OutDir}/rank_{System.DateTime.Now:yyyyMMdd_HHmmss}.md";
            File.WriteAllText(path, md, new UTF8Encoding(false));
            Debug.Log($"밸런스 셈 → Game/{path}\n{md}");
        }

        // 방식마다 runs 판 (같은 시드 묶음). 직급은 지금 직급 표(Rules.RankName)로 센다
        public static string Report(int runs, int seed, params PagePick[] picks)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"밸런스 셈 — {runs}판씩, 시드 {seed}~{seed + runs - 1}, 직급 표 {string.Join(" · ", Enumerable.Range(1, Rules.RankCount - 1).Select(i => Rules.RankAt(i) + " " + MinOf(i)))}");
            foreach (var pick in picks)
            {
                var list = Enumerable.Range(0, runs).Select(i => Play(pick, seed + i)).ToList();
                sb.AppendLine();
                sb.AppendLine($"### {Name(pick)}");
                sb.AppendLine();
                sb.AppendLine("| 묶음 | 판 | 국장 · 부이사관 · 서기관 · 사무관 · 주무관 | 인사위원회 | 점수 p10 · p50 · p90 (평균) |");
                sb.AppendLine("|---|---|---|---|---|");
                Row(sb, "전체", list);
                for (var w = 0; w <= 2; w++)
                {
                    var ww = w;
                    Row(sb, $"경고 {w}", list.Where(r => !r.Dismissed && r.Warnings == ww).ToList());
                }
                var fin = list.Where(r => !r.Dismissed).ToList();
                sb.AppendLine();
                sb.AppendLine($"- 끝까지 간 판 {fin.Count} · 사고 평균 {list.Average(r => r.Accidents):F2} · 5일 뒤 수수료 평균 {(fin.Count > 0 ? fin.Average(r => r.Fee) : 0):N0}원 · 5일 수입 합 평균 {(fin.Count > 0 ? fin.Average(r => r.Income) : 0):N0}원");
                sb.AppendLine($"- 같은 판을 국장 160 으로 셌다면: 국장 {fin.Count(r => r.Score >= 160)} · 경고 0 에서 국장 {fin.Count(r => r.Warnings == 0 && r.Score >= 160)}/{fin.Count(r => r.Warnings == 0)}");
            }
            return sb.ToString();
        }

        static int MinOf(int rank)
        {
            for (var s = 0; s < 1000; s++) if (Rules.RankIndex(s) == rank) return s;
            return -1;
        }

        static string Name(PagePick p) => p == PagePick.Even ? "(가) 덜 맡은 실험실의 장" : p == PagePick.MaxFee ? "(나) 늘 가장 비싼 장" : "(다) 시험 남으면 비싼 장, 없으면 단서 좋은 장";

        static void Row(StringBuilder sb, string label, List<Run> runs)
        {
            var fin = runs.Where(r => !r.Dismissed).Select(r => r.Score).OrderBy(s => s).ToList();
            var ranks = Enumerable.Range(0, Rules.RankCount).Reverse().Select(i => runs.Count(r => !r.Dismissed && Rules.RankIndex(r.Score) == i));
            var pct = fin.Count == 0 ? "—" : $"{P(fin, 0.1)} · {P(fin, 0.5)} · {P(fin, 0.9)} ({fin.Average():F1})";
            sb.AppendLine($"| {label} | {runs.Count} | {string.Join(" · ", ranks)} | {runs.Count(r => r.Dismissed)} | {pct} |");
        }

        static int P(List<int> sorted, double p) => sorted[Mathf.Clamp((int)System.Math.Round(p * (sorted.Count - 1)), 0, sorted.Count - 1)];

        // 한 판: 1일차 아침 → [묶음 → 한 장 맡기 → 정답 업체 → 시험 또는 시험 없이 승인 → 판정] × 그날 건수 → 정산 → 상점 → … → 5일차 정산(사고) → 엔딩
        public static Run Play(PagePick pick, int seed)
        {
            var c = new Career(new System.Random(seed));
            var labTaken = new int[3];
            income = 0;
            for (var day = 1; day <= Campaign.LastDay; day++)
            {
                if (day > 1) income += c.Today.Income;
                c.StartDay(day);
                c.ResolveAccidents();                       // 아침 사고 소식 (RoomGame.BeginDay)
                if (c.Dismissed) return Done(c, true);      // 사고로 경고 3회 → 인사위원회 (BriefingNext)
                while (!c.DayDone)
                {
                    var b = c.NextBundle();
                    var r = b.Pages[PickPage(b, c, pick, labTaken)];
                    b.Taken = r;
                    r.Chosen = r.BestEligible() ?? r.Vendors[0];
                    var test = c.TestsLeft > 0 && c.UseTest();
                    r.Tested = r.TestStarted = test;
                    c.Apply(r, Rules.Judge(r, test, test && !r.ChosenDefective));
                    if (c.Dismissed) return Done(c, true);  // 판정 직후 인사위원회 (VerdictNext)
                }
                if (c.LastDay)
                {
                    c.ResolveAccidents();                   // 5일차 정산의 사고 (ConfirmResult)
                    if (c.Dismissed) return Done(c, true);
                }
                else Shop(c);
            }
            return Done(c, false);
        }

        static long income;     // 지난 날들의 수입 합 (Play 가 센다 — 오늘 것은 Done 이 더한다)

        static Run Done(Career c, bool dismissed) => new Run { Dismissed = dismissed, Score = c.Score, Warnings = c.Warnings, Accidents = c.Accidents, Day = c.Day, Fee = c.Fee, Income = income + c.Today.Income };

        // 자동 플레이 상점과 같다: 살 수 있는 것 중 낙하 시험대 → 내열 토치 → AI 분석기, 그다음 시험 횟수 +1 을 돈이 모자랄 때까지
        static void Shop(Career c)
        {
            for (var guard = 0; guard < 50; guard++)
            {
                var g = !c.DropOwned && c.Fee >= Career.DropPrice ? Gear.Drop
                    : !c.HeatOwned && c.Fee >= Career.HeatPrice ? Gear.Heat
                    : !c.AiOwned && c.Fee >= Career.AiPrice ? Gear.Ai : Gear.Tests;
                if (!c.Buy(g)) return;
            }
        }

        // AutoPilot.PickPage 와 같다 (잠긴 장은 건너뛴다)
        static int PickPage(Bundle b, Career c, PagePick pick, int[] labTaken)
        {
            var best = -1;
            for (var i = 0; i < b.Pages.Length; i++)
            {
                if (!c.Owns(b.Pages[i].Spec.Lab)) continue;
                if (best < 0) { best = i; continue; }
                long fee = Rules.ExpectedFee(b.Pages[i]), bestFee = Rules.ExpectedFee(b.Pages[best]);
                if (pick == PagePick.MaxFee || (pick == PagePick.TestFirst && c.TestsLeft > 0)) { if (fee > bestFee) best = i; continue; }
                if (pick == PagePick.TestFirst)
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
            return best;
        }
    }
}
