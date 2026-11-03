using UnityEngine;

namespace Jodal.PressLab
{
    // 코드로 그리는 임시 도트 한 장. 시제품(Prototypes/press-test-lab-2d.html)의 canvas 그리기를 그대로 옮기려고
    // 좌표는 시제품처럼 320×180 화면의 왼쪽 위가 원점이고 아래로 +y 다. 그리는 함수도 화면 전체 좌표를 받는다.
    // 디자이너 스프라이트가 들어오면 층 단위로 스프라이트로 바꾼다.
    public sealed class PixelLayer : MonoBehaviour
    {
        public const int ScreenW = 320, ScreenH = 180;
        public static readonly Color32 Ink = Hex(0x11141a);

        int x0, y0, w, h;
        Color32[] px;
        Texture2D tex;
        Sprite sprite;
        bool dirty;

        public SpriteRenderer Renderer { get; private set; }
        public Sprite Sprite => sprite;         // UI 에 그대로 쓰는 그림 (상점 장비 아이콘)
        public Texture2D Texture => tex;

        public static PixelLayer Create(string name, Transform parent, int x, int y, int w, int h, int order, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, ScreenH - y, 0);
            var layer = go.AddComponent<PixelLayer>();
            layer.x0 = x; layer.y0 = y; layer.w = w; layer.h = h;
            layer.px = new Color32[w * h];
            layer.tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name,
            };
            layer.sprite = Sprite.Create(layer.tex, new Rect(0, 0, w, h), new Vector2(0, 1), 1, 0, SpriteMeshType.FullRect);
            layer.Renderer = go.AddComponent<SpriteRenderer>();
            layer.Renderer.sprite = layer.sprite;
            layer.Renderer.sharedMaterial = mat;
            layer.Renderer.sortingOrder = order;
            layer.dirty = true;
            layer.Apply();
            return layer;
        }

        void OnDestroy()
        {
            Destroy(sprite);
            Destroy(tex);
        }

        public void Clear()
        {
            System.Array.Clear(px, 0, px.Length);
            dirty = true;
        }

        public void Apply()
        {
            if (!dirty) return;
            tex.SetPixels32(px);
            tex.Apply(false);
            dirty = false;
        }

        // 시제품의 Math.round 와 같게 .5 는 올린다
        static int Round(float v) => Mathf.FloorToInt(v + 0.5f);

        public void R(float x, float y, float rw, float rh, Color32 c)
        {
            int iw = Round(rw), ih = Round(rh);
            if (iw <= 0 || ih <= 0) return;
            int ix = Round(x) - x0, iy = Round(y) - y0;
            int xa = Mathf.Max(0, ix), xb = Mathf.Min(w, ix + iw);
            int ya = Mathf.Max(0, iy), yb = Mathf.Min(h, iy + ih);
            if (xa >= xb || ya >= yb) return;
            for (var yy = ya; yy < yb; yy++)
            {
                var row = (h - 1 - yy) * w;
                if (c.a == 255) for (var xx = xa; xx < xb; xx++) px[row + xx] = c;
                else for (var xx = xa; xx < xb; xx++) px[row + xx] = Over(px[row + xx], c);
            }
            dirty = true;
        }

        // 외곽선 1px 을 두른 사각형
        public void OR(float x, float y, float rw, float rh, Color32 c)
        {
            R(x - 1, y - 1, rw + 2, rh + 2, Ink);
            R(x, y, rw, rh, c);
        }

        // 두께 t 의 도트 직선 (브레젠험)
        public void Thick(float fx0, float fy0, float fx1, float fy1, int t, Color32 c)
        {
            int ax = Round(fx0), ay = Round(fy0), bx = Round(fx1), by = Round(fy1);
            int dx = Mathf.Abs(bx - ax), sx = ax < bx ? 1 : -1, dy = -Mathf.Abs(by - ay), sy = ay < by ? 1 : -1;
            var err = dx + dy;
            var o = t / 2;
            for (var guard = 0; guard < 400; guard++)
            {
                R(ax - o, ay - o, t, t, c);
                if (ax == bx && ay == by) break;
                var e2 = 2 * err;
                if (e2 >= dy) { err += dy; ax += sx; }
                if (e2 <= dx) { err += dx; ay += sy; }
            }
        }

        public void Disc(int cx, int cy, int r, Color32 c)
        {
            for (var dy = -r; dy <= r; dy++)
            {
                var dx = Mathf.FloorToInt(Mathf.Sqrt(r * r - dy * dy));
                R(cx - dx, cy + dy, dx * 2 + 1, 1, c);
            }
        }

        // 반원 (위쪽 절반, 아래 끝 by). sy 로 위아래를 눌러 그린다 (낙하 시안 dome — 안전모)
        public void Dome(int cx, int by, int r, Color32 c, float sy = 1)
        {
            for (var dy = -r; dy <= 0; dy++)
            {
                var dx = Mathf.FloorToInt(Mathf.Sqrt(r * r - dy * dy));
                R(cx - dx, by + Round(dy * sy), dx * 2 + 1, 1, c);
            }
        }

        static Color32 Over(Color32 d, Color32 s)
        {
            if (d.a == 0) return s;
            float sa = s.a / 255f, da = d.a / 255f * (1 - sa), a = sa + da;
            if (a <= 0) return new Color32(0, 0, 0, 0);
            return new Color32(
                (byte)((s.r * sa + d.r * da) / a),
                (byte)((s.g * sa + d.g * da) / a),
                (byte)((s.b * sa + d.b * da) / a),
                (byte)(a * 255));
        }

        public static Color32 Hex(int rgb, float a = 1) =>
            new Color32((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), (byte)Mathf.RoundToInt(a * 255));
    }
}
