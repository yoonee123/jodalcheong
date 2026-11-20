# 통합 보고 — 내열실 가스와 엔딩 배경음

담당 개발 통합 · 2026-11-20

코드 [PR #233](https://github.com/yoonee123/jodalcheong/pull/233) · Windows 빌드 기준 `c0bb15b832b1ca7879ac80e4d7cba317088bbe58`

## Unity Play Mode

- 내열실 제어반은 점화 전 가스 10초를 표시했다. 점화 전 1초 동안 가스가 줄지 않았다. 점화 후 게임 시간 10.001초에 가스가 소진됐고 시도 1회를 소모했다. 다음 시도는 10초로 충전됐고, 해당 시도에서 5초 가열 합격 시점에 가스 4.95초가 남았다.
- 인사위원회의 72 BPM 미단조 곡은 대기·탑승·하강 동안 같은 소스에서 1.34초 → 6.10초 → 9.02초로 이어졌다. 각 구간에서 믹스 신호를 확인했다. 권고사직 26.67초와 직급 결과 16초의 반복 경계를 지켜봤다. 다섯 직급 모두 같은 120 BPM 사장조 곡을 재생했다.
- 두 화면에서 효과음 볼륨을 0으로 두고 배경음 볼륨을 0으로 낮췄을 때 믹스 신호가 0이었다. 배경음 볼륨을 복구하자 같은 곡의 신호가 돌아왔다. 각 엔딩에서 다시 하기를 누르자 타이틀 곡으로 복귀했다. Unity 콘솔 오류와 경고는 0건이었다.
- 로컬 근거는 `Game/Builds/captures/HeatEndingAudio/`의 `heat-verify.txt`, `audio-verify-active.txt`, `committee.wav`, `rank-ending.wav`에 있다. 오디오 검증은 게임 탭에 포커스를 맞춘 상태에서 구간별로 여러 프레임을 측정했다.

## Windows 실행 검증

- 최신 `main`의 추적 파일 336개를 별도 폴더에 복사하고 커밋에 포함된 빌드 설정을 적용했다. 원본 씬과 복사본의 해시가 일치했고 기존 Unity에는 저장 대기인 씬이 남아 있다. 작업 전후 로컬 설정 파일 세 개의 해시도 일치했다.
- Unity 6000.0.66f2의 기존 Windows 빌드 메서드로 x64 빌드가 58초에 성공했다. 로그에 Unity 패키지의 셰이더 경고와 보수적 래스터화 미지원 메시지가 있었다. 실행 검증 중 해당 메시지와 관련된 동작 문제는 관찰되지 않았다.
- 새 ZIP의 169개 항목에 실행 안내, `KimJodal.exe`, Unity 라이브러리와 게임 데이터가 포함됐다. 별도 위치에서 압축을 풀어 Windows 11 빌드 26200에서 타이틀 설정, 연수 건너뛰기, 1일차 팩스 수신·요청서 맡기, 압착실 업체 선정서, 일시정지 메뉴의 끝내기를 확인했다.
- `Player.log`에서 추출 경로, 합성 클립 59개 초기화, 입력 모듈 정상 종료를 확인했다. 실행 로그에 오류·예외·명시적 경고는 0건이었다. 내열실과 두 엔딩의 상세 검증은 위 Unity Play Mode 결과다.

## 제출 ZIP

- 파일 `C:/Unity/Workspace/jodalcheong/제출/AI게임_실행파일_검수왕 김조달_흑백수서.zip`
- 크기 39,047,820바이트(37.24 MiB). SHA-256 `C29098D514AD66297405A6CB2FEFC09035276232090CFDA33283F928E66A7658`. 실행 검증에 사용한 ZIP과 해시가 일치한다.
- 이전 제출본은 `Game/Builds/win/archive/c4c9488/`에 보관했다. 이전 검증 SHA-256 `138B69AFFB17392812A983B20407E6B7960FCF8586C7CD17C52A7B61DBF374F7`와 일치한다.
- 근거는 `Game/Builds/captures/HeatEndingAudio/`의 `windows-build.log`, `zip-verify.json`, `Player.log`, `release.json`에 있다.

## 문서 영향

- `Docs/Design/GameDesign.md`와 `Docs/Design/Screens.md`에 점화 후 가스 10초를 반영했다. Screens의 S05·S06에 각 전용곡과 타이틀 복귀를 적었다.
- `Docs/AI-Usage.md`에 8비트 엔딩곡 두 곡의 제작과 Unity 검증을 기록했다.
