using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Jodal.PressLab.UI
{
    // 제어반 밸브 핸들 칸 (T-044, 시안 T01_press_pump.html 6판): 칸 어디든 누른 채 핸들 둘레로 원을 그리면, 핸들 가운데를 기준으로 잰 각도가 변한 만큼 돈다.
    // 손가락이 핸들 밖으로 나가 크게 원을 그려도 된다. 가운데에 너무 가까우면(핸들 그림 폭의 0.32 × 20%) 각도가 튀어 세지 않는다.
    // 마우스와 터치가 같은 포인터 이벤트로 들어온다. 키보드로는 돌리지 않는다 (10/30 사용자).
    public sealed class CrankPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float DeadZone = 0.2f;

        public RectTransform Center;            // 각도를 재는 가운데 (핸들 그림, 가운데 기준점)
        public event Action<float> Turned;      // 시계 방향 라디안 (반대로 돌린 것도 음수로 알린다 — 헛도는지는 시험이 정한다)
        public event Action<bool> Changed;      // 누르고 있는지

        int pointerId = int.MinValue;
        float? last;

        public bool IsDown => pointerId != int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (IsDown) return;
            pointerId = e.pointerId;
            last = Angle(e);
            Changed?.Invoke(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            var a = Angle(e);
            if (a == null) { last = null; return; }
            if (last != null)
            {
                // 화면 좌표는 위가 + 라 시계 방향이면 각도가 준다
                var d = -Mathf.DeltaAngle(last.Value * Mathf.Rad2Deg, a.Value * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                Turned?.Invoke(Mathf.Min(d, Mathf.PI / 2));
            }
            last = a;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointerId) Release();
        }

        public void Release()
        {
            if (!IsDown) return;
            pointerId = int.MinValue;
            last = null;
            Changed?.Invoke(false);
        }

        float? Angle(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Center, e.position, e.pressEventCamera, out var p)) return null;
            p -= Center.rect.center;
            return p.magnitude < Center.rect.width * 0.32f * DeadZone ? (float?)null : Mathf.Atan2(p.y, p.x);
        }

        void OnDisable() => Release();

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Release();
        }
    }
}
