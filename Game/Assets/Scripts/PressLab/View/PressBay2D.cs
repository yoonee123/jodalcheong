using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // 2D 압착시험장 화면: 배경, 유압 프레스(램·압력계·레버), 시료, 파편, 입자, 섬광.
    // 모두 시제품(Prototypes/press-test-lab-2d.html)의 코드 도트를 옮긴 임시 그림이다. 좌표는 PixelLayer 와 같다 (320×180, 왼쪽 위 원점).
    // 시제품보다 시험장을 오른쪽(+50)·아래(+10)로 옮겼다: 왼쪽에 서류·제어반 UI 가 놓이기 때문이다.
    // 걷는 압착실(Room/PressRoom)은 벽·바닥을 따로 그리고(backdrop 끔) 이 오브젝트를 통째로 옮겨 프레스를 Figma 자리에 놓는다.
    // 걷는 압착실의 프레스 · 램 · 램 막대 · 밸브 받침 · 밸브 핸들(12칸) · 압력계 얼굴은 디자이너 그림이다 (11/05 넘김, T-030). 바늘 · 속도 안내 점 · 파편 · 입자는 코드.
    // 시료(레미콘 공시체 · 원목 시편 · 보도블록 여섯 색)도 디자이너 그림이다 (11/11 넘김 — 아트 적용 2차 2부). 누름 · 금 · 파괴 조각은 코드가 그 그림 위에서 만든다.
    // 이 시험장 좌표 = 넘김 문서의 압착실 배경 좌표 − (26, 0) (배경 좌표 − (50, 10) 이 방 도트, 이 오브젝트는 방 도트에서 (−24, −10) 옮겨 놓인다).
    // 그림이 연결되지 않은 옛 2D 시험실 씬(레버)은 시제품의 코드 도트로 그린다.
    public sealed class PressBay2D : MonoBehaviour
    {
        public const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;
        // 램: 높이 14, 쉬는 자리 윗면 56 (프레스 몸체 기준 y 38 — 11/05 넘김. 전 8 · 50)
        public const int FloorY = 144, PlatenTop = 132, RamRest = 56, RamH = 14, PressX = 250;
        public const int PlatenLeft = 222, PlatenRight = 278;
        public const int DefaultLeverX = 200;
        const int LeverY = 132, LeverLen = 18;
        const int DialX = 282, DialY = 39;
        const int PressArtX = 208, PressArtY = 18;      // spr_press 84×126 (배경 234, 18)
        const int RamX = 224, RodX = 242;               // spr_press_ram 52×14 (배경 250) · spr_press_rod 16×2 (배경 268~283)
        const int ValveGaugeY = 135;                    // 밸브 받침 압력계 바늘 가운데 (배경 214, 135 — x 는 밸브 축)

        // 시료 겉모습 (시제품 값)
        public sealed class Look
        {
            public string Key;
            public int W, H;
            public float Squash, Bulge, Power;   // 1.5R 에서 눌리는 비율, 부푸는 비율, 파괴 때 조각이 옆으로 튀는 세기
            public bool Wood;
            public Color32[] Pal;
        }

        static readonly Look[] Looks =
        {
            new Look { Key = "concrete", W = 20, H = 34, Squash = 0.07f, Bulge = 0.08f, Power = 1.3f,
                Pal = new[] { PixelLayer.Hex(0xc4c6c3), PixelLayer.Hex(0xb5b9b3), PixelLayer.Hex(0xd7d9d6), PixelLayer.Hex(0xa9aca7) } },
            new Look { Key = "block", W = 44, H = 13, Squash = 0.15f, Bulge = 0.05f, Power = 1.1f,
                Pal = new[] { PixelLayer.Hex(0xd08566), PixelLayer.Hex(0xb9704f), PixelLayer.Hex(0xe3a383), PixelLayer.Hex(0xa85f45) } },
            new Look { Key = "crate", W = 36, H = 29, Squash = 0.22f, Bulge = 0.06f, Power = 0.9f, Wood = true,
                Pal = new[] { PixelLayer.Hex(0xc28f55), PixelLayer.Hex(0xb07c45), PixelLayer.Hex(0xcf9d62), PixelLayer.Hex(0xa9733f) } },
        };

        public static Look LookOf(string key)
        {
            foreach (var l in Looks) if (l.Key == key) return l;
            return Looks[0];
        }

        sealed class Sample
        {
            public Look L;
            public DotSheet Sheet;      // 디자이너 시료 그림 (없으면 코드 그림)
            public int W, H;            // 시료 크기 (그림이 있으면 그림 크기, 없으면 Look)
            public float Pop, Sy = 1, Sxz = 1;
            public int Jx;
            public readonly List<Vector2Int> Speck = new List<Vector2Int>();
            public readonly List<Vector2Int> Cracks = new List<Vector2Int>();
            public RectInt Rect;
        }

        sealed class Frag
        {
            public float X, Y, Vx, Vy;
            public int Wd, Ht, Ground;
            public bool Rest, OnPlaten;
            public Transform T;
            public SpriteRenderer Body, Shade;
        }

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반. 입자도 같이 쓴다
        [SerializeField] bool backdrop = true;  // 끄면 벽·바닥·소품은 그리지 않고 프레스만 그린다
        [SerializeField] int leverX = DefaultLeverX;    // 레버 축 x. 받침과 프레스로 가는 호스도 따라간다
        // 켜면 레버 대신 받침 위에 밸브 핸들을 그린다 (걷는 압착실, T-044 — 시안 T01_press_pump.html 6판 drawValve).
        // 핸들 가운데는 레버 축 위 (leverX, 118), 반지름 7: 빨간 테두리 · 바퀴살 셋 · 어두운 손잡이가 테두리를 따라 돈다
        [SerializeField] bool valve;
        public const int ValveY = 118, ValveR = 7;

        // 디자이너 그림 (씬 메뉴가 걷는 압착실에만 연결한다)
        [SerializeField] Texture2D pressArt;    // spr_press: H 모양 틀 · 노란 실린더 · 압력계
        [SerializeField] Texture2D ramArt;      // spr_press_ram
        [SerializeField] Texture2D rodArt;      // spr_press_rod: 램이 내려간 만큼 세로로 반복
        [SerializeField] Texture2D valveArt;    // spr_valve 30×28: 받침 · 기둥 · 프레스로 가는 배관 · 압력계
        [SerializeField] Texture2D wheelArt;    // spr_valve_wheel 15×15 × 12칸: 30°씩 시계 방향
        [SerializeField] Texture2D gaugeArt;    // spr_gauge 11×11: 압력계 얼굴 (바늘은 코드)
        // 디자이너 시료 그림 (아트 적용 2차 2부 — 11/11 넘김 · 11/12 사용자 결정). 시료 자리(가운데 PressX · 밑 PlatenTop)에 찍고, 누름은 그림을 늘려 그린다.
        // 금은 지금처럼 코드 갈래를 그림 안에만, 깨질 때 조각은 그 자리 그림 색. 나무 상자 그림(spr_specimen_crate)은 쓰지 않는다 — 품목이 원목으로 바뀌었다
        [SerializeField] Texture2D concreteArt; // spr_specimen_concrete 20×34 (레미콘 공시체)
        [SerializeField] Texture2D woodArt;     // spr_specimen_wood 22×34 (교구 제작용 원목 — 세운 통나무 토막, 내부 키 crate)
        [SerializeField] Texture2D[] blockArts; // spr_specimen_block_<red|ochre|gray|maroon|brown|orange> 44×13 — 요청서마다 하나 (LabTest.Variant)
        DotSheet pressS, ramS, rodS, valveS, wheelS, gaugeS, concreteS, woodS;
        DotSheet[] blockS = new DotSheet[0];
        static readonly Color32 ArtOut = PixelLayer.Hex(0x1c1f27);     // 디자이너 외곽선 색 (금 · 조각 색을 고를 때 뺀다)
        static readonly Color32 Needle = PixelLayer.Hex(0xe0473c), PacerDot = PixelLayer.Hex(0x86c05a);     // 팔레트 v2

        PixelLayer bg, frameLayer, ramLayer, dialLayer, leverLayer, sampleLayer, pacerLayer, valveDial;
        Sample sample;
        readonly List<Frag> frags = new List<Frag>();
        readonly Stack<Frag> pool = new Stack<Frag>();
        Transform fragRoot;
        Sprite white;
        ParticleSystem dust, sparks, chips;
        SpriteRenderer flash;
        float flashA;
        bool built;

        public Material Material => material;
        public bool HasSample => sample != null;
        public float SampleHeight => sample == null ? 0 : sample.H * sample.Sy;
        public bool SamplePopped => sample != null && sample.Pop >= 1;
        public Vector2Int Knob { get; private set; } = new Vector2Int(DefaultLeverX - 6, 115);
        public int FragmentCount => frags.Count;
        public bool Valve => valve;
        public Vector2Int ValveCenter => new Vector2Int(leverX, ValveY + WheelDrop);
        // 디자이너 밸브 바퀴는 받침보다 3도트 아래에 단다 — 직원 장비 자세 칸의 손 자리 (디자이너 11/14 "압착은 밸브 바퀴 3칸 내림", T-058). 받침 그림은 그대로
        const int ArtWheelDrop = 3;
        int WheelDrop => wheelS != null ? ArtWheelDrop : 0;
        public Vector2Int Grip { get; private set; }        // 밸브 핸들 손잡이 (직원 앞손이 잡는다)
        public float ValveAngle { get; set; }               // 밸브 핸들 각도 (라디안, 시계 방향 +)
        public float PacerPhase { get; set; } = -1;         // 속도 안내 점 (0~1 바퀴, 음수면 숨김)

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Pixel" };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0, 1), 1, 0, SpriteMeshType.FullRect);
            Knob = new Vector2Int(leverX - 6, 115);

            if (backdrop)
            {
                bg = PixelLayer.Create("Background", transform, 0, 0, W, H, 0, material);
                PaintRoom(bg, FloorY);
                PaintProps(bg);
                bg.Apply();
            }
            pressS = DotSheet.Of(pressArt);
            ramS = DotSheet.Of(ramArt);
            rodS = DotSheet.Of(rodArt);
            valveS = DotSheet.Of(valveArt);
            wheelS = DotSheet.Of(wheelArt, 12);
            gaugeS = DotSheet.Of(gaugeArt);
            concreteS = DotSheet.Of(concreteArt);
            woodS = DotSheet.Of(woodArt);
            if (blockArts != null)
            {
                var list = new List<DotSheet>();
                foreach (var t in blockArts) { var s = DotSheet.Of(t); if (s != null) list.Add(s); }
                blockS = list.ToArray();
            }

            // 프레스 틀은 벽과 다른 층에 그린다. 디자이너 그림이 있으면 프레스와 밸브 받침을 찍는다 (바닥 안전선은 방 배경에 있다)
            if (pressS != null)
            {
                var fx = valve ? Mathf.Min(leverX - 9, PressArtX) : PressArtX;
                frameLayer = PixelLayer.Create("Press Frame", transform, fx, PressArtY, PressArtX + pressS.W - fx, FloorY - PressArtY, 1, material);
                frameLayer.Blit(pressS, 0, PressArtX, PressArtY);
                if (valve) frameLayer.Blit(valveS, 0, leverX - 9, ValveY - 2);
            }
            else
            {
                var fx = Mathf.Min(leverX - 7, 200);
                frameLayer = PixelLayer.Create("Press Frame", transform, fx, 17, 305 - fx, FloorY + 8 - 17, 1, material);
                PaintPress(frameLayer);
            }
            frameLayer.Apply();
            sampleLayer = PixelLayer.Create("Sample", transform, PressX - 32, PlatenTop - 44, 64, 46, 10, material);
            fragRoot = new GameObject("Fragments").transform;
            fragRoot.SetParent(transform, false);
            ramLayer = PixelLayer.Create("Ram", transform, PlatenLeft, 44, 58, 98, 12, material);
            dialLayer = PixelLayer.Create("Dial Needle", transform, DialX - 6, DialY - 6, 13, 13, 13, material);
            if (valve)
            {
                // 밸브 핸들은 직원 뒤(13), 속도 안내 점은 직원 팔에 가리지 않게 직원 위(15)
                leverLayer = PixelLayer.Create("Valve", transform, leverX - 12, ValveY - 12, 25, PlatenTop - (ValveY - 12), 13, material);
                pacerLayer = PixelLayer.Create("Valve Pacer", transform, leverX - 12, ValveY - 12, 25, 25, 15, material);
                if (valveS != null) valveDial = PixelLayer.Create("Valve Needle", transform, leverX - 6, ValveGaugeY - 6, 13, 13, 2, material);
            }
            else leverLayer = PixelLayer.Create("Lever", transform, leverX - 14, 108, 26, 28, 13, material);

            dust = MakeParticles("Dust", -6f, 2.2f, grow: true, collide: false);
            sparks = MakeParticles("Sparks", 320f, 0.5f, grow: false, collide: true);
            chips = MakeParticles("Chips", 320f, 0.35f, grow: false, collide: true);

            // 섬광은 화면 전체를 덮는다. 이 오브젝트를 옮겨 놓아도 화면 끝이 비지 않게 사방으로 한 화면씩 더 넓힌다
            flash = new GameObject("Flash").AddComponent<SpriteRenderer>();
            flash.transform.SetParent(transform, false);
            flash.transform.localPosition = new Vector3(-W, 2 * H, 0);
            flash.transform.localScale = new Vector3(3 * W, 3 * H, 1);
            flash.sprite = white;
            flash.sharedMaterial = material;
            flash.sortingOrder = 30;
            flash.color = new Color(1, 1, 1, 0);
        }

        void Update()
        {
            if (PauseState.On) return;      // 일시정지 (P05)
            var realDt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            flashA = Mathf.Max(0, flashA - realDt * 4);
            flash.color = new Color(1, 1, 1, flashA);
        }

        public void Flash(float a) => flashA = Mathf.Max(flashA, a);

        // ---------- 배경 ----------

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        static readonly int[] Lamps = { 90, 196, 296 };

        // 시험장 벽과 바닥: 천장 조명, 벽 판넬, 아래쪽 띠, 바닥 줄눈. floorY 는 바닥 선 (이 시험실은 FloorY, 걷는 실험실은 Figma 바닥), lamps 는 조명 가운데 x,
        // band 는 벽 아래 띠 윗줄 색 — 걷는 실험실 셋은 실험실 어두운 색으로 구분한다 (압착 노랑 0xa8770a · 낙하 0x2c7a73 · 내열 0xa84a1f, 시안 보고 정할 것 6)
        public static void PaintRoom(PixelLayer g, int floorY, int[] lamps = null, int band = 0x3a4559)
        {
            g.R(0, 0, W, floorY, C(0x273041));
            g.R(0, 0, W, 4, C(0x1b2130));
            foreach (var lx in lamps ?? Lamps) { g.R(lx - 14, 4, 28, 3, C(0x3d475a)); g.R(lx - 12, 7, 24, 2, C(0xf1efd2)); }
            for (var x = 0; x < W; x += 32) { g.R(x, 9, 1, floorY - 31, C(0x212938)); g.R(x + 1, 9, 1, floorY - 31, C(0x303b50)); }
            g.R(0, 64, W, 1, C(0x212938)); g.R(0, 65, W, 1, C(0x303b50));
            g.R(0, floorY - 22, W, 22, C(0x1f2633)); g.R(0, floorY - 22, W, 2, C(band));
            g.R(0, floorY, W, H - floorY, C(0x3a4250)); g.R(0, floorY, W, 2, C(0x4b5567));
            for (var x = 14; x < W; x += 28) g.R(x, floorY + 2, 1, H - floorY - 2, C(0x333a47));
            g.R(0, floorY + 24, W, 1, C(0x333a47));
        }

        // 이 시험실에만 있는 벽 소품과 여분 시료
        static void PaintProps(PixelLayer g)
        {
            var ink = PixelLayer.Ink;

            // 벽의 경고 표지와 시험 기록표
            const int sx = 166, sy = 70;
            for (var i = 0; i < 15; i++) { var hw = Mathf.FloorToInt(i * 0.62f); g.R(sx - hw - 1, sy + i, hw * 2 + 3, 1, ink); }
            for (var i = 1; i < 14; i++) { var hw = Mathf.FloorToInt((i - 1) * 0.62f); g.R(sx - hw, sy + i, hw * 2 + 1, 1, C(0xf2c94c)); }
            g.R(sx, sy + 4, 1, 6, ink); g.R(sx, sy + 12, 1, 1, ink);
            g.OR(296, 66, 20, 28, C(0xe9edf0));
            for (var i = 0; i < 5; i++) g.R(299, 71 + i * 4, 14, 1, C(0x9aa5b1));
            g.R(299, 71, 8, 1, C(0x3d7dff)); g.R(299, 75, 11, 1, C(0x3d7dff));

            // 여분 시료를 올려 둔 팔레트
            g.OR(112, 138, 44, 5, C(0x8a6640)); g.R(112, 138, 44, 1, C(0xa57d4f));
            g.R(118, 142, 1, 1, ink); g.R(133, 142, 1, 1, ink); g.R(148, 142, 1, 1, ink);
            g.OR(117, 120, 10, 17, C(0xc4c6c3)); g.R(118, 121, 2, 15, C(0xd7d9d6)); g.R(124, 121, 2, 15, C(0xa9aca7));
            g.OR(131, 120, 10, 17, C(0xc4c6c3)); g.R(132, 121, 2, 15, C(0xd7d9d6)); g.R(138, 121, 2, 15, C(0xa9aca7));
            g.OR(143, 131, 12, 6, C(0xd08566)); g.R(143, 131, 12, 1, C(0xe3a383));
        }

        // 프레스 틀(움직이지 않는 부분): 바닥 경고선, 기둥, 바닥판, 가압판, 크라운, 실린더, 압력계 판, 레버 받침과 호스
        void PaintPress(PixelLayer g)
        {
            var ink = PixelLayer.Ink;
            for (var x = 200; x < 300; x += 8) { g.R(x, FloorY + 4, 4, 3, C(0xe9b51a)); g.R(x + 4, FloorY + 4, 4, 3, C(0x16181c)); }

            // 프레스 틀: 기둥, 바닥판, 가압판, 크라운, 실린더
            g.OR(216, 40, 6, 92, C(0xc9d1d9)); g.R(217, 40, 1, 92, C(0xeef2f5)); g.R(220, 40, 1, 92, C(0x9aa5b1));
            g.OR(278, 40, 6, 92, C(0xc9d1d9)); g.R(279, 40, 1, 92, C(0xeef2f5)); g.R(282, 40, 1, 92, C(0x9aa5b1));
            g.OR(208, 136, 84, FloorY - 136, C(0x2e343e));
            for (var x = 210; x < 290; x += 6) g.R(x, 139, 3, 3, C(0xe9b51a));
            g.OR(PlatenLeft, PlatenTop, 56, 4, C(0x9aa5b1)); g.R(PlatenLeft, PlatenTop, 56, 1, C(0xcfd6dc));
            g.OR(208, 32, 84, 14, C(0xd99f0c)); g.R(208, 32, 84, 2, C(0xf2c25a)); g.R(208, 44, 84, 2, C(0xa8770a));
            g.OR(236, 20, 28, 12, C(0xd99f0c)); g.R(236, 20, 28, 2, C(0xf2c25a)); g.OR(234, 18, 32, 2, C(0x353d45));
            for (var x = 212; x < 288; x += 10) g.R(x, 36, 1, 1, C(0xa8770a));
            g.Disc(DialX, DialY, 5, ink); g.Disc(DialX, DialY, 4, C(0xeef1f2));

            // 레버 받침과 프레스로 들어가는 호스 (레버가 왼쪽으로 가면 호스가 길어진다)
            var lx = leverX - 6;
            g.OR(lx, 132, 13, FloorY - 132, C(0x3a4250)); g.R(lx, 132, 13, 1, C(0x5a6578));
            g.R(lx + 13, 138, Mathf.Max(2, 209 - (lx + 13)), 2, C(0x15181d));
        }

        // ---------- 매 프레임 그리기 ----------

        // ramTop: 램 윗면 y, gauge: 하중 / (1.5 × 합격기준), lever: 0(놓음)~1(당김), crack: 금이 번진 정도 0~1
        public void Render(float ramTop, float gauge, float lever, float crack)
        {
            DrawSample(crack);
            UpdateFragmentSprites();

            ramLayer.Clear();
            var top = Mathf.FloorToInt(ramTop + 0.5f);
            if (ramS != null)
            {
                // 램 막대: 쉬는 자리 윗면부터 램 윗면까지 그림 두 줄씩 이어 붙인다
                for (var y = RamRest; y < top; y += 2) ramLayer.Blit(rodS, 0, new RectInt(0, 0, rodS?.FrameW ?? 0, Mathf.Min(2, top - y)), RodX, y);
                ramLayer.Blit(ramS, 0, RamX, top);
            }
            else
            {
                if (top > 46) { ramLayer.OR(247, 46, 6, top - 46, C(0xd9dee3)); ramLayer.R(248, 46, 1, top - 46, C(0xf4f6f8)); }
                ramLayer.OR(224, top, 52, RamH, C(0x353d45)); ramLayer.R(224, top, 52, 1, C(0xd99f0c)); ramLayer.R(224, top + RamH - 2, 52, 2, C(0xb6bec5));
            }
            ramLayer.Apply();

            DrawNeedle(dialLayer, DialX, DialY, gauge);
            if (valveDial != null) DrawNeedle(valveDial, leverX, ValveGaugeY, gauge);   // 밸브 받침 압력계도 같은 하중을 가리킨다

            leverLayer.Clear();
            if (valve) { DrawValve(); return; }
            var ang = (-20 + 32 * lever) * Mathf.Deg2Rad;
            float kx = leverX + Mathf.Sin(ang) * LeverLen, ky = LeverY - Mathf.Cos(ang) * LeverLen;
            leverLayer.Thick(leverX, LeverY, kx, ky, 4, PixelLayer.Ink); leverLayer.Thick(leverX, LeverY, kx, ky, 2, C(0x8d99a6));
            var knob = new Vector2Int(Mathf.FloorToInt(kx + 0.5f), Mathf.FloorToInt(ky + 0.5f));
            Knob = knob;
            leverLayer.OR(knob.x - 3, knob.y - 3, 6, 6, C(0xe24b4a)); leverLayer.R(knob.x - 2, knob.y - 3, 2, 1, C(0xf09595));
            leverLayer.Apply();
        }

        // 압력계 바늘 (−135° ~ +135°). 디자이너 그림이 있으면 얼굴(spr_gauge)을 깔고 그 위에 그린다 — 프레스 · 밸브 받침 그림 속 얼굴과 같은 그림이다
        void DrawNeedle(PixelLayer g, int cx, int cy, float gauge)
        {
            g.Clear();
            if (gaugeS != null) g.Blit(gaugeS, 0, cx - gaugeS.W / 2, cy - gaugeS.H / 2);
            var a = (-135 + 270 * Mathf.Clamp01(gauge)) * Mathf.Deg2Rad;
            g.Thick(cx, cy, cx + Mathf.Sin(a) * 3.6f, cy - Mathf.Cos(a) * 3.6f, 1, gaugeS != null ? Needle : C(0xd63a2b));
            g.Apply();
        }

        // 밸브 핸들. 디자이너 그림이면 돌린 각도로 12칸(30°씩 시계 방향, 0칸은 손잡이가 맨 위) 중 하나를 고르고 손잡이 자리를 그 칸에 맞춘다.
        // 그림이 없으면 시안 drawValve: 받침 위 기둥 + 빨간 테두리(바퀴살 셋) + 가운데 축 + 어두운 손잡이 (손잡이는 처음에 오른쪽 위 −45°)
        void DrawValve()
        {
            var g = leverLayer;
            int x = leverX, y = ValveY + WheelDrop, r = ValveR;
            if (wheelS != null)
            {
                const float step = Mathf.PI / 6;
                var k = ((Mathf.RoundToInt(ValveAngle / step) % 12) + 12) % 12;
                g.Blit(wheelS, k, x - wheelS.FrameW / 2, y - wheelS.H / 2);
                var q = -Mathf.PI / 2 + k * step;
                Grip = new Vector2Int(Mathf.RoundToInt(x + Mathf.Cos(q) * (r - 1)), Mathf.RoundToInt(y + Mathf.Sin(q) * (r - 1)));
                g.Apply();
                DrawPacer(x, y, r);
                return;
            }
            Vector2 At(float deg, float rr)
            {
                var q = deg * Mathf.Deg2Rad + ValveAngle;
                return new Vector2(x + Mathf.Cos(q) * rr, y + Mathf.Sin(q) * rr);
            }
            g.OR(x - 1, y + r, 3, PlatenTop - y - r, C(0x8d99a6)); g.R(x - 1, y + r, 1, PlatenTop - y - r, C(0xb6bec5));
            var spokes = new[] { At(-90, r), At(30, r), At(150, r) };
            var rim = new Vector2[21];
            for (var i = 0; i <= 20; i++) rim[i] = At(i * 18, r);
            foreach (var s in spokes) g.Thick(x, y, s.x, s.y, 3, PixelLayer.Ink);
            for (var i = 0; i < 20; i++) g.Thick(rim[i].x, rim[i].y, rim[i + 1].x, rim[i + 1].y, 3, PixelLayer.Ink);
            foreach (var s in spokes) g.Thick(x, y, s.x, s.y, 1, C(0xb9c3cb));
            for (var i = 0; i < 20; i++) g.Thick(rim[i].x, rim[i].y, rim[i + 1].x, rim[i + 1].y, 1, C(0xe24b4a));
            g.OR(x - 1, y - 1, 3, 3, C(0x9aa5b1));
            var gp = At(-45, r);
            Grip = new Vector2Int(Mathf.FloorToInt(gp.x + 0.5f), Mathf.FloorToInt(gp.y + 0.5f));
            g.OR(Grip.x - 1, Grip.y - 1, 3, 3, C(0x353d45));
            g.Apply();
            DrawPacer(x, y, r);
        }

        // 속도 안내 점 (시안 drawPacer): 핸들 둘레(반지름 +3)를 목표 속도로 도는 초록 1도트
        void DrawPacer(int x, int y, int r)
        {
            pacerLayer.Clear();
            if (PacerPhase >= 0)
            {
                var q = -Mathf.PI / 2 + PacerPhase * Mathf.PI * 2;
                pacerLayer.OR(Mathf.FloorToInt(x + Mathf.Cos(q) * (r + 3) + 0.5f), Mathf.FloorToInt(y + Mathf.Sin(q) * (r + 3) + 0.5f), 1, 1,
                    wheelS != null ? PacerDot : C(0x5fbf5a));
            }
            pacerLayer.Apply();
        }

        // ---------- 시료 ----------

        // variant: 요청서마다 정한 시료 모습 번호 (보도블록 여섯 색 중 하나 — 같은 요청서는 다시 시험해도 같다, LabTest.Variant)
        public void SpawnSample(string key, int variant = 0)
        {
            var l = LookOf(key);
            var sheet = key == "concrete" ? concreteS : key == "crate" ? woodS
                : key == "block" && blockS.Length > 0 ? blockS[((variant % blockS.Length) + blockS.Length) % blockS.Length] : null;
            sample = new Sample { L = l, Sheet = sheet, W = sheet != null ? sheet.W : l.W, H = sheet != null ? sheet.H : l.H };
            int w = sample.W, h = sample.H;
            for (var i = 0; i < Mathf.RoundToInt(w * h / 45f); i++)
                sample.Speck.Add(new Vector2Int(Random.Range(2, w - 2), Random.Range(2, h - 2)));
            var branches = key == "block" ? 3 : 2;
            for (var b = 0; b < branches; b++)
            {
                var x = key == "block" ? Random.Range(6, w - 6) : Random.Range(Mathf.FloorToInt(w * 0.3f), Mathf.CeilToInt(w * 0.7f) + 1);
                for (var y = 0; y < h; y++)
                {
                    sample.Cracks.Add(new Vector2Int(x, y));
                    x = Mathf.Clamp(x + Pick(new[] { -1, 0, 0, 1 }), 1, w - 2);
                }
            }
            sample.Cracks.Sort((p, q) => p.y.CompareTo(q.y));
        }

        // 시료 그림의 한 칸 색 (외곽선이 아닌 첫 색, 없으면 외곽선, 다 비었으면 false). 화면 rect 안의 자리를 그림 자리로 옮겨 읽는다
        static bool ArtColor(Sample s, RectInt rect, int x0, int y0, int w, int h, out Color32 col)
        {
            col = default;
            var any = false;
            for (var y = y0; y < y0 + h; y++)
                for (var x = x0; x < x0 + w; x++)
                {
                    var c = s.Sheet.At(0, Mathf.FloorToInt((x - rect.x + 0.5f) * s.W / Mathf.Max(1, rect.width)), Mathf.FloorToInt((y - rect.y + 0.5f) * s.H / Mathf.Max(1, rect.height)));
                    if (c.a == 0) continue;
                    if (c.r != ArtOut.r || c.g != ArtOut.g || c.b != ArtOut.b) { col = c; return true; }
                    if (!any) { col = c; any = true; }
                }
            return any;
        }

        public void RemoveSample()
        {
            sample = null;
            sampleLayer.Clear();
            sampleLayer.Apply();
        }

        // 가압 정도(0~1)에 따라 눌리고 부푼다. jitter 는 파괴 직전 좌우 1px 떨림
        public void AnimateSample(float realDt, float squash, int jitter)
        {
            if (sample == null) return;
            sample.Pop = Mathf.Min(1, sample.Pop + realDt / 0.32f);
            sample.Sy = 1 - sample.L.Squash * squash;
            sample.Sxz = 1 + sample.L.Bulge * squash;
            sample.Jx = jitter;
        }

        void DrawSample(float crack)
        {
            sampleLayer.Clear();
            if (sample != null)
            {
                var l = sample.L;
                var g = sampleLayer;
                var p = EaseOutBack(Mathf.Min(1, sample.Pop));
                var w = Mathf.Max(2, Mathf.FloorToInt(sample.W * sample.Sxz * p + 0.5f));
                var h = Mathf.Max(2, Mathf.FloorToInt(sample.H * sample.Sy * p + 0.5f));
                var x = Mathf.FloorToInt(PressX - w / 2f + sample.Jx + 0.5f);
                var y = PlatenTop - h;
                sample.Rect = new RectInt(x, y, w, h);
                float sx = (float)w / sample.W, sy = (float)h / sample.H;
                if (sample.Sheet != null)
                {
                    // 디자이너 시료 그림을 지금 크기(튀어나옴 · 눌림 · 부풂)로 늘려 찍고, 금은 그림 안(외곽선 제외)에만
                    var s = sample.Sheet;
                    for (var yy = 0; yy < h; yy++)
                        for (var xx = 0; xx < w; xx++)
                            g.Put(x + xx, y + yy, s.At(0, Mathf.FloorToInt((xx + 0.5f) * s.W / w), Mathf.FloorToInt((yy + 0.5f) * s.H / h)));
                    var cn = Mathf.FloorToInt(Mathf.Clamp01(crack) * sample.Cracks.Count);
                    for (var i = 0; i < cn; i++)
                    {
                        var c = sample.Cracks[i];
                        var px = s.At(0, c.x, c.y);
                        if (px.a == 0 || (px.r == ArtOut.r && px.g == ArtOut.g && px.b == ArtOut.b)) continue;
                        g.R(x + c.x * sx, y + c.y * sy, 1, 1, C(0x3a2e28));
                    }
                }
                else if (l.Key == "concrete")
                {
                    g.OR(x, y, w, h, C(0xc4c6c3)); g.R(x + 1, y, w - 2, 2, C(0xdcdedb)); g.R(x + 1, y + 2, 2, h - 2, C(0xd7d9d6)); g.R(x + w - 3, y + 2, 2, h - 2, C(0xa9aca7));
                }
                else if (l.Key == "block")
                {
                    g.OR(x, y, w, h, C(0xd08566)); g.R(x, y, w, 1, C(0xe3a383)); g.R(x, y + h - 2, w, 2, C(0xb0654a)); g.R(x + Mathf.FloorToInt(w / 2f + 0.5f), y + 1, 1, h - 3, C(0xb9704f));
                }
                else
                {
                    g.OR(x, y, w, h, C(0xc28f55));
                    var lid = Mathf.Max(2, Mathf.FloorToInt(3 * sy + 0.5f));
                    g.R(x - 1, y, w + 2, lid, C(0xcf9d62)); g.R(x - 1, y + lid, w + 2, 1, C(0x7a5531));
                    var plank = (h - lid - 1) / 3f;
                    for (var i = 1; i < 3; i++) g.R(x, y + lid + 1 + Mathf.FloorToInt(plank * i + 0.5f), w, 1, C(0x7a5531));
                    g.R(x, y + lid + 1, 3, h - lid - 1, C(0xa9733f)); g.R(x + w - 3, y + lid + 1, 3, h - lid - 1, C(0xa9733f));
                    g.R(x + 6, y + lid + 3, Mathf.Max(1, w - 14), 1, C(0xb07c45));
                }
                if (sample.Sheet == null)
                {
                    if (l.Key != "crate")
                        foreach (var s in sample.Speck) g.R(x + s.x * sx, y + s.y * sy, 1, 1, l.Key == "block" ? C(0xb9704f) : C(0x9fa39d));
                    var n = Mathf.FloorToInt(Mathf.Clamp01(crack) * sample.Cracks.Count);
                    for (var i = 0; i < n; i++) g.R(x + sample.Cracks[i].x * sx, y + sample.Cracks[i].y * sy, 1, 1, C(0x3a2e28));
                }
            }
            sampleLayer.Apply();
        }

        // ---------- 파괴: 시료가 도트 조각으로 바뀌고, 조각은 단순한 물리로 흩어진다 ----------

        public void Shatter(bool reduceMotion)
        {
            if (sample == null) return;
            var l = sample.L;
            var rect = sample.Rect.width > 0 ? sample.Rect : new RectInt(PressX - sample.W / 2, PlatenTop - sample.H, sample.W, sample.H);
            var big = l.Wood;
            for (var yy = rect.y; yy < rect.y + rect.height;)
            {
                var ph = big ? Random.Range(2, 4) : Random.Range(2, 5);
                for (var xx = rect.x; xx < rect.x + rect.width;)
                {
                    var pw = big ? Random.Range(4, 10) : Random.Range(2, 5);
                    int fw = Mathf.Min(pw, rect.x + rect.width - xx), fh = Mathf.Min(ph, rect.y + rect.height - yy);
                    // 그림이면 조각 자리의 그림 색 (빈 자리 — 원기둥 윗면 모서리 · 통나무 둘레 — 에는 조각이 없다), 코드 그림이면 시료 색 중 하나
                    var col = l.Pal[Random.Range(0, l.Pal.Length)];
                    if (sample.Sheet != null && !ArtColor(sample, rect, xx, yy, fw, fh, out col)) { xx += pw; continue; }
                    var f = Take();
                    f.X = xx; f.Y = yy;
                    f.Wd = fw;
                    f.Ht = fh;
                    f.Rest = false; f.OnPlaten = true;
                    f.Body.color = col;
                    var cx = f.X + f.Wd / 2f - PressX;
                    var hRel = Mathf.Clamp01((PlatenTop - f.Y) / Mathf.Max(1, rect.height));
                    var dir = Mathf.Abs(cx) < 1 ? (Random.value < 0.5f ? -1 : 1) : Mathf.Sign(cx);
                    f.Vx = dir * (l.Power * Random.Range(25f, 85f) * (0.6f + Mathf.Abs(cx) / (rect.width / 2f + 1))) + Random.Range(-12f, 12f);
                    f.Vy = -Random.Range(30f, 130f) * (0.5f + hRel * 0.6f);
                    f.Ground = FloorY + Random.Range(1, 15);
                    frags.Add(f);
                    xx += pw;
                }
                yy += ph;
            }
            Burst(l.Wood, rect);
            sample = null;
            sampleLayer.Clear();
            sampleLayer.Apply();
            Flash(reduceMotion ? 0.2f : 0.75f);
        }

        // 과부하 (밸브 핸들을 너무 빨리 돌림, 시안 T01 overload): 시료가 통째로 옆으로 튀어 바닥에 떨어지고 실린더에서 김이 뿜어 나온다
        public void ThrowSample(bool reduceMotion)
        {
            if (sample == null) return;
            var l = sample.L;
            var rect = sample.Rect.width > 0 ? sample.Rect : new RectInt(PressX - sample.W / 2, PlatenTop - sample.H, sample.W, sample.H);
            var col = l.Pal[0];
            if (sample.Sheet != null) ArtColor(sample, rect, rect.x + rect.width / 2, rect.y + rect.height / 2, 1, 1, out col);     // 그림 가운데 색
            var f = Take();
            f.X = rect.x; f.Y = rect.y; f.Wd = rect.width; f.Ht = rect.height;
            f.Rest = false; f.OnPlaten = false;
            f.Body.color = col;
            f.Vx = (Random.value < 0.5f ? -1 : 1) * Random.Range(55f, 80f);
            f.Vy = -Random.Range(70f, 100f);
            f.Ground = FloorY + 2;
            frags.Add(f);
            sample = null;
            sampleLayer.Clear();
            sampleLayer.Apply();
            for (var i = 0; i < 26; i++)
                Emit(dust, Random.Range(236f, 264f), Random.Range(24f, 34f), Random.Range(-40f, 40f), Random.Range(-30f, -5f), Random.Range(0.6f, 1.2f), Vector2.one, C(0xe9edf0, 0.6f));
            Flash(reduceMotion ? 0.1f : 0.25f);
        }

        Frag Take()
        {
            if (pool.Count > 0)
            {
                var f = pool.Pop();
                f.T.gameObject.SetActive(true);
                return f;
            }
            var t = new GameObject("Fragment").transform;
            t.SetParent(fragRoot, false);
            var body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(t, false);
            var shade = new GameObject("Shade").AddComponent<SpriteRenderer>();
            shade.transform.SetParent(t, false);
            foreach (var sr in new[] { body, shade }) { sr.sprite = white; sr.sharedMaterial = material; }
            body.sortingOrder = 11;
            shade.sortingOrder = 11;
            shade.color = new Color(0, 0, 0, 0.25f);
            return new Frag { T = t, Body = body, Shade = shade };
        }

        // 램이 내려찍을 때 가압판 위에 남은 조각을 옆으로 쳐낸다
        public void KickPlatenPieces()
        {
            foreach (var f in frags)
            {
                if (f.OnPlaten && f.X + f.Wd > PlatenLeft && f.X < PlatenRight && f.Y + f.Ht <= PlatenTop + 1)
                {
                    f.Vy = -Random.Range(40f, 80f);
                    f.Vx = (f.X + f.Wd / 2f < PressX ? -1 : 1) * Random.Range(40f, 80f);
                    f.Rest = false; f.OnPlaten = false;
                }
            }
        }

        public void UpdateFragments(float dt)
        {
            if (dt <= 0) return;
            foreach (var f in frags)
            {
                if (f.Rest) continue;
                f.Vy += 330 * dt; f.X += f.Vx * dt; f.Y += f.Vy * dt;
                var ground = f.Ground;
                if (f.OnPlaten && f.X + f.Wd > PlatenLeft && f.X < PlatenRight && f.Y + f.Ht <= PlatenTop + 3 && f.Vy > 0) ground = PlatenTop;
                else if (f.Y + f.Ht > PlatenTop + 3) f.OnPlaten = false;
                if (f.Y + f.Ht >= ground)
                {
                    f.Y = ground - f.Ht;
                    if (Mathf.Abs(f.Vy) < 30) { f.Vy = 0; f.Vx *= 0.55f; if (Mathf.Abs(f.Vx) < 5) { f.Vx = 0; f.Rest = true; } }
                    else { f.Vy *= -0.32f; f.Vx *= 0.7f; }
                }
                if (f.X < 0) { f.X = 0; f.Vx = Mathf.Abs(f.Vx) * 0.5f; }
                if (f.X + f.Wd > W) { f.X = W - f.Wd; f.Vx = -Mathf.Abs(f.Vx) * 0.5f; }
            }
        }

        void UpdateFragmentSprites()
        {
            foreach (var f in frags)
            {
                f.T.localPosition = new Vector3(Mathf.FloorToInt(f.X + 0.5f), H - Mathf.FloorToInt(f.Y + 0.5f), 0);
                f.Body.transform.localScale = new Vector3(f.Wd, f.Ht, 1);
                f.Shade.transform.localPosition = new Vector3(0, -(f.Ht - 1), 0);
                f.Shade.transform.localScale = new Vector3(f.Wd, 1, 1);
            }
        }

        public void ClearDebris()
        {
            foreach (var f in frags)
            {
                f.T.gameObject.SetActive(false);
                pool.Push(f);
            }
            frags.Clear();
            foreach (var ps in new[] { dust, sparks, chips }) ps.Clear();
        }

        // ---------- 입자 (Shuriken) ----------

        // gravity: 시제품 단위(px/s², 아래가 +), drag: 초당 감쇠
        ParticleSystem MakeParticles(string name, float gravity, float drag, bool grow, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            main.startSpeed = 0;
            main.startSize3D = true;
            main.gravityModifier = gravity / 9.81f;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100000;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.72f, 0.45f), new GradientAlphaKey(0, 1) });
            color.color = fade;

            if (grow)
            {
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 2.5f));
            }

            if (collide)
            {
                var plane = new GameObject("Floor Plane").transform;
                plane.SetParent(go.transform, false);
                plane.localPosition = new Vector3(0, H - (FloorY + 12), 0);
                var col = ps.collision;
                col.enabled = true;
                col.type = ParticleSystemCollisionType.Planes;
                col.SetPlane(0, plane);
                col.bounce = 0.3f;
                col.dampen = 0.4f;
                col.radiusScale = 0.01f;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = 20;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.minParticleSize = 0;
            r.maxParticleSize = 1;
            ps.Play();
            return ps;
        }

        // 입자는 월드 공간에서 돈다. 이 오브젝트를 옮겨 놓아도 시료 자리에서 나오게 좌표를 월드로 바꿔 낸다
        static void Emit(ParticleSystem ps, float x, float y, float vx, float vy, float life, Vector2 size, Color32 c)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = ps.transform.TransformPoint(new Vector3(x, H - y, 0)),
                velocity = new Vector3(vx, -vy, 0),
                startLifetime = life,
                startSize3D = new Vector3(size.x, size.y, 1),
                startColor = c,
                applyShapeToPosition = false,
            };
            ps.Emit(e, 1);
        }

        void Burst(bool wood, RectInt rect)
        {
            float cx = rect.x + rect.width / 2f, cy = rect.y + rect.height / 2f;
            var dustColor = wood ? C(0xd8c4a0, 0.7f) : C(0xd0ccc4, 0.7f);
            for (var i = 0; i < 46; i++)
            {
                var s = Random.Range(1, 3);
                Emit(dust, cx + Random.Range(-rect.width / 2f, rect.width / 2f), cy + Random.Range(-rect.height / 2f, rect.height / 2f),
                    Random.Range(-45f, 45f), Random.Range(-35f, -2f), Random.Range(0.8f, 1.7f), new Vector2(s, s), dustColor);
            }
            if (wood)
            {
                Color32[] wc = { C(0xb88a52), C(0x8a6640), C(0xcf9d62) };
                for (var i = 0; i < 26; i++)
                {
                    float a = Random.Range(-Mathf.PI * 0.95f, -Mathf.PI * 0.05f), sp = Random.Range(60f, 150f);
                    Emit(chips, cx, cy, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, Random.Range(0.6f, 1.2f), new Vector2(2, 1), wc[Random.Range(0, wc.Length)]);
                }
            }
            else
            {
                Color32[] sc = { C(0xffd36b), C(0xffb54a), C(0xfff1b8) };
                for (var i = 0; i < 30; i++)
                {
                    float a = Random.Range(-Mathf.PI * 0.95f, -Mathf.PI * 0.05f), sp = Random.Range(80f, 190f);
                    Emit(sparks, cx, cy, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, Random.Range(0.3f, 0.6f), Vector2.one, sc[Random.Range(0, sc.Length)]);
                }
                for (var i = 0; i < 22; i++)
                {
                    float a = Random.Range(-Mathf.PI * 0.95f, -Mathf.PI * 0.05f), sp = Random.Range(40f, 120f);
                    Emit(chips, cx, cy, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, Random.Range(0.8f, 1.4f), Vector2.one, C(0x9d9a94));
                }
            }
        }

        static int Pick(int[] a) => a[Random.Range(0, a.Length)];

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
