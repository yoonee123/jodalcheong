# 통합 지시: 타이틀 직원 자리 — 메뉴에 가리지 않게 (T-055)

- 작성: `[브레인] jodalcheong 브레인 (11-06 이어받기)`, 2026-11-12
- 대상 브랜치: `fix/T-055-title-worker`
- 대상 PR: 없음 — 이 통합 세션이 위 브랜치를 `origin/main` 에서 따서 만들고 PR 을 올린다
- 명세: 없음. **명세 없는 작업이라 S3 를 거치지 않는다**(루트 `CLAUDE.md` 하네스 바인딩 H6). `task_guard.py` 상태 전이는 없다
- 작업 id: `T-055`(타이틀 직원 자리 — 아주 작은 일)
- **시작 조건**: 메인 트리가 `main` 이고 열린 통합이 없을 것 — 앞 통합(아트 2차)은 머지 · 보고서 · 보관까지 끝났다
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**
- 사용자 원문(11/12): "지금 빨리 고칠 수 있으면 빨리 고쳐서 포트폴리오 세션에 사진 넘겨줘" — 타이틀(S01)에서 직원이 시작 버튼 뒤에 서서 버튼 아래로 머리만 보인다(캡처 `Game/Builds/captures/artapply1/00_title.png`). **빨리** — 고침 한 줄 · 사진 한 장이 목적이다

## 1. 무엇을 만드나

### 1-1. 합격 기준

1. **타이틀에서 직원이 제목판 · 버튼에 가리지 않는다.** 지금 `OfficeRoom.ShowTitle()` 은 직원을 팩스 앞(`FaxX` 122)에 두는데, 메뉴(가운데 폭 600 — 도트 약 110~210)와 겹친다. 메뉴 밖 자리로 옮긴다 — 권장: 책상 앞(`DeskX` 75, 직원 칸 약 51~99). 찍어 보고 그래도 가리거나 어색하면 메뉴 밖 다른 자리(⚠ 자리 — 통합이 정하고 보고서에)
2. 바뀌는 것은 **타이틀에서 직원이 서는 자리 하나뿐**이다. 0일차 연수 · 사무실 흐름 · 걷기 · 다른 화면은 그대로(타이틀에서 시작을 누른 뒤 직원 자리가 지금처럼 이어지는지 본다)
3. **사진**: 고친 브랜치에서 Game 창 1920×1080 으로 타이틀을 `ScreenCapture.CaptureScreenshot` 으로 찍어 **git 무시 폴더** `Game/Builds/captures/title/` 에 둔다 — `S01_title.png` 한 장. 커밋하지 않는다. 찍은 그림을 직접 열어 직원이 다 보이는지 확인한다
4. 콘솔 오류 0, 자동 플레이 한 판(0일차부터) 1일차 아침 브리핑까지 — 타이틀 → 0일차 흐름이 그대로인지

### 1-2. 이번에 하지 않는 것

타이틀 제목판 · 버튼 · 문구 바꾸기, 게임 제목(T-011), 다른 화면, exe 다시 뽑기(머지 뒤 다음 통합 때).

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scripts/PressLab/Room/OfficeRoom.cs`(타이틀 자리) — 필요하면 `Game/Assets/Scripts/PressLab/Room/RoomUI.Title.cs`
- `Docs/Reviews/<날짜>_Integration_TitleWorker.md` (신규, 짧은 통합 보고)
- 문서 영향: `Docs/Design/Screens.md` S01 구현 줄 "직원은 팩스 앞" → 고친 자리
- 그 밖은 고치지 않는다. 특히 `Game/Assets/Art/`·`Game/Packages/`·`Game/ProjectSettings/`·씬(바뀔 일이 없다)·`Docs/Tasks.md`·`Docs/Schedule.md`(브레인만)

## 3. 순서

0. **시작할 때**: 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 에서 `git status` · `git worktree list` — 메인 트리가 `main` 이어야 한다. Unity 가 다시 쓴 `Game/ProjectSettings/*.asset`(값 같음), 추적 안 되는 `Prototypes/storyboards/`, `.claude/` 안 파일은 건드리지 않고 커밋에 넣지 않는다. 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. `git switch main` → `git pull --ff-only` → `git switch -c fix/T-055-title-worker origin/main` → 에디터에서 씬을 다시 연다(다시 읽기 확인 창이 뜨면 사용자에게 닫아 달라고 한다)
2. Unity MCP: `set_active_instance` 로 **`Game@d6034536075d6fc1`**(이름이 다르면 `mcpforunity://instances`). 도구가 안 보이면 사용자에게 `Window > MCP for Unity` 에서 Start Server 를 부탁한다(바인딩 H7)
3. 자리 고침 → 컴파일(콘솔 `error CS` 0) → Play 로 타이틀 찍기(1-1 의 3) → 그림 확인 → 자동 플레이 한 판(1-1 의 4)
4. **사진 넘기기(먼저)**: 찍은 그림의 절대 경로를 포트폴리오 세션(`local_4117799e-9f21-41dc-ab8f-fed7c188c4b8`, 제목 "포트폴리오 브레인 세션")에 `SendMessage` 로 한 줄 보낸다 — "조달 검수 타이틀 새 사진: <경로> (1920×1080, 사무실 · 직원은 디자이너 그림, 제목판 · 버튼은 개발 시안. 아래 출처 판에 '나르미 © 조달청' 이 있으니 덱에서는 그 줄을 잘라 써라)". 브레인에도 같은 줄을 보낸다. 머지를 기다리지 않는다(사진은 고친 브랜치에서 찍은 것)
5. 커밋(첫 줄 `[Fix] 타이틀 직원 자리 — 메뉴에 가리지 않게 (T-055)`) → 푸시 → `gh pr create --base main` → 범위 확인(`git diff --stat origin/main...fix/T-055-title-worker`)
6. **3층**: 사용자에게 사진 한 장(또는 Play 화면)만 보여 주고 "직원 자리 괜찮은지"만 묻는다. 자리 요청은 그 자리에서(값)
7. 결과를 채팅에 보고하고 **사용자의 머지 승인을 기다린다** — 이 세션 채팅에서 사용자가 직접 한 분명한 동의

## 4. 머지 · 문서 · 정리

1. 승인 뒤: `git switch main` 으로 브랜치를 놓고 `git worktree list` 를 본 뒤 `gh pr merge <번호> --merge --delete-branch`(`--admin` 없음) → `git pull --ff-only` → 에디터에서 씬을 다시 연다 → 콘솔 오류 수
2. **통합 보고 PR**(짧게 — 고친 자리 · 사진 경로 · 확인 결과 · 문서 영향): `git switch -c docs/integration-report-title-worker origin/main` → Screens S01 구현 줄도 여기서 고친다 → 커밋 · 푸시 · `gh pr create --base main` → `git switch main`. 작업 id 를 넣지 않는다. **머지는 브레인**
3. 정리: 이 통합이 만든 로컬 브랜치(`origin/main` 에 들어 있을 때만). 지우지 않는다: 메인 트리, `.claude/worktrees/brain-1030`, 칩 워크트리 폴더, `Game/Builds/`, 원격 `feat/T-004-builds`·`docs/harness-binding`·`feat/T-030-art-apply-1`
4. 끝나면 브레인에 요약(머지 커밋, 고친 자리, 사진 경로, 콘솔 오류 수, 보고서 PR)

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다. PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다. 판정기·훅·권한이 막으면 우회하지 않고 차단 문구를 브레인에 보고한다
- 씬·프리팹·`.meta` 는 텍스트로 열어 고치지 않는다. `runInBackground` 는 시험 뒤 `false` 로. `InputSystem.settings` 를 메모리에서 바꾸지 않는다
- **Unity 에디터는 이 통합 세션만 쓴다.** 배치 Unity 는 쓰지 않는다
