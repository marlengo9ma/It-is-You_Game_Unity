using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 한글 TMP 폰트 에셋을 만든다.
    ///
    /// TMP 기본 폰트(LiberationSans)에는 한글 글리프가 없어서, 그대로 두면
    /// 모든 대사가 빈 네모로 보인다. 그래서 씬을 만들기 전에 폰트부터 깐다.
    ///
    /// 아틀라스는 Dynamic 으로 만든다. 한글은 글자 수가 많아 Static 으로 구우면
    /// 아틀라스가 감당이 안 되고, 시나리오에 새 글자가 추가될 때마다 다시 구워야 한다.
    /// Dynamic 은 필요한 글자만 런타임에 채운다.
    ///
    /// 2026-12-01 — 게임 글꼴을 마루 부리(네이버, 게임에 넣어 배포 가능)로 바꾼다.
    /// 메뉴 0-b 가 PC 에 설치된 마루 부리를 Fonts 폴더로 복사하고, 기존 폰트 에셋(ItIsYou_KR SDF)의
    /// 원본 글꼴만 갈아 끼운다 — 씬 · 프리팹 · UI 편집기는 같은 폰트 에셋을 계속 가리키므로 다시 만들 필요가 없다.
    /// </summary>
    public static class FontSetup
    {
        private const string FontFolder = "Assets/_Project/Fonts";
        private const string SourceName = "ItIsYou_KR";

        /// <summary>게임 글꼴로 쓸 폰트 파일 이름에 들어 있는 말 (앞쪽이 우선).</summary>
        private static readonly string[] PreferredFontKeys = { "maruburi", "maru buri", "마루부리", "마루 부리" };

        /// <summary>
        /// 마루 부리를 찾지 못했을 때만 쓰는 개발용 임시 폰트. 맑은 고딕은 재배포 라이선스가 없어 배포 빌드에는 쓰면 안 된다.
        /// </summary>
        private static readonly string[] CandidateSystemFonts =
        {
            @"C:\Windows\Fonts\malgun.ttf",
            @"C:\Windows\Fonts\NanumGothic.ttf",
            @"C:\Windows\Fonts\gulim.ttc",
            @"C:\Windows\Fonts\batang.ttc"
        };

        [MenuItem("It is You/0. 한글 폰트 준비", priority = 0)]
        public static TMP_FontAsset Ensure()
        {
            Ed.EnsureFolder(FontFolder);

            var assetPath = $"{FontFolder}/{SourceName} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = FindPreferredFont() ?? EnsureSourceFont();
            if (font == null)
            {
                Debug.LogError(
                    "[It is You] 한글 폰트를 찾지 못했습니다. " +
                    $"{FontFolder} 에 한글 ttf 를 직접 넣고 다시 실행하세요.");
                return null;
            }

            var tmpFont = TMP_FontAsset.CreateFontAsset(
                font,
                samplingPointSize: 32,
                atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            tmpFont.name = SourceName + " SDF";
            AssetDatabase.CreateAsset(tmpFont, assetPath);

            if (tmpFont.atlasTextures != null)
            {
                foreach (var tex in tmpFont.atlasTextures)
                {
                    if (tex != null && !AssetDatabase.Contains(tex))
                        AssetDatabase.AddObjectToAsset(tex, tmpFont);
                }
            }
            if (tmpFont.material != null && !AssetDatabase.Contains(tmpFont.material))
            {
                tmpFont.material.name = tmpFont.name + " Material";
                AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
            }

            EditorUtility.SetDirty(tmpFont);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[It is You] 한글 TMP 폰트 생성 — {assetPath} (Dynamic 아틀라스, 원본 {font.name})");
            return tmpFont;
        }

        // ================================================================ 마루 부리로 바꾸기

        [MenuItem("It is You/0-b. 게임 글꼴을 마루 부리로 바꾸기", priority = 1)]
        public static void SwapToPreferredMenu()
        {
            var report = SwapToPreferred();
            Debug.Log("[It is You] 게임 글꼴 교체\n" + report);
        }

        /// <summary>기존 폰트 에셋의 원본 글꼴을 마루 부리로 바꾼다. 결과를 글로 돌려준다.</summary>
        public static string SwapToPreferred()
        {
            Ed.EnsureFolder(FontFolder);
            var font = FindPreferredFont();
            if (font == null)
                return "마루 부리 파일을 찾지 못했습니다 — PC 에 설치하거나 " + FontFolder + " 에 ttf/otf 를 넣어 주세요.";

            var assetPath = $"{FontFolder}/{SourceName} SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset == null)
            {
                Ensure();
                return "폰트 에셋이 없어 마루 부리로 새로 만들었습니다: " + assetPath;
            }

            if (asset.sourceFontFile == font) return "이미 마루 부리입니다 (" + font.name + ").";
            var before = asset.sourceFontFile != null ? asset.sourceFontFile.name : "(없음)";

            // 원본 글꼴 칸을 바꾼다.
            var so = new SerializedObject(asset);
            var src = so.FindProperty("m_SourceFontFile");
            if (src != null) src.objectReferenceValue = font;
            var guid = so.FindProperty("m_SourceFontFileGUID");
            if (guid != null) guid.stringValue = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(font));
            so.ApplyModifiedPropertiesWithoutUndo();

            // 글꼴의 줄 높이 · 기준선을 새 글꼴 값으로.
            var point = asset.faceInfo.pointSize > 0 ? (int)asset.faceInfo.pointSize : 32;
            FontEngine.InitializeFontEngine();
            if (FontEngine.LoadFontFace(font, point) == FontEngineError.Success)
            {
                var face = FontEngine.GetFaceInfo();
                var prop = typeof(TMP_FontAsset).GetProperty("faceInfo", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var setter = prop?.GetSetMethod(true);
                if (setter != null) setter.Invoke(asset, new object[] { face });
                else
                {
                    var f = typeof(TMP_Asset).GetField("m_FaceInfo", BindingFlags.NonPublic | BindingFlags.Instance)
                            ?? typeof(TMP_FontAsset).GetField("m_FaceInfo", BindingFlags.NonPublic | BindingFlags.Instance);
                    f?.SetValue(asset, face);
                }
            }

            // 예전 글꼴로 채운 글자들을 비운다 — 런타임에 새 글꼴로 다시 채워진다.
            asset.ClearFontAssetData(true);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"원본 글꼴: {before} → {font.name}\n폰트 에셋: {assetPath}\n" +
                   "씬을 다시 만들 필요는 없습니다. 플레이해서 대사 줄 간격을 확인하세요.";
        }

        /// <summary>Fonts 폴더 또는 PC 에 설치된 마루 부리를 찾아 Fonts 폴더의 Font 로 돌려준다(없으면 복사).</summary>
        private static Font FindPreferredFont()
        {
            // 1) 이미 프로젝트에 넣어 둔 것.
            foreach (var g in AssetDatabase.FindAssets("t:Font", new[] { FontFolder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (IsPreferred(Path.GetFileName(p))) return AssetDatabase.LoadAssetAtPath<Font>(PickRegularIn(p));
            }

            // 2) PC 에 설치된 것 (전체 사용자 · 이 사용자).
            var dirs = new[]
            {
                @"C:\Windows\Fonts",
                Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Fonts")
            };
            var files = dirs.Where(Directory.Exists)
                .SelectMany(d => Directory.GetFiles(d))
                .Where(f => (f.EndsWith(".ttf", System.StringComparison.OrdinalIgnoreCase) || f.EndsWith(".otf", System.StringComparison.OrdinalIgnoreCase))
                            && IsPreferred(Path.GetFileName(f)))
                .ToList();
            if (files.Count == 0) return null;

            // 굵기가 여럿이면 본문용(Regular)과 굵게(Bold)만 가져온다 — 저장소 용량을 아끼려고.
            var keep = files.Where(f => { var n = Path.GetFileName(f).ToLowerInvariant(); return n.Contains("regular") || (n.Contains("bold") && !n.Contains("semi") && !n.Contains("extra")); }).ToList();
            if (keep.Count > 0) files = keep;

            Font regular = null;
            foreach (var file in files)
            {
                var target = $"{FontFolder}/{Path.GetFileName(file)}";
                if (!File.Exists(target)) File.Copy(file, target);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            }
            var pick = PickRegular(files.Select(Path.GetFileName));
            regular = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{pick}");
            return regular;
        }

        private static bool IsPreferred(string fileName)
        {
            var n = fileName.ToLowerInvariant().Replace("-", "").Replace("_", "");
            return PreferredFontKeys.Any(k => n.Contains(k.Replace(" ", "")) || n.Contains(k));
        }

        /// <summary>여러 굵기 중 본문용(Regular)을 고른다.</summary>
        private static string PickRegular(System.Collections.Generic.IEnumerable<string> names)
        {
            var list = names.ToList();
            return list.FirstOrDefault(n => n.ToLowerInvariant().Contains("regular"))
                   ?? list.Where(n => !n.ToLowerInvariant().Contains("bold") && !n.ToLowerInvariant().Contains("light") && !n.ToLowerInvariant().Contains("extra"))
                          .OrderBy(n => n.Length).FirstOrDefault()
                   ?? list.OrderBy(n => n.Length).First();
        }

        private static string PickRegularIn(string anyPathInFolder)
        {
            var folder = Path.GetDirectoryName(anyPathInFolder)?.Replace('\\', '/');
            var names = AssetDatabase.FindAssets("t:Font", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).Select(Path.GetFileName).Where(IsPreferred);
            return $"{folder}/{PickRegular(names)}";
        }

        /// <summary>프로젝트 안에 ttf 가 없으면 시스템 폰트를 복사해 온다 (마루 부리를 못 찾았을 때만).</summary>
        private static Font EnsureSourceFont()
        {
            var guids = AssetDatabase.FindAssets("t:Font", new[] { FontFolder });
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guids[0]));

            foreach (var systemPath in CandidateSystemFonts)
            {
                if (!File.Exists(systemPath)) continue;

                var fileName = Path.GetFileName(systemPath);
                var target = $"{FontFolder}/{fileName}";
                File.Copy(systemPath, target, overwrite: true);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);

                Debug.LogWarning(
                    $"[It is You] 개발용으로 시스템 폰트를 복사했습니다 — {fileName}\n" +
                    "배포 빌드에는 쓸 수 없습니다. 메뉴 0-b 로 마루 부리로 바꾸세요.");

                return AssetDatabase.LoadAssetAtPath<Font>(target);
            }

            return null;
        }
    }
}
