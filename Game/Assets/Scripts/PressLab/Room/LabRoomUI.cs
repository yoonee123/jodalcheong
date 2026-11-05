using System;
using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 실험실 셋(R02 압착 · R03 낙하 · R04 내열)이 함께 쓰는 창: P02 클립보드, 시험 제어반(T01·T02·T03 — LabRoomUI.Console.cs), 시험 도장.
    // 공통 글자(일차·표시·말풍선)와 판정 창(P03)은 RoomUI 가 맡고, 이 창들은 RoomUI 의 겹침 순서(Slot)에 끼워 넣는다.
    // 제어반·도장은 아티팩트 "조달 압축시험실 2D" 를 옮긴 UiKit 과 2D 시험실 UI(LabUI)를 따른다.
    // P02 는 펼침 창 넷 시안(Prototypes/screens/P01-P04_popups.html 4판, T-041)의 "업체 선정서": 하루 앞뒤 화면과 같은 문서 상자(RoomUI.Doc)를 가로로 넓힌 1180×1024 에
    // 요청서 요약 머리 · 업체 서류 표(업체가 열, 줄마다 위에 얇은 이름 띠 — B안, 세 업체를 한 줄에서 대조) · 함정 체크리스트 · "시험을 시작하면 남은 시험 −1" 한 줄 ·
    // 아래 고정 버튼 줄(AI 분석 · 시험하기 · 시험 없이 승인 · 닫기 — 시험하기는 11/03 사용자 "업체 선정하고 뭘 눌러야 할지 모르겠어", 브레인 승인 지시서 덧붙임).
    // 장비 사용 방법(손동작)은 스포일러라 뺐다 (10/30 사용자, 브레인 (다)안 — 지시서 6장).
    // 클립보드는 실험실마다 같은 서류다 (업체는 요청서마다 한 번 고르고, 다른 실험실 클립보드에도 같은 업체가 고정된다 — Screens R02~R04)
    [RequireComponent(typeof(RoomUI))]
    public sealed partial class LabRoomUI : MonoBehaviour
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
        public event Action ApprovePressed, ClosePressed, AiPressed, TestPressed;

        // 0일차 연수가 가리키는 업체 선정서의 칸 (DayZero — 가리킴 표시). 표의 줄은 이름 띠와 값 줄을 함께 감싼다
        public enum Part { Name, Budget, Criterion, Status, Bid, Perf, Make, Accident, Record, Computer, PickRow, Approve, Test }

        RoomUI hud;

        RectTransform stamp;
        CanvasGroup stampGroup;
        Image stampRing;
        Text stampWord, stampCap;

        RoomUI.Doc clip;
        Text sumKicker, sumName, sumBudget, sumCriterion, clipTests, clipWarn, checkDay, approveText, aiText, testText;
        RectTransform checks, status, pickRow;
        GameObject checkBar, testRule;
        readonly RectTransform[] sums = new RectTransform[3];
        readonly RectTransform[] bands = new RectTransform[6], rows = new RectTransform[6];
        Column[] cols;
        Button approve, aiButton, testButton;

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

        void Awake()
        {
            hud = GetComponent<RoomUI>();
            hud.Build();
            BuildStamp();
            BuildConsoles();
            BuildClipboard();
        }

        string Key(string k) => hud.Key(k);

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
            stampCap.horizontalOverflow = HorizontalWrapMode.Overflow;          // 늘 한 줄 (줄 바꿈을 두면 도장이 찍히는 동안 한 줄·두 줄을 오가며 깜빡였다)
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

        // ---------- P02 클립보드 · 업체 선정서 ----------

        void BuildClipboard()
        {
            var d = clip = hud.NewDoc("P02 Clipboard", RoomUI.Layer.Window, "업체 선정서", ClipW, RoomUI.BoxH, false, true);
            d.Raise = true;     // 0일차는 대화창 위로 올리고 내용 높이로

            // 머리 (시안 .p2head): 구매요청서 요약 — 품명·규격 · 예정가격 · 합격기준(1) | 어두운 칸 — 남은 시험(9) · 경고(10).
            // 네 칸 모두 작은 이름(CaptionStrong) 위 · 값 아래, 값은 줄 값(BodyStrong)이고 금액·횟수·경고 점은 숫자(Number)
            var head = UiKit.Node("Summary", d.Head);
            UiKit.HStack(head, 0, null, TextAnchor.MiddleLeft).childForceExpandHeight = true;
            UiKit.Size(head).flexibleHeight = 0;    // 칸 높이를 맞추려고 켠 늘리기가 종이의 남는 높이를 머리로 끌어오지 않게
            sumName = Sum(head, 1.1f, "", 0, TextRole.BodyStrong, out sumKicker);
            sums[0] = (RectTransform)sumName.transform.parent;
            UiKit.DottedLineV(head, UiKit.Rule, 4);
            sumBudget = Sum(head, 0.8f, "예정가격", 18, TextRole.Number, out _);
            sums[1] = (RectTransform)sumBudget.transform.parent;
            UiKit.DottedLineV(head, UiKit.Rule, 4);
            sumCriterion = Sum(head, 1.2f, "합격기준", 18, TextRole.BodyStrong, out _);
            sums[2] = (RectTransform)sumCriterion.transform.parent;
            var stat = UiKit.Plate("Status", head, UiKit.Panel, 4, 5);
            status = stat.rectTransform;
            UiKit.Size(stat, flexW: 0);
            UiKit.HStack(stat, 22, new RectOffset(18, 18, 10, 12), TextAnchor.MiddleLeft);
            clipTests = Stat(stat, "남은 시험");
            clipWarn = Stat(stat, "경고");
            clipWarn.color = UiKit.PanelInk;

            BuildTable(RoomUI.Block(d.Content));

            // 함정 체크리스트(3): 그날까지 나온 함정 항목만, 표 바로 아래 두 단 (0일차는 함정이 없어 뺀다)
            RoomUI.Secbar(d.Content, "함정 체크리스트", out checkDay);
            checkBar = checkDay.transform.parent.gameObject;
            checks = RoomUI.Block(d.Content, spacing: 2);

            // 장비 사용 방법(4)은 시험 횟수 규칙 한 줄만 (브레인 (다)안 — 손동작은 시험 제어반의 상태 줄이 알려 준다). 0일차는 횟수가 줄지 않아 뺀다
            var rule = RoomUI.Block(d.Content, bottom: 4);
            testRule = rule.gameObject;
            UiKit.Text(rule, "시험을 시작하면 남은 시험 −1", TextRole.Caption, UiKit.PaperMuted);

            // 아래 고정 줄: AI 분석(5, 산 뒤에만) · 시험하기 · 시험 없이 승인(7) · 닫기(8) — 판단을 내리는 버튼끼리 한 줄
            var foot = UiKit.Node("Buttons", d.Foot);
            UiKit.HStack(foot, 14);
            aiText = RoomUI.FootButton(foot, () => AiPressed?.Invoke(), out aiButton);
            UiKit.Size(aiButton, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            testText = RoomUI.FootButton(foot, () => TestPressed?.Invoke(), out testButton);
            UiKit.Size(testButton, prefW: 0, prefH: 84, flexW: 1, minH: 84);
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
                var band = bands[k] = TableRow(table);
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
                var row = rows[k] = TableRow(table);
                for (var i = 0; i < cols.Length; i++)
                {
                    if (i > 0) ColumnLine(row, UiKit.PaperInk);
                    var cell = cols[i].Cells[k] = Cell(row, UiKit.Paper, new RectOffset(14, 14, 0, 8), TextAnchor.UpperLeft);
                    cols[i].Values[k] = UiKit.Text(cell, "", roles[k], UiKit.PaperInk);
                }
            }
            UiKit.Line(table, UiKit.PaperInk, 4);

            // 선정 줄: 업체마다 버튼 (시안 .pick-btn: 높이 68, 4px 테두리, 6px 그림자)
            var pr = pickRow = TableRow(table);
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
        // aiUses: AI 분석기 오늘 남은 횟수(사지 않았으면 −1, 버튼이 없다), marks: 이 요청서에서 AI 분석기가 표시한 칸.
        // 장비가 없는 실험실의 요청서는 맡을 수 없으므로 클립보드는 늘 장비가 있는 방에서 열린다 (T-047 · 11/05 덮개 걷기)
        public void FillClipboard(Round round, int n, int of, int chosen, bool locked, int day, int testsLeft, int testsPerDay, int warnings,
            int aiUses, IReadOnlyList<Finding> marks)
        {
            var spec = round.Spec;
            var practice = hud.Practice;    // 0일차: 시험 횟수·경고가 쌓이지 않아 "—", 함정 체크리스트와 "남은 시험 −1" 줄이 없다 (시안 4판)
            sumKicker.text = $"구매요청서 · 오늘 {n}/{of}건";
            sumName.text = spec.Buy;
            sumBudget.text = Rules.Won(spec.Budget);
            sumCriterion.text = spec.Criterion;
            clipTests.text = practice ? "—" : $"{testsLeft}/{testsPerDay}회";
            clipTests.color = practice || testsLeft > 0 ? UiKit.Accent : UiKit.Fail;
            clipWarn.text = practice ? "—" : RoomUI.Dots(warnings, UiKit.PanelInk);
            clipWarn.color = practice ? UiKit.Accent : UiKit.PanelInk;
            checkBar.SetActive(!practice);
            checks.gameObject.SetActive(!practice);
            testRule.SetActive(!practice);
            // 0일차는 대화창 위(최대 940)에 넘김 없이 들게 표 아래 여백 6 을 뺀다 (표가 시안보다 조금 높다 — 통합 겹쳐 보기)
            clip.Content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 2, practice ? 0 : 6);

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

            // 시험하기: 업체를 고르고 남은 시험이 있으면 강조색 주 버튼. 아니면 흐리게 두되 눌리기는 한다 — 누르면 왜 못 하는지 알려 준다 (LabRoom.TestFromClipboard)
            var canTest = chosen >= 0 && (testsLeft > 0 || practice);
            ((Image)testButton.targetGraphic).color = canTest ? UiKit.Accent : UiKit.Panel;
            testText.color = canTest ? UiKit.AccentInk : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            testText.text = "시험하기" + (canTest ? Key("Enter") : "");
        }

        // 0일차 가리킴 표시가 감쌀 칸 (DayZero): 표의 줄은 이름 띠와 값 줄 둘
        public void AddPart(Part p, List<RectTransform> into)
        {
            switch (p)
            {
                case Part.Name: case Part.Budget: case Part.Criterion: into.Add(sums[(int)p]); break;
                case Part.Status: into.Add(status); break;
                case Part.PickRow: into.Add(pickRow); break;
                case Part.Approve: into.Add((RectTransform)approve.transform); break;
                case Part.Test: into.Add((RectTransform)testButton.transform); break;
                default:
                    var k = p - Part.Bid;
                    into.Add(bands[k]);
                    into.Add(rows[k]);
                    break;
            }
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
