using UnityEditor;
using UnityEngine;

namespace SevenDoctors.EditorTools
{
    /// <summary>
    /// Resources/Art 아래로 들어오는 이미지의 임포트 설정을 자동으로 맞춥니다.
    ///
    /// 이게 없으면 아트 담당이 PNG 를 넣을 때마다 Inspector 에서 Texture Type 을
    /// Sprite 로 바꿔줘야 하고, 한 번만 깜빡해도 Resources.Load&lt;Sprite&gt; 가 null 을 돌려줘서
    /// "왜 배경이 안 나오지" 를 한참 헤매게 됩니다. 그 사고를 원천 차단하는 장치입니다.
    ///
    /// 아트 담당에게는 이렇게만 전하면 됩니다 — "PNG 를 폴더에 넣기만 하세요."
    ///
    /// Cursors 폴더만 예외로 Sprite 가 아니라 Cursor 타입으로 들입니다 (아래 ApplyCursor).
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        const string ArtRoot = "Assets/_Project/Resources/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;

            var importer = (TextureImporter)assetImporter;

            // 이미 한 번 처리한 에셋은 건드리지 않습니다 (아트가 손으로 조정한 값 보존)
            if (!string.IsNullOrEmpty(importer.userData) && importer.userData.Contains("sd-art")) return;

            if (assetPath.Contains("/Cursors/"))
            {
                ApplyCursor(importer);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = 100f;

            // 폴더별 해상도 상한 — 배경은 크게, 아이콘은 작게
            if (assetPath.Contains("/Backgrounds/"))      importer.maxTextureSize = 2048;
            else if (assetPath.Contains("/Characters/"))  importer.maxTextureSize = 2048;
            else if (assetPath.Contains("/Portraits/"))   importer.maxTextureSize = 2048;
            else if (assetPath.Contains("/Faces/"))       importer.maxTextureSize = 2048;
            else if (assetPath.Contains("/UI/"))          importer.maxTextureSize = 2048;   // 시작 화면 로고(1672px)가 1024 로 뭉개지지 않게
            else if (assetPath.Contains("/Evidence/"))    importer.maxTextureSize = 1024;   // 노트에서 크게 보기 때문에
            else                                          importer.maxTextureSize = 1024;

            // 빛 효과(FX)는 알파 그라데이션뿐이라 압축하면 계단이 생깁니다. 작아서 무압축으로 둡니다.
            importer.textureCompression = assetPath.Contains("/FX/")
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
            // 시작 화면의 큰 그림(로고 · 보석 별 · 덩굴 · 백합 · 꽃잎)은 화면 크기에 따라 많이 줄어들어 그려집니다.
            // 밉맵이 없으면 줄일 때 픽셀을 건너뛰어 가장자리가 자글자글 깨져 보여서, 이것들만 밉맵 + 트라이리니어.
            var file = System.IO.Path.GetFileName(assetPath);
            if (assetPath.Contains("/UI/") && (file.StartsWith("title_logo") || file.StartsWith("title_gem") ||
                                               file.StartsWith("title_fol") || file.StartsWith("title_petal") ||
                                               file.StartsWith("title_btn") || file.StartsWith("title_ic_") ||
                                               file.StartsWith("title_gear") || file.StartsWith("title_crystal") ||
                                               file.StartsWith("title_logo") || file.StartsWith("hud_") ||
                                               file.StartsWith("nb_") || file.StartsWith("log_") ||
                                               file.StartsWith("bot_") || file.StartsWith("ui_close") || file.StartsWith("title_flat") ||
                                               file.StartsWith("popup_")))
            {
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                // 로고 글자 · 잎 테두리처럼 가는 선은 압축(4x4 블록)하면 가장자리가 지저분해집니다. 몇 장뿐이라 무압축.
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            // 인물 · 초상 · 소품 · 로봇 · 증거 · UI 는 화면에서 줄여 그려지므로 밉맵 + 트라이리니어 (2026-12-23 — 크로나 테두리 계단 현상).
            // 인물 · 초상 · 소품 · 로봇은 굵은 선화라 압축 얼룩이 잘 보여서 무압축.
            if (assetPath.Contains("/Portraits/") || assetPath.Contains("/Characters/") || assetPath.Contains("/Faces/") ||
                assetPath.Contains("/Props/") || assetPath.Contains("/Bot/") || assetPath.Contains("/Evidence/") ||
                assetPath.Contains("/UI/") || assetPath.Contains("/UI_ICON/"))
            {
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                if (!assetPath.Contains("/Evidence/") && !assetPath.Contains("/UI"))
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            importer.userData = "sd-art";
        }

        /// <summary>
        /// 마우스 커서 그림 (Resources/Art/Cursors). Cursor.SetCursor 는 CPU 에서 읽을 수 있는
        /// 압축 안 된 텍스처만 받습니다. Sprite 로 들어가면 게임은 멀쩡히 도는데 커서만 OS 기본
        /// 모양으로 남아서, 원인을 찾기 어렵습니다.
        /// </summary>
        static void ApplyCursor(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Cursor;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.userData = "sd-art";
        }

        [MenuItem("Tools/일곱 박사/아트 임포트 설정 다시 적용", false, 30)]
        static void Reimport()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources/Art" });
            int n = 0;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.userData = "";           // 강제로 다시 적용되게
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                n++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ArtImportSettings] 이미지 {n}개의 임포트 설정을 다시 적용했습니다.");
        }
    }
}
