# 통합 보고: 빌드 확인 — Windows exe 한 번 (T-004)

담당: 개발 (통합) · 2026-11-03

- 세션: `[통합] Windows exe 빌드 확인 (T-004)` — 메인 작업 트리 `C:/Unity/Workspace/jodalcheong`, Unity 에디터 `Game@d6034536075d6fc1`
- 입력: `Docs/Integration/Integration_2026-11-03_Builds.md`
- 코드 PR: [yoonee123/jodalcheong#96](https://github.com/yoonee123/jodalcheong/pull/96) `feat/T-004-builds` → `main` — `Game/ProjectSettings/` 를 바꿔 `merge_deny` 라 **사용자가 직접 머지**. 머지 커밋 `acdecd7`(둘째 부모 = PR head `bbe3ddc`), 커밋 1개
- 명세 없는 작업(하네스 바인딩 H6) — S3 없음, `task_guard.py` 상태 전이 없음. Jira 해당 없음
- 이번에는 **Windows exe 만**. 웹 빌드·성능·사양 확인(프레임·내장 그래픽·다른 PC)은 하지 않았다(11/03 사용자)

## 1. 만든 것

| 파일 | 하는 일 |
|---|---|
| `Game/Assets/Scripts/Editor/WindowsBuild.cs` (새) | 에디터 메뉴 `Tools > 조달 검수 > 빌드: Windows exe`. 방 구조 씬 `Assets/Scenes/LabRoomProto.unity` 하나를 64비트 **릴리스** exe 로 뽑아 `Game/Builds/win/JodalGeomsu/JodalGeomsu.exe` 에 두고, 실행 안내문 `실행 안내.txt` 를 써서 `Game/Builds/win/JodalGeomsu_Windows.zip` 하나로 묶는다. 지난 빌드 폴더를 먼저 비운다(켜 둔 게임이 있으면 멈추고 알린다). Burst 디버그 폴더(`조달 검수_BurstDebugInformation_DoNotShip`)는 ZIP 에서 뺀다. Play 중에는 하지 않는다. 배치모드: `-executeMethod Jodal.PressLab.EditorTools.WindowsBuild.Build` |
| `Game/ProjectSettings/EditorBuildSettings.asset` (에디터로) | 빌드 씬 목록 `PressLab.unity`·`SampleScene.unity` → `LabRoomProto.unity` 하나. 옛 씬 파일은 지우지 않았다. 빌드 메뉴도 씬을 직접 넘긴다 |
| `Game/ProjectSettings/ProjectSettings.asset` (에디터로) | 아래 표 |

### 1-1. Player 설정 (Windows, 에디터 `PlayerSettings` 로)

| 항목 | 전 | 후 |
|---|---|---|
| 회사 이름 | DefaultCompany | **jodalcheong** (⚠) |
| 제품 이름 | Game | **조달 검수** (⚠ 자리표시 — 게임 제목 T-011 이 정해지면 바꾼다) |
| 실행 파일 | — | `JodalGeomsu.exe` (빌드 메뉴의 출력 경로가 정한다) |
| 창 모드 기본 크기 | 1024×768 | 1280×720 (Alt+Enter 로 창 모드가 됐을 때 16:9) |
| 시작 화면 모드 | 전체 화면 창 · 원래 해상도 | 그대로 |
| `runInBackground` | false | 그대로 |
| 스크립팅 · API | Mono · .NET Standard | 그대로 |
| 스플래시 | "Made with Unity" 켜짐 | 그대로 (약 2초) |
| 웹(WebGL) 설정 | — | 건드리지 않음 |

- 제품 이름이 바뀌어 로그 위치가 `%USERPROFILE%\AppData\LocalLow\jodalcheong\조달 검수\Player.log` 가 됐다

### 1-2. ZIP 과 실행 안내문

- **ZIP 37.1 MB** (38,951,990 바이트) · 빌드 폴더 101.8 MB · 빌드 23초. 줄이는 일은 하지 않았다(이메일 한도 T-012 미정)
- ZIP 맨 위: `실행 안내.txt` 와 게임 폴더 `JodalGeomsu` 둘. 게임 폴더 안: `JodalGeomsu.exe` · `UnityPlayer.dll` · `UnityCrashHandler64.exe` · `JodalGeomsu_Data` · `MonoBleedingEdge` · `D3D12`
- 한글 파일 이름은 탐색기 ZIP 보기(Shell.Application)에서 `실행 안내` 로 바르게 보였다. 안내문은 UTF-8(BOM) · CRLF 라 메모장에서 바로 읽힌다
- 안내문 문구 (빌드 메뉴 코드 `WindowsBuild.Readme` 에 있다):

```
조달 검수 (가제) — 실행 안내

[실행]
1. 이 ZIP 파일의 압축을 먼저 풉니다. ZIP 을 연 채로 실행하면 켜지지 않을 수 있습니다.
2. 풀린 JodalGeomsu 폴더를 열고 JodalGeomsu.exe 를 더블클릭합니다.
   같은 폴더의 다른 파일·폴더도 함께 있어야 실행됩니다. exe 만 따로 옮기지 마세요.
3. 설치 없이 바로 화면 전체로 켜집니다.

[처음 실행할 때 Windows 보안 경고가 뜨면]
"Windows의 PC 보호" 파란 창이 뜰 수 있습니다.
창 안의 "추가 정보" 를 누른 뒤, 아래에 생기는 "실행" 버튼을 누르세요.

[조작]
- 모든 조작은 마우스 하나로 됩니다 (누르기 · 끌기 · 문지르기).
- 키보드는 보조입니다: 걷기 A·D (←·→), 물건 열기 E, 닫기 Esc, 낙하 시험 Space, 내열 시험 ↑·↓.
- 화면 오른쪽 위 일시정지 버튼: 계속하기 · 처음부터 · 소리 · 조작 안내.

[끄기]
Alt + F4 를 누르면 게임이 꺼집니다.

[필요 사양]
Windows 10 · 11 (64비트)
```

## 2. 2층 확인 (통합 혼자)

- 에디터 컴파일 오류 0(빌드 스크립트를 넣은 뒤, 머지 뒤 `main` 에서도). 자동 테스트는 이 저장소에 없다(EditMode 0건)
- exe 는 이 PC(16:10 화면, 논리 1536×960, RTX 5060 Laptop · D3D11)에서 직접 켜서 화면 조작으로 눌러 봤다. `Player.log` 는 첫 실행 것

| 지시서 1-1 | 확인 | 결과 |
|---|---|---|
| 1 빌드 씬 | 빌드 목록·빌드 메뉴 모두 `LabRoomProto` 하나. exe 가 타이틀(S01)로 시작 | 됨 |
| 2 Player 설정 | 1-1 표. 창 제목 "조달 검수", 전체 화면 창으로 시작 | 됨 |
| 3 빌드 메뉴 | `Tools > 조달 검수 > 빌드: Windows exe` 한 번에 exe + ZIP. 콘솔 `[빌드] Windows exe 완료 — 23초, 빌드 101.8 MB, ZIP 37.1 MB` | 됨 |
| 4 exe 실행 | 타이틀 → 시작 → **0일차 끝까지**(걷기 · 팩스 · 구매요청서 · 낙하실 · 업체 선정서 칸 읽기 · 고르기 · 시험하기 · 감개 · 낙하 시험 — 96 cm 모자람 · 105 cm 넘김 1/3 · 그다음 합격 · 판정서 · 요청서 결과 · "1일차로") → **1일차 정산까지**(압착 시험 — 밸브 핸들을 마우스로 돌려 합격, 두 번째 요청서는 시험 없이 승인) → 상점 → 2일차 아침 브리핑(검수일보 사고 소식 — 시험 없이 승인한 건) → 일시정지 · 조작 안내 펼침 · 처음부터 → 확인 → 타이틀 → 연수 건너뛰기 → 1일차 브리핑 → **Alt+F4 종료**(남은 프로세스 0) | 됨 |
| 4 `Player.log` | 오류·예외 **0**, 경고 **0** (`error`·`exception`·`missing`·`failed`·`warning` 검색) | 됨 |
| 5 빌드에서만 나는 문제 | 찾지 못했다 — 글꼴 넷(제목 티몬 몬소리체 · 본문 IBM Plex Sans KR 두 굵기 · 숫자 DotGothic16)이 모두 "글꼴 데이터 넣기" 켜짐이라 빌드에서도 그대로 그려졌고, 16:10 화면도 검은 여백 없이 꽉 찼다(위아래로 방을 더 보여 줌), 입력(마우스 · Space · E · Esc · Enter · Alt+F4) 정상, `Shader.Find`·`Resources.Load` 를 쓰지 않는다. **고친 코드 없음** | 해당 없음 |
| 6 자동 플레이 | `Dev/AutoPilot.cs` 가 `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` 이고 씬에 붙어 있지 않다. 릴리스 빌드의 `Assembly-CSharp.dll` 에 `AutoPilot` 이 없다(`RoomGame` 은 있음 — 대조) | 빌드에서 꺼져 있음 |

- 에디터 콘솔: 게임 오류 0. 경고 4 — URP 패키지 `Hidden/Light2D` 셰이더 컴파일 경고 2(빌드 중, 패키지 안), 빌드 중 에디터가 멈춰 MCP 연결이 끊긴 경고 2
- `runInBackground` 는 처음부터 false 였고 바꾸지 않았다. `InputSystem.settings` 건드리지 않음
- **사고 한 건**: 화면 조작 도중 Unity 에디터가 앞으로 나와, 게임 창을 다시 부르려고 연 `open_application` 이 exe 를 **하나 더** 켰다(3:21). 바로 그 창을 닫고(`CloseMainWindow`), 처음 켠 게임을 앞으로 가져와(`AppActivate`) 이어서 확인했다. 두 번째 실행은 `Player.log` 를 덮어쓰지 못했다(로그는 첫 실행 것 하나). 다음부터는 게임을 앞으로 부를 때 `open_application` 을 쓰지 않는다

## 3. 3층 — 사용자 확인

- 사용자가 ZIP 을 직접 풀어(`Game/Builds/win/JodalGeomsu_Windows/`) exe 를 켜 봤다. 켜짐 · 화면에 대한 지적은 없었다. 끄는 법은 머지 뒤 6번(게임 종료 버튼)으로 덧붙였다
- 사용자가 낸 요청 여섯은 **모두 게임 내용**(규칙 · 화면 구성 · 문구 · 조작)이라 T-004 범위 밖이고 H8 D 즉석 조정(값)도 아니어서 고치지 않고 **브레인에 한 번에 넘겼다**(홈 규약 4장 C, 공유 노트 `2026-11-03_integration-builds_user-feedback.md`). 원문:
  1. 튜토리얼이 생겼으니 좌측 상단 가이드 텍스트 삭제 — `hud.SetGuide` (`OfficeRoom.cs:297` · `LabRoom.cs:640`)
  2. 1일차에서도 검수일보 내용 — 예를 들면 특정 기관 혹은 장소에서 어떤 물품을 급하게 필요로 한다는 뉴스
  3. 구매요청서도 선택할 수 있게 — 서류 3개, 특정 서류는 잠긴 내열실·낙하실에서 시험하는 서류(처음에 잠겨 있는 실험실은 수수료가 더 높음 — 레벨 디자인 재설계), 구매요청서에 방향키, 넘긴 서류마다 열린 실험실이면 선택 · 닫혔으면 잠금, 합격기준은 그대로 두고 "사용할 실험실" 칸을 구매요청서 안에 따로
  4. Esc 안 먹는 문제 — 어디서인지는 말하지 않았다. 코드상 Esc 로 일시정지가 열리지 않는다(버튼으로만, `RoomGame.cs:488-495` 는 멈춰 있을 때만 Esc 를 받는다). 0일차 업체 선정서 Esc 닫기는 설계상 막힘. exe 에서 구매요청서 Esc 닫기는 됐다 → 빌드에서만 나는 문제는 아니다
  5. 타이틀에 "기관명 가상" 표기가 있으니 "(가상)" 빼기, 시 이름도 존재하지 않는 재밌는 지역명으로
  6. (PR #96 머지 뒤 덧붙임) 게임 종료 버튼도 있어야겠다 — 지금은 끝내기 버튼이 없고 Alt+F4 로만 꺼진다. 자리 후보 타이틀 S01 · 일시정지 P05, 웹 빌드에서는 `Application.Quit` 이 안 되니 숨김. 버튼이 생기면 실행 안내문 [끄기](`WindowsBuild.cs` 의 `Readme`)도 같이 고친다

## 4. 사용자 확정값

없음.

## 5. 머지 · 정리

- 사용자가 PR #96 을 직접 머지 → `git switch main` → `git pull --ff-only`(`2578f3c..acdecd7`) → 머지 커밋 둘째 부모 `bbe3ddc` = PR head 확인 → 에디터 다시 컴파일 · `LabRoomProto` 다시 열기 · 콘솔 오류 0 · 빌드 씬 · Player 설정 · 빌드 메뉴가 `main` 에 그대로
- 로컬 `feat/T-004-builds` 지움(`git branch -d`). **원격 `feat/T-004-builds` 는 남아 있다**(머지 때 지우지 않음 — 사용자 몫). 원격 `docs/harness-binding` 도 남아 있다(사용자 몫)
- 지우지 않은 것: 메인 트리, 브레인 워크트리 `brain-1030`, 칩 워크트리 `bold-pare-916ab2`·`design-office-fbbc71`·`design-tests-tune-5db14c`(앱 몫), `Game/Builds/`(다음에 다시 쓴다 — 사용자가 푼 `JodalGeomsu_Windows/` 폴더도 그 안)
- 커밋에 넣지 않은 것: `Game/ProjectSettings/TimeManager.asset`(Unity 가 다시 쓴 것, 값 같음), `Prototypes/storyboards/`(사용자 파일)
- 실행해 본 exe: 통합이 켠 둘은 모두 껐다. 보고 시점에 켜져 있는 하나(3:26, `Game/Builds/win/JodalGeomsu_Windows/` 에서 실행)는 사용자가 3층 확인으로 켠 것이라 건드리지 않았다

## 6. 남은 것

- 웹 빌드(T-004 의 웹 절반 · T-031)와 성능 · 사양 확인(프레임 · 내장 그래픽 780M · 다른 PC) — 이번에 하지 않음
- ZIP 크기 목표(이메일 첨부 한도, T-012) — 지금 37.1 MB
- 게임 안 "끝내기" 버튼은 없다(안내문에 Alt+F4) — 사용자가 있어야 한다고 했다(3장 6번)
- "Made with Unity" 스플래시(약 2초)는 설정 그대로
- 3장의 사용자 요청 여섯 — 브레인

## 문서 영향

- `Docs/PRD.md` 4.1 "제출 빌드" 줄 — 빌드 메뉴 · 출력 폴더 · ZIP 구성 · 실행 안내문 · 회사/제품 이름 · 시작 화면 모드 · ZIP 크기(37.1 MB)를 적었다 (**이 PR 에서 고침**)
- `Docs/AI-Usage.md` — 개발 쪽 한 줄(빌드 메뉴 코드) (**이 PR 에서 고침**)
- `Docs/PRD.md` 4.2 "exe ZIP 크기" 줄(⚠ 이메일 한도) — 이번 편집 허용 밖이라 그대로. 지금 크기 37.1 MB 를 적을지는 브레인
- 진행 상태 문서(브레인만): `Docs/Tasks.md` T-004 — Windows exe 절반 끝(빌드 메뉴 · 이 PC 실행 · `Player.log` 오류 0), 웹 절반 남음. 3장의 요청 여섯을 새 작업으로 더할지
