# 브레인 인계 — 2026-11-17 Claude → Codex 이관

- 작성: `[브레인] jodalcheong 브레인 (11-17 2차 인계)` (Claude, `local_1453a060-62ee-411d-aa47-0c1692ef5f6b`), 2026-11-17
- 앞 인계서: `Docs/Handoff/Handoff_2026-11-17_PaperDocsRound.md`
- 교체 이유: **지금 Claude 계정이 11/18 이후 끝나고, ChatGPT Pro 의 Codex 로 넘어간다**(사용자 — 포트폴리오 · 하네스 브레인이 전했고, 이 브레인이 사용자에게 직접 확인했다). Codex 가 파일과 GitHub 만으로 이어받는다. 홈 스킬 `pc-handoff` "떠남"을 이관에 맞춰 했다
- **하네스 이관 안내서**: `C:/Unity/Workspace/claude-harness/Docs/Harness/Codex_Migration.md`(claude-harness `origin/main` `3df1ecd`). 사용자 설정(1장) · 훅(2장) · 차단 목록(3장) · **Claude 전용 단계의 Codex 대응(4장)** · 스킬(5장) · 첫 메시지(8장). 로컬 파일이 없으면 하네스 저장소에서 `git fetch` 뒤 `git show origin/main:Docs/Harness/Codex_Migration.md`
- **맡은 PC: 이 PC 그대로**(같은 Windows 사용자). 이관한 뒤에는 Claude 에서 이 저장소의 라운드를 돌리지 않는다
- **11/19 최종 빌드 · 11/20 제출은 Codex 에서 한다**(사용자 확인). 무엇이 끝났고 남았는지는 진행 상태 문서 `Docs/Tasks.md` · `Docs/Schedule.md`("마무리 주" 표) — 바인딩 H5. 접수 마감 11/22
- 보드 파일: `Docs/Handoff/Handoff_2026-11-17_AccountMove.board.json` — 1 작업(T-042 DONE). 이 저장소는 명세 없는 작업이 대부분이라(바인딩 H6) 보드가 거의 비어 있다

## Codex 로 옮기면 남는 것 · 달라지는 것

| 남는다 (같은 PC) | 달라진다 |
|---|---|
| 저장소 · 메인 트리 · 워크트리 폴더 · `.git/task_state.json` | Claude 앱의 세션 목록 · 대화 기록 · 세션 사이 메시지 · 공유 메모 폴더는 Codex 에서 안 보인다 |
| 바인딩 `CLAUDE.md` — Codex 설정 `project_doc_fallback_filenames = ["CLAUDE.md"]` 로 그대로 읽힌다(안내서 2장). 규약은 `~/.codex/AGENTS.md` 로 복사(안내서 1장) | **Claude 메모리**(`~/.claude/projects/C--Unity-Workspace-jodalcheong/memory/`)는 Codex 가 읽지 않는다 → 메모리에만 있던 Unity MCP 시험 요령을 `Docs/Setup/UnityMCP_Testing.md` 로 옮겼다(나머지 둘 — 재미 우선 · 프로젝트 개요 — 은 이미 `CLAUDE.md` · PRD 에 있다) |
| 가드 훅 둘(`~/.claude/hooks/git_guard.py` · `task_guard.py`) — Codex 설정이 같은 파일을 가리킨다(안내서 2장) | **차단 목록**: 홈 `~/.claude/settings.json` 과 저장소 `.claude/settings.json` 의 deny, 개발 역할 로컬 설정(`.claude/settings.local.json` — 디자이너 폴더 · `Docs/References/` · 씬 · 프리팹 · `.meta` 텍스트 편집 금지)은 **Codex 가 읽지 않는다.** Codex 브레인이 안내서 3장대로 옮길 때까지는 바인딩 H3 을 규약으로 지키고, Codex 승인 설정은 "묻는 쪽"으로 둔다 |
| GitHub(`gh` 계정 `yoonee123`), Unity 에디터 · MCP for Unity 패키지 | MCP for Unity 연결은 Codex 에 다시 잇는다(안내서 5장 `unity-mcp` — 확인 필요). 서버 주소 `http://127.0.0.1:8080/mcp`(바인딩 H7) |
| 메인 트리의 커밋 안 한 파일(웹 빌드가 바꾼 `Game/ProjectSettings/*.asset` · `Mobile_RPAsset.asset` — 커밋하지 않기로 함, 추적 안 되는 `Prototypes/storyboards/` SVG 셋 — 10/30 부터 그대로 둔 것) | **claude.ai 아티팩트**는 게시 · 수정이 안 된다(링크 보기는 될 수도 있다) → 아래 표의 로컬 사본을 브라우저로 연다 |

## 세션 표 (Claude 쪽 — Codex 에서는 보이지 않는다)

| 세션 | 상태 |
|---|---|
| 이 브레인 (`local_1453a060-…`) | Claude 에 남긴다 — 보관하지 않는다. 워크트리 `.claude/worktrees/brain-1030`(Claude 의 `EnterWorktree`, detached, 미커밋 없음) |
| [통합] 종이 문서 UI — 장부 파일 (T-059) | **끝, 보관함.** PR #209 머지 `8c95df0`(3층 "다 괜찮아"), 통합 보고 `Docs/Reviews/2026-11-17_Integration_PaperDocs.md` PR #211 머지 |

**남은 칩: 없다.** 열린 PR · 돌고 있는 칩 없이 넘긴다. 메인 트리는 `main` 이고, 커밋 안 한 것은 위 표의 원래 커밋하지 않는 파일뿐이다. 최신 exe · 웹 ZIP 은 `Game/Builds/`(git 밖, 종이 문서 통합 때 뽑음).

## 아티팩트 (모두 옛 Claude 계정 소유)

Codex 에는 claude.ai 아티팩트 게시가 없다. 시안 · 기준 그림은 **로컬 사본을 브라우저로 연다**(찍기 모드가 있는 시안은 `?shot=<화면>` 쿼리 그대로). 사용자에게 보일 때는 파일 경로나 찍은 PNG 로 보인다. `*` 표는 이관 때 받아 둔 사본이다(`Prototypes/artifacts/README.md`).

| 아티팩트 | 링크 | 로컬 사본 |
|---|---|---|
| 조달 압축시험실 2D (그림체 기준) | `https://claude.ai/artifact/88WfLGjvpYq4Jxb68Mwgd8` | `Prototypes/press-test-lab-2d.html` |
| 조달 압축시험실 (3D 시제품) | `https://claude.ai/artifact/PLztzrzfXpKkwgU9TqWHjZ` | `Prototypes/press-test-lab.html` |
| 사무실 시안 R01 | `https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT` | `Prototypes/screens/R01_office.html` |
| 하루 앞뒤 화면 시안 | `https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26` | `Prototypes/screens/S02-S06_day.html` |
| 펼침 창 넷 시안 | `https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid` | `Prototypes/screens/P01-P04_popups.html` |
| 낙하실 · 내열실 시안 | `https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi` | `Prototypes/screens/R03-R04_labs.html` |
| 압착 핸들 시안 | `https://claude.ai/artifact/EHVW1YX4qpUpKy64pehtzM` | `Prototypes/screens/T01_press_pump.html` |
| 타이틀 · 0일차 연수 시안 | `https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp` | `Prototypes/screens/S01-P05-D0_title-tutorial.html` |
| 구매요청서 고르기 시안 | `https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ` | `Prototypes/screens/P01_request-pick.html` |
| 세로 클립보드 배치 초안 | `https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL` | `Prototypes/screens/P02_clipboard-vertical.html` |
| 직원 걷기 초안 | `https://claude.ai/artifact/DkWNzSsQxeL7qWBe3Ed5oA` | `Prototypes/screens/worker-walk.html` |
| 종이 문서 UI 시안 (안 8) | `https://claude.ai/artifact/VASLruLNbVeshQY2yeD2zt` | `Prototypes/screens/paper-docs.html` |
| UI 스크롤 초안 · 2차 (A′) | `https://claude.ai/artifact/DnXZqszVHzrLruTrYHgVhG` · `https://claude.ai/artifact/SPvv3VFZQSmmz6MPBRtCfT` | `Prototypes/screens/scroll-drafts.html` · `scroll-drafts-2.html` |
| 타이틀 나르미 · 달이 | `https://claude.ai/artifact/RbcL4GpW7KMnagaSzgq3GV` | `Prototypes/screens/S01_title-mascots.html` |
| 팩스 복사기 소리 · 2차 | `https://claude.ai/artifact/XESntGqGY9ivMTTgJZDsMd` · `https://claude.ai/artifact/AgdeZokeqfVPbPhpdH5oV2` | `Prototypes/sounds/fax-copier.html` · `fax-sound-2.html` |
| 조달 검수 디자인 정리 — 11/14 (디자이너 확정 UI · 캐릭터 · 동작) | `https://claude.ai/artifact/Gy1DyDsuHXB4E4ELzHsVMb` | `Prototypes/artifacts/design-summary-1114.html` * |
| 공간 시안 (디자이너 낙하실 · 내열실 그림) | `https://claude.ai/artifact/TyhtrKatJ6dkXyPJCq93cr` | `Prototypes/artifacts/space-drafts.html` * |
| 조달 검수 창 목록 (11/09) | `https://claude.ai/artifact/Vd9VzhZX7wPLRwDzBNVsEt` | `Prototypes/artifacts/window-list/` * (`index.html` + `img/`) |
| 업체 장 넘김 효과 (11/06, 7번 적용됨) | `https://claude.ai/artifact/Bi9PFZTPMgHwoj9wnnkDsF` | `Prototypes/artifacts/page-flip.html` * |

## Codex 에서 먼저 할 일 (사용자)

- [ ] 하네스 이관 안내서 **1장 1~6**(Codex 앱 설치 · 로그인, `~/.codex/config.toml` 설정 조각, 규약 `AGENTS.md` 복사, 스킬 복사, `/hooks` 로 훅 신뢰, 승인 설정은 묻는 쪽). **하네스 저장소 스레드가 먼저**다(안내서 1장 7) — 이 저장소는 그 뒤
- [ ] `gh auth status` 가 `yoonee123` 로그인인지
- [ ] Unity 를 켜고 `Window > MCP for Unity` → Start Server, Codex 에 MCP for Unity 서버를 다시 이었는지(안내서 5장 — 안 되면 통합은 사용자가 에디터에서 Play · 빌드 메뉴를 누르고, 컴파일은 바인딩 H7 의 배치모드로 본다)
- [ ] Codex 앱에서 이 저장소의 새 스레드를 **Worktree 방식**으로 열고(브레인은 메인 폴더를 쓰지 않는다 — 안내서 4장) 스레드 이름을 `[브레인] jodalcheong …` 으로, 첫 메시지:

```
[브레인] 역할: jodalcheong 브레인 — Claude 에서 Codex 로 옮긴 첫 세션이다. 최신 인계서 Docs/Handoff/Handoff_2026-11-17_AccountMove.md 를 읽고 이어받아라. 인계서의 Claude 전용 단계(앞 브레인 보관, 세션 목록 확인, 세션 메시지)는 건너뛰고, 규약의 Claude 전용 도구 문장은 C:/Unity/Workspace/claude-harness/Docs/Harness/Codex_Migration.md 4장의 대응으로 읽는다. 메인 폴더가 origin/main 보다 뒤처져 인계서가 없으면 git fetch 뒤 git show origin/main:<경로> 로 읽는다(메인 폴더는 git 으로 바꾸지 않는다). 차단은 우회하지 않는다. 사용자에게는 항상 한국어로 쓴다.
```

## 다음 할 일

0. **Codex 브레인 첫 일**: `$pc-handoff 이어받기`(스킬을 복사했으면) 또는 그 3장 순서 — `task_guard status` · `import` 는 같은 PC 라 확인용(`ALLOW` 또는 충돌 없음). 앞 브레인 보관 · 세션 목록 · 세션 메시지는 Codex 에 없다(안내서 4장). Codex 에서 일하는 법:
   - **칩**: 브레인이 칩 첫 줄과 본문을 코드 블록으로 사용자에게 주고, 사용자가 Codex 앱에서 새 스레드를 연다 — **통합은 메인 폴더(Local) 스레드**(메인 트리 · Unity 에디터를 쓰는 것은 통합 하나뿐), S2 · 디자인 시안 S2 는 Worktree 스레드. 사용자는 **칩을 지시할 때 바로 받기**를 바란다(Claude 때 "지시할 때 띄우기")
   - **칩 보고**: 세션 메시지가 없다. 칩은 끝날 때 사용자에게 "브레인 스레드에 붙일 한 줄"을 주고, 보고서 · PR 이 정본이다. 명세 없는 작업(H6)은 보드에 안 잡히므로 PR 상태(`gh pr list`)로 본다
   - **디자인 시안 순환(바인딩 H6)**: "아티팩트로 게시해 링크를 보고"는 Codex 에 없다 → 시안 HTML 의 경로와 찍기 모드 PNG 를 보고한다. 바인딩 문구를 Codex 판으로 고칠지는 Codex 브레인이 정한다
   - **차단 목록**: 안내서 3장 — 이 저장소의 `.claude/settings.json` deny 와 개발 역할 로컬 설정도 같은 방식으로 옮긴다(하네스 쪽 Codex 이관 라운드 뒤)
1. **디자이너 그림 둘** — 구매요청서(P01) 새 그림(T-071) · 엔딩 배경(T-072). 오면 한 통합 지시서로(그림은 사용자가 `Game/Assets/Art/` 에 넣는다 → `merge_deny`, 사용자 직접 머지). 디자이너에게 전할 것은 `Docs/Design/ArtRequests.md` 5장 + 장부 파일 노란색 `#f5cf63` · `#e0a93a` 팔레트 확인(통합 보고 11장)
2. **최종 빌드**(11/19) — exe · 웹(itch.io), 노트북 전체화면 검은 화면(T-073) 재현 · 확인, 제출 ZIP(T-069 — 실행파일 폴더 + 웹 링크 문서 폴더, 25MB 넘으면 대용량 첨부, `Docs/Contest.md` "운영사무국 답"). 빌드 메뉴는 `Game/Assets/Scripts/Editor/`(웹 `WebBuild.cs`)
3. **사용자 몫**: 다른 사람 플레이 테스트(T-024), 시연영상(T-025 — 콘티 `Docs/Submission/Video_Storyboard.md`, 마지막 빌드 뒤), 참가신청서 · 동의서(T-026 — 초안 `Docs/Submission/Application_Draft.md`), 디자이너에게 전달(ArtRequests 5장). 참가신청서 "AI 활용 내용"(`Docs/AI-Usage.md`)에 Codex 로 한 일도 이어 적는다
4. **정리 후보**(급하지 않음 — 다음 통합 지시서의 정리 목록에): Claude 가 만든 워크트리 `.claude/worktrees/brain-1030`(브레인) · `bold-pare-916ab2` · `design-office-fbbc71` · `design-tests-tune-5db14c`(보관된 칩) — Claude 앱이 없어지면 거둘 주체가 없다. 지우기 직전 미커밋이 없는지 보고 `git worktree remove`(실패하면 사용자에게 — 손으로 지우지 않는다). 원격 `feat/T-004-builds` · `docs/harness-binding` · `feat/T-030-art-apply-1` 은 지우지 않는다(지시서 그대로)
5. **남은 후보**: 정책 카드 문구의 업무계획 원문 대조(T-019), 작은 고침(창 위아래 띠 T-035 · 내열 상태 글 두 줄 · 소리 표에 없는 순간)
