using UnityEngine;

namespace Jodal.PressLab
{
    // 배경음 한 곡 (T-023 — 지시서 1-2 의 5): 코드로 만든 조용한 8비트 루프. 타이틀부터 사무실 · 실험실 · 하루 화면까지 같은 곡이 이어진다.
    // 느낌은 "조용한 사무실의 가벼운 긴장" — 감동 · 비장 연출을 하지 않는다 (기획 원칙). 그래서 단조(가단조)에 시계처럼 째깍이는 박과
    // 낮은 삼각파 베이스, 작은 펄스 분산화음을 깔고, 가락은 뒤 절반에만 드문드문 둔다. 끝 화음(E)이 처음(Am)으로 돌아가는 긴장으로 이어 돈다.
    // 96 BPM · 4/4 · 16마디 = 정확히 40초. 고리 버퍼에 그려 끝을 넘는 소리는 처음에 감아 더하므로 이음새에서 딱 소리가 나지 않는다.
    // 값은 모두 ⚠ (통합 3층에서 사용자가 들어 보고 바꾼다). 크기 · 시험 중 작아지는 배율은 SoundTable 에 있다
    public static class Bgm
    {
        public const int Rate = 22050;          // 8비트 느낌이고 길어서 효과음의 절반 표본율 (메모리 · 시작 비용)
        const float Bpm = 96;
        const int Bars = 16;
        const float Beat = 60 / Bpm;            // 0.625초
        public const float Seconds = Bars * 4 * Beat;   // 40초

        // 두 마디마다 화음 (근음 MIDI · 3음 · 5음은 Arp 에서): Am · F · Dm · E | Am · F · G · E
        static readonly int[] Roots = { 45, 41, 38, 40, 45, 41, 43, 40 };                      // 베이스 근음 (A2 F2 D2 E2 A2 F2 G2 E2)
        static readonly int[][] Chords =
        {
            new[] { 69, 72, 76 }, new[] { 65, 69, 72 }, new[] { 62, 65, 69 }, new[] { 64, 68, 71 },  // Am F Dm E
            new[] { 69, 72, 76 }, new[] { 65, 69, 72 }, new[] { 67, 71, 74 }, new[] { 64, 68, 71 },  // Am F G E
        };
        static readonly int[] ArpA = { 0, 1, 2, 1, 0, 1, 2, 1 };     // 화음의 앞 마디: 오르내림 (8분음표)
        static readonly int[] ArpB = { 0, 2, 1, 2, 0, 2, 1, 2 };     // 뒤 마디

        // 가락 (박 위치 · MIDI · 길이 박). 5~8 마디와 9~16 마디에만 드문드문
        static readonly float[,] Lead =
        {
            // 5~6 (Dm)
            { 16, 74, 1.5f }, { 17.5f, 77, 0.5f }, { 18, 76, 1 }, { 19, 74, 1 }, { 20, 69, 2 },
            // 7~8 (E)
            { 24, 68, 1.5f }, { 25.5f, 71, 0.5f }, { 26, 76, 1 }, { 27, 74, 1 }, { 28, 71, 2 },
            // 9~12 (Am · F)
            { 32, 76, 1 }, { 34, 72, 1 }, { 35, 69, 1 }, { 40, 72, 1 }, { 41, 69, 1 }, { 42, 72, 1 }, { 43, 77, 1 }, { 44, 76, 2 },
            // 13~16 (G · E)
            { 48, 74, 1.5f }, { 49.5f, 71, 0.5f }, { 50, 67, 1 }, { 51, 71, 1 }, { 52, 74, 2 },
            { 56, 76, 1 }, { 57, 74, 0.5f }, { 57.5f, 72, 0.5f }, { 58, 71, 1 }, { 59, 68, 1 }, { 60, 71, 1.5f },
        };

        // 소리 크기 (그린 뒤 전체 최고값을 1 로 맞춘다 — 실제 크기는 SoundTable.BgmVolume)
        const float BassGain = 0.24f, ArpGain = 0.06f, LeadGain = 0.085f, TickGain = 0.05f, TockGain = 0.03f;

        static float Hz(float midi) => 440 * Mathf.Pow(2, (midi - 69) / 12f);

        public static float[] Make()
        {
            var b = new SynthBuffer(Seconds, Rate, 96, loop: true);
            for (var bar = 0; bar < Bars; bar++)
            {
                var c = bar / 2;
                var t = bar * 4 * Beat;
                // 베이스: 근음 · 5도 · 옥타브 · 5도 (4분음표, 짧게 끊어)
                int[] steps = { 0, 7, 12, 7 };
                for (var i = 0; i < 4; i++)
                    b.Tone(t0: t + i * Beat, dur: Beat * 0.55f, type: Wave.Triangle, f: Hz(Roots[c] + steps[i]), gain: BassGain, end: BassGain * 0.05f);
                // 분산화음: 25% 펄스, 8분음표마다 아주 짧게
                var arp = bar % 2 == 0 ? ArpA : ArpB;
                for (var i = 0; i < 8; i++)
                    b.Tone(t0: t + i * Beat / 2, dur: 0.12f, type: Wave.Square, f: Hz(Chords[c][arp[i]]), gain: ArpGain, duty: 0.25f);
                // 째깍: 박마다 높은 잡음 (뒤 8분은 더 작게)
                for (var i = 0; i < 4; i++)
                {
                    b.Noise(t0: t + i * Beat, dur: 0.025f, type: FilterType.Highpass, f: 5000, gain: TickGain);
                    b.Noise(t0: t + i * Beat + Beat / 2, dur: 0.02f, type: FilterType.Highpass, f: 7000, gain: TockGain);
                }
            }
            for (var i = 0; i < Lead.GetLength(0); i++)
            {
                var at = Lead[i, 0] * Beat;
                var len = Lead[i, 2] * Beat;
                b.Tone(t0: at, dur: len * 0.95f, type: Wave.Square, f: Hz(Lead[i, 1]), gain: LeadGain, duty: 0.125f, attack: 0.012f, end: LeadGain * 0.2f);
            }
            var peak = b.Peak();
            if (peak > 0) b.Scale(1 / peak);
            return b.Data;
        }
    }
}
