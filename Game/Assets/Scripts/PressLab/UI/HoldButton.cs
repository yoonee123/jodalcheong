using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jodal.PressLab.UI
{
    // 누르고 있는 동안만 켜지는 버튼. 마우스와 터치가 같은 포인터 이벤트로 들어온다.
    // 누른 채 버튼 밖으로 나가도 손을 뗄 때까지 유지한다 (uGUI 는 누른 대상에게 PointerUp 을 보낸다).
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public event Action<bool> Changed;

        int pointerId = int.MinValue;

        public bool IsDown => pointerId != int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (IsDown) return;
            pointerId = e.pointerId;
            Sfx.Play("ui.click");      // 제어반 버튼 누름
            Changed?.Invoke(true);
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
            Changed?.Invoke(false);
        }

        void OnDisable() => Release();

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Release();
        }
    }
}
