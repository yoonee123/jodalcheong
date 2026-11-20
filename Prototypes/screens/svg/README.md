# 화면 시안 SVG — Figma 로 가져가기 (디자이너 전달용)

담당: 개발 (디자인 시안 S2) · 2026-10-30

> **임시 시안 — 구조 전달용, 그림체는 디자이너가 정한다.** 화면마다 어떤 칸·버튼·글자가 어디에 있는지를 넘기는 것이다. 색·모양·도트 그림은 다시 그려도 된다.

10/30 에 사용자 확인을 받은 시안 다섯 파일을 화면·상태마다 **960×540** SVG 한 장(32장)으로 뽑았다. 960×540 은 도트 320×180 의 3배(도트 1칸 = 3px)이고, 게임 기준 화면(1920×1080)의 절반이다. 겉 크기만 줄인 것이 아니라 좌표·크기·글자 크기·선 굵기를 모두 절반으로 계산해 넣었다(`viewBox="0 0 960 540"`) — 10/30 첫 판(1920×1080)을 사용자 요청으로 바꿨다.

## Figma 로 가져오기

1. Figma 캔버스에 SVG 파일을 끌어 놓는다 (여러 개 한꺼번에 가능). 화면마다 960×540 프레임 하나가 생긴다
2. **글자**는 편집할 수 있는 글자 레이어다. 레이어 이름 = 글자 내용, 줄마다 레이어 하나(여러 줄이면 묶음)
3. **상자·테두리·선·점선·그림자**는 벡터다 — 칠·선 색을 바로 바꿀 수 있다. 회전한 도장·쪽지는 회전한 채로 들어온다
4. **큰 덩어리**는 한국어 이름의 묶음이다: 문서 상자 · 제목 패 · 종이 · 칸 띠 · 칸 표 · 업체 서류 표 · 아래 버튼 줄 · 버튼 · 시험 제어반 · 가압 속도 계기 · 일차 · 일시정지 · 안내 문구 · 직원 말풍선 · 도장 …
5. **도트 그림**(방·장비·직원·시료)은 "방 그림" 한 장(PNG, 960×540, 도트 3배 — 흐림 없이 칸이 고르다)이다. 상점 장비 아이콘만 칸마다 따로 있다(56×48, 도트 2배)
   - 1920 판에서 홀수 px 였던 자리·크기는 절반이 되어 `.5` 가 된다(예 x 327.5). Figma 100% 보기에서 그 가장자리가 반 픽셀 흐리게 보일 수 있다 — 200% 로 보면 또렷하다
6. **넘겨 읽는 칸**(문서 가운데)은 시안처럼 보이는 만큼만 보이게 가림(clip) 묶음으로 들어온다. 가림을 풀면 아래 숨은 줄도 들어 있다 (P02 의 "시험을 시작하면 남은 시험 −1", S05 의 서명·직인 등)

## 글꼴

| 쓰는 곳 | 글꼴 | Figma 에서 |
|---|---|---|
| 제목·칸 띠·제목 패·꼬리표·도장 (글자 역할 Hero·Title·Heading·Label) | **TmonMonsoriOTF** Black (한국어 이름 "Tmon몬소리OTF", 파일 `Game/Assets/Art/Fonts/font_tmonmonsori.otf`) | 이 글꼴이 PC 에 설치돼 있어야 보인다. **없으면 Figma 가 경고 없이 Inter 로 바꾼다** — Inter 에는 한글이 없어 제목 글자가 비어 보이거나 다른 글꼴로 보일 수 있다(레이어와 글자 내용은 남아 있다). 그러면 글꼴을 설치하거나, 그 글자들을 골라 **Do Hyeon** 으로 바꿔 보면 된다 |
| 본문 | IBM Plex Sans KR (Regular · Bold, T01 은 Medium 도) | Figma 기본 구글 글꼴 |
| 숫자 | DotGothic16 | Figma 기본 구글 글꼴. 이 글꼴에 없는 한글(원·건·회·점 등)은 IBM Plex Sans KR 로 된 **따로 된 글자 레이어**다 (Figma 는 한 글자 레이어 안의 글꼴 섞임을 가져오지 않는다) |
| T01 압착의 제목체 | Do Hyeon | T01 시안은 글자 역할 정리 전 판이라 제목 글꼴 대신 Do Hyeon 이다 |

- 글자 크기·굵기는 게임과 같은 글자 역할 표를 따른다 — 정본은 `Docs/Design/Screens.md` 7.1. **표의 px 는 1080p 기준이라 이 960 판의 글자는 표 값의 절반이다** (본문 26 → 13, `Caption` 21 → 10.5, `Heading` 46 → 23, `Title` 64 → 32). Figma 에서 실제로 가져와 절반으로 들어오는 것을 확인했다
- **자간은 Figma 가 가져오지 않는다.** 칸 띠(0.06em)·제목 패(0.04em)·요약 칸 이름·작은 머리 글자(0.04~0.08em) 몇 곳만 자간이 있으니, 필요하면 Figma 에서 다시 준다
- 안내 문구의 검은 외곽(2px, 게임 화면에서는 4px)은 같은 글자 두 벌이다 ("외곽선 글자" 묶음: 뒤 = 굵은 선, 앞 = 글자)

## 화면 · 상태

원본 시안을 브라우저로 보려면 아티팩트 링크를 연다 (시안 보기 도구로 상태를 바꿔 볼 수 있다).

| 파일 | 화면 | 상태 | 원본 시안 | 아티팩트 |
|---|---|---|---|---|
| `R01_idle.svg` | R01 사무실 | 요청서 기다림 (대기) | `R01_office.html` | [사무실](https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT) |
| `R01_fax-ring.svg` | R01 사무실 | 팩스 울림 | `R01_office.html` | [사무실](https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT) |
| `R01_to-press.svg` | R01 사무실 | 압착실로 (상호작용 표시) | `R01_office.html` | [사무실](https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT) |
| `R01_wrong-door.svg` | R01 사무실 | 다른 문을 누름 (직원 말풍선) | `R01_office.html` | [사무실](https://claude.ai/artifact/8YbU6vJrVuKVNjfA3T8LHT) |
| `P01_concrete.svg` | P01 구매요청서 | 레미콘 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P02_before-pick.svg` | P02 업체 선정서 | 업체 고르기 전 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P02_after-pick.svg` | P02 업체 선정서 | 업체 고른 뒤 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P02_ai-used.svg` | P02 업체 선정서 | AI 분석기 쓴 뒤 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P03_pass-tested.svg` | P03 판정서 | 계약 체결 (시험 합격) | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P03_reject.svg` | P03 판정서 | 납품 반려 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P03_audit.svg` | P03 판정서 | 감사 지적 | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P04_pass.svg` | P04 요청서 결과 | 보통 (계약 체결) | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `P04_last-of-day.svg` | P04 요청서 결과 | 그날 마지막 (하루 정산으로) | `P01-P04_popups.html` | [펼침 창](https://claude.ai/artifact/Bhsp7JoRqTfcj9K6GmYNid) |
| `S02_good-news.svg` | S02 아침 브리핑 | 사고 소식 없음 (좋은 소식) | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `S02_accident-1.svg` | S02 아침 브리핑 | 사고 소식 있음 (1건) | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `S03_to-shop.svg` | S03 하루 정산 | 상점으로 | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `S04_can-buy.svg` | S04 상점 | 살 수 있음 | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `S05_mixed.svg` | S05 인사위원회 | 사유가 섞임 | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `S06_seogigwan.svg` | S06 엔딩 | 서기관 | `S02-S06_day.html` | [하루 앞뒤 화면](https://claude.ai/artifact/AWCWmuSNexFfgYKZ3HZn26) |
| `R03_after-pick.svg` | R03 낙하실 | 덮개 없음 (업체 고른 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `R03_cover.svg` | R03 낙하실 | 덮개 있음 (장비 사기 전) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T02_testing.svg` | T02 낙하 시험 | 시험 중 | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T02_result.svg` | T02 낙하 시험 | 합격 (판정 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T02_result-break.svg` | T02 낙하 시험 | 미달 · 깨짐 (판정 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `R04_after-pick.svg` | R04 내열실 | 덮개 없음 (업체 고른 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `R04_cover.svg` | R04 내열실 | 덮개 있음 (장비 사기 전) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T03_testing.svg` | T03 내열 시험 | 시험 중 | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T03_result.svg` | T03 내열 시험 | 합격 (판정 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T03_result-burn.svg` | T03 내열 시험 | 미달 · 타고 녹음 (판정 뒤) | `R03-R04_labs.html` | [낙하·내열](https://claude.ai/artifact/Qfu5S4bwX9NoTdMiZ15nwi) |
| `T01_testing.svg` | T01 압착 시험 | 시험 중 | `T01_press_pump.html` | [압착](https://claude.ai/artifact/EHVW1YX4qpUpKy64pehtzM) |
| `T01_result-pass.svg` | T01 압착 시험 | 합격 (판정 뒤) | `T01_press_pump.html` | [압착](https://claude.ai/artifact/EHVW1YX4qpUpKy64pehtzM) |
| `T01_result-fail.svg` | T01 압착 시험 | 미달 (판정 뒤) | `T01_press_pump.html` | [압착](https://claude.ai/artifact/EHVW1YX4qpUpKy64pehtzM) |
| `S01_normal.svg` | S01 타이틀 | 보통 (소리 켜짐) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `S01_sound-off.svg` | S01 타이틀 | 소리 꺼짐 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P05_normal.svg` | P05 일시정지 | 보통 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P05_restart-confirm.svg` | P05 일시정지 | 처음부터 확인 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P05_controls.svg` | P05 일시정지 | 조작 안내 펼침 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_greet.svg` | 0일차 연수 | 1 사무실 인사 (대화창 · 선배) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_walk.svg` | 0일차 연수 | 2 걷기 (키보드 입력 표시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_walk-touch.svg` | 0일차 연수 | 2 걷기 (터치 기기 입력 표시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_fax.svg` | 0일차 연수 | 3 구매요청서 위 대화창 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_to-lab.svg` | 0일차 연수 | 4 낙하실 문으로 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_clipboard.svg` | 0일차 연수 | 5 업체 선정서 위 대화창 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_drop.svg` | 0일차 연수 | 6 낙하 시험 (제어반 옆 대화창) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_judge.svg` | 0일차 연수 | 7 판정서 (대화창 숨김) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_wrap.svg` | 0일차 연수 | 7 마무리 (1일차로) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_test-btn.svg` | 0일차 연수 | 5 업체 고른 뒤 시험하기 | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_sheet-head.svg` | 0일차 연수 | 5 업체 선정서 읽기 · 머리 (가리킴 표시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_sheet-table.svg` | 0일차 연수 | 5 업체 선정서 읽기 · 표 (가리킴 표시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `D0_sheet-judge.svg` | 0일차 연수 | 5 고르는 법 · 볼 줄 (가리킴 표시 셋) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P02_test-cover.svg` | P02 업체 선정서 | 시험하기 막힘 · 장비 덮개 (1~5일차 예시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P02_test-no-tests.svg` | P02 업체 선정서 | 시험하기 막힘 · 시험 횟수 0 (1~5일차 예시) | `S01-P05-D0_title-tutorial.html` | [타이틀·0일차](https://claude.ai/artifact/1kDmKCeDDPLDCnfHapabTp) |
| `P01_pick-open.svg` | P01 구매요청서 고르기 | 열린 장 (1일차 둘째 묶음 1/3 · 압착) | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-locked.svg` | P01 구매요청서 고르기 | 잠긴 장 (2/3 · 낙하 시험대 없음) | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-owned.svg` | P01 구매요청서 고르기 | 장비 산 뒤 (3일차 둘째 묶음 3/3 · 내열) | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-taken.svg` | P01 구매요청서 고르기 | 맡은 뒤 (한 장만 남음) | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-swipe.svg` | P01 구매요청서 고르기 | 끌어 넘기는 중 (터치 기기 — 다음 장이 오른쪽에서 들어온다) | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-flip.svg` | P01 구매요청서 고르기 (2판 넘김 방식) | B 위로 넘기기 — 1/3 이 위로 젖혀지는 중간, 아래에 2/3 | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-stack.svg` | P01 구매요청서 고르기 (2판 넘김 방식) | C 서류 더미 — 1/3 이 맨 위, 뒤 장 가장자리에 실험실 색 띠·자물쇠 | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-tabs.svg` | P01 구매요청서 고르기 (2판 넘김 방식) | D 색인 탭 — 1/3 을 펼친 모습, 탭 셋 | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-tabs-locked.svg` | P01 구매요청서 고르기 (2판 넘김 방식) | D 색인 탭 — 2/3 잠긴 장을 펼친 모습 | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_pick-grid.svg` | P01 구매요청서 고르기 (2판 넘김 방식) | E 세 장 한눈에 — 요약 카드 셋 | `P01_request-pick.html` | [구매요청서 고르기](https://claude.ai/artifact/Bqa5qhiZNzYPDccbFhYTWJ) |
| `P01_fax-tabs.svg` | P01 구매요청서 팩스 용지 | 보도블록 · 색인 탭 | `P01_request-pick.html?shot=P01&state=tabs` | — |
| `P01_fax-locked.svg` | P01 구매요청서 팩스 용지 | 안전모 · 낙하 시험대 잠김 | `P01_request-pick.html?shot=P01&state=tabs-locked` | — |
| `P01_fax-urgent.svg` | P01 구매요청서 팩스 용지 | 긴급 레미콘 · 색인 탭 도장 | `P01_request-pick.html?shot=P01&state=urgent` | — |
| `P01_fax-taken.svg` | P01 구매요청서 팩스 용지 | 맡은 뒤 한 장 | `P01_request-pick.html?shot=P01&state=taken` | — |
| `P01_fax-owned.svg` | P01 구매요청서 팩스 용지 | 방화복 · 내열 토치 구입 뒤 | `P01_request-pick.html?shot=P01&state=owned` | — |
| `P01_fax-blue.svg` | P01 구매요청서 팩스 용지 | 청색 인쇄 | `P01_request-pick.html?shot=P01&state=paper-blue` | — |
| `P01_fax-thermal.svg` | P01 구매요청서 팩스 용지 | 호박색 감열지 | `P01_request-pick.html?shot=P01&state=paper-thermal` | — |
| `P01_fax-rust.svg` | P01 구매요청서 팩스 용지 | 주홍 수신 도장 | `P01_request-pick.html?shot=P01&state=paper-rust` | — |
| `P02_clipboard-a_open.svg` | P02 업체 선정서 (세로 클립보드 초안, 11/05) | A 표를 좁게 — 업체 고르기 전 | `P02_clipboard-vertical.html` | [세로 클립보드](https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL) |
| `P02_clipboard-b_open.svg` | P02 업체 선정서 (세로 클립보드 **B — 11/05 사용자 결정**, 디자이너 완성본의 바탕) | B 업체마다 한 장 (색인 탭: 이름 · 예정가격 대비 %) — 업체 고르기 전 | `P02_clipboard-vertical.html` | [세로 클립보드](https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL) |
| `P02_clipboard-b_picked.svg` | P02 업체 선정서 (세로 클립보드 **B — 11/05 사용자 결정**) | B 업체마다 한 장 — 업체 고른 뒤 (선정 표시 · 시험하기 강조 · 뒤쪽 장 AI 표시 꼬리표) | `P02_clipboard-vertical.html` | [세로 클립보드](https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL) |
| `P02_clipboard-c_open.svg` | P02 업체 선정서 (세로 클립보드 초안, 11/05) | C 업체 띠를 위아래로 — 업체 고르기 전 | `P02_clipboard-vertical.html` | [세로 클립보드](https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL) |
| `P02_clipboard-d_open.svg` | P02 업체 선정서 (세로 클립보드 초안, 11/05) | D 클립보드 + 옆 판 — 업체 고르기 전 | `P02_clipboard-vertical.html` | [세로 클립보드](https://claude.ai/artifact/13CD9TD6zEpzoofGu2Z7wL) |

- "시험 중"은 시료를 올린 뒤 조종을 기다리는 첫 모습이다. "판정 뒤"는 제어반이 닫히고 도장이 찍힌 방이다 (합격·미달 판정 창 P03 은 펼침 창 쪽에 있다)
- R01 의 펼침 창(구매요청서·요청서 결과)은 첫 판이라 넣지 않았다 — 정본은 P01·P04
- 금액·점수·업체·기관 이름은 예시 값이다. T01 미달의 파괴 하중, T03 미달의 탄 시간처럼 시안이 열 때마다 새로 정하는 값은 다시 뽑으면 바뀐다

## 다시 뽑기

시안을 고치거나 다음 묶음 시안을 뽑을 때: `Prototypes/tools/svg-export/README.md`. 도구의 기본 크기가 960×540 이라 `& Prototypes/tools/svg-export/export.ps1` 그대로 뽑으면 된다. 다른 크기는 사용자가 따로 말할 때만 `-Scale` 로 준다.
