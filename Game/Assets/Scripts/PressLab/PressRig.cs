using UnityEngine;

namespace Jodal.PressLab
{
    // 유압 프레스의 움직이는 부분: 램(키네마틱 강체), 피스톤 로드, 압력계 바늘.
    public sealed class PressRig : MonoBehaviour
    {
        public const float PlatenTop = 0.62f;   // 하부 가압판 윗면 높이
        public const float RamRest = 4.75f;     // 램이 쉬는 높이 (램 아랫면)
        public const float RamHeight = 0.38f;
        const float RodTop = 5.225f;            // 로드가 실린더에 들어가는 높이

        [SerializeField] Rigidbody ram;         // 피벗이 램 아랫면 가운데
        [SerializeField] Transform rod;         // 기본 원기둥 (높이 2)
        [SerializeField] Transform needle;      // 압력계 바늘 회전축

        Vector3 rodScale;

        public float RamY { get; set; } = RamRest;

        void Awake()
        {
            rodScale = rod.localScale;
            ram.isKinematic = true;
            ram.interpolation = RigidbodyInterpolation.Interpolate;
            ram.transform.localPosition = new Vector3(0, RamY, 0);
        }

        void FixedUpdate() => ram.MovePosition(transform.TransformPoint(new Vector3(0, RamY, 0)));

        void LateUpdate()
        {
            var y = ram.transform.localPosition.y;
            var len = Mathf.Max(0.05f, RodTop - (y + RamHeight));
            rod.localScale = new Vector3(rodScale.x, len / 2, rodScale.z);
            rod.localPosition = new Vector3(0, y + RamHeight + len / 2, 0);
        }

        // f: 0 이면 눈금 처음, 1 이면 끝 (끝 = 합격기준의 1.5배)
        public void SetGauge(float f) => needle.localRotation = Quaternion.Euler(0, 0, 135f - 270f * Mathf.Clamp01(f));
    }
}
