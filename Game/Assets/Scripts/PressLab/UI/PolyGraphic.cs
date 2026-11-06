using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 볼록 다각형 하나를 칠하는 UI 그림 (업체 선정서 종이 넘기기 — T-051, 11/06 사용자 "2안 · 30fps").
    // 점은 RectTransform 왼쪽 위(피벗 0,1)에서 오른쪽 · 아래로 잰 1080p px. Mask 와 함께 쓰면 그 다각형 밖의 아이를 가린다(스텐실은 이 메쉬 모양을 따른다).
    // 점이 셋 미만이면 아무것도 그리지 않는다
    public sealed class PolyGraphic : MaskableGraphic
    {
        readonly List<Vector2> points = new List<Vector2>();

        public static PolyGraphic Create(string name, Component parent, Color color)
        {
            var rt = UiKit.Node(name, parent);
            if (!rt.TryGetComponent<CanvasRenderer>(out _)) rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<PolyGraphic>();
            g.color = color;
            g.raycastTarget = false;
            return g;
        }

        // 사각형 하나 (0,0 ~ w,h)
        public void SetRect(float w, float h)
        {
            points.Clear();
            points.Add(new Vector2(0, 0));
            points.Add(new Vector2(w, 0));
            points.Add(new Vector2(w, h));
            points.Add(new Vector2(0, h));
            SetVerticesDirty();
        }

        public void SetPoints(List<Vector2> p)
        {
            points.Clear();
            points.AddRange(p);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points.Count < 3) return;
            Color32 c = color;
            foreach (var p in points) vh.AddVert(new Vector3(p.x, -p.y), c, Vector2.zero);
            for (var i = 1; i + 1 < points.Count; i++) vh.AddTriangle(0, i, i + 1);     // 볼록 다각형이라 부채꼴로 나눈다
        }
    }
}
