# Claude Code 역할별 로컬 설정

담당: 개발

PRD 5.3 의 파일 범위를 Claude 가 실수로 넘지 않게 막는 설정이다. 각자 자기 역할 파일을 자기 PC 의 `.claude/settings.local.json` 으로 복사해 쓴다. 이 파일은 `.gitignore` 에 들어 있어 git 에 올라가지 않으므로, 상대의 설정에 영향을 주지 않는다.

| 역할 | 예시 파일 |
|---|---|
| 개발 | `claude-settings.dev.json` |
| 디자인 | `claude-settings.design.json` |

## 적용

저장소 루트에서 실행한다. 디자인 역할은 파일 이름의 `dev` 를 `design` 으로 바꾼다.

PowerShell:

```powershell
New-Item -ItemType Directory -Force .claude | Out-Null; Copy-Item Docs\Setup\claude-settings.dev.json .claude\settings.local.json
```

Git Bash 또는 macOS 터미널:

```bash
mkdir -p .claude && cp Docs/Setup/claude-settings.dev.json .claude/settings.local.json
```

- 이미 `.claude/settings.local.json` 이 있으면 덮어쓰지 말고 `permissions` 의 `deny`·`ask` 목록만 합친다.
- 설정은 세션을 시작할 때 읽으므로, 복사한 뒤 Claude Code 를 새로 연다.
- Claude 는 **저장소 루트에서** 시작한다. 규칙은 시작한 폴더 아래에서만 맞춰 보기 때문이다.

## 무엇을 막나

`deny` 는 Claude 가 아예 고치지 못하게 막고, `ask` 는 고치기 전에 사용자에게 묻게 한다.

| | 개발의 Claude | 디자인의 Claude |
|---|---|---|
| 막음 (`deny`) | 디자이너 원본(`Art/Source/`), 게임용 아트(`Game/Assets/Art/`), 참고 자료(`Docs/References/`), 씬·프리팹·`.meta` 의 텍스트 편집, 자기 설정 파일 | `Game/Packages/`·`Game/ProjectSettings/`, 개발 폴더(Scripts·Scenes·Prefabs·Materials·Settings), 코드·씬·에셋 형식(`.cs`·`.unity`·`.prefab`·`.meta`·`.asset`·`.mat` 등), 참고 자료, 루트 설정(`CLAUDE.md`·`.gitignore`·`.gitattributes`·`.claude/settings*.json`), Unity MCP 도구 전체 |
| 물어봄 (`ask`) | 디자인 문서(`Docs/Art/`) | 개발 문서(`Docs/PRD.md`·`Docs/Contest.md`·`Docs/Design/`) |

두 역할 모두 자기 설정 파일(`.claude/settings.local.json`)을 고치지 못하게 막아 두었다. Claude 가 자기 제한을 스스로 풀지 못하게 하기 위해서다. 규칙을 바꿀 때는 사람이 직접 편집한다.

## 한계

- **실수를 막는 선이지 보안 장치가 아니다.** Claude 의 파일 도구, `sed`·`tee` 같은 셸 명령, `>` 리다이렉션은 막지만, Python 스크립트처럼 파일을 간접적으로 쓰는 프로그램은 막지 못한다. 막히면 다른 방법으로 우회하지 않고 멈춰서 사용자에게 알린다 (CLAUDE.md 규칙).
- **사람이 직접 하는 작업은 막지 않는다.** Unity 에디터나 탐색기로 고친 파일은 PRD 5.4 의 "커밋 전 `git status` 확인" 으로 걸러 낸다.
- **역할 범위가 바뀌면** (PRD 5.3·⚠ 항목이 정해지면) 이 예시 파일도 함께 고치고, 각자 `.claude/settings.local.json` 에 다시 복사한다. 예: 디자이너가 Unity 를 쓰기로 하면 `.meta` 와 Unity MCP 규칙을 다시 정한다.
