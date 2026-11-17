using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // 디자이너 직원 대기 그림 (48×48, 앞을 보는 한 장 — spr_worker_office_idle · spr_worker_lab_idle, 11/05 넘김) 을 찍는 법 (T-030).
    // 걷기·효과 그림(T-036)이 오기 전까지 이 한 장을 코드로 움직인다 (11/05 사용자 결정 2):
    //  - 걷기 G "반쯤 돌아 걷기" (T-052, 11/06 사용자 잠정 결정 — 디자이너 피드백 뒤 확정): 걸을 때만 대기 그림의 픽셀을 옮겨 가는 쪽으로 반쯤 돌고(TurnBase),
    //    다리를 번갈아 내딛으며 팔을 흔든다. 왼쪽으로 갈 때는 다 그린 칸을 x' = 47 − x 로 뒤집는다. 칸 표 · 박자 · 발먼지 값은 아래 "걷기 G" 한곳에 둔다.
    //    정본: 시안 Prototypes/screens/worker-walk.html 의 G (paintFront · turnBase), 보고 Docs/Reviews/2026-11-06_S2_Design_WorkerWalk.md 9.1 · 9.2 · 9.6
    //  - 기울기: 다리 위를 위로 갈수록 더 옆으로 민다 (머리 끝이 lean 도트, 허리는 0)
    //  - 장비를 잡는 팔(선택): 늘어진 두 팔을 지우고 어깨에서 손까지 짧은 팔을 그림의 색으로 그린다
    // 칸 좌표는 그림 그대로다: 발 가운데 x 24 · 마지막 줄 y 47. 아래 자리(머리 · 어깨 · 팔 · 다리)는 두 대기 그림이 같다.
    //
    // 디자이너 칸 시트가 오면 (T-058 — 디자이너 11/14 "다. 캐릭터 · 동작", 11/17 사용자 "전부 확정된대로") 그 칸을 그대로 찍는다 (PaintCel · 아래 "디자이너 칸 시트").
    // 위의 코드 움직임(걷기 G · 기울기 · 짧은 팔)은 시트가 없을 때(옛 2D 시험실 씬 · 그림이 빠졌을 때)만 쓴다.
    public static class WorkerSprite
    {
        public const int Size = 48, FootX = 24;

        // ---------- 디자이너 칸 시트 (T-058) — 칸 48×48, 발 가운데 x 24 · 맨 아랫줄 y 47 (대기 그림과 같다) ----------

        // 걷기 7차 spr_worker_lab_walk · spr_worker_office_walk 8칸: 0 대기 · 1 시작 · 2 왼발 · 3 모음 · 4 오른발 · 5 모음 · 6 멈춤 · 7 멈춤.
        // 오른쪽으로 가는 꼴이라 왼쪽으로 갈 때는 칸을 x' = 47 − x 로 뒤집는다. 칸 시간 · 순서는 아래 걷기 G 칸 표와 같다
        // (디자이너 MS = [500, 60, 125, 125, 125, 125, 70, 70] · ORDER = 시작 → 걷기 넷 되풀이 → 멈춤 둘 — 시작 0.06 · 걷기 1/8 · 멈춤 0.07 초): CelAt(i) 는 시트 칸 i + 1
        public const int WalkCels = 8;
        public static int WalkSheetCel(int index) => index + 1;
        // 걷기 칸마다 몸(허리 위)이 대기 칸보다 올라간 도트 (모음 3 · 5 가 1 위) — 몸에 얹는 것(짐 상자 · 땀)을 같이 올린다
        static readonly int[] WalkBob = { 0, 0, 0, -1, 0, -1, 0, 0 };
        public static int WalkBobAt(int sheetCel) => sheetCel >= 0 && sheetCel < WalkBob.Length ? WalkBob[sheetCel] : 0;

        // 칸 시트의 칸 하나를 왼쪽 위 (x, y) 에 찍는다. flip 이면 x' = 47 − x 로 뒤집는다 (몸 가운데가 축이라 제자리)
        public static void PaintCel(PixelLayer g, DotSheet s, int cel, int x, int y, bool flip = false)
        {
            if (s == null) return;
            cel = Mathf.Clamp(cel, 0, s.Frames - 1);
            for (var sy = 0; sy < s.H; sy++)
                for (var sx = 0; sx < s.FrameW; sx++)
                    g.Put(x + (flip ? s.FrameW - 1 - sx : sx), y + sy, s.At(cel, sx, sy));
        }

        // 그 텍스처가 칸 n 개짜리 시트(가로 n × 48)일 때만 읽는다. 아니면 null — 그 동작은 코드 움직임으로 돈다
        public static DotSheet Sheet(Texture2D tex, int n)
        {
            if (tex == null) return null;
            if (tex.width != n * Size || tex.height != Size)
            {
                Debug.LogError($"직원 칸 시트 크기가 다릅니다: {tex.name} {tex.width}×{tex.height} (칸 {n}개 × 48 이어야 합니다)");
                return null;
            }
            return DotSheet.Of(tex, n);
        }
        const int HeadTop = 12;                 // 머리(안전모) 맨 윗줄
        const int LegTop = 41;                  // 허리 줄. 이 아래가 다리
        const int LegStepFrom = 44;             // 내딛기(StepL · StepR)로 옆으로 옮기는 다리 아랫부분 (y 44~47)
        const int ArmTop = 34, ArmBottom = 41;  // 늘어진 팔 (소매 · 손 · 아래 외곽)
        const int ArmLx = 16, ArmRx = 29;       // 왼팔 · 오른팔 칸 x (외곽 포함 3칸)
        // 팔이 나오는 자리. 뒷팔(왼쪽)은 몸 뒤로 지나가므로 몸 안쪽에서 시작해 어깨 밖으로 끝이 삐져나오지 않게 한다
        public static readonly Vector2Int ShoulderL = new Vector2Int(21, 35), ShoulderR = new Vector2Int(29, 34);

        // 머리 위 말풍선·땀 자리 (칸 좌표)
        public static readonly Vector2Int BubbleAt = new Vector2Int(30, 0);
        public const int SweatRx = 35, SweatLx = 12, SweatY = 16;

        public static Color32 Outline(DotSheet s) => s.At(0, ArmLx, 36);
        static Color32 Sleeve(DotSheet s) => s.At(0, ArmLx + 1, 36);
        static Color32 Skin(DotSheet s) => s.At(0, ArmLx + 1, 39);

        // ---------- 걷기 G (T-052) — 바뀌면 여기 값 · 칸 표만 바꾼다 ----------

        // 반쯤 돌기 바탕 (오른쪽을 본 꼴, 보고 9.1): Half 사이 칸(돌아보기 · 돌아오기) · Head 고개 돌림 · Full 반쯤 돈 몸 (Head + 깃 · 어깨 · 몸통 무늬)
        public enum Turn { Front, Half, Head, Full }

        // 팔 하나 옮기기: Dy 만큼 올리고(−, 윗부분은 어깨에 가려진다) y From 아래를 Dx 만큼 옆으로 (From 0 = 팔 전체). 화면 기준 + = 오른쪽 (반쯤 돈 칸에서 가는 쪽)
        public struct ArmMove { public int Dx, Dy, From; }

        // 걷기 한 칸: 바탕 · 다리 들기(Lift) · 내딛기(Step, 다리 아래 y 44~47 을 옆으로, + = 가는 쪽) · 허리 위(Bob, − 가 위) · 두 팔 · 발먼지 칸(Land) · 길이(Sec, 0 이면 1/WalkFps 초)
        public struct Cel
        {
            public Turn Turn;
            public int LiftL, LiftR, StepL, StepR, Bob;
            public ArmMove ArmL, ArmR;
            public bool Land;
            public float Sec;
        }

        public const float WalkFps = 8;         // 박자 (칸/초) — 걷는 속도 72 도트/초 기준 (시안 값, 한 바퀴 0.5초 · 한 걸음 18도트)
        static readonly ArmMove FarArmHidden = new ArmMove { Dx = -1 };     // 반쯤 돈 몸: 먼 팔(화면 오른팔)이 몸 뒤로 1 숨는다

        // 시작: 돌아보기 (이동은 늦추지 않는다 — 발은 바로 움직이고 칸만 여기부터)
        public static readonly Cel[] WalkStart =
        {
            new Cel { Turn = Turn.Half, Sec = 0.06f },
        };

        // 걷기 4칸: 왼발 내딛기 · 모음 · 오른발 내딛기 · 모음 (보고 9.2 G 표)
        public static readonly Cel[] WalkLoop =
        {
            new Cel { Turn = Turn.Full, LiftL = 1, StepL = 1, StepR = -1, ArmL = new ArmMove { Dx = -1, From = 38 }, ArmR = new ArmMove { Dx = -1, Dy = -1 }, Land = true },
            new Cel { Turn = Turn.Full, Bob = -1, ArmR = FarArmHidden },
            new Cel { Turn = Turn.Full, LiftR = 1, StepR = 1, StepL = -1, ArmL = new ArmMove { Dx = 1, Dy = -1, From = 38 }, ArmR = new ArmMove { Dx = -2 }, Land = true },
            new Cel { Turn = Turn.Full, Bob = -1, ArmR = FarArmHidden },
        };

        // 멈춤: 돌아서 섬 → 돌아오기 → (앞모습 대기)
        public static readonly Cel[] WalkStop =
        {
            new Cel { Turn = Turn.Full, ArmR = FarArmHidden, Sec = 0.07f },
            new Cel { Turn = Turn.Half, Sec = 0.07f },
        };

        // 발먼지 (11/06 사용자 "발먼지 키고"): 내딛는 칸(Land)에 들어설 때 가는 쪽 뒤 DustBack 도트, 직원 마지막 줄에서 1도트 점 둘이 뒤로 · 위로 날아가며 사라진다.
        // 직원과 같은 도트 층에 코드로 그린다 (입자 시스템 아님). Back: DustBack 에서 더 뒤로, Vx: 뒤로 도트/초, Vy: 위로 도트/초, Life: 초. 색은 팔레트 v2
        public struct Puff { public int Back; public float Vx, Vy, Life; public Color32 Color; }
        public const int DustBack = 6;
        public const float DustFade = 0.12f;    // 남은 시간이 이보다 짧아지면 흐려진다
        public static readonly Puff[] DustPuffs =
        {
            new Puff { Back = 0, Vx = 14, Vy = 10, Life = 0.2f, Color = PixelLayer.Hex(0xcfd1cf) },
            new Puff { Back = 2, Vx = 22, Vy = 4, Life = 0.16f, Color = PixelLayer.Hex(0xe6e4dc) },
        };

        // 시작 · 걷기 · 멈춤 칸을 한 줄로 (미리 그려 두는 곳 — Day2D 짐 상자 직원)
        public static int CelCount => WalkStart.Length + WalkLoop.Length + WalkStop.Length;
        public static Cel CelAt(int i) =>
            i < WalkStart.Length ? WalkStart[i] : i < WalkStart.Length + WalkLoop.Length ? WalkLoop[i - WalkStart.Length] : WalkStop[i - WalkStart.Length - WalkLoop.Length];

        // ---------- 찍기 ----------

        // 기울기: row 줄이 옆으로 밀리는 도트
        public static int LeanAt(int row, int lean) =>
            row >= LegTop || lean == 0 ? 0 : Mathf.RoundToInt(lean * Mathf.Clamp01((LegTop - row) / (float)(LegTop - HeadTop)));

        static bool IsArm(int fx, int fy) =>
            fy >= ArmTop && fy <= ArmBottom && ((fx >= ArmLx && fx <= ArmLx + 2) || (fx >= ArmRx && fx <= ArmRx + 2));

        // 앞모습 (서 있을 때 · 시험 중 · 판정 뒤). 왼쪽 위 (x, y) 에 찍는다. liftL · liftR: 그 다리를 들어 올린 도트, bob: 허리 위가 올라간 도트(음수, 다리가 그만큼 늘어난다),
        // lean: 기울기, noArms: 늘어진 두 팔을 지운다 (팔을 따로 그릴 때)
        public static void Paint(PixelLayer g, DotSheet s, int x, int y, int liftL = 0, int liftR = 0, int bob = 0, int lean = 0, bool noArms = false) =>
            Paint(g, s, x, y, new Cel { LiftL = liftL, LiftR = liftR, Bob = bob }, lean, noArms, false);

        // 칸 하나를 찍는다. s 는 그 칸의 바탕(앞모습이면 대기 그림, 걷기 칸이면 TurnBase), flip 이면 다 그린 칸을 x' = 47 − x 로 뒤집는다 (왼쪽으로 갈 때 — 몸 가운데 23.5 가 축이라 몸이 제자리).
        // 그리는 순서 (시안 paintFront): 다리(화면 오른쪽 → 왼쪽 — 반쯤 돈 칸에서 가까운 왼쪽 다리가 겹치면 앞에) → 늘어진 팔(몸 뒤) → 몸 · 머리(팔 칸 빼고)
        public static void Paint(PixelLayer g, DotSheet s, int x, int y, in Cel c, int lean = 0, bool noArms = false, bool flip = false)
        {
            void P(int fx, int fy, Color32 col) => g.Put(x + (flip ? Size - 1 - fx : fx), y + fy, col);

            var ink = Outline(s);
            int bob = c.Bob;
            // 1 다리: 몸이 올라가면 첫 다리 줄을 늘이고, 든 다리는 아래부터 줄인다 (발은 바닥에 남는다). 내딛기는 다리 아래를 옆으로
            for (var side = 0; side < 2; side++)
            {
                var left = side == 1;
                int lift = left ? c.LiftL : c.LiftR, step = left ? c.StepL : c.StepR;
                int fx0 = left ? 0 : FootX, fx1 = left ? FootX : s.FrameW;
                for (var ry = LegTop + 1 + Mathf.Min(0, bob); ry < s.H; ry++)
                {
                    var sy = Mathf.Max(ry, LegTop + 1) + lift;
                    if (sy >= s.H) continue;
                    var dx = ry >= LegStepFrom ? step : 0;
                    for (var fx = fx0; fx < fx1; fx++) P(fx + dx, ry, s.At(0, fx, sy));
                }
            }
            // 2 늘어진 두 팔 (몸 뒤에 먼저 — 올린 팔의 윗부분은 어깨에 가려진다)
            if (!noArms)
                for (var k = 0; k < 2; k++)
                {
                    var a = k == 0 ? c.ArmL : c.ArmR;
                    var ax = k == 0 ? ArmLx : ArmRx;
                    for (var fy = ArmTop; fy <= ArmBottom; fy++)
                        for (var fx = ax; fx <= ax + 2; fx++)
                            P(fx + LeanAt(fy, lean) + (fy >= a.From ? a.Dx : 0), fy + bob + a.Dy, s.At(0, fx, fy));
                }
            // 3 몸 · 머리 (허리 위, 팔 칸 빼고). noArms 면 팔이 있던 자리의 몸 외곽을 그린다
            for (var fy = 0; fy <= LegTop; fy++)
            {
                var dx = LeanAt(fy, lean);
                for (var fx = 0; fx < s.FrameW; fx++)
                {
                    if (IsArm(fx, fy)) continue;
                    var col = s.At(0, fx, fy);
                    if (noArms && fy >= ArmTop && fy < ArmBottom && (fx == ArmLx + 3 || fx == ArmRx - 1)) col = ink;
                    P(fx + dx, fy + bob, col);
                }
            }
        }

        // ---------- 반쯤 돌기 바탕 (보고 9.1, 시안 turnBase) ----------
        // 대기 그림에서 얼굴 표정 · 먼 귀 · 모자 줄(머리 윤기) · 앞머리 (Full 이면 깃 · 어깨 · 몸통 무늬도) 를 가는 쪽(오른쪽)으로 옮긴 그림.
        // 디자이너 PNG 는 그대로 두고, 대기 그림 · 바탕마다 한 번 만들어 둔다

        static readonly Dictionary<(DotSheet, Turn), DotSheet> Turned = new Dictionary<(DotSheet, Turn), DotSheet>();

        // 모자 가운데 줄(실험실 복장, 주황 — y 13~17, x 22~27, 색은 (25, 15)) · 머리 윤기(사무실 복장, 짙은 회색 — y 16, x 20~27, 색은 (23, 16))
        static void HeadMark(bool office, out int y0, out int y1, out int x0, out int x1, out Vector2Int colorAt)
        {
            if (office) { y0 = 16; y1 = 16; x0 = 20; x1 = 27; colorAt = new Vector2Int(23, 16); }
            else { y0 = 13; y1 = 17; x0 = 22; x1 = 27; colorAt = new Vector2Int(25, 15); }
        }

        static bool Same(Color32 p, Color32 q) => p.r == q.r && p.g == q.g && p.b == q.b && p.a == q.a;

        public static DotSheet TurnBase(DotSheet s, Turn mode)
        {
            if (s == null || mode == Turn.Front) return s;
            if (Turned.TryGetValue((s, mode), out var made)) return made;
            int w = s.FrameW, h = s.H;
            var src = new Color32[w * h];
            for (var yy = 0; yy < h; yy++)
                for (var xx = 0; xx < w; xx++) src[yy * w + xx] = s.At(0, xx, yy);
            var dst = (Color32[])src.Clone();
            Color32 At(int x, int y) => src[y * w + x];
            void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) dst[y * w + x] = c; }

            var ink = At(ArmLx, 36);
            var skin = At(24, 23);
            int near = mode == Turn.Half ? 1 : 2, far = 1;
            // 1 얼굴 표정 (y 21~29, x 18~29 의 외곽선 색 = 눈썹 · 눈 · 입): 살색으로 지우고 옮겨 찍는다 — 가까운 쪽(x ≤ 24) near, 먼 쪽 far
            var feats = new List<Vector2Int>();
            for (var y = 21; y <= 29; y++)
                for (var x = 18; x <= 29; x++)
                    if (Same(At(x, y), ink)) { feats.Add(new Vector2Int(x, y)); Set(x, y, skin); }
            foreach (var f in feats) Set(f.x + (f.x <= 24 ? near : far), f.y, ink);
            // 2 먼 귀 닫기 (x 32 외곽선, x 33 비움)
            if (mode != Turn.Half)
                for (var y = 24; y <= 25; y++) { Set(32, y, ink); Set(33, y, default); }
            // 3 모자 가운데 줄 · 머리 윤기: 그 색 픽셀을 near 옮기고 빈 자리는 왼쪽 이웃 색
            HeadMark(s.Name != null && s.Name.Contains("office"), out var my0, out var my1, out var mx0, out var mx1, out var markAt);
            var mark = At(markAt.x, markAt.y);
            var xs = new List<int>();
            for (var y = my0; y <= my1; y++)
            {
                xs.Clear();
                for (var x = mx0; x <= mx1; x++) if (Same(At(x, y), mark)) xs.Add(x);
                if (xs.Count == 0) continue;
                var fill = At(xs[0] - 1, y);
                foreach (var x in xs) Set(x, y, fill);
                foreach (var x in xs) Set(x + near, y, mark);
            }
            // 4 앞머리 · 모자 아랫줄 (y 20)
            ShiftSpan(src, dst, w, 20, near);
            if (mode == Turn.Full)
            {
                for (var x = w - 1; x >= 0; x--) Set(x, 31, x >= 1 ? At(x - 1, 31) : default);     // 5 깃을 통째로 1
                ShiftSpan(src, dst, w, 32, 1);                                                      // 6 어깨
                ShiftSpan(src, dst, w, 33, 1);
                for (var y = 34; y <= 40; y++) ShiftSpan(src, dst, w, y, 1, 20, 27);               // 7 몸통 무늬 (넥타이 · 버클 · 단추) — 맨 오른쪽 한 칸은 그대로라 먼 쪽이 1 좁아진다
            }
            made = DotSheet.FromPixels($"{s.Name} {mode}", w, h, dst);
            Turned[(s, mode)] = made;
            return made;
        }

        // y 줄의 [a, b] 안쪽을 sh 만큼 오른쪽으로 — 맨 왼쪽 칸 색을 늘이고 맨 오른쪽 칸은 그대로. a < 0 이면 그 줄 양 끝 외곽선 안쪽
        static void ShiftSpan(Color32[] src, Color32[] dst, int w, int y, int sh, int a = -1, int b = -1)
        {
            if (a < 0)
            {
                int l = -1, r = -1;
                for (var x = 0; x < w; x++)
                    if (src[y * w + x].a != 0) { if (l < 0) l = x; r = x; }
                if (l < 0) return;
                a = l + 1;
                b = r - 1;
            }
            for (var x = a; x < b; x++) dst[y * w + x] = src[y * w + Mathf.Max(a, x - sh)];
            dst[y * w + b] = src[y * w + b];
        }

        // ---------- 장비를 잡는 팔 ----------

        // 어깨의 층 좌표 (Paint 와 같은 x, y, bob, lean)
        public static Vector2Int Shoulder(Vector2Int sh, int x, int y, int bob, int lean) =>
            new Vector2Int(x + sh.x + LeanAt(sh.y, lean), y + sh.y + bob);

        // 어깨(칸 좌표) → 손(층 좌표)의 팔: 외곽 · 소매 · 손. 색은 그 그림에서 가져온다 (새 팔레트)
        public static void Arm(PixelLayer g, DotSheet s, Vector2Int shoulder, Vector2Int hand)
        {
            var ink = Outline(s);
            g.Thick(shoulder.x, shoulder.y, hand.x, hand.y, 4, ink);
            g.Thick(shoulder.x, shoulder.y, hand.x, hand.y, 2, Sleeve(s));
            Hand(g, s, hand);
        }

        // 손 하나 (3×3 살색 + 외곽)
        public static void Hand(PixelLayer g, DotSheet s, Vector2Int hand)
        {
            g.R(hand.x - 2, hand.y - 2, 5, 5, Outline(s));
            g.R(hand.x - 1, hand.y - 1, 3, 3, Skin(s));
        }
    }

    // 직원 표정 · 동작 시트 spr_worker_lab_emote · spr_worker_office_emote 14칸의 칸 번호 (T-058, 디자이너 11/14 — 위 작업복 · 아래 정장 그림을 칸 순서대로)
    public static class WorkerEmote
    {
        public const int Count = 14;
        public const int Force1 = 0, Force2 = 1, Force3 = 2;           // 힘주기 1 결심 · 2 이악물기 · 3 안간힘
        public const int RopePull = 3, RopeLet = 4;                     // 줄 당기기 · 줄 놓기 움츠림 (낙하)
        public const int Flinch = 5, Surprise = 6;                      // 움찔 · 놀람 (불량 적발)
        public const int Joy1 = 7, Joy2 = 8, Sad1 = 9, Sad2 = 10;       // 기쁨 1 주먹 불끈 · 2 만세 · 좌절 1 · 2
        public const int Box = 11;                                      // 짐 상자 (인사위원회 — 좌절 얼굴 · 상자 · 땀)
        public const int Torch1 = 12, Torch2 = 13;                      // 토치 겨누기 1 실눈 · 2 한쪽 눈 (내열 자세 칸에 이미 든 얼굴 — 11/17 사용자 "한쪽 눈 조준")

        // 기쁨 1 ↔ 2 · 좌절 1 ↔ 2 를 번갈아 찍는 박자 (초, ⚠ 통합이 정한 초기값 — 디자이너 시트에 칸 시간이 없다)
        public const float JoyBeat = 0.3f, SadBeat = 0.5f;

        public static int Alternate(float t, float beat, int a, int b) => Mathf.FloorToInt(t / beat) % 2 == 0 ? a : b;
    }

    // 걷는 직원의 걷기 칸 고르기 (T-052, 시안 step · curFrame 그대로): 서 있음 → 시작(돌아보기) → 걷기 4칸 되풀이 → 멈춤(돌아서 섬 · 돌아오기) → 서 있음.
    // 이동은 늦추지 않는다 — 발은 누르는 대로 바로 움직이고 칸만 시작 칸부터 간다 (입력 반응은 즉시, 직원 동작은 뒤따라). 발먼지도 여기서 띄운다 (부모 좌표에 남는다)
    public sealed class WorkerWalk
    {
        enum Mode { Idle, Start, Walk, Stop }

        struct Mote { public float X, Y, Vx, Vy, Life; public Color32 Color; }

        readonly List<Mote> dust = new List<Mote>();
        Mode mode;
        float t;
        int key;

        // 가는 쪽 (걷기 칸을 뒤집을지). 멈춤 칸도 마지막으로 간 쪽을 본다
        public bool FaceLeft { get; private set; }

        // 지금 칸의 번호 (WorkerSprite.CelAt — 시작 · 걷기 · 멈춤을 한 줄로), 서 있으면 −1
        public int Index { get; private set; } = -1;

        // 걸음소리를 내지 않는다 (타이틀 뒤 직원 — 11/17 사용자 "타이틀 직원은 걷는 소리 빼", T-074). 발먼지는 그대로
        public bool Quiet { get; set; }

        // dt: 실제 시간, moving: 이번 프레임에 발이 움직였는지, faceLeft: 가는 쪽, can: 걷기 칸을 써도 되는지 (장비를 잡거나 힘줄 때는 바로 앞모습),
        // foot: 발 가운데 x (부모 좌표), ground: 직원 마지막 줄 y (부모 좌표 — 발먼지가 나는 줄)
        public void Tick(float dt, bool moving, bool faceLeft, bool can, float foot, int ground)
        {
            if (!can) { mode = Mode.Idle; t = 0; }
            else if (moving)
            {
                FaceLeft = faceLeft;
                if (mode == Mode.Idle || mode == Mode.Stop) { mode = WorkerSprite.WalkStart.Length > 0 ? Mode.Start : Mode.Walk; t = 0; }
            }
            else if (mode == Mode.Walk || mode == Mode.Start) { mode = WorkerSprite.WalkStop.Length > 0 ? Mode.Stop : Mode.Idle; t = 0; }
            t += dt;
            var startSec = Sec(WorkerSprite.WalkStart);
            if (mode == Mode.Start && t >= startSec) { t -= startSec; mode = Mode.Walk; }
            if (mode == Mode.Stop && t >= Sec(WorkerSprite.WalkStop)) { mode = Mode.Idle; t = 0; }

            // 지금 칸 · 내딛는 칸에 들어서면 발먼지
            var k = Pick(out var index);
            Index = index;
            if (k != key)
            {
                key = k;
                if (index >= 0 && WorkerSprite.CelAt(index).Land)
                {
                    if (!Quiet) Sfx.Play("room.step");     // 발이 닿는 칸 (발먼지와 같은 때)
                    var dir = FaceLeft ? -1 : 1;
                    var fx = Mathf.FloorToInt(foot + 0.5f);
                    foreach (var p in WorkerSprite.DustPuffs)
                        dust.Add(new Mote { X = fx - dir * (WorkerSprite.DustBack + p.Back), Y = ground, Vx = -dir * p.Vx, Vy = -p.Vy, Life = p.Life, Color = p.Color });
                }
            }
            for (var i = dust.Count - 1; i >= 0; i--)
            {
                var d = dust[i];
                d.X += d.Vx * dt;
                d.Y += d.Vy * dt;
                d.Life -= dt;
                if (d.Life <= 0) dust.RemoveAt(i);
                else dust[i] = d;
            }
        }

        // 지금 칸 (서 있으면 false — 앞모습 대기)
        public bool Cel(out WorkerSprite.Cel cel)
        {
            cel = Index >= 0 ? WorkerSprite.CelAt(Index) : default;
            return Index >= 0;
        }

        // 발먼지를 층 g 에 그린다. shift: 부모 좌표 → 그 층 좌표로 뺄 x
        public void DrawDust(PixelLayer g, int shift)
        {
            foreach (var d in dust)
            {
                var c = d.Color;
                c.a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(d.Life / WorkerSprite.DustFade));
                g.R(Mathf.FloorToInt(d.X + 0.5f) - shift, Mathf.FloorToInt(d.Y + 0.5f), 1, 1, c);
            }
        }

        public void Reset()
        {
            mode = Mode.Idle;
            t = 0;
            key = 0;
            Index = -1;
            dust.Clear();
        }

        // 칸이 바뀌었는지 보는 열쇠 (같은 칸이라도 걷기 한 바퀴가 지나면 다르다) 와 칸 번호
        int Pick(out int index)
        {
            int ns = WorkerSprite.WalkStart.Length, nl = WorkerSprite.WalkLoop.Length;
            switch (mode)
            {
                case Mode.Start: index = At(WorkerSprite.WalkStart, t); return 1 + 4 * index;
                case Mode.Stop: index = At(WorkerSprite.WalkStop, t); var i = index; index += ns + nl; return 3 + 4 * i;
                case Mode.Walk:
                {
                    var loop = Sec(WorkerSprite.WalkLoop);
                    var n = Mathf.FloorToInt(t / loop);
                    var j = At(WorkerSprite.WalkLoop, t - n * loop);
                    index = ns + j;
                    return 2 + 4 * (j + 16 * n);
                }
                default: index = -1; return 0;
            }
        }

        static float Len(in WorkerSprite.Cel c) => c.Sec > 0 ? c.Sec : 1f / WorkerSprite.WalkFps;

        static float Sec(WorkerSprite.Cel[] seq)
        {
            var s = 0f;
            foreach (var c in seq) s += Len(c);
            return s;
        }

        static int At(WorkerSprite.Cel[] seq, float t)
        {
            var acc = 0f;
            for (var i = 0; i < seq.Length; i++)
            {
                acc += Len(seq[i]);
                if (t < acc) return i;
            }
            return seq.Length - 1;
        }
    }
}
