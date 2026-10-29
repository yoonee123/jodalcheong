# 통합 보고: 압착실 기능 — R02 압착실 · P02 클립보드 · T01 압착 (T-032)

담당: 개발 (통합) · 2026-10-29

- 세션: `[통합] 압착실 기능 통합 (10-29)` — 메인 작업 트리 `C:/Unity/Workspace/jodalcheong`, Unity 에디터 `Game@d6034536075d6fc1`
- 입력: `Docs/Integration/Integration_2026-10-29_PressRoom.md` (1~5장, 6장 덧붙임 6-1·6-2(보류)·6-5)
- 명세·S3·`task_guard` 상태 전이 없음 (하네스 바인딩 H6). Jira 반영 해당 없음 (H6)
- 코드 PR: [#9](https://github.com/yoonee123/jodalcheong/pull/9) `feat/T-032-press-room` → `main`, 사용자가 이 세션 채팅에서 "머지" 승인 → `gh pr merge 9 --merge --delete-branch` (`--admin` 없음)
  - 머지 커밋 `711e4aa`, head `db57efc`
  - 커밋 3개: `d90f292` 기능 · `6e5b609` 글꼴 자동 연결 좁힘(브레인 요청) · `db57efc` 화면 용어(사용자 확정값)

## 1. 만든 것

배치는 Figma 압착실 프레임 `31:63`, 그림체는 아티팩트 "조달 압축시험실 2D"다(6-1). 업체·판정 규칙(`Rules`), 일차·점수(`Career`), 압착 시험 상태 기계(`PressTest`)는 2D 시험실 코드를 그대로 썼다(1-3).

| 파일 | 내용 |
|---|---|
| `Room/PressRoom.cs` (신규) | 방 흐름: 클릭(탭) 이동, 물건을 누르면 걸어가서 열기, A·D·E·Space·Esc·Enter 보조, 물건 위 표시와 직원 말풍선, 클립보드 업체 선정(첫 시험 전까지 변경), 압착 시험 시작(횟수 −1)·그만두기, 판정 바로, 1일차 2건 뒤 또는 경고 3회면 처음부터. 문·클립보드 도트 그림(층 따로) |
| `Room/PressRoomUI.cs` (신규) | 안내 문구, 오른쪽 위 일차·일시정지(모양만), 표시·말풍선, P02 클립보드 창, T01 제어반, 시험 도장, 판정 카드(P03 전까지 임시) |
| `Room/RoomTouch.cs` (신규) | 방 누르기 판 (마우스·터치 같은 포인터 이벤트, 끌기 포함) |
| `View/PressBay2D.cs` | 벽·바닥(`PaintRoom`)과 프레스 틀을 다른 층으로 나눔. `backdrop`(벽 그리기)·`leverX`(레버 자리) 설정. 오브젝트를 옮겨도 입자·섬광이 따라온다. 기본값이면 옛 씬과 같다 |
| `View/Worker2D.cs` | 발 위치 `FootX`·`FaceLeft`·걷기 두 박자. 기본값이면 옛 씬과 같다 |
| `Campaign.cs` | `IssueDay`: 함정이 처음 나오는 일차 (체크리스트용) |
| `Editor/LabRoomProtoSceneBuilder.cs` | 메뉴 `Tools > 조달 검수 > 시제품: 압착실 이동 씬 다시 만들기`가 새 압착실을 만든다 |
| `Proto/LabRoomProto.cs` | 삭제 (10/28 걷기 시제품 → `Room/PressRoom` 으로 대체, `git rm`) |
| `Scenes/LabRoomProto.unity` | 위 메뉴로 다시 만듦 (텍스트 편집 없음) |

판단한 것:

- **판정 카드는 방을 막지 않는 창**으로 두었다(왼쪽 위 안내 문구 아래, 문·클립보드 위). 판정 뒤에도 걸어 다닐 수 있어서 클립보드·프레스를 누르면 "이 요청서는 끝났어요"가 나오고, 카드의 "다음 요청서"(Enter)로 다음 건을 받는다(1-1 2·5·7번을 함께 만족시키려고).
- **사무실 문**은 누르면 "사무실은 아직 준비 중이에요" 말풍선 (1-2 에서 통합이 고름).
- **레버**를 Figma 레버 자리(x 160~164)에 맞추려고 프레스 기준 12도트 왼쪽으로 옮겼다(호스가 길어짐). 직원은 2D 시험실과 같은 거리(18)로 레버 앞에 선다.
- **천장 조명**은 압착실에서만 x 120·190·260 으로 옮겼다 — 처음 자리(90·196·296)는 오른쪽 위 "1일차" 글자와 겹쳤다.
- **물건 위 표시**는 말풍선·제어반이 떠 있을 때 숨기고, 판정 뒤에는 문에만 띄운다(2층에서 겹침을 보고 정함).
- **합격 뒤 부숴 보기**: 합격하는 순간 판정 카드가 뜨고, 레버 앞을 떠나기 전까지 계속 눌러 부술 수 있다 (Screens T01 초기안을 따름).
- **AI 분석기**는 상점 전이라 클립보드에 넣지 않았다(1-1 3번).
- **글꼴: 자동 연결만 있음(파일 없음, OS 글꼴).** 씬 메뉴가 `Assets/Art/Fonts` 에서 파일 이름에 `TmonMonsori` 가 든 글꼴만 연결한다(브레인 요청으로 좁힘). 글꼴 PR 은 사용자 결정("글꼴은 나중에")으로 만들지 않았다(6-2 보류).

## 2. 2층 확인 (통합 혼자, Play Mode)

모두 `LabRoomProto.unity` Play 에서 확인했다. 포인터는 `ExecuteEvents` 로 실제 `RoomTouch`·버튼에 이벤트를 보냈고(레이캐스트 맨 위가 방 누르기 판인 것도 확인), 키보드는 에디터에 포커스가 있을 때 Input System 상태 이벤트로 넣었다.

| 1-1 | 항목 | 결과 |
|---|---|---|
| 1 | 바닥 클릭 이동 (x 40 으로 걸어가 왼쪽을 봄) · 물건 클릭(문·클립보드·레버)이면 걸어가서 바로 열기 | 통과 |
| 1 | 키보드: A 걷기, E 열기(프레스 앞으로 걸어가 말풍선), Space 가압, Esc 그만두기, Enter 다음 요청서 | 통과 (D·1·2·3·0 은 같은 코드 꼴이라 따로 넣어 보지 않음) |
| 2 | 표시 "업체 고르기"·"시험하기"·"사무실로" / 말풍선 "먼저 업체를 골라야 해요"·"오늘 시험 횟수를 다 썼어요"·"이 요청서는 끝났어요"·"사무실은 아직 준비 중이에요" | 통과 |
| 3 | 클립보드 열기·닫기, 업체 3곳 나란히, 체크리스트(1일차는 너무 싼 입찰가만), 남은 시험·경고, 업체 바꾸기(시험 전 가능, 시험 뒤 불가) | 통과 |
| 4 | 압착: 시작 때 횟수 −1(2→1), 그만두기(횟수 안 돌아옴, 업체 잠김), 가압 버튼 누르고 있기 → 합격, 합격 뒤 계속 눌러 파괴(기준의 139%) | 통과 |
| 5 | 판정: 합격 → 계약 체결(+15), 기준 미달 → 납품 반려(+3, 적격 업체 파괴 하중을 시험용으로 기준의 80% 로 맞춤), 함정 업체 시험 없이 승인 → 감사 지적(−10·경고 +1), 정상 업체 시험 없이 승인 → 계약 체결(사고 대기 1건) | 통과 |
| 6 | 2건 뒤 처음으로 / 경고 3칸 뒤 처음으로 (1일차 2건으로는 경고 3이 안 나와 경고를 2로 맞춰 확인) | 통과 |
| 7 | 안내 문구 4단계 · 오른쪽 위 1일차 · 일시정지 모양 | 통과 |
| — | 옛 씬 `PressLab.unity` Play 시작 → 자동 플레이로 1건 합격·계약, 2건째 가압 (그림 예전 그대로) | 통과 |
| — | 콘솔 에러 (압착실 Play 3회·옛 씬 Play·머지 뒤 `main` 컴파일) | **0건** |

스크린샷은 `Game/Temp/Shots/`(git 밖, 이 PC 에만)에 있다: `r01_start` 첫 화면, `r03_clipboard`·`t02_terms_clip` 클립보드, `r05_test` 압착, `r07_press` 합격 뒤 파괴, `r08_audit`·`t03_terms_verdict` 감사 지적, `r09_fail` 납품 반려, `r12_stamp` 도장, `r14_final_start` 조명 고친 뒤.

## 3. 3층 (사용자) · 사용자 확정값

사용자에게 ① 걷는 속도·클릭 이동 느낌 ② 클립보드 비교·글자 읽기 ③ 압착 손맛을 부탁했고, 사용자는 따로 고칠 값 없이 "머지"로 답했다.

**사용자 확정값** (6-5, 사용자가 브레인 세션에서 확정 — 즉석 조정 D). 커밋 `db57efc` 하나로, **2층 확인(`d90f292`) 뒤에 더했다.** 그 뒤 컴파일 0·콘솔 0·Play 로 클립보드와 판정 카드를 다시 봤다.

| 파일 | 전 | 후 |
|---|---|---|
| `ProcurementRules.cs` 함정 이름 | 낙찰하한율 미만 | 너무 싼 입찰가 |
| `Room/PressRoomUI.cs` 체크리스트 | 입찰가가 예정가격의 84.2% 미만 | 입찰가가 예정가격의 84.2%보다 낮음 |
| `Room/PressRoomUI.cs`·`UI/LabUI.cs` 칸 이름 | 투찰 단말 | 입찰한 컴퓨터 |
| `Room/PressRoomUI.cs` 체크리스트 | 다른 업체와 같은 투찰 단말 (담합) | 다른 업체와 같은 컴퓨터로 입찰 (담합) |
| `ProcurementRules.cs` 품목 | 레미콘 공시체 / 공시체 압축강도 시험 | 레미콘 시료 / 시료 압축강도 시험 |
| `ProcurementRules.cs` 규격 | Ø100×200 mm · 200×100×60 mm · 1300×1000×950 mm | 지름 10 · 높이 20 cm · 가로 20 · 세로 10 · 높이 6 cm · 가로 130 · 세로 100 · 높이 95 cm |
| `ProcurementRules.cs`·`PressLabGame.cs` | 조달수수료 (수입·보유·누적·회수·요율 안내) | 수수료 |
| `ProcurementRules.cs` 정책 카드 | …물품 분야 낙찰하한율은 예정가격의 84.2%예요 / 같은 단말에서… | …실제로는 이 선을 '낙찰하한율'이라고 해요. 물품 분야는 예정가격의 84.2%예요 / 같은 컴퓨터에서… |
| `Campaign.cs` 아침 브리핑 | 새 함정 · 낙찰하한율: …84.2% 미만으로… / 투찰 단말이 같고… | 새 함정 · 너무 싼 입찰가: …84.2%보다 낮게… / 같은 컴퓨터로 입찰하고… |
| `ProcurementRules.cs` AI 표시 | 예정가격의 84.2% 미만 / 같은 단말에서 투찰 | 예정가격의 84.2%보다 낮음 / 같은 컴퓨터로 입찰 |
| `Room/PressRoomUI.cs`·`UI/LabUI.cs` 업체 카드 칸 이름 폭 | 96px | 120px ("입찰한 컴퓨터"가 두 줄로 꺾여서, 스타일 값) |

옛 씬(`PressLab.unity`)도 같은 문자열을 써서 함께 바뀐다(6-5).

## 4. 일어난 일 (복구함)

- **Input System 초기화 오류.** 에디터가 백그라운드일 때 키보드를 넣어 보려고 `InputSystem.settings` 를 메모리 사본으로 잠깐 바꿨다가 되돌렸는데, 그 임시 객체가 다음 도메인 리로드 때 사라지면서 Input System 이 `ArgumentNullException`(InputManager.RestoreStateWithoutDevices)으로 초기화에 실패했다. 숨은 `InputSystemObject` 의 저장 상태에 리로드를 견디는(`HideAndDontSave`) 기본 설정 객체를 리플렉션으로 넣고 스크립트를 다시 불러와 복구했다 — 그 뒤 Keyboard·Mouse 인식, 오류 0. 설정은 원래부터 파일이 아니었고(`AssetDatabase` 경로 없음) **프로젝트 파일은 바뀌지 않았다.** 같은 함정은 이 PC 의 Claude 메모리에도 적어 두었다
- **`runInBackground`**: Play 시험 때 켠 것이 PlayerSettings 에 남아 끝날 때마다 `false` 로 되돌렸다. `Game/ProjectSettings/ProjectSettings.asset` 은 바뀌지 않았다

## 5. 범위

`git diff --stat origin/main...feat/T-032-press-room` (머지 전) — 17개 파일, +1826 −247. 모두 편집 허용 목록 안(`Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**`, 메뉴로 다시 만든 `Game/Assets/Scenes/LabRoomProto.unity`). `Game/ProjectSettings/`·`Game/Packages/`·빌드 설정 변경 없음.

```
 Game/Assets/Scenes/LabRoomProto.unity              | 333 ++++++++-
 .../Scripts/Editor/LabRoomProtoSceneBuilder.cs     |  68 +-
 Game/Assets/Scripts/PressLab/Campaign.cs           |   7 +-
 Game/Assets/Scripts/PressLab/PressLabGame.cs       |  12 +-
 Game/Assets/Scripts/PressLab/ProcurementRules.cs   |  24 +-
 Game/Assets/Scripts/PressLab/Proto/LabRoomProto.cs | 160 -----
 .../Scripts/PressLab/Proto/LabRoomProto.cs.meta    |   2 -
 .../Scripts/PressLab/{Proto.meta => Room.meta}     |   2 +-
 Game/Assets/Scripts/PressLab/Room/PressRoom.cs     | 535 ++++++++++++++
 .../Assets/Scripts/PressLab/Room/PressRoom.cs.meta |   2 +
 Game/Assets/Scripts/PressLab/Room/PressRoomUI.cs   | 769 +++++++++++++++++++++
 .../Scripts/PressLab/Room/PressRoomUI.cs.meta      |   2 +
 Game/Assets/Scripts/PressLab/Room/RoomTouch.cs     |  50 ++
 .../Assets/Scripts/PressLab/Room/RoomTouch.cs.meta |   2 +
 Game/Assets/Scripts/PressLab/UI/LabUI.cs           |   4 +-
 Game/Assets/Scripts/PressLab/View/PressBay2D.cs    |  83 ++-
 Game/Assets/Scripts/PressLab/View/Worker2D.cs      |  18 +-
```

## 6. 확인하지 못한 것 · 다음에 볼 것

- 키보드 D·1·2·3·0 은 따로 넣어 보지 않았다 (A·E·Space·Esc·Enter 와 같은 코드 꼴)
- 웹 빌드·실제 폰 터치는 보지 않았다 (빌드는 T-004). 화면 꽉 채우기(T-035)는 하지 않았다 — 여백은 지금처럼 카메라 배경색
- 판정 카드·도장은 P03(11/05) 전까지 임시다. 사무실 문 빛남(2.4)도 11/05

## 7. 정리 (규약 4장 7단계)

이번 라운드에는 S2·S3 칩이 없어 보관 요청한 칩이 없다.

| 대상 | 결과 |
|---|---|
| 워크트리 `.claude/worktrees/brain-harness` | 지움 (`git worktree remove`). 지우기 전에 HEAD `9a8576a`(지시서와 같음)·커밋 안 된 파일 없음·그 폴더를 쓰는 열린 세션 없음(`list_sessions`)을 확인 |
| 로컬 `worktree-brain-harness`·`docs/harness-binding` | 지움 (`git branch -d`, 둘 다 `origin/main` 에 머지됨) |
| 로컬 `docs/schedule-press-room` | 이미 없었다 |
| 로컬·원격 `feat/T-032-press-room` | 머지 때 `--delete-branch` 로 지워짐 |
| **원격 `docs/harness-binding`** | **못 지움.** `main` 에서 `git push origin --delete docs/harness-binding` 을 하자 훅이 막았다: "차단(G-main): `main` 브랜치에서 `git push` 을 실행하지 않는다. 작업 브랜치(feat/*, fix/*, docs/*)를 만들고 PR 로 올린다. main 갱신은 PR 머지 뒤 `git pull --ff-only` 로만 한다." 다른 브랜치에서 같은 명령으로 돌아가지 않았다 — 브레인이 정한다(예: GitHub 웹에서 사용자가 지우기, 또는 다음 정리 목록) |
| 지우지 않음 | 메인 트리, `brain-1029` 워크트리와 `worktree-brain-1029`(지금 브레인), `bold-pare-916ab2` 워크트리와 `claude/bold-pare-916ab2`·`docs/design-day-screens`(돌고 있는 S2), `design-office-fbbc71` 워크트리와 `claude/design-office-fbbc71`(보관되지 않은 S2) |

`git branch --no-merged origin/main` 은 비어 있었다.

## 8. 진행 상태 문서에 바뀔 줄 (브레인이 고친다)

- `Docs/Tasks.md` T-032: "10/29 압착실(R02·P02·T01) 통합 중" → 머지됨(PR #9, `711e4aa`). "10/28 시제품 … A·D 이동, 클립보드 가까이 가면 [E] … Play Mode 에서 걷는 것은 아직 확인 전" → 압착실은 클릭 이동·클립보드·압착·판정까지 돌고 Play 확인함, 코드는 `Game/Assets/Scripts/PressLab/Room/`
- `Docs/Schedule.md` 10/29 칸 "R02 압착실 · P02 클립보드 · T01 압착" → 끝남

## 문서 영향

이 보고서 PR 에서 고친 정본 문서 (지시서 2장·6-5 편집 허용):

- `Docs/Design/Screens.md` 2.2 — 압착실 안내 문구 4단계(판정 뒤 "다음 요청서를 받으세요")
- `Docs/Design/Screens.md` 2.3 — 표시 문구·뜨는 거리 18도트·숨기는 때, 말풍선 문구, 누르는 판정 여유 4도트
- `Docs/Design/Screens.md` R02 — Figma 좌표, 서는 자리(문 26·클립보드 94·레버 앞 146), 걷는 범위·속도 초기값, 아직 없는 것(문 빛남·장비 덮개)
- `Docs/Design/Screens.md` P02 — 화면 표기(6-5: 너무 싼 입찰가·입찰한 컴퓨터·같은 컴퓨터로 입찰), 요약에 합격기준, 업체 버튼 문구·잠김, 승인 꺼짐, 장비 사용 방법 문구, AI 분석기 아직 없음, 키보드 보조
- `Docs/Design/Screens.md` T01 — 누르고 있기 세 길(버튼·Space·방), Esc 그만두기, 합격 뒤 부숴 보기 구현 방식, 제어반 자리
- `Docs/Design/GameDesign.md` 3.9 — 10/29 압착실 구현 위치와 초기값(걷기 72도트/초·표시 거리 18·누르는 여유 4)
- `Docs/AI-Usage.md` — 개발 쪽 한 줄 (압착실 걷는 방·UI·씬 메뉴·화면 용어)

진행 상태 문서(`Docs/Tasks.md`·`Docs/Schedule.md`)는 고치지 않았다 — 8장.
