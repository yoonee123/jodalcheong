using System;
using UnityEngine;

namespace Jodal.PressLab
{
    // 한 번 소리는 World(방 · 시험 — 일시정지 동안 멈춘다)와 Ui(버튼 · 창 · 하루 화면 — 일시정지 중에도 난다) 둘로 나뉜다
    public enum SoundBus { World, Ui }

    public sealed class SoundDef
    {
        public string Id;
        public string Moment;           // 소리 표의 "순간" (들어 보기 · 통합 보고서)
        public SoundBus Bus;
        public float Volume = 1;        // 크기 (0 이면 안 난다 — 3층에서 소리를 빼 달라고 하면 0)
        public float Jitter;            // 높이 흔들림 (± 비율 — 0.05 면 ±5%)
        public float Gap;               // 같은 소리의 최소 간격 (초). 한 프레임에 겹쳐 커지지 않게
        public int Kinds = 1;           // 갈래 (압착 삐걱 · 파괴: 0 광물 · 1 나무)
        public int Variants = 1;        // 갈래마다 미리 그려 두는 변형 수 (번갈아 쓴다)
        public float Length;            // 그릴 길이 (초)
        public Action<SynthBuffer, int> Recipe;     // (버퍼, 갈래). 변형은 버퍼의 씨앗만 다르다
        public Func<float[]> Make;      // 계속 나는 소리 (고리) — 다 그린 표본을 돌려준다
        public string YieldTo;          // 같은 프레임에 이 소리가 났으면 내지 않는다 (버튼으로 창을 열 때 종이 소리가 딸깍에 섞이지 않게 — 11/10 사용자 3층)
        public bool Cut;                // 같은 소리가 다시 나면 앞 소리를 끊는다 (긴 소리를 장마다 낼 때 — 사고 소식, T-061)
        public bool Loop => Make != null;
    }

    // 소리 표 (T-023 · T-029 통합 지시서 1-3, 값은 모두 ⚠ — 통합 3층에서 사용자가 들어 보고 그 자리에서 바꾼다).
    // 소리 이름(id)마다 합성 조리법 · 크기 · 높이 흔들림 · 최소 간격이 여기 한 곳에 있다. 게임 코드는 Sfx.Play("press.contact") 처럼 이름으로만 부른다.
    // "시제품"이라고 적은 조리법은 Prototypes/press-test-lab-2d.html 의 sfx 같은 이름 함수 값 그대로다. 시제품이 마지막에 거는 압축기는 Synth.Compress 가 흉내 낸다.
    // 순간이 나는 자리 (코드): 압착 PressTest, 낙하 DropTest, 내열 HeatTest, 판정 LabTest · LabRoomUI · RoomUI.Sheets, 결과 · 하루 RoomUI.Sheets · RoomUI.Day,
    // 방 RoomGame · WorkerWalk, 버튼 UiKit · RoomUI.Clickable · HoldButton · DayZero
    public static class SoundTable
    {
        public const int Rate = 44100;          // 효과음 표본율 (배경음은 Bgm.Rate)
        public const float Bus = 0.8f;          // 효과음 전체 크기 ⚠ — 압착 파괴 + 웅웅 최대 + 삐걱 + 움찔 + 배경음이 겹쳐도 최고값 0.95 아래가 되게 (통합 보고서 3.4)
        public const float LimitKnee = 0.5f, LimitCeiling = 0.7f;     // 한 번 소리의 끝값 누르기: 0.5 위를 0.7 까지 부드럽게 (잡음 끝값 — Synth.Limit)
        public const float BgmVolume = 0.22f;   // 배경음 크기 ⚠
        public const float BgmDuck = 0.5f;      // 시험 중 배경음 배율 ⚠ (지시서 1-2 의 5)
        public const float BgmDuckTime = 0.25f; // 배경음이 작아지고 커지는 시간 상수 (초)
        public const float BgmSwap = 0.5f;      // 곡이 넘어가는 시간 (초) — 타이틀 · 연수 · 업무 곡, 방을 바꾸는 어두워짐 동안 (11/10 사용자 3층, Bgm)
        public const float LoopFade = 0.035f;   // 계속 나는 소리가 커지고 줄어드는 시간 상수 (초) — 0.1초면 거의 0 (지시서 "0.1초에 걸쳐 줄인다")

        // 순간을 고르는 값 (게임 코드가 읽는다)
        public const float ValveStep = 1 / 8f;  // 밸브 핸들 딸깍 간격 (바퀴) ⚠
        public const float ReelStepCm = 5;      // 감개 끼릭 간격 (cm) ⚠
        public const float ReelRise = 0.25f;    // 감개 끼릭이 최고 높이(150 cm)에서 이만큼 높아진다 ⚠
        public const float OverloadHold = 0.08f;    // 빨강 칸이 이만큼 이어지면 경고음 (바늘이 한 프레임 튀는 것에는 울리지 않게) ⚠
        public const float CreakFrom = 0.35f;   // 삐걱이 나기 시작하는 하중 비율 (파괴 하중 대비, 시제품)
        public const float CreakRate = 7;       // 삐걱 빈도: 초당 CreakRate × r³ 번 (시제품)
        public const float HumRise = 0.7f;      // 웅웅 높이: 하중 비율 0 → 1 에서 1 → 1.7배 (시제품 46 → 80 Hz)
        public const float HumLow = 0.6f, HumHigh = 0.85f;     // 웅웅 크기: 하중 비율 0 → 1 (시제품 0.1 → 0.28 을 압축기로 누른 꼴, 파괴와 겹칠 때 여유를 두고)
        public const float HumPeak = 0.3f;      // 웅웅 고리의 표본 최고값 (전 0.2) — 11/17 사용자 3층 "압착하는 소리 … 더 크게" ⚠ (사용자 확정값, T-057)
        public const float TorchOut = 0.75f;    // 토치 분사: 구역 밖이면 이 배 (구역 안 1)
        public const float TorchPeak = 0.2f;    // 토치 분사 고리의 게임 출력 최고값 (구역 안, Bus 를 곱한 뒤) — 11/10 사용자 3층 3차 "불소리가 너무 커" (전 약 0.23 → 0.13) →
                                                // 11/17 사용자 3층 "실험실 다 효과음이 낮아 … 불쏘는 소리 … 더 크게" → 0.2 ⚠ (사용자 확정값, T-057)

        public static readonly SoundDef[] All =
        {
            // ---------- 압착 ----------
            One("press.valve", "밸브 핸들을 1/8 바퀴 돌릴 때마다", SoundBus.World, 0.06f, (b, k) =>
            {
                b.Noise(dur: 0.03f, type: FilterType.Highpass, f: b.Rand(3500, 4500), gain: 0.18f);
                var f = b.Rand(1900, 2300);
                b.Tone(dur: 0.04f, type: Wave.Triangle, f: f, f2: f * 0.8f, gain: 0.08f);
            }, vol: 0.7f, jitter: 0.05f, gap: 0.04f, variants: 4),

            Loop("press.hum", "시료에 닿은 뒤 가압하는 동안 (계속)", SoundBus.World, Hum),

            One("press.contact", "램이 시료에 닿음", SoundBus.World, 0.25f, (b, k) =>
            {
                b.Tone(dur: 0.2f, type: Wave.Triangle, f: 150, f2: 60, gain: 0.45f);
                b.Noise(dur: 0.09f, type: FilterType.Lowpass, f: 1800, gain: 0.25f);
            }),

            // 시제품 creak(r, wood) 를 r = 0.7 로 그리고, 게임이 r 에 따라 크기를 바꾼다 (CreakVolume)
            One("press.creak", "가압 중 하중 35% 부터 점점 잦게 (광물 · 나무)", SoundBus.World, 0.3f, (b, k) =>
            {
                const float r = 0.7f;
                b.Noise(dur: b.Rand(0.05f, 0.15f), type: FilterType.Bandpass, f: b.Rand(260, 1200), q: b.Rand(6, 14), gain: 0.07f + 0.25f * r);
                if (k == 1) b.Tone(dur: b.Rand(0.12f, 0.28f), type: Wave.Sawtooth, f: b.Rand(90, 170), f2: b.Rand(55, 90), gain: 0.04f + 0.1f * r);
            }, vol: 0.75f, jitter: 0.05f, gap: 0.06f, kinds: 2, variants: 4),

            One("press.grunt", "직원 힘주기 단계가 오를 때", SoundBus.World, 0.14f, (b, k) =>
                b.Tone(dur: 0.12f, type: Wave.Square, f: 180, f2: 140, gain: 0.05f), jitter: 0.05f, gap: 0.8f, variants: 2),

            One("press.overload", "가압 속도가 빨강 칸에 0.08초 들 때 (한 번)", SoundBus.World, 0.25f, (b, k) =>
            {
                b.Tone(dur: 0.09f, type: Wave.Square, f: 330, gain: 0.07f);
                b.Tone(t0: 0.12f, dur: 0.09f, type: Wave.Square, f: 262, gain: 0.07f);
            }, gap: 0.5f),

            One("press.vent", "시도 실패로 하중이 빠질 때 (과부하 · 벗어남)", SoundBus.World, 0.55f, (b, k) =>
            {
                b.Noise(dur: 0.5f, type: FilterType.Lowpass, f: 2600, f2: 250, q: 0.7f, gain: 0.45f, attack: 0.012f);
                b.Noise(dur: 0.3f, type: FilterType.Highpass, f: 3500, gain: 0.07f, attack: 0.012f);
            }, gap: 0.3f),

            One("press.break", "시료 파괴 (광물 · 나무)", SoundBus.World, 0.85f, (b, k) =>
            {
                b.Noise(dur: 0.75f, type: FilterType.Lowpass, f: 9000, f2: 280, q: 0.7f, gain: 1.0f);
                b.Tone(dur: 0.6f, type: Wave.Triangle, f: 150, f2: 32, gain: 1.0f);
                for (var i = 0; i < 8; i++) b.Noise(t0: 0.03f + i * b.Rand(0.025f, 0.07f), dur: 0.05f, type: FilterType.Highpass, f: k == 1 ? 1400 : 3200, gain: 0.35f);
            }, gap: 0.2f, kinds: 2),

            One("press.slam", "파괴 뒤 램이 바닥까지 내려옴", SoundBus.World, 0.45f, (b, k) =>
            {
                b.Tone(dur: 0.42f, type: Wave.Triangle, f: 95, f2: 28, gain: 0.9f);
                b.Noise(dur: 0.25f, type: FilterType.Lowpass, f: 1400, f2: 200, gain: 0.5f);
            }, gap: 0.2f),

            // ---------- 낙하 ----------
            One("drop.reel", "감개를 당기는 동안 5 cm 마다", SoundBus.World, 0.08f, (b, k) =>
            {
                var f = b.Rand(1700, 2100);
                // 11/17 사용자 3층 "낙하실에서 줄 당기는 소리 … 더 크게" (사용자 확정값, T-057): 세기 0.16 · 0.1 → 0.3 · 0.2, 크기 0.8 → 1
                b.Noise(dur: 0.04f, type: FilterType.Bandpass, f: f, q: 8, gain: 0.3f);
                b.Noise(t0: 0.02f, dur: 0.03f, type: FilterType.Bandpass, f: f * 1.3f, q: 10, gain: 0.2f);
            }, vol: 1f, jitter: 0.04f, gap: 0.05f, variants: 4),

            One("drop.release", "손을 떼 추가 떨어지기 시작", SoundBus.World, 0.32f, (b, k) =>
                b.Noise(dur: 0.3f, type: FilterType.Bandpass, f: 500, f2: 2600, q: 2, gain: 0.35f, attack: 0.12f), gap: 0.2f),

            One("drop.short", "낮게 떼서 \"툭\"", SoundBus.World, 0.12f, (b, k) =>
            {
                b.Tone(dur: 0.1f, type: Wave.Triangle, f: 140, f2: 90, gain: 0.35f);
                b.Noise(dur: 0.04f, type: FilterType.Lowpass, f: 900, gain: 0.12f);
            }, gap: 0.2f),

            // 11/17 사용자 "낙하실에서 낙하하고 모자와 닿을때 소리를 더 격렬하고 크게" (T-061): 낮은 쿵을 두껍게(삼각파 + 한 옥타브 아래 사각파) · 몸통 잡음을 밝고 길게 ·
            // 쇠가 부딪는 짧은 쨍(대역 잡음 + 맞지 않는 높이 사각파 둘) · 되튐 딸깍 둘. 길이 0.3 → 0.45초 (뒤따르는 금 · 깨짐과 겹치므로 짧게).
            // 클립은 끝값 누르기(0.7)를 지나므로 최고값이 아니라 밀도로 커진다 — 전에는 삼각파 120→40 Hz 0.28초(0.85) + 저역 잡음 0.16초(0.5)
            One("drop.impact", "추가 시료에 부딪힘 — 쇠가 세게 부딪는 쾅", SoundBus.World, 0.45f, (b, k) =>
            {
                b.Tone(dur: 0.34f, type: Wave.Triangle, f: 130, f2: 38, gain: 1.0f, attack: 0.001f);                 // 쿵
                b.Tone(dur: 0.24f, type: Wave.Square, f: 66, f2: 30, gain: 0.3f, attack: 0.001f);                    // 쿵 아래 옥타브
                b.Noise(dur: 0.3f, type: FilterType.Lowpass, f: 6000, f2: 350, gain: 0.85f, attack: 0.001f);        // 몸통 (밝게 · 길게)
                b.Noise(dur: 0.09f, type: FilterType.Bandpass, f: 3400, q: 2.5f, gain: 0.9f, attack: 0.001f);       // 쨍
                b.Tone(dur: 0.2f, type: Wave.Square, f: 1870, f2: 1720, gain: 0.07f, attack: 0.001f);                // 쇠 울림 (맞지 않는 높이 둘)
                b.Tone(dur: 0.15f, type: Wave.Square, f: 2630, f2: 2420, gain: 0.05f, attack: 0.001f);
                b.Noise(t0: 0.06f, dur: 0.03f, type: FilterType.Highpass, f: 2500, gain: 0.45f);                      // 되튐 딸깍
                b.Noise(t0: 0.11f, dur: 0.025f, type: FilterType.Highpass, f: 2900, gain: 0.3f);
            }, gap: 0.2f),

            // 11/17 사용자 3층 "낙하할 때 금가는 소리 더 크게 강하게" (사용자 확정값, T-057 3층): 고역 잡음 세 번(0.4 · 0.3 · 0.25, 0.25초) →
            // 날카로운 "쩍"(고역 + 중역 대역 잡음 + 짧게 꺾이는 삼각파 몸통) 뒤 갈라지며 번지는 터짐 넷, 0.4초
            One("drop.crack", "시료에 금이 감 (넘김 · 미달 금) — 쩍 갈라짐", SoundBus.World, 0.4f, (b, k) =>
            {
                b.Noise(dur: 0.06f, type: FilterType.Highpass, f: 2500, gain: 0.9f, attack: 0.001f);                  // 쩍
                b.Noise(dur: 0.08f, type: FilterType.Bandpass, f: 1600, q: 1.2f, gain: 0.7f, attack: 0.001f);
                b.Tone(dur: 0.09f, type: Wave.Triangle, f: 420, f2: 160, gain: 0.35f, attack: 0.001f);                // 몸통
                b.Noise(t0: b.Rand(0.05f, 0.08f), dur: 0.05f, type: FilterType.Highpass, f: 4200, gain: 0.6f);       // 갈라짐
                b.Noise(t0: b.Rand(0.11f, 0.15f), dur: 0.05f, type: FilterType.Highpass, f: 3400, gain: 0.5f);
                b.Noise(t0: b.Rand(0.18f, 0.23f), dur: 0.06f, type: FilterType.Bandpass, f: 2600, q: 1.5f, gain: 0.45f);
                b.Noise(t0: b.Rand(0.26f, 0.32f), dur: 0.05f, type: FilterType.Highpass, f: 3000, gain: 0.3f);
            }, gap: 0.2f, variants: 2),

            One("drop.shatter", "시료가 깨짐", SoundBus.World, 0.55f, (b, k) =>
            {
                b.Noise(dur: 0.5f, type: FilterType.Lowpass, f: 9000, f2: 300, q: 0.7f, gain: 1.0f);
                b.Tone(dur: 0.4f, type: Wave.Triangle, f: 160, f2: 40, gain: 0.9f);
                for (var i = 0; i < 6; i++) b.Noise(t0: 0.03f + i * b.Rand(0.02f, 0.05f), dur: 0.04f, type: FilterType.Highpass, f: 3200, gain: 0.35f);
            }, gap: 0.2f),

            // ---------- 내열 ----------
            // 11/10 사용자 3층 3차 "진짜 화염방사기 같은 소리 — 지금은 쨍한 느낌" (브레인 승인 · 미리 듣기 C): 고역 "화륵" → 라이터 딸깍 + 낮게 부풀어 오르는 "훅"
            One("heat.ignite", "조준이 흰 구역 상자에 맞아 불이 붙음 — 딸깍 + 훅", SoundBus.World, 0.5f, (b, k) =>
            {
                b.Noise(dur: 0.015f, type: FilterType.Bandpass, f: 3000, q: 2, gain: 0.12f);                                     // 라이터 딸깍
                b.Noise(t0: 0.02f, dur: 0.45f, type: FilterType.Lowpass, f: 250, f2: 900, q: 0.7f, gain: 0.45f, attack: 0.09f);   // 훅 (불길이 부풀어 오름)
                b.Tone(t0: 0.02f, dur: 0.25f, type: Wave.Triangle, f: 75, f2: 50, gain: 0.25f, attack: 0.04f);                   // 낮은 울림
            }, vol: 0.8f, gap: 0.3f),

            Loop("heat.torch", "불이 붙은 뒤 탈 동안 (계속, 구역 안이면 조금 크게) — 낮게 일렁이는 불길", SoundBus.World, Torch),

            One("heat.out", "가스가 떨어져 불꽃이 꺼짐", SoundBus.World, 0.42f, (b, k) =>
            {
                b.Noise(dur: 0.25f, type: FilterType.Bandpass, f: 2500, f2: 600, q: 1, gain: 0.4f);
                b.Tone(t0: 0.05f, dur: 0.35f, type: Wave.Triangle, f: 180, f2: 150, gain: 0.15f);
            }, gap: 0.3f),

            One("heat.burn", "기준 미달 — 타거나 녹음", SoundBus.World, 0.85f, (b, k) =>
            {
                b.Noise(dur: 0.8f, type: FilterType.Lowpass, f: 800, f2: 400, gain: 0.12f, attack: 0.05f);
                for (var i = 0; i < 10; i++)
                    b.Noise(t0: b.Rand(0, 0.75f), dur: b.Rand(0.015f, 0.04f), type: FilterType.Bandpass, f: b.Rand(1500, 4000), q: 3, gain: b.Rand(0.15f, 0.35f));
            }, gap: 0.3f),

            // ---------- 판정 ----------
            One("judge.pass", "합격 (기준 도달)", SoundBus.World, 0.42f, (b, k) =>
            {
                b.Tone(dur: 0.12f, f: 880, gain: 0.12f);
                b.Tone(t0: 0.1f, dur: 0.3f, f: 1318.5f, gain: 0.12f);
            }, gap: 0.3f),

            One("judge.stamp", "판정 도장이 찍힘 (시험 도장 · 판정서 · 요청서 결과)", SoundBus.Ui, 0.16f, (b, k) =>
            {
                b.Tone(dur: 0.14f, type: Wave.Triangle, f: 120, f2: 55, gain: 0.6f);
                b.Noise(dur: 0.07f, type: FilterType.Lowpass, f: 900, gain: 0.4f);
            }, gap: 0.15f),

            One("judge.fail", "시험 실패 (한 시험 3번 모두 실패)", SoundBus.World, 0.58f, Bad, gap: 0.3f),

            One("worker.startle", "직원 움찔 (파괴 · 낙하 충돌 · 가스 끊김 · 탐)", SoundBus.World, 0.08f, (b, k) =>
                b.Tone(dur: 0.06f, type: Wave.Square, f: 900, f2: 1300, gain: 0.05f, duty: 0.25f), vol: 0.6f, jitter: 0.04f, gap: 0.25f),

            // ---------- 결과 · 하루 ----------
            One("result.good", "요청서 결과 · 하루 정산의 좋은 소식", SoundBus.Ui, 0.52f, Good, gap: 0.3f),
            One("result.bad", "요청서 결과 · 하루 정산의 나쁜 소식 (사고 · 경고)", SoundBus.Ui, 0.58f, Bad, gap: 0.3f),
            One("promo", "승진 알림", SoundBus.Ui, 0.52f, (b, k) =>
            {
                b.Tone(dur: 0.12f, f: 1320, gain: 0.1f);
                b.Tone(t0: 0.1f, dur: 0.12f, f: 1760, gain: 0.1f);
                b.Tone(t0: 0.2f, dur: 0.3f, f: 2637, gain: 0.1f);
            }, gap: 0.3f),

            // 11/17 사용자 "사건 사고 발생했을 때 효과음을 더 길고 강하게" (T-061 — 브레인이 아침 브리핑의 사고 소식으로 읽었다): 부드러운 사인 두 음(392 → 330 Hz 0.75초, 0.18) →
            // 낮게 내려가는 경보 두 번 1.4초 ⚠ — 25% 사각파 + 한 옥타브 아래 삼각파가 440→370 · 370→277 Hz 로 내려가고, 울릴 때마다 낮은 쿵. 장을 넘기면 앞 소리를 끊는다(cut)
            // → 11/17 사용자 3층 "사건 사고 비프음을 3번으로 나눠서" (사용자 확정값, T-057): 경보 세 번 1.5초 ⚠ — 440→392 · 392→330 · 330→262 Hz, 울릴 때마다 낮은 쿵
            One("news", "아침 브리핑의 사고 소식 — 낮게 내려가는 경보 세 번", SoundBus.Ui, 1.5f, (b, k) =>
            {
                var fs = new[] { 440f, 392f, 330f, 262f };
                for (var i = 0; i < 3; i++)
                {
                    var t0 = i * 0.42f;
                    var last = i == 2;
                    b.Tone(t0: t0, dur: last ? 0.62f : 0.36f, type: Wave.Square, f: fs[i], f2: fs[i + 1], gain: 0.16f, duty: 0.25f, attack: 0.01f);
                    b.Tone(t0: t0, dur: last ? 0.66f : 0.38f, type: Wave.Triangle, f: fs[i] / 2, f2: fs[i + 1] / 2, gain: 0.48f, attack: 0.01f);
                    b.Tone(t0: t0, dur: 0.26f, type: Wave.Sine, f: 90 - i * 8, f2: 50, gain: 0.55f, attack: 0.004f);
                }
            }, gap: 0.3f, cut: true),

            // ---------- 방 · 버튼 ----------
            // 11/10 사용자 3층 1차 "벨소리 같은데 종이 출력되는 느낌으로" → 2차 "종이 질감" → 3차 "전화 진동 같은 전자음" → 11/12 4차 "여전히 맘에 안 든다,
            // 종이 출력하는 소리로" — 초안 다섯 중 B(잉크젯)를 골라 "맨 마지막 종이 빠지는 소리만 제거하고 적용" (사용자가 이 PR 에 넣으라고 직접 정했다).
            // → 11/17 사용자가 녹음한 복사기 스캔 소리 쪽으로 다시(T-056 — Docs/Reviews/2026-11-17_S2_Design_FaxCopierSound.md): 후보 넷 중 B2 를 골라
            // "2초 정도로 늘리면 딱 좋을거같네" → 2초판을 듣고 "1.7초로 변경해봐". 그 1.7초판 그대로.
            // 8비트 딸깍 한 번 뒤 모터 "위잉~"(25% 사각파 + 삼각파)이 1.6초에 걸쳐 오르며 줄어들고, 스침이 0.2초마다. 녹음의 3초 뒤 삐 · 끝 탁 소리는 넣지 않는다
            One("fax.ring", "팩스에 새 요청서가 옴 (한 번) — 복사기 스캔(8비트): 딸깍 뒤 모터 위잉~ 1.7초", SoundBus.World, 1.7f, (b, k) =>
            {
                // 딸깍
                b.Tone(dur: 0.016f, type: Wave.Square, f: 1400, f2: 900, gain: 0.2f, attack: 0.001f);
                b.Tone(dur: 0.05f, type: Wave.Triangle, f: 520, f2: 240, gain: 0.25f, attack: 0.001f);
                b.Noise(dur: 0.03f, type: FilterType.Bandpass, f: 3200, q: 1, gain: 0.8f, attack: 0.001f);
                // 모터 "위잉~" 1.6초: 높이가 천천히 오르며 줄어든다
                b.Tone(t0: 0.06f, dur: 1.6f, type: Wave.Square, f: 110, f2: 186, gain: 0.06f, duty: 0.25f, attack: 0.15f, end: 0.012f);
                b.Tone(t0: 0.06f, dur: 1.6f, type: Wave.Triangle, f: 220, f2: 372, gain: 0.14f, attack: 0.15f, end: 0.03f);
                // 스침 일곱 번 (0.2초 간격, 높이 2600 ~ 3500 Hz 를 돌고 뒤로 갈수록 작게)
                for (var i = 0; i < 7; i++)
                    b.Noise(t0: 0.2f + i * 0.2f, dur: 0.06f, type: FilterType.Bandpass, f: 2600 + (i % 4) * 300, q: 1.5f, gain: 0.5f - i * 0.04f, attack: 0.01f);
            }, vol: 0.16f, gap: 0.3f),
            // 11/10 사용자 3층 3차 "기존에 칙 하는 소리는 다 빼고 상호작용은 다 딸깍으로" (브레인 승인): 크기 0 — 펼침 창 · 서류가 저절로 뜰 때는 소리 없음, 사람이 하는 것은 ui.click
            One("ui.paper", "펼침 창이 열림 · 서류가 내려옴 · 클립보드 열림 (크기 0 — 칙 소리를 뺐다)", SoundBus.Ui, 0.14f, (b, k) =>
                b.Noise(dur: 0.12f, type: FilterType.Highpass, f: 2500, gain: 0.12f), vol: 0, jitter: 0.04f, gap: 0.06f, variants: 2, yieldTo: "ui.click"),

            // 11/10 사용자 3층 "통쾌한 느낌의 딸깍만 — 칙 하는 소리가 껴서 누르는 맛이 안 산다" — 잡음 없이 짧은 음 셋: 높은 틱(딸) + 둥근 몸통 + 놓는 틱(깍)
            One("ui.click", "버튼 누름 (제어반 · 펼침 창 · 하루 화면 · 연수 대화 넘기기) · 방 물건 쓰기 (마우스 · 터치 · E) · E 로 창 닫기 · 결과 확인 · 요청서 · 업체 장 넘기기 — 딸깍", SoundBus.Ui, 0.08f, (b, k) =>
            {
                b.Tone(dur: 0.016f, type: Wave.Square, f: 1900, f2: 1250, gain: 0.13f, attack: 0.001f);      // 딸
                b.Tone(dur: 0.035f, type: Wave.Triangle, f: 560, f2: 300, gain: 0.2f, attack: 0.001f);       // 몸통 (톡)
                b.Tone(t0: 0.042f, dur: 0.014f, type: Wave.Square, f: 1500, f2: 1050, gain: 0.07f, attack: 0.001f);     // 깍
            }, vol: 0.4f, gap: 0.04f),

            One("ui.buy", "상점에서 삼", SoundBus.Ui, 0.34f, (b, k) =>
            {
                b.Tone(dur: 0.07f, type: Wave.Square, f: 1568, gain: 0.08f, duty: 0.25f);
                b.Tone(t0: 0.07f, dur: 0.25f, type: Wave.Square, f: 2093, gain: 0.08f, duty: 0.25f);
            }, gap: 0.2f),

            // 11/10 사용자 3층 3차 "문 열고 닫는 소리 추가" (브레인 승인 · 미리 듣기 A "철문"): 문을 지나 방을 옮길 때 한 번 나던 room.door(덜컥)를 열기 · 닫기 둘로
            One("room.door.open", "문을 지나 방을 옮김 — 나갈 때 문이 열림 (걸쇠 딸깍 + 경첩 끼익)", SoundBus.World, 0.45f, (b, k) =>
            {
                b.Noise(dur: 0.02f, type: FilterType.Bandpass, f: 2800, q: 3, gain: 0.3f);                                        // 걸쇠
                b.Tone(dur: 0.012f, type: Wave.Square, f: 1800, f2: 1200, gain: 0.06f, attack: 0.001f);
                b.Noise(t0: 0.05f, dur: 0.35f, type: FilterType.Bandpass, f: 900, f2: 1250, q: 12, gain: 0.12f, attack: 0.05f);   // 경첩 끼익
            }, gap: 0.3f),

            One("room.door.close", "문을 지나 방을 옮김 — 들어와 밝아질 때 문이 닫힘 (묵직한 쾅 + 걸쇠)", SoundBus.World, 0.3f, (b, k) =>
            {
                b.Tone(dur: 0.22f, type: Wave.Triangle, f: 85, f2: 45, gain: 0.6f, attack: 0.002f);                               // 쾅
                b.Noise(dur: 0.12f, type: FilterType.Lowpass, f: 600, gain: 0.4f);
                b.Noise(t0: 0.06f, dur: 0.02f, type: FilterType.Bandpass, f: 2500, q: 3, gain: 0.2f);                            // 걸쇠
            }, gap: 0.3f),

            One("room.step", "걸을 때 발이 닿을 때마다", SoundBus.World, 0.04f, (b, k) =>
                b.Noise(dur: 0.03f, type: FilterType.Lowpass, f: b.Rand(350, 600), gain: 0.2f), vol: 0.5f, jitter: 0.05f, gap: 0.08f, variants: 4),
        };

        // 배경음 세 곡 (지시서 1-2 의 5, 11/10 사용자 3층 1 · 2차) — 표에는 크기 · 줄이기 · 넘어가는 시간만, 곡은 Bgm (Title "bgm.title" · Training "bgm.training" · Office "bgm")

        // 압착 삐걱 크기: 시제품 0.07 + 0.25r 을 그려 둔 r = 0.7 의 크기에 대한 비로
        public static float CreakVolume(float r) => (0.07f + 0.25f * r) / (0.07f + 0.25f * 0.7f);

        // ---------- 시제품 good · bad ----------

        static void Good(SynthBuffer b, int k)
        {
            b.Tone(dur: 0.12f, f: 660, gain: 0.1f);
            b.Tone(t0: 0.1f, dur: 0.12f, f: 880, gain: 0.1f);
            b.Tone(t0: 0.2f, dur: 0.3f, f: 1318.5f, gain: 0.1f);
        }

        static void Bad(SynthBuffer b, int k)
        {
            b.Tone(dur: 0.3f, f: 220, f2: 140, gain: 0.1f);
            b.Tone(t0: 0.16f, dur: 0.4f, f: 165, f2: 100, gain: 0.1f);
        }

        // ---------- 계속 나는 소리 ----------

        // 시제품 setHum: 사각파 46 Hz + 92 Hz(×0.25) → 저역 240 Hz (Q 4). 정수 Hz 라 1초에 딱 맞게 돈다 — 3초를 그려 가운데 1초를 고리로.
        // 하중에 따른 높이 · 크기는 AudioSource.pitch · volume 으로 (시제품의 필터 변화는 높이로 흉내 낸다)
        static float[] Hum()
        {
            var b = new SynthBuffer(3, Rate, 46);
            b.FilteredTone(0, 3, Wave.Square, 46, 1, FilterType.Lowpass, 240, 4);
            b.FilteredTone(0, 3, Wave.Square, 92, 0.25f, FilterType.Lowpass, 240, 4);
            var o = b.Slice(1, 1);
            Normalize(o, HumPeak);
            return o;
        }

        // 토치 분사: 대역 잡음 1.5 kHz + 낮은 웅웅 — 2.2초를 그려 끝 0.2초를 처음에 겹쳐 2초 고리로
        // 11/10 사용자 3층 3차 "불소리가 너무 커. 진짜 화염방사기 같은 소리 — 지금은 쨍한 느낌" (브레인 승인 · 미리 듣기 C "부드러운 불길"):
        // 쨍한 1.5 kHz 대역을 빼고 낮은 저역 잡음(350 Hz) + 낮은 울림(120 Hz)을 2.2초 그려 끝 0.2초를 처음에 겹쳐 2초 고리로,
        // 2초 주기로 일렁이고(2 · 4.5 Hz — 0.5 Hz 의 정수배라 이음새에서 이어진다), 탁탁(짧은 대역 잡음 15번, 고리 버퍼)을 얹는다.
        // 게임 출력 최고값이 TorchPeak(0.13, 구역 안)이 되게 맞춘다
        static float[] Torch()
        {
            var b = new SynthBuffer(2.2f, Rate, 51);
            b.Noise(dur: 2.2f, type: FilterType.Lowpass, f: 350, q: 0.7f, gain: 0.4f, attack: 0, hold: true);
            b.Noise(dur: 2.2f, type: FilterType.Bandpass, f: 120, q: 1.2f, gain: 0.2f, attack: 0, hold: true);
            var o = b.CrossfadeLoop(0.2f);
            for (var i = 0; i < o.Length; i++)
            {
                var t = i / (float)Rate;
                o[i] *= Mathf.Max(0.15f, 1 + 0.3f * Mathf.Sin(2 * Mathf.PI * 2f * t) + 0.15f * Mathf.Sin(2 * Mathf.PI * 4.5f * t + 3.4f));
            }
            var c = new SynthBuffer(2f, Rate, 52, loop: true);
            for (var i = 0; i < 15; i++)
                c.Noise(t0: c.Rand(0, 2), dur: c.Rand(0.004f, 0.018f), type: FilterType.Bandpass, f: c.Rand(900, 2600), q: 1.5f, gain: c.Rand(0.04f, 0.12f), attack: 0.001f);
            for (var i = 0; i < o.Length; i++) o[i] += c.Data[i];
            var p = 0f;
            foreach (var v in o) p = Mathf.Max(p, Mathf.Abs(v));
            for (var i = 0; i < o.Length; i++) o[i] *= TorchPeak / Bus / p;
            return o;
        }

        // 고른 소리를 시제품 크기 level 로 맞추고 압축기 정상 상태 이득을 곱한다
        static void Normalize(float[] x, float level)
        {
            var p = 0f;
            foreach (var v in x) p = Mathf.Max(p, Mathf.Abs(v));
            if (p <= 0) return;
            var k = level / p * SynthBuffer.CompressGain(level);
            for (var i = 0; i < x.Length; i++) x[i] *= k;
        }

        // ---------- 표 줄 만들기 ----------

        static SoundDef One(string id, string moment, SoundBus bus, float length, Action<SynthBuffer, int> recipe,
            float vol = 1, float jitter = 0, float gap = 0.03f, int kinds = 1, int variants = 1, string yieldTo = null, bool cut = false) =>
            new SoundDef { Id = id, Moment = moment, Bus = bus, Length = length, Recipe = recipe, Volume = vol, Jitter = jitter, Gap = gap, Kinds = kinds, Variants = variants, YieldTo = yieldTo, Cut = cut };

        static SoundDef Loop(string id, string moment, SoundBus bus, Func<float[]> make, float vol = 1) =>
            new SoundDef { Id = id, Moment = moment, Bus = bus, Make = make, Volume = vol };
    }
}
