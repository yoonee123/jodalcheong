using Jodal.PressLab.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

namespace Jodal.PressLab.EditorTools
{
    // 걷는 방 씬을 처음부터 다시 만든다: R01 사무실(디자이너 그림)과 실험실 셋 — R02 압착실(디자이너 그림, 밸브 핸들) ·
    // R03 낙하실 · R04 내열실(낙하·내열 시안) — , 하루 앞뒤 독립 화면(S02~S06)을 한 씬에 두고 RoomGame 이 지금 것만 켠다 (T-032, T-040, T-016·T-017·T-044, T-030).
    // 하루가 아침 브리핑에서 시작해 요청서를 사무실 → 그 요청서의 실험실 → 사무실로 처리하고 정산·상점을 거쳐 다음 날로 간다.
    // 방·장비·직원·독립 화면 그림은 실행할 때 코드로 그린다 (Office2D·LabRoom·PressBay2D·DropBay2D·HeatBay2D·Worker2D·Day2D). 다시 실행하면 같은 경로의 씬을 덮어쓴다.
    // 메뉴 이름은 앞 묶음 문서가 가리키는 그대로 둔다 ("사무실·압착실").
    // 렌더러·도트 머티리얼은 2D 시험실 씬 메뉴가 만들어 둔 것을 그대로 쓰고, 빌드 목록에는 넣지 않는다 (빌드 설정은 바꾸지 않는다).
    // 디자이너 그림(Assets/Art/Sprites — 11/05 넘김, T-030)은 여기서 사무실 · 압착실 · 직원 · 하루 앞뒤 화면 직원에 연결한다. 씬이 참조를 들고 있어 웹 빌드에도 들어간다.
    // 낙하실 · 내열실 그림(아트 2차 — 공간 시안 11/07 에서 꺼낸 것과 디자이너 11/11 넘김의 가스 긴급 차단함)도 여기서 연결한다.
    // 업체 선정서 클립보드(Assets/Art/UI/ui_clipboard — T-051)는 실험실 창(LabRoomUI)에 연결한다.
    // 그림이 없는 것은 코드 그림으로 돈다.
    public static class LabRoomProtoSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/LabRoomProto.unity";
        const string MaterialPath = "Assets/Materials/PixelUnlit.mat";
        const string Sprites = "Assets/Art/Sprites/", UiArt = "Assets/Art/UI/", Icons = "Assets/Art/Icons/";
        // 장비를 잡는 손 (지시서 1-2 의 6): 켜면 대기 그림의 늘어진 팔을 지우고 짧은 팔을 코드로 그려 장비에 닿게, 끄면 팔 없이 장비 옆에 선다
        const bool WorkerArms = true;
        // 제목 글꼴 (글자 역할 Hero·Title·Heading·Label, Screens 7장). 아직 없으면 제목도 본문 굵게로 돈다.
        // 본문 Regular·Bold 와 숫자 글꼴은 개발 폴더 Assets/Fonts 의 임시 글꼴이다 (T-042, 디자이너가 T-010 에서 본문 글꼴을 정하면 바꾼다) — UiFontSetup
        const string FontFolder = "Assets/Art/Fonts", FontName = "TmonMonsori";
        static readonly Color Letterbox = new Color(20 / 255f, 24 / 255f, 33 / 255f);

        [MenuItem("Tools/조달 검수/시제품: 사무실·압착실 씬 다시 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode 에서는 씬을 만들 수 없습니다."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { Debug.LogError($"도트 머티리얼이 없습니다: {MaterialPath}. 먼저 Tools > 조달 검수 > 2D 시험실 씬 다시 만들기를 실행하세요."); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = BuildCamera();

            // 화면 글자와 창: 방들이 함께 쓰는 RoomUI 와 실험실 창(LabRoomUI — 클립보드·제어반 셋·도장)
            var uiGo = new GameObject("UI");
            var hud = uiGo.AddComponent<RoomUI>();
            var font = FindFont();
            if (font != null) Assign(hud, "titleFont", font);
            // 본문·숫자 글꼴: 임포트 설정(대체 글꼴·빌드 포함)을 확인하고 연결한다. 없는 글꼴은 비워 두어 OS 글꼴로 돈다
            UiFontSetup.Apply();
            var body = UiFontSetup.Load(UiFontSetup.Regular);
            var bodyBold = UiFontSetup.Load(UiFontSetup.Bold);
            var number = UiFontSetup.Load(UiFontSetup.Number);
            Assign(hud, "bodyFont", body);
            Assign(hud, "bodyBoldFont", bodyBold);
            Assign(hud, "numberFont", number);
            var labUi = uiGo.AddComponent<LabRoomUI>();
            // 업체 선정서 클립보드 그림 (디자이너 세로 클립보드 — T-051. 완성본이 같은 파일명으로 오면 씬을 다시 만들기만 하면 된다)
            Assign(labUi, "clipboardArt", Art("ui_clipboard", UiArt));
            // 0일차 연수 나르미 (디자이너 6칸 시트 — 보통 · 말하기 · 깜빡임 · 인사 · 가리키기 · 기쁨, T-058. 전에는 보통 한 칸 spr_narumi_idle)
            Assign(hud, "narumiArt", Art("spr_narumi_emote"));
            // 타이틀 제목판의 빼꼼 달이 (디자이너 3칸 시트 — 보통 · 깜빡임 · 기쁨, T-067. 나르미는 위 6칸 시트를 같이 쓴다)
            Assign(hud, "dariArt", Art("spr_dari_emote"));
            // 타이틀 제목판의 조달청 로고 (디자이너 title1 에서 잘라 낸 96×35 — T-057, 운영사무국 명칭 사용 허용 11/17)
            Assign(hud, "logoArt", Art("ui_logo_pps", UiArt));
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(uiGo.transform, false);

            var game = new GameObject("Game").AddComponent<RoomGame>();

            // R01 사무실. 직원 그림은 2D 시험실 바닥(144) 기준이라 사무실 바닥(134)에 맞게 한 칸 위 부모에서 올린다
            var officeGo = new GameObject("Office");
            var art = officeGo.AddComponent<Office2D>();
            Assign(art, "material", mat);
            Assign(art, "background", Art("spr_bg_office"));
            Assign(art, "deskArt", Art("spr_desk_office"));
            Assign(art, "faxArt", Art("spr_fax"));
            Assign(art, "doorArt", Art("spr_door"));
            Assign(art, "plateArt", Art("spr_doorplate"));
            var lift = new GameObject("Worker Offset").transform;
            lift.SetParent(officeGo.transform, false);
            lift.localPosition = new Vector3(0, PressBay2D.FloorY - Office2D.FloorY, 0);
            var officeWorker = new GameObject("Worker").AddComponent<Worker2D>();
            officeWorker.transform.SetParent(lift, false);
            SetWorker(officeWorker, "office");
            var office = officeGo.AddComponent<OfficeRoom>();
            Assign(office, "game", game);
            Assign(office, "art", art);
            Assign(office, "worker", officeWorker);
            Assign(office, "hud", hud);

            // R02 압착실. 프레스·직원은 2D 시험실 좌표로 그리므로 오브젝트째 Figma 자리로 옮긴다 (y 는 위가 + 라 부호가 바뀐다). 레버 대신 밸브 핸들 (T-044)
            var pressGo = new GameObject("Press Room");
            var bay = new GameObject("Press Bay").AddComponent<PressBay2D>();
            bay.transform.SetParent(pressGo.transform, false);
            bay.transform.localPosition = new Vector3(PressTest.RoomOffset.x, -PressTest.RoomOffset.y, 0);
            var so = new SerializedObject(bay);
            so.FindProperty("material").objectReferenceValue = mat;
            so.FindProperty("backdrop").boolValue = false;
            so.FindProperty("leverX").intValue = PressTest.RoomLeverX;
            so.FindProperty("valve").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assign(bay, "pressArt", Art("spr_press"));
            Assign(bay, "ramArt", Art("spr_press_ram"));
            Assign(bay, "rodArt", Art("spr_press_rod"));
            Assign(bay, "valveArt", Art("spr_valve"));
            Assign(bay, "wheelArt", Art("spr_valve_wheel"));
            Assign(bay, "gaugeArt", Art("spr_gauge"));
            // 압착 시료 (아트 적용 2차 2부 — 11/11 넘김 · 11/12 사용자 결정): 레미콘 공시체 · 원목 시편 · 보도블록 여섯 색(요청서마다 하나). 나무 상자 그림은 쓰지 않는다
            Assign(bay, "concreteArt", Art("spr_specimen_concrete"));
            Assign(bay, "woodArt", Art("spr_specimen_wood"));
            var blocks = new SerializedObject(bay);
            var blockProp = blocks.FindProperty("blockArts");
            var colors = new[] { "red", "ochre", "gray", "maroon", "brown", "orange" };
            blockProp.arraySize = colors.Length;
            for (var i = 0; i < colors.Length; i++) blockProp.GetArrayElementAtIndex(i).objectReferenceValue = Art("spr_specimen_block_" + colors[i]);
            blocks.ApplyModifiedPropertiesWithoutUndo();
            var pressWorker = new GameObject("Worker").AddComponent<Worker2D>();
            pressWorker.transform.SetParent(bay.transform, false);
            var pressTest = new GameObject("Press Test").AddComponent<PressTest>();
            Assign(pressTest, "bay", bay);
            var press = LabRoomOf(pressGo, Labs.Press, pressTest, pressWorker, mat, game, hud, labUi, cam);
            // 압착실 방 그림: 바닥 안전선 있는 배경 (11/05 사용자 결정 4 — _noline 은 쓰지 않는다) · 사무실 문 · 문패 · 벽 클립보드
            RoomArt(press, "spr_bg_lab_press");

            // R03 낙하실 · R04 내열실: 장비·직원을 방 도트 그대로 그린다 (바닥 134). 디자이너 그림 (아트 2차 — 공간 시안 11/07 · 11/11 넘김):
            // 방 배경 · 사무실 문 · 문패 · 벽 클립보드는 압착실과 같은 자리, 움직이는 것(추 · 안전모 · 방화복 · 열화상 칸)과 가스 긴급 차단함은 장비 그림에
            var drop = BuildLab<DropBay2D, DropTest>("Drop Room", Labs.Drop, mat, game, hud, labUi, cam);
            RoomArt(drop, "spr_bg_lab_drop");
            var dropBay = drop.GetComponentInChildren<DropBay2D>();
            Assign(dropBay, "weightArt", Art("spr_drop_weight"));
            Assign(dropBay, "helmetArt", Art("spr_drop_helmet"));
            var heat = BuildLab<HeatBay2D, HeatTest>("Heat Room", Labs.Heat, mat, game, hud, labUi, cam);
            RoomArt(heat, "spr_bg_lab_heat");
            var heatBay = heat.GetComponentInChildren<HeatBay2D>();
            Assign(heatBay, "suitArt", Art("spr_heat_suit"));
            Assign(heatBay, "monitorArt", Art("spr_heat_monitor"));
            Assign(heatBay, "shutoffArt", Art("spr_heat_gas_shutoff"));

            // 하루 앞뒤 독립 화면(S02~S06)의 그림: 소품 없는 방 배경 · 직원 두 자세 · 상점 장비 아이콘 (T-040)
            var dayArt = new GameObject("Day Screens").AddComponent<Day2D>();
            Assign(dayArt, "material", mat);
            // S05 짐 상자 · S06 기쁨: 실험실 복장 (지금처럼 안전모. 하루 앞뒤 화면 배경이 어두워 사무실 복장의 검은 머리가 묻힌다)
            Assign(dayArt, "worker", Art("spr_worker_lab_idle"));
            // 디자이너 칸 시트 (T-058): S05 걸어 나가기 = 걷기 7차 + 짐 상자 · 땀 덧그림, S05 선 모습 = 표정 짐 상자 칸, S06 = 기쁨 1 ↔ 2
            Assign(dayArt, "walkArt", Art("spr_worker_lab_walk"));
            Assign(dayArt, "emoteArt", Art("spr_worker_lab_emote"));
            Assign(dayArt, "boxArt", Art("spr_box_sweat"));
            // S05 인사위원회 · S06 엔딩의 달이 (디자이너 3칸 시트 — 보통 · 깜빡임 · 기쁨, T-058. 전에는 보통 한 칸 spr_dari_idle. 자리 ⚠)
            Assign(dayArt, "dari", Art("spr_dari_emote"));
            // 상점 장비 아이콘 넷 (디자이너 28×24 — Gear 순서: 시험 횟수 +1 · AI 분석기 · 낙하 시험대 · 내열 토치, T-058)
            var iconSo = new SerializedObject(dayArt);
            var iconProp = iconSo.FindProperty("iconArts");
            var iconNames = new[] { "icon_shop_tests", "icon_shop_ai", "icon_shop_drop", "icon_shop_heat" };
            iconProp.arraySize = iconNames.Length;
            for (var i = 0; i < iconNames.Length; i++) iconProp.GetArrayElementAtIndex(i).objectReferenceValue = Art(iconNames[i], Icons);
            iconSo.ApplyModifiedPropertiesWithoutUndo();

            Assign(game, "office", office);
            var gso = new SerializedObject(game);
            var labs = gso.FindProperty("labs");
            labs.arraySize = 3;
            labs.GetArrayElementAtIndex(Labs.Press).objectReferenceValue = press;
            labs.GetArrayElementAtIndex(Labs.Drop).objectReferenceValue = drop;
            labs.GetArrayElementAtIndex(Labs.Heat).objectReferenceValue = heat;
            gso.ApplyModifiedPropertiesWithoutUndo();
            Assign(game, "day", dayArt);
            Assign(game, "hud", hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"사무실·실험실 셋 씬을 만들었습니다: {ScenePath}" + (font != null ? $" (제목 글꼴 {font.name})" : " (제목 글꼴 없음: 본문 굵게)") +
                      $" (본문 {Name(body)} · 굵게 {Name(bodyBold)} · 숫자 {Name(number)})");
        }

        // 낙하실·내열실: 방 오브젝트 아래에 장비 그림 · 직원 · 시험 · 실험실 틀
        static LabRoom BuildLab<TBay, TTest>(string name, int lab, Material mat, RoomGame game, RoomUI hud, LabRoomUI ui, PixelCamera cam)
            where TBay : MonoBehaviour where TTest : LabTest
        {
            var go = new GameObject(name);
            var bay = new GameObject(name.Replace("Room", "Bay")).AddComponent<TBay>();
            bay.transform.SetParent(go.transform, false);
            Assign(bay, "material", mat);
            var worker = new GameObject("Worker").AddComponent<Worker2D>();
            worker.transform.SetParent(go.transform, false);
            var test = new GameObject(name.Replace("Room", "Test")).AddComponent<TTest>();
            Assign(test, "bay", bay);
            return LabRoomOf(go, lab, test, worker, mat, game, hud, ui, cam);
        }

        static LabRoom LabRoomOf(GameObject go, int lab, LabTest test, Worker2D worker, Material mat, RoomGame game, RoomUI hud, LabRoomUI ui, PixelCamera cam)
        {
            SetWorker(worker, "lab");       // 실험실 셋 모두 실험실 복장 (지시서 1-2 의 4)
            test.transform.SetParent(go.transform, false);
            Assign(test, "worker", worker);
            Assign(test, "cam", cam);
            var room = go.AddComponent<LabRoom>();
            var so = new SerializedObject(room);
            so.FindProperty("lab").intValue = lab;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assign(room, "material", mat);
            Assign(room, "game", game);
            Assign(room, "test", test);
            Assign(room, "worker", worker);
            Assign(room, "hud", hud);
            Assign(room, "ui", ui);
            return room;
        }

        // 실험실 방 그림: 방 배경 420×200 · 사무실 문 · 문패(실험실 색 칸) · 벽 클립보드. 배경이 없으면 그 방은 코드 그림으로 돈다 (LabRoom.HasArt)
        static void RoomArt(LabRoom room, string background)
        {
            Assign(room, "background", Art(background));
            Assign(room, "doorArt", Art("spr_door"));
            Assign(room, "plateArt", Art("spr_doorplate"));
            Assign(room, "boardArt", Art("spr_clipboard"));
        }

        static string Name(Font f) => f != null ? f.name : "없음: OS 글꼴";

        // 2D 시험실 씬과 같은 카메라 하나: Pixel Perfect 320×180, 1도트 = 1유닛, 자르지 않고 여백은 배경색. 흔들림은 PixelCamera
        static PixelCamera BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(PixelLayer.ScreenW / 2f, PixelLayer.ScreenH / 2f, -10);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PixelLayer.ScreenH / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Letterbox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 50;
            go.AddComponent<AudioListener>();

            var ppc = go.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 1;
            ppc.refResolutionX = PixelLayer.ScreenW;
            ppc.refResolutionY = PixelLayer.ScreenH;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
            return go.AddComponent<PixelCamera>();
        }

        // Art/Fonts 안에서 파일 이름에 TmonMonsori 가 든 글꼴만 쓴다. 디자이너가 다른 글꼴을 시험 삼아 넣어도 바뀌지 않게 이름으로 좁힌다
        // (글꼴 파일이 들어오면 씬을 다시 만들기만 하면 연결된다. 파일은 받은 그대로 일반 Font 로 쓰고 변환하지 않는다 — Credits.md 라이선스)
        internal static Font FindFont()
        {
            if (!AssetDatabase.IsValidFolder(FontFolder)) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { FontFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileName(path).IndexOf(FontName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return AssetDatabase.LoadAssetAtPath<Font>(path);
            }
            return null;
        }

        // 디자이너 그림 (없으면 null — 그 물건은 코드 그림으로 돈다 / 그리지 않는다)
        static Texture2D Art(string name, string folder = Sprites)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + ".png");
            if (tex == null) Debug.LogWarning($"디자이너 그림이 없습니다: {folder}{name}.png");
            else if (!tex.isReadable) Debug.LogError($"디자이너 그림의 Read/Write 가 꺼져 있습니다: {name}. Tools > 조달 검수 > 아트: 임포트 설정 다시 맞추기");
            return tex;
        }

        // 직원 그림: 대기 한 장 + 디자이너 칸 시트 (T-058 — 걷기 7차 · 표정 · 동작, 실험실은 장비 쓰는 자세 셋도). outfit: "office" · "lab"
        static void SetWorker(Worker2D worker, string outfit)
        {
            Assign(worker, "idle", Art($"spr_worker_{outfit}_idle"));
            Assign(worker, "walkArt", Art($"spr_worker_{outfit}_walk"));
            Assign(worker, "emoteArt", Art($"spr_worker_{outfit}_emote"));
            var lab = outfit == "lab";
            Assign(worker, "pressArt", lab ? Art("spr_worker_lab_press") : null);
            Assign(worker, "dropArt", lab ? Art("spr_worker_lab_drop") : null);
            Assign(worker, "heatArt", lab ? Art("spr_worker_lab_heat") : null);
            var so = new SerializedObject(worker);
            so.FindProperty("arms").boolValue = WorkerArms;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
