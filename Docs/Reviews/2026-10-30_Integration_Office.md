# 통합 보고: 사무실 묶음 — R01 사무실 · P01 구매요청서 · P03 판정 · P04 요청서 결과 · 공통 요소 (T-032)

담당: 개발 (통합) · 2026-10-29~30

- 세션: `[통합] 사무실 묶음 (T-032 office)` — 메인 작업 트리 `C:/Unity/Workspace/jodalcheong`, Unity 에디터 `Game@d6034536075d6fc1`
- 입력: `Docs/Integration/Integration_2026-10-29_Office.md` (1~5장, 6장 덧붙임 "상호작용 방식 바꾸기")
- 명세·S3·`task_guard` 상태 전이 없음 (하네스 바인딩 H6). Jira 반영 해당 없음
- 코드 PR: [#17](https://github.com/yoonee123/jodalcheong/pull/17) `feat/T-032-office` → `main`. 사용자가 이 세션 채팅에서 "머지" 승인 → `gh pr merge 17 --merge --delete-branch` (`--admin` 없음)
  - 머지 커밋 `fa3a86c`, head `fe523e9`
  - 커밋 6개: `92ba44d` 기능 · `a6e35de` 사용자 확정값(정책 카드 머리) · `177c0ec` 사용자 확정값(말풍선 1.7초) · `a8261d7` 기능(6장 상호작용 방식) · `f31553d` 사용자 확정값(말풍선 1.2초, [E] 상자 빼기) · `fe523e9` 기능(6-1 [E] 모양: 도트 글자)

## 1. 만든 것

요청서 한 건이 사무실(R01)에서 시작해 압착실(R02)을 거쳐 사무실로 돌아와 끝난다 (Screens 1.1 "요청서 하나"). 한 씬 안에 두 방을 두고 지금 방만 켠다(1-4 초기안).

| 파일 | 내용 |
|---|---|
| `Room/RoomGame.cs` (신규) | 한 판 흐름: 일차·점수(`Career`)와 요청서(`Round`), 요청서 단계(기다림 → 팩스 울림 → 자동으로 받으러 감 → P01 읽기 → 실험실로 → 판정 → 결과), 방 바꾸기(문 앞 0.12초 → 어두워짐 0.18초 → 방 바꿈 → 밝아짐 0.22초, 4계단), P03·P04 연결, 마지막 요청서·경고 3회 뒤 처음부터 |
| `Room/OfficeRoom.cs` (신규) | R01: 팩스 차례(하루 시작 1.0초·P04 뒤 1.2초 기다림, 울림 0.8초, 자동 이동 110도트/초·입력 막음, 받는 0.25초), 책상 다시 보기, 문 3개(이번 요청서의 실험실 문만 열림, 낙하실·내열실 잠김), 말풍선, 안내 문구, 돌아오면 P04 |
| `View/Office2D.cs` (신규) | 사무실 그림: 시안의 `drawOfficeBg`·`drawFax`·`drawDesk`·`drawDoor`·`drawDoorPlate` 를 그대로 옮기고 물건마다 층을 따로 둠(문패·빛남 테두리도 따로). 실험실 이름·색 `Labs` |
| `Room/RoomUI.cs` (신규) | 방들이 함께 쓰는 화면 글자: 오른쪽 위 일차·일시정지(120×120, 모양만), 왼쪽 위 안내 문구(시안: 44px + 4px 외곽), 말풍선(시안 모양, 1.2초), 머리 위 도트 [E], 문패 글자, 페이드, 알림, 겹침 순서(Slot) |
| `Room/RoomUI.Sheets.cs` (신규) | 펼침 창 P01 구매요청서·P03 판정·P04 요청서 결과 (뒤의 방 어둡게, 오른쪽 위는 위에 남음) |
| `Room/RoomWalker.cs` (신규) | 걷기 공통(클릭 이동·A·D·자동 이동·범위까지만 걷기). 압착실 걷기를 옮김 |
| `Room/PressRoom.cs` | 일차·점수는 RoomGame 에서 받음. 사무실 문으로 실제로 사무실에 감("준비 중" 말풍선 없앰). 임시 판정 카드 대신 P03(시험했으면 도장 0.8초 뒤), P03 을 닫으면 사무실 문 빛남(층 따로). 판정 뒤 부숴 보기는 그대로, 부순 뒤 1.6초에 제어반을 닫음 |
| `Room/PressRoomUI.cs` | 압착실 창(P02 클립보드·T01 제어반·시험 도장)만 남김. 공통 글자는 RoomUI 로, 임시 판정 카드는 지움 |
| `View/PixelLayer.cs` | 빛남 테두리 `Glow` (시안 glow) |
| `UI/UiKit.cs` | 점선·꼬리 스프라이트, 글자 여덟 방향 외곽, 섞은 색, 움직임 도우미 |
| `ProcurementRules.cs` | 다음 직급까지 `RankSpan`. 정책 카드 머리 "조달청에서는"(사용자 확정값) |
| `PressLabGame.cs`·`UI/LabUI.Sheet.cs` | 옛 씬 상점 AI 카드 머리 "조달청에서는"(사용자 확정값), 주석 |
| `Editor/LabRoomProtoSceneBuilder.cs` | 메뉴 이름을 `Tools > 조달 검수 > 시제품: 사무실·압착실 씬 다시 만들기`로 바꾸고 두 방을 한 씬에 만든다 |
| `Scenes/LabRoomProto.unity` | 위 메뉴로 다시 만듦 (텍스트 편집 없음) |

판단한 것:

- **씬 이름·메뉴 (1-4):** 씬은 그대로 `Scenes/LabRoomProto.unity`, 메뉴 이름만 "사무실·압착실 씬"으로 바꿨다(새 이름을 만들면 옛 씬이 고장 난 채 남아서). 빌드 설정은 바꾸지 않았다
- **방 구조:** 방은 모두 켠 채 씬에 저장하고(Awake 에서 그림을 다 그려 두려고) 시작할 때 사무실만 남긴다. 직원 그림은 방마다 하나(사무실 직원은 2D 시험실 바닥 144 기준 그림이라 부모를 10도트 올림)
- **요청서 단계:** 판정 전에 사무실로 돌아갈 수 있다(문 빛남·"압착실로 가세요" 유지). 판정 뒤 사무실 문으로 돌아오면 화면이 밝아진 뒤 P04
- **P03 (시안 없음):** P01·P04 와 같은 서류 틀(폭 1000)에 Screens P03 칸을 맞췄다. 변화 세 칸은 실제로 바뀐 값(점수·수수료는 0 아래로 안 내려감), 이유는 판정 줄 중 수수료 줄을 뺀 것, 정책 카드는 P04 종합 점수 칸과 같은 어두운 칸. 경고 3회면 다음이 "처음부터 다시"
- **P04:** 직급 기준은 시안 예시(40·90) 대신 코드 값(0·30·70·115·160, 브레인 확인)
- **빛남:** 팩스는 새 요청서가 울릴 때부터 직원이 받을 때까지 테두리(시안은 울림 때 테두리가 없지만 Screens 2.4 "새 요청서 → 팩스 빛남"을 따름)
- **판정 뒤 제어반:** 레버 앞에서 계속 눌러 부숴 볼 수 있게 남기되, 부순 뒤 1.6초에 닫는다 — 제어반이 왼쪽 아래의 빛나는 사무실 문을 가려서(2층에서 보고 정함)
- **시안과 다른 값 (Unity 쪽 사정, 1-4):** 글꼴이 시안 Do Hyeon 이 아니라 OS 글꼴이라 넓다 → P01 합격기준 52→46px, P03·P04 도장 옆 품목·업체 이름 칸 194→90px, P03 변화 칸은 이름 위·값 아래. 안내 문구 뒤로 천장 조명이 조금 비친다(시안과 같은 자리)
- **화면 꽉 채우기(T-035)·글꼴·소리는 하지 않았다** (1-3)

## 2. 2층 확인 (통합 혼자, Play Mode)

모두 `LabRoomProto.unity` Play 에서 확인했다. 포인터는 `ExecuteEvents` 로 실제 `RoomTouch` 에 이벤트를 보냈고(레이캐스트 맨 위가 방 누르기 판인 것도 확인), 키보드 E 는 에디터에 포커스가 있을 때 Input System 상태 이벤트로 넣었다. 스크린샷은 `Game/Temp/Shots/`(git 밖, 이 PC 에만).

| 1-2 / 6장 | 항목 | 결과 |
|---|---|---|
| 1 | 사무실 배경·팩스·책상·문 3개·문패·직원이 시안 배치·그림과 같음 (시안을 내장 브라우저로 1280×720 에 띄워 나란히 비교) | 통과. 다른 점은 글꼴, 상호작용 표시(6장으로 바뀜) |
| 2 | 팩스 울림(흔들림·울림 표시·빛남) → 받은 요청서가 나온 팩스로 자동 이동 → P01, 자동 이동 중 다른 곳을 눌러도 무시(150 에서 오른쪽을 눌러도 58 까지 감), 책상에 요청서 → 책상 누르면 P01 다시 | 통과 |
| 3 | P01 칸(오늘 1/2건·문서 번호·수요기관·품명·규격·수량·예정가격·합격기준과 압착실 꼬리표·가상 표기·닫기), 닫으면 압착실 문 빛남·안내 "압착실로 가세요" | 통과 |
| 4 | 받기 전 문 → "먼저 요청서를 받아야 해요", 다른 문 → "이번 요청서는 압착실에서 시험해요", 낙하실·내열실 잠김(자물쇠·회색 문패) | 통과 |
| 5 | 압착실 문 → 걸어가 문 열림 → 어두워졌다 밝아지며 압착실(사무실 문 앞), 압착실 사무실 문 → 사무실(압착실 문 앞) | 통과 |
| 6 | 합격 → 도장 0.8초 뒤 P03(계약 체결) → 다음 → 사무실 문 빛남·"사무실로 돌아가세요". 시험 없이 승인 → 바로 P03. 함정 업체 → 감사 지적(경고 +1). 경고 3칸 → "처음부터 다시" → 사무실 처음(경고를 2로 맞춰 확인) | 통과 |
| 7 | 돌아오면 P04(품목·업체·도장·변화·오늘·누적·직급·막대) → 확인 → 1.2초 뒤 다음 팩스. 2건째 P04 버튼 "하루 정산으로" → 알림과 함께 1일차 처음부터 | 통과 |
| 8 | 오른쪽 위 일차·일시정지 120×120, 안내 문구 단계(사무실 4·압착실 4), 문 하이라이트 3곳 | 통과 |
| 9 | 물건마다 층 따로(사무실 배경·문패 3·문 3·문 빛남 3·책상·팩스·팩스 빛남, 압착실 사무실 문 빛남) | 통과 |
| 10 | 펼침 창 뒤 방 어둡게(픽셀로 재 봄: 벽 39→28), 오른쪽 위는 위에 남음 | 통과 |
| — | 합격 뒤 P03 을 닫고 계속 눌러 부숴 보기(기준의 117%) → 1.6초 뒤 제어반 닫힘 | 통과 |
| 6-1 | 머리 위 도트 [E] — 압착실 문 앞(밝은 회색)·어두운 벽 앞 모두 보임, 터치 흉내(`showKeys` 끔)에서는 안 뜸 | 통과 |
| 6-2 | 범위 경계: 책상(70~120) 136 에서 [E] 뜸·137 에서 안 뜸. 137 에서 책상 누르기 → 136 까지 걷고 P01. 100 에서 누르기·키보드 E → 걷지 않고 P01. 160 에서 압착실 문 → 178 까지 걷고 방 이동. 압착실 26 에서 클립보드 → 70 까지 걷고 P02, 70 에서 프레스 → 140 에서 시험 시작·레버 앞 146 | 통과 |
| — | 옛 씬 `PressLab.unity` Play → 자동 플레이로 1건 합격·계약, 2건째 시험 | 통과 |
| — | 컴파일 오류 (각 커밋마다, 머지 뒤 `main` 도), 콘솔 에러 (Play 마다, 머지 뒤 `main`) | **0건** (아래 4장의 시험 스크립트 오류는 게임 오류가 아니라 빼고 셈) |

## 3. 3층 (사용자) · 사용자 확정값

사용자에게 ① 사무실 → 압착실 → 사무실 한 바퀴 ② P04 ③ 사무실이 시안과 같은 느낌을 부탁했고, 이어 6장 재작업 뒤 ① 머리 위 [E] ② 범위 ③ 범위 밖 누르기를 부탁했다. 사용자 답: "묶음 ok", 범위 "ok", 말풍선이 문패를 가리는 것은 "괜찮아"(그대로).

**사용자 확정값** (즉석 조정 D, 2층 확인 커밋 뒤에 더한 값만 담은 커밋):

| 커밋 | 파일 | 전 | 후 |
|---|---|---|---|
| `a6e35de` | `ProcurementRules.cs` 정책 카드 머리 (판정·사고 소식) | 실제로는 · ○○ / 실제로는 / 실제로는 · 품질점검 확대 | 조달청에서는 · ○○ / 조달청에서는 / 조달청에서는 · 품질점검 확대 |
| `a6e35de` | `PressLabGame.cs` 옛 씬 상점 AI 카드 머리 | 실제로는 · 조달행정 AI | 조달청에서는 · 조달행정 AI |
| `177c0ec` → `f31553d` | `Room/RoomUI.cs` 직원 말풍선 시간 | 2.4초 | 1.7초 → **1.2초** |
| `f31553d` | `Room/RoomUI.cs` 머리 위 표시 | 어두운 칩 + 노란 E 키 배지 + 꼬리 | 상자·테두리·꼬리 없이 흰 글자 "[E]" (뒤 `fe523e9` 가 도트 그림으로 바꿈) |

**6-1 모양:** 사용자 요청("흰색 도트 느낌의 [E], 테두리·상자 빼기") + 브레인 승인(10/30 메시지) — 3×5 도트 글자 + 1도트 외곽. 값이 아니라 코드라 기능 커밋 `fe523e9` 로 따로 두었다(흰 도트 PanelInk, 검정 INK 외곽, 도트 1 = 6px, 1080p 66×42, 직원 x 를 도트 칸에 맞춤).

3층에서 받은 요청 중 값이 아닌 두 가지(머리 위 [E], 범위·그 자리에서 열기)는 원문 그대로 브레인에 넘겼고(공유 메모 `2026-10-30_office-3층-feedback.md`), 브레인이 지시서 6장으로 이번 PR 재작업을 정했다.

다음 묶음 시안(하루 앞뒤 화면 S02~S06)에 대한 사용자 피드백 8개도 3층 중에 받아 원문 그대로 브레인에 넘겼다(공유 메모 `2026-10-30_day-sheet-feedback.md`). 통합은 시안을 고치지 않았다.

## 4. 일어난 일

- **Unity 가 중간에 다시 시작됐다(10/30 오전).** 이 세션의 Unity MCP 연결이 끊겨 한동안 컴파일 확인을 에디터 로그(`Editor.log` 의 `Tundra build success`)로 했고, 사용자가 서버를 다시 띄운 뒤 도구가 돌아왔다
- **시험 스크립트 오류:** Unity 가 다시 시작되며 `Game/Temp` 가 지워져, 통합의 시험 스크립트(`EditorApplication.update` 에 건 감시)가 없는 폴더에 쓰다가 콘솔에 `DirectoryNotFoundException` 을 냈다. 게임 코드 오류가 아니다 — 폴더를 다시 만들고 콘솔을 비운 뒤 다시 확인했다
- **다른 세션이 에디터를 잠깐 썼다:** 디자인 S2 세션이 사용자 요청·승인으로 LabRoomProto Play 를 멈추고 PressLab 씬을 Play 해 화면 한 장을 찍은 뒤 LabRoomProto 를 다시 열어 두었다(브레인 알림). 통합이 `git status`(뜻밖의 변경 없음)·씬 dirty 아님·`PlayerSettings.runInBackground` False 를 확인하고 이어 갔다
- **펼침 창 뒤 어둡게가 약해 보였다:** 프로젝트가 Linear 색 공간이라 어두운 방 위의 70% 판이 눈에 덜 띈다. 픽셀로 재 보니 벽 39→28 로 어두워져 시안(39→26)과 비슷하다 — 고치지 않았다
- **`runInBackground`:** Play 시험 때 켠 것을 끝날 때마다 `false` 로 되돌렸다. `Game/ProjectSettings/ProjectSettings.asset` 은 바뀌지 않았다

## 5. 범위

`git diff --stat 3194553 fe523e9` (브랜치를 딴 `origin/main` → PR head) — 21개 파일, +2443 −659. 모두 편집 허용 목록 안(`Game/Assets/Scripts/PressLab/**`, `Game/Assets/Scripts/Editor/**`, 메뉴로 다시 만든 `Game/Assets/Scenes/LabRoomProto.unity`). `Game/ProjectSettings/`·`Game/Packages/`·빌드 설정 변경 없음.

```
 Game/Assets/Scenes/LabRoomProto.unity              | 519 ++++++++++++++-------
 .../Scripts/Editor/LabRoomProtoSceneBuilder.cs     |  59 ++-
 Game/Assets/Scripts/PressLab/PressLabGame.cs       |   4 +-
 Game/Assets/Scripts/PressLab/ProcurementRules.cs   |  15 +-
 Game/Assets/Scripts/PressLab/Room/OfficeRoom.cs    | 312 +++++++++++++
 .../Scripts/PressLab/Room/OfficeRoom.cs.meta       |   2 +
 Game/Assets/Scripts/PressLab/Room/PressRoom.cs     | 298 ++++++------
 Game/Assets/Scripts/PressLab/Room/PressRoomUI.cs   | 352 +-------------
 Game/Assets/Scripts/PressLab/Room/RoomGame.cs      | 209 +++++++++
 Game/Assets/Scripts/PressLab/Room/RoomGame.cs.meta |   2 +
 Game/Assets/Scripts/PressLab/Room/RoomUI.Sheets.cs | 407 ++++++++++++++++
 .../Scripts/PressLab/Room/RoomUI.Sheets.cs.meta    |   2 +
 Game/Assets/Scripts/PressLab/Room/RoomUI.cs        | 380 +++++++++++++++
 Game/Assets/Scripts/PressLab/Room/RoomUI.cs.meta   |   2 +
 Game/Assets/Scripts/PressLab/Room/RoomWalker.cs    | 132 ++++++
 .../Scripts/PressLab/Room/RoomWalker.cs.meta       |   2 +
 Game/Assets/Scripts/PressLab/UI/LabUI.Sheet.cs     |   2 +-
 Game/Assets/Scripts/PressLab/UI/UiKit.cs           |  78 +++-
 Game/Assets/Scripts/PressLab/View/Office2D.cs      | 311 ++++++++++++
 Game/Assets/Scripts/PressLab/View/Office2D.cs.meta |   2 +
 Game/Assets/Scripts/PressLab/View/PixelLayer.cs    |  12 +
```

## 6. 확인하지 못한 것 · 다음에 볼 것

- 키보드는 E 만 직접 넣어 봤다(Space·A·D·Esc·Enter 는 같은 코드 꼴, 압착실 앞 통합에서 확인한 것)
- "조달청에서는" 머리는 컴파일만 확인했다 — 그 뒤 Play 에서 P03 정책 카드를 다시 열어 보지 않았다
- 압착실 프레스 쪽 범위는 직원이 150 까지만 걸어서 140~150(전에는 128~150)이다. 사용자는 범위 "ok" 라고 했지만 프레스만 따로 말한 것은 아니다
- 웹 빌드·실제 폰 터치는 보지 않았다(터치에서 [E] 숨김은 `Application.isMobilePlatform` 으로 가른다). 화면 꽉 채우기(T-035)는 하지 않았다
- 승진 알림(2.5)은 띄우지 않는다(1일차 2건 만점 30점이면 사무관이 되지만 알림 모양은 이번 범위 밖)
- 하루 정산(S03)·인사위원회(S05)·아침 브리핑(S02) 전까지는 마지막 요청서·경고 3회 뒤 1일차 처음부터 다시 한다

## 7. 정리 (규약 4장 7단계)

이번 라운드에는 S2·S3 칩이 없어(명세 없는 작업) 보관을 요청한 칩이 없다.

| 대상 | 결과 |
|---|---|
| 로컬·원격 `feat/T-032-office` | 머지 때 `--delete-branch` 로 지워짐 |
| 로컬 `claude/design-office-fbbc71` | 지움 (`git branch -d`). 지우기 직전에 그 칩 `[S2] 디자인: 사무실 시안 (R01)`(`local_f793e143…`)이 보관된 것(`list_sessions`), 어느 워크트리에도 잡혀 있지 않은 것(`git worktree list`, 그 폴더는 detached), `origin/main` 에 없는 커밋 0 을 확인 |
| **원격 `docs/harness-binding`** | **못 지움.** 기능 브랜치(`feat/T-032-office`)에서 `git push origin --delete docs/harness-binding` 을 하자 자동 모드 분류기가 막았다: "Permission for this action was denied by the Claude Code auto mode classifier. Reason: [Git Destructive]". 우회하지 않고 사용자에게 GitHub 에서 지워 달라고 부탁했다 — 보고서를 쓰는 지금(10/30) 원격에 아직 있다(`7d492cc`, `main` 안에 있음) |
| 지우지 않음 | 메인 트리, 브레인 워크트리 `.claude/worktrees/brain-1029` 와 `worktree-brain-1029`, 하루 화면 시안 칩의 `bold-pare-916ab2` 워크트리와 `claude/bold-pare-916ab2`(열린 세션 `[S2] 디자인: 하루 앞뒤 화면 S02~S06`), 칩 폴더 `design-office-fbbc71`(앱 몫) |

`git branch --no-merged origin/main` 은 비어 있었다.

## 8. 진행 상태 문서에 바뀔 줄 (브레인이 고친다)

- `Docs/Tasks.md` T-032: 사무실 묶음(R01·P01·P03·P04·공통 요소·방 사이 이동·상호작용 방식) 머지됨 — PR #17, `fa3a86c`. 걷는 방 코드는 `Game/Assets/Scripts/PressLab/Room/`, 사무실 그림 `View/Office2D.cs`, 씬 `Scenes/LabRoomProto.unity`
- `Docs/Schedule.md` 11/05 칸(사무실 묶음) → 10/30 에 끝남

## 문서 영향

이 보고서 PR 에서 고친 정본 문서 (지시서 2장·6-3 편집 허용):

- `Docs/Design/Screens.md` 2.1 — 일차·일시정지 구현(120×120, 모양만, 펼침 창 위에 남음)
- `Docs/Design/Screens.md` 2.2 — 안내 문구 단계(사무실 4·실험실 4, 판정 뒤 "사무실로 돌아가세요"), 시안 모양
- `Docs/Design/Screens.md` 2.3 — 물건 위 표시 → 머리 위 도트 [E](터치에서는 안 뜸), 범위(물건 상자 ±16도트 ⚠), 그 자리에서 열기·범위까지만 걷기, 예외, 말풍선 문구(사무실 문구 추가)·1.2초, 문패를 가려도 됨. 10/29 압착실 구현 문단(18도트·글자 표시)을 바꿨다
- `Docs/Design/Screens.md` 2.4 — 빛남 구현(시안 glow, 층 따로, 빛나는 때)
- `Docs/Design/Screens.md` R01 — 좌표·직원 자리·팩스 차례 초기값·잠긴 문·방 바꾸기 시간·코드 위치
- `Docs/Design/Screens.md` P01·P03·P04 — 구현(칸·폭·시안과 다른 값). P03 정책 카드 "실제로는" → "조달청에서는"
- `Docs/Design/GameDesign.md` 3.9 — 10/30 구현(사무실·한 씬·상호작용 방식·초기값). 10/29 줄에서 "물건 위 표시가 뜨는 거리 18 도트"를 뺐다
- `Docs/AI-Usage.md` — 개발 쪽 한 줄 (사무실 걷는 방·창·공통 글자·도트 [E])
- `Docs/Design/GameDesign.md` 의 1·2장·3.5·3.8·5.1·6.1("실제로는" 등)은 브레인 PR 18 에서 반영됨

편집 허용 밖이라 고치지 않고 적기만 하는 것 (브레인이 고친다):

- `Docs/Design/Screens.md` R02 "압착실 구현 (10/29)" 줄 — "직원이 서는 자리는 문 26 · 클립보드 94 · 레버 앞 146"·"사무실 문 빛남과 장비 덮개는 아직 없다"가 낡았다. 서는 자리는 이제 들어올 때(문 26)와 시험 시작(레버 앞 146)에만 쓰고 물건은 범위로 쓴다(2.3), 사무실 문 빛남은 생겼다(2.4)
- `Docs/Design/Screens.md` P02 "화면 표기 (10/29)" 줄 — 판정의 '"실제로는" 정책 카드' → "조달청에서는"
- 진행 상태 문서(`Docs/Tasks.md`·`Docs/Schedule.md`)는 8장
