using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace Jodal.PressLab
{
    // 소리 재생 (T-029). 게임이 시작할 때(첫 씬보다 먼저) 스스로 생겨 소리 표(SoundTable)의 모든 소리와 배경음(Bgm)을 합성해
    // AudioClip.Create(stream: false) 클립으로 만든다 — 소리 파일 · 씬 오브젝트가 없다 (씬을 다시 만들 일이 없다).
    // 게임 코드는 이름으로만 부른다: 한 번 소리 Sfx.Play("press.contact"), 계속 나는 소리는 나는 동안 매 프레임 Sfx.Loop("press.hum", 크기, 높이)
    // (부르지 않은 프레임이 오면 0.1초에 걸쳐 줄어 멈춘다 — 방을 나가거나 시험이 끝나도 따로 끌 일이 없다), 시험 중이면 매 프레임 Sfx.DuckBgm().
    // 웹 빌드에서도 돌게 AudioSource 의 clip · volume · pitch 만 쓴다 (OnAudioFilterRead · 스트리밍 클립 · AudioMixer · 필터 컴포넌트 · 3D 없음).
    // 일시정지(PauseState): World 소리(방 · 시험, 계속 나는 소리 포함)는 멈췄다가 풀면 이어지고, Ui 소리와 배경음은 그대로 난다.
    // 소리 끄기는 RoomGame.ToggleSound 의 AudioListener.volume 이 배경음까지 모두 끈다
    public sealed class Sfx : MonoBehaviour
    {
        const int WorldVoices = 12, UiVoices = 6;

        sealed class Entry
        {
            public SoundDef Def;
            public AudioClip[] Clips;   // 갈래 × 변형
            public int Turn;
            public float Last = -99;
            public int Frame = -1;      // 마지막으로 난 프레임 (YieldTo)
            public AudioSource Voice;   // 마지막으로 낸 목소리 (Cut — 다시 나면 앞 소리를 끊는다)
            // 계속 나는 소리
            public AudioSource Source;
            public float Vol, Pitch = 1, TargetVol, TargetPitch = 1;
            public int Stamp = -1;
            public bool Active;
        }

        static Sfx inst;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        static readonly HashSet<string> warned = new HashSet<string>();

        readonly Dictionary<string, Entry> map = new Dictionary<string, Entry>();
        readonly List<Entry> loops = new List<Entry>();
        AudioSource[] world, ui;
        int worldNext, uiNext;
        readonly AudioSource[] songs = new AudioSource[Bgm.Songs.Length];     // Bgm.Track 순서의 배경음
        readonly float[] songFade = new float[Bgm.Songs.Length];
        int song = (int)Bgm.Track.Title;     // 지금 곡 — 게임은 타이틀에서 시작한다
        float duck = 1;
        int duckStamp = -1;
        bool ducked, paused, auditioning;

        public static bool Ready => inst != null;
        public static bool Logging { get; set; }                    // 불릴 때마다 콘솔에 이름 (2층 확인용)
        public static event System.Action<string> Played;           // 소리가 났다 (이름 — 2층 확인 · 자동 플레이 횟수 표가 듣는다)
        public static IReadOnlyDictionary<string, int> Counts => counts;
        public static float BuildMs { get; private set; }           // 합성에 걸린 시간
        public static long ClipBytes { get; private set; }          // 클립 메모리 합계
        public static int ClipCount { get; private set; }
        public static AudioSource Music => inst != null ? inst.songs[inst.song] : null;     // 지금 곡

        // ---------- 소리 크기 (일시정지 P05 의 배경음 · 효과음 막대 — 브레인 덧붙임 5, T-064 · 11/17 사용자 3층 "버튼 형식 말고 바 형식으로") ----------
        // 0 = 끔 · 1 = 원래 크기(줄이기만 — 효과음은 판 최고값 여유가 없어 키우지 않는다). 막대 값을 제곱해 곱한다(귀에 고르게 줄도록 ⚠).
        // 껐다 켜도 기억한다 (PlayerPrefs — 웹은 브라우저 저장소. 막대를 놓을 때 저장 — SaveVolumes)
        const string MusicKey = "jodal.music-volume", EffectKey = "jodal.effect-volume";
        public static float MusicVolume { get; private set; } = 1;
        public static float EffectVolume { get; private set; } = 1;
        static float MusicLevel => MusicVolume * MusicVolume;
        static float EffectLevel => EffectVolume * EffectVolume;

        public static void LoadVolumes()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1));
            EffectVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectKey, 1));
        }

        // 막대를 움직이는 동안 바로 반영한다 (배경음은 다음 프레임 곡 크기 — Update, 효과음은 다음에 나는 소리부터)
        public static void SetVolumes(float music, float effect)
        {
            MusicVolume = Mathf.Clamp01(music);
            EffectVolume = Mathf.Clamp01(effect);
        }

        public static void SaveVolumes()
        {
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            PlayerPrefs.SetFloat(EffectKey, EffectVolume);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            counts.Clear();
            warned.Clear();
            Logging = false;
            Played = null;
            if (inst != null) return;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<Sfx>();
        }

        void Awake()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long bytes = 0;
            var n = 0;
            foreach (var d in SoundTable.All)
            {
                var e = new Entry { Def = d };
                if (d.Loop)
                {
                    var clip = Clip(d.Id, d.Make(), SoundTable.Rate);
                    e.Clips = new[] { clip };
                    e.Source = Voice($"Loop {d.Id}", true);
                    e.Source.clip = clip;
                    loops.Add(e);
                }
                else
                {
                    e.Clips = new AudioClip[d.Kinds * d.Variants];
                    for (var k = 0; k < d.Kinds; k++)
                    for (var v = 0; v < d.Variants; v++)
                    {
                        var b = new SynthBuffer(d.Length, SoundTable.Rate, Seed(d.Id, k, v));
                        d.Recipe(b, k);
                        SynthBuffer.Compress(b.Data, b.Rate);
                        SynthBuffer.Limit(b.Data, SoundTable.LimitKnee, SoundTable.LimitCeiling);
                        e.Clips[k * d.Variants + v] = Clip($"{d.Id}.{k}.{v}", b.Data, b.Rate);
                    }
                }
                foreach (var c in e.Clips) { bytes += Profiler.GetRuntimeMemorySizeLong(c); n++; }
                map[d.Id] = e;
            }
            var music = new AudioClip[Bgm.Songs.Length];
            for (var i = 0; i < music.Length; i++) music[i] = Clip(Bgm.Songs[i].Name, Bgm.Make(Bgm.Songs[i]), Bgm.Rate);
            foreach (var m in music) { bytes += Profiler.GetRuntimeMemorySizeLong(m); n++; }

            world = new AudioSource[WorldVoices];
            for (var i = 0; i < world.Length; i++) world[i] = Voice("World", false);
            ui = new AudioSource[UiVoices];
            for (var i = 0; i < ui.Length; i++) ui[i] = Voice("Ui", false);
            for (var i = 0; i < songs.Length; i++)
            {
                songs[i] = Voice("Bgm " + music[i].name, true);
                songs[i].clip = music[i];
                songs[i].priority = 0;
                songs[i].volume = 0;
            }
            songFade[song] = 1;
            LoadVolumes();
            songs[song].volume = SoundTable.BgmVolume * MusicLevel;
            songs[song].Play();     // 타이틀 곡부터

            BuildMs = (float)sw.Elapsed.TotalMilliseconds;
            ClipBytes = bytes;
            ClipCount = n;
            Debug.Log($"[소리] 합성 {n}개 클립 · {BuildMs:F0} ms · {bytes / 1048576f:F2} MB (효과음 {SoundTable.Rate} Hz · 배경음 {Bgm.Rate} Hz 업무 {Bgm.Office.Seconds:F0}초 · 연수 {Bgm.Training.Seconds:F0}초 · 타이틀 {Bgm.Title.Seconds:F0}초)");
        }

        static int Seed(string id, int kind, int variant)
        {
            var h = 17;
            foreach (var ch in id) h = h * 31 + ch;
            return h * 7 + kind * 101 + variant * 13;
        }

        static AudioClip Clip(string name, float[] data, int rate)
        {
            var c = AudioClip.Create(name, data.Length, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        AudioSource Voice(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0;
            s.dopplerLevel = 0;
            return s;
        }

        // ---------- 부르기 ----------

        // kind: 갈래 (압착 삐걱 · 파괴는 0 광물 · 1 나무). volume · pitch 는 표의 값에 곱한다
        public static void Play(string id, int kind = 0, float volume = 1, float pitch = 1)
        {
            if (inst == null) return;
            if (!inst.map.TryGetValue(id, out var e)) { Unknown(id); return; }
            if (!inst.auditioning) Count(id);
            inst.Fire(e, kind, volume, pitch, false);
        }

        // 계속 나는 소리: 나는 동안 매 프레임 부른다
        public static void Loop(string id, float volume = 1, float pitch = 1)
        {
            if (inst == null) return;
            if (!inst.map.TryGetValue(id, out var e) || e.Source == null) { Unknown(id); return; }
            if (!e.Active && volume > 0)
            {
                e.Active = true;
                if (!inst.auditioning) { Count(id); Played?.Invoke(id); }
                if (Logging) Debug.Log($"[소리] {id} (계속)");
            }
            e.Stamp = Time.frameCount;
            e.TargetVol = e.Def.Volume * volume * SoundTable.Bus * EffectLevel;
            e.TargetPitch = pitch;
        }

        // 배경음 곡 바꾸기 (RoomGame — 방 · 화면을 바꿀 때). 새 곡은 처음부터, SoundTable.BgmSwap 초에 걸쳐 넘어간다.
        public static void SetBgm(Bgm.Track track)
        {
            if (inst == null) return;
            var next = (int)track;
            if (next == inst.song) return;
            inst.song = next;
            var s = inst.songs[next];
            s.time = 0;
            if (!s.isPlaying) s.Play();
        }

        // 시험 중: 배경음을 작게 (매 프레임)
        public static void DuckBgm()
        {
            if (inst != null) inst.duckStamp = Time.frameCount;
        }

        public static void ResetCounts() => counts.Clear();

        static void Count(string id)
        {
            counts.TryGetValue(id, out var c);
            counts[id] = c + 1;
        }

        static void Unknown(string id)
        {
            if (warned.Add(id)) Debug.LogWarning($"[소리] 소리 표에 없는 이름: {id}");
        }

        void Fire(Entry e, int kind, float volume, float pitch, bool force)
        {
            var d = e.Def;
            var vol = d.Volume * volume * SoundTable.Bus * EffectLevel;     // 효과음 단계 0 이면 아래에서 내지 않는다
            if (vol <= 0) return;
            if (!force && d.Bus == SoundBus.World && PauseState.On) return;     // 일시정지 중에는 방 · 시험 소리를 새로 내지 않는다
            var now = Time.unscaledTime;
            if (!force && now - e.Last < d.Gap) return;
            if (!force && d.YieldTo != null && map.TryGetValue(d.YieldTo, out var over) && over.Frame == Time.frameCount) return;     // 버튼 딸깍이 난 프레임의 종이 소리
            e.Last = now;
            e.Frame = Time.frameCount;
            kind = Mathf.Clamp(kind, 0, d.Kinds - 1);
            var clip = e.Clips[kind * d.Variants + e.Turn % d.Variants];
            e.Turn++;
            AudioSource s;
            if (d.Bus == SoundBus.Ui) { s = ui[uiNext]; uiNext = (uiNext + 1) % ui.Length; }
            else { s = world[worldNext]; worldNext = (worldNext + 1) % world.Length; }
            if (d.Cut && e.Voice != null && e.Voice != s && e.Voice.isPlaying && System.Array.IndexOf(e.Clips, e.Voice.clip) >= 0) e.Voice.Stop();     // 앞 소리를 끊는다 (긴 소리가 겹치지 않게)
            e.Voice = s;
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Min(1, vol);
            s.pitch = Mathf.Max(0.05f, pitch * (1 + (d.Jitter > 0 ? Random.Range(-d.Jitter, d.Jitter) : 0)));
            s.Play();
            if (Logging) Debug.Log($"[소리] {d.Id}{(d.Kinds > 1 ? $" ({kind})" : "")}");
            if (!auditioning) Played?.Invoke(d.Id);
        }

        // ---------- 매 프레임: 일시정지 · 계속 나는 소리 · 배경음 ----------

        void Update()
        {
            var p = PauseState.On;
            if (p == paused) return;
            paused = p;
            foreach (var s in world) { if (p) s.Pause(); else s.UnPause(); }
            foreach (var e in loops)
                if (e.Def.Bus == SoundBus.World) { if (p) e.Source.Pause(); else e.Source.UnPause(); }
        }

        void LateUpdate()
        {
            var dt = Time.unscaledDeltaTime;
            var kv = 1 - Mathf.Exp(-dt / SoundTable.LoopFade);
            var kp = 1 - Mathf.Exp(-dt / 0.1f);
            foreach (var e in loops)
            {
                if (paused && e.Def.Bus == SoundBus.World) continue;
                var on = e.Stamp == Time.frameCount;
                var target = on ? e.TargetVol : 0;
                e.Vol += (target - e.Vol) * kv;
                e.Pitch += (e.TargetPitch - e.Pitch) * kp;
                if (!on && e.Vol < 0.002f)
                {
                    e.Vol = 0;
                    e.Active = false;
                    if (e.Source.isPlaying) e.Source.Stop();
                    continue;
                }
                if (!e.Source.isPlaying) { e.Pitch = e.TargetPitch; e.Source.Play(); }
                e.Source.volume = Mathf.Min(1, e.Vol);
                e.Source.pitch = Mathf.Max(0.05f, e.Pitch);
            }

            // 시험 중이면 작게. 일시정지 동안은 시험이 돌지 않아 부르지 않으므로 그 전 상태를 둔다
            if (!paused) ducked = duckStamp == Time.frameCount;
            var goal = auditioning ? 0 : ducked ? SoundTable.BgmDuck : 1;
            duck += (goal - duck) * (1 - Mathf.Exp(-dt / SoundTable.BgmDuckTime));
            // 곡 바꾸기: 지금 곡은 올리고 다른 곡은 내린다 (다 내린 곡은 멈춘다)
            var step = dt / SoundTable.BgmSwap;
            for (var i = 0; i < songs.Length; i++)
            {
                songFade[i] = Mathf.MoveTowards(songFade[i], i == song ? 1 : 0, step);
                songs[i].volume = SoundTable.BgmVolume * duck * songFade[i] * MusicLevel;
                if (i != song && songFade[i] <= 0 && songs[i].isPlaying) songs[i].Stop();
            }
        }

        // ---------- 들어 보기 (에디터 메뉴 Tools > 조달 검수 > 소리: 모두 들어 보기) ----------

        // 소리 표의 모든 소리를 이름을 콘솔에 찍으며 1초 간격으로 차례로 낸다. 그동안 배경음은 끄고, 끝에 다시 켠다 (횟수는 세지 않는다)
        public static void Audition()
        {
            if (inst == null || inst.auditioning) return;
            inst.StartCoroutine(inst.AuditionRoutine());
        }

        IEnumerator AuditionRoutine()
        {
            auditioning = true;
            var i = 0;
            foreach (var d in SoundTable.All)
            {
                var e = map[d.Id];
                for (var k = 0; k < d.Kinds; k++)
                {
                    i++;
                    Debug.Log($"[소리 들어 보기 {i}] {d.Id}{(d.Kinds > 1 ? (k == 0 ? " (광물)" : " (나무)") : "")} — {d.Moment}");
                    if (d.Loop)
                    {
                        for (var t = 0f; t < 1; t += Time.unscaledDeltaTime)
                        {
                            Loop(d.Id, 1, d.Id == "press.hum" ? 1 + SoundTable.HumRise * t : 1);
                            yield return null;
                        }
                        yield return new WaitForSecondsRealtime(0.2f);
                    }
                    else
                    {
                        Fire(e, k, 1, 1, true);
                        yield return new WaitForSecondsRealtime(1);
                    }
                }
            }
            // 타이틀·연수·업무·엔딩 배경음을 5초씩 들려준 뒤 들어 보기 전 곡으로 돌아간다.
            var was = (Bgm.Track)song;
            auditioning = false;
            var tracks = new[]
            {
                (Bgm.Track.Title, "타이틀 배경음"),
                (Bgm.Track.Training, "0일차 연수 배경음"),
                (Bgm.Track.Office, "1~5일차 업무 배경음"),
                (Bgm.Track.Committee, "권고사직 배경음"),
                (Bgm.Track.Ending, "직급 결과 배경음"),
            };
            foreach (var (track, where) in tracks)
            {
                i++;
                Debug.Log($"[소리 들어 보기 {i}] {Bgm.Songs[(int)track].Name} — {where} 5초");
                SetBgm(track);
                yield return new WaitForSecondsRealtime(5);
            }
            SetBgm(was);
        }

        // 2층 확인용 요약 (횟수 표)
        public static string CountTable()
        {
            var sb = new StringBuilder();
            foreach (var d in SoundTable.All)
            {
                counts.TryGetValue(d.Id, out var c);
                sb.Append($"| `{d.Id}` | {c} |\n");
            }
            return sb.ToString();
        }
    }
}
