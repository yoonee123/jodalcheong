# 브레인 인계 — 2026-11-17 Claude 계정 이전

- 작성: `[브레인] jodalcheong 브레인 (11-17 2차 인계)` (`local_1453a060-62ee-411d-aa47-0c1692ef5f6b`), 2026-11-17
- 앞 인계서: `Docs/Handoff/Handoff_2026-11-17_PaperDocsRound.md`
- 교체 이유: **지금 Claude 계정이 11/18 이후 끝난다**(사용자 요청 — 포트폴리오 브레인 세션이 전함). 새 계정이 파일과 GitHub 만으로 이어받는다. 홈 스킬 `pc-handoff` "떠남"을 계정 이전에 맞춰 했다
- **맡은 PC: 이 PC 그대로**(같은 Windows PC, Claude 계정만 바뀜 — 사용자 확인). 계정을 바꾼 뒤에는 옛 계정에서 이 저장소의 라운드를 돌리지 않는다
- 무엇이 끝났고 남았는지: 진행 상태 문서 `Docs/Tasks.md` · `Docs/Schedule.md`("마무리 주" 표) (CLAUDE.md 하네스 바인딩 H5). 제출 11/20(금), 접수 마감 11/22 — **최종 빌드(11/19) · 제출(11/20)은 새 계정이 한다**
- 보드 파일: `Docs/Handoff/Handoff_2026-11-17_AccountMove.board.json` — 1 작업(T-042 DONE). 이 저장소는 명세 없는 작업이 대부분이라(바인딩 H6) 보드가 거의 비어 있다

## 계정이 바뀌면 남는 것 · 잃는 것

| 남는다 (같은 PC · 같은 Windows 사용자) | 잃을 수 있다 (계정에 묶임) |
|---|---|
| 저장소 · 메인 트리 · 워크트리 폴더 · `.git/task_state.json` | 앱의 세션 목록 · 대화 기록 · 세션 사이 메시지 |
| 홈 `~/.claude/`(하네스 훅 · 스킬 · `settings.json` · 메모리 `projects/C--Unity-Workspace-jodalcheong/memory/`) | 공유 메모 폴더 `AppData/Local/Claude-Data/claude_pzs8sxrjxfjjc/side-session-notes/…` |
| GitHub(`gh` 계정 `yoonee123` — Claude 계정과 별개), Unity 에디터 · MCP for Unity | **claude.ai 아티팩트**(아래 표 — 링크 보기는 될 수도 있지만 고치기는 안 된다) |
| 메인 트리의 커밋 안 한 파일(웹 빌드가 바꾼 `Game/ProjectSettings/*.asset` · `Mobile_RPAsset.asset` — 커밋하지 않기로 함, 추적 안 되는 `Prototypes/storyboards/` SVG 셋 — 10/30 부터 그대로 둔 것) | 앱 설정(Code 탭 기본값 · Remote Control 등) — 새 계정에서 다시 본다 |

## 세션 표

| 세션 | id | 상태 | 할 일 |
|---|---|---|---|
| 이 브레인 | `local_1453a060-62ee-411d-aa47-0c1692ef5f6b` | 옛 계정에 남긴다 — 보관하지 않는다. 워크트리 `.claude/worktrees/brain-1030`(`EnterWorktree`, detached) | 새 브레인은 `EnterWorktree path` 로 `brain-1030` 을 이어 써도 된다(같은 PC) |
| [통합] 종이 문서 UI — 장부 파일 (T-059) | `local_fe951eff-046b-4a82-9b43-42d5cf0990e8` | 메인 트리 `feat/T-059-paper-docs`, **PR #209**(head `64357cd`, MERGEABLE). 2층 끝, exe · 웹 빌드 뽑음, **사용자 3층 확인 대기**. 사용자 결정: **옛 계정에서 머지 · 보고서 PR 까지 끝낸다** | 끝나면 아래 "남은 칩" 표는 비고, 새 계정은 다음 할 일 2번부터 |

### 남은 칩 — 옛 계정에서 PR #209 를 다 못 끝냈을 때만

| 역할 | 작업 id | 브랜치 | head | 다음 단계 |
|---|---|---|---|---|
| 통합 | T-059 · T-060 · T-067 · T-074 | `feat/T-059-paper-docs` (PR #209) | `64357cd` 또는 그 뒤 3층 값 커밋(`git fetch` 뒤 `git rev-parse origin/feat/T-059-paper-docs`) | 통합 지시서 `Docs/Integration/Integration_2026-11-17_PaperDocs.md` 로 **새 통합 칩** — 3장 8번(3층)부터. 메인 트리가 이미 그 브랜치면 그대로, 아니면 `git switch feat/T-059-paper-docs`. 채택된 것: 판정서 이유 줄 위아래 9(의도한 차이), 타이틀 직원 걸음소리 끄기 커밋 `64357cd`(사용자 지시 — 보고서에 "사용자 지시로 더한 코드 커밋"으로). 보고서가 저장소에 없으면 2층 결과는 `Game/Builds/captures/t059/` 의 그림으로 다시 정리한다 |

## 아티팩트 (모두 옛 계정 소유)

새 계정에서 고칠 일이 생기면 로컬 사본을 고쳐 **새 아티팩트로** 게시하고 문서의 링크를 바꾼다. `*` 표는 이번에 받아 둔 사본이다.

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

## 새 계정에서 먼저 할 일 (사용자)

- [ ] Claude 데스크톱 앱에 새 계정으로 로그인 → Code 탭에서 `C:\Unity\Workspace\jodalcheong` 을 연다
- [ ] 하네스 설치 확인 — 하네스 저장소 `C:\Unity\Workspace\claude-harness` 에서 `verify.ps1` 이 `RESULT: OK`(같은 Windows 사용자면 홈 `~/.claude/` 가 그대로라 그대로 OK 여야 한다. 아니면 README 의 설치 절차)
- [ ] 새 세션의 기본 권한 모드 · effort — 홈 `settings.json`(`permissions.defaultMode` · `effortLevel`) 이 그대로인지, 앱 Code 탭 설정도 새 계정에서 한 번 본다
- [ ] `gh auth status` 가 `yoonee123` 로그인인지
- [ ] Unity 를 켜고 `Window > MCP for Unity` → Start Server 뒤 새 세션에서 UnityMCP 도구가 보이는지(바인딩 H7)
- [ ] 새 브레인을 연다 — 첫 메시지:

```
[브레인] 역할: jodalcheong 브레인. /pc-handoff 이어받기 — 최신 인계서 Docs/Handoff/Handoff_2026-11-17_AccountMove.md 와 하네스 저장소 C:/Unity/Workspace/claude-harness/Docs/Harness/Harness_Procedures.md 를 읽고 이어받아라. 같은 PC 에서 Claude 계정만 바뀌었다. 사용자에게는 항상 한국어로 쓴다.
```

## 다음 할 일

0. **새 브레인 첫 일**: `pc-handoff` 3장(이어받기). 같은 PC 라 보드 상태 파일이 그대로다 — `import` 는 확인용이고 `ALLOW` 또는 충돌 없음이어야 한다. 앞 브레인 보관은 **옛 계정의 세션이라 할 수 없다.** 메인 트리에서 열렸으면 `EnterWorktree path .claude/worktrees/brain-1030`(메인 트리는 통합 세션과 Unity 에디터의 것). 칩은 `start_session` 으로 열고(`cwd` 는 `C:\Unity\Workspace\jodalcheong` — 통합은 `use_worktree: false`, 디자인 칩은 `use_worktree: true`) 곧바로 `detach_session`. 사용자는 **칩을 지시할 때 띄우기**를 바란다
1. **PR #209 확인** — `gh pr view 209` 가 MERGED 면 보고서 PR(`docs/integration-report-paper-docs`)이 올라왔는지 보고 diff 를 본 뒤 머지. 열려 있으면 위 "남은 칩" 표대로 새 통합 칩
2. **디자이너 그림 둘** — 구매요청서(P01) 새 그림(T-071) · 엔딩 배경(T-072). 오면 한 통합 지시서로(그림은 사용자가 `Game/Assets/Art/` 에 넣는다 → `merge_deny`, 사용자 직접 머지). 디자이너에게 전할 것은 `Docs/Design/ArtRequests.md` 5장
3. **최종 빌드**(11/19) — exe · 웹(itch.io), 노트북 전체화면 검은 화면(T-073) 재현 · 확인, 제출 ZIP(T-069 — 실행파일 폴더 + 웹 링크 문서 폴더, 25MB 넘으면 대용량 첨부, `Docs/Contest.md` "운영사무국 답")
4. **사용자 몫**: 다른 사람 플레이 테스트(T-024), 시연영상(T-025 — 콘티 `Docs/Submission/Video_Storyboard.md`, 마지막 빌드 뒤), 참가신청서 · 동의서(T-026 — 초안 `Docs/Submission/Application_Draft.md`), 디자이너에게 전달(ArtRequests 5장)
5. **남은 후보**: 정책 카드 문구의 업무계획 원문 대조(T-019), 작은 고침(창 위아래 띠 T-035 · 내열 상태 글 두 줄 · 소리 표에 없는 순간)
