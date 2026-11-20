# 통합 지시 — 노란 장부 파일 속지 연한 아이보리

- 작성 2026-11-20 · 개발 브레인
- 작업 보드 T-076
- 대상 브랜치: feat/T-076-ledger-paper-tone
- 사용자 확정은 비교 시안 가운데의 연한 아이보리 `#F6F1E5`다. 노란 장부 파일 안쪽의 종이 바탕을 기존 `#F7F6F1`에서 이 값으로 바꾼다.
- 명세 없는 색 변경으로 바인딩 H6에 따라 S3 없이 통합 검증을 한다. 착수 전 메인 트리를 쓰는 다른 통합의 상태를 확인한다.

## 1. 기준과 합격 조건

- 기준 HTML은 `C:/Users/User/.codex/visualizations/2026/11/20/01a1f682-ba7a-7212-9715-ab8e1ffedb3c/ledger-light-ivory-preview.html`이다. 가운데 색을 쓴다. 비교 캡처는 같은 폴더의 `ledger_s05_light_ivory_compare.png`와 `ledger_s06_light_ivory_compare.png`다.
- `RoomUI.Day.cs`의 `LedgerFrame`에서 안쪽 종이판 `Paper`에만 새 색값을 준다. P03·P04·P05·S02~S06을 기준 시안으로 확인한다. 같은 노란 파일을 쓰는 타이틀 설정도 그 프레임의 속지를 확인한다.
- `UiKit.Ledger.Paper`는 문서 내부 칸, 도장 배경, 직급 표시, 장비 상태색의 혼합에도 쓰인다. 그 공유 색과 `DocFill`, 별도 재질 P01·P02는 기존 값을 사용한다. 바뀌는 픽셀은 속지 바탕과 그 위에 반투명하게 합성되는 영역으로 한정한다. 파일 표지·탭, 테두리, 그림자, 도장, 칸 바탕, 문구·글꼴·레이아웃은 승인 시안과 같다.

## 2. 편집 허용

- `Game/Assets/Scripts/PressLab/Room/RoomUI.Day.cs`의 노란 장부 파일 속지 색.
- 통합 보고 `Docs/Reviews/2026-11-20_Integration_LedgerPaperTone.md`. 보고서 PR에서 `Docs/Design/Screens.md`의 공통 문서 재질과 `Docs/AI-Usage.md`의 작업 기록 한 줄을 갱신한다.

## 3. 확인

1. Unity 컴파일·Play Mode·콘솔을 확인한다. 여덟 표본과 타이틀 설정에서 속지 색을 확인하고, P01·P02와 기존 문서 도장·직급 표시에서 대표 대조를 한다.
2. 사용자에게 보여주기 전에 1920×1080 S05·S06을 승인 캡처의 가운데 안과 비교한다. H7에 따라 속지와 주변 요소의 차이, 캡처 경로, 남은 편차를 통합 보고서에 적는다.
3. 코드 PR을 열고 통합 채팅의 사용자 직접 승인 후 머지한다.
