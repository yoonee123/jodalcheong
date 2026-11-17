using System;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 타이틀 S01 (Screens S01, T-028 → T-057). 모양은 디자이너 11/14 확정 그림(title1 처음 켰을 때 · title2 한 번이라도 플레이한 뒤)과
    // 11/17 사용자 배치 그림(Prototypes/screens/ref/title_layout_20261117.png): 뒤에 사무실(RoomGame 이 켜 둔다)을 어둡게 깔고,
    // 가운데에 흰 제목판(992×304 · 테두리 5 · 그림자 없음 — 왼쪽 위에 조달청 로고, 가운데 게임 제목 "검수왕 김조달" Hero — T-011),
    // 그 아래 시작(노란 줄무늬 568×122 · 그림자 5 · [Enter]), 그 아래 줄에 연수 건너뛰기 · 끝내기(어두운 판 · 그림자 4),
    // 오른쪽 위 소리(210×80), 아래에 가상 표기와 출처 줄. 소리는 일시정지 P05 의 소리 버튼과 같은 상태다 (켜기/끄기, 저장 없음).
    // - 연수 건너뛰기는 2회차부터: 한 번이라도 1일차에 들어간 적이 있으면 보인다 — 게임을 껐다 켜도 기억 (PlayedBefore, 11/17 사용자)
    // - 끝내기는 Windows 판만 (웹은 브라우저에서 끌 수 없어 숨김). 왼쪽 위 끝내기는 두지 않는다 (11/17 사용자 "끝내기 자리는 시작 아래에")
    // - 건너뛰기 줄이 없는 처음(웹)은 title1 자리 — 제목판 · 시작이 41 아래. 끝내기만 있는 처음(Windows)도 title1 자리에 끝내기 한 칸
    public sealed partial class RoomUI
    {
        // 디자이너 그림 좌표 (1080p px, 위에서). 처음(title1) = 2회차(title2) + 41
        const float TitleBoardTop = 259, TitleFirstShift = 41, TitleBoardW = 992, TitleBoardH = 304;
        const float TitleStartGap = 55, TitleStartW = 568, TitleStartH = 122, TitleRowGap = 31, TitleRowW = 562, TitleRowH = 122, TitleRowSpace = 24, TitleQuitW = 200;     // 건너뛰기 칸(338)에 흐린 제목체 글자 + ▶▶ 가 들어가게 끝내기를 200 으로
        const float TitleNoteTop = 984, TitleSoundW = 210, TitleSoundH = 80, TitleSoundTop = 64, TitleSoundRight = 80;

        // 연수 건너뛰기를 보이는가: 한 번이라도 1일차에 들어갔다 (PlayerPrefs 키 하나 — 웹은 브라우저 저장소에 남는다). RoomGame.BeginDay 가 켠다
        const string PlayedKey = "jodal.played-day1";
        public static bool PlayedBefore
        {
            get => PlayerPrefs.GetInt(PlayedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PlayedKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        [SerializeField] Texture2D logoArt;     // 조달청 로고 (Assets/Art/UI/ui_logo_pps.png — 디자이너 title1 에서 잘라 낸 것, 1080p 1:1. 씬 메뉴가 연결)

        static readonly string[] SoundOnDots = { "....#......", "...##...#..", "####.#...#.", "####.#.#.#.", "####.#.#.#.", "####.#...#.", "...##...#..", "....#......" };
        static readonly string[] SoundOffDots = { "....#......", "...##......", "####.#.#.#.", "####.#..#..", "####.#..#..", "####.#.#.#.", "...##......", "....#......" };

        public event Action TitleStarted, TitleSkipped, SoundToggled;
        public event Action QuitPressed;     // 끝내기 (타이틀은 바로, 일시정지는 확인 뒤)

        // 끝내기 버튼을 두는가: 웹 빌드는 브라우저에서 끌 수 없어 숨긴다 (Screens S01·P05)
        public static bool Quittable => Application.platform != RuntimePlatform.WebGLPlayer;

        RectTransform titleRoot, titleBoard, titleStart, titleRow;
        GameObject titleSkip, titleQuit;
        LayoutElement titleQuitSize;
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

            // 뒤의 사무실을 어둡게. 방을 누르지 못하게 막는다. 디자이너 그림은 sRGB 섞기 58% — 이 프로젝트는 선형 색 공간이라 같은 진하기가 알파 약 0.80
            // (⚠ 즉석 조정 대상, T-057. 전에는 0.58 이라 그림보다 밝았다)
            var dim = UiKit.Box("Dim", titleRoot, UiKit.Hex(0x141821, 0.80f), raycast: true);
            Cover(dim.rectTransform);

            // 제목판: 흰 판 · 테두리 5 · 그림자 없음 (디자이너 title1·2). 왼쪽 위에 조달청 로고(운영사무국 명칭 사용 허용 11/17), 가운데 게임 제목
            var board = UiKit.Plate("Title Board", titleRoot, Color.white, 5, 0);
            titleBoard = UiKit.Anchor(board.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(TitleBoardW, TitleBoardH));
            if (logoArt != null)
            {
                // 로고: 판 가운데, 위에서 29 (11/17 사용자 "조달청 로고는 가운데 정렬 해줘", T-067). 디자이너 그림은 판 왼쪽 위에서 (222, 29) · 96×35 —
                // 그림이 1080p 1:1 이라 그대로 붙인다
                var logo = UiKit.Box("Logo PPS", board, Color.white);
                logo.sprite = Sprite.Create(logoArt, new Rect(0, 0, logoArt.width, logoArt.height), new Vector2(0, 1), 1);
                UiKit.Anchor(logo.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -29), new Vector2(logoArt.width, logoArt.height));
            }
            // 게임 제목 "검수왕 김조달" (11/17 사용자 결정, T-011). Hero — 글자 가운데가 판 가운데보다 9 아래 (디자이너 그림)
            var title = UiKit.Text(board, "검수왕 김조달", TextRole.Hero, UiKit.Hex(0x000000), TextAnchor.MiddleCenter, "Game Title");
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -9), new Vector2(TitleBoardW, UiKit.LineHeight(TextRole.Hero)));
            BuildTitleMascots(board);

            // 시작: 노란 줄무늬 568×122 (테두리 5 · 아래 그림자 5 — 디자이너 "큰 버튼 5") + [Enter] 키 모양 (터치 기기에서는 숨긴다)
            var start = UiKit.Plate("Start", titleRoot, UiKit.Accent, 5, 0, raycast: true);
            UiKit.HardShadow(start, 0, 5);
            titleStart = UiKit.Anchor(start.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(TitleStartW, TitleStartH));
            UiKit.HStack(start, 20, new RectOffset(0, 0, 0, 6), TextAnchor.MiddleCenter);     // 줄무늬 위로 3 올린 가운데 (디자이너 그림)
            Stripes(start, 5);
            UiKit.Text(start, "시작", TextRole.Heading, UiKit.AccentInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            titleKey = KeyCap(start, TextRole.Code, 64, 14, 0, out var enter);
            enter.text = "Enter";
            titleKey.gameObject.SetActive(showKeys);
            Clickable(start, () => TitleStarted?.Invoke());

            // 그 아래 줄: 연수 건너뛰기 · 끝내기 (어두운 판 · 테두리 5 · 아래 그림자 4, 흰 제목체 글자 — 디자이너 title2 · 사용자 배치 그림, 글자색은 11/17 사용자 확정값)
            var row = UiKit.Node("Row", titleRoot);
            titleRow = UiKit.Anchor(row, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(TitleRowW, TitleRowH));
            UiKit.HStack(row, TitleRowSpace, null, TextAnchor.MiddleCenter).childForceExpandHeight = true;

            // 연수 건너뛰기 + ▶▶ (1일차 아침 브리핑으로). 2회차부터 (LayoutTitle)
            // 글자 · ▶▶ 흰색 (11/17 사용자 3층 "연수 건너뛰기도 흰 글자로" — 사용자 확정값. 디자이너 title2 는 흐린 회색 #606068)
            var skip = TitleButton(row, "연수 건너뛰기", UiKit.PanelInk, out var skipBox);
            Icon(skipBox, SkipDots, UiKit.PanelInk, 36, 28);
            Clickable(skip, () => TitleSkipped?.Invoke());
            titleSkip = skip.gameObject;

            // 끝내기 (Windows 판만). 확인 없이 끈다 — 타이틀에는 잃을 진행이 없다
            // 끝내기 글자는 흰색 (11/17 사용자 "끝내기 글자 흰색으로 다시 해" — 사용자 확정값)
            var quit = TitleButton(row, "끝내기", UiKit.PanelInk, out _);
            titleQuitSize = UiKit.Size(quit, prefW: TitleQuitW, minW: TitleQuitW, minH: TitleRowH);
            Clickable(quit, () => QuitPressed?.Invoke());
            titleQuit = quit.gameObject;

            // 설정: 오른쪽 위 210×80 · 그림자 4 (디자이너 title1·2 의 "소리" 자리). 누르면 설정 창 — 소리 켜기/끄기 · 배경음 · 효과음 막대
            // (11/17 사용자 3층 "타이틀 화면에서 소리 버튼을 설정 버튼으로" — 브레인 덧붙임 6, T-065)
            var sound = IconButton(titleRoot, TitleSoundH, true, out titleSound, out titleSoundIcon);
            UiKit.Anchor(sound.rectTransform, Vector2.one, Vector2.one, new Vector2(-TitleSoundRight, -TitleSoundTop), new Vector2(TitleSoundW, TitleSoundH));
            ((Shadow)sound.GetComponent<Shadow>()).effectDistance = new Vector2(0, -4);
            titleSound.text = "설정";
            titleSoundIcon.gameObject.SetActive(false);
            Clickable(sound, () => ShowSettings(true));

            // 아래 표기: 가상 표기 (디자이너 그림 — 판 없이 흰 글자) + 글꼴 · 나르미 출처 줄 (티몬 몬소리체 라이선스가 출처 표기를 요구한다 — 디자이너 그림에 없어 작게 남긴다)
            var notes = UiKit.Node("Notes", titleRoot);
            UiKit.Anchor(notes, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -TitleNoteTop), new Vector2(1800, 0));
            UiKit.VStack(notes, 6, null, TextAnchor.UpperCenter);
            UiKit.FitHeight(notes);
            UiKit.Text(notes, "기관명 · 업체명 · 수치는 가상입니다.", TextRole.Caption, Color.white, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Text(notes, "제목 글꼴 티몬 몬소리체 © 2016 TICKETMONSTER · 본문 IBM Plex Sans KR · 숫자 DotGothic16 (SIL OFL 1.1) · 조달청 로고 · 나르미 © 조달청",
                TextRole.Caption, UiKit.PanelMuted, TextAnchor.UpperCenter).horizontalOverflow = HorizontalWrapMode.Overflow;

            SetSound(true);
            titleRoot.gameObject.SetActive(false);
        }

        // ---------- 제목판의 나르미 · 달이 (T-067) ----------
        // 시안 Prototypes/screens/S01_title-mascots.html (B 아래 테두리 위로 빼꼼 · 4배 · 움직임 켜기), 값은 Docs/Reviews/2026-11-17_S2_Design_TitleMascots.md 3장.
        // 판 안쪽 아래 두 모서리에서 얼굴과 손만 테두리 위로 내민다 — 나르미 왼쪽, 달이 오른쪽. 그림은 디자이너 픽셀만 (T-058 시트의 칸):
        // 나르미 손 = "기쁨" 칸의 21~24 줄(든 두 날개, 21 줄 부리 14 · 15 칸은 그 칸 그대로), 달이 손 = 발(41~43 줄, 8~11 칸)을 위아래로 뒤집어 턱 앞(30~32 줄, 5 · 17 칸)에.
        // ⚠ 1 도트 = 4px (방은 6px — 6배면 나르미 키 264 로 판에 안 들어간다. 사용자 "기존 디자인 그대로 작게" · "4배"에 따른 의도한 차이)
        [SerializeField] Texture2D dariArt;     // 달이 3칸 시트 spr_dari_emote 78×46 (보통 · 깜빡임 · 기쁨, T-058 — 씬 메뉴가 연결)

        const int MascotScale = 4;
        const int DariW = 26, DariIdle = 0, DariBlink = 1, DariJoy = 2;     // 달이 시트 칸 (보통 · 깜빡임 · 기쁨)

        // ---------- 움직임 표 (⚠ 시안 값 — 움직임을 바꿀 때는 이 두 줄만 바꾼다) ----------
        // 11/17 사용자 "숨쉬기로 하고" (브레인 덧붙임 3 · 8-1 — 시안 S01_title-mascots.html 4판 ①, 보고 Docs/Reviews/2026-11-17_S2_Design_TitleMascots.md 6-3):
        // 한 바퀴 3.2초 — 나르미 0~1.2초 · 달이 1.6~2.8초 동안 1 도트 아래로(계단식, 엇갈려 들썩). 깜빡임은 3판 그대로(나르미 3.3초마다 · 처음 1.7초,
        // 달이 3.9초마다 · 처음 2.6초, 0.15초). 3판의 "달이 8초마다 1초 기쁨"은 뺐다.
        // 줄 하나 = 주기(초) · 시작(초 — 타이틀을 연 때가 0) · 길이(초)와 그 동안의 시트 칸(Cel) 또는 자리 옮기기(Move, 도트 — 오른쪽 · 아래가 +). 칸과 자리는 따로 고른다:
        // 칸은 켜진 칸 줄 중 맨 위, 자리는 켜진 자리 줄 중 맨 위. 아무 줄도 켜지지 않으면 보통 칸 · 제자리. 테두리 높이 이하(dy ≥ 0)라 늘 손 얹은 빼꼼 칸을 쓴다
        static readonly MascotBeat[] NarumiBeats =
        {
            MascotBeat.Move(3.2f, 0f, 1.2f, 0, 1),                            // 숨쉬기: 0~1.2초 아래로 1
            MascotBeat.Cel(3.3f, 1.7f, 0.15f, Narumi2D.ArtBlink),             // 깜빡임: 1.7초부터 3.3초마다
        };
        static readonly MascotBeat[] DariBeats =
        {
            MascotBeat.Move(3.2f, 1.6f, 1.2f, 0, 1),                          // 숨쉬기: 1.6~2.8초 아래로 1 (나르미와 엇갈림)
            MascotBeat.Cel(3.9f, 2.6f, 0.15f, DariBlink),                     // 깜빡임: 2.6초부터 3.9초마다
        };

        readonly struct MascotBeat
        {
            public readonly float Period, Start, Length, Step;
            public readonly int CelIndex;          // −1 이면 칸을 바꾸지 않는 줄
            public readonly bool Moves;
            public readonly Vector2Int Shift;

            MascotBeat(float period, float start, float length, int cel, bool moves, Vector2Int shift, float step)
            {
                Period = period;
                Start = start;
                Length = length;
                CelIndex = cel;
                Moves = moves;
                Shift = shift;
                Step = step;
            }

            // 그 시간 동안 이 칸 (step > 0 이면 그 간격으로 보통 칸과 번갈아)
            public static MascotBeat Cel(float period, float start, float length, int cel, float step = 0) =>
                new MascotBeat(period, start, length, cel, false, Vector2Int.zero, step);

            // 그 시간 동안 자리 옮기기 (도트)
            public static MascotBeat Move(float period, float start, float length, int dx, int dy) =>
                new MascotBeat(period, start, length, -1, true, new Vector2Int(dx, dy), 0);

            public bool On(float t)
            {
                var u = Mathf.Repeat(t - Start, Period);
                return u < Length && (Step <= 0 || Mathf.FloorToInt(u / Step) % 2 == 0);
            }
        }

        // 한 마리: 그릴 칸(시트 칸 안 왼쪽 위 · 폭 · 높이 — 판 안쪽 가리개가 아래를 자른다), 판 기준 자리, 손을 얹은 칸 (시트 칸마다 처음 쓸 때 만든다)
        sealed class Mascot
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 At;
            public MascotBeat[] Beats;
            public int Rest;
            public Func<int, Sprite> Make;
            readonly Dictionary<int, Sprite> cels = new Dictionary<int, Sprite>();

            public Sprite Cel(int frame)
            {
                if (!cels.TryGetValue(frame, out var s)) cels[frame] = s = Make(frame);
                return s;
            }
        }

        Mascot narumiPeek, dariPeek;
        float titleClock;

        // 판 안쪽(테두리 5 안)을 가리개로 — 테두리 뒤에 선 몸은 보이지 않는다 (위아래로 움직여도 같은 판 안에서 잘린다)
        void BuildTitleMascots(Image board)
        {
            var mask = UiKit.Stretch(UiKit.Node("Mascots", board));
            mask.offsetMin = new Vector2(5, 5);
            mask.offsetMax = new Vector2(-5, -5);
            mask.gameObject.AddComponent<RectMask2D>();

            var n = Narumi2D.Art;       // BuildDialog 가 먼저 넣는다 (6칸 시트)
            if (n != null && n.Frames >= Narumi2D.ArtCels)
                narumiPeek = NewMascot("Narumi Peek", mask, new Vector2(29, 199), NarumiBeats, Narumi2D.ArtIdle,
                    f => NarumiPeek(n, f), new RectInt(0, 0, n.FrameW, 44));
            var d = dariArt != null && dariArt.width % DariW == 0 ? DotSheet.Of(dariArt, dariArt.width / DariW) : null;
            if (d != null && d.Frames >= 3)
                dariPeek = NewMascot("Dari Peek", mask, new Vector2(871, 243), DariBeats, DariIdle,
                    f => DariPeek(d, f), new RectInt(3, 19, 23, 25));
        }

        // at: 판 왼쪽 위에서 그림 왼쪽 위 (1080p px) — 판 안쪽 옆에서 24, 보이는 줄(나르미 25 · 달이 14)의 아래 끝 = 판 안쪽 아래 끝
        static Mascot NewMascot(string name, RectTransform mask, Vector2 at, MascotBeat[] beats, int rest, Func<int, Color32[,]> pixels, RectInt cut)
        {
            var m = new Mascot { At = at, Beats = beats, Rest = rest, Make = f => Cut(pixels(f), cut, name) };
            m.Img = UiKit.Box(name, mask, Color.white);
            m.Img.sprite = m.Cel(rest);
            m.Rt = UiKit.Anchor(m.Img.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(cut.width, cut.height) * MascotScale);
            Place(m, Vector2Int.zero);
            return m;
        }

        // 가리개가 판 안쪽(테두리 5 안)이라 판 기준 자리에서 5 를 뺀다
        static void Place(Mascot m, Vector2Int shift) =>
            m.Rt.anchoredPosition = new Vector2(m.At.x - 5 + shift.x * MascotScale, -(m.At.y - 5 + shift.y * MascotScale));

        // 나르미 한 칸 + "기쁨" 칸의 든 날개 (21~24 줄, 부리 21 줄 14 · 15 칸은 그 칸 그대로)
        static Color32[,] NarumiPeek(DotSheet s, int frame)
        {
            var px = Frame(s, frame);
            for (var y = 21; y <= 24; y++)
                for (var x = 0; x < s.FrameW; x++)
                    if (!(y == 21 && (x == 14 || x == 15))) px[y, x] = s.At(Narumi2D.ArtJoy, x, y);
            return px;
        }

        // 달이 한 칸 + 앞발 (보통 칸의 발 41~43 줄 · 8~11 칸을 위아래로 뒤집어 30~32 줄의 5 · 17 칸에)
        static Color32[,] DariPeek(DotSheet s, int frame)
        {
            var px = Frame(s, frame);
            foreach (var at in new[] { 5, 17 })
                for (var yy = 0; yy < 3; yy++)
                    for (var xx = 0; xx < 4; xx++)
                    {
                        var c = s.At(DariIdle, 8 + xx, 43 - yy);
                        if (c.a > 0) px[30 + yy, at + xx] = c;
                    }
            return px;
        }

        // 시트 한 칸의 픽셀 [줄, 칸] (위 줄부터)
        static Color32[,] Frame(DotSheet s, int frame)
        {
            var px = new Color32[s.H, s.FrameW];
            for (var y = 0; y < s.H; y++)
                for (var x = 0; x < s.FrameW; x++)
                    px[y, x] = s.At(frame, x, y);
            return px;
        }

        static Sprite Cut(Color32[,] px, RectInt cut, string name)
        {
            int w = cut.width, h = cut.height;
            var flat = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    flat[(h - 1 - y) * w + x] = px[cut.y + y, cut.x + x];
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            tex.SetPixels32(flat);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0, 1), 100, 0, SpriteMeshType.FullRect);
        }

        // 움직임: 타이틀이 떠 있을 때만 흐른다 (위 움직임 표)
        void TickTitleMascots()
        {
            if (!titleRoot.gameObject.activeInHierarchy) return;
            titleClock += Time.unscaledDeltaTime;
            Animate(narumiPeek, titleClock);
            Animate(dariPeek, titleClock);
        }

        static void Animate(Mascot m, float t)
        {
            if (m == null) return;
            var cel = m.Rest;
            var shift = Vector2Int.zero;
            bool celSet = false, shiftSet = false;
            foreach (var b in m.Beats)
            {
                if (!b.On(t)) continue;
                if (b.Moves && !shiftSet) { shift = b.Shift; shiftSet = true; }
                if (b.CelIndex >= 0 && !celSet) { cel = b.CelIndex; celSet = true; }
            }
            var s = m.Cel(cel);
            if (m.Img.sprite != s) m.Img.sprite = s;
            Place(m, shift);
        }

        // 타이틀 아래 줄의 어두운 버튼 (디자이너 title2 연수 건너뛰기: Panel 바탕 · 테두리 5 · 아래 그림자 4 · 제목체 글자, 색은 ink). box: 글자 · 아이콘이 들어가는 칸
        static Image TitleButton(Component parent, string label, Color ink, out Image box)
        {
            var b = UiKit.Plate(label, parent, UiKit.Panel, 5, 0, raycast: true);
            UiKit.HardShadow(b, 0, 4);
            UiKit.Size(b, prefW: 0, flexW: 1, minH: TitleRowH);
            UiKit.HStack(b, 18, null, TextAnchor.MiddleCenter);
            UiKit.Text(b, label, TextRole.Heading, ink, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            box = b;
            return b;
        }

        // 2회차 여부 · 끝내기 유무에 따라 자리를 정한다 (타이틀을 띄울 때마다)
        void LayoutTitle()
        {
            var skip = PlayedBefore;
            var quit = Quittable;
            titleSkip.SetActive(skip);
            titleQuit.SetActive(quit);
            titleRow.gameObject.SetActive(skip || quit);
            // 건너뛰기 줄이 있으면 title2 자리, 없으면(처음) title1 자리 — 끝내기만 있는 처음(Windows)도 title1 자리에 끝내기 한 칸
            var top = TitleBoardTop + (skip ? 0 : TitleFirstShift);
            titleBoard.anchoredPosition = new Vector2(0, -top);
            var startTop = top + TitleBoardH + TitleStartGap;
            titleStart.anchoredPosition = new Vector2(0, -startTop);
            titleRow.anchoredPosition = new Vector2(0, -(startTop + TitleStartH + TitleRowGap));
            // 건너뛰기가 없으면 끝내기 한 칸을 시작 버튼과 같은 폭으로 (11/17 사용자 "연수 건너뛰기 버튼이 없을때는 끝내기 버튼의 가로 사이즈를 시작 버튼과 동일하게" — 사용자 확정값)
            var quitW = skip ? TitleQuitW : TitleStartW;
            titleQuitSize.preferredWidth = titleQuitSize.minWidth = quitW;
            titleRow.sizeDelta = new Vector2(skip ? TitleRowW : quitW, TitleRowH);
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
            UiKit.HardShadow(b, 0, 4);       // 7 → 4 (디자이너 11/14 "버튼 입체감", T-057)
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

        // ---------- 설정 창 (타이틀 — T-065) ----------
        // 소리 켜기/끄기 · 배경음 · 효과음 막대 (일시정지와 같은 칸 · 같은 저장 값) · 닫기(Esc). 처음 열 때 만든다
        Doc settings;
        Text settingsSound;
        Image settingsSoundIcon;
        Slider settingsMusic, settingsEffect;
        bool soundShown = true;

        public bool SettingsOpen => settings != null && settings.Root.activeSelf;

        public void ShowSettings(bool on)
        {
            if (on && settings == null) BuildSettings();
            if (settings == null) return;
            if (!on)
            {
                settings.Root.SetActive(false);
                Sfx.SaveVolumes();
                return;
            }
            SetSound(soundShown);
            SetVolumes(Sfx.MusicVolume, Sfx.EffectVolume);
            OpenDoc(settings, false, true);
        }

        void BuildSettings()
        {
            var d = settings = NewDoc("S01 Settings", Layer.Pause, "설정", UiKit.Ledger.W, UiKit.Ledger.PopupMaxH, true, true);
            d.Head.gameObject.SetActive(false);
            var body = Block(d.Content, spacing: 16, bottom: 4);
            Clickable(IconButton(body, 84, false, out settingsSound, out settingsSoundIcon), () => SoundToggled?.Invoke());
            var vol = UiKit.Plate("Volume", body, UiKit.Ledger.Paper, 4, 0);
            UiKit.VStack(vol, 6, new RectOffset(18, 24, 10, 10));
            settingsMusic = VolumeRow(vol, "배경음", true);
            settingsEffect = VolumeRow(vol, "효과음", false);
            FootButton(d.Foot, () => ShowSettings(false), out _).text = "닫기" + Key("Esc");
            d.Root.SetActive(false);
        }

        public void ShowTitle(bool on)
        {
            if (on) LayoutTitle();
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
            soundShown = on;
            titleSoundIcon.sprite = s;      // 타이틀 단추는 "설정" 글자만 (아이콘은 숨김 — T-065)
            if (settingsSound != null)
            {
                settingsSound.text = t;
                settingsSoundIcon.sprite = s;
            }
            if (pauseSound == null) return;
            pauseSound.text = t;
            pauseSoundIcon.sprite = s;
        }
    }
}
