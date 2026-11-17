using System;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 시험 제어반 셋 (왼쪽 아래 여백 40 · 폭 620 — 세 시험이 같은 자리·크기). 같은 틀: 머리(실험실 색 제목 상자 · 남은 시험) · 품목·합격기준 ·
    // 큰 숫자 · 상태 한 줄 · 그만두기(버튼으로만 — Esc 는 일시정지, T-066). 시험마다 다른 칸:
    //  - T01 압착 (시안 T01_press_pump.html 6판): 하중 막대(끝 = 기준 1.5배, 기준선 2/3) · 오른쪽 가압 속도 계기(반원 바늘, 초록 띠, 과부하 막대,
    //    그 아래 벗어남 막대 — 초록 띠 밖이 이어진 시간, 느리면 회색 · 빠르면 주황 (11/06 T-053, 시안에 없다)) ·
    //    밸브 핸들 칸(누른 채 원을 그리며 돌린다, 둘레의 속도 안내 점)
    //  - T02 낙하 (시안 R03-R04_labs.html 6판): 오른쪽 세로 게이지(0~150 cm, 규격 띠 97~103 cm) · [누르고 있으면 당기기]
    //  - T03 내열 (같은 시안): 가열 시간 막대(끝 = 기준) · ▲위로 ▼아래로 (누르고 있기)
    // 그림이 있는 칸(계기·핸들·화살표)은 방과 같은 도트로 그려 정수배로 키운다. 글자는 모두 글자 역할로 (Screens 7.1).
    public sealed partial class LabRoomUI
    {
        public event Action QuitPressed;
        public event Action<float> Turned;      // 제어반 밸브 핸들을 돌렸다 (시계 방향 라디안)
        public event Action<bool> PullChanged;  // 낙하 당기기 버튼을 누르고 있는지
        public event Action<int> AimChanged;    // 내열 ▲▼: −1 위로 · +1 아래로 · 0

        // 가압 속도 계기 (시안 svg 210×120 을 도트 3px 로): 반원 가운데 (35, 37), 판 반지름 31, 칸 반지름 28 · 폭 5, 바늘 26
        const int DialW = 70, DialH = 40, DialPx = 3, DialCx = 35, DialCy = 37;
        // 제어반 밸브 핸들 (시안 svg 100×100 → 56도트, 도트 3px = 168px)
        const int WheelDots = 56, WheelPx = 3;
        // 판 바탕의 알파 (⚠ 디자이너 시안 sRGB 85% 를 선형 색 공간으로 옮긴 값 — 즉석 조정 대상, T-057)
        const float ConsoleAlpha = 0.95f;
        static readonly string[] ArrowUp = { "....#....", "...###...", "..#####..", ".#######.", "#########", "...###...", "...###...", "...###...", "...###..." };

        sealed class Console
        {
            public int Lab;
            public RectTransform Root;
            public CanvasGroup Group;
            public Text Count, Item, Value, Sub, Status, QuitText;
            public Button Quit;
            public Image QuitImg;
            // 가로 막대 (압착 하중 · 내열 가열 시간)
            public RectTransform BarFill;
            public Image BarFillImg;
            // 압착
            public PixelLayer Dial, Wheel;
            public Text RateText, CrankTitle, CrankSub;
            public RectTransform OverFill, DriftFill;
            public Image DriftFillImg;
            public CrankPad Crank;
            public Image CrankImg;
            public CanvasGroup CrankGroup;
            // 낙하
            public RectTransform VFill, VMark;
            public Image VFillImg, VBand;
            public HoldButton Act;
            public Image ActImg;
            public Text ActText;
            // 내열
            public HoldButton Up, Down;
            public Image UpImg, DownImg, UpIcon, DownIcon;
            public Text UpText, DownText;
        }

        readonly Console[] consoles = new Console[3];
        bool? result;           // 판정이 난 시험: 합격 파랑 · 미달 빨강 (숫자·막대 색)

        public bool ConsoleOpen => Array.Exists(consoles, c => c != null && c.Root.gameObject.activeSelf);
        public bool CrankDown => consoles[Labs.Press].Crank.IsDown;
        public bool PullDown => consoles[Labs.Drop].Act.IsDown;
        public int AimDown => (consoles[Labs.Heat].Down.IsDown ? 1 : 0) - (consoles[Labs.Heat].Up.IsDown ? 1 : 0);

        void BuildConsoles()
        {
            consoles[Labs.Press] = BuildPress();
            consoles[Labs.Drop] = BuildDrop();
            consoles[Labs.Heat] = BuildHeat();
        }

        // ---------- 공통 틀 ----------

        Console Frame(int lab, string title, out RectTransform root)
        {
            var c = new Console { Lab = lab };
            // 판: 바탕만 반투명(뒤의 방이 조금 비친다) · 테두리 6 · 그림자 5 — 디자이너 11/14 확정 "바탕 반투명"·그림자 절반 (T-057).
            // 시안은 sRGB 85% 섞기 — 이 프로젝트는 선형 색 공간이라 같은 모습이 알파 약 0.95 (⚠ 3층에서 눈으로 — 즉석 조정 대상)
            var img = UiKit.GlassPlate($"Console {Labs.Names[lab]}", hud.Slot(RoomUI.Layer.Panel), new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, ConsoleAlpha),
                UiKit.Border, 5, raycast: true);
            c.Root = root = img.rectTransform;
            UiKit.Anchor(root, Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(ConsoleW, 0));
            UiKit.VStack(img, 12, new RectOffset(28, 28, 20, 26));
            UiKit.FitHeight(img);
            c.Group = img.gameObject.AddComponent<CanvasGroup>();

            // 머리: 실험실 색 제목 상자(164×50 · 테두리 4 · 그림자 없음, 안에 어두운 시험 이름 — 디자이너 11/14 "제목을 노란 글자 상자에", T-057) | 남은 시험
            var head = UiKit.Node("Head", root);
            UiKit.HStack(head, 14, null, TextAnchor.MiddleLeft);
            var chip = UiKit.Plate("Lab Title", head, (Color)Labs.Color[lab], 4, 0);
            UiKit.Size(chip, prefW: 164, prefH: 50, minW: 164, minH: 50);
            var name = UiKit.Text(chip, title, TextRole.Label, UiKit.AccentInk, TextAnchor.MiddleCenter);
            UiKit.Stretch(name.rectTransform);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Spacer(head);
            c.Count = UiKit.Text(head, "", TextRole.Body, UiKit.Accent, TextAnchor.MiddleRight);    // "남은 시험 n/m회" — 한글 문구라 본문 역할
            c.Item = UiKit.Text(root, "", TextRole.Caption, UiKit.PanelMuted);
            return c;
        }

        // 큰 숫자 줄: 이름 · 값(칸 안의 큰 값) · 단위 · 작은 글(한글이 섞여 본문 역할)
        static void Readout(Console c, Component parent, string label, string unit, float valueW, bool withSub)
        {
            var row = UiKit.Node("Readout", parent);
            UiKit.HStack(row, 10, null, TextAnchor.LowerLeft);
            UiKit.Text(row, label, TextRole.Caption, UiKit.PanelMuted, TextAnchor.LowerLeft);
            c.Value = UiKit.Text(row, "0", TextRole.NumberLarge, UiKit.Accent, TextAnchor.LowerRight);
            UiKit.Size(c.Value, prefW: valueW, minW: valueW);
            c.Value.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Size(UiKit.Text(row, unit, TextRole.Number, UiKit.PanelMuted, TextAnchor.LowerLeft), prefW: 44, minW: 44);
            if (!withSub) return;
            c.Sub = UiKit.Text(row, "", TextRole.Caption, UiKit.PanelMuted, TextAnchor.LowerRight);
            UiKit.Size(c.Sub, flexW: 1, prefW: 0);
        }

        // 가로 막대: tick 은 기준 눈금 자리 (0~1), 그 위에 작은 이름
        static void Bar(Console c, Component parent, float tick, string tickText)
        {
            // 막대 바깥 34 (시안 .bar 높이 26 + 테두리 4), 기준 눈금은 막대 안쪽 위아래로 12 씩 나온다 (끝 눈금은 오른쪽 테두리 안쪽)
            var bar = UiKit.Node("Bar", parent);
            UiKit.Size(bar, prefH: 64, minH: 64);
            var track = UiKit.Plate("Track", bar, UiKit.Panel2, 4, 0);
            UiKit.Anchor(track.rectTransform, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            track.rectTransform.anchorMax = new Vector2(1, 0);
            track.rectTransform.sizeDelta = new Vector2(0, 34);
            c.BarFillImg = UiKit.Box("Fill", track.rectTransform, UiKit.Accent);
            c.BarFill = UiKit.Stretch(c.BarFillImg.rectTransform);
            c.BarFill.offsetMin = new Vector2(4, 4);
            c.BarFill.offsetMax = new Vector2(-4, -4);
            c.BarFill.anchorMax = new Vector2(0, 1);
            var end = tick >= 1;
            var mark = UiKit.Box("Tick", bar, UiKit.PanelInk);
            UiKit.Anchor(mark.rectTransform, new Vector2(tick, 0), new Vector2(end ? 1 : 0.5f, 0), new Vector2(end ? -4 : 0, -8), new Vector2(6, 50));
            var label = UiKit.Text(bar, tickText, TextRole.Caption, UiKit.PanelMuted, end ? TextAnchor.LowerRight : TextAnchor.LowerCenter);
            UiKit.Anchor(label.rectTransform, new Vector2(tick, 0), new Vector2(end ? 1 : 0.5f, 0), new Vector2(end ? -4 : 0, 46), new Vector2(200, 26));
        }

        Text StatusLine(Component parent)
        {
            var t = UiKit.Text(parent, "", TextRole.Body, UiKit.PanelInk);
            UiKit.Size(t, minH: 60);
            return t;
        }

        void QuitButton(Console c, Component parent)
        {
            c.Quit = UiKit.Button(parent, "그만두기", TextRole.BodyStrong, UiKit.Panel2, UiKit.PanelInk, 132, out c.QuitText);
            c.QuitImg = (Image)c.Quit.targetGraphic;
            UiKit.Size(c.QuitImg, prefW: 190, minW: 190, prefH: 132, minH: 132);
            c.Quit.transition = Selectable.Transition.None;
            c.Quit.onClick.AddListener(() => QuitPressed?.Invoke());
        }

        // 도트 그림 한 장 (방과 같은 PixelLayer 에 그려 UI 그림으로 쓴다 — 방에는 그리지 않는다)
        PixelLayer DotImage(string name, Component parent, int w, int h, int px, out Image img)
        {
            var layer = PixelLayer.Create(name, transform, 0, 0, w, h, 0, null);
            layer.Renderer.enabled = false;
            img = UiKit.Box(name, parent, Color.white);
            img.sprite = layer.Sprite;
            UiKit.Size(img, prefW: w * px, prefH: h * px, minW: w * px, minH: h * px);
            return layer;
        }

        // ---------- T01 압착 ----------

        Console BuildPress()
        {
            var c = Frame(Labs.Press, "압착 시험", out var root);

            // 큰 숫자·하중 막대(왼쪽) | 가압 속도 계기(오른쪽)
            var main = UiKit.Node("Main", root);
            UiKit.HStack(main, 16, null, TextAnchor.MiddleLeft);
            var left = UiKit.Node("Left", main);
            UiKit.VStack(left, 12);
            UiKit.Size(left, flexW: 1, prefW: 0);
            Readout(c, left, "하중", "kN", 170, false);
            Bar(c, left, 2f / 3f, "합격기준");

            var rate = UiKit.Node("Rate", main);
            UiKit.VStack(rate, 4, null, TextAnchor.UpperCenter).childForceExpandWidth = false;
            UiKit.Size(rate, prefW: 210, minW: 210);
            c.Dial = DotImage("Rate Dial", rate, DialW, DialH, DialPx, out _);
            c.RateText = UiKit.Text(rate, "", TextRole.Caption, UiKit.PanelMuted, TextAnchor.UpperCenter);
            UiKit.Size(c.RateText, prefW: 210);
            var over = UiKit.Plate("Over", rate, UiKit.Panel2, 3, 0);
            UiKit.Size(over, prefW: 180, prefH: 14, minW: 180, minH: 14);
            var fill = UiKit.Box("Fill", over, UiKit.Fail);
            c.OverFill = UiKit.Stretch(fill.rectTransform);
            c.OverFill.offsetMin = new Vector2(3, 3);
            c.OverFill.offsetMax = new Vector2(-3, -3);
            c.OverFill.anchorMax = new Vector2(0, 1);
            // 벗어남 막대: 과부하 막대와 같은 꼴, 바로 아래 (11/06 T-053 — 시료에 닿은 뒤 초록 띠 밖이 1.5초 이어지면 그 시도 실패)
            var drift = UiKit.Plate("Drift", rate, UiKit.Panel2, 3, 0);
            UiKit.Size(drift, prefW: 180, prefH: 14, minW: 180, minH: 14);
            c.DriftFillImg = UiKit.Box("Fill", drift, UiKit.Warn);
            c.DriftFill = UiKit.Stretch(c.DriftFillImg.rectTransform);
            c.DriftFill.offsetMin = new Vector2(3, 3);
            c.DriftFill.offsetMax = new Vector2(-3, -3);
            c.DriftFill.anchorMax = new Vector2(0, 1);

            c.Sub = UiKit.Text(root, "", TextRole.Caption, UiKit.PanelMuted);
            c.Status = StatusLine(root);

            // 밸브 핸들 칸 (높이 216 — 핸들 그림 168 + "돌려서 가압 / 시계 방향 · 초록 점과 같은 빠르기로") + 그만두기
            var controls = UiKit.Node("Controls", root);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6), TextAnchor.LowerLeft);
            c.CrankImg = UiKit.Plate("Crank", controls, UiKit.Panel2, 5, 0, raycast: true);
            UiKit.HardShadow(c.CrankImg, 0, UiKit.ButtonShadow);
            UiKit.Size(c.CrankImg, prefH: 216, minH: 216, flexW: 1, prefW: 0);
            UiKit.HStack(c.CrankImg, 14, new RectOffset(10, 14, 0, 0), TextAnchor.MiddleLeft);
            c.CrankGroup = c.CrankImg.gameObject.AddComponent<CanvasGroup>();
            c.Wheel = DotImage("Wheel", c.CrankImg, WheelDots, WheelDots, WheelPx, out var wheelImg);
            wheelImg.raycastTarget = false;
            var words = UiKit.Node("Words", c.CrankImg);
            UiKit.VStack(words, 8, null, TextAnchor.MiddleLeft);
            UiKit.Size(words, flexW: 1, prefW: 0);
            c.CrankTitle = UiKit.Text(words, "돌려서 가압", TextRole.BodyStrong, UiKit.PanelInk);
            // 시안의 "↻" 는 글꼴 셋 모두에 없는 글자라 말로 쓴다 (웹 빌드에는 OS 글꼴이 없다)
            c.CrankSub = UiKit.Text(words, "시계 방향 · 초록 점과 같은 빠르기로", TextRole.Caption, UiKit.PanelMuted);
            c.Crank = c.CrankImg.gameObject.AddComponent<CrankPad>();
            c.Crank.Center = wheelImg.rectTransform;
            c.Crank.Turned += d => Turned?.Invoke(d);
            QuitButton(c, controls);
            c.Root.gameObject.SetActive(false);     // 버튼을 다 붙인 뒤에 끈다 (꺼진 채 붙이면 Button 이 그림을 잡지 못한다)
            return c;
        }

        // 가압 속도 계기 (시안 drawDial): 반원 판 · 칸 넷(회색 느림 · 초록 알맞음 · 주황 조금 빠름 · 빨강 과부하) · 흰 바늘. 빨강이면 판이 붉어진다
        static void PaintDial(PixelLayer g, float rate, bool red)
        {
            g.Clear();
            var face = red ? UiKit.Mix(UiKit.Fail, 0.22f, UiKit.Panel2) : UiKit.Panel2;
            var max = PressTest.BandMax;
            for (var y = 0; y <= DialCy + 2; y++)
            for (var x = 0; x < DialW; x++)
            {
                float dx = x - DialCx, dy = y - DialCy, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 32.5f) continue;
                if (d > 30.8f || y > DialCy) { g.R(x, y, 1, 1, UiKit.Edge); continue; }
                if (d >= 25.4f && d <= 30.6f && y <= DialCy - 0)
                {
                    // 왼쪽(느림)에서 오른쪽(빠름)으로: 바늘과 같은 각도 → 비율
                    var f = Mathf.Clamp01(1 - Mathf.Atan2(-dy, dx) / Mathf.PI);
                    var v = f * max;
                    g.R(x, y, 1, 1, v < PressTest.BandLo ? UiKit.Hex(0x5d6872) : v <= PressTest.BandHi ? UiKit.Hex(0x5fbf5a) : v <= PressTest.BandOver ? UiKit.Warn : UiKit.Fail);
                    continue;
                }
                g.R(x, y, 1, 1, face);
            }
            var a = (-90 + 180 * Mathf.Clamp01(rate / max)) * Mathf.Deg2Rad;
            g.Thick(DialCx, DialCy, DialCx + Mathf.Sin(a) * 26, DialCy - Mathf.Cos(a) * 26, 2, UiKit.PanelInk);
            g.R(DialCx - 3, DialCy - 3, 5, 5, UiKit.Ink);
            g.Apply();
        }

        // 제어반 밸브 핸들 (시안 svg #wheel): 판 · 점선 길 · 속도 안내 점 | 돌아가는 바퀴살 셋 · 빨간 테두리 · 축 · 손잡이
        static void PaintWheel(PixelLayer g, float angle, float pacer, bool pacerOn)
        {
            g.Clear();
            const float k = WheelDots / 100f;
            float cx = 50 * k, cy = 50 * k;
            Vector2 P(float deg, float r)
            {
                var q = deg * Mathf.Deg2Rad;
                return new Vector2(cx + Mathf.Cos(q) * r * k, cy + Mathf.Sin(q) * r * k);
            }
            g.Disc(Mathf.RoundToInt(cx), Mathf.RoundToInt(cy), Mathf.RoundToInt(48 * k), UiKit.Edge);
            g.Disc(Mathf.RoundToInt(cx), Mathf.RoundToInt(cy), Mathf.RoundToInt(46 * k), UiKit.Panel);
            for (var deg = -90f; deg < 225f; deg += 9)
            {
                var p0 = P(deg, 41);
                var p1 = P(deg + 4, 41);
                g.Thick(p0.x, p0.y, p1.x, p1.y, 1, UiKit.PaperMuted);
            }
            var tip = P(-152, 41);
            g.R(tip.x - 1, tip.y - 1, 3, 3, UiKit.PaperMuted);
            var turn = angle * Mathf.Rad2Deg;
            var c = new Vector2(cx, cy);
            foreach (var s in new[] { -90f, 30f, 150f })
            {
                var e = P(s + turn, 32);
                g.Thick(c.x, c.y, e.x, e.y, 5, UiKit.Edge);
            }
            foreach (var s in new[] { -90f, 30f, 150f })
            {
                var e = P(s + turn, 32);
                g.Thick(c.x, c.y, e.x, e.y, 2, UiKit.Rule);
            }
            for (var i = 0; i < 40; i++)
            {
                var a0 = P(i * 9 + turn, 32);
                var a1 = P((i + 1) * 9 + turn, 32);
                g.Thick(a0.x, a0.y, a1.x, a1.y, 6, UiKit.Edge);
            }
            for (var i = 0; i < 40; i++)
            {
                var a0 = P(i * 9 + turn, 32);
                var a1 = P((i + 1) * 9 + turn, 32);
                g.Thick(a0.x, a0.y, a1.x, a1.y, 3, UiKit.Hex(0xe24b4a));
            }
            g.Disc(Mathf.RoundToInt(cx), Mathf.RoundToInt(cy), 4, UiKit.Edge);
            g.Disc(Mathf.RoundToInt(cx), Mathf.RoundToInt(cy), 3, UiKit.Hex(0x9aa5b1));
            var gp = P(-45 + turn, 32);
            g.R(gp.x - 3, gp.y - 3, 7, 7, UiKit.Edge);
            // 손잡이 노랑 + 왼쪽 위 빛 한 줄 (디자이너 11/14 "핸들 손잡이 노랑", T-057 — 낙하 줄 손잡이와 같은 두 노랑)
            g.R(gp.x - 2, gp.y - 2, 5, 5, UiKit.Hex(0xf2c12e));
            g.R(gp.x - 2, gp.y - 2, 5, 1, UiKit.Hex(0xfbe58a));     // 도트 층은 아래로 +y — 윗줄
            g.R(gp.x - 2, gp.y - 2, 1, 5, UiKit.Hex(0xfbe58a));     // 왼줄
            if (pacerOn)
            {
                var pp = P(-90 + pacer * 360, 41);
                g.Disc(Mathf.RoundToInt(pp.x), Mathf.RoundToInt(pp.y), 3, UiKit.Edge);
                g.Disc(Mathf.RoundToInt(pp.x), Mathf.RoundToInt(pp.y), 2, UiKit.Hex(0x5fbf5a));
            }
            g.Apply();
        }

        void UpdatePress(Console c, PressTest t)
        {
            var spec = t.Spec;
            if (spec == null) return;
            var load = t.Load;
            SetText(c.Value, load.ToString("F1"));
            var sub = spec.ShowMpa ? $"{load / Rules.KnPerMpa:F1} MPa · 기준 {spec.R / Rules.KnPerMpa:F1} MPa" : $"기준 {spec.R:F1} kN";
            SetText(c.Sub, $"{sub} · 시도 {Mathf.Min(t.Used + 1, LabTest.Tries)}/{LabTest.Tries}");
            var tone = result == null ? UiKit.Accent : result.Value ? UiKit.Pass : UiKit.Fail;
            Fill(c, load / (1.5f * spec.R), tone);
            c.Value.color = tone;
            var rate = t.Rate;
            PaintDial(c.Dial, rate, rate > PressTest.BandOver);
            SetText(c.RateText, $"가압 속도 <color={UiKit.HexOf(UiKit.PanelInk)}>{rate:F1}</color> 바퀴/초");
            c.OverFill.anchorMax = new Vector2(t.OverFill, 1);
            c.DriftFill.anchorMax = new Vector2(t.DriftFill, 1);
            c.DriftFillImg.color = t.RateZone == PressTest.Zone.Slow ? UiKit.PanelMuted : UiKit.Warn;
            var can = t.CanTurn;
            PaintWheel(c.Wheel, t.WheelAngle, t.PacerPhase, can);
            c.CrankGroup.alpha = can ? 1 : 0.5f;
            c.CrankImg.color = can && c.Crank.IsDown ? UiKit.Mix((Color)Labs.Color[Labs.Press], 0.22f, UiKit.Panel2) : UiKit.Panel2;
        }

        // ---------- T02 낙하 ----------

        Console BuildDrop()
        {
            var c = Frame(Labs.Drop, "낙하 시험", out var root);

            // 큰 숫자·상태·버튼(왼쪽) | 세로 게이지(오른쪽, 세 줄에 걸침)
            var main = UiKit.Node("Main", root);
            UiKit.HStack(main, 16, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
            var left = UiKit.Node("Left", main);
            UiKit.VStack(left, 12);
            UiKit.Size(left, flexW: 1, prefW: 0);
            Readout(c, left, "높이", "cm", 80, true);
            c.Status = StatusLine(left);
            var controls = UiKit.Node("Controls", left);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6), TextAnchor.LowerLeft);
            c.ActImg = UiKit.Plate("Pull", controls, UiKit.Accent, 5, 0, raycast: true);
            UiKit.HardShadow(c.ActImg, 0, 4);       // 디자이너 11/14 그림자 절반 (8 → 4, T-057)
            UiKit.Size(c.ActImg, prefH: 132, minH: 132, flexW: 1, prefW: 0);
            c.Act = c.ActImg.gameObject.AddComponent<HoldButton>();
            c.Act.Changed += down => PullChanged?.Invoke(down);
            // 아래 끝 사선 줄무늬 (시안 .act: 강조 글자색 14px · 틈 14px, −45°)
            var stripes = UiKit.Box("Stripes", c.ActImg, Color.white);
            stripes.sprite = Stripes();
            stripes.type = Image.Type.Tiled;
            stripes.raycastTarget = false;
            stripes.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sr = stripes.rectTransform;
            sr.anchorMin = Vector2.zero;
            sr.anchorMax = new Vector2(1, 0);
            sr.pivot = new Vector2(0.5f, 0);
            sr.offsetMin = new Vector2(5, 5);
            sr.offsetMax = new Vector2(-5, 19);
            c.ActText = UiKit.Text(c.ActImg, "누르고 있으면 당기기" + hud.Key("Space", "#5a4a12"), TextRole.BodyStrong, UiKit.AccentInk, TextAnchor.MiddleCenter);
            UiKit.Stretch(c.ActText.rectTransform).offsetMin = new Vector2(10, 0);
            c.ActText.rectTransform.offsetMax = new Vector2(-10, 0);
            QuitButton(c, controls);

            // 세로 게이지 (폭 64, 0~150 cm, 50 cm 마다 줄, 규격 띠 97~103 cm 실험실 색 — 띠 안이면 채워진다, 흰 지금 높이 선)
            var gauge = UiKit.Plate("Gauge", main, UiKit.Panel2, 4, 0);
            UiKit.Size(gauge, prefW: 64, minW: 64);
            // 50 cm 마다 줄 (시안 repeating-linear-gradient — 맨 위 150 cm 줄 포함)
            for (var i = 1; i <= 3; i++)
            {
                var line = UiKit.Box("Line", gauge, UiKit.Mix(UiKit.PanelMuted, 0.55f, UiKit.Panel2));
                UiKit.Anchor(line.rectTransform, new Vector2(0, i / 3f), new Vector2(0, i < 3 ? 0.5f : 1), new Vector2(4, i < 3 ? 0 : -4), new Vector2(56, 3));
            }
            c.VFillImg = UiKit.Box("Fill", gauge, UiKit.Accent);
            c.VFill = UiKit.Stretch(c.VFillImg.rectTransform);
            c.VFill.offsetMin = new Vector2(4, 4);
            c.VFill.offsetMax = new Vector2(-4, -4);
            c.VFill.anchorMax = new Vector2(1, 0);
            float lo = (DropTest.SpecCm - DropTest.TolCm) / (float)DropTest.MaxCm, hi = (DropTest.SpecCm + DropTest.TolCm) / (float)DropTest.MaxCm;
            // 규격 띠: 반투명 실험실 색 칠 + 위아래 3px 실험실 색 선 (시안 .vband border-block — 선은 띠 높이 밖에 붙는다)
            c.VBand = UiKit.Box("Band", gauge, (Color)Labs.Color[Labs.Drop]);
            var band = c.VBand.rectTransform;
            band.anchorMin = new Vector2(0, lo);
            band.anchorMax = new Vector2(1, hi);
            band.offsetMin = new Vector2(-10, -3);
            band.offsetMax = new Vector2(10, 3);
            foreach (var top in new[] { false, true })
            {
                var edge = UiKit.Box("Edge", c.VBand, (Color)Labs.Color[Labs.Drop]);
                UiKit.Anchor(edge.rectTransform, new Vector2(0, top ? 1 : 0), new Vector2(0, top ? 1 : 0), Vector2.zero, new Vector2(0, 3));
                edge.rectTransform.anchorMax = new Vector2(1, top ? 1 : 0);
            }
            var mark = UiKit.Plate("Now", gauge, UiKit.PanelInk, 2, 0);
            c.VMark = mark.rectTransform;
            c.VMark.anchorMin = new Vector2(0, 0);
            c.VMark.anchorMax = new Vector2(1, 0);
            c.VMark.pivot = new Vector2(0.5f, 0.5f);
            c.VMark.sizeDelta = new Vector2(28, 10);
            c.Root.gameObject.SetActive(false);
            return c;
        }

        void UpdateDrop(Console c, DropTest t)
        {
            var lab = (Color)Labs.Color[Labs.Drop];
            var on = t.InBand;
            SetText(c.Value, t.HeightCm.ToString());
            c.Value.color = result == null ? (on ? lab : UiKit.Accent) : result.Value ? UiKit.Pass : UiKit.Fail;
            SetText(c.Sub, $"규격 {DropTest.SpecCm} ±{DropTest.TolCm} cm · 시도 {Mathf.Min(t.Used + 1, LabTest.Tries)}/{LabTest.Tries}");     // 띠 밖에서 떼면 한 번 (11/06 T-053 — 전 "넘김 n/3")
            var f = t.Fill;
            c.VFill.anchorMax = new Vector2(1, f);
            c.VFillImg.color = result == null ? UiKit.Accent : result.Value ? UiKit.Pass : UiKit.Fail;
            c.VMark.anchorMin = c.VMark.anchorMax = new Vector2(0.5f, f);
            c.VMark.sizeDelta = new Vector2(64 + 28, 10);
            c.VBand.color = on ? lab : new Color(lab.r, lab.g, lab.b, 0.45f);
            var can = t.CanPull;
            var down = can && t.Held;
            c.ActImg.color = !can ? new Color(0.42f, 0.41f, 0.37f) : down ? UiKit.Accent * 0.9f : UiKit.Accent;
            c.ActText.rectTransform.anchoredPosition = new Vector2(0, down ? -4 : 0);
        }

        // ---------- T03 내열 ----------

        Console BuildHeat()
        {
            var c = Frame(Labs.Heat, "내열 시험", out var root);
            Readout(c, root, "가열 시간", "초", 80, true);
            Bar(c, root, 1, "기준");
            c.Status = StatusLine(root);

            // ▲위로 · ▼아래로 (누르고 있기, 높이 132) — 토치는 저절로 타서 불꽃 버튼이 없다
            var pad = UiKit.Node("Pad", root);
            UiKit.HStack(pad, 14, null, TextAnchor.MiddleLeft).childForceExpandWidth = true;
            c.Up = AimButton(pad, "위로", "↑", false, out c.UpImg, out c.UpIcon, out c.UpText);
            c.Down = AimButton(pad, "아래로", "↓", true, out c.DownImg, out c.DownIcon, out c.DownText);
            c.Up.Changed += _ => AimChanged?.Invoke(AimDown);
            c.Down.Changed += _ => AimChanged?.Invoke(AimDown);

            var controls = UiKit.Node("Controls", root);
            UiKit.HStack(controls, 14, new RectOffset(0, 0, 4, 6), TextAnchor.LowerRight);
            UiKit.Spacer(controls);
            QuitButton(c, controls);
            c.Root.gameObject.SetActive(false);     // 버튼을 다 붙인 뒤에 끈다 (꺼진 채 붙이면 Button 이 그림을 잡지 못한다)
            return c;
        }

        HoldButton AimButton(Component parent, string label, string key, bool down, out Image img, out Image icon, out Text text)
        {
            img = UiKit.Plate(label, parent, UiKit.Panel2, 5, 0, raycast: true);
            UiKit.HardShadow(img, 0, UiKit.ButtonShadow);
            UiKit.Size(img, prefH: 132, minH: 132, flexW: 1, prefW: 0);
            UiKit.HStack(img, 14, null, TextAnchor.MiddleCenter);
            var arrow = DotImage("Arrow", img, 9, 9, 4, out icon);
            icon.raycastTarget = false;
            PaintArrow(arrow, down, (Color)Labs.Color[Labs.Heat]);
            text = UiKit.Text(img, label + Key(key), TextRole.BodyStrong, UiKit.PanelInk, TextAnchor.MiddleLeft);
            return img.gameObject.AddComponent<HoldButton>();
        }

        // 당기기 버튼 아래 끝 사선 줄무늬 한 칸 (40×14 를 이어 붙인다: 강조 글자색 20 · 틈 20 — 45° 로 기울어 폭 약 14)
        static Sprite stripes;
        internal static Sprite Stripes()
        {
            if (stripes != null) return stripes;
            const int w = 40, h = 14;
            var px = new Color32[w * h];
            Color32 ink = UiKit.AccentInk;
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                px[y * w + x] = ((x + y) % w) < w / 2 ? ink : new Color32(0, 0, 0, 0);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "Stripes" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return stripes = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0, 0), 100, 0, SpriteMeshType.FullRect);   // 캔버스 기준(100)과 같게: 텍셀 하나 = 1px
        }

        static void PaintArrow(PixelLayer g, bool down, Color color)
        {
            g.Clear();
            for (var y = 0; y < 9; y++)
            for (var x = 0; x < 9; x++)
                if (ArrowUp[down ? 8 - y : y][x] == '#') g.R(x, y, 1, 1, color);
            g.Apply();
        }

        void UpdateHeat(Console c, HeatTest t)
        {
            var lab = (Color)Labs.Color[Labs.Heat];
            var on = t.CanAim && t.InZone;
            SetText(c.Value, t.HeatTime.ToString("F1"));
            // 가스가 떨어져 쉬는 동안 가스 숫자가 빨갛게 깜빡인다 (11/06 사용자 3층 → 브레인 결정, 방의 가스통과 같은 때)
            var gas = $"가스 {Mathf.CeilToInt(t.GasLeft)}초";
            if (t.GasAlarm) gas = $"<color={UiKit.HexOf(UiKit.Fail)}>{gas}</color>";
            SetText(c.Sub, $"기준 {t.Need:F1}초 · {gas} · 시도 {Mathf.Min(t.Used + 1, LabTest.Tries)}/{LabTest.Tries}");
            var tone = result == null ? (on ? lab : UiKit.Accent) : result.Value ? UiKit.Pass : UiKit.Fail;
            Fill(c, t.Time01, tone);
            c.Value.color = tone;
            var can = t.CanAim;
            AimLook(c.UpImg, c.UpIcon, c.UpText, can, can && t.AimDir < 0, lab);
            AimLook(c.DownImg, c.DownIcon, c.DownText, can, can && t.AimDir > 0, lab);
        }

        // 쓸 수 있을 때만 켜고, 누르고 있는 동안 눌린 모양 (시안 .ctl.is-down · :disabled — 꺼지면 글자·화살표가 옅어진다)
        static void AimLook(Image img, Image icon, Text text, bool can, bool down, Color lab)
        {
            img.color = down ? UiKit.Mix(lab, 0.3f, UiKit.Panel2) : UiKit.Panel2;
            text.color = can ? UiKit.PanelInk : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            icon.color = new Color(1, 1, 1, can ? 1 : 0.35f);
        }

        // ---------- 열기·닫기·매 프레임 ----------

        public void ShowConsole(int lab, string item, int testsLeft, int testsPerDay)
        {
            HideConsole();
            var c = consoles[lab];
            c.Item.text = item;
            c.Count.text = hud.Practice ? "연수 · 시험 횟수가 줄지 않아요" : $"남은 시험 {testsLeft}/{testsPerDay}회";     // 0일차 (시안 4판)
            c.Status.text = "";
            result = null;
            c.Root.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(c.Root);
            Restart(ref consoleRoutine, SlideIn(c.Root, c.Group, new Vector2(Margin, Margin), -1));
        }

        public void HideConsole()
        {
            ReleaseHold();
            foreach (var c in consoles) c.Root.gameObject.SetActive(false);
        }

        public void ReleaseHold()
        {
            consoles[Labs.Press].Crank.Release();
            consoles[Labs.Drop].Act.Release();
            consoles[Labs.Heat].Up.Release();
            consoles[Labs.Heat].Down.Release();
        }

        // 판정이 났다: 숫자·막대를 합격 파랑 · 미달 빨강으로
        public void SetResult(bool pass) => result = pass;

        // 지금 시험의 제어반을 시험 상태로 채운다 (상태 한 줄 · 숫자 · 막대 · 버튼). canQuit: 결과가 나오기 전에만 그만둘 수 있다 (T01~T03 5번).
        // quit: 그 버튼 글 — 압착 합격 뒤 다시 연 부숴 보기 제어반은 "닫기"
        public void UpdateConsole(LabTest t, bool canQuit, string quit = "그만두기")
        {
            var c = consoles[t.Lab];
            if (!c.Root.gameObject.activeSelf) return;
            SetText(c.Status, t.Status);
            switch (t)
            {
                case PressTest p: UpdatePress(c, p); break;
                case DropTest d: UpdateDrop(c, d); break;
                case HeatTest h: UpdateHeat(c, h); break;
            }
            c.Quit.interactable = canQuit;
            c.QuitImg.color = canQuit ? UiKit.Panel2 : UiKit.Panel;
            c.QuitText.color = canQuit ? UiKit.PanelInk : new Color(UiKit.PanelInk.r, UiKit.PanelInk.g, UiKit.PanelInk.b, 0.35f);
            SetText(c.QuitText, quit);     // Esc 는 일시정지 — 그만두기는 버튼으로만 (T-066)
        }

        // 가로 막대는 2% 계단으로 찬다 (시안 width 50단계)
        static void Fill(Console c, float fill, Color color)
        {
            c.BarFill.anchorMax = new Vector2(Mathf.Round(Mathf.Clamp01(fill) * 50) / 50, 1);
            c.BarFillImg.color = color;
        }

        static void SetText(Text t, string s)
        {
            if (t.text != s) t.text = s;
        }
    }
}
