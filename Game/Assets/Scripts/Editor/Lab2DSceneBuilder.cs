using Jodal.PressLab;
using Jodal.PressLab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Jodal.PressLab.EditorTools
{
    // 2D 압착시험실 씬을 처음부터 다시 만든다: URP 2D 렌더러로 전환, 도트용 머티리얼, 카메라(Pixel Perfect 320×180), 시험장·직원·UI·게임 오브젝트.
    // 시험장 그림은 실행할 때 코드로 그린다 (PressBay2D·Worker2D). 다시 실행하면 같은 경로의 씬을 덮어쓴다 (씬에서 손으로 고친 것은 사라진다).
    public static class Lab2DSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/PressLab.unity";
        const string RendererPath = "Assets/Settings/Renderer2D.asset";
        const string MaterialPath = "Assets/Materials/PixelUnlit.mat";
        static readonly string[] PipelineAssets = { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" };
        static readonly Color Letterbox = new Color(20 / 255f, 24 / 255f, 33 / 255f);

        [MenuItem("Tools/조달 검수/2D 시험실 씬 다시 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode 에서는 씬을 만들 수 없습니다."); return; }
            foreach (var dir in new[] { "Assets/Materials", "Assets/Scenes", "Assets/Settings" })
                if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", dir.Substring("Assets/".Length));

            Use2DRenderer();
            var mat = PixelMaterial();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = BuildCameras();

            var bay = new GameObject("Press Bay").AddComponent<PressBay2D>();
            Assign(bay, "material", mat);
            var worker = new GameObject("Worker").AddComponent<Worker2D>();
            worker.transform.SetParent(bay.transform, false);

            var test = new GameObject("Press Test").AddComponent<PressTest>();
            Assign(test, "bay", bay);
            Assign(test, "worker", worker);
            Assign(test, "cam", cam);

            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<LabUI>();
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(uiGo.transform, false);

            var game = new GameObject("Game").AddComponent<PressLabGame>();
            Assign(game, "test", test);
            Assign(game, "ui", ui);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"2D 압착시험실 씬을 만들었습니다: {ScenePath}");
        }

        // ---------- 렌더러 ----------

        // 두 품질 단계(PC·Mobile)의 URP 에셋이 모두 2D 렌더러 하나만 쓰게 한다. 도트 화면이라 MSAA·HDR·깊이·불투명 텍스처는 끈다.
        [MenuItem("Tools/조달 검수/URP 2D 렌더러로 전환")]
        public static void Use2DRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                ResourceReloader.ReloadAllNullIn(data, "Packages/com.unity.render-pipelines.universal");
                EditorUtility.SetDirty(data);
            }

            foreach (var path in PipelineAssets)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) { Debug.LogWarning($"URP 에셋이 없습니다: {path}"); continue; }
                var so = new SerializedObject(asset);
                var renderers = so.FindProperty("m_RendererDataList");
                renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = data;
                so.FindProperty("m_DefaultRendererIndex").intValue = 0;
                so.FindProperty("m_RequireDepthTexture").boolValue = false;
                so.FindProperty("m_RequireOpaqueTexture").boolValue = false;
                so.FindProperty("m_SupportsHDR").boolValue = false;
                so.FindProperty("m_MSAA").intValue = 1;
                so.FindProperty("m_RenderScale").floatValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
        }

        static Material PixelMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "PixelUnlit" };
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- 카메라 ----------

        static PixelCamera BuildCameras()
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
            ppc.assetsPPU = 1;                      // 도트 1개 = 1 유닛 (시제품 좌표를 그대로 쓴다)
            ppc.refResolutionX = PixelLayer.ScreenW;
            ppc.refResolutionY = PixelLayer.ScreenH;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            // 자르지 않는다: 정수배로 키우고 남는 여백은 카메라 배경색으로 칠해진다.
            // (여백 전용 카메라를 따로 두면 URP 가 화면 UI 를 그 카메라에서 그린 뒤 메인 카메라가 지워 버린다)
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;

            return go.AddComponent<PixelCamera>();
        }

        static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
