# 조달청 AI 게임 공모전 (jodalcheong)

「2026 조달청 AI 게임·콘텐츠 공모전」 AI 게임 부문 출품작 저장소다. 개발자와 디자이너 두 사람이 이 저장소를 함께 쓰고, 둘 다 Claude Code 를 쓴다. 이 파일은 두 사람의 Claude 가 함께 따르는 규칙이다.

**개발 PC 의 세션은 맨 아래 "하네스 바인딩" 장도 따른다** (2026-10-29 부터 `.claude/guard.json`). 디자이너 Mac 에는 하네스가 없고, 디자이너는 그 장을 따르지 않는다.

- 사용자에게는 한국어로 답한다.
- **세션을 시작하면 `git config user.email` 로 사용자의 역할(개발/디자인)을 확인하고, `Docs/PRD.md` 5장의 자기 역할 범위 안에서만 일한다.** 역할·범위·요구사항·일정의 정본이 PRD 다.
- 작업 보드: `Docs/Tasks.md` — 작업을 잡으면 상태를 바꾸고, 범위 밖 일은 직접 하지 않고 상대 담당으로 줄을 추가한다.
- 일정표: `Docs/Schedule.md` — 단계별 기한과 주별 계획. 기한의 정본은 PRD 7장이다.
- 역할별 권한 설정: `Docs/Setup/` — 각자 자기 역할 파일을 `.claude/settings.local.json` 으로 복사해 쓴다. 권한 설정에 막히면 다른 명령·스크립트로 우회하지 않고, 멈춰서 막힌 내용을 사용자에게 알린다.
- 공모 요강 요약과 2026년 조달청 업무계획 핵심: `Docs/Contest.md` (접수 마감 2026-11-22)
- 게임 설계: `Docs/Design/GameDesign.md` — 확정·초기값·⚠ 확인 필요를 나눠 적는다. 미확정 항목을 확정처럼 다루지 않는다.
- 화면·아트 스타일·손맛 연출: `Docs/Art/ArtDirection.md` (디자인 담당)
- 생성형 AI 사용 기록: `Docs/AI-Usage.md` — 참가신청서의 "AI 활용 내용" 칸에 그대로 쓰므로, AI 로 무언가 만들 때마다 한 줄 남긴다.
- 외부 에셋 출처: `Docs/Credits.md` — 외부 그림·음원·폰트를 넣으면 바로 적는다.

## 폴더와 담당

| 폴더 | 내용 | 담당 |
|---|---|---|
| `Docs/` | 기획서·스펙·회의록 (md) | 둘 다. 문서 맨 위에 담당자를 적는다 |
| `Docs/References/` | 공모 요강 PDF, 업무계획 원본(hwpx), 추출 텍스트(`extracted/`) | 읽기 전용 |
| `Art/Source/` | 원본 파일 (PSD·Aseprite 등, Git LFS) | 디자이너 |
| `Game/` | Unity 프로젝트 | 개발자 |
| `Game/Assets/Art/` | 게임에 들어가는 도트 스프라이트·UI 그림 등 | 디자이너가 추가, `.meta` 는 개발자 쪽 Unity 가 만든다 |
| `Prototypes/` | 브라우저로 여는 HTML 시안·시제품 | 둘 다 |

- 자기 담당이 아닌 폴더의 파일은 고치지 않는다. 고칠 일이 생기면 무엇을 왜 바꿔야 하는지 사용자에게 알려 상대에게 전하게 한다.
- 씬(`.unity`)과 프리팹(`.prefab`)은 개발자만 만진다. 텍스트로 열어 고치지 않는다.
- `Game/Assets/Art/` 의 그림을 바꿀 때는 같은 파일명으로 덮어쓴다. 이름 변경·삭제는 개발자에게 맡긴다 (`.meta` 짝이 깨진다).
- 같은 md 문서를 둘이 동시에 고치지 않는다. 담당자가 아닌 문서는 고치기 전에 사용자에게 확인한다.

## Unity 프로젝트

- 위치는 `Game/` 이다. Unity Hub 에서 저장 위치를 저장소 루트로, 프로젝트 이름을 `Game` 으로 만든다.
- 2D 도트 사이드뷰, URP. Unity 6000.0.66f2 (Unity 6.0 LTS), URP 17.0.4. 프로젝트는 Universal 3D 템플릿으로 만들었으므로 URP 2D 렌더러로 바꿔 쓴다. 버전을 올릴 때는 두 사람이 같이 올린다.
- 기준 해상도 320×180 을 Pixel Perfect Camera 로 정수배 확대한다 (1080p 에서 6배). 스프라이트는 이 해상도의 실제 픽셀 크기로 그리고, 임포트는 Filter Mode Point·압축 없음으로 한다.
- 화면의 기준은 `Prototypes/press-test-lab-2d.html` 이다. 도트 직원이 플레이어 입력을 연기하되, 입력에 대한 반응은 즉시 일어나고 직원 동작은 그 뒤를 따라온다.
- `Game/Assets/Art/` 아래 폴더 구성과 파일 이름 규칙은 PRD 6장을 따른다.
- 화면은 가로만 지원한다. 기준은 16:9 (1920×1080, 도트 320×180)이고, 비율이 다른 화면도 검은 여백 없이 꽉 채운다 — 폰 가로처럼 더 긴 화면은 방을 옆으로 더 보여 준다. 누르는 UI 는 가운데 320×180 안에 둔다. 세로 화면은 만들지 않는다.
- 빌드는 두 가지다.
  - **Windows exe**: 공모전 제출용. 심사는 이 빌드로 한다.
  - **Web**: 모바일·홍보용. 웹에 올려 링크·QR로 나눠 준다. 파일을 더블클릭해서는 실행되지 않으므로 반드시 웹 서버에 올려 확인한다.
- 모든 조작은 손가락 하나(누르기·끌기·문지르기)로 할 수 있어야 한다. 마우스와 터치를 같은 입력 코드로 처리하고, 키보드 단축키는 보조로만 둔다. 버튼은 손가락 크기로 크게 만든다.
- 웹 빌드에서 돌아가야 하므로 HDRP·VFX Graph·실시간 GI 는 쓰지 않는다. 입자는 Particle System(Shuriken)으로 만든다. 장면은 폰 브라우저에서 돌아갈 만큼 가볍게 유지한다.

## Git

- **디자이너**: 작업을 시작하기 전에 `git pull --rebase`, 끝나면 바로 `main` 에 커밋·푸시한다. 변경을 오래 쥐고 있지 않는다.
- **개발(이 PC)**: `main` 에 직접 커밋·푸시하지 않는다(훅이 막는다). 브랜치에서 작업하고 PR 로 올린다. 자세한 것은 "하네스 바인딩" 장.
- 커밋 메시지 첫 줄은 `[Feat]`·`[Fix]`·`[Refactor]`·`[Docs]`·`[Design]` 중 하나와 한글 요약. 그림·연출은 `[Design]`.
- 큰 원본 파일(PSD·영상 등)은 `.gitattributes` 에 따라 Git LFS 로 올라간다. 100MB 가 넘는 파일은 GitHub 가 거부한다.
- 푸시가 거부되면 강제 푸시하지 않는다. `git pull --rebase` 뒤 다시 푸시하고, 충돌이 나면 상대 변경을 지우지 말고 사용자에게 알린다.

## 기획 원칙

- 재미(조작·판단·긴장)를 먼저 설계한다. 감성을 자극하는 카피나 감동 연출로 점수를 노리지 않는다.
- 조달청 정책은 설명문이 아니라 게임 규칙으로 녹인다. 근거는 `Docs/References/` 의 2026년 업무계획이다.
- 게임 속 수치·업체명·규격은 실제 값을 확인하기 전까지 예시 값임을 표시한다.

---

## 하네스 바인딩 (개발 PC, 2026-10-29 부터)

세션 운영 규칙(역할·워크플로·Git·훅)의 정본은 사용자 홈 `~/.claude/CLAUDE.md` 다(정본은 하네스 저장소 `home/CLAUDE.md` — `github.com/yoonee123/claude-harness`, 로컬 `C:/Unity/Workspace/claude-harness`). 이 장에는 **그 규약이 이 프로젝트에서 가리키는 값**만 적는다. 규칙을 고치려면 하네스 저장소를, 경로·이름·담당을 고치려면 이 장을 고친다.

**디자이너는 이 장을 따르지 않는다** (2026-10-29 사용자 결정). 디자이너 Mac 에는 하네스가 없고, 디자이너는 지금처럼 `main` 에 직접 올린다. 이 장은 개발 PC 의 세션(브레인·S2·S3·통합)만 따른다.

### H1. 저장소

- `github.com/yoonee123/jodalcheong` (**비공개**), 기본 브랜치 `main`, 소유자 정서윤(`yoonee123`). 협업자 `SY-L0315`(디자인, write)
- 룰셋·브랜치 보호 없음 → 머지에 `--admin` 을 붙이지 않는다
- gh CLI 계정 `yoonee123` 로그인됨
- 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 은 **통합 세션과 Unity 에디터의 것**이다. 브레인은 `EnterWorktree` 워크트리에서 문서를 고친다

### H2. 담당 폴더

| 폴더 | 누가 바꾸나 |
|---|---|
| `Game/Assets/Scripts/` (`Editor/` 포함) | 명세나 통합 지시서를 받은 S2·통합 |
| `Game/Assets/Scenes/`, 씬·프리팹·인스펙터 연결 | 통합 (에디터·MCP 로, 또는 씬을 만드는 에디터 메뉴로) |
| `Game/Packages/`, `Game/ProjectSettings/` | 통합 지시서에 적힌 경우의 통합(에디터로), 또는 사용자 |
| `Game/Assets/Art/`, `Art/Source/`, `Docs/Art/` | **디자이너.** 개발 쪽은 임포트 설정·`.meta`·폴더 정리만(에디터로, PRD 5.3) |
| `Docs/`(위 디자인 문서 제외), `CLAUDE.md`, `Prototypes/` | 브레인 (`Docs/Reviews/` 는 S2·S3·통합도) |
| `Prototypes/screens/` | 디자인 시안 S2 (브레인의 디자인 요청서를 받은 것, H6) |
| `Docs/Tasks.md`·`AI-Usage.md`·`Credits.md` | 개발 쪽 줄은 브레인(통합·S2 는 지시받은 줄만), 디자인 쪽 줄은 디자이너 |

### H3. 역할별 편집 허용 경로

| 역할 | 편집 가능 | 강제 |
|---|---|---|
| 브레인 | `Docs/`(디자인 문서 제외), `CLAUDE.md`, `Prototypes/` | 규약 |
| S2 | 명세 `## 2. 편집 허용 경로` 목록 + `Docs/Reviews/` | 규약 |
| S2 (디자인 시안) | 디자인 요청서의 `## 편집 허용` 목록(`Prototypes/screens/` 안) + `Docs/Reviews/` | 규약 |
| S3 | `Docs/Reviews/` | 규약 |
| 통합 | 통합 지시서의 `## 편집 허용` 목록 + 씬(에디터로) | 규약 |

**기계가 막는 것** (역할과 무관): 디자이너 폴더·`Docs/References/`·씬·프리팹·`.meta` 의 텍스트 편집 — 개발 역할 로컬 설정(`Docs/Setup/claude-settings.dev.json` → `.claude/settings.local.json`). 파괴적 git 등 — `~/.claude/settings.json`. `main` 커밋·푸시와 `merge_deny` 경로가 섞인 PR 머지 — 훅 `git_guard.py`. 명세가 있는 작업의 검증 전 머지 — 훅 `task_guard.py`. 개발 역할 로컬 설정은 git 에 올라가지 않아 **워크트리에는 없다** — 워크트리 세션(S2·브레인)은 디자이너 폴더 금지를 규약으로 지킨다.

### H4. Claude 머지 허용 범위 (홈 규약 6장 보충)

- 채팅에서 사용자가 "머지" 라고 승인한 뒤: `gh pr merge <번호> --merge --delete-branch` (**`--admin` 없음**)
- `Docs/`·`CLAUDE.md`·`Prototypes/` 만 바꾸는 `docs/*` PR(브랜치·제목에 작업 id 없음)은 승인 없이 즉시 머지할 수 있다
- `.claude/`·`.gitignore`·`Game/Packages/`·`Game/ProjectSettings/`·`Game/Assets/Art/`·`Art/Source/`·`Docs/Art/` 가 섞인 PR 은 **사용자가 직접 머지**한다(`.claude/guard.json` 의 `merge_deny`)
- 디자이너가 `main` 에 직접 올린 커밋과 PR 이 부딪치면 디자이너 변경을 지우지 않고 사용자에게 알린다

### H5. 문서 어디를 읽나

**진행 상태 문서 = `Docs/Tasks.md`**(작업 보드 — 무엇이 끝났고 무엇이 남았는지)와 **`Docs/Schedule.md`**(일정). 개발 쪽 줄은 브레인만 고친다(홈 규약 1장·4장 6단계). 브레인 인계서(`Docs/Handoff/`)는 세션 표와 다음 할 일만 적는다.

| 알고 싶은 것 | 문서 |
|---|---|
| 역할·범위·요구사항·일정 | `Docs/PRD.md` |
| 게임 규칙·시스템·수치 | `Docs/Design/GameDesign.md` |
| 화면 목록·화면별 스토리·순서도 | `Docs/Design/Screens.md` |
| 디자이너에게 요청한 그림 | `Docs/Design/ArtRequests.md` |
| 아트 방향·손맛 연출 (디자인 담당) | `Docs/Art/ArtDirection.md` |
| 작업 보드·일정 | `Docs/Tasks.md`, `Docs/Schedule.md` |
| 공모 요강·업무계획 요약 | `Docs/Contest.md` |
| 작업 명세 (S2 입력, H6 의 큰 작업만) | `Docs/Specs/` |
| 디자인 시안 요청 (디자인 시안 S2 입력) | `Docs/Design/Briefs/` |
| 화면별 임시 디자인 시안 (통합의 기준 그림) | `Prototypes/screens/` |
| 통합 지시 (통합 세션 입력) | `Docs/Integration/` |
| 검증·구현·통합 보고 | `Docs/Reviews/` |
| 브레인 세션 인계 | `Docs/Handoff/` (최신 파일부터) |
| 하네스 사용법·설계 | 하네스 저장소 `Docs/Harness/Harness_Guide.md`, `Harness_Thin.md` |

### H6. 작업 id 와 가벼운 운영 (2026-10-29 사용자 결정)

- 작업 id 는 **작업 보드 번호 `T-<번호>`** 를 그대로 쓴다. 새 작업은 `Docs/Tasks.md` 맨 아래에 다음 번호로 더한다
- **명세(`Docs/Specs/T-<번호>_<주제>.md`, front matter)는 S3 검증을 거칠 작업에만 쓴다.** 명세가 있는 작업은 훅 `task_guard.py` 가 검증(VERIFIED) 전 머지를 막는다
- **명세 없는 작업**(작은 기능·시제품·문서·설정)은 S3 없이 간다. 통합이 컴파일·Play Mode·콘솔을 확인하고 사용자 승인으로 머지한다. 홈 규약 4장 "단계 건너뛰기 금지"에 대한 이 저장소의 예외다 — 마감(11/22)과 2인 규모 때문에 사용자가 정했다. 어느 작업에 명세를 쓸지는 브레인이 정하고 사용자에게 알린다
- Jira 는 쓰지 않는다 → 홈 규약 4장 5단계(Jira 반영)는 "해당 없음"
- **디자인 시안 순환 (2026-10-29 사용자 결정).** 디자이너 그림이 오기 전까지 화면은 아티팩트 "조달 압축시험실 2D"(`Prototypes/press-test-lab-2d.html`)의 그림체로 만든다. 디자이너가 나머지 화면을 디자인할 때 바탕으로 보게 하려는 것이다
  1. 통합이 한 묶음을 만드는 동안 브레인이 다음 묶음의 **디자인 요청서**(`Docs/Design/Briefs/<날짜>_<주제>.md`)를 쓰고, 디자인 시안 S2 칩(제목 `[S2] 디자인: …`)을 띄운다
  2. 디자인 S2 는 워크트리에서 그 화면들의 **HTML 시안**(`Prototypes/screens/`)을 만들고 아티팩트로 게시해 링크를 보고한다. 명세·`task_guard` 없이, S3 없이 간다. PR 은 `docs/*`(작업 id 없음)이고 브레인이 확인하고 머지한다(H4)
  3. 사용자는 시안을 통합의 3층 확인 때 같이 본다(피드백을 한 번에 — 홈 규약 4장 C). 시안 다듬기는 한두 번까지 — 임시 그림이라 디자이너 그림이 덮는다
  4. 통합이 끝나면(사용자 피드백까지) 브레인이 그 시안을 기준 그림으로 다음 통합 지시서를 쓴다. 통합은 시안의 그리기 함수를 `PixelLayer`·`UiKit` 으로 옮긴다
  - 디자인 S2 와 통합 세션은 **묶음마다 새로 연다**(한 세션이 길어지면 요약 뒤 교체해야 한다 — 홈 규약 1장)
  - 디자이너 디자인이 오면 그것이 우선이다. 디자이너가 팔레트·직원 모습·글꼴을 정하면 그 뒤 시안도 따른다

### H7. 검증 도구

- 에디터 연결: MCP for Unity (이 폴더 전용 `UnityMCP`, `http://127.0.0.1:8080/mcp`). 자동 시작이 꺼져 있어 Unity 를 켜면 `Window > MCP for Unity` 에서 Start Server 를 눌러야 하고, 서버가 뜬 뒤 연 세션에서만 도구가 보인다
- 워크트리에는 에디터가 없다. 배치모드 컴파일: `"C:/Program Files/Unity/Hub/Editor/6000.0.66f2/Editor/Unity.exe" -batchmode -quit -nographics -projectPath <워크트리>/Game -logFile <로그>` 뒤 로그에서 `error CS` 검색 (첫 실행은 임포트에 수 분)
- 조작감·화면은 워크트리에서 볼 수 없다 → 통합이 메인 트리 Play Mode 에서 본다
- **2층 도구**(홈 규약 4장 E): 에디터 Play Mode(MCP), 자동 플레이(`Game/Assets/Scripts/PressLab/Dev/AutoPilot.cs`), `ScreenCapture.CaptureScreenshot` (MCP 스크린샷은 Play 중 오류). Play 시험용 `runInBackground` 는 끝나면 되돌린다
- 씬은 텍스트로 고치지 않고 `Tools > 조달 검수 > …` 에디터 메뉴로 다시 만든다

### H8. 의도 확인을 앞당기는 값 (홈 규약 4장)

- **기준 그림(A)**: 사용자가 그리는 Figma 화면설계서 (`https://www.figma.com/design/1UDk6dTBqeYUvAtZYgyNLe`)와 `Docs/Design/Screens.md`. 화면이 바뀌는 작업의 합격 기준은 "이 Figma 화면과 같게". 그림체는 디자인 시안(`Prototypes/screens/`, H6 디자인 시안 순환)과 같게 — 배치는 Figma, 그림체는 시안이다. Figma 프레임이 없는 화면은 시안의 배치를 따른다
- **미리보기(B)**: 통합이 그 브랜치를 메인 트리 에디터에 띄워 사용자가 짧게 플레이한다
- **즉석 조정 대상(D)**: 스타일 값(색·크기·여백·위치), 화면 문구, 명세의 **⚠ 확인 필요** 수치, 인스펙터 값·씬 배치. 규칙 값(⚠ 아닌 것)·로직·새 파일은 안 된다
