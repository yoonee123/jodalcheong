using UnityEngine;

namespace Jodal.PressLab
{
    // 프레스가 UI 에 가리지 않는 빈 자리에 들어오도록 거리와 화면 중심을 맞추고, 흔들림과 16:9 여백을 처리한다.
    [RequireComponent(typeof(Camera))]
    public sealed class LabCamera : MonoBehaviour
    {
        const float Aspect = 16f / 9f;

        [SerializeField] Camera letterbox;      // 16:9 바깥을 검게 지우는 카메라
        [SerializeField] float baseFov = 36f;
        [SerializeField] Vector3 viewDir = new Vector3(0.32f, 0.16f, -1f);
        [SerializeField] float roiBottom = 0.2f, roiTop = 7.05f, roiHalfWidth = 2.4f;

        Camera cam;
        Vector3 pos, goalPos, target, goalTarget;
        Vector2 shift, goalShift;
        bool ready;
        float shake, punch;

        // 프레스를 보여 줄 화면 영역 (16:9 화면 안의 0~1 좌표, 왼쪽 아래 원점)
        public Rect FreeArea { get; set; } = new Rect(0, 0, 1, 1);

        // 가압 중 계속 떨리는 정도
        public float Tremor { get; set; }

        public bool ReduceMotion { get; set; }

        void Awake() => cam = GetComponent<Camera>();

        public void AddShake(float amount) => shake = Mathf.Min(1.3f, shake + amount);

        public void Punch() => punch = 1;

        void LateUpdate()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            UpdateLetterbox();
            Fit();

            var k = 1 - Mathf.Exp(-dt * 4);
            if (!ready) { pos = goalPos; target = goalTarget; shift = goalShift; ready = true; }
            pos = Vector3.Lerp(pos, goalPos, k);
            target = Vector3.Lerp(target, goalTarget, k);
            shift = Vector2.Lerp(shift, goalShift, k);
            shake *= Mathf.Exp(-dt * 5.5f);
            punch *= Mathf.Exp(-dt * 4.5f);

            var motion = ReduceMotion ? 0.25f : 1f;
            var t = Time.unscaledTime;
            var amt = (shake + Tremor) * motion;
            var ox = (Mathf.Sin(t * 47.3f) + Mathf.Sin(t * 23.1f) * 0.6f) * amt * 0.22f;
            var oy = (Mathf.Sin(t * 53.7f) + Mathf.Sin(t * 31.9f) * 0.5f) * amt * 0.22f;
            var sway = ReduceMotion ? 0 : Mathf.Sin(t * 0.17f) * 0.25f;

            transform.position = pos + new Vector3(ox + sway, oy, 0);
            transform.LookAt(target + new Vector3(ox, oy, 0) * 0.4f);

            cam.ResetProjectionMatrix();
            cam.fieldOfView = baseFov - punch * 5 * motion;
            var m = cam.projectionMatrix;
            m.m02 = -shift.x;
            m.m12 = -shift.y;
            cam.projectionMatrix = m;
        }

        // 관심 영역(프레스 전체)이 FreeArea 에 94% 크기로 들어가는 거리와, 그 영역 가운데로 옮기는 투영 이동량을 구한다.
        void Fit()
        {
            var tan = Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
            var area = FreeArea;
            var dV = (roiTop - roiBottom) / (0.94f * Mathf.Max(0.1f, area.height) * 2 * tan);
            var dH = 2 * roiHalfWidth / (0.94f * Mathf.Max(0.1f, area.width) * 2 * tan * Aspect);
            var d = Mathf.Max(dV, dH, 8f);
            goalTarget = new Vector3(0, (roiBottom + roiTop) / 2, 0);
            goalPos = goalTarget + viewDir.normalized * d;
            goalShift = new Vector2(area.center.x * 2 - 1, area.center.y * 2 - 1);
            RenderSettings.fogStartDistance = d + 6;
            RenderSettings.fogEndDistance = d + 34;
        }

        void UpdateLetterbox()
        {
            var screen = (float)Screen.width / Mathf.Max(1, Screen.height);
            Rect r;
            if (screen > Aspect + 0.001f) { var w = Aspect / screen; r = new Rect((1 - w) / 2, 0, w, 1); }
            else if (screen < Aspect - 0.001f) { var h = screen / Aspect; r = new Rect(0, (1 - h) / 2, 1, h); }
            else r = new Rect(0, 0, 1, 1);
            cam.rect = r;
            if (letterbox) letterbox.enabled = r.width < 1 || r.height < 1;
        }
    }
}
