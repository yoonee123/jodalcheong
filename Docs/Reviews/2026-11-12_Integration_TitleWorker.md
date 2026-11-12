# 통합 보고: 타이틀 직원 자리 — 메뉴에 가리지 않게 (T-055)

- 작성: `[통합] 타이틀 직원 자리 (T-055)`, 2026-11-12
- 입력: `Docs/Integration/Integration_2026-11-12_TitleWorker.md`
- 대상 PR: [#161](https://github.com/yoonee123/jodalcheong/pull/161) `fix/T-055-title-worker` → 머지 커밋 `f5381df` (둘째 부모 `c23cb55`)
- 명세 없는 작업(바인딩 H6) — S3 없음, `task_guard` 상태 전이 없음

## 1. 고친 것

| 파일 | 내용 |
|---|---|
| `Game/Assets/Scripts/PressLab/Room/OfficeRoom.cs` | `ShowTitle()` 의 직원 자리 `FaxX` 122 → **`DeskX` 75**(책상 앞). 시작을 누르면 `Enter` 가 전처럼 하루 시작 자리 156 으로 옮긴다. 타이틀에서 문패 셋에 이름(`Labs.Names`)을 넣고 켠다, 말풍선 · [E] 는 숨긴다 |
| `Game/Assets/Scripts/PressLab/Room/RoomUI.Title.cs` | `ShowTitle(true)` 가 방 글자 층(`Layer.Room` — 문패 글자)을 켠다. 타이틀 층 아래라 메뉴 뒤에 깔린다. 타이틀을 떠나는 화면 이동(`Travel`)은 전처럼 `SetRoomMode` 가 이 층을 다시 정한다 |

- 자리는 지시서 권장(책상 앞 75) 그대로 — 찍어 보니 직원이 책상과 캐비닛 사이에 다 보이고 메뉴(도트 약 110~210)와 겹치지 않는다
- **범위 추가(사용자 직접 요청):** 사용자가 이 세션 채팅에서 "실험실 위 판넬에 글자가 안들어가는것도 수정해" — 타이틀에서 문패 판이 비어 있었다(문패 글자 층을 타이틀이 끈다). 지시서 편집 허용 파일 안에서 같은 PR 에 넣었고 브레인에 알렸다
- 압착실 문패는 판 자체가 시작 버튼에 조금 걸려 글자 아랫부분도 함께 가린다 — 타이틀 버튼 배치는 이번 범위 밖이라 그대로

## 2. 확인

- 에디터 컴파일 오류 0 (고친 뒤 · 머지 뒤 모두)
- Play → 타이틀 Game 창 1920×1080 `ScreenCapture`: **`Game/Builds/captures/title/S01_title.png`** (git 무시) — 직원 다 보임, 문패 글자 셋
- 자동 플레이(`AutoPilot`, 0일차부터): 타이틀 시작 → 0일차 연수 1~33 줄 → 1일차 아침 브리핑 → 1일차 요청서 2건 · 정산 · 상점 → 2일차까지. 콘솔 오류 · 경고 0
- 3층(사용자): 사진 한 장으로 직원 자리 · 문패 → "괜찮아"
- 사진은 머지 전에 포트폴리오 세션(`local_4117799e-…`)과 브레인에 경로를 보냈다(지시서 3장 4번)
- 시험 설정 되돌림: Game 창 1280×720, `PlayerSettings.runInBackground` false. 커밋 안 된 `Game/ProjectSettings/*.asset`(Unity 가 다시 쓴 값) · `Prototypes/storyboards/`(사용자 파일)는 건드리지 않음

## 3. 머지 · 정리

- 머지 전 메인 트리를 `main` 으로 옮겨 기능 브랜치를 놓았다(잡은 워크트리 없음). 사용자 승인("괜찮아, 머지") 뒤 `gh pr merge 161 --merge --delete-branch` → 원격 기능 브랜치 지워짐
- 머지 뒤 `git pull --ff-only` → `f5381df`, 에디터에서 씬 `LabRoomProto` 다시 엶 — 컴파일 오류 0, 콘솔 오류 0
- 로컬 `fix/T-055-title-worker` 지움(`origin/main` 에 들어 있음). 지우지 않음: 메인 트리, `.claude/worktrees/brain-1030`, 칩 워크트리 폴더, `Game/Builds/`, 원격 `feat/T-004-builds` · `docs/harness-binding` · `feat/T-030-art-apply-1`
- 보관할 칩 세션 없음(이 통합 하나)
- exe 는 다시 뽑지 않았다(지시서 1-2 — 다음 통합 때)

## 문서 영향

- `Docs/Design/Screens.md` S01: 구현 줄 "직원은 팩스 앞" → "직원은 책상 앞(11/12 T-055)", T-055 구현 줄 추가(문패 글자 포함) — 이 보고 PR 에서 고침
- `Docs/Tasks.md` T-055 줄은 브레인 몫(고치지 않음)
