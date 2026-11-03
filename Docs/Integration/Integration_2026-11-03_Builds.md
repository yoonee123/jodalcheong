# 통합 지시: 빌드 확인 — Windows exe 한 번 (T-004)

- 작성: `[브레인] 조달청 진행 관리 (11-03 인계)`, 2026-11-03
- 대상 브랜치: `feat/T-004-builds`
- 대상 PR: 없음 — 이 통합 세션이 위 브랜치를 `origin/main` 에서 따서 만들고 PR 을 올린다
- 명세: 없음. **명세 없는 작업이라 S3 를 거치지 않는다**(루트 `CLAUDE.md` 하네스 바인딩 H6). `task_guard.py` 상태 전이는 없다
- 작업 id: `T-004`(이번에는 **Windows exe 만**). **11/03 사용자 "사양 체크는 굳이 하지말고, 일단 윈도우 빌드만 확인하는걸로 하자"** — 웹 빌드(T-004 의 웹 절반·T-031)와 성능·기기 확인(프레임·내장 그래픽)은 이번에 하지 않는다
- **이 PR 은 `Game/ProjectSettings/` 를 바꾼다 → 사용자가 직접 머지한다**(`.claude/guard.json` 의 `merge_deny`, 바인딩 H4). 통합은 머지하지 않고, 사용자가 머지한 뒤 `git pull --ff-only` 부터 잇는다
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**
- 앞 묶음: 타이틀·일시정지·0일차(PR #91, 보고 `Docs/Reviews/2026-11-03_Integration_TitleTutorial.md`) — 게임 앞뒤가 이어진 완성 판이다

## 1. 무엇을 하나

지금 게임(방 구조 씬)을 **제출용 Windows exe** 로 한 번 뽑아, 이 PC 에서 켜서 끝까지 돌아가는지 본다. 빌드에서만 나는 문제(에디터에서는 되는데 빌드에서 안 되는 것 — 글꼴, 개발용 코드, 화면 비율)를 찾아 고친다. 기준은 `Docs/PRD.md` **1장 성공 기준 1**(Unity 가 없는 Windows PC 에서 ZIP 을 풀고 exe 를 더블클릭하면 실행된다)과 **4.1**(제출 빌드)이다.

### 1-1. 합격 기준

1. **빌드 씬**: 빌드에 들어가는 씬은 방 구조 씬 `Assets/Scenes/LabRoomProto.unity` 하나다. 지금 빌드 목록은 옛 한 화면 씬 `PressLab.unity`·`SampleScene.unity` 라 바꾼다(에디터 Build Profiles 로, 또는 아래 빌드 메뉴가 씬을 직접 넘기게). 옛 씬 파일은 지우지 않는다
2. **Player 설정**(에디터로, Windows 쪽만): 회사 이름 **⚠ `jodalcheong`**, 제품 이름 **⚠ "조달 검수"**(게임 제목 T-011 이 정해지면 바꾼다 — 자리표시), 실행 파일 이름은 영문(예 `JodalGeomsu.exe`). 전체 화면 창으로 시작(1920×1080 기준, 다른 해상도도 꽉 채움 — 루트 `CLAUDE.md` Unity 장). 바꾼 설정은 보고서에 표로. 웹(WebGL) 설정은 건드리지 않는다
3. **빌드 메뉴**(권장): `Game/Assets/Scripts/Editor/` 에 빌드 스크립트를 두고 에디터 메뉴 `Tools > 조달 검수 > 빌드: Windows exe` 로 같은 설정·같은 출력 폴더에 ZIP 까지 한 번에 뽑게 한다. 다음부터 이 메뉴로 다시 뽑는다
4. **exe**(T-004, PRD 1장 성공 기준 1·4.1):
   - 출력 `Game/Builds/win/`(git 이 무시하는 폴더), ZIP 하나 — ZIP 크기를 적어 둔다(이메일 첨부 한도는 아직 모른다 — T-012. 줄이는 일은 하지 않는다)
   - ZIP 안에 **실행 안내문**(한국어 텍스트 한 장: 압축을 풀고 exe 실행, 처음 실행 때 Windows 보안 경고가 뜨면 "추가 정보 → 실행", 조작은 마우스 하나로 되고 키보드는 보조, 끄는 법). 문구는 보고서에도 적는다
   - 이 PC 에서 실행: 타이틀 → 0일차 끝까지 → 1일차 하루 끝까지(정산까지), 일시정지·처음부터. 콘솔이 없으니 `Player.log`(`%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\Player.log`)의 오류 수를 적는다. **프레임·사양은 재지 않는다**
5. **빌드에서만 나는 문제는 고친다**(코드·설정): 컴파일 조건, 글꼴 누락, 해상도·화면 비율, 끄는 법. 고친 것마다 무엇이 왜 났는지 보고서에
6. 자동 플레이(`Dev/AutoPilot.cs`)가 빌드에 들어가 사용자 입력을 가로채지 않는지 본다(개발용이면 빌드에서는 꺼져 있어야 한다)

### 1-2. 이번에 하지 않는 것

**웹 빌드**(T-004 의 웹 절반·T-031 — 나중에), **성능·사양 확인**(프레임, 내장 그래픽 780M, 다른 PC — 11/03 사용자), 소리(T-023·T-029), 디자이너 그림(T-030), 화면 꽉 채우기 규칙 바꾸기(T-035), 0일차 업체 선정서 가림(T-045 남은 것).

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**` (새 스크립트 포함, `.meta` 는 에디터가 만든다)
- `Game/ProjectSettings/` — **에디터로만**(빌드 씬 목록·Windows Player 설정). 텍스트로 고치지 않는다. 바뀐 파일은 보고서에 적는다(이 PR 은 사용자가 직접 머지한다)
- `Docs/Reviews/<날짜>_Integration_Builds.md` (신규, 통합 보고)
- **문서 영향으로 고칠 정본 문서**(4장): `Docs/PRD.md` **4.1** 의 바뀐 사실(exe 빌드 설정·출력 폴더·빌드 메뉴·ZIP 크기·실행 안내문). `Docs/AI-Usage.md` 에 개발 쪽 한 줄(코드를 썼으면)
- 그 밖은 고치지 않는다. 특히 `Game/Packages/`(패키지가 필요하면 멈추고 브레인에 보고), `Game/Assets/Art/`·`Game/Assets/Fonts/`·`Art/Source/`·`Docs/Art/`·`.claude/`·`.gitignore`, `Docs/Tasks.md`·`Docs/Schedule.md`(브레인만), `Prototypes/`

## 3. 순서

0. **시작할 때**: 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 에서 돈다. `git status` 와 `git worktree list` 로 확인한다. Unity 가 다시 쓴 `Game/ProjectSettings/TimeManager.asset`(값 같음 — Labs 보고 5장), 추적 안 되는 `Prototypes/storyboards/`(사용자 파일), `.claude/` 안의 `settings.local.json`·`worktrees/` 는 건드리지 않고 커밋에 넣지 않는다. 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. `git switch main` → `git pull --ff-only`(이 지시서가 들어와 있어야 한다) → **에디터에서 씬을 다시 연다**
2. `git switch -c feat/T-004-builds origin/main`
3. Unity MCP: `set_active_instance` 로 **`Game@d6034536075d6fc1`**(이름이 다르면 `mcpforunity://instances` 를 보고 고른다). MCP 가 연결돼 있지 않으면 사용자에게 `Window > MCP for Unity` 에서 Start Server 를 부탁한다
4. 순서(권장): ① 빌드 씬·Player 설정 ② 빌드 메뉴 ③ exe 빌드 → 이 PC 실행 ④ 빌드에서만 나는 문제 고치고 다시 뽑기. 빌드는 에디터에서(배치 Unity 는 쓰지 않는다 — 에디터가 열려 있으면 같은 프로젝트를 배치로 못 연다)
5. **2층 확인**: 1-1 의 1~6 을 하나씩 — 결과와 오류 수를 표로
6. `git status` 로 범위를 본다. `Game/Builds/` 는 git 이 무시해야 한다(들어가면 멈추고 보고). Unity 가 `Game/Packages/` 를 고쳤으면 넣지 않고 보고한다
7. 커밋(첫 줄 `[Feat] Windows exe 빌드 설정과 빌드 메뉴 (T-004)`) → 푸시 → `gh pr create --base main` → 범위 확인(`git diff --stat origin/main...feat/T-004-builds`)
8. **3층 — 사용자에게 "이것만 봐 주세요"**: 통합이 뽑은 ZIP 을 사용자가 직접 풀어 exe 를 더블클릭해 켜 보고, 타이틀·0일차 몇 줄만 — 켜지는지, 화면이 꽉 차는지, 끄는 법이 알기 쉬운지. 값 요청은 즉석 조정(별도 커밋, "사용자 확정값" 표), 값이 아닌 요청은 모아 브레인에 넘긴다
9. 검증 결과를 채팅에 보고하고 **사용자에게 직접 머지를 부탁한다**(`merge_deny` — Claude 가 머지하지 않는다). 머지된 것을 사용자가 알려 주면 4장으로

## 4. 머지 뒤 · 문서 · 정리

1. 사용자가 머지하면: `git switch main` → `git pull --ff-only` → 머지 커밋의 **둘째 부모가 이 PR 의 head** 인지 확인 → 에디터에서 씬을 다시 연다. 로컬 기능 브랜치는 `git branch -d` 로 지운다(원격은 사용자가 머지 때 지웠는지 보고, 남았으면 적기만 한다)
2. **문서 영향**: 보고서 끝 `## 문서 영향` 절, 2장의 정본 문서는 보고서 PR 에서 직접 고친다. 진행 상태 문서는 바뀔 줄만 적는다
3. **정리**: 실행해 본 exe 가 꺼졌는지 본다. 그 밖에 지울 브랜치·워크트리는 없다. **지우지 않는다**: 메인 트리, 브레인 워크트리 `.claude/worktrees/brain-1030`, 칩 워크트리 폴더 `bold-pare-916ab2`·`design-office-fbbc71`·`design-tests-tune-5db14c`(앱 몫), `Game/Builds/`(다음에 다시 쓴다), 원격 `docs/harness-binding`(사용자 몫 — 남았는지만 적는다)
4. **통합 보고 PR**: `git switch -c docs/integration-report-builds origin/main` → 커밋·푸시·`gh pr create --base main` → `git switch main`. 작업 id 를 넣지 않는다. **머지는 브레인**
5. 끝나면 브레인에 요약(머지 커밋, exe 실행 결과·`Player.log` 오류 수, ZIP 크기, 고친 것, 남은 문제, 사용자 확정값, 보고서 PR, 고친 문서)

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`
- 훅은 명령을 줄 단위로 읽는다. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다. PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다. 판정기·훅·권한이 막으면 우회하지 않고 차단 문구를 브레인에 보고한다
- 씬·프리팹·`.meta`·`ProjectSettings` 는 텍스트로 열어 고치지 않는다(에디터로). 씬 내용을 텍스트로 판단하지 않는다
- **실행해 본 exe 는 끝나기 전에 끈다.** 끄지 못하면 남은 것을 보고서에 적는다
- 시스템 설정(그래픽·방화벽 등)은 바꾸지 않는다
- `runInBackground` 는 시험 뒤 `false` 로(빌드 설정에 들어가지 않게). **`InputSystem.settings` 를 메모리에서 바꾸지 않는다**. **브랜치를 바꾼 뒤에는 씬을 다시 열고 Play 한다**(에디터가 확인 창을 띄우고 멈추면 사용자에게 에디터 창을 봐 달라고 한다)
- **Unity 에디터는 이 통합 세션만 쓴다**
