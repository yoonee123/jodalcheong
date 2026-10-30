# 디자인 시안 보고: 시안 글자 역할 정리와 시안·게임 겹쳐 보기 도구 (T-043)

담당: 개발 (디자인 시안 S2) · 2026-10-30

- 세션: `[S2] 디자인: 시안 역할 정리·겹쳐 보기`
- 입력: `Docs/Design/Briefs/2026-10-30_UiCompare.md` (역할 표 정본 `Docs/Design/Screens.md` 7.1, 짝 작업 명세 `Docs/Specs/T-042_ui-text-roles.md` 는 읽기만)
- 브랜치: `docs/ui-compare` (`origin/main` 0459437 에서 땀)
- 산출물: `Prototypes/screens/R01_office.html`·`P01-P04_popups.html`·`S02-S06_day.html`·`R03-R04_labs.html` (역할 클래스·찍기 모드), `Prototypes/tools/ui-compare/` (`compare.ps1`·`README.md`·`REVIEW_PROMPT.md`), 이 보고서, `Docs/AI-Usage.md` 한 줄
- 명세·`task_guard`·S3 없음 (하네스 바인딩 H6 "디자인 시안 순환")
- `R03-R04_labs.html` 은 브레인 알림(10/30, 사용자가 낙하·내열 시안을 "괜찮음"으로 확정)을 받고 같은 브랜치에 더했다(3.4·5.1). `T01_press_pump.html` 은 이 PR 에 없다

## 1. 한 것

1. **역할 클래스 열한 개** — 네 파일 CSS 에 `.t-hero` … `.t-code` 를 Screens 7.1 값 그대로 넣었다(블록 위 주석 "정본: Docs/Design/Screens.md 7.1"). 글자가 있는 모든 요소에 역할 클래스를 붙이고(정적 HTML 과 스크립트가 만드는 요소 모두), 다른 규칙의 `font-family`·`font-size`·`font-weight`·`line-height` 를 지웠다. 색·맞춤은 그대로다
2. **글꼴** — 구글 글꼴 링크를 IBM Plex Sans KR **400·700**(500 뺌)·DotGothic16·Do Hyeon 으로. 숫자 글꼴 목록 뒤에 본문 글꼴을 두어 한글은 본문 글꼴로 그린다. 제목은 `@font-face "TmonMonsori"` 로 저장소의 `Game/Assets/Art/Fonts/font_tmonmonsori.otf` 를 상대 경로(`../../Game/…`)로 먼저 쓰고, 없으면 Do Hyeon. **게시본에는 글꼴 파일을 올리지 않았다** — 게시본은 Do Hyeon 으로 보인다
3. **찍기 모드** — `?shot=<화면>&state=<상태>` 면 시안 보기 도구를 숨기고 움직임(창 나타남·도장·팩스 울림)을 멈춘 채 1920×1080 에 1:1 로 그린다(창 크기와 상관없이 배율 1). 글꼴이 다 오면 `<html data-ready="1">`, 제목 글꼴로 실제 쓰인 것을 `data-title-font`(TmonMonsori · Do Hyeon)에, 없는 id 면 `data-shot-error` 를 붙인다. 화면·상태 id 는 파일 맨 위 주석과 도구 README 에 있다
4. **겹쳐 보기 도구** `Prototypes/tools/ui-compare/compare.ps1` — 4장
5. **"다른 눈" 점검 문안** `REVIEW_PROMPT.md` — 서브에이전트가 받는 것(그림 셋 + Screens 7.1 표뿐), 볼 것, 적지 않는 것(예시 값 차이), 내는 표(화면 · 위치 · 종류 · 차이 px · 어느 쪽이 다른지, 고칠 방법 없이 · 없으면 "차이 없음")

## 2. 역할 클래스만 쓰는지 (grep)

```
grep -cE 'font-family|font-size|font-weight|line-height|font:' <파일>
```

| 파일 | 전체 | 역할 블록 | `@font-face` | 기본값 지우기 | 시안 보기 도구 | **그 밖** |
|---|---|---|---|---|---|---|
| `R01_office.html` | 19 | 11 | 1 | 1 | 6 | **0** |
| `P01-P04_popups.html` | 19 | 11 | 1 | 1 | 6 | **0** |
| `S02-S06_day.html` | 19 | 11 | 1 | 1 | 6 | **0** |
| `R03-R04_labs.html` | 19 | 11 | 1 | 1 | 6 | **0** |

- 기본값 지우기: `h1, h2, b, small, kbd, th, button { font: inherit; }` — 브라우저 기본 글자 모양(제목 크게·굵게·작게·키 고정폭·버튼 시스템 글꼴)을 지워 역할이 없는 안쪽 글자(색만 다른 `<b>` 등)가 바깥 역할을 그대로 따르게 한다. 크기·글꼴을 새로 정하지 않는다
- 시안 보기 도구(화면 아래 점선 상자, 게임 UI 아님): 1920 틀 밖에 12px 안팎으로 그리는 도구라 역할 표를 쓰지 않는다. 찍기 모드에서는 숨긴다. `.tool` 블록 안에만 있다
- 실제 화면에서도 확인했다: 61개 상태(앞 세 파일 44 + R03-R04 17) 모두 "역할 클래스 없는 글자 0"(도구가 화면에 보이는 글자마다 가장 가까운 역할 클래스를 찾는다, 5장)

## 3. 파일별 대응표

"전" 은 바꾸기 전의 글꼴·크기(px)·굵기다. 제목체 = Do Hyeon(이제 티몬 몬소리체), 본문 = IBM Plex Sans KR, 숫자 = DotGothic16.

### 3.1 `R01_office.html` (방 R01 · 첫 판 P01·P04 — 펼침 창의 정본은 `P01-P04_popups.html`)

| 요소 | 전 | 역할 |
|---|---|---|
| 문패 글자 `.plate` | 제목체 36 | Label |
| 안내 문구 `.guide` | 제목체 44 | Heading (7장 3) |
| 상호작용 표시 `.marker` | 본문 700 34 | BodyStrong |
| 표시 키 `.marker kbd` [E] | 숫자 28 | Code |
| 직원 말풍선 `.bubble` | 본문 500 34 | Body |
| 일차 칩 `.day` | 제목체 46 | Heading |
| 문서 제목 `.sheet h1` | 제목체 68 | Title |
| 오늘 n/m건 `.count` | 제목체 34 | Label |
| 문서 번호 `.docno` | 숫자 26 | Code |
| 칸 이름 `.row dt` | 본문 400 30 | Caption |
| 칸 값 `.row dd` | 본문 500 36 | BodyStrong |
| 수량·예정가격 `dd.mono` | 숫자 36 | Number |
| 합격기준 칸 머리 `.keybox b` | 본문 700 26 | CaptionStrong |
| 합격기준 `.spec` | 제목체 52 | Heading |
| 실험실 꼬리표 `.lab-tag` | 제목체 42 | Label |
| 가상 표기 `.fine` | 본문 400 26 | Caption |
| 문서 버튼 `.sheet-btn` | 본문 700 40 | BodyStrong (7장 2) |
| 버튼 작은 글 `.sheet-btn small` | 본문 400 28 | Caption |
| 판정 도장 `.res-stamp` | 제목체 58 | Heading |
| 변화 칸 이름 `.delta span` | 본문 400 28 | Caption |
| 변화 값 `.delta b` | 숫자 40 | NumberLarge |
| 종합 점수 머리 `.total h2` | 본문 700 26 | CaptionStrong |
| 종합 칸 이름 `.tot span` | 본문 400 26 | Caption |
| 오늘·누적 점수 `.tot b` | 숫자 64 | NumberLarge |
| "점" `.tot b small` | 본문 28 | Caption |
| 직급 `.tot b.rank` | 제목체 58 | Heading |
| 다음 직급까지 `.next-rank p` | 본문 400 28 | Caption |

### 3.2 `P01-P04_popups.html`

| 요소 | 전 | 역할 |
|---|---|---|
| 일차 칩 `.day` | 제목체 46 | Heading |
| 제목 패 `.plaque` (구매요청서·업체 선정서·판정서·요청서 결과) | 제목체 40 | Heading (7장 1) |
| 칸 띠 `.secbar` | 본문 700 23 | Label |
| 칸 띠 작은 글 `.secbar small` | 본문 500 21 | Caption |
| 문서 번호 `.docno` | 숫자 21 | Code |
| 오늘 n/m건 `.count` | 제목체 28 | Label |
| 한 줄 안내 `.fine` ("시험을 시작하면 남은 시험 −1") | 본문 21 | Caption |
| 문서 버튼 `.sheet-btn` | 본문 700 34 (아래 줄 30) | BodyStrong (7장 2) |
| 업체 선정 버튼 `.pick-btn` | 본문 700 25 | BodyStrong |
| 칸 이름 `.cells dt` | 본문 21 | Caption |
| 칸 값 `.cells dd` (수요기관·품명) | 본문 700 27 | BodyStrong |
| 칸 금액·수량 `.cells dd.mono` | 숫자 30 | Number |
| 변화 값 `.cells.delta dd` (점수·수수료·경고 점) | 숫자 38 | NumberLarge |
| 경고 +1 `.dots small` | 본문 700 0.62em | CaptionStrong |
| 품목·업체 이름 `.rows dt` | 본문 22 | Caption |
| 품목·업체 값 `.rows dd` | 본문 700 28 | BodyStrong |
| 판정 도장 `.vstamp` | 제목체 54 | Heading |
| 합격기준 `.spec` | 제목체 46 | Heading |
| P02 머리 이름 `.sum span` | 본문 700 20 | CaptionStrong |
| P02 품명·합격기준 `.sum b` | 제목체 31 | Label (7장 7) |
| P02 예정가격 `.sum b.mono` | 숫자 29 | Number |
| 남은 시험·경고 이름 `.status span` | 본문 700 19 | CaptionStrong |
| 남은 시험·경고 값 `.status b` | 숫자 31 | Number |
| 업체 이름(표 머리) `.r-head` | 제목체 31 | Label |
| 업체 칸 값 `.vt > div` | 본문 500 24 | Body |
| 업체 칸 숫자 `.vt .mono` | 숫자 25 | Number |
| 업체 칸 작은 글 `.vt small` (예정가격의 %) | 본문 19 | Caption |
| 이름 띠 (B안) `.cap` | 본문 700 17 | CaptionStrong (7장 5) |
| 값 앞 이름 (A안) `.lb` | 본문 700 18 | CaptionStrong |
| 왼쪽 제목 열 (1판) `.k`·`.r-head.k` | 본문 700 21 | CaptionStrong |
| AI 표시 `.ai-note` | 본문 700 19 | CaptionStrong |
| 선정 도장 `.pick-stamp` | 제목체 23 | Label |
| 함정 체크리스트 `.checks li` | 본문 23 | Body |
| 장비 사용 방법 (1판 세 칸) `.how dd` | 본문 500 23 | Body |
| 이유 줄 `.reasons li` | 본문 500 25 | Body |
| 이유 점수 `.reasons b` | 숫자 29 | Number |
| 정책 카드 `.policy` | 본문 23 | Body |
| 정책 카드 머리 `.policy b` | 본문 700 21 | CaptionStrong |
| 종합 칸 이름 `.evals span` | 본문 20 | Caption |
| 오늘·누적 점수 `.evals b` | 숫자 46 | NumberLarge |
| "점" `.evals b small` | 본문 20 | Caption |
| 직급 `.evals b.rank` | 제목체 46 | Heading |
| 다음 직급까지 `.bar-text` | 본문 22 | Caption |
| 토스트 (시안 전용) | 제목체 44 | Heading |

### 3.3 `S02-S06_day.html`

| 요소 | 전 | 역할 |
|---|---|---|
| 제목 패 `.plaque` (아침 브리핑·하루 정산·장비 상점·인사위원회·근무 결과) | 제목체 40 | Heading (7장 1) |
| 일차 `.head h1` (S02·S03) | 제목체 72 | Hero (7장 4) |
| 칸 띠 `.secbar` / 작은 글 | 본문 700 23 / 500 21 | Label / Caption |
| 머리 작은 글 `.kicker` | 본문 700 22 | CaptionStrong |
| 문서 번호·요약 `.docno` | 숫자 21 | Code |
| 한 줄 안내 `.fine` | 본문 21 | Caption |
| 문서 버튼 `.sheet-btn` | 본문 700 34 (아래 줄 30) | BodyStrong (7장 2) |
| 경고 +n `.dots small` | 본문 700 0.62em | CaptionStrong |
| 알림 띠 `.alert` | 본문 700 24 | BodyStrong |
| 정책 카드 `.policy` / 머리 | 본문 23 / 700 21 | Body / CaptionStrong |
| 칸 이름 `.cells dt` | 본문 21 | Caption |
| 칸 값 `.cells dd` (계약 취소 품목·업체) | 본문 700 27 | BodyStrong |
| S02 칸 점수·수수료·경고 점 | 본문 700 27 | Number |
| 근무 기록 숫자 `.record .num` / 단위 | 숫자 40 / 본문 21 | NumberLarge / Caption |
| 판정 꼬리표 `.tag` | 제목체 25 (오림 안 20) | Label |
| 신문 제호 `.mast` | 제목체 34 (오림 안 24) | Label |
| 가상 표기 `.mast-meta` | 숫자 18 | Caption (7장 8) |
| 신문 머리기사 `.news-title` | 제목체 50 | Heading |
| 신문 부제 `.news-sub` | 본문 700 22 | CaptionStrong |
| 신문 본문 `.news-body` | 본문 21 | Caption |
| 경고 3회 줄 `.rule-line` / "인사위원회 회부" | 본문 27 / 제목체 36 | Body / Label |
| 유의사항 쪽지 `.hint` | 본문 27 | Body |
| 처리 내역 줄 `.lines li` | 본문 26 (품목 500) | Body |
| 줄 번호 `.ln-no` | 숫자 23 | Code |
| 줄 점수 `.ln-pts` | 숫자 28 | Number |
| 오림 머리기사 `.ln-news b` | 제목체 27 | Label |
| 수입·지출 이름 `.money dt` | 본문 25 | Body |
| 수입·지출 금액 `.money dd` | 숫자 29 | Number |
| 합계 이름 / 금액 | 본문 700 25 / 숫자 36 | BodyStrong / NumberLarge |
| 평가 칸 이름·점수·"점"·직급·경고 점 | 본문 20 · 숫자 42 · 본문 20 · 제목체 42 · 숫자 30 | Caption · NumberLarge · Caption · Heading · Number |
| 다음 직급까지 `.bar-text` | 본문 21 | Caption |
| 보유 수수료 이름 / 값 `.wallet` | 본문 700 19 / 숫자 46 | CaptionStrong / NumberLarge |
| 직급·점수 `.shop-who b` | 제목체 44 | Heading |
| 장비 칸 이름 `.slot .nm` | 제목체 23 | Label |
| 장비 칸 가격 `.slot .pr` | 숫자 21 | Number |
| 보유·준비 중 도장 `.stamp` | 제목체 28 | Label |
| 고른 장비 이름 `.detail-head h2` | 제목체 46 | Heading |
| 실험실 꼬리표 `.lab-tag` | 제목체 26 | Label |
| 장비 설명 `.eff` | 본문 26 | Body |
| 장비 효과 줄 `.specs` | 본문 700 24 | BodyStrong |
| 문서번호 `.org` | 숫자 21 | Code |
| 공문 제목 `.notice-title` | 제목체 48 | Title |
| 수신·회부 이름 / 값 | 본문 24 / 700 | Body / BodyStrong |
| 공문 본문 `.notice-body` | 본문 25 | Body |
| 사유 표 머리 `th` | 본문 700 23 | Label |
| 사유 표 값 `td` / 작은 글 | 본문 700 27 / 20 | BodyStrong / Caption |
| 권고사직 `.dismiss` | 제목체 52 | Heading |
| "끝." `.end` | 본문 26 | Body |
| 서명 `.sign` | 제목체 32 | Label |
| 직인 `.seal` | 본문 25 | Label |
| 엔딩 머리 "최종 직급" | 제목체 56 | Title |
| 명패 `.nameplate` | 제목체 112 | Hero |
| 직급 사다리 `.ladder span` (지금 직급만 33) | 제목체 27 / 33 | Label (지금 직급도 같은 역할 — 색·바탕으로만 구별) |
| 다음 직급까지 `.next-note` | 본문 24 | Caption |
| 토스트 (시안 전용) | 제목체 44 | Heading |

### 3.4 `R03-R04_labs.html` (낙하실 · 내열실 · 시험 제어반 · 클립보드 문구 카드)

| 요소 | 전 | 역할 |
|---|---|---|
| 안내 문구 `.guide` | 제목체 44 | Heading (R01 과 같게, 7장 3) |
| 직원 말풍선 `.bubble` | 본문 500 34 | Body |
| 일차 칩 `.day` | 제목체 46 | Heading |
| 제어반 머리 "낙하 시험" `.c-head h2` | 본문 700 36 | Label (칸 머리, 7장 13) |
| 남은 시험 `.c-count` | 숫자 24 | Number |
| 품목·합격기준 `.c-item` | 본문 21 | Caption |
| 읽기 이름 "높이" `.readout .label` | 본문 24 | Caption |
| 큰 읽기 값 `.value` (15 cm · 0.0 초) | 숫자 84 | NumberLarge (7장 14) |
| 단위 `.unit` (cm · 초) | 숫자 30 | Caption |
| 규격·가스·시도 `.sub` | 숫자 22 | Code |
| 막대 "기준" `.tick span` | 본문 19 | Caption |
| 상태 한 줄 `.status` | 본문 24 | Body |
| ▲▼ 버튼 `.ctl` | 본문 700 30 | BodyStrong |
| 큰 버튼 "누르고 있으면 당기기" `.act` | 본문 700 30 (낙하 28) | BodyStrong (7장 2) |
| 그만두기 `.quit` | 본문 700 26 | BodyStrong |
| 키 표시 `kbd` (Space · Esc · ↑↓) | 숫자 18~20 | Code |
| 시험 도장 "합격·불합격" `.stamp-word` | 제목체 132 | Hero (7장 15) |
| 도장 아래 한 줄 `.stamp-cap` | 숫자 26 | Code |
| 토스트 (시안 전용) | 제목체 40 | Heading |
| 카드 제목 "클립보드" `.sheet h1` | 제목체 64 | Title |
| 카드 부제 `.docno` | 숫자 24 | Code |
| 칸 머리 "장비 사용 방법" `.howbox > b` | 본문 700 24 | CaptionStrong |
| 실험실 꼬리표 `.lab-tag` | 제목체 36 | Label |
| 장비 이름 `.how-eq` | 본문 700 28 | BodyStrong |
| 확인할 것 `.how-what` | 제목체 38 | Heading |
| 손동작 설명 `.how-hand` · 사기 전 설명 | 본문 500 28 · 400 28 | Body |
| 횟수 한 줄 `.how-count` | 본문 24 | Caption |
| 한 줄 안내 `.fine` | 본문 22 | Caption |
| 카드 버튼 `.sheet-btn` | 본문 700 38 | BodyStrong |

## 4. 넓히거나 줄 바꾼 곳

글자를 줄인 곳은 없다. 역할 크기로 바꾼 뒤 넘치거나 끊긴 곳만 칸 쪽에서 고쳤다(색·문구·칸 배치는 그대로).

| 파일 · 자리 | 문제 | 고친 것 |
|---|---|---|
| P02 머리 (예정가격·합격기준) | "27,600,000 / 원", "압축강도 24 MPa 이 / 상" 으로 끊김 | 예정가격 칸을 금액 폭(`auto`, 줄 바꿈 없음)으로, 품명·합격기준은 띄어쓰기에서만 줄 바꿈(`word-break: keep-all`) → "압축강도 24 MPa / 이상" |
| P02 업체 이름 줄 | 티몬 몬소리체 윗부분이 넘김 칸 위 끝에 잘림 (B안이 이 줄의 위 여백을 0 으로 덮고 있었다) | 업체 이름 줄 위 여백 7px (원래 `.r-head` 값) |
| P03 변화 칸 셋 | "−195,000원"(NumberLarge 44)이 가운데 칸을 넘어 경고 칸과 겹침 | 같은 폭 세 칸 → 내용 폭에 맞춰 나눔(`auto auto auto`) |
| S04 장비 칸 이름 | "낙하 시험 / 대" 로 끊김 | 띄어쓰기에서만 줄 바꿈 → "낙하 / 시험대" |
| S05 공문 제목 | Title 64 로 두 줄이 되며 "통 / 지" 로 끊김 | 띄어쓰기에서만 줄 바꿈 → "인사위원회 회부 결과 / 통지" |
| S05 직인 | 작은 도장 역할(Label 32)의 "인사위 / 원회인" 이 86px 칸을 넘침 | 직인 86×86 → 124×124, 서명 오른쪽 여백 104 → 142 |
| em 으로 잰 폭 넷 | 옛 상위 글자 크기(종이 27px 등)를 따르던 폭이 역할로 바꾸며 달라짐 | 같은 폭의 px 로 고정: R01 칸 이름 열 5.4em → 194px · P03/P04 품목·업체 이름 열 3em → 81px · S03 일보 오림 왼쪽 1.6em → 42px · S05 사유 표 머리 3.6em → 93px(Label 32 "사유"가 들어가는 폭) |
| R03-R04 | 고칠 곳 없음 — 17개 상태 모두 넘침·넘김 없음. 큰 버튼 글자는 전부터 띄어쓰기에서 두 줄("누르고 있으면 / 당기기") | — |

**넘겨 읽어야 하는 곳** (찍기 모드 1920×1080, 도구 출력 "넘겨 읽는 칸"): P02 모든 상태 150px(AI 분석기 쓴 뒤 180px) · P03 감사 지적 경고 3회 11px · S02 사고 1건 258px · 사고 2건 43px · 경고 3회 221px · S03 상점으로 241px · 엔딩으로 311px · 인사위원회로 416px · S04 돈 모자람·이미 보유 61px · 준비 중 64px · S05 셋 다 87px. 나머지(R01 전부, P01·P04 전부, P03 나머지, S02 좋은 소식, S04 살 수 있음·낙하·내열 열림, S06 전부)는 넘김 없음. 전에 "넘김 없음"이던 P03 과, 4판에서 함정 체크리스트까지 보이던 P02 가 달라졌다(7장 5·6).

## 5. 겹쳐 보기 도구

`Prototypes/tools/ui-compare/` — `compare.ps1`, `README.md`(통합이 쓰는 순서·화면 id), `REVIEW_PROMPT.md`.

```powershell
& Prototypes/tools/ui-compare/compare.ps1 -Html Prototypes/screens/P01-P04_popups.html -Shot P02 -State after-pick -Unity C:/caps/p02.png
& Prototypes/tools/ui-compare/compare.ps1 -Html Prototypes/screens/R01_office.html -Shot R01 -HtmlOnly
```

- **더 설치하지 않는다**: Windows PowerShell 5.1 + Edge 헤드리스. Edge 는 DevTools 프로토콜(웹소켓, .NET `ClientWebSocket`)로 몬다 — 시안을 열고 `data-ready` 를 기다린 뒤 1920×1080(배율 1)로 찍는다. 그림 처리(크기 맞춤·나란히·겹침·차이)는 `System.Drawing` + `Add-Type` C# 작은 클래스(픽셀 차이는 PowerShell 반복으로는 너무 느리다)
- **로컬 제목 글꼴**: file 주소의 시안이 저장소의 otf 를 상대 경로로 읽도록, 도구가 띄우는 Edge 임시 프로필(`$env:TEMP\ui-compare\edge-profile`, 다시 쓴다)에 `--allow-file-access-from-files` 를 준다. HTTP 서버를 띄우지 않아도 된다. 출력에 실제 쓰인 제목 글꼴을 적고, 로컬 글꼴이 아니면 경고한다
- **시안 쪽 점검** (출력 위쪽): 제목 글꼴 · 역할 클래스 없는 글자 · 칸을 넘친 글자(자기 글자 영역을 그 요소와 바깥 칸들의 테두리 안쪽과 비교 — 절대 위치·기울인 요소와 넘김 칸에서 멈춘다) · 넘겨 읽는 칸과 길이 · 페이지 오류
- **게임 캡처**: 16:9 가 아니면 멈춘다. 1920×1080 이 아니면 맞춘다(정수배면 도트가 번지지 않게 가장 가까운 픽셀)
- **그림 셋**: `<화면>[_<상태>]_side.png`(왼쪽 시안 · 오른쪽 게임, 아래 48px 이름 띠 — 좌표는 띠 위 그대로), `_overlay.png`(시안 위에 게임 50%), `_diff.png`(같은 곳은 시안을 흐리게 깐 어두운 바탕, 채널 차이 32 넘는 곳은 밝은 노랑~흰색 + 다른 픽셀 비율). 시안만 찍은 `_html.png` 도 남긴다. 기본 폴더 `$env:TEMP\ui-compare` (저장소 밖)
- `compare.ps1` 은 UTF-8 BOM 으로 저장했다(Windows PowerShell 5.1 이 한글을 읽게)

### 5.1 시험 결과

그림은 이 PC 의 `C:\Users\User\AppData\Local\Temp\ui-compare\` 에 있다(저장소에 넣지 않았다).

| 시험 | 결과 |
|---|---|
| `-HtmlOnly` — 세 파일의 모든 화면·상태 44개 (R01 9 · P01~P04 17 · S02~S06 18) | 44개 모두 제목 글꼴 TmonMonsori(로컬), 역할 클래스 없는 글자 0, 칸을 넘친 글자 0, 페이지 오류 0. 한 화면 6초 안팎. 그림 `<화면>_<상태>_html.png` (예 `P02_after-pick_html.png`) |
| `-HtmlOnly` — `R03-R04_labs.html` 17개 (R03 8 · R04 7 · T02 · T03) | 17개 모두 TmonMonsori, 역할 없는 글자 0, 넘침 0, 넘김 없음, 페이지 오류 0. 시험 중(제어반)·결과(도장)·클립보드 카드를 그림으로 봤다 — `R03_testing_html.png`·`R04_testing_html.png`·`R03_result-crack_html.png` 등 |
| 시안 캡처를 오른쪽 6px·아래 4px 옮긴 그림을 게임 자리에 (P02 after-pick) | 다른 픽셀 15.4%. 겹침 그림에 모든 윤곽·글자가 두 겹으로, 차이 그림에 밝은 테두리로 어긋남이 보인다 — `P02_after-pick_overlay.png`·`_diff.png`·`_side.png` |
| 같은 그림을 960×540 으로 줄여 넣음 | "960×540 → 1920×1080 으로 맞춤", 다른 픽셀 17.8% — `half\P02_after-pick_*.png` |
| 시안 캡처 그대로 넣음 | 다른 픽셀 0.0% — `same\P02_after-pick_*.png` |
| 1920×1200(16:10) 넣음 | "게임 캡처가 16:9 가 아니다 (1920×1200)…" 로 멈춤 |
| 없는 상태 id (`-State picked`) | "시안 찍기 모드 오류: 없는 화면·상태: p02 · picked" 로 멈춤 |
| 넘침 검사 음성 시험 — P03 변화 칸 고친 규칙을 뺀 사본(스크래치) | "칸을 넘친 글자: 1 — dd.t-number-lg.down "−195,000원" → div 밖으로 +19×0px" 를 잡음. 사본이 저장소 밖이라 제목 글꼴은 Do Hyeon 으로 나오고 경고를 냈다(로컬 글꼴 확인도 동작) |

### 5.2 내장 브라우저 확인 (요청서 4장 2)

- 보통 모드: 네 시안을 내장 브라우저에서 열어 화면에 보이는 글자의 역할 클래스를 확인했다(없는 글자 0). 내장 브라우저는 파일을 data: 사본으로 열어 상대 경로 글꼴을 못 읽는다 — 제목이 Do Hyeon 으로 보이는 게시본과 같은 조건이다
- 폰 가로 844×390: 네 시안 모두 문서 폭 = 창 폭 844(가로 스크롤 없음), 시안 보기 도구는 접힌 채 시작, 1920 틀은 정수배로 가운데. P02 업체 선정서 · S03 하루 정산(인사위원회로) · R01 결과 · R03 시험 중 장면을 찍어 깨지지 않음을 봤다
- 찍기 모드(`?shot=`)는 data: 사본에 주소 매개변수를 붙일 수 없어 내장 브라우저 대신 도구의 Edge 헤드리스로 61개 상태를 모두 보고, 주요 화면(R01 · P02 · P03 · S02 · S03 · S04 · S05 · S06 · R03·R04 시험 중 · R03 결과)은 그림을 직접 열어 봤다

## 6. 게시본

기존 아티팩트를 `list` 로 찾아 `read` 하고, 게시본이 저장소 원본(`origin/main`)과 같은지(다른 줄 0) 확인한 뒤 같은 링크로 다시 게시했다. 제목 글꼴 파일은 올리지 않았다 — 게시본의 제목은 Do Hyeon 이다.

| 시안 | 링크 | 공유 |
|---|---|---|
| 사무실 시안 R01 | https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT | 링크가 있는 누구나 |
| 펼침 창 넷 시안 | https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid | **비공개** — 디자이너가 보려면 소유자가 페이지의 공유 메뉴에서 공유해야 한다 |
| 하루 앞뒤 화면 시안 | https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26 | **비공개** — 위와 같다 |
| 낙하실·내열실 시안 | https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi | **비공개** — 위와 같다 |

## 7. 브레인이 정할 것

1. **제목 패의 역할** — 표의 Heading "쓰는 곳"에 "제목 패"가 있어 `.plaque` 를 Heading(46)으로 했다. 그런데 Title 의 예 "구매요청서, 하루 정산, 상점" 은 지금 시안에서 바로 그 제목 패 글자다. Title(64)로 정하면 제목 패가 커지고 상자 위 여백(54px)을 넓혀야 한다. 게임(T-042)과 같은 쪽으로 정해 Screens 7.1 의 예를 고쳐 주기 바란다. 바꾸면 `.plaque` 의 클래스 한 단어다
2. **버튼 글자** — 문서 아래 버튼(닫기·확인·업무 시작…)과 시험 제어반 버튼(▲▼·그만두기, R03 의 노란 큰 버튼 "누르고 있으면 당기기"까지)을 모두 "보통 버튼 글자 = BodyStrong" 으로 했다. 지금 시안에는 제목체로 쓴 버튼이 없고 게임 `UiKit.Button` 도 본문 굵게라, 표의 "큰 버튼 글자 = Heading" 이 가리키는 곳을 찾지 못했다. 버튼 글자가 30~40 → 26 으로 작아졌다. 노란 큰 버튼만 Heading 으로 할지
3. **R01 안내 문구** ("압착실로 가세요") — 역할 표에 자리가 없어 크기·글꼴이 가장 가까운 Heading(제목체 46, 전 44)으로 했다. 표의 Caption "안내" 로 읽으면 본문체 21 이 된다
4. **S03 일차도 Hero(120)** — 표는 "아침 브리핑의 일차"만 적었지만 S03 머리의 일차도 같은 요소라 Hero 로 했다. 머리가 약 50px 높아져 S03 넘김이 늘었다. S03 만 Title 로 할지
5. **P02 이름 띠(B안)** — 사용자 4판 "이름 띠를 더 얇게(글자 17)" 였는데 가장 작은 역할이 Caption 21 이라 띠가 약 21 → 29px 로 두꺼워졌다. 업체 칸 값·숫자도 커져 표가 약 80px 길어졌고, 4판에서 넘기지 않아도 보이던 함정 체크리스트가 이제 넘겨야 보인다(넘김 150px). 작은 띠용 역할을 더할지, 표 배치를 바꿀지
6. **P03 감사 지적·경고 3회** — 정책 카드 아랫줄이 11px 넘겨야 보인다(전 "넘김 없음")
7. **P02 머리 품명·합격기준 값** — 전에 제목체 31 이라 Label(32)로 했다. 값이니 BodyStrong(본문 굵게)으로 할지
8. **신문 가상 표기** (`.mast-meta`) — 숫자 글꼴 18 이었지만 한글 문장이라 Caption(본문 21)으로 했다
9. **자간(letter-spacing)** — 역할 표에 없는 자간이 R01 3곳 · 펼침 창 8곳 · 하루 화면 8곳에 남아 있다(칸 띠 0.06em, 제목 패 0.04em, 신문 제호 0.08em 등). 게임의 legacy `Text` 에는 자간이 없어 겹쳐 보기에서 글자 폭이 어긋난다. 시안에서 뺄지, 역할 표에 넣을지
10. **줄 바꿈 규칙** — 시안 네 곳(P02 머리 값·S04 장비 칸 이름·S05 공문 제목)에 "띄어쓰기에서만 줄 바꿈"을 넣었다. 게임의 한글 줄 바꿈이 다르면 겹쳐 보기에서 줄 바뀐 자리가 다르게 나온다 — T-042 와 같은 규칙으로 맞출지
11. **상하 가운데** — 시안 CSS 는 글꼴 줄 상자 그대로 그려 티몬 몬소리체가 칸 띠 안에서 조금 위로 붙어 보인다. 게임은 `UiKit` 이 가운데 맞춤 글자를 보정한다(T-042). 이 몇 px 를 겹쳐 보기의 "의도한 차이"로 둘지, 시안 쪽을 맞출지
12. **DotGothic16 의 쉼표·띄어쓰기 폭** — 금액이 "27, 600, 000원" 처럼 쉼표 뒤가 넓게 보이고, 숫자 역할 안의 한글 문구("준비 중"·"남은 시험 1/2회")도 띄어쓰기가 넓다. 게임도 같은 글꼴이면 같게 나온다 — 이 모양을 받아들일지
13. **R03-R04 제어반 머리** ("낙하 시험", 본문 굵게 36) — 칸 머리로 보고 Label(제목체 32)로 했다. 본문체를 지키려면 BodyStrong(26). T01 압착 제어반과 같은 쪽으로 정해야 한다
14. **제어반 큰 읽기 값** (높이 cm · 가열 초, 숫자 84) — 숫자 역할 중 가장 큰 NumberLarge 가 44 라 절반 크기가 됐다. 시험 중 가장 눈이 가는 값이라, 큰 숫자 역할(예 84)을 표에 더할지
15. **실험실 시험 도장** ("합격·불합격", 제목체 132) — 크기가 가장 가까운 Hero(120)로 했다. 표의 "판정 낱말·도장 = Heading(46)" 으로 읽으면 크게 작아진다

담당 밖 파일을 고쳐야 할 일은 없었다.
