# 통합 보고: 직원 걷기 G "반쯤 돌아 걷기" + 발먼지 (T-052)

담당: 개발 (통합) · 2026-11-06

- 세션: `[통합] 직원 걷기 G 반쯤 돌아 걷기 (T-052)` — 메인 작업 트리 `C:/Unity/Workspace/jodalcheong`, Unity 에디터 `Game@d6034536075d6fc1`
- 입력: `Docs/Integration/Integration_2026-11-06_WorkerWalkG.md`. 기준 그림 · 동작 시안 `Prototypes/screens/worker-walk.html` 의 G, 정본 보고 `Docs/Reviews/2026-11-06_S2_Design_WorkerWalk.md` 9.1 · 9.2 · 9.6
- 코드 PR: [yoonee123/jodalcheong#143](https://github.com/yoonee123/jodalcheong/pull/143) `feat/T-052-worker-walk-g` → `main` — 이 세션 채팅에서 사용자가 "좋아요, 머지"라고 승인한 뒤 `gh pr merge 143 --merge --delete-branch`(`--admin` 없음). 머지 커밋 `4070f51`, 둘째 부모 = PR head `ded5c70`
- 명세 없는 작업(하네스 바인딩 H6) — S3 없음, `task_guard.py` 상태 전이 없음. Jira 해당 없음
- **잠정 결정**: 11/06 사용자 "일단은 G안 + 발먼지로 가자" — 디자이너 피드백이 오면 확정한다. 바뀌면 `WorkerSprite.cs` 의 "걷기 G" 한곳(칸 표 · 박자 · 발먼지 값)만 고친다(5장)

## 1. 만든 것

범위: `git diff --stat origin/main...feat/T-052-worker-walk-g` — 4 files, +395 −51. `Game/Assets/Scripts/PressLab/View/` 의 `WorkerSprite.cs` · `Worker2D.cs` · `Day2D.cs` · `DotSheet.cs`. 새 파일 · 씬 · 프리팹 · 그림(`Game/Assets/Art/`) · `ProjectSettings` · `Packages` 는 바뀌지 않았다 — `merge_deny` 아님. 시작 전부터 있던 커밋 안 된 `Game/ProjectSettings/*.asset` 둘 · `Prototypes/storyboards/` 는 넣지 않았다. 커밋은 `ded5c70` 하나다(즉석 조정 없음).

| 지시서 1-2 | 파일 | 한 일 |
|---|---|---|
| 1 반쯤 돌기 바탕 | `View/WorkerSprite.cs` · `View/DotSheet.cs` | `TurnBase(대기 그림, Half · Head · Full)` — 시안 `turnBase` 그대로(얼굴 표정 · 먼 귀 · 모자 줄/머리 윤기 · 앞머리, Full 은 깃 · 어깨 · 몸통 무늬). 대기 그림 · 바탕마다 처음 한 번 만들어 둔다(`DotSheet.FromPixels`). 복장은 그림 이름에 `office` 가 들었는지로 가른다 — 모자 줄(실험실) · 머리 윤기(사무실) 자리가 달라서다. 디자이너 PNG 는 그대로 |
| 2 걷기 칸 | `View/WorkerSprite.cs` | 9.2 G 표 4칸(8칸/초) 그대로. `Paint` 를 시안 `paintFront` 순서(다리 화면 오른쪽 → 왼쪽 · 늘어진 팔(몸 뒤) · 몸 · 머리)로 바꾸고 `StepL/R`(다리 아래 y 44~47) · `ArmL/R {Dx, Dy, From}` 를 더했다. 옛 걷기(`Step`)는 걷었다 |
| 3 시작 · 멈춤 칸 | `View/WorkerSprite.cs`(`WorkerWalk`, 같은 파일의 새 클래스) | 시작 = 돌아보기(Half) 60ms, 멈춤 = 돌아서 섬(Full) 70ms → 돌아오기(Half) 70ms → 앞모습. 시안 `step` · `curFrame` 그대로 — 이동은 늦추지 않고(발은 바로 움직임) 칸만 시작 칸부터. 멈춤 칸 중에 다시 걸으면 시작 칸부터, 걷다 방향을 바꾸면 칸은 이어지고 그 프레임에 뒤집힌다 |
| 4 왼쪽 | `View/WorkerSprite.cs` · `View/Worker2D.cs` | 다 그린 칸을 `x' = 47 − x` 로 뒤집는다(찍는 자리에서 바꿔 찍는다 — 시안의 "그린 뒤 뒤집기"와 같은 결과). **걸을 때만 반쯤 돈다** — 장비를 잡거나 힘줄 때(시험 중)는 그 프레임에 바로 앞모습(멈춤 칸도 건너뜀). 기울기는 걷는 칸에도 넘기지만 걸을 때는 0 으로 돌아가 있다. 땀 · 머리 위 "!" · 음표는 칸 뒤에 뒤집지 않고 그린다(걷는 동안 나올 수 있는 것은 우울 땀뿐) |
| 5 발먼지 | `View/WorkerSprite.cs`(`WorkerWalk`) · `View/Worker2D.cs` · `View/Day2D.cs` | 9.6 그대로 — 내딛는 칸(1 · 3)에 들어설 때 가는 쪽 뒤 6도트(둘째 점은 8), 직원 마지막 줄(바닥 y − 1)에서 `#cfd1cf` · `#e6e4dc` 점 둘이 뒤로 14 · 22, 위로 10 · 4 도트/초, 0.2 · 0.16초, 남은 0.12초부터 흐려진다. 직원 층에 코드로 그리고 부모 좌표에 남는다(직원이 지나가도 그 자리). 색은 바꾸지 않았다 — 6장 |
| 6 속도 · 박자 | — | 걷는 속도 72 도트/초 · 범위 · 서는 자리 그대로, 박자 8칸/초(시안 값) — 기록에서 칸마다 약 0.125초 · 발 9도트 |
| 7 두 복장 · 모든 방 | `View/Worker2D.cs` · `View/Day2D.cs` | 사무실(사무실 복장) · 압착실 · 낙하실 · 내열실(실험실 복장)은 `Worker2D` 하나라 모두 G. 0일차도 같은 방이다. **S05 인사위원회 걸어 나가기도 G** — 왼쪽으로 반쯤 돈 칸 + 발먼지(바닥 줄 띠 층 하나 더). 짐 상자 · 손 · 땀은 뒤집지 않는다. 팔은 상자에 가려 흔들림이 보이지 않고 손은 상자 옆 그대로라 어색하지 않아 지금 걷기로 되돌리지 않았다(`run2/box_*.png`) |
| 8 그대로 | — | 대기 그림 · 시험 중 효과 · 장비를 잡는 팔(앞모습), 걷는 범위 · 서는 자리, 디자이너 PNG. 앞모습 `Paint` 는 옛 코드와 96가지 조합(두 복장 × 기울기 −3~4 × 팔 지우기 × 다리 들기)에서 픽셀이 같다 |
| 9 자동 플레이 | — | 자동 플레이는 걷지 않고 물건 앞으로 옮겨 쓰므로(`UseNow`) 고칠 것이 없었다. 4장 |

## 2. 칸이 시안과 같은가 (픽셀 · 겹쳐 보기)

- **픽셀 해시**: 에디터에서 게임 코드(`WorkerSprite.Paint` + `TurnBase` + 뒤집기)가 그린 칸과, 시안 파일 안의 그리기 함수(`paintFront` · `turnBase` · `flipX` 와 디자이너 그림 data URI 를 그대로 꺼내 내장 브라우저에서 돌림)가 그린 칸을 투명 칸을 맞춘 RGBA 해시로 맞댔다 — **두 복장 × 좌우 × 7칸(시작 · 걷기 4 · 멈춤 2) 28칸과 대기 2장 모두 같다**. 시안 화면의 칸 시트(실험실 · 오른쪽) 해시도 같은 값이었다. 내장 브라우저는 `?shot=` 주소 값을 넘기지 못해(로컬 파일을 스냅숏으로 연다) 함수를 꺼내 돌렸다
- **겹쳐 보기(바인딩 H7 — 가볍게)**: 게임이 사무실에서 실제로 그린 층(`Game/Builds/captures/walkg/office_*.png`)을 1배로 읽어 시안 칸 시트(`shot_g_outfit_office_1920x1080.png`, 세션 공유 노트 `worker-walk-2/`)와 위아래로 놓은 그림을 서브에이전트에게 주고 "칸 그림 둘이 같은가"만 물었다 — **8칸 모두 같다**. 다른 것은 게임 칸 발 밑의 발먼지 점(의도) · 그림을 붙인 경계선뿐. 고친 회차 0

## 3. 2층 확인 (통합 혼자)

에디터 Play Mode, Game 창 1920×1080(끝나고 1280×720 으로 되돌림), 시험 중에만 `Application.runInBackground`(PlayerSettings 값 `false` 확인). 그림 · 기록은 `Game/Builds/captures/walkg/`(git 무시) — 칸 기록은 매 프레임 `WorkerWalk.Index` · 가는 쪽 · 발 x · 발먼지 수를 적었다(`office_log.txt` · `run1/log.txt` · `run2/log.txt`).

| 확인 | 결과 |
|---|---|
| 칸 순서 · 길이 | 서 있음 → 시작 칸 → (약 60ms 뒤) 걷기 1 → 2 → 3 → 4 → 1 … (칸마다 약 0.125초 · 발 9도트) → 멈추면 돌아서 섬 → 돌아오기 → 앞모습. 사무실 · 압착 · 낙하 · 내열 모두 같다 |
| 좌우 · 두 복장 | 사무실(사무실 복장) · 실험실 셋(실험실 복장) 오른쪽 · 왼쪽 — 왼쪽은 뒤집혀 얼굴 · 몸이 왼쪽을 보고 몸이 제자리(`office_screen_walkR/L.png`, `run1/lab*_walkL/R.png`) |
| 걷다 멈춤 · 멈췄다 바로 걷기 | 사무실에서 멈춤 칸(돌아서 섬)이 뜬 그 프레임에 다시 걸림 → 시작 칸부터, 이동은 그 프레임부터(`office_log.txt` "stop then walk again at once") |
| 방향 바꾸기 | 세 실험실에서 왼쪽으로 걷다 오른쪽으로 — 걷기 칸이 이어지며 그 프레임에 뒤집힘(시작 · 멈춤 칸 없음, 시안과 같다) |
| 시험 시작 직전 | 장비까지 걸어가 서면 그 프레임에 시험이 시작되어 장비를 잡는 손 + 앞모습(멈춤 칸 건너뜀). 압착(밸브 핸들) · 낙하(감개 줄) · 내열(토치) — `run1/lab*_arrive*.png` · `lab*_test.png`. 내열실은 발이 이미 장비 범위 안이라 걷지 않고 그 자리에서 시작했다(서는 자리로 옮기는 지금 동작 그대로) |
| 걷는 범위 끝 · 장비 앞 끝 | 끝에 닿으면 멈춤 칸 → 앞모습(`run1/lab*_stand.png`) |
| 발먼지 | 내딛는 칸마다 점 둘(기록 dust 2), 멈추면 0.2초 안에 사라진다. 바닥별로 6장 |
| S05 걸어 나가기 | 0.6초 선 뒤 시작 칸 → 걷기 4칸 되풀이, 48도트/초로 x −70 까지 약 2.6초 뒤 다 나감 → 다시 하기 버튼 강조(`run2/committee_*.png`) |
| 콘솔 | 두 판 내내 · 머지 뒤 오류 0 · 경고 0 (빌드 때의 URP `Light2D` 셰이더 경고 둘은 원래 있던 것) |

## 4. 자동 플레이 두 판

| 판 | 설정 | 결과 |
|---|---|---|
| 1 | 0일차부터 · Best · 상점 | 0일차 연수 끝까지 → 1~5일차 엔딩(국장, 점수 210, 처리 15 · 계약 14 · 적발 1). 1 · 2 · 3일차에 압착 · 낙하 · 내열 방에 처음 들어갈 때 자동 플레이를 떼고 손으로 걸려 본 뒤(3장) 다시 붙였다. 콘솔 오류 · 경고 0 |
| 2 | 연수 건너뛰기 · Trap | 1일차 2건 합격 → 2일차 함정 업체 3건(감사 지적) → 경고 3 · 인사위원회 → 짐 상자 직원 걸어 나가기 끝까지. 콘솔 오류 · 경고 0 |

exe: `Game/Builds/win/JodalGeomsu_Windows.zip`(15:16, 37.2 MB, 빌드 24초) — PR 브랜치 코드(= 머지된 코드)로 다시 뽑았다. 띄운 exe 없음.

## 5. 디자이너 피드백이 오면 바꿀 곳

`Game/Assets/Scripts/PressLab/View/WorkerSprite.cs` 의 "걷기 G" 한곳:

- `WalkFps`(박자) · `WalkStart` · `WalkLoop` · `WalkStop`(칸 표 — 바탕 `Turn`, 다리 `LiftL/R` · `StepL/R`, 허리 `Bob`, 팔 `ArmL/R`, 발먼지 칸 `Land`, 길이 `Sec`)
- `DustBack` · `DustFade` · `DustPuffs`(발먼지 자리 · 속도 · 길이 · 색)
- F(고개만 돌림) · H(종종걸음)는 같은 바탕이라 칸 표만 바꾸면 된다(보고 9.2). 반쯤 돈 바탕 자체가 바뀌면 `TurnBase`
- 디자이너가 걷기 동작 그림(T-036)을 주면 `TurnBase` · 칸 표 대신 그 칸을 찍는다 — `Worker2D.DrawSprite` 의 걷기 칸 분기 한 곳과 `Day2D.PaintWorkerBoxSprite`

## 6. 발먼지가 바닥에서 보이는가

색은 바꾸지 않았다(지시서 1-2 의 5). 점은 직원 마지막 줄(바닥 선 바로 위)에서 난다.

| 바닥 | 보이는가 |
|---|---|
| 사무실 | 직원 마지막 줄이 벽 아랫단(밝은 회색) 위라 **옅지만 보인다**(`office_screen_walkR.png`) |
| 압착실 | 노란 안전선 위에서 옅게 보인다(`run1/lab0_arrive.png`) |
| 낙하실 · 내열실 · S05 인사위원회 | 어두운 벽 · 바닥이라 잘 보인다(`run1/lab1_walkL.png` · `lab2_walkR.png`, `run2/committee_2walk.png`) |

사용자 3층에서 발먼지에 따로 말이 없었다.

## 7. 사용자 확인 (3층)

부탁한 것: ① 걷기가 시안 G 처럼 느껴지는지(좌우 · 두 복장) ② 걷다 서기 · 서 있다 걷기 ③ 발먼지. 사용자 답 "좋아요, 머지" — **고친 값 없음, 사용자 확정값 없음**, 통합 중 요청 없음.

## 8. 정리

- 기능 브랜치 `feat/T-052-worker-walk-g` 는 머지 때 로컬 · 원격 모두 지워졌다(`--delete-branch`). `git branch --no-merged origin/main` 비어 있음. 이 통합이 만든 다른 로컬 브랜치 없음
- 지우지 않음: 메인 트리, 브레인 워크트리 `.claude/worktrees/brain-1030`, 칩 워크트리 폴더(앱 몫), `Game/Builds/`, 원격 `feat/T-004-builds` · `docs/harness-binding` · `feat/T-030-art-apply-1`(사용자 몫), 로컬 `claude/elated-hellman-f847c0` · `claude/jolly-heyrovsky-dbcfe9`(이 통합이 만든 것이 아님)
- 칩 보관: 이번 라운드에 코드 S2 가 없어(명세 없는 작업) 머지 전 보관 요청은 하지 않았다. 디자인 시안 S2 의 정리는 브레인 몫
- 띄운 exe 없음. `runInBackground` 는 PlayerSettings `false` 그대로, Game 창 1280×720 으로 되돌림. 머지 뒤 `git pull --ff-only` → 에디터에서 씬을 다시 열고 컴파일 · 콘솔 오류 0 확인

## 문서 영향

이 보고서 PR 에서 고쳤다:

- `Docs/Design/Screens.md` R02~R04 "직원 (11/05, T-030 …)" 줄 — 옛 걷기(다리 줄 1도트 들기, 뒤집지 않음)를 지우고 G "반쯤 돌아 걷기" + 발먼지(11/06 잠정 결정, 칸 · 박자 · 시작 · 멈춤 · 뒤집기 · 앞모습 조건 · 값을 두는 곳)
- `Docs/Design/Screens.md` S05 직원 줄 · 구현 줄 — 걸어 나가기도 G + 발먼지, `Day2D.cs` 의 칸 구성
- `Docs/AI-Usage.md` — 개발 쪽 한 줄(직원 걷기 G 를 게임에)

적기만 한 것 (브레인 몫 — 진행 상태 문서):

- `Docs/Tasks.md` T-052 줄 — "진행" → 게임에 넣음(PR #143 머지, 잠정 G + 발먼지 — 디자이너 피드백 뒤 확정). 디자이너 피드백을 기다리는 동안 상태를 어떻게 둘지는 브레인이 정한다

## 넘길 것

1. **디자이너 피드백** — G + 발먼지는 잠정이다. 피드백이 오면 5장의 한곳을 고치는 작은 작업으로 간다
2. 디자이너 동작 시트(T-036)에 "반쯤 돈 대기 · 걷기"를 요청할지(보고 9.5 의 2) — 지금은 코드로 픽셀을 옮긴 임시 칸이다
3. 사무실 · 압착실에서 발먼지가 옅다(6장) — 디자이너가 먼지 색이나 바닥을 정할 때 함께 볼 일. 지금은 색을 바꾸지 않았다
4. 메인 트리의 커밋 안 된 `Game/ProjectSettings/ProjectSettings.asset` · `TimeManager.asset`(Unity 가 다시 쓴 것) · `Prototypes/storyboards/`(사용자 파일)는 그대로 두었다
