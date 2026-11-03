using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // R03 낙하실 그림 (T-016): 소품 · 낙하 시험대(받침판·기둥·가로보·도르래·모루·머리 모형·높이 눈금) · 감개와 줄 손잡이 · 덮개 천 · 추와 줄 · 안전모 시료.
    // 시안 Prototypes/screens/R03-R04_labs.html (아티팩트 6판)의 그리기 함수를 그대로 옮긴 임시 그림이다. 좌표는 시안 맨 위의 표와 같은 방 도트 (320×180, 바닥 134).
    // 감개는 시안에 없다 — 직원이 서는 자리에 잡을 물건이 없어 어디서 시험하는지 모르겠다는 사용자 의견으로 더했다 (11/03 브레인 승인 지시서 덧붙임)
    // 움직이는 것(추·줄·안전모·파편)은 시안처럼 매 프레임 다시 그린다. 물건마다 층을 따로 둔다 — 디자이너 그림이 오면 층 단위로 바꾼다.
    // 벽·바닥·사무실 문·클립보드는 실험실 공통 틀(Room/LabRoom)이 그린다.
    public sealed class DropBay2D : MonoBehaviour
    {
        public const int FloorY = 134;
        public const int Cx = 226, Top = 100, Max = 60, Spec = 40, Rest = 6;      // 추 가운데 x · 0 cm 높이(y) · 끝 높이 · 규격 높이 · 쉬는 높이 (도트, 1도트 = 2.5 cm)
        public const float Cm = 2.5f;
        public static readonly RectInt Anvil = new RectInt(212, 120, 28, 6);
        // 감개: 직원(발 162) 바로 앞 기둥 위의 북. 줄은 왼쪽 도르래 → 시험대 왼쪽 기둥을 따라 → 기둥 아래 안내 도르래 → 감개 북 → 줄 손잡이
        static readonly Vector2Int Reel = new Vector2Int(182, 108), Guide = new Vector2Int(196, 110);
        const int ReelR = 5, GuideR = 3;
        static readonly Color32 Grip = PixelLayer.Hex(0xd99f0c), GripHi = PixelLayer.Hex(0xf2c94c);

        static readonly Color32 Ink = PixelLayer.Ink;
        static readonly Color32 Lab = PixelLayer.Hex(0x3fa39a), LabHi = PixelLayer.Hex(0x6cc7bd), LabLo = PixelLayer.Hex(0x2c7a73);
        static readonly Color32 Rope = PixelLayer.Hex(0xd8c4a0);
        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        [SerializeField] Material material;

        PixelLayer props, stand, winch, cover, back, ropeLayer, front;
        bool built, covered;

        public Material Material => material;
        public LabFx2D Fx { get; private set; }
        public bool Covered => covered;

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            props = PixelLayer.Create("Props", transform, 100, 50, 220, 95, 1, material);
            PaintProps(props);
            props.Apply();
            stand = PixelLayer.Create("Drop Stand", transform, 186, 8, 80, 128, 2, material);
            PaintStand(stand);
            stand.Apply();
            winch = PixelLayer.Create("Winch", transform, 170, 98, 24, 38, 2, material);
            PaintWinch(winch);
            winch.Apply();
            cover = PixelLayer.Create("Cover", transform, 176, 6, 100, 130, 3, material);
            PaintCover(cover);
            cover.Apply();
            back = PixelLayer.Create("Weight", transform, 100, 10, 220, 145, 10, material);
            ropeLayer = PixelLayer.Create("Held Rope", transform, 130, 15, 110, 125, 13, material);
            front = PixelLayer.Create("Dust", transform, 100, 30, 220, 150, 16, material);
            Fx = new LabFx2D(transform, material, FloorY, new RectInt(Anvil.x, Anvil.y, Anvil.width, 0));
            SetCovered(false);
        }

        // 상점에서 낙하 시험대를 사기 전에는 시험대가 천으로 덮여 있다
        public void SetCovered(bool on)
        {
            covered = on;
            cover.gameObject.SetActive(on);
            stand.gameObject.SetActive(!on);
            winch.gameObject.SetActive(!on);
            back.gameObject.SetActive(!on);
        }

        // ---------- 고정 그림 ----------

        // 바닥 줄무늬 · 예비 안전모 선반 · 떨어짐 경고 표지 · 시험 기록표 · 예비 추 받침 (시안 drawLabBg 'drop')
        static void PaintProps(PixelLayer g)
        {
            for (var x = 180; x < 272; x += 8) { g.R(x, FloorY + 4, 4, 3, Lab); g.R(x + 4, FloorY + 4, 4, 3, C(0x16181c)); }
            g.OR(114, 92, 44, 3, C(0x8a6640)); g.R(114, 92, 44, 1, C(0xa57d4f));
            g.R(118, 95, 2, 4, C(0x5a6578)); g.R(152, 95, 2, 4, C(0x5a6578));
            foreach (var cx in new[] { 122, 136, 150 })
            {
                g.Dome(cx, 90, 7, Ink); g.Dome(cx, 90, 6, C(0xe9edf0));
                g.R(cx + 3, 86, 2, 4, C(0xc9d1d9)); g.R(cx - 3, 86, 2, 1, C(0xffffff));
                g.R(cx - 7, 90, 14, 1, Ink); g.R(cx - 6, 90, 12, 1, C(0xcfd6dc));
            }
            WarnSign(g, 172, 56);
            g.R(172, 60, 1, 4, Ink); g.R(171, 63, 3, 1, Ink); g.R(170, 66, 5, 2, Ink);     // 아래 화살표 + 물건
            TestChart(g, 278, 64);
            g.OR(270, 116, 34, 18, C(0x3a4250)); g.R(270, 116, 34, 1, C(0x5a6578)); g.R(272, 124, 30, 1, C(0x2e343e));
            foreach (var wx in new[] { 274, 289 })
            {
                g.OR(wx, 108, 12, 7, C(0x353d45)); g.R(wx, 108, 12, 1, C(0x5a6578)); g.R(wx, 110, 12, 2, Lab); g.R(wx + 5, 106, 2, 2, C(0x9aa5b1));
            }
        }

        // 아티팩트 벽 경고 표지 (노란 세모). 안의 그림은 부르는 쪽이 그린다
        public static void WarnSign(PixelLayer g, int sx, int sy)
        {
            for (var i = 0; i < 15; i++) { var hw = Mathf.FloorToInt(i * 0.62f); g.R(sx - hw - 1, sy + i, hw * 2 + 3, 1, Ink); }
            for (var i = 1; i < 14; i++) { var hw = Mathf.FloorToInt((i - 1) * 0.62f); g.R(sx - hw, sy + i, hw * 2 + 1, 1, C(0xf2c94c)); }
        }

        // 시험 기록표 (아티팩트 벽 그림)
        public static void TestChart(PixelLayer g, int x, int y)
        {
            g.OR(x, y, 20, 26, C(0xe9edf0));
            for (var i = 0; i < 5; i++) g.R(x + 3, y + 5 + i * 4, 14, 1, C(0x9aa5b1));
            g.R(x + 3, y + 5, 8, 1, C(0x3d7dff)); g.R(x + 3, y + 9, 11, 1, C(0x3d7dff));
        }

        // 낙하 시험대 (시안 drawDropStand): 받침판 · 기둥 둘 · 가로보(낙하실 색) · 모루와 머리 모형 · 높이 눈금
        static void PaintStand(PixelLayer g)
        {
            g.OR(190, 126, 72, FloorY - 126, C(0x2e343e));
            for (var x = 192; x < 260; x += 6) g.R(x, 129, 3, 3, Lab);
            foreach (var px in new[] { 194, 253 }) { g.OR(px, 18, 5, 108, C(0xc9d1d9)); g.R(px + 1, 18, 1, 108, C(0xeef2f5)); g.R(px + 4, 18, 1, 108, C(0x9aa5b1)); }
            g.OR(190, 12, 72, 6, Lab); g.R(190, 12, 72, 1, LabHi); g.R(190, 17, 72, 1, LabLo);
            for (var x = 196; x < 258; x += 10) g.R(x, 14, 1, 1, LabLo);
            g.OR(Anvil.x, Anvil.y, Anvil.width, Anvil.height, C(0x9aa5b1)); g.R(212, 120, 28, 1, C(0xcfd6dc)); g.R(212, 125, 28, 1, C(0x5a6578));
            g.OR(223, 112, 6, 8, C(0x8d99a6)); g.R(223, 112, 1, 8, C(0x9aa5b1));
            g.Disc(226, 107, 8, Ink); g.Disc(226, 107, 7, C(0xb88a52)); g.R(221, 102, 3, 2, C(0xcf9d62)); g.R(230, 108, 2, 4, C(0x8a6640));
            g.OR(243, 40, 5, 61, C(0xe9edf0));
            for (var i = 0; i <= Max; i += 4) g.R(243, Top - i, i % 20 == 0 ? 4 : 2, 1, C(0x5d6872));
        }

        // 감개: 받침판(낙하실 색 줄무늬) · 기둥 · 북(옆판 낙하실 색, 감긴 줄) · 쉴 때 줄 손잡이를 거는 고리
        static void PaintWinch(PixelLayer g)
        {
            g.OR(174, 129, 17, FloorY - 129, C(0x2e343e));
            for (var x = 176; x < 189; x += 4) g.R(x, 131, 2, 2, Lab);
            g.OR(Reel.x - 2, Reel.y + 4, 5, 129 - Reel.y - 4, C(0xc9d1d9));
            g.R(Reel.x - 1, Reel.y + 4, 1, 129 - Reel.y - 4, C(0xeef2f5)); g.R(Reel.x + 1, Reel.y + 4, 1, 129 - Reel.y - 4, C(0x9aa5b1));
            g.Disc(Reel.x, Reel.y, ReelR + 1, Ink); g.Disc(Reel.x, Reel.y, ReelR, LabLo); g.Disc(Reel.x, Reel.y, ReelR - 1, Lab);
            g.Disc(Reel.x, Reel.y, ReelR - 2, Rope);
            for (var i = -2; i <= 2; i += 2) g.R(Reel.x - 2, Reel.y + i, 5, 1, C(0xb8a37e));     // 감긴 줄 결
            g.Disc(Reel.x, Reel.y, 1, C(0x5a6578)); g.R(Reel.x, Reel.y, 1, 1, Ink);
            g.R(Reel.x - 3, Reel.y - ReelR, 6, 1, LabHi);
            g.R(Reel.x - 5, Reel.y + 9, 3, 1, Ink); g.R(Reel.x - 5, Reel.y + 10, 1, 2, Ink);         // 고리
        }

        // 덮개 천 (시안 cloth·drawCover 'drop'): 위는 평평하고 아래로 퍼지는 천, 세로 접힘 셋, 묶은 끈, 끈에 매단 "준비 중" 꼬리표(글자 없이 주황 줄)
        static void PaintCover(PixelLayer g)
        {
            var edge = Cloth(g, 9, 188, 264, 182, 270, 46);
            var tr = edge(46).y;
            g.Thick(tr - 8, 47, tr - 6, 52, 1, Ink);
            g.OR(tr - 10, 52, 7, 9, C(0xedf1f3)); g.R(tr - 9, 54, 5, 1, C(0xf0a020)); g.R(tr - 9, 56, 4, 1, C(0x9aa5b1));
        }

        // 천 한 장: 윗변 top 에서 바닥까지, 왼쪽 l0→l1 · 오른쪽 r0→r1 로 퍼진다. 돌려주는 함수는 y 에서 (왼쪽, 오른쪽) 끝
        public static System.Func<int, Vector2Int> Cloth(PixelLayer g, int top, int l0, int r0, int l1, int r1, int tieY)
        {
            Color32 c = C(0xcbbf9f), hi = C(0xddd3b8), lo = C(0xa89d80), fold = C(0x8a8068);
            var rows = FloorY - top;
            Vector2Int EdgeAt(int y)
            {
                var k = (float)(y - top) / rows;
                return new Vector2Int(Mathf.FloorToInt(l0 + (l1 - l0) * k + 0.5f), Mathf.FloorToInt(r0 + (r1 - r0) * k + 0.5f));
            }
            g.R(l0 + 1, top - 1, r0 - l0 - 2, 1, Ink);
            for (var y = top; y < FloorY; y++)
            {
                var e = EdgeAt(y);
                int l = e.x, r = e.y;
                if (y == top) { l += 2; r -= 2; } else if (y == top + 1) { l += 1; r -= 1; }
                g.R(l - 1, y, r - l + 2, 1, Ink);
                g.R(l, y, r - l, 1, c);
                var w = r - l;
                if (y > top + 3)
                    foreach (var f in new[] { 0.22f, 0.48f, 0.74f })
                    {
                        var fx = l + Mathf.FloorToInt(w * f + 0.5f);
                        g.R(fx, y, 1, 1, fold); g.R(fx + 1, y, 1, 1, hi);
                    }
                g.R(l, y, 1, 1, hi); g.R(r - 2, y, 2, 1, lo);
            }
            g.R(l0 + 2, top, r0 - l0 - 4, 1, hi);
            var b = EdgeAt(FloorY - 1);
            for (var x = b.x; x < b.y; x++) if (((x >> 2) & 1) == 1) g.R(x, FloorY - 2, 1, 2, lo);
            if (tieY > 0)
            {
                var t = EdgeAt(tieY);
                g.R(t.x - 1, tieY - 1, t.y - t.x + 2, 3, Ink); g.R(t.x, tieY, t.y - t.x, 1, Rope);
            }
            return EdgeAt;
        }

        // ---------- 매 프레임 ----------

        public void BeginFrame()
        {
            back.Clear();
            ropeLayer.Clear();
            front.Clear();
        }

        public void EndFrame()
        {
            Fx.DrawBack(back);
            Fx.DrawFront(front);
            back.Apply();
            ropeLayer.Apply();
            front.Apply();
        }

        // 규격 높이 표시 (늘 낙하실 색). 시험 중에는 지금 높이 화살표(흰색)가 눈금을 따라 오른다
        public void DrawSpecMark(float h, bool showNow)
        {
            var g = back;
            var y = Top - Spec;
            for (var x = 214; x < 242; x += 3) g.R(x, y, 2, 1, Lab);
            g.OR(250, y - 2, 4, 5, Lab); g.R(249, y, 1, 1, Lab);
            if (showNow) { var b = Mathf.FloorToInt(Top - h + 0.5f); g.OR(239, b - 1, 2, 3, C(0xeef1f4)); }
        }

        // 추: 가운데 x 226, 아래 끝 y = 100 − h. 가운데 도르래에서 내려오는 줄
        public void DrawWeight(float h)
        {
            var g = back;
            int b = Mathf.FloorToInt(Top - h + 0.5f), x = Cx;
            g.R(x - 1, 23, 3, b - 16 - 23, Ink); g.R(x, 23, 1, b - 16 - 23, Rope);
            g.OR(x - 1, b - 15, 2, 3, C(0x9aa5b1));
            g.OR(x - 8, b - 12, 16, 10, C(0x353d45));
            g.R(x - 8, b - 12, 16, 1, C(0x5a6578)); g.R(x - 7, b - 11, 2, 7, C(0x4b5567));
            g.R(x - 8, b - 9, 16, 2, Lab); g.R(x - 8, b - 4, 16, 2, C(0x2b3240));
            g.OR(x - 4, b - 2, 8, 2, C(0x9aa5b1)); g.R(x - 4, b - 2, 8, 1, C(0xcfd6dc));
        }

        // 위 도르래 둘과, 왼쪽 도르래에서 감개까지의 줄: 기둥을 따라 내려와 안내 도르래를 돌아 감개 북 아래로 (감개가 남는 줄을 감는다)
        public void DrawPulleys()
        {
            var g = back;
            foreach (var px in new[] { 201, 226 }) { g.Disc(px, 21, 3, Ink); g.Disc(px, 21, 2, C(0x9aa5b1)); g.R(px, 21, 1, 1, Ink); }
            g.R(202, 18, 24, 1, Rope);
            int x = Guide.x + GuideR, y = Guide.y + GuideR;
            g.R(x - 1, 22, 3, Guide.y - 22, Ink); g.R(x, 22, 1, Guide.y - 22, Rope);
            g.R(Reel.x, y - 1, Guide.x - Reel.x, 3, Ink); g.R(Reel.x, y, Guide.x - Reel.x, 1, Rope);
            g.Disc(Guide.x, Guide.y, GuideR, Ink); g.Disc(Guide.x, Guide.y, GuideR - 1, C(0x9aa5b1)); g.R(Guide.x, Guide.y, 1, 1, Ink);
        }

        // 감개 북 왼쪽에서 나오는 줄 끝 (손잡이가 달린 곳)
        static Vector2Int ReelOut => new Vector2Int(Reel.x - ReelR - 1, Reel.y);

        // 직원이 줄을 놓았을 때: 줄 손잡이가 감개 기둥 고리에 걸려 있다
        public void DrawHandleHanging()
        {
            var g = back;
            var o = ReelOut;
            int hy = Reel.y + 11;
            g.R(o.x - 1, o.y, 3, hy - o.y, Ink); g.R(o.x, o.y, 1, hy - o.y, Rope);
            DrawGrip(g, new Vector2Int(o.x - 4, hy + 1), new Vector2Int(o.x + 4, hy + 1));
        }

        // 직원이 줄 손잡이를 잡았을 때: 감개 → 앞손 (직원 뒤에 그린다). 손잡이는 직원 층에서 몸과 앞팔 사이에 그린다 (DrawGrip — 토치처럼)
        public void DrawRopeHeld(Vector2Int front2)
        {
            var g = ropeLayer;
            var o = ReelOut;
            g.Thick(o.x, o.y, front2.x, front2.y, 3, Ink); g.Thick(o.x, o.y, front2.x, front2.y, 1, Rope);
        }

        // 줄 손잡이 (노란 막대 — 잡을 곳이 눈에 띄게)
        public static void DrawGrip(PixelLayer g, Vector2Int a, Vector2Int b)
        {
            g.Thick(a.x, a.y, b.x, b.y, 4, Ink);
            g.Thick(a.x, a.y, b.x, b.y, 2, Grip);
            g.R(b.x, b.y - 1, 1, 1, GripHi);
        }

        // 안전모 시료 (돔 r11, 위 끝 y 100). pop: 시료가 튀어나오는 정도, squash: 눌림(충돌 순간), dmg: 넘김 금 갈래들(마지막 갈래는 dmgT 만큼 번짐),
        // cracks: 판정에서 생긴 금(crackT 만큼 번짐, null 이면 없음). 깨짐은 조각(Fx)으로 따로 그린다
        public void DrawHelmet(float pop, bool squash, List<List<Vector2Int>> dmg, float dmgT, List<Vector2Int> cracks, float crackT)
        {
            if (pop <= 0) return;
            var g = back;
            var p = EaseOutBack(Mathf.Min(1, pop));
            var r = Mathf.Max(2, Mathf.FloorToInt(11 * p + 0.5f));
            var sy = squash ? 0.8f : 1;
            const int cx = Cx, by = 111;
            g.Dome(cx, by, r + 1, Ink, sy);
            g.Dome(cx, by, r, C(0xe9edf0), sy);
            for (var dy = -r; dy <= 0; dy++)
            {
                var dx = Mathf.FloorToInt(Mathf.Sqrt(r * r - dy * dy));
                if (dx >= 3) g.R(cx + dx - 2, by + Mathf.FloorToInt(dy * sy + 0.5f), 2, 1, C(0xc9d1d9));
            }
            if (r >= 8)
            {
                g.R(cx - 1, by - Mathf.FloorToInt((r - 1) * sy + 0.5f), 2, Mathf.FloorToInt((r - 3) * sy + 0.5f), C(0xcfd6dc));
                g.R(cx - 6, by - Mathf.FloorToInt(8 * sy + 0.5f), 3, 1, C(0xffffff)); g.R(cx - 8, by - Mathf.FloorToInt(6 * sy + 0.5f), 2, 2, C(0xffffff));
            }
            var bw = Mathf.FloorToInt(26 * p + 0.5f);
            var bl = cx - Mathf.FloorToInt(bw / 2f + 0.5f);
            g.OR(bl, by, bw, 2, C(0xcfd6dc)); g.R(bl, by, bw, 1, C(0xffffff));
            var crack = C(0x3a2e28);
            if (dmg.Count > 0)
            {
                g.R(cx - 2, by - r, 4, 1, C(0xc9d1d9));
                for (var k = 0; k < dmg.Count; k++)
                {
                    var pts = dmg[k];
                    var n = k == dmg.Count - 1 ? Mathf.FloorToInt(dmgT * pts.Count) : pts.Count;
                    for (var i = 0; i < n; i++) g.R(cx + pts[i].x, by + pts[i].y, 1, 1, crack);
                }
            }
            if (cracks != null)
            {
                g.R(cx - 2, by - r, 4, 1, C(0xc9d1d9));
                var n = Mathf.FloorToInt(crackT * cracks.Count);
                for (var i = 0; i < n; i++) g.R(cx + cracks[i].x, by + cracks[i].y, 1, 1, crack);
            }
        }

        // 금 한 갈래: 정수리에서 dir 쪽으로 내려가며 중간에 잔금 하나 (시안 makeBranch)
        public static List<Vector2Int> Branch(int dir, int x0 = 0)
        {
            var pts = new List<Vector2Int>();
            var x = x0;
            int[] steps = { 0, 1, 1, 2 };
            for (var y = -10; y <= -1; y++)
            {
                var lim = Mathf.FloorToInt(Mathf.Sqrt(121 - y * y)) - 2;
                x = Mathf.Clamp(x + dir * steps[Random.Range(0, steps.Length)], -lim, lim);
                pts.Add(new Vector2Int(x, y));
                if (y == -6) { pts.Add(new Vector2Int(x - dir, y + 1)); pts.Add(new Vector2Int(x - dir * 2, y + 2)); }
            }
            pts.Sort((a, b) => a.y.CompareTo(b.y));
            return pts;
        }

        // 판정의 금 (두 갈래)
        public static List<Vector2Int> Cracks()
        {
            var list = Branch(-1);
            list.AddRange(Branch(1));
            list.Sort((a, b) => a.y.CompareTo(b.y));
            return list;
        }

        // 안전모가 깨져 도트 조각으로 흩어진다 (시안 shatterHelmet)
        public void Shatter()
        {
            Color32[] pal = { C(0xe9edf0), C(0xc9d1d9), C(0xcfd6dc), C(0xffffff) };
            const int x0 = Cx - 13, y0 = 100, w = 26, h = 12;
            for (var yy = y0; yy < y0 + h;)
            {
                var ph = Random.Range(2, 4);
                for (var xx = x0; xx < x0 + w;)
                {
                    var pw = Random.Range(2, 5);
                    var cx = xx + pw / 2f - Cx;
                    if (Mathf.Abs(cx) > Mathf.Sqrt(Mathf.Max(0, 140 - (yy - 111) * (yy - 111)))) { xx += pw; continue; }
                    var dir = Mathf.Abs(cx) < 1 ? (Random.value < 0.5f ? -1 : 1) : Mathf.Sign(cx);
                    Fx.AddFrag(xx, yy, pw, ph, pal[Random.Range(0, pal.Length)], dir * Random.Range(30f, 95f) * (0.6f + Mathf.Abs(cx) / 14) + Random.Range(-12f, 12f),
                        -Random.Range(40f, 120f), FloorY + Random.Range(1, 15), true);
                    xx += pw;
                }
                yy += ph;
            }
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
