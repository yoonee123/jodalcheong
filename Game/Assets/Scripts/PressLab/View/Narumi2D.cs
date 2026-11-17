using UnityEngine;

namespace Jodal.PressLab
{
    // 0일차 연수의 안내 캐릭터 — 조달청 마스코트 나르미 (Screens 2.6, GameDesign 3.10 — 11/03 사용자 결정, 공모전 홈페이지가 준 파일이라 써도 된다).
    // 디자이너 보통 한 칸(spr_narumi_idle — 11/11 넘김)이 연결되면 그 그림을 찍고(Art, 아트 적용 2차 2부), 없으면 아래 코드 도트. 다른 코드는 Paint 만 부른다.
    // 캔버스 30×46 도트(방과 같은 6px → 1080p 180×276), 발 아래 끝 y 43, 그림자 y 44~45: 시안 4판 선배 주무관과 같은 크기·자리.
    // 모습은 사용자가 보여 준 나르미 소개 그림(황새 모티브)대로: 큰 둥근 흰 머리와 오른쪽 위로 말린 깃 · 얼굴을 가로지르는 넓은 하늘색 고글과 그 안의 두 눈 ·
    // 작은 주황 부리 · 목의 빨간 스카프(오른쪽 매듭과 꼬리) · 작은 흰 몸 · 끝이 검은 날개 · 뒤의 검은 꼬리 · 짧은 주황 다리와 발.
    // 자세 넷(보통 · 인사 — 날개 흔들기 · 가리키기 — 오른쪽 날개를 뻗음 · 기쁨 — 두 날개 번쩍), 말하는 동안 부리가 열렸다 닫히고 1도트 들썩, 3.4초마다 눈 깜빡임.
    public static class Narumi2D
    {
        public const int W = 30, H = 46;

        public enum Pose { Idle, Wave, Point, Joy }

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        static readonly Color32 Ink = PixelLayer.Ink;
        static readonly Color32 White = C(0xf7f8fa), Shade = C(0xdde3e9);
        static readonly Color32 Tip = C(0x2a2e35), TipHi = C(0x5d6570);
        static readonly Color32 Lens = C(0xd3e5f1), LensLow = C(0xb4cadb), LensHi = C(0xffffff);
        static readonly Color32 Beak = C(0xf59a2a), BeakDark = C(0xc96a12), Mouth = C(0x9c3f36);
        static readonly Color32 Scarf = C(0xe0352b), ScarfDark = C(0xa8241b);

        const int Cx = 15, Foot = 43;

        // 디자이너 나르미 보통 한 칸 (spr_narumi_idle 30×46, 몸 가운데 x 15 · 발 맨 아랫줄 y 43 — 11/11 넘김, 아트 적용 2차 2부). 대화창(RoomUI)이 넣는다.
        // 있으면 이 한 칸이 코드 도트를 대신한다: 응용동작(말하기 · 깜빡임 · 인사 · 가리키기 · 기쁨) 칸이 오기 전까지 지금 코드 움직임 중 어울리는 것만 —
        // 말하는 동안 몸이 1도트 들썩이고, 말이 없으면 천천히 숨 쉬고(1도트 내려앉음), 기쁨은 통통 뛴다. 다리 · 발(ArtLegs 줄부터)은 바닥에 붙어 있고 그림자는 코드.
        // 자세(인사 · 가리키기)는 그림이 없어 보통 한 칸 그대로다 — 가리키기는 대화창의 가리킴 표시(UiKit.PointMark)가 한다
        // 디자이너 6칸 시트 (spr_narumi_emote 180×46 — T-058, 디자이너 11/14)가 연결되면 칸을 그대로 고른다 (몸 움직임 코드 없이):
        // 말하는 동안 보통 ↔ 말하기 (지금 부리 여닫는 박자), 3.4초마다 깜빡임, 인사(Wave) · 가리키기(Point) · 기쁨(Joy) 칸 — 그 자세에서는 말해도 그 칸 그대로(⚠). 그림자는 코드
        public static DotSheet Art;
        public const int ArtIdle = 0, ArtTalk = 1, ArtBlink = 2, ArtWave = 3, ArtPoint = 4, ArtJoy = 5, ArtCels = 6;
        const int ArtLegs = 38;     // 이 줄부터 다리 · 발 (그림 38~43 줄)

        // 그 자세 · 순간의 칸 (6칸 시트일 때)
        public static int CelOf(Pose pose, float t, bool talking, bool still)
        {
            if (pose == Pose.Wave) return ArtWave;
            if (pose == Pose.Point) return ArtPoint;
            if (pose == Pose.Joy) return ArtJoy;
            if (!still && t % 3.4f < 0.12f) return ArtBlink;
            return talking && !still && Mathf.FloorToInt(t * 10) % 2 == 0 ? ArtTalk : ArtIdle;
        }

        // t: 시간(초, 깜빡임·흔들기·들썩임), talking: 대사가 흐르는 중. still 이면 움직임 없이 한 장 (찍기)
        public static void Paint(PixelLayer g, Pose pose, float t, bool talking, bool still = false)
        {
            g.Clear();
            var bob = talking && !still ? Mathf.FloorToInt(t * 7) % 2 : 0;
            var breath = !talking && !still ? Mathf.FloorToInt(t * 1.4f) % 2 : 0;
            var y = breath - bob;       // 몸이 올라가면 −

            g.R(Cx - 9, Foot + 1, 18, 2, C(0x000000, 0.35f));      // 그림자

            if (Art != null && Art.Frames >= ArtCels)
            {
                g.Blit(Art, CelOf(pose, t, talking, still), 0, 0);
                g.Apply();
                return;
            }
            if (Art != null)
            {
                if (pose == Pose.Joy && !still) y = -(Mathf.FloorToInt(t * 5) % 2);     // 기쁨: 통통
                PaintArt(g, y);
                g.Apply();
                return;
            }

            // 짧은 주황 다리와 발 (몸이 들썩여도 바닥에 붙어 있다)
            foreach (var fx in new[] { Cx - 3, Cx + 3 })
            {
                g.R(fx - 1, Foot - 4, 3, 3, Ink);
                g.R(fx, Foot - 4, 1, 2, Beak);
                g.R(fx - 2, Foot - 2, 5, 3, Ink);
                g.R(fx - 1, Foot - 1, 3, 1, Beak);
                g.R(fx, Foot - 2, 1, 1, Beak);
            }

            // 뒤의 검은 꼬리 깃 (몸 오른쪽 아래로 삐죽)
            g.Thick(Cx + 4, 36 + y, Cx + 9, 40 + y, 4, Ink);
            g.Thick(Cx + 4, 36 + y, Cx + 9, 40 + y, 2, Tip);

            // 날개 끝 자리 (자세마다). 어깨는 몸 위쪽 양옆
            var wave = still ? 0 : Mathf.FloorToInt(t * 5) % 2;
            var shL = new Vector2Int(Cx - 5, 29 + y);
            var shR = new Vector2Int(Cx + 5, 29 + y);
            var tipL = pose == Pose.Joy ? new Vector2Int(Cx - 13, 22 + y) : new Vector2Int(Cx - 11, 37 + y);
            var tipR = pose == Pose.Point ? new Vector2Int(Cx + 13, 28 + y)
                : pose == Pose.Wave ? new Vector2Int(Cx + 12 + wave, 22 + y - wave)
                : pose == Pose.Joy ? new Vector2Int(Cx + 13, 22 + y)
                : new Vector2Int(Cx + 11, 37 + y);

            // 몸: 머리보다 작은 흰 몸, 오른쪽에 옅은 그림자
            Egg(g, Cx, 32 + y, 8, 8, Ink);
            Egg(g, Cx, 32 + y, 7, 7, White);
            for (var dy = -3; dy <= 6; dy++) g.R(Cx + Half(7, 7, dy) - 1, 32 + y + dy, 1, 1, Shade);

            // 날개 둘: 몸 옆에서 바깥 아래로 (끝은 검다)
            Wing(g, shL, tipL);
            Wing(g, shR, tipR);

            // 머리: 큰 둥근 흰 머리 + 오른쪽 위로 말린 깃 (테를 먼저 다 깔고 흰 속을 채워 한 덩어리로)
            Egg(g, Cx + 6, 3 + y, 4, 3, Ink);
            Egg(g, Cx + 3, 5 + y, 4, 3, Ink);
            Egg(g, Cx, 15 + y, 12, 11, Ink);
            Egg(g, Cx + 6, 3 + y, 3, 2, White);
            Egg(g, Cx + 3, 5 + y, 3, 2, White);
            Egg(g, Cx, 15 + y, 11, 10, White);
            g.R(Cx + 8, 2 + y, 2, 1, Shade);
            for (var dy = -2; dy <= 7; dy++) g.R(Cx + Half(11, 10, dy) - 1, 15 + y + dy, 1, 1, Shade);

            // 고글: 얼굴을 가로지르는 넓은 하늘색 알 하나 (둥근 끝, 검은 테), 위 왼쪽에 흰 빛, 아래는 조금 짙게. 그 안에 눈 둘
            g.R(Cx - 7, 10 + y, 15, 1, Ink);
            g.R(Cx - 7, 18 + y, 15, 1, Ink);
            g.R(Cx - 8, 11 + y, 1, 7, Ink);
            g.R(Cx + 8, 11 + y, 1, 7, Ink);
            g.R(Cx - 9, 12 + y, 1, 5, Ink);
            g.R(Cx + 9, 12 + y, 1, 5, Ink);
            g.R(Cx - 7, 11 + y, 15, 7, Lens);
            g.R(Cx - 8, 12 + y, 17, 5, Lens);
            g.R(Cx - 7, 17 + y, 15, 1, LensLow);
            g.R(Cx - 7, 12 + y, 3, 1, LensHi);
            g.R(Cx - 8, 13 + y, 1, 1, LensHi);
            var blink = !still && t % 3.4f < 0.12f;
            foreach (var ex in new[] { Cx - 5, Cx + 4 })     // 두 눈 사이 7도트 (11/03 사용자 "미간이 너무 좁아")
            {
                if (blink) { g.R(ex, 15 + y, 2, 1, Ink); continue; }
                g.R(ex, 13 + y, 2, 3, Ink);
                g.R(ex, 13 + y, 1, 1, LensHi);
            }

            // 부리: 고글 바로 아래 작은 주황 세모. 말할 때 아래 부리가 내려가 입이 열린다. 기쁨이면 벌린 채
            var open = pose == Pose.Joy || (talking && !still && Mathf.FloorToInt(t * 10) % 2 == 0);
            g.R(Cx - 2, 19 + y, 5, 1, Ink);
            g.R(Cx - 1, 19 + y, 3, 1, Beak);
            if (open)
            {
                g.R(Cx - 2, 20 + y, 5, 1, Ink);
                g.R(Cx - 1, 20 + y, 3, 1, Mouth);
                g.R(Cx - 2, 21 + y, 5, 1, Ink);
                g.R(Cx - 1, 21 + y, 3, 1, BeakDark);
                g.R(Cx - 1, 22 + y, 3, 1, Ink);
            }
            else
            {
                g.R(Cx - 1, 20 + y, 3, 1, Ink);
                g.R(Cx, 20 + y, 1, 1, BeakDark);
                g.R(Cx, 21 + y, 1, 1, Ink);
            }

            // 빨간 스카프: 머리와 몸 사이 목을 두르고 오른쪽에서 묶어, 꼬리 하나가 오른쪽 위로 날린다
            g.R(Cx - 6, 24 + y, 13, 4, Ink);
            g.R(Cx - 5, 25 + y, 11, 2, Scarf);
            g.R(Cx - 5, 26 + y, 11, 1, ScarfDark);
            g.R(Cx + 5, 23 + y, 4, 5, Ink);                 // 매듭
            g.R(Cx + 6, 24 + y, 2, 3, Scarf);
            g.R(Cx + 8, 22 + y, 5, 1, Ink);                 // 꼬리 (위 끝이 오른쪽으로 길다)
            g.R(Cx + 8, 23 + y, 6, 1, Ink);
            g.R(Cx + 8, 24 + y, 5, 1, Ink);
            g.R(Cx + 8, 25 + y, 3, 1, Ink);
            g.R(Cx + 8, 23 + y, 4, 1, Scarf);
            g.R(Cx + 8, 24 + y, 2, 1, ScarfDark);
            g.Apply();
        }

        // 디자이너 한 칸: 몸(ArtLegs 줄 위)만 y 만큼 옮겨 찍고 다리 · 발은 제자리에. 몸이 올라가면 몸 맨 아랫줄을 한 줄 더 찍어 다리와 이어지게 한다
        static void PaintArt(PixelLayer g, int y)
        {
            var s = Art;
            for (var sy = 0; sy < ArtLegs; sy++)
                for (var sx = 0; sx < s.W; sx++)
                    g.Put(sx, sy + y, s.At(0, sx, sy));
            if (y < 0)
                for (var sx = 0; sx < s.W; sx++) g.Put(sx, ArtLegs - 1, s.At(0, sx, ArtLegs - 1));
            for (var sy = ArtLegs; sy < s.H; sy++)
                for (var sx = 0; sx < s.W; sx++)
                    g.Put(sx, sy, s.At(0, sx, sy));
        }

        // 날개 한쪽: 어깨에서 끝까지 흰 깃(검은 테), 바깥 절반은 검은 깃 끝 (사용자가 보여 준 그림 — 끝이 검다)
        static void Wing(PixelLayer g, Vector2Int sh, Vector2Int tip)
        {
            var mid = Vector2.Lerp(sh, tip, 0.5f);
            g.Thick(sh.x, sh.y, tip.x, tip.y, 5, Ink);
            g.Thick(sh.x, sh.y, mid.x, mid.y, 3, White);
            g.Thick(mid.x, mid.y, tip.x, tip.y, 3, Tip);
            g.R(Mathf.RoundToInt(mid.x), Mathf.RoundToInt(mid.y), 1, 1, TipHi);
        }

        static int Half(int rx, int ry, int dy) => Mathf.FloorToInt(rx * Mathf.Sqrt(Mathf.Max(0, 1 - (dy / (float)ry) * (dy / (float)ry))) + 0.5f);

        static void Egg(PixelLayer g, int cx, int cy, int rx, int ry, Color32 c)
        {
            for (var dy = -ry; dy <= ry; dy++)
            {
                var half = Half(rx, ry, dy);
                g.R(cx - half, cy + dy, half * 2 + 1, 1, c);
            }
        }
    }
}
