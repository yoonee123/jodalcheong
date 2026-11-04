using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jodal.PressLab.Room
{
    // 문서를 옆으로 튕겨 장을 넘긴다 (P01 구매요청서 묶음 — GameDesign 3.11, 시안 2판 D 색인 탭의 "손가락 튕기기").
    // 문서는 손가락을 따라 움직이지 않는다: 누른 자리에서 옆으로 Distance 넘게(옆이 위아래보다 길게) 밀고 떼면 한 장 넘긴다.
    // 마우스와 터치가 같은 포인터 이벤트로 들어온다. 문서 안의 버튼·탭을 누른 것은 그쪽이 받는다
    public sealed class SheetFlick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public const float Distance = 80;       // 1080p px (시안 FLICK_AT)

        public event Action<int> Flicked;       // +1 다음 장 (왼쪽으로 튕김) · −1 앞 장
        public Func<float> Scale;               // 화면 픽셀 → 1080p px 배율

        int pointerId = int.MinValue;
        Vector2 start;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != int.MinValue) return;
            pointerId = e.pointerId;
            start = e.position;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            pointerId = int.MinValue;
            var d = (e.position - start) / Mathf.Max(0.01f, Scale?.Invoke() ?? 1);
            if (Mathf.Abs(d.x) > Distance && Mathf.Abs(d.x) > Mathf.Abs(d.y)) Flicked?.Invoke(d.x < 0 ? 1 : -1);
        }

        void OnDisable() => pointerId = int.MinValue;
    }
}
