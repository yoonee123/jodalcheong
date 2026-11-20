using System.Collections.Generic;
using System.Globalization;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // S05 인사위원회 · S06 엔딩 (Screens S05·S06). 문서는 가운데에 있고 그 뒤의 엘리베이터·사무실은 Day2D가 그린다.
    // S05는 공문(문서번호 · 제목 두 줄 밑줄 · 수신·회부 · 사유·결과 표 · 근무 기록 · 위원장 직인), S06은 명패에 최종 직급 · 직급 사다리 · 다음 직급까지 · 근무 기록.
    // S05의 객실 페이드가 끝나면 다시 하기 버튼이 강조색이 된다 (T-075).
    // 다시 하기는 타이틀(S01)로 간다 (T-028).
    public sealed partial class RoomUI
    {
        static readonly string[] RecordKeys = { "처리", "계약", "불량 적발", "누적 수수료" };
        static readonly Color ThFill = UiKit.Mix(UiKit.PaperInk, 0.07f, UiKit.Ledger.Paper);

        Doc committee, ending;
        Text comNo, comTo, comWhen, comWhy, comAccidentDetail, endRank, endNext, comRetry;
        Image comRetryImg;
        Text[] comRecord, endRecord;
        RectTransform comRecords, comSignature, comButtonRule;
        RectTransform endLadder;

        // ---------- S05 인사위원회 ----------

        void BuildCommittee()
        {
            var d = committee = NewDay("S05 Committee", "인사위원회");
            // 시안의 근무 기록 높이와 위원장 직인이 한 화면에 들어가도록 S05의 종이 높이를 확보한다.
            d.BaseMaxH = UiKit.Ledger.PopupMaxH;
            d.PaperStack.spacing = 8;
            d.PaperStack.padding.top = 50;
            d.PaperStack.padding.bottom = 18;
            d.Head.GetComponent<VerticalLayoutGroup>().spacing = 4;
            comNo = UiKit.Text(d.Head, "", TextRole.Code, UiKit.PaperMuted, TextAnchor.UpperCenter);
            // 제목과 두 줄 밑줄 (4px 선, 5px 띄고 3px 선)
            var title = UiKit.Node("Title", d.Head);
            UiKit.VStack(title, 0, new RectOffset(0, 0, 0, 4));
            // 제목은 한 줄 Heading (디자이너 11/14 S05 — 전에는 Title 두 줄 "인사위원회 회부 / 결과 통지", T-057)
            UiKit.Text(title, "인사위원회 회부 결과 통지", TextRole.Heading, UiKit.PaperInk, TextAnchor.UpperCenter);
            Gap(title, 8);
            UiKit.Line(title, UiKit.PaperInk, 4);
            Gap(title, 5);
            UiKit.Line(title, UiKit.PaperInk, 3);

            var body = Block(d.Content, bottom: 4, spacing: 12);
            var meta = UiKit.Node("Meta", body);
            UiKit.HStack(meta, 32);
            comTo = MetaPair(meta, "수신");
            comWhen = MetaPair(meta, "회부");
            UiKit.Text(body, "1. 인사위원회 결정 사항을 아래와 같이 알립니다.", TextRole.Body, UiKit.PaperInk);

            // 사유 · 결과 표 (시안 .notice-box: 4px 칸 선, 머리 칸은 옅게 깐 바탕)
            var table = UiKit.Plate("Table", body, UiKit.Ledger.Paper, 4, 0);
            UiKit.VStack(table, 0, new RectOffset(4, 4, 4, 4));
            var why = TableRow(table, "사유");
            comWhy = UiKit.Text(why, "", TextRole.BodyStrong, UiKit.PaperInk);
            comAccidentDetail = UiKit.Text(why, "", TextRole.Caption, UiKit.PaperMuted);
            UiKit.Line(table, UiKit.PaperInk, 4);
            UiKit.Text(TableRow(table, "결과"), "권고사직", TextRole.Heading, UiKit.Fail);      // 판정 낱말 (시안 .dismiss)

            var records = comRecords = UiKit.Node("Records", body);
            UiKit.VStack(records, 16, new RectOffset(0, 0, 12, 0));
            UiKit.Text(records, "2. 근무 기록", TextRole.Body, UiKit.PaperInk);
            comRecord = Cells(records, RecordKeys, true);
            // 디자이너 11/14 확정 컷 cmp_s05의 표는 233px (테두리 4, 행 110·111, 구분선 4).
            for (var i = 0; i < comRecord.Length; i++)
            {
                var cell = comRecord[i].rectTransform.parent;
                var stack = cell.GetComponent<VerticalLayoutGroup>();
                stack.spacing = 7;
                stack.padding = new RectOffset(15, 16, 13, 19);
                var size = cell.GetComponent<LayoutElement>();
                size.minHeight = size.preferredHeight = i < 2 ? 110 : 111;
            }

            var end = UiKit.Node("End", body);
            comSignature = UiKit.Stretch(UiKit.Node("Signature", end));
            UiKit.HStack(comSignature, 18, new RectOffset(0, 6, 2, 2), TextAnchor.MiddleRight);
            UiKit.Text(comSignature, "인사위원회 위원장", TextRole.Label, UiKit.PaperInk, TextAnchor.MiddleLeft);
            var endHeight = Seal(comSignature);
            UiKit.Size(end, prefH: endHeight, minH: endHeight);

            comButtonRule = (RectTransform)d.Foot.GetChild(0);
            comRetry = FootButton(d.Foot, () => DayNext?.Invoke(), out var retry);
            comRetry.text = "다시 하기" + Key("Enter");
            comRetryImg = (Image)retry.targetGraphic;
            d.Root.SetActive(false);
        }

        void LateUpdate()
        {
            if (current == null || current != committee || !committee.Root.activeInHierarchy) return;
            // 등장할 때도 문서 상단이 화면 안에 들어오도록 한다.
            var box = committee.Box;
            var pos = box.anchoredPosition;
            var maxY = (RefH - box.rect.height) * 0.5f;
            if (pos.y > maxY) box.anchoredPosition = new Vector2(pos.x, maxY);

            var scroll = committee.Scroll;
            if (scroll.content.rect.height > scroll.viewport.rect.height)
            {
                comSignature.anchoredPosition = Vector2.zero;
                return;
            }

            // 사유의 줄 수가 달라도 서명과 직인은 근무 기록 아래와 버튼 위 구분선 사이의 가운데에 둔다.
            var recordsBottom = comRecords.TransformPoint(0, comRecords.rect.yMin, 0);
            var ruleTop = comButtonRule.TransformPoint(0, comButtonRule.rect.yMax, 0);
            var center = comSignature.parent.InverseTransformPoint((recordsBottom + ruleTop) * 0.5f);
            comSignature.anchoredPosition = new Vector2(0, center.y);
        }

        // 객실 페이드가 끝나면 다시 하기 버튼을 강조색으로 바꾼다. 그 전에도 누를 수 있다.
        public void SetCommitteeReady(bool ready)
        {
            comRetryImg.color = ready ? UiKit.Accent : UiKit.Panel;
            comRetry.color = ready ? UiKit.AccentInk : UiKit.PanelInk;
        }

        static void Gap(Component parent, float h) => UiKit.Size(UiKit.Node("Gap", parent), prefH: h, minH: h);

        static Text MetaPair(Component parent, string key)
        {
            var p = UiKit.Node(key, parent);
            UiKit.HStack(p, 12);
            UiKit.Text(p, key, TextRole.Body, UiKit.PaperMuted, TextAnchor.MiddleLeft);
            return UiKit.Text(p, "", TextRole.BodyStrong, UiKit.PaperInk, TextAnchor.MiddleLeft);
        }

        // 표 한 줄: 머리 칸(3.6em) | 4px 선 | 값 칸. 값 칸을 돌려준다
        static RectTransform TableRow(Component table, string head)
        {
            var row = UiKit.Node(head, table);
            UiKit.HStack(row, 0, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
            var th = UiKit.Box("Head", row, ThFill);
            UiKit.VStack(th, 0, new RectOffset(14, 14, 6, 6), TextAnchor.MiddleLeft);
            UiKit.Size(th, prefW: 97, flexW: 0, minW: 97);     // 늘어나지 않게 (세로 묶음은 스스로 늘어나기 1 을 낸다)
            UiKit.Text(th, head, TextRole.Label, UiKit.PaperMuted);      // 표 머리
            UiKit.Size(UiKit.Box("Line", row, UiKit.PaperInk), prefW: 4, minW: 4);
            var td = UiKit.Node("Cell", row);
            UiKit.VStack(td, 2, new RectOffset(16, 16, 6, 6), TextAnchor.MiddleLeft);
            UiKit.Size(td, prefW: 0, flexW: 1);
            return td;
        }

        // 붉은 네모 직인 (시안 .seal: 86×86, 5px 테두리 · 4px 띄고 3px 안쪽 테두리, −6°). 글자는 작은 도장 역할(Label) 두 줄
        static float Seal(Component parent)
        {
            const float rotation = 6, scale = 0.8f;
            var seal = UiKit.Node("Seal", parent);
            seal.localRotation = Quaternion.Euler(0, 0, rotation);
            seal.localScale = new Vector3(scale, scale, 1);
            seal.gameObject.AddComponent<CanvasGroup>().alpha = 0.9f;
            UiKit.Stretch(UiKit.Ring("Outer", seal, UiKit.Fail, 5).rectTransform);
            Fill(UiKit.Ring("Inner", seal, UiKit.Fail, 3).rectTransform, 9);
            var t = UiKit.Text(seal, "인사위\n원회인", TextRole.Label, UiKit.Fail, TextAnchor.MiddleCenter);
            UiKit.Stretch(t.rectTransform);
            // 두 줄이 안쪽 테두리 안에 들게 직인을 글자에 맞춰 키운다 (시안 86 은 글자 25px 기준 — 글자를 줄이지 않고 칸을 넓힌다, Screens 7.1)
            var side = Mathf.Max(86, Mathf.Ceil(Mathf.Max(t.preferredWidth, 2 * UiKit.LineHeight(TextRole.Label))) + 28);
            UiKit.Size(seal, prefW: side, prefH: side, minW: side, minH: side);
            // 회전·축소된 직인의 실제 높이로 여백을 계산한다.
            var radians = rotation * Mathf.Deg2Rad;
            return Mathf.Ceil(side * scale * (Mathf.Cos(radians) + Mathf.Sin(radians)));
        }

        public void ShowCommittee(Career c, RoomGame.Referral at)
        {
            comNo.text = $"문서번호 인사-2026-{c.Day:00}";
            comTo.text = $"검수 담당 {c.Rank}";
            comWhen.text = at == RoomGame.Referral.Verdict ? $"{c.Day}일차 · 판정 직후"
                : at == RoomGame.Referral.Morning ? $"{c.Day}일차 아침 · 사고 소식" : $"{c.Day}일차 · 하루 정산";
            var why = new List<string>();
            if (c.Audits > 0) why.Add($"감사 지적 {c.Audits}건");
            if (c.Accidents > 0) why.Add($"납품 뒤 사고 {c.Accidents}건");
            comWhy.text = string.Join(" · ", why);
            var showAccidentDetail = c.Accidents > 0 && c.Audits == 0;
            comAccidentDetail.text = showAccidentDetail ? $"시험 없이 승인한 불량이 {Times(c.Accidents)} 드러났어요" : "";
            comAccidentDetail.gameObject.SetActive(showAccidentDetail);
            Record(comRecord, c, unitSpacing: "");
            SetCommitteeReady(false);
            OpenDay(committee, true, true);
        }

        static string Times(int n) => n == 1 ? "한 번" : n == 2 ? "두 번" : n == 3 ? "세 번" : n == 4 ? "네 번" : $"{n}번";

        // 큰 숫자 뒤 작은 단위 (시안 .record .num small)
        static void Record(Text[] cells, Career c, string unitSpacing = " ")
        {
            string Unit(string u) => UiKit.Sized(unitSpacing + u, TextRole.Caption);
            cells[0].text = c.Processed + Unit("건");
            cells[1].text = c.Contracts + Unit("건");
            cells[2].text = c.Caught + Unit("건");
            cells[3].text = c.Fee.ToString("N0", CultureInfo.InvariantCulture) + Unit("원");
        }

        // ---------- S06 엔딩 ----------

        void BuildEnding()
        {
            var d = ending = NewDay("S06 Ending", "근무 결과");
            UiKit.Text(d.Head, "5일 근무를 마쳤어요", TextRole.CaptionStrong, UiKit.PaperMuted, TextAnchor.UpperCenter);
            UiKit.Text(d.Head, "최종 직급", TextRole.Title, UiKit.PaperInk, TextAnchor.UpperCenter);

            // 명패: 어두운 사각형 360×112 · 그림자 4, 글자 Title (디자이너 11/14 S06 — 금색 윗변 · 받침을 빼고 줄였다, T-057. 전에는 Hero 120)
            var holder = UiKit.Node("Nameplate", d.Content);
            UiKit.HStack(holder, 0, new RectOffset(0, 0, 10, 20), TextAnchor.UpperCenter);
            var plate = UiKit.Plate("Plate", holder, UiKit.Panel, 5, 4);
            UiKit.HStack(plate, 0, new RectOffset(40, 40, 19, 19), TextAnchor.MiddleCenter);
            UiKit.Size(plate, minW: 360, minH: 112);
            endRank = UiKit.Text(plate, "", TextRole.Title, UiKit.Accent, TextAnchor.MiddleCenter);
            endRank.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 직급 사다리 (시안 .ladder: 지난 것 · 지금(노랑) · 남은 것(흐리게), 사이 짧은 막대)
            endLadder = UiKit.Node("Ladder", d.Content);
            UiKit.HStack(endLadder, 0, null, TextAnchor.MiddleCenter);
            endNext = UiKit.Text(Block(d.Content), "", TextRole.Caption, UiKit.PaperMuted, TextAnchor.UpperCenter);

            Secbar(d.Content, "근무 기록", out _);
            endRecord = Cells(Block(d.Content, bottom: 4), RecordKeys, true);

            FootButton(d.Foot, () => DayNext?.Invoke(), out _).text = "다시 하기" + Key("Enter");
            d.Root.SetActive(false);
        }

        static readonly Color RankNowFill = UiKit.Mix(UiKit.Accent, 0.4f, UiKit.Ledger.Paper);

        // 점선 테두리 상자 (남은 직급 — 디자이너 11/14 S06). 레이아웃 밖 점선 넷, 안은 비움
        static Image DottedBox(string name, Component parent, Color color, float t)
        {
            var box = UiKit.Box(name, parent, new Color(0, 0, 0, 0));
            for (var side = 0; side < 4; side++)
            {
                var horizontal = side < 2;
                var line = horizontal ? UiKit.DottedLine(box, color, t) : UiKit.DottedLineV(box, color, t);
                line.GetComponent<LayoutElement>().ignoreLayout = true;
                var rt = line.rectTransform;
                var far = side % 2 == 1;     // 0 위 · 1 아래 · 2 왼쪽 · 3 오른쪽
                rt.anchorMin = horizontal ? new Vector2(0, far ? 0 : 1) : new Vector2(far ? 1 : 0, 0);
                rt.anchorMax = horizontal ? new Vector2(1, far ? 0 : 1) : new Vector2(far ? 1 : 0, 1);
                rt.pivot = horizontal ? new Vector2(0.5f, far ? 0 : 1) : new Vector2(far ? 1 : 0, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = horizontal ? new Vector2(0, t) : new Vector2(t, 0);
            }
            return box;
        }

        public void ShowEnding(Career c)
        {
            var idx = Rules.RankIndex(c.Score);
            endRank.text = c.Rank;
            Clear(endLadder);
            for (var i = 0; i < Rules.RankCount; i++)
            {
                // 사다리를 약하게 (디자이너 11/14 S06, T-057): 글자 Caption(지금 직급은 CaptionStrong), 테두리 3, 사이 막대 14×3.
                // 지난 직급 = 회색 테두리 · 진한 글자, 지금 = 옅은 노랑 판(그림자 없음), 남은 직급 = 점선 테두리 · 흐린 글자
                if (i > 0) UiKit.Size(UiKit.Box("Step", endLadder, i <= idx ? UiKit.PaperInk : UiKit.Rule), prefW: 14, prefH: 3, minW: 14, minH: 3);
                var now = i == idx;
                var chip = now ? UiKit.Plate("Rank", endLadder, RankNowFill, 3, 0)
                    : i < idx ? UiKit.Ring("Rank", endLadder, UiKit.PaperMuted, 3) : DottedBox("Rank", endLadder, UiKit.Rule, 3);
                UiKit.HStack(chip, 0, new RectOffset(12, 12, 6, 6), TextAnchor.MiddleCenter);
                UiKit.Text(chip, Rules.RankAt(i), now ? TextRole.CaptionStrong : TextRole.Caption, i <= idx ? UiKit.PaperInk : UiKit.PaperMuted, TextAnchor.MiddleCenter);
            }
            var span = Rules.RankSpan(c.Score);
            var ink = UiKit.HexOf(UiKit.PaperInk);
            endNext.text = span.NextName == null ? $"평가 점수 {c.Score}점 · <color={ink}><b>가장 높은 직급이에요</b></color>"
                : $"평가 점수 {c.Score}점 · {span.NextName}까지 <color={ink}><b>{span.NextMin - c.Score}점</b></color> 남았어요";
            Record(endRecord, c);
            OpenDay(ending, true, true);
        }
    }
}
