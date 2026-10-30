# 디자인 시안 요청: 시안을 글자 역할로 정리하고, 시안·게임 겹쳐 보기 도구 만들기 (T-043)

담당: 개발 (브레인) · 2026-10-30

- 작성: `[브레인] 조달청 진행 관리 (10-30 인계)`, 2026-10-30
- 받는 세션: 디자인 시안 S2 (`[S2] 디자인: 시안 역할 정리·겹쳐 보기`)
- 대상 브랜치: `docs/ui-compare` (`origin/main` 에서 딴다. 작업 id 를 넣지 않는다)
- 산출물: 정리한 시안 HTML, 도구 폴더 `Prototypes/tools/ui-compare/`, 보고서 `Docs/Reviews/<날짜>_S2_Design_UiCompare.md`, 시안 게시본 갱신
- 명세·`task_guard`·S3 없음 — 루트 `CLAUDE.md` 하네스 바인딩 H6 "디자인 시안 순환"
- 짝 작업: **T-042**(유니티 쪽 — 같은 역할 표로 게임 글자를 바꾼다, 명세 `Docs/Specs/T-042_ui-text-roles.md`). 고치는 파일이 겹치지 않는다
- **언어: 사용자에게 하는 말과 보고서·커밋·PR 은 한국어로 쓴다**

## 1. 왜 · 무엇

사용자 지적(10/30): HTML 시안은 깔끔한데 게임 UI 는 정렬이 틀어지고, 같은 항목인데 글꼴이 다르다. 고칠 때마다 사용자 확인을 한 바퀴씩 더 돈다. 원인은 셋이다 — 게임이 시안과 다른 글꼴(OS 글꼴)을 쓴다, 글자 크기·글꼴을 자리마다 따로 정한다, 정렬을 만든 세션이 눈으로만 본다.

사용자가 정한 방지책 셋 중 이 요청서는 시안 쪽과 셋째를 맡는다.

1. **시안도 글자 역할 표만 쓴다.** 지금 시안 다섯 개에는 글자 크기·글꼴·굵기 조합이 60가지 남짓 흩어져 있다(본문 17~40px, 제목 23~132px). 게임과 같은 역할 표(`Docs/Design/Screens.md` 7.1)로 모은다
2. **같은 화면을 시안과 게임에서 찍어 겹쳐 보는 도구.** 통합이 사용자에게 보이기 전에 정렬·글꼴 차이를 그림으로 잡는다
3. **"다른 눈" 점검 문안.** 통합이 자기 눈 대신 서브에이전트에게 그림만 주고 차이 목록을 받는다

임시 그림이다 — 디자이너 그림이 오면 그것이 덮는다. 오래 다듬지 않는다.

## 2. 할 일

### 2.1 시안을 역할 클래스로 (Screens 7.1)

- **지금 고칠 파일**: `Prototypes/screens/P01-P04_popups.html`, `R01_office.html`, `S02-S06_day.html`
- **나중에 고칠 파일**: `R03-R04_labs.html`, `T01_press_pump.html` — 시험 손동작 시안 S2 가 아직 고칠 수 있어 **브레인이 알리기 전에는 손대지 않는다**(7장 9번)
- 파일마다 CSS 에 역할 클래스 열한 개(`.t-hero` … `.t-code`)를 Screens 7.1 과 같은 값으로 둔다(한 파일 시안 형식이라 같은 블록을 파일마다 넣는다. 블록 위 주석 "정본: Docs/Design/Screens.md 7.1")
- 글자가 있는 요소의 `font-family`·`font-size`·`font-weight`·`line-height` 는 **역할 클래스로만** 정한다. 다른 규칙에서 이 넷을 쓰지 않는다(보고서에 grep 결과)
- **같은 종류는 같은 역할** — 모든 문서 제목은 `.t-title`, 모든 칸 띠 글자는 `.t-label`, 모든 금액·점수는 `.t-number`(칸 안 큰 값은 `.t-number-lg`), 문서 번호는 `.t-code`
- 크기가 바뀌어 칸을 넘치면 **그 글자만 줄이지 않는다**(Screens 7.1). 칸을 넓히거나 줄을 바꾼다. 문구·칸 배치를 바꿔야 하면 하지 말고 보고서 "브레인이 정할 것"에
- 색·맞춤은 지금 그대로

### 2.2 글꼴

- 본문·숫자: 구글 글꼴 링크 그대로(IBM Plex Sans KR **400·700**, DotGothic16) — 게임과 같은 글꼴이다. 500 굵기는 역할 표에 없으니 쓰지 않는다
- 숫자 글꼴에 없는 글자(한글)는 본문 글꼴로 그려지게 `font-family` 목록 뒤에 본문 글꼴을 둔다(게임도 그렇게 한다)
- 제목: `@font-face`(이름 예 `TmonMonsori`)로 저장소의 `Game/Assets/Art/Fonts/font_tmonmonsori.otf` 를 상대 경로로 먼저 쓰고, 없으면 Do Hyeon. **게시본에는 이 글꼴 파일을 올리지 않는다**(라이선스 — Screens 7장 "글꼴" 줄). 게시본은 Do Hyeon 으로 보이면 된다

### 2.3 찍기 모드

- 주소에 `?shot=<화면>&state=<상태>` 가 있으면 시안 도구 줄·설명 없이 그 화면 하나를 **1920×1080 뷰포트에 1:1** 로 그린다(게임 화면과 같은 틀 — 펼침 창은 어두운 바탕 위)
- 화면 id 는 Screens.md 번호(`R01`, `P01`~`P04`, `S02`~`S06`, 나중에 `R03`·`R04`·`T01`). 상태 id 는 지금 상태 버튼을 영문 소문자·하이픈으로(예 `p02&state=after-pick`)
- 글꼴이 다 불러와지면(`document.fonts.ready`) `<html data-ready="1">` 을 붙인다 — 도구가 이것을 기다린다
- 파일 맨 위 주석에 화면·상태 id 목록

### 2.4 겹쳐 보기 도구 `Prototypes/tools/ui-compare/`

- **이 PC 에 더 설치하지 않고 돈다**: Windows PowerShell 5.1(`System.Drawing`) + Microsoft Edge 헤드리스. 파이썬 패키지·npm 을 쓰지 않는다(이 PC 의 파이썬에 PIL 이 없다)
- `compare.ps1 -Html <시안 파일> -Shot <화면> [-State <상태>] -Unity <게임 캡처 png> [-Out <폴더>]`
  1. Edge 헤드리스로 찍기 모드를 1920×1080 PNG 로 찍는다. 로컬 제목 글꼴이 실제로 쓰였는지 확인해 출력에 적는다(file 주소에서 글꼴이 막히면 잠깐 로컬 HTTP 서버를 띄우는 등 — 방법은 S2 가 고른다)
  2. 게임 캡처를 1920×1080 으로 맞춘다. 16:9 가 아니면 멈추고 알린다
  3. 그림 셋: 나란히(왼쪽 시안·오른쪽 게임), 반투명 겹침(50%), 차이(같은 곳은 어둡게, 다른 곳은 밝게). 이름 `<화면>[_<상태>]_side.png`·`_overlay.png`·`_diff.png`
  4. 기본 출력 폴더는 저장소 밖 `$env:TEMP\ui-compare` — 그림을 저장소에 쌓지 않는다
  - `-HtmlOnly` 면 시안만 찍는다
- `README.md` (짧게): 통합이 쓰는 순서 — 게임에서 그 화면을 띄우고 Game 창 1920×1080 에서 `ScreenCapture.CaptureScreenshot`(바인딩 H7) → `compare.ps1` → `REVIEW_PROMPT.md` 로 서브에이전트 점검 → 고침 → 다시 찍기. 화면 id 목록
- `REVIEW_PROMPT.md`: 통합이 서브에이전트에게 **그대로** 주는 점검 문안
  - 서브에이전트가 받는 것: 그 화면의 그림 셋과 Screens 7.1 표뿐(코드·대화·통합의 판단 없이)
  - 볼 것: 위아래·좌우 정렬, 같은 줄 글자의 기준선, 같은 종류 항목의 글꼴·크기가 같은지(역할), 간격·여백, 넘침·잘림·줄 바꿈, 빠지거나 더해진 요소, 색
  - 내는 것: 표 — 화면 · 위치(그림 좌표 어림) · 종류(정렬·글꼴·간격·넘침·빠짐·색) · 차이(px 어림) · 어느 쪽이 다른지. 고칠 방법은 쓰지 않는다. 없으면 "차이 없음"
- 지금 시안 셋으로 실제로 돌려 본다: `-HtmlOnly`, 그리고 시안 캡처를 몇 px 옮긴 그림을 게임 캡처 자리에 넣어 겹침·차이 그림에 어긋남이 보이는지

## 3. 하지 않는 것

- `Game/` 아래 어떤 파일도 고치지 않는다. **Unity 에디터를 조작하지 않는다**(사용자가 요청해도 "에디터는 통합 세션 몫"이라고 답하고 브레인에 넘긴다)
- 칸 배치·문구·색·규칙을 바꾸지 않는다(역할 크기 때문에 생긴 넓힘·줄 바꿈만)
- `R03-R04_labs.html`·`T01_press_pump.html` 은 브레인이 알리기 전에 고치지 않는다
- 글꼴 파일을 저장소·게시본에 넣지 않는다

## 4. 확인과 보고

1. 시작 확인: `git status`, `git worktree list` 로 자기 워크트리를 보고 `git fetch origin` → `git switch -c docs/ui-compare origin/main`
2. 내장 브라우저로 시안 셋을 보통 모드·찍기 모드로 보고, 폰 가로(844×390)에서 가로 스크롤 없이 깨지지 않는지 본다
3. `compare.ps1` 을 2.4 끝처럼 시험한다
4. 게시본 갱신: 기존 아티팩트를 `Artifact` 의 `list` 로 찾아 `read` 한 뒤 같은 링크로 다시 게시한다. 못 찾으면 새로 게시하고 보고서에 적는다
5. 보고서: 파일별 표(요소 · 전 크기·글꼴·굵기 · 역할), 넓히거나 줄 바꾼 곳, 도구 사용법 요약과 시험 결과(그림 경로), 게시 링크, 브레인이 정할 것
6. `Docs/AI-Usage.md` 에 한 줄(날짜 · 개발 · Claude (Claude Code) · 시안 글자 역할 정리와 겹쳐 보기 도구 · `Prototypes/tools/ui-compare/`)
7. 커밋(첫 줄 `[Design] 시안 글자 역할 정리와 겹쳐 보기 도구`) → 푸시 → `gh pr create --base main` → `git switch --detach`. **머지는 브레인이 한다**
8. 끝나면 브레인 세션에 한 줄 메시지(PR 번호, 게시 링크)
9. 나중 단계: 브레인이 "실험실 시안 둘도 하라"고 보내면 새 브랜치 `docs/ui-compare-2` 에서 `R03-R04_labs.html`·`T01_press_pump.html` 을 같은 방식으로 정리하고 찍기 모드를 넣는다

## 5. 편집 허용

- `Prototypes/screens/P01-P04_popups.html`, `R01_office.html`, `S02-S06_day.html`
- `Prototypes/screens/R03-R04_labs.html`, `T01_press_pump.html` — **브레인이 알린 뒤에만**
- `Prototypes/tools/ui-compare/` (새 폴더)
- `Docs/Reviews/<날짜>_S2_Design_UiCompare.md` (신규)
- `Docs/AI-Usage.md` 의 위 한 줄
- 그 밖은 고치지 않는다. 고칠 일이 생기면 파일·줄·이유를 보고서에 적는다

## 6. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`
- `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `origin/main:.claude/…` 처럼 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다(우회하지 않는다)
- 메인 작업 트리(`C:/Unity/Workspace/jodalcheong`)는 통합 세션이 쓰고 있다 — 거기서 git 을 하지 않는다
