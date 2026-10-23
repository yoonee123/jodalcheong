using System.IO;
using Jodal.PressLab;
using Jodal.PressLab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Jodal.PressLab.EditorTools
{
    // 압축시험실 씬을 처음부터 다시 만든다: 생성 텍스처·머티리얼, 유압 프레스 프리팹, 방·조명·카메라·게임 오브젝트.
    // 시제품(Prototypes/press-test-lab.html)의 three.js 좌표를 옮겼고, 좌표계 차이로 z 부호를 뒤집었다.
    // 다시 실행하면 같은 경로의 에셋과 씬을 덮어쓴다 (씬에서 손으로 고친 것은 사라진다).
    public static class PressLabSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/PressLab.unity";
        const string MatDir = "Assets/Materials/PressLab";
        const string TexDir = "Assets/Materials/PressLab/Textures";
        const string PressPrefabPath = "Assets/Prefabs/HydraulicPress.prefab";
        const string LightingPath = "Assets/Settings/PressLabLighting.lighting";

        static readonly Color Background = Hex(0xbcc5cd);

        [MenuItem("Tools/조달 검수/압축시험실 씬 다시 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode 에서는 씬을 만들 수 없습니다."); return; }
            foreach (var dir in new[] { "Assets/Materials", MatDir, TexDir, "Assets/Prefabs", "Assets/Scenes", "Assets/Settings" })
                if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Path.GetDirectoryName(dir).Replace('\\', '/'), Path.GetFileName(dir));

            var m = MakeMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLighting();
            var cams = BuildCameras();
            BuildRoom(m);
            var rig = BuildPress(m);

            var fxGo = new GameObject("Break FX");
            var fx = fxGo.AddComponent<BreakEffects>();
            Assign(fx, "dustMaterial", m.Dust);
            Assign(fx, "sparkMaterial", m.Spark);

            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<LabUI>();
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(uiGo.transform, false);

            var game = new GameObject("Game").AddComponent<PressLabGame>();
            Assign(game, "press", rig);
            Assign(game, "cam", cams);
            Assign(game, "ui", ui);
            Assign(game, "fx", fx);
            Assign(game, "concreteMaterial", m.Concrete);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"압축시험실 씬을 만들었습니다: {ScenePath}");
        }

        // ---------- 조명·카메라 ----------

        static void SetupLighting()
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
            if (ls == null)
            {
                ls = new LightingSettings { name = "PressLabLighting" };
                AssetDatabase.CreateAsset(ls, LightingPath);
            }
            ls.bakedGI = false;         // 웹 빌드 제약: 실시간 GI 를 쓰지 않고, 굽지도 않는다
            ls.realtimeGI = false;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.58f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.45f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Background;
            RenderSettings.fogStartDistance = 24;
            RenderSettings.fogEndDistance = 52;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-5, -10, 6).normalized);
            RenderSettings.sun = sun;

            var work = new GameObject("Work Light").AddComponent<Light>();
            work.type = LightType.Point;
            work.color = Hex(0xffdca8);
            work.intensity = 2.5f;
            work.range = 14;
            work.shadows = LightShadows.None;
            work.transform.position = new Vector3(-1.8f, 3.6f, -3.4f);
        }

        static LabCamera BuildCameras()
        {
            var box = new GameObject("Letterbox Camera").AddComponent<Camera>();
            box.depth = -10;
            box.clearFlags = CameraClearFlags.SolidColor;
            box.backgroundColor = Color.black;
            box.cullingMask = 0;
            box.enabled = false;

            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.fieldOfView = 36;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 90;
            go.transform.position = new Vector3(5, 5.6f, -16);
            go.transform.LookAt(new Vector3(0, 3.6f, 0));
            go.AddComponent<AudioListener>();
            var lab = go.AddComponent<LabCamera>();
            Assign(lab, "letterbox", box);
            return lab;
        }

        // ---------- 방 ----------

        static void BuildRoom(Mats m)
        {
            var room = new GameObject("Room").transform;
            Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.5f, 0), new Vector3(80, 1, 80), m.Floor, collider: true);
            Prim(PrimitiveType.Cube, "Wall", room, new Vector3(0, 10, 5.1f), new Vector3(80, 20, 0.2f), m.Wall, collider: true);

            // 바닥 안전선 (프레스 둘레 5.2×3.8 m)
            const float w = 5.2f, d = 3.8f, t = 0.2f;
            var flat = Quaternion.Euler(90, 0, 0);
            var flatSide = Quaternion.Euler(90, 90, 0);
            foreach (var z in new[] { d / 2, -d / 2 })
                Decal(Prim(PrimitiveType.Quad, "Hazard Line", room, new Vector3(0, 0.004f, z), new Vector3(w, t, 1), m.HazardLong, rot: flat));
            foreach (var x in new[] { w / 2, -w / 2 })
                Decal(Prim(PrimitiveType.Quad, "Hazard Line", room, new Vector3(x, 0.004f, 0), new Vector3(d, t, 1), m.HazardShort, rot: flatSide));

            var sign = new GameObject("Sign Bay");
            sign.transform.SetParent(room, false);
            sign.transform.localPosition = new Vector3(-8.2f, 5.4f, 4.98f);
            sign.AddComponent<WallSign>();

            var warn = new GameObject("Sign Warning");
            warn.transform.SetParent(room, false);
            warn.transform.localPosition = new Vector3(5.2f, 4.0f, 4.98f);
            var ws = warn.AddComponent<WallSign>();
            var so = new SerializedObject(ws);
            so.FindProperty("title").stringValue = "가압 중 접근 금지";
            so.FindProperty("subtitle").stringValue = "";
            so.FindProperty("size").vector2Value = new Vector2(2.2f, 0.62f);
            so.FindProperty("background").colorValue = Hex(0xf2bf1d);
            so.FindProperty("titleColor").colorValue = Hex(0x1b1b1b);
            so.FindProperty("stripe").colorValue = Hex(0x1b1b1b);
            so.ApplyModifiedPropertiesWithoutUndo();

            // 시료 적재 팔레트
            var pallet = new GameObject("Sample Pallet").transform;
            pallet.SetParent(room, false);
            pallet.localPosition = new Vector3(-3.7f, 0, -0.4f);
            pallet.localRotation = Quaternion.Euler(0, -20, 0);
            Prim(PrimitiveType.Cube, "Pallet", pallet, new Vector3(0, 0.08f, 0), new Vector3(1.8f, 0.16f, 1.3f), m.Pallet, collider: true);
            foreach (var p in new[] { new Vector2(-0.45f, 0.3f), new Vector2(0.1f, 0.3f), new Vector2(-0.2f, -0.3f) })
                Prim(PrimitiveType.Cylinder, "Cylinder Sample", pallet, new Vector3(p.x, 0.535f, p.y), new Vector3(0.6f, 0.375f, 0.6f), m.Concrete, collider: true);
            Prim(PrimitiveType.Cube, "Block Sample", pallet, new Vector3(0.55f, 0.25f, -0.35f), new Vector3(0.6f, 0.18f, 0.4f), m.Block, collider: true);

            foreach (var tr in room.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // ---------- 프레스 ----------

        static PressRig BuildPress(Mats m)
        {
            var root = new GameObject("Hydraulic Press");
            var t = root.transform;
            Prim(PrimitiveType.Cube, "Base", t, new Vector3(0, 0.25f, 0), new Vector3(3.4f, 0.5f, 2.4f), m.Steel, collider: true);
            Decal(Prim(PrimitiveType.Quad, "Base Stripes", t, new Vector3(0, 0.25f, -1.201f), new Vector3(3.4f, 0.5f, 1), m.HazardFront));
            Prim(PrimitiveType.Cube, "Platen", t, new Vector3(0, 0.56f, 0), new Vector3(2.1f, 0.12f, 1.7f), m.Platen, collider: true);
            foreach (var sx in new[] { -1.45f, 1.45f })
            {
                Prim(PrimitiveType.Cylinder, "Column", t, new Vector3(sx, 3.0f, 0), new Vector3(0.26f, 2.5f, 0.26f), m.Chrome, collider: true);
                Prim(PrimitiveType.Cylinder, "Nut", t, new Vector3(sx, 0.57f, 0), new Vector3(0.42f, 0.07f, 0.42f), m.Steel);
                Prim(PrimitiveType.Cylinder, "Nut", t, new Vector3(sx, 5.96f, 0), new Vector3(0.42f, 0.08f, 0.42f), m.Steel);
            }
            Prim(PrimitiveType.Cube, "Crown", t, new Vector3(0, 5.55f, 0), new Vector3(3.5f, 0.65f, 1.3f), m.Paint);
            Prim(PrimitiveType.Cylinder, "Cylinder", t, new Vector3(0, 6.38f, 0), new Vector3(1.2f, 0.5f, 1.2f), m.Paint);
            Prim(PrimitiveType.Cylinder, "Cylinder Cap", t, new Vector3(0, 6.94f, 0), new Vector3(1.32f, 0.06f, 1.32f), m.Steel);
            var rod = Prim(PrimitiveType.Cylinder, "Rod", t, new Vector3(0, 5.1f, 0), new Vector3(0.4f, 0.1f, 0.4f), m.Chrome);

            var ram = new GameObject("Ram");
            ram.transform.SetParent(t, false);
            ram.transform.localPosition = new Vector3(0, PressRig.RamRest, 0);
            var body = ram.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var col = ram.AddComponent<BoxCollider>();
            col.center = new Vector3(0, PressRig.RamHeight / 2, 0);
            col.size = new Vector3(2.1f, PressRig.RamHeight, 1.7f);
            Prim(PrimitiveType.Cube, "Ram Block", ram.transform, new Vector3(0, 0.22f, 0), new Vector3(2.1f, 0.32f, 1.7f), m.Steel);
            Prim(PrimitiveType.Cube, "Ram Platen", ram.transform, new Vector3(0, 0.03f, 0), new Vector3(2.0f, 0.06f, 1.6f), m.Platen);
            Prim(PrimitiveType.Cube, "Ram Band", ram.transform, new Vector3(0, 0.36f, 0), new Vector3(2.12f, 0.05f, 1.72f), m.Paint);

            // 압력계: 크라운 앞면 오른쪽
            var gauge = new GameObject("Gauge").transform;
            gauge.SetParent(t, false);
            gauge.localPosition = new Vector3(1.08f, 5.55f, -0.66f);
            var face90 = Quaternion.Euler(90, 0, 0);
            Prim(PrimitiveType.Cylinder, "Bezel", gauge, Vector3.zero, new Vector3(0.68f, 0.02f, 0.68f), m.Chrome, rot: face90);
            Decal(Prim(PrimitiveType.Quad, "Dial", gauge, new Vector3(0, 0, -0.022f), new Vector3(0.6f, 0.6f, 1), m.Dial));
            var needle = new GameObject("Needle Pivot").transform;
            needle.SetParent(gauge, false);
            needle.localPosition = new Vector3(0, 0, -0.03f);
            Decal(Prim(PrimitiveType.Cube, "Needle", needle, new Vector3(0, 0.085f, 0), new Vector3(0.02f, 0.24f, 0.01f), m.Needle));
            Prim(PrimitiveType.Cylinder, "Hub", needle, Vector3.zero, new Vector3(0.06f, 0.01f, 0.06f), m.Steel, rot: face90);

            var rig = root.AddComponent<PressRig>();
            Assign(rig, "ram", body);
            Assign(rig, "rod", rod.transform);
            Assign(rig, "needle", needle);
            rig.SetGauge(0);

            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PressPrefabPath, InteractionMode.AutomatedAction);
            return rig;
        }

        // ---------- 머티리얼·텍스처 ----------

        sealed class Mats
        {
            public Material Steel, Chrome, Paint, Platen, Concrete, Block, Pallet, Floor, Wall;
            public Material HazardFront, HazardLong, HazardShort, Dial, Needle, Dust, Spark;
        }

        static Mats MakeMaterials()
        {
            var hazard = SaveTexture("tex_hazard_stripes", 128, 128, true, HazardPixel);
            var speckle = SaveTexture("tex_concrete_speckle", 256, 256, true, null, SpecklePixels(256));
            var soft = SaveTexture("tex_soft_particle", 64, 64, false, SoftPixel);
            var dial = SaveTexture("tex_gauge_dial", 256, 256, false, DialPixel);

            return new Mats
            {
                Steel = Lit("Steel", 0x353d45, 0.5f, 0.5f),
                Chrome = Lit("Chrome", 0xe3e7ea, 0.8f, 0.82f),
                Paint = Lit("Paint", 0xd99f0c, 0.15f, 0.6f),
                Platen = Lit("Platen", 0xb6bec5, 0.7f, 0.7f),
                Concrete = Lit("Concrete", 0xc4c6c3, 0, 0.04f, speckle, new Vector2(1.5f, 1.5f)),
                Block = Lit("Block", 0xd08566, 0, 0.07f, speckle, new Vector2(1.5f, 1.5f)),
                Pallet = Lit("Pallet", 0xa57d4f, 0, 0.15f),
                Floor = Lit("Floor", 0x7d8892, 0, 0.08f),
                Wall = Lit("Wall", 0xa9b4be, 0, 0.05f),
                HazardFront = Lit("Hazard Front", 0xffffff, 0, 0.45f, hazard, new Vector2(6, 1)),
                HazardLong = Lit("Hazard Line Long", 0xffffff, 0, 0.3f, hazard, new Vector2(10.4f, 1)),
                HazardShort = Lit("Hazard Line Short", 0xffffff, 0, 0.3f, hazard, new Vector2(7.6f, 1)),
                Dial = Unlit("Gauge Dial", Color.white, dial, alphaClip: true),
                Needle = Unlit("Gauge Needle", Hex(0xd63a2b), null, alphaClip: false),
                Dust = Particle("FX Dust", soft, additive: false),
                Spark = Particle("FX Spark", soft, additive: true),
            };
        }

        static Material LoadOrCreate(string name, string shader)
        {
            var path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;
            return mat;
        }

        static Material Lit(string name, int rgb, float metallic, float smoothness, Texture2D tex = null, Vector2? tiling = null)
        {
            var mat = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", Hex(rgb));
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Unlit(string name, Color color, Texture2D tex, bool alphaClip)
        {
            var mat = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", color);
            mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_AlphaClip", alphaClip ? 1 : 0);
            mat.SetFloat("_Cutoff", 0.5f);
            if (alphaClip) { mat.EnableKeyword("_ALPHATEST_ON"); mat.renderQueue = (int)RenderQueue.AlphaTest; }
            else { mat.DisableKeyword("_ALPHATEST_ON"); mat.renderQueue = -1; }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material Particle(string name, Texture2D tex, bool additive)
        {
            var mat = LoadOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_Blend", additive ? 2 : 0);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        delegate Color PixelFn(int x, int y, int w, int h);

        static Texture2D SaveTexture(string name, int w, int h, bool repeat, PixelFn fn, Color[] pixels = null)
        {
            var path = $"{TexDir}/{name}.png";
            if (pixels == null)
            {
                pixels = new Color[w * h];
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    pixels[y * w + x] = fn(x, y, w, h);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.alphaIsTransparency = !repeat;
            imp.anisoLevel = repeat ? 4 : 1;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // 노랑 바탕에 검은 사선 (64 px 주기)
        static Color HazardPixel(int x, int y, int w, int h) =>
            ((x + y) % 64) < 32 ? Hex(0x1b1b1b) : Hex(0xe9b51a);

        static Color[] SpecklePixels(int size)
        {
            var px = new Color[size * size];
            var bg = Hex(0xd7d9d6);
            for (var i = 0; i < px.Length; i++) px[i] = bg;
            var rnd = new System.Random(7);
            for (var i = 0; i < 3200; i++)
            {
                var l = rnd.Next(120, 240) / 255f;
                var c = new Color(l, l, l - 4 / 255f);
                var a = 0.25f + (float)rnd.NextDouble() * 0.45f;
                var s = 1 + rnd.Next(3);
                int x0 = rnd.Next(size), y0 = rnd.Next(size);
                for (var dy = 0; dy < s; dy++)
                for (var dx = 0; dx < s; dx++)
                {
                    var idx = (y0 + dy) % size * size + (x0 + dx) % size;
                    px[idx] = Color.Lerp(px[idx], c, a);
                }
            }
            return px;
        }

        static Color SoftPixel(int x, int y, int w, int h)
        {
            var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w / 2f, h / 2f)) / (w / 2f);
            var a = d < 0.4f ? Mathf.Lerp(1, 0.55f, d / 0.4f) : Mathf.Lerp(0.55f, 0, (d - 0.4f) / 0.6f);
            return new Color(1, 1, 1, Mathf.Clamp01(a));
        }

        // 압력계 눈금판: 아래 왼쪽(0)에서 아래 오른쪽(합격기준의 1.5배)까지 270°, 2/3 지점부터 합격 구간
        static Color DialPixel(int x, int y, int w, int h)
        {
            var dx = x + 0.5f - w / 2f;
            var dy = y + 0.5f - h / 2f;
            var r = Mathf.Sqrt(dx * dx + dy * dy) * 256f / w;
            var face = Mathf.Clamp01(126 - r + 0.5f);
            if (face <= 0) return new Color(0, 0, 0, 0);

            var c = Hex(0xeef1f2);
            var th = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;     // 위가 0, 시계 방향 +
            var f = (th + 135) / 270;
            if (f >= 2f / 3f && f <= 1 && Mathf.Abs(r - 100) < 8) c = Hex(0xa9c4f3);

            var ink = Hex(0x1d2329);
            for (var k = 0; k <= 30; k++)
            {
                var major = k % 5 == 0;
                var a = (-135 + 270 * k / 30f) * Mathf.Deg2Rad;
                var ux = Mathf.Sin(a); var uy = Mathf.Cos(a);
                var along = (dx * ux + dy * uy) * 256f / w;
                var perp = Mathf.Abs(dx * uy - dy * ux) * 256f / w;
                var r0 = major ? 86 : 95;
                if (along < r0 || along > 108) continue;
                var cover = Mathf.Clamp01((major ? 2f : 1f) + 0.5f - perp);
                c = Color.Lerp(c, ink, cover);
            }
            c.a = face;
            return c;
        }

        // ---------- 도우미 ----------

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            bool collider = false, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Decal(GameObject go) => go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        static void Assign(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
