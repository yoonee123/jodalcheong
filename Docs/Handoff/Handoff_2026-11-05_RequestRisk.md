# 브레인 인계 — 2026-11-05 고르는 고민(T-048·T-049) 머지 뒤

- 작성: `[브레인] 조달청 진행 관리 (11-03 인계)` (`local_381d25ea-41a8-45e3-9d9f-9998f20b5ab9`), 2026-11-05
- 앞 인계서: `Docs/Handoff/Handoff_2026-11-03_LabsTutorial.md`
- 교체 이유: 사용자 지시(`/brain-rotation`), 대화가 길어짐. 라운드 경계다 — 열린 통합(T-048·T-049)은 머지·보고서까지 끝났고, 남은 것은 에디터 확인과 보관뿐이다
- 무엇이 끝났고 남았는지: 진행 상태 문서 `Docs/Tasks.md`·`Docs/Schedule.md` (CLAUDE.md 하네스 바인딩 H5)
- 브레인 상세 메모(저장소 밖): `C:\Users\User\AppData\Local\Claude-Data\claude_pzs8sxrjxfjjc\side-session-notes\local_637f7291-367b-4d2c-a716-8a9b77a23cbe\2026-11-03_brain-1103-pending.md`

## 세션 표

| 세션 | id | 상태 | 새 브레인이 할 일 |
|---|---|---|---|
| 이 브레인 | `local_381d25ea-41a8-45e3-9d9f-9998f20b5ab9` | 워크트리 `.claude/worktrees/brain-1030`(`EnterWorktree`, detached — 브랜치 없음), 이 인계서 브랜치 `docs/handoff-2026-11-05` | 보관(확인 셋). 보관한 뒤 `brain-1030` 을 `EnterWorktree path` 로 이어 써도 된다(앞 브레인이 보관되기 전에는 들어가지 않는다) |
| `[통합] 고르는 고민·유의사항 굵게 (T-048·T-049)` | `local_0e2c9f1b-03a5-4b96-a337-94bd0b009b80` | 끝 — PR #113 머지(`18dd134`), 보고서 PR #114 머지. **에디터 확인 남음**: 머지 뒤 Unity 에디터가 응답하지 않음(씬 다시 읽기 확인 창으로 보임) — 사용자에게 닫아 달라고 했다. 메인 트리 `main`. 최상위 | 새 브레인 주소를 한 줄로 알리고, 에디터 확인 보고를 받은 뒤 보관(사용자 승인) |

## 다음 할 일

0. **새 브레인 첫 일**: 앞 브레인 보관(확인 셋), `EnterWorktree`(메인 트리는 통합 세션과 에디터의 것)
1. **T-048 통합 마무리**: 위 표
2. **사용자와 정할 것**(작은 것): 0일차 결과 줄의 입력 표시 "확인" → 버튼 글자 "하루 정산으로"와 맞출지(통합이 물었고 답 없음) · 장비 없는 실험실의 덮개 화면을 살릴지(T-047 뒤로 장비 없이 실험실에 들어갈 길이 없어 볼 수 없다 — 코드 `LabRoom.Covered` 는 남음) · 4일차 담합 때문에 보통·높음 장 업체 구성이 같은 것
3. **직급 임계값(T-018)**: T-047·T-048 밸런스 표(보고 `Docs/Reviews/2026-11-04_Integration_RequestPick.md` 4장 · `2026-11-05_Integration_RequestRisk.md`)를 보고 사용자와 정한다
4. **낡은 문서 줄**: GameDesign 3.6·3.7, PRD(T-048 보고 "넘길 것") — 다음 통합 지시서의 문서 영향이나 브레인 문서 PR 로
5. **작은 도구 고침**(급하지 않음): `Prototypes/tools/ui-compare/compare.ps1` 역할 목록 `.t-tag`·`.t-dialog`, `Prototypes/tools/svg-export/dom2svg.js` 부분 이름, `Prototypes/screens/svg/README.md` 장 수
6. **남은 큰 일**: 웹 빌드·사양 확인(T-004 남은 것·T-031), "Made with Unity" 시작 화면, 소리(T-023·T-029), 디자이너 그림(T-030 — 나르미 포함), 게임 제목(T-011), 플레이 테스트(T-024)·시연영상(T-025)·제출 서류(T-026). 순서는 사용자와 — `Docs/Schedule.md`
7. **사용자 몫**: 원격 `feat/T-004-builds`·`docs/harness-binding` 삭제, `Docs/Credits.md` 나르미 디자인 줄의 ⚠(디자이너), 운영사무국 문의(T-012), 캡처 Figma 업로드(`Game/Builds/captures/2026-11-05/` 133장 · `-key/` 20장), 메인 트리의 추적 안 되는 `Prototypes/storyboards/`
