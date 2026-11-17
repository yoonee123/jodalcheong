# 통합 보고: 웹 빌드 — itch.io 비공개 페이지 (T-004 · T-031 · T-029)

- 작성: `[통합] 웹 빌드 — itch.io 비공개 (T-004·T-031·T-029)`, 2026-11-13 작업 · 2026-11-17 머지 뒤 마감
- 입력: `Docs/Integration/Integration_2026-11-13_WebBuild.md`
- 대상 PR: [#165](https://github.com/yoonee123/jodalcheong/pull/165) `feat/T-004-web` → 머지 커밋 `daddd9b` (둘째 부모 `5728d5a` = PR head). **사용자가 직접 머지**(`merge_deny` — `Game/ProjectSettings/`)
- 명세 없는 작업(바인딩 H6) — S3 없음, `task_guard` 상태 전이 없음

## 1. 만든 것

| 파일 | 내용 |
|---|---|
| `Game/Assets/Scripts/Editor/WebBuild.cs` (새) | 메뉴 `Tools > 조달 검수 > 빌드: Web (itch.io)`. `WindowsBuild.cs` 와 같은 꼴로 `LabRoomProto` 하나를 WebGL 로 뽑아 `Game/Builds/web/JodalGeomsu/` 와 `Game/Builds/web/JodalGeomsu_Web.zip`(`index.html` 이 ZIP 맨 위)을 만든다. 빌드마다 웹 설정(2장)을 맞추고, Unity 틀의 `index.html` 을 직접 쓴 페이지로 바꾼다 — 캔버스가 창 전체(itch.io 틀 · 폰 가로 · 전체 화면)를 채우고, 불러오는 동안 막대, 실패하면 문구, 콘솔에 `[웹] 첫 로딩 N초`. 빌드가 끝나면(실패해도 `finally`) 활성 빌드 대상을 Windows 로 되돌린다. WebGL 모듈이 없으면 멈추고 알린다 |
| `Game/Assets/Scripts/PressLab/Haptics.cs` (새) | 모바일 웹 진동. `Contact` 10 ms · `Break` 20·30·70 ms · `Slam` 25 ms · `Stamp` 15 ms (⚠ 초기값 — ArtDirection 3.1, 시제품 `vibrate` 와 같은 값). `UNITY_WEBGL && !UNITY_EDITOR` 에서만 jslib 를 부르고, 에디터 · exe 에서는 아무것도 하지 않는다 |
| `Game/Assets/Plugins/WebGL/JodalVibrate.jslib` (새, `.meta` 는 에디터가 만듦 — WebGL 전용으로 들어감) | `navigator.vibrate` 를 부른다. 진동 API 가 없거나(iOS Safari · Firefox) 그 프레임을 아직 누르지 않았으면(`navigator.userActivation`) 조용히 넘어간다 — Chrome 이 누르기 전 진동에 남기는 경고를 미리 막는다. 2층 확인용으로 `window.jodalVibrations` 에 부른 횟수를 센다 |
| `PressTest.cs` · `Room/LabRoomUI.cs` · `Room/RoomUI.Sheets.cs` | 소리 옆에 진동 6곳: 램 접촉 2(밸브 · 옛 레버), 파괴 1, 내려찍기 1, 도장 2(시험 판정 · 요청서 결재) |
| `Game/ProjectSettings/ProjectSettings.asset` (에디터로) | WebGL 세 줄만 — 2장 표 |

## 2. 웹 설정

| 항목 | 전 | 후 | 이유 |
|---|---|---|---|
| WebGL 틀 | Default | **Minimal** | 페이지는 메뉴가 다시 쓴다. Default 의 TemplateData · 아래 막대가 필요 없다 |
| 압축 | Brotli | **Gzip** | Brotli 보다 조금 크지만 빌드가 빠르고, 헤더 없이 받았을 때 브라우저 안에서 푸는 것도 빠르다 |
| Decompression Fallback | 꺼짐 | **켜짐** | itch.io 가 압축 파일에 `Content-Encoding` 을 붙인다는 보장이 없다 → 파일이 `.unityweb` 이 되고 로더가 직접 푼다. 로컬 `http.server`(헤더 없음)에서 이 길로 뜨는 것을 확인 |
| 코드 최적화 | 빌드 시간 우선 (`BuildTimes`) | **실행 속도 우선** (`RuntimeSpeed`) | 폰 브라우저용. `Library` 의 빌드 설정이라 git 에 없다 → 메뉴가 빌드마다 맞춘다(이름으로 찾아 WebGL 모듈 없는 PC 에서도 컴파일된다) |
| 그대로 둔 것 | — | — | 회사 `jodalcheong` · 제품 "조달 검수"(Windows 와 같음, 자리표시), 데이터 캐싱 켜짐, 예외 `ExplicitlyThrownExceptionsOnly`, 메모리 32 MB 시작 · 2048 MB 최대 · 기하 증가, WebGL 2(자동), Linear, IL2CPP · 제거 Minimal, `runInBackground` 꺼짐, 기본 웹 크기 960×600(우리 페이지는 안 씀). Windows Player 설정은 손대지 않음 |

## 3. 빌드 시간 · 크기

- 첫 웹 빌드(에디터 메뉴): 대상 바꾸기 21초 · 빌드 495초 · Windows 로 되돌리기 6초
- 빌드 19.2 MB, **ZIP 18.7 MB** — `JodalGeomsu.wasm.unityweb` 11.9 MB · `.data.unityweb` 7.1 MB · `.framework.js.unityweb` 0.08 MB · `.loader.js` 0.05 MB · `index.html` · `TemplateData/` 아이콘 하나
- **첫 로딩 1.5초** (이 PC, 로컬 서버 — 내려받기가 거의 없는 값). 폰 · itch.io 로딩은 재지 않음
- 크기 줄이기는 하지 않음(지시서 1-2). 100 MB 한참 아래

## 4. 2층 확인 (이 PC — 로컬 서버 `127.0.0.1:8000`, 앱 안 Chromium 브라우저)

| 항목 | 결과 |
|---|---|
| 흐름 | 타이틀 → 시작 → 0일차 연수 끝까지(안전모 낙하 시험 103 cm 합격) → 1일차 아침 브리핑 → 요청서 2건(압착 레미콘 합격 "계약 체결" · 압착 보도블록 파괴 "감사 지적") → 하루 정산 → 상점 → 2일차 → 일시정지 → 소리 끄기 · 켜기 → 처음부터 → 타이틀 |
| 글꼴 | 타이틀 · 대화 · 요청서 · 클립보드 · 판정서 · 정산 모두 파일 글꼴(티몬 몬소리체 · IBM Plex Sans KR · DotGothic16)로 한글이 나온다. OS 글꼴로 빠지는 자리 없음 |
| 끝내기 | 타이틀 · 일시정지 모두 버튼이 없다(`RoomUI.Quittable` 그대로) |
| 소리 | 합성 57 클립 120 ms. 소리 끄기 · 켜기 됨. 이 브라우저 창은 자동 재생을 허용해 오디오가 0.53초에 저절로 켜졌다 — "시작을 누르기 전에는 소리가 없음"(웹 정책)은 이 창으로는 볼 수 없었다. Unity 가 첫 입력에서 오디오를 켜므로 실제 Chrome 에서는 "시작" 뒤에 난다 |
| 입력 — 마우스 | 바닥 눌러 걷기, 팩스 · 탭 · 문 · 클립보드 · 버튼, 감개 "누르고 있으면 당기기"(누름을 1 · 3.4초 유지 — 이벤트를 캔버스에 직접 보냄), 밸브 핸들 원 끌기 0.5 바퀴/초 → "알맞은 속도예요", 기준 통과 · 파괴까지 |
| 입력 — 터치 | 폭 768 미만 창(740×360)으로 폰 흉내(Pixel 8 UA · 배율 2 · 터치 5점) 뒤 다시 열어 터치 이벤트로: 타이틀 소리 버튼 탭(꺼짐 ↔ 켜짐), 팩스 탭으로 걸어가 열기, 맡기 · 닫기 · 압착실 문 · 클립보드 · 선정 · 시험하기 · 밸브 시작 모두 탭, **터치 끌기로 밸브 → 181.2 kN "알맞은 속도"**. 폰 흉내에서는 버튼의 키 표시(Enter)가 사라진다. 내열 ▲▼ 누르고 있기는 이번에 보지 않음. 진짜 폰 터치는 3층 |
| 개발용 코드 | `Dev/AutoPilot.cs` · `TrialBench.cs` 는 `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`, 개발 빌드 꺼짐 → 빌드에 없다 |
| 화면 비율 | 1280×720(배율 1.25 → 1600×900 = 5배) **꽉 참**. 폰 흉내 740×360(배율 2 → 1480×720 = 4배) **꽉 참**. 960×540(→ 1200×675, 3배) 위아래 띠 약 30 px. 800×600(4:3) 위아래 띠. 844×390 을 배율 1.25 로(→ 1055×487, 2배) 사방 띠 — 진짜 폰은 배율 2~3 이라 6배로 채워진다. 남은 문제 1 |
| 브라우저 콘솔 | 65줄 중 **오류 단계 0**. 경고 6(WebGL `INVALID_ENUM: getInternalformatParameter` — Unity 가 형식을 물어볼 때 나는 것), 로그 2("ERROR: Shader Hidden/CoreSRP/CoreCopy · Hidden/Universal/HDRDebugView is not supported" — URP 디버그 셰이더, 화면 영향 없음). 플레이 중 예외 없음 |
| 프레임 | 데스크톱 1280×720 `requestAnimationFrame` 3초 평균 **70.7 fps** — 눈으로도 끊김 없음 |

**웹에서만 나서 고친 것: 없음.** 그래서 첫 빌드가 최종 ZIP 이다(지시서 3장 ④ · ⑥).

## 5. 진동 (T-029 남은 것)

- 브라우저 쪽 횟수(`window.jodalVibrations`)로 확인 — 데스크톱은 떨 장치가 없어 `navigator.vibrate` 가 불려도 떨지 않는다
  - 0일차 낙하 합격: 도장 2(시험 판정 · 판정서)
  - 1일차 압착 합격: 램 접촉 1 + 도장 2
  - 1일차 압착 파괴: 램 접촉 · 파괴 · 내려찍기 · 도장 2 = 5
  - 폰 흉내에서 터치 밸브: 램 접촉 1
- 실제 떨림은 안드로이드 Chrome 3층. iOS Safari 는 API 가 없어 넘어간다(오류 없음)
- itch.io 는 게임을 다른 주소의 iframe 에 넣는다. Chrome 은 다른 주소 iframe 의 진동을 **그 프레임을 사용자가 누른 뒤에만** 허용한다 — 게임은 누르며 하므로 첫 탭 뒤로는 떨 것으로 본다(jslib 가 누르기 전 호출은 거른다)
- 소리 끄기와 따로다. 진동 끄기 버튼은 만들지 않음(지시서 1-2)

## 6. 3층

- 11/13 이 세션 채팅에서 사용자에게 itch.io 올리기 안내(7장)와 "이것만 봐 주세요" 넷(① itch.io 에서 켜지고 꽉 차는지 ② 폰 가로 터치로 0일차 몇 줄 · 압착 밸브 ③ 폰에서 느린지 ④ 안드로이드 진동)을 줬다
- **이 세션은 3층 결과를 받지 못했다.** 사용자가 11/17 PR #165 를 직접 머지했다(브레인이 알림). itch.io 에 올렸는지도 이 세션은 모른다. 값 · 값이 아닌 요청도 받지 않았다 — 즉석 조정 커밋 없음

## 7. itch.io 올리기 안내 (사용자가 한다 — Claude 는 로그인 · 비밀번호 · 올리기를 하지 않음)

1. itch.io 로그인 → 오른쪽 위 계정 메뉴 → **Upload new project**
2. Title: 지금 이름(게임 제목 T-011 이 정해지면 바꾼다)
3. Kind of project: **HTML**
4. Uploads → **Upload files** → `Game/Builds/web/JodalGeomsu_Web.zip` → 그 파일의 **This file will be played in the browser** 켜기
5. Embed options: **Embed in page** · 크기 **1280 × 720**(지시서 예시 960×540 대신 — 화면 배율 100 · 125 · 150 · 200% 모두 정수배라 띠가 없다) · **Mobile friendly** 켜고 Orientation **Landscape** · **Fullscreen button** 켜기 · Automatically start on page load 는 끔
6. Visibility & access: **Restricted**(비밀번호 — 디자이너도 봐야 하므로 Draft 가 아니라 Restricted). 요강의 동일 작품 활용 조항 때문에 공개하지 않는다(`Docs/Contest.md`)
7. Save → 그 페이지에서 한 번 열어 본다
- 페이지 주소 · 비밀번호는 저장소 문서에 적지 않는다

**디자이너에게 보낼 한 줄** (주소 · 비밀번호는 사용자가 따로 전함):

> 웹 빌드 올렸어요 — 주소랑 비밀번호는 따로 보낼게요. Mac 은 Safari 나 Chrome 으로, 폰은 가로로 열어 주세요. 소리는 "시작"을 누른 뒤부터 나요.

## 8. Windows exe (지시서 1-1 의 9)

- 웹 빌드 뒤 `Tools > 조달 검수 > 빌드: Windows exe` 로 다시 뽑음: 21초, 빌드 103.1 MB, ZIP 37.2 MB
- exe 를 켜 12초 둠 → 살아 있음, `Player.log` 에 소리 합성 57 클립 491 ms, 오류 · 예외 없음 → 끔. 웹 설정이 섞이지 않았다

## 9. 머지 · 정리

- 머지: 사용자(11/17). 머지 커밋 `daddd9b` 의 둘째 부모 `5728d5a` = PR head (브레인 · 이 세션 둘 다 확인)
- 머지 뒤 메인 트리: `git switch main` → `git pull --ff-only` → `daddd9b`
- **에디터 확인은 하지 못함**: Unity 는 켜져 있으나 MCP 서버가 꺼져 있었다(포트 8080 닫힘 — 이 세션에서 MCP 끊김). 대신 `git diff 5728d5a daddd9b -- Game/` 이 비어 있음(머지 뒤 게임 폴더 = 컴파일 오류 0 · 2층을 본 PR head 와 같음), 오늘 `Editor.log` 에 `error CS` 0
- 로컬 `feat/T-004-web` 지움. **원격 `feat/T-004-web` 은 남아 있다**(사용자가 `--delete-branch` 없이 머지 — 사용자 몫)
- 커밋하지 않고 메인 트리에 둔 것: `Game/ProjectSettings/TimeManager.asset`(시작 전부터 — Unity 6 가 Fixed Timestep 0.02 를 분수 꼴로 다시 씀, 같은 값), **`Game/Assets/Settings/Mobile_RPAsset.asset`**(웹 빌드가 URP 셰이더 걸러내기 값 7개를 다시 계산 — 지시서 편집 허용 밖, 남은 문제 2), `Prototypes/storyboards/`(사용자 파일). `ProjectSettings.asset` 은 시작 전 줄 끝만 달랐다(값 같음)
- 꺼짐: 로컬 웹 서버, 브라우저 탭(창 크기 흉내도 되돌림), 실행해 본 exe
- 지우지 않음: 메인 트리, `.claude/worktrees/brain-1030`, 칩 워크트리 폴더(앱 몫), `Game/Builds/`(웹 ZIP 그대로 있음), 원격 `feat/T-004-builds` · `docs/harness-binding` · `feat/T-030-art-apply-1` · `feat/T-004-web`
- 보관할 칩 세션 없음(이 통합 하나)

## 10. 남은 문제

1. **정수배가 아닌 창의 위아래 띠** — 게임은 320×180 을 정수배로만 키우고 방 그림은 위아래 10도트까지만 있어, 창의 실제 픽셀이 정수배가 아니면 배경색 띠가 남는다(exe 의 1920×1080 은 해당 없음). 웹에서는 창 크기가 제각각이라 잘 보인다. 선택지 — (a) itch.io 틀 1280×720(설정만, 7장에 반영 — PC 대부분 해결), (b) 페이지가 렌더 배율을 살짝 올려 정수배에 맞춤(띠 없음, 브라우저가 줄여 그려 조금 흐려짐), (c) 방 그림을 위아래로 더 그림(디자인). 브레인 판단
2. **`Mobile_RPAsset.asset` 이 웹 빌드마다 바뀐다** — URP 셰이더 걸러내기 값(주 광원 그림자 · Forward+ · 알파 출력 · SSAO 단계). 그대로 두면 메인 트리에 늘 변경으로 남는다. 커밋할지(다음 통합 지시서의 편집 허용) 브레인 판단
3. 폰 실측(로딩 · fps · 진동 · 터치 손맛)과 itch.io 페이지 확인은 3층 결과가 없다 — 11/17 플레이 테스트(T-024)에서 함께 볼 것
4. 다음 통합 전에 Unity `Window > MCP for Unity` 의 Start Server 가 필요하다(지금 꺼짐)

## 문서 영향

- `Docs/PRD.md` 4.1 "홍보·모바일 빌드" 줄: 웹 빌드 메뉴 · 출력 · 웹 설정 · itch.io 비공개 · 진동 · ZIP 크기 — **이 보고 PR 에서 고침**
- `Docs/PRD.md` 4.2 "Web 지원 브라우저" 줄(11/13 확인한 것 · 띠 · itch.io 1280×720)과 "Web 빌드 크기" 줄(ZIP 18.7 MB · 첫 로딩) — **이 보고 PR 에서 고침**
- `Docs/Design/Screens.md` — 바뀐 사실 없음(끝내기 숨김 · 시작 뒤 소리는 이미 적혀 있다)
- `Docs/AI-Usage.md` — 개발 줄 하나(11/13 웹 빌드) — **이 보고 PR 에서 더함**
- 진행 상태 문서(브레인 몫, 고치지 않음): `Docs/Tasks.md` — T-004 웹 절반 완료(메뉴 · ZIP), T-031 배포 위치 itch.io 비공개로 정함(올리기는 사용자, 확인 전), T-029 진동 넣음(폰 실측 남음). `Docs/Schedule.md` 웹 빌드 줄
