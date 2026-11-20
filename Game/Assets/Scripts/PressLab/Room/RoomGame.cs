using System.Collections;
using System.Collections.Generic;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // 판정 한 건의 결과. P03 판정과 P04 요청서 결과에 보여 준다
    public sealed class RequestResult
    {
        public Verdict Verdict;
        public string Item, Vendor, DocNo;
        public int Number, Of;          // 오늘 몇 번째 요청서 / 오늘 몇 건
        public int ScoreDelta;          // 실제로 바뀐 평가 점수 (0 아래로 내려가지 않는다)
        public long FeeDelta;           // 실제로 바뀐 수수료 (0 아래로 내려가지 않는다)
        public int Warnings;            // 판정 뒤 경고 수
        public bool Promoted;           // 이 판정으로 직급이 올랐다 (승진 알림, Screens 2.5)
    }

    // 걷는 방 한 판의 흐름 (T-032, T-040, T-016·T-017): 하루가 아침 브리핑(S02)으로 시작해 사무실(R01)에서 요청서를 받고 그 요청서의 실험실(R02 압착실 · R03 낙하실 · R04 내열실)을 거쳐 사무실로 돌아오기를
    // 그날 요청서 수만큼 되풀이하고, 하루 정산(S03) → 상점(S04, 1~4일차) → 다음 날 아침으로 간다. 5일차 정산 뒤 엔딩(S06),
    // 경고 3회면 그때 바로 인사위원회(S05) — 판정 직후, 아침 사고 소식 뒤, 5일차 정산 뒤 (Screens 1.1 "하루 전체", S05 "들어옴").
    // 게임은 타이틀(S01)에서 시작한다: 시작 → 0일차 품질검사 연수(DayZero, 사무실 → 낙하실 → 사무실 한 바퀴) → 1일차 아침, 연수 건너뛰기 → 1일차 아침 (T-028·T-045).
    // 엔딩·인사위원회의 다시 하기와 일시정지(P05)의 처음부터는 타이틀로 간다. 일시정지 동안은 방·시험·직원·움직임이 멈춘다 (PauseState).
    // 한 씬 안에 방과 독립 화면을 모두 두고 지금 것만 켠다. 바꿀 때는 짧게 어두워졌다 밝아진다 (Screens 4장). 타이틀 뒤에는 사무실을 그대로 깐다.
    // 일차·점수(Career)와 요청서(Round)는 여기서 갖고, 방은 그 방의 물건과 걷기만, 독립 화면 그림은 Day2D, 글자는 RoomUI 가 맡는다.
    public sealed class RoomGame : MonoBehaviour
    {
        // 요청서 한 건의 단계
        public enum Step
        {
            Waiting,    // 다음 요청서를 기다린다 (팩스 조용함)
            Ringing,    // 새 요청서 묶음이 와서 팩스가 울린다. 플레이어가 팩스로 걸어가 받을 때까지 울린다 (고르지 않고 닫은 묶음도 팩스에 남아 울린다)
            Reading,    // 받은 묶음(P01)에서 한 장을 고르거나, 맡은 요청서를 처음 읽는다
            ToLab,      // 요청서를 읽었다: 그 실험실로 간다
            Judged,     // 판정(P03)이 났다: 사무실로 돌아간다
            Result,     // 사무실로 돌아와 요청서 결과(P04)를 본다
        }

        public enum Place { Office, Lab, Day }

        // 하루 앞뒤 독립 화면 (Screens 3장)과 타이틀
        public enum DayScreen { None, Title, Briefing, Settlement, Shop, Committee, Ending }

        // 인사위원회에 회부된 때 (공문의 "회부" 칸)
        public enum Referral { Verdict, Morning, Settlement }

        // 방을 바꾸는 시간 (초기값, 짧게)
        const float DoorPause = 0.12f;      // 문 앞에 닿아 문이 열린 뒤 어두워지기 시작할 때까지 (문으로 오갈 때만)
        const float FadeOut = 0.18f, FadeIn = 0.22f;

        [SerializeField] OfficeRoom office;
        [SerializeField] LabRoom[] labs = new LabRoom[3];  // Labs 순서: 압착실 · 낙하실 · 내열실
        [SerializeField] Day2D day;
        [SerializeField] RoomUI hud;
        [SerializeField] int seed;              // 0 이면 판마다 다르게

        System.Random rng;
        List<AccidentReport> news = new List<AccidentReport>();    // 오늘 아침의 사고 소식 (어제 시험 없이 통과시킨 불량)
        List<AccidentReport> late = new List<AccidentReport>();    // 5일차 정산에서 드러난 사고

        public Career Career { get; private set; }
        public Bundle Bundle { get; private set; }      // 팩스로 온 요청서 묶음 (GameDesign 3.11)
        public Round Round => Bundle?.Taken;            // 맡은 요청서 (고르는 동안 null)
        public int Page { get; private set; }           // 고르는 동안 펼친 장
        public bool Picking => Bundle != null && Bundle.Taken == null;
        public Step Now { get; private set; }
        public Place Where { get; private set; }
        public DayScreen Showing { get; private set; }
        public Referral ReferredAt { get; private set; }
        public int NewsPage { get; private set; }
        public IReadOnlyList<AccidentReport> News => news;
        public RequestResult Last { get; private set; }
        public bool Busy { get; private set; }  // 방·화면을 바꾸는 중 (입력을 받지 않는다)
        public int Lab => Round != null ? Labs.Of(Round.Spec) : Labs.Press;
        public OfficeRoom Office => office;
        public LabRoom LabRoomOf(int i) => labs[i];
        public LabRoom ActiveLab => labs[Lab];      // 지금 요청서의 실험실
        public RoomUI Hud => hud;
        public bool Training { get; private set; }  // 0일차 연수 중
        public DayZero Tutorial { get; private set; }
        public bool Paused => hud.Paused != RoomUI.PauseView.Closed;
        // 타이틀 · 일시정지의 소리 켜기/끄기 = 전체 끄기. 껐다 켜도 기억한다 (PlayerPrefs — 브레인 덧붙임 5, T-064. 전에는 저장하지 않았다).
        // 켜면 배경음 · 효과음은 기억한 단계로 돌아온다 (Sfx.MusicStep · EffectStep)
        const string SoundKey = "jodal.sound-on";
        public bool SoundOn { get; private set; } = true;

        bool resume;        // 일시정지를 닫았다: 이 프레임이 끝나면 다시 돈다 (닫은 Esc 를 방이 또 받지 않게)
        int pausedAt = -1;  // 일시정지를 연 프레임 (방이 Esc 로 연 프레임에 그 Esc 를 닫기로 또 받지 않게)

        void Awake()
        {
            PauseState.On = false;
            Tutorial = new DayZero(this);
            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            hud.RoomDown += p => { if (Where == Place.Office) office.PointerDown(p); else if (Where == Place.Lab) ActiveLab.PointerDown(p); };
            hud.RoomDrag += p => { if (Where == Place.Office) office.PointerDrag(p); else if (Where == Place.Lab) ActiveLab.PointerDrag(p); };
            hud.RoomUp += () => { if (Where == Place.Office) office.PointerUp(); else if (Where == Place.Lab) ActiveLab.PointerUp(); };
            hud.RequestClosed += CloseRequest;
            hud.PagePicked += SelectPage;
            hud.PageFlicked += TurnPage;
            hud.PageTaken += TakePage;
            hud.VerdictNext += VerdictNext;
            hud.ResultConfirmed += ConfirmResult;
            hud.DayNext += DayPrimary;
            hud.GearPicked += PickGear;
            hud.GearBuy += () => BuyGear();
            day.DepartureFinished += () =>
            {
                if (Showing == DayScreen.Committee && !Busy) hud.SetCommitteeReady(true);
            };
            hud.TitleStarted += StartGame;
            hud.TitleSkipped += SkipTraining;
            hud.SoundToggled += ToggleSound;
            hud.VolumeChanged += SetVolume;
            hud.VolumeReleased += Sfx.SaveVolumes;
            hud.PausePressed += TogglePause;
            hud.PauseResumed += ClosePause;
            hud.PauseRestarted += RestartFromPause;
            hud.QuitPressed += QuitGame;
            hud.DialogPressed += () => { if (Training && !Paused) Tutorial.Pressed(); };
            hud.DialogFinished += FinishTraining;
            hud.DialogSkipped += FinishTraining;
        }

        // 방은 모두 켠 채로 씬에 저장되어 있다 (Awake 에서 그림을 다 그려 두려고). 여기서 타이틀(뒤에 사무실)만 남긴다
        void Start()
        {
            day.Build();
            var gears = new[] { Gear.Tests, Gear.Ai, Gear.Drop, Gear.Heat };
            hud.SetGearIcons(System.Array.ConvertAll(gears, day.Icon), System.Array.ConvertAll(gears, day.IconPoor), System.Array.ConvertAll(gears, day.IconSoon));
            SoundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;      // 껐다 켜도 기억 (T-064)
            AudioListener.volume = SoundOn ? 1 : 0;
            hud.SetSound(SoundOn);
            hud.SetVolumes(Sfx.MusicVolume, Sfx.EffectVolume);
            foreach (var l in labs) l.gameObject.SetActive(false);
            day.gameObject.SetActive(false);
            office.gameObject.SetActive(true);
            Where = Place.Day;
            hud.SetRoomMode(false);
            Show(DayScreen.Title);
            Music();
        }

        // 타이틀과 두 엔딩은 각각 전용 곡을 쓴다. 업무는 0일차 연수와 1~5일차로 나눈다.
        // 방 · 화면을 바꿀 때 어두워진 사이에 고른다 (곡이 바뀌면 Sfx 가 0.5초에 걸쳐 넘어간다)
        void Music() => Sfx.SetBgm(Showing switch
        {
            DayScreen.Title => Bgm.Track.Title,
            DayScreen.Committee => Bgm.Track.Committee,
            DayScreen.Ending => Bgm.Track.Ending,
            _ => Training ? Bgm.Track.Training : Bgm.Track.Office,
        });

        void NewCareer() => NewCareer(1);

        // day 0 은 0일차 연수 (그 기록은 연수가 끝나면 버린다 — 1일차는 새 Career)
        void NewCareer(int day)
        {
            Career = new Career(rng);
            BeginDay(day);
        }

        // ---------- 타이틀 · 0일차 연수 (T-028 · T-045) ----------

        // S01 시작: 0일차 연수 (사무실에서 시작한다)
        public void StartGame()
        {
            if (Busy || Showing != DayScreen.Title) return;
            Go(Place.Office, DayScreen.None, () =>
            {
                NewCareer(0);
                SetTraining(true);
                Tutorial.Begin();
            });
        }

        // S01 연수 건너뛰기: 1일차 아침 브리핑으로
        public void SkipTraining()
        {
            if (Busy || Showing != DayScreen.Title) return;
            Go(Place.Day, DayScreen.Briefing, NewCareer);
        }

        // 0일차 마지막 줄의 "1일차로" · 대화창의 건너뛰기 (확인 없이): 연수 기록을 버리고 1일차 아침 브리핑으로
        public void FinishTraining()
        {
            if (Busy || !Training || Paused) return;
            Go(Place.Day, DayScreen.Briefing, () =>
            {
                SetTraining(false);
                CloseWindows();
                NewCareer();
            });
        }

        void SetTraining(bool on)
        {
            Training = on;
            hud.Practice = on;
            if (!on) hud.ShowDialog(false);
        }

        // 연수 중이면 그 줄이 이것을 쓰게 하는가 (연수가 아니면 늘 된다). 방·창이 묻는다
        public bool Lets(DayZero.Act a) => !Training || Tutorial.Allows(a);

        // 연수 중 시키지 않은 것을 했다: 대화창을 흔든다
        public void Nudge()
        {
            if (Training) Tutorial.Nudge();
        }

        // 떠 있는 창을 모두 닫는다 (타이틀로 돌아갈 때 · 연수를 끝낼 때)
        void CloseWindows()
        {
            hud.HideRequest();
            hud.HideVerdict();
            hud.HideResult();
            hud.HideBubble();
            hud.HidePrompt();
            var ui = ActiveLab.UI;
            ui.CloseClipboard();
            ui.HideConsole();
            ui.HideStamp();
        }

        // ---------- 일시정지 P05 · 소리 ----------

        public void TogglePause()
        {
            if (Paused) ClosePause();
            else OpenPause();
        }

        // 방·시험·펼침 창·0일차에서 (타이틀·하루 앞뒤 화면에는 일시정지 버튼이 없다). 누르고 있던 손은 놓는다.
        // 일시정지 버튼, 또는 키보드 Esc 로 닫을 것(펼침 창 · 클립보드 · 시험)이 없을 때 방이 부른다 (11/03 사용자 "esc 안먹는 문제", Screens P05)
        public void OpenPause()
        {
            if (Busy || Paused || Where == Place.Day) return;
            PauseState.On = true;
            resume = false;
            pausedAt = Time.frameCount;
            hud.ReleaseTouch();
            ActiveLab.UI.ReleaseHold();
            hud.ShowPause(RoomUI.PauseView.Menu);
        }

        public void ClosePause()
        {
            if (!Paused) return;
            hud.ShowPause(RoomUI.PauseView.Closed);
            resume = true;
        }

        // 처음부터 → 확인 → 타이틀로 (지금까지 한 일은 남지 않는다)
        void RestartFromPause()
        {
            hud.ShowPause(RoomUI.PauseView.Closed);
            PauseState.On = resume = false;
            Go(Place.Day, DayScreen.Title, BackToTitle);
        }

        void BackToTitle()
        {
            SetTraining(false);
            CloseWindows();
        }

        // 끝내기 (타이틀 S01 · 일시정지 P05 확인 — 11/03 사용자 "게임종료 버튼도 있어야하겠다"): 게임을 끈다. 에디터에서는 Play 를 멈춘다.
        // 웹 빌드에는 버튼이 없다 (RoomUI.Quittable)
        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 소리 켜기/끄기: 배경음까지 모든 소리를 끈다 (소리는 코드로 합성한다 — Sfx · SoundTable, T-023·T-029)
        public void ToggleSound()
        {
            SoundOn = !SoundOn;
            AudioListener.volume = SoundOn ? 1 : 0;
            hud.SetSound(SoundOn);
            PlayerPrefs.SetInt(SoundKey, SoundOn ? 1 : 0);
            PlayerPrefs.Save();
        }

        // 일시정지의 배경음 · 효과음 막대 (music: 배경음 막대인가, value 0~1). 효과음은 바꾼 크기로 딸깍을 낸다 — 움직이는 동안 크기를 듣게 (0.15초마다, T-064)
        float clickAt;

        void SetVolume(bool music, float value)
        {
            if (music) Sfx.SetVolumes(value, Sfx.EffectVolume);
            else Sfx.SetVolumes(Sfx.MusicVolume, value);
            if (!music && Time.unscaledTime - clickAt > 0.15f)
            {
                clickAt = Time.unscaledTime;
                Sfx.Play("ui.click");
            }
        }

        void LateUpdate()
        {
            if (!resume) return;
            resume = false;
            PauseState.On = false;
        }

        // 하루 시작: 그날 기록을 열고 시험 횟수를 채운 뒤, 어제 시험 없이 통과시킨 불량을 사고 소식으로 받는다 (1일차는 없다)
        void BeginDay(int n)
        {
            // 한 번이라도 1일차에 들어갔다 → 다음 타이틀부터 연수 건너뛰기가 보인다 (껐다 켜도 기억 — 11/17 사용자, T-057)
            if (n >= 1 && !RoomUI.PlayedBefore) RoomUI.PlayedBefore = true;
            Career.StartDay(n);
            news = Career.ResolveAccidents();
            late = new List<AccidentReport>();
            NewsPage = 0;
            Bundle = null;
            Last = null;
            Now = Step.Waiting;
            office.ResetDay();
        }

        // ---------- 독립 화면 (S02~S06) ----------

        void Show(DayScreen s)
        {
            Showing = s;
            switch (s)
            {
                case DayScreen.Committee: day.Show(Day2D.Pose.Departure); break;
                case DayScreen.Ending: day.Show(Day2D.Pose.Joy, Rules.RankIndex(Career.Score)); break;
                default: day.Show(Day2D.Pose.None); break;
            }
            hud.ShowTitle(s == DayScreen.Title);
            switch (s)
            {
                case DayScreen.Title: hud.HideDay(); office.ShowTitle(); break;
                case DayScreen.Briefing: hud.ShowBriefing(Career, news, NewsPage, true); break;
                case DayScreen.Settlement: hud.ShowSettlement(Career, news, late); break;
                case DayScreen.Shop: hud.ShowShop(Career, Gear.Tests, true); break;
                case DayScreen.Committee: hud.ShowCommittee(Career, ReferredAt); break;
                case DayScreen.Ending: hud.ShowEnding(Career); break;
            }
        }

        // 지금 화면의 아래 주 버튼 (Enter)
        public void DayPrimary()
        {
            if (Busy || Where != Place.Day) return;
            switch (Showing)
            {
                case DayScreen.Title: StartGame(); break;
                case DayScreen.Briefing: BriefingNext(); break;
                case DayScreen.Settlement: SettlementNext(); break;
                case DayScreen.Shop: Go(Place.Day, DayScreen.Briefing, () => BeginDay(Career.Day + 1)); break;
                case DayScreen.Committee:
                case DayScreen.Ending: Go(Place.Day, DayScreen.Title, BackToTitle); break;    // 다시 하기: 타이틀로 (Screens S05·S06)
            }
        }

        // S02: 사고가 여러 건이면 한 건씩 넘긴다. 마지막 장에서 업무 시작, 사고로 경고 3회면 인사위원회로
        void BriefingNext()
        {
            if (NewsPage < news.Count - 1)
            {
                NewsPage++;
                hud.ShowBriefing(Career, news, NewsPage, false);
            }
            else if (Career.Dismissed) Refer(Referral.Morning);
            else Go(Place.Office, DayScreen.None, null);
        }

        // S03: 1~4일차는 상점, 5일차는 엔딩, 5일차 사고로 경고 3회면 인사위원회
        void SettlementNext()
        {
            if (Career.Dismissed) Refer(Referral.Settlement);
            else if (Career.LastDay) Go(Place.Day, DayScreen.Ending, null);
            else Go(Place.Day, DayScreen.Shop, null);
        }

        void Refer(Referral at) => Go(Place.Day, DayScreen.Committee, () => ReferredAt = at);

        // S04: 칸을 고르면 설명이 바뀌고, 구입 버튼으로 산다 (두 번 누르기)
        public void PickGear(Gear g)
        {
            if (Busy || Showing != DayScreen.Shop) return;
            hud.ShowShop(Career, g, false);
        }

        public bool BuyGear()
        {
            if (Busy || Showing != DayScreen.Shop) return false;
            var g = hud.ShopSelected;
            if (!Career.Buy(g)) return false;
            Sfx.Play("ui.buy");
            hud.Toast(g == Gear.Tests ? $"하루 시험 횟수가 {Career.TestsPerDay}회가 됐어요"
                : g == Gear.Ai ? "AI 분석기를 들였어요" : g == Gear.Drop ? "낙하 시험대를 들였어요" : "내열 토치를 들였어요");
            hud.ShowShop(Career, g, false);
            return true;
        }

        // ---------- 요청서 (사무실) ----------

        // 팩스로 새 요청서 묶음이 온다
        public void NextRequest()
        {
            Bundle = Career.NextBundle();
            Now = Step.Ringing;
            Sfx.Play("fax.ring");      // 새 요청서가 옴 (한 번 — 울리는 동안 되풀이하지 않는다)
        }

        // 직원이 팩스에서 묶음을 받았다: P01 이 열린다 (0일차는 한 장을 맡은 채로 온다)
        public void Receive()
        {
            Now = Step.Reading;
            OpenRequest();
        }

        // 맡은 요청서는 그 한 장을, 고르는 중이면 묶음을 연다 — 첫 장은 지금 맡을 수 있는 실험실의 장 (GameDesign 3.11. 장 순서를 정할 때 그 장을 맨 앞에 두었다)
        public void OpenRequest()
        {
            if (Round != null) hud.ShowRequest(Round, Career.RequestInDay, Career.Plan.Requests, true);
            else
            {
                Page = 0;
                ShowPage(true);
            }
        }

        // 그 장의 실험실 장비가 없다 — 맡을 수 없고 넘겨 볼 수만 있다. 장비를 사면 다음 묶음부터 맡는다 (상점은 하루 끝에만 열린다)
        public bool PageLocked(int i) => !Career.Owns(Bundle.Pages[i].Spec.Lab);

        void ShowPage(bool fresh)
        {
            var locked = new bool[Bundle.Pages.Length];
            for (var i = 0; i < locked.Length; i++) locked[i] = PageLocked(i);
            hud.ShowBundle(Bundle, Page, locked, Career.RequestInDay, Career.Plan.Requests, fresh);
        }

        // 색인 탭을 누르거나 ↑↓·←→ · 손가락 튕기기로 장을 바꾼다. 움직임 없이 바로 바뀌고, 끝 장에서 멈춘다 (한 바퀴 돌지 않는다 — Screens P01 결정 ②)
        public void SelectPage(int i)
        {
            if (!Picking || !hud.RequestOpen || Busy || i == Page || i < 0 || i >= Bundle.Pages.Length) return;
            if (!Lets(DayZero.Act.Flip)) { Nudge(); return; }       // 0일차: 그 줄이 장 바꾸기를 시킬 때만
            Page = i;
            ShowPage(false);
        }

        // 0일차 대사가 보여 줄 장을 펼친다 (그 줄로 넘어갈 때 — 플레이어의 장 바꾸기가 아니라 막지 않는다)
        public void ShowTutorialPage(int i)
        {
            if (!Picking || i == Page || i < 0 || i >= Bundle.Pages.Length) return;
            Page = i;
            if (hud.RequestOpen) ShowPage(false);
        }

        public void TurnPage(int dir) => SelectPage(Mathf.Clamp(Page + dir, 0, Bundle != null ? Bundle.Pages.Length - 1 : 0));

        // 이 요청서 맡기 (Enter): 잠긴 장이면 문서가 살짝 흔들린다. 맡으면 그 한 장만 지금의 P01 처럼 남고, 닫으면 그 실험실로 간다
        public void TakePage()
        {
            if (!Picking || !hud.RequestOpen || Busy) return;
            // 0일차: 그 줄이 맡기를 시킬 때, 맡을 장(안전모 — 첫 장)만. 다른 장은 대화창이 흔들린다 (GameDesign 3.10, 11/05 브레인 결정)
            if (!Lets(DayZero.Act.Take) || (Training && Page != Campaign.PracticeTake)) { Nudge(); return; }
            if (PageLocked(Page)) { hud.ShakeRequest(); return; }
            Bundle.Taken = Bundle.Pages[Page];
            hud.ShowRequest(Round, Career.RequestInDay, Career.Plan.Requests, true);
        }

        // P01 닫기: 맡은 요청서를 처음 읽은 것이면 그 실험실로 갈 차례다. 고르지 않고 닫으면 묶음은 팩스에 남는다 — 팩스를 다시 쓰면 그 묶음이 다시 열린다
        public void CloseRequest()
        {
            if (!hud.RequestOpen) return;
            if (!Lets(DayZero.Act.CloseRequest)) { Nudge(); return; }
            hud.HideRequest();
            if (Picking) Now = Step.Ringing;
            else if (Now == Step.Reading) Now = Step.ToLab;
        }

        // ---------- 판정 (실험실) ----------

        // 점수·경고를 반영하고 P03·P04 에 보일 변화를 남긴다. 0일차 연수는 반영하지 않고 바뀌었을 값만 보인다 (흐리게 — GameDesign 3.10)
        public void Judge(Verdict v)
        {
            if (Training)
            {
                Last = new RequestResult
                {
                    Verdict = v, Item = Round.Spec.Buy, Vendor = Round.Chosen.Name, DocNo = Round.DocNo,
                    Number = Career.RequestInDay, Of = Career.Plan.Requests, ScoreDelta = v.Delta, FeeDelta = v.Fee, Warnings = Career.Warnings,
                };
                Now = Step.Judged;
                return;
            }
            int score0 = Career.Score, plan = Career.Plan.Requests;
            var fee0 = Career.Fee;
            var promoted = Career.Apply(Round, v);
            Last = new RequestResult
            {
                Verdict = v,
                Item = Round.Spec.Buy,
                Vendor = Round.Chosen.Name,
                DocNo = Round.DocNo,
                Number = Career.RequestInDay,
                Of = plan,
                ScoreDelta = Career.Score - score0,
                FeeDelta = Career.Fee - fee0,
                Warnings = Career.Warnings,
                Promoted = promoted,
            };
            Now = Step.Judged;
        }

        // P03 판정서. 직급이 올랐으면 그 위에 승진 알림이 내려온다 (Screens 2.5)
        public void ShowVerdict()
        {
            hud.ShowVerdict(Last, Career.Dismissed ? "인사위원회로" : "다음");
            if (Last.Promoted) hud.Promote(Career.Rank);
        }

        // P03 다음: 실험실로 돌아온다. 세 번째 경고면 그 판정 직후 바로 인사위원회 (GameDesign 3.6)
        public void VerdictNext()
        {
            if (!hud.VerdictOpen || Busy) return;
            if (!Lets(DayZero.Act.VerdictNext)) { Nudge(); return; }
            hud.HideVerdict();
            if (Career.Dismissed) Refer(Referral.Verdict);
            else ActiveLab.AfterVerdict();
        }

        // ---------- 요청서 결과 (사무실) ----------

        public void ShowResult()
        {
            Now = Step.Result;
            hud.ShowResult(Last, Career, Career.DayDone);
        }

        // P04 확인: 다음 요청서가 팩스로 온다. 그날 마지막이면 하루 정산 (5일차는 그때 시험 없이 통과시킨 불량이 드러난다, GameDesign 3.4)
        public void ConfirmResult()
        {
            if (!hud.ResultOpen || Busy) return;
            if (!Lets(DayZero.Act.ResultOk)) { Nudge(); return; }
            hud.HideResult();
            if (Training) { Now = Step.Waiting; return; }      // 연수는 한 건뿐 — 다음 팩스도 정산도 없이 마무리 줄
            if (Career.DayDone) Go(Place.Day, DayScreen.Settlement, () => late = Career.LastDay ? Career.ResolveAccidents() : new List<AccidentReport>());
            else
            {
                Now = Step.Waiting;
                office.WaitForFax();
            }
        }

        // ---------- 방 사이 이동 ----------

        public void GoToLab() => Go(Place.Lab, DayScreen.None, null);

        public void GoToOffice() => Go(Place.Office, DayScreen.None, null);

        void Go(Place to, DayScreen screen, System.Action between) => StartCoroutine(Travel(to, screen, between));

        // (문으로 오갈 때만 문 앞에서 잠깐) → 어두워짐 → 방·화면을 바꿈 → 밝아짐. 그동안은 입력을 받지 않는다
        IEnumerator Travel(Place to, DayScreen screen, System.Action between)
        {
            if (Busy) yield break;
            Busy = true;
            var from = Where;
            var door = from != Place.Day && to != Place.Day;     // 문으로 오간다
            if (door)
            {
                Sfx.Play("room.door.open");     // 문이 열림 (나갈 때)
                yield return UiKit.Wait(DoorPause);
            }
            yield return hud.FadeTo(1, FadeOut);

            if (from == Place.Office) office.Leave();
            else if (from == Place.Lab) ActiveLab.Leave();
            between?.Invoke();
            // 타이틀 뒤에는 하루 앞뒤 화면 배경 대신 사무실을 그대로 깐다 (시안 S01)
            var title = to == Place.Day && screen == DayScreen.Title;
            office.gameObject.SetActive(to == Place.Office || title);
            for (var i = 0; i < labs.Length; i++) labs[i].gameObject.SetActive(to == Place.Lab && i == Lab);
            day.gameObject.SetActive(to == Place.Day && !title);
            Where = to;
            hud.SetRoomMode(to != Place.Day);
            if (to == Place.Day) Show(screen);
            else
            {
                Showing = DayScreen.None;
                hud.HideDay();
                hud.ShowTitle(false);
                if (to == Place.Office) office.Enter(from == Place.Lab);
                else ActiveLab.Enter();
            }
            Music();

            yield return hud.FadeTo(0, FadeIn);
            if (door) Sfx.Play("room.door.close");     // 문이 닫힘 (들어와 밝아질 때)
            Busy = false;
            if (to == Place.Office) office.Entered();
        }

        // ---------- 매 프레임: 일시정지 Esc(확인이면 메뉴로, 아니면 계속하기 — 여는 Esc 는 방이 받는다), 0일차 대화창 ----------
        // ---------- 독립 화면 키보드 (보조): Enter 주 버튼(타이틀은 시작), 상점은 1~4 칸 고르기 · Space 구입 ----------

        void Update()
        {
            var kb = Keyboard.current;
            if (Paused)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame && Time.frameCount != pausedAt)
                {
                    if (hud.Paused == RoomUI.PauseView.Confirm || hud.Paused == RoomUI.PauseView.QuitConfirm) hud.ShowPause(RoomUI.PauseView.Menu);
                    else ClosePause();
                }
                return;
            }
            if (PauseState.On) return;      // 방금 닫았다 (이 프레임 끝에 다시 돈다)
            if (Training) Tutorial.Tick(Mathf.Min(Time.unscaledDeltaTime, 1f / 20f));
            // 타이틀 설정 창이 떠 있으면 Esc 로 닫고 다른 키(Enter = 시작)는 받지 않는다 (T-065)
            if (hud.SettingsOpen)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) hud.ShowSettings(false);
                return;
            }
            if (kb == null || Busy || Where != Place.Day) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { DayPrimary(); return; }
            if (Showing != DayScreen.Shop) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) PickGear(Gear.Tests);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) PickGear(Gear.Ai);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) PickGear(Gear.Drop);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) PickGear(Gear.Heat);
            else if (kb.spaceKey.wasPressedThisFrame) BuyGear();
        }
    }
}
