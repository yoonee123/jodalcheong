using Jodal.PressLab.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

namespace Jodal.PressLab.EditorTools
{
    // 압착실(R02) 씬을 처음부터 다시 만든다: Figma 압착실 배치에 아티팩트 그림체, 클립보드(P02)·압착(T01)·판정까지 (T-032).
    // 방·프레스·직원 그림은 실행할 때 코드로 그린다 (PressRoom·PressBay2D·Worker2D). 다시 실행하면 같은 경로의 씬을 덮어쓴다.
    // 렌더러·도트 머티리얼은 2D 시험실 씬 메뉴가 만들어 둔 것을 그대로 쓰고, 빌드 목록에는 넣지 않는다 (빌드 설정은 바꾸지 않는다).
    public static class LabRoomProtoSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/LabRoomProto.unity";
        const string MaterialPath = "Assets/Materials/PixelUnlit.mat";
        const string FontFolder = "Assets/Art/Fonts", FontName = "TmonMonsori";     // UI 글꼴. 아직 없으면 OS 글꼴로 돈다
        static readonly Color Letterbox = new Color(20 / 255f, 24 / 255f, 33 / 255f);

        [MenuItem("Tools/조달 검수/시제품: 압착실 이동 씬 다시 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode 에서는 씬을 만들 수 없습니다."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { Debug.LogError($"도트 머티리얼이 없습니다: {MaterialPath}. 먼저 Tools > 조달 검수 > 2D 시험실 씬 다시 만들기를 실행하세요."); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = BuildCamera();

            // 프레스·직원은 2D 시험실 좌표로 그리므로 오브젝트째 Figma 자리로 옮긴다 (y 는 위가 + 라 부호가 바뀐다)
            var bay = new GameObject("Press Bay").AddComponent<PressBay2D>();
            bay.transform.position = new Vector3(PressRoom.BayOffset.x, -PressRoom.BayOffset.y, 0);
            var so = new SerializedObject(bay);
            so.FindProperty("material").objectReferenceValue = mat;
            so.FindProperty("backdrop").boolValue = false;
            so.FindProperty("leverX").intValue = PressRoom.LeverX;
            so.ApplyModifiedPropertiesWithoutUndo();
            var worker = new GameObject("Worker").AddComponent<Worker2D>();
            worker.transform.SetParent(bay.transform, false);

            var test = new GameObject("Press Test").AddComponent<PressTest>();
            Assign(test, "bay", bay);
            Assign(test, "worker", worker);
            Assign(test, "cam", cam);

            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<PressRoomUI>();
            var font = FindFont();
            if (font != null) Assign(ui, "font", font);
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(uiGo.transform, false);

            var room = new GameObject("Press Room").AddComponent<PressRoom>();
            Assign(room, "material", mat);
            Assign(room, "test", test);
            Assign(room, "worker", worker);
            Assign(room, "ui", ui);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"압착실 씬을 만들었습니다: {ScenePath}" + (font != null ? $" (글꼴 {font.name})" : " (글꼴 없음: OS 글꼴)"));
        }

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
        // (글꼴 파일이 들어오면 씬을 다시 만들기만 하면 연결된다)
        static Font FindFont()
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

        static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
