# 통합 지시: 직원 걷기 G "반쯤 돌아 걷기" (T-052)

- 작성: `[브레인] 조달청 진행 관리 (11-05 인계)`, 2026-11-06
- 대상 브랜치: `feat/T-052-worker-walk-g`
- 대상 PR: 없음 — 이 통합 세션이 위 브랜치를 `origin/main` 에서 따서 만들고 PR 을 올린다
- 명세: 없음. **명세 없는 작업이라 S3 를 거치지 않는다**(루트 `CLAUDE.md` 하네스 바인딩 H6). `task_guard.py` 상태 전이는 없다
- 작업 id: `T-052`(직원 걷기 다시)
- **시작 조건 (브레인이 확인하고 띄운다)**: 세로 클립보드 B 안 통합(T-051, `Docs/Integration/Integration_2026-11-05_ClipboardB.md`)의 코드 PR 과 보고서 PR 이 `main` 에 머지되고 메인 트리가 `main` 으로 돌아왔다 — 메인 트리 · Unity 에디터를 같이 쓴다
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**
- 사용자 원문(11/06): "지금 구현된 플레이어 캐릭터 움직임 애니메이션 맘에 안드니 … 초안 뽑아봐" → 1차 안 B~E "다 별로야 다른 안 뽑아" → 2차 "G 로 가자"

## 1. 무엇을 만드나

아트 적용 1차(T-030)가 넣은 걷기(앞을 본 채 다리 줄 1도트 들기)를 **G "반쯤 돌아 걷기"** 로 바꾼다 — 걸을 때 직원이 디자이너 대기 그림 그대로 **가는 쪽으로 반쯤 돌고**(얼굴 · 모자 줄 · 깃 · 몸통 무늬 픽셀을 옮기고 먼 귀 · 먼 팔을 가림) 다리를 내딛으며 팔을 흔든다. 새로 칠하는 그림은 없다 — 대기 그림 픽셀을 옮기는 코드다.

### 1-1. 기준과 정본

- **기준 그림 · 동작**: 시안 `Prototypes/screens/worker-walk.html` 의 **G**(`?shot=` 없이 열면 G, 찍기 `?shot=g` · `?shot=g&dir=left` · `?shot=g&outfit=office`), 아티팩트 `https://claude.ai/artifact/DkWNzSsQxeL7qWBe3Ed5oA`(3판). 시안의 `paintFront` · `turnBase` · 칸 표가 그대로 옮길 코드다
- **정본**: 시안 보고 `Docs/Reviews/2026-11-06_S2_Design_WorkerWalk.md` — **9.1**(반쯤 돌기 바탕 `half` · `head` · `full` 과 대기 그림에서 바꾸는 것, 뒤집기 축 `x' = 47 − x`, 다리 그리는 순서), **9.2 G 표**(4칸 인자), **9.6**(게임에 옮길 것), 2장 표(`armL` · `armR` 의 `{dx, dy, from}`). 지금 코드는 통합 보고 `Docs/Reviews/2026-11-05_Integration_ArtApply1.md` 4장과 `Game/Assets/Scripts/PressLab/View/WorkerSprite.cs`

### 1-2. 합격 기준

1. **반쯤 돌기 바탕**: `WorkerSprite` 에 `turnBase(복장, half|full)` 를 더해 복장(실험실 · 사무실)마다 한 번 만들어 둔다(9.1 표 그대로 — 얼굴 표정 · 먼 귀 · 모자 줄 / 머리 윤기 · 앞머리 · 깃 · 어깨 · 몸통 무늬, `full` 은 먼 팔 `armR {dx:-1}`). 디자이너 PNG 는 고치지 않는다
2. **걷기 칸**: 9.2 G 표의 4칸(8칸/초) — 왼발 내딛기 · 모음 · 오른발 내딛기 · 모음, 인자 `liftL/R` · `stepL/R` · `bob` · `armL/R`. `Paint` 에 `stepL` · `stepR`(다리 아래 y 44~47 을 옆으로, + = 가는 쪽)와 `armL` · `armR` 를 더하고, 다리는 **화면 오른쪽 다리를 먼저, 왼쪽 다리를 나중에** 그린다
3. **시작 · 멈춤 칸 — 넣는다**(브레인 결정, 시안 그대로): 시작 = 돌아보기(`half`) 60ms, 멈춤 = 돌아서 섬(`full`) 70ms → 돌아오기(`half`) 70ms → 앞모습 대기. **이동은 늦추지 않는다** — 누르면 바로 움직이고 칸만 시작 칸으로(입력 반응은 즉시, 직원 동작은 뒤따라 — 루트 `CLAUDE.md` Unity 프로젝트)
4. **왼쪽**: 다 그린 칸을 `x' = 47 − x` 로 뒤집는다(몸이 제자리). 지금 게임의 기울기(`lean`) · 장비를 잡는 팔 · 땀 · 머리 위 "!" · 음표 자리와 함께 쓸 때 뒤집기 순서가 맞는지 본다 — 걸을 때만 반쯤 돌고, **서 있을 때 · 시험 중 · 판정 뒤 동작은 지금처럼 앞모습**이다
5. **발먼지 — 넣지 않는다**(브레인 결정, 시안 기본 끔)
6. **걷는 속도 · 범위 · 박자**: 걷는 속도 72 도트/초 · 범위는 지금 값, 박자 8칸/초(시안 값). 박자를 바꾸면 보고서에 이유를
7. **두 복장 · 모든 방**: 사무실(사무실 복장) · 압착실 · 낙하실 · 내열실(실험실 복장), 0일차, 인사위원회에서 걸어 나가기(지금 코드 걷기를 쓰는 곳이면 G 로 — 짐 상자를 든 팔과 어울리는지 보고, 어색하면 그 장면만 지금 걷기로 두고 보고)
8. **그대로 두는 것**: 대기 그림 · 시험 중 효과 · 장비를 잡는 팔(앞모습일 때), 걷는 범위 · 서는 자리, 디자이너 PNG
9. **자동 플레이** 두 판(0일차부터 · 연수 건너뛰기) 엔딩까지, 콘솔 오류 0

### 1-3. 이번에 하지 않는 것

발먼지, 디자이너 동작 그림(T-036), 표정 바꾸기, 걷는 속도 · 범위 바꾸기, 다른 화면.

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**` (새 스크립트 포함, `.meta` 는 에디터가 만든다)
- `Game/Assets/Scenes/` 의 방 구조 씬 — **에디터 메뉴로 만들거나 다시 만들어서만**(바뀔 일이 있을 때만)
- `Docs/Reviews/<날짜>_Integration_WorkerWalkG.md` (신규, 통합 보고)
- **문서 영향으로 고칠 정본 문서**(4장) — 바뀐 사실만: `Docs/Design/Screens.md` R02~R04 의 "직원 (11/05, T-030 …)" 줄(걷기 방식) · S05(걸어 나가기를 바꿨으면), `Docs/AI-Usage.md` 에 개발 쪽 한 줄
- 그 밖은 고치지 않는다. 특히 `Game/Assets/Art/`(PNG · `.meta`)·`Game/Packages/`·`Game/ProjectSettings/`·`Game/Assets/Fonts/`·`Art/Source/`·`Docs/Art/`·`Docs/Design/ArtRequests.md`·`.claude/`·`.gitignore`, `Docs/Tasks.md`·`Docs/Schedule.md`(브레인만), `Prototypes/`

## 3. 순서

0. **시작할 때**: 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 에서 돈다. `git status` 와 `git worktree list` 로 확인한다 — 메인 트리가 `main` 이어야 한다(클립보드 B 통합이 아직 기능 · 보고 브랜치에 있으면 멈추고 브레인에 보고). Unity 가 다시 쓴 `Game/ProjectSettings/*.asset`(값 같음), 추적 안 되는 `Prototypes/storyboards/`(사용자 파일), `.claude/` 안의 `settings.local.json`·`worktrees/` 는 건드리지 않고 커밋에 넣지 않는다. 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. `git switch main` → `git pull --ff-only`(클립보드 B 머지와 이 지시서가 들어와 있어야 한다) → **에디터에서 씬을 다시 연다**(다시 읽기 확인 창이 뜨면 에디터가 MCP 에 응답하지 않는다 — 사용자에게 닫아 달라고 한다)
2. `git switch -c feat/T-052-worker-walk-g origin/main`
3. Unity MCP: `set_active_instance` 로 **`Game@d6034536075d6fc1`**(이름이 다르면 `mcpforunity://instances` 를 보고 고른다). 도구가 보이지 않으면 사용자에게 `Window > MCP for Unity` 에서 Start Server 를 눌러 달라고 하고 이 세션을 다시 열어 달라고 부탁한다(바인딩 H7)
4. 구현 순서(권장): ① `turnBase` 두 복장 ② `Paint` 인자(`stepL/R` · `armL/R` · 다리 순서) ③ `Step` G 4칸 ④ 시작 · 멈춤 칸 ⑤ 왼쪽 뒤집기와 효과 · 팔 · 말풍선 순서 ⑥ 인사위원회 · 0일차 ⑦ 자동 플레이. 단계마다 컴파일(콘솔 `error CS` 0)
5. **2층 확인**: 1-2 의 1~9 — 두 복장 × 좌우로 걸으며 칸마다 찍어 시안 G 칸 시트(`?shot=g` · `&dir=left` · `&outfit=office`)와 견준다(칸 넷 + 시작 · 멈춤, 몸이 제자리인지, 다리 겹침), 걷다 멈춤 · 멈췄다 바로 걷기 · 방향 바꾸기, 시험 시작 직전(걷다가 장비 앞에서 서는 칸), 낙하 · 내열 방, 0일차 끝까지, 인사위원회 걸어 나가기, 자동 플레이 두 판, 콘솔 에러 수
6. **겹쳐 보기(바인딩 H7 — 가볍게)**: 게임에서 찍은 걷기 칸을 시안 칸 시트와 나란히 놓고 서브에이전트에게 칸마다 다른 픽셀만 보게 한다(`REVIEW_PROMPT.md` 대신 "칸 그림 둘이 같은가" 한 줄 물음으로). 크게 다른 것만 고친다(두 번까지)
7. `git status` 로 범위를 본다. Unity 가 `Game/ProjectSettings/`·`Game/Packages/` 를 고쳤으면 넣지 않고 보고한다
8. 커밋(첫 줄 `[Feat] 직원 걷기 G — 반쯤 돌아 걷기 (T-052)`) → 푸시 → `gh pr create --base main` → 범위 확인(`git diff --stat origin/main...feat/T-052-worker-walk-g`). 빌드 메뉴로 exe 를 다시 뽑아 둔다
9. **3층 — 사용자에게 "이것만 봐 주세요"**(느낌만): ① 걷기가 시안 G 처럼 느껴지는지(좌우 · 두 복장) ② 걷다 서기 · 서 있다 걷기. 값 요청(박자 · 칸 길이 · 도트 수)은 즉석 조정(별도 커밋, "사용자 확정값" 표), 값이 아닌 요청은 모아 브레인에 넘긴다
10. 검증 결과를 채팅에 보고하고 **사용자의 머지 승인을 기다린다** — 이 세션 채팅에서 사용자가 직접 한 분명한 동의. 승인 뒤 커밋을 더하면 다시 묻는다

## 4. 머지 · 문서 · 정리

1. 승인 뒤: 띄운 exe 를 끄고, `git switch main` 으로 브랜치를 놓고, `git worktree list` 를 본 뒤 `gh pr merge <번호> --merge --delete-branch` — **`--admin` 을 붙이지 않는다**. `merge_deny` 로 막히면 우회하지 말고 사용자에게 직접 머지를 부탁한다. `git pull --ff-only` → **에디터에서 씬을 다시 연다** → 컴파일 오류 · 콘솔 오류 수를 본다
2. **문서 영향**: 보고서 끝 `## 문서 영향` 절, 2장의 정본 문서는 보고서 PR 에서 직접 고친다 — **최신 `origin/main` 에서 시작한다**. 편집 허용 밖에서 낡은 줄을 보면 적기만 한다. 진행 상태 문서는 바뀔 줄만 적는다
3. **정리** — 지우기 직전에 `git worktree list`·`git branch --no-merged origin/main` 으로 다시 확인하고, 그 브랜치를 워크트리가 잡고 있으면 지우지 말고 보고한다: 이 통합이 만든 로컬 브랜치(`origin/main` 에 들어 있을 때만). **지우지 않는다**: 메인 트리, 브레인 워크트리 `.claude/worktrees/brain-1030`, 칩 워크트리 폴더(앱 몫), `Game/Builds/`, 원격 `feat/T-004-builds`·`docs/harness-binding`·`feat/T-030-art-apply-1`(사용자 몫)
4. **통합 보고 PR**: `git switch -c docs/integration-report-walk-g origin/main` → 커밋·푸시·`gh pr create --base main` → `git switch main`. 작업 id 를 넣지 않는다. **머지는 브레인**
5. 끝나면 브레인에 요약(머지 커밋, 2층 결과, 시안과 다른 칸이 있으면 그 까닭, 인사위원회 걸어 나가기를 어떻게 했는지, 콘솔 에러 수, 사용자 확정값, 정리, 보고서 PR, 고친 문서, 넘길 것)

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`
- 훅은 명령을 줄 단위로 읽는다. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다. PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다. 판정기·훅·권한이 막으면 우회하지 않고 차단 문구를 브레인에 보고한다
- 씬·프리팹·`.meta` 는 텍스트로 열어 고치지 않는다. 씬 내용을 텍스트로 판단하지 않는다
- 실행해 본 exe 는 끝나기 전에 끈다
- `runInBackground` 는 시험 뒤 `false` 로. **`InputSystem.settings` 를 메모리에서 바꾸지 않는다**. **브랜치를 바꾼 뒤에는 씬을 다시 열고 Play 한다**
- **Unity 에디터는 이 통합 세션만 쓴다.** 배치 Unity 는 쓰지 않는다
- 디자이너가 `main` 에 또 커밋할 수 있다 — 푸시 전 `git fetch` 로 보고, 부딪치면 디자이너 변경을 지우지 말고 사용자에게 알린다(바인딩 H4)
