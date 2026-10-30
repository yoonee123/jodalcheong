# 통합 보고: UI 글꼴과 글자 역할 표 (T-042)

담당: 개발 (통합) · 2026-10-30

- 세션: `[통합] UI 글꼴·글자 역할 표 (T-042)` — 메인 작업 트리 `C:/Unity/Workspace/jodalcheong`, Unity 에디터 `Game@d6034536075d6fc1`
- 입력: `Docs/Integration/Integration_2026-10-30_TextRoles.md` · 명세 `Docs/Specs/T-042_ui-text-roles.md` · 구현 보고 `Docs/Reviews/2026-10-30_S2_T-042_UiTextRoles.md` · S3 보고 `Docs/Reviews/2026-10-30_S3_T-042_UiTextRoles.md`
- 코드 PR: [yoonee123/jodalcheong#66](https://github.com/yoonee123/jodalcheong/pull/66) `feat/T-042-ui-text-roles` → `main`. 사용자가 이 세션 채팅에서 "머지" 승인 → 충돌 해결 커밋을 더한 뒤 다시 "머지" 승인 → `gh pr merge 66 --merge --delete-branch`
  - 머지 커밋 `26ec468`, head `3959d6c`. S3 가 검증한 커밋은 `52cf1a2`(PR head 와 같음을 확인하고 시작)
  - **S3 검증 커밋 뒤에 더한 커밋 다섯**: `e651f4a` 씬 다시 만들기 · `0d221c2` 즉석 조정값(D) · `a5c44e5`·`31aeaa7` 브레인 승인 배치 고침(D 밖, S3 재확인 생략) · `3959d6c` main 머지(문서 충돌만)
- 작업 상태: T-042 `VERIFIED` → `INTEGRATION_READY`(착수) → `INTEGRATED`(머지 뒤) — `task_guard.py --role integration`
- Jira 반영: 해당 없음 (하네스 바인딩 H6)

## 1. 들인 것

S2 가 만든 시안과 같은 글꼴(본문 IBM Plex Sans KR Regular·Bold, 숫자 DotGothic16 — `Game/Assets/Fonts/`)과 `UiKit` 글자 역할 표(Screens 7.1, 역할 열둘). 구현 내용은 S2 보고서 0~4장 그대로다.

- 씬: 메뉴 `Tools > 조달 검수 > 시제품: 사무실·압착실 씬 다시 만들기` 로 다시 만들었다(`e651f4a`). 로그 "제목 글꼴 font_tmonmonsori … 본문 font_ibmplexsanskr_regular · 굵게 font_ibmplexsanskr_bold · 숫자 font_dotgothic16". `RoomUI` 의 `titleFont`·`bodyFont`·`bodyBoldFont`·`numberFont` 넷이 연결됐다 — 머지 뒤 main 에서 씬을 다시 열어 다시 확인
- 글꼴 임포트 설정은 씬 메뉴가 부르는 `UiFontSetup.Apply` 가 확인했다 — 이미 같아서 `.meta` 를 다시 쓰지 않았다

## 2. 2층 확인 (통합 혼자)

- 컴파일 오류 0 (브랜치 · 고칠 때마다 · 머지 뒤 main). 자동 테스트는 이 저장소에 없다(EditMode 0개) — "테스트 전체"는 해당 없음
- Play 는 Game 창 1920×1080, 자동 진행(에디터 `EditorApplication.update` 에 건 임시 몰이 — AutoPilot 과 같은 공개 메서드만 부르고 화면마다 멈춰 `ScreenCapture.CaptureScreenshot`, 커밋하지 않음)으로 했다
  - 정답 업체 · 시험 · 상점 구입: 1~5일차 → **엔딩 국장 177점**(GameDesign 3.6 "약 177점"과 같다). 배치 고침 전 한 판(186장), 고친 뒤 한 판(53장)
  - 함정 업체 · 시험 없이 승인: **2일차 판정 직후 인사위원회**(감사 지적 3건). 고치기 전·뒤 한 판씩
  - 콘솔 게임 오류·경고 **0** (MCP 연결 경고만)
  - 손으로 본 화면: R01 말풍선(잠긴 낙하실 문), R02 압착실 안내 문구 · 시험 도장 · T01 제어반, 승진 알림(판정서 위)
- 화면이 모두 돈다(합격 기준 1-1 의 2): R01·R02 방 글자, P01~P04, S02~S06, T01, 승진 알림, 상점
- 웹 빌드 걱정(1-1 의 4): 새 글꼴 셋 모두 `includeFontData: 1`, 숫자 글꼴의 대체 글꼴이 본문 Regular 를 **에셋 참조**(`fallbackFontReferences`)로, 본문 Regular 는 Bold 를 참조 — 빌드에 함께 들어가는 설정이다. 다만 걷는 방 씬 `LabRoomProto` 는 빌드 목록에 없다(목록: `PressLab`, `SampleScene`) — 빌드에 넣는 것은 T-004·T-031 몫. 실제 웹 빌드는 하지 않았다
- 그림: `%TEMP%\ui-compare\game\run1`(고치기 전 정답 판) · `run2`(고치기 전 함정 판) · `run3`(고친 뒤 정답 판) · `run4`(고친 뒤 함정 판) · `probe\`(메모리 확인)

## 3. 겹쳐 보기 (바인딩 H7)

`Prototypes/tools/ui-compare/compare.ps1` 로 시안 찍기 모드와 나란히·겹침·차이 그림을 만들고, 화면마다 새 서브에이전트에게 `REVIEW_PROMPT.md` 그대로와 Screens 7.1 표만 주어 차이 목록을 받았다. 크게 어긋난 것만 고쳤다.

| 회차 | 화면 · 상태 (그림 폴더) | 크게 어긋난 것 |
|---|---|---|
| 1 | R01 fax-ring · to-press, P01 concrete, P02 before-pick · after-pick · ai-used, P03 pass-tested · audit-warn3, P04 pass · reject, S02 good-news, S04 can-buy, S05 audit, S06 gukjang (`%TEMP%\ui-compare\`) — 15화면 | ① S02·S03 머리 칸이 종이 절반(441px, 선호 120) ② P03 보통 합격에서도 정책 카드 아래 약 50px 잘림·넘김 ③ S04 이름이 한 줄인 장비 칸의 이름·가격이 위로 붙어 아래가 빔(10~30px) ④ P02 첫 업체 입찰가의 AI 표시가 이름 띠에서 두 줄 |
| 2 | S02 good-news, S03 to-shop, P03 pass-tested, S04 can-buy (`%TEMP%\ui-compare\r2\`) — 고친 화면 | ⑤ S02 신문 "검수일보" 제호 위 약 65px 빈 칸 (나머지 셋은 없음) |

고친 것: ④ 는 값(아래 4장), ①②③⑤ 는 브레인 승인 배치 고침(아래 5장). ⑤ 는 2회차에서 고친 것이라 S02 는 고치는 회차 두 번을 다 썼다 — 고친 뒤 화면은 메모리 확인 그림(`%TEMP%\ui-compare\game\probe\mast_overflow_D2.png`, 제호 줄 64px)과 머지 뒤 컴파일로 확인했다.

**남은 차이 (고치지 않음 — 몇 px · 색 · 의도한 차이)**

- 의도한 차이(바인딩 H7 · 브레인 결정): 버튼 안 키 표시(Enter · Esc · 숫자 · A — 게임에만), P02 머리 값 `BodyStrong`(시안 Label) · 이름 띠 `Tag` 17(시안 21) · 입찰가 한 줄 "n%", S02 신문 제호 `Title`(시안 Label), S04 "준비 중"·"보유" `Caption`(시안 Number), P03 변화 칸 값 `Number`(시안 NumberLarge — 브레인 결정, 5장), S05 통지 제목 "인사위원회 회부 / 결과 통지" 줄 바꿈(넘침 피하기, S2), P04·S03 평가 칸 열이 내용 폭으로 나뉘어 왼쪽으로 17~34px(브레인 결정 3), S02·S03 머리 오른쪽 두 줄이 큰 일차 글자의 위·아래 끝(10/30 사용자 확정 — 시안은 두 줄을 아래에 모음), S05 "다시 하기" 노란 버튼(걸어 나간 뒤, T-041), 시안의 자간 · 낱말 가운데 줄 바꿈(시안이 7.1 과 다름)
- 몇 px: 칸 띠 높이(시안 56 · 게임 47), 제목 패 폭 4px씩, 장비 칸 · 표 줄 높이 3~10px, HUD 일차 칩 108 → 120(Screens 2.1 구현 값)
- 색: 칸 테두리 시안 회청색 · 게임 거의 검정, P02 고르기 전 "업체를 먼저 고르세요" 잠긴 버튼이 시안(밝은 바탕 · 진한 글자)과 반대(어두운 바탕 · 흰 글자), R01 안내 문구 외곽선이 시안보다 두꺼움(4 → 8~13px)
- S2 보고 5장 "통합이 볼 것": S03 넘김은 머리 고침 뒤 수입·지출 아래쪽만 넘긴다 — 시안 to-shop 도 241px 넘김이라 그대로 둔다. P03 감사 지적 · 경고 3회도 고친 뒤 넘김 없음(이유 두 줄일 때). S3 보고 4장 ② P02 업체 이름 머리 칸 여백 위 8 · 아래 10 은 점검에서 짚이지 않아(띠 가운데) 그대로 둔다

## 4. 3층 (사용자) · 사용자 확정값

3층 부탁 하나(지시서 3장 7번): "글자 크기가 크게 바뀐 곳이 거슬리는지" — 그림 넷(S02 일차 72 → 120 · 문서 아래 버튼 34 → 26, P01 내용 22 → 26·28 · 합격기준 37 → 46, R02 시험 도장 150 → 120, R01 말풍선 34 → 26). 사용자: **"다 괜찮아"** → 역할 값(7.1 크기)은 바꾸지 않았다.

**사용자 확정값 · 즉석 조정값** (바인딩 H8 D — 검증한 커밋 `52cf1a2` 뒤에 값만 담은 커밋 `0d221c2` 로 더함)

| 파일 | 전 | 후 | 이유 |
|---|---|---|---|
| `Game/Assets/Scripts/PressLab/ProcurementRules.cs:303` (화면 문구) | AI 분석기 입찰가 표시 "예정가격의 84.2%보다 낮음" | "84.2%보다 낮음" | 첫 업체 입찰가 칸의 이름 띠 "입찰가 · 예정가격 대비" 옆에서 두 줄이 되어 그 줄만 높아졌다(S2 보고 5장 "남은 것"). `Tag` 17 로 잰 폭 228 > 남는 자리 161 → 149. 옛 씬(`PressLabGame`)의 AI 표시도 같은 문구가 된다 |

성능에 영향을 주는 값은 없다.

## 5. 브레인 승인 배치 고침 (D 밖, S3 재확인 생략)

값이 아니라 코드 줄을 바꾼 고침이다. 겹쳐 보기에서 크게 어긋난 것을 브레인에 넘겼고, 브레인이 "통합이 고친다, S3 재확인 생략(화면 배치라 통합의 겹쳐 보기가 확인한다)"으로 승인했다(10/30). S3 가 검증한 커밋 뒤에 더한 커밋이다.

| 커밋 | 파일 · 줄 | 전 | 후 | 확인 |
|---|---|---|---|---|
| `a5c44e5` | `Room/RoomUI.Day.cs` `HeadTitle` (Meta 칸) | 오른쪽 두 줄 칸 안의 Gap(늘어나기 1)이 머리 줄까지 올라가, 종이의 남는 높이를 가운데 넘김 칸과 반씩 나눔 — S02·S03 머리 441px | Meta 칸 `flexibleHeight = 0` — 머리 120px, 남는 높이는 넘김 칸이 가짐 | S02 1·2일차, S03 1일차 다시 찍어 2회차 겹쳐 보기 |
| `a5c44e5` | `Room/RoomUI.Sheets.cs` `BuildVerdict` (P03 변화 칸) | 위 두 칸(평가 점수 · 수수료) + 아래 경고 줄, 값 `NumberLarge` (T-042 구현 때 브레인 결정 2) | **브레인 결정 2 를 되돌림**: 한 줄 세 칸, 값 `Number`(28) — "+121,400원" 어림 137 < 칸 184 | 보통 합격 · 납품 반려 · 감사 지적 경고 3회 모두 넘김 없음 |
| `a5c44e5` | `Room/RoomUI.Shop.cs` `BuildSlot` (S04 장비 칸) | 이름 · 가격이 칸 세로 묶음에 바로 들어가 위에 붙음 | 이름 · 가격을 감싸는 칸(Info, 늘어나기 1, 상하 가운데)을 더함 | 한 줄 이름 칸(AI 분석기 · 내열 토치)의 이름 · 가격이 아이콘 아래 남는 칸 가운데 |
| `31aeaa7` | `Room/RoomUI.Day.cs` `BuildNews` (신문 제호) | "검수일보"(`Title`) 폭이 제 칸 폭과 같아 배치 때 픽셀 맞춤으로 두 줄로 재짐 — 제호 줄 128px, 제호 위 약 65px 빈 칸 | 제호 글자 `horizontalOverflow = Overflow` — 제호 줄 64px | 메모리에서 같은 값으로 1일차를 돌려 2일차 일보 확인 |

같은 원인(칸 폭에 딱 맞는 한 줄 글자가 두 줄로 재짐)이 다른 글자에도 생길 수 있다 — 이번 겹쳐 보기에서는 제호 말고는 보이지 않았다. 다음 묶음에서 같은 꼴(제호 위·글자 위 빈 칸)이 보이면 같은 고침이다.

## 6. 일어난 일

- **메인 트리 브랜치가 통합 중에 바뀌었다**: GitHub Desktop 이 `feat/T-042-ui-text-roles` → `main` 으로 옮기고 #72 를 받아왔다(reflog: `checkout … to main`, `pull --ff --recurse-submodules --progress`). 이때 추적 안 되던 `Prototypes/storyboards/` SVG 셋(P02-clipboard · R01-office · R02-lab-press)이 스태시 `!!GitHub_Desktop<feat/T-042-ui-text-roles>` 에 들어갔다. 통합 커밋(미푸시)은 브랜치에 그대로 있었다. 사용자 승인("되돌려")으로 브랜치를 되돌렸다. **스태시는 사용자 파일이라 건드리지 않았다** — 되돌리기는 사용자 동의를 받아 `git stash apply <sha>` 로 한다(아래 8장)
- **Unity 가 확인 창으로 멈췄다**: 브랜치가 오간 뒤 Play 를 끝내자 바뀐 씬을 다시 가져오며 MCP 가 응답하지 않았다 — 사용자가 에디터 창을 닫아 이어 갔다
- **에디터가 뒤에 있으면 Play 프레임이 돌지 않았다**: `Application.runInBackground = true` 로도 첫 프레임에서 멈춤(`playmode_transition`). `EditorApplication.update` 에서 `EditorApplication.Step()` 을 부르는 임시 훅으로 한 프레임씩 넘겨 돌렸다(게임 시간이 실제보다 빠르게 감 — 자동 진행에는 문제 없음, 손맛은 보지 못함). 시험 뒤 `PlayerSettings.runInBackground` false, Game 창 크기 원래(1280×720)로 되돌림. `InputSystem.settings` 건드리지 않음
- **머지 직전 충돌**: main 에 #72·#74 가 들어와 PR 이 `CONFLICTING` — `Docs/AI-Usage.md` 같은 자리에 양쪽이 더한 줄(UI 글자 역할 표 코드 · 화면 시안 Figma 용 SVG 뽑기)을 둘 다 남긴 머지 커밋 `3959d6c`. 게임 코드 변화 없음. 승인 뒤 더한 커밋이라 사용자에게 다시 물어 "머지"
- 차단 없음

## 7. 범위

`git diff --stat` 머지 전 main(`cf52150`)…`26ec468`: 27 files changed, 1606 insertions(+), 529 deletions(-) — S2 의 24 파일(S3 보고 2.2) + 씬 `Game/Assets/Scenes/LabRoomProto.unity`(메뉴로 다시 만듦) + `Game/Assets/Scripts/PressLab/ProcurementRules.cs`(문구 한 줄) + `Docs/AI-Usage.md`(충돌 해결). 배치 고침은 S2 파일 안(`RoomUI.Day.cs` · `RoomUI.Sheets.cs` · `RoomUI.Shop.cs`). `Game/Assets/Art/`·`Packages`·`ProjectSettings`·`.claude/` 변경 없음

## 8. 정리 (규약 4장 7단계)

- T-042 S2(`[S2] UI 글꼴·글자 역할 표 (T-042)`): 머지 전 브레인이 보관(사용자 승인). S3 는 앞서 보관됨
- 지움: 로컬 · 원격 `feat/T-042-ui-text-roles`(머지 때 함께 지워짐, 확인)
- 지우지 않음: 칩 워크트리 폴더(앱 몫 — `bold-pare-916ab2` 등), 다른 세션 워크트리 · 브랜치, 메인 트리
- **사용자 파일**: GitHub Desktop 스태시(`Prototypes/storyboards/` SVG 셋)는 남아 있다 — 사용자 동의를 받아 `git stash list --format='%H %gs'` 로 SHA 를 찾고 `git stash apply <sha>`(추적 안 되는 파일로 돌아오면 끝). `drop` 은 사용자가 확인한 뒤에만
- 이 보고서 브랜치 `docs/integration-report-text-roles` 는 머지 뒤 브레인이 정리 목록에 둔다

## 9. 진행 상태 문서에 바뀔 줄 (브레인이 고친다)

- `Docs/Tasks.md` T-042: 머지됨 (#66 `26ec468`) — 겹쳐 보기 2회차 · 3층 "다 괜찮아"
- `Docs/Schedule.md`: 글자 역할 표 묶음 끝 표시. 다음 묶음은 낙하실 · 내열실 · 압착 밸브 핸들(`Docs/Integration/Integration_2026-10-30_Labs.md`)

## 브레인에 넘긴 것

- 브레인 승인 배치 고침 넷은 위 5장 — 결정 2(P03 두 줄) 되돌림 포함
- 3층 요청 없음(값이 아닌 것 없음)

## 문서 영향

이번 변경으로 사실이 달라진 문서 — 지시서 2장 편집 허용 안의 것은 이 PR 에서 고쳤다.

- `Docs/Design/Screens.md` **(고침)**
  - 3장 머리 "S02~S06 공통"의 "시안과 다른 점: 글꼴 … 보류" → 글꼴은 시안과 같다(T-042)
  - 7.1 "10/30 브레인 결정 (T-042 보고서 5장)" 줄의 P03 부분 → "P03 변화 칸은 한 줄 세 칸, 값은 `Number`(통합 겹쳐 보기 뒤 브레인 결정 — 두 줄은 보통 합격에서도 넘김이 생겨 되돌림)"(브레인 지시 문구 그대로)
  - S03 · P01 · P02 · P03: T-042 구현 줄(역할 · 브레인 결정 · 즉석 조정 문구 · 3층 결과)
  - 7.1 의 크기 값은 그대로(3층 "다 괜찮아")
- 편집 허용 밖에서 낡은 줄 (적기만 함):
  - `Docs/Reviews/2026-10-30_S2_T-042_UiTextRoles.md` 2장 `PressRoomUI.cs:492` 줄의 "지금" 칸 `Sized(Caption)` — 재작업(5장 1) 뒤 코드는 값과 같은 `Number` 다(S3 보고 4장 ④). 5장 브레인 결정 2(P03 두 줄)는 통합에서 되돌렸다
  - `Docs/Design/Screens.md` P02 T-041 구현 줄의 "입찰가는 가격 오른쪽에 '예정가격의 n%'(가격 글자의 90%)" — T-042 줄로 바뀐 사실을 더했고 T-041 줄은 그때 기록으로 남겼다
  - `Docs/Design/Screens.md` P02 표 3번 함정 체크리스트의 "(입찰가가 예정가격의 84.2%보다 낮음)" — 체크리스트 문구는 그대로이고 AI 표시만 줄였다(사실 변화 없음)
- 진행 상태 문서(`Docs/Tasks.md`·`Docs/Schedule.md`)는 9장의 줄만 적었다
