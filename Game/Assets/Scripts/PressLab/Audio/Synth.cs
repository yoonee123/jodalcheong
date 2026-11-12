using System;
using UnityEngine;

namespace Jodal.PressLab
{
    public enum Wave { Square, Triangle, Sawtooth, Sine }
    public enum FilterType { Lowpass, Highpass, Bandpass }

    // 소리 합성기 (T-023 — 11/10 사용자 "소리는 코드 합성"). 시제품 Prototypes/press-test-lab-2d.html 의 Audio 블록(Web Audio 의 tone · noise)을
    // 샘플 배열에 직접 그린다 — 같은 이름 · 같은 인자 꼴이라 시제품 값을 그대로 옮길 수 있다. 게임이 시작할 때 한 번 그려 AudioClip 으로 만든다(Sfx).
    // 웹 빌드에서도 돌게 실시간 필터(OnAudioFilterRead · AudioMixer · 필터 컴포넌트)를 쓰지 않고, 필터 · 엔벨로프 · 압축을 모두 여기서 샘플에 건다.
    //  - tone: 사각 · 삼각 · 톱니 · 사인. 높이는 시작 → 끝 지수 변화, 크기는 공격(사각·톱니·삼각·사인 8 ms) 뒤 지수 감쇠 (Web Audio exponentialRamp 와 같은 꼴)
    //  - noise: 흰 잡음을 저역 · 고역 · 대역 필터(Web Audio BiquadFilter 와 같은 식)로 거른다. 필터 주파수도 시작 → 끝 지수 변화, 공격 6 ms
    //  - 고리(loop) 버퍼: 끝을 넘는 소리는 처음으로 감아 더한다 — 배경음 · 계속 나는 소리의 이음새에서 딱 소리가 나지 않는다
    //  - Compress: 시제품이 마지막에 거는 DynamicsCompressor(Web Audio 기본값)를 소리 하나씩 흉내 낸다 — 작은 소리는 키우고 큰 소리는 눌러
    //    효과음끼리 크기 차이가 시제품과 비슷해진다. 그 뒤 Limit 이 잡음의 순간 끝값을 눌러 여러 소리가 겹쳐도 깨지지 않게 한다
    public sealed class SynthBuffer
    {
        public readonly int Rate;
        public readonly float[] Data;
        public readonly bool Loop;
        readonly System.Random rng;

        public SynthBuffer(float seconds, int rate, int seed, bool loop = false)
        {
            Rate = rate;
            Data = new float[Mathf.Max(1, Mathf.CeilToInt(seconds * rate))];
            Loop = loop;
            rng = new System.Random(seed);
        }

        public float Seconds => Data.Length / (float)Rate;

        // 시제품 rand(a, b) — 변형마다 다른 씨앗으로 그린다
        public float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ---------- 시제품 tone · noise ----------

        // f2 가 0 이면 높이가 그대로다. duty: 사각파의 켜짐 비율 (0.5 = 시제품 사각파, 배경음은 0.125 · 0.25).
        // end: 끝 크기 (시제품은 늘 0.0001 — 배경음 가락처럼 덜 줄어들게 하려면 크게)
        public void Tone(float t0 = 0, float dur = 0.3f, Wave type = Wave.Square, float f = 120, float f2 = 0, float gain = 0.5f, float duty = 0.5f, float attack = 0.008f, float end = Floor)
        {
            var osc = new Osc(type, duty);
            Render(t0, dur, gain, attack, f, f2, (fr, dt) => osc.Next(fr, dt), null, false, end);
        }

        // hold: 엔벨로프 없이 고르게 (계속 나는 소리)
        public void Noise(float t0 = 0, float dur = 0.3f, FilterType type = FilterType.Bandpass, float f = 1000, float f2 = 0, float q = 1, float gain = 0.5f, float attack = 0.006f, bool hold = false)
        {
            var bq = new Biquad(type, q, Rate);
            Render(t0, dur, gain, attack, f, f2, (fr, dt) => (float)(rng.NextDouble() * 2 - 1), bq, hold, Floor);
        }

        // 필터를 건 음 (계속 나는 소리의 웅웅 — 시제품 setHum 의 사각파 → 저역 필터)
        public void FilteredTone(float t0, float dur, Wave type, float f, float gain, FilterType pass, float cutoff, float q, float attack = 0.008f)
        {
            var osc = new Osc(type, 0.5f);
            var bq = new Biquad(pass, q, Rate);
            bq.Set(cutoff);
            Render(t0, dur, gain, attack, f, 0, (fr, dt) => bq.Run(osc.Next(fr, dt)), null, true, Floor);
        }

        // 진동 버즈 (팩스 — 11/10 사용자 3층 3차 "전자음 드드득, 전화 올 때 진동소리처럼"): 낮은 사각파 + 두 배 사각파(×0.3) + 저역 잡음(×0.5)을
        // 고르게 울리고, rattle Hz 로 덜덜 끊는다 (켜짐 1 · 꺼짐 0.2 를 0.45 + 0.55 배로 — 책상 위 진동 같은 결)
        public void Buzz(float t0, float dur, float hz, float gain, float rattle)
        {
            var pb = new SynthBuffer(dur + 0.02f, Rate, rng.Next());
            pb.FilteredTone(0, dur, Wave.Square, hz, gain, FilterType.Lowpass, 1400, 0.7f, 0.006f);
            pb.FilteredTone(0, dur, Wave.Square, hz * 2.01f, gain * 0.3f, FilterType.Lowpass, 1400, 0.7f, 0.006f);
            pb.Noise(dur: dur, type: FilterType.Lowpass, f: 400, gain: gain * 0.5f, attack: 0.006f, hold: true);
            var start = Mathf.RoundToInt(t0 * Rate);
            var len = Data.Length;
            for (var i = 0; i < pb.Data.Length; i++)
            {
                var at = start + i;
                if (Loop) at = ((at % len) + len) % len;
                else if (at < 0 || at >= len) continue;
                var t = i / (float)Rate;
                Data[at] += pb.Data[i] * (0.45f + 0.55f * (Mathf.Sin(2 * Mathf.PI * rattle * t) > 0 ? 1 : 0.2f));
            }
        }

        const float Floor = 0.0001f;

        // 한 소리를 그린다. src(주파수, 1/표본율) → 원래 표본. filter 가 있으면 주파수는 필터 주파수로 쓰고, 없으면 음 높이로 쓴다.
        // flat: 엔벨로프 없이 공격 · 끝만 짧게 (계속 나는 소리). 지수 변화는 표본마다 같은 비를 곱해 간다 (Pow 를 표본마다 부르지 않게)
        void Render(float t0, float dur, float gain, float attack, float f, float f2, Func<float, float, float> src, Biquad filter, bool flat, float end)
        {
            if (dur <= 0 || gain <= 0) return;
            var dt = 1f / Rate;
            var start = Mathf.RoundToInt(t0 * Rate);
            var n = Mathf.Max(1, Mathf.RoundToInt(dur * Rate));
            var sweep = f2 > 0 && Mathf.Abs(f2 - f) > 1e-3f;
            var fStep = sweep ? Math.Pow(f2 / f, 1.0 / n) : 1;
            var att = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(attack, dur * 0.5f) * Rate));
            end = Mathf.Clamp(end, Floor, gain);
            double up = Math.Pow(gain / Floor, 1.0 / att), down = Math.Pow(end / gain, 1.0 / Mathf.Max(1, n - att));
            var fade = Mathf.Max(32, Mathf.RoundToInt(0.004f * Rate));     // 끝 4 ms 를 0 으로 (끝 크기에서 멈추는 턱을 없앤다)
            double fr = f, env = Floor;
            var len = Data.Length;
            for (var i = 0; i < n; i++)
            {
                float x;
                if (filter != null)
                {
                    if ((i & 15) == 0 && (sweep || i == 0)) filter.Set((float)fr);
                    x = filter.Run(src(0, dt));
                }
                else x = src((float)fr, dt);
                fr *= fStep;

                // 크기: 0.0001 → gain (공격, 지수) → end (끝, 지수) — Web Audio 의 exponentialRampToValueAtTime 두 번과 같다
                float e;
                if (flat) e = Mathf.Min(1, Mathf.Min(i, n - 1 - i) / (float)att) * gain;
                else
                {
                    e = (float)env;
                    env = i < att ? env * up : i == att ? gain * down : env * down;
                    if (i == att - 1) env = gain;
                    if (i > n - fade) e *= (n - i) / (float)fade;
                }

                var at = start + i;
                if (Loop) at = ((at % len) + len) % len;
                else if (at < 0 || at >= len) continue;
                Data[at] += x * e;
            }
        }

        // ---------- 마무리 ----------

        public float Peak()
        {
            var p = 0f;
            foreach (var v in Data) p = Mathf.Max(p, Mathf.Abs(v));
            return p;
        }

        public void Scale(float k)
        {
            for (var i = 0; i < Data.Length; i++) Data[i] *= k;
        }

        // from 초부터 seconds 초를 잘라 낸다 (계속 나는 웅웅: 정수 Hz 음을 길게 그린 뒤 가운데 한 주기 묶음을 고리로)
        public float[] Slice(float from, float seconds)
        {
            var s = Mathf.Clamp(Mathf.RoundToInt(from * Rate), 0, Data.Length);
            var n = Mathf.Clamp(Mathf.RoundToInt(seconds * Rate), 0, Data.Length - s);
            var o = new float[n];
            Array.Copy(Data, s, o, 0, n);
            return o;
        }

        // 고리 버퍼가 아닌 잡음 고리: 끝 fade 초를 처음에 겹쳐 섞은 뒤 그만큼 잘라 낸 배열을 돌려준다 (잡음 고리의 이음새)
        public float[] CrossfadeLoop(float fade)
        {
            var c = Mathf.Clamp(Mathf.RoundToInt(fade * Rate), 1, Data.Length / 2);
            var n = Data.Length - c;
            var o = new float[n];
            Array.Copy(Data, o, n);
            for (var i = 0; i < c; i++)
            {
                var w = i / (float)c;
                o[i] = Data[i] * Mathf.Sqrt(w) + Data[n + i] * Mathf.Sqrt(1 - w);
            }
            return o;
        }

        // 시제품의 마지막 단: master 0.85 → DynamicsCompressor (Web Audio 기본값 문턱 −24 dB · 무릎 30 dB · 비 12 · 공격 3 ms · 놓기 250 ms ·
        // 자동 보정 이득 · 미리 보기 6 ms). 소리 하나씩 걸어 시제품에서 들리던 크기 차이를 흉내 낸다
        public static void Compress(float[] x, int rate, float master = 0.85f)
        {
            const float T = -24, K = 30, R = 12;
            var makeup = -0.6f * Curve(0, T, K, R);                 // 0 dB 입력의 줄어든 만큼의 0.6 제곱 (Web Audio 명세)
            var look = Mathf.RoundToInt(0.006f * rate);
            float atk = Mathf.Exp(-1f / (0.003f * rate)), rel = Mathf.Exp(-1f / (0.25f * rate));
            var env = 0f;
            var gain = new float[x.Length];
            for (var i = 0; i < x.Length; i++)
            {
                // 미리 보기: look 표본 앞의 크기로 지금 이득을 정한다 (시작의 큰 소리가 보정 이득째로 튀지 않게)
                var ahead = i + look < x.Length ? Mathf.Abs(x[i + look]) * master : 0;
                env = ahead > env ? atk * env + (1 - atk) * ahead : rel * env + (1 - rel) * ahead;
                var db = 20 * Mathf.Log10(Mathf.Max(env, 1e-6f));
                gain[i] = Mathf.Pow(10, (Curve(db, T, K, R) - db + makeup) / 20);
            }
            for (var i = 0; i < x.Length; i++) x[i] *= master * gain[i];
        }

        // 끝값 누르기: 압축기는 평균 크기를 보고 줄이므로 잡음의 순간 끝값은 1 을 넘기도 한다(금 소리 1.04). knee 위를 ceiling 까지 부드럽게 눌러
        // 여러 소리가 겹쳐도 출력이 깨지지 않게 한다 (knee 아래는 그대로 — 크기는 거의 바뀌지 않는다)
        public static void Limit(float[] x, float knee, float ceiling)
        {
            var room = Mathf.Max(1e-4f, ceiling - knee);
            for (var i = 0; i < x.Length; i++)
            {
                var a = Mathf.Abs(x[i]);
                if (a <= knee) continue;
                var y = knee + room * (float)Math.Tanh((a - knee) / room);
                x[i] = x[i] < 0 ? -y : y;
            }
        }

        // 계속 나는 소리 · 배경음처럼 크기가 고른 소리: 정상 상태의 압축 이득 하나로 (고리 이음새가 바뀌지 않게)
        public static float CompressGain(float level, float master = 0.85f)
        {
            const float T = -24, K = 30, R = 12;
            var makeup = -0.6f * Curve(0, T, K, R);
            var db = 20 * Mathf.Log10(Mathf.Max(level * master, 1e-6f));
            return master * Mathf.Pow(10, (Curve(db, T, K, R) - db + makeup) / 20);
        }

        static float Curve(float db, float t, float k, float r)
        {
            if (db <= t - k / 2) return db;
            if (db >= t + k / 2) return t + (db - t) / r;
            var d = db - t + k / 2;
            return db + (1 / r - 1) * d * d / (2 * k);
        }

        // ---------- 발진기 (사각 · 톱니는 polyBLEP 로 높은 음의 접힘을 줄인다 — Web Audio 의 띠 제한 파형과 비슷하게) ----------

        sealed class Osc
        {
            readonly Wave type;
            readonly float duty;
            double phase;

            public Osc(Wave type, float duty)
            {
                this.type = type;
                this.duty = Mathf.Clamp(duty, 0.05f, 0.95f);
            }

            public float Next(float f, float dt)
            {
                var inc = f * dt;
                var p = (float)phase;
                float v;
                switch (type)
                {
                    case Wave.Sine: v = Mathf.Sin(2 * Mathf.PI * p); break;
                    case Wave.Triangle: v = 1 - 4 * Mathf.Abs(Mathf.Repeat(p + 0.25f, 1) - 0.5f); break;
                    case Wave.Sawtooth: v = 2 * p - 1 - Blep(p, inc); break;
                    default:
                        v = (p < duty ? 1 : -1) + Blep(p, inc) - Blep((float)((phase - duty + 1) % 1), inc);
                        v -= 2 * duty - 1;      // 켜짐 비율이 0.5 가 아니면 생기는 치우침(DC)을 뺀다
                        break;
                }
                phase += inc;
                phase -= Math.Floor(phase);
                return v;
            }

            static float Blep(float t, float dt)
            {
                if (dt <= 0) return 0;
                if (t < dt) { t /= dt; return t + t - t * t - 1; }
                if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
                return 0;
            }
        }

        // ---------- 쌍2차 필터 (Web Audio BiquadFilterNode 와 같은 식: 저역 · 고역의 Q 는 dB, 대역의 Q 는 그대로) ----------

        sealed class Biquad
        {
            readonly FilterType type;
            readonly float q;
            readonly int rate;
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;

            public Biquad(FilterType type, float q, int rate)
            {
                this.type = type;
                this.q = q;
                this.rate = rate;
            }

            public void Set(float f)
            {
                var w = 2 * Mathf.PI * Mathf.Clamp(f, 10, rate * 0.49f) / rate;
                float cs = Mathf.Cos(w), sn = Mathf.Sin(w);
                var alpha = type == FilterType.Bandpass ? sn / (2 * Mathf.Max(q, 1e-3f)) : sn / (2 * Mathf.Pow(10, q / 20));
                var a0 = 1 + alpha;
                switch (type)
                {
                    case FilterType.Lowpass: b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; break;
                    case FilterType.Highpass: b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = b0; break;
                    default: b0 = alpha; b1 = 0; b2 = -alpha; break;
                }
                b0 /= a0; b1 /= a0; b2 /= a0;
                a1 = -2 * cs / a0;
                a2 = (1 - alpha) / a0;
            }

            public float Run(float x)
            {
                var y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x;
                y2 = y1; y1 = y;
                return y;
            }
        }
    }
}
