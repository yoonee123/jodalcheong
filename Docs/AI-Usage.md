# 생성형 AI 사용 기록

담당: 둘 다

참가신청서의 "AI 활용 내용"·"사용 프로그램" 칸에 그대로 옮겨 쓴다. AI 로 무언가 만들 때마다 한 줄 추가한다. 공모 조건상 상업적 이용이 허용된 도구만 쓴다.

| 날짜 | 담당 | 도구 | 용도 | 결과물 위치 |
|---|---|---|---|---|
| 2026-10-23 | 개발 | Claude (Claude Code) | 조달청 업무계획 분석, 게임 콘셉트 기획, 저장소 구성 | `Docs/` |
| 2026-10-23 | 개발 | Claude (claude.ai 아티팩트) | 압축시험실 3D 시제품 (입찰 업체 선정 → 압축 시험 → 판정) | `Prototypes/press-test-lab.html` |
| 2026-10-24 | 개발 | Claude (Claude Code) | 시제품을 Unity 로 옮김: 게임 진행·업체 심사 규칙·임시 UI·시료 파쇄 스크립트, 씬·프리팹을 만드는 에디터 스크립트, 코드로 그린 임시 텍스처(안전선·콘크리트 점무늬·압력계 눈금·입자) | `Game/Assets/Scripts/`, `Game/Assets/Scenes/PressLab.unity`, `Game/Assets/Materials/PressLab/` |
| 2026-10-26 | 개발 | Claude (Claude Code) | 2D 도트 압축시험실 시제품: 코드로 그린 도트 직원·프레스·시료·파편, 3D 시제품과 같은 업체 심사·판정 흐름 | `Prototypes/press-test-lab-2d.html` |
| 2026-10-26 | 개발 | Claude (Claude Code) | Unity 2D 전환: 2D 시제품의 코드 도트(시험장·프레스·직원·시료·파편)와 압착 손맛 연출을 C# 으로 옮김, URP 2D 렌더러·Pixel Perfect Camera 설정과 씬을 만드는 에디터 스크립트, 각진 임시 UI | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scenes/PressLab.unity` |
| 2026-10-26 | 개발 | Claude (Claude Code) | 하루 루프 구현: 1~5일차 진행표·아침 브리핑·하루 정산·엔딩·인사위원회, 직급 임계값 재조정, 시험용 자동 플레이 스크립트 | `Game/Assets/Scripts/PressLab/Campaign.cs`, `PressLabGame.cs`, `Dev/AutoPilot.cs` |
| 2026-10-26 | 개발 | Claude (Claude Code) | 시험 고르기·하루 시험 횟수·시험 없이 승인·적격 업체 불량·다음 날 사고 소식(가상 기사 헤드라인 문구 포함) 구현 | `Game/Assets/Scripts/PressLab/` |
| 2026-10-26 | 개발 | Claude (Claude Code) | 하루 정산 화면, 상점(시험 횟수 +1·AI 분석기), 규칙으로 동작하는 AI 분석기(수상한 칸 표시) 구현 | `Game/Assets/Scripts/PressLab/` |
| 2026-10-28 | 개발 | Claude (Claude Code) | 화면 목록과 화면별 스토리(화면설계서 디스크립션) 정리 | `Docs/Design/Screens.md` |
| 2026-10-28 | 개발 | Claude (Claude Code) | 압착실 이동 시제품: Figma 화면을 옮긴 씬, A·D 이동과 [E] 표시 스크립트, 씬을 만드는 에디터 메뉴 | `Game/Assets/Scenes/LabRoomProto.unity`, `Game/Assets/Scripts/PressLab/Proto/`, `Game/Assets/Scripts/Editor/LabRoomProtoSceneBuilder.cs` |
| 2026-10-29 | 개발 | Claude (Claude Code) | 사무실·요청서 결과 HTML 시안 | `Prototypes/screens/R01_office.html` |
| 2026-10-29 | 개발 | Claude (Claude Code) | 압착실(R02) 걷는 방: 클릭 이동·상호작용 표시·직원 말풍선, 클립보드(P02)·압착 제어반(T01)·판정 카드 UI, 2D 시험실 도트 그림(프레스·직원)을 방에 놓는 코드, 문·클립보드 도트 그림, 씬을 만드는 에디터 메뉴, 화면 용어를 쉬운 말로 바꿈 | `Game/Assets/Scripts/PressLab/Room/`, `Game/Assets/Scripts/PressLab/View/`, `Game/Assets/Scripts/Editor/LabRoomProtoSceneBuilder.cs`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-10-29 | 개발 | Claude (Claude Code) | 하루 앞뒤 화면 HTML 시안 | `Prototypes/screens/S02-S06_day.html` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 사무실(R01) 걷는 방과 방 사이 이동: 시안 그림을 옮긴 사무실 도트 그림(팩스·책상·문·문패·빛남), 팩스 자동 이동, 구매요청서(P01)·판정(P03)·요청서 결과(P04) 창, 공통 화면 글자(일차·일시정지·안내 문구·말풍선·머리 위 도트 [E]), 그 자리에서 열기, 씬 메뉴 | `Game/Assets/Scripts/PressLab/Room/`, `Game/Assets/Scripts/PressLab/View/Office2D.cs`, `Game/Assets/Scripts/Editor/LabRoomProtoSceneBuilder.cs`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 낙하실·내열실 HTML 시안 | `Prototypes/screens/R03-R04_labs.html` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 하루 흐름과 하루 앞뒤 화면(아침 브리핑·하루 정산·상점·인사위원회·엔딩): 시안 그림을 옮긴 도트 그림(방 배경·직원 두 자세·장비 아이콘 넷), A4 세로 상자 화면과 넘겨 읽기, 아침 일보·유의사항 문구, 클립보드 AI 분석기, 걷는 방 자동 플레이 | `Game/Assets/Scripts/PressLab/Room/`, `Game/Assets/Scripts/PressLab/View/Day2D.cs`, `Game/Assets/Scripts/PressLab/Campaign.cs`, `Game/Assets/Scripts/PressLab/ProcurementRules.cs`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 펼침 창 넷 HTML 시안 | `Prototypes/screens/P01-P04_popups.html` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 압착 펌프 연타 HTML 시안 | `Prototypes/screens/T01_press_pump.html` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 펼침 창 넷을 문서 상자로(구매요청서·업체 선정서 표·판정서·요청서 결과), 제목 글꼴 자리, 판정 이유 문장, 팩스 직접 받기·빛남 빼기, 하루 정산 아침 사고 줄, 승진 알림, 인사위원회 걸어 나가기(도트 걷기 두 박자) | `Game/Assets/Scripts/PressLab/Room/`, `Game/Assets/Scripts/PressLab/View/`, `Game/Assets/Scripts/PressLab/UI/UiKit.cs`, `Game/Assets/Scripts/PressLab/ProcurementRules.cs`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 시안 글자 역할 정리와 겹쳐 보기 도구 | `Prototypes/tools/ui-compare/` |
| 2026-10-30 | 개발 | Claude (Claude Code) | UI 글자 역할 표 코드 | `Game/Assets/Scripts/PressLab/UI/UiKit.cs` |
| 2026-10-30 | 개발 | Claude (Claude Code) | 화면 시안 Figma 용 SVG 뽑기 | `Prototypes/screens/svg/` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 타이틀·일시정지·0일차 연수 HTML 시안과 SVG | `Prototypes/screens/S01-P05-D0_title-tutorial.html` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 시험 손맛 셋: 압착 밸브 핸들 규칙·낙하(당기기·팔 떨림·넘김 금)·내열(구역 따라가기) 시험 코드, 시안 그리기 함수를 옮긴 낙하실·내열실 도트 그림(시험대·덮개 천·안전모·방화복·토치·불꽃, 시안에 없는 낙하실 감개·줄 손잡이), 제어반 셋, 업체 선정서 시험하기 버튼, 안전모·방화복 요청서 문구, 세 시험 자동 플레이 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 타이틀(S01)·일시정지(P05, 멈춤 포함)·0일차 품질검사 연수: 대화창·입력 표시·가리킴 표시·건너뛰기, 대사 흐름과 막기, 나르미 코드 도트, 연수 요청서 값, 자동 플레이 (가)·(나) | `Game/Assets/Scripts/PressLab/` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 제출용 Windows exe 빌드 메뉴(방 구조 씬 하나 · ZIP · 실행 안내문) | `Game/Assets/Scripts/Editor/WindowsBuild.cs` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 구매요청서 고르기 HTML 시안과 SVG | `Prototypes/screens/P01_request-pick.html` |
| 2026-11-03 | 개발 | Claude (Claude Code) | 다듬기 묶음: 왼쪽 위 안내 문구 빼기, 1일차 아침 일보(급한 요청 기사), Esc 일시정지, 업체명 "(가상)" 빼기와 가상 지역명, 타이틀·일시정지 끝내기 버튼, 실행 안내문 끄기 줄 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scripts/Editor/WindowsBuild.cs` |
| 2026-11-04 | 개발 | Claude (Claude Code) | 구매요청서 고르기: 3장 묶음 구성 · 잠긴 장 · 실험실별 수수료 요율(4일차부터 같게) · 예상 수수료 · 색인 탭 화면과 튕기기 · 문 잠금 표시 없앰 · 자동 플레이 고르기, 밸런스 시뮬레이션 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scenes/LabRoomProto.unity` |
| 2026-11-05 | 개발 | Claude (Claude Code) | 고르는 고민: 요청서 위험(함정 · 불량 확률 · 수수료)과 서류 단서 "입찰 현황", 긴급 요청서(납기 지연 · 사고 두 배), 유의사항 굵게, 0일차 3장 묶음과 고르기 · 긴급 대사, 가리킴 스포트라이트 덮개, 자동 플레이 세 방식과 밸런스 시뮬레이션, 가리킴 초안 그림 다섯(저장소 밖) | `Game/Assets/Scripts/PressLab/`, `Docs/Reviews/2026-11-05_Integration_RequestRisk.md` |
| 2026-11-05 | 개발 | Claude (Claude Code) | 작은 고침: 0일차 결과 줄 입력 표시, 장비 덮개 걷기(길 확인 포함), 국장 140, 직급 분포 밸런스 셈 메뉴(400판) | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scripts/Editor/BalanceSim.cs`, `Docs/Reviews/2026-11-05_Integration_SmallFixes.md` |
| 2026-11-05 | 디자인 | Claude (Claude Code) | 도트 그림: 압착실 · 사무실 배경, 프레스 · 램 · 밸브 · 문 · 문패 · 팩스 · 책상 · 벽 클립보드, 직원(실험실 · 사무실 복장), 클립보드 UI. 디자이너가 레퍼런스 · 방향 · 수정을 정하고 Claude 가 도트를 찍음(11/03~11/05) | `Game/Assets/Art/`, `Art/Source/`, `Docs/Art/Handoff_2026-11-05.md` |
| 2026-11-05 | 개발 | Claude (Claude Code) | 아트 적용 1차: 디자이너 도트 그림(사무실 · 압착실 · 직원)을 게임에 넣는 코드(그림 픽셀을 도트 층에 찍기 · 임포트 설정), 물건 · 서는 자리 옮기기, 대기 그림에서 코드로 만든 걷기 · 효과 · 장비를 잡는 팔, 기준 그림과 겹쳐 보기 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scripts/Editor/`, `Game/Assets/Scenes/LabRoomProto.unity`, `Docs/Reviews/2026-11-05_Integration_ArtApply1.md` |
| 2026-11-05 | 개발 | Claude (Claude Code) | 세로 클립보드 배치 초안 HTML 시안과 SVG — 업체 선정서(P02)를 디자이너의 세로 클립보드에 넣는 네 안(표를 좁게 · 업체마다 한 장 · 업체 띠 · 클립보드 + 옆 판), 상태 둘, Figma 용 960×540 SVG 넷 | `Prototypes/screens/P02_clipboard-vertical.html` |
| 2026-11-06 | 개발 | Claude (Claude Code) | 직원 걷기 초안 HTML 시안 — 디자이너 대기 그림(48×48)에서 코드로 만든 걷기 안. 1차 다섯(지금 · 통통 · 팔 흔들기 · 기울기 · 옆모습), 사용자 피드백 뒤 2차(고개 돌려 · 반쯤 돌아 · 반쯤 돌아 종종걸음 · 뒤뚱) | `Prototypes/screens/worker-walk.html` |
| 2026-11-06 | 개발 | Claude (Claude Code) | 업체 선정서를 디자이너 세로 클립보드에(업체마다 종이 한 장 · 색인 탭 · 집게 양옆 칩 · 함정 체크리스트 상자 · 0일차 버튼 자리), 업체 장 넘김 효과 초안 페이지(게임들의 서류 · 장 넘김 방식 조사, 여러 판)와 고른 "집게째 위로" 갈아 끼우기, 겹쳐 보기 | `Game/Assets/Scripts/PressLab/Room/`, `Game/Assets/Scenes/LabRoomProto.unity`, `Docs/Reviews/2026-11-06_Integration_ClipboardB.md` |
| 2026-11-06 | 개발 | Claude (Claude Code) | 직원 걷기 G "반쯤 돌아 걷기"를 게임에: 디자이너 대기 그림의 픽셀을 옮겨 가는 쪽으로 반쯤 돌리는 코드, 걷기 · 시작 · 멈춤 칸과 발먼지, 시안 칸과 픽셀 맞대기 · 겹쳐 보기 | `Game/Assets/Scripts/PressLab/View/`, `Docs/Reviews/2026-11-06_Integration_WorkerWalkG.md` |
| 2026-11-06 | 개발 | Claude (Claude Code) | 한 번 시험을 어렵게(낙하 띠 밖 시도 · 압착 벗어남 실패와 막대 · 내열 값 · 가스가 떨어질 때 효과 · 흰 구역에 맞추면 불이 붙는 점화)와 묶음 수수료 순서 = 위험 순서(장의 예정가격 순서로 위험 매기기 · 긴급 장 고르기), 묶음 3만 개 규칙 검사 메뉴, 사람 손을 흉내 낸 시험 벤치(반응 지연 · 흔들림 모델)로 성공 비율 견주기, 밸런스 셈 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scripts/Editor/BundleCheck.cs`, `Docs/Reviews/2026-11-06_Integration_TestDifficulty.md` |
| 2026-11-11 | 디자인 | Claude (Claude Code) | 도트 그림: 압착실 시료(콘크리트 공시체 · 보도블록 여섯 색 · 나무 상자 · 목재 시편), 내열실 가스 긴급 차단함, 0일차 안내 캐릭터 나르미 · 달이 보통 모습(조달청 마스코트를 보고 다시 그림). 디자이너가 레퍼런스 · 방향 · 수정을 정하고 Claude 가 도트를 찍음(11/06~11/10) | `Game/Assets/Art/Sprites/`, `Art/Source/Sprites/`, `Docs/Art/Handoff_2026-11-11.md` |
| 2026-11-12 | 개발 | Claude (Claude Code) | 아트 적용 2차: 디자이너 아티팩트 그림에서 게임용 도트 PNG 여섯 장 만들기(두 상태 그림의 차이로 추 · 안전모 · 방화복 떼어 내기, 뗀 자리를 둘레 색으로 메우기 — 머리 모형 윗부분은 아랫부분 윤곽을 뒤집어), 낙하실 · 내열실 · 압착 시료 · 나르미 · 달이 그림을 게임에 넣는 코드, 디자이너가 그리지 않은 내열실 분사구(토치)를 디자이너 팔레트로 코드 도트로 다시 그림, 열화상 칸 · 낮게 떼도 금 연출, 기준 그림과 겹쳐 보기 | `Game/Assets/Art/Sprites/`(새 PNG 6 — 넣은 것은 사용자), `Game/Assets/Scripts/PressLab/`, `Game/Assets/Scripts/Editor/`, `Docs/Reviews/2026-11-12_Integration_ArtApply2.md` |
| 2026-11-12 | 개발 | Claude (Claude Code) | 코드로 합성한 효과음 35개 · 배경음 세 곡(타이틀 · 연수 · 업무, 8비트 루프): 시제품의 Web Audio 합성을 옮긴 합성기 · 소리 표 · 재생 코드, 시험 · 화면 순간마다 소리 걸기, 소리 들어 보기 메뉴, 사용자가 고를 소리 후보 미리 듣기 페이지(불 · 문 · 팩스 초안). 11/10~11/12 (AI 생성 도구 · 외부 음원 · 소리 파일 없음 — 소리는 게임이 시작할 때 코드가 만든다) | `Game/Assets/Scripts/PressLab/Audio/`, `Docs/Reviews/2026-11-12_Integration_Sound.md` |
| 2026-11-13 | 개발 | Claude (Claude Code) | 웹 빌드: itch.io 에 올릴 웹 빌드 메뉴(웹 설정 · 창을 꽉 채우는 페이지 · ZIP 묶기 · 빌드 대상 되돌리기), 모바일 웹 진동(램 접촉 · 파괴 · 내려찍기 · 도장), 로컬 서버 브라우저에서 0일차~1일차 정산까지 손 확인(마우스 · 터치 흉내) | `Game/Assets/Scripts/Editor/WebBuild.cs`, `Game/Assets/Scripts/PressLab/Haptics.cs`, `Game/Assets/Plugins/WebGL/`, `Docs/Reviews/2026-11-13_Integration_WebBuild.md` |
| 2026-11-17 | 개발 | Claude (Claude Code) | 디자이너 11/14 확정 UI 반영: 디자이너 아티팩트 그림 꺼내기(파이썬 PNG 풀기) · 조달청 로고 잘라 내기, 타이틀 · 업체 선정서(B 색 인덱스 도트 탭) · 일시정지 · 시험 창 · 하루 화면 다섯을 코드 UI 로, 그림과 게임 캡처를 나란히 · 겹침 · 차이로 견주고 서브에이전트 "다른 눈"으로 차이 목록, 3층 요청 반영(낙하 충돌 · 금 · 사고 경보 · 실험실 효과음 합성 다듬기, 업체 고르면 바로 시료, 배경음 · 효과음 막대 · 타이틀 설정 창, 시험 그만두기 이어서), 자동 플레이로 엔딩까지 확인 | `Game/Assets/Scripts/PressLab/`, `Game/Assets/Art/UI/ui_logo_pps.png`(넣은 것은 사용자), `Docs/Reviews/2026-11-17_Integration_DesignUI.md` |
