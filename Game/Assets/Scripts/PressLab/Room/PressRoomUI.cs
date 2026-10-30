using System;
using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 압착실에만 있는 창: P02 클립보드, T01 압착 제어반, 시험 도장. 공통 글자(안내 문구·일차·표시·말풍선)와 판정 창(P03)은 RoomUI 가 맡고,
    // 이 창들은 RoomUI 의 겹침 순서(Slot)에 끼워 넣는다. 제어반·도장은 아티팩트 "조달 압축시험실 2D" 를 옮긴 UiKit 과 2D 시험실 UI(LabUI)를 따른다.
    // P02 는 펼침 창 넷 시안(Prototypes/screens/P01-P04_popups.html 4판, T-041)의 "업체 선정서": 하루 앞뒤 화면과 같은 문서 상자(RoomUI.Doc)를 가로로 넓힌 1180×1024 에
    // 요청서 요약 머리 · 업체 서류 표(업체가 열, 줄마다 위에 얇은 이름 띠 — B안, 세 업체를 한 줄에서 대조) · 함정 체크리스트 · "시험을 시작하면 남은 시험 −1" 한 줄 ·
    // 아래 고정 버튼 줄(AI 분석 · 시험 없이 승인 · 닫기). 장비 사용 방법(손동작)은 스포일러라 뺐다 (10/30 사용자, 브레인 (다)안 — 지시서 6장).
    [RequireComponent(typeof(RoomUI))]
    public sealed class PressRoomUI : MonoBehaviour
    {
        const float Margin = 40, ConsoleW = 620;
        static readonly Vector2 StampAt = new Vector2(396, 90);    // 프레스 가운데 (화면 가운데 기준, 방 도트 (226, 75))
        // P02: 폭은 오른쪽 위 일차·일시정지를 가리지 않는 가장 넓은 폭(시안 보고 1장), 높이는 다른 문서와 같은 1024
        const float ClipW = 1180;

        // 함정 체크리스트 (Issue 순서). 그날까지 나온 것만 보인다 (Campaign.IssueDay)
        static readonly string[] TrapChecks =
        {
            "입찰가가 예정가격의 84.2%보다 낮음", "생산 방식이 유통 (직접생산 미확인)", "중대재해 이력 있음", "다른 업체와 같은 컴퓨터로 입찰 (담합)",
        };

        public event Action<int> PickVendor;
        public event Action ApprovePressed, ClosePressed, QuitPressed, AiPressed;
        public event Action<bool> HoldChanged;              // 가압 버튼을 누르고 있는지

        RoomUI hud;

        RectTransform stamp;
        CanvasGroup stampGroup;
        Image stampRing;
        Text stampWord, stampCap;

        RectTransform console;
        CanvasGroup consoleGroup;
        Text consoleItem, consoleCount, loadText, unitText, subText, statusText, holdText, quitText;
        RectTransform barFill;
        Image fillImg, holdImg, quitImg;
        Button quitBtn;
        HoldButton hold;
        string lastLoad;

        RoomUI.Doc clip;
        Text sumKicker, sumName, sumBudget, sumCriterion, clipTests, clipWarn, checkDay, approveText, aiText;
        RectTransform checks;
        Column[] cols;
        Button approve, aiButton;

        Coroutine stampRoutine, consoleRoutine;

        // 업체 한 곳의 열: 머리 칸(이름 · "선정" 도장) · 여섯 줄(이름 띠 칸 + 값 칸) · 선정 버튼 칸
        sealed class Column
        {
            public Image Head, PickCell;
            public Text Name, PickText;
            public GameObject Stamp;
            public Image[] Caps;        // 이름 띠 칸 (고른 업체 열의 파랑이 띠까지 이어진다)
            public Text[] CapNotes;     // 이름 띠 칸의 AI 표시 글자 — 값 아래에 붙이면 그 줄만 높아져서 띠에 둔다 (10/30 사용자 "줄 간격을 같게")
            public Image[] Cells;       // 값 칸 바탕 (고른 업체 열은 파랗게, AI 분석기가 표시한 칸은 주황으로)
            public Text[] Values;
            public Button Pick;
            public Image PickImg;
        }

        static readonly Color ChosenFill = UiKit.Mix(UiKit.Pass, 0.08f, UiKit.Paper);       // 고른 업체 열 (시안 --pass 8%)
        static readonly Color Suspicious = UiKit.Mix(UiKit.Warn, 0.32f, UiKit.Paper);       // AI 분석기가 표시한 칸 (시안 --warn 32%, 옛 씬 LabUI 와 같은 값)

        public bool ClipboardOpen => clip.Root.activeSelf;
        public bool ConsoleOpen => console.gameObject.activeSelf;
        public bool HoldDown => hold.IsDown;

        void Awake()
        {
            hud = GetComponent<RoomUI>();
            hud.Build();
            BuildStamp();
            BuildConsole();
            BuildClipboard();
        }

        string Key(string k) => hud.Key(k);

        public void ReleaseHold() => hold.Release();

        // ---------- 시험 도장 (LabUI 와 같은 모양·움직임) ----------

        void BuildStamp()
        {
            stamp = UiKit.Node("Stamp", hud.Slot(RoomUI.Layer.Room));
            UiKit.Anchor(stamp, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), StampAt, new Vector2(460, 210));
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            stampGroup.blocksRaycasts = false;
            stampGroup.interactable = false;

            var fill = UiKit.Box("Fill", stamp, new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, 0.78f));
            UiKit.Stretch(fill.rectTransform);
            stampRing = UiKit.Ring("Ring", stamp, UiKit.Pass, 14);
            UiKit.Stretch(stampRing.rectTransform);
            stampWord = UiKit.Text(stamp, "합격", TextRole.Hero, UiKit.Pass, TextAnchor.MiddleCenter);      // 시안 T01 .stamp-word (제목 글꼴 132)
            UiKit.Stretch(stampWord.rectTransform);
            stampWord.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cap = UiKit.Plate("Caption", stamp, UiKit.Paper, 4, 0);
            UiKit.Anchor(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -16), Vector2.zero);
            UiKit.HStack(cap, 0, new RectOffset(18, 18, 7, 7));
            UiKit.FitBoth(cap);
            stampCap = UiKit.Text(cap, "", TextRole.Body, UiKit.PaperInk);       // "기준 … 도달" — 한글 문구라 본문 역할 (Screens 7.1, 시안 .stamp-cap 은 숫자 글꼴)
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
            yield return UiKit.Tween(0.24f, t =>
            {
                var s = UiKit.Steps(t, 5);
                stamp.localScale = Vector3.one * Mathf.Lerp(2.3f, 1, s);
                stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16, 8, s));
                stampGroup.alpha = s;
            });
            yield return UiKit.Wait(1.7f - 0.24f);
            yield return HideStampRoutine();
        }

        IEnumerator HideStampRoutine()
        {
            var a0 = stampGroup.alpha;
            yield return UiKit.Tween(0.3f, t =>
            {
                var s = UiKit.Steps(t, 3);
                stamp.localScale = Vector3.one * Mathf.Lerp(1, 0.92f, s);
                stampGroup.alpha = Mathf.Lerp(a0, 0, s);
            });
            stamp.gameObject.SetActive(false);
        }

        public void HideStamp()
        {
            if (stamp.gameObject.activeSelf) Restart(ref stampRoutine, HideStampRoutine());
        }

        // ---------- T01 압착 제어반 (왼쪽 아래, LabUI 제어반과 같은 모양) ----------

        void BuildConsole()
        {
            var img = UiKit.Plate("Console", hud.Slot(RoomUI.Layer.Panel), UiKit.Panel, UiKit.Border, 10, raycast: true);
            console = img.rectTransform;
            UiKit.Anchor(console, Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(ConsoleW, 0));
            UiKit.VStack(img, 12, new RectOffset(28, 28, 20, 26));
            UiKit.FitHeight(img);
            consoleGroup = img.gameObject.AddComponent<CanvasGroup>();

            var head = UiKit.Node("Head", console);
            UiKit.HStack(head, 12, null, TextAnchor.LowerLeft);
            UiKit.Text(head, "압착 시험", TextRole.Heading, UiKit.PanelInk);
            UiKit.Spacer(head);
            consoleCount = UiKit.Text(head, "", TextRole.Body, UiKit.Accent, TextAnchor.LowerRight);      // "남은 시험 n/m회" — 한글 문구라 본문 역할
            consoleItem = UiKit.Text(console, "", TextRole.Caption, UiKit.PanelMuted);

            // 하중 계기 큰 숫자: 역할 표에 계기 숫자가 없어 칸 안의 큰 값(NumberLarge)으로 둔다 (시안 T01 .value 76 — 보고서 "브레인이 정할 것")
            var readout = UiKit.Node("Readout", console);
            UiKit.HStack(readout, 10, null, TextAnchor.LowerLeft);
            UiKit.Size(UiKit.Text(readout, "하중", TextRole.Caption, UiKit.PanelMuted, TextAnchor.LowerLeft), prefW: 54, minW: 54);
            loadText = UiKit.Text(readout, "0.0", TextRole.NumberLarge, UiKit.Accent, TextAnchor.LowerRight);
            UiKit.Size(loadText, prefW: 260, minW: 260);
            loadText.horizontalOverflow = HorizontalWrapMode.Overflow;
            unitText = UiKit.Text(readout, "kN", TextRole.Number, UiKit.PanelMuted, TextAnchor.LowerLeft);
            UiKit.Size(unitText, prefW: 44, minW: 44);
            subText = UiKit.Text(readout, "", TextRole.Caption, UiKit.PanelMuted, TextAnchor.LowerRight);    // "… MPa · 기준 …" — 한글이 섞여 본문 역할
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
            var tickLabel = UiKit.Text(bar, "합격기준", TextRole.Caption, UiKit.PanelMuted, TextAnchor.LowerCenter);
            UiKit.Anchor(tickLabel.rectTransform, new Vector2(2f / 3f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(200, 26));

            statusText = UiKit.Text(console, "", TextRole.Body, UiKit.PanelInk);
            UiKit.Size(statusText, minH: 60);

            var controls = UiKit.Node("Controls", console);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6));
            holdImg = UiKit.Plate("Hold", controls, UiKit.Accent, UiKit.Border, 0, raycast: true);
            UiKit.HardShadow(holdImg, 0, 8);
            UiKit.Size(holdImg, prefH: 132, minH: 132, flexW: 1);
            hold = holdImg.gameObject.AddComponent<HoldButton>();
            hold.Changed += down => HoldChanged?.Invoke(down);
            holdText = UiKit.Text(holdImg, "누르고 있으면 가압" + Key("Space"), TextRole.BodyStrong, UiKit.AccentInk, TextAnchor.MiddleCenter);
            UiKit.Stretch(holdText.rectTransform);

            quitBtn = UiKit.Button(controls, "그만두기", TextRole.BodyStrong, UiKit.Panel2, UiKit.PanelInk, 132, out quitText);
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

        // ---------- P02 클립보드 · 업체 선정서 ----------

        void BuildClipboard()
        {
            var d = clip = hud.NewDoc("P02 Clipboard", RoomUI.Layer.Window, "업체 선정서", ClipW, RoomUI.BoxH, false, true);

            // 머리 (시안 .p2head): 구매요청서 요약 — 품명·규격 · 예정가격 · 합격기준(1) | 어두운 칸 — 남은 시험(9) · 경고(10).
            // 네 칸 모두 작은 이름(CaptionStrong) 위 · 값 아래, 값은 줄 값(BodyStrong)이고 금액·횟수·경고 점은 숫자(Number)
            var head = UiKit.Node("Summary", d.Head);
            UiKit.HStack(head, 0, null, TextAnchor.MiddleLeft).childForceExpandHeight = true;
            UiKit.Size(head).flexibleHeight = 0;    // 칸 높이를 맞추려고 켠 늘리기가 종이의 남는 높이를 머리로 끌어오지 않게
            sumName = Sum(head, 1.1f, "", 0, TextRole.BodyStrong, out sumKicker);
            UiKit.DottedLineV(head, UiKit.Rule, 4);
            sumBudget = Sum(head, 0.8f, "예정가격", 18, TextRole.Number, out _);
            UiKit.DottedLineV(head, UiKit.Rule, 4);
            sumCriterion = Sum(head, 1.2f, "합격기준", 18, TextRole.BodyStrong, out _);
            var status = UiKit.Plate("Status", head, UiKit.Panel, 4, 5);
            UiKit.Size(status, flexW: 0);
            UiKit.HStack(status, 22, new RectOffset(18, 18, 10, 12), TextAnchor.MiddleLeft);
            clipTests = Stat(status, "남은 시험");
            clipWarn = Stat(status, "경고");
            clipWarn.color = UiKit.PanelInk;

            BuildTable(RoomUI.Block(d.Content));

            // 함정 체크리스트(3): 그날까지 나온 함정 항목만, 표 바로 아래 두 단
            RoomUI.Secbar(d.Content, "함정 체크리스트", out checkDay);
            checks = RoomUI.Block(d.Content, spacing: 2);

            // 장비 사용 방법(4)은 시험 횟수 규칙 한 줄만 (브레인 (다)안 — 손동작은 시험 제어반의 상태 줄과 첫날 안내가 알려 준다)
            UiKit.Text(RoomUI.Block(d.Content, bottom: 4), "시험을 시작하면 남은 시험 −1", TextRole.Caption, UiKit.PaperMuted);

            // 아래 고정 줄: AI 분석(5, 산 뒤에만) · 시험 없이 승인(7) · 닫기(8) — 판단을 내리는 버튼끼리 한 줄
            var foot = UiKit.Node("Buttons", d.Foot);
            UiKit.HStack(foot, 14);
            aiText = RoomUI.FootButton(foot, () => AiPressed?.Invoke(), out aiButton);
            UiKit.Size(aiButton, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            approveText = RoomUI.FootButton(foot, () => ApprovePressed?.Invoke(), out approve);
            UiKit.Size(approve, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            RoomUI.FootButton(foot, () => ClosePressed?.Invoke(), out var close).text = "닫기" + Key("Esc");
            UiKit.Size(close, prefW: 260, prefH: 84, flexW: 0, minW: 260, minH: 84);

            clip.Root.SetActive(false);
        }

        // 요약 한 칸 (시안 .sum): 작은 이름 위 · 값 아래. left: 왼쪽 여백 (첫 칸은 0)
        static Text Sum(Component parent, float flex, string key, int left, TextRole value, out Text label)
        {
            var s = UiKit.Node("Sum", parent);
            UiKit.VStack(s, 6, new RectOffset(left, 18, 0, 0), TextAnchor.MiddleLeft);
            UiKit.Size(s, prefW: 0, flexW: flex);
            label = UiKit.Text(s, key, TextRole.CaptionStrong, UiKit.PaperMuted);
            return UiKit.Text(s, "", value, UiKit.PaperInk);
        }

        // 어두운 칸의 한 칸 (시안 .status): 작은 이름 위, 값(숫자) 아래
        static Text Stat(Component parent, string key)
        {
            var s = UiKit.Node(key, parent);
            UiKit.VStack(s, 6);
            UiKit.Size(s, flexW: 0);        // 세로 묶음은 스스로 늘어나기 1 을 내서 요약 칸 폭을 빼앗는다
            UiKit.Text(s, key, TextRole.CaptionStrong, UiKit.PanelMuted);
            var v = UiKit.Text(s, "", TextRole.Number, UiKit.Accent);
            v.horizontalOverflow = HorizontalWrapMode.Overflow;
            return v;
        }

        // 업체 서류 표(2)와 업체 선정 버튼(6) (시안 4판 .vt.t-b — 사용자가 고른 B안): 4px 테두리, 머리 줄 갈색 업체 이름(표 머리 역할), 업체 세 열 사이 4px 세로선.
        // 칸 이름은 맨 왼쪽 열 대신 줄마다 위에 얇은 이름 띠(종이 색, 이름 띠 역할 Tag) — 띠도 열마다 한 칸이라(이름은 첫 열에만) 세로선이 띠를 지나 위 점선까지 이어진다
        void BuildTable(Component parent)
        {
            // 입찰가 칸은 값에 대비 % 를 붙여 한 줄에 둔다 — 무엇의 % 인지는 이름 띠가 말한다 (10/30 브레인 결정, 사용자 "줄 간격을 같게")
            string[] keys = { "입찰가 · 예정가격 대비", "제시 성능", "생산 방식", "중대재해", "납품 실적", "입찰한 컴퓨터" };
            // 값 칸 역할 (시안 vendorCell 의 mono): 입찰가 · 제시 성능 · 납품 실적 · 입찰한 컴퓨터는 숫자, 생산 방식 · 중대재해는 줄 내용
            TextRole[] roles = { TextRole.Number, TextRole.Number, TextRole.Body, TextRole.Body, TextRole.Number, TextRole.Number };
            var table = UiKit.Plate("Vendors", parent, UiKit.Paper, 4, 0);
            UiKit.VStack(table, 0, new RectOffset(4, 4, 4, 4));
            cols = new Column[3];
            for (var i = 0; i < cols.Length; i++)
                cols[i] = new Column { Caps = new Image[keys.Length], CapNotes = new Text[keys.Length], Cells = new Image[keys.Length], Values = new Text[keys.Length] };

            // 머리 줄: 업체 이름 (고르면 "선정" 도장)
            var hr = TableRow(table);
            for (var i = 0; i < cols.Length; i++)
            {
                if (i > 0) ColumnLine(hr, UiKit.Edge);
                var c = cols[i];
                c.Head = Cell(hr, RoomUI.BoxEdge, new RectOffset(14, 14, 8, 10), TextAnchor.MiddleLeft);
                c.Name = UiKit.Text(c.Head, "", TextRole.Label, UiKit.Paper, TextAnchor.MiddleLeft);
                c.Stamp = PickStamp(c.Head);
            }
            UiKit.Line(table, UiKit.Edge, 4);

            for (var k = 0; k < keys.Length; k++)
            {
                // 이름 띠 (시안 .cap: 위 점선 3px — 첫 줄은 머리 줄 아래 선이 있어 없다). 아래 여백을 두어 글자 꼬리가 아래 값 칸 바탕에 덮이지 않게 한다.
                // 칸마다 이름(첫 열만) 옆에 AI 표시 자리를 둔다
                var band = TableRow(table);
                for (var i = 0; i < cols.Length; i++)
                {
                    if (i > 0) ColumnLine(band, UiKit.PaperInk);
                    var cap = cols[i].Caps[k] = UiKit.Box("Cap", band, UiKit.Paper);
                    UiKit.HStack(cap, 10, new RectOffset(14, 14, 5, 4), TextAnchor.LowerLeft);
                    UiKit.Size(cap, prefW: 0, flexW: 1, minW: 0);
                    if (k > 0) TopDots(cap);
                    if (i == 0) UiKit.Text(cap, keys[k], TextRole.Tag, UiKit.PaperMuted);
                    var note = cols[i].CapNotes[k] = UiKit.Text(cap, "", TextRole.Tag, UiKit.Mix(UiKit.Warn, 0.62f, UiKit.PaperInk));
                    UiKit.Size(note, prefW: 0, flexW: 1);
                }
                // 값 줄 (칸에는 값만, 띠 바로 아래)
                var row = TableRow(table);
                for (var i = 0; i < cols.Length; i++)
                {
                    if (i > 0) ColumnLine(row, UiKit.PaperInk);
                    var cell = cols[i].Cells[k] = Cell(row, UiKit.Paper, new RectOffset(14, 14, 0, 8), TextAnchor.UpperLeft);
                    cols[i].Values[k] = UiKit.Text(cell, "", roles[k], UiKit.PaperInk);
                }
            }
            UiKit.Line(table, UiKit.PaperInk, 4);

            // 선정 줄: 업체마다 버튼 (시안 .pick-btn: 높이 68, 4px 테두리, 6px 그림자)
            var pr = TableRow(table);
            for (var i = 0; i < cols.Length; i++)
            {
                if (i > 0) ColumnLine(pr, UiKit.PaperInk);
                var c = cols[i];
                c.PickCell = Cell(pr, UiKit.Paper, new RectOffset(10, 10, 8, 14), TextAnchor.MiddleLeft);
                c.Pick = UiKit.Button(c.PickCell, "", TextRole.BodyStrong, UiKit.Panel, UiKit.PanelInk, 68, out c.PickText);
                c.PickImg = (Image)c.Pick.targetGraphic;
                c.PickImg.pixelsPerUnitMultiplier = 2f / 4;
                var index = i;
                c.Pick.onClick.AddListener(() => PickVendor?.Invoke(index));
            }
        }

        static RectTransform TableRow(Component table)
        {
            var row = UiKit.Node("Row", table);
            UiKit.HStack(row, 0, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
            return row;
        }

        // 표 한 칸. 업체 세 열이 폭을 똑같이 나눈다 — 최소 폭을 0 으로 묶어 칸 안 내용이 달라도 줄마다 세로선 자리가 같다
        static Image Cell(Component row, Color fill, RectOffset pad, TextAnchor align)
        {
            var c = UiKit.Box("Cell", row, fill);
            UiKit.VStack(c, 0, pad, align);
            UiKit.Size(c, prefW: 0, flexW: 1, minW: 0);
            return c;
        }

        // 업체 열 왼쪽의 4px 선
        static void ColumnLine(Component row, Color color) => UiKit.Size(UiKit.Box("Line", row, color), prefW: 4, minW: 4);

        // 칸 위 끝의 3px 점선 (시안 .vt > div border-top: 3px dotted). 레이아웃 밖이라 칸 높이를 바꾸지 않는다
        static void TopDots(Component cell)
        {
            var dots = UiKit.DottedLine(cell, UiKit.Rule, 3);
            dots.GetComponent<LayoutElement>().ignoreLayout = true;
            var rt = dots.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, 3);
        }

        // 고른 업체 이름 옆의 파란 "선정" 도장 (시안 .pick-stamp: 3px 테두리, 종이 바탕, 8도 기울임, 작은 도장 역할)
        static GameObject PickStamp(Component head)
        {
            var img = UiKit.Box("Stamp", head, UiKit.Paper);
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(img.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), Vector2.zero);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
            UiKit.HStack(img, 0, new RectOffset(11, 11, 7, 7), TextAnchor.MiddleCenter);
            UiKit.FitBoth(img);
            var ring = UiKit.Ring("Edge", img, UiKit.Pass, 3);
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(ring.rectTransform);
            UiKit.Text(img, "선정", TextRole.Label, UiKit.Pass, TextAnchor.MiddleCenter);
            img.gameObject.SetActive(false);
            return img.gameObject;
        }

        // 함정 체크리스트 한 줄 (시안 .checks li): 20px 네모 칸 · 줄 내용
        static void Check(Component parent, string text)
        {
            var row = UiKit.Node("Check", parent);
            UiKit.HStack(row, 12, null, TextAnchor.MiddleLeft);
            UiKit.Size(row, prefW: 0, flexW: 1);
            var box = UiKit.Ring("Box", row, UiKit.PaperInk, 3);
            UiKit.Size(box, prefW: 20, prefH: 20, minW: 20, minH: 20);
            UiKit.Size(UiKit.Text(row, text, TextRole.Body, UiKit.PaperInk), prefW: 0, flexW: 1);
        }

        public void OpenClipboard() => hud.OpenDoc(clip, true, true);

        public void CloseClipboard() => clip.Root.SetActive(false);

        // 클립보드 내용을 지금 상태로 채운다. n·of: 오늘 몇 번째 요청서 · 오늘 몇 건, chosen: 고른 업체 번호(없으면 −1), locked: 첫 시험을 시작해 업체를 바꿀 수 없음,
        // aiUses: AI 분석기 오늘 남은 횟수(사지 않았으면 −1, 버튼이 없다), marks: 이 요청서에서 AI 분석기가 표시한 칸
        public void FillClipboard(Round round, int n, int of, int chosen, bool locked, int day, int testsLeft, int testsPerDay, int warnings,
            int aiUses, IReadOnlyList<Finding> marks)
        {
            var spec = round.Spec;
            sumKicker.text = $"구매요청서 · 오늘 {n}/{of}건";
            sumName.text = spec.Buy;
            sumBudget.text = Rules.Won(spec.Budget);
            sumCriterion.text = spec.Criterion;
            clipTests.text = $"{testsLeft}/{testsPerDay}회";
            clipTests.color = testsLeft > 0 ? UiKit.Accent : UiKit.Fail;
            clipWarn.text = RoomUI.Dots(warnings, UiKit.PanelInk);

            var muted = UiKit.HexOf(UiKit.PaperMuted);
            for (var i = 0; i < cols.Length; i++)
            {
                var v = round.Vendors[i];
                var c = cols[i];
                var picked = i == chosen;
                c.Name.text = v.Name;
                c.Stamp.SetActive(picked);
                // 예정가격 대비는 가격 오른쪽에 숫자만 (10/30 사용자 확정 "오른쪽에" · 브레인 결정 "숫자만, 한 줄에" — 이름은 이름 띠 "입찰가 · 예정가격 대비")
                c.Values[0].text = $"{Rules.Won(v.Bid)}  <color={muted}>{v.Rate * 100:F1}%</color>";
                c.Values[1].text = Rules.FormatPerf(v.Claim, spec);
                c.Values[2].text = v.Factory ? "직접생산 (자체 공장)" : "유통 (외부 제품 구매)";
                c.Values[3].text = v.Accident ? $"1건 (2026년 {v.AccidentMonth}월)" : "없음";
                c.Values[4].text = $"{v.Record}건";
                c.Values[5].text = v.Terminal;
                // 고른 업체 열은 이름 띠·값·선정 칸까지 한 줄기로 파랗게 (시안 3판)
                var fill = picked ? ChosenFill : UiKit.Paper;
                foreach (var cap in c.Caps) cap.color = fill;
                foreach (var note in c.CapNotes) note.text = "";
                foreach (var cell in c.Cells) cell.color = fill;
                c.PickCell.color = fill;

                c.Pick.interactable = picked || !locked;    // 고른 업체 버튼은 흐려지지 않게 둔다 (눌러도 아무 일 없음)
                c.PickImg.color = picked ? UiKit.Accent : UiKit.Panel;
                c.PickText.color = picked ? UiKit.AccentInk : UiKit.PanelInk;
                c.PickText.text = picked ? "선정한 업체" : locked ? "바꿀 수 없어요"
                    : (chosen >= 0 ? "이 업체로 바꾸기" : "이 업체 선정") + Key((i + 1).ToString());
            }

            // AI 분석기 (옛 씬 LabUI 와 같은 동작): 표시한 칸(이름 띠 + 값)을 주황으로 칠하고 이름 띠에 이유를 붙인다. 창 안의 표시라 물건 빛남과 별개다.
            // 이유는 값 아래가 아니라 띠에 둬 줄 높이가 늘지 않는다 ("AI 표시 · " 를 "AI · " 로 줄여 첫 열의 칸 이름 옆에도 한 줄에 든다)
            foreach (var m in marks)
            {
                var c = cols[m.Vendor];
                c.Caps[m.Row].color = c.Cells[m.Row].color = Suspicious;
                c.CapNotes[m.Row].text = $"AI · {m.Note}";
            }

            checkDay.text = $"{day}일차까지";
            RoomUI.Clear(checks);
            var shown = new List<string>();
            for (var i = 0; i < TrapChecks.Length; i++)
                if (Campaign.IssueDay[i] <= day) shown.Add(TrapChecks[i]);
            for (var i = 0; i < shown.Count; i += 2)
            {
                var row = UiKit.Node("Checks", checks);
                UiKit.HStack(row, 24, null, TextAnchor.UpperLeft);
                Check(row, shown[i]);
                if (i + 1 < shown.Count) Check(row, shown[i + 1]);
                else UiKit.Size(UiKit.Node("Empty", row), prefW: 0, flexW: 1);
            }

            aiButton.gameObject.SetActive(aiUses >= 0);
            aiButton.interactable = aiUses > 0;
            aiText.text = aiUses > 0 ? $"AI 분석 · 남은 {aiUses}회" + Key("A") : "AI 분석 · 오늘 끝";
            approve.interactable = chosen >= 0;
            approveText.text = chosen >= 0 ? "시험 없이 승인" + Key("0") : "업체를 먼저 고르세요";
        }

        // ---------- 공통 ----------

        // 창이 위(dir 1) 또는 아래(dir −1)에서 계단식으로 미끄러져 들어온다 (LabUI.ShowDock 과 같다)
        static IEnumerator SlideIn(RectTransform rt, CanvasGroup group, Vector2 home, int dir) => UiKit.Tween(0.24f, t =>
        {
            var s = UiKit.Steps(t, 4);
            rt.anchoredPosition = home + new Vector2(0, dir * 16 * (1 - s));
            group.alpha = Mathf.Lerp(0.4f, 1, s);
        });

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(routine);
        }
    }
}
