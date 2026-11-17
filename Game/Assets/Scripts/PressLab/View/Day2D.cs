using UnityEngine;

namespace Jodal.PressLab
{
    // 하루 앞뒤 독립 화면(S02 아침 브리핑 · S03 하루 정산 · S04 상점 · S05 인사위원회 · S06 엔딩)의 도트 그림:
    // 소품 없는 방 배경(어둡게 덮음), 직원 두 자세(S05 짐 상자를 들고 걸어 나감 · S06 기쁨, 멈춘 한 장), 상점 장비 아이콘 넷.
    // 직원은 디자이너 대기 그림(실험실 복장)에 짐 상자 · 땀 · 음표 · 걷기를 코드로 얹는다 (T-030). 배경은 그대로 코드 그림이다.
    // 디자이너 칸 시트가 있으면 (T-058 — 디자이너 11/14 "다. 캐릭터 · 동작") S05 선 모습 = 표정 "짐 상자" 칸, 걸어 나가기 = 걷기 7차 칸(뒤집음) + 짐 상자 · 땀 덧그림,
    // S06 = 기쁨 1 ↔ 2 칸(음표 말풍선은 그대로), 상점 장비 아이콘 = 디자이너 아이콘 넷.
    // S05 · S06 에는 직원 옆에 달이(디자이너 3칸 — 보통 · 깜빡임 · 기쁨, T-058)가 선다: S05 는 가끔 깜빡이고 S06 엔딩은 기쁨.
    // 하루 앞뒤 화면 시안(Prototypes/screens/S02-S06_day.html)의 그리기 함수를 그대로 옮긴 임시 그림이다. 좌표는 시안 맨 위의 표와 같다 (320×180 도트, 왼쪽 위 원점).
    // 물건마다(직원 자세·아이콘마다) 층을 따로 둔다 — 디자이너 그림이 오면 그 층만 스프라이트로 바꾼다.
    // 아이콘은 방에 그리지 않고 UI(상점 칸)가 그 층의 그림을 쓴다. 돈 모자람·준비 중은 그림을 바꾸지 않고 흐리게 한 사본을 쓴다 (시안 CSS filter).
    public sealed class Day2D : MonoBehaviour
    {
        public enum Pose { None, Box, Joy }

        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;
        public const int FloorY = 134;
        const int WorkerX = 52;                 // 직원 가운데 x: A4 상자(1080p 기준 x 580~1340) 왼쪽 빈 바닥
        public const int IconW = 28, IconH = 24;
        static readonly RectInt WorkerBox = new RectInt(28, 77, 52, 63);     // 직원 층 (두 자세와 걷기 칸 모두 이 안에 든다)

        // S05 걸어 나가기 (GameDesign 3.6, 10/30 사용자 확정, 값은 초기값): 잠깐 선 뒤 왼쪽 화면 밖으로 걷는다.
        // 걷기는 걷는 방 직원(Worker2D)과 같은 G "반쯤 돌아 걷기" + 발먼지 (T-052, WorkerSprite · WorkerWalk) — 왼쪽으로 반쯤 돌아 짐 상자를 든 채 걷는다.
        // 코드 도트 직원(그림 없을 때)은 지금처럼 두 박자 — 다리를 벌렸다 모으고, 벌릴 때 몸이 1도트 올라간다
        const float StandTime = 0.6f;           // 화면이 뜨고 걷기 시작할 때까지
        const float WalkSpeed = 48;             // 도트/초 (방은 72 — 짐을 들어 조금 느리게)
        const float OutX = -70;                 // 여기까지 가면 다 나갔다 (방 둘레 여유 50도트를 넘어, Screens 7장)
        const float StepRate = 8;               // 코드 도트 직원의 걷기 박자 (초당)

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);
        static readonly Color32 Ink = PixelLayer.Ink, Acc = PixelLayer.Hex(0xf2c94c);

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)
        // 직원 대기 그림 (실험실 복장 spr_worker_lab_idle — 씬 메뉴가 연결, T-030). 있으면 그 한 장 + 지금 코드 효과(짐 상자 · 땀 · 음표 · 걷기),
        // 없으면 시안의 코드 도트 직원
        [SerializeField] Texture2D worker;
        // 달이 보통 한 칸 (spr_dari_idle 26×46, 몸 가운데 x 13 · 발 맨 아랫줄 y 43 — 디자이너 11/11 넘김, 아트 적용 2차 2부 · 11/12 사용자 결정).
        // S05 인사위원회 · S06 엔딩에서 직원 오른쪽 바닥(가운데 DariX ⚠ — 통합이 정함, 3층에서 사용자가 본다)에 선다. 움직임 없음 · 그림자는 코드(나르미와 같은 꼴)
        [SerializeField] Texture2D dari;    // 디자이너 3칸 시트 spr_dari_emote 78×46 (보통 · 깜빡임 · 기쁨, T-058) 또는 보통 한 칸 spr_dari_idle
        const int DariX = 80;       // 꼬리가 문서 상자(1080p x 580 = 도트 96.7) 왼쪽 끝에 닿지 않게 (84 에서 상자에 가렸다 — 2층)
        const int DariW = 26, DariIdle = 0, DariBlink = 1, DariJoy = 2;
        const float BlinkEvery = 3.4f, BlinkFor = 0.12f;     // 달이 깜빡임 (나르미와 같은 박자)
        // 디자이너 칸 시트 (T-058, 씬 메뉴가 연결 — 실험실 복장). 없으면 위 대기 그림 + 코드 효과
        [SerializeField] Texture2D walkArt;     // spr_worker_lab_walk 8칸 (걷기 7차)
        [SerializeField] Texture2D emoteArt;    // spr_worker_lab_emote 14칸 (짐 상자 · 기쁨 1 · 2 칸)
        [SerializeField] Texture2D boxArt;      // spr_box_sweat 48×48: 짐 상자 · 땀 · 두 손만 (직원 칸 좌표 그대로 — 걷기 칸 위에 얹는다)
        [SerializeField] Texture2D[] iconArts;  // icon_shop_tests · _ai · _drop · _heat 28×24 (Gear 순서). 없으면 코드 아이콘

        public event System.Action WalkedOut;   // S05 직원이 화면 밖으로 다 나갔다

        PixelLayer dariLayer;
        PixelLayer[] joy;                       // S06 기쁨: 디자이너 칸이면 기쁨 1 · 2 두 장을 번갈아, 아니면 한 장
        DotSheet sheet, walkS, emoteS, boxS, dariS;
        int dariCel = -1;
        float showT;
        // 짐 상자 자세: 선 모습 · 걷기 칸들 (그림: 0 선 모습 + WorkerSprite.CelAt 칸마다 하나 — 왼쪽으로 반쯤 돈 칸, 코드 도트: 선 모습 · 벌림 · 모음)
        PixelLayer[] box;
        Transform boxWalker;
        PixelLayer dustLayer;                               // 발먼지 (바닥 줄 띠, 그림 직원만)
        readonly WorkerWalk boxWalk = new WorkerWalk();
        readonly PixelLayer[] icons = new PixelLayer[4];
        Sprite[] poor, soon;
        Texture2D[] made;
        bool built;
        Pose pose;
        float walkT;
        bool walkedOut;

        public Pose Showing => pose;
        public float BoxX { get; private set; } = WorkerX;     // 짐 상자 직원의 가운데 x (도트)
        public bool HasWalkedOut => walkedOut;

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
            var bg = PixelLayer.Create("Day Background", transform, 0, 0, W, H, 0, material);
            PaintRoom(bg);
            bg.Apply();

            // 짐 상자 직원은 한 부모 아래 세 장을 두고 부모를 옮겨 걷는다 (코드 도트 직원은 왼쪽으로 뒤집는다 — 디자이너 그림은 앞을 봐서 뒤집지 않는다)
            sheet = DotSheet.Of(worker);
            if (sheet != null)
            {
                walkS = WorkerSprite.Sheet(walkArt, WorkerSprite.WalkCels);
                emoteS = WorkerSprite.Sheet(emoteArt, WorkerEmote.Count);
                boxS = boxArt != null && boxArt.width == WorkerSprite.Size && boxArt.height == WorkerSprite.Size ? DotSheet.Of(boxArt) : null;
            }
            boxWalker = new GameObject("Worker Box").transform;
            boxWalker.SetParent(transform, false);
            int[] strides = { 0, 1, -1 };
            box = new PixelLayer[sheet != null ? 1 + WorkerSprite.CelCount : strides.Length];
            for (var i = 0; i < box.Length; i++)
            {
                var name = i == 0 ? "Stand" : sheet != null ? $"Cel {i - 1}" : i == 1 ? "Step Out" : "Step In";
                box[i] = PixelLayer.Create($"Worker Box {name}", boxWalker, WorkerBox.x, WorkerBox.y, WorkerBox.width, WorkerBox.height, 1, material);
                if (sheet != null) PaintWorkerBoxArt(box[i], WorkerX, i - 1);
                else PaintWorkerBox(box[i], WorkerX, strides[i]);
                box[i].Apply();
            }
            if (sheet != null)
                dustLayer = PixelLayer.Create("Worker Dust", transform, 0, FloorY - 8, W, 10, 2, material);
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
                PaintDari(DariIdle);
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

        // 그 화면의 직원 자세 (S05 짐 상자 — 잠깐 선 뒤 걸어 나간다, S06 기쁨, 나머지는 없음)
        public void Show(Pose p)
        {
            pose = p;
            walkT = 0;
            showT = 0;
            walkedOut = false;
            boxWalk.Reset();
            DrawDust();
            PlaceBox(WorkerX, 0, false);
            ShowJoy(0);
            if (dariLayer != null)
            {
                dariLayer.Renderer.enabled = p != Pose.None;     // S05 · S06 에만
                PaintDari(p == Pose.Joy ? DariJoy : DariIdle);
            }
        }

        void ShowJoy(int k)
        {
            for (var i = 0; i < joy.Length; i++) joy[i].Renderer.enabled = pose == Pose.Joy && i == k;
        }

        // 달이 한 칸을 찍는다 (칸이 바뀔 때만). 3칸 시트가 아니면 늘 보통 한 칸
        void PaintDari(int cel)
        {
            if (dariLayer == null) return;
            cel = dariS.Frames >= 3 ? cel : 0;
            if (cel == dariCel) return;
            dariCel = cel;
            dariLayer.Clear();
            dariLayer.R(DariX - 9, FloorY, 18, 2, C(0x000000, 0.35f));
            dariLayer.Blit(dariS, cel, DariX - dariS.FrameW / 2, FloorY - 1 - 43);
            dariLayer.Apply();
        }

        void Update()
        {
            if (pose == Pose.None) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            showT += dt;
            // S06 기쁨 1 ↔ 2 (디자이너 칸) · 달이: S05 는 가끔 깜빡이고 S06 엔딩은 기쁨
            if (pose == Pose.Joy && joy.Length > 1) ShowJoy(WorkerEmote.Alternate(showT, WorkerEmote.JoyBeat, 0, 1));
            PaintDari(pose == Pose.Joy ? DariJoy : showT % BlinkEvery > BlinkEvery - BlinkFor ? DariBlink : DariIdle);
            if (pose != Pose.Box || walkedOut) return;
            walkT += dt;
            var walk = walkT - StandTime;
            if (walk <= 0) return;
            var x = WorkerX - walk * WalkSpeed;
            if (x <= OutX)
            {
                walkedOut = true;
                foreach (var b in box) b.Renderer.enabled = false;
                boxWalk.Reset();
                DrawDust();
                WalkedOut?.Invoke();
                return;
            }
            if (sheet != null)
            {
                // 걷는 방 직원과 같은 칸: 돌아보기 → 걷기 4칸 되풀이 (왼쪽으로 반쯤 돈 칸) + 발먼지
                boxWalk.Tick(Mathf.Min(dt, walk), true, true, true, x, FloorY - 1);
                PlaceBox(x, 1 + boxWalk.Index, false);
                DrawDust();
            }
            else PlaceBox(x, Mathf.FloorToInt(walk * StepRate) % 2 == 0 ? 1 : 2, true);
        }

        void DrawDust()
        {
            if (dustLayer == null) return;
            dustLayer.Clear();
            boxWalk.DrawDust(dustLayer, 0);
            dustLayer.Apply();
        }

        // 짐 상자 직원을 가운데 x 에 frame(0 선 모습 · 1 벌림 · 2 모음)으로 놓는다. faceLeft 면 좌우를 뒤집는다 (그림은 WorkerX 에 오른쪽을 보고 그려져 있다)
        void PlaceBox(float x, int frame, bool faceLeft)
        {
            var cx = Mathf.Round(x);
            BoxX = cx;
            boxWalker.localPosition = new Vector3(faceLeft ? cx + WorkerX : cx - WorkerX, 0, 0);
            boxWalker.localScale = new Vector3(faceLeft ? -1 : 1, 1, 1);
            for (var i = 0; i < box.Length; i++) box[i].Renderer.enabled = pose == Pose.Box && i == frame;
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

        // stride: 걷기 박자 (1 벌림 · −1 모음 · 0 섬), bob: 몸이 올라간 만큼 (Worker2D 걷기와 같다)
        static void Legs(PixelLayer g, int wx, int shadowW, int stride = 0, int bob = 0)
        {
            g.R(wx - shadowW / 2f, FloorY, shadowW, 2, C(0x000000, 0.35f));
            int backLegX = wx - 6 - stride, frontLegX = wx + 1 + stride, legTop = FloorY - 8 + bob;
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

        // S05: 짐 상자를 허리에 들고 선 모습 (좌절 얼굴 + 땀 한 방울). stride 는 걷기 박자 (1 벌림 · −1 모음 · 0 섬) — 벌릴 때 다리 위가 모두 1도트 올라간다
        static void PaintWorkerBox(PixelLayer g, int wx, int stride)
        {
            var bob = stride > 0 ? -1 : 0;
            int by = FloorY - 19 + 1 + bob, bx = wx - 6, hx = bx - 2, hy = by - 13 + 1;
            Legs(g, wx, 26, stride, bob);
            BodyHead(g, bx, by, hx, hy);
            int ex1 = hx + 4, ex2 = hx + 10, ey = hy + 6;      // face 'sad'
            foreach (var ex in new[] { ex1, ex2 }) g.R(ex, ey + 1, 2, 1, Ink);
            g.R(hx + 3, hy + 4, 2, 1, Ink); g.R(hx + 11, hy + 4, 2, 1, Ink);
            g.R(hx + 6, hy + 11, 1, 1, Ink); g.R(hx + 7, hy + 10, 2, 1, Ink); g.R(hx + 9, hy + 11, 1, 1, Ink);
            g.R(hx + 2, hy + 3, 12, 2, C(0x5a78c8, 0.35f));
            g.R(hx + 2, hy + 9, 2, 1, C(0xf2a39a)); g.R(hx + 12, hy + 9, 2, 1, C(0xf2a39a));
            Helmet(g, hx, hy);
            g.R(hx + 17, hy + 4, 1, 2, C(0x7cc4de));      // 땀 한 방울

            // 상자 (아티팩트 목재 보관함 색) 22×9 와 삐져나온 짐: 화분 · 명패. 짐은 두 팔 사이(상자 가운데)에만 둔다
            int kx = bx - 5, ky = by + 6, kw = 22, kh = 9;
            var leaves = new[] { new Vector2Int(kx + 6, ky - 4), new Vector2Int(kx + 9, ky - 5), new Vector2Int(kx + 11, ky - 3) };
            foreach (var l in leaves) g.Thick(kx + 9, ky + 1, l.x, l.y, 4, Ink);
            for (var i = 0; i < leaves.Length; i++) g.Thick(kx + 9, ky + 1, leaves[i].x, leaves[i].y, 2, i == 1 ? C(0x79c27a) : C(0x4f9a5a));
            g.OR(kx + 12, ky - 3, 5, 3, C(0x1b1f28)); g.R(kx + 13, ky - 2, 3, 1, Acc);
            g.OR(kx, ky, kw, kh, C(0xc28f55));
            g.R(kx, ky, kw, 2, C(0xa9733f)); g.R(kx, ky + 2, kw, 1, C(0xcf9d62));
            g.R(kx + 9, ky + 3, 4, kh - 3, C(0xcf9d62));
            g.R(kx + 14, ky + 4, 6, 3, C(0xedf1f3)); g.R(kx + 15, ky + 5, 4, 1, C(0x9aa5b1));

            // 팔은 상자 위로: 양손이 상자 옆을 잡는다
            var h1 = new Vector2Int(kx, ky + 4);
            var h2 = new Vector2Int(kx + kw - 1, ky + 4);
            Arm(g, new Vector2Int(bx + 2, by + 2), h1, C(0xdfe4e8));
            Arm(g, new Vector2Int(bx + 10, by + 2), h2, C(0xf4f6f8));
            g.OR(h1.x - 1, h1.y - 1, 3, 3, C(0xf6d3b3)); g.OR(h2.x - 1, h2.y - 1, 3, 3, C(0xf6d3b3));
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

        // ---------- 직원: 디자이너 대기 그림 + 지금 코드 효과 (T-030, 11/05 사용자 결정 2 — 표정 · 동작 그림이 오기 전까지) ----------

        static readonly Color32 SweatDrop = PixelLayer.Hex(0x8cc4e8);      // 팔레트 v2

        // S05: 대기 그림 앞 허리에 짐 상자(지금 코드 그림)를 들고, 두 손은 상자 옆. 땀 한 방울.
        // cel: −1 섬(앞모습), 아니면 걷기 칸 WorkerSprite.CelAt(cel) — 왼쪽으로 가므로 반쯤 돈 칸을 뒤집는다. 상자 · 손 · 땀은 뒤집지 않고 몸과 같이 오르내린다
        static void PaintWorkerBoxSprite(PixelLayer g, DotSheet s, int wx, int cel)
        {
            int x = wx - WorkerSprite.FootX, y = FloorY - WorkerSprite.Size, bob = 0;
            var ink = WorkerSprite.Outline(s);
            if (cel < 0) WorkerSprite.Paint(g, s, x, y);
            else
            {
                var c = WorkerSprite.CelAt(cel);
                WorkerSprite.Paint(g, WorkerSprite.TurnBase(s, c.Turn), x, y, c, 0, false, true);
                bob = c.Bob;
            }
            g.R(x + WorkerSprite.SweatRx, y + WorkerSprite.SweatY + 2 + bob, 1, 2, SweatDrop);

            // 상자 22×9 (아티팩트 목재 보관함 색) 와 삐져나온 짐: 화분 · 명패. 손이 있는 줄(허리 앞)
            int kx = wx - 11, ky = y + 36 + bob, kw = 22, kh = 9;
            var leaves = new[] { new Vector2Int(kx + 6, ky - 4), new Vector2Int(kx + 9, ky - 5), new Vector2Int(kx + 11, ky - 3) };
            foreach (var l in leaves) g.Thick(kx + 9, ky + 1, l.x, l.y, 4, ink);
            for (var i = 0; i < leaves.Length; i++) g.Thick(kx + 9, ky + 1, leaves[i].x, leaves[i].y, 2, i == 1 ? C(0x79c27a) : C(0x4f9a5a));
            g.OR(kx + 12, ky - 3, 5, 3, C(0x1b1f28)); g.R(kx + 13, ky - 2, 3, 1, Acc);
            g.R(kx - 1, ky - 1, kw + 2, kh + 2, ink); g.R(kx, ky, kw, kh, C(0xc28f55));
            g.R(kx, ky, kw, 2, C(0xa9733f)); g.R(kx, ky + 2, kw, 1, C(0xcf9d62));
            g.R(kx + 9, ky + 3, 4, kh - 3, C(0xcf9d62));
            g.R(kx + 14, ky + 4, 6, 3, C(0xedf1f3)); g.R(kx + 15, ky + 5, 4, 1, C(0x9aa5b1));
            WorkerSprite.Hand(g, s, new Vector2Int(kx, ky + 4));
            WorkerSprite.Hand(g, s, new Vector2Int(kx + kw - 1, ky + 4));
        }

        // ---------- 직원: 디자이너 칸 시트 (T-058) ----------

        // S05: cel −1 섬 = 표정 "짐 상자" 칸 (좌절 얼굴 · 상자 · 땀). 걷기 칸이면 걷기 7차 칸을 뒤집어(왼쪽으로 간다) 찍고 짐 상자 · 땀 덧그림을 얹는다 —
        // 덧그림은 뒤집지 않고(상자 앞면이 선 모습과 같게) 걷기 칸의 몸 높이만큼 같이 오르내린다. 시트가 없으면 대기 그림 + 코드 상자
        void PaintWorkerBoxArt(PixelLayer g, int wx, int cel)
        {
            int x = wx - WorkerSprite.FootX, y = FloorY - WorkerSprite.Size;
            if (cel < 0 && emoteS != null) WorkerSprite.PaintCel(g, emoteS, WorkerEmote.Box, x, y);
            else if (cel >= 0 && walkS != null && boxS != null)
            {
                var k = WorkerSprite.WalkSheetCel(cel);
                WorkerSprite.PaintCel(g, walkS, k, x, y, true);
                WorkerSprite.PaintCel(g, boxS, 0, x, y + WorkerSprite.WalkBobAt(k));
            }
            else PaintWorkerBoxSprite(g, sheet, wx, cel);
        }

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
