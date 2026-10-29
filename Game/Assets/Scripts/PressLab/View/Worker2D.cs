using UnityEngine;

namespace Jodal.PressLab
{
    public enum WorkerPose { Idle, Push1, Push2, Push3, Flinch, Joy, Sad }

    // 플레이어 입력을 몸으로 연기하는 도트 직원 (FR-13). 시제품의 코드 도트를 옮긴 임시 그림이다.
    // 입력의 결과(하중·램)는 PressTest 가 즉시 만들고, 직원은 레버 손잡이를 쫓아가고 몸을 천천히 기울이며 따라온다.
    public sealed class Worker2D : MonoBehaviour
    {
        public const int X = 182;   // 발 가운데
        const int FloorY = PressBay2D.FloorY;

        PixelLayer layer;
        float lean, clock;

        public WorkerPose Pose { get; private set; }

        // 걷는 방(Room/PressRoom)에서 쓴다: 발 가운데 x(부모 좌표), 걷는 중인지, 왼쪽을 보는지.
        // 그대로 두면 시험실 자리(X)에 서서 오른쪽(레버)을 본다. 그림은 늘 X 자리에 그리고 층을 옮기거나 뒤집는다.
        public float FootX { get; set; } = X;
        public bool Walking { get; set; }
        public bool FaceLeft { get; set; }

        public void Build(Material material)
        {
            if (layer != null) return;
            layer = PixelLayer.Create("Worker", transform, X - 22, FloorY - 54, 56, 60, 14, material);
        }

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        // knob: 레버 손잡이 위치, holding: 지금 누르고 있는지(힘주기 떨림), cheer: 머리 위 음표, motion: 움직임 줄이기면 0.25
        public void Draw(WorkerPose pose, Vector2Int knob, bool holding, bool cheer, float motion, float realDt)
        {
            Pose = pose;
            clock += realDt;
            var t = clock;
            var foot = Mathf.FloorToInt(FootX + 0.5f);
            transform.localPosition = new Vector3(FaceLeft ? foot + X : foot - X, 0, 0);
            transform.localScale = new Vector3(FaceLeft ? -1 : 1, 1, 1);
            knob.x -= foot - X;     // 손잡이는 부모 좌표라 그림 좌표로 바꾼다
            var eff = pose == WorkerPose.Push3 ? 3 : pose == WorkerPose.Push2 ? 2 : pose == WorkerPose.Push1 ? 1 : 0;
            // 걷기: 두 박자로 다리를 벌렸다 모으고, 벌릴 때 몸이 1도트 올라간다
            var stride = Walking && eff == 0 ? (Mathf.FloorToInt(t * 8) % 2 == 0 ? 1 : -1) : 0;
            float goalLean = eff == 3 ? 4 : eff == 2 ? 3 : eff == 1 ? 2 : 0;
            if (pose == WorkerPose.Flinch) goalLean = -3;
            lean = Mathf.Lerp(lean, goalLean, 1 - Mathf.Exp(-realDt * 18));
            var ln = Mathf.FloorToInt(lean + 0.5f);

            var jit = eff == 3 && holding && motion > 0.5f ? (Random.value < 0.5f ? -1 : 0) : 0;
            var bob = pose == WorkerPose.Joy ? -(Mathf.FloorToInt(t * 6) % 2) : stride > 0 ? -1 : 0;
            var breath = stride == 0 && (pose == WorkerPose.Idle || pose == WorkerPose.Sad) ? Mathf.FloorToInt(t * 1.6f) % 2 : 0;
            var sad = pose == WorkerPose.Sad ? 1 : 0;
            var wx = X + jit;
            var by = FloorY - 19 + breath + bob + sad;
            var bx = wx - 6 + ln;
            int hx = bx - 2, hy = by - 13 + sad;
            var ink = PixelLayer.Ink;
            var g = layer;
            g.Clear();

            g.R(wx - 9, FloorY, 18, 2, C(0x000000, 0.35f));
            int backLegX = wx - 6 - (eff >= 2 ? 1 : 0) - stride, frontLegX = wx + 1 + (eff >= 2 ? 1 : 0) + stride;
            var legTop = FloorY - 8 + bob;
            g.OR(backLegX, legTop, 4, FloorY - legTop, C(0x39465a)); g.OR(frontLegX, legTop, 4, FloorY - legTop, C(0x39465a));
            g.R(backLegX - 1, FloorY - 2, 5, 2, C(0x15181d)); g.R(frontLegX, FloorY - 2, 5, 2, C(0x15181d));

            Vector2Int sh1 = new Vector2Int(bx + 2, by + 2), sh2 = new Vector2Int(bx + 10, by + 2), h1, h2;
            if (eff > 0) { h2 = new Vector2Int(knob.x - 1, knob.y + 1); h1 = new Vector2Int(knob.x - 4, knob.y + 3); }
            else if (pose == WorkerPose.Joy) { h1 = new Vector2Int(bx - 3, by - 7); h2 = new Vector2Int(bx + 15, by - 7); }
            else if (pose == WorkerPose.Flinch) { h1 = new Vector2Int(bx + 1, by - 4); h2 = new Vector2Int(bx + 11, by - 4); }
            else { h1 = new Vector2Int(bx - 1, by + 9); h2 = new Vector2Int(bx + 13, by + 9); }

            g.Thick(sh1.x, sh1.y, h1.x, h1.y, 4, ink); g.Thick(sh1.x, sh1.y, h1.x, h1.y, 2, C(0xdfe4e8));
            g.OR(bx, by, 12, 11, C(0xf4f6f8)); g.R(bx + 5, by, 2, 7, C(0x2f6fb5)); g.R(bx + 5, by + 7, 2, 1, C(0x244f86));
            g.R(bx + 1, by + 4, 2, 3, C(0x3d7dff)); g.R(bx, by + 9, 12, 1, C(0x2b3240));
            g.OR(hx, hy, 16, 13, C(0xf6d3b3));
            g.R(hx, hy, 16, 3, C(0x4a3426)); g.R(hx, hy + 3, 2, 4, C(0x4a3426)); g.R(hx + 14, hy + 3, 2, 4, C(0x4a3426));
            Face(hx, hy, pose, eff);
            g.OR(hx, hy - 4, 16, 4, C(0xf2c94c)); g.R(hx + 3, hy - 3, 4, 1, C(0xfbe29a)); g.R(hx + 7, hy - 4, 2, 4, C(0xe2b33a));
            g.OR(hx - 2, hy, 20, 1, C(0xd4a72c));
            g.Thick(sh2.x, sh2.y, h2.x, h2.y, 4, ink); g.Thick(sh2.x, sh2.y, h2.x, h2.y, 2, C(0xf4f6f8));
            g.OR(h1.x - 1, h1.y - 1, 3, 3, C(0xf6d3b3)); g.OR(h2.x - 1, h2.y - 1, 3, 3, C(0xf6d3b3));

            if (eff >= 2 || pose == WorkerPose.Sad)
            {
                var d = Mathf.FloorToInt(t * 14) % 6;
                g.R(hx + 17, hy + 2 + d, 1, 2, C(0x7cc4de));
                if (eff == 3) g.R(hx - 2, hy + 4 + (d + 3) % 6, 1, 2, C(0x7cc4de));
            }
            if (pose == WorkerPose.Flinch) Bubble(hx + 13, hy - 16, true);
            else if (cheer) Bubble(hx + 13, hy - 16, false);
            g.Apply();
        }

        void Face(int hx, int hy, WorkerPose pose, int eff)
        {
            var g = layer;
            var ink = PixelLayer.Ink;
            int ex1 = hx + 4, ex2 = hx + 10, ey = hy + 6;
            if (pose == WorkerPose.Flinch)
            {
                foreach (var ex in new[] { ex1, ex2 }) { g.R(ex - 1, ey - 1, 4, 4, C(0xffffff)); g.R(ex, ey, 2, 2, ink); }
                g.R(hx + 7, hy + 10, 2, 2, ink);
            }
            else if (pose == WorkerPose.Joy)
            {
                foreach (var ex in new[] { ex1, ex2 }) { g.R(ex, ey + 1, 1, 1, ink); g.R(ex + 1, ey, 1, 1, ink); g.R(ex + 2, ey + 1, 1, 1, ink); }
                g.R(hx + 6, hy + 9, 4, 2, C(0x9c3f36)); g.R(hx + 7, hy + 9, 2, 1, C(0xffffff));
            }
            else if (pose == WorkerPose.Sad)
            {
                foreach (var ex in new[] { ex1, ex2 }) g.R(ex, ey + 1, 2, 1, ink);
                g.R(hx + 3, hy + 4, 2, 1, ink); g.R(hx + 11, hy + 4, 2, 1, ink);
                g.R(hx + 6, hy + 11, 1, 1, ink); g.R(hx + 7, hy + 10, 2, 1, ink); g.R(hx + 9, hy + 11, 1, 1, ink);
                g.R(hx + 2, hy + 3, 12, 2, C(0x5a78c8, 0.35f));
            }
            else if (eff == 3)
            {
                g.R(ex1, ey, 1, 1, ink); g.R(ex1 + 1, ey + 1, 1, 1, ink); g.R(ex1, ey + 2, 1, 1, ink);
                g.R(ex2 + 1, ey, 1, 1, ink); g.R(ex2, ey + 1, 1, 1, ink); g.R(ex2 + 1, ey + 2, 1, 1, ink);
                g.R(hx + 5, hy + 9, 6, 1, ink); g.R(hx + 5, hy + 10, 6, 2, C(0xffffff)); g.R(hx + 7, hy + 10, 1, 2, ink); g.R(hx + 9, hy + 10, 1, 2, ink); g.R(hx + 5, hy + 12, 6, 1, ink);
            }
            else if (eff == 2)
            {
                foreach (var ex in new[] { ex1, ex2 }) g.R(ex, ey, 2, 2, ink);
                g.R(hx + 6, hy + 9, 4, 1, ink); g.R(hx + 6, hy + 10, 4, 1, C(0xffffff)); g.R(hx + 6, hy + 11, 4, 1, ink);
            }
            else
            {
                foreach (var ex in new[] { ex1, ex2 }) { g.R(ex, ey, 2, 3, ink); g.R(ex, ey, 1, 1, C(0xffffff)); }
                g.R(hx + 7, hy + 10, 2, 1, C(0xb0574d));
            }
            g.R(hx + 2, hy + 9, 2, 1, C(0xf2a39a)); g.R(hx + 12, hy + 9, 2, 1, C(0xf2a39a));
        }

        void Bubble(int x, int y, bool alarm)
        {
            var g = layer;
            var ink = PixelLayer.Ink;
            g.OR(x, y, 9, 9, C(0xffffff));
            g.R(x + 2, y + 9, 3, 1, C(0xffffff)); g.R(x + 1, y + 9, 1, 1, ink); g.R(x + 5, y + 9, 1, 1, ink); g.R(x + 2, y + 10, 3, 1, ink);
            if (alarm) { g.R(x + 4, y + 1, 1, 5, C(0xe24b4a)); g.R(x + 4, y + 7, 1, 1, C(0xe24b4a)); }
            else { g.R(x + 5, y + 1, 1, 5, ink); g.R(x + 6, y + 1, 2, 1, ink); g.R(x + 3, y + 5, 3, 2, ink); }
        }
    }
}
