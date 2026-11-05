using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 가리킴 표시의 덮개 (0일차 연수 — 11/05 사용자 3층 B "스포트라이트", Screens 2.6): 화면을 어둡게 덮되 짚는 칸 자리(구멍, 여럿)만 비운다.
    // 구멍 가장자리 x · y 로 화면을 격자로 나눠 구멍 밖 칸만 채운다(구멍이 겹쳐도 된다). 누르기는 막지 않는다 (막을 것은 0일차 줄이 막는다).
    // 가리킴 층(펼침 창 위 · 대화창 아래)에 깔리므로 대화창 · 나르미 · 입력 표시 · 건너뛰기와 오른쪽 위 일차 · 일시정지는 어두워지지 않는다
    public sealed class SpotlightDim : MaskableGraphic
    {
        readonly List<Rect> holes = new List<Rect>();
        readonly List<Rect> next = new List<Rect>();
        readonly List<float> xs = new List<float>(), ys = new List<float>();
        static readonly Vector3[] corners = new Vector3[4];

        public static SpotlightDim Create(Component parent, Color color)
        {
            var rt = UiKit.Stretch(UiKit.Node("Spotlight", parent));
            if (!rt.TryGetComponent<CanvasRenderer>(out _)) rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<SpotlightDim>();
            g.color = color;
            g.raycastTarget = false;
            g.gameObject.SetActive(false);
            return g;
        }

        // 보이는 가리킴 상자들을 구멍으로. 하나도 없으면 덮개를 숨긴다. 자리가 바뀌었을 때만 다시 그린다
        public void SetHoles(IReadOnlyList<RectTransform> marks)
        {
            next.Clear();
            foreach (var m in marks)
            {
                if (m == null || !m.gameObject.activeInHierarchy) continue;
                m.GetWorldCorners(corners);
                Vector2 a = rectTransform.InverseTransformPoint(corners[0]), b = rectTransform.InverseTransformPoint(corners[2]);
                next.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)));
            }
            var on = next.Count > 0;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on || Same()) return;
            holes.Clear();
            holes.AddRange(next);
            SetVerticesDirty();
        }

        bool Same()
        {
            if (holes.Count != next.Count) return false;
            for (var i = 0; i < holes.Count; i++) if (holes[i] != next[i]) return false;
            return true;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            xs.Clear(); ys.Clear();
            xs.Add(r.xMin); xs.Add(r.xMax); ys.Add(r.yMin); ys.Add(r.yMax);
            foreach (var h in holes)
            {
                xs.Add(Mathf.Clamp(h.xMin, r.xMin, r.xMax)); xs.Add(Mathf.Clamp(h.xMax, r.xMin, r.xMax));
                ys.Add(Mathf.Clamp(h.yMin, r.yMin, r.yMax)); ys.Add(Mathf.Clamp(h.yMax, r.yMin, r.yMax));
            }
            xs.Sort(); ys.Sort();
            Color32 c = color;
            for (var i = 0; i + 1 < xs.Count; i++)
            for (var j = 0; j + 1 < ys.Count; j++)
            {
                float x0 = xs[i], x1 = xs[i + 1], y0 = ys[j], y1 = ys[j + 1];
                if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) continue;
                var mid = new Vector2((x0 + x1) / 2, (y0 + y1) / 2);
                var inHole = false;
                foreach (var h in holes) if (h.Contains(mid)) { inHole = true; break; }
                if (inHole) continue;
                var k = vh.currentVertCount;
                vh.AddVert(new Vector3(x0, y0), c, Vector2.zero);
                vh.AddVert(new Vector3(x0, y1), c, Vector2.zero);
                vh.AddVert(new Vector3(x1, y1), c, Vector2.zero);
                vh.AddVert(new Vector3(x1, y0), c, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k + 2, k + 3, k);
            }
        }
    }
}
