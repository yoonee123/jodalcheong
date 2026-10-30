# T-042 구현 보고: UI 글꼴과 글자 역할 표 (유니티 쪽)

담당: 개발 (S2) · 2026-10-30

- 세션: `[S2] UI 글꼴·글자 역할 표 (T-042)` · 명세 `Docs/Specs/T-042_ui-text-roles.md` · 정본 `Docs/Design/Screens.md` 7.1 (PR #65 의 10/30 결정 ①~⑫ 포함)
- 브랜치 `feat/T-042-ui-text-roles` (`origin/main` `e0b05d3` 위 — T-043 PR #64 머지 뒤) · PR [yoonee123/jodalcheong#66](https://github.com/yoonee123/jodalcheong/pull/66)
- 커밋: `[Feat] UI 글꼴과 글자 역할 표 (T-042)` · `[Feat] 글자 역할 표 10/30 결정 반영: Tag 역할 · 신문 제호 · 숫자 역할 안 한글 (T-042)` · `origin/main` 머지(T-043 #64) · `[Feat] 머지된 시안과 역할 맞춤 …` · 이 보고서
- 화면이 시안과 맞는지는 이 세션이 볼 수 없다(워크트리에 에디터 없음, 배치모드 컴파일·임포트만). 통합의 겹쳐 보기(바인딩 H7)로 본다

## 0. 한 것

| 파일 | 무엇 |
|---|---|
| `Game/Assets/Fonts/` (새) | `font_ibmplexsanskr_regular.ttf` · `font_ibmplexsanskr_bold.ttf` · `font_dotgothic16.ttf` · `OFL_IBMPlexSansKR.txt` · `OFL_DotGothic16.txt` 와 Unity 가 만든 `.meta` |
| `Game/Assets/Scripts/PressLab/UI/UiKit.cs` | `TextRole` 열둘과 값(한 곳), `UiKit.Text` · `Apply` · `Sized` · `SizeOf` · `LineHeight` · `InkInset`, 역할 버튼 `Button(…, TextRole, …)`, 글꼴 네 자리(`TitleFont` · `BodyFont` · `BodyBoldFont` · `NumberFont`), 측정과 `TextBox`(줄 칸 높이 · 상하 가운데) |
| `Game/Assets/Scripts/PressLab/Room/RoomUI*.cs` 다섯 · `PressRoomUI.cs` | 모든 글자를 역할로, 땜질 걷어냄(2장), `RoomUI` 글꼴 직렬화 필드 `bodyFont` · `bodyBoldFont` · `numberFont` (옛 `font` 필드는 뺐다 — 씬 메뉴가 넣던 적이 없다) |
| `Game/Assets/Scripts/Editor/UiFontSetup.cs` (새 파일 하나) | 메뉴 `Tools > 조달 검수 > UI 글꼴 임포트 설정`(배치: `-executeMethod Jodal.PressLab.EditorTools.UiFontSetup.Apply`), `… > UI 글자 역할 측정값 로그`(`…UiFontSetup.Report`) |
| `Game/Assets/Scripts/Editor/LabRoomProtoSceneBuilder.cs` | 씬 메뉴가 임포트 설정을 확인하고 새 글꼴 셋을 `RoomUI` 에 연결, `FindFont` 를 `internal` 로(측정 메뉴가 제목 글꼴을 찾는다) |
| `Docs/Credits.md` 두 줄 · `Docs/AI-Usage.md` 한 줄 | 명세 3장 · 2장 |

이름은 명세 권장 그대로다(`TextRole` · `UiKit.Text` · `UiKit.Apply`). 명세보다 더한 것: `Tag` 역할(PR #65), `Sized`(글자 안 한 부분의 크기), `LineHeight` · `InkInset`(크기가 다른 글자의 모양 끝 맞춤에 쓰는 값), `TextBox`(아래 4장).

## 1. 화면별 대응표

"전"은 `afcf349`(T-041 머지) 의 크기 · 글꼴 · 굵기. 제목 = 티몬 몬소리체, 본문 = 그때 OS 글꼴(맑은 고딕), 고정폭 = Consolas. 역할 값은 Screens 7.1.

**방 공통 (`RoomUI.cs`)**

| 화면 | 글자 | 전 | 역할 |
|---|---|---|---|
| 방 | 왼쪽 위 안내 문구 | 44 본문 | Heading (결정 ③) |
| R01 | 문패 이름 | 36 제목 | Label |
| 방 | 직원 말풍선 | 34 본문 | Body |
| 방 | 오른쪽 위 일차 | 46 본문 굵게 | Heading |
| 방 | 알림(토스트) | 36 본문 굵게 | Heading (시안 `.toast t-heading`) |
| 방 | 승진 알림 | 48 제목 | Heading |
| 공통 | 버튼 안 키 표시 (Esc · Enter · 1 …) | 글자 안 18 | 글자 안 `Sized(Code)` 21 |

**문서 상자 공통 (`RoomUI.Day.cs`)**

| 글자 | 전 | 역할 |
|---|---|---|
| 제목 패 (구매요청서 · 업체 선정서 · 판정서 · 요청서 결과 · 아침 브리핑 · 하루 정산 · 장비 상점 · 인사위원회 · 근무 결과) | 40 제목 | Heading (결정 ①) |
| 칸 띠 이름 / 오른쪽 작은 글 | 23 본문 굵게 / 21 본문 | Label / Caption |
| 칸 이름 (dt) | 21 본문 | Caption |
| 칸 값 (보통) | 27 본문 굵게 | BodyStrong |
| 칸 값 (근무 기록 · P03·P04 변화) | 36 · 30 본문 굵게 | NumberLarge |
| 꼬리표 (처리 내역 판정 · 일보 오림) | 25 · 20 제목 | Label |
| 아래 버튼 | 34 · 30 본문 굵게 | BodyStrong (결정 ②) |
| 정책 카드 머리 / 본문 | 21 굵게 / 23 | CaptionStrong / Body |
| 머리 큰 일차 (S02 · S03) | 72 제목 | Hero (결정 ④) |
| 머리 작은 이름 / 아래 줄 | 22 굵게 / 21 | CaptionStrong / Caption(S02 "요청서 n건 …") · Code(S03 문서 번호) |
| 경고 점 뒤 "+n" | 글자 안 19 굵게 | 글자 안 `Sized(Caption)` |

**P01 구매요청서 · P03 판정서 · P04 요청서 결과 (`RoomUI.Sheets.cs`, 평가 칸은 `RoomUI.Day.cs`)**

| 화면 | 글자 | 전 | 역할 |
|---|---|---|---|
| P01·P03·P04 | 문서 번호 | 21 본문 | Code |
| P01·P03·P04 | 오늘 n/m건 칩 | 28 본문 굵게 | Label |
| P01 | 수요기관 · 품명·규격 값 | 22 본문 굵게 (80% 확정값) | BodyStrong |
| P01 | 수량 · 예정가격 | 22 본문 굵게 (80%) | Number |
| P01 | 합격기준 칸 | 37 본문 굵게 (80%) | Heading |
| P03·P04 | 품목·업체 이름 / 값 | 22 / 28 굵게 | Caption / BodyStrong |
| P03·P04 | 판정 도장 | 54 제목 | Heading |
| P03·P04 | 변화 값 (평가 점수 · 수수료 · 경고) | 30 본문 굵게 | NumberLarge (P03 은 브레인 결정으로 위 두 칸 + 아래 경고 한 줄) |
| P03 | 이유 문장 / 줄 끝 점수 | 25 / 25 굵게 | Body / Number |
| P04·S03 | 평가 칸 이름 | 20 | Caption |
| P04·S03 | 오늘 · 누적 값 | 46(P04) · 42(S03) 본문 굵게 | NumberLarge (뒤 "점"은 `Sized(Caption)`) |
| P04·S03 | 직급 | 46 · 42 본문 굵게 | Heading |
| S03 | 경고 점 | 30 본문 | Number (칸 높이는 NumberLarge 줄 칸, 가운데 맞춤 — 시안 `b.dots` 의 padding-top 이 맞추던 것) |
| P04·S03 | 막대 아래 글 | 21 | Caption |

**P02 업체 선정서 · T01 압착 제어반 · 시험 도장 (`PressRoomUI.cs`)**

| 화면 | 글자 | 전 | 역할 |
|---|---|---|---|
| P02 | 요약 작은 이름 · 어두운 칸 이름 | 19 굵게 (SmallSize) | CaptionStrong |
| P02 | 품명·규격 · 합격기준 값 | 26 굵게 (ValueSize) | BodyStrong (결정 ⑦) |
| P02 | 예정가격 · 남은 시험 · 경고 점 | 26 굵게 | Number |
| P02 | 업체 이름 (표 머리) | 28 굵게 | Label |
| P02 | 이름 띠 칸 이름 · AI 표시 | 17 굵게 (NoteSize) | Tag (결정 ⑤) |
| P02 | 값: 입찰가 · 제시 성능 · 납품 실적 · 입찰한 컴퓨터 | 22 (CellSize) | Number (시안 `vendorCell` 의 mono) |
| P02 | 값: 생산 방식 · 중대재해 | 22 | Body |
| P02 | 입찰가 대비 % (브레인 결정 뒤 "84.2%" 숫자만, 이름은 이름 띠 "입찰가 · 예정가격 대비") | 글자 안 19 (90% 확정값) | 값과 같은 Number |
| P02 | 선정 도장 | 23 제목 | Label |
| P02 | 업체 선정 버튼 | 24 굵게 | BodyStrong |
| P02 | 함정 체크리스트 | 22 | Body |
| P02 | "시험을 시작하면 남은 시험 −1" | 19 | Caption |
| P02 | 아래 버튼 | 30 굵게 | BodyStrong |
| T01 | 머리 "압착 시험" | 36 굵게 | Heading |
| T01 | "남은 시험 n/m회" | 24 고정폭 | Body (한글 문구, 결정 ⑫) |
| T01 | 품목 줄 · "하중" · 합격기준 눈금 | 21 · 24 · 19 | Caption |
| T01 | 하중 숫자 | 84 고정폭 굵게 | NumberLarge (표에 계기 숫자 없음 — 5장 7) |
| T01 | kN | 30 고정폭 | Number |
| T01 | 계기 아래 줄 ("… MPa · 기준 …") | 20 고정폭 | Caption (한글 섞임, ⑫) |
| T01 | 상태 줄 | 24 | Body |
| T01 | 가압 버튼 · 그만두기 | 32 · 26 굵게 | BodyStrong |
| R02 | 시험 도장 (합격 · 불합격) | 150 제목 | Hero |
| R02 | 도장 설명 ("기준 … 도달") | 24 고정폭 | Body (한글 문구, ⑫) |

**S02 아침 브리핑 · S03 하루 정산 (`RoomUI.Day.cs`)**

| 화면 | 글자 | 전 | 역할 |
|---|---|---|---|
| S02 | 유의사항 쪽지 | 27 | Body |
| S02 | 경고 3회 줄 (인사위원회 회부 …) | 27 (+ 글자 안 36 굵게) | Body (+ 글자 안 `Sized(Label)` 굵게) |
| S02 | 일보 제호 "검수일보" | 34 제목 | Title (Screens 7.1 "신문 제호") |
| S02 | 가상 표기 | 18 본문 | Caption (결정 ⑧) |
| S02 | 일보 큰 제목 / 작은 제목 / 기사 | 50 제목 / 22 굵게 / 21 | Heading / CaptionStrong / Caption |
| S02 | 사고 칸 값: 항목 / 점수 · 금액 · 경고 | 27 굵게 | BodyStrong / Number |
| S03 | 처리 번호 / 내용 / 점수 | 23 / 26 / 26 굵게 | Code / Body / Number |
| S03 | 일보 오림 제호 · 제목 | 24 · 27 제목 | Label · Label (제호는 5장 6) |
| S03 | 수입·지출 이름 / 금액 | 25 / 27 굵게 | Body / Number |
| S03 | 합계 이름 / 금액 | 25 굵게 / 34 굵게 | BodyStrong / NumberLarge |

**S04 상점 (`RoomUI.Shop.cs`) · S05 인사위원회 · S06 엔딩 (`RoomUI.End.cs`)**

| 화면 | 글자 | 전 | 역할 |
|---|---|---|---|
| S04 | "n일차 정산 뒤" / 직급 점수 | 22 굵게 / 44 제목 | CaptionStrong / Heading |
| S04 | 보유 수수료 이름 / 값 | 19 굵게 / 42 굵게 | CaptionStrong / NumberLarge |
| S04 | 장비 칸 이름 | 23 본문 굵게 | Label (시안 `.slot .nm` 제목 글꼴) |
| S04 | 장비 칸 가격 | 21 | Number — "준비 중" · "보유" 일 때는 Caption (⑫) |
| S04 | 칸 도장 (보유 · 준비 중) | 28 제목 | Label |
| S04 | 고른 장비 이름 / 실험실 꼬리표 | 46 제목 / 26 굵게 | Heading / Label |
| S04 | 설명 / 효과 두 줄 / 알림 띠 | 26 / 24 굵게 / 24 굵게 | Body / BodyStrong / BodyStrong |
| S04 | "사지 않고 넘어가도 돼요" | 21 | Caption |
| S05 | 문서번호 | 21 | Code |
| S05 | 통지 제목 | 48 제목 | Title (두 줄 — 3장) |
| S05 | 수신 · 회부 이름 / 값 | 24 / 24 굵게 | Body / BodyStrong |
| S05 | 본문 "1. …" · "2. 근무 기록" · "끝." | 25 · 25 · 26 | Body |
| S05 | 표 머리 / 사유 / 작은 줄 | 23 굵게 / 27 굵게 / 20 | Label (표 머리) / BodyStrong / Caption |
| S05 | 권고사직 | 52 제목 | Heading (판정 낱말, 시안 `.dismiss t-heading`) |
| S05·S06 | 근무 기록 값 | 36 굵게 (단위 21) | NumberLarge (단위 `Sized(Caption)`) |
| S05 | 인사위원회 위원장 / 직인 | 32 굵게 / 25 제목 · 줄 0.9 | Label / Label |
| S06 | "5일 근무를 마쳤어요" / "최종 직급" | 22 굵게 / 56 제목 | CaptionStrong / Title |
| S06 | 명패 직급 | 112 제목 | Hero |
| S06 | 직급 사다리 (지금 · 나머지) | 33 · 27 굵게 | Label (둘 다) |
| S06 | 다음 직급까지 | 24 | Caption |

### 1.1 확정값 → 역할 (통합이 사용자와 다시 본다)

| 커밋 | 사용자 확정값 (T-041) | 역할로 옮긴 결과 |
|---|---|---|
| `d28dc37` | P01 칸 값 27 → 22 (80%, "내용 글자가 너무 크다") | 수요기관 · 품명 BodyStrong 26, 수량 · 예정가격 Number 28 (숫자 글꼴) — **다시 커졌다** |
| `d28dc37` | P01 합격기준 46 → 37 (80%) | Heading 46 — **시안 크기로 돌아갔다** |
| `d28dc37` | 칩 여백 위 8 · 아래 6 → 2 · 12, 합격기준 여백 14 · 16 → 10 · 20 (상하 가운데) | UiKit 상하 가운데 보정 + 위아래 같은 여백(칩 7 · 7, 합격기준 15 · 15) |
| `ec3ac4c` | P02 글자 단계 넷 19 · 26 · 22 · 17 | CaptionStrong 21 · BodyStrong/Number 26/28 · Body/Number 26/28 · Tag 17 |
| `ec3ac4c` | 문서 화면 숫자 고정폭 → 본문 굵게 ("일관성") | 금액 · 점수 · 횟수는 Number/NumberLarge (DotGothic16, 붙은 한글 단위는 본문 Regular 로 대신 그려짐). 결함 수정(HUD `pixelPerfect`, 이름 띠 여백 위 5 · 아래 4, "2/2회" 겹침)은 그대로 |
| `7674a9e` · `fcc33b7` | P02 "예정가격의 n%" 가격 오른쪽, 가격 글자의 90% (19) | 브레인 결정(5장 1)으로 값 칸은 "27,000,000원  84.2%"(숫자만, 가격과 같은 Number), "예정가격 대비"는 이름 띠로 — 한 줄에 든다 |
| `fcc33b7` | AI 이유를 이름 띠로 "AI · 이유" | Tag 17 — 첫 열 "입찰한 컴퓨터 + AI · 같은 컴퓨터로 입찰" 약 270 < 칸 324 (CaptionStrong 21 로 잰 폭을 17/21 로 어림). 입찰가 줄은 이름 띠가 "입찰가 · 예정가격 대비"로 길어져 첫 업체에 AI 표시가 붙으면 두 줄 (5장 "남은 것") |
| `7674a9e` · `fcc33b7` | S03 합계 앞 점선 빼기 · 합계 위 여백 4, 표 칸 최소 폭 0 | 글자 크기가 아니라 그대로 |
| T-040 · T-041 | 제목 패 여백 14 · 17 → 18 · 13 (상하 가운데) | 15 · 15 + 보정 |
| T-040 · T-041 | 하루 앞뒤 머리 두 줄 간격 20 · 아래 −6 → 35 · 19 (큰 일차 글자 위·아래 끝에 맞춤) | 오른쪽 칸을 Hero 줄 칸(120)으로 두고 위 · 아래 여백 = `InkInset(Hero) − InkInset(작은 줄)` 계산 — 같은 뜻을 숫자 없이 |
| T-041 | 칸 띠 여백 9 · 12 (두 글자를 띠 가운데에) | 10 · 10 + 보정 |

## 2. 걷어낸 땜질 (전 파일 `afcf349` 의 줄)

| 파일:줄 | 무엇 | 지금 |
|---|---|---|
| `RoomUI.Sheets.cs:84` | P01 칸 값 `c.fontSize = 22` (시안 27 의 80%) | 역할 BodyStrong · Number |
| `RoomUI.Sheets.cs:90` | 합격기준 칸 여백 위 10 · 아래 20 (상하 가운데) | 15 · 15 |
| `RoomUI.Sheets.cs:91` | 합격기준 37 ("시안 46 의 80%") | Heading |
| `RoomUI.Sheets.cs:259` | 이유 점수 "문장과 같은 글꼴·크기, 굵게" | Number |
| `RoomUI.Sheets.cs:268` | 칩 여백 위 2 · 아래 12 ("시안 8 · 5 는 OS 글꼴에서 아래로 쏠림") | 7 · 7 |
| `RoomUI.Sheets.cs:286` | 판정 도장 여백 위 18 · 아래 14 | 16 · 16 |
| `RoomUI.Day.cs:256` | 경고 값만 30 | Number + NumberLarge 줄 칸 높이 |
| `RoomUI.Day.cs:257` | `v.Warn.font = UiKit.Body` ("고정폭 ●○ 가 작게 그려져") | 없음 (DotGothic16 에 ●○ 있음) |
| `RoomUI.Day.cs:259` | 경고 열 간격 `spacing = 8` | 없음 (위와 같은 칸 높이로 가운데) |
| `RoomUI.Day.cs:262-263` | 직급 `font = UiKit.Body` · `fontStyle = Bold` | Heading |
| `RoomUI.Day.cs:178` · `:291` · `:656` | 글자 안 `<size=36>` · `<size=20>` · `<size=19>` | `UiKit.Sized(…, 역할)` |
| `RoomUI.Day.cs:357` · `:371` | 꼬리표마다 크기 25 · 20, 여백 위 6 · 아래 4 / 4 · 3 | Label, 위아래 5 · 5 / 4 · 4 |
| `RoomUI.Day.cs:368` | 일보 오림 여백 위 11 · 아래 10 | 10 · 10 |
| `RoomUI.Day.cs:459` | 제목 패 여백 위 18 · 아래 13 ("제목 글꼴은 글자가 위로 붙어") | 15 · 15 |
| `RoomUI.Day.cs:500` | 머리 두 줄 간격 35 · 아래 19 ("제목 글꼴이 위아래로 길어져 다시 맞췄다") | `InkInset` 계산 (1.1 표) |
| `RoomUI.Day.cs:510` | 칸 띠 여백 위 9 · 아래 12 | 10 · 10 |
| `RoomUI.Day.cs:548` | 칸 값 크기 36 · 30 · 27 | NumberLarge · BodyStrong |
| `RoomUI.End.cs:115` | 직인 `lineSpacing = 0.9f` | 역할 줄 간격 |
| `RoomUI.End.cs:140` | 근무 기록 단위 `<size=21>` | `Sized(Caption)` |
| `RoomUI.End.cs:195-196` | 직급 사다리 여백 위 11 · 아래 9, 지금 33 · 나머지 27 | 10 · 10, Label |
| `RoomUI.Shop.cs:65` · `:83` · `:93` · `:154` | 보유 수수료 14 · 16, 실험실 꼬리표 9 · 7, 알림 띠 13 · 12, 칸 도장 10 · 8 | 15 · 15, 8 · 8, 12 · 12, 9 · 9 |
| `RoomUI.cs:63` | `UiKit.FontOverride = font` (본문을 통째로 갈아 끼우던 길) | 역할 글꼴 네 자리 |
| `RoomUI.cs:128` | 키 표시 `<size=18>` | `Sized(Code)` |
| `RoomUI.cs:351` · `:387` | 알림 여백 16 · 18, 승진 알림 16 · 14 | 17 · 17, 15 · 15 |
| `PressRoomUI.cs:316` | P02 글자 단계 상수 `SmallSize 19 · ValueSize 26 · CellSize 22 · NoteSize 17` | 없음 (역할) |
| `PressRoomUI.cs:492` | `<size={CellSize * 9 / 10}>` (가격의 90%) | `Sized(Caption)` |
| `PressRoomUI.cs:111` · `:444` | 도장 설명 여백 6 · 8, 선정 도장 8 · 6 | 7 · 7, 7 · 7 |
| `PressRoomUI.cs:113` · `:175` · `:181` · `:184` · `:186` | 글자마다 `mono: true` · `bold: true` | 역할 |

그대로 둔 것: 판정 도장과 칩 사이 26(시안 14 — 도장이 8° 기울어 오른쪽 끝이 올라가 겹친다, 글꼴 보정이 아니라 회전 때문), P02 이름 띠 여백 위 5 · 아래 4(`ec3ac4c` 결함 수정), 시안에서 옮긴 1px 차이 여백(쪽지 18 · 19 등 — 가운데 맞춤 글자가 아니다).

## 3. 칸에 안 들어가 넓히거나 줄을 바꾼 곳

폭은 배치모드에서 `TextGenerator` 로 잰 값(1080p px), 칸은 레이아웃에서 어림한 값.

| 화면 | 글자 (역할) | 폭 > 칸 | 한 것 |
|---|---|---|---|
| S05 | 직인 "인사위 / 원회인" (Label) | 87 > 안쪽 62 | 직인을 글자에 맞춰 키움: 86 → 115 (`max(글자 폭, 두 줄 높이) + 28`) |
| S05 | 통지 제목 (Title) | 686 > 652 | "인사위원회 회부" / "결과 통지" 두 줄로 나눔 (끝 낱말만 넘어가지 않게) |
| S06 | 명패 "부이사관" (Hero) | 436 > 330 | 명패가 내용에 맞춰 넓어진다 (546, 종이 안) — 코드 변경 없음 |
| S04 | 장비 칸 "시험 횟수 +1" · "낙하 시험대" (Label) | 173 · 153 > 144 | 두 줄 (네 칸 높이는 같게 늘어난다) |
| S03 | 일보 오림 제목 (Label) | 409 > 380 | 줄 바꿈 (제목 칸이 남는 폭을 가져간다) |

저장하지 않는 빈 장면에 `RoomUI` · `PressRoomUI` 를 만들어 본 점검(임시 스크립트, 커밋하지 않음)에서 고정 글자 중 칸 밖으로 넘는 것은 없었고, 줄이 바뀌는 것은 위 장비 칸 둘과 원래 여러 줄인 긴 문장 둘(S02 정책 카드, S05 본문 "1. …")뿐이었다.

## 4. 숫자 글꼴의 한글 · 굵게 · 줄 간격 · 상하 가운데

### 4.1 숫자 글꼴에 없는 글자 → 본문 Regular

- DotGothic16 에는 한글이 없다(글꼴 cmap 확인: U+AC00 · U+C6D0 · U+C810 없음, ● ○ − · × % ㎥ 은 있음)
- **방법**: 글꼴 임포트 설정의 대체 글꼴. `font_dotgothic16.ttf.meta` 에 `fontNames: [DotGothic16, IBM Plex Sans KR]`, `fallbackFontReferences: [font_ibmplexsanskr_regular]`. 본문 Regular 에는 `fallbackFontReferences: [font_ibmplexsanskr_bold]`(서식 `<b>` 용). `UiFontSetup.Apply` 가 임포터의 직렬화 필드(`m_FontNames` · `m_FallbackFontReferences` · `m_IncludeFontData`)를 쓰고 다시 임포트한다
  - 처음에는 임포터 C# 속성(`fontNames` · `fontReferences`)으로 썼는데 다시 임포트해도 `.meta` 에 남지 않았다(측정에서 '원'이 OS 맑은 고딕으로 그려짐). 직렬화 필드로 바꾸자 남았다
- **측정 근거** (`UiFontSetup.Report`): 숫자 역할로 늘어놓은 '원'의 글자 네모 24×28 · 앞으로 가는 폭 25 = 본문 Regular 같은 크기 24×28 · 25, OS 맑은 고딕 25×28 · 28 과 다르다 → 본문 Regular 로 그려진다. '0' 은 16×26 · 14 (DotGothic16 그대로)
- **웹 빌드 근거**: 대체 글꼴은 글꼴 에셋이 직접 가리키는 객체 참조(`fallbackFontReferences`)라 빌드에 함께 들어간다. Unity 설명서(Font 임포트 설정): 대체로 쓸 글꼴은 프로젝트 안에 있어야 하고 "References to other fonts in project" 로 잡힌다, OS 글꼴을 못 쓰는 WebGL 에서는 "Include Font Data" 와 상관없이 글꼴 데이터를 늘 넣는다. OS 글꼴 대체에 기대지 않는다. **웹 빌드를 실제로 만들어 보지는 않았다** — 통합이 웹 빌드에서 한 번 본다
- 글꼴 파일이 없으면 `FontOf` 가 그 자리를 OS 글꼴(`Font.CreateDynamicFontFromOSFont`, 본문 맑은 고딕 … · 숫자 Consolas …)로 둔다 — 지금처럼, 에러 없이

### 4.2 굵게

- BodyStrong · CaptionStrong · Tag 는 Bold 파일, `FontStyle.Normal` (측정: "굵게 칠함 False"). Bold 파일이 없을 때만 본문(파일 또는 OS)을 `FontStyle.Bold` 로 칠한다(지금처럼)
- 서식 `<b>`(막대 아래 "n점", 다음 직급까지 등): 본문 Regular 의 대체 글꼴에 Bold 를 넣어 진짜 굵은 글꼴을 찾는다. 측정: 영문 폭 본문 307 · 본문+`<b>` 318 · Bold 파일 318

### 4.3 줄 간격과 줄 칸 높이

- legacy `Text` 의 줄 사이 거리 = 글꼴 줄 높이 × `lineSpacing` 이라 글꼴마다 다르다. 역할마다 `lineSpacing` 1 로 두 줄을 늘어놓아 거리 d 를 재고 `lineSpacing = 크기 × 줄 간격 ÷ d`
- legacy 의 **한 줄 높이는 `lineSpacing` 과 상관없이** 글꼴 줄 높이(크기 × 1.25~1.45)라 시안 줄 칸보다 크다(예: NumberLarge 64 vs 44). 그대로 두면 칸마다 높이가 시안보다 4~30px 커진다. `UiKit.TextBox`(`ILayoutElement`, 우선순위 1, 높이만 낸다)가 그 차이 Cut 을 레이아웃 높이에서 덜어 n 줄 글자의 칸 = n × 크기 × 줄 간격 (시안 CSS 와 같다)

### 4.4 상하 가운데 보정

- **방법**: 역할마다 한 번, 그 `lineSpacing` 으로 probe 한 글자(숫자 글꼴 '0', 나머지 '가')를 가운데 맞춤으로 늘어놓고, 그려진 글리프 네모의 위아래 가운데가 칸 가운데에서 벗어난 만큼을 Dy 로 둔다. `TextBox`(`BaseMeshEffect`)가 그려진 글자를 옮긴다 — 칸(레이아웃)은 그대로. legacy 는 글자 묶음(칸보다 Cut 만큼 크다)을 맞춤에 따라 칸 위·가운데·아래에 붙이므로 위 맞춤은 +Cut/2, 아래 맞춤은 −Cut/2 를 더한다 → **맞춤과 상관없이** 줄마다 글자 모양이 그 줄 칸 가운데에 온다(명세는 가운데 맞춤만 요구 — 위·아래 맞춤도 같은 규칙이면 같은 역할이 칸마다 다르게 앉지 않는다). 옮기는 양은 화면 픽셀로 반올림해 흐려지지 않게 한다
- 한 곳: `UiKit.cs` 의 `Measure` · `TextBox`. 칸마다 여백을 비튼 곳은 2장대로 없앴다
- **글꼴별 값** (배치모드 측정, 1080p px — Dy 는 위가 +):

| 역할 | 글꼴 | 크기 · 줄 간격 | lineSpacing | 두 줄 거리 (목표) | legacy 한 줄 → 칸 (목표) | Dy | Cut | 보정 뒤 칸 가운데에서 글자 가운데 (위 · 가운데 · 아래 맞춤) | 글자 높이 |
|---|---|---|---|---|---|---|---|---|---|
| Hero | 티몬 몬소리체 | 120 · 1.0 | 0.8 | 120 (120) | 150 → 120 (120) | −8.5 | 30 | 0 · 0 · 0 | 113 |
| Title | 티몬 몬소리체 | 64 · 1.0 | 0.8 | 64 (64) | 80 → 64 (64) | −5 | 16 | 0 · 0 · 0 | 62 |
| Heading | 티몬 몬소리체 | 46 · 1.05 | 0.833 | 48 (48.3) | 57 → 48.3 (48.3) | −2.5 | 8.7 | +0.4 · 0 · +0.6 | 45 |
| Label | 티몬 몬소리체 | 32 · 1.1 | 0.88 | 35 (35.2) | 40 → 35.2 (35.2) | −2.5 | 4.8 | +0.4 · 0 · −0.4 | 33 |
| Body | Plex Regular | 26 · 1.35 | 0.9 | 35 (35.1) | 39 → 35.1 (35.1) | +0.5 | 3.9 | +0.9 · 0 · +0.1 | 25 |
| BodyStrong | Plex Bold | 26 · 1.35 | 0.9 | 35 (35.1) | 39 → 35.1 (35.1) | 0 | 3.9 | +0.9 · 0 · +0.1 | 26 |
| Caption | Plex Regular | 21 · 1.3 | 0.853 | 27 (27.3) | 32 → 27.3 (27.3) | 0 | 4.7 | +0.4 · 0 · −0.4 | 22 |
| CaptionStrong | Plex Bold | 21 · 1.3 | 0.853 | 27 (27.3) | 32 → 27.3 (27.3) | 0 | 4.7 | +0.4 · 0 · −0.4 | 22 |
| Tag | Plex Bold | 17 · 1.1 | 0.719 | 19 (18.7) | 25 → 18.7 (18.7) | 0 | 6.3 | +0.1 · 0 · +0.9 | 18 |
| Number | DotGothic16 | 28 · 1.15 | 0.785 | 32 (32.2) | 40 → 32.2 (32.2) | +1 | 7.8 | −0.1 · 0 · +0.1 | 26 |
| NumberLarge | DotGothic16 | 44 · 1.0 | 0.688 | 44 (44) | 64 → 44 (44) | +2.5 | 20 | 0 · 0 · 0 | 39 |
| Code | DotGothic16 | 21 · 1.2 | 0.84 | 25 (25.2) | 30 → 25.2 (25.2) | +1 | 4.8 | +0.4 · 0 · −0.4 | 20 |

남는 1px 안팎은 legacy 가 글자 자리를 정수 픽셀로 잡아서다. 시안(CSS)은 글꼴 줄 상자 그대로 그려 티몬 몬소리체가 조금 위로 붙는다 — 결정 ⑪ 로 시안도 맞추기로 했다.

### 4.5 줄 바꿈 (결정 ⑩ 확인)

본문 역할에 긴 한글 문장(`Rules.AccidentPolicy`)을 칸 240 · 360 · 480 에 늘어놓으면 9 · 6 · 5 줄, **낱말 가운데서 바뀐 곳 0** — legacy `Text` 도 띄어쓰기에서만 줄을 바꾼다(시안 `word-break: keep-all` 과 같다). 칸보다 긴 낱말 하나는 확인하지 않았다.

## 5. 브레인이 정할 것

**브레인 결정 (10/30, 이 보고서를 받고)** — 1~3 은 S3 전에 이 세션이 고쳤다(작은 재작업, 상태 IMPLEMENTED 그대로). 4~11 은 결정만.

| # | 브레인 결정 | 고친 곳 |
|---|---|---|
| 1 | P02 입찰가: 값 칸은 "27,000,000원  84.2%"(숫자만, 한 줄), 이름 띠 글자는 "입찰가 · 예정가격 대비" | `PressRoomUI.cs` `BuildTable` keys[0] · `FillClipboard` Values[0] — 대비 % 는 값과 같은 Number(옅은 글자색 그대로). 폭 어림 약 266 < 칸 324 (가격 168 · 띄어쓰기 둘 · "84.2%" 다섯 자 × 14) — Caption 크기로 줄일 일은 없었다 |
| 2 | P03 변화 칸: 위 두 칸(평가 점수 · 수수료) + 아래 한 줄(경고), 값 NumberLarge 그대로 | `RoomUI.Sheets.cs` `BuildVerdict` — `Cells(…, cols 3 → 2, delta)`. 위 칸 폭 288 ≥ "+121,400원" 215, 경고는 아래 줄 전체 폭 |
| 3 | S03 직급: 평가 칸 폭을 내용에 맞게 나눠 직급 칸을 넓힌다 | `RoomUI.Day.cs` `Eval` — 칸마다 같은 폭(`prefW 0`) → 내용 폭 + 남는 폭을 똑같이 나눔(`flexW 1`). S03 어림: 내용 합 약 496(오늘 118 · 누적 100 · 경고 110 · 직급 168) < 548 → 직급 칸 약 181 ≥ "부이사관" 168. P04(세 칸)도 같은 함수라 같은 방식으로 나뉜다. 직급을 Label 로 바꿀 일은 없었다 |
| 4 | S03 넘김 — 통합의 겹쳐 보기에서 본다 | — |
| 5 | P03 감사 지적 · 경고 3회 넘김 — 드문 경우라 넘김을 허용한다 | — |
| 6 | 신문 제호: S02 Title, S03 오림 Label 그대로 | — |
| 7 | T01 계기 숫자 NumberLarge 그대로 (다음 묶음이 T01 을 밸브 핸들로 다시 만든다) | — |
| 8 | legacy `Text` 한계 그대로 | — |
| 9 | 크게 바뀐 크기는 통합 3층에서 사용자에게 한 번에 묻는다 | — |
| 11 | 권고사직 Heading 그대로, 역할 표의 "인사위원회의 큰 글자"는 브레인이 Screens 7.1 에서 지운다 | — |

남은 것 하나: 1 의 이름 띠 글자가 길어져, **첫 업체의 입찰가 칸에 AI 표시("AI · 예정가격의 84.2%보다 낮음")가 붙으면** 첫 열 이름 띠가 한 줄에 들지 않는다(어림: 이름 약 159 + 10 + AI 표시 약 233 = 402 > 324 → AI 표시가 두 줄, 그 띠 줄만 높아진다). 첫 업체가 너무 싼 입찰가이고 AI 분석기를 쓴 때만이다. AI 표시 문구는 규칙 코드(`ProcurementRules` 의 `Finding`)라 고치지 않았다 — 통합 겹쳐 보기에서 보고 정하기 바란다(예: 첫 열 AI 표시를 "AI · 84.2%보다 낮음" 으로 줄이기).

문서 영향(통합 보고서 몫): `Docs/Design/Screens.md` 의 P03 "한 줄 세 칸(평가 점수 · 수수료 · 경고)" → 위 두 칸 + 아래 경고 한 줄, P02 업체 표 이름 띠 "입찰가" → "입찰가 · 예정가격 대비" · 값의 "예정가격의 n%" → "n%".

결정 전에 적은 원래 항목:

1. **P02 입찰가 칸이 한 줄에 안 든다** — "27,000,000원  예정가격의 84.2%" 354 > 칸 324 → 예정가격 대비가 다음 줄로 넘어가 입찰가 줄만 높아진다(사용자 `fcc33b7` "줄 간격을 같게" 와 어긋남). 또 숫자 역할 글자 안의 한글 문구(⑫)다 — 따로 떼어 Caption 글자로 두려면 칸 구조를 바꿔야 해서 하지 않았다. 문구 줄이기("84.2%" 만), 칸 구조 바꾸기, 아래 줄로 되돌리기 중 하나
2. **P03 변화 칸(한 줄 세 칸)에 수수료가 안 든다** — NumberLarge "+121,400원" 215 > 칸 184 → 옆 칸 위로 넘친다(T-041 이 OS 글꼴 때 시안 38 → 30 으로 줄였던 자리). 칸 배치(두 칸 + 한 칸 등)나 역할을 정해 주기 바란다. P04(두 칸)는 든다
3. **S03 평가 칸(네 칸)의 직급 "부이사관"** — Heading 168 > 칸 144 → 오른쪽으로 넘친다(115점부터). 직급 칸 폭 또는 역할
4. **S03 넘김이 더 길어진다** — 머리 Hero(72 → 120), 칸 띠 Label(띠마다 약 +9), 평가 값 NumberLarge 로 1일차부터 넘겨 읽는 길이가 늘었다. T-041 3회차 "오늘·누적·경고·직급이 상자 위에 딱 붙음"은 글꼴이 아니라 넘김 칸을 내린 상태(칸 배치)라 고치지 않았다 — 결정 ④ 대로 통합의 겹쳐 보기에서 본다
5. **P03 넘김** — 감사 지적 · 경고 3회(이유 넷 + 긴 정책 카드)에서 어림 약 70px 넘친다(상자 1024 고정). 결정 ⑥(상자 높이를 늘려 넘김 없앰)은 시안 쪽 11px 기준이라, 게임은 화면 1080 에 늘릴 여지가 거의 없다. 통합이 실제 값을 본 뒤 정하기 바란다
6. **신문 제호** — S02 일보 "검수일보"는 정본(7.1 Title "신문 제호")대로 Title 로 했다. S03 일보 오림의 제호는 Title(64)이면 한 줄 오림(제호 + 꼬리표 + 제목)에 들지 않아 Label 로 두었다. 머지된 T-043 시안(#64)은 두 곳 모두 Label 이다
7. **역할 표에 자리가 없는 글자** — T01 하중 계기 숫자(시안 76, 전 84) → NumberLarge 44 로 많이 작아졌다. T01 머리 "압착 시험" → Heading. 방 알림(토스트)은 시안대로 Heading
8. **글자 안 다른 글꼴** — legacy `Text` 는 한 글자 상자 안에서 글꼴을 바꾸지 못해 `UiKit.Sized` 는 크기만 바꾼다: 버튼 안 키 표시(Code 크기, 글꼴은 버튼 글자 = 본문 굵게), S02 "인사위원회 회부"(시안 제목 글꼴 36 → 본문 굵게 Label 크기 32), 경고 "+n"(시안 본문 굵게 → 숫자 글꼴). 숫자 안 단위 "점" · "건" · "원"은 대체 글꼴(본문 Regular)로 그려져 시안과 같다
9. **크게 바뀐 크기 (사용자 확인 권함)** — 문서 아래 버튼 34 → 26(결정 ②), 말풍선 34 → 26, 시험 도장 150 → 120, S02·S03 일차 72 → 120, P01 내용 · 합격기준이 사용자 80% 에서 시안 크기로(1.1 표)
10. ~~시안이 따르지 않은 정본 결정~~ — 정해졌다: PR #67(바인딩 H7)이 "시안은 #64 상태에서 멈췄고 10/30 결정 때문에 생기는 차이는 의도한 차이"로 정했다. 8장의 "정본을 따른 차이" 다섯이 그것이다
11. **Hero 의 "인사위원회의 큰 글자"** — 권고사직을 시안대로 Heading 으로 하면 S05 에 Hero 를 쓰는 글자가 없다. 표의 그 말을 지울지, 권고사직을 Hero 로 할지(120 — 칸 안에 들어간다: 436 < 511)

## 6. 합격 기준 스스로 확인 (명세 7장)

| # | 기준 | 결과 |
|---|---|---|
| 1 | 배치모드 컴파일 오류 0, 새 경고 0 | 통과 — 마지막 실행(PR 두 커밋 뒤) `error CS` 0 · `warning CS` 0. 명령은 바인딩 H7 그대로 + `-executeMethod Jodal.PressLab.EditorTools.UiFontSetup.Report` |
| 2 | `Room/` 에 `fontSize` · `.font =` · `fontStyle` · `FontStyle.Bold` · `UiKit.Label(` 없음 | 통과 — `fontSize\|\.font\s*=\|fontStyle\|FontStyle\.Bold\|UiKit\.Label\(\|UiKit\.Title\(\|<size=\d` 를 `Game/Assets/Scripts/PressLab/Room` 에서 찾으면 0건 |
| 3 | 역할 값 = Screens 7.1 | 통과 — `UiKit.Spec` 열둘을 표와 한 줄씩 대조: 이름 · 글꼴(제목 · 본문 · 숫자) · 굵기(하나 · Regular · Bold) · 크기(120 · 64 · 46 · 32 · 26 · 26 · 21 · 21 · 17 · 28 · 44 · 21) · 줄 간격(1.0 · 1.0 · 1.05 · 1.1 · 1.35 · 1.35 · 1.3 · 1.3 · 1.1 · 1.15 · 1.0 · 1.2) 모두 같다 |
| 4 | 굵게는 Bold 파일, 숫자 글꼴의 한글이 본문 글꼴로 (웹 근거) | 통과 — 4.1 · 4.2 (웹 빌드는 실제로 만들지 않았다) |
| 5 | 상하 가운데 보정이 `UiKit` 한 곳, 비튼 여백 없음 | 통과 — `UiKit.Measure` · `UiKit.TextBox`. 2장 목록과 diff 대조 |
| 6 | 글꼴 파일 다섯(이름 · 바이트), `.meta` 는 Unity 가 만든 것, Credits 두 줄 | 통과 — 2,797,100 · 2,875,584 · 2,069,236 · 4,456 · 4,492 바이트(받은 뒤 크기 대조, 저장소 밖 임시 폴더에서 옮김). `.meta` 는 배치 임포트가 만들고 임포트 설정은 에디터 스크립트(배치 `-executeMethod`)로 넣음 — 텍스트로 고치지 않았다 |
| 7 | 글꼴이 없을 때 OS 글꼴로, 옛 씬(`LabUI`) 컴파일 | 통과 — `UiKit.FontOf` 의 null 길(OS 본문 · 고정폭, 굵게 칠하기), `LabUI` 는 옛 `Label` · `Button(int)` · `FontOverride` 그대로 쓰고 컴파일된다 |
| 8 | `git diff --stat origin/main` 이 편집 허용 안 | 통과 — `Docs/AI-Usage.md` · `Docs/Credits.md` · `Game/Assets/Fonts.meta` · `Game/Assets/Fonts/` 열 · `Scripts/Editor/LabRoomProtoSceneBuilder.cs` · `Scripts/Editor/UiFontSetup.cs`(+ `.meta`) · `Scripts/PressLab/Room/` 여섯 · `Scripts/PressLab/UI/UiKit.cs` + 이 보고서 (보고서 전 23 파일, `origin/main` `e0b05d3` 기준) |
| 9 | 규칙 · 흐름 코드 안 바뀜 | 통과 — `ProcurementRules` · `Campaign` · `RoomGame` · `OfficeRoom` · `PressRoom` · `View/` · `LabUI*` 변경 없음. 문구는 S05 통지 제목에 줄 바꿈 하나만 더했다 |

그 밖의 확인:

- 저장하지 않는 빈 장면에서 `RoomUI.Build()` · `PressRoomUI` 를 만들어 예외 0, 내용 있는 글자 116개 모두 `TextBox`(역할) 붙음 (임시 스크립트, 커밋하지 않음)
- 이 워크트리를 잡은 프로세스: `find_worktree_procs.ps1` — 후보 0 (메인 트리의 에디터 · MCP 만 NOTE)

## 7. 일어난 일

- **차단 하나 (우회하지 않음)**: 임시 측정 스크립트의 `.meta` 지우기 → "remove-item targeting '…\Game\Assets\Scripts\Editor\T042WidthProbe.cs.meta' was blocked. For security, Claude Code may only access files in the allowed working directories for this session …". `.cs` 만 지웠고, 짝 없는 `.meta` 는 다음 배치 임포트에서 Unity 가 스스로 정리했다("A meta data file (.meta) exists but its asset … can't be found")
- 작업 중 `origin/main` 이 세 번 나갔다(T-041 통합 보고 #58, 역할 표 결정 #65, T-043 시안 · 겹쳐 보기 도구 #64 등). 첫 푸시 전에는 커밋을 그 위로 옮기고(`git rebase origin/main`) #65 결정을 두 번째 커밋으로 반영했다. 푸시 뒤 들어온 #64 는 강제 푸시를 하지 않으려고 `origin/main` 을 브랜치에 머지했다(머지 커밋 하나 — 그 전에 한 리베이스는 로컬에서 푸시된 커밋으로 되돌림, 코드 차이 없음). `Docs/AI-Usage.md` 충돌은 매번 양쪽 줄을 다 남겼다. #64 는 Screens.md · 명세를 바꾸지 않았다
- 배치 Unity 는 모두 앞에서(foreground) 돌렸고 남은 프로세스가 없다

## 8. 머지된 시안(T-043, #64)과 대조

1장 표를 `origin/main` 의 `P01-P04_popups.html` · `S02-S06_day.html` · `R01_office.html` 역할 클래스와 대조했다(서브에이전트, 읽기만). 시안에 `.t-tag` 는 아직 없다.

**시안에 맞춰 바꾼 것** (정본이 비어 있거나 표가 시안 쪽을 가리킨 곳 — 세 번째 커밋): S05 표 머리 "사유 · 결과" CaptionStrong → Label(표 머리), 권고사직 Hero → Heading(판정 낱말), S06 "다음 직급까지" Body → Caption, 방 알림 BodyStrong → Heading

**정본을 따른 차이** (시안이 10/30 결정 전 그대로 — 바인딩 H7(PR #67)대로 겹쳐 보기의 "의도한 차이"):

| 글자 | 게임 (정본) | 시안 | 정본 근거 |
|---|---|---|---|
| P02 요약 품명 · 합격기준 값 | BodyStrong | Label (`#p2Buy` · `#p2Crit`) | 결정 ⑦ |
| P02 이름 띠 칸 이름 · AI 표시 | Tag | CaptionStrong (`cap` · `ai-note`, 시안은 "AI 표시 · …") | 결정 ⑤ |
| S02 일보 제호 "검수일보" | Title | Label (`.mast`) | 7.1 Title "신문 제호" |
| S02 머리 아래 줄 "요청서 n건 · 시험 n회" | Caption | Code (`#bStats`) | 결정 ⑫ (숫자 역할에 한글 문구 안 씀) |
| S04 장비 칸 "준비 중" · "보유" | Caption | Number (`.pr`) | 결정 ⑫ |

그 밖에 같은 크기지만 글꼴만 다른 것: 경고 점 옆 "+1"(시안 CaptionStrong, 게임은 숫자 글자 안 `Sized(Caption)` — 같은 21), S02 "인사위원회 회부" 앞머리(시안 Label, 게임은 본문 글자 안 Label 크기). legacy `Text` 한계(5장 8). R01 파일 안의 P01 · P04 사본은 펼침 창 시안과 역할이 달라(제목 `h1 t-title` 등) 펼침 창 시안 쪽을 따랐다.
