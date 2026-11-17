using System;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 0일차 연수 대화창 (Screens 2.6, T-045). 모양은 시안 Prototypes/screens/S01-P05-D0_title-tutorial.html 4판(보고 2·5·13장)의 CSS 를 옮겼다:
    // 화면 아래 가운데 대화창 x 198 · 아래 끝 1068 · 1524 × 168 (줄이 늘면 위로 자란다) — 종이색, 6px 선 + 안쪽 4px 선 + 딱딱한 그림자 10.
    // 대사(Dialog) 왼쪽 · 입력 표시 오른쪽(키 모양 64 + 할 일 + 다른 방법 / 터치 기기는 손가락 그림 + 할 일) · 넘기는 줄이면 오른쪽 아래 ▼ 깜빡임 ·
    // 마지막 줄은 입력 표시 자리에 "1일차로" 버튼(Heading, 104). 대화창 위 끝에 나르미(Narumi2D)가 서고, 그 바로 오른쪽 대화창 위 끝에 이름 꼬리표 "나르미"
    // (꼬리표 역할 — 펼침 창의 "오늘 n/m건" 칩과 같은 꼴), 대화창 위 오른쪽에 건너뛰기(높이 64 — 잘못 누르지 않게 작게). 낙하 시험 중에는 왼쪽 아래 제어반을 피해
    // 오른쪽(x 700 · 폭 1196)으로 비킨다. 가리킴 표시(UiKit.PointMark)는 펼침 창 위 · 대화창 아래 층(Mark)에 넷까지.
    // 무엇을 말하고 무엇을 막을지는 DayZero 가 정하고, 여기는 그리기만 한다
    public sealed partial class RoomUI
    {
        const float DlgLeft = 198, DlgW = 1524, DlgTestLeft = 700, DlgTestW = 1196, DlgBottom = 12, DlgMinH = 168, DlgSkipH = 64;
        // 두 줄 대화창의 위 끝 (화면 아래에서, 1080p px) — 0일차 업체 선정서의 오른쪽 열은 이 위에 둔다 (T-051)
        internal const float DialogTop = DlgBottom + DlgMinH;
        const float NarumiW = Narumi2D.W * Px, NarumiH = Narumi2D.H * Px;
        // 나르미가 서는 자리 (캔버스 왼쪽 x, 시안 선배와 같다): 사무실 210 · 실험실 210 · 낙하 시험 중 714 — 직원·펼침 창·제어반과 겹치지 않는 자리.
        // 사무실은 11/05 디자이너 배치로 팩스가 가운데(도트 84~108 = 504~648)로 와서 420 이면 "팩스까지 걸어가 볼까요" 줄에 팩스를 가린다 —
        // 맨 왼쪽 책상 위(전에도 책상 위였다)로 옮겼다 (T-030, 전 420)
        public const float NarumiOffice = 210, NarumiLab = 210, NarumiTest = 714;
        // 이름 꼬리표 왼쪽 = 나르미 캔버스 오른쪽 끝에서 이만큼 (그림 오른쪽의 빈 칸만큼 당긴다). 대화창 위 끝에 12px 걸친다 (건너뛰기와 같다)
        const float TagGap = -18, Overlap = 12;
        static readonly float[] Shake = { 0, -8, 8, -6, 6, 0 };     // 막혔을 때 대화창이 흔들리는 자리 (0.3초 6계단, 시안 nudge)

        static readonly string[] SkipDots = { "#....#....", "##...##...", "###..###..", "####.####.", "###..###..", "##...##...", "#....#...." };
        static readonly string[] TapDots =
        {
            "....##....", "...#oo#...", "...#oo#...", "...#oo###.", "...#oo#oo#", ".###oo#oo#",
            "#oo#ooooo#", "#oooooooo#", ".#ooooooo#", ".#oooooo#.", "..#ooooo#.", "...#####..",
        };
        static readonly string[] HoldDots =
        {
            ".#.##.#...", "...#oo#...", "...#oo#...", "...#oo###.", "...#oo#oo#", ".###oo#oo#",
            "#oo#ooooo#", "#oooooooo#", ".#ooooooo#", ".#oooooo#.", "..#ooooo#.", "...#####..",
        };

        // 입력 표시 한 줄 (시안 HINTS): 키보드 기기는 키 모양 + 할 일 + 다른 방법, 터치 기기는 손가락 그림 + 할 일
        public sealed class DialogHint
        {
            public string[] Keys;       // 없으면 두 기기 모두 손가락 그림 (업체 선정처럼 키가 없는 줄)
            public string Main, Sub, Touch;
            public bool Hold;           // 누르고 있기 · 떼기: 손가락 끝 위에 누름 표시 세 점
        }

        // 대화창 한 장면
        public struct DialogView
        {
            public string Text;
            public int Typed;           // 지금까지 흘린 글자 수
            public bool More;           // 넘기는 줄 (▼)
            public bool Finish;         // 마지막 줄 ("1일차로")
            public DialogHint Hint;     // null 이면 입력 표시 없음
            public bool Testing;        // 낙하 시험 중 (오른쪽으로 비킨다)
            public float NarumiX;
            public Narumi2D.Pose Pose;
            public bool Talking;        // 글자가 흐르는 중 (부리 · 들썩임)
            public float Shake;         // 흔들림 남은 시간 (0~0.3초)
        }

        public event Action DialogPressed, DialogFinished, DialogSkipped;

        // 디자이너 나르미 6칸 시트 (spr_narumi_emote — 씬 메뉴가 연결, T-058. 보통 한 칸 spr_narumi_idle 도 받는다). 없으면 Narumi2D 코드 도트
        [SerializeField] Texture2D narumiArt;

        RectTransform dlgRoot, dlgBox, dlgSkip, dlgTag, dlgMore, dlgHint, narumiRt;
        Text dlgText, hintMain, hintSub;
        Image dlgFinger;
        Button dlgGo;
        PixelLayer narumi;
        readonly List<Image> keyCaps = new List<Image>();
        readonly List<Text> keyTexts = new List<Text>();
        readonly RectTransform[] marks = new RectTransform[4];
        SpotlightDim spotlight;
        Sprite fingerTap, fingerHold;
        DialogHint shownHint;
        bool shownTouch, shownFinish;
        string shownText;
        float dlgClock;

        public bool DialogShown => dlgRoot.gameObject.activeSelf;
        public string DialogText => DialogShown ? dlgText.text : null;

        void BuildDialog()
        {
            spotlight = SpotlightDim.Create(Slot(Layer.Mark), UiKit.SpotlightShade);     // 덮개가 먼저(뒤), 칸 둘레 선이 그 위 (11/05 B 스포트라이트)
            for (var i = 0; i < marks.Length; i++) marks[i] = UiKit.PointMark(Slot(Layer.Mark));

            dlgRoot = UiKit.Stretch(UiKit.Node("Dialog", Slot(Layer.Dialog)));

            // 나르미: 도트 한 장(30×46)을 방과 같은 6배로. 발이 대화창 위 끝에 닿는다
            Narumi2D.Art = DotSheet.Of(narumiArt, narumiArt != null ? Mathf.Max(1, narumiArt.width / Narumi2D.W) : 1);     // 6칸 시트면 칸마다 (T-058)
            narumi = PixelLayer.Create("Narumi", transform, 0, 0, Narumi2D.W, Narumi2D.H, 0, null);
            narumi.Renderer.enabled = false;
            var face = UiKit.Box("Narumi", dlgRoot, Color.white);
            face.sprite = narumi.Sprite;
            narumiRt = face.rectTransform;
            UiKit.Anchor(narumiRt, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(NarumiW, NarumiH));

            // 대화창: 누르면 넘기는 줄은 다음 줄 (버튼을 누른 것은 버튼이 받는다)
            var box = UiKit.Plate("Box", dlgRoot, UiKit.Paper, 6, 5, raycast: true);     // 그림자 10 → 5 (그림자 절반, T-057)
            dlgBox = box.rectTransform;
            UiKit.Anchor(dlgBox, Vector2.zero, Vector2.zero, new Vector2(DlgLeft, DlgBottom), new Vector2(DlgW, DlgMinH));
            var inner = UiKit.Ring("Inner", box, UiKit.Rule, 4);
            inner.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(inner.rectTransform, 6);
            UiKit.HStack(box, 36, new RectOffset(58, 82, 26, 26), TextAnchor.MiddleLeft);     // 시안 안쪽 여백 52·76·20 + 테두리 6
            UiKit.Size(box, minH: DlgMinH);
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            box.gameObject.AddComponent<RoomTouch>().Down += _ => DialogPressed?.Invoke();

            dlgText = UiKit.Text(box, "", TextRole.Dialog, UiKit.PaperInk);
            UiKit.Size(dlgText, prefW: 0, flexW: 1);

            // 입력 표시
            dlgHint = UiKit.Node("Hint", box);
            UiKit.HStack(dlgHint, 18, null, TextAnchor.MiddleLeft);
            UiKit.Size(dlgHint, flexW: 0);      // 남는 폭은 대사가 갖는다
            var keys = UiKit.Node("Keys", dlgHint);
            UiKit.HStack(keys, 8, null, TextAnchor.MiddleLeft);
            for (var i = 0; i < 2; i++)
            {
                keyCaps.Add(KeyCap(keys, TextRole.Label, 64, 14, 2, out var t));
                keyTexts.Add(t);
            }
            fingerTap = UiKit.DotSprite(TapDots, UiKit.PaperInk, UiKit.Paper, "Finger Tap");
            fingerHold = UiKit.DotSprite(HoldDots, UiKit.PaperInk, UiKit.Paper, "Finger Hold");
            dlgFinger = UiKit.Box("Finger", keys, Color.white);
            dlgFinger.sprite = fingerTap;
            UiKit.Size(dlgFinger, prefW: 60, prefH: 72, minW: 60, minH: 72);
            var words = UiKit.Node("Words", dlgHint);
            UiKit.VStack(words, 0, null, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            hintMain = UiKit.Text(words, "", TextRole.BodyStrong, UiKit.PaperInk);
            hintMain.horizontalOverflow = HorizontalWrapMode.Overflow;
            hintSub = UiKit.Text(words, "", TextRole.Body, UiKit.PaperMuted);
            hintSub.horizontalOverflow = HorizontalWrapMode.Overflow;
            dlgHint.gameObject.SetActive(false);

            // 마지막 줄: 입력 표시 자리에 "1일차로" (제목체로 쓰는 큰 버튼)
            dlgGo = UiKit.Button(box, "1일차로", TextRole.Heading, UiKit.Accent, UiKit.AccentInk, 104, out _);
            UiKit.Size(dlgGo, prefW: 260, prefH: 104, minW: 260, minH: 104);
            dlgGo.onClick.AddListener(() => DialogFinished?.Invoke());
            dlgGo.gameObject.SetActive(false);

            // 넘기기 ▼ (오른쪽 아래, 0.9초마다 깜빡임)
            var more = UiKit.Box("More", box, UiKit.PaperInk);
            more.sprite = UiKit.Tail;
            more.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            dlgMore = more.rectTransform;
            UiKit.Anchor(dlgMore, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 28), new Vector2(40, 24));

            // 이름 꼬리표 (펼침 창의 "오늘 n/m건" 칩과 같은 꼴: 어두운 칸 · 3px 테두리 · 강조색 꼬리표 글자)
            var tag = UiKit.Plate("Name Tag", dlgRoot, UiKit.Panel, 3, 0);
            dlgTag = tag.rectTransform;
            UiKit.Anchor(dlgTag, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UiKit.HStack(tag, 0, new RectOffset(14, 14, 7, 7), TextAnchor.MiddleCenter);
            UiKit.FitBoth(tag);
            UiKit.Text(tag, "나르미", TextRole.Label, UiKit.Accent, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;

            // 건너뛰기 (대화창 위 오른쪽, 늘 보임. 확인 없이 1일차 아침 브리핑으로)
            var skip = UiKit.Plate("Skip", dlgRoot, UiKit.Panel, 4, 0, raycast: true);
            UiKit.HardShadow(skip, 0, 3);
            dlgSkip = skip.rectTransform;
            UiKit.Anchor(dlgSkip, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, DlgSkipH));
            UiKit.HStack(skip, 10, new RectOffset(22, 22, 0, 0), TextAnchor.MiddleCenter);     // 시안 18 + 테두리 4
            skip.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            UiKit.Text(skip, "건너뛰기", TextRole.BodyStrong, UiKit.PanelInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            Icon(skip, SkipDots, UiKit.PanelInk);
            Clickable(skip, () => DialogSkipped?.Invoke());

            dlgRoot.gameObject.SetActive(false);
        }

        // 키 모양 (시안 .key: 노란 칸 · 4px 검은 선 · 아래 그림자). 대화창 입력 표시는 64 · 키 글자 Label, 조작 안내 표는 46 · Code (11/03 브레인 결정)
        static Image KeyCap(Component parent, TextRole role, float size, int padX, float shadow, out Text text)
        {
            var cap = UiKit.Plate("Key", parent, UiKit.Accent, 4, 0);
            UiKit.HardShadow(cap, 0, shadow);
            UiKit.HStack(cap, 0, new RectOffset(padX, padX, 0, 0), TextAnchor.MiddleCenter);
            UiKit.Size(cap, prefH: size, minW: size, minH: size);
            text = UiKit.Text(cap, "", role, UiKit.AccentInk, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return cap;
        }

        // 도트 아이콘 (시안 .ico 30×24 — 건너뛰기 ▶▶ · 소리 · 펼치기)
        static Image Icon(Component parent, string[] rows, Color ink, float w = 30, float h = 24)
        {
            var img = UiKit.Box("Icon", parent, Color.white);
            img.sprite = UiKit.DotSprite(rows, ink, UiKit.Paper, "Icon");
            UiKit.Size(img, prefW: w, prefH: h, minW: w, minH: h);
            return img;
        }

        public void ShowDialog(bool on)
        {
            if (dlgRoot.gameObject.activeSelf != on) dlgRoot.gameObject.SetActive(on);
            if (!on) SetMarks(null);
        }

        // 대화창을 이 장면으로 (매 프레임). dt: 나르미 움직임 시간
        public void SetDialog(in DialogView v, float dt)
        {
            dlgClock += dt;
            var left = v.Testing ? DlgTestLeft : DlgLeft;
            var w = v.Testing ? DlgTestW : DlgW;
            var shake = v.Shake > 0 ? Shake[Mathf.Clamp(Mathf.FloorToInt((0.3f - v.Shake) / 0.05f), 0, Shake.Length - 1)] : 0;
            dlgBox.anchoredPosition = new Vector2(left + shake, DlgBottom);

            // 글자 흘림: 아직 안 나온 글자도 투명하게 자리를 잡아 두어 줄이 흔들리지 않는다 (시안 .rest)
            var n = Mathf.Clamp(v.Typed, 0, v.Text.Length);
            var s = n < v.Text.Length ? v.Text.Substring(0, n) + "<color=#00000000>" + v.Text.Substring(n) + "</color>" : v.Text;
            var changed = s != shownText || dlgBox.sizeDelta.x != w || v.Finish != shownFinish;
            if (s != shownText) dlgText.text = shownText = s;
            if (dlgBox.sizeDelta.x != w) dlgBox.sizeDelta = new Vector2(w, dlgBox.sizeDelta.y);
            changed |= SetHint(v.Hint);
            if (v.Finish != shownFinish) dlgGo.gameObject.SetActive(shownFinish = v.Finish);
            dlgMore.gameObject.SetActive(v.More && dlgClock % 0.9f < 0.45f);
            if (changed) LayoutRebuilder.ForceRebuildLayoutImmediate(dlgBox);

            // 나르미 · 이름 꼬리표 · 건너뛰기는 대화창 위 끝을 따라간다 (줄이 늘면 대화창이 위로 자란다)
            var top = DlgBottom + dlgBox.rect.height;
            narumiRt.anchoredPosition = new Vector2(v.NarumiX, top);
            dlgTag.anchoredPosition = new Vector2(v.NarumiX + NarumiW + TagGap, top - Overlap);
            dlgSkip.anchoredPosition = new Vector2(left + w, top - Overlap);
            Narumi2D.Paint(narumi, v.Pose, dlgClock, v.Talking);
        }

        // 입력 표시를 바꾼다. 바뀌었으면 true
        bool SetHint(DialogHint h)
        {
            var touch = TouchOnly || (h != null && h.Keys == null);
            if (h == shownHint && touch == shownTouch) return false;
            shownHint = h;
            shownTouch = touch;
            dlgHint.gameObject.SetActive(h != null);
            if (h == null) return true;
            for (var i = 0; i < keyCaps.Count; i++)
            {
                var on = !touch && i < h.Keys.Length;
                keyCaps[i].gameObject.SetActive(on);
                if (on) keyTexts[i].text = h.Keys[i];
            }
            dlgFinger.gameObject.SetActive(touch);
            dlgFinger.sprite = h.Hold ? fingerHold : fingerTap;
            hintMain.text = touch ? h.Touch : h.Main;
            hintSub.text = touch ? "" : h.Sub;
            hintSub.gameObject.SetActive(hintSub.text.Length > 0);
            return true;
        }

        // 가리킴 표시: 묶음마다 상자 하나 (최대 넷) — 상자 자리만 밝고 나머지는 덮개로 어둡게 (11/05 B 스포트라이트). null 이면 모두 숨긴다
        public void SetMarks(IReadOnlyList<RectTransform>[] groups)
        {
            for (var i = 0; i < marks.Length; i++)
            {
                if (groups != null && i < groups.Length) UiKit.PlaceMark(marks[i], groups[i]);
                else if (marks[i].gameObject.activeSelf) marks[i].gameObject.SetActive(false);
            }
            spotlight.SetHoles(marks);
        }
    }
}
