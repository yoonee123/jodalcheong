using System;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 타이틀 S01 (Screens S01, T-028). 모양은 시안 Prototypes/screens/S01-P05-D0_title-tutorial.html 4판(보고 2·13장)의 CSS:
    // 뒤에 사무실(RoomGame 이 켜 둔다)을 58% 어둡게 깔고, 가운데 위 150 에 제목판(문서 상자와 같은 갈색 틀 · 금색 못 + 종이 — 게임 제목 Hero, T-011 미정이라 자리표시),
    // 가운데 위 490 · 폭 600 에 시작(노란 줄무늬, 132, [Enter]) · 연수 건너뛰기(틀 없는 작은 글자 버튼, 64 — 11/03 브레인 결정) · 소리(문서 버튼, 96)
    // · 끝내기(문서 버튼, 96 — 11/03 사용자, 웹 빌드에서는 숨김), 아래 36 에 가상 표기와 출처 두 줄(Caption). 소리는 일시정지 P05 의 소리 버튼과 같은 상태다 (켜기/끄기, 저장 없음)
    public sealed partial class RoomUI
    {
        const float TitleTop = 150, TitleButtonsTop = 490, TitleButtonsW = 600, CreditsBottom = 36;

        static readonly string[] SoundOnDots = { "....#......", "...##...#..", "####.#...#.", "####.#.#.#.", "####.#.#.#.", "####.#...#.", "...##...#..", "....#......" };
        static readonly string[] SoundOffDots = { "....#......", "...##......", "####.#.#.#.", "####.#..#..", "####.#..#..", "####.#.#.#.", "...##......", "....#......" };

        public event Action TitleStarted, TitleSkipped, SoundToggled;
        public event Action QuitPressed;     // 끝내기 (타이틀은 바로, 일시정지는 확인 뒤)

        // 끝내기 버튼을 두는가: 웹 빌드는 브라우저에서 끌 수 없어 숨긴다 (Screens S01·P05)
        public static bool Quittable => Application.platform != RuntimePlatform.WebGLPlayer;

        RectTransform titleRoot;
        Image titleKey;
        Text titleSound, pauseSound;
        Image titleSoundIcon, pauseSoundIcon;
        Sprite soundOn, soundOff;

        public bool TitleShown => titleRoot.gameObject.activeSelf;

        void BuildTitle()
        {
            soundOn = UiKit.DotSprite(SoundOnDots, UiKit.PanelInk, UiKit.Paper, "Sound On");
            soundOff = UiKit.DotSprite(SoundOffDots, UiKit.PanelInk, UiKit.Paper, "Sound Off");
            titleRoot = UiKit.Stretch(UiKit.Node("S01 Title", Slot(Layer.Title)));

            // 뒤의 사무실을 어둡게 (시안 .t-dim: 배경색 58%). 방을 누르지 못하게 막는다
            var dim = UiKit.Box("Dim", titleRoot, UiKit.Hex(0x141821, 0.58f), raycast: true);
            Cover(dim.rectTransform);

            // 제목판: 갈색 판 · 6px 바깥선 · 안쪽 6px 테두리 · 금색 못 넷 · 12px 그림자, 안에 종이 (시안 .logo · .logo-paper)
            var logo = UiKit.Plate("Logo", titleRoot, BoxBrown, 6, 12);
            UiKit.Anchor(logo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -TitleTop), Vector2.zero);
            var edge = UiKit.Ring("Edge", logo, BoxEdge, 6);
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(edge.rectTransform, 6);
            foreach (var c in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                var nail = UiKit.Box("Nail", logo, Gold);
                nail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiKit.Anchor(nail.rectTransform, c, c, new Vector2(c.x > 0 ? -16 : 16, c.y > 0 ? -16 : 16), new Vector2(12, 12));
            }
            UiKit.VStack(logo, 0, new RectOffset(28, 28, 28, 28));
            UiKit.FitBoth(logo);
            var paper = UiKit.Plate("Paper", logo, UiKit.Paper, 4, 0);
            UiKit.VStack(paper, 14, new RectOffset(90, 90, 30, 26), TextAnchor.UpperCenter);
            // 게임 제목 (T-011 미정 — 자리표시). 타이틀에서는 Hero (11/03 브레인 결정, Screens 7.1)
            UiKit.Text(paper, "조달 검수", TextRole.Hero, UiKit.PaperInk, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Text(paper, "(가제 · 제목 미정)", TextRole.Caption, UiKit.PaperMuted, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;

            // 버튼 넷
            var buttons = UiKit.Node("Buttons", titleRoot);
            UiKit.Anchor(buttons, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -TitleButtonsTop), new Vector2(TitleButtonsW, 0));
            UiKit.VStack(buttons, 16);
            UiKit.FitHeight(buttons);

            // 시작: 압착 가압 버튼과 같은 노란 줄무늬 (6px 선 · 9px 그림자) + [Enter] 키 모양 (터치 기기에서는 숨긴다)
            var start = UiKit.Plate("Start", buttons, UiKit.Accent, 6, 0, raycast: true);
            UiKit.HardShadow(start, 0, 9);
            UiKit.Size(start, prefH: 132, minH: 132);
            UiKit.HStack(start, 22, null, TextAnchor.MiddleCenter);
            Stripes(start, 6);
            UiKit.Text(start, "시작", TextRole.Heading, UiKit.AccentInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            titleKey = KeyCap(start, TextRole.Code, 64, 14, 4, out var enter);
            enter.text = "Enter";
            titleKey.gameObject.SetActive(showKeys);
            Clickable(start, () => TitleStarted?.Invoke());

            // 연수 건너뛰기: 틀 없는 작은 글자 버튼 + ▶▶ (1일차 아침 브리핑으로)
            var skip = UiKit.Box("Skip Training", buttons, new Color(0, 0, 0, 0), raycast: true);
            UiKit.Size(skip, prefH: 64, minH: 64);
            UiKit.HStack(skip, 10, null, TextAnchor.MiddleCenter);
            UiKit.Text(skip, "연수 건너뛰기", TextRole.BodyStrong, UiKit.PanelInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            Icon(skip, SkipDots, UiKit.PanelInk);
            Clickable(skip, () => TitleSkipped?.Invoke());

            // 소리 (문서 버튼)
            var sound = IconButton(buttons, 96, false, out titleSound, out titleSoundIcon);
            Clickable(sound, () => SoundToggled?.Invoke());

            // 끝내기 (소리와 같은 문서 버튼, 아이콘 없음). 확인 없이 끈다 — 타이틀에는 잃을 진행이 없다
            var quit = DocButton(buttons, 96, out var quitText);
            quitText.text = "끝내기";
            Clickable(quit, () => QuitPressed?.Invoke());
            quit.gameObject.SetActive(Quittable);

            // 아래 표기: 가상 표기 · 출처 (시안 .credits — 어두운 판 90%)
            var credits = UiKit.Plate("Credits", titleRoot, new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.9f), 4, 0);
            UiKit.Anchor(credits.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, CreditsBottom), Vector2.zero);
            UiKit.VStack(credits, 2, new RectOffset(34, 34, 12, 14), TextAnchor.UpperCenter);
            UiKit.FitBoth(credits);
            UiKit.Text(credits, "기관명·업체명·수치는 가상입니다", TextRole.Caption, UiKit.PanelInk, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Text(credits, "제목 글꼴 티몬 몬소리체 © 2016 TICKETMONSTER · 본문 IBM Plex Sans KR · 숫자 DotGothic16 (SIL OFL 1.1) · 나르미 © 조달청",
                TextRole.Caption, UiKit.PanelMuted, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;

            SetSound(true);
            titleRoot.gameObject.SetActive(false);
        }

        // 버튼 아래 끝 사선 줄무늬 (압착·낙하 제어반의 가압·당기기 버튼과 같은 무늬). inset: 테두리 두께
        static Image Stripes(Image button, float inset)
        {
            var stripes = UiKit.Box("Stripes", button, Color.white);
            stripes.sprite = LabRoomUI.Stripes();
            stripes.type = Image.Type.Tiled;
            stripes.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = stripes.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, inset + 14);
            return stripes;
        }

        // 문서 버튼 (시안 .sheet-btn: 5px 선 · 7px 그림자, 보통 버튼 글자) 안에 글자
        static Image DocButton(Component parent, float height, out Text text)
        {
            var b = UiKit.Plate("Button", parent, UiKit.Panel, 5, 0, raycast: true);
            UiKit.HardShadow(b, 0, 7);
            UiKit.Size(b, prefW: 0, prefH: height, flexW: 1, minW: 0, minH: height);
            UiKit.HStack(b, 14, null, TextAnchor.MiddleCenter);
            text = UiKit.Text(b, "", TextRole.BodyStrong, UiKit.PanelInk, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }

        // 문서 버튼 안에 아이콘과 글자. iconLast 면 글자 뒤에 아이콘
        static Image IconButton(Component parent, float height, bool iconLast, out Text text, out Image icon)
        {
            var b = DocButton(parent, height, out text);
            icon = Icon(b, SoundOnDots, UiKit.PanelInk);
            if (!iconLast) icon.transform.SetAsFirstSibling();
            return b;
        }

        public void ShowTitle(bool on)
        {
            if (titleRoot.gameObject.activeSelf != on) titleRoot.gameObject.SetActive(on);
            // 타이틀 뒤 사무실의 문패 글자 (11/12 T-055): 방 글자 층을 켠다 — 타이틀 층 아래라 메뉴 뒤에 깔린다.
            // 타이틀을 떠나는 화면 이동(Travel)은 SetRoomMode 로 이 층을 다시 정한다
            if (on) Slot(Layer.Room).gameObject.SetActive(true);
        }

        // 소리 켜짐/꺼짐 (타이틀 · 일시정지 같은 상태)
        public void SetSound(bool on)
        {
            var t = on ? "소리 켜짐" : "소리 꺼짐";
            var s = on ? soundOn : soundOff;
            titleSound.text = t;
            titleSoundIcon.sprite = s;
            if (pauseSound == null) return;
            pauseSound.text = t;
            pauseSoundIcon.sprite = s;
        }
    }
}
