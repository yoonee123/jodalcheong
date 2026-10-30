# 통합 지시: UI 글꼴과 글자 역할 표 (T-042)

- 작성: `[브레인] 조달청 진행 관리 (10-30 인계)`, 2026-10-30
- 대상 브랜치: `feat/T-042-ui-text-roles`
- 대상 PR: #66 — **머지할 커밋은 S3 가 검증한 head**(S3 보고서 `Docs/Reviews/<날짜>_S3_T-042_UiTextRoles.md` 와 칩 첫 줄의 40자 해시). 그 해시와 PR head 가 다르면 멈추고 브레인에 보고한다
- 명세: `Docs/Specs/T-042_ui-text-roles.md` — **명세가 있는 작업이라 S3 VERIFIED 뒤에만 머지된다**(훅 `task_guard.py`). 상태 전이는 `INTEGRATION_READY`(착수) · `INTEGRATED`(머지 뒤) 둘뿐, `--role integration`
- 구현 보고: `Docs/Reviews/2026-10-30_S2_T-042_UiTextRoles.md`(1장 화면별 대응표, 1.1 확정값 → 역할, 5장 브레인 결정)
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**
- 앞 묶음: UI 다듬기(T-041, PR #53). 다음 묶음: 낙하실·내열실과 압착 밸브 핸들(`Docs/Integration/Integration_2026-10-30_Labs.md` — 이 통합이 머지된 뒤)

## 1. 무엇을 하나

S2 가 만든 **시안과 같은 글꼴(본문 IBM Plex Sans KR·숫자 DotGothic16, `Game/Assets/Fonts/`)과 `UiKit` 글자 역할 표**를 게임에 들인다. 씬을 메뉴로 다시 만들어 글꼴을 연결하고, 모든 화면을 Play 로 확인하고, 시안과 겹쳐 봐서 **크게 어긋난 것만** 고친다.

**임시 화면이다**(10/30 사용자 결정 — 시안은 디자이너에게 구조를 전하는 용도). 픽셀 단위로 맞추지 않는다(바인딩 H7 "3층 전 겹쳐 보기" — 크게 어긋난 것만, 화면마다 두 회차까지).

### 1-1. 합격 기준

1. 씬 메뉴(`Tools > 조달 검수 > …`)로 방 구조 씬을 다시 만들면 새 글꼴 셋과 제목 글꼴이 `RoomUI` 에 연결된다. 글자가 OS 글꼴(맑은 고딕·Consolas)로 그려지는 곳이 없다
2. 모든 화면이 돈다: R01·R02 방 글자(오른쪽 위 일차·안내 문구·머리 위 [E]·말풍선), P01~P04, S02~S06, T01 제어반, 승진 알림, 상점 — 자동 플레이 1~5일차 한 판과 손으로 몇 화면. 콘솔 에러 0
3. **겹쳐 보기(바인딩 H7)**: 위 화면마다 `Prototypes/tools/ui-compare/compare.ps1` 로 시안 찍기 모드와 나란히·겹침·차이 그림 → 서브에이전트에게 그림과 Screens 7.1 만 주고(`REVIEW_PROMPT.md`) 차이 목록 → **크게 어긋난 것만** 고친다(눈에 띄는 정렬 쏠림, 같은 종류 항목의 글꼴·크기 섞임, 넘침·잘림·겹침, 빠진 요소). 값은 H8 D(별도 커밋), 값이 아닌 것은 모아 브레인에. 화면마다 두 회차까지
   - **의도한 차이**(고치지 않음): 시안은 10/30 PR #64 상태에서 멈췄다 — Screens 7.1 의 10/30 결정(`Tag`, P02 머리 값 `BodyStrong`, S02 제호 `Title` 등, 구현 보고 8장 표)과 T-042 보고서 5장 브레인 결정(P02 입찰가 한 줄, P03 변화 두 줄, S03 직급 칸), 그리고 압착 시안(T01)은 역할 정리가 안 됐다
   - S03 넘김(구현 보고 5장 4)은 여기서 본다 — 1일차부터 넘겨 읽는 길이가 너무 길면 칸 여백·간격(값)으로 줄이고, 칸 배치를 바꿔야 하면 브레인에
4. 웹 빌드 걱정 하나만 본다: 새 글꼴이 **빌드에 포함되는 설정**인지(구현 보고 4.1 근거). 실제 웹 빌드는 T-004·T-031 몫이라 하지 않는다

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scenes/` 의 방 구조 씬 — **에디터 메뉴로 다시 만들어서만**
- `Game/Assets/Scripts/PressLab/**` — **겹쳐 보기에서 나온 값 고침(H8 D)만**, 별도 커밋. 로직·새 파일은 안 된다(필요하면 브레인에)
- `Docs/Reviews/<날짜>_Integration_TextRoles.md` (신규, 통합 보고)
- **문서 영향으로 고칠 정본 문서**: `Docs/Design/Screens.md` 의 7.1(값을 바꿨으면 그 값), 3장 머리 "S02~S06 공통"의 "시안과 다른 점: 글꼴 … 보류" 줄, P01·P02·P03·S03 의 구현 줄(이번에 바뀐 사실). `Docs/AI-Usage.md` 개발 쪽 한 줄은 S2 가 이미 넣었다 — 더하지 않는다
- 그 밖은 고치지 않는다. 특히 `Game/Assets/Fonts/`·`Game/Assets/Art/`·`Game/Packages/`·`Game/ProjectSettings/`·`.claude/`·`.gitignore`, `Docs/Tasks.md`·`Docs/Schedule.md`(브레인만), `Prototypes/`

## 3. 순서

0. **시작할 때**: 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 에서 돈다. `git status` 와 `git worktree list` 로 확인한다. 추적 안 되는 `Prototypes/storyboards/` 와 `.claude/` 안의 `settings.local.json`·`worktrees/` 는 건드리지 않는다. 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. `python C:/Users/User/.claude/hooks/task_guard.py status` 로 T-042 가 VERIFIED 인지 본다(아니면 멈춤) → `set T-042 INTEGRATION_READY --role integration`
2. `git switch main` → `git pull --ff-only` → `git fetch origin` → `git switch feat/T-042-ui-text-roles`(없으면 `git switch -c feat/T-042-ui-text-roles origin/feat/T-042-ui-text-roles`) → HEAD 가 S3 가 검증한 해시인지 본다. **S2 워크트리가 이 브랜치를 잡고 있으면** `git switch` 가 거부된다 — 그때는 브레인에 알려 S2 가 브랜치를 놓게 한다(우회하지 않는다)
3. **에디터에서 씬을 다시 연다**(브랜치를 바꾸면 에디터가 확인 창을 띄우고 멈춘 적이 있다 — 응답이 없으면 사용자에게 에디터 창을 봐 달라고 한다). Unity MCP `set_active_instance` 로 `Game@d6034536075d6fc1`(이름이 다르면 `mcpforunity://instances` 를 보고 고른다). 컴파일 오류 0 확인 → 씬 메뉴로 다시 만들기
4. **2층 확인** — 1-1 의 1·2·4
5. **겹쳐 보기** — 1-1 의 3. 게임은 Game 창 1920×1080 에서 `ScreenCapture.CaptureScreenshot`, 시안은 `compare.ps1`(README). 그림은 저장소 밖(`$env:TEMP\ui-compare`)에 두고 보고서에는 경로만
6. 값 고침이 있으면 별도 커밋(첫 줄 `[Design] 겹쳐 보기 조정값 (T-042)`) → 푸시. **이 커밋은 S3 가 검증한 커밋 뒤에 더해진 것**이라고 보고서에 적는다(규약 4장 D)
7. **3층 — 사용자에게 한 번에 하나만 묻는다**: "글자 크기가 크게 바뀐 곳이 거슬리는지" — 문서 아래 버튼 34 → 26, 말풍선 34 → 26, 시험 결과 도장 150 → 120, S02·S03 일차 72 → 120, P01 내용·합격기준이 사용자 80% 에서 시안 크기로(구현 보고 1.1·5장 9). 거슬린다는 것은 **역할 값**으로 고친다(H8 D — 한 역할을 바꾸면 그 역할을 쓰는 모든 화면이 바뀐다, 고친 뒤 그 화면들을 다시 겹쳐 본다). 정렬·글꼴은 묻지 않는다
8. 검증 결과를 채팅에 보고하고 **사용자의 머지 승인을 기다린다** — 이 세션 채팅에서 사용자가 직접 한 분명한 동의. 승인 뒤 커밋을 더하면 다시 묻는다

## 4. 머지 · 문서 · 정리

1. **머지 전(7단계)**: 브레인에 "T-042 S2(`[S2] UI 글꼴·글자 역할 표 (T-042)`) 보관"을 요청하고 회신을 받는다(보관했다 / 못 했다 — 어느 쪽이든 받으면 진행). S2 가 이미 보관돼 있으면 `list_sessions` 확인이 회신을 대신한다
2. `git switch main` 으로 브랜치를 놓고, `git worktree list` 로 그 브랜치를 잡은 워크트리가 없는지 본 뒤 `gh pr merge 66 --merge --delete-branch` — **`--admin` 을 붙이지 않는다**. 훅에 막히면 우회하지 말고 차단 문구를 브레인에 보고한다(G-merge 로 막히면 사용자에게 직접 머지를 부탁한다). `git pull --ff-only` → `set T-042 INTEGRATED --role integration`
3. **문서 영향**: 보고서 끝 `## 문서 영향` 절, 2장의 정본 문서는 보고서 PR 에서 직접 고친다. 진행 상태 문서는 바뀔 줄만 적는다
4. **정리**: 이 통합이 만든 로컬 브랜치(머지 뒤 남은 것), `feat/T-042-ui-text-roles` 로컬 사본. 칩 워크트리 폴더는 지우지 않는다(앱 몫). 나머지 정리 목록은 다음 묶음(낙하·내열) 지시서에 있다 — 여기서는 하지 않는다
5. **통합 보고 PR**: `git switch -c docs/integration-report-text-roles origin/main` → 커밋·푸시·`gh pr create --base main` → `git switch main`. 작업 id 를 넣지 않는다. **머지는 브레인**
6. 끝나면 브레인에 요약(머지 커밋, 2층 결과, 겹쳐 보기 결과와 고친 것, 콘솔 에러 수, 사용자 확정값, 보고서 PR, 고친 문서, 넘길 것)

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`
- 훅은 명령을 줄 단위로 읽는다. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다. PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다(우회하지 않는다)
- 씬·프리팹·`.meta` 는 텍스트로 열어 고치지 않는다. 씬 내용을 텍스트로 판단하지 않는다
- `runInBackground` 는 시험 뒤 `false` 로. **`InputSystem.settings` 를 메모리에서 바꾸지 않는다**. **브랜치를 바꾼 뒤에는 씬을 다시 열고 Play 한다**
- **Unity 에디터는 이 통합 세션만 쓴다.** Unity MCP 가 끊기면 사용자에게 `Window > MCP for Unity` 에서 Start Server 를 부탁한다. 배치 Unity 는 쓰지 않는다
- 다른 세션(T-042 S2·S3)의 워크트리·브랜치는 건드리지 않는다
