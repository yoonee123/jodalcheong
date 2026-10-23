using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    public enum Dock { None, Select, Test, Result }

    // 압축시험실 임시 HUD. 서류(요청서·의뢰서), 직급 칩, 아래쪽 제어반 하나(업체 선정 / 시험기 / 판정), 도장·알림·덮개.
    // 1920×1080 기준으로 짜고, 다른 비율에서는 16:9 틀 안에 그대로 맞춘다.
    public sealed class LabUI : MonoBehaviour
    {
        const float RefW = 1920, RefH = 1080;
        const float PaperLeft = 40, PaperWidth = 560;
        const float DockX = 300, DockBottom = 28;   // 제어반은 서류 오른쪽 영역 가운데에 둔다

        [SerializeField] Font font;     // 지정하면 OS 글꼴 대신 쓴다 (웹 빌드용)

        public event Action<int> PickVendor;
        public event Action<bool> HoldChanged;
        public event Action FinishPressed, ResultNextPressed, RestartPressed;

        CanvasScaler scaler;
        RectTransform frame;
        bool showKeys;

        RectTransform order, orderRows;
        CanvasGroup orderGroup;
        Text orderTitle, docNo;
        RectTransform verdictMark;
        Image verdictRing;
        Text verdictText;
        Text rankText, warnText;

        RectTransform selectDock, consoleDock, resultDock;
        Dock dock;
        Card[] cards;

        Text loadText, subText, resultText, holdText, nextText;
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
        Coroutine stampRoutine, toastRoutine, flashRoutine, orderRoutine, dockRoutine;
        CanvasGroup toastGroup, flash;
        Text toastText;
        GameObject over;
        Text overText;

        sealed class Card
        {
            public Text Name;
            public Text[] Values;
        }

        public bool OverlayOpen => over.activeSelf;

        // 프레스를 보여 줄 빈 자리 (16:9 틀 안의 0~1 좌표). 서류 오른쪽, 지금 제어반 위.
        public Rect FreeArea
        {
            get
            {
                var bottom = 20f;
                var d = DockRect(dock);
                if (d != null) bottom = DockBottom + d.rect.height + 16;
                const float left = PaperLeft + PaperWidth + 20;
                return Rect.MinMaxRect(left / RefW, bottom / RefH, (RefW - 20) / RefW, (RefH - 20) / RefH);
            }
        }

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
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            frame = UiKit.Stretch(UiKit.Node("Frame", go.transform));
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = RefW / RefH;

            BuildOrder();
            BuildMeta();
            BuildSelect();
            BuildConsole();
            BuildResult();
            BuildStamp();
            BuildToast();
            BuildFlash();
            BuildOver();
            ShowDock(Dock.None);
        }

        void Update()
        {
            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            scaler.matchWidthOrHeight = aspect > RefW / RefH ? 1 : 0;
        }

        // ---------- 서류 ----------

        void BuildOrder()
        {
            var paper = Panel("Order", frame, UiKit.Paper, 4);
            order = paper.rectTransform;
            UiKit.Anchor(order, new Vector2(0, 1), new Vector2(0, 1), new Vector2(PaperLeft, -40), new Vector2(PaperWidth, 0));
            UiKit.VStack(paper, 0, new RectOffset(28, 28, 22, 20));
            UiKit.FitHeight(paper);
            Drop(paper, 12, 0.22f);
            orderGroup = paper.gameObject.AddComponent<CanvasGroup>();
            order.localRotation = Quaternion.Euler(0, 0, 0.6f);

            var head = UiKit.Node("Head", order);
            UiKit.HStack(head, 12, new RectOffset(0, 0, 0, 10), TextAnchor.LowerLeft);
            orderTitle = UiKit.Label(head, "구매요청서", 40, UiKit.PaperInk, bold: true);
            UiKit.Spacer(head);
            docNo = UiKit.Label(head, "", 22, UiKit.PaperInk, TextAnchor.LowerRight, mono: true);
            UiKit.Line(order, UiKit.PaperInk, 3);

            orderRows = UiKit.Node("Rows", order);
            UiKit.VStack(orderRows, 0, new RectOffset(0, 0, 4, 8));
            UiKit.Label(order, "기관명과 업체명은 모두 가상입니다", 20, UiKit.PaperMuted);

            verdictMark = UiKit.Node("Verdict", order);
            verdictMark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(verdictMark, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-78, 34), new Vector2(150, 70));
            verdictMark.localRotation = Quaternion.Euler(0, 0, 12);
            verdictRing = UiKit.Box("Ring", verdictMark, UiKit.Pass, UiKit.Ring);
            verdictRing.pixelsPerUnitMultiplier = 3;
            UiKit.Stretch(verdictRing.rectTransform);
            verdictText = UiKit.Label(verdictMark, "합격", 40, UiKit.Pass, TextAnchor.MiddleCenter, bold: true);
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
                if (i > 0) UiKit.Line(orderRows, UiKit.Rule, 1.5f);
                var row = UiKit.Node("Row", orderRows);
                UiKit.HStack(row, 12, new RectOffset(0, 0, 10, 10), TextAnchor.UpperLeft);
                var k = UiKit.Label(row, rows[i].Key, 24, UiKit.PaperMuted);
                UiKit.Size(k, prefW: 128, minW: 128);
                var v = UiKit.Label(row, rows[i].Value, 28, UiKit.PaperInk, bold: rows[i].Strong);
                UiKit.Size(v, flexW: 1, prefW: 0);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(order);
            Restart(ref orderRoutine, Tween(0.42f, t =>
            {
                var e = EaseOutBack(t);
                order.anchoredPosition = new Vector2(PaperLeft, -40 + 10 * (1 - e));
                order.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(2f, 0.6f, e));
                orderGroup.alpha = Mathf.Lerp(0.35f, 1, t);
            }));
        }

        public void SetVerdictMark(bool? pass)
        {
            verdictMark.gameObject.SetActive(pass.HasValue);
            if (!pass.HasValue) return;
            var c = pass.Value ? UiKit.Pass : UiKit.Fail;
            verdictRing.color = c;
            verdictText.color = c;
            verdictText.text = pass.Value ? "합격" : "불합격";
            verdictMark.sizeDelta = new Vector2(pass.Value ? 150 : 190, 70);
        }

        // ---------- 직급·경고 ----------

        void BuildMeta()
        {
            var meta = UiKit.Node("Meta", frame);
            UiKit.Anchor(meta, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), Vector2.zero);
            var v = UiKit.VStack(meta, 12, null, TextAnchor.UpperRight);
            v.childForceExpandWidth = false;
            var f = meta.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            rankText = Chip(meta);
            warnText = Chip(meta);
        }

        Text Chip(Transform parent)
        {
            var img = UiKit.Box("Chip", parent, UiKit.Chip, UiKit.Rounded);
            UiKit.HStack(img, 0, new RectOffset(26, 26, 12, 12));
            return UiKit.Label(img, "", 26, UiKit.PanelInk);
        }

        public void SetMeta(int score, int warnings)
        {
            rankText.text = $"<color={UiKit.HexOf(UiKit.Accent)}><b>{Rules.RankName(score)}</b></color> · {score}점";
            warnText.text = "경고 " + new string('●', warnings) + new string('○', Mathf.Max(0, 3 - warnings));
        }

        // ---------- 업체 선정 ----------

        void BuildSelect()
        {
            selectDock = DockPanel("SelectDock", 1240);
            UiKit.VStack(selectDock, 16, new RectOffset(28, 28, 24, 28));

            var head = UiKit.Node("Head", selectDock);
            UiKit.HStack(head, 16, null, TextAnchor.LowerLeft);
            UiKit.Label(head, "입찰 업체 선정", 40, UiKit.PanelInk, bold: true);
            UiKit.Spacer(head);
            UiKit.Label(head, "서류를 비교해서 기준에 맞는 업체 한 곳을 고르세요", 24, UiKit.PanelMuted, TextAnchor.LowerRight);

            var rules = UiKit.Node("Rules", selectDock);
            UiKit.HStack(rules, 10);
            for (var i = 0; i < Rules.RuleChips.Length; i++)
            {
                var c = i == 0 ? UiKit.Accent : UiKit.PanelMuted;
                var pill = UiKit.Box("Rule", rules, c, UiKit.Ring);
                pill.pixelsPerUnitMultiplier = 1.6f;
                UiKit.HStack(pill, 0, new RectOffset(18, 18, 7, 8));
                UiKit.Label(pill, Rules.RuleChips[i], 22, i == 0 ? UiKit.Accent : UiKit.PanelInk);
            }

            var row = UiKit.Node("Cards", selectDock);
            var h = UiKit.HStack(row, 18, null, TextAnchor.UpperLeft);
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            cards = new Card[3];
            string[] keys = { "입찰가", "제시 성능", "생산 방식", "중대재해", "납품 실적", "투찰 단말" };
            bool[] mono = { true, true, false, false, true, true };
            for (var i = 0; i < 3; i++)
            {
                var paper = Panel("Card", row, UiKit.Paper, 10);
                UiKit.Size(paper, flexW: 1, prefW: 0);
                UiKit.VStack(paper, 0, new RectOffset(22, 22, 16, 20));
                var card = new Card { Values = new Text[keys.Length] };

                var top = UiKit.Node("Head", paper);
                UiKit.HStack(top, 8, new RectOffset(0, 0, 0, 8), TextAnchor.LowerLeft);
                card.Name = UiKit.Label(top, "", 30, UiKit.PaperInk, bold: true);
                UiKit.Spacer(top);
                UiKit.Label(top, "가상 업체", 20, UiKit.PaperMuted, TextAnchor.LowerRight);
                UiKit.Line(paper, UiKit.PaperInk, 3);

                for (var k = 0; k < keys.Length; k++)
                {
                    if (k > 0) UiKit.Line(paper, UiKit.Rule, 1.5f);
                    var r = UiKit.Node("Row", paper);
                    UiKit.HStack(r, 8, new RectOffset(0, 0, 7, 7), TextAnchor.UpperLeft);
                    UiKit.Size(UiKit.Label(r, keys[k], 20, UiKit.PaperMuted), prefW: 104, minW: 104);
                    card.Values[k] = UiKit.Label(r, "", 24, UiKit.PaperInk, mono: mono[k]);
                    UiKit.Size(card.Values[k], flexW: 1, prefW: 0);
                }

                var gap = UiKit.Node("Gap", paper);
                UiKit.Size(gap, prefH: 14, minH: 14).flexibleHeight = 1;   // 카드 높이가 달라도 버튼을 바닥에 맞춘다
                var pick = UiKit.Button(paper, "이 업체 선정" + Key((i + 1).ToString()), 28, UiKit.Panel, UiKit.PanelInk, 88, out _);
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
                c.Values[0].text = $"{Rules.Won(v.Bid)}\n<size=19><color={muted}>예정가격의 {v.Rate * 100:F1}%</color></size>";
                c.Values[1].text = Rules.FormatPerf(v.Claim, round.Spec);
                c.Values[2].text = v.Factory ? "직접생산 (자체 공장)" : "유통 (외부 제품 구매)";
                c.Values[3].text = v.Accident ? $"1건 (2026년 {v.AccidentMonth}월)" : "없음";
                c.Values[4].text = $"{v.Record}건";
                c.Values[5].text = v.Terminal;
            }
        }

        // ---------- 시험기 제어반 ----------

        void BuildConsole()
        {
            consoleDock = DockPanel("ConsoleDock", 1060);
            UiKit.VStack(consoleDock, 12, new RectOffset(32, 32, 24, 30));

            var readout = UiKit.Node("Readout", consoleDock);
            UiKit.HStack(readout, 12, null, TextAnchor.LowerLeft);
            UiKit.Label(readout, "하중", 26, UiKit.PanelMuted, TextAnchor.LowerLeft);
            loadText = UiKit.Label(readout, "0.0", 92, UiKit.Accent, TextAnchor.LowerRight, bold: true, mono: true);
            UiKit.Size(loadText, prefW: 290, minW: 290);
            UiKit.Label(readout, "kN", 32, UiKit.PanelMuted, TextAnchor.LowerLeft, mono: true);
            UiKit.Spacer(readout);
            subText = UiKit.Label(readout, "", 26, UiKit.PanelMuted, TextAnchor.LowerRight, mono: true);

            var bar = UiKit.Node("Bar", consoleDock);
            UiKit.Size(bar, prefH: 58, minH: 58);
            var track = UiKit.Box("Track", bar, UiKit.Track, UiKit.Rounded);
            track.pixelsPerUnitMultiplier = 2.4f;
            UiKit.Anchor(track.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.sizeDelta = new Vector2(0, 20);
            track.rectTransform.pivot = new Vector2(0.5f, 0);
            fillImg = UiKit.Box("Fill", track.rectTransform, UiKit.Accent, UiKit.Rounded);
            fillImg.pixelsPerUnitMultiplier = 2.4f;
            barFill = UiKit.Stretch(fillImg.rectTransform);
            barFill.anchorMax = new Vector2(0, 1);
            var tick = UiKit.Box("Tick", bar, UiKit.PanelInk);
            UiKit.Anchor(tick.rectTransform, new Vector2(2f / 3f, 0), new Vector2(0.5f, 0), new Vector2(0, -7), new Vector2(4, 34));
            var tickLabel = UiKit.Label(bar, "합격기준", 20, UiKit.PanelMuted, TextAnchor.LowerCenter);
            UiKit.Anchor(tickLabel.rectTransform, new Vector2(2f / 3f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(200, 28));

            resultText = UiKit.Label(consoleDock, "", 28, UiKit.PanelInk);
            UiKit.Size(resultText, minH: 40);

            var controls = UiKit.Node("Controls", consoleDock);
            UiKit.HStack(controls, 16, new RectOffset(0, 0, 6, 0));
            holdImg = UiKit.Box("Hold", controls, UiKit.Accent, UiKit.Rounded, raycast: true);
            holdImg.pixelsPerUnitMultiplier = 1.6f;
            UiKit.Size(holdImg, prefH: 128, minH: 128, flexW: 1);
            hold = holdImg.gameObject.AddComponent<HoldButton>();
            hold.Changed += down => HoldChanged?.Invoke(down);
            holdText = UiKit.Label(holdImg, "누르고 있으면 가압" + Key("Space"), 36, UiKit.AccentInk, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(holdText.rectTransform);

            nextBtn = UiKit.Button(controls, "검사 완료", 32, UiKit.PanelInk, UiKit.Panel, 128, out nextText);
            nextImg = (Image)nextBtn.targetGraphic;
            nextImg.pixelsPerUnitMultiplier = 1.6f;
            UiKit.Size(nextImg, prefW: 300, minW: 300, prefH: 128, minH: 128);
            nextBtn.transition = Selectable.Transition.None;
            nextBtn.onClick.AddListener(() => FinishPressed?.Invoke());
        }

        public void SetReadout(float load, float fill, string sub, bool pass)
        {
            var txt = load.ToString("F1");
            if (txt != lastLoad) { loadText.text = txt; lastLoad = txt; }
            if (subText.text != sub) subText.text = sub;
            barFill.anchorMax = new Vector2(Mathf.Clamp01(fill), 1);
            var c = pass ? UiKit.Pass : UiKit.Accent;
            loadText.color = c;
            fillImg.color = c;
        }

        public void SetResultText(string text) => resultText.text = text;

        public void SetConsole(bool holdEnabled, bool holdDown, bool nextReady, bool broken)
        {
            holdImg.color = !holdEnabled ? new Color(0.42f, 0.41f, 0.37f) : holdDown ? UiKit.Accent * 0.86f : UiKit.Accent;
            holdText.rectTransform.anchoredPosition = new Vector2(0, holdDown ? -3 : 0);
            nextBtn.interactable = nextReady;
            nextImg.sprite = nextReady ? UiKit.Rounded : UiKit.Ring;
            nextImg.color = nextReady ? UiKit.PanelInk : UiKit.PanelMuted;
            nextText.color = nextReady ? UiKit.Panel : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            nextText.text = (broken ? "판정 보기" : "검사 완료") + (nextReady ? Key("N") : "");
        }

        public void ReleaseHold() => hold.Release();

        // ---------- 판정 ----------

        void BuildResult()
        {
            resultDock = DockPanel("ResultDock", 1100);
            UiKit.VStack(resultDock, 16, new RectOffset(32, 32, 26, 30));

            var head = UiKit.Node("Head", resultDock);
            UiKit.HStack(head, 16, null, TextAnchor.LowerLeft);
            resTitle = UiKit.Label(head, "", 56, UiKit.Pass, bold: true);
            UiKit.Spacer(head);
            resDelta = UiKit.Label(head, "", 42, UiKit.PanelInk, TextAnchor.LowerRight, bold: true, mono: true);

            var lines = UiKit.Node("Lines", resultDock);
            UiKit.VStack(lines, 6);
            resLines = new Text[4];
            for (var i = 0; i < resLines.Length; i++) resLines[i] = UiKit.Label(lines, "", 28, UiKit.PanelInk);

            var policy = Panel("Policy", resultDock, UiKit.Paper, 10);
            UiKit.VStack(policy, 4, new RectOffset(22, 22, 14, 18));
            policyLabel = UiKit.Label(policy, "", 21, UiKit.PaperMuted, bold: true);
            policyText = UiKit.Label(policy, "", 26, UiKit.PaperInk);

            var foot = UiKit.Node("Foot", resultDock);
            UiKit.HStack(foot, 16);
            resStats = UiKit.Label(foot, "", 24, UiKit.PanelMuted);
            UiKit.Size(resStats, flexW: 1, prefW: 0);
            var next = UiKit.Button(foot, "다음 요청서", 32, UiKit.PanelInk, UiKit.Panel, 100, out resNextText);
            ((Image)next.targetGraphic).pixelsPerUnitMultiplier = 1.6f;
            UiKit.Size(next, prefW: 340, minW: 340, prefH: 100, minH: 100);
            next.onClick.AddListener(() => ResultNextPressed?.Invoke());
        }

        public void ShowResult(Verdict v, string stats, bool toCommittee)
        {
            resTitle.text = v.Title;
            resTitle.color = v.Tone == Tone.Pass ? UiKit.Pass : v.Tone == Tone.Fail ? UiKit.Fail : UiKit.Warn;
            resDelta.text = (v.Delta >= 0 ? "+" : "") + v.Delta + "점";
            for (var i = 0; i < resLines.Length; i++)
            {
                var on = i < v.Lines.Count;
                resLines[i].gameObject.SetActive(on);
                if (on) resLines[i].text = "• " + v.Lines[i];
            }
            policyLabel.text = v.PolicyLabel;
            policyText.text = v.PolicyText;
            resStats.text = stats;
            resNextText.text = (toCommittee ? "인사위원회로" : "다음 요청서") + Key("Enter");
        }

        // ---------- 제어반 전환 ----------

        RectTransform DockPanel(string name, float width)
        {
            var img = Panel(name, frame, UiKit.Panel, 20);
            img.raycastTarget = true;
            var rt = img.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(DockX, DockBottom), new Vector2(width, 0));
            UiKit.FitHeight(img);
            Drop(img, 16, 0.35f);
            img.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        RectTransform DockRect(Dock d) =>
            d == Dock.Select ? selectDock : d == Dock.Test ? consoleDock : d == Dock.Result ? resultDock : null;

        public void ShowDock(Dock which)
        {
            foreach (var d in new[] { Dock.Select, Dock.Test, Dock.Result })
            {
                var rt = DockRect(d);
                var on = d == which;
                if (on && (!rt.gameObject.activeSelf || dock != which))
                {
                    rt.gameObject.SetActive(true);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                    var group = rt.GetComponent<CanvasGroup>();
                    Restart(ref dockRoutine, Tween(0.32f, t =>
                    {
                        var e = EaseOutBack(t);
                        rt.anchoredPosition = new Vector2(DockX, DockBottom - 14 * (1 - e));
                        group.alpha = Mathf.Lerp(0.4f, 1, t);
                    }));
                }
                else if (!on) rt.gameObject.SetActive(false);
            }
            dock = which;
        }

        // ---------- 도장·알림·번쩍임 ----------

        void BuildStamp()
        {
            stamp = UiKit.Node("Stamp", frame);
            UiKit.Anchor(stamp, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(DockX, 0), new Vector2(520, 220));
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            stampGroup.blocksRaycasts = false;
            stampGroup.interactable = false;

            var fill = UiKit.Box("Fill", stamp, new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, 0.72f), UiKit.Rounded);
            fill.pixelsPerUnitMultiplier = 1.2f;
            UiKit.Stretch(fill.rectTransform);
            stampRing = UiKit.Box("Ring", stamp, UiKit.Pass, UiKit.Ring);
            stampRing.pixelsPerUnitMultiplier = 0.45f;
            UiKit.Stretch(stampRing.rectTransform);
            stampWord = UiKit.Label(stamp, "합격", 168, UiKit.Pass, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(stampWord.rectTransform);
            stampWord.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cap = UiKit.Box("Caption", stamp, UiKit.Paper, UiKit.Rounded);
            cap.pixelsPerUnitMultiplier = 4;
            UiKit.Anchor(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -14), Vector2.zero);
            UiKit.HStack(cap, 0, new RectOffset(16, 16, 6, 8));
            var f = cap.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            stampCap = UiKit.Label(cap, "", 26, UiKit.PaperInk, mono: true);
            stamp.gameObject.SetActive(false);
        }

        public void ShowStamp(bool pass, string caption)
        {
            var c = pass ? UiKit.Pass : UiKit.Fail;
            stampWord.text = pass ? "합격" : "불합격";
            stampWord.color = c;
            stampRing.color = c;
            stampCap.text = caption;
            stamp.sizeDelta = new Vector2(pass ? 460 : 640, 220);
            SetVerdictMark(pass);
            stamp.gameObject.SetActive(true);
            Restart(ref stampRoutine, StampRoutine());
        }

        IEnumerator StampRoutine()
        {
            yield return Tween(0.26f, t =>
            {
                var e = EaseOutBack(t);
                stamp.localScale = Vector3.one * Mathf.LerpUnclamped(2.3f, 1, e);
                stamp.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(16, 8, e));
                stampGroup.alpha = Mathf.Clamp01(t * 1.6f);
            });
            yield return Wait(1.7f - 0.26f);
            yield return HideStampRoutine();
        }

        IEnumerator HideStampRoutine()
        {
            var a0 = stampGroup.alpha;
            yield return Tween(0.35f, t =>
            {
                stamp.localScale = Vector3.one * Mathf.Lerp(1, 0.92f, t);
                stampGroup.alpha = Mathf.Lerp(a0, 0, t * t);
            });
            stamp.gameObject.SetActive(false);
        }

        public void HideStamp()
        {
            if (stamp.gameObject.activeSelf) Restart(ref stampRoutine, HideStampRoutine());
        }

        void BuildToast()
        {
            var img = UiKit.Box("Toast", frame, UiKit.Accent, UiKit.Rounded);
            var rt = img.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(DockX, -40), Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(40, 40, 16, 18));
            var f = img.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Drop(img, 10, 0.3f);
            toastText = UiKit.Label(img, "", 36, UiKit.AccentInk, bold: true);
            toastGroup = img.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            img.gameObject.SetActive(false);
        }

        public void Toast(string msg)
        {
            toastText.text = msg;
            toastGroup.gameObject.SetActive(true);
            Restart(ref toastRoutine, ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            var rt = (RectTransform)toastGroup.transform;
            yield return Tween(2.6f, t =>
            {
                var a = t < 0.1f ? t / 0.1f : t < 0.82f ? 1 : 1 - (t - 0.82f) / 0.18f;
                toastGroup.alpha = a;
                var y = t < 0.1f ? Mathf.Lerp(14, 0, t / 0.1f) : t < 0.82f ? 0 : Mathf.Lerp(0, 8, (t - 0.82f) / 0.18f);
                rt.anchoredPosition = new Vector2(DockX, -40 + y);
                rt.localScale = Vector3.one * (t < 0.1f ? Mathf.Lerp(0.9f, 1, t / 0.1f) : 1);
            });
            toastGroup.gameObject.SetActive(false);
        }

        void BuildFlash()
        {
            var img = UiKit.Box("Flash", frame, Color.white);
            UiKit.Stretch(img.rectTransform);
            flash = img.gameObject.AddComponent<CanvasGroup>();
            flash.blocksRaycasts = false;
            flash.alpha = 0;
        }

        public void Flash(float strength) =>
            Restart(ref flashRoutine, Tween(0.2f, t => flash.alpha = strength * (1 - (1 - (1 - t) * (1 - t)))));

        // ---------- 인사위원회 ----------

        void BuildOver()
        {
            var dim = UiKit.Box("Over", frame, new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.55f), raycast: true);
            UiKit.Stretch(dim.rectTransform);
            over = dim.gameObject;

            var card = Panel("Card", dim.transform, UiKit.Paper, 12);
            UiKit.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 0));
            UiKit.VStack(card, 18, new RectOffset(40, 40, 34, 36));
            UiKit.FitHeight(card);
            Drop(card, 14, 0.25f);
            UiKit.Label(card, "인사위원회 회부", 52, UiKit.Fail, bold: true);
            overText = UiKit.Label(card, "", 29, UiKit.PaperInk);
            var restart = UiKit.Button(card, "처음부터 다시" + Key("Enter"), 32, UiKit.Panel, UiKit.PanelInk, 100, out _);
            ((Image)restart.targetGraphic).pixelsPerUnitMultiplier = 1.6f;
            restart.onClick.AddListener(() => RestartPressed?.Invoke());
            over.SetActive(false);
        }

        public void ShowGameOver(string text)
        {
            overText.text = text;
            over.SetActive(true);
            over.transform.SetAsLastSibling();
        }

        public void HideGameOver() => over.SetActive(false);

        // ---------- 공통 ----------

        static Image Panel(string name, Transform parent, Color color, float corner)
        {
            var img = UiKit.Box(name, parent, color, UiKit.Rounded);
            img.pixelsPerUnitMultiplier = 24f / corner;
            return img;
        }

        static void Drop(Graphic g, float distance, float alpha)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectDistance = new Vector2(0, -distance);
            s.effectColor = new Color(0, 0, 0, alpha);
        }

        string Key(string k) => showKeys ? $"  <size=20><color=#888888>{k}</color></size>" : "";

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

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
