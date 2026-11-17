using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 장부 파일(안 8)의 스크롤 표시 A′ — 창 밖 얇은 막대 (T-060 2차, 11/17 사용자 "A′ 로 할게").
    // 시안 Prototypes/screens/scroll-drafts-2.html ?draft=A, 값은 Docs/Reviews/2026-11-17_S2_Design_ScrollDrafts2.md 5장:
    // 파일 오른쪽 끝 바깥 18 · 폭 14(테 3 + 안 8 + 테 3) · 넘겨 읽는 칸 높이. 막대 #3a3f4a + 테 3 먹, 손잡이 파일 노랑(왼쪽 안 3 빛 · 오른쪽 안 3 그늘),
    // 잡으면 빛 색. 손잡이 크기 = 보이는 비율(최소 56), 넘겨 읽을 것이 있을 때만(2px 이상) 보인다.
    // 조작: 내용 끌기(주 — ScrollRect) · 손잡이 끌기 · 막대 누르면 손잡이 쪽으로 한 화면(칸 높이의 85%) · 휠(ScrollRect). 눌리는 폭은 둘레 48.
    // Unity Scrollbar 는 손잡이 최소 크기 · 한 화면 넘김 비율을 정할 수 없어 따로 둔다
    public sealed class LedgerScroll : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public const float Gap = 18, Width = 14, Hit = 48, Edge = 3, MinHandle = 56, Page = 0.85f, HandleSlop = 4;
        public static readonly Color Track = UiKit.Hex(0x3a3f4a);

        ScrollRect scroll;
        RectTransform track, handle;
        Image handleFill;
        CanvasGroup group;
        bool dragging;
        float grab;     // 잡은 자리 — 손잡이 위 끝에서 아래로 (px)

        // area: 넘겨 읽는 칸(ScrollRect 가 붙은 자리). fromFile: area 오른쪽 끝에서 파일 오른쪽 끝까지 (px)
        public static LedgerScroll Create(ScrollRect scroll, RectTransform area, float fromFile)
        {
            // 눌리는 판 (투명, 폭 48 — 막대 가운데에 맞춘다). 레이아웃 밖
            var hit = UiKit.Box("Scroll A'", area, new Color(0, 0, 0, 0), raycast: true).rectTransform;
            hit.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            hit.anchorMin = new Vector2(1, 0);
            hit.anchorMax = Vector2.one;
            hit.pivot = new Vector2(0.5f, 0.5f);
            hit.anchoredPosition = new Vector2(fromFile + Gap + Width / 2, 0);
            hit.sizeDelta = new Vector2(Hit, 0);
            var s = hit.gameObject.AddComponent<LedgerScroll>();
            s.scroll = scroll;
            s.group = hit.gameObject.AddComponent<CanvasGroup>();

            // 막대: 먹 테 3 + 안 #3a3f4a
            var bar = UiKit.Plate("Track", hit, Track, Edge, 0);
            s.track = bar.rectTransform;
            s.track.anchorMin = new Vector2(0.5f, 0);
            s.track.anchorMax = new Vector2(0.5f, 1);
            s.track.pivot = new Vector2(0.5f, 0.5f);
            s.track.anchoredPosition = Vector2.zero;
            s.track.sizeDelta = new Vector2(Width, 0);

            // 손잡이: 막대 안(테 3 안쪽) 폭 8, 파일 노랑 + 왼쪽 안 3 빛 · 오른쪽 안 3 그늘
            var h = UiKit.Box("Handle", s.track, UiKit.Ledger.File);
            s.handleFill = h;
            s.handle = h.rectTransform;
            s.handle.anchorMin = new Vector2(0, 1);
            s.handle.anchorMax = Vector2.one;
            s.handle.pivot = new Vector2(0.5f, 1);
            s.handle.offsetMin = new Vector2(Edge, 0);
            s.handle.offsetMax = new Vector2(-Edge, 0);
            foreach (var right in new[] { false, true })
            {
                var strip = UiKit.Box(right ? "Shade" : "Light", h, right ? UiKit.Ledger.FileShade : UiKit.Ledger.FileHi).rectTransform;
                strip.anchorMin = new Vector2(right ? 1 : 0, 0);
                strip.anchorMax = new Vector2(right ? 1 : 0, 1);
                strip.pivot = new Vector2(right ? 1 : 0, 0.5f);
                strip.anchoredPosition = Vector2.zero;
                strip.sizeDelta = new Vector2(Edge, 0);
            }
            return s;
        }

        float Inner => track.rect.height - Edge * 2;
        float View => scroll.viewport.rect.height;
        float Content => scroll.content.rect.height;
        float Range => Content - View;
        float HandleSize => Mathf.Min(Inner, Mathf.Max(MinHandle, Inner * View / Mathf.Max(1, Content)));

        void LateUpdate()
        {
            var show = Range >= 2;
            group.alpha = show ? 1 : 0;
            group.blocksRaycasts = show;
            if (!show)
            {
                dragging = false;
                return;
            }
            var size = HandleSize;
            var top = (Inner - size) * (1 - Mathf.Clamp01(scroll.verticalNormalizedPosition));
            handle.anchoredPosition = new Vector2(0, -(Edge + Mathf.Round(top)));
            handle.sizeDelta = new Vector2(handle.sizeDelta.x, Mathf.Round(size));
            handleFill.color = dragging ? UiKit.Ledger.FileHi : UiKit.Ledger.File;
        }

        // 막대 위 끝(테 안쪽)에서 아래로 잰 자리 (px)
        float Down(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out var p);
            return track.rect.yMax - Edge - p.y;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (Range < 2) return;
            scroll.StopMovement();
            var y = Down(e);
            var size = HandleSize;
            var top = (Inner - size) * (1 - scroll.verticalNormalizedPosition);
            if (y >= top - HandleSlop && y <= top + size + HandleSlop)
            {
                dragging = true;
                grab = Mathf.Clamp(y - top, 0, size);
                return;
            }
            // 막대를 누르면 손잡이 쪽으로 한 화면 (칸 높이의 85%)
            var step = View * Page / Range * (y < top ? 1 : -1);
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + step);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;
            var free = Inner - HandleSize;
            if (free <= 0) return;
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((Down(e) - grab) / free);
        }

        public void OnPointerUp(PointerEventData e) => dragging = false;
    }
}
