using UnityEngine;

namespace Jodal.PressLab
{
    // 독립 화면의 공통 배경과 상점 아이콘, S05 엘리베이터와 S06 기쁨 자세를 그린다.
    public sealed partial class Day2D : MonoBehaviour
    {
        public enum Pose { None, Departure, Joy }

        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;
        public const int FloorY = 134;
        const int WorkerX = 52;                 // 직원 가운데 x: A4 상자(1080p 기준 x 580~1340) 왼쪽 빈 바닥
        public const int IconW = 28, IconH = 24;
        static readonly RectInt WorkerBox = new RectInt(28, 77, 52, 63);     // 직원 층 (두 자세와 걷기 칸 모두 이 안에 든다)

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);
        static readonly Color32 Ink = PixelLayer.Ink, Acc = PixelLayer.Hex(0xf2c94c);

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)
        [SerializeField] Texture2D worker;     // S06 실험실 복장 대기 한 칸
        [SerializeField] Texture2D emoteArt;   // S06 실험실 복장 기쁨 1 · 2
        [SerializeField] Texture2D dari;       // 디자이너 3칸 시트 또는 보통 한 칸
        const int DariX = 80, DariW = 26, DariJoy = 2;
        [SerializeField] Texture2D[] iconArts;  // icon_shop_tests · _ai · _drop · _heat 28×24 (Gear 순서). 없으면 코드 아이콘

        PixelLayer commonRoom, dariLayer;
        PixelLayer[] joy;
        DotSheet dariS;
        float showT;
        readonly PixelLayer[] icons = new PixelLayer[4];
        Sprite[] poor, soon;
        Texture2D[] made;
        bool built;
        Pose pose;

        // 장비 아이콘 (Gear 순서): 보통 · 돈 모자람(채도 40%, 밝기 75%) · 준비 중(회색, 밝기 50%)
        public Sprite Icon(Gear g) => icons[(int)g].Sprite;
        public Sprite IconPoor(Gear g) => poor[(int)g];
        public Sprite IconSoon(Gear g) => soon[(int)g];

        void Awake() => Build();

        void OnDestroy()
        {
            if (made == null) return;
            foreach (var t in made) if (t != null) Destroy(t);
        }

        public void Build()
        {
            if (built) return;
            built = true;
            commonRoom = PixelLayer.Create("Day Background", transform, 0, 0, W, H, 0, material);
            PaintRoom(commonRoom);
            commonRoom.Apply();

            var sheet = DotSheet.Of(worker);
            var emoteS = WorkerSprite.Sheet(emoteArt, WorkerEmote.Count);
            joy = new PixelLayer[emoteS != null ? 2 : 1];
            for (var i = 0; i < joy.Length; i++)
            {
                joy[i] = PixelLayer.Create($"Worker Joy {i + 1}", transform, WorkerBox.x, WorkerBox.y, WorkerBox.width, WorkerBox.height, 1, material);
                if (emoteS != null) PaintWorkerJoyArt(joy[i], emoteS, sheet, WorkerX, i == 0 ? WorkerEmote.Joy1 : WorkerEmote.Joy2);
                else if (sheet != null) PaintWorkerJoySprite(joy[i], sheet, WorkerX);
                else PaintWorkerJoy(joy[i], WorkerX);
                joy[i].Apply();
            }

            dariS = dari != null && dari.width % DariW == 0 ? DotSheet.Of(dari, dari.width / DariW) : DotSheet.Of(dari);
            if (dariS != null)
            {
                // 발 맨 아랫줄(43)이 직원 발과 같은 줄(바닥 − 1)에, 그림자는 바닥 두 줄 (Narumi2D 와 같다)
                int dx = DariX - dariS.FrameW / 2, dy = FloorY - 1 - 43;
                dariLayer = PixelLayer.Create("Dari", transform, dx, dy, dariS.FrameW, dariS.H, 1, material);
                PaintDari();
            }

            string[] names = { "Icon Tests", "Icon AI", "Icon Drop", "Icon Heat" };
            System.Action<PixelLayer>[] paint = { PaintIconTest, PaintIconAi, PaintIconDrop, PaintIconHeat };
            poor = new Sprite[icons.Length];
            soon = new Sprite[icons.Length];
            made = new Texture2D[icons.Length * 2];
            for (var i = 0; i < icons.Length; i++)
            {
                icons[i] = PixelLayer.Create(names[i], transform, 0, 0, IconW, IconH, 0, material);
                var art = iconArts != null && i < iconArts.Length && iconArts[i] != null && iconArts[i].width == IconW && iconArts[i].height == IconH
                    ? DotSheet.Of(iconArts[i]) : null;
                if (art != null) icons[i].Blit(art, 0, 0, 0);       // 디자이너 아이콘 (T-058)
                else paint[i](icons[i]);
                icons[i].Apply();
                icons[i].Renderer.enabled = false;
                poor[i] = Filtered(icons[i].Texture, 0.6f, 0.75f, out made[i * 2]);
                soon[i] = Filtered(icons[i].Texture, 1f, 0.5f, out made[i * 2 + 1]);
            }
            Show(Pose.None);
        }

        public void Show(Pose p, int rank = 0)
        {
            pose = p;
            showT = 0;
            commonRoom.Renderer.enabled = p == Pose.None;
            if (endingOffice != null) endingOffice.Renderer.enabled = false;
            if (liftStage != null) liftStage.SetActive(false);
            if (p == Pose.Joy) ShowEndingOffice(rank);
            else if (p == Pose.Departure) ShowDeparture();
            ShowJoy(0);
            if (dariLayer != null) dariLayer.Renderer.enabled = p == Pose.Joy;
        }

        void ShowJoy(int cel)
        {
            for (var i = 0; i < joy.Length; i++) joy[i].Renderer.enabled = pose == Pose.Joy && i == cel;
        }

        void PaintDari()
        {
            var cel = dariS.Frames >= 3 ? DariJoy : 0;
            dariLayer.R(DariX - 9, FloorY, 18, 2, C(0x000000, 0.35f));
            dariLayer.Blit(dariS, cel, DariX - dariS.FrameW / 2, FloorY - 1 - 43);
            dariLayer.Apply();
        }

        void Update()
        {
            if (pose == Pose.Departure) DrawDeparture((float)(Time.unscaledTimeAsDouble - departureStart));
            else if (pose == Pose.Joy && joy.Length > 1)
            {
                showT += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
                ShowJoy(WorkerEmote.Alternate(showT, WorkerEmote.JoyBeat, 0, 1));
            }
        }

        // CSS grayscale(gray) brightness(bright) 와 같게 흐리게 한 사본
        static Sprite Filtered(Texture2D src, float gray, float bright, out Texture2D tex)
        {
            var px = src.GetPixels32();
            for (var i = 0; i < px.Length; i++)
            {
                var c = px[i];
                var l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                px[i] = new Color32(Mix(c.r, l, gray, bright), Mix(c.g, l, gray, bright), Mix(c.b, l, gray, bright), c.a);
            }
            tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = src.name + " Dim" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, src.width, src.height), new Vector2(0, 1), 1, 0, SpriteMeshType.FullRect);
        }

        static byte Mix(byte c, float l, float gray, float bright) => (byte)Mathf.Clamp(Mathf.Round(Mathf.Lerp(c, l, gray) * bright), 0, 255);

        // ---------- 방 배경: 압착실·사무실과 같은 벽·바닥 틀, 소품 없이. 위에 --bg 70% 를 덮는다 (시안 drawRoomBg + DIM) ----------

        static void PaintRoom(PixelLayer g)
        {
            g.R(0, 0, W, FloorY, C(0x273041));
            g.R(0, 0, W, 4, C(0x1b2130));
            foreach (var lx in new[] { 64, 172, 276 }) { g.R(lx - 14, 4, 28, 3, C(0x3d475a)); g.R(lx - 12, 7, 24, 2, C(0xf1efd2)); }
            for (var x = 0; x < W; x += 32) { g.R(x, 9, 1, 103, C(0x212938)); g.R(x + 1, 9, 1, 103, C(0x303b50)); }
            g.R(0, 54, W, 1, C(0x212938)); g.R(0, 55, W, 1, C(0x303b50));
            g.R(0, 112, W, 22, C(0x1f2633)); g.R(0, 112, W, 2, C(0x3a4559));
            g.R(0, FloorY, W, H - FloorY, C(0x3a4250)); g.R(0, FloorY, W, 2, C(0x4b5567));
            for (var x = 14; x < W; x += 28) g.R(x, FloorY + 2, 1, H - FloorY - 2, C(0x333a47));
            g.R(0, 158, W, 1, C(0x333a47));
            g.R(0, 0, W, H, C(0x141821, 0.7f));
        }

        // ---------- 직원: 아티팩트의 도트 직원. 얼굴은 아티팩트 face() 의 sad·joy 그대로 (Worker2D 와 같은 색) ----------

        static void Legs(PixelLayer g, int wx, int shadowW)
        {
            g.R(wx - shadowW / 2f, FloorY, shadowW, 2, C(0x000000, 0.35f));
            int backLegX = wx - 6, frontLegX = wx + 1, legTop = FloorY - 8;
            g.OR(backLegX, legTop, 4, FloorY - legTop, C(0x39465a)); g.OR(frontLegX, legTop, 4, FloorY - legTop, C(0x39465a));
            g.R(backLegX - 1, FloorY - 2, 5, 2, C(0x15181d)); g.R(frontLegX, FloorY - 2, 5, 2, C(0x15181d));
        }

        static void BodyHead(PixelLayer g, int bx, int by, int hx, int hy)
        {
            g.OR(bx, by, 12, 11, C(0xf4f6f8)); g.R(bx + 5, by, 2, 7, C(0x2f6fb5)); g.R(bx + 5, by + 7, 2, 1, C(0x244f86)); g.R(bx + 1, by + 4, 2, 3, C(0x3d7dff)); g.R(bx, by + 9, 12, 1, C(0x2b3240));
            g.OR(hx, hy, 16, 13, C(0xf6d3b3));
            g.R(hx, hy, 16, 3, C(0x4a3426)); g.R(hx, hy + 3, 2, 4, C(0x4a3426)); g.R(hx + 14, hy + 3, 2, 4, C(0x4a3426));
        }

        static void Helmet(PixelLayer g, int hx, int hy)
        {
            g.OR(hx, hy - 4, 16, 4, C(0xf2c94c)); g.R(hx + 3, hy - 3, 4, 1, C(0xfbe29a)); g.R(hx + 7, hy - 4, 2, 4, C(0xe2b33a)); g.OR(hx - 2, hy, 20, 1, C(0xd4a72c));
        }

        static void Arm(PixelLayer g, Vector2Int a, Vector2Int b, Color32 sleeve)
        {
            g.Thick(a.x, a.y, b.x, b.y, 4, Ink); g.Thick(a.x, a.y, b.x, b.y, 2, sleeve);
        }

        // S06: 기쁨 자세 (아티팩트 pose 'joy' 의 한 장 + 음표 말풍선)
        static void PaintWorkerJoy(PixelLayer g, int wx)
        {
            int by = FloorY - 19, bx = wx - 6, hx = bx - 2, hy = by - 13;
            Legs(g, wx, 18);
            var h1 = new Vector2Int(bx - 3, by - 7);
            var h2 = new Vector2Int(bx + 15, by - 7);
            Arm(g, new Vector2Int(bx + 2, by + 2), h1, C(0xdfe4e8));
            BodyHead(g, bx, by, hx, hy);
            int ex1 = hx + 4, ex2 = hx + 10, ey = hy + 6;      // face 'joy'
            foreach (var ex in new[] { ex1, ex2 }) { g.R(ex, ey + 1, 1, 1, Ink); g.R(ex + 1, ey, 1, 1, Ink); g.R(ex + 2, ey + 1, 1, 1, Ink); }
            g.R(hx + 6, hy + 9, 4, 2, C(0x9c3f36)); g.R(hx + 7, hy + 9, 2, 1, C(0xffffff));
            g.R(hx + 2, hy + 9, 2, 1, C(0xf2a39a)); g.R(hx + 12, hy + 9, 2, 1, C(0xf2a39a));
            Helmet(g, hx, hy);
            Arm(g, new Vector2Int(bx + 10, by + 2), h2, C(0xf4f6f8));
            g.OR(h1.x - 1, h1.y - 1, 3, 3, C(0xf6d3b3)); g.OR(h2.x - 1, h2.y - 1, 3, 3, C(0xf6d3b3));
            int x = hx + 13, y = hy - 16;       // 음표 말풍선 (아티팩트 bubble 'note')
            g.OR(x, y, 9, 9, C(0xffffff));
            g.R(x + 2, y + 9, 3, 1, C(0xffffff)); g.R(x + 1, y + 9, 1, 1, Ink); g.R(x + 5, y + 9, 1, 1, Ink); g.R(x + 2, y + 10, 3, 1, Ink);
            g.R(x + 5, y + 1, 1, 5, Ink); g.R(x + 6, y + 1, 2, 1, Ink); g.R(x + 3, y + 5, 3, 2, Ink);
        }

        // ---------- 직원: 디자이너 칸 시트 (T-058) ----------

        // S06: 기쁨 칸 (1 주먹 불끈 · 2 만세 — 번갈아 보인다) + 음표 말풍선 (그대로 — 11/17 브레인 결정)
        static void PaintWorkerJoyArt(PixelLayer g, DotSheet emote, DotSheet idle, int wx, int cel)
        {
            int x = wx - WorkerSprite.FootX, y = FloorY - WorkerSprite.Size;
            WorkerSprite.PaintCel(g, emote, cel, x, y);
            Worker2D.SpriteBubble(g, WorkerSprite.Outline(idle), x + WorkerSprite.BubbleAt.x, y + WorkerSprite.BubbleAt.y, false);
        }

        // S06: 대기 그림 + 음표 말풍선 (멈춘 한 장)
        static void PaintWorkerJoySprite(PixelLayer g, DotSheet s, int wx)
        {
            int x = wx - WorkerSprite.FootX, y = FloorY - WorkerSprite.Size;
            WorkerSprite.Paint(g, s, x, y);
            Worker2D.SpriteBubble(g, WorkerSprite.Outline(s), x + WorkerSprite.BubbleAt.x, y + WorkerSprite.BubbleAt.y, false);
        }

        // ---------- 장비 아이콘 (28×24, 아이콘마다 제 층) ----------

        static void PlusBadge(PixelLayer g, int x, int y)
        {
            g.OR(x, y, 7, 7, Acc); g.R(x + 3, y + 1, 1, 5, Ink); g.R(x + 1, y + 3, 5, 1, Ink);
        }

        // 시험 횟수 +1: 레미콘 시료 원기둥 + 노란 더하기 배지
        static void PaintIconTest(PixelLayer g)
        {
            g.OR(4, 21, 18, 2, C(0x9aa5b1)); g.R(4, 21, 18, 1, C(0xcfd6dc));
            g.OR(8, 5, 10, 16, C(0xc4c6c3)); g.R(9, 5, 8, 2, C(0xdcdedb)); g.R(9, 7, 2, 14, C(0xd7d9d6)); g.R(15, 7, 2, 14, C(0xa9aca7));
            foreach (var p in new[] { new Vector2Int(12, 9), new Vector2Int(14, 13), new Vector2Int(11, 16), new Vector2Int(13, 18), new Vector2Int(12, 12) })
                g.R(p.x, p.y, 1, 1, C(0x9fa39d));
            PlusBadge(g, 19, 1);
        }

        // AI 분석기: 업체 서류 목록이 뜬 모니터, 한 줄이 노랗게 + 돋보기
        static void PaintIconAi(PixelLayer g)
        {
            g.OR(2, 2, 19, 14, C(0x353d45)); g.R(4, 4, 15, 10, C(0x1f2633));
            g.R(5, 5, 9, 1, C(0x7cc4de)); g.R(5, 7, 12, 1, C(0x7cc4de));
            g.R(4, 9, 15, 2, C(0xf2c94c, 0.35f)); g.R(5, 9, 11, 1, Acc);
            g.R(5, 12, 7, 1, C(0x7cc4de));
            g.R(10, 16, 3, 3, C(0x353d45)); g.R(7, 19, 9, 1, Ink);
            g.Thick(21, 16, 26, 21, 4, Ink); g.Thick(21, 16, 26, 21, 2, C(0x5a6578));
            g.Disc(19, 14, 5, Ink); g.Disc(19, 14, 4, C(0x9aa5b1)); g.Disc(19, 14, 3, C(0x7cc4de)); g.R(17, 12, 2, 1, C(0xeef1f2));
            g.R(16, 14, 6, 1, Acc);
        }

        // 낙하 시험대: 기둥 둘 + 낙하실 색 가로보 + 추 + 안전모 시료
        static void PaintIconDrop(PixelLayer g)
        {
            g.OR(2, 21, 24, 2, C(0x2e343e)); for (var x = 3; x < 26; x += 4) g.R(x, 22, 2, 1, C(0xe9b51a));
            g.OR(4, 4, 2, 17, C(0xc9d1d9)); g.OR(22, 4, 2, 17, C(0xc9d1d9)); g.R(4, 4, 1, 17, C(0xeef2f5)); g.R(22, 4, 1, 17, C(0xeef2f5));
            g.OR(2, 2, 24, 3, C(0x3fa39a)); g.R(2, 2, 24, 1, C(0x6cc7bd));
            g.R(13, 5, 2, 4, C(0x9aa5b1));
            g.OR(10, 9, 8, 5, C(0x353d45)); g.R(10, 9, 8, 1, C(0x5a6578));
            g.R(8, 15, 1, 2, C(0x6cc7bd)); g.R(19, 15, 1, 2, C(0x6cc7bd));
            g.R(11, 16, 6, 1, Ink); g.R(10, 17, 8, 1, Ink); g.R(9, 18, 10, 3, Ink);
            g.R(11, 17, 6, 1, C(0xf2c94c)); g.R(10, 18, 8, 2, C(0xf2c94c)); g.R(12, 17, 2, 1, C(0xfbe29a)); g.R(8, 20, 12, 1, C(0xd4a72c));
        }

        // 내열 토치: 내열실 색 가스통 + 토치 + 불꽃
        static void PaintIconHeat(PixelLayer g)
        {
            g.OR(3, 10, 8, 12, C(0xd8662f)); g.R(3, 10, 8, 1, C(0xf08a50)); g.R(4, 11, 1, 10, C(0xf08a50)); g.R(3, 15, 8, 2, C(0xedf1f3));
            g.OR(5, 7, 4, 3, C(0x9aa5b1));
            g.Thick(9, 8, 13, 13, 1, C(0x353d45));
            g.Thick(12, 18, 19, 11, 4, Ink); g.Thick(12, 18, 19, 11, 2, C(0x9aa5b1));
            g.OR(19, 9, 3, 3, C(0x5a6578));
            g.Disc(24, 6, 3, C(0xf08a50)); g.Disc(24, 6, 2, C(0xffd36b)); g.R(24, 6, 1, 1, C(0xfff1b8));
            g.R(25, 1, 1, 2, C(0xf08a50)); g.R(22, 2, 1, 1, C(0xffd36b));
        }
    }
}
