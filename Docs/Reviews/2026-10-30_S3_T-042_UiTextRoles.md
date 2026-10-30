# T-042 검증 보고: UI 글꼴과 글자 역할 표 (유니티 쪽)

담당: 개발 (S3) · 2026-10-30

- 세션: `[S3] T-042 글자 역할 검증` · 명세 `Docs/Specs/T-042_ui-text-roles.md` 7장 · 정본 `Docs/Design/Screens.md` 7.1 (`origin/main` — #69 의 10/30 브레인 결정 줄 포함)
- 대상: PR [yoonee123/jodalcheong#66](https://github.com/yoonee123/jodalcheong/pull/66) `feat/T-042-ui-text-roles`, **head `52cf1a2bb34ffbaf9f9fc38ee4c4519053478904`** (`git switch --detach origin/feat/T-042-ui-text-roles` 뒤 `git rev-parse HEAD` 로 확인)
- 구현 보고 `Docs/Reviews/2026-10-30_S2_T-042_UiTextRoles.md` (1·2·4·5장 대조)
- 볼 수 없는 것: 화면이 시안과 맞는지 (워크트리에 에디터 없음) — 통합이 겹쳐 보기(바인딩 H7)로 본다. 이 세션은 배치모드 컴파일과 읽기 전용 측정 메뉴만 돌렸다

## 판정: 조건부 통과 — 합격 기준 1~9 모두 충족, 머지 전 재작업 없음

명세 7장 아홉 항목이 모두 근거와 함께 맞다. "조건"은 통합이 겹쳐 보기·웹 빌드에서 볼 작은 것 넷(4장)이고, 코드를 고칠 일은 아니다.

## 1. 합격 기준 (명세 7장)

| # | 기준 | 결과 | 근거 |
|---|---|---|---|
| 1 | 배치모드 컴파일 오류 0, 새 경고 0 | 통과 | 바인딩 H7 명령 그대로(새 Library, 첫 임포트 140초, exit 0). 로그 `error CS` 0건 · `warning CS` 0건 |
| 2 | `Room/` 에 `fontSize`·`.font =`·`fontStyle`·`FontStyle.Bold`·`UiKit.Label(` 없음 | 통과 | `Game/Assets/Scripts/PressLab/Room` 에서 `fontSize\|\.font\s*=\|fontStyle\|FontStyle\.Bold\|UiKit\.Label\(` → **0건**. 더 넓게 `<size=\|lineSpacing\|mono:\|bold:\|UiKit.Mono\|UiKit.Body\|FontOverride\|Label(` 도 0건. 옛 `Label`·`FontOverride`·크기 숫자 `Button` 은 `UI/LabUI.cs`·`LabUI.Sheet.cs` 에만 남았다 |
| 3 | 역할 값 = Screens 7.1 | 통과 | 아래 2장 표 — 열둘의 이름·글꼴·굵기·크기·줄 간격이 모두 같다 |
| 4 | 굵게는 Bold 파일, 숫자 글꼴의 한글이 본문 글꼴로 (웹 근거) | 통과 | 3장 측정 재현. 웹 빌드는 실제로 만들어 보지 않았다(S2 도 같다) → 4장 ③ |
| 5 | 상하 가운데 보정이 `UiKit` 한 곳, 비튼 여백 없음 | 통과 (작은 것 하나) | 보정은 `UiKit.cs` `Measure`(184–210) · `TextBox`(237–293) 한 곳. S2 보고 2장 목록 28줄을 diff 와 하나씩 대조해 모두 걷혔다. 다만 목록에 없는 P02 업체 이름 머리 칸 여백 위 8 · 아래 10 이 남았다 → 4장 ② |
| 6 | 글꼴 파일 다섯(이름·바이트), `.meta` 는 Unity, Credits 두 줄 | 통과 | 아래 2.1 표. `.meta` 는 Unity 표준 형식(`TrueTypeFontImporter` · `TextScriptImporter` · `folderAsset`)이고, 이 세션의 배치 임포트 뒤에도 `.meta` 변경 0 (`git status` 깨끗). Credits 두 줄 · AI-Usage 한 줄 있음 |
| 7 | 글꼴이 없을 때 OS 글꼴로, 옛 씬 컴파일 | 통과 | `UiKit.FontOf`(140–149): 제목 없음 → 본문 Bold 파일(그것도 없으면 본문 + 굵게 칠하기), 본문 없음 → `OsBody`, 숫자 없음 → `OsMono`. `Measure` 는 `font == null` 이면 기본값. `RoomUI.cs:29-30` 직렬화 필드 → `:65-68` 에서 `UiKit` 에 넣음(비면 null). 씬 메뉴 `Assign`(null 그대로 넣음), `UiFontSetup.Set` 은 파일이 없으면 경고만. `LabUI*.cs` 변경 없음, 컴파일 오류 0 |
| 8 | `git diff --stat` 이 2장 편집 허용 안 | 통과 | 2.2 — 3점 비교 24 파일 모두 허용 경로 |
| 9 | 규칙·흐름 코드 안 바뀜 | 통과 | 2.3 — 규칙·흐름 파일 변경 0, `Room/` UI 여섯 파일의 바뀐 줄은 모두 글자·칸 줄 |

## 2. 대조 자료

### 2.0 역할 값 (`UiKit.cs:75-90` ↔ Screens 7.1)

| 역할 | 7.1 글꼴 · 굵기 · 크기 · 줄 간격 | `UiKit.Spec` | 측정에서 실제로 잡힌 글꼴 |
|---|---|---|---|
| Hero | 제목 · 하나 · 120 · 1.0 | Display · 120 · 1.0 | font_tmonmonsori |
| Title | 제목 · 하나 · 64 · 1.0 | Display · 64 · 1.0 | font_tmonmonsori |
| Heading | 제목 · 하나 · 46 · 1.05 | Display · 46 · 1.05 | font_tmonmonsori |
| Label | 제목 · 하나 · 32 · 1.1 | Display · 32 · 1.1 | font_tmonmonsori |
| Body | 본문 · Regular · 26 · 1.35 | Body · 26 · 1.35 | font_ibmplexsanskr_regular |
| BodyStrong | 본문 · Bold · 26 · 1.35 | BodyBold · 26 · 1.35 | font_ibmplexsanskr_bold |
| Caption | 본문 · Regular · 21 · 1.3 | Body · 21 · 1.3 | font_ibmplexsanskr_regular |
| CaptionStrong | 본문 · Bold · 21 · 1.3 | BodyBold · 21 · 1.3 | font_ibmplexsanskr_bold |
| Tag | 본문 · Bold · 17 · 1.1 | BodyBold · 17 · 1.1 | font_ibmplexsanskr_bold |
| Number | 숫자 · 하나 · 28 · 1.15 | Data · 28 · 1.15 | font_dotgothic16 |
| NumberLarge | 숫자 · 하나 · 44 · 1.0 | Data · 44 · 1.0 | font_dotgothic16 |
| Code | 숫자 · 하나 · 21 · 1.2 | Data · 21 · 1.2 | font_dotgothic16 |

열둘 모두 같다. `enum TextRole`(`UiKit.cs:10`)의 이름·순서도 명세 4장 권장 그대로다. #69 가 7.1 에 더한 것은 "쓰는 곳" 글과 결정 한 줄뿐이고 값은 그대로다.

7.1 "쓰는 곳"과 10/30 결정 대조(코드에서 확인): R02 시험 도장 = Hero(`PressRoomUI.cs:105`), S02 일보 제호 = Title · S03 오림 제호 = Label, 제목 패 = Heading, 문서 아래 버튼 = BodyStrong(`FootButton`), P02 이름 띠 = Tag, P02 머리 값 = BodyStrong, 가상 표기 = Caption, T01 계기 숫자 = NumberLarge, 권고사직 = Heading, "준비 중"·"보유" 는 Caption(`RoomUI.Shop.cs` — 숫자 역할에 한글 문구 없음).

### 2.1 글꼴 파일 (명세 3장)

| 파일 (`Game/Assets/Fonts/`) | 명세 바이트 | 실제 바이트 | `.meta` |
|---|---|---|---|
| `font_ibmplexsanskr_regular.ttf` | 2,797,100 | 2,797,100 | guid `78d0ff65…`, `includeFontData: 1`, 대체 글꼴 → Bold(`4e2798ec…`) |
| `font_ibmplexsanskr_bold.ttf` | 2,875,584 | 2,875,584 | guid `4e2798ec…`, `includeFontData: 1`, 대체 글꼴 없음 |
| `font_dotgothic16.ttf` | 2,069,236 | 2,069,236 | guid `571baf4a…`, `includeFontData: 1`, `fontNames: [DotGothic16, IBM Plex Sans KR]`, 대체 글꼴 → Regular(`78d0ff65…`) |
| `OFL_IBMPlexSansKR.txt` | 4,456 | 4,456 | `TextScriptImporter` |
| `OFL_DotGothic16.txt` | 4,492 | 4,492 | `TextScriptImporter` |

라이선스 파일 첫 줄: "Copyright © 2017 IBM Corp. …" · "Copyright 2020 The DotGothic16 Project Authors …", 9줄 "SIL OPEN FONT LICENSE Version 1.1". `Game/Assets/Fonts.meta`(폴더) · `Scripts/Editor/UiFontSetup.cs.meta` 도 Unity 형식이다.

### 2.2 변경 범위 (`git diff --stat origin/main...HEAD`, 합류점 `54320aa`)

24 파일, +1298 −231: `Docs/AI-Usage.md`(+1) · `Docs/Credits.md`(+2) · `Docs/Reviews/2026-10-30_S2_T-042_UiTextRoles.md` · `Game/Assets/Fonts.meta` · `Game/Assets/Fonts/` 열(글꼴 셋 · 라이선스 둘 · `.meta` 다섯) · `Scripts/Editor/LabRoomProtoSceneBuilder.cs` · `Scripts/Editor/UiFontSetup.cs`(+ `.meta`, 새 파일 하나) · `Scripts/PressLab/Room/` 여섯(`PressRoomUI.cs` · `RoomUI.cs` · `.Day` · `.End` · `.Sheets` · `.Shop`) · `Scripts/PressLab/UI/UiKit.cs`. 모두 명세 2장 안이다. 씬·프리팹·`Game/Assets/Art/`·`Packages`·`ProjectSettings`·`Prototypes/`·`View/`·`LabUI*` 변경 없음.

### 2.3 규칙·흐름 (명세 2장 "고치지 않는 것")

- `ProcurementRules` · `Campaign` · `RoomGame` · `OfficeRoom` · `PressRoom` · `View/` · `LabUI*`: diff 에 없다
- `Room/` UI 여섯 파일의 바뀐 줄을 모두 읽었다. 글자 만드는 줄(`UiKit.Label` → `UiKit.Text(…, TextRole)`), 칸 여백, 크기 인자를 뺀 내부 함수 서명(`FootButton` · `Tag` · `TotalPanel` · `Eval` · `HeadTitle` · `Sum`), 칸 배치 셋(아래)뿐이다. 이벤트 · 판정 · 점수 · 흐름 줄은 없다
- 문구가 바뀐 곳은 셋이고 모두 근거가 있다: S05 통지 제목 줄 바꿈 `"인사위원회 회부\n결과 통지"`(7.1 "줄을 바꾼다"), P02 이름 띠 `"입찰가"` → `"입찰가 · 예정가격 대비"`와 값 `"예정가격의 n%"` → `"n%"`(7.1 의 10/30 T-042 결정 줄)
- `RoomUI.Shop.cs` 가격 줄은 `priced` 변수로 나눴을 뿐 같은 값이다(준비 중 · 보유 · 가격). 나눈 이유는 역할을 바꾸려고(Number ↔ Caption)

### 2.4 재작업 셋 (구현 보고 5장 1~3, head `52cf1a2`)

| # | 브레인 결정 | 코드 |
|---|---|---|
| 1 | P02 입찰가 한 줄: 값 "27,000,000원  84.2%", 이름 띠 "입찰가 · 예정가격 대비" | `PressRoomUI.cs:343` keys[0], `:345` 값 칸 역할(입찰가 Number), `:493` `$"{Rules.Won(v.Bid)}  <color={muted}>{v.Rate * 100:F1}%</color>"` — 글자 안 크기 바꾸기 없음 |
| 2 | P03 변화 위 두 칸 + 아래 경고 한 줄 | `RoomUI.Sheets.cs:121` `Cells(…, { "평가 점수", "수수료", "경고" }, false, 2, true)` (cols 3 → 2, 셋째 칸이 아래 줄) |
| 3 | S03 직급 칸 넓히기 | `RoomUI.Day.cs:280` `UiKit.Size(col, flexW: 1)` — `prefW: 0` 을 빼 칸 폭 = 내용 폭 + 남는 폭 나눔. P04 도 같은 `Eval` |

## 3. 측정 재현 (기준 4 · 5)

`-executeMethod Jodal.PressLab.EditorTools.UiFontSetup.Report` 를 배치모드로 한 번 돌렸다(읽기 전용 — 임시 GameObject 를 만들고 지운다, 에셋 저장 없음, 12초, exit 0, `error CS` 0 · Exception 0). 결과는 S2 보고 4장 표와 **모든 칸이 같다**:

- 역할 열둘의 lineSpacing · 두 줄 거리 · 칸 높이(목표와 같음) · Dy · Cut · 보정 뒤 맞춤별 가운데 어긋남(최대 0.9px) — S2 4.4 표 그대로
- 숫자 역할 '원': 24×28 · 앞으로 가는 폭 25 = 본문 Regular 24×28 · 25, OS 맑은 고딕 25×28 · 28 과 다르다 → **본문 Regular 로 그려진다**. '0' 은 16×26 · 14 (DotGothic16)
- 숫자 글꼴 대체 이름 `DotGothic16, IBM Plex Sans KR`
- BodyStrong 글꼴 `font_ibmplexsanskr_bold` · 굵게 칠함 False. 영문 폭 본문 307 · 본문+`<b>` 318 · Bold 파일 318 → `<b>`(막대 아래 "n점" · 다음 직급까지 · 인사위원회 회부 — `RoomUI.Day.cs:179,301-302`, `RoomUI.End.cs:203-204`)도 진짜 Bold 파일로 그려진다
- 줄 바꿈: 칸 240 · 360 · 480 에서 9 · 6 · 5 줄, 낱말 가운데서 바뀐 곳 0

웹 빌드 근거(S2 4.1): 대체 글꼴이 이름이 아니라 에셋 참조(`fallbackFontReferences`, guid)로 걸려 있어 빌드에 함께 들어가는 구조다 — `.meta` 에서 확인했다. 실제 웹 빌드는 이 세션도 만들지 않았다.

## 4. 통합이 볼 것 (조건)

1. **구현 보고 5장 "남은 것"** — 첫 업체 입찰가 칸에 AI 표시("AI · 예정가격의 84.2%보다 낮음")가 붙으면 첫 열 이름 띠가 "입찰가 · 예정가격 대비"로 길어져 두 줄이 된다(S2 어림 402 > 324). 첫 업체가 너무 싸고 AI 분석기를 쓴 때만. 문구는 규칙 코드(`ProcurementRules` 의 `Finding`)라 S2 가 고치지 않았다 — 겹쳐 보기에서 보고 정한다. 같은 장의 **S03 넘김 길이**(Hero 120 · Label 띠 · NumberLarge 로 1일차부터 길어짐)와 **P03 감사 지적 · 경고 3회 넘김**(어림 70px, 브레인 결정으로 허용)도 겹쳐 보기에서 본다
2. **P02 업체 이름 머리 칸 여백 위 8 · 아래 10** (`PressRoomUI.cs:358`) — 가운데 맞춤 글자(업체 이름, Label) 하나를 담는 칸인데 위아래가 다르다. T-041 3층(`ec3ac4c`, OS 글꼴 때)에서 9 · 7 → 8 · 10 으로 바뀐 값이라 OS 글꼴용 맞춤이었을 수 있다. S2 보고 2장(걷어낸 것)에도 "그대로 둔 것"에도 없다. 지금 `UiKit` 보정 위에서는 글자가 칸 가운데보다 약 1px 위에 앉는다 — 바인딩 H7 기준(몇 px 는 고치지 않는다)으로는 고칠 일이 아니고, 겹쳐 보기에서 눈에 띄면 값(H8 D)으로 9 · 9 처럼 맞춘다. 나머지 위아래가 다른 여백 19곳은 시안 CSS 값(칸 9 · 10 = `.cells div`, 상태 칸 10 · 12 ≈ 시안 8 · 10, 쪽지 18 · 19 등), 글자 칸이 아닌 바깥 여백, 또는 S2 가 이유를 적고 남긴 것(P02 이름 띠 5 · 4 — 아래 맞춤 글자의 꼬리 잘림 수정)이다
3. **웹 빌드에서 한 번** — 숫자 글꼴의 한글('원' · '점' · '건')과 `<b>` 가 본문 글꼴로 그려지는지. 근거는 구조(에셋 참조)뿐이고 실제 웹 빌드는 S2 · S3 모두 만들지 않았다
4. **구현 보고서 한 줄이 재작업 전 그대로다** — 2장 `PressRoomUI.cs:492` 줄의 "지금" 칸이 `Sized(Caption)` 인데, 재작업(5장 1) 뒤 코드는 글자 안 크기 바꾸기 없이 값과 같은 Number 다(1장 표와 5장은 맞다). 통합 보고서의 "문서 영향"에서 바로잡으면 된다

## 5. 일어난 일

- 배치 Unity 가 프로젝트를 열며 `Game/ProjectSettings/EditorBuildSettings.asset` · `ShaderGraphSettings.asset` 을 다시 썼다. `git diff` 내용 차이 0(줄 끝 LF → CRLF 경고만)이라 `git restore` 로 되돌렸다. 글꼴 `.meta` 는 다시 쓰이지 않았다
- 검증 중 `origin/main` 이 #70(`Docs/Design/Briefs/2026-10-30_FigmaSvg.md` 하나)으로 나갔다 — 7.1 과 무관
- 배치 Unity 두 번 모두 앞에서(foreground) 돌렸다. `find_worktree_procs.ps1 -Path <이 워크트리>` → 후보 0 (메인 트리의 에디터 · MCP 만 NOTE)
- 코드 · 검증 대상 브랜치는 고치지 않았다. 이 보고서만 `docs/s3-t042-report` 브랜치에서 올린다
