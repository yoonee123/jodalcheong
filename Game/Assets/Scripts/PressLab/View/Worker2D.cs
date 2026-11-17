using System;
using UnityEngine;

namespace Jodal.PressLab
{
    // Hold: 장비를 잡고 서 있다 (밸브 핸들·줄·토치, 힘주기 없음 — 숨 쉬기 없이 가만히).
    // Surprise: 놀람 (불량 적발 — 미달 도장이 찍히는 순간 0.6초, 11/17 브레인 결정. 디자이너 표정 칸이 있을 때만 다르게 보인다)
    public enum WorkerPose { Idle, Push1, Push2, Push3, Flinch, Joy, Sad, Hold, Surprise }

    // 머리 위 말풍선 그림: 움찔 "!" · 기쁨 음표
    public enum WorkerMark { None, Alarm, Note }

    // 디자이너 칸 시트 (T-058): 표정 · 동작 14칸 · 실험실 장비 쓰는 자세 (압착 6칸 · 낙하 4칸 · 내열 3칸)
    public enum WorkerArt { None, Emote, Press, Drop, Heat }

    // 시험마다 다른 연기 (압착 밸브 핸들·낙하 줄 당기기·내열 토치 겨누기): 두 손 자리와 힘주기·기울기를 직접 준다.
    // 손은 부모 좌표(이 직원이 걷는 방·시험장의 도트 좌표)다
    public struct WorkerLook
    {
        public WorkerPose Pose;
        public int Eff;                 // 힘주기 0~3. 음수면 자세(Push1~3)에서
        public float? Lean;             // 몸 기울기 (도트, 바로 쓴다). null 이면 힘주기를 부드럽게 따라간다
        public Vector2Int? Front, Back; // 앞손·뒷손. null 이면 자세대로
        public bool Jitter, Sweat;      // 힘주기 3 의 몸 떨림 · 땀
        public WorkerMark Mark;
        public Action<PixelLayer, Vector2Int, Vector2Int> Mid;  // 몸·머리 위, 앞팔 아래에 그릴 것 (그림 좌표의 뒷손·앞손) — 토치
        // 디자이너 칸 (T-058): 그 시트가 연결돼 있으면 이 칸을 그대로 찍고 손 · 팔 · 기울기 · Mid 는 쓰지 않는다 (시트가 없으면 위 값으로 코드 그림).
        // None 이면 Pose 로 표정 칸을 고른다 (움찔 · 놀람 · 기쁨 · 좌절 — Worker2D.EmoteOf)
        public WorkerArt Art;
        public int Cel;
    }

    // 플레이어 입력을 몸으로 연기하는 도트 직원 (FR-13).
    // 입력의 결과(하중·램·추·불꽃)는 시험이 즉시 만들고, 직원은 손잡이를 쫓아가고 몸을 천천히 기울이며 따라온다.
    // 디자이너 대기 그림(idle — 사무실 · 실험실 복장)이 연결돼 있으면 그 한 장을 찍고 지금 코드 효과(기울기 · 떨림 · 땀 · "!" · 음표)만 얹는다 (T-030, 11/05 사용자 결정 2).
    // 디자이너 칸 시트(T-058 — 걷기 7차 · 표정 · 동작 · 장비 쓰는 자세)가 연결돼 있으면 그 칸을 찍는다:
    //  - 걷기: 걷기 7차 시트 (칸 시간 · 발먼지 · 걷는 속도는 걷기 G 그대로 — WorkerWalk). 시트가 없으면 G "반쯤 돌아 걷기"(T-052)
    //  - 시험 중: 시험이 WorkerLook.Art · Cel 로 자세 칸을 고른다 (압착 쥠 · 돌림 · 낙하 쥠 · 당김 · 내열 위 · 가운데 · 아래, 칸마다 힘주기 표정)
    //  - 움찔 · 놀람 · 기쁨 · 좌절: Pose 로 표정 칸 (기울기 · 통통 · 가라앉기 대신). 머리 위 말풍선("!" · 음표)과 힘주기 땀 · 떨림은 코드 그대로 (11/17 브레인 결정)
    // 그림이 없으면(옛 2D 시험실 씬) 시제품의 코드 도트 직원을 그린다.
    public sealed class Worker2D : MonoBehaviour
    {
        public const int X = 182;   // 발 가운데 (그림 좌표)

        [SerializeField] Texture2D idle;    // spr_worker_office_idle · spr_worker_lab_idle (씬 메뉴가 연결)
        // 장비를 잡을 때(밸브 핸들 · 감개 줄 · 토치) 늘어진 두 팔을 지우고 짧은 팔을 코드로 그려 장비에 닿게 한다. 끄면 팔 없이 대기 그림 그대로 장비 옆에 선다
        // (지시서 1-2 의 6 — 2층에서 둘 다 찍어 보고 3층에서 사용자에게 묻는다)
        [SerializeField] bool arms = true;
        // 디자이너 칸 시트 (T-058, 씬 메뉴가 연결 — 사무실은 정장 걷기 · 표정, 실험실은 작업복 걷기 · 표정 · 장비 자세 셋)
        [SerializeField] Texture2D walkArt;     // spr_worker_*_walk 8칸 (걷기 7차)
        [SerializeField] Texture2D emoteArt;    // spr_worker_*_emote 14칸 (표정 · 동작 — WorkerEmote)
        [SerializeField] Texture2D pressArt;    // spr_worker_lab_press 6칸: 쥠 · 힘 1 · 2 · 3, 돌림 · 힘 1 · 2 · 3
        [SerializeField] Texture2D dropArt;     // spr_worker_lab_drop 4칸: 쥠 · 줄 당기기, 쥠 · 힘 2, 당김 · 줄 당기기, 당김 · 힘 2
        [SerializeField] Texture2D heatArt;     // spr_worker_lab_heat 3칸: 위 −40° · 가운데 −27° · 아래 −14° 겨눔 (한쪽 눈 조준)

        int floorY = PressBay2D.FloorY;
        PixelLayer layer;
        DotSheet sheet, walkS, emoteS, pressS, dropS, heatS;
        float lean, clock;
        int lastStride;
        readonly WorkerWalk walk = new WorkerWalk();

        public bool Arms { get => arms; set => arms = value; }

        // 그 디자이너 칸 시트가 연결돼 있는지 (시험이 자세 칸을 쓸지 · 장비 그림을 어떻게 그릴지 고른다 — Build 뒤에)
        public bool Has(WorkerArt a) => SheetOf(a) != null;

        DotSheet SheetOf(WorkerArt a) =>
            a == WorkerArt.Emote ? emoteS : a == WorkerArt.Press ? pressS : a == WorkerArt.Drop ? dropS : a == WorkerArt.Heat ? heatS : null;

        public WorkerPose Pose { get; private set; }

        // 걷는 방(Room/LabRoom)에서 쓴다: 발 가운데 x(부모 좌표), 걷는 중인지, 왼쪽을 보는지.
        // 그대로 두면 시험실 자리(X)에 서서 오른쪽(장비)을 본다. 그림은 늘 X 자리에 그리고 층을 옮기거나 뒤집는다.
        public float FootX { get; set; } = X;
        public bool Walking { get; set; }
        public bool FaceLeft { get; set; }

        // 걸음소리를 내지 않는다 (타이틀 뒤 직원 — 11/17 사용자 "타이틀 직원은 걷는 소리 빼", T-074)
        public bool Quiet
        {
            get => walk.Quiet;
            set => walk.Quiet = value;
        }

        // floor: 부모 좌표의 바닥 선. 2D 시험실·압착실 시험장은 144, 낙하실·내열실은 방 바닥 134 를 그대로 쓴다
        public void Build(Material material, int floor = PressBay2D.FloorY)
        {
            if (layer != null) return;
            floorY = floor;
            sheet = DotSheet.Of(idle);
            if (sheet != null)
            {
                walkS = WorkerSprite.Sheet(walkArt, WorkerSprite.WalkCels);
                emoteS = WorkerSprite.Sheet(emoteArt, WorkerEmote.Count);
                pressS = WorkerSprite.Sheet(pressArt, 6);
                dropS = WorkerSprite.Sheet(dropArt, 4);
                heatS = WorkerSprite.Sheet(heatArt, 3);
            }
            // 그림 칸(48×48) · 머리 위 말풍선 · 장비까지 뻗는 팔 · 토치가 들어가게 넉넉히
            layer = sheet != null
                ? PixelLayer.Create("Worker", transform, X - 30, floorY - 62, 68, 66, 14, material)
                : PixelLayer.Create("Worker", transform, X - 22, floorY - 54, 56, 60, 14, material);
        }

        static Color32 C(int rgb, float a = 1) => PixelLayer.Hex(rgb, a);

        static int EffOf(WorkerPose p) => p == WorkerPose.Push3 ? 3 : p == WorkerPose.Push2 ? 2 : p == WorkerPose.Push1 ? 1 : 0;

        // 레버 시험(옛 한 화면 씬): knob 은 레버 손잡이 위치, holding 은 지금 누르고 있는지(힘주기 떨림), cheer 는 머리 위 음표, motion 은 움직임 줄이기면 0.25
        public void Draw(WorkerPose pose, Vector2Int knob, bool holding, bool cheer, float motion, float realDt)
        {
            var look = new WorkerLook
            {
                Pose = pose, Eff = -1, Jitter = holding,
                Mark = pose == WorkerPose.Flinch ? WorkerMark.Alarm : cheer ? WorkerMark.Note : WorkerMark.None,
            };
            if (EffOf(pose) > 0)
            {
                look.Front = new Vector2Int(knob.x - 1, knob.y + 1);
                look.Back = new Vector2Int(knob.x - 4, knob.y + 3);
            }
            Draw(look, motion, realDt);
        }

        public void Draw(in WorkerLook o, float motion, float realDt)
        {
            if (sheet != null) { DrawSprite(o, motion, realDt); return; }
            var pose = o.Pose;
            Pose = pose;
            clock += realDt;
            var t = clock;
            var foot = Mathf.FloorToInt(FootX + 0.5f);
            transform.localPosition = new Vector3(FaceLeft ? foot + X : foot - X, 0, 0);
            transform.localScale = new Vector3(FaceLeft ? -1 : 1, 1, 1);
            var shift = foot - X;   // 부모 좌표 → 그림 좌표
            var eff = o.Eff >= 0 ? o.Eff : EffOf(pose);
            var floor = floorY;
            // 걷기: 두 박자로 다리를 벌렸다 모으고, 벌릴 때 몸이 1도트 올라간다
            var stride = Walking && eff == 0 && !o.Front.HasValue ? (Mathf.FloorToInt(t * 8) % 2 == 0 ? 1 : -1) : 0;
            if (stride != 0 && stride != lastStride && !Quiet) Sfx.Play("room.step");     // 코드 그림 직원: 다리를 바꿀 때마다 발이 닿는다
            lastStride = stride;
            if (o.Lean.HasValue) lean = o.Lean.Value;
            else
            {
                float goalLean = eff == 3 ? 4 : eff == 2 ? 3 : eff == 1 ? 2 : pose == WorkerPose.Hold ? 1 : 0;
                if (pose == WorkerPose.Flinch) goalLean = -3;
                lean = Mathf.Lerp(lean, goalLean, 1 - Mathf.Exp(-realDt * 18));
            }
            var ln = Mathf.FloorToInt(lean + 0.5f);

            var jit = eff == 3 && o.Jitter && motion > 0.5f ? (UnityEngine.Random.value < 0.5f ? -1 : 0) : 0;
            var bob = pose == WorkerPose.Joy ? -(Mathf.FloorToInt(t * 6) % 2) : stride > 0 ? -1 : 0;
            var breath = stride == 0 && (pose == WorkerPose.Idle || pose == WorkerPose.Sad) ? Mathf.FloorToInt(t * 1.6f) % 2 : 0;
            var sad = pose == WorkerPose.Sad ? 1 : 0;
            var wx = X + jit;
            var by = floor - 19 + breath + bob + sad;
            var bx = wx - 6 + ln;
            int hx = bx - 2, hy = by - 13 + sad;
            var ink = PixelLayer.Ink;
            var g = layer;
            g.Clear();

            g.R(wx - 9, floor, 18, 2, C(0x000000, 0.35f));
            int backLegX = wx - 6 - (eff >= 2 ? 1 : 0) - stride, frontLegX = wx + 1 + (eff >= 2 ? 1 : 0) + stride;
            var legTop = floor - 8 + bob;
            g.OR(backLegX, legTop, 4, floor - legTop, C(0x39465a)); g.OR(frontLegX, legTop, 4, floor - legTop, C(0x39465a));
            g.R(backLegX - 1, floor - 2, 5, 2, C(0x15181d)); g.R(frontLegX, floor - 2, 5, 2, C(0x15181d));

            Vector2Int sh1 = new Vector2Int(bx + 2, by + 2), sh2 = new Vector2Int(bx + 10, by + 2), h1, h2;
            if (o.Front.HasValue)
            {
                h2 = new Vector2Int(o.Front.Value.x - shift, o.Front.Value.y);
                h1 = o.Back.HasValue ? new Vector2Int(o.Back.Value.x - shift, o.Back.Value.y) : new Vector2Int(h2.x - 3, h2.y + 2);
            }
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
            o.Mid?.Invoke(g, h1, h2);
            g.Thick(sh2.x, sh2.y, h2.x, h2.y, 4, ink); g.Thick(sh2.x, sh2.y, h2.x, h2.y, 2, C(0xf4f6f8));
            g.OR(h1.x - 1, h1.y - 1, 3, 3, C(0xf6d3b3)); g.OR(h2.x - 1, h2.y - 1, 3, 3, C(0xf6d3b3));

            if (eff >= 2 || pose == WorkerPose.Sad || o.Sweat)
            {
                var d = Mathf.FloorToInt(t * 14) % 6;
                g.R(hx + 17, hy + 2 + d, 1, 2, C(0x7cc4de));
                if (eff == 3) g.R(hx - 2, hy + 4 + (d + 3) % 6, 1, 2, C(0x7cc4de));
            }
            if (o.Mark != WorkerMark.None) Bubble(hx + 13, hy - 16, o.Mark == WorkerMark.Alarm);
            g.Apply();
        }

        // ---------- 디자이너 대기 그림 + 지금 코드 효과 (T-030) ----------

        static readonly Color32 Sweat = PixelLayer.Hex(0x8cc4e8), BubbleFill = PixelLayer.Hex(0xf7f6f1), Alarm = PixelLayer.Hex(0xe0473c);   // 팔레트 v2

        void DrawSprite(in WorkerLook o, float motion, float realDt)
        {
            var pose = o.Pose;
            Pose = pose;
            clock += realDt;
            var t = clock;
            var foot = Mathf.FloorToInt(FootX + 0.5f);
            transform.localPosition = new Vector3(foot - X, 0, 0);     // 앞을 보는 그림이라 뒤집지 않는다
            transform.localScale = Vector3.one;
            var shift = foot - X;   // 부모 좌표 → 그림 좌표
            var eff = o.Eff >= 0 ? o.Eff : EffOf(pose);
            // 디자이너 칸 (자세 · 표정). 있으면 그 칸이 몸 효과(기울기 · 통통 · 짧은 팔)를 대신한다
            var artS = ArtOf(o, t, out var artCel);
            var art = artS != null;
            var hold = o.Front.HasValue || art && o.Art != WorkerArt.None;

            if (art) lean = 0;
            else if (o.Lean.HasValue) lean = o.Lean.Value;
            else
            {
                float goalLean = eff == 3 ? 4 : eff == 2 ? 3 : eff == 1 ? 2 : pose == WorkerPose.Hold ? 1 : 0;
                if (pose == WorkerPose.Flinch) goalLean = -3;
                lean = Mathf.Lerp(lean, goalLean, 1 - Mathf.Exp(-realDt * 18));
            }
            var ln = Mathf.FloorToInt(lean + 0.5f);

            // 걷기 칸: 걸을 때만. 장비를 잡거나 힘줄 때(시험 중)는 바로 선 칸 (WorkerWalk)
            var can = eff == 0 && !hold;
            walk.Tick(realDt, Walking && can, FaceLeft, can, FootX, floorY - 1);
            var hop = pose == WorkerPose.Joy && !art ? -(Mathf.FloorToInt(t * 6) % 2) : 0;     // 기쁨: 통통 뛴다 (기쁨 칸이 없을 때만)
            var jit = eff == 3 && o.Jitter && motion > 0.5f ? (UnityEngine.Random.value < 0.5f ? -1 : 0) : 0;
            int x = X - WorkerSprite.FootX + jit, y = floorY - WorkerSprite.Size + hop;

            var g = layer;
            g.Clear();
            var walking = walk.Cel(out var cel);
            if (walking && walkS != null) WorkerSprite.PaintCel(g, walkS, WorkerSprite.WalkSheetCel(walk.Index), x, y, walk.FaceLeft);
            else if (walking)
                WorkerSprite.Paint(g, WorkerSprite.TurnBase(sheet, cel.Turn), x, y, cel, ln, false, walk.FaceLeft);
            else if (art) WorkerSprite.PaintCel(g, artS, artCel, x, y);
            else
            {
                var useArms = arms && hold;
                Vector2Int h1 = default, h2 = default;
                if (hold)
                {
                    h2 = new Vector2Int(o.Front.Value.x - shift, o.Front.Value.y);
                    h1 = o.Back.HasValue ? new Vector2Int(o.Back.Value.x - shift, o.Back.Value.y) : new Vector2Int(h2.x - 3, h2.y + 2);
                }
                if (useArms) WorkerSprite.Arm(g, sheet, WorkerSprite.Shoulder(WorkerSprite.ShoulderL, x, y, 0, ln), h1);     // 뒷팔은 몸 뒤
                WorkerSprite.Paint(g, sheet, x, y, 0, 0, 0, ln, useArms);
                if (hold) o.Mid?.Invoke(g, h1, h2);     // 토치 · 감개 줄 손잡이 (몸 위, 앞팔 아래)
                if (useArms) WorkerSprite.Arm(g, sheet, WorkerSprite.Shoulder(WorkerSprite.ShoulderR, x, y, 0, ln), h2);
            }
            walk.DrawDust(g, shift);     // 발먼지는 바닥(부모 좌표)에 남는다

            // 땀 (힘주기 2·3 · 우울 · 시험이 시킬 때): 머리 옆으로 흐른다. 좌절 칸이 있으면 우울 땀은 그 칸이 대신한다
            if (!walking && (eff >= 2 || (pose == WorkerPose.Sad && !art) || o.Sweat))
            {
                var d = Mathf.FloorToInt(t * 14) % 6;
                var hx = x + WorkerSprite.LeanAt(WorkerSprite.SweatY, ln);
                g.R(hx + WorkerSprite.SweatRx, y + WorkerSprite.SweatY + d, 1, 2, Sweat);
                if (eff == 3) g.R(hx + WorkerSprite.SweatLx, y + WorkerSprite.SweatY + 2 + (d + 3) % 6, 1, 2, Sweat);
            }
            if (o.Mark != WorkerMark.None)
                SpriteBubble(g, WorkerSprite.Outline(sheet), x + WorkerSprite.BubbleAt.x + ln, y + WorkerSprite.BubbleAt.y, o.Mark == WorkerMark.Alarm);
            g.Apply();
        }

        // 디자이너 칸 고르기: 시험이 고른 칸(Art · Cel), 아니면 Pose 의 표정 칸. 그 시트가 없으면 null (코드 그림)
        DotSheet ArtOf(in WorkerLook o, float t, out int cel)
        {
            if (o.Art != WorkerArt.None) { cel = o.Cel; return SheetOf(o.Art); }
            cel = EmoteOf(o, t);
            return cel >= 0 ? emoteS : null;
        }

        // 순간 → 표정 칸 (보고서 "순간 → 칸" 표): 움찔(파괴 · 충돌 · 가스 끊김 · 탐) · 놀람(미달 도장) · 기쁨 1 ↔ 2(합격 · 승진 · 엔딩) · 좌절 1 ↔ 2(미달 · 시험 실패 · 사고).
        // 장비 없이 힘줄 때(손 자리를 주지 않은 힘주기)는 힘주기 칸. 그 밖(보통 · 장비를 잡음)은 −1
        static int EmoteOf(in WorkerLook o, float t)
        {
            switch (o.Pose)
            {
                case WorkerPose.Flinch: return WorkerEmote.Flinch;
                case WorkerPose.Surprise: return WorkerEmote.Surprise;
                case WorkerPose.Joy: return WorkerEmote.Alternate(t, WorkerEmote.JoyBeat, WorkerEmote.Joy1, WorkerEmote.Joy2);
                case WorkerPose.Sad: return WorkerEmote.Alternate(t, WorkerEmote.SadBeat, WorkerEmote.Sad1, WorkerEmote.Sad2);
                case WorkerPose.Push1 when !o.Front.HasValue: return WorkerEmote.Force1;
                case WorkerPose.Push2 when !o.Front.HasValue: return WorkerEmote.Force2;
                case WorkerPose.Push3 when !o.Front.HasValue: return WorkerEmote.Force3;
                default: return -1;
            }
        }

        // 머리 위 말풍선 (움찔 "!" · 기쁨 음표) — 지금 코드 그림을 팔레트 v2 색으로. 하루 앞뒤 화면(Day2D)도 쓴다
        public static void SpriteBubble(PixelLayer g, Color32 ink, int x, int y, bool alarm)
        {
            g.R(x - 1, y - 1, 11, 11, ink); g.R(x, y, 9, 9, BubbleFill);
            g.R(x + 2, y + 9, 3, 1, BubbleFill); g.R(x + 1, y + 9, 1, 1, ink); g.R(x + 5, y + 9, 1, 1, ink); g.R(x + 2, y + 10, 3, 1, ink);
            if (alarm) { g.R(x + 4, y + 1, 1, 5, Alarm); g.R(x + 4, y + 7, 1, 1, Alarm); }
            else { g.R(x + 5, y + 1, 1, 5, ink); g.R(x + 6, y + 1, 2, 1, ink); g.R(x + 3, y + 5, 3, 2, ink); }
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
