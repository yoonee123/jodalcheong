using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 벽에 붙은 표지판. 글꼴이 실행 중에 정해지므로 글자는 시작할 때 만든다.
    public sealed class WallSign : MonoBehaviour
    {
        [SerializeField] string title = "압축시험실";
        [SerializeField] string subtitle = "COMPRESSION TEST BAY 02";
        [SerializeField] Vector2 size = new Vector2(3.2f, 1.0f);    // 미터
        [SerializeField] Color background = new Color(0.12f, 0.16f, 0.2f);
        [SerializeField] Color titleColor = Color.white;
        [SerializeField] Color subtitleColor = new Color(0.62f, 0.69f, 0.74f);
        [SerializeField] Color stripe = new Color(0.95f, 0.75f, 0.11f);

        const float PixelsPerMeter = 160;

        void Start()
        {
            var go = new GameObject("SignCanvas", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size * PixelsPerMeter;
            rt.localScale = Vector3.one / PixelsPerMeter;

            var bg = UiKit.Box("Background", rt, background);
            UiKit.Stretch(bg.rectTransform);
            var bar = UiKit.Box("Stripe", rt, stripe);
            UiKit.Anchor(bar.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(0.5f, 0);
            bar.rectTransform.sizeDelta = new Vector2(0, 10);

            var h = rt.sizeDelta.y;
            var t = UiKit.Label(rt, title, Mathf.RoundToInt(h * 0.42f), titleColor, TextAnchor.MiddleLeft, bold: true);
            UiKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(h * 0.18f, h * 0.36f);
            t.rectTransform.offsetMax = new Vector2(-h * 0.1f, -h * 0.04f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (string.IsNullOrEmpty(subtitle)) { t.rectTransform.offsetMin = new Vector2(h * 0.18f, h * 0.1f); return; }
            var s = UiKit.Label(rt, subtitle, Mathf.RoundToInt(h * 0.14f), subtitleColor, TextAnchor.MiddleLeft, bold: true, mono: true);
            UiKit.Stretch(s.rectTransform);
            s.rectTransform.offsetMin = new Vector2(h * 0.19f, h * 0.1f);
            s.rectTransform.offsetMax = new Vector2(-h * 0.1f, -h * 0.66f);
        }
    }
}
