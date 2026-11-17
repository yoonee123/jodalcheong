using UnityEditor;
using UnityEngine;

namespace Jodal.PressLab.EditorTools
{
    // 디자이너 도트 그림(Assets/Art/Sprites · Assets/Art/UI · Assets/Art/Icons — 상점 아이콘, T-058)의 임포트 설정 (PRD 6장 · 5.3, T-030).
    // Filter Mode Point · 압축 없음 · 밉맵 없음 · 1도트 = 1유닛 스프라이트. 방·직원은 그림 픽셀을 도트 층에 찍어 그리므로(DotSheet) Read/Write 도 켠다.
    // 그림 파일 자체는 고치지 않고 .meta 의 임포트 설정만 정한다. 디자이너가 같은 이름으로 덮어쓰거나 새 그림을 넣어도 임포트할 때 같은 설정이 된다.
    public sealed class ArtImport : AssetPostprocessor
    {
        static readonly string[] Folders = { "Assets/Art/Sprites/", "Assets/Art/UI/", "Assets/Art/Icons/" };

        static bool Ours(string path)
        {
            foreach (var f in Folders) if (path.StartsWith(f, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void OnPreprocessTexture()
        {
            if (!Ours(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 1;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.isReadable = true;
        }

        // 이미 임포트된 그림에 위 설정을 다시 입힌다 (이 스크립트가 들어오기 전에 임포트된 그림)
        [MenuItem("Tools/조달 검수/아트: 임포트 설정 다시 맞추기")]
        public static void Reimport()
        {
            var n = 0;
            var roots = System.Array.FindAll(new[] { "Assets/Art/Sprites", "Assets/Art/UI", "Assets/Art/Icons" }, AssetDatabase.IsValidFolder);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", roots))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Ours(path)) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                n++;
            }
            Debug.Log($"도트 그림 {n}장의 임포트 설정을 다시 맞췄습니다 (Point · 압축 없음 · Read/Write).");
        }
    }
}
