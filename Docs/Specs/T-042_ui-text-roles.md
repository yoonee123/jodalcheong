---
task: T-042
role: S2
---

# T-042 UI 바탕: 글꼴과 글자 역할 표 (유니티 쪽)

담당: 개발 (브레인) · 2026-10-30

- 작성: `[브레인] 조달청 진행 관리 (10-30 인계)`, 2026-10-30
- 받는 세션: `[S2] UI 글꼴·글자 역할 표 (T-042)`
- 대상 브랜치: `feat/T-042-ui-text-roles` — **T-041(PR #53)이 머지된 뒤의** `origin/main` 에서 딴다. 같은 UI 파일을 고치므로 그 전에는 시작하지 않는다(브레인이 머지를 확인하고 칩을 띄운다)
- 산출물: 글꼴 파일·코드, 구현 보고서 `Docs/Reviews/<날짜>_S2_T-042_UiTextRoles.md`
- 검증: S3 (이 명세 7장). 통합은 브레인이 쓰는 다음 통합 지시서로
- 짝 작업: **T-043**(시안 쪽 — 시안 HTML 을 같은 역할로 정리하고 겹쳐 보기 도구를 만든다, 디자인 S2). 두 작업은 같은 역할 표(`Docs/Design/Screens.md` 7.1)를 쓰고, 고치는 파일이 겹치지 않는다
- **언어: 사용자에게 하는 말과 보고서·커밋·PR 은 한국어로 쓴다**

## 1. 왜

사용자 지적(10/30): HTML 시안은 깔끔한데 게임 UI 는 정렬이 틀어지고, 같은 항목인데 글꼴이 다르다. 고칠 때마다 사용자 확인을 한 바퀴씩 더 돈다. 브레인이 찾은 원인은 셋이고, 이 작업은 앞의 둘을 바탕에서 없앤다(셋째는 T-043 과 바인딩 H7).

1. **글꼴이 시안과 다르다.** 시안은 웹 글꼴(제목 Do Hyeon·본문 IBM Plex Sans KR·숫자 DotGothic16)인데 게임은 OS 글꼴(맑은 고딕·Consolas)이다. 폭·높이·기준선이 달라 칸을 넘치고 위아래가 쏠린다. Consolas 에는 한글이 없어 "−138,000원" 한 덩어리 안에서도 숫자와 "원"의 글꼴이 다르다. 웹 빌드에는 OS 글꼴이 아예 없다
2. **글자 크기·글꼴을 호출마다 따로 정한다.** `UiKit.Label(…, 21, …, bold, mono)` 처럼 자리마다 숫자를 적어 같은 종류의 항목이 다른 모양이 된다. 넘치면 그 글자만 줄이고(`RoomUI.Sheets.cs` "OS 글꼴이 칸을 넘어서 32로"), 위아래가 쏠리면 그 칸의 여백을 비틀었다(위 17·아래 14 → 14·17)
3. 정렬을 눈으로만, 만든 세션이 직접 확인했다 → T-043 의 겹쳐 보기 도구와 바인딩 H7 의 "다른 눈" 점검

## 2. 편집 허용 경로

| 경로 | 무엇을 |
|---|---|
| `Game/Assets/Fonts/` (새 폴더) | 3장의 글꼴 셋·라이선스 둘, 그리고 Unity 가 임포트하며 만든 `.meta`(배치모드 임포트로 생긴 것 그대로 — 텍스트로 고치지 않는다) |
| `Game/Assets/Scripts/PressLab/UI/UiKit.cs` | 역할 표(4장) |
| `Game/Assets/Scripts/PressLab/Room/RoomUI.cs`, `RoomUI.Day.cs`, `RoomUI.End.cs`, `RoomUI.Sheets.cs`, `RoomUI.Shop.cs`, `PressRoomUI.cs` | 글자를 만드는 줄과 그 칸의 크기·여백 줄(5장). 글꼴을 받는 직렬화 필드(`RoomUI`) |
| `Game/Assets/Scripts/Editor/LabRoomProtoSceneBuilder.cs` | 새 글꼴 연결 |
| `Game/Assets/Scripts/Editor/` 새 파일 하나까지 | 글꼴 임포트 설정이 필요하면(3장) |
| `Docs/Credits.md` | 글꼴 두 줄 |
| `Docs/AI-Usage.md` | 한 줄 (날짜 · 개발 · Claude (Claude Code) · UI 글자 역할 표 코드 · `UiKit.cs`) |
| `Docs/Reviews/<날짜>_S2_T-042_UiTextRoles.md` | 구현 보고서 |

고치지 않는 것: `Game/Assets/Art/` 전부(제목 글꼴 파일 포함 — 디자이너 폴더), 씬·프리팹(`.unity`·`.prefab` — 씬은 통합이 메뉴로 다시 만든다), `.meta` 텍스트, `UI/LabUI.cs`·`UI/LabUI.Sheet.cs`(옛 한 화면 씬 — 지금처럼 컴파일되게만 둔다), `View/`, 규칙·흐름 코드(`ProcurementRules`·`Campaign`·`RoomGame`·`OfficeRoom`·`PressRoom` 등), `Game/Packages/`·`Game/ProjectSettings/`, `Prototypes/`. 고쳐야 할 것 같으면 파일·줄·이유를 보고서에 적는다.

## 3. 글꼴 (사용자 허락 2026-10-30)

- **받을 파일은 이 다섯뿐이다** (`https://raw.githubusercontent.com/google/fonts/main/` 아래, SIL OFL 1.1). 받은 뒤 바이트 크기가 아래와 같은지 확인한다. 다르면 넣지 말고 멈춰서 브레인에 보고한다

| 받는 곳 (`ofl/…`) | 크기 (바이트) | 넣는 이름 (`Game/Assets/Fonts/`) |
|---|---|---|
| `ibmplexsanskr/IBMPlexSansKR-Regular.ttf` | 2,797,100 | `font_ibmplexsanskr_regular.ttf` |
| `ibmplexsanskr/IBMPlexSansKR-Bold.ttf` | 2,875,584 | `font_ibmplexsanskr_bold.ttf` |
| `dotgothic16/DotGothic16-Regular.ttf` | 2,069,236 | `font_dotgothic16.ttf` |
| `ibmplexsanskr/OFL.txt` | 4,456 | `OFL_IBMPlexSansKR.txt` |
| `dotgothic16/OFL.txt` | 4,492 | `OFL_DotGothic16.txt` |

- 받은 파일은 저장소 밖 임시 폴더에 먼저 받고 크기를 본 뒤 옮긴다. 실행하지 않는다
- 임포트: 일반 `Font`(동적 글꼴), 글꼴 데이터를 빌드에 포함(웹 빌드에는 OS 글꼴이 없다). TextMeshPro 는 쓰지 않는다(제목 글꼴 라이선스가 포맷 변환을 막아 한 체계로 간다)
- **숫자 글꼴에 없는 글자(한글 등)는 본문 Regular 글꼴로 그린다** — 시안도 그렇게 보인다. 방법(임포트 설정의 대체 글꼴 이름, `UiKit` 쪽 처리 등)은 S2 가 고르고, 웹 빌드에서도 되는 근거와 함께 보고서에 적는다. 임포트 설정을 바꿔야 하면 `.meta` 를 텍스트로 고치지 말고 에디터 스크립트(`AssetImporter`)를 배치모드에서 돌려 만든다
- 제목 글꼴은 지금처럼 씬 메뉴가 `Game/Assets/Art/Fonts/` 에서 `TmonMonsori` 가 든 파일을 찾아 연결한다(그대로 둔다)
- 새 글꼴 셋도 씬 메뉴(`LabRoomProtoSceneBuilder`)가 `Game/Assets/Fonts/` 에서 찾아 `RoomUI` 에 연결한다. 실행할 때 `UiKit` 에 넣는다
- **글꼴이 하나라도 없으면 지금처럼 OS 글꼴로 돈다**(에러 없이). 옛 씬(`LabUI`)도 계속 돈다
- `Docs/Credits.md` 두 줄(IBM Plex Sans KR, DotGothic16): 날짜 · 이름(굵기) · 글꼴 (TTF) · 출처 URL(`https://github.com/google/fonts/tree/main/ofl/…`) · SIL Open Font License 1.1 — 상업 이용·게임 내장 허용, 라이선스 파일 동봉 · 쓰는 곳 `Game/Assets/Fonts/`, 임시(디자이너가 T-010 에서 본문 글꼴을 정하면 바꾼다) · 개발

## 4. 글자 역할 표 (`UiKit`)

- **정본은 `Docs/Design/Screens.md` 7.1.** 역할 이름·글꼴·굵기·크기·줄 간격을 그대로 옮긴다. 표의 값은 `UiKit` 한 곳에만 적는다
- 모양(권장 — 이름은 S2 가 더 낫게 바꿔도 된다. 바꾸면 보고서에 적는다):
  - `public enum TextRole { Hero, Title, Heading, Label, Body, BodyStrong, Caption, CaptionStrong, Tag, Number, NumberLarge, Code }` (`Tag` 는 10/30 T-043 결정으로 더함 — Screens 7.1)
  - 새 글자: `UiKit.Text(Component parent, string text, TextRole role, Color color, TextAnchor align = TextAnchor.UpperLeft, string name = "Text")`
  - 이미 만든 글자를 바꿀 때: `UiKit.Apply(Text t, TextRole role)`
  - 버튼: `UiKit.Button(…)` 이 크기 숫자 대신 역할을 받는다
- 굵게는 **Bold 글꼴 파일**로 그린다. `FontStyle.Bold`(가짜 굵게)를 쓰지 않는다. 제목·숫자 글꼴은 굵기가 하나다
- 줄 간격: 줄 사이 거리 = 크기 × 표의 값(px). legacy `Text.lineSpacing` 은 글꼴의 줄 높이에 곱하는 값이라 글꼴마다 환산한다
- **상하 가운데 보정**: 가운데 맞춤(`Middle*`) 글자는 글자 모양의 위아래 가운데가 칸 가운데에 오게 한다. 글꼴마다 한 번 계산해(예: `Font.RequestCharactersInTexture` 뒤 `GetCharacterInfo` 로 '가'·'0' 의 `minY`·`maxY` 와 `ascent`·`lineHeight` 비교) `UiKit` 안에서 적용한다. 계산 방법과 글꼴별 보정값을 보고서에 적는다
- 옛 `UiKit.Label(…, int size, …, bool bold, bool mono, …)` 는 옛 씬(`LabUI*.cs`)만 쓰게 남긴다. 새 게임 쪽(`Room/`)에서는 쓰지 않는다
- 색은 역할에 넣지 않는다(지금 팔레트 그대로). 맞춤도 자리마다 고른다

## 5. 화면 바꾸기

- 대상: 새 게임 쪽 UI 의 **모든 글자** — `RoomUI*.cs`·`PressRoomUI.cs` 가 만드는 것(오른쪽 위 일차·일시정지, 안내 문구, 머리 위 [E], 말풍선, P01~P04 펼침 창, S02~S06 하루 앞뒤 화면, T01 제어반, 승진 알림, 상점)
- 글자마다 역할을 고른다. 기준은 시안에서 그 글자가 무엇인지다(제목·칸 띠·값·금액·설명). 시안 파일: `Prototypes/screens/P01-P04_popups.html`, `R01_office.html`, `S02-S06_day.html`, `T01_press_pump.html`(읽기만). **같은 종류는 같은 역할** — 모든 창의 문서 제목은 `Title`, 모든 칸 띠 글자는 `Label`, 모든 금액·점수는 `Number`(칸 안 큰 값은 `NumberLarge`), 문서 번호는 `Code`
- 지금 코드의 땜질을 걷어낸다:
  - 칸에 넣으려고 줄인 크기 (예 `RoomUI.Sheets.cs` "OS 글꼴이 칸을 넘어서 32로", "시안 46 의 80%")
  - 글자마다 글꼴 바꾸기 (예 `verWarn.font = UiKit.Body`, `t.font = UiKit.Mono`)
  - 위아래 가운데를 맞추려 칸마다 비튼 여백
  - 새 글꼴이면 시안 크기가 들어가야 정상이다
- **글자가 칸에 안 들어가면 그 글자만 줄이지 않는다**(Screens 7.1). 칸을 넓히거나 줄을 바꾼다. 문구를 줄이거나 칸 배치를 바꿔야 하면 하지 말고 보고서 "브레인이 정할 것"에 적는다
- 사용자 확정값 중 글자 크기에 관한 것(T-041 `d28dc37` "합격기준 내용 글자 80%" 등)은 역할로 옮기면서 보고서에 "확정값 → 역할" 대응을 적는다. 통합 때 사용자와 다시 본다
- 규칙·흐름·문구는 바꾸지 않는다

## 6. 구현 보고서

`Docs/Reviews/<날짜>_S2_T-042_UiTextRoles.md` 에:

1. 화면별 대응표 — 화면 · 글자(무엇) · 전(크기·글꼴·굵기) · 역할. T-043 시안 쪽과 통합이 이 표로 맞춘다
2. 걷어낸 땜질 목록 (파일:줄, 무엇)
3. 칸에 안 들어가 넓히거나 줄을 바꾼 곳
4. 숫자 글꼴의 한글 처리 방법과 웹 빌드 근거, 상하 가운데 보정 방법과 글꼴별 값
5. 브레인이 정할 것 (역할이 애매한 글자, 문구를 줄여야 하는 칸, 표에 없는 역할이 필요한 곳)
6. 7장 합격 기준을 스스로 확인한 결과

## 7. 합격 기준 (S3 가 본다)

1. 배치모드 컴파일 오류 0 (바인딩 H7 명령, 로그에서 `error CS` 검색). 새로 생긴 경고 0
2. `Game/Assets/Scripts/PressLab/Room/` 에 `fontSize`·`.font =`·`fontStyle`·`FontStyle.Bold`·`UiKit.Label(` 이 없다(grep 결과를 보고서에)
3. `UiKit` 의 역할 값이 Screens 7.1 과 같다(이름·글꼴·굵기·크기·줄 간격 하나씩 대조)
4. 굵게는 Bold 글꼴 파일이고, 숫자 글꼴에 없는 한글이 본문 글꼴로 그려지는 경로가 있다(웹 빌드 포함 근거)
5. 상하 가운데 보정이 `UiKit` 한 곳에 있고, 칸마다 여백을 비튼 땜질이 남지 않았다(보고서 2번 목록과 diff 대조)
6. 글꼴 파일 다섯이 3장의 이름·바이트 크기로 있고, `.meta` 는 Unity 가 만든 것이며, Credits 두 줄이 있다
7. 글꼴이 없을 때 OS 글꼴로 도는 코드 경로가 있고, 옛 씬(`LabUI`)이 컴파일된다
8. `git diff --stat origin/main` 이 2장 편집 허용 안에만 있다
9. 규칙·흐름 코드가 바뀌지 않았다

화면이 시안과 맞는지는 S3 가 볼 수 없다(워크트리에 에디터가 없다). 그것은 통합이 겹쳐 보기(T-043 도구, 바인딩 H7)로 본다.

## 8. 하지 않는 것

- 씬을 텍스트로 고치거나 Unity 에디터 화면을 조작하지 않는다(배치모드 컴파일·임포트만)
- 시안 HTML 을 고치지 않는다(T-043 몫)
- 색·칸 배치·문구를 바꾸지 않는다
- 위 다섯 말고 다른 파일을 받지 않는다

## 9. 순서

1. 시작 확인 → `git fetch origin` → `git switch -c feat/T-042-ui-text-roles origin/main` → `origin/main` 에 T-041 이 머지돼 있는지 확인(`git log --oneline origin/main | Select-String "T-041"`), 없으면 멈추고 브레인에 보고 → `task_guard start T-042 --role S2`
2. 글꼴 받기·크기 확인 → `Game/Assets/Fonts/` 에 넣기 → 배치모드로 임포트·컴파일
3. `UiKit` 역할 표 → 화면 바꾸기 → 배치모드 컴파일
4. 커밋(첫 줄 `[Feat] UI 글꼴과 글자 역할 표 (T-042)`) → 푸시 → `gh pr create --base main` → 보고서 커밋·푸시 → `git switch --detach` → `task_guard set T-042 IMPLEMENTED --role S2` → 브레인에 한 줄(PR 번호·head 해시)
