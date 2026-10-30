using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;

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
    }

    // 걷는 방 한 판의 흐름 (T-032): 요청서 한 건이 사무실(R01)에서 시작해 실험실(R02 압착실)을 거쳐 사무실로 돌아와 끝난다 (Screens 1.1 "요청서 하나").
    // 한 씬 안에 방을 모두 두고 지금 방만 켠다. 방을 바꿀 때는 짧게 어두워졌다 밝아진다 (Screens 4장).
    // 일차·점수(Career)와 요청서(Round)는 여기서 갖고, 방은 그 방의 물건과 걷기만 맡는다.
    // 하루 정산(S03, 11/10)·인사위원회(S05, 11/11)가 아직 없어서, 그날 마지막 요청서의 결과나 세 번째 경고 뒤에는 1일차 처음부터 다시 한다.
    public sealed class RoomGame : MonoBehaviour
    {
        // 요청서 한 건의 단계
        public enum Step
        {
            Waiting,    // 다음 요청서를 기다린다 (팩스 조용함)
            Ringing,    // 새 요청서가 와서 팩스가 울린다
            Fetching,   // 직원이 자동으로 팩스로 걸어가 받는다 (다른 입력을 받지 않는다)
            Reading,    // 받은 요청서(P01)를 처음 읽는다
            ToLab,      // 요청서를 읽었다: 그 실험실 문이 빛난다
            Judged,     // 판정(P03)이 났다: 실험실의 사무실 문이 빛난다
            Result,     // 사무실로 돌아와 요청서 결과(P04)를 본다
        }

        public enum Place { Office, Press }

        // 방을 바꾸는 시간 (초기값, 짧게)
        const float DoorPause = 0.12f;      // 문 앞에 닿아 문이 열린 뒤 어두워지기 시작할 때까지
        const float FadeOut = 0.18f, FadeIn = 0.22f;

        [SerializeField] OfficeRoom office;
        [SerializeField] PressRoom press;
        [SerializeField] RoomUI hud;
        [SerializeField] int seed;              // 0 이면 판마다 다르게

        System.Random rng;

        public Career Career { get; private set; }
        public Round Round { get; private set; }
        public Step Now { get; private set; }
        public Place Where { get; private set; }
        public RequestResult Last { get; private set; }
        public bool Busy { get; private set; }  // 방을 바꾸는 중 (입력을 받지 않는다)
        public int Lab => Round != null ? Labs.Of(Round.Spec) : Labs.Press;
        public OfficeRoom Office => office;
        public PressRoom Press => press;
        public RoomUI Hud => hud;

        void Awake()
        {
            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            hud.RoomDown += p => { if (Where == Place.Office) office.PointerDown(p); else press.PointerDown(p); };
            hud.RoomDrag += p => { if (Where == Place.Office) office.PointerDrag(p); else press.PointerDrag(p); };
            hud.RoomUp += () => { if (Where == Place.Office) office.PointerUp(); else press.PointerUp(); };
            hud.RequestClosed += CloseRequest;
            hud.VerdictNext += VerdictNext;
            hud.ResultConfirmed += ConfirmResult;
        }

        // 방은 모두 켠 채로 씬에 저장되어 있다 (Awake 에서 그림을 다 그려 두려고). 여기서 사무실만 남긴다
        void Start()
        {
            NewCareer();
            press.gameObject.SetActive(false);
            office.gameObject.SetActive(true);
            Where = Place.Office;
            office.Enter(false);
        }

        void NewCareer()
        {
            Career = new Career(rng);
            Career.StartDay(1);
            Round = null;
            Last = null;
            Now = Step.Waiting;
            office.ResetDay();
        }

        // ---------- 요청서 (사무실) ----------

        // 팩스로 새 요청서가 온다
        public void NextRequest()
        {
            Round = Career.NextRound();
            Now = Step.Ringing;
        }

        public void StartFetching() => Now = Step.Fetching;

        // 직원이 팩스에서 요청서를 받았다: 책상에 놓이고 P01 이 열린다
        public void Receive()
        {
            Now = Step.Reading;
            OpenRequest();
        }

        public void OpenRequest() => hud.ShowRequest(Round, Career.RequestInDay, Career.Plan.Requests, Lab);

        // P01 닫기: 처음 읽은 것이면 그 요청서의 실험실 문이 빛난다
        public void CloseRequest()
        {
            if (!hud.RequestOpen) return;
            hud.HideRequest();
            if (Now == Step.Reading) Now = Step.ToLab;
        }

        // ---------- 판정 (실험실) ----------

        // 점수·경고를 반영하고 P03·P04 에 보일 변화를 남긴다
        public void Judge(Verdict v)
        {
            int score0 = Career.Score, plan = Career.Plan.Requests;
            var fee0 = Career.Fee;
            Career.Apply(Round, v);
            Last = new RequestResult
            {
                Verdict = v,
                Item = Round.Spec.Buy,
                Vendor = $"{Round.Chosen.Name} (가상)",
                DocNo = Round.DocNo,
                Number = Career.RequestInDay,
                Of = plan,
                ScoreDelta = Career.Score - score0,
                FeeDelta = Career.Fee - fee0,
                Warnings = Career.Warnings,
            };
            Now = Step.Judged;
        }

        public void ShowVerdict() =>
            hud.ShowVerdict(Last, Career.Dismissed ? "처음부터 다시" : "다음", Career.Dismissed ? "경고 3회 · 인사위원회는 아직 없어요" : "사무실 문이 빛나요");

        // P03 다음: 실험실로 돌아온다. 세 번째 경고면 인사위원회(S05)로 가야 하지만 아직 없어서 처음부터 다시
        public void VerdictNext()
        {
            if (!hud.VerdictOpen) return;
            hud.HideVerdict();
            if (Career.Dismissed) Restart("경고 3회 · 처음부터 다시 해요");
            else press.AfterVerdict();
        }

        // ---------- 요청서 결과 (사무실) ----------

        public void ShowResult()
        {
            Now = Step.Result;
            hud.ShowResult(Last, Career, Career.DayDone);
        }

        // P04 확인: 다음 요청서가 팩스로 온다. 그날 마지막이면 하루 정산(S03)으로 가야 하지만 아직 없어서 처음부터 다시
        public void ConfirmResult()
        {
            if (!hud.ResultOpen) return;
            hud.HideResult();
            if (Career.DayDone) Restart("하루 정산은 아직 없어요 · 처음부터 다시 해요");
            else
            {
                Now = Step.Waiting;
                office.WaitForFax();
            }
        }

        // ---------- 방 사이 이동 ----------

        public void GoToLab() => StartCoroutine(Travel(Place.Press, null));

        public void GoToOffice() => StartCoroutine(Travel(Place.Office, null));

        void Restart(string message)
        {
            hud.Toast(message);
            StartCoroutine(Travel(Place.Office, NewCareer));
        }

        // 문 앞에서 잠깐 → 어두워짐 → 방을 바꿈 → 밝아짐. 그동안은 입력을 받지 않는다
        IEnumerator Travel(Place to, System.Action between)
        {
            if (Busy) yield break;
            Busy = true;
            yield return UiKit.Wait(DoorPause);
            yield return hud.FadeTo(1, FadeOut);

            var fromOffice = Where == Place.Office;
            if (fromOffice) office.Leave(); else press.Leave();
            between?.Invoke();
            office.gameObject.SetActive(to == Place.Office);
            press.gameObject.SetActive(to == Place.Press);
            Where = to;
            if (to == Place.Office) office.Enter(!fromOffice && between == null);
            else press.Enter();

            yield return hud.FadeTo(0, FadeIn);
            Busy = false;
            if (to == Place.Office) office.Entered();
        }
    }
}
