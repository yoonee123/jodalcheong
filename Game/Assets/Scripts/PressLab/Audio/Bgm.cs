using UnityEngine;

namespace Jodal.PressLab
{
    // 배경음 두 곡 (T-023 — 지시서 1-2 의 5, 11/10 사용자 3층 "한 곡만 진행되니까 물림 — 연수날하고 실제 플레이때하고 브금이 달랐으면").
    // 둘 다 코드로 만든 조용한 8비트 루프이고, 고리 버퍼에 그려 끝을 넘는 소리는 처음에 감아 더하므로 이음새에서 딱 소리가 나지 않는다.
    // 감동 · 비장 연출을 하지 않는다 (기획 원칙). 값은 모두 ⚠ — 크기 · 시험 중 작아지는 배율은 SoundTable 에 있다.
    //  - Office (업무 곡, 사용자가 3층에서 "마음에 든다"): 타이틀 · 1~5일차 · 하루 화면. "조용한 사무실의 가벼운 긴장" — 가단조, 시계처럼 째깍이는 박,
    //    낮은 삼각파 베이스, 작은 25% 펄스 분산화음, 가락은 뒤 절반에만 드문드문. 끝 화음(E)이 처음(Am)으로 돌아가는 긴장으로 이어 돈다. 96 BPM 16마디 = 40초
    //  - Training (연수 곡): 0일차 연수 동안만. 배우는 날이라 밝고 가볍게 — 바장조, 통통 튀는 베이스(근음 · 옥타브), 둥근 50% 펄스 분산화음,
    //    째깍 대신 낮은 "둥" 과 사락거리는 박, 가락은 5마디부터 쉬운 오르내림. 끝 화음(C)이 처음(F)으로 풀린다. 112 BPM 16마디 ≈ 34초
    public static class Bgm
    {
        public const int Rate = 22050;          // 8비트 느낌이고 길어서 효과음의 절반 표본율 (메모리 · 시작 비용)

        public sealed class Song
        {
            public string Name;
            public float Bpm;
            public int Bars = 16;
            public int Seed;
            public int[] Roots;                 // 두 마디마다 베이스 근음 (MIDI)
            public int[][] Chords;              // 두 마디마다 분산화음 세 음 (MIDI)
            public int[] BassSteps;             // 베이스 4분음표 네 개의 근음 위 반음 수
            public int[] ArpA, ArpB;            // 화음의 앞 · 뒤 마디 8분음표 (Chords 의 몇 번째 음)
            public float ArpDuty;               // 분산화음 사각파 켜짐 비율
            public float LeadDuty;              // 가락 사각파 켜짐 비율
            public float[,] Lead;               // 가락 (박 위치 · MIDI · 길이 박)
            public bool Clock;                  // 째깍 박 (업무 곡) — 아니면 둥 · 사락 (연수 곡)
            public float BassGain, ArpGain, LeadGain, TickGain, TockGain;

            public float Beat => 60 / Bpm;
            public float Seconds => Bars * 4 * Beat;
        }

        // 업무 곡 (11/10 처음 만든 곡 그대로)
        public static readonly Song Office = new Song
        {
            Name = "bgm", Bpm = 96, Seed = 96, Clock = true,
            // Am · F · Dm · E | Am · F · G · E
            Roots = new[] { 45, 41, 38, 40, 45, 41, 43, 40 },
            Chords = new[]
            {
                new[] { 69, 72, 76 }, new[] { 65, 69, 72 }, new[] { 62, 65, 69 }, new[] { 64, 68, 71 },
                new[] { 69, 72, 76 }, new[] { 65, 69, 72 }, new[] { 67, 71, 74 }, new[] { 64, 68, 71 },
            },
            BassSteps = new[] { 0, 7, 12, 7 },
            ArpA = new[] { 0, 1, 2, 1, 0, 1, 2, 1 },
            ArpB = new[] { 0, 2, 1, 2, 0, 2, 1, 2 },
            ArpDuty = 0.25f, LeadDuty = 0.125f,
            Lead = new float[,]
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
            },
            BassGain = 0.24f, ArpGain = 0.06f, LeadGain = 0.085f, TickGain = 0.05f, TockGain = 0.03f,
        };

        // 연수 곡 (11/10 사용자 3층 요청)
        public static readonly Song Training = new Song
        {
            Name = "bgm.training", Bpm = 112, Seed = 112, Clock = false,
            // F · Dm · Bb · C | F · Dm · Gm · C
            Roots = new[] { 41, 38, 46, 48, 41, 38, 43, 48 },
            Chords = new[]
            {
                new[] { 65, 69, 72 }, new[] { 62, 65, 69 }, new[] { 65, 70, 74 }, new[] { 64, 67, 72 },
                new[] { 65, 69, 72 }, new[] { 62, 65, 69 }, new[] { 62, 67, 70 }, new[] { 64, 67, 72 },
            },
            BassSteps = new[] { 0, 12, 7, 12 },
            ArpA = new[] { 0, 2, 1, 2, 0, 2, 1, 2 },
            ArpB = new[] { 2, 1, 0, 1, 2, 1, 0, 1 },
            ArpDuty = 0.5f, LeadDuty = 0.25f,
            Lead = new float[,]
            {
                // 5~6 (Bb)
                { 16, 74, 1 }, { 17, 72, 0.5f }, { 17.5f, 70, 0.5f }, { 18, 69, 1 }, { 19, 70, 1 }, { 20, 74, 2 },
                // 7~8 (C)
                { 24, 72, 1 }, { 25, 71, 0.5f }, { 25.5f, 72, 0.5f }, { 26, 76, 1 }, { 27, 74, 1 }, { 28, 72, 2 },
                // 9~12 (F · Dm)
                { 32, 77, 1 }, { 33, 76, 0.5f }, { 33.5f, 74, 0.5f }, { 34, 72, 1 }, { 35, 69, 1 }, { 36, 72, 1.5f }, { 37.5f, 69, 0.5f }, { 38, 65, 1.5f },
                { 40, 74, 1 }, { 41, 72, 1 }, { 42, 69, 1 }, { 43, 72, 1 }, { 44, 74, 2 },
                // 13~16 (Gm · C)
                { 48, 74, 1.5f }, { 49.5f, 70, 0.5f }, { 50, 67, 1 }, { 51, 70, 1 }, { 52, 74, 2 },
                { 56, 76, 1 }, { 57, 74, 0.5f }, { 57.5f, 72, 0.5f }, { 58, 71, 1 }, { 59, 67, 1 }, { 60, 72, 2 },
            },
            BassGain = 0.24f, ArpGain = 0.05f, LeadGain = 0.08f, TickGain = 0.035f, TockGain = 0.16f,
        };

        static float Hz(float midi) => 440 * Mathf.Pow(2, (midi - 69) / 12f);

        public static float[] Make(Song s)
        {
            var beat = s.Beat;
            var b = new SynthBuffer(s.Seconds, Rate, s.Seed, loop: true);
            for (var bar = 0; bar < s.Bars; bar++)
            {
                var c = bar / 2;
                var t = bar * 4 * beat;
                // 베이스: 4분음표, 짧게 끊어
                for (var i = 0; i < 4; i++)
                    b.Tone(t0: t + i * beat, dur: beat * 0.55f, type: Wave.Triangle, f: Hz(s.Roots[c] + s.BassSteps[i]), gain: s.BassGain, end: s.BassGain * 0.05f);
                // 분산화음: 8분음표마다 아주 짧게
                var arp = bar % 2 == 0 ? s.ArpA : s.ArpB;
                for (var i = 0; i < 8; i++)
                    b.Tone(t0: t + i * beat / 2, dur: 0.12f, type: Wave.Square, f: Hz(s.Chords[c][arp[i]]), gain: s.ArpGain, duty: s.ArpDuty);
                for (var i = 0; i < 4; i++)
                {
                    if (s.Clock)
                    {
                        // 째깍: 박마다 높은 잡음 (뒤 8분은 더 작게)
                        b.Noise(t0: t + i * beat, dur: 0.025f, type: FilterType.Highpass, f: 5000, gain: s.TickGain);
                        b.Noise(t0: t + i * beat + beat / 2, dur: 0.02f, type: FilterType.Highpass, f: 7000, gain: s.TockGain);
                    }
                    else
                    {
                        // 둥 · 사락: 1 · 3박에 낮은 삼각파 "둥", 8분음표마다 대역 잡음 "사락" (뒤 8분은 조금 크게 — 통통 튀게)
                        if (i % 2 == 0) b.Tone(t0: t + i * beat, dur: 0.09f, type: Wave.Triangle, f: 110, f2: 55, gain: s.TockGain);
                        b.Noise(t0: t + i * beat, dur: 0.03f, type: FilterType.Bandpass, f: 6000, q: 1.5f, gain: s.TickGain * 0.7f);
                        b.Noise(t0: t + i * beat + beat / 2, dur: 0.03f, type: FilterType.Bandpass, f: 6000, q: 1.5f, gain: s.TickGain);
                    }
                }
            }
            for (var i = 0; i < s.Lead.GetLength(0); i++)
            {
                var at = s.Lead[i, 0] * beat;
                var len = s.Lead[i, 2] * beat;
                b.Tone(t0: at, dur: len * 0.95f, type: Wave.Square, f: Hz(s.Lead[i, 1]), gain: s.LeadGain, duty: s.LeadDuty, attack: 0.012f, end: s.LeadGain * 0.2f);
            }
            var peak = b.Peak();
            if (peak > 0) b.Scale(1 / peak);
            return b.Data;
        }
    }
}
