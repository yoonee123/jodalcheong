# 디자인 시안 보고: 화면 시안을 Figma 용 SVG 로 뽑기 (디자이너 전달)

담당: 개발 (디자인 시안 S2) · 2026-10-30

- 세션: `[S2] 디자인: 시안 SVG 뽑기`
- 입력: `Docs/Design/Briefs/2026-10-30_FigmaSvg.md`
- 브랜치: `docs/figma-svg` (`origin/main` 5302594 에서 땀)
- 산출물: `Prototypes/screens/svg/` (SVG 32장 + `README.md`), `Prototypes/tools/svg-export/` (`export.ps1`·`dom2svg.js`·`presets.js`·`shots.csv`·`README.md`), 이 보고서, `Docs/AI-Usage.md` 한 줄
- 명세·`task_guard`·S3 없음 (하네스 바인딩 H6 "디자인 시안 순환"). 시안 HTML 은 고치지 않았다 (편집 허용 밖 변경 없음)

## 1. 한 것

1. **뽑기 도구** `Prototypes/tools/svg-export/` — Windows PowerShell 5.1 + Edge 헤드리스만 쓴다(설치·외부 라이브러리 없음). `export.ps1` 이 시안을 찍기 모드로 열고, 그 상태를 PNG 로 찍고, 페이지에 `dom2svg.js` 를 넣어 SVG 로 바꾸고, SVG 를 같은 글꼴로 다시 그려 시안과 겹쳐 보는 그림까지 만든다. 다음 묶음 시안도 `shots.csv` 에 줄만 더하면 된다
2. **T01(찍기 모드 없음)** — `presets.js` 가 페이지의 `window.__crank` 로 상태를 띄운다: 시안 보기 도구를 접어 방을 6배로 그리게 한 뒤 숨기고, "시험 중"은 시료를 올린 뒤 조종을 기다리는 첫 모습까지 돌리고, "판정 뒤"는 도구의 "결과" 장면(합격·미달)을 쓴다. 그 뒤 프레임을 멈춰 한 장으로 둔다. 시안 파일은 그대로다
3. **SVG 32장** `Prototypes/screens/svg/` — 요청서 2장 목록 30장 + R01 상호작용 표시(`to-press`)·직원 말풍선(`wrong-door`) 2장. 두 장은 디자이너가 방 위 UI 두 가지(표시·말풍선)를 볼 수 있게 더했다
4. **README** `Prototypes/screens/svg/README.md` — 화면·상태 표(파일 · 화면 · 상태 · 원본 시안 · 아티팩트 링크), Figma 가져오기, 글꼴 안내(제목 글꼴이 없으면 Inter 로 보이고 Do Hyeon 으로 바꿔 보면 된다), "임시 시안 — 구조 전달용, 그림체는 디자이너가 정한다"
5. **Figma 가져오기 시험** — 이 세션의 Figma 연결(계정 `yoonee123`)로 임시 파일 하나를 만들어 SVG 를 실제로 가져와 봤다(4.3). 그 결과로 레이어 이름 속성과 글자 나누는 방식을 정했다

## 2. 뽑은 파일

차이 = 시안을 찍은 그림과 SVG 를 다시 그려 찍은 그림에서 채널 차이 32 를 넘는 픽셀 비율 (같은 페이지 상태를 바로 이어 찍어 비교 — 매번 달라지는 내열 시험의 움직이는 구역도 같은 모습끼리). 글자 = `<text>` 수(외곽선 글자의 뒤 벌 포함).

| 파일 | 화면 · 상태 | 크기 | 글자 | 차이 |
|---|---|---|---|---|
| `R01_idle.svg` | R01 사무실 · 요청서 기다림 | 68 KB | 6 | 0.16% |
| `R01_fax-ring.svg` | R01 사무실 · 팩스 울림 | 68 KB | 6 | 0.16% |
| `R01_to-press.svg` | R01 사무실 · 압착실로 (상호작용 표시) | 70 KB | 10 | 0.13% |
| `R01_wrong-door.svg` | R01 사무실 · 다른 문 (직원 말풍선) | 70 KB | 9 | 0.17% |
| `P01_concrete.svg` | P01 구매요청서 · 레미콘 | 66 KB | 17 | 0.74% |
| `P02_before-pick.svg` | P02 업체 선정서 · 고르기 전 | 80 KB | 64 | 0.73% |
| `P02_after-pick.svg` | P02 업체 선정서 · 고른 뒤 | 81 KB | 65 | 0.74% |
| `P02_ai-used.svg` | P02 업체 선정서 · AI 분석기 쓴 뒤 | 81 KB | 66 | 0.73% |
| `P03_pass-tested.svg` | P03 판정서 · 계약 체결 | 69 KB | 28 | 0.34% |
| `P03_reject.svg` | P03 판정서 · 납품 반려 | 68 KB | 26 | 0.29% |
| `P03_audit.svg` | P03 판정서 · 감사 지적 | 69 KB | 28 | 0.32% |
| `P04_pass.svg` | P04 요청서 결과 · 보통 | 68 KB | 28 | 1.17% |
| `P04_last-of-day.svg` | P04 요청서 결과 · 하루 정산으로 | 68 KB | 28 | 1.17% |
| `S02_good-news.svg` | S02 아침 브리핑 · 사고 없음 | 67 KB | 21 | 0.61% |
| `S02_accident-1.svg` | S02 아침 브리핑 · 사고 1건 | 70 KB | 35 | 0.66% |
| `S03_to-shop.svg` | S03 하루 정산 · 상점으로 | 72 KB | 51 | 0.20% |
| `S04_can-buy.svg` | S04 상점 · 살 수 있음 | 76 KB | 30 | 0.31% |
| `S05_mixed.svg` | S05 인사위원회 · 사유 섞임 | 70 KB | 32 | 0.19% |
| `S06_seogigwan.svg` | S06 엔딩 · 서기관 | 70 KB | 26 | 0.10% |
| `R03_after-pick.svg` | R03 낙하실 · 덮개 없음 | 68 KB | 3 | 0.15% |
| `R03_cover.svg` | R03 낙하실 · 덮개 있음 | 67 KB | 4 | 0.25% |
| `T02_testing.svg` | T02 낙하 · 시험 중 | 75 KB | 20 | 0.55% |
| `T02_result.svg` | T02 낙하 · 합격 | 69 KB | 8 | 0.21% |
| `T02_result-break.svg` | T02 낙하 · 미달 (깨짐) | 70 KB | 8 | 0.24% |
| `R04_after-pick.svg` | R04 내열실 · 덮개 없음 | 66 KB | 3 | 0.15% |
| `R04_cover.svg` | R04 내열실 · 덮개 있음 | 67 KB | 4 | 0.23% |
| `T03_testing.svg` | T03 내열 · 시험 중 | 78 KB | 29 | 0.59% |
| `T03_result.svg` | T03 내열 · 합격 | 68 KB | 8 | 0.25% |
| `T03_result-burn.svg` | T03 내열 · 미달 (타고 녹음) | 69 KB | 8 | 0.27% |
| `T01_testing.svg` | T01 압착 · 시험 중 | 73 KB | 19 | 0.63% |
| `T01_result-pass.svg` | T01 압착 · 합격 | 67 KB | 5 | 0.33% |
| `T01_result-fail.svg` | T01 압착 · 미달 | 69 KB | 5 | 0.35% |

- 모두 1920×1080(`viewBox="0 0 1920 1080"`), 가장 큰 파일 81 KB (2MB 안). 이름은 요청서 예(`P02_after-pick.svg`)처럼 `<화면>_<상태 id>` — 상태 id 는 시안 찍기 모드 id 그대로(T01 은 `testing`·`result-pass`·`result-fail` 을 새로 정함)
- 변환기 경고 0 (흐린 그림자·radial 그라디언트·url 배경·목록 표시·둥근 모서리·`<img>` 를 만나면 경고하는데 다섯 시안에 없다)

## 3. 방법 — 변환기(`dom2svg.js`)가 다루는 것 · 못 다루는 것

**다루는 것**
- 상자: 배경색, 테두리(실선·점선·끊은 선·이중선, 변마다 다른 두께·색, 테두리로 만든 말풍선 꼬리 삼각형), 딱딱한 그림자(밖·안, 여러 겹 — 문서 상자의 안쪽 테두리, 제목 패의 위아래 밝은·어두운 줄, 직인의 겹 테두리), `linear-gradient`·`repeating-linear-gradient` 배경(금색 못, 고른 업체 열의 옅은 파랑, 낙하 게이지 눈금, 큰 버튼의 노란·검은 빗금 — 끊긴 색 띠라 사각형·다각형으로). 네 변이 같은 실선이면 칠과 선을 사각형 하나로(Figma 에서 고치기 쉽게). 상자 가장자리는 Chrome 처럼 정수 픽셀에 맞춘다
- 글자: 글자 노드마다 줄을 재서 `<text>`/`<tspan x y>`(기준선은 글꼴 위 높이로). 숫자 글꼴(DotGothic16)에 없는 한글처럼 한 줄에 글꼴이 섞이면 글꼴 조각마다 `<text>` 를 따로(시작 x 는 그 조각 첫 글자의 실제 자리). 글꼴에 그 글자가 있는지는 웹 글꼴의 `unicode-range` 와, 제목 글꼴은 otf 의 cmap 표(`export.ps1` 이 읽음)로 판단. 안내 문구의 8방향 4px 외곽은 굵은 선 두른 같은 글자 한 벌을 뒤에
- 제목 글꼴 이름: otf 의 name 표에서 읽은 family `TmonMonsoriOTF`(한국어 `Tmon몬소리OTF`, 스타일 Black, OS/2 굵기 900). SVG 에는 `font-family="TmonMonsoriOTF" font-weight="900"` 로 써서 Figma 가 Regular 를 찾지 않게 했다. 본문 `IBM Plex Sans KR`, 숫자 `DotGothic16`, T01 제목체 `Do Hyeon`
- 도트 그림: `<canvas>` → 표시 크기의 정수배 PNG(가장 가까운 픽셀) `<image>`. 방 그림은 1920×1080 캔버스 그대로(6배), 상점 아이콘은 28×24 → 112×96(4배). 아이콘에 걸린 CSS `grayscale·brightness` 는 그림에 구워 넣었다
- 안에 든 `<svg>`(T01 가압 속도 계기·핸들, 낙하·내열 조종 버튼 화살표): 계산된 칠·선·점선을 속성으로 옮겨 `<g transform>` 으로
- 회전(도장·쪽지·신문·직인·테이프)은 회전을 잠시 떼고 잰 뒤 `<g transform="matrix(…)">`, 투명도는 `<g opacity>`, 넘쳐서 넘겨 읽는 칸은 `clip-path`(가린 줄도 SVG 안에 있다). `::before`·`::after` 는 잠시 진짜 span 으로 바꿔 그린 뒤 되돌린다. CSS 필터 `grayscale·brightness` 는 결과 색으로 칠한다
- 레이어 이름: 큰 덩어리마다 `id`(영문, 예 `doc-box`)와 `data-name`(한국어, 예 "문서 상자") — 이름표는 변환기 맨 위 `NAMES`. 여러 줄 글자 묶음은 글자 내용으로
- `foreignObject`·CSS 필터·블렌드·`<style>` 없음 (32장 grep 0)

**못 다루는 것** (지금 시안에는 없음 — 만나면 경고): 흐린 그림자(딱딱하게 바꿈), radial·conic 그라디언트, `url()` 배경 그림, 목록 표시(`::marker`), 둥근 모서리, `<img>`, `grayscale·brightness·opacity` 밖의 CSS 필터

## 4. 확인

### 4.1 겹쳐 보기

32장 모두 시안 그림 · SVG 다시 그린 그림 · 나란히 · 겹침 · 차이 그림을 만들었다. **크게 어긋난 것 없음** (최대 1.17%, 2장의 "차이" 칸). 남은 차이는 글자 가장자리 안티앨리어싱과, 내용 높이에 맞춘 문서 상자(P01·P04)가 가운데 놓이며 생긴 0.5px 안팎 밀림이다(확대해 봄).

- 확인 중 고친 것 둘: ① 회전 행렬 숫자를 소수 둘째 자리로 잘라 회전한 쪽지·신문이 원점에서 먼 곳에서 2~4px 밀림(S02 2.9%) → 소수 여섯째 자리로(0.66%) ② 상자 가장자리가 소수점이라 반 픽셀 흐림 → 정수 픽셀에 맞춤. 그 밖에 점선을 Chrome 처럼 네모 점으로
- 그림 폴더(저장소 밖, 이 세션 임시 폴더): `C:\Users\User\AppData\Local\Temp\claude\C--Unity-Workspace-jodalcheong--claude-worktrees-design-tests-tune-5db14c\ca7654e7-c165-4ff1-b3cf-c2d8808025b6\scratchpad\check\` — `<이름>_html.png`·`_svg.png`·`_side.png`·`_overlay.png`·`_diff.png`, 요약 `summary.csv`. 다시 만들려면 `& Prototypes/tools/svg-export/export.ps1` (기본 `$env:TEMP\svg-export\`)
- 겹쳐 보기 도구 `ui-compare/compare.ps1` 은 쓰지 않고 같은 그림 코드를 `export.ps1` 에 넣었다 — compare.ps1 은 시안을 다시 찍어 내열 시험 구역처럼 매번 다른 장면이 어긋나고, T01 은 찍기 모드가 없어서다

### 4.2 grep

`foreignObject` 0, `filter`·`mix-blend`·`<style>` 0, 글자는 모두 `<text>`(외곽선으로 바꾼 글자 없음), 도트 그림 `<image>` 는 화면마다 1개(S04 5개 — 방 + 장비 아이콘 4).

### 4.3 Figma 가져오기 (실제로 해 봄)

Figma 플러그인 API `figma.createNodeFromSvg`(캔버스에 끌어 놓기와 같은 가져오기)로, 사용자 Figma 초안에 만든 임시 파일 **"[임시] 시안 SVG 가져오기 시험 (2026-10-30)"** (`https://www.figma.com/design/IDulZcjUnL4zZKWpkWIEUf`) 에 S05·T01(도트 그림은 1픽셀 자리표시)과 작은 시험 SVG 둘을 넣었다. Figma 의 구글 글꼴만 있는 환경이다.

| 본 것 | 결과 | SVG 에 반영 |
|---|---|---|
| 레이어 이름 | **`data-name` 을 읽는다** ("문서 상자"·"종이"·"직인"·"방 그림" …). `id` 는 쓰지 않는다 | 큰 덩어리마다 `data-name` 한국어, `id` 영문 |
| 글자 | 편집 가능한 글자 레이어. 줄마다 레이어 하나(여러 줄이면 "Group" 묶음), 이름 = 글자 내용 | 여러 줄 글자 묶음에 글자 내용 이름 |
| 한 `<text>` 안의 글꼴 섞인 `<tspan>` | **첫 글꼴로 합쳐진다** ("문서번호 인사-2026-05" 가 전부 IBM Plex) | 글꼴 조각마다 `<text>` 를 따로 — 그 꼴로 쓴 시험 SVG 를 넣어 보니 "27,600,000"(DotGothic16)·"원"(IBM Plex) 이 각자 맞는 글꼴로 들어옴 (32장 최종본 자체는 Figma 에 다시 넣어 보지 않았다) |
| 글꼴 | IBM Plex Sans KR Regular·Bold, DotGothic16, Do Hyeon 이름 그대로. **없는 글꼴(TmonMonsoriOTF)은 경고 없이 Inter**(굵기 900 → Inter Bold). 글꼴 목록(`TmonMonsoriOTF, Do Hyeon`)은 따르지 않는다 | README 에 "제목이 Inter 로 보이면 설치하거나 Do Hyeon 으로" |
| 자간 `letter-spacing` | 속성·style·em 어느 꼴도 가져오지 않는다 | SVG 에는 남기고 README 에 적음 |
| 상자·선 | `<rect>` 도 Vector 로. 점선 패턴·회전·투명도·`clip-path`(가림 묶음)·이미지 채움 그대로 | — |
| 모양 | 스크린샷으로 S05 가 시안 배치 그대로인 것을 봤다(제목만 Inter) | — |

디자이너 PC(Mac)에 TmonMonsoriOTF 가 설치돼 있을 때 Figma 가 이 family 이름으로 찾는지는 이 환경에서 확인할 수 없었다.

## 5. 브레인이 정할 것

1. **제목 글꼴** — 디자이너 Figma 에 TmonMonsoriOTF 가 없으면 제목·칸 띠·제목 패·도장 글자가 경고 없이 Inter 로 보인다. 그대로(README 안내) 둘지, Do Hyeon 판을 따로 뽑을지(`export.ps1` 의 `$optsBase` 줄에서 `familyMap`·`weights` 를 바꿔 다시 뽑으면 된다) 정한다
2. **T01 은 Do Hyeon** — T01 시안이 글자 역할 정리 전 판이라 제목체가 Do Hyeon, 크기도 역할 표와 다르다. "있는 그대로"라 그대로 뽑았다
3. **Figma 임시 파일** — 위 시험 파일이 사용자 초안에 남아 있다. 필요 없으면 지워도 된다(저는 지우지 않았다)
4. **R01 두 장 추가** — 요청서 목록(30장)에 R01 `to-press`·`wrong-door` 를 더해 32장이다. 빼려면 두 파일과 README 두 줄만 지우면 된다

## 6. 끝내기

- 헤드리스 Edge 는 화면마다 같은 한 개를 쓰고 끝에 닫는다. 끝난 뒤 `find_worktree_procs.ps1` — 이 워크트리를 잡은 프로세스 0 (메인 트리의 Unity·MCP 만 보임)
- 편집 허용 밖 변경 없음. 시안 HTML·`Game/`·디자이너 폴더는 읽기만 했다(제목 글꼴 otf 의 이름·cmap·굵기 읽기)
