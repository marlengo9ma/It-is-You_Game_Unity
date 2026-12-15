using ItIsYou.Core;
using ItIsYou.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using L = ItIsYou.EditorTools.Layout;
using P = ItIsYou.EditorTools.Layout.Palette;
using T = ItIsYou.EditorTools.Layout.Type;
using K = ItIsYou.EditorTools.UiKit;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 스타트 화면을 조립한다 (2026-10-24 개편, 2차: 로고 · 날씨 칸).
    ///
    /// 화면 전체가 배경 그림 한 장(나중에 애니메이션)이고, 그 위에 날씨 효과 · 로고 · 메뉴 버튼이 있다.
    /// · 로고: 아트 세트의 titleLogo. 왼쪽 위 하늘 자리(메뉴 위)에 놓이고, 약한 빛줄기가 몇 초마다 비스듬히 지나간다(ItIsYou/UI/Shine).
    ///   그림의 투명 테두리는 빼고 글자 부분이 자리에 맞도록 놓는다. 옮기려면 titleLogoPlace 의 offset · scale.
    /// · 날씨: 아트 세트의 titleWeather 프리팹(UI)을 배경과 로고 사이에 깐다.
    /// · 배경: 아트 세트의 titleBackgroundVideo(영상)가 있으면 영상을, 없으면 titleBackground(그림)를 화면에 꽉 차게 깐다
    ///   (비율이 달라도 빈 띠 없이 — 가장자리만 잘린다). 위아래 위치는 titleBackgroundPlace 의 offset 으로 맞춘다.
    /// · 메뉴: 마우스를 올리면 살짝 떠오르며 밝아진다(<see cref="HoverLift"/>). 자리는 UI 편집기로 옮긴다.
    /// </summary>
    public static class TitleSceneBuilder
    {
        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string ScenePath = SceneFolder + "/Title.unity";

        // ---- 메뉴 ----
        private const float MenuWidth = 400f;    // 50u
        private const float MenuButton = 72f;    // 9u
        private const float MenuGap = 16f;       // 2u

        private static readonly Color ButtonColor = new Color(0.08f, 0.09f, 0.11f, 0.78f);
        private static readonly Color ButtonHighlight = new Color(0.30f, 0.24f, 0.12f, 0.92f);
        private static readonly Color LabelHighlight = new Color32(0xF2, 0xD7, 0x8C, 0xFF);

        // ---- 로고 (1920×1080 기준) — 글자 부분이 이 상자의 왼쪽 아래에 맞춰 놓인다 ----
        private const float LogoLeft = 104f;      // 메뉴 버튼과 같은 왼쪽 선 근처
        private const float LogoBottom = 540f;    // 메뉴(위 끝 464) 위로 한 칸 띄움
        private const float LogoWidth = 760f;     // 글자 부분의 가로 폭
        private const string ShineMaterialPath = "Assets/_Project/Art/Generated/UI_TitleShine.mat";

        [MenuItem("It is You/3. 타이틀 씬 생성", priority = 10)]
        public static void Build()
        {
            UiLayout.RecordBeforeRebuild();
            K.Prepare();
            Ed.EnsureFolder(SceneFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = K.Boot(Color.black);

            var art = AssetDatabase.LoadAssetAtPath<ItIsYou.Data.ArtSet>("Assets/_Project/Art/ArtSet.asset");
            UiSkin.Reload();

            // ---------------------------------------------------- 배경
            // 화면 전체를 덮는 판. 안의 그림(또는 영상)은 비율을 지킨 채 꽉 채운다.
            var bgFrame = K.UI("Background", root);
            var bgFrameRt = (RectTransform)bgFrame.transform;
            K.Stretch(bgFrameRt);
            bgFrame.AddComponent<RectMask2D>();

            var video = art != null ? art.titleBackgroundVideo : null;
            var sprite = art != null ? art.titleBackground : null;
            var place = art != null ? art.titleBackgroundPlace : ItIsYou.Data.ArtSet.Placement.Stretch;

            // Fit = 그림 비율로 화면을 꽉 덮는 판(AspectRatioFitter). 그 안의 그림을 offset · scale 로 옮긴다 —
            // AspectRatioFitter 는 자기 자리를 매번 가운데로 되돌리므로 옮기는 값은 자식에 둔다.
            var fit = K.UI("Fit", bgFrameRt);
            var fitRt = (RectTransform)fit.transform;
            K.Stretch(fitRt);
            var fitter = fit.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            if (video != null)
            {
                fitter.aspectRatio = video.height > 0 ? (float)video.width / video.height : 16f / 9f;
                var raw = K.UI("Video", fitRt).AddComponent<RawImage>();
                raw.raycastTarget = false;
                K.Stretch(raw.rectTransform);
                var player = raw.gameObject.AddComponent<VideoPlayer>();
                player.clip = video;
                player.isLooping = true;
                player.playOnAwake = true;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.RenderTexture;
                raw.gameObject.AddComponent<VideoBackground>();
                Place(raw.rectTransform, place);
            }
            else
            {
                fitter.aspectRatio = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : 16f / 9f;
                var img = K.Img("Image", fitRt, sprite != null ? Color.white : P.Bg);
                img.raycastTarget = false;
                K.Stretch(img.rectTransform);
                if (sprite != null)
                {
                    img.sprite = sprite;
                    Place(img.rectTransform, place);
                }
            }

            // -------------------------------------------------------- 날씨 효과 (배경과 로고 사이)
            var weather = K.UI("Weather", root);
            K.Stretch((RectTransform)weather.transform);
            if (art != null && art.titleWeather != null)
            {
                var fx = (GameObject)PrefabUtility.InstantiatePrefab(art.titleWeather);
                fx.transform.SetParent(weather.transform, false);
            }

            // -------------------------------------------------------- 로고
            if (art != null && art.titleLogo != null) BuildLogo(root, art.titleLogo, art.titleLogoPlace);

            // -------------------------------------------------------- 메뉴
            // 버튼마다 자리를 직접 잡는다(자동 정렬 없음) — UI 편집기에서 하나씩 옮길 수 있게.
            var menu = K.UI("Menu", root);
            var menuRt = menu.GetComponent<RectTransform>();
            var menuHeight = MenuButton * 4 + MenuGap * 3;   // 336
            K.Anchor(menuRt, K.V(0, 0), K.V(0, 0),
                K.V(L.Gutter * 2, L.Unit * 16), K.V(L.Gutter * 2 + MenuWidth, L.Unit * 16 + menuHeight));

            var newGame = MenuItem(menuRt, "NewGame", "새 게임", 0);
            var continueGame = MenuItem(menuRt, "Continue", "이어하기", 1);
            var settings = MenuItem(menuRt, "Settings", "설정", 2);
            var quit = MenuItem(menuRt, "Quit", "종료", 3);

            // -------------------------------------------------------- 컨트롤러
            var systems = new GameObject("Systems");
            var settingsMenu = SettingsUiBuilder.BuildSettings(root, systems, withTitleButton: false);
            var title = systems.AddComponent<TitleController>();
            title.Set("newGameButton", newGame)
                 .Set("continueButton", continueGame)
                 .Set("settingsButton", settings)
                 .Set("settings", settingsMenu)
                 .Set("quitButton", quit);
            // 이어하기 — 세이브 칸 창(불러오기) (2026-11-27)
            var saveSlots = SettingsUiBuilder.BuildSaveSlots(root, systems);
            title.Set("slots", saveSlots);

            // UI 스킨(아트 세트의 버튼 · 창 그림)을 입힌다.
            UiSkin.ApplyButtons(root);

            // -------------------------------------------------------- 팀 로고 화면 (2026-12-03) — 맨 위에 덮는다
            BuildSplash(root, art != null ? art.teamLogo : null);

            // UI 편집기에서 바꾼 자리 · 이미지 · 글자 모양을 입히고 저장한다(기준도 함께 적는다).
            UiLayout.SaveBuiltScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[It is You] 타이틀 씬 생성 완료 — {ScenePath}" +
                      (video != null ? " (배경 영상)" : sprite != null ? $" (배경 {sprite.name})" : " (배경 없음)"));
        }

        // ============================================================== 헬퍼

        /// <summary>
        /// 메뉴 버튼 하나. 눌리는 판(투명) 안에 보이는 판(Visual)이 있고, 마우스를 올리면 Visual 만 떠오른다 —
        /// 눌리는 자리는 그대로라 버튼 가장자리에서 떨리지 않는다.
        /// </summary>
        private static Button MenuItem(RectTransform parent, string name, string label, int index)
        {
            var go = K.UI(name, parent);
            var rt = (RectTransform)go.transform;
            var top = -(MenuButton + MenuGap) * index;
            K.Anchor(rt, K.V(0, 1), K.V(1, 1), K.V(0, top - MenuButton), K.V(0, top));

            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            var visual = K.Img("Visual", rt, ButtonColor);
            K.Stretch(visual.rectTransform);
            visual.sprite = K.UiSprite; visual.type = Image.Type.Sliced;
            visual.raycastTarget = false;

            // UI 스킨(아트 세트 titleMenuNormal/Hover/Marker)이 있으면 그림 판 + 빛 번진 판 + 펜촉 표식.
            var art = UiSkin.Art;
            var skinned = art != null && art.titleMenuNormal != null;
            Image hoverOverlay = null, marker = null;
            if (skinned)
            {
                visual.sprite = art.titleMenuNormal; visual.type = Image.Type.Sliced; visual.color = Color.white;
                if (art.titleMenuHover != null)
                {
                    hoverOverlay = K.Img("Hover", visual.rectTransform, new Color(1f, 1f, 1f, 0f));
                    K.Stretch(hoverOverlay.rectTransform);
                    hoverOverlay.sprite = art.titleMenuHover; hoverOverlay.type = Image.Type.Sliced;
                    hoverOverlay.raycastTarget = false;
                }
                if (art.titleMarker != null)
                {
                    marker = K.Img("Marker", rt, new Color(1f, 1f, 1f, 0f));
                    var mrt = marker.rectTransform;
                    mrt.anchorMin = mrt.anchorMax = K.V(0f, 0.5f);
                    mrt.pivot = K.V(1f, 0.5f);
                    mrt.sizeDelta = K.V(64f, 26f);
                    mrt.anchoredPosition = K.V(-L.Unit, 0f);
                    marker.sprite = art.titleMarker; marker.preserveAspect = true;
                    marker.raycastTarget = false;
                }
            }
            else
            {
                // 왼쪽에 놋쇠 선 한 줄. 선택지 버튼과 같은 어휘를 쓴다.
                var strip = K.Img("Strip", visual.rectTransform, P.Brass);
                K.Anchor(strip.rectTransform, K.V(0, 0), K.V(0, 1), Vector2.zero, K.V(L.Unit * 0.5f, 0));
                strip.raycastTarget = false;
            }

            var text = K.Text("Label", visual.rectTransform, label, T.Body, P.Ink, TextAlignmentOptions.Left);
            K.Stretch(text.rectTransform);
            text.margin = new Vector4(L.Pad, 0f, 0f, 0f);

            go.AddComponent<HoverLift>()
              .Set("button", button)
              .Set("visual", visual.rectTransform)
              .Set("background", visual)
              .Set("label", text)
              .Set("liftPixels", 8f)
              .Set("highlightColor", skinned ? Color.white : ButtonHighlight)
              .Set("labelHighlightColor", LabelHighlight)
              .Set("hoverOverlay", hoverOverlay)
              .Set("marker", marker);
            return button;
        }

        /// <summary>
        /// 로고를 놓는다. 그림의 투명 테두리를 재서 글자 부분이 (LogoLeft, LogoBottom) 에서 폭 LogoWidth 로 오게 한다.
        /// 빛줄기 재질(ItIsYou/UI/Shine)을 입힌다 — 세기 · 간격은 재질(Art/Generated/UI_TitleShine)에서 바꾼다.
        /// </summary>
        private static void BuildLogo(Transform root, Sprite logo, ItIsYou.Data.ArtSet.Placement place)
        {
            var content = OpaqueRect(logo);
            var scale = place.Scale;
            var fullW = LogoWidth * scale / Mathf.Max(0.05f, content.width);
            var fullH = fullW * logo.rect.height / logo.rect.width;

            var img = K.Img("Logo", root, Color.white);
            img.sprite = logo;
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.material = EnsureShineMaterial();
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(fullW, fullH);
            rt.anchoredPosition = new Vector2(LogoLeft - content.x * fullW, LogoBottom - content.y * fullH) + place.offset;
            if (place.flipX) rt.localScale = new Vector3(-1f, 1f, 1f);
        }

        /// <summary>그림에서 불투명한 부분이 차지하는 영역(0~1, 아래가 0).</summary>
        private static Rect OpaqueRect(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (string.IsNullOrEmpty(path) || !tex.LoadImage(System.IO.File.ReadAllBytes(path))) return new Rect(0, 0, 1, 1);
                int w = tex.width, h = tex.height, minX = w, minY = h, maxX = -1, maxY = -1;
                var px = tex.GetPixels32();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (px[y * w + x].a <= 8) continue;
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
                if (maxX < 0) return new Rect(0, 0, 1, 1);
                return new Rect((float)minX / w, (float)minY / h, (float)(maxX - minX + 1) / w, (float)(maxY - minY + 1) / h);
            }
            finally { Object.DestroyImmediate(tex); }
        }

        private static Material EnsureShineMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ShineMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find("ItIsYou/UI/Shine");
            if (shader == null) { Debug.LogWarning("[It is You] ItIsYou/UI/Shine 셰이더가 없어 로고 빛 연출을 뺍니다."); return null; }
            Ed.EnsureFolder("Assets/_Project/Art/Generated");
            mat = new Material(shader) { name = "UI_TitleShine" };
            AssetDatabase.CreateAsset(mat, ShineMaterialPath);
            return mat;
        }

        /// <summary>
        /// 게임을 켤 때 검은 화면 + 팀 로고. 모든 것 위에 덮이도록 따로 Canvas(정렬 순서 높게)를 둔다.
        /// 로고는 가운데 960×540 상자 안에 비율을 지켜 놓인다 — 자리 · 크기는 UI 편집기로 옮길 수 있다.
        /// </summary>
        private static void BuildSplash(Transform root, Sprite teamLogo)
        {
            var go = K.UI("Splash", root);
            var rt = (RectTransform)go.transform;
            K.Stretch(rt);
            var canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1000;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<CanvasGroup>();

            var black = K.Img("Black", rt, Color.black);
            K.Stretch(black.rectTransform);
            black.raycastTarget = true;   // 로고가 보이는 동안 메뉴가 눌리지 않게

            // 팀 로고 영상 (2026-12-14 제작자) — 영상 배경색(#EEE6DA) 바탕 + 영상. 검은 화면에서 서서히 나타난다.
            // 영상 파일: Assets/StreamingAssets/Video/ (웹빌드에서도 재생되도록 StreamingAssets 에 둔다).
            var videoRoot = K.UI("Video", rt);
            var vrt = (RectTransform)videoRoot.transform;
            K.Stretch(vrt);
            var videoGroup = videoRoot.AddComponent<CanvasGroup>();
            videoGroup.alpha = 0f;
            videoGroup.blocksRaycasts = false;
            var videoBack = K.Img("Back", vrt, new Color32(0xF0, 0xE8, 0xD8, 0xFF));   // 화면에 찍힌 영상 바탕색과 맞춤
            K.Stretch(videoBack.rectTransform);
            videoBack.raycastTarget = false;
            var videoImgGo = K.UI("Frame", vrt);
            // 2026-12-14 제작자: 화면 가득이 아니라 3/5 크기(1152×648)로 가운데 — 둘레는 같은 색 바탕이라 이어져 보인다.
            // 2026-12-14 제작자: 여백을 넣어 다시 만든 영상(TeamLogo_intro.mp4, 6초)이라 다시 화면 가득.
            K.Stretch((RectTransform)videoImgGo.transform);
            var videoImg = videoImgGo.AddComponent<RawImage>();
            videoImg.raycastTarget = false;
            videoImg.color = new Color(1f, 1f, 1f, 0f);   // 영상이 붙기 전에는 투명

            var logo = K.Img("Logo", rt, Color.white);
            var lrt = logo.rectTransform;
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(960f, 540f);
            lrt.anchoredPosition = Vector2.zero;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            logo.sprite = teamLogo;

            var hint = K.Text("LogoPlaceholder", rt, "[임시] 팀 로고 — 아트 세트의 Team Logo 에 그림을 넣어 주세요", T.Body, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.Center);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hint.rectTransform.sizeDelta = new Vector2(1200f, 80f);
            hint.rectTransform.anchoredPosition = Vector2.zero;
            hint.raycastTarget = false;

            go.AddComponent<TitleSplash>()
              .Set("logo", logo)
              .Set("placeholder", hint.gameObject)
              .Set("videoImage", videoImg)
              .Set("videoBackground", videoBack)
              .Set("videoGroup", videoGroup)
              .Set("videoVolume", 0.5f)
              .Set("videoFile", "Video/TeamLogo_intro.mp4")
              .Set("videoHoldLastFrameSeconds", 0f)
              .Set("videoSkipToSeconds", 4f)
              .Set("videoEdgeFeather", 0f);
        }

        /// <summary>아트 세트의 자리 값(offset · scale · 좌우 반전)을 적용한다.</summary>
        private static void Place(RectTransform rt, ItIsYou.Data.ArtSet.Placement place)
        {
            if (rt == null) return;
            rt.anchoredPosition += place.offset;
            var scale = place.Scale;
            rt.localScale = new Vector3(place.flipX ? -scale : scale, scale, 1f);
        }
    }
}
