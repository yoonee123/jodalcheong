# Unity MCP 로 Play Mode 시험할 때의 요령

담당: 개발 (브레인) · 2026-11-17

이 PC 의 Unity 에디터(`Game/`)를 MCP for Unity 로 시험할 때 겪은 함정과 방법이다(2026-10-24 ~ 11-10 통합 세션들이 확인). 원래 Claude Code 의 세션 메모리에만 있었는데, Codex 로 옮기면서 저장소로 옮겼다 — Codex 는 그 메모리를 읽지 않는다. 도구 이름(`execute_code` · `manage_camera` · `refresh_unity` 등)은 MCP for Unity 의 것이다. 바인딩 H7 의 2층 도구가 이 문서를 가리킨다.

## 에디터 포커스와 runInBackground

- 에디터가 포커스를 잃으면 Play Mode 프레임이 멈추거나 느려진다. `execute_code` 로 `Application.runInBackground = true;` 를 켠다
- **편집 모드에서 켜면 PlayerSettings(`ProjectSettings.asset`)에 저장된다.** 시험이 끝나면 `UnityEditor.PlayerSettings.runInBackground = false; AssetDatabase.SaveAssets();` 로 되돌리고 그 파일은 커밋하지 않는다. Play 중에 켠 것도 남은 적이 있다(10/29) — 11/05 에는 남지 않았다. 끝나면 값만 확인한다
- 백그라운드에서는 프레임이 느려 실시간 시험(누르고 있기)은 몇 배 오래 걸린다. 자동 플레이 한 판(0일차~5일차)은 에디터가 앞에 있으면 실시간 약 4분
- 에디터가 포커스를 잃으면 `InputSystem.QueueStateEvent` 키 입력도 게임에 닿지 않는다. 키보드 확인은 `Application.isFocused` 일 때만. 포인터는 `ExecuteEvents.Execute(go, PointerEventData, pointerDownHandler)` 로 포커스 없이도 넣을 수 있다

## 화면 찍기

- `manage_camera` 스크린샷(Play 중 오류) 대신 `execute_code` 로 `ScreenCapture.CaptureScreenshot("Temp/Shots/x.png")` 를 부르고 `Game/Temp/Shots/x.png` 를 읽는다(Temp 는 git 무시). 덮개 UI 가 나타나는 중이면 반투명하게 찍힌다
- Unity 를 다시 켜면 `Game/Temp` 가 지워진다 — 찍기 전에 `Directory.CreateDirectory("Temp/Shots")`. 오래 둘 그림은 `Builds/captures/...`(`Game/` 기준, git 무시, 안 지워짐)
- Game 창 크기: `UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "1080p")`(Play 중에도 됨, `GetRenderingResolution` 으로 확인). 겹쳐 보기 뒤 1280×720 으로 되돌린다
- **여러 장을 연달아 찍을 때:** `execute_code` 한 번에 `EditorApplication.update` 콜백 상태 기계(단계 + 다음 시각)를 걸어 "행동 → 기다림 → `CaptureScreenshot`"을 이어 간다. 캡처는 그 프레임 끝에 찍히므로 같은 호출에서 행동하면 행동 뒤 모습이 찍힌다. `execute_code` 를 여러 개 동시에 부르면 앞 호출의 지연 동작보다 먼저 돌아 순서가 꼬인다 — 하나씩
- 대화창 글자 흘림(나르미 안내 `FirstGuide`)은 `PressNext` 가 "다 보이기"와 "다음 줄"을 겸해서, 이미 다 나온 줄에 부르면 넘어가 버린다 — 줄 길이만큼 기다렸다 찍는다. 상점 알림 띠는 다음 화면(아침 브리핑)까지 남으니 2.5초 뒤에 찍는다

## 자동 플레이

- 한 판을 끝까지 돌리려면 Play 중 `Game` 오브젝트에 `Jodal.PressLab.Dev.AutoPilot` 을 붙인다(옵션 `pick=Trap` · `neverTest` · `shop`). 진행 로그는 `AutoPilot.Log`
- `EditorApplication.update` 에 건 시험 감시는 try/catch 로 감싸 스스로 떼게 한다(아니면 매 프레임 콘솔 오류)
- 이 콜백에서 게임의 "매 프레임 부르는" API(예 `Sfx.Loop`)를 부르면 프레임 번호가 어긋나 끊긴다 — 그런 확인은 실제 게임 길(자동 플레이)로
- 여러 `execute_code` 호출 사이에 상태를 남기려면 `System.AppDomain.CurrentDomain.SetData/GetData` 에 배열 · 리스트를 넣는다(도메인 리로드 전까지 산다)
- 소리 출력 최고값은 `EditorApplication.update` 에서 `AudioListener.GetOutputData(buf, ch)` 를 매 프레임 읽어 잰다 — `AudioListener.volume` 이 0 이면 0 이 나온다

## execute_code · 컴파일

- `execute_code` 는 CodeDom(C# 6)이라 `Object` 가 모호하다 → `UnityEngine.Object.FindFirstObjectByType<T>()` 로 쓴다
- `execute_code` 안의 `AssetDatabase.DeleteAsset(s)` 는 MCP 안전 검사에 막힌다. 에셋 삭제는 `git rm` 뒤 `refresh_unity`
- `refresh_unity` 는 컴파일이 끝나기 전에 돌아올 수 있다. `EditorUtility.scriptCompilationFailed` 나 새 메서드가 리플렉션으로 보이는지로 확인한다
- 이 PC 는 "Play 중 스크립트 변경 → Play 끝난 뒤 다시 컴파일"(EditorPrefs `ScriptCompilationDuringPlay=1`)이라, 사용자가 Play 중일 때 스크립트를 고쳐도 Play 가 끊기지 않는다
- MCP 가 끊겼을 때는 `%LOCALAPPDATA%\Unity\Editor\Editor.log` 의 `Tundra build success` / `error CS` 로 컴파일을 확인할 수 있다

## 하지 말 것

- **`InputSystem.settings` 를 임시 객체(`CreateInstance` · `Instantiate`)로 바꾸지 않는다**(10/29 T-032): 다음 도메인 리로드 때 그 객체가 사라져 Input System 초기화가 `ArgumentNullException` 으로 실패한다. 복구는 숨은 `InputSystemObject.systemState.managerState.settings` 에 `HideFlags.HideAndDontSave` 인 새 InputSettings 를 리플렉션으로 넣고 `EditorUtility.RequestScriptReload()`
- 디자이너 폴더 원본(`Art/Source/*.ai`)을 스크래치 폴더로 복사하는 셸 명령은 권한에 막히고, 파일 읽기 도구는 `.ai` 를 못 읽는다 — 우회하지 말고 사용자에게 그림을 채팅으로 받는다(11/03 나르미)
