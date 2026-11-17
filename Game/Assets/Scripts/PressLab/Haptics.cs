#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Jodal.PressLab
{
    // 모바일 웹 진동 (T-029 남은 것, FR-12). 순간과 값은 Docs/Art/ArtDirection.md 3.1 의 진동 칸 — 시제품(Prototypes/press-test-lab-2d.html)의 vibrate 와 같다.
    // 웹 빌드에서만 Plugins/WebGL/JodalVibrate.jslib 로 navigator.vibrate 를 부른다. 실제로 떨리는 곳은 안드로이드 Chrome 뿐이다:
    // iOS Safari 는 진동 API 가 없고, 데스크톱은 떨 장치가 없고, 아직 화면을 누르지 않은 프레임은 Chrome 이 막는다 — 모두 오류 없이 넘어간다.
    // 에디터 · Windows exe 에서는 아무것도 하지 않는다. 소리 끄기와 따로다 (진동 끄기 버튼은 아직 없다).
    // 값은 모두 ⚠ 초기값 (ms). 셋을 주면 브라우저 진동 패턴 규칙대로 진동 · 쉼 · 진동이다.
    public static class Haptics
    {
        public static void Contact() => Vibrate(10);           // 램이 시료에 닿음
        public static void Break() => Vibrate(20, 30, 70);     // 파괴 순간 (시제품 navigator.vibrate([20, 30, 70]))
        public static void Slam() => Vibrate(25);              // 램 내려찍기
        public static void Stamp() => Vibrate(15);             // 도장이 찍힘 (시험 판정 · 요청서 결재)

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void JodalVibrate(int a, int b, int c);
#endif

        static void Vibrate(int a, int b = 0, int c = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            JodalVibrate(a, b, c);
#endif
        }
    }
}
