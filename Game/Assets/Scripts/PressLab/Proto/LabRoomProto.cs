using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jodal.PressLab.Proto
{
    // 이동(T-032) 첫 시제품: Figma 압착실 회색 상자 화면(파일 1UDk6dTBqeYUvAtZYgyNLe, 프레임 31:63 "R02-lab-press 1", 10/28)을 옮긴 방.
    // Figma 는 960×540 (320×180 의 3배)이라 좌표를 3으로 나눴다. 좌표는 PixelLayer 처럼 왼쪽 위가 원점이고 아래로 +y, 1유닛 = 1도트.
    // 직원은 A·D(←→)로 좌우로 걷고, 클립보드 가까이 가면 머리 위에 [E] 가 뜬다. E 로 열기·클릭(탭) 이동·일시정지 동작은 아직 없다.
    public sealed class LabRoomProto : MonoBehaviour
    {
        const int W = PixelLayer.ScreenW, H = PixelLayer.ScreenH;
        const float RefH = 1080, Px = RefH / H;     // HUD 는 1080p 기준: 도트 1개 = 6px, Figma 1px = 2px

        // Figma 상자 (도트). 프레스 쪽 y 는 Figma 에서 3의 배수보다 1px 아래라 내림했다.
        const int FloorY = 134;                                         // 바닥 선 (Figma y 402)
        static readonly RectInt Door = new RectInt(14, 90, 24, 44);     // 사무실 문
        static readonly RectInt Clipboard = new RectInt(86, 87, 16, 22);
        static readonly RectInt Lever = new RectInt(160, 104, 4, 30);
        static readonly RectInt PressTop = new RectInt(184, 22, 84, 12);
        static readonly RectInt ColumnL = new RectInt(192, 34, 6, 86), ColumnR = new RectInt(254, 34, 6, 86);
        static readonly RectInt Ram = new RectInt(206, 34, 40, 34);
        static readonly RectInt PressBase = new RectInt(184, 120, 84, 12);
        const int WorkerW = 20, WorkerH = 36, WorkerTop = FloorY - WorkerH, WorkerStartX = 74;

        // Figma 색 (회색 상자, 테두리 #555555)
        static readonly Color32 Wall = PixelLayer.Hex(0x626262), Floor = PixelLayer.Hex(0xcfcfcf), Stroke = PixelLayer.Hex(0x555555);
        static readonly Color32 DoorFill = PixelLayer.Hex(0xbdbdbd), ClipFill = PixelLayer.Hex(0xffffff), WorkerFill = PixelLayer.Hex(0x7a7a7a);
        static readonly Color32 FrameFill = PixelLayer.Hex(0xbdbdbd), RamFill = PixelLayer.Hex(0xb3b3b3), BaseFill = PixelLayer.Hex(0xa9a9a9);
        static readonly Color32 LeverFill = PixelLayer.Hex(0x9a9a9a);
        static readonly Color PauseEdge = UiKit.Hex(0x313131);

        // 걷기 (초기값)
        const float WalkSpeed = 60;     // 도트/초. 방 끝에서 끝까지 5초쯤
        const float Reach = 16;         // 직원 가운데와 클립보드 가운데가 이만큼 가까우면 [E]
        const float PromptGap = 106;    // [E] 위 끝이 직원 머리보다 이만큼 위 (1080p px, Figma 53px)

        [SerializeField] Material material;     // Sprite-Unlit-Default 기반 (Assets/Materials/PixelUnlit.mat)

        PixelLayer worker;
        float workerX = WorkerStartX;
        CanvasScaler scaler;
        RectTransform frame;
        Text prompt;

        public float WorkerX => workerX;
        public bool PromptVisible => prompt != null && prompt.gameObject.activeSelf;

        void Awake()
        {
            var room = PixelLayer.Create("Room", transform, 0, 0, W, H, 0, material);
            PaintRoom(room);
            room.Apply();

            worker = PixelLayer.Create("Worker", transform, WorkerStartX, WorkerTop, WorkerW, WorkerH, 10, material);
            Box(worker, new RectInt(WorkerStartX, WorkerTop, WorkerW, WorkerH), WorkerFill);
            worker.Apply();

            BuildHud();
            Place();
        }

        void Update()
        {
            var dir = 0;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir--;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir++;
            }
            // 입력에 바로 반응한다: 가속·감속 없이 누르는 동안 같은 속도로 걷고, 떼면 그 자리에 선다
            workerX = Mathf.Clamp(workerX + dir * WalkSpeed * Time.deltaTime, 0, W - WorkerW);
            Place();
        }

        void Place()
        {
            var x = Mathf.FloorToInt(workerX + 0.5f);
            worker.transform.localPosition = new Vector3(x, H - WorkerTop, 0);

            var center = x + WorkerW / 2f;
            prompt.gameObject.SetActive(Mathf.Abs(center - Clipboard.center.x) <= Reach);
            prompt.rectTransform.anchoredPosition = new Vector2(center * Px, -(WorkerTop * Px - PromptGap));
            FitToView();
        }

        // ---------- 방 ----------

        static void PaintRoom(PixelLayer g)
        {
            g.R(0, 0, W, FloorY, Wall);
            g.R(0, FloorY, W, H - FloorY, Floor);
            g.R(0, FloorY, W, 1, Stroke);
            Box(g, Door, DoorFill);
            Box(g, Clipboard, ClipFill);
            Box(g, PressTop, FrameFill);
            Box(g, ColumnL, FrameFill);
            Box(g, ColumnR, FrameFill);
            Box(g, Ram, RamFill);
            Box(g, PressBase, BaseFill);
            Box(g, Lever, LeverFill);
        }

        // 안쪽 테두리 1도트를 두른 상자 (Figma 회색 상자의 선)
        static void Box(PixelLayer g, RectInt r, Color32 fill)
        {
            g.R(r.x, r.y, r.width, r.height, Stroke);
            g.R(r.x + 1, r.y + 1, r.width - 2, r.height - 2, fill);
        }

        // ---------- 글자·오른쪽 위 ----------

        void BuildHud()
        {
            var go = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            frame = UiKit.Node("Frame", go.transform);
            UiKit.Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RefH * W / H, RefH));

            // Figma 좌표 ×2. 글자 크기도 Figma 글자 크기의 2배다.
            var guide = UiKit.Label(frame, "클립보드에서 업체를 고르세요!", 32, Color.white, name: "Guide");
            guide.horizontalOverflow = HorizontalWrapMode.Overflow;
            TopLeft(guide.rectTransform, 48, 45, 600, 40);

            var day = UiKit.Label(frame, "1일차", 40, Color.white, TextAnchor.UpperRight, name: "Day");
            UiKit.Anchor(day.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1844, -8), new Vector2(200, 48));

            // 일시정지는 모양만 (P05 는 아직 없다)
            var pause = UiKit.Ring("Pause", frame, PauseEdge, 2);
            TopLeft(pause.rectTransform, 1868, 6, 40, 40);
            TopLeft(UiKit.Box("Bar L", frame, Color.white).rectTransform, 1880, 13, 6, 26);
            TopLeft(UiKit.Box("Bar R", frame, Color.white).rectTransform, 1890, 13, 6, 26);

            prompt = UiKit.Label(frame, "[E]", 40, Color.white, TextAnchor.UpperCenter, bold: true, name: "Prompt E");
            prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Anchor(prompt.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(80, 48));
        }

        static void TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            UiKit.Anchor(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        // 방이 그려지는 정수배 영역에 글자 틀을 맞춘다 (LabUI.FitToView 와 같다)
        void FitToView()
        {
            var view = PixelCamera.ViewRect(Screen.width, Screen.height);
            var scale = Mathf.Max(0.01f, view.height / RefH);
            scaler.scaleFactor = scale;
            frame.anchoredPosition = (view.center - new Vector2(Screen.width, Screen.height) / 2) / scale;
        }
    }
}
