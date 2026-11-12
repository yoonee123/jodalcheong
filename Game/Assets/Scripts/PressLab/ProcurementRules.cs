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
        public int Lab;             // 시험하는 실험실 (Labs.Press·Drop·Heat). 성능 단위가 실험실마다 다르다: 압착 kN · 낙하 cm · 내열 초
        public string Buy;          // 구매요청서 품명
        public string Qty;
        public long Budget;         // 예정가격 (원)
        public string Agency;       // 수요기관 — 있지 않은 지역명으로 짓는다 (GameDesign 5.2, 11/03 사용자. 가상 표기는 타이틀 S01 한 줄)
        public string Name;         // 시험의뢰서 품명
        public string Size;
        public string Test;         // 시험항목
        public float R;             // 합격기준 (압착 하중 kN · 낙하 높이 cm · 내열 가열 시간 초)
        public bool ShowMpa;        // 압축강도(MPa)로 함께 표기
        public string Criterion;    // 합격기준 문구
        public string[] VendorNames;
        public string Short;        // 하루 정산 처리 내역·계약 취소 칸에 쓰는 짧은 품목 이름
        // 아침 일보 "검수일보" (S02, 하루 앞뒤 화면 시안 3판 문구 초기안): 큰 제목 · 작은 제목({0} 수요기관, {1} 업체) · 본문 한두 줄.
        // News 는 시험 없이 통과한 불량이 다음 날 돌아온 사고 기사, Good 은 어제 계약한 물품이 쓰여 생긴 좋은 소식 (GameDesign 3.8).
        // Urgent 는 1일차 아침 — 그날 첫 요청서의 수요기관이 이 물품을 급히 찾는다는 기사 (11/03 사용자, {0} 수요기관). 비어 있으면 1일차 일보가 없다
        public string NewsTitle, NewsSub, NewsBody;
        public string GoodTitle, GoodSub, GoodBody;
        public string UrgentTitle, UrgentSub, UrgentBody;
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
        public float Claim;         // 업체 제시 성능 (품목 단위: kN · cm · 초)
        public float Breaking;      // 실제 성능 (압착은 파괴 하중 kN, 낙하는 버티는 높이 cm, 내열은 버티는 가열 시간 초)
    }

    // 요청서의 위험 (GameDesign 3.12, T-048): 함정 수 · 정답 업체가 불량일 확률 · 수수료 배수가 다르다. 값은 Rules.RiskOf
    public enum Risk { Low, Mid, High }

    public sealed class Round
    {
        public int Number;
        public int Day;             // 그 요청서가 온 일차
        public Risk Risk = Risk.Mid;
        public bool Urgent;         // 긴급 요청서 (GameDesign 3.12): 수수료 ×1.5 · 시험을 시작하면 납기 지연 · 넘긴 불량은 사고 두 배
        public SampleSpec Spec;
        public List<Vendor> Vendors;
        public Vendor Chosen;
        public string DocNo;
        public bool Tested;
        public bool TestStarted;    // 한 번이라도 시험을 시작했다 (그만두거나 시험 실패여도 남는다 — 긴급 건의 납기 지연)

        public List<Issue> IssuesOf(Vendor v) => Rules.IssuesOf(v, Spec);

        public Vendor BestEligible() =>
            Vendors.Where(v => IssuesOf(v).Count == 0).OrderBy(v => v.Bid).FirstOrDefault();

        // 고른 업체의 실제 물품이 합격기준에 못 미치는가 (시험하지 않으면 플레이어는 모른다)
        public bool ChosenDefective => Chosen != null && Chosen.Breaking < Spec.R;
    }

    public sealed class Verdict
    {
        public string Title;
        public Tone Tone;
        public int Delta;
        public bool Warning;
        public bool Contract;
        public bool Caught;         // 시험으로 불량을 잡아 납품 반려
        public bool Audit;          // 함정 업체를 골라 감사 지적
        public long Fee;            // 조달수수료 변화 (계약 수수료는 +, 재공고 비용은 −)
        public readonly List<Reason> Lines = new List<Reason>();
        public string PolicyLabel;
        public string PolicyText;
    }

    // 판정 이유 한 줄 (P03 판정서: 문장 · 줄 끝 점수, 펼침 창 시안 보고 3장 표). Points 가 없으면 점수 칸을 비운다.
    // Fee 는 수수료 줄 — 판정서는 변화 칸에 수수료가 있어 이 줄을 뺀다
    public readonly struct Reason
    {
        public readonly string Text;
        public readonly int? Points;
        public readonly bool Fee;

        public Reason(string text, int? points = null, bool fee = false) { Text = text; Points = points; Fee = fee; }
    }

    // AI 분석기가 표시하는 수상한 칸. Row 는 업체 카드의 칸 번호 (0 입찰가, 2 생산 방식, 3 중대재해, 5 투찰 단말).
    public readonly struct Finding
    {
        public readonly int Vendor, Row;
        public readonly string Note;

        public Finding(int vendor, int row, string note) { Vendor = vendor; Row = row; Note = note; }
    }

    // 위험 하나의 값 (GameDesign 3.12 초기안 표 ⚠): 함정 수 · 정답 업체가 불량일 확률 · 수수료 배수, 그리고 서류 단서를 만드는 업체 값(통합 초기안 ⚠).
    // 함정 수는 함정 가짓수다 — 담합은 두 업체가 한 함정이다 (업체가 셋뿐이라 담합이 든 장은 함정이 그것 하나)
    public readonly struct RiskSpec
    {
        public readonly string Name;
        public readonly int Traps;              // 낮음은 0~1 (LowTrapChance), 보통 1, 높음 2
        public readonly double Defect;          // 정답 업체가 불량일 확률
        public readonly double Fee;             // 수수료 배수 (기본 요율에 곱함)
        public readonly double RateMin, RateMax;        // 정답 업체(honest)의 입찰가 비율 — 위험이 높을수록 낮게 써낸다 (최저 입찰가 단서)
        public readonly int RecordMin, RecordMax;       // 함정 아닌 업체(honest · honest2)의 납품 실적 — 위험이 높을수록 적다 (실적 적은 업체 단서)

        public RiskSpec(string name, int traps, double defect, double fee, double rateMin, double rateMax, int recordMin, int recordMax)
        {
            Name = name; Traps = traps; Defect = defect; Fee = fee;
            RateMin = rateMin; RateMax = rateMax; RecordMin = recordMin; RecordMax = recordMax;
        }
    }

    public static class Rules
    {
        public const float KnPerMpa = 7.854f;   // Ø100 mm 공시체 단면적 기준
        public const double LowRate = 0.842;    // 물품 분야 낙찰하한율
        // 조달수수료 기본 요율 (게임 값, 실제 요율 아님): 0.5%. 실험실마다 같고(11/04 사용자 — 3.11 의 낙하·내열 1.5배를 뺐다, GameDesign 3.12),
        // 요청서의 위험 배수(RiskOf(…).Fee)나 긴급 배수(UrgentFee)를 곱한다
        public const double BaseRate = 0.005;

        // 위험 표 (GameDesign 3.12 ⚠ 초기값 — 함정 · 불량 확률 · 수수료는 브레인 초기안, 단서 값은 통합 초기안). 순서는 Risk.
        // 높음 수수료 ×1.8 (11/04 사용자 3층 → 브레인 결정, 전 ×1.4): 시험으로 확인할 수 있으면 기대 수수료가 가장 높고(0.5 × 1.8 = 0.9), 시험이 없으면 피해야 하는 장
        static readonly RiskSpec[] RiskTable =
        {
            new RiskSpec("낮음", 1, 0.10, 0.8, 0.88, 0.95, 8, 40),
            new RiskSpec("보통", 1, 0.25, 1.0, 0.865, 0.945, 6, 40),
            new RiskSpec("높음", 2, 0.50, 1.8, 0.85, 0.92, 3, 30),
        };
        public const double LowTrapChance = 0.5;    // 낮음 장에 함정이 하나 있을 확률 (나머지는 함정 없음 — "0~1곳" ⚠ 통합 초기안)

        public static RiskSpec RiskOf(Risk r) => RiskTable[(int)r];

        // 긴급 요청서 (GameDesign 3.12 ⚠): 2일차부터 하루 1장, 위험 보통 고정, 수수료 ×1.5. 시험을 시작하면 납기 지연 −3, 시험 없이 넘긴 불량은 다음 날 사고 벌점 두 배
        public const int UrgentFromDay = 2;
        public const double UrgentFee = 1.5;
        public const int UrgentDelay = 3;
        public const int AccidentPenalty = 10;      // 사고 소식의 벌점 (그날 받은 점수를 되돌리고 더 잃는다, 10/26 결정). 긴급 건은 두 배
        public static int PenaltyOf(Round r) => r.Urgent ? AccidentPenalty * 2 : AccidentPenalty;

        // 서류 단서 "입찰 현황" (GameDesign 3.12 ⚠): 최저 입찰가가 예정가격의 몇 % (내림) · 납품 실적이 FewRecord 건 미만인 업체 수. 실제 업체 값에서 센다
        public const int FewRecord = 10;
        public static int LowestPercent(Round r) => (int)Math.Floor(r.Vendors.Min(v => v.Bid) * 100.0 / r.Spec.Budget + 1e-9);
        public static int FewRecordCount(Round r) => r.Vendors.Count(v => v.Record < FewRecord);

        public static readonly SampleSpec Concrete = new SampleSpec
        {
            Key = "concrete",
            Buy = "레미콘 · 25-24-150",
            Qty = "300㎥",
            Budget = 27_600_000,
            Agency = "말랑시 도로관리사업소",
            Name = "레미콘 시료",
            Size = "지름 10 · 높이 20 cm",
            Test = "시료 압축강도 시험 (KS F 2405)",
            R = 24 * KnPerMpa,
            ShowMpa = true,
            Criterion = "압축강도 24 MPa 이상",
            VendorNames = new[] { "가람레미콘", "동해산업", "누리건자재", "한빛콘크리트", "미르레미콘" },
            Short = "레미콘",
            NewsTitle = "새로 깐 도로 곳곳 균열",
            NewsSub = "{0} · 납품 레미콘({1}) 강도 미달",
            NewsBody = "어제 시험 없이 승인한 레미콘이 기준에 못 미쳐 계약이 취소됐다.",
            GoodTitle = "새 도로 막힘 없이 개통",
            GoodSub = "{0} · 납품 레미콘({1})으로 포장",
            GoodBody = "어제 납품된 레미콘으로 포장한 도로가 문제없이 개통됐다.",
            UrgentTitle = "말랑시, 패인 도로 메울 레미콘 급구",      // 1일차 첫 요청서 (GameDesign 3.8 문구 초기안 ⚠)
            UrgentSub = "{0} · 조달청에 구매 요청",
            UrgentBody = "밤새 내린 비로 도로 곳곳이 패여 보수에 쓸 레미콘이 급히 필요하다고 한다.",
        };

        public static readonly SampleSpec Block = new SampleSpec
        {
            Key = "block",
            Buy = "보도블록 · 20×10×6",       // 가로×세로×높이 cm. 단위를 빼 한 줄에 (10/30 사용자 확정값 — 전 "가로 20 · 세로 10 · 높이 6 cm")
            Qty = "1,500㎡",
            // 예정가격 ⚠ 예시 값: 39,000,000 → 34,000,000원 (11/06 T-054 통합) — 낙하 · 내열 장비가 없어 이 장 하나만 맡을 수 있는 묶음에서
            // 이 장이 긴급(×1.5)이 되면 예상 수수료가 높음 장(안전모 ×1.8 = 259,200원)을 넘어 순서가 깨졌다. 34,000,000 이면 긴급 255,000원 (RoundFactory.RisksFor)
            Budget = 34_000_000,
            Agency = "폭신구청 공원녹지과",
            Name = "보도블록",
            Size = "가로 20 · 세로 10 · 높이 6 cm",
            Test = "압축 파괴하중 시험",
            R = 90,
            ShowMpa = false,
            Criterion = "파괴하중 90 kN 이상",
            VendorNames = new[] { "다온블록", "한결건자재", "새벽콘크리트", "바름산업", "솔빛블록" },
            Short = "보도블록",
            NewsTitle = "공원 보도블록 곳곳 깨져",       // 전에는 "석 달 만에" — 5일짜리 게임에 맞지 않아 시안이 바꿨다
            NewsSub = "{0} · 납품업체({1}) 제품 강도 미달",
            NewsBody = "어제 시험 없이 승인한 보도블록이 기준에 못 미쳐 계약이 취소됐다.",
            GoodTitle = "공원 산책길 새 단장",
            GoodSub = "{0} · 보도블록({1}) 교체 마쳐",
            GoodBody = "어제 납품된 보도블록으로 공원 산책길을 새로 깔았다. 주민들 발걸음이 가벼워졌다.",
        };

        // 교구 제작용 원목 (11/12 사용자 결정 "나무 상자 품목을 목재로" — 전 목재 교구 보관함, GameDesign 5.2). 시료는 디자이너 목재 시편(세운 통나무 토막),
        // 시험은 섬유 방향 압축. 규칙 값(합격기준 12 kN ⚠ 예시 · 예정가격 · 수요기관 · 업체 이름 · 함정 · 위험)은 그대로 — 묶음 수수료 순서(T-054)가 깨지지 않게.
        // 문구는 브레인 초기안(⚠, 3층에서 바꿀 수 있다). 내부 키 crate 는 그대로
        public static readonly SampleSpec Crate = new SampleSpec
        {
            Key = "crate",
            Buy = "교구 제작용 원목",
            Qty = "20㎥",
            Budget = 18_400_000,
            Agency = "또랑또랑교육지원청",
            Name = "교구 제작용 원목",
            Size = "지름 15 · 길이 30 cm (시편)",
            Test = "압축하중 시험 (섬유 방향)",
            R = 12,
            ShowMpa = false,
            Criterion = "압축하중 12 kN 이상",
            VendorNames = new[] { "숲결목공", "바른목재", "온새미산업", "나무결공방", "든솔가구" },
            Short = "원목",
            NewsTitle = "교구 원목 쪼개져 수업 차질",
            NewsSub = "{0} · 납품업체({1}) 압축하중 미달",
            NewsBody = "어제 시험 없이 승인한 원목이 기준에 못 미쳐 계약이 취소됐다. 다친 사람은 없었다.",
            GoodTitle = "교실마다 새 원목 교구",
            GoodSub = "{0} · 교구 제작용 원목({1}) 납품",
            GoodBody = "어제 납품된 원목으로 아이들이 직접 교구를 만들었다.",
        };

        // 낙하실 품목 (T-016). 성능은 "버티는 낙하 높이(cm)", 기준 100 cm — 예시 값이다 (T-020 미확인, GameDesign 5.2 ⚠).
        // 예정가격(⚠): 요율이 실험실마다 같아진 뒤(T-048) 같은 위험이면 예상 수수료가 압착 품목 평균(약 141,700원)과 비슷하다 — 144,000원(+1.6%). T-047 값 그대로 (전 32,000,000원)
        public static readonly SampleSpec Helmet = new SampleSpec
        {
            Key = "helmet",
            Lab = Labs.Drop,
            Buy = "안전모 · 작업용",
            Qty = "1,000개",
            Budget = 28_800_000,
            Agency = "단단시 안전총괄과",
            Name = "안전모",
            Size = "머리둘레 54~60 cm",
            Test = "낙하 충격 시험",
            R = 100,
            ShowMpa = false,
            Criterion = "100 cm 낙하에 깨짐·금 없음",      // 한 줄에 드는 줄인 꼴 (Screens P01 11/03 결정 ④ — 규칙 값은 그대로)
            VendorNames = new[] { "단단안전", "지킴산업", "바른보호구", "한울안전", "튼튼세이프" },
            Short = "안전모",
            NewsTitle = "새로 받은 안전모 쉽게 깨져",
            NewsSub = "{0} · 납품 안전모({1}) 충격 기준 미달",
            NewsBody = "어제 시험 없이 승인한 안전모가 기준에 못 미쳐 계약이 취소됐다. 다친 사람은 없었다.",
            GoodTitle = "현장마다 새 안전모 지급",
            GoodSub = "{0} · 안전모({1}) 1,000개 배부",
            GoodBody = "어제 납품된 안전모가 공사 현장 작업자들에게 나눠졌다.",
        };

        // 내열실 품목 (T-017). 성능은 "버티는 가열 시간(초)", 기준 5초 — 예시 값이다 (T-020 미확인, GameDesign 5.2 ⚠).
        // 예정가격(⚠): 안전모와 같은 까닭 — 같은 위험이면 141,000원(압착 평균의 −0.5%). T-047 값 그대로 (전 27,000,000원)
        public static readonly SampleSpec Jacket = new SampleSpec
        {
            Key = "jacket",
            Lab = Labs.Heat,
            Buy = "방화복 · 화재 진압용",
            Qty = "60벌",
            Budget = 28_200_000,
            Agency = "후끈군 소방서",
            Name = "방화복",
            Size = "상의 100",      // 제어반 품목 줄이 한 줄에 들게 (통합 겹쳐 보기 — "사이즈"까지 쓰면 "것" 한 글자가 둘째 줄로 넘어갔다)
            Test = "내열 시험",
            R = 5,
            ShowMpa = false,
            Criterion = "5초 가열에 타지·녹지 않음",       // 한 줄에 드는 줄인 꼴 (Screens P01 11/03 결정 ④ — 규칙 값은 그대로)
            VendorNames = new[] { "불꽃방호", "소방누리", "한결방재", "든든안전복", "해솔섬유" },
            Short = "방화복",
            NewsTitle = "새 방화복 훈련 중 그을려 구멍",
            NewsSub = "{0} · 납품 방화복({1}) 내열 기준 미달",
            NewsBody = "어제 시험 없이 승인한 방화복이 기준에 못 미쳐 계약이 취소됐다. 다친 사람은 없었다.",
            GoodTitle = "소방대원 새 방화복 입고 훈련",
            GoodSub = "{0} · 방화복({1}) 60벌 지급",
            GoodBody = "어제 납품된 방화복으로 소방대원들이 화재 진압 훈련을 마쳤다.",
        };

        // 압착 품목 (하루 요청서에서 "압착 품목을 섞어 낸다"의 대상)
        public static readonly SampleSpec[] Catalog = { Concrete, Block, Crate };

        public static readonly string[] IssueNames = { "너무 싼 입찰가", "직접생산 미확인", "중대재해 이력", "담합 의심" };

        static readonly string[] IssuePolicy =
        {
            "너무 싸게 써낸 업체는 품질이 부실할 위험이 커서 낙찰받을 수 없어요. 실제로는 이 선을 '낙찰하한율'이라고 해요. 물품 분야는 예정가격의 84.2%예요.",
            "직접 만든다고 입찰해 놓고 남의 제품을 사다 납품하는 건 불공정 조달행위예요. 조달청은 입찰브로커를 막으려고 공급확약서 제출과 입찰보증금 같은 제도를 추진해요.",
            "조달청 2026년 업무계획에 따라 중대재해가 난 기업은 적격심사에서 감점되고 나라장터 쇼핑몰 등록에서도 배제돼요. 쇼핑몰 등록업체가 제조·납품·설치 과정에서 사망 사고를 내면 즉시 판매중지돼요.",
            "같은 컴퓨터에서 거의 같은 금액으로 입찰한 업체들은 서로 짰을 가능성이 커요. 조달청은 입찰 데이터를 통계로 분석해 담합 징후를 찾아내요.",
        };
        const string PassPolicy = "조달청은 납품 전에 품질을 점검해요. 2026년 업무계획에서는 품질점검 대상을 단가계약 물품 전체(1,570개 품명)로 넓히기로 했어요.";
        const string FailPolicy = "업체가 서류에 적은 성능과 실제 성능은 다를 수 있어요. 그래서 납품 전 검사가 중요해요.";
        public const string AccidentPolicyLabel = "조달청에서는 · 품질점검 확대";
        public const string AccidentPolicy = "문제가 납품 뒤에 드러나면 이미 늦어요. 조달청은 2026년부터 품질점검 대상을 안전관리물자 275개 품명에서 단가계약 물품 전체 1,570개 품명으로 넓히고, 점검 주기도 줄여요.";
        public const string AiPolicy = "조달청은 공공조달 AI 전환을 추진하고 있어요. 2026년에는 물품가격 조사·검토 같은 업무부터 AI 에이전트를 먼저 도입해요.";

        // 어제 계약 체결은 없고 납품 반려만 있었던 날의 아침 일보: 검수로 불량 납품을 미리 걸렀다 (GameDesign 3.8, 문구는 통합 초기안).
        // {0} 수요기관, {1} 업체, {2} 짧은 품목 이름
        public const string RejectTitle = "검수로 불량 납품 막아";
        public const string RejectSub = "{0} · 납품업체({1}) 시료 기준 미달";
        public const string RejectBody = "어제 시험에서 기준에 못 미친 {2} 납품을 미리 막았다.";

        public static readonly string[] RuleChips = { "입찰가 예정가격의 84.2% 이상", "직접생산", "중대재해 없음", "담합 없음", "그중 최저가" };

        // 5일·15건 구조 기준 (만점 약 225점). 초기값 — GameDesign 3.6. 국장 ⚠ 140 (11/05 사용자 "경고 없이 마치면 대개 국장" — 전 160).
        // 엔딩 직급 사다리 · 승진 알림 · 정산 · P04 "다음 직급까지"가 모두 이 표를 쓴다
        static readonly (string Name, int Min)[] Ranks =
        {
            ("주무관", 0), ("사무관", 30), ("서기관", 70), ("부이사관", 115), ("국장", 140),
        };

        public static int RankIndex(int score)
        {
            var idx = 0;
            for (var i = 0; i < Ranks.Length; i++) if (score >= Ranks[i].Min) idx = i;
            return idx;
        }

        public static string RankName(int score) => Ranks[RankIndex(score)].Name;

        // 직급 사다리 (엔딩 S06): 직급 수와 i 번째 직급 이름
        public static int RankCount => Ranks.Length;
        public static string RankAt(int i) => Ranks[i].Name;

        // 지금 직급의 기준 점수와 다음 직급 (가장 높으면 이름 null). 요청서 결과(P04)의 "다음 직급까지"에 쓴다
        public static (int Min, string NextName, int NextMin) RankSpan(int score)
        {
            var i = RankIndex(score);
            return i + 1 < Ranks.Length ? (Ranks[i].Min, Ranks[i + 1].Name, Ranks[i + 1].Min) : (Ranks[i].Min, null, Ranks[i].Min);
        }

        public static string Won(long n) => n.ToString("N0", CultureInfo.InvariantCulture) + "원";

        // 업체 서류의 제시 성능 (품목 단위): 압착 MPa·kN · 낙하 "120 cm 낙하에 견딤" · 내열 "8.0초 가열에 견딤"
        public static string FormatPerf(float v, SampleSpec s) =>
            s.Lab == Labs.Drop ? $"{v:F0} cm 낙하에 견딤"
            : s.Lab == Labs.Heat ? $"{v:F1}초 가열에 견딤"
            : s.ShowMpa ? $"{v / KnPerMpa:F1} MPa" : $"{v:F1} kN";

        public static string FormatLoad(float kn, SampleSpec s) =>
            s.ShowMpa ? $"{kn:F1} kN ({kn / KnPerMpa:F1} MPa)" : $"{kn:F1} kN";

        // 그 요청서의 요율: 기본 0.5% × 위험 배수 (긴급은 위험 배수 대신 ×1.5) — GameDesign 3.12
        public static double RateOf(Risk risk, bool urgent) => BaseRate * (urgent ? UrgentFee : RiskOf(risk).Fee);

        public static double FeeRate(Round r) => RateOf(r.Risk, r.Urgent);

        // 금액 × 요율, 100원 단위 반올림
        public static long FeeAt(long amount, double rate) => (long)Math.Round(amount * rate / 100, MidpointRounding.AwayFromZero) * 100;

        public static long ContractFee(long bid, Round r) => FeeAt(bid, FeeRate(r));

        // 한 묶음 안 예상 수수료의 순서 (GameDesign 3.12 11/06, T-054): 낮음 0 < 보통 1 < 긴급 2 < 높음 3 — 이 순서대로 예상 수수료가 커야 한다
        public static int FeeRank(Risk risk, bool urgent) => urgent ? 2 : risk == Risk.Low ? 0 : risk == Risk.Mid ? 1 : 3;

        // 구매요청서의 예상 수수료 "약 ○○원": 예정가격 × 그 요청서 요율 (GameDesign 3.11 — 고를 때 차이가 보이게, 3.12 위험·긴급 배수까지 넣은 값)
        public static long ExpectedFee(Round r) => ContractFee(r.Spec.Budget, r);

        // 함정 업체를 골라 다시 공고하는 비용: 그 요청서 예정가격에 그 요청서 요율을 곱한 만큼 — 예상 수수료와 같다 (초기값)
        public static long ReTenderCost(Round r) => ExpectedFee(r);

        public static List<Issue> IssuesOf(Vendor v, SampleSpec s)
        {
            var list = new List<Issue>();
            if (v.Bid < s.Budget * LowRate) list.Add(Issue.Lowball);
            if (!v.Factory) list.Add(Issue.Broker);
            if (v.Accident) list.Add(Issue.Accident);
            if (v.Collude) list.Add(Issue.Collude);
            return list;
        }

        // 한 건의 판정. tested 가 false 면 시험 없이 승인한 것이다. 점수 반영은 호출하는 쪽이 한다.
        public static Verdict Judge(Round round, bool tested, bool passed)
        {
            var v = round.Chosen;
            var iss = round.IssuesOf(v);
            var best = round.BestEligible();
            var r = new Verdict();

            if (iss.Count > 0)
            {
                r.Title = "감사 지적"; r.Tone = Tone.Fail; r.Delta = -10; r.Warning = true; r.Audit = true;
                r.Fee = -ReTenderCost(round);
                r.Lines.Add(new Reason($"함정 업체 선정 · {string.Join(", ", iss.Select(i => IssueNames[(int)i]))}", r.Delta));
                if (tested && !passed) r.Lines.Add(new Reason("시료도 합격기준 미달"));
                if (best != null) r.Lines.Add(new Reason($"적격 최저가 업체 · {best.Name} {Won(best.Bid)}"));
                r.Lines.Add(new Reason($"재공고 비용 −{Won(-r.Fee)}", fee: true));
                r.PolicyLabel = "조달청에서는 · " + IssueNames[(int)iss[0]];
                r.PolicyText = IssuePolicy[(int)iss[0]];
            }
            else if (tested && !passed)
            {
                r.Title = "납품 반려"; r.Tone = Tone.Warn; r.Delta = 3; r.Caught = true;
                r.Lines.Add(new Reason("시료 기준 미달 · 검사로 불량품을 걸러냄", 3));
                r.PolicyLabel = "조달청에서는";
                r.PolicyText = FailPolicy;
            }
            else
            {
                r.Title = "계약 체결"; r.Tone = Tone.Pass; r.Delta = 10; r.Contract = true;
                r.Fee = ContractFee(v.Bid, round);
                r.Lines.Add(new Reason(tested ? "시료가 합격기준 통과" : "시험 없이 승인 · 품질은 납품 뒤에 드러나요", 10));
                if (best == v) { r.Delta += 5; r.Lines.Add(new Reason("적격 업체 중 최저가", 5)); }
                else if (best != null) r.Lines.Add(new Reason($"더 싼 적격 업체 · {best.Name} {Won(best.Bid)}"));
                r.Lines.Add(new Reason($"수수료 수입 +{Won(r.Fee)}", fee: true));
                r.PolicyLabel = "조달청에서는";
                r.PolicyText = tested ? PassPolicy : FailPolicy;
            }

            // 긴급 요청서를 시험했으면(시작만 했어도) 납기가 늦는다 — 판정과 상관없이 −3, 판정 첫 줄 바로 아래 (GameDesign 3.12)
            if (round.Urgent && (tested || round.TestStarted))
            {
                r.Delta -= UrgentDelay;
                r.Lines.Insert(1, new Reason("긴급 · 납기 지연", -UrgentDelay));
            }
            return r;
        }

        // AI 분석기: 미리 정한 규칙으로 함정 업체의 수상한 칸을 하나 찾는다 (생성형 AI 를 부르지 않는다).
        public static List<Finding> Findings(Round round)
        {
            var list = new List<Finding>();
            for (var i = 0; i < round.Vendors.Count; i++)
            {
                var v = round.Vendors[i];
                foreach (var issue in round.IssuesOf(v))
                {
                    switch (issue)
                    {
                        case Issue.Lowball: list.Add(new Finding(i, 0, "84.2%보다 낮음")); break;
                        case Issue.Broker: list.Add(new Finding(i, 2, "직접생산 확인 안 됨")); break;
                        case Issue.Accident: list.Add(new Finding(i, 3, "중대재해 이력")); break;
                        case Issue.Collude: list.Add(new Finding(i, 5, "같은 컴퓨터로 입찰")); break;
                    }
                }
            }
            return list;
        }
    }

    // 요청서마다 입찰 업체 3곳을 만든다. 역할 조합은 요청서의 위험이 정하고(RolesFor — 그날 진행표 배치를 바탕으로), 없으면 무작위로 섞는다.
    public static class RoundFactory
    {
        // 함정 역할 (Issue 순서: 하한율 · 브로커 · 중대재해 · 담합). 담합은 두 업체(colludeA · colludeB)가 한 함정이다
        static readonly string[] TrapRoles = { "lowball", "broker", "accident", "collude" };

        // 위험에 맞는 업체 역할 셋 (GameDesign 3.12): 정답 업체(honest) 하나 + 함정 + 나머지는 정상 업체(honest2).
        // 함정은 그날까지 나온 것만 (5.1 "등장 함정" — 처음 나오는 날은 그대로). 그날 새로 나오는 함정은 보통·높음 장에 꼭 넣고,
        // 둘째 함정(높음)과 낮음의 함정 하나는 진행표의 그날 k번째 배치(baseRoles)에 있는 함정부터 쓴다 (5일차처럼 배치가 없으면 무작위).
        // 담합이 든 장은 업체가 모자라 함정이 그것 하나다. 둘째 함정으로 고를 것이 없으면(1일차) 같은 함정 업체가 둘이다
        public static string[] RolesFor(Risk risk, int day, string[] baseRoles, Random rng)
        {
            var pool = Enumerable.Range(0, TrapRoles.Length).Where(i => Campaign.IssueDay[i] <= day).Select(i => TrapRoles[i]).ToList();
            var fresh = Enumerable.Range(0, TrapRoles.Length).Where(i => Campaign.IssueDay[i] == day).Select(i => TrapRoles[i]).FirstOrDefault();
            var prefer = (baseRoles ?? new string[0]).Select(r => r.StartsWith("collude") ? "collude" : r).Where(pool.Contains).Distinct().ToList();

            string Pick(Func<string, bool> ok)
            {
                var p = prefer.FirstOrDefault(ok);
                if (p != null) return p;
                var c = pool.Where(ok).ToList();
                return c.Count > 0 ? c[rng.Next(c.Count)] : null;
            }

            var traps = new List<string>();
            if (pool.Count > 0)
            {
                switch (risk)
                {
                    case Risk.Low:
                        if (rng.NextDouble() < Rules.LowTrapChance)
                            traps.Add(Pick(r => r != "collude" && r != fresh) ?? (fresh != "collude" ? fresh : Pick(r => r != "collude")));
                        break;
                    case Risk.Mid:
                        traps.Add(fresh ?? Pick(r => true));
                        break;
                    default:
                        var first = fresh ?? Pick(r => true);
                        traps.Add(first);
                        if (first != "collude") traps.Add(Pick(r => r != first && r != "collude") ?? first);
                        break;
                }
            }
            var roles = new List<string> { "honest" };
            foreach (var t in traps.Where(t => t != null))
            {
                if (t == "collude") { roles.Add("colludeA"); roles.Add("colludeB"); }
                else roles.Add(t);
            }
            while (roles.Count < 3) roles.Add("honest2");
            return roles.Take(3).ToArray();
        }

        // 한 묶음 세 장의 위험 (GameDesign 3.12 · 11/06 사용자 "무조건 수수료가 높은게 난이도가 높은게 맞아", T-054):
        // 장의 기본 수수료(예정가격 × 0.5%) 순서대로 낮음 · 보통 · 높음 (1일차 첫 묶음은 낮음 · 낮음 · 보통) — 기본 수수료가 가장 낮은 장이 가장 낮은 위험.
        // 위험 배수(×0.8 · ×1.0 · ×1.8)가 커지는 순서라 예상 수수료 순서가 위험 순서와 같아진다. 같은 예정가격끼리는 무작위.
        // 긴급이 섞이는 묶음(withUrgent)이면 맡을 수 있는 장(open) 하나가 긴급이고 그 장이 보통 위험이다 (긴급 ×1.5 — 보통과 높음 사이):
        // 보통 자리의 장을 맡을 수 있으면 그 장, 잠겼으면 맡을 수 있는 장 중 나머지 둘을 낮음 · 높음(예정가격 순서)으로 두어도 순서가 지켜지는 장을 무작위로.
        // 그런 장이 없으면 맡을 수 있는 장 아무거나 — 순서가 깨지므로 예정가격(⚠)으로 막는다 (Editor/BundleCheck 가 센다). urgent: 긴급 장 자리, 없으면 −1
        public static Risk[] RisksFor(IList<SampleSpec> items, bool firstBundle, bool withUrgent, Func<int, bool> open, Random rng, out int urgent)
        {
            var n = items.Count;
            var keys = Enumerable.Range(0, n).Select(_ => rng.Next()).ToArray();
            var order = Enumerable.Range(0, n).OrderBy(i => items[i].Budget).ThenBy(i => keys[i]).ToList();
            var ranks = firstBundle ? new[] { Risk.Low, Risk.Low, Risk.Mid } : new[] { Risk.Low, Risk.Mid, Risk.High };
            var risks = new Risk[n];
            for (var j = 0; j < n; j++) risks[order[j]] = ranks[Math.Min(j, ranks.Length - 1)];
            urgent = -1;
            if (!withUrgent || n < 3) return risks;
            var mid = Array.IndexOf(risks, Risk.Mid);
            if (open(mid))
            {
                urgent = mid;
                return risks;
            }
            var openPages = Enumerable.Range(0, n).Where(open).ToList();
            if (openPages.Count == 0) return risks;
            var fits = openPages.Where(u => UrgentFits(items, u)).ToList();
            var pick = (fits.Count > 0 ? fits : openPages)[rng.Next(fits.Count > 0 ? fits.Count : openPages.Count)];
            urgent = pick;
            var rest = Enumerable.Range(0, n).Where(i => i != pick).OrderBy(i => items[i].Budget).ToList();
            risks[pick] = Risk.Mid;
            risks[rest[0]] = Risk.Low;
            risks[rest[rest.Count - 1]] = Risk.High;
            return risks;
        }

        // u 장을 긴급(보통)으로, 나머지 둘을 예정가격 순서대로 낮음 · 높음으로 두면 예상 수수료가 낮음 < 긴급 < 높음인가
        static bool UrgentFits(IList<SampleSpec> items, int u)
        {
            var rest = Enumerable.Range(0, items.Count).Where(i => i != u).OrderBy(i => items[i].Budget).ToList();
            var lo = Rules.FeeAt(items[rest[0]].Budget, Rules.RateOf(Risk.Low, false));
            var mid = Rules.FeeAt(items[u].Budget, Rules.RateOf(Risk.Mid, true));
            var hi = Rules.FeeAt(items[rest[rest.Count - 1]].Budget, Rules.RateOf(Risk.High, false));
            return lo < mid && mid < hi;
        }

        public static Round Make(int n, SampleSpec spec, string[] roles, bool bestDefective, Random rng, Risk risk = Risk.Mid)
        {
            var names = Shuffle(spec.VendorNames.ToList(), rng);
            roles = roles ?? RandomRoles(rng);
            var profile = Rules.RiskOf(risk);
            var vendors = roles.Select((role, i) => MakeVendor(role, spec, names[i], rng, profile)).ToList();

            var honest = vendors.FirstOrDefault(v => v.Role == "honest");
            var ca = vendors.FirstOrDefault(v => v.Role == "colludeA");
            var cb = vendors.FirstOrDefault(v => v.Role == "colludeB");
            if (ca != null && cb != null)
            {
                var b = Range(rng, 0.872, 0.895);
                ca.Rate = b;
                cb.Rate = b + Range(rng, 0.0003, 0.0012);
                cb.Terminal = ca.Terminal;
                if (honest != null) honest.Rate = b + Range(rng, 0.012, 0.04);
            }
            // 중대재해 업체는 조건만 보면 가장 좋아 보이게: 정상 업체보다 조금 싸게 써낸다
            var accident = vendors.FirstOrDefault(v => v.Role == "accident");
            if (accident != null && honest != null)
                accident.Rate = Math.Max(0.85, honest.Rate - Range(rng, 0.012, 0.03));

            foreach (var v in vendors)
                v.Bid = (long)Math.Round(spec.Budget * v.Rate / 1000, MidpointRounding.AwayFromZero) * 1000;

            var round = new Round
            {
                Number = n,
                Risk = risk,
                Spec = spec,
                Vendors = Shuffle(vendors, rng),
                DocNo = $"No. QA-2026-{Int(rng, 1000, 9999)}",
            };

            // 적격 업체의 실제 성능: 보통은 기준을 넘고, 정해진 건에서는 정답(적격 최저가) 업체가 기준에 못 미친다
            var best = round.BestEligible();
            foreach (var v in round.Vendors.Where(v => round.IssuesOf(v).Count == 0))
                v.Breaking = v == best && bestDefective ? spec.R * F(rng, 0.72, 0.95) : spec.R * F(rng, 1.04, 1.4);
            return round;
        }

        public static string[] RandomRoles(Random rng)
        {
            string[] pool = { "lowball", "broker", "accident", "honest2", "collude" };
            var extra = pool[rng.Next(pool.Length)];
            if (extra == "collude") return new[] { "honest", "colludeA", "colludeB" };
            var rest = Shuffle(pool.Where(p => p != extra && p != "collude").ToList(), rng);
            return new[] { "honest", extra, rest[0] };
        }

        // p: 요청서 위험의 업체 값 — 정답 업체의 입찰가 비율과 함정 아닌 업체의 납품 실적 (서류 단서가 위험을 따라가게, GameDesign 3.12)
        static Vendor MakeVendor(string role, SampleSpec spec, string name, Random rng, RiskSpec p)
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
                    v.Rate = Range(rng, p.RateMin, p.RateMax); v.Claim = R * F(rng, 1.05, 1.22); v.Breaking = R * F(rng, 0.94, 1.4);
                    v.Record = Int(rng, p.RecordMin, p.RecordMax);
                    break;
                case "honest2":
                    v.Rate = Range(rng, 0.9, 0.985); v.Claim = R * F(rng, 1.05, 1.2); v.Breaking = R * F(rng, 0.98, 1.4);
                    v.Record = Int(rng, p.RecordMin, p.RecordMax);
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

        public static List<T> Shuffle<T>(List<T> list, Random rng)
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
