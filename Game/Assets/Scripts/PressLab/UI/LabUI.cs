using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    public enum Dock { None, Select, Choice, Test, Result }

    // 시험실 임시 HUD. 왼쪽 기둥에 서류(요청서·의뢰서)와 제어반(시험기·판정), 오른쪽 아래에 업체 선정, 위쪽에 상태 칩,
    // 시험장 위에 도장·알림, 그리고 화면 가운데 덮개(Sheet: 브리핑·정산·상점·엔딩·인사위원회).
    // 1920×1080 기준으로 짜고, Pixel Perfect Camera 가 그리는 영역(PixelCamera.ViewRect)에 크기를 맞춘다.
    public sealed partial class LabUI : MonoBehaviour
    {
        const float RefW = 1920, RefH = 1080;
        const float Margin = 40, ColW = 620;        // 왼쪽 기둥: 시험장(오른쪽)이 가리지 않게 화면 왼쪽 1/3 에 둔다
        static readonly Vector2 BayCenter = new Vector2(330, 60);   // 프레스 근처 (화면 가운데 기준)

        [SerializeField] Font font;     // 지정하면 OS 글꼴 대신 쓴다 (웹 빌드용)

        public event Action<int> PickVendor;
        public event Action<bool> HoldChanged;      // 가압 버튼이나 시험장 빈 곳을 누르고 있는지
        public event Action FinishPressed, ResultNextPressed, PressTestPressed, ApprovePressed, AiPressed;

        CanvasScaler scaler;
        RectTransform frame;
        bool showKeys;

        HoldButton sceneTouch;
        Text dayText, rankText, warnText, feeText, testText, aiText;

        RectTransform order, orderRows;
        CanvasGroup orderGroup;
        Text orderTitle, docNo;
        RectTransform verdictMark;
        Image verdictRing;
        Text verdictText;

        RectTransform selectDock, choiceDock, consoleDock, resultDock;
        Text choiceCount, pressStatus;
        Button pressTool;
        Dock dock;
        Card[] cards;
        Button aiButton;
        Text aiText2;

        Text loadText, unitText, subText, resultText, holdText, nextText;
        RectTransform barFill;
        Image fillImg, holdImg, nextImg;
        Button nextBtn;
        HoldButton hold;
        string lastLoad;

        Text resTitle, resDelta, policyLabel, policyText, resStats, resNextText;
        Text[] resLines;

        RectTransform stamp;
        CanvasGroup stampGroup;
        Image stampRing;
        Text stampWord, stampCap;
        Coroutine stampRoutine, toastRoutine, orderRoutine, dockRoutine;
        CanvasGroup toastGroup;
        Text toastText;

        sealed class Card
        {
            public Text Name;
            public Text[] Values;
            public Image[] Rows;
        }

        static readonly Color Suspicious = UiKit.Hex(0xf0a020, 0.32f);

        public Dock CurrentDock => dock;

        void Awake()
        {
            if (font != null) UiKit.FontOverride = font;
            showKeys = !Application.isMobilePlatform;

            var go = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            frame = UiKit.Node("Frame", go.transform);
            UiKit.Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RefW, RefH));

            BuildSceneTouch();
            BuildOrder();
            BuildMeta();
            BuildSelect();
            BuildChoice();
            BuildConsole();
            BuildResult();
            BuildStamp();
            BuildToast();
            BuildSheet();
            ShowDock(Dock.None);
            FitToView();
        }

        void Update() => FitToView();

        // 시험장이 그려지는 정수배 영역에 UI 틀을 맞춘다 (1080p 에서 1배, 720p 에서 2/3배)
        void FitToView()
        {
            var view = PixelCamera.ViewRect(Screen.width, Screen.height);
            var scale = Mathf.Max(0.01f, view.height / RefH);
            scaler.scaleFactor = scale;
            frame.anchoredPosition = (view.center - new Vector2(Screen.width, Screen.height) / 2) / scale;
        }

        // ---------- 시험장 빈 곳 누르기 (가압 버튼과 같은 입력) ----------

        void BuildSceneTouch()
        {
            var img = UiKit.Box("Scene Touch", frame, new Color(0, 0, 0, 0), raycast: true);
            UiKit.Stretch(img.rectTransform);
            sceneTouch = img.gameObject.AddComponent<HoldButton>();
            sceneTouch.Changed += _ => HoldChanged?.Invoke(IsHolding);
            img.gameObject.SetActive(false);
        }

        bool IsHolding => (hold != null && hold.IsDown) || (sceneTouch != null && sceneTouch.IsDown);

        // ---------- 서류 ----------

        void BuildOrder()
        {
            var paper = UiKit.Plate("Order", frame, UiKit.Paper);
            order = paper.rectTransform;
            UiKit.Anchor(order, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -Margin), new Vector2(ColW, 0));
            UiKit.VStack(paper, 0, new RectOffset(30, 30, 24, 22));
            UiKit.FitHeight(paper);
            orderGroup = paper.gameObject.AddComponent<CanvasGroup>();

            var head = UiKit.Node("Head", order);
            UiKit.HStack(head, 12, new RectOffset(0, 0, 0, 12), TextAnchor.LowerLeft);
            orderTitle = UiKit.Label(head, "구매요청서", 42, UiKit.PaperInk, bold: true);
            UiKit.Spacer(head);
            docNo = UiKit.Label(head, "", 22, UiKit.PaperInk, TextAnchor.LowerRight, mono: true);
            UiKit.Line(order, UiKit.PaperInk, 6);

            orderRows = UiKit.Node("Rows", order);
            UiKit.VStack(orderRows, 0, new RectOffset(0, 0, 4, 10));
            UiKit.Label(order, "기관명·업체명은 가상이고 일부 기준값은 예시입니다", 20, UiKit.PaperMuted);

            verdictMark = UiKit.Node("Verdict", order);
            verdictMark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(verdictMark, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-96, 44), new Vector2(150, 70));
            verdictMark.localRotation = Quaternion.Euler(0, 0, 10);
            verdictRing = UiKit.Ring("Ring", verdictMark, UiKit.PassInk, 6);
            UiKit.Stretch(verdictRing.rectTransform);
            verdictText = UiKit.Label(verdictMark, "합격", 42, UiKit.PassInk, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(verdictText.rectTransform);
            verdictMark.gameObject.SetActive(false);
        }

        public void SetOrder(string title, (string Key, string Value, bool Strong)[] rows, string number = null)
        {
            orderTitle.text = title;
            if (number != null) docNo.text = number;
            for (var i = orderRows.childCount - 1; i >= 0; i--) Destroy(orderRows.GetChild(i).gameObject);
            for (var i = 0; i < rows.Length; i++)
            {
                if (i > 0) UiKit.Line(orderRows, UiKit.Rule, 3);
                var row = UiKit.Node("Row", orderRows);
                UiKit.HStack(row, 12, new RectOffset(0, 0, 10, 10), TextAnchor.UpperLeft);
                var k = UiKit.Label(row, rows[i].Key, 24, UiKit.PaperMuted);
                UiKit.Size(k, prefW: 120, minW: 120);
                var v = UiKit.Label(row, rows[i].Value, 28, UiKit.PaperInk, bold: rows[i].Strong);
                UiKit.Size(v, flexW: 1, prefW: 0);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(order);
            Restart(ref orderRoutine, Tween(0.28f, t =>
            {
                var s = Steps(t, 4);
                order.anchoredPosition = new Vector2(Margin, -Margin + 14 * (1 - s));
                orderGroup.alpha = Mathf.Lerp(0.3f, 1, s);
            }));
        }

        public void SetVerdictMark(bool? pass)
        {
            verdictMark.gameObject.SetActive(pass.HasValue);
            if (!pass.HasValue) return;
            var c = pass.Value ? UiKit.PassInk : UiKit.FailInk;
            verdictRing.color = c;
            verdictText.color = c;
            verdictText.text = pass.Value ? "합격" : "불합격";
            verdictMark.sizeDelta = new Vector2(pass.Value ? 150 : 190, 70);
        }

        // ---------- 상태 칩 (위쪽) ----------

        void BuildMeta()
        {
            var meta = UiKit.Node("Meta", frame);
            UiKit.Anchor(meta, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -26), Vector2.zero);
            var h = UiKit.HStack(meta, 12, null, TextAnchor.UpperRight);
            h.childForceExpandHeight = false;
            UiKit.FitBoth(meta);
            dayText = Chip(meta);
            rankText = Chip(meta);
            warnText = Chip(meta);
            feeText = Chip(meta);
            testText = Chip(meta);
            aiText = Chip(meta);
            foreach (var t in new[] { dayText, testText, aiText }) t.transform.parent.gameObject.SetActive(false);
        }

        static Text Chip(Transform parent)
        {
            var img = UiKit.Plate("Chip", parent, UiKit.Panel, 4, 5);
            UiKit.HStack(img, 0, new RectOffset(20, 20, 10, 12));
            return UiKit.Label(img, "", 24, UiKit.PanelInk, mono: true);
        }

        // 빈 문자열이나 null 을 주면 그 칩을 숨긴다
        public void SetMeta(int score, int warnings, long fee, string day = null, string tests = null, string ai = null)
        {
            rankText.text = $"<color={UiKit.HexOf(UiKit.Accent)}><b>{Rules.RankName(score)}</b></color> · {score}점";
            warnText.text = "경고 " + new string('●', Mathf.Min(3, warnings)) + new string('○', Mathf.Max(0, 3 - warnings));
            feeText.text = $"수수료 {Rules.Won(fee)}";
            SetChip(dayText, day);
            SetChip(testText, tests);
            SetChip(aiText, ai);
        }

        static void SetChip(Text t, string value)
        {
            var on = !string.IsNullOrEmpty(value);
            t.transform.parent.gameObject.SetActive(on);
            if (on) t.text = value;
        }

        // ---------- 업체 선정 (오른쪽 아래) ----------

        void BuildSelect()
        {
            selectDock = DockPanel("SelectDock", new Vector2(1, 0), new Vector2(-Margin, Margin), 1180);
            UiKit.VStack(selectDock, 16, new RectOffset(28, 28, 22, 28));

            var head = UiKit.Node("Head", selectDock);
            UiKit.HStack(head, 16, null, TextAnchor.LowerLeft);
            UiKit.Label(head, "입찰 업체 선정", 40, UiKit.PanelInk, bold: true);
            UiKit.Spacer(head);
            UiKit.Label(head, "서류를 비교해서 기준에 맞는 업체 한 곳을 고르세요", 22, UiKit.PanelMuted, TextAnchor.LowerRight);
            aiButton = UiKit.Button(head, "", 24, UiKit.Accent, UiKit.AccentInk, 64, out aiText2);
            UiKit.Size(aiButton, prefW: 270, minW: 270, prefH: 64, minH: 64);
            aiButton.onClick.AddListener(() => AiPressed?.Invoke());
            aiButton.gameObject.SetActive(false);

            var rules = UiKit.Node("Rules", selectDock);
            UiKit.HStack(rules, 10);
            for (var i = 0; i < Rules.RuleChips.Length; i++)
            {
                var c = i == 0 ? UiKit.Accent : UiKit.PanelMuted;
                var pill = UiKit.Ring("Rule", rules, c, 3);
                UiKit.HStack(pill, 0, new RectOffset(16, 16, 6, 8));
                UiKit.Label(pill, Rules.RuleChips[i], 21, i == 0 ? UiKit.Accent : UiKit.PanelInk);
            }

            var row = UiKit.Node("Cards", selectDock);
            var h = UiKit.HStack(row, 20, new RectOffset(0, 8, 0, 8), TextAnchor.UpperLeft);
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            cards = new Card[3];
            string[] keys = { "입찰가", "제시 성능", "생산 방식", "중대재해", "납품 실적", "입찰한 컴퓨터" };
            bool[] mono = { true, true, false, false, true, true };
            for (var i = 0; i < 3; i++)
            {
                var paper = UiKit.Plate("Card", row, UiKit.Paper, UiKit.Border, 6);
                UiKit.Size(paper, flexW: 1, prefW: 0);
                UiKit.VStack(paper, 0, new RectOffset(20, 20, 14, 18));
                var card = new Card { Values = new Text[keys.Length], Rows = new Image[keys.Length] };

                var top = UiKit.Node("Head", paper);
                UiKit.HStack(top, 8, new RectOffset(0, 0, 0, 8), TextAnchor.LowerLeft);
                card.Name = UiKit.Label(top, "", 30, UiKit.PaperInk, bold: true);
                UiKit.Spacer(top);
                UiKit.Label(top, "가상 업체", 18, UiKit.PaperMuted, TextAnchor.LowerRight);
                UiKit.Line(paper, UiKit.PaperInk, 5);

                for (var k = 0; k < keys.Length; k++)
                {
                    if (k > 0) UiKit.Line(paper, UiKit.Rule, 2);
                    var r = UiKit.Node("Row", paper);
                    UiKit.HStack(r, 8, new RectOffset(4, 4, 6, 6), TextAnchor.UpperLeft);
                    card.Rows[k] = r.gameObject.AddComponent<Image>();
                    card.Rows[k].color = Color.clear;
                    card.Rows[k].raycastTarget = false;
                    UiKit.Size(UiKit.Label(r, keys[k], 19, UiKit.PaperMuted), prefW: 120, minW: 120);
                    card.Values[k] = UiKit.Label(r, "", 23, UiKit.PaperInk, mono: mono[k]);
                    UiKit.Size(card.Values[k], flexW: 1, prefW: 0);
                }

                var gap = UiKit.Node("Gap", paper);
                UiKit.Size(gap, prefH: 14, minH: 14).flexibleHeight = 1;   // 카드 높이가 달라도 버튼을 바닥에 맞춘다
                var pick = UiKit.Button(paper, "이 업체 선정" + Key((i + 1).ToString()), 26, UiKit.Panel2, UiKit.PanelInk, 84, out _);
                var index = i;
                pick.onClick.AddListener(() => PickVendor?.Invoke(index));
                cards[i] = card;
            }
        }

        public void ShowVendors(Round round)
        {
            var muted = UiKit.HexOf(UiKit.PaperMuted);
            for (var i = 0; i < cards.Length; i++)
            {
                var v = round.Vendors[i];
                var c = cards[i];
                c.Name.text = v.Name;
                c.Values[0].text = $"{Rules.Won(v.Bid)}\n<size=18><color={muted}>예정가격의 {v.Rate * 100:F1}%</color></size>";
                c.Values[1].text = Rules.FormatPerf(v.Claim, round.Spec);
                c.Values[2].text = v.Factory ? "직접생산 (자체 공장)" : "유통 (외부 제품 구매)";
                c.Values[3].text = v.Accident ? $"1건 (2026년 {v.AccidentMonth}월)" : "없음";
                c.Values[4].text = $"{v.Record}건";
                c.Values[5].text = v.Terminal;
                foreach (var row in c.Rows) row.color = Color.clear;
            }
        }

        // AI 분석기가 고른 칸을 노랗게 칠하고 이유를 붙인다
        public void MarkSuspicious(int vendor, int row, string note)
        {
            var c = cards[vendor];
            c.Rows[row].color = Suspicious;
            c.Values[row].text += $"\n<size=17><color=#b25a00><b>AI 표시 · {note}</b></color></size>";
        }

        public void SetAi(bool owned, int uses)
        {
            aiButton.gameObject.SetActive(owned);
            if (!owned) return;
            aiButton.interactable = uses > 0;
            aiText2.text = (uses > 0 ? $"AI 분석 · 남은 {uses}회" : "AI 분석 · 오늘 끝") + Key("A");
        }

        // ---------- 시험 고르기 (왼쪽 아래) ----------

        void BuildChoice()
        {
            choiceDock = DockPanel("ChoiceDock", new Vector2(0, 0), new Vector2(Margin, Margin), ColW);
            UiKit.VStack(choiceDock, 12, new RectOffset(28, 28, 22, 28));

            var head = UiKit.Node("Head", choiceDock);
            UiKit.HStack(head, 12, null, TextAnchor.LowerLeft);
            UiKit.Label(head, "시험 고르기", 40, UiKit.PanelInk, bold: true);
            UiKit.Spacer(head);
            choiceCount = UiKit.Label(head, "", 26, UiKit.Accent, TextAnchor.LowerRight, mono: true);
            UiKit.Label(choiceDock, "합격기준에 맞는 시험을 고르세요. 시험하면 하루 시험 횟수가 1 줄어요.", 22, UiKit.PanelMuted);

            pressTool = ToolRow("압착 시험 · 유압 프레스", "압축강도·파괴하중·압축하중", true, out pressStatus);
            pressTool.onClick.AddListener(() => PressTestPressed?.Invoke());
            ToolRow("낙하·충격 시험 · 낙하 시험대", "안전모 등", false, out _);
            ToolRow("내열·화재 시험 · 내열 토치", "방화복 등", false, out _);

            var approve = UiKit.Button(choiceDock, "시험 없이 승인" + Key("0"), 28, UiKit.Paper, UiKit.PaperInk, 88, out _);
            approve.onClick.AddListener(() => ApprovePressed?.Invoke());
            UiKit.Label(choiceDock, "실제 물품이 기준에 못 미치면 다음 날 아침 사고 소식이 오고, 계약 취소와 경고를 받아요.", 20, UiKit.PanelMuted);
        }

        // 시험 도구 한 줄. 장비가 없는 시험은 잠긴 칸으로 보인다
        Button ToolRow(string title, string sub, bool available, out Text status)
        {
            var img = UiKit.Plate("Tool", choiceDock, available ? UiKit.Accent : UiKit.Panel2, 4, 0, raycast: true);
            if (available) UiKit.HardShadow(img, 0, 6);
            UiKit.HStack(img, 12, new RectOffset(22, 22, 14, 16), TextAnchor.MiddleLeft);
            UiKit.Size(img, minH: 96);      // 손가락으로 누르기 좋은 높이
            var b = img.gameObject.AddComponent<Button>();
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            var colors = b.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1);
            b.colors = colors;
            b.interactable = available;
            var ink = available ? UiKit.AccentInk : UiKit.PanelMuted;
            var text = UiKit.Node("Text", img);
            UiKit.VStack(text, 2);
            UiKit.Size(text, flexW: 1, prefW: 0);
            UiKit.Label(text, title, 26, ink, bold: true);
            UiKit.Label(text, sub, 19, ink);
            status = UiKit.Label(img, available ? "" : "준비 중", 22, ink, TextAnchor.MiddleRight, bold: true);
            UiKit.Size(status, prefW: 170, minW: 170);
            return b;
        }

        public void ShowChoice(int testsLeft, int testsPerDay)
        {
            choiceCount.text = $"남은 시험 {testsLeft}/{testsPerDay}회";
            choiceCount.color = testsLeft > 0 ? UiKit.Accent : UiKit.Fail;
            pressTool.interactable = testsLeft > 0;
            pressStatus.text = testsLeft > 0 ? "시험하기" + Key("1") : "오늘 횟수를\n다 썼어요";
        }

        // ---------- 시험기 제어반 (왼쪽 아래) ----------

        void BuildConsole()
        {
            consoleDock = DockPanel("ConsoleDock", new Vector2(0, 0), new Vector2(Margin, Margin), ColW);
            UiKit.VStack(consoleDock, 12, new RectOffset(28, 28, 22, 28));

            var readout = UiKit.Node("Readout", consoleDock);
            UiKit.HStack(readout, 10, null, TextAnchor.LowerLeft);
            UiKit.Size(UiKit.Label(readout, "하중", 24, UiKit.PanelMuted, TextAnchor.LowerLeft), prefW: 54, minW: 54);
            loadText = UiKit.Label(readout, "0.0", 84, UiKit.Accent, TextAnchor.LowerRight, bold: true, mono: true);
            UiKit.Size(loadText, prefW: 260, minW: 260);
            loadText.horizontalOverflow = HorizontalWrapMode.Overflow;
            unitText = UiKit.Label(readout, "kN", 30, UiKit.PanelMuted, TextAnchor.LowerLeft, mono: true);
            UiKit.Size(unitText, prefW: 44, minW: 44);
            subText = UiKit.Label(readout, "", 20, UiKit.PanelMuted, TextAnchor.LowerRight, mono: true);
            UiKit.Size(subText, flexW: 1, prefW: 0);

            var bar = UiKit.Node("Bar", consoleDock);
            UiKit.Size(bar, prefH: 56, minH: 56);
            var track = UiKit.Plate("Track", bar, UiKit.Panel2, 4, 0);
            UiKit.Anchor(track.rectTransform, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.sizeDelta = new Vector2(0, 26);
            fillImg = UiKit.Box("Fill", track.rectTransform, UiKit.Accent);
            barFill = UiKit.Stretch(fillImg.rectTransform);
            barFill.offsetMin = new Vector2(4, 4);
            barFill.offsetMax = new Vector2(-4, -4);
            barFill.anchorMax = new Vector2(0, 1);
            var tick = UiKit.Box("Tick", bar, UiKit.PanelInk);
            UiKit.Anchor(tick.rectTransform, new Vector2(2f / 3f, 0), new Vector2(0.5f, 0), new Vector2(0, -8), new Vector2(6, 42));
            var tickLabel = UiKit.Label(bar, "합격기준", 19, UiKit.PanelMuted, TextAnchor.LowerCenter);
            UiKit.Anchor(tickLabel.rectTransform, new Vector2(2f / 3f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(200, 26));

            resultText = UiKit.Label(consoleDock, "", 25, UiKit.PanelInk);
            UiKit.Size(resultText, minH: 64);

            var controls = UiKit.Node("Controls", consoleDock);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6));
            holdImg = UiKit.Plate("Hold", controls, UiKit.Accent, UiKit.Border, 0, raycast: true);
            UiKit.HardShadow(holdImg, 0, 8);
            UiKit.Size(holdImg, prefH: 132, minH: 132, flexW: 1);
            hold = holdImg.gameObject.AddComponent<HoldButton>();
            hold.Changed += _ => HoldChanged?.Invoke(IsHolding);
            holdText = UiKit.Label(holdImg, "누르고 있으면 가압" + Key("Space"), 32, UiKit.AccentInk, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(holdText.rectTransform);

            nextBtn = UiKit.Button(controls, "검사 완료", 26, UiKit.Panel, UiKit.PanelInk, 132, out nextText);
            nextImg = (Image)nextBtn.targetGraphic;
            UiKit.Size(nextImg, prefW: 190, minW: 190, prefH: 132, minH: 132);
            nextBtn.transition = Selectable.Transition.None;
            nextBtn.onClick.AddListener(() => FinishPressed?.Invoke());
        }

        public void SetReadout(float load, float fill, string unit, string sub, bool pass)
        {
            var txt = load.ToString("F1");
            if (txt != lastLoad) { loadText.text = txt; lastLoad = txt; }
            if (unitText.text != unit) unitText.text = unit;
            if (subText.text != sub) subText.text = sub;
            barFill.anchorMax = new Vector2(Mathf.Round(Mathf.Clamp01(fill) * 50) / 50, 1);
            var c = pass ? UiKit.Pass : UiKit.Accent;
            loadText.color = c;
            fillImg.color = c;
        }

        public void SetResultText(string text) => resultText.text = text;

        public void SetConsole(bool holdEnabled, bool holdDown, bool nextReady, bool broken)
        {
            holdImg.color = !holdEnabled ? new Color(0.42f, 0.41f, 0.37f) : holdDown ? UiKit.Accent * 0.86f : UiKit.Accent;
            holdText.rectTransform.anchoredPosition = new Vector2(0, holdDown ? -4 : 0);
            nextBtn.interactable = nextReady;
            nextImg.color = nextReady ? UiKit.PanelInk : UiKit.Panel;
            nextText.color = nextReady ? UiKit.Panel : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            nextText.text = (broken ? "판정 보기" : "검사 완료") + (nextReady ? Key("N") : "");
        }

        public void ReleaseHold()
        {
            hold.Release();
            sceneTouch.Release();
        }

        // ---------- 판정 (왼쪽 기둥, 서류 자리) ----------

        void BuildResult()
        {
            resultDock = DockPanel("ResultDock", new Vector2(0, 1), new Vector2(Margin, -Margin), ColW);
            UiKit.VStack(resultDock, 14, new RectOffset(30, 30, 24, 28));

            var head = UiKit.Node("Head", resultDock);
            UiKit.HStack(head, 16, null, TextAnchor.LowerLeft);
            resTitle = UiKit.Label(head, "", 54, UiKit.Pass, bold: true);
            UiKit.Spacer(head);
            resDelta = UiKit.Label(head, "", 40, UiKit.PanelInk, TextAnchor.LowerRight, bold: true, mono: true);

            var lines = UiKit.Node("Lines", resultDock);
            UiKit.VStack(lines, 8);
            resLines = new Text[5];
            for (var i = 0; i < resLines.Length; i++) resLines[i] = UiKit.Label(lines, "", 25, UiKit.PanelInk);

            var policy = UiKit.Plate("Policy", resultDock, UiKit.Paper, UiKit.Border, 0);
            UiKit.VStack(policy, 4, new RectOffset(22, 22, 14, 18));
            policyLabel = UiKit.Label(policy, "", 20, UiKit.PaperMuted, bold: true);
            policyText = UiKit.Label(policy, "", 24, UiKit.PaperInk);

            resStats = UiKit.Label(resultDock, "", 22, UiKit.PanelMuted);
            var next = UiKit.Button(resultDock, "다음 요청서", 30, UiKit.PanelInk, UiKit.Panel, 100, out resNextText);
            next.onClick.AddListener(() => ResultNextPressed?.Invoke());
        }

        public void ShowResult(Verdict v, string stats, string nextLabel)
        {
            resTitle.text = v.Title;
            resTitle.color = v.Tone == Tone.Pass ? UiKit.Pass : v.Tone == Tone.Fail ? UiKit.Fail : UiKit.Warn;
            resDelta.text = (v.Delta >= 0 ? "+" : "") + v.Delta + "점";
            for (var i = 0; i < resLines.Length; i++)
            {
                var on = i < v.Lines.Count;
                resLines[i].gameObject.SetActive(on);
                if (!on) continue;
                var line = v.Lines[i];
                resLines[i].text = "• " + line.Text + (line.Points is int p ? $" ({(p >= 0 ? "+" : "−")}{Mathf.Abs(p)})" : "");
            }
            policyLabel.text = v.PolicyLabel;
            policyText.text = v.PolicyText;
            resStats.text = stats;
            resNextText.text = nextLabel + Key("Enter");
        }

        // ---------- 제어반 전환 ----------

        RectTransform DockPanel(string name, Vector2 corner, Vector2 pos, float width)
        {
            var img = UiKit.Plate(name, frame, UiKit.Panel, UiKit.Border, 10, raycast: true);
            var rt = img.rectTransform;
            UiKit.Anchor(rt, corner, corner, pos, new Vector2(width, 0));
            UiKit.FitHeight(img);
            img.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        RectTransform DockRect(Dock d) =>
            d == Dock.Select ? selectDock : d == Dock.Choice ? choiceDock : d == Dock.Test ? consoleDock : d == Dock.Result ? resultDock : null;

        public void ShowDock(Dock which)
        {
            foreach (var d in new[] { Dock.Select, Dock.Choice, Dock.Test, Dock.Result })
            {
                var rt = DockRect(d);
                var on = d == which;
                if (on && (!rt.gameObject.activeSelf || dock != which))
                {
                    rt.gameObject.SetActive(true);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                    var group = rt.GetComponent<CanvasGroup>();
                    var home = rt.anchoredPosition;
                    var dir = rt.anchorMin.y > 0.5f ? 1 : -1;
                    var basePos = new Vector2(home.x, rt.anchorMin.y > 0.5f ? -Margin : Margin);
                    Restart(ref dockRoutine, Tween(0.24f, t =>
                    {
                        var s = Steps(t, 4);
                        rt.anchoredPosition = basePos + new Vector2(0, dir * 16 * (1 - s));
                        group.alpha = Mathf.Lerp(0.4f, 1, s);
                    }));
                }
                else if (!on) rt.gameObject.SetActive(false);
            }
            dock = which;
            order.gameObject.SetActive(which == Dock.Select || which == Dock.Choice || which == Dock.Test);   // 판정 때는 판정 카드가 서류 자리를 쓴다
            sceneTouch.gameObject.SetActive(which == Dock.Test);
            if (which != Dock.Test) ReleaseHold();
        }

        // ---------- 도장·알림 ----------

        void BuildStamp()
        {
            stamp = UiKit.Node("Stamp", frame);
            UiKit.Anchor(stamp, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), BayCenter, new Vector2(460, 210));
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            stampGroup.blocksRaycasts = false;
            stampGroup.interactable = false;

            var fill = UiKit.Box("Fill", stamp, new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, 0.78f));
            UiKit.Stretch(fill.rectTransform);
            stampRing = UiKit.Ring("Ring", stamp, UiKit.Pass, 14);
            UiKit.Stretch(stampRing.rectTransform);
            stampWord = UiKit.Label(stamp, "합격", 150, UiKit.Pass, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(stampWord.rectTransform);
            stampWord.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cap = UiKit.Plate("Caption", stamp, UiKit.Paper, 4, 0);
            UiKit.Anchor(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -16), Vector2.zero);
            UiKit.HStack(cap, 0, new RectOffset(18, 18, 6, 8));
            UiKit.FitBoth(cap);
            stampCap = UiKit.Label(cap, "", 24, UiKit.PaperInk, mono: true);
            stamp.gameObject.SetActive(false);
        }

        public void ShowStamp(bool pass, string caption)
        {
            var c = pass ? UiKit.Pass : UiKit.Fail;
            stampWord.text = pass ? "합격" : "불합격";
            stampWord.color = c;
            stampRing.color = c;
            stampCap.text = caption;
            stamp.sizeDelta = new Vector2(pass ? 440 : 600, 210);
            SetVerdictMark(pass);
            stamp.gameObject.SetActive(true);
            Restart(ref stampRoutine, StampRoutine());
        }

        IEnumerator StampRoutine()
        {
            // 크게 기울어져 나타나 줄어들며 찍힌다 (계단식, ArtDirection 3.4)
            yield return Tween(0.24f, t =>
            {
                var s = Steps(t, 5);
                stamp.localScale = Vector3.one * Mathf.Lerp(2.3f, 1, s);
                stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16, 8, s));
                stampGroup.alpha = s;
            });
            yield return Wait(1.7f - 0.24f);
            yield return HideStampRoutine();
        }

        IEnumerator HideStampRoutine()
        {
            var a0 = stampGroup.alpha;
            yield return Tween(0.3f, t =>
            {
                var s = Steps(t, 3);
                stamp.localScale = Vector3.one * Mathf.Lerp(1, 0.92f, s);
                stampGroup.alpha = Mathf.Lerp(a0, 0, s);
            });
            stamp.gameObject.SetActive(false);
        }

        public void HideStamp()
        {
            if (stamp.gameObject.activeSelf) Restart(ref stampRoutine, HideStampRoutine());
        }

        void BuildToast()
        {
            var img = UiKit.Plate("Toast", frame, UiKit.Accent, UiKit.Border, 8);
            var rt = img.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(BayCenter.x, -120), Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(40, 40, 16, 18));
            UiKit.FitBoth(img);
            toastText = UiKit.Label(img, "", 36, UiKit.AccentInk, bold: true);
            toastGroup = img.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            img.gameObject.SetActive(false);
        }

        public void Toast(string msg)
        {
            toastText.text = msg;
            toastGroup.gameObject.SetActive(true);
            toastGroup.transform.SetAsLastSibling();
            Restart(ref toastRoutine, ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            var rt = (RectTransform)toastGroup.transform;
            yield return Tween(2.6f, t =>
            {
                var a = t < 0.1f ? t / 0.1f : t < 0.82f ? 1 : 1 - (t - 0.82f) / 0.18f;
                toastGroup.alpha = Steps(a, 4);
                var y = t < 0.1f ? Mathf.Lerp(14, 0, t / 0.1f) : t < 0.82f ? 0 : Mathf.Lerp(0, 8, (t - 0.82f) / 0.18f);
                rt.anchoredPosition = new Vector2(BayCenter.x, -120 + Mathf.Round(y / 4) * 4);
            });
            toastGroup.gameObject.SetActive(false);
        }

        // ---------- 공통 ----------

        string Key(string k) => showKeys ? $"  <size=18><color=#8a93a0>{k}</color></size>" : "";

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(routine);
        }

        static IEnumerator Tween(float duration, Action<float> step)
        {
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                step(t / duration);
                yield return null;
            }
            step(1);
        }

        static IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        // CSS steps(n, end) 처럼 계단식으로 움직인다
        static float Steps(float t, int n) => t >= 1 ? 1 : Mathf.Floor(Mathf.Clamp01(t) * n) / n;
    }
}
