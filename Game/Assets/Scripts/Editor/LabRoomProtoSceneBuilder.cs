using Jodal.PressLab.Proto;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Jodal.PressLab.EditorTools
{
    // 이동 시제품 씬(Figma 압착실 회색 상자 + A·D 걷기)을 처음부터 다시 만든다. 방 그림은 실행할 때 LabRoomProto 가 코드로 그린다.
    // 렌더러·도트 머티리얼은 2D 시험실 씬 메뉴가 만들어 둔 것을 그대로 쓰고, 빌드 목록에는 넣지 않는다 (시제품이라 제출 빌드와 무관).
    public static class LabRoomProtoSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/LabRoomProto.unity";
        const string MaterialPath = "Assets/Materials/PixelUnlit.mat";
        static readonly Color Letterbox = new Color(20 / 255f, 24 / 255f, 33 / 255f);

        [MenuItem("Tools/조달 검수/시제품: 압착실 이동 씬 다시 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode 에서는 씬을 만들 수 없습니다."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null) { Debug.LogError($"도트 머티리얼이 없습니다: {MaterialPath}. 먼저 Tools > 조달 검수 > 2D 시험실 씬 다시 만들기를 실행하세요."); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildCamera();

            var room = new GameObject("Lab Room").AddComponent<LabRoomProto>();
            var so = new SerializedObject(room);
            so.FindProperty("material").objectReferenceValue = mat;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"압착실 이동 시제품 씬을 만들었습니다: {ScenePath}");
        }

        // 2D 시험실 씬과 같은 카메라 하나: Pixel Perfect 320×180, 1도트 = 1유닛, 자르지 않고 여백은 배경색
        static void BuildCamera()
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
        }
    }
}
