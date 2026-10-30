# 시안 → Figma 용 SVG 뽑기 (svg-export)

담당: 개발 (디자인 시안 S2) · 2026-10-30

디자인 시안(`Prototypes/screens/*.html`)의 화면·상태 하나를 **Figma 로 가져와 고칠 수 있는 SVG 한 장**(1920×1080)으로 뽑는다. 글자는 `<text>`(편집 가능한 글자 레이어), 상자·선·그림자는 벡터, 도트 그림(`<canvas>`)만 PNG `<image>` 로 들어간다. 뽑은 파일과 화면 목록은 `Prototypes/screens/svg/README.md`.

- 설치 없음: Windows PowerShell 5.1(`System.Drawing`) + Microsoft Edge 헤드리스만 쓴다. 외부 라이브러리 없음
- 시안 HTML 은 고치지 않는다 — 찍기 모드(`?shot=&state=`)로 열고, 찍기 모드가 없는 시안은 `presets.js` 가 페이지 JS 로 그 상태를 띄운다

## 파일

| 파일 | 하는 일 |
|---|---|
| `export.ps1` | 실행기. Edge 를 띄워 `shots.csv` 의 화면을 차례로 열고, 찍고, SVG 로 바꾸고, 확인 그림을 만든다. UTF-8 BOM 으로 저장한다 |
| `dom2svg.js` | 페이지 안에서 도는 변환기 (`window.__dom2svg.run(opts)`) — 맨 위 주석에 다루는 것·못 다루는 것 |
| `presets.js` | 찍기 모드가 없는 시안의 상태 띄우기 (지금은 T01 — `t01:testing` · `t01:result-pass` · `t01:result-fail`) |
| `shots.csv` | 뽑을 목록: `name`(파일 이름) · `html` · `shot` · `state` · `preset` · `screen` · `label` |

## 쓰는 법 (저장소 루트에서 PowerShell)

```powershell
& Prototypes/tools/svg-export/export.ps1                          # shots.csv 전부 → Prototypes/screens/svg/
& Prototypes/tools/svg-export/export.ps1 -Only P02*,T01_testing   # 이름으로 골라서
& Prototypes/tools/svg-export/export.ps1 -Html Prototypes/screens/P01-P04_popups.html -Shot P02 -State judged -Name P02_judged
```

- 한 장에 6~10초. 출력 줄: 크기 · 글자 · 사각형 · 모양 · 선 · 그림 수, 경고, 쓴 글꼴, 확인 결과(다른 픽셀 비율)
- `-NoCheck` 로 확인을 끈다. `-OutDir` 로 SVG 폴더, `-CheckDir`(기본 `$env:TEMP\svg-export`) 로 확인 그림 폴더를 바꾼다
- 다음 묶음 시안: 시안에 찍기 모드를 두고(ui-compare README 의 규칙) `shots.csv` 에 줄을 더한다. 찍기 모드가 없으면 `presets.js` 에 함수를 더한다

## 확인 그림

`-CheckDir` 에 화면마다 넷: `<이름>_html.png`(시안을 그 상태로 찍은 것), `_svg.png`(뽑은 SVG 를 같은 글꼴로 다시 그려 찍은 것), `_side.png`(나란히), `_overlay.png`(겹침), `_diff.png`(다른 곳만 밝게). 시안을 찍은 바로 그 페이지 상태를 SVG 로 바꾸므로, 매번 달라지는 장면(내열 시험의 움직이는 구역 등)도 같은 모습끼리 비교한다.

## Figma 가져오기에서 확인한 것 (2026-10-30, Figma 플러그인 API `createNodeFromSvg` — 끌어 놓기와 같은 가져오기)

- 레이어 이름은 **`data-name`** 을 읽는다 → 큰 덩어리마다 `data-name`(한국어)을, `id` 에는 영문을 둔다
- `<text>` 는 편집 가능한 글자 레이어가 된다. 줄(`<tspan>`)마다 레이어 하나, 여러 줄이면 묶음
- 한 `<text>` 안에서 `<tspan>` 의 글꼴이 다르면 **첫 글꼴로 합쳐진다** → 한 줄에 글꼴이 섞이면(숫자 글꼴 + 한글) 글꼴 조각마다 `<text>` 를 따로 둔다
- `letter-spacing` 은 속성·style·em 어느 꼴로 써도 **가져오지 않는다** (SVG 에는 남긴다)
- 글꼴 목록(`A, B`)을 따르지 않고, 없는 글꼴은 **경고 없이 Inter** 로 바뀐다 → 제목 글꼴(TmonMonsoriOTF)이 없는 PC 에서는 제목이 Inter 로 보인다
- `<rect>` 도 벡터(Vector)로 들어오고, 점선(`stroke-dasharray`)·회전(`transform`)·투명도·`clip-path`(가림 묶음)는 그대로 들어온다
