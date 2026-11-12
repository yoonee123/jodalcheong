using UnityEditor;
using UnityEngine;

namespace Jodal.PressLab.EditorTools
{
    // 소리 들어 보기 (T-023 · T-029 통합 지시서 1-2 의 11): Play 중에 소리 표의 모든 소리를 이름을 콘솔에 찍으며 1초 간격으로 차례로 낸다.
    // 3층에서 사용자가 소리만 따로 들어 보는 데 쓴다 (값은 Assets/Scripts/PressLab/Audio/SoundTable.cs 한 곳)
    public static class SoundMenu
    {
        const string Path = "Tools/조달 검수/소리: 모두 들어 보기";

        [MenuItem(Path)]
        static void Audition()
        {
            if (!Sfx.Ready) { Debug.LogWarning("[소리] Play 중에만 들어 볼 수 있어요"); return; }
            Sfx.Audition();
        }

        [MenuItem(Path, true)]
        static bool CanAudition() => EditorApplication.isPlaying;
    }
}
