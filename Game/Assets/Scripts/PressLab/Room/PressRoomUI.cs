using System;
using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 압착실 화면의 글자와 창. 1920×1080 기준으로 짜고 Pixel Perfect Camera 가 그리는 영역(PixelCamera.ViewRect)에 맞춘다.
    // 왼쪽 위 안내 문구(Screens 2.2), 오른쪽 위 일차·일시정지(2.1, 일시정지는 모양만), 물건 위 상호작용 표시와 직원 말풍선(2.3),
    // P02 클립보드 창, T01 압착 제어반, 시험 도장과 판정 카드(정식 판정 창 P03 은 11/05 — 그때까지 임시), 알림.
    // 모양은 아티팩트 "조달 압축시험실 2D" 를 옮긴 UiKit 과 2D 시험실 UI(LabUI)의 서류·제어반·도장을 따른다.
    public sealed class PressRoomUI : MonoBehaviour
    {
        public const float RefW = 1920, RefH = 1080;
        public const float Px = RefH / PixelLayer.ScreenH;     // 도트 1개 = 6px (1080p)
        const float Margin = 40, ConsoleW = 620;
        static readonly Vector2 StampAt = new Vector2(396, 90);    // 프레스 가운데 (화면 가운데 기준, 방 도트 (226, 75))

        // 함정 체크리스트 (Issue 순서). 그날까지 나온 것만 보인다 (Campaign.IssueDay)
        static readonly string[] TrapChecks =
        {
            "입찰가가 예정가격의 84.2%보다 낮음", "생산 방식이 유통 (직접생산 미확인)", "중대재해 이력 있음", "다른 업체와 같은 컴퓨터로 입찰 (담합)",
        };

        [SerializeField] Font font;     // 지정하면 OS 글꼴 대신 쓴다 (웹 빌드용)

        public event Action<Vector2> RoomDown, RoomDrag;    // 방을 누른 자리 (방 도트 좌표)
        public event Action RoomUp;
        public event Action<int> PickVendor;
        public event Action ApprovePressed, ClosePressed, QuitPressed, NextPressed;
        public event Action<bool> HoldChanged;              // 가압 버튼을 누르고 있는지

        CanvasScaler scaler;
        RectTransform frame;
        bool showKeys;
        RoomTouch touch;

        Text guide, day;
        RectTransform prompt, bubble;
        Text promptText, bubbleText;
        float bubbleT;

        RectTransform stamp;
        CanvasGroup stampGroup;
        Image stampRing;
        Text stampWord, stampCap;

        RectTransform verdict;
        CanvasGroup verdictGroup;
        Text verdictItem, verdictWarn, verdictTitle, verdictDelta, verdictNext, policyLabel, policyText;
        Text[] verdictLines;

        RectTransform console;
        CanvasGroup consoleGroup;
        Text consoleItem, consoleCount, loadText, unitText, subText, statusText, holdText, quitText;
        RectTransform barFill;
        Image fillImg, holdImg, quitImg;
        Button quitBtn;
        HoldButton hold;
        string lastLoad;

        GameObject clipRoot;
        RectTransform clipWin;
        CanvasGroup clipGroup;
        Text clipTests, clipWarn, sumName, sumBudget, sumCriterion, approveText;
        GameObject[] trapChips;
        Card[] cards;
        Button approve;

        CanvasGroup toastGroup;
        Text toastText;
        Coroutine stampRoutine, verdictRoutine, consoleRoutine, clipRoutine, toastRoutine;

        sealed class Card
        {
            public Image Plate;
            public Text Name, PickText;
            public Text[] Values;
            public Button Pick;
            public Image PickImg;
        }

        static readonly Color Chosen = UiKit.Hex(0xfff1c2);    // 고른 업체 카드의 종이색

        public bool ClipboardOpen => clipRoot.activeSelf;
        public bool ConsoleOpen => console.gameObject.activeSelf;
        public bool VerdictOpen => verdict.gameObject.activeSelf;
        public bool HoldDown => hold.IsDown;
        public string Guide => guide.text;
        public string Bubble => bubble.gameObject.activeSelf ? bubbleText.text : null;
        public string Prompt => prompt.gameObject.activeSelf ? promptText.text : null;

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

            // 그리는 순서 = 겹치는 순서. 방 누르기 판이 맨 아래, 클립보드 창과 알림이 맨 위
            BuildTouch();
            BuildCorner();
            BuildPrompt();
            BuildBubble();
            BuildStamp();
            BuildVerdict();
            BuildConsole();
            BuildClipboard();
            BuildToast();
            FitToView();
        }

        void Update()
        {
            FitToView();
            if (bubbleT > 0)
            {
                bubbleT -= Time.unscaledDeltaTime;
                if (bubbleT <= 0) bubble.gameObject.SetActive(false);
            }
        }

        // 방이 그려지는 정수배 영역에 글자 틀을 맞춘다 (LabUI.FitToView 와 같다)
        void FitToView()
        {
            var view = PixelCamera.ViewRect(Screen.width, Screen.height);
            var scale = Mathf.Max(0.01f, view.height / RefH);
            scaler.scaleFactor = scale;
            frame.anchoredPosition = (view.center - new Vector2(Screen.width, Screen.height) / 2) / scale;
        }

        // 화면 픽셀 → 방 도트 (왼쪽 위 원점, 아래로 +y)
        public static Vector2 ToDot(Vector2 screen)
        {
            var view = PixelCamera.ViewRect(Screen.width, Screen.height);
            return new Vector2((screen.x - view.x) / view.width * PixelLayer.ScreenW, (view.yMax - screen.y) / view.height * PixelLayer.ScreenH);
        }

        static Vector2 DotPos(float x, float y) => new Vector2(x * Px, -y * Px);

        // ---------- 방 누르기 ----------

        void BuildTouch()
        {
            var img = UiKit.Box("Room Touch", frame, new Color(0, 0, 0, 0), raycast: true);
            UiKit.Stretch(img.rectTransform);
            touch = img.gameObject.AddComponent<RoomTouch>();
            touch.Down += p => RoomDown?.Invoke(ToDot(p));
            touch.Drag += p => RoomDrag?.Invoke(ToDot(p));
            touch.Up += () => RoomUp?.Invoke();
        }

        public void ReleaseHold()
        {
            hold.Release();
            touch.Release();
        }

        // ---------- 왼쪽 위 안내 문구, 오른쪽 위 일차·일시정지 ----------

        void BuildCorner()
        {
            // Figma 좌표 ×2. 글자 크기도 Figma 글자 크기의 2배다.
            guide = UiKit.Label(frame, "", 32, Color.white, name: "Guide");
            guide.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.HardShadow(guide, 0, 3);
            TopLeft(guide.rectTransform, 48, 45, 900, 40);

            day = UiKit.Label(frame, "1일차", 40, Color.white, TextAnchor.UpperRight, name: "Day");
            UiKit.HardShadow(day, 0, 3);
            UiKit.Anchor(day.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1844, -8), new Vector2(200, 48));

            // 일시정지는 모양만 (P05 는 11/16)
            var pause = UiKit.Plate("Pause", frame, UiKit.Panel, 4, 0);
            TopLeft(pause.rectTransform, 1866, 6, 44, 44);
            TopLeft(UiKit.Box("Bar L", pause, UiKit.PanelInk).rectTransform, 13, 9, 6, 26);
            TopLeft(UiKit.Box("Bar R", pause, UiKit.PanelInk).rectTransform, 25, 9, 6, 26);
        }

        public void SetGuide(string text)
        {
            if (guide.text != text) guide.text = text;
        }

        public void SetDay(int n)
        {
            var t = $"{n}일차";
            if (day.text != t) day.text = t;
        }

        // ---------- 물건 위 상호작용 표시 ----------

        void BuildPrompt()
        {
            var img = UiKit.Plate("Prompt", frame, UiKit.Accent, 4, 0);
            UiKit.HardShadow(img, 0, 5);
            prompt = img.rectTransform;
            UiKit.Anchor(prompt, new Vector2(0, 1), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(18, 18, 8, 10));
            UiKit.FitBoth(img);
            promptText = UiKit.Label(img, "", 26, UiKit.AccentInk, bold: true);
            img.gameObject.SetActive(false);
        }

        // (x, y): 표시의 아래 가운데 (방 도트)
        public void ShowPrompt(string label, float x, float y)
        {
            var t = label + Key("E", "#6b5a1e");
            if (promptText.text != t) promptText.text = t;
            prompt.anchoredPosition = DotPos(x, y);
            prompt.gameObject.SetActive(true);
        }

        public void HidePrompt() => prompt.gameObject.SetActive(false);

        // ---------- 직원 말풍선 ----------

        void BuildBubble()
        {
            var img = UiKit.Plate("Bubble", frame, UiKit.Paper, 4, 0);
            UiKit.HardShadow(img, 0, 5);
            bubble = img.rectTransform;
            UiKit.Anchor(bubble, new Vector2(0, 1), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(22, 22, 10, 12));
            UiKit.FitBoth(img);
            bubbleText = UiKit.Label(img, "", 26, UiKit.PaperInk, bold: true);

            // 꼬리: 아래 가운데에 위가 트인 작은 칸. 몸통 아래 테두리를 덮어 이어져 보이게 한다
            var tail = UiKit.Box("Tail", img, UiKit.Edge);
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(20, 16));
            var fill = UiKit.Box("Fill", tail, UiKit.Paper);
            UiKit.Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(4, 4);
            fill.rectTransform.offsetMax = new Vector2(-4, 0);
            img.gameObject.SetActive(false);
        }

        public void Say(string text, float seconds = 2.4f)
        {
            bubbleText.text = text;
            bubble.gameObject.SetActive(true);
            bubbleT = seconds;
        }

        public void HideBubble()
        {
            bubbleT = 0;
            bubble.gameObject.SetActive(false);
        }

        // (x, y): 꼬리 끝 (방 도트). 말풍선은 직원 머리 위를 따라다닌다
        public void PlaceBubble(float x, float y) => bubble.anchoredPosition = DotPos(x, y) + new Vector2(0, 12);

        // ---------- 시험 도장 (LabUI 와 같은 모양·움직임) ----------

        void BuildStamp()
        {
            stamp = UiKit.Node("Stamp", frame);
            UiKit.Anchor(stamp, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), StampAt, new Vector2(460, 210));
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

        // ---------- 판정 카드 (P03 전까지 임시: LabUI 판정 카드와 같은 내용) ----------

        // 방을 가리지 않게 왼쪽 위 안내 문구 아래, 클립보드·문 위에 둔다. 판정 뒤에도 방을 걸어 다닐 수 있다
        void BuildVerdict()
        {
            var img = UiKit.Plate("Verdict", frame, UiKit.Panel, UiKit.Border, 10, raycast: true);
            verdict = img.rectTransform;
            UiKit.Anchor(verdict, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -96), new Vector2(1000, 0));
            UiKit.VStack(img, 10, new RectOffset(28, 28, 18, 22));
            UiKit.FitHeight(img);
            verdictGroup = img.gameObject.AddComponent<CanvasGroup>();

            var top = UiKit.Node("Kicker", verdict);
            UiKit.HStack(top, 12, null, TextAnchor.LowerLeft);
            verdictItem = UiKit.Label(top, "", 22, UiKit.PanelMuted);
            UiKit.Spacer(top);
            verdictWarn = UiKit.Label(top, "", 22, UiKit.PanelInk, TextAnchor.LowerRight, mono: true);

            var head = UiKit.Node("Head", verdict);
            UiKit.HStack(head, 16, null, TextAnchor.MiddleLeft);
            verdictTitle = UiKit.Label(head, "", 50, UiKit.Pass, bold: true);
            verdictDelta = UiKit.Label(head, "", 38, UiKit.PanelInk, bold: true, mono: true);
            UiKit.Spacer(head);
            var next = UiKit.Button(head, "다음 요청서", 28, UiKit.PanelInk, UiKit.Panel, 76, out verdictNext);
            UiKit.Size(next, prefW: 340, prefH: 76, minW: 340, minH: 76);
            next.onClick.AddListener(() => NextPressed?.Invoke());

            var lines = UiKit.Node("Lines", verdict);
            UiKit.VStack(lines, 4);
            verdictLines = new Text[5];
            for (var i = 0; i < verdictLines.Length; i++) verdictLines[i] = UiKit.Label(lines, "", 24, UiKit.PanelInk);

            var policy = UiKit.Plate("Policy", verdict, UiKit.Paper, 4, 0);
            UiKit.VStack(policy, 4, new RectOffset(20, 20, 12, 14));
            policyLabel = UiKit.Label(policy, "", 19, UiKit.PaperMuted, bold: true);
            policyText = UiKit.Label(policy, "", 22, UiKit.PaperInk);
            img.gameObject.SetActive(false);
        }

        // item: "레미콘 시료 · 가람레미콘 (가상)", warnings: 지금 경고 수, nextLabel: 다음 버튼 글자
        public void ShowVerdict(Verdict v, string item, int warnings, string nextLabel)
        {
            verdictItem.text = item;
            verdictWarn.text = "경고 " + Warn(warnings) + (v.Warning ? "  (+1)" : "");
            verdictWarn.color = v.Warning ? UiKit.Fail : UiKit.PanelInk;
            verdictTitle.text = v.Title;
            verdictTitle.color = v.Tone == Tone.Pass ? UiKit.Pass : v.Tone == Tone.Fail ? UiKit.Fail : UiKit.Warn;
            verdictDelta.text = (v.Delta >= 0 ? "+" : "") + v.Delta + "점";
            for (var i = 0; i < verdictLines.Length; i++)
            {
                var on = i < v.Lines.Count;
                verdictLines[i].gameObject.SetActive(on);
                if (on) verdictLines[i].text = "• " + v.Lines[i];
            }
            policyLabel.text = v.PolicyLabel;
            policyText.text = v.PolicyText;
            verdictNext.text = nextLabel + Key("Enter");
            verdict.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(verdict);
            Restart(ref verdictRoutine, SlideIn(verdict, verdictGroup, new Vector2(Margin, -96), 1));
        }

        public void HideVerdict() => verdict.gameObject.SetActive(false);

        // ---------- T01 압착 제어반 (왼쪽 아래, LabUI 제어반과 같은 모양) ----------

        void BuildConsole()
        {
            var img = UiKit.Plate("Console", frame, UiKit.Panel, UiKit.Border, 10, raycast: true);
            console = img.rectTransform;
            UiKit.Anchor(console, Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(ConsoleW, 0));
            UiKit.VStack(img, 12, new RectOffset(28, 28, 20, 26));
            UiKit.FitHeight(img);
            consoleGroup = img.gameObject.AddComponent<CanvasGroup>();

            var head = UiKit.Node("Head", console);
            UiKit.HStack(head, 12, null, TextAnchor.LowerLeft);
            UiKit.Label(head, "압착 시험", 36, UiKit.PanelInk, bold: true);
            UiKit.Spacer(head);
            consoleCount = UiKit.Label(head, "", 24, UiKit.Accent, TextAnchor.LowerRight, mono: true);
            consoleItem = UiKit.Label(console, "", 21, UiKit.PanelMuted);

            var readout = UiKit.Node("Readout", console);
            UiKit.HStack(readout, 10, null, TextAnchor.LowerLeft);
            UiKit.Size(UiKit.Label(readout, "하중", 24, UiKit.PanelMuted, TextAnchor.LowerLeft), prefW: 54, minW: 54);
            loadText = UiKit.Label(readout, "0.0", 84, UiKit.Accent, TextAnchor.LowerRight, bold: true, mono: true);
            UiKit.Size(loadText, prefW: 260, minW: 260);
            loadText.horizontalOverflow = HorizontalWrapMode.Overflow;
            unitText = UiKit.Label(readout, "kN", 30, UiKit.PanelMuted, TextAnchor.LowerLeft, mono: true);
            UiKit.Size(unitText, prefW: 44, minW: 44);
            subText = UiKit.Label(readout, "", 20, UiKit.PanelMuted, TextAnchor.LowerRight, mono: true);
            UiKit.Size(subText, flexW: 1, prefW: 0);

            // 하중 막대: 끝이 합격기준의 1.5배, 기준선은 2/3 자리
            var bar = UiKit.Node("Bar", console);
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

            statusText = UiKit.Label(console, "", 24, UiKit.PanelInk);
            UiKit.Size(statusText, minH: 60);

            var controls = UiKit.Node("Controls", console);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6));
            holdImg = UiKit.Plate("Hold", controls, UiKit.Accent, UiKit.Border, 0, raycast: true);
            UiKit.HardShadow(holdImg, 0, 8);
            UiKit.Size(holdImg, prefH: 132, minH: 132, flexW: 1);
            hold = holdImg.gameObject.AddComponent<HoldButton>();
            hold.Changed += down => HoldChanged?.Invoke(down);
            holdText = UiKit.Label(holdImg, "누르고 있으면 가압" + Key("Space"), 32, UiKit.AccentInk, TextAnchor.MiddleCenter, bold: true);
            UiKit.Stretch(holdText.rectTransform);

            quitBtn = UiKit.Button(controls, "그만두기", 26, UiKit.Panel2, UiKit.PanelInk, 132, out quitText);
            quitImg = (Image)quitBtn.targetGraphic;
            UiKit.Size(quitImg, prefW: 190, minW: 190, prefH: 132, minH: 132);
            quitBtn.transition = Selectable.Transition.None;
            quitBtn.onClick.AddListener(() => QuitPressed?.Invoke());
            img.gameObject.SetActive(false);
        }

        public void ShowConsole(string item, int testsLeft, int testsPerDay)
        {
            consoleItem.text = item;
            consoleCount.text = $"남은 시험 {testsLeft}/{testsPerDay}회";
            statusText.text = "";
            lastLoad = null;
            console.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(console);
            Restart(ref consoleRoutine, SlideIn(console, consoleGroup, new Vector2(Margin, Margin), -1));
        }

        public void HideConsole()
        {
            hold.Release();
            console.gameObject.SetActive(false);
        }

        public void SetStatus(string text) => statusText.text = text;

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

        // canQuit: 결과가 나오기 전에만 그만둘 수 있다 (T01 5번)
        public void SetConsole(bool holdEnabled, bool holdDown, bool canQuit)
        {
            holdImg.color = !holdEnabled ? new Color(0.42f, 0.41f, 0.37f) : holdDown ? UiKit.Accent * 0.86f : UiKit.Accent;
            holdText.rectTransform.anchoredPosition = new Vector2(0, holdDown ? -4 : 0);
            quitBtn.interactable = canQuit;
            quitImg.color = canQuit ? UiKit.Panel2 : UiKit.Panel;
            quitText.color = canQuit ? UiKit.PanelInk : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            var q = "그만두기" + (canQuit ? Key("Esc") : "");
            if (quitText.text != q) quitText.text = q;
        }

        // ---------- P02 클립보드 ----------

        void BuildClipboard()
        {
            // 뒤의 방은 어둡게 하고 누르지 못하게 막는다 (Screens 5장)
            var dim = UiKit.Box("Clipboard", frame, UiKit.Dim, raycast: true);
            UiKit.Stretch(dim.rectTransform);
            clipRoot = dim.gameObject;
            clipGroup = clipRoot.AddComponent<CanvasGroup>();

            var win = UiKit.Plate("Window", dim, UiKit.Panel, UiKit.Border, 12);
            clipWin = win.rectTransform;
            UiKit.Anchor(clipWin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1800, 0));
            UiKit.VStack(win, 14, new RectOffset(30, 30, 22, 26));
            UiKit.FitHeight(win);

            // 제목 · 남은 시험 횟수(9) · 경고(10) · 닫기(8)
            var head = UiKit.Node("Head", clipWin);
            UiKit.HStack(head, 16, null, TextAnchor.MiddleLeft);
            UiKit.Label(head, "클립보드", 40, UiKit.PanelInk, bold: true);
            UiKit.Label(head, "압착실 · 업체 선정서", 22, UiKit.PanelMuted);
            UiKit.Spacer(head);
            clipTests = Chip(head);
            clipWarn = Chip(head);
            var close = UiKit.Button(head, "닫기" + Key("Esc"), 26, UiKit.Panel2, UiKit.PanelInk, 64, out _);
            UiKit.Size(close, prefW: 200, prefH: 64, minW: 200, minH: 64);
            close.onClick.AddListener(() => ClosePressed?.Invoke());

            // 요청서 요약(1): 품명, 예정가격, 합격기준
            var sum = UiKit.Plate("Request", clipWin, UiKit.Paper, 4, 0);
            UiKit.HStack(sum, 40, new RectOffset(24, 24, 12, 14), TextAnchor.MiddleLeft);
            UiKit.Label(sum, "구매요청서", 22, UiKit.PaperMuted, bold: true);
            sumName = Field(sum, "품명", false);
            sumBudget = Field(sum, "예정가격", true);
            sumCriterion = Field(sum, "합격기준", false);

            // 함정 체크리스트(3): 그날까지 나온 함정만
            var checks = UiKit.Node("Checks", clipWin);
            UiKit.HStack(checks, 10, null, TextAnchor.MiddleLeft);
            UiKit.Label(checks, "함정 체크리스트", 22, UiKit.PanelMuted, bold: true);
            trapChips = new GameObject[TrapChecks.Length];
            for (var i = 0; i < TrapChecks.Length; i++)
            {
                var pill = UiKit.Ring("Trap", checks, UiKit.Fail, 3);
                UiKit.HStack(pill, 0, new RectOffset(16, 16, 6, 8));
                UiKit.Label(pill, TrapChecks[i], 21, UiKit.PanelInk);
                trapChips[i] = pill.gameObject;
            }
            var best = UiKit.Ring("Best", checks, UiKit.Accent, 3);
            UiKit.HStack(best, 0, new RectOffset(16, 16, 6, 8));
            UiKit.Label(best, "함정이 없는 업체 중 최저가를 고른다", 21, UiKit.Accent, bold: true);

            BuildCards();

            // 장비 사용 방법(4) · 시험 없이 승인(7)
            var foot = UiKit.Node("Foot", clipWin);
            UiKit.HStack(foot, 20, null, TextAnchor.UpperLeft);
            var how = UiKit.Plate("Method", foot, UiKit.Paper, 4, 0);
            UiKit.Size(how, flexW: 1, prefW: 0);
            UiKit.VStack(how, 4, new RectOffset(22, 22, 12, 14));
            UiKit.Label(how, "장비 사용 방법 · 유압 프레스 (압착)", 20, UiKit.PaperMuted, bold: true);
            UiKit.Label(how, "누르는 힘에 얼마나 버티는지(강도)를 확인해요. 업체를 고른 뒤 프레스 앞에서 가압 버튼을 누르고 있으면 직원이 레버를 당겨 시료를 눌러요. 시험을 시작하면 남은 시험 횟수가 1 줄어요.", 23, UiKit.PaperInk);
            var side = UiKit.Node("Approve", foot);
            UiKit.VStack(side, 8);
            UiKit.Size(side, prefW: 460, flexW: 0, minW: 460);   // 남는 폭은 장비 사용 방법 칸이 가져간다
            approve = UiKit.Button(side, "", 28, UiKit.Paper, UiKit.PaperInk, 88, out approveText);
            approve.onClick.AddListener(() => ApprovePressed?.Invoke());
            UiKit.Label(side, "시험 횟수를 쓰지 않아요. 실제 물품이 기준에 못 미치면 다음 날 사고 소식이 와요. 기관명·업체명은 가상입니다.", 19, UiKit.PanelMuted);

            clipRoot.SetActive(false);
        }

        // 업체 선정서(2)와 업체 선정 버튼(6): 업체 3곳을 나란히 놓아 같은 칸끼리 비교한다 (LabUI 업체 카드와 같은 모양)
        void BuildCards()
        {
            var row = UiKit.Node("Cards", clipWin);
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
                var card = new Card { Plate = paper, Values = new Text[keys.Length] };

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
                    UiKit.Size(UiKit.Label(r, keys[k], 19, UiKit.PaperMuted), prefW: 120, minW: 120);
                    card.Values[k] = UiKit.Label(r, "", 23, UiKit.PaperInk, mono: mono[k]);
                    UiKit.Size(card.Values[k], flexW: 1, prefW: 0);
                }

                var gap = UiKit.Node("Gap", paper);
                UiKit.Size(gap, prefH: 14, minH: 14).flexibleHeight = 1;   // 카드 높이가 달라도 버튼을 바닥에 맞춘다
                card.Pick = UiKit.Button(paper, "", 26, UiKit.Panel2, UiKit.PanelInk, 84, out card.PickText);
                card.PickImg = (Image)card.Pick.targetGraphic;
                var index = i;
                card.Pick.onClick.AddListener(() => PickVendor?.Invoke(index));
                cards[i] = card;
            }
        }

        static Text Field(Component parent, string key, bool mono)
        {
            var node = UiKit.Node(key, parent);
            UiKit.HStack(node, 10, null, TextAnchor.LowerLeft);
            UiKit.Label(node, key, 20, UiKit.PaperMuted);
            return UiKit.Label(node, "", 27, UiKit.PaperInk, bold: true, mono: mono);
        }

        static Text Chip(Component parent)
        {
            var img = UiKit.Plate("Chip", parent, UiKit.Panel2, 4, 0);
            UiKit.HStack(img, 0, new RectOffset(18, 18, 8, 10));
            return UiKit.Label(img, "", 24, UiKit.PanelInk, mono: true);
        }

        public void OpenClipboard()
        {
            clipRoot.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(clipWin);
            Restart(ref clipRoutine, Tween(0.28f, t =>
            {
                var s = Steps(t, 4);
                clipWin.anchoredPosition = new Vector2(0, 18 * (1 - s));
                clipGroup.alpha = Mathf.Lerp(0.3f, 1, s);
            }));
        }

        public void CloseClipboard() => clipRoot.SetActive(false);

        // 클립보드 내용을 지금 상태로 채운다. chosen: 고른 업체 번호(없으면 −1), locked: 첫 시험을 시작해 업체를 바꿀 수 없음
        public void FillClipboard(Round round, int chosen, bool locked, int day, int testsLeft, int testsPerDay, int warnings)
        {
            var spec = round.Spec;
            sumName.text = spec.Buy;
            sumBudget.text = Rules.Won(spec.Budget);
            sumCriterion.text = spec.Criterion;
            for (var i = 0; i < trapChips.Length; i++) trapChips[i].SetActive(Campaign.IssueDay[i] <= day);

            clipTests.text = $"오늘 남은 시험 {testsLeft}/{testsPerDay}";
            clipTests.color = testsLeft > 0 ? UiKit.Accent : UiKit.Fail;
            clipWarn.text = "경고 " + Warn(warnings);
            clipWarn.color = warnings > 0 ? UiKit.Fail : UiKit.PanelInk;

            var muted = UiKit.HexOf(UiKit.PaperMuted);
            for (var i = 0; i < cards.Length; i++)
            {
                var v = round.Vendors[i];
                var c = cards[i];
                c.Name.text = v.Name;
                c.Values[0].text = $"{Rules.Won(v.Bid)}\n<size=18><color={muted}>예정가격의 {v.Rate * 100:F1}%</color></size>";
                c.Values[1].text = Rules.FormatPerf(v.Claim, spec);
                c.Values[2].text = v.Factory ? "직접생산 (자체 공장)" : "유통 (외부 제품 구매)";
                c.Values[3].text = v.Accident ? $"1건 (2026년 {v.AccidentMonth}월)" : "없음";
                c.Values[4].text = $"{v.Record}건";
                c.Values[5].text = v.Terminal;

                var picked = i == chosen;
                c.Plate.color = picked ? Chosen : UiKit.Paper;
                c.Pick.interactable = picked || !locked;    // 고른 업체 버튼은 흐려지지 않게 둔다 (눌러도 아무 일 없음)
                c.PickImg.color = picked ? UiKit.Accent : UiKit.Panel2;
                c.PickText.color = picked ? UiKit.AccentInk : UiKit.PanelInk;
                c.PickText.text = picked ? "선정한 업체" : locked ? "시험을 시작해 바꿀 수 없어요"
                    : (chosen >= 0 ? "이 업체로 바꾸기" : "이 업체 선정") + Key((i + 1).ToString());
            }
            approve.interactable = chosen >= 0;
            approveText.text = chosen >= 0 ? "시험 없이 승인" + Key("0") : "업체를 먼저 고르세요";
        }

        // ---------- 알림 ----------

        void BuildToast()
        {
            var img = UiKit.Plate("Toast", frame, UiKit.Accent, UiKit.Border, 8);
            var rt = img.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), Vector2.zero);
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
                rt.anchoredPosition = new Vector2(0, -120 + Mathf.Round(y / 4) * 4);
            });
            toastGroup.gameObject.SetActive(false);
        }

        // ---------- 공통 ----------

        static string Warn(int n) => new string('●', Mathf.Min(3, n)) + new string('○', Mathf.Max(0, 3 - n));

        string Key(string k, string color = "#8a93a0") => showKeys ? $"  <size=18><color={color}>{k}</color></size>" : "";

        static void TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            UiKit.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        // 창이 위(dir 1) 또는 아래(dir −1)에서 계단식으로 미끄러져 들어온다 (LabUI.ShowDock 과 같다)
        IEnumerator SlideIn(RectTransform rt, CanvasGroup group, Vector2 home, int dir) => Tween(0.24f, t =>
        {
            var s = Steps(t, 4);
            rt.anchoredPosition = home + new Vector2(0, dir * 16 * (1 - s));
            group.alpha = Mathf.Lerp(0.4f, 1, s);
        });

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
