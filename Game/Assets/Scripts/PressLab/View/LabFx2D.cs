using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // 낙하실·내열실의 파편·입자·녹은 방울·섬광 (시안 R03-R04_labs.html 의 frags·parts·drips 를 그대로 옮긴 단순 물리).
    // 시안처럼 매 프레임 층에 다시 그린다 — 파편 수가 적고 층이 작아 압착실(PressBay2D 의 스프라이트 조각·Shuriken)보다 단순하게 둔다.
    // 좌표는 방 도트 (320×180, 왼쪽 위 원점, 아래로 +y).
    public sealed class LabFx2D
    {
        sealed class Frag
        {
            public float X, Y, Vx, Vy;
            public int W, H, Ground;
            public Color32 C;
            public bool Rest, OnShelf;
        }

        sealed class Part
        {
            public float X, Y, Vx, Vy, Life, Max, Grow, Grav, Drag, A;
            public int S;
            public Color32 C;
        }

        sealed class Drip
        {
            public float X, Y, Vy;
            public bool Rest;
        }

        const int W = PixelLayer.ScreenW;
        readonly int floorY;
        readonly RectInt shelf;         // 파편이 먼저 떨어지는 받침 (낙하 모루 · 압착 가압판처럼). 가로 xMin~xMax, 윗면 y
        readonly List<Frag> frags = new List<Frag>();
        readonly List<Part> parts = new List<Part>();
        readonly List<Drip> drips = new List<Drip>();
        readonly SpriteRenderer flash;
        float flashA;

        public System.Func<float, float> DripGround;    // 녹은 방울이 멈추는 높이 (x → y). 없으면 바닥
        public int FragmentCount => frags.Count;

        public LabFx2D(Transform parent, Material material, int floorY, RectInt shelf)
        {
            this.floorY = floorY;
            this.shelf = shelf;
            // 섬광은 화면 전체를 덮는다 (사방으로 한 화면씩 더 넓혀 흔들려도 끝이 비지 않게)
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Flash" };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            flash = new GameObject("Flash").AddComponent<SpriteRenderer>();
            flash.transform.SetParent(parent, false);
            flash.transform.localPosition = new Vector3(-W, 2 * PixelLayer.ScreenH, 0);
            flash.transform.localScale = new Vector3(3 * W, 3 * PixelLayer.ScreenH, 1);
            flash.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0, 1), 1, 0, SpriteMeshType.FullRect);
            flash.sharedMaterial = material;
            flash.sortingOrder = 30;
            flash.color = new Color(1, 1, 1, 0);
        }

        static float Rand(float a, float b) => Random.Range(a, b);

        public void Flash(float a) => flashA = Mathf.Max(flashA, a);

        public void Clear()
        {
            frags.Clear();
            parts.Clear();
            drips.Clear();
            flashA = 0;
            flash.color = new Color(1, 1, 1, 0);
        }

        public void AddFrag(float x, float y, int w, int h, Color32 c, float vx, float vy, int ground, bool onShelf) =>
            frags.Add(new Frag { X = x, Y = y, W = w, H = h, C = c, Vx = vx, Vy = vy, Ground = ground, OnShelf = onShelf });

        public void AddPart(float x, float y, float vx, float vy, float max, Color32 c, int s, float grow, float grav, float drag, float a) =>
            parts.Add(new Part { X = x, Y = y, Vx = vx, Vy = vy, Max = max, C = c, S = s, Grow = grow, Grav = grav, Drag = drag, A = a });

        public void AddDrip(float x, float y, float vy) => drips.Add(new Drip { X = x, Y = y, Vy = vy });

        // 먼지 (시안 puff)
        public void Puff(float x, float y, int n, Color32 c, float spread)
        {
            for (var i = 0; i < n; i++)
                AddPart(x + Rand(-spread, spread), y + Rand(-2, 2), Rand(-40, 40), Rand(-30, -2), Rand(0.6f, 1.3f), c, Random.Range(1, 3), 2, -6, 2.2f, 0.7f);
        }

        // 튀는 조각·불티 (시안 chips)
        public void Chips(float x, float y, int n, Color32[] cols, float sp0, float sp1)
        {
            for (var i = 0; i < n; i++)
            {
                float a = Rand(-Mathf.PI * 0.95f, -Mathf.PI * 0.05f), sp = Rand(sp0, sp1);
                AddPart(x, y, Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, Rand(0.4f, 1.0f), cols[Random.Range(0, cols.Length)], 1, 0, 320, 0.4f, 1);
            }
        }

        public void Update(float dt, float realDt)
        {
            flashA = Mathf.Max(0, flashA - realDt * 4);
            flash.color = new Color(1, 1, 1, flashA);
            if (dt <= 0) return;
            foreach (var f in frags)
            {
                if (f.Rest) continue;
                f.Vy += 330 * dt; f.X += f.Vx * dt; f.Y += f.Vy * dt;
                var ground = f.Ground;
                if (f.OnShelf && f.X + f.W > shelf.xMin && f.X < shelf.xMax && f.Y + f.H <= shelf.y + 3 && f.Vy > 0) ground = shelf.y;
                else if (f.Y + f.H > shelf.y + 3) f.OnShelf = false;
                if (f.Y + f.H >= ground)
                {
                    f.Y = ground - f.H;
                    if (Mathf.Abs(f.Vy) < 30) { f.Vy = 0; f.Vx *= 0.55f; if (Mathf.Abs(f.Vx) < 5) { f.Vx = 0; f.Rest = true; } }
                    else { f.Vy *= -0.32f; f.Vx *= 0.7f; }
                }
                if (f.X < 0) { f.X = 0; f.Vx = Mathf.Abs(f.Vx) * 0.5f; }
                if (f.X + f.W > W) { f.X = W - f.W; f.Vx = -Mathf.Abs(f.Vx) * 0.5f; }
            }
            foreach (var d in drips)
            {
                if (d.Rest) continue;
                d.Vy += 220 * dt; d.Y += d.Vy * dt;
                var ground = DripGround != null ? DripGround(d.X) : floorY + 1;
                if (d.Y >= ground) { d.Y = ground; d.Rest = true; }
            }
            for (var i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.Life += dt;
                var damp = Mathf.Max(0, 1 - p.Drag * dt);
                p.Vx *= damp; p.Vy = p.Vy * damp + p.Grav * dt;
                p.X += p.Vx * dt; p.Y += p.Vy * dt;
                if (p.Y > floorY + 12 && p.Grav > 0) { p.Y = floorY + 12; p.Vy *= -0.3f; p.Vx *= 0.6f; }
                if (p.Life >= p.Max) parts.RemoveAt(i);
            }
        }

        // 파편과 녹은 방울 (직원 뒤)
        public void DrawBack(PixelLayer g)
        {
            var shade = PixelLayer.Hex(0x000000, 0.25f);
            foreach (var f in frags) { g.R(f.X, f.Y, f.W, f.H, f.C); g.R(f.X, f.Y + f.H - 1, f.W, 1, shade); }
            foreach (var d in drips)
                g.R(d.X, d.Y, d.Rest ? 2 : 1, d.Rest ? 1 : 2, d.Rest ? PixelLayer.Hex(0x3a2e28) : (Mathf.FloorToInt(d.Y) % 4 < 2 ? PixelLayer.Hex(0xf08a50) : PixelLayer.Hex(0xffb54a)));
        }

        // 입자 (직원 위): 수명에 따라 옅어지고 커진다
        public void DrawFront(PixelLayer g)
        {
            foreach (var p in parts)
            {
                var k = p.Life / p.Max;
                var a = Mathf.Max(0, p.A * (1 - Mathf.Pow(k, 1.6f)));
                var s = Mathf.FloorToInt(p.S + p.Grow * k + 0.5f);
                var c = p.C;
                c.a = (byte)Mathf.RoundToInt(a * c.a);
                g.R(p.X, p.Y, s, s, c);
            }
        }
    }
}
