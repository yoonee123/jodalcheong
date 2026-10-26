using UnityEngine;

namespace Jodal.PressLab
{
    // 320×180 화면을 Pixel Perfect Camera 가 정수배로 키운다 (1080p 에서 6배). 이 컴포넌트는 흔들림만 맡는다.
    // 도트 화면이라 확대·축소는 쓰지 않고, 흔들림도 화면 픽셀 단위로 카메라를 옮긴다 (ArtDirection 3장).
    [RequireComponent(typeof(Camera))]
    public sealed class PixelCamera : MonoBehaviour
    {
        public const int RefW = PixelLayer.ScreenW, RefH = PixelLayer.ScreenH;

        Vector3 home;
        float shake;

        public bool ReduceMotion { get; set; }

        void Awake() => home = transform.position;

        public void AddShake(float amount) => shake = Mathf.Min(1.8f, shake + amount);

        public void ShakeAtLeast(float amount) => shake = Mathf.Max(shake, amount);

        void LateUpdate()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            shake *= Mathf.Exp(-dt * 6);
            var amt = shake * (ReduceMotion ? 0.25f : 1f);
            var ox = Mathf.Round(Random.Range(-1f, 1f) * amt * 2);
            var oy = Mathf.Round(Random.Range(-1f, 1f) * amt * 2);
            transform.position = home + new Vector3(ox, oy, 0);
        }

        // Pixel Perfect Camera 가 320×180 을 정수배로 키워 그리는 화면 영역 (픽셀, 가운데). UI 를 이 영역에 맞춘다.
        public static Rect ViewRect(int screenW, int screenH)
        {
            var zoom = Mathf.Max(1, Mathf.Min(screenW / RefW, screenH / RefH));
            float w = RefW * zoom, h = RefH * zoom;
            return new Rect(Mathf.Floor((screenW - w) / 2), Mathf.Floor((screenH - h) / 2), w, h);
        }
    }
}
