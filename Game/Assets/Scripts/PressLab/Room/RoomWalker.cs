using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // 걷는 방의 직원 발 자리 (방마다 하나). 바닥을 누른 자리나 물건의 범위까지 걷고, 키보드 A·D(←→)로도 걷는다.
    // 입력에 바로 반응한다: 가속·감속 없이 같은 속도로 걷고, 떼거나 닿으면 그 자리에 선다 (압착실 10/29 그대로).
    // 자동 이동(사무실 팩스)은 입력을 받지 않고 끝까지 걷는다. 물건 번호는 방마다의 Spot 을 int 로 받는다 (−1 이면 없음).
    public sealed class RoomWalker
    {
        public const int None = -1;

        readonly float minX, maxX;
        float? goal;
        float speed;

        public float Foot { get; private set; }
        public bool FaceLeft { get; private set; }
        public bool Walking { get; private set; }
        public bool Auto { get; private set; }       // 자동 이동 중 (다른 입력을 받지 않는다)
        public int Pending { get; private set; } = None;
        public float Speed { get; }

        public RoomWalker(float minX, float maxX, float speed, float start)
        {
            this.minX = minX;
            this.maxX = maxX;
            Speed = speed;
            this.speed = speed;
            Foot = start;
        }

        // 키보드 방향: A·← 는 −1, D·→ 는 +1
        public static int KeyDir()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0;
            var dir = 0;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir--;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir++;
            return dir;
        }

        public void Place(float x, bool faceLeft)
        {
            Stop();
            Foot = Mathf.Clamp(x, minX, maxX);
            FaceLeft = faceLeft;
            Walking = false;
        }

        public void Stop()
        {
            goal = null;
            Pending = None;
            Auto = false;
            speed = Speed;
        }

        public void WalkTo(float x)
        {
            if (Auto) return;
            Pending = None;
            goal = Mathf.Clamp(x, minX, maxX);
        }

        // 물건까지: 발이 그 물건의 범위 [lo, hi] 에 들 때까지만 걷는다 (지시서 6-2). 닿으면 Step 이 그 물건 번호를 돌려준다
        public void GoTo(int spot, float lo, float hi)
        {
            if (Auto) return;
            Pending = spot;
            goal = Mathf.Clamp(Foot, lo, hi);
        }

        // 바닥을 누른 채 끌면 목표를 따라 옮긴다 (물건으로 가는 중이 아닐 때만)
        public void Drag(float x)
        {
            if (!Auto && Pending == None && goal.HasValue) goal = Mathf.Clamp(x, minX, maxX);
        }

        public void AutoTo(int spot, float standX, float autoSpeed)
        {
            Pending = spot;
            goal = standX;
            Auto = true;
            speed = autoSpeed;
        }

        // free: 지금 걸을 수 있는가 (창·시험·화면 전환 중이면 아니다). 자동 이동은 free 와 상관없이 끝까지 간다.
        // 물건까지 닿으면 그 물건 번호를, 아니면 None 을 돌려준다. moved 는 이번 프레임에 발이 움직였는지.
        public int Step(float dt, bool free, out bool moved)
        {
            moved = false;
            var dir = free && !Auto ? KeyDir() : 0;
            if (dir != 0)
            {
                goal = null;
                Pending = None;
                var next = Mathf.Clamp(Foot + dir * Speed * dt, minX, maxX);
                moved = next != Foot;
                Foot = next;
                FaceLeft = dir < 0;
            }
            else if (goal.HasValue && (free || Auto))
            {
                var d = goal.Value - Foot;
                var step = speed * dt;
                if (Mathf.Abs(d) <= step)
                {
                    moved = d != 0;
                    Foot = goal.Value;
                    var arrived = Pending;
                    Stop();
                    Walking = moved;
                    return arrived;
                }
                Foot += Mathf.Sign(d) * step;
                FaceLeft = d < 0;
                moved = true;
            }
            else goal = null;
            Walking = moved;
            return None;
        }

        public void SetFoot(float x)
        {
            Stop();
            Foot = Mathf.Clamp(x, minX, maxX);
        }
    }
}
