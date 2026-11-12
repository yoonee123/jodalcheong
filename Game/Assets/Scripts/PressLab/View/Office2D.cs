using UnityEngine;

namespace Jodal.PressLab
{
    // 실험실 셋. 사무실 문 순서다. 색은 사무실 시안의 실험실 색이다 (디자이너 팔레트 T-003 전 임시, 10/29 사용자 "색은 일단 그대로").
    public static class Labs
    {
        public const int Press = 0, Drop = 1, Heat = 2;
        public static readonly string[] Names = { "압착실", "낙하실", "내열실" };
        public static readonly Color32[] Color = { PixelLayer.Hex(0xd99f0c), PixelLayer.Hex(0x3fa39a), PixelLayer.Hex(0xd8662f) };
        public static readonly Color32[] Hi = { PixelLayer.Hex(0xf2c25a), PixelLayer.Hex(0x6cc7bd), PixelLayer.Hex(0xf08a50) };

        // 요청서 품목을 시험하는 실험실: 레미콘·보도블록·원목(전 목재 보관함)은 압착실, 안전모는 낙하실, 방화복은 내열실 (T-016·T-017)
        public static int Of(SampleSpec s) => s.Lab;
    }

    // R01 사무실 그림: 방 배경, 팩스, 책상과 받은 요청서, 실험실 문 셋, 문패 셋 — 디자이너 그림(11/05 넘김, Docs/Art/Handoff_2026-11-05.md, T-030).
    // 좌표는 기본 화면 도트(320×180, 왼쪽 위 원점)다. 넘김 문서의 방 배경 좌표(420×200)에서 (50, 10)을 뺀 값이다 — 배경은 화면보다 사방으로 넓어 넓은 화면에서 여유가 보인다.
    // 물건마다 층을 따로 둔다. 팩스의 좌우 흔들림과 노란 울림 표시는 아직 그림이 없어 코드로 그린다. 물건 빛남(노란 테두리)은 그리지 않는다 (10/30 사용자).
    // 실험실 색은 문이 아니라 문패에 있고, 문패의 실험실 이름은 그림이 아니라 UI 글자(Label 역할)다. 직원은 Worker2D 가 그린다.
    public sealed class Office2D : MonoBehaviour
    {
        public enum FaxState { Idle, Ring, Paper }      // 대기 · 울림(두 칸) · 받은 묶음이 나와 있음
        public enum DoorState { Closed, Open, Locked }  // 그림 칸 순서. 잠김 칸은 11/04 부터 쓰지 않는다

        public const int BgX = -50, BgY = -10;          // 방 배경 왼쪽 위 (420×200)
        public const int FloorY = 134;
        public static readonly RectInt Fax = new RectInt(84, 88, 24, 20);       // 받침 캐비닛 위 가운데 (11/05 피드백)
        public static readonly RectInt Desk = new RectInt(18, 95, 50, 39);      // 맨 왼쪽
        static readonly int[] DoorX = { 194, 242, 290 };
        const int DoorY = 90, DoorW = 24, DoorH = 44;
        const int PlateY = 74, PlateW = 24, PlateH = 12;    // 문과 같은 폭, 문 위 (넘김 문서 — 배경 y 84)

        public static RectInt Door(int i) => new RectInt(DoorX[i], DoorY, DoorW, DoorH);
        public static RectInt Plate(int i) => new RectInt(DoorX[i], PlateY, PlateW, PlateH);

        static readonly Color32 Acc = PixelLayer.Hex(0xf2c94c);    // 팩스 울림 표시 (지금 코드 그대로 — 그림 확정 전)

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)
        // 디자이너 그림 (씬 메뉴가 연결한다)
        [SerializeField] Texture2D background;  // spr_bg_office 420×200
        [SerializeField] Texture2D deskArt;     // spr_desk_office 50×39 × 2칸: 요청서 없음 · 쌓임
        [SerializeField] Texture2D faxArt;      // spr_fax 24×20 × 4칸: 대기 · 울림1 · 울림2 · 요청서 나옴
        [SerializeField] Texture2D doorArt;     // spr_door 24×44 × 3칸: 닫힘 · 열림 · 잠김
        [SerializeField] Texture2D plateArt;    // spr_doorplate 24×12 × 3칸: 압착 · 낙하 · 내열

        DotSheet deskS, faxS, doorS, plateS;
        PixelLayer fax, desk;
        readonly PixelLayer[] doors = new PixelLayer[3];
        readonly DoorState[] doorState = new DoorState[3];
        FaxState faxState;
        int faxFrame;
        bool deskPaper;
        bool built;

        public Material Material => material;
        public FaxState CurrentFax => faxState;
        public DoorState DoorOf(int i) => doorState[i];
        public bool DeskPaper => deskPaper;

        void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            var bgS = DotSheet.Of(background);
            deskS = DotSheet.Of(deskArt, 2);
            faxS = DotSheet.Of(faxArt, 4);
            doorS = DotSheet.Of(doorArt, 3);
            plateS = DotSheet.Of(plateArt, 3);

            var bg = PixelLayer.Create("Office Background", transform, BgX, BgY, bgS?.W ?? 1, bgS?.H ?? 1, 0, material);
            bg.Blit(bgS, 0, BgX, BgY);
            bg.Apply();

            for (var i = 0; i < 3; i++)
            {
                var p = Plate(i);
                var plate = PixelLayer.Create($"Door Plate {i}", transform, p.x, p.y, p.width, p.height, 1, material);
                plate.Blit(plateS, i, p.x, p.y);
                plate.Apply();
                var d = Door(i);
                doors[i] = PixelLayer.Create($"Door {i}", transform, d.x, d.y, d.width, d.height, 1, material);
                doors[i].Blit(doorS, (int)DoorState.Closed, d.x, d.y);
                doors[i].Apply();
            }
            desk = PixelLayer.Create("Desk", transform, Desk.x, Desk.y, Desk.width, Desk.height, 2, material);
            desk.Blit(deskS, 0, Desk.x, Desk.y);
            desk.Apply();
            fax = PixelLayer.Create("Fax", transform, Fax.x - 7, Fax.y - 1, Fax.width + 14, Fax.height + 2, 2, material);
            PaintFax(FaxState.Idle, 0);
            fax.Apply();
        }

        // ---------- 상태 (바뀔 때만 다시 그린다) ----------

        public void SetFax(FaxState s, int frame)
        {
            if (s != FaxState.Ring) frame = 0;
            if (s == faxState && frame == faxFrame) return;
            faxState = s;
            faxFrame = frame;
            fax.Clear();
            PaintFax(s, frame);
            fax.Apply();
        }

        // paper: 맡은 요청서가 책상에 쌓여 있다 (실험실 색 꼬리표 없이 쌓인 종이 — 11/05 넘김)
        public void SetDesk(bool paper)
        {
            if (paper == deskPaper) return;
            deskPaper = paper;
            desk.Clear();
            desk.Blit(deskS, paper ? 1 : 0, Desk.x, Desk.y);
            desk.Apply();
        }

        public void SetDoor(int i, DoorState s)
        {
            if (doorState[i] == s) return;
            doorState[i] = s;
            var d = Door(i);
            doors[i].Clear();
            doors[i].Blit(doorS, (int)s, d.x, d.y);
            doors[i].Apply();
        }

        // ---------- 팩스: 대기 · 울림(두 칸을 번갈아, 좌우 1도트 흔들림과 노란 울림 표시는 코드) · 받은 묶음이 나와 있음 ----------

        void PaintFax(FaxState s, int frame)
        {
            var ring = s == FaxState.Ring;
            var odd = frame != 0;
            var x = Fax.x + (ring ? (odd ? 1 : -1) : 0);
            fax.Blit(faxS, ring ? (odd ? 2 : 1) : s == FaxState.Paper ? 3 : 0, x, Fax.y);
            if (!ring) return;
            var k = odd ? 1 : 0;      // 울림 표시, 프레임마다 1도트 바깥으로
            foreach (var (sx, d) in new[] { (Fax.x - 3, -1), (Fax.x + Fax.width + 2, 1) })
            {
                fax.R(sx + d * k, Fax.y + 4, 1, 3, Acc);
                fax.R(sx + d * (k + 2), Fax.y + 3, 1, 5, Acc);
            }
        }
    }
}
