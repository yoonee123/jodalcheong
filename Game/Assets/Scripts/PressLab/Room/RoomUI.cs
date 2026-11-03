using System;
using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 걷는 방들이 함께 쓰는 화면 글자와 창 (Screens 2장 공통 요소, 5장 펼침 창). 1920×1080 기준으로 짜고 Pixel Perfect Camera 가 그리는 영역(PixelCamera.ViewRect)에 맞춘다.
    // 모양은 사무실 시안(Prototypes/screens/R01_office.html)의 CSS 를 옮겼다: 오른쪽 위 일차·일시정지(2.1 — 누르면 P05),
    // 왼쪽 위 안내 문구(2.2), 직원 말풍선(2.3), 문패 글자, 방을 바꾸는 페이드, 알림, 승진 알림(2.5).
    // 상호작용 표시(2.3)는 직원 머리 위 [E] 하나다 (10/30 사용자 요청, 지시서 6-1): 시안 표시의 E 키 배지에서 글자를 뺀 모양이고, 터치 기기에서는 띄우지 않는다.
    // 펼침 창 P01·P03·P04 는 RoomUI.Sheets.cs, 압착실 창(P02 클립보드·T01 제어반·도장)은 PressRoomUI 가 Slot 에 끼워 넣는다.
    // 하루 앞뒤 독립 화면 S02~S06 은 RoomUI.Day.cs(펼침 창과 같이 쓰는 문서 상자 틀도 여기) · RoomUI.Shop.cs · RoomUI.End.cs.
    // 타이틀 S01 은 RoomUI.Title.cs, 일시정지 P05 는 RoomUI.Pause.cs, 0일차 연수 대화창(2.6)은 RoomUI.Tutorial.cs (T-028·T-045).
    // 글자는 모두 글자 역할(UiKit.Text · TextRole, Screens 7.1)로 그린다 — 자리마다 크기·글꼴·굵기를 정하지 않는다 (T-042).
    public sealed partial class RoomUI : MonoBehaviour
    {
        public const float RefW = 1920, RefH = 1080;
        public const float Px = RefH / PixelLayer.ScreenH;     // 도트 1개 = 6px (1080p)
        const float PauseSize = 120;                           // 일시정지 버튼 (20도트, Screens 7장 손가락 기준)
        const float Inset = 24;                                // 오른쪽 위 일차·일시정지, 말풍선이 화면 끝에서 떨어지는 거리

        // 겹치는 순서 (아래 → 위). 방 누르기 판이 맨 아래, 오른쪽 위 일차·일시정지와 알림이 맨 위 (펼침 창이 떠도 남는다, Screens 5장).
        // Mark·Dialog 는 0일차 연수의 가리킴 표시와 대화창(펼침 창 위), Day 는 하루 앞뒤 독립 화면(S02~S06, RoomUI.Day.cs) — 그때는 방 글자와 오른쪽 위를 숨긴다.
        // Title 은 타이틀 S01, Pause 는 일시정지 P05 (오른쪽 위 일시정지 버튼은 그 위에 남아 다시 누르면 닫힌다 — 시안)
        public enum Layer { Touch, Room, Panel, Verdict, Window, Sheet, Mark, Dialog, Day, Title, Fade, Pause, Corner, Toast }

        // 글자 역할의 글꼴 (Screens 7장). 씬 메뉴가 찾아 넣는다 — 제목은 Art/Fonts(디자이너), 본문 Regular·Bold 와 숫자는 Fonts(T-042).
        // 비어 있으면 그 자리는 OS 글꼴로 돈다 (웹 빌드에는 OS 글꼴이 없어 파일이 필요하다)
        [SerializeField] Font titleFont;
        [SerializeField] Font bodyFont, bodyBoldFont, numberFont;

        public event Action<Vector2> RoomDown, RoomDrag;    // 방을 누른 자리 (방 도트 좌표)
        public event Action RoomUp;
        public event Action PausePressed;                   // 오른쪽 위 일시정지 버튼

        CanvasScaler scaler;
        RectTransform frame;
        RectTransform[] slots;
        bool showKeys, built;
        RoomTouch touch;

        Text guide, day;
        Shadow pauseShadow;
        RectTransform pauseBars;
        RectTransform prompt, bubble, bubbleTail;
        Text bubbleText;
        float bubbleT;
        readonly Text[] plates = new Text[3];

        Image fade;
        CanvasGroup toastGroup, promoGroup;
        Text toastText, promoText;
        Coroutine toastRoutine, promoRoutine;

        public string Guide => guide.text;
        public string Bubble => bubble.gameObject.activeSelf ? bubbleText.text : null;
        public bool PromptShown => prompt.gameObject.activeSelf;
        public float FadeAlpha => fade.gameObject.activeSelf ? fade.color.a : 0;
        public string Promotion => promoGroup.gameObject.activeSelf ? promoText.text : null;
        public bool SheetOpen => RequestOpen || VerdictOpen || ResultOpen;
        public bool TouchOnly => !showKeys;     // 키보드가 없는 기기 (머리 위 [E]·키 표시를 숨기고, 0일차 입력 표시는 손가락 그림)

        // 0일차 연수 중 (RoomGame 이 정한다): 펼침 창 P01·P02·P04 를 대화창 위로 올리고, 쌓이지 않는 값을 흐리게 한다 (Screens 2.6, GameDesign 3.10)
        public bool Practice { get; set; }

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            UiKit.TitleFont = titleFont;
            UiKit.BodyFont = bodyFont;
            UiKit.BodyBoldFont = bodyBoldFont;
            UiKit.NumberFont = numberFont;
            showKeys = !Application.isMobilePlatform;

            var go = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            // 1080p 기준 틀을 정수가 아닌 배율(720p 면 0.667)로 줄이므로, 칸 위치가 픽셀 사이에 걸려 글자가 흐려진다 — 픽셀에 맞춘다
            canvas.pixelPerfect = true;
            scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            frame = UiKit.Node("Frame", go.transform);
            UiKit.Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RefW, RefH));
            var names = Enum.GetNames(typeof(Layer));
            slots = new RectTransform[names.Length];
            for (var i = 0; i < names.Length; i++) slots[i] = UiKit.Stretch(UiKit.Node(names[i], frame));

            BuildTouch();
            BuildRoomText();
            BuildPrompt();
            BuildBubble();
            BuildCorner();
            BuildFade();
            BuildToast();
            BuildPromotion();
            BuildSheets();
            BuildDayScreens();
            BuildDialog();
            BuildTitle();
            BuildPause();
            FitToView();
        }

        public RectTransform Slot(Layer layer) => slots[(int)layer];

        void Update()
        {
            FitToView();
            if (bubbleT > 0 && !PauseState.On)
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

        public static Vector2 DotPos(float x, float y) => new Vector2(x * Px, -y * Px);

        // 키보드 보조 표시 (폰에서는 숨긴다). 키 표시 역할(Code)의 크기 — 글꼴은 둘레 글자를 따른다 (UiKit.Sized)
        public string Key(string k, string color = "#8a93a0") => showKeys ? "  " + UiKit.Sized($"<color={color}>{k}</color>", TextRole.Code) : "";

        // 안내 문구에서 실험실 이름처럼 강조할 말 (시안 .guide b)
        public static string Accent(string s) => $"<color={UiKit.HexOf(UiKit.Accent)}>{s}</color>";

        // ---------- 방 누르기 ----------

        void BuildTouch()
        {
            var img = UiKit.Box("Room Touch", Slot(Layer.Touch), new Color(0, 0, 0, 0), raycast: true);
            UiKit.Stretch(img.rectTransform);
            touch = img.gameObject.AddComponent<RoomTouch>();
            touch.Down += p => RoomDown?.Invoke(ToDot(p));
            touch.Drag += p => RoomDrag?.Invoke(ToDot(p));
            touch.Up += () => RoomUp?.Invoke();
        }

        public void ReleaseTouch() => touch.Release();

        // ---------- 왼쪽 위 안내 문구, 문패 글자 ----------

        void BuildRoomText()
        {
            // 상자 없이 글자 한 줄, 둘레 4px 외곽 (시안 .guide: 48,36)
            guide = UiKit.Text(Slot(Layer.Room), "", TextRole.Heading, UiKit.PanelInk, name: "Guide");
            guide.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.HardOutline(guide, 4, UiKit.Ink);
            TopLeft(guide.rectTransform, 48, 36, 1200, 56);

            // 문패 이름 (시안 .plate, 잠기면 회색, 명패 역할). 사무실에서만 보인다
            for (var i = 0; i < plates.Length; i++)
            {
                plates[i] = UiKit.Text(Slot(Layer.Room), "", TextRole.Label, UiKit.Ink, TextAnchor.MiddleCenter, "Plate");
                plates[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.Anchor(plates[i].rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 50));
                plates[i].gameObject.SetActive(false);
            }
        }

        public void SetGuide(string text)
        {
            if (guide.text != text) guide.text = text;
        }

        // (cx, cy): 문패 가운데 (방 도트)
        public void SetPlate(int i, string text, float cx, float cy, bool locked)
        {
            var p = plates[i];
            p.text = text;
            p.color = locked ? UiKit.PanelMuted : UiKit.Ink;
            p.rectTransform.anchoredPosition = DotPos(cx, cy);
        }

        public void ShowPlates(bool on)
        {
            foreach (var p in plates) p.gameObject.SetActive(on);
        }

        // ---------- 직원 머리 위 [E]: 흰 3×5 도트 글자(괄호·E)에 1도트 검정 외곽, 도트 1 = 6px. 상자·테두리 없음 ----------
        // (10/30 사용자 요청 "흰색 도트 느낌의 [E], 테두리·상자 빼기" + 브레인 승인. 글꼴 없이 그림으로 굽는다)

        // # = 흰 도트. 괄호 2칸, E 3칸, 글자 사이 1칸
        static readonly string[] KeyDots =
        {
            "##.###.##",
            "#..#....#",
            "#..##...#",
            "#..#....#",
            "##.###.##",
        };

        void BuildPrompt()
        {
            var img = UiKit.Box("Prompt", Slot(Layer.Room), Color.white);
            img.sprite = KeySprite();
            prompt = img.rectTransform;
            UiKit.Anchor(prompt, new Vector2(0, 1), new Vector2(0.5f, 0), Vector2.zero, img.sprite.rect.size * Px);
            img.gameObject.SetActive(false);
        }

        // 흰 도트 둘레 여덟 칸에 검정 외곽을 둘러 한 장으로 굽는다 (Point 필터라 키워도 도트가 그대로다)
        static Sprite KeySprite()
        {
            int gw = KeyDots[0].Length, gh = KeyDots.Length, w = gw + 2, h = gh + 2;
            var px = new Color32[w * h];
            Color32 ink = UiKit.Ink, white = UiKit.PanelInk;
            for (var pass = 0; pass < 2; pass++)
            for (var y = 0; y < gh; y++)
            for (var x = 0; x < gw; x++)
            {
                if (KeyDots[y][x] != '#') continue;
                if (pass == 1) { px[(h - 2 - y) * w + x + 1] = white; continue; }     // 텍스처는 아래 줄이 0
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++) px[(h - 2 - y - dy) * w + x + 1 + dx] = ink;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "KeyE" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0), 100, 0, SpriteMeshType.FullRect);
        }

        // (x, bottom): 직원 가운데 x 와 [E] 아래 끝 y (방 도트, 말풍선과 같은 자리). 도트 칸에 맞춰 놓는다.
        // 키보드가 없는 기기(터치)에서는 띄우지 않는다
        public void ShowPrompt(float x, float bottom)
        {
            if (!showKeys) { HidePrompt(); return; }
            prompt.anchoredPosition = DotPos(Mathf.Round(x), bottom);
            prompt.gameObject.SetActive(true);
        }

        public void HidePrompt() => prompt.gameObject.SetActive(false);

        // ---------- 직원 말풍선 (시안 .bubble) ----------

        void BuildBubble()
        {
            var img = UiKit.Plate("Bubble", Slot(Layer.Room), UiKit.Paper, 4, 6);
            bubble = img.rectTransform;
            UiKit.Anchor(bubble, new Vector2(0, 1), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(26, 26, 16, 16));
            UiKit.FitBoth(img);
            bubbleText = UiKit.Text(img, "", TextRole.Body, UiKit.PaperInk);

            // 꼬리: 몸통 아래 테두리 안쪽에서 시작하는 세모 둘 (바깥 검정 40×22, 안 종이 26×14). 안 세모가 아래 테두리를 덮어 몸통과 이어진다
            var tail = UiKit.Box("Tail", img, UiKit.Edge);
            tail.sprite = UiKit.Tail;
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bubbleTail = tail.rectTransform;
            UiKit.Anchor(bubbleTail, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 4), new Vector2(40, 22));
            var fill = UiKit.Box("Fill", tail, UiKit.Paper);
            fill.sprite = UiKit.Tail;
            UiKit.Anchor(fill.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(26, 14));
            img.gameObject.SetActive(false);
        }

        // 말풍선이 떠 있는 시간: 1.2초 (10/30 사용자 확정값 — 2.4초 → 1.7초 → 1.2초)
        public void Say(string text, float seconds = 1.2f)
        {
            bubbleText.text = text;
            bubble.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(bubble);
            bubbleT = seconds;
        }

        public void HideBubble()
        {
            bubbleT = 0;
            bubble.gameObject.SetActive(false);
        }

        // (x, bottom): 직원 가운데 x 와 말풍선 몸통 아래 끝 y (방 도트). 화면 끝 24px 안으로 당기고, 꼬리는 직원을 가리킨다
        public void PlaceBubble(float x, float bottom)
        {
            var w = bubble.rect.width;
            var cx = x * Px;
            var left = Mathf.Clamp(cx, w / 2 + Inset, RefW - w / 2 - Inset);
            bubble.anchoredPosition = new Vector2(left, -bottom * Px);
            bubbleTail.anchoredPosition = new Vector2(Mathf.Clamp(cx - left, -w / 2 + 36, w / 2 - 36), 4);
        }

        // ---------- 오른쪽 위 일차·일시정지 (시안 .hud) ----------

        void BuildCorner()
        {
            var hud = UiKit.Node("Day And Pause", Slot(Layer.Corner));
            UiKit.Anchor(hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Inset, -Inset), Vector2.zero);
            UiKit.HStack(hud, 16, null, TextAnchor.UpperRight);
            UiKit.FitBoth(hud);

            var chip = UiKit.Plate("Day", hud, UiKit.Panel, 4, 6);
            UiKit.HStack(chip, 0, new RectOffset(30, 30, 0, 0), TextAnchor.MiddleCenter);
            UiKit.Size(chip, prefH: PauseSize, minH: PauseSize);
            day = UiKit.Text(chip, "1일차", TextRole.Heading, UiKit.PanelInk, TextAnchor.MiddleCenter);

            // 일시정지: 누르면 P05 (RoomGame). 열려 있는 동안은 눌린 모양(그림자 없이 6px 들어감 — 시안 .pause.is-on)이고 다시 누르면 닫힌다
            var pause = UiKit.Plate("Pause", hud, UiKit.Panel, 4, 6, raycast: true);
            UiKit.Size(pause, prefW: PauseSize, prefH: PauseSize, minW: PauseSize, minH: PauseSize);
            pauseShadow = pause.GetComponent<Shadow>();
            pauseBars = UiKit.Stretch(UiKit.Node("Bars", pause));
            foreach (var x in new[] { -14f, 14f })
            {
                var bar = UiKit.Box("Bar", pauseBars, UiKit.PanelInk);
                UiKit.Anchor(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(14, 44));
            }
            Clickable(pause, () => PausePressed?.Invoke());
        }

        public void SetDay(int n)
        {
            var t = $"{n}일차";
            if (day.text != t) day.text = t;
        }

        public void SetPausePressed(bool on)
        {
            pauseShadow.enabled = !on;
            pauseBars.anchoredPosition = on ? new Vector2(6, -6) : Vector2.zero;
        }

        // 판 하나를 누르는 버튼으로 (UiKit.Button 과 같은 색 반응, 화살표 이동 없음)
        static Button Clickable(Image img, Action onClick)
        {
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() => onClick());
            return b;
        }

        // ---------- 방을 바꾸는 페이드 (Screens 4장: 짧게 어두워졌다 밝아진다) ----------

        void BuildFade()
        {
            fade = UiKit.Box("Fade", Slot(Layer.Fade), UiKit.Hex(0x141821, 0), raycast: true);
            Cover(fade.rectTransform);
            fade.gameObject.SetActive(false);
        }

        // 계단식으로 alpha 까지 (Steps 4, ArtDirection 3장 계단식 움직임). 떠 있는 동안 누르기를 막는다
        public IEnumerator FadeTo(float alpha, float seconds)
        {
            fade.gameObject.SetActive(true);
            var a0 = fade.color.a;
            yield return UiKit.Tween(seconds, t => fade.color = UiKit.Hex(0x141821, Mathf.Lerp(a0, alpha, UiKit.Steps(t, 4))));
            if (alpha <= 0) fade.gameObject.SetActive(false);
        }

        // 틀 밖(화면 끝)까지 덮는다 (시안 .dim inset −6000)
        static void Cover(RectTransform rt)
        {
            UiKit.Stretch(rt);
            rt.offsetMin = new Vector2(-4000, -4000);
            rt.offsetMax = new Vector2(4000, 4000);
        }

        // ---------- 알림 ----------

        void BuildToast()
        {
            var img = UiKit.Plate("Toast", Slot(Layer.Toast), UiKit.Accent, UiKit.Border, 8);
            var rt = img.rectTransform;
            UiKit.Anchor(rt, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(40, 40, 17, 17));
            UiKit.FitBoth(img);
            toastText = UiKit.Text(img, "", TextRole.Heading, UiKit.AccentInk);      // 시안 .toast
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
            yield return UiKit.Tween(2.6f, t =>
            {
                var a = t < 0.1f ? t / 0.1f : t < 0.82f ? 1 : 1 - (t - 0.82f) / 0.18f;
                toastGroup.alpha = UiKit.Steps(a, 4);
                var y = t < 0.1f ? Mathf.Lerp(14, 0, t / 0.1f) : t < 0.82f ? 0 : Mathf.Lerp(0, 8, (t - 0.82f) / 0.18f);
                rt.anchoredPosition = new Vector2(0, -120 + Mathf.Round(y / 4) * 4);
            });
            toastGroup.gameObject.SetActive(false);
        }

        // ---------- 승진 알림 (Screens 2.5): 아티팩트 토스트 모양에 제목 글꼴. 위에서 떨어져 내려와 잠깐 머물고 사라진다. 누르기를 막지 않는다 ----------

        const float PromoY = -40;       // 알림 위 끝 (화면 위에서, 1080p 기준, 시안 토스트 top 40) — 펼침 창 제목 패 위에 겹친다

        void BuildPromotion()
        {
            var img = UiKit.Plate("Promotion", Slot(Layer.Toast), UiKit.Accent, 4, 6);
            UiKit.Anchor(img.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, PromoY), Vector2.zero);
            UiKit.HStack(img, 0, new RectOffset(40, 40, 15, 15), TextAnchor.MiddleCenter);
            UiKit.FitBoth(img);
            promoText = UiKit.Text(img, "", TextRole.Heading, UiKit.AccentInk, TextAnchor.MiddleCenter);
            promoGroup = img.gameObject.AddComponent<CanvasGroup>();
            promoGroup.blocksRaycasts = false;
            img.gameObject.SetActive(false);
        }

        // 직급 이름 (예: "사무관") → "사무관으로 승진". 직급 이름은 모두 받침으로 끝난다 (Rules.Ranks)
        public void Promote(string rank)
        {
            promoText.text = $"{rank}으로 승진";
            promoGroup.gameObject.SetActive(true);
            Restart(ref promoRoutine, PromoRoutine());
        }

        // 위 80px 에서 0.24초 4계단으로 내려와 2.2초 머물고 0.3초 3계단으로 사라진다 (초기값)
        IEnumerator PromoRoutine()
        {
            var rt = (RectTransform)promoGroup.transform;
            yield return UiKit.Tween(0.24f, t =>
            {
                var s = UiKit.Steps(t, 4);
                rt.anchoredPosition = new Vector2(0, PromoY + 80 * (1 - s));
                promoGroup.alpha = Mathf.Lerp(0.3f, 1, s);
            });
            yield return UiKit.Wait(2.2f);
            yield return UiKit.Tween(0.3f, t => promoGroup.alpha = 1 - UiKit.Steps(t, 3));
            promoGroup.gameObject.SetActive(false);
        }

        // ---------- 공통 ----------

        static void TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            UiKit.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(routine);
        }
    }
}
