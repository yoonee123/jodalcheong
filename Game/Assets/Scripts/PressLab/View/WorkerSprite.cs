using UnityEngine;

namespace Jodal.PressLab
{
    // 디자이너 직원 대기 그림 (48×48, 앞을 보는 한 장 — spr_worker_office_idle · spr_worker_lab_idle, 11/05 넘김) 을 찍는 법 (T-030).
    // 걷기·효과 그림(T-036)이 오기 전까지 이 한 장을 코드로 움직인다 (11/05 사용자 결정 2):
    //  - 걷기: 다리 줄을 번갈아 1도트 들어 올리고(왼발 · 모음 · 오른발 · 모음), 발을 들 때 몸이 1도트 올라간다
    //  - 기울기: 다리 위를 위로 갈수록 더 옆으로 민다 (머리 끝이 lean 도트, 허리는 0)
    //  - 장비를 잡는 팔(선택): 늘어진 두 팔을 지우고 어깨에서 손까지 짧은 팔을 그림의 색으로 그린다
    // 칸 좌표는 그림 그대로다: 발 가운데 x 24 · 마지막 줄 y 47. 아래 자리(머리 · 어깨 · 팔 · 다리)는 두 대기 그림이 같다.
    public static class WorkerSprite
    {
        public const int Size = 48, FootX = 24;
        const int HeadTop = 12;                 // 머리(안전모) 맨 윗줄
        const int LegTop = 41;                  // 허리 줄. 이 아래가 다리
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

        // 기울기: row 줄이 옆으로 밀리는 도트
        public static int LeanAt(int row, int lean) =>
            row >= LegTop || lean == 0 ? 0 : Mathf.RoundToInt(lean * Mathf.Clamp01((LegTop - row) / (float)(LegTop - HeadTop)));

        // 왼쪽 위 (x, y) 에 찍는다. liftL · liftR: 그 다리를 들어 올린 도트, bob: 허리 위가 올라간 도트(음수, 다리가 그만큼 늘어난다),
        // lean: 기울기, noArms: 늘어진 두 팔을 지운다 (팔을 따로 그릴 때)
        public static void Paint(PixelLayer g, DotSheet s, int x, int y, int liftL = 0, int liftR = 0, int bob = 0, int lean = 0, bool noArms = false)
        {
            var ink = Outline(s);
            for (var fy = 0; fy <= LegTop; fy++)
            {
                var dx = LeanAt(fy, lean);
                for (var fx = 0; fx < s.FrameW; fx++)
                {
                    var c = s.At(0, fx, fy);
                    if (noArms && fy >= ArmTop && fy <= ArmBottom)
                    {
                        if ((fx >= ArmLx && fx <= ArmLx + 2) || (fx >= ArmRx && fx <= ArmRx + 2)) continue;
                        if ((fx == ArmLx + 3 || fx == ArmRx - 1) && fy < ArmBottom) c = ink;      // 팔이 있던 자리의 몸 외곽
                    }
                    g.Put(x + fx + dx, y + fy + bob, c);
                }
            }
            // 다리: 몸이 올라가면 첫 다리 줄을 늘이고, 든 다리는 아래부터 줄인다 (발은 바닥에 남는다)
            for (var ry = LegTop + 1 + Mathf.Min(0, bob); ry < s.H; ry++)
                for (var fx = 0; fx < s.FrameW; fx++)
                {
                    var sy = Mathf.Max(ry, LegTop + 1) + (fx < FootX ? liftL : liftR);
                    if (sy < s.H) g.Put(x + fx, y + ry, s.At(0, fx, sy));
                }
        }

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

        // 걷기 박자 (초당 8 박자, 넷이 한 바퀴): 왼발 들기 · 모음 · 오른발 들기 · 모음. 발을 들 때 몸이 1도트 올라간다
        public static void Step(float t, out int liftL, out int liftR, out int bob)
        {
            var beat = Mathf.FloorToInt(t * 8) % 4;
            liftL = beat == 0 ? 1 : 0;
            liftR = beat == 2 ? 1 : 0;
            bob = beat == 0 || beat == 2 ? -1 : 0;
        }
    }
}
