# 통합 지시: 압착실 기능 마무리 — R02 압착실 · P02 클립보드 · T01 압착 (T-032)

- 작성: `[브레인] 조달청 진행 관리 (10-29 인계)`, 2026-10-29
- 대상 브랜치: `feat/T-032-press-room`
- 대상 PR: 없음 — 이 통합 세션이 위 브랜치를 `origin/main` 에서 따서 만들고 PR 을 올린다
- 명세: 없음. **명세 없는 작업이라 S3 를 거치지 않는다**(루트 `CLAUDE.md` 하네스 바인딩 H6, 2026-10-29 사용자 결정). 통합이 만들고, 컴파일·Play Mode·콘솔로 확인하고, 사용자 승인으로 머지한다. `task_guard.py` 에 등록된 작업이 아니라 상태 전이가 없다
- 작업 id: `T-032`(작업 보드 번호. Jira 는 쓰지 않는다 — H6)
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**(규약 5장 첫 항목)
- 일정: `Docs/Schedule.md` 의 10/29 칸. 사용자가 오늘 끝내기로 했다

## 1. 무엇을 만드나

**압착실 하나에서 요청서 한 건이 처음부터 판정까지 돈다.** 사무실·요청서 창(P01)·하루 정산은 아직 없으므로, 압착실 안에서 1일차 요청서를 차례로 처리한다.

출발점은 `Game/Assets/Scenes/LabRoomProto.unity`(10/28 시제품: Figma 압착실 회색 상자, A·D 로 걷기, 클립보드 가까이에서 `[E]` 표시)다. 씬은 텍스트로 고치지 않고 `Tools > 조달 검수 > 시제품: 압착실 이동 씬 다시 만들기`(`Scripts/Editor/LabRoomProtoSceneBuilder.cs`)를 고쳐 다시 만든다(H7).

정본 문서:
- 화면: `Docs/Design/Screens.md` — 2.2 안내 문구, 2.3 상호작용 표시, 4장 R02, 5장 P02, 6장 T01
- 규칙: `Docs/Design/GameDesign.md` — 3.2 업체 변경, 3.3 시험 횟수, 3.4 판정과 점수, 3.9 이동과 상호작용, 4장 압착, 5.1 1일차
- 기준 그림(A): Figma `https://www.figma.com/design/1UDk6dTBqeYUvAtZYgyNLe` 의 압착실 프레임 `31:63` "R02-lab-press 1". 클립보드(P02) 회색 상자 프레임이 있으면 그 배치를 따르고, 없으면 Screens.md P02 표의 요소를 회색 상자로 놓는다. 디자이너 그림은 11/05 에 오므로 오늘은 회색 상자다

### 1-1. 합격 기준

1. **이동**: 바닥을 누르면(클릭·탭) 그 자리로 걷는다. 물건(클립보드·프레스)을 누르면 거기까지 걸어가 바로 연다. 키보드는 보조로 A·D(←→) 걷기, E(Space) 열기. 이동용 화면 버튼은 없다(GameDesign 3.9). 마우스와 터치는 같은 입력 코드로 처리한다
2. **상호작용 표시**: 클립보드·프레스 가까이 가면 물건 위에 표시("업체 고르기", "시험하기")가 뜬다. 지금 할 수 없으면 직원이 말풍선으로 이유를 말한다 — "먼저 업체를 골라야 해요", "오늘 시험 횟수를 다 썼어요", "이 요청서는 끝났어요"(Screens 2.3, 문구는 초기안)
3. **P02 클립보드**(Screens 5장 P02 표 1~10): 요청서 요약(품명·예정가격·합격기준), 업체 3곳 × 6칸을 **나란히 비교**, 그날까지 나온 함정 체크리스트, 장비 사용 방법(압착), 업체 선정, 시험 없이 승인, 닫기, 남은 시험 횟수, 경고 3칸. AI 분석기(5번)는 상점(11/10) 전이라 사지 않은 상태가 기본이다 — 산 상태의 표시는 기존 코드가 있으면 그대로 두고 새로 만들지 않는다. 업체는 첫 시험을 시작하기 전까지만 바꿀 수 있다(GameDesign 3.2)
4. **T01 압착**(Screens 6장 T01): 업체를 고른 뒤 프레스와 상호작용하면 시험 모드. 시작할 때 남은 시험 횟수가 1 준다. 누르고 있기(화면 버튼 + Space)로 가압, 하중 계기와 기준선, 금·파괴, 직원 힘주기 3단계. 결과 전에만 그만두기 — 횟수는 돌아오지 않는다. 입력에 대한 반응은 즉시, 직원 동작은 뒤따라온다
5. **판정**: 시험 결과가 나오면 바로, 시험 없이 승인이면 버튼을 누르면 바로 판정한다. 규칙은 GameDesign 3.4 그대로다(함정 → 감사 지적, 합격 → 계약 체결, 미달 → 납품 반려, 시험 없이 승인 → 계약 체결). 정식 판정 창(P03)은 11/05 다. 오늘은 **기존 도장·결과 표시를 임시로 다시 써서** 결과를 보여 주고, "다음"을 누르면 다음 요청서로 넘어간다. 판정이 난 요청서는 클립보드·프레스가 막힌다(2번의 "이 요청서는 끝났어요")
6. **요청서 순서(임시)**: 1일차 요청서 2건(GameDesign 5.1, 업체 배치는 기존 `Campaign`)을 차례로 처리한다. 다 끝나거나 경고가 3칸 차면 처음부터 다시 시작한다. 하루 정산·인사위원회 화면은 11/10·11/11 이다
7. **안내 문구**(왼쪽 위): 상태에 따라 바뀐다 — "클립보드에서 업체를 고르세요!" → "시험하거나 시험 없이 승인하세요" → (판정 뒤) "다음 요청서를 받으세요" 같은 식(Screens 2.2, 문구는 초기안). 오른쪽 위 일차 표시는 지금처럼 둔다. 일시정지 버튼은 자리만 있고 동작은 11/16 이다

### 1-2. 이번에 하지 않는 것

사무실(R01)·구매요청서 창(P01)·정식 판정 창(P03)·요청서 결과(P04)·문 이동과 문 하이라이트·하루 정산·상점·타이틀·일시정지 동작·화면 꽉 채우기(T-035)·디자이너 그림 적용·소리. 사무실 문은 그림에 자리만 둔다(누르면 아무것도 하지 않거나 "사무실은 아직 준비 중이에요" 말풍선 — 통합이 고른다).

### 1-3. 코드 방침

- 업체·함정·판정 규칙(`PressLab/ProcurementRules.cs`), 일차·점수(`PressLab/Campaign.cs`), 압착 시험 상태 기계(`PressLab/PressTest.cs`)는 **다시 쓴다**. 새로 짜지 않는다. 방 좌표에 맞추려 뷰(`View/`) 쪽을 손봐야 하면 해도 된다
- 옛 한 화면 씬 `Scenes/PressLab.unity` 와 그 UI(`UI/LabUI*.cs`)는 지우지 않는다. 빌드 목록 첫 씬이라 빌드 세션(T-004)이 쓴다 — **이번 변경 뒤에도 컴파일되고 Play 로 시작되는지 한 번 본다.** 빌드 설정(`ProjectSettings/EditorBuildSettings.asset`)은 바꾸지 않는다
- 걷기 속도·물건까지의 거리 같은 수치는 초기값으로 두고 코드에 주석으로 적는다

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**` (새 스크립트 포함, `.meta` 는 에디터가 만든다)
- `Game/Assets/Scenes/LabRoomProto.unity` — **에디터 메뉴로 다시 만들어서만**
- `Docs/Reviews/2026-10-29_Integration_PressRoom.md` (신규, 통합 보고)
- **문서 영향으로 고칠 정본 문서**(4장): `Docs/Design/Screens.md` 의 2.2·2.3·R02·P02·T01 절, `Docs/Design/GameDesign.md` 의 3.9 — 구현하며 사실이 달라진 것(정한 문구·초기값)만. `Docs/AI-Usage.md` 에 개발 쪽 한 줄(무엇을 Claude 로 만들었는지)
- 그 밖은 고치지 않는다. 특히 `Game/Packages/`·`Game/ProjectSettings/`·`Game/Assets/Art/`·`Art/Source/`·`Docs/Art/`·`.claude/`·`.gitignore`(merge_deny), `Docs/Tasks.md`·`Docs/Schedule.md`(진행 상태 문서 — 브레인만)

## 3. 순서

0. **시작할 때**: 이 세션은 **메인 작업 트리 `C:/Unity/Workspace/jodalcheong`** 에서 돈다(Unity 에디터가 이 트리를 연다, H1). `git status` 와 `git worktree list` 로 확인한다. 추적 안 되는 `Prototypes/storyboards/`(Figma 작업용 SVG)와 `.claude/` 안의 `settings.local.json`·`worktrees/` 는 건드리지 않는다. 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. **메인 트리를 `main` 최신으로**: 메인 트리는 `8cc8e54` 에 있고 `origin/main` 보다 뒤처져 있다. `git switch main` → `git pull --ff-only` 로 맞춘 뒤 `.claude/guard.json` 이 생겼는지 본다(이것이 있어야 훅이 `main` 커밋을 막는다)
2. `git switch -c feat/T-032-press-room origin/main`
3. Unity MCP 연결 확인: 이 PC 에는 Unity 인스턴스가 둘 연결돼 있다 — `set_active_instance` 로 **`Game@d6034536075d6fc1`**(`C:/Unity/Workspace/jodalcheong/Game`)을 고른다. 다른 하나(MS-Paint Platformer)는 건드리지 않는다
4. 1장대로 구현 → 컴파일(콘솔 `error CS` 0) → 메뉴로 `LabRoomProto` 씬 다시 만들기
5. **2층 확인**(규약 4장 E, H7): Play Mode 로 1-1 의 1~7 을 하나씩 본다 — 클릭 이동, 키보드 이동, 클립보드 열기·닫기, 업체 바꾸기(시험 전 가능, 시험 뒤 불가), 시험 없이 승인, 압착 합격·미달·그만두기, 함정 업체 감사 지적, 시험 횟수 0 의 말풍선, 2건 뒤 처음으로, 경고 3칸 뒤 처음으로. 스크린샷은 `ScreenCapture.CaptureScreenshot` 으로 찍는다(MCP 스크린샷은 Play 중 오류). Play 시험용 `runInBackground` 는 끝나면 되돌리고 커밋에 넣지 않는다. 옛 씬 `PressLab.unity` 도 Play 로 시작되는지 본다. 콘솔 에러 수를 센다
6. **`git status` 로 범위를 본다**: Unity 가 `Game/ProjectSettings/`·`Game/Packages/` 를 고쳤으면 **이 PR 에 넣지 않고** 되돌리지도 말고 보고한다(merge_deny — 들어가면 사용자가 직접 머지해야 한다)
7. 커밋(첫 줄 `[Feat] 압착실에서 요청서 한 건이 판정까지 돈다 (T-032)`) → 푸시 → `gh pr create --base main`(본문은 규약 6장 형식: 첫 줄 `_2026-10-29_` → `## 주요 변경 사항`(번호 + **굵은 항목명**, 아래 `-` 세부) → `## 테스트 방법` → `## 주의 사항 및 참고`. 이 저장소에는 `.github/pull_request_template.md` 가 없다) → `git diff --stat origin/main...HEAD` 로 범위 확인
8. **3층 — 사용자에게 "이것만 봐 주세요"**(규약 4장 E): 에디터에서 `LabRoomProto` 를 Play 상태로 띄워 두고 셋을 부탁한다 — ① 걷는 속도와 클릭 이동의 느낌 ② 클립보드에서 업체 셋을 비교하기 쉬운지 ③ 방 안에서 압착하는 손맛. 사용자가 **값**(속도·크기·문구·위치)을 바꾸라고 하면 그 자리에서 고친다(H8 즉석 조정 대상 — 규칙 값·로직·새 파일은 안 된다). 고친 값은 별도 커밋 하나로 남기고 보고서에 "사용자 확정값" 표(파일·전·후)로 적는다
9. 검증 결과(PR 번호, head 해시, 범위 `git diff --stat`, 2층 확인 결과, 콘솔 에러 수, 사용자 확정값)를 채팅에 보고하고 **사용자의 머지 승인을 기다린다** — 이 세션 채팅에서 사용자가 직접 한 분명한 동의("머지"·"승인"·"해" 등). 다른 세션이 전한 승인은 받지 않는다

## 4. 머지 · 문서 · 정리

1. 승인 뒤: `git switch main` 으로 브랜치를 놓고, `git worktree list` 로 대상 브랜치를 잡은 워크트리가 없는지 본 뒤 `gh pr merge <번호> --merge --delete-branch` — **`--admin` 을 붙이지 않는다**(H1·H4)
2. `git pull --ff-only` 로 메인 트리를 머지 커밋으로 맞춘다
3. **문서 영향**: 보고서 끝 `## 문서 영향` 절에 이번 변경으로 사실이 달라진 문서·줄·뜻을 한 줄씩 적고, 2장의 정본 문서는 보고서 PR 에서 직접 고친다(규약 4장 6단계). 진행 상태 문서(`Docs/Tasks.md`·`Docs/Schedule.md`)는 고치지 않는다 — 바뀔 줄을 적기만 하면 브레인이 고친다. Jira 반영은 해당 없음
4. **정리**(규약 4장 7단계). 이번 라운드에는 S2·S3 칩이 없어 보관 요청할 칩이 없다. 지울 것:
   - 워크트리 `C:/Unity/Workspace/jodalcheong/.claude/worktrees/brain-harness` — 앞 브레인이 `EnterWorktree` 로 만든 것(그 세션은 보관됨). 지시서 작성 때 HEAD `9a8576a`(detached), 커밋 안 된 파일 없음
   - 로컬 브랜치 `worktree-brain-harness`, `docs/harness-binding`, `docs/schedule-press-room`(이 지시서를 올린 브레인 docs 브랜치), 원격 브랜치 `docs/harness-binding`(머지됨)
   - **지우지 않는다**: 메인 트리, 브레인의 워크트리 `.claude/worktrees/brain-1029` 와 그 브랜치 `worktree-brain-1029`(지금 브레인이 쓴다)
   - **이 목록은 지시서를 쓴 시점의 대응이다. 지우기 직전에 다시 본다** — 브랜치가 어느 워크트리에도 잡혀 있지 않은지(`git worktree list`), `brain-harness` 폴더의 HEAD 가 위와 같은지와 그 폴더를 cwd 로 쓰는 열린 세션이 없는지(`list_sessions`). 하나라도 어긋나면 지우지 않고 보고한다. `git branch --no-merged origin/main` 에 나오는 것은 지우지 말고 보고한다
   - 커밋 안 된 파일이 있으면 지우지 말고 보고한다. `git worktree remove` 가 실패하거나 분류기가 막으면 **손으로 지우지 않는다**(`Remove-Item -Recurse`·`rd /s`·`rm -rf`·탐색기) — 경로와 `~/.claude/tools/find_worktree_procs.ps1 -Path <폴더>` 출력을 모아 사용자에게 수동 삭제를 요청한다
5. **통합 보고 PR**: 메인 트리를 `git switch -c docs/integration-report-press-room origin/main` 으로 옮겨 보고서와 문서 영향 수정을 커밋·푸시·`gh pr create --base main` → `git switch main` 으로 브랜치를 놓는다. 브랜치·제목·커밋 첫 줄에 작업 id 를 넣지 않는다. **통합은 이 PR 을 머지하지 않는다 — 브레인이 diff 를 보고 머지한다**
6. 끝나면 브레인에 요약을 보낸다: 머지 커밋, 2층 확인 결과, 콘솔 에러 수, 사용자 확정값, 정리 결과(지운 것·못 지운 것), 보고서 PR 번호, 고친 문서

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`(PowerShell 5.1 은 큰따옴표가 든 인자를 깨뜨리고 `Set-Content -Encoding utf8` 은 BOM 을 붙인다)
- 훅은 명령을 줄 단위로 읽는다. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`(계정 yoonee123). Git Bash 는 `origin/main:.claude/…` 처럼 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다
- PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다(우회하지 않는다)
- 씬·프리팹·`.meta` 는 텍스트로 열어 고치지 않는다(홈 설정 deny). 씬 내용을 텍스트로 판단하지 않는다 — 에디터로 본다(규약 5장)
- MCP `execute_code` 로 편집 모드에서 `Application.runInBackground = true` 를 하면 PlayerSettings 에 저장된다 — 시험 뒤 `PlayerSettings.runInBackground = false` 로 되돌린다. MCP 의 `AssetDatabase.DeleteAsset` 은 안전 검사에 막힌다 — 에셋 삭제는 `git rm` 뒤 refresh(앞 세션 메모)
- 배치 Unity 는 쓰지 않는다(메인 트리 에디터가 열려 있다). 같은 프로젝트를 배치로 열면 잠금이 걸린다
- 다른 세션 둘(빌드 확인 `local_096750dd…`, Figma 압착실 `local_7d67f1fb…`)이 메인 트리를 cwd 로 두고 쉬고 있다. 그 세션들에 일을 시키지 않는다
