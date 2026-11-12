using UnityEngine;

namespace Jodal.PressLab
{
    // R04 내열실 그림 (T-017 · T-030 아트 2차): 내열 시험대 · 방화복 시료와 그을음 · 움직이는 표시 구역 · 조준 표시 · 가스통 · 호스 · 분사구(토치) · 불꽃 · 열화상 화면.
    // 장비 덮개 천은 걷었다 — 장비 없이 이 방에 들어오는 길이 없다 (11/05 사용자 결정, GameDesign 3.7)
    // 디자이너 그림(공간 시안 11/07 · 11/11 넘김 — 아트 2차, 씬 메뉴가 연결)이 있으면: 방 배경(spr_bg_lab_heat — 시험 상자 · 후드 · 주황 가스통 · 열화상 화면 틀)은
    // 실험실 틀(Room/LabRoom)이 찍고, 여기서는 가스 긴급 차단함(spr_heat_gas_shutoff — 누를 수 없는 소품) · 방화복(spr_heat_suit) · 열화상 화면 칸(spr_heat_monitor)을 찍는다.
    // 분사구(토치)는 디자이너가 그리지 않아 개발이 코드로 그렸다 (사용자 11/10 4번): 내열실 주황 손잡이 · 금속 관 · 어두운 분사구 머리, 외곽선 1도트(디자이너 외곽선 색).
    // 구역 · 조준 · 불꽃 · 그을음 · 가스가 떨어질 때 연출 · 가스통 띠(경보 빨강)는 지금 코드 그대로 그림 위에 그린다.
    // 그림이 없으면 시안 Prototypes/screens/R03-R04_labs.html (아티팩트 6판)의 그리기 함수를 옮긴 코드 그림으로 돈다 (좌표는 시안 맨 위의 표, 320×180, 바닥 134).
    // 움직이는 것은 시안처럼 매 프레임 다시 그린다. 벽·바닥·사무실 문·클립보드는 실험실 공통 틀(Room/LabRoom)이 그린다.
    public sealed class HeatBay2D : MonoBehaviour
    {
        public const int FloorY = 134;
        static readonly RectInt CodeSoot = new RectInt(200, 79, 44, 40);     // 그을음 격자 (코드 방화복 상자)

        static readonly Color32 Ink = PixelLayer.Ink;
        static readonly Color32 Lab = PixelLayer.Hex(0xd8662f), LabHi = PixelLayer.Hex(0xf08a50), LabLo = PixelLayer.Hex(0xa84a1f);
        static readonly Color32 Jk = PixelLayer.Hex(0xc9a86a), JkHi = PixelLayer.Hex(0xdcc08a), JkLo = PixelLayer.Hex(0xa88a52);
        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        // ---------- 디자이너 그림 자리 (화면 좌표 = 배경 좌표 − (50, 10)) ----------
        static readonly Vector2Int ArtSuit = new Vector2Int(202, 69);        // 방화복 40×48 (배경 252, 79)
        static readonly Vector2Int ArtMonitor = new Vector2Int(270, 48);     // 열화상 화면 한 칸 36×32 (배경 320, 58)
        static readonly Vector2Int ArtShutoff = new Vector2Int(117, 82);     // 가스 긴급 차단함 40×20 (배경 167, 92 — 디자이너 11/11 넘김)
        static readonly RectInt ArtBand = new RectInt(151, 110, 10, 3);      // 디자이너 가스통의 흰 띠 (배경 201~210, 120~122) — 가스가 떨어지면 빨갛게
        static readonly Vector2 ArtHose = new Vector2(153, 97);              // 가스통 꼭지 왼쪽 (배경 203, 107) — 호스가 여기서 나온다
        static readonly Vector2 ArtHolster = new Vector2(148, 111);          // 가스통 왼쪽 걸이 (배경 197~199, 118~126) — 쉴 때 분사구 손잡이를 꽂는다
        static readonly Color32 Out = PixelLayer.Hex(0x1c1f27);
        static readonly Color32 TorchGrip = PixelLayer.Hex(0xe57a2e), TorchPipe = PixelLayer.Hex(0xcfd1cf), TorchHead = PixelLayer.Hex(0x3a3f4a), TorchTip = PixelLayer.Hex(0x868d96);
        static readonly Color32 HoseC = PixelLayer.Hex(0x3a3f4a);

        [SerializeField] Material material;
        [SerializeField] Texture2D suitArt;      // spr_heat_suit 40×48 (아트 2차 — 씬 메뉴가 연결. 방 배경은 LabRoom 이 찍는다)
        [SerializeField] Texture2D monitorArt;   // spr_heat_monitor 36×32 × 6칸: 꺼짐 · 불 닿는 높이 1(위) ~ 5(아래)
        [SerializeField] Texture2D shutoffArt;   // spr_heat_gas_shutoff 40×20 (디자이너 11/11 넘김)

        PixelLayer props, stand, back, front, monitor;
        DotSheet suitS, monitorS, shutoffS;
        RectInt soot;
        int monitorFrame = -1;
        bool built;

        public Material Material => material;
        public LabFx2D Fx { get; private set; }
        public bool HasArt => suitS != null;
        public float[] SootGrid { get; private set; }
        public Vector2 HoseStart => HasArt ? ArtHose : new Vector2(155, 96);     // 호스가 가스통에서 나오는 자리

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            suitS = DotSheet.Of(suitArt);
            monitorS = DotSheet.Of(monitorArt, 6);
            shutoffS = DotSheet.Of(shutoffArt);
            soot = HasArt ? new RectInt(ArtSuit.x, ArtSuit.y, suitS.W, suitS.H) : CodeSoot;
            SootGrid = new float[soot.width * soot.height];
            if (HasArt)
            {
                if (shutoffS != null)
                {
                    props = PixelLayer.Create("Gas Shutoff", transform, ArtShutoff.x, ArtShutoff.y, shutoffS.W, shutoffS.H, 1, material);
                    props.Blit(shutoffS, 0, ArtShutoff.x, ArtShutoff.y);
                    props.Apply();
                }
                if (monitorS != null) monitor = PixelLayer.Create("Thermal Monitor", transform, ArtMonitor.x, ArtMonitor.y, monitorS.FrameW, monitorS.H, 2, material);
            }
            else
            {
                props = PixelLayer.Create("Props", transform, 115, 5, 205, 140, 1, material);
                PaintProps(props);
                props.Apply();
                stand = PixelLayer.Create("Heat Stand", transform, 196, 68, 52, 68, 2, material);
                PaintStand(stand);
                stand.Apply();
            }
            back = PixelLayer.Create("Jacket", transform, 140, 60, 120, 85, 10, material);
            front = PixelLayer.Create("Flame", transform, 140, 30, 130, 120, 16, material);
            Fx = new LabFx2D(transform, material, FloorY, new RectInt(0, -100, 0, 0))
            {
                // 녹은 방울은 시험 상자 바닥(그림: 배경 246~297 · 136 턱 위 / 코드: 받침 위)에 검게 남는다
                DripGround = HasArt ? (System.Func<float, float>)(x => x >= 196 && x <= 247 ? 125 : FloorY + 1) : x => x >= 200 && x <= 243 ? 127 : FloorY + 1,
            };
            DrawMonitor(0);
        }

        public void ClearSoot()
        {
            if (SootGrid != null) System.Array.Clear(SootGrid, 0, SootGrid.Length);
        }

        // ---------- 고정 그림 (코드 그림일 때만 — 시안 drawLabBg 'heat' · drawHeatStand) ----------

        static void PaintProps(PixelLayer g)
        {
            for (var x = 186; x < 250; x += 8) { g.R(x, FloorY + 4, 4, 3, Lab); g.R(x + 4, FloorY + 4, 4, 3, C(0x16181c)); }
            // 배기 덕트와 후드
            g.OR(214, 9, 16, 49, C(0x3d475a)); g.R(214, 9, 1, 49, C(0x4b5567)); g.R(229, 9, 1, 49, C(0x2e343e));
            foreach (var jy in new[] { 24, 42 }) g.R(214, jy, 16, 1, C(0x2e343e));
            g.OR(204, 58, 36, 5, C(0x5a6578)); g.R(204, 58, 36, 1, C(0x8d99a6));
            g.OR(198, 63, 48, 3, C(0x4b5567)); g.R(198, 63, 48, 1, Lab);
            // 내열판 (그을린 쇠판)
            g.OR(198, 70, 48, 56, C(0x2e343e));
            foreach (var p in new[] { new Vector2Int(200, 72), new Vector2Int(243, 72), new Vector2Int(200, 123), new Vector2Int(243, 123), new Vector2Int(221, 72) }) g.R(p.x, p.y, 1, 1, C(0x5a6578));
            g.R(210, 74, 22, 3, C(0x252a33)); g.R(206, 77, 10, 2, C(0x252a33)); g.R(228, 78, 8, 2, C(0x252a33));
            // 소화기
            g.R(121, 100, 13, 2, C(0x5a6578));
            g.OR(124, 98, 8, 20, C(0xe24b4a)); g.R(125, 99, 2, 18, C(0xf09595)); g.R(125, 104, 6, 5, C(0xedf1f3)); g.R(126, 106, 4, 1, C(0xe24b4a));
            g.OR(125, 94, 6, 3, C(0x353d45)); g.R(126, 92, 5, 1, Ink);
            g.Thick(131, 95, 134, 104, 2, Ink); g.R(133, 104, 2, 2, Ink);
            // 불 경고 표지
            DropBay2D.WarnSign(g, 150, 56);
            g.R(150, 60, 1, 2, Ink); g.R(149, 62, 2, 2, Ink); g.R(149, 64, 3, 2, Ink); g.R(148, 66, 5, 2, Ink);
            DropBay2D.TestChart(g, 278, 54);
            // 캐비닛 (예비 방화복)
            g.OR(268, 92, 36, 42, C(0x4b5567)); g.R(268, 92, 36, 1, C(0x5a6578)); g.R(286, 93, 1, 41, C(0x3a4250));
            g.R(283, 110, 2, 5, C(0x9aa5b1)); g.R(288, 110, 2, 5, C(0x9aa5b1));
            g.R(272, 96, 10, 3, Lab); g.R(291, 96, 10, 3, Lab);
        }

        static void PaintStand(PixelLayer g)
        {
            g.OR(200, 128, 44, FloorY - 128, C(0x2e343e)); for (var x = 202; x < 242; x += 6) g.R(x, 130, 3, 2, Lab);
            g.OR(220, 78, 4, 50, C(0xc9d1d9)); g.R(220, 78, 1, 50, C(0xeef2f5)); g.R(223, 78, 1, 50, C(0x9aa5b1));
            g.OR(206, 76, 32, 2, C(0x9aa5b1)); g.R(206, 76, 32, 1, C(0xcfd6dc));
            g.OR(221, 72, 2, 4, C(0x9aa5b1));
        }

        // ---------- 방화복 모양 ----------
        // 그림일 때는 디자이너 방화복의 그려진 픽셀, 코드 그림일 때는 줄(y)마다 [왼쪽 x, 오른쪽 x] (어깨는 비스듬히 깎고, 소매는 몸통 양옆에 따로)

        static bool Row(int part, int y, out int l, out int r)
        {
            l = r = 0;
            switch (part)
            {
                case 0: if (y < 83 || y > 111) return false; l = y == 83 ? 203 : y == 84 ? 202 : 201; r = 206; return true;    // 왼소매
                case 1: if (y < 83 || y > 111) return false; l = 237; r = y == 83 ? 240 : y == 84 ? 241 : 242; return true;    // 오른소매
                default: if (y < 80 || y > 117) return false; l = y == 80 ? 212 : y == 81 ? 210 : y == 82 ? 208 : 207; r = y == 80 ? 231 : y == 81 ? 233 : y == 82 ? 235 : 236; return true;
            }
        }

        public bool OnJacket(float fx, float fy)
        {
            int x = Mathf.FloorToInt(fx + 0.5f), y = Mathf.FloorToInt(fy + 0.5f);
            if (HasArt) return suitS.At(0, x - ArtSuit.x, y - ArtSuit.y).a > 0;
            for (var p = 0; p < 3; p++) if (Row(p, y, out var l, out var r) && x >= l && x <= r) return true;
            return false;
        }

        void ShapeRows(int part, int oy, Color32 c)
        {
            var g = back;
            for (var y = 78; y <= 119; y++) if (Row(part, y, out var l, out var r)) g.R(l - 1, y - 1 + oy, r - l + 3, 3, Ink);
            for (var y = 78; y <= 119; y++) if (Row(part, y, out var l, out var r)) g.R(l, y + oy, r - l + 1, 1, c);
        }

        // ---------- 매 프레임 ----------

        public void BeginFrame()
        {
            back.Clear();
            front.Clear();
        }

        public void EndFrame()
        {
            Fx.DrawBack(back);
            Fx.DrawFront(front);
            back.Apply();
            front.Apply();
        }

        // 열화상 화면 칸 (그림일 때): 0 꺼짐 · 1(위) ~ 5(아래) 불꽃이 방화복에 닿는 높이. 바뀔 때만 다시 찍는다
        public void DrawMonitor(int frame)
        {
            if (monitor == null || frame == monitorFrame) return;
            monitorFrame = frame;
            monitor.Clear();
            monitor.Blit(monitorS, Mathf.Clamp(frame, 0, monitorS.Frames - 1), ArtMonitor.x, ArtMonitor.y);
            monitor.Apply();
        }

        // 방화복 (pop: 시료가 걸리는 정도 — 위에서 내려와 걸린다)
        public void DrawJacket(float pop)
        {
            if (pop <= 0) return;
            var g = back;
            var oy = -Mathf.FloorToInt((1 - EaseOutBack(Mathf.Min(1, pop))) * 10 + 0.5f);
            if (HasArt) { g.Blit(suitS, 0, ArtSuit.x, ArtSuit.y + oy); return; }
            ShapeRows(0, oy, Jk); ShapeRows(1, oy, Jk);
            g.R(201, 85 + oy, 1, 23, JkHi); g.R(242, 85 + oy, 1, 23, JkLo);
            foreach (var sx in new[] { 201, 237 }) { g.R(sx, 102 + oy, 6, 2, C(0xe9edf0)); g.R(sx, 108 + oy, 6, 4, JkLo); }
            ShapeRows(2, oy, Jk);
            g.R(208, 83 + oy, 2, 34, JkHi); g.R(234, 83 + oy, 2, 34, JkLo);
            g.R(215, 80 + oy, 14, 2, JkLo); g.R(219, 82 + oy, 6, 2, JkLo); g.R(220, 84 + oy, 4, 1, JkLo);     // 깃
            g.R(221, 85 + oy, 2, 32, JkLo);                                                                    // 지퍼
            g.R(207, 106 + oy, 30, 3, C(0xe9edf0)); g.R(207, 106 + oy, 30, 1, C(0xf2c94c)); g.R(207, 108 + oy, 30, 1, C(0xf2c94c));    // 반사띠
            g.OR(209, 111 + oy, 9, 5, JkLo); g.OR(226, 111 + oy, 9, 5, JkLo);                                  // 주머니
        }

        // 그을음과 탄 구멍 (옷 위에서만). hole: 탄 자리 (없으면 holeR 0), ember: 가장자리 불씨, flame: 옷 위 작은 불의 남은 시간
        public void DrawSoot(Vector2Int hole, float holeR, bool ember, float flame, float motion)
        {
            var g = back;
            for (var j = 0; j < soot.height; j++)
            for (var i = 0; i < soot.width; i++)
            {
                int x = soot.x + i, y = soot.y + j;
                if (!OnJacket(x, y)) continue;
                if (holeR > 0)
                {
                    var d = Mathf.Sqrt((x - hole.x) * (x - hole.x) + (y - hole.y) * (y - hole.y));
                    if (d < holeR - 0.5f) { g.R(x, y, 1, 1, C(0x252a33)); continue; }
                    if (d < holeR + 1) { g.R(x, y, 1, 1, ember ? (Random.value < 0.5f * motion ? C(0xffb54a) : C(0xf08a50)) : C(0x3a2e28)); continue; }
                }
                var s = SootGrid[j * soot.width + i];
                if (s > 0.7f) g.R(x, y, 1, 1, C(0x3e3326));
                else if (s > 0.4f) g.R(x, y, 1, 1, C(0x6e5a3a));
                else if (s > 0.15f) g.R(x, y, 1, 1, C(0xa08550));
            }
            if (flame > 0 && holeR > 0)
            {
                foreach (var (ox, k) in new[] { (-3, 0.8f), (0, 1f), (3, 0.7f) })
                {
                    var hgt = Mathf.FloorToInt((3 + Random.value * 3 * motion) * k * Mathf.Min(1, flame / 0.4f) + 0.5f);
                    float fx = hole.x + ox, fy = hole.y - holeR;
                    for (var i = 0; i < hgt; i++) g.R(fx, fy - i, 1, 1, i < hgt / 2f ? C(0xf08a50) : C(0xffd36b));
                }
            }
        }

        // 불꽃이 닿은 자리에 그을음이 쌓인다 (반지름 3도트, 초당 0.9 — 구역 밖은 부르는 쪽이 0.5배로)
        public void AddSoot(float x, float y, float dt)
        {
            const int r = 3;
            for (var j = -r; j <= r; j++)
            for (var i = -r; i <= r; i++)
            {
                int gx = Mathf.FloorToInt(x + 0.5f) + i - soot.x, gy = Mathf.FloorToInt(y + 0.5f) + j - soot.y;
                if (gx < 0 || gy < 0 || gx >= soot.width || gy >= soot.height) continue;
                var d = Mathf.Sqrt(i * i + j * j);
                if (d > r) continue;
                var k = gy * soot.width + gx;
                SootGrid[k] = Mathf.Min(1, SootGrid[k] + 0.9f * dt * (1 - d / (r + 1)) * (1 + Random.value * 0.5f));
            }
        }

        // 움직이는 표시 구역: 12×10 상자. 흰 점선 + 검정 모서리, 불꽃이 들면 흰 실선과 옅은 흰 칠 (노랑은 쓰지 않는다 — 10/30 사용자 "오브젝트 하이라이팅은 다 빼")
        public void DrawZone(Vector2 p, bool on)
        {
            var g = back;
            int x = Mathf.FloorToInt(p.x + 0.5f) - 6, y = Mathf.FloorToInt(p.y + 0.5f) - 5;
            const int w = 12, h = 10;
            var white = C(0xffffff);
            if (on)
            {
                g.R(x, y, w, h, C(0xffffff, 0.2f));
                g.R(x, y, w, 1, white); g.R(x, y + h - 1, w, 1, white); g.R(x, y, 1, h, white); g.R(x + w - 1, y, 1, h, white);
            }
            else
            {
                var dash = C(0xedf1f3);
                for (var i = 0; i < w; i += 3) { g.R(x + i, y, 2, 1, dash); g.R(x + i, y + h - 1, 2, 1, dash); }
                for (var j = 0; j < h; j += 3) { g.R(x, y + j, 1, 2, dash); g.R(x + w - 1, y + j, 1, 2, dash); }
            }
            foreach (var (cx, cy, sx, sy) in new[] { (x - 1, y - 1, 1, 1), (x + w, y - 1, -1, 1), (x - 1, y + h, 1, -1), (x + w, y + h, -1, -1) })
            {
                g.R(Mathf.Min(cx, cx + sx * 3), cy, 4, 1, Ink); g.R(cx, Mathf.Min(cy, cy + sy * 3), 1, 4, Ink);
            }
        }

        // 조준 표시: 지금 겨눈 자리(불꽃 끝이 닿을 곳)에 작은 노란 십자. ▲▼ 에 바로 따라온다
        public void DrawAim(Vector2 p)
        {
            var g = back;
            int x = Mathf.FloorToInt(p.x + 0.5f), y = Mathf.FloorToInt(p.y + 0.5f);
            g.R(x - 2, y - 1, 5, 3, Ink); g.R(x - 1, y - 2, 3, 5, Ink);
            g.R(x - 1, y, 3, 1, C(0xf2c94c)); g.R(x, y - 1, 1, 3, C(0xf2c94c));
        }

        // 가스 호스: 두 점 사이를 처지게 이은 선 (직원 몸 뒤로 지나간다). 그림일 때는 디자이너 외곽선 · 어두운 회색
        public void DrawHose(float x0, float y0, float x1, float y1, float sag)
        {
            var g = back;
            float mx = (x0 + x1) / 2, my = Mathf.Max(y0, y1) + sag;
            for (var pass = 0; pass < 2; pass++)
            {
                float px = x0, py = y0;
                for (var i = 1; i <= 8; i++)
                {
                    var t = i / 8f;
                    float a = (1 - t) * (1 - t), b = 2 * (1 - t) * t, c = t * t;
                    float x = a * x0 + b * mx + c * x1, y = a * y0 + b * my + c * y1;
                    if (pass == 0) g.Thick(px, py, x, y, 3, HasArt ? Out : Ink); else g.Thick(px, py, x, y, 1, HasArt ? HoseC : C(0x353d45));
                    px = x; py = y;
                }
            }
        }

        // 가스통 (withTorch: 분사구가 가스통에 걸려 있다 — 시험 중이 아닐 때). alarm: 가스가 떨어져 띠 · 계기가 빨갛다 (깜빡임은 HeatTest.GasAlarm, 11/06).
        // 그림일 때 가스통은 방 배경에 있고, 띠(경보 빨강)와 걸이에 꽂힌 분사구 · 호스만 그린다
        public void DrawGasTank(bool withTorch, bool alarm = false)
        {
            var g = back;
            var red = C(0xff5543);      // 제어반 실패 빨강(UiKit.Fail)과 같은 색
            if (HasArt)
            {
                if (alarm) g.R(ArtBand.x, ArtBand.y, ArtBand.width, ArtBand.height, red);
                if (!withTorch) return;
                DrawHose(ArtHose.x, ArtHose.y, ArtHolster.x, ArtHolster.y + 3, 2);     // 호스는 손잡이 뒤끝(걸이 안)으로 — 직원이 들 때와 같다
                DrawTorch(g, ArtHolster, -Mathf.PI / 2);
                return;
            }
            g.OR(150, 100, 10, 34, Lab); g.R(150, 100, 10, 1, LabHi); g.R(151, 101, 2, 32, LabHi); g.R(158, 101, 2, 32, LabLo);
            g.R(150, 112, 10, 3, alarm ? red : C(0xedf1f3));
            g.OR(152, 96, 6, 4, C(0x9aa5b1)); g.R(153, 96, 3, 1, C(0xcfd6dc));
            g.Disc(158, 94, 2, Ink); g.Disc(158, 94, 1, alarm ? red : C(0xeef1f2));
            if (!withTorch) return;
            g.R(160, 104, 3, 1, C(0x9aa5b1));
            DrawHose(155, 96, 162, 104, 3);
            g.Thick(162, 104, 162, 110, 4, Ink); g.Thick(162, 110, 162, 122, 3, Ink);
            g.Thick(162, 104, 162, 110, 2, C(0x5a6578)); g.Thick(162, 110, 162, 122, 1, C(0xcfd6dc));
            g.R(161, 122, 2, 2, C(0x353d45));
        }

        // 분사구(토치 — 아트 2차에서 개발이 다시 그림): 앞손(hand)에서 겨눈 방향으로 손잡이(내열실 주황) 손 뒤 3 ~ 앞 3, 금속 관 ~ 10,
        // 분사구 머리(어두운 회색, 끝은 밝은 회색) 10 ~ 13 도트. 외곽선 1도트. 직원 층(그림 좌표)에 몸과 앞팔 사이로 그린다
        public static void DrawTorch(PixelLayer g, Vector2 hand, float ang)
        {
            float ux = Mathf.Cos(ang), uy = Mathf.Sin(ang);
            float bx = hand.x - ux * 3, by = hand.y - uy * 3, mx = hand.x + ux * 3, my = hand.y + uy * 3;
            float px = hand.x + ux * 10, py = hand.y + uy * 10, nx = hand.x + ux * 13, ny = hand.y + uy * 13;
            g.Thick(bx, by, mx, my, 4, Out); g.Thick(mx, my, px, py, 3, Out); g.Thick(px, py, nx, ny, 4, Out);
            g.Thick(bx, by, mx, my, 2, TorchGrip); g.Thick(mx, my, px, py, 1, TorchPipe); g.Thick(px, py, nx, ny, 2, TorchHead);
            g.R(Mathf.FloorToInt(nx + 0.5f), Mathf.FloorToInt(ny + 0.5f), 1, 1, TorchTip);
        }

        // 불꽃: 노즐에서 끝까지 굵어지는 불꽃, 안쪽은 노랑·흰색, 노즐 가까이는 파란 불 (직원 위)
        public void DrawFlame(Vector2 n, Vector2 tip, float motion)
        {
            var g = front;
            float dx = tip.x - n.x, dy = tip.y - n.y, len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 1.5f) return;
            var steps = Mathf.CeilToInt(len / 1.5f);
            var cols = new[] { C(0xf08a50), C(0xffb54a), C(0xffd36b) };
            for (var layer = 0; layer < 3; layer++)
                for (var i = 0; i <= steps; i++)
                {
                    var k = (float)i / steps;
                    var r = Mathf.FloorToInt(0.6f + k * 2.4f + (Random.value - 0.5f) * 1.2f * motion + 0.5f) - layer;
                    if (r < 0) continue;
                    g.Disc(Mathf.FloorToInt(n.x + dx * k + 0.5f), Mathf.FloorToInt(n.y + dy * k + 0.5f), r, cols[layer]);
                }
            g.Thick(n.x, n.y, n.x + dx * 0.85f, n.y + dy * 0.85f, 1, C(0xfff1b8));
            var m = Mathf.Min(1, 4 / len);
            g.Thick(n.x, n.y, n.x + dx * m, n.y + dy * m, 1, C(0x7cc4de));
        }

        // 불씨 (불꽃이 꺼져 있을 때 노즐 끝)
        public void DrawPilot(Vector2 n, Vector2 u, float t)
        {
            var g = front;
            var f = Mathf.FloorToInt(t * 12) % 2;
            g.R(Mathf.FloorToInt(n.x + u.x + 0.5f), Mathf.FloorToInt(n.y + u.y + 0.5f) - 1, 1, 1, C(0x7cc4de));
            g.R(Mathf.FloorToInt(n.x + u.x * 2 + 0.5f), Mathf.FloorToInt(n.y + u.y * 2 + 0.5f) - 1 - f, 1, 1 + f, C(0xf08a50));
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
