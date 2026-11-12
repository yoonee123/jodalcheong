# 통합 지시: 웹 빌드 — itch.io 비공개 페이지로 디자이너 · 폰 플레이 테스트 (T-004 · T-031 · T-029)

- 작성: `[브레인] jodalcheong 브레인 (11-06 이어받기)`, 2026-11-13
- 대상 브랜치: `feat/T-004-web`
- 대상 PR: 없음 — 이 통합 세션이 위 브랜치를 `origin/main` 에서 따서 만들고 PR 을 올린다
- 명세: 없음. **명세 없는 작업이라 S3 를 거치지 않는다**(루트 `CLAUDE.md` 하네스 바인딩 H6). `task_guard.py` 상태 전이는 없다
- 작업 id: `T-004`(웹 빌드 절반) · `T-031`(배포 위치 — itch.io) · `T-029`(남은 것: 모바일 웹 진동)
- **시작 조건**: 메인 트리가 `main` 이고 열린 통합이 없을 것 — 앞 통합(T-055 타이틀)은 머지 · 보고서 · 보관까지 끝났다
- **이 PR 은 `Game/ProjectSettings/` 를 바꾼다 → 사용자가 직접 머지한다**(`merge_deny`, 바인딩 H4)
- **언어: 사용자에게 하는 말(채팅·보고·체크리스트·질문)과 통합 보고서·커밋·PR 은 한국어로 쓴다**
- 사용자 결정(11/13): "디자이너는 맥환경인데, 플레이 테스트 가능하게 넘겨주는 방법이 있어?" → 웹 빌드 권함 → **"itch.io로 올릴거고 계정은 이미 있어"**. 11/17 다른 사람 플레이 테스트(T-024 — exe 와 폰 웹 둘 다)도 이 웹 빌드로 한다

## 1. 무엇을 만드나

### 1-1. 합격 기준

1. **빌드 메뉴**: `Game/Assets/Scripts/Editor/` 에 웹 빌드 메뉴 `Tools > 조달 검수 > 빌드: Web (itch.io)` — Windows 빌드 메뉴(`WindowsBuild.cs`)와 같은 꼴로, 방 구조 씬 `LabRoomProto.unity` 하나를 빌드해 `Game/Builds/web/`(git 무시)에 두고, **itch.io 에 그대로 올릴 ZIP 하나**(`index.html` 이 ZIP 맨 위에 있어야 한다)를 만든다. 빌드가 끝나면 활성 빌드 대상을 **Windows 로 되돌린다**(다음 통합이 Windows 기준으로 Play · exe 빌드를 하게 — 되돌리기가 오래 걸리면 보고서에 시간을 적는다). WebGL 빌드 모듈은 이 PC 에 깔려 있다(`PlaybackEngines/WebGLSupport`)
2. **WebGL Player 설정**(에디터로만, 웹 쪽만): itch.io 가 압축 헤더를 붙이지 않아도 뜨게 **압축 + Decompression Fallback**(또는 압축 끔 — 크기와 함께 정하고 보고서에), 캔버스가 창(itch.io 틀)을 꽉 채우고 비율이 달라도 검은 여백 없이(게임 쪽 꽉 채우기 규칙 그대로 — 루트 `CLAUDE.md` Unity 장), 회사 · 제품 이름은 Windows 와 같게. 바꾼 설정은 보고서에 표로. Windows Player 설정은 건드리지 않는다
3. **웹에서만 나는 문제는 고친다**(코드 · 설정): 글꼴(웹에는 OS 글꼴이 없다 — 지금 파일 글꼴만 쓰는지), 끝내기 버튼 숨김(이미 있음 — 그대로인지), 소리(타이틀 "시작" 뒤부터 — 웹 오디오 정책), 입력(마우스 · 터치가 같은 코드 — 폰 터치에서 걷기 · 밸브 핸들 돌리기 · 감개 당기기 · ▲▼ 누르고 있기), 개발용 코드(자동 플레이가 빌드에서 꺼져 있는지), 화면 비율(폰 가로 · itch.io 틀). 고친 것마다 무엇이 왜 났는지 보고서에
4. **모바일 웹 진동**(T-029 남은 것 — FR-12, 순간은 `Docs/Art/ArtDirection.md` 3.1 의 진동 칸): `.jslib` 하나로 `navigator.vibrate` 를 부른다 — 램 접촉 10 ms · 파괴 20 · 30 · 70 ms · 램 내려찍기 25 ms · 도장 15 ms(값 ⚠). **되는 곳은 안드로이드 Chrome 뿐**(iOS Safari 는 브라우저가 진동을 막는다 — 오류 없이 넘어가야 한다), 웹 빌드 밖(에디터 · exe)에서는 아무것도 하지 않는다. 소리 끄기와 따로다(진동 끄기 버튼은 이번에 만들지 않는다)
5. **이 PC 에서 2층 확인**: `Game/Builds/web/` 을 로컬 웹 서버(예 `python -m http.server` — 그 폴더에서, 포트 하나)로 띄워 **Chrome 또는 Edge 에서** 연다(브라우저 창은 세션의 브라우저 도구나 이 PC 브라우저). 타이틀 → 0일차 끝까지 → 1일차 하루 끝까지(정산까지), 일시정지 · 처음부터, 소리(시작 뒤), 글자, 창 크기를 바꿔 꽉 채우기. 브라우저 개발자 도구 콘솔의 오류 수를 적는다. 데스크톱 브라우저의 대략적 프레임(눈으로 · 또는 간단한 FPS 표시)을 적는다. 끝나면 로컬 서버를 끈다
6. **크기**: ZIP 크기와 첫 로딩 시간(이 PC, 로컬 서버)을 적는다. 크기를 줄이는 일은 하지 않는다(PRD 4.2 "제한 두지 않음") — 너무 크면(예 100 MB 넘음) 보고만
7. **itch.io 올리기 안내**(사용자가 한다 — 로그인 · 비밀번호는 Claude 가 넣지 않는다): 사용자에게 한 단계씩 안내문을 채팅과 보고서에 준다 — 새 프로젝트 만들기 → Kind of project **HTML** → ZIP 올리기 → "This file will be played in the browser" 켜기 → Embed options(뷰포트 크기 16:9 — 예 960×540 · **Mobile friendly** 켜고 방향 **Landscape** · Fullscreen button 켜기) → **Visibility: Restricted(비밀번호)** 또는 **Draft**(검색에 나오지 않게 — 요강 "타 기관 등에서 동일 작품이 활용 중이면 접수 제외" 때문에 공개하지 않는다, `Docs/Contest.md`) → 저장. 사용자가 올린 뒤 그 페이지에서 한 번 열어 보게 하고, 디자이너에게 보낼 한 줄(주소 · 비밀번호는 사용자가 따로 전함 · Mac Safari/Chrome 과 폰 가로로 열기 · 소리는 시작을 누른 뒤)을 써 준다
8. **3층 — 사용자에게 "이것만 봐 주세요"**(올린 뒤, 사용자의 폰과 PC 에서): ① itch.io 페이지에서 켜지는지 · 꽉 차는지 ② 폰 가로에서 터치로 0일차 몇 줄 · 압착 밸브 돌리기 ③ 폰에서 느린지(대략) ④ 안드로이드면 진동. 값 요청은 즉석 조정(별도 커밋), 값이 아닌 요청은 모아 브레인에 넘긴다. 디자이너 Mac 확인은 사용자가 넘긴 뒤 따로 — 이 PR 의 머지를 막지 않는다
9. Windows exe 는 그대로 돌아야 한다 — 마지막에 Windows 빌드 메뉴로 exe 를 한 번 다시 뽑아 켜지는지만 본다(설정이 섞이지 않았는지)

### 1-2. 이번에 하지 않는 것

크기 줄이기 · 글꼴 서브셋, 진동 끄기 버튼, QR 코드, 공개 배포 · 홍보 페이지 꾸미기, Mac 앱 빌드, 게임 제목(T-011 — 제품 이름은 지금 자리표시 그대로).

## 2. 편집 허용 목록 (통합 세션)

- `Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**` (새 스크립트 포함), `Game/Assets/Plugins/WebGL/` 의 진동 `.jslib` 하나(새 폴더 — `.meta` 는 에디터가 만든다)
- `Game/ProjectSettings/` — **에디터로만**(WebGL Player 설정 · 빌드 씬 목록이 바뀌면). 텍스트로 고치지 않는다. 바뀐 파일은 보고서에 적는다(이 PR 은 사용자가 직접 머지한다)
- `Docs/Reviews/<날짜>_Integration_WebBuild.md` (신규, 통합 보고 — itch.io 올리기 안내문 · 디자이너에게 보낼 한 줄 포함)
- **문서 영향으로 고칠 정본 문서**(4장): `Docs/PRD.md` 4.1 "홍보 · 모바일 빌드" 줄(웹 빌드 메뉴 · 출력 · itch.io 비공개) · 4.2 Web 줄의 확인한 사실, `Docs/Design/Screens.md` 에 웹에서 다른 점이 생겼으면 그 화면 구현 줄, `Docs/AI-Usage.md` 에 개발 쪽 한 줄
- 그 밖은 고치지 않는다. 특히 `Game/Packages/`(패키지가 필요하면 멈추고 브레인에 보고), `Game/Assets/Art/`·`Game/Assets/Fonts/`·`Art/Source/`·`Docs/Art/`·`.claude/`·`.gitignore`, `Docs/Tasks.md`·`Docs/Schedule.md`(브레인만), `Prototypes/`

## 3. 순서

0. **시작할 때**: 메인 작업 트리 `C:/Unity/Workspace/jodalcheong` 에서 `git status` · `git worktree list` — 메인 트리가 `main` 이어야 한다. Unity 가 다시 쓴 `Game/ProjectSettings/*.asset`(값 같음), 추적 안 되는 `Prototypes/storyboards/`, `.claude/` 안 파일은 건드리지 않고 커밋에 넣지 않는다(이번 PR 은 ProjectSettings 를 에디터로 바꾸므로, **시작 전 차이가 값 같음인지** 먼저 보고 보고서에 적는다). 그 밖에 커밋 안 된 변경이 있으면 멈추고 브레인에 보고한다
1. `git switch main` → `git pull --ff-only` → `git switch -c feat/T-004-web origin/main` → 에디터에서 씬을 다시 연다(다시 읽기 확인 창이 뜨면 사용자에게 닫아 달라고 한다)
2. Unity MCP: `set_active_instance` 로 **`Game@d6034536075d6fc1`**(이름이 다르면 `mcpforunity://instances`). 도구가 안 보이면 사용자에게 `Window > MCP for Unity` 에서 Start Server 를 부탁하고 이 세션을 다시 열어 달라고 한다(바인딩 H7)
3. 순서(권장): ① 빌드 메뉴 · WebGL 설정 ② 첫 웹 빌드(대상 바꾸기 · 빌드가 오래 걸린다 — 시간을 적는다) ③ 로컬 서버로 2층(1-1 의 5) ④ 웹에서만 나는 문제 고치고 다시 뽑기 ⑤ 진동 ⑥ 마지막 웹 빌드 ZIP ⑦ Windows exe 다시 뽑아 확인(1-1 의 9). 빌드는 에디터에서(배치 Unity 는 쓰지 않는다)
4. `git status` 로 범위를 본다. `Game/Builds/` 는 git 이 무시해야 한다(들어가면 멈추고 보고). Unity 가 `Game/Packages/` 를 고쳤으면 넣지 않고 보고한다
5. 커밋(첫 줄 `[Feat] 웹 빌드 — itch.io 용 빌드 메뉴 · 웹 설정 · 모바일 진동 (T-004·T-031·T-029)`) → 푸시 → `gh pr create --base main` → 범위 확인(`git diff --stat origin/main...feat/T-004-web`)
6. **사용자에게 ZIP 경로와 itch.io 올리기 안내(1-1 의 7)를 주고**, 올린 뒤 3층(1-1 의 8)을 부탁한다 — 이때 "사용자 답을 기다릴 때"이므로 브레인에 한 줄 보낸다
7. 검증 결과를 채팅에 보고하고 **사용자에게 직접 머지를 부탁한다**(`merge_deny` — Claude 가 머지하지 않는다). 사용자가 머지했다고 하면 머지 커밋의 둘째 부모 = PR head 인지 본다

## 4. 머지 뒤 · 문서 · 정리

1. 사용자가 머지하면: `git switch main` → `git pull --ff-only` → 둘째 부모 확인 → 에디터에서 씬을 다시 연다 → 컴파일 · 콘솔 오류 수. 로컬 기능 브랜치를 지운다(원격은 남았는지만 적는다 — 사용자 몫)
2. **문서 영향**: 보고서 끝 `## 문서 영향` 절, 2장의 정본 문서는 보고서 PR 에서 직접 고친다 — **최신 `origin/main` 에서 시작한다**. 진행 상태 문서는 바뀔 줄만 적는다
3. **정리**: 띄운 로컬 서버 · 브라우저 · exe 가 꺼졌는지. **지우지 않는다**: 메인 트리, `.claude/worktrees/brain-1030`, 칩 워크트리 폴더(앱 몫), `Game/Builds/`, 원격 `feat/T-004-builds`·`docs/harness-binding`·`feat/T-030-art-apply-1`(사용자 몫)
4. **통합 보고 PR**: `git switch -c docs/integration-report-web-build origin/main` → 커밋 · 푸시 · `gh pr create --base main` → `git switch main`. 작업 id 를 넣지 않는다. **머지는 브레인**
5. 끝나면 브레인에 요약(머지 커밋, 웹 설정 표, ZIP 크기 · 첫 로딩, 브라우저 콘솔 오류 수, 웹에서 고친 것, 진동, 3층 결과, itch.io 올렸는지(주소는 적지 않아도 된다), 남은 문제, 보고서 PR, 고친 문서)

## 5. 주의

- 커밋 메시지·PR 본문은 Write 도구로 파일에 써서 `git commit -F <파일>`·`gh pr create --body-file <파일>`. `git commit`·`gh pr merge` 로 시작하는 줄이 든 heredoc 을 쓰지 않는다
- gh 는 PATH 의 `gh`. Git Bash 는 `:.` 이 든 인자를 깨뜨린다 — PowerShell 을 쓴다. PowerShell 5.1 에서 네이티브 명령에 `2>&1` 을 붙이지 않는다
- 판정기의 "no verdict" 일시 오류는 같은 명령을 그대로 다시 한다. 판정기·훅·권한이 막으면 우회하지 않고 차단 문구를 브레인에 보고한다 — `merge_deny` 로 머지가 막히는 것은 정상이다(사용자가 머지)
- **itch.io 에 로그인 · 비밀번호 입력 · 올리기를 Claude 가 하지 않는다**(사용자 계정). 안내만 한다. itch.io 페이지 주소 · 비밀번호를 저장소 문서에 적지 않는다(비공개 — 보고서에는 "올렸음"만)
- 로컬 웹 서버는 `127.0.0.1` 에만 열고, 끝나면 끈다. 방화벽 등 시스템 설정은 바꾸지 않는다
- 씬·프리팹·`.meta`·`ProjectSettings` 는 텍스트로 열어 고치지 않는다(에디터로). 씬 내용을 텍스트로 판단하지 않는다
- 실행해 본 exe · 브라우저 탭은 끝나기 전에 끈다. `runInBackground` 는 시험 뒤 `false` 로(빌드 설정에 들어가지 않게). **`InputSystem.settings` 를 메모리에서 바꾸지 않는다**
- **Unity 에디터는 이 통합 세션만 쓴다.** 배치 Unity 는 쓰지 않는다
- 디자이너가 `main` 에 또 커밋할 수 있다 — 푸시 전 `git fetch` 로 보고, 부딪치면 디자이너 변경을 지우지 말고 사용자에게 알린다(바인딩 H4)
