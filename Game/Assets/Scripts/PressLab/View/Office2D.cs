using UnityEngine;

namespace Jodal.PressLab
{
    // 실험실 셋. 사무실 문 순서다. 색은 사무실 시안의 실험실 색이다 (디자이너 팔레트 T-003 전 임시, 10/29 사용자 "색은 일단 그대로").
    public static class Labs
    {
        public const int Press = 0, Drop = 1, Heat = 2;
        public static readonly string[] Names = { "압착실", "낙하실", "내열실" };
        public static readonly Color32[] Color = { PixelLayer.Hex(0xd99f0c), PixelLayer.Hex(0x3fa39a), PixelLayer.Hex(0xd8662f) };
        public static readonly Color32[] Hi = { PixelLayer.Hex(0xf2c25a), PixelLayer.Hex(0x6cc7bd), PixelLayer.Hex(0xf08a50) };

        // 요청서 품목을 시험하는 실험실. 지금 품목(레미콘·보도블록·목재 보관함)은 모두 압착이다 (낙하·내열은 R03·R04, 11/12·11/13)
        public static int Of(SampleSpec s) => Press;
    }

    // R01 사무실 그림: 배경(소품 포함), 팩스, 책상과 받은 요청서, 실험실 문 셋, 문패 셋, 빛남 테두리.
    // 사무실 시안(Prototypes/screens/R01_office.html)의 그리기 함수를 그대로 옮긴 임시 그림이다. 좌표는 시안 맨 위의 표와 같다 (320×180 도트, 왼쪽 위 원점).
    // 물건마다 층을 따로 두고 빛남 테두리도 따로 그린다 — 디자이너 그림이 오면 그 층만 스프라이트로 바꾼다 (ArtRequests 1장: 빛남은 코드가 그린다).
    // 직원은 Worker2D 가 그린다 (시안 drawWorker 와 같은 아티팩트 직원).
    public sealed class Office2D : MonoBehaviour
    {
        public enum FaxState { Idle, Ring, Glow }      // Glow: 받은 요청서가 나와 있다
        public enum DoorState { Closed, Open, Locked }

        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;
        public const int FloorY = 134;
        public static readonly RectInt Fax = new RectInt(20, 88, 24, 20);
        public static readonly RectInt Desk = new RectInt(70, 95, 50, 39);
        static readonly int[] DoorX = { 194, 242, 290 };
        const int DoorY = 90, DoorW = 24, DoorH = 44;
        const int PlateDx = -2, PlateY = 77, PlateW = 28, PlateH = 9;     // 문 빛남 테두리(문 위 2~3도트)와 겹치지 않게 문에서 4도트 띄운다

        public static RectInt Door(int i) => new RectInt(DoorX[i], DoorY, DoorW, DoorH);
        public static RectInt Plate(int i) => new RectInt(DoorX[i] + PlateDx, PlateY, PlateW, PlateH);
        static RectInt FaxGlowBox => new RectInt(Fax.x, Fax.y + 1, Fax.width, Fax.height - 1);

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);
        static readonly Color32 Acc = PixelLayer.Hex(0xf2c94c);

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)

        PixelLayer fax, faxGlow, desk;
        readonly PixelLayer[] doors = new PixelLayer[3], doorGlows = new PixelLayer[3], plates = new PixelLayer[3];
        readonly DoorState[] doorState = new DoorState[3];
        readonly bool[] plateLocked = new bool[3];
        FaxState faxState;
        int faxFrame;
        bool deskPaper;
        Color32 deskTag;
        bool built;

        public Material Material => material;
        public FaxState CurrentFax => faxState;
        public DoorState DoorOf(int i) => doorState[i];
        public bool DeskPaper => deskPaper;

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            var bg = PixelLayer.Create("Office Background", transform, 0, 0, W, H, 0, material);
            PaintBackground(bg);
            bg.Apply();

            for (var i = 0; i < 3; i++)
            {
                var p = Plate(i);
                plates[i] = PixelLayer.Create($"Door Plate {i}", transform, p.x - 1, p.y - 1, p.width + 2, p.height + 2, 1, material);
                var d = Door(i);
                doors[i] = PixelLayer.Create($"Door {i}", transform, d.x - 1, d.y - 1, d.width + 2, d.height + 2, 1, material);
                doorGlows[i] = GlowLayer($"Door Glow {i}", d);
                PaintPlate(plates[i], i, false);
                plates[i].Apply();
                PaintDoor(doors[i], i, DoorState.Closed);
                doors[i].Apply();
            }
            desk = PixelLayer.Create("Desk", transform, Desk.x - 1, Desk.y - 1, Desk.width + 2, Desk.height + 2, 2, material);
            deskTag = Labs.Color[0];
            PaintDesk(desk, false, deskTag);
            desk.Apply();
            fax = PixelLayer.Create("Fax", transform, Fax.x - 7, Fax.y - 1, Fax.width + 14, Fax.height + 2, 2, material);
            PaintFax(fax, FaxState.Idle, 0);
            fax.Apply();
            faxGlow = GlowLayer("Fax Glow", FaxGlowBox);
        }

        PixelLayer GlowLayer(string name, RectInt box)
        {
            var b = PixelLayer.GlowBounds(box);
            var g = PixelLayer.Create(name, transform, b.x, b.y, b.width, b.height, 1, material);
            g.Glow(box.x, box.y, box.width, box.height);
            g.Apply();
            g.Renderer.enabled = false;
            return g;
        }

        // ---------- 상태 (바뀔 때만 다시 그린다) ----------

        public void SetFax(FaxState s, int frame)
        {
            if (s != FaxState.Ring) frame = 0;
            if (s == faxState && frame == faxFrame) return;
            faxState = s;
            faxFrame = frame;
            fax.Clear();
            PaintFax(fax, s, frame);
            fax.Apply();
        }

        public void SetDesk(bool paper, Color32 tag)
        {
            if (paper == deskPaper && tag.Equals(deskTag)) return;
            deskPaper = paper;
            deskTag = tag;
            desk.Clear();
            PaintDesk(desk, paper, tag);
            desk.Apply();
        }

        public void SetDoor(int i, DoorState s)
        {
            if (doorState[i] == s) return;
            doorState[i] = s;
            doors[i].Clear();
            PaintDoor(doors[i], i, s);
            doors[i].Apply();
            var locked = s == DoorState.Locked;
            if (plateLocked[i] == locked) return;
            plateLocked[i] = locked;
            plates[i].Clear();
            PaintPlate(plates[i], i, locked);
            plates[i].Apply();
        }

        public void SetFaxGlow(bool on) => faxGlow.Renderer.enabled = on;
        public void SetDoorGlow(int i, bool on) => doorGlows[i].Renderer.enabled = on;
        public bool FaxGlowOn => faxGlow.Renderer.enabled;
        public bool DoorGlowOn(int i) => doorGlows[i].Renderer.enabled;

        // ---------- 배경: 압착실과 같은 벽·바닥 틀 + 움직이지 않는 사무실 소품 (drawOfficeBg). 문·팩스·책상 자리는 비워 둔다 ----------

        static void PaintBackground(PixelLayer g)
        {
            var ink = PixelLayer.Ink;
            g.R(0, 0, W, FloorY, C(0x273041));
            g.R(0, 0, W, 4, C(0x1b2130));
            foreach (var lx in new[] { 64, 172, 276 }) { g.R(lx - 14, 4, 28, 3, C(0x3d475a)); g.R(lx - 12, 7, 24, 2, C(0xf1efd2)); }
            for (var x = 0; x < W; x += 32) { g.R(x, 9, 1, 103, C(0x212938)); g.R(x + 1, 9, 1, 103, C(0x303b50)); }
            g.R(0, 54, W, 1, C(0x212938)); g.R(0, 55, W, 1, C(0x303b50));
            g.R(0, 112, W, 22, C(0x1f2633)); g.R(0, 112, W, 2, C(0x3a4559));
            g.R(0, FloorY, W, H - FloorY, C(0x3a4250)); g.R(0, FloorY, W, 2, C(0x4b5567));
            for (var x = 14; x < W; x += 28) g.R(x, FloorY + 2, 1, H - FloorY - 2, C(0x333a47));
            g.R(0, 158, W, 1, C(0x333a47));

            // 왼쪽 구석 화분
            var leaves = new[] { new Vector2Int(2, 110), new Vector2Int(14, 107), new Vector2Int(8, 104) };
            foreach (var l in leaves) g.Thick(8, 122, l.x, l.y, 4, ink);
            for (var i = 0; i < leaves.Length; i++) g.Thick(8, 122, leaves[i].x, leaves[i].y, 2, i == 2 ? C(0x79c27a) : C(0x4f9a5a));
            g.OR(2, 122, 12, 3, C(0xb9704f)); g.OR(3, 125, 10, 9, C(0xd08566)); g.R(4, 125, 2, 8, C(0xe3a383));

            // 팩스 위 창 (블라인드를 반쯤 내림)
            const int wx = 14;
            g.OR(wx, 28, 36, 36, C(0xc9d1d9));
            g.R(wx + 2, 30, 32, 32, C(0x5a7fa0));
            g.R(wx + 6, 50, 9, 2, C(0x8fb3cf)); g.R(wx + 8, 48, 5, 2, C(0x8fb3cf)); g.R(wx + 22, 55, 7, 2, C(0x8fb3cf));
            for (var i = 0; i < 6; i++) g.R(wx + 2, 30 + i * 3, 32, 2, C(0xcfd6dc));
            g.R(wx + 2, 48, 32, 1, C(0x9aa5b1));
            g.R(wx + 17, 30, 2, 32, C(0xc9d1d9));
            g.R(wx + 31, 30, 1, 24, C(0x9aa5b1)); g.R(wx + 30, 54, 3, 2, C(0x9aa5b1));
            g.OR(wx - 2, 64, 40, 2, C(0x9aa5b1)); g.R(wx - 2, 64, 40, 1, C(0xcfd6dc));

            // 팩스 받침 캐비닛
            const int cx = 18;
            g.OR(cx, 108, 28, 26, C(0x4b5567)); g.R(cx, 108, 28, 1, C(0x5a6578));
            foreach (var dy in new[] { 110, 122 })
            {
                g.R(cx + 2, dy, 24, 10, C(0x3d475a)); g.R(cx + 2, dy, 24, 1, C(0x4b5567));
                g.R(cx + 11, dy + 4, 6, 1, C(0x9aa5b1)); g.R(cx + 5, dy + 3, 4, 2, C(0xedf1f3));
            }

            // 책상 위 게시판
            const int bx = 72;
            g.OR(bx, 46, 44, 28, C(0x7a5531)); g.R(bx + 2, 48, 40, 24, C(0xb88a52));
            g.OR(bx + 5, 51, 10, 13, C(0xedf1f3)); for (var i = 0; i < 3; i++) g.R(bx + 7, 54 + i * 2, i == 2 ? 4 : 6, 1, C(0x9aa5b1)); g.R(bx + 9, 50, 2, 2, C(0xe24b4a));
            g.OR(bx + 19, 50, 9, 9, Acc); g.R(bx + 21, 53, 5, 1, C(0xa8770a)); g.R(bx + 21, 55, 3, 1, C(0xa8770a)); g.R(bx + 23, 49, 2, 2, C(0x3d7dff));
            g.OR(bx + 31, 52, 9, 14, C(0xedf1f3)); g.R(bx + 33, 60, 1, 4, C(0x3d7dff)); g.R(bx + 35, 58, 1, 6, C(0x3d7dff)); g.R(bx + 37, 56, 1, 8, C(0x3d7dff)); g.R(bx + 35, 51, 2, 2, C(0xe24b4a));
            g.OR(bx + 17, 62, 11, 7, C(0x7cc4de)); g.R(bx + 19, 64, 7, 1, C(0x1f2633)); g.R(bx + 19, 66, 5, 1, C(0x1f2633));

            // 아홉 시(업무 시작)를 가리키는 벽시계, 책상과 문 사이
            g.Disc(156, 32, 7, ink); g.Disc(156, 32, 6, C(0xeef1f2));
            foreach (var t in new[] { new Vector2Int(156, 27), new Vector2Int(161, 32), new Vector2Int(156, 37), new Vector2Int(151, 32) }) g.R(t.x, t.y, 1, 1, C(0x5d6872));
            g.Thick(156, 32, 156, 28, 1, ink); g.Thick(156, 32, 153, 32, 1, ink); g.R(156, 32, 1, 1, C(0xd63a2b));

            // 실험실 문 위 주의 표지 (아티팩트 벽 표지와 같은 그림)
            const int sx = 278, sy = 50;
            for (var i = 0; i < 15; i++) { var hw = Mathf.FloorToInt(i * 0.62f); g.R(sx - hw - 1, sy + i, hw * 2 + 3, 1, ink); }
            for (var i = 1; i < 14; i++) { var hw = Mathf.FloorToInt((i - 1) * 0.62f); g.R(sx - hw, sy + i, hw * 2 + 1, 1, Acc); }
            g.R(sx, sy + 4, 1, 6, ink); g.R(sx, sy + 12, 1, 1, ink);
        }

        // ---------- 문패: 문 그림과 따로 (10/29 사용자 피드백). 문이 잠기면 회색, 그 밖에는 실험실 색. 이름은 UI 글자 ----------

        static void PaintPlate(PixelLayer g, int i, bool locked)
        {
            var r = Plate(i);
            g.OR(r.x, r.y, r.width, r.height, locked ? C(0x3a4250) : Labs.Color[i]);
            g.R(r.x, r.y, r.width, 1, locked ? C(0x4b5567) : Labs.Hi[i]);
        }

        // ---------- 실험실 문 (24×44): 닫힘 · 열림 · 잠김. 빛남은 테두리 층 ----------

        static void PaintDoor(PixelLayer g, int i, DoorState s)
        {
            var ink = PixelLayer.Ink;
            var lab = Labs.Color[i];
            var r = Door(i);
            int x = r.x, y = r.y, w = r.width, h = r.height;
            var locked = s == DoorState.Locked;

            // 문틀
            g.OR(x, y, w, h, C(0x3d475a)); g.R(x, y, w, 1, C(0x5a6578)); g.R(x, y, 1, h, C(0x4b5567));
            int lx = x + 2, ly = y + 2, lw = w - 4, lh = h - 2;

            if (s == DoorState.Open)
            {
                g.R(lx, ly, lw, lh, C(0x1b2130));                  // 문 너머 실험실
                g.R(lx, ly + lh - 8, lw, 8, C(0x2e343e));
                g.R(lx + 8, ly + 9, 9, 2, lab); g.R(lx + 10, ly + 11, 2, 18, C(0x9aa5b1)); g.R(lx + 15, ly + 11, 2, 18, C(0x9aa5b1));
                g.R(lx, ly, lw, 1, ink);
                g.OR(lx, ly - 1, 5, lh + 1, C(0x9aa5b1)); g.R(lx, ly - 1, 1, lh + 1, C(0xcfd6dc)); g.R(lx + 2, ly + 20, 2, 3, ink);   // 젖혀진 문짝
                g.R(lx + 2, ly + 16, 3, 2, lab);
                return;
            }

            Color32 face = locked ? C(0x4b5567) : C(0x9aa5b1), hi = locked ? C(0x5a6578) : C(0xcfd6dc), shade = locked ? C(0x3a4250) : C(0x8d99a6);
            g.R(lx, ly, lw, lh, face); g.R(lx, ly, 1, lh, hi); g.R(lx + lw - 1, ly, 1, lh, shade);
            g.OR(lx + 5, ly + 5, 10, 8, C(0x1f2633)); if (!locked) g.R(lx + 6, ly + 6, 3, 1, C(0x7cc4de));
            g.R(lx, ly + 17, lw, 2, locked ? C(0x3a4250) : lab);  // 실험실 색 띠
            g.R(lx, ly + lh - 4, lw, 3, shade);
            g.R(lx + 15, ly + 23, 3, 2, ink); g.R(lx + 15, ly + 23, 2, 1, locked ? C(0x8d99a6) : C(0xe9edf0));
            if (locked)
            {
                int cx = lx + 8, cy = ly + 26;   // 자물쇠
                g.R(cx - 2, cy - 5, 4, 1, ink); g.R(cx - 3, cy - 4, 1, 3, ink); g.R(cx + 2, cy - 4, 1, 3, ink);
                g.OR(cx - 4, cy - 1, 8, 6, C(0xe24b4a)); g.R(cx - 4, cy - 1, 8, 1, C(0xf09595)); g.R(cx - 1, cy + 1, 2, 2, ink);
            }
        }

        // ---------- 팩스: 대기 · 울림(2프레임) · 받은 요청서가 나옴 ----------

        static void PaintFax(PixelLayer g, FaxState s, int frame)
        {
            var ink = PixelLayer.Ink;
            var ring = s == FaxState.Ring;
            var odd = frame != 0;
            int x = Fax.x + (ring ? (odd ? 1 : -1) : 0), y = Fax.y;

            g.OR(x + 12, y + 4, 11, 4, C(0x8d99a6));                                     // 종이 받침
            g.OR(x + 14, y + 1, 7, 3, C(0xedf1f3)); g.R(x + 15, y + 2, 4, 1, C(0x9aa5b1));  // 꽂힌 빈 종이
            g.OR(x, y + 8, 24, 12, C(0xc9d1d9)); g.R(x, y + 8, 24, 1, C(0xeef2f5)); g.R(x, y + 18, 24, 2, C(0x9aa5b1));
            g.R(x + 2, y + 8, 7, 1, C(0x9aa5b1));
            var hy = y + 5 - (ring && odd ? 1 : 0);                                      // 수화기 (울리면 들썩)
            g.OR(x + 1, hy, 9, 3, C(0x353d45)); g.R(x + 2, hy, 3, 1, C(0x5a6578));
            g.R(x + 1, y + 11, 1, 5, C(0x353d45));
            g.OR(x + 12, y + 10, 8, 3, C(0x1f2633)); g.R(x + 13, y + 11, ring ? 6 : 4, 1, C(0x7cc4de));
            for (var i = 0; i < 4; i++) g.R(x + 3 + i * 2, y + 12, 1, 1, C(0x5a6578));
            g.R(x + 21, y + 11, 1, 1, s == FaxState.Glow ? Acc : ring && odd ? C(0xe24b4a) : C(0x5a6578));
            g.R(x + 2, y + 16, 12, 1, ink);                                               // 종이 나오는 곳

            if (s == FaxState.Glow)                                                       // 받은 요청서가 나와 있다
            {
                g.OR(x - 5, y + 15, 10, 2, C(0xedf1f3)); g.R(x - 4, y + 15, 5, 1, C(0x3d7dff)); g.R(x - 5, y + 17, 2, 1, C(0xedf1f3));
            }
            if (ring)                                                                     // 울림 표시, 프레임마다 1도트 바깥으로
            {
                var k = odd ? 1 : 0;
                foreach (var (sx, d) in new[] { (Fax.x - 3, -1), (Fax.x + Fax.width + 2, 1) })
                {
                    g.R(sx + d * k, y + 4, 1, 3, Acc);
                    g.R(sx + d * (k + 2), y + 3, 1, 5, Acc);
                }
            }
        }

        // ---------- 책상과 받은 요청서 (모니터·머그·서류함 포함). tag: 요청서 꼬리표 색 = 그 요청서의 실험실 색 ----------

        static void PaintDesk(PixelLayer g, bool paper, Color32 tag)
        {
            var ink = PixelLayer.Ink;
            var x = Desk.x;
            g.OR(x + 4, 95, 18, 12, C(0x353d45)); g.R(x + 6, 97, 14, 8, C(0x1f2633));     // 모니터
            g.R(x + 7, 98, 8, 1, C(0x7cc4de)); g.R(x + 7, 100, 11, 1, C(0x3d7dff)); g.R(x + 7, 102, 6, 1, C(0x7cc4de));
            g.R(x + 11, 107, 4, 2, C(0x353d45)); g.R(x + 9, 109, 8, 1, ink);
            g.OR(x + 25, 105, 4, 5, C(0xeef2f5)); g.R(x + 29, 106, 1, 2, ink); g.R(x + 25, 105, 4, 1, C(0x7a5531));   // 머그
            g.OR(x, 110, 50, 4, C(0x8a6640)); g.R(x, 110, 50, 1, C(0xa57d4f));          // 상판
            g.OR(x + 3, 114, 3, 20, C(0x7a5531));
            g.OR(x + 31, 114, 17, 20, C(0x7a5531));
            foreach (var dy in new[] { 116, 125 }) { g.R(x + 33, dy, 13, 7, C(0x8a6640)); g.R(x + 37, dy + 3, 5, 1, C(0xcf9d62)); }
            if (paper)                                                                    // 서류함에 꽂힌 요청서
            {
                g.OR(x + 34, 99, 10, 9, C(0xedf1f3));
                g.R(x + 35, 101, 5, 1, C(0x3d7dff)); g.R(x + 35, 103, 7, 1, C(0x9aa5b1)); g.R(x + 35, 105, 5, 1, C(0x9aa5b1));
                g.R(x + 42, 99, 2, 3, tag);
            }
            g.OR(x + 32, 106, 14, 4, C(0x9aa5b1)); g.R(x + 32, 106, 14, 1, C(0xcfd6dc)); g.R(x + 32, 109, 14, 1, C(0x5a6578));   // 서류함
        }
    }
}
