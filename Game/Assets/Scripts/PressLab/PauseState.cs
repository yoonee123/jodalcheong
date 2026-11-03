namespace Jodal.PressLab
{
    // 일시정지(P05) 동안 게임 시간을 멈춘다 (Screens P05, T-032). 걷는 방의 시계는 모두 실제 시간(unscaled)이라 Time.timeScale 로는 멈추지 않는다 —
    // 방·시험·직원·움직임(UiKit.Tween·Wait)이 매 프레임 이 값을 보고 그 프레임을 건너뛴다. 그래서 시험 중에 열었다 닫아도 결과가 바뀌지 않는다.
    // 걷는 방(RoomGame)만 켠다. 옛 한 화면 씬은 쓰지 않는다
    public static class PauseState
    {
        public static bool On { get; set; }
    }
}
