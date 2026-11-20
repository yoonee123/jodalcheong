# 시안·게임 겹쳐 보기 (ui-compare)

담당: 개발 (디자인 시안 S2) · 2026-10-30 · T-043

같은 화면을 디자인 시안(`Prototypes/screens/*.html` 찍기 모드)과 게임에서 찍어 **나란히·겹침·차이** 그림 셋을 만든다. 통합은 사용자 미리보기 전에 UI·캐릭터·연출을 대조한다(루트 `CLAUDE.md` H7).

- 설치 없음: Windows PowerShell 5.1(`System.Drawing`) + Microsoft Edge 헤드리스만 쓴다
- 그림은 저장소 밖 `$env:TEMP\ui-compare\` 에 쌓인다(`-Out` 으로 바꿀 수 있다)

## 통합이 쓰는 순서

1. **게임에서 찍기** — 그 화면을 띄우고 Game 창을 1920×1080 으로 둔 뒤 `ScreenCapture.CaptureScreenshot("<경로>.png")` (MCP 스크린샷은 Play 중 오류 — 바인딩 H7). 16:9 가 아니면 도구가 멈춘다
2. **도구 돌리기** — PowerShell 에서 저장소 루트 기준:

   ```powershell
   & Prototypes/tools/ui-compare/compare.ps1 -Html Prototypes/screens/P01-P04_popups.html -Shot P02 -State after-pick -Unity C:/caps/p02.png
   ```

   출력 위쪽은 **시안 쪽 점검**이다. `제목 글꼴: TmonMonsori` · `역할 클래스 없는 글자: 0` · `칸을 넘친 글자: 0` · `페이지 오류: 0` 이 아니면 시안부터 브레인에 넘긴다. `넘겨 읽는 칸` 은 넘겨야 보이는 길이다(게임도 같은지 본다)
3. **"다른 눈" 점검** — 승인본과 게임의 같은 상태·시점에서 얻은 그림 셋, 지시서의 최종 도트 크기·기준점과 `Docs/Design/Screens.md` 7.1 표로 `REVIEW_PROMPT.md`를 채운다. 연출은 시작·동작 중·전환 뒤의 비교 그림과 필요한 연속 프레임이나 영상을 준다. 도구는 정지 이미지의 차이를 그리므로 움직임은 그 자료로 검토한다.
4. **고치기** — 승인값과 다른 크기, 빠진 합성 픽셀, 가림·타이밍, 눈에 띄는 UI 차이를 고친다. 값은 H8 D로 조정하고, 다른 변경은 브레인에게 모아 전달한다.
5. **다시 찍기** — 고친 항목을 같은 시점에서 대조한다. 재검토는 새 점검자에게 맡기고 화면마다 두 회 안에서 다듬는다(H7).
6. **보고** — 마지막 비교 그림과 연출 자료의 경로, 남은 차이를 통합 보고서에 적는다. 사용자 확정값이나 브레인 결정에 따른 차이는 "의도한 차이"로 적는다.

시안만 찍으려면 `-HtmlOnly` (`<화면>[_<상태>]_html.png` 하나와 시안 점검만).

## 매개변수

| 이름 | 뜻 |
|---|---|
| `-Html` | 시안 파일 (찍기 모드가 있는 `Prototypes/screens/*.html`) |
| `-Shot` | 화면 id (아래 표, 대소문자 무관) |
| `-State` | 상태 id. 빼면 그 화면의 기본 상태 |
| `-Unity` | 게임 캡처 PNG. 1920×1080 이 아니면 1920×1080 으로 맞춘다(정수배는 도트가 번지지 않게) |
| `-Out` | 그림 폴더 (기본 `$env:TEMP\ui-compare`) |
| `-HtmlOnly` | 시안만 찍는다 |
| `-TimeoutSec` | 시안이 `data-ready` 를 붙일 때까지 기다리는 시간 (기본 60) |

나오는 그림: `<화면>[_<상태>]_html.png`(시안), `_side.png`(왼쪽 시안 · 오른쪽 게임, 아래 48px 이름 띠), `_overlay.png`(시안 위에 게임 50%), `_diff.png`(같은 곳은 어둡게, 채널 차이 32 넘는 곳은 밝게 — 다른 픽셀 비율을 출력에 적는다).

## 화면 id

정본은 각 시안 파일 맨 위 주석이다. 지금(10/30) 찍기 모드가 있는 화면:

| 시안 파일 | 화면 | 상태 (* 기본) |
|---|---|---|
| `R01_office.html` | R01 사무실 | idle · fax-ring · read-request · to-press* · desk-again · wrong-door · door-open · result · no-request |
| `P01-P04_popups.html` | P01 구매요청서 | concrete* · block · crate |
| | P02 클립보드(업체 선정서) | before-pick* · after-pick · locked · ai-used · judged |
| | P03 판정서 | pass-tested* · pass-untested · reject · audit · audit-warn3 |
| | P04 요청서 결과 | pass* · reject · audit · last-of-day |
| `S02-S06_day.html` | S02 아침 브리핑 | good-news · accident-1* · accident-2 · accident-out |
| | S03 하루 정산 | to-shop* · to-ending · to-committee |
| | S04 상점 | can-buy* · short-money · owned · coming-soon · labs-open |
| | S05 인사위원회 | audit · accident · mixed* |
| | S06 엔딩 | samugwan · seogigwan* · gukjang |
| `R03-R04_labs.html` | R03 낙하실 · R04 내열실 | before-pick · after-pick* · cover · testing · result · clipboard · R03 만 result-crack · result-break · R04 만 result-burn |
| | T02 낙하 시험 · T03 내열 시험 | R03·R04 의 testing (상태를 빼면 testing) |

`T01_press_pump.html`(압착 시험)은 아직 찍기 모드가 없다. "시험 중"(testing)은 시료를 올린 뒤 조종을 기다리는 첫 모습에서 멈춘다 — 손동작 도중의 모습은 찍기 모드로 만들 수 없으니, 게임도 같은 첫 모습에서 찍어 비교한다.

## 알아 둘 것

- 찍기 모드(`?shot=…&state=…`)는 시안 보기 도구를 숨기고 움직임을 멈춘 채 1920×1080 에 1:1 로 그린다. 글꼴이 다 오면 `<html data-ready="1">` 을 붙이고 도구가 그것을 기다린다
- 제목 글꼴은 저장소의 `Game/Assets/Art/Fonts/font_tmonmonsori.otf` 를 상대 경로로 읽는다. 도구는 Edge 임시 프로필(`$env:TEMP\ui-compare\edge-profile`, 지우지 않고 다시 쓴다)에 `--allow-file-access-from-files` 를 줘 file 주소에서도 읽게 한다. 게시본(claude.ai)에는 이 글꼴 파일을 올리지 않아 Do Hyeon 으로 보인다
- 시안 CSS 는 글꼴의 줄 상자 그대로 그린다. 게임은 가운데 맞춤 글자의 상하 가운데를 `UiKit` 에서 보정하므로(T-042), 칸 띠 글자처럼 가운데 맞춤인 곳은 몇 px 차이가 날 수 있다
- 처음 실행은 구글 글꼴을 받느라 몇 초 더 걸린다. 한 화면에 6초 안팎
- `compare.ps1` 은 UTF-8 BOM 으로 저장한다(Windows PowerShell 5.1 이 한글을 읽게). 고칠 때 BOM 을 지우지 않는다
