using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jodal.PressLab.Room
{
    // 방 화면 전체를 덮는 투명 판. 누른 자리(화면 픽셀)를 알려 준다. 마우스와 터치가 같은 포인터 이벤트로 들어온다.
    // 누른 채 끌면 자리를 계속 알려 주고, 손을 떼면 Up 이 온다 (HoldButton 과 같은 규칙).
    public sealed class RoomTouch : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public event Action<Vector2> Down, Drag;
        public event Action Up;

        int pointerId = int.MinValue;

        public bool IsDown => pointerId != int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (IsDown) return;
            pointerId = e.pointerId;
            Down?.Invoke(e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId == pointerId) Drag?.Invoke(e.position);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            Release();
        }

        public void Release()
        {
            if (!IsDown) return;
            pointerId = int.MinValue;
            Up?.Invoke();
        }

        void OnDisable() => Release();

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Release();
        }
    }
}
