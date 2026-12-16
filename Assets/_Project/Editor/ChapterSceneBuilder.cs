using System.Collections;
using System.Collections.Generic;
using ItIsYou.Characters;
using ItIsYou.Core;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using ItIsYou.Deduction;
using ItIsYou.Investigation;
using ItIsYou.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using L = ItIsYou.EditorTools.Layout;
using P = ItIsYou.EditorTools.Layout.Palette;
using T = ItIsYou.EditorTools.Layout.Type;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 튜토리얼 챕터 한 편을 통째로 조립한다. 인트로 → 단서 수집 → 심문 → 지목.
    ///
    /// 페이즈마다 씬을 나누지 않고 한 씬 안에서 화면 묶음을 갈아 끼운다.
    /// 단서 목록과 대사창이 페이즈를 가로질러 살아 있어야 하기 때문이다.
    ///
    /// 배치 수치는 전부 <see cref="Layout"/> 에 있다. 여기서는 그 격자에 맞춰 놓기만 한다.
    ///
    /// 주의 하나: 에디터에서 <c>onClick.AddListener</c> 로 붙인 연결은 씬에 저장되지 않는다.
    /// 그래서 버튼은 전부 컴포넌트의 직렬화 필드로 넘기고, 연결은 런타임에 각자 한다.
    /// </summary>
    public static class ChapterSceneBuilder
    {
        /// <summary>아래 대사창(수첩) 판의 불투명도 (2026-10-24 제작자: 80%).</summary>
        private const float DialogueBoxAlpha = 0.8f;

        private const string SceneFolder = "Assets/_Project/Scenes";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string ScenePath = SceneFolder + "/Tutorial_Chapter.unity";
        private const string DataRoot = "Assets/_Project/Data";

        private static TMP_FontAsset _font;
        private static Sprite _uiSprite;

        [MenuItem("It is You/2. 튜토리얼 챕터 씬 생성", priority = 2)]
        public static void Build()
        {
            UiLayout.RecordBeforeRebuild();
            _font = FontSetup.Ensure();
            _uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _art = LoadArtSet();
            UiSkin.Reload();
            _live2DOutputs.Clear();
            _live2DViews.Clear();
            _catLive2DOutputs.Clear(); _catLive2DViews.Clear();

            var chapter = TutorialDataBuilder.Build();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataRoot + "/GameDatabase.asset");

            Ed.EnsureFolder(SceneFolder);
            Ed.EnsureFolder(PrefabFolder);

            var choicePrefab = BuildChoiceButtonPrefab();
            var cluePrefab = BuildClueSlotPrefab();
            var leadPrefab = BuildLeadSlotPrefab();
            var plainButtonPrefab = BuildPlainButtonPrefab();
            var hypothesisPrefab = BuildHypothesisSlotPrefab();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------------------------------------------------- 기본
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = P.Bg;
            cam.orthographic = true;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            // 이 프로젝트는 새 Input System 을 쓴다. 구형 모듈을 붙이면 클릭이 전부 죽는다.
            new GameObject("EventSystem", typeof(EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = L.Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGo.transform as RectTransform;

            var bg = Img("Background", root, P.Bg);
            Stretch(bg.rectTransform);
            bg.raycastTarget = false;

            // =========================================================== 공통 UI
            // 2026-09-22 스케치: 우측 1/3 은 단서·정황 목록과 기능 아이콘, 좌측 2/3 이 무대.
            // 상대의 말은 위 말풍선, 주인공의 말·속마음·지문은 아래 수첩 — 시선이 아래로 떨어지지 않게.

            // ---- 좌상단: 시계 · 장소 · 페이즈 ----
            var topBar = UI("TopBar", root);
            var topRt = topBar.GetComponent<RectTransform>();
            // 2026-12-03 제작자 새 띠(UI_Frame_Up 왼쪽) — 왼쪽에 장식이 붙은 짧은 띠. 장식 자리만큼 글자를 오른쪽으로 민다.
            var topBarV2 = _art.topBar != null && _art.topBar.rect.width / Mathf.Max(1f, _art.topBar.rect.height) < 4f;
            var topShift = topBarV2 ? 100f : 0f;
            Anchor(topRt, V(0, 1), V(0, 1), V(L.Gutter + topShift, -L.Gutter - 176f), V(L.Gutter + topShift + 480f, -L.Gutter));

            // UI 스킨: 시계 · 날짜 · 장소 뒤의 띠(화면 왼쪽 끝에서 오른쪽으로 사라짐) + 시계 글자 왼쪽 회중시계.
            if (_art.topBar != null)
            {
                var topPlate = Img("TopBarPlate", topRt, Color.white);
                topPlate.sprite = _art.topBar; topPlate.type = Image.Type.Simple;
                topPlate.raycastTarget = false;
                if (topBarV2)
                {
                    // 그린 자리 그대로 — 1672×941 원본의 (11, 7) 에서 시작, 화면(1920) 기준으로 키운다.
                    const float s = 1920f / 1672f;
                    var w = _art.topBar.rect.width * s; var h = _art.topBar.rect.height * s;
                    var x0 = 11f * s - (L.Gutter + topShift); var y1 = -7f * s + L.Gutter;
                    Anchor(topPlate.rectTransform, V(0, 1), V(0, 1), V(x0, y1 - h), V(x0 + w, y1));
                }
                else Anchor(topPlate.rectTransform, V(0, 1), V(0, 1), V(-L.Gutter, -91f), V(640f, 14f));
            }
            var clockShift = 0f;
            if (_art.clockOrnament != null)
            {
                var watch = Img("ClockIcon", topRt, Color.white);
                watch.sprite = _art.clockOrnament; watch.preserveAspect = true; watch.raycastTarget = false;
                Anchor(watch.rectTransform, V(0, 1), V(0, 1), V(0f, -56f), V(42f, 0f));
                clockShift = 52f;
            }

            // 2026-12-04 제작자: 시계가 흐른다(챕터 에셋 '흐르는 시계'). 시각을 크게, 그 오른쪽에 날짜 · 장소를 두 줄로 —
            // 손목시계 판처럼 한눈에. 시각 글자는 가운데를 기준으로 살짝 커졌다 돌아온다(ChapterHud).
            var clockLabel = Text("Clock", topRt, "10:24", 54f, P.Ink, TextAlignmentOptions.MidlineLeft);
            clockLabel.characterSpacing = 3f;
            clockLabel.rectTransform.pivot = V(0.35f, 0.5f);
            Anchor(clockLabel.rectTransform, V(0, 1), V(0, 1), V(clockShift, -60f), V(clockShift + 172f, 0f));

            var dateLabel = Text("Date", topRt, "", 19f, P.InkSoft, TextAlignmentOptions.BottomLeft);
            dateLabel.characterSpacing = 1f;
            Anchor(dateLabel.rectTransform, V(0, 1), V(1, 1), V(clockShift + 180f, -30f), V(0, -4f));

            var locationLabel = Text("Location", topRt, "", 23f, P.Ink, TextAlignmentOptions.TopLeft);
            Anchor(locationLabel.rectTransform, V(0, 1), V(1, 1), V(clockShift + 180f, -60f), V(0, -32f));

            var phaseLabel = Text("PhaseLabel", topRt, "", T.Caption, P.Brass, TextAlignmentOptions.Left);
            Spaced(phaseLabel);
            Anchor(phaseLabel.rectTransform, V(0, 1), V(1, 1), V(clockShift, -96f), V(0, -70f));

            // 타임 토큰과 무반응 게이지. 시계 아래에 작게 — 시간이 줄어드는 것이 시계 옆에 있어야 읽힌다.
            var tokenCaption = Text("TokenCaption", topRt, "남은 시간", T.Caption, P.InkSoft, TextAlignmentOptions.Left);
            Spaced(tokenCaption);
            Anchor(tokenCaption.rectTransform, V(0, 1), V(0, 1), V(0, -144f), V(96f, -120f));

            var tokenLabel = Text("TokenValue", topRt, "—", T.Choice, P.Brass, TextAlignmentOptions.Left);
            tokenLabel.fontStyle = FontStyles.Normal;
            Anchor(tokenLabel.rectTransform, V(0, 1), V(0, 1), V(104f, -148f), V(240f, -118f));

            // UI 스킨: 남은 시간을 토큰 그림으로 늘어놓는다(숫자는 그 오른쪽에 작게).
            RectTransform tokenIcons = null;
            if (_art.tokenFull != null)
            {
                var row = UI("TokenIcons", topRt);
                tokenIcons = row.GetComponent<RectTransform>();
                Anchor(tokenIcons, V(0, 1), V(0, 1), V(104f, -150f), V(280f, -116f));
                Anchor(tokenLabel.rectTransform, V(0, 1), V(0, 1), V(292f, -148f), V(400f, -118f));
            }

            var idleBarBg = Img("IdleBar", topRt, P.Rule);
            Anchor(idleBarBg.rectTransform, V(0, 1), V(0, 1), V(0, -160f), V(240f, -154f));
            idleBarBg.sprite = _uiSprite; idleBarBg.type = Image.Type.Sliced;
            idleBarBg.raycastTarget = false;
            var idleFill = Img("Fill", idleBarBg.rectTransform, P.Alarm);
            Stretch(idleFill.rectTransform);
            idleFill.sprite = _uiSprite; idleFill.type = Image.Type.Sliced;
            idleFill.type = Image.Type.Filled;
            idleFill.fillMethod = Image.FillMethod.Horizontal;
            idleFill.fillAmount = 0f;
            idleFill.raycastTarget = false;
            if (_art.gaugeTrack != null && _art.gaugeFill != null)
            {
                Anchor(idleBarBg.rectTransform, V(0, 1), V(0, 1), V(0, -164f), V(240f, -154f));
                idleBarBg.sprite = _art.gaugeTrack; idleBarBg.type = Image.Type.Sliced; idleBarBg.color = Color.white;
                idleFill.sprite = _art.gaugeFill; idleFill.type = Image.Type.Filled; idleFill.color = Color.white;
            }

            // 챕터 제목은 주 영역의 우상단에 작게. 시계가 주인공이다.
            TMP_Text titleLabel;
            GameObject titleHost;
            if (_art.chapterPlate != null)
            {
                // UI 스킨: 명판이 글자 길이에 맞춰 늘어난다. 오른쪽 끝은 주 영역의 오른쪽 선.
                var plate = Img("ChapterTitle", root, Color.white);
                plate.sprite = _art.chapterPlate; plate.type = Image.Type.Sliced; plate.raycastTarget = false;
                var plateRt = plate.rectTransform;
                plateRt.anchorMin = plateRt.anchorMax = V(1, 1);
                plateRt.pivot = V(1, 1);
                plateRt.anchoredPosition = V(L.MainRight, -10f);   // 말풍선(위 끝 -48) 위 여백에
                plateRt.sizeDelta = V(320f, 36f);
                var plateLayout = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
                plateLayout.padding = new RectOffset(40, 40, 0, 0);
                plateLayout.childAlignment = TextAnchor.MiddleCenter;
                plateLayout.childControlWidth = true; plateLayout.childControlHeight = true;
                plateLayout.childForceExpandWidth = false; plateLayout.childForceExpandHeight = true;
                plate.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                titleLabel = Text("Label", plateRt, "튜토리얼 — 누가 그랬지?", T.Caption + 2f, P.Ink, TextAlignmentOptions.Center);
                titleHost = plate.gameObject;
            }
            else
            {
                titleLabel = Text("ChapterTitle", root, "튜토리얼 — 누가 그랬지?", T.Caption, P.InkSoft, TextAlignmentOptions.TopRight);
                Anchor(titleLabel.rectTransform, V(0, 1), V(1, 1), V(L.Gutter + 480f, -L.Gutter - 24f), V(L.MainRight, -L.Gutter));
                titleHost = titleLabel.gameObject;
            }

            // ---- 우측 1/3: 물품 증거 · 정황/실마리 · 기능 아이콘 ----
            var cluePanel = Img("SidePanel", root, P.Panel);
            var clueRt = cluePanel.rectTransform;
            Anchor(clueRt, V(1, 0), V(1, 1), V(L.ClueLeft, 0), V(0, 0));
            if (_art.sidePanel != null) { cluePanel.sprite = _art.sidePanel; cluePanel.type = Image.Type.Sliced; cluePanel.color = Color.white; }

            var sideRule = Img("EdgeRule", clueRt, P.Rule);
            Anchor(sideRule.rectTransform, V(0, 0), V(0, 1), V(0, 0), V(2f, 0));
            sideRule.raycastTarget = false;

            var evidenceTitle = Text("EvidenceTitle", clueRt, "Evidence", 28f, P.Ink, TextAlignmentOptions.Left);
            evidenceTitle.fontStyle = FontStyles.Bold;
            Anchor(evidenceTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Gutter - 40f), V(-L.Pad * 2, -L.Gutter));
            var evidenceSub = Text("EvidenceSub", clueRt, "물품 증거", T.Caption, P.InkSoft, TextAlignmentOptions.Left);
            Anchor(evidenceSub.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2 + 136f, -L.Gutter - 36f), V(-L.Pad * 2, -L.Gutter - 8f));

            // 3열 격자, 2행이 보인다. 128 칸 + 24 간격 = 432, 좌우 여백 48 로 640 안에 든다.
            var evidenceScroll = BuildScroll("EvidenceScroll", clueRt, V(L.Pad * 2, -L.Unit * 49), V(-L.Pad * 2, -L.Unit * 13));
            evidenceScroll.scroll.GetComponent<RectTransform>().anchorMin = V(0, 1);
            evidenceScroll.scroll.GetComponent<RectTransform>().offsetMin = V(L.Pad * 2, -L.Unit * 49);
            Object.DestroyImmediate(evidenceScroll.content.GetComponent<VerticalLayoutGroup>());
            var glg = evidenceScroll.content.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(128f, 128f);
            glg.spacing = new Vector2(L.Gap, L.Gap);
            glg.childAlignment = TextAnchor.UpperLeft;
            var gridRt = evidenceScroll.content;

            var sideDivider = Img("Divider", clueRt, P.Rule);
            Anchor(sideDivider.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 50), V(-L.Pad * 2, -L.Unit * 50 + 2f));
            sideDivider.raycastTarget = false;
            UiSkin.Divider(sideDivider);

            var leadsTitle = Text("LeadsTitle", clueRt, "Leads", 28f, P.Ink, TextAlignmentOptions.Left);
            leadsTitle.fontStyle = FontStyles.Bold;
            Anchor(leadsTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 56), V(-L.Pad * 2, -L.Unit * 51));
            var leadsSub = Text("LeadsSub", clueRt, "정황 / 실마리", T.Caption, P.InkSoft, TextAlignmentOptions.Left);
            Anchor(leadsSub.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2 + 96f, -L.Unit * 55.5f), V(-L.Pad * 2, -L.Unit * 52));

            var leadsScroll = BuildScroll("LeadsScroll", clueRt, V(L.Pad * 2, L.Unit * 55), V(-L.Pad * 2, -L.Unit * 57));
            leadsScroll.content.GetComponent<VerticalLayoutGroup>().spacing = L.Unit;
            var leadsRt = leadsScroll.content;

            // ---- 가설 (단서 조합의 결과). 조합 페이즈가 끝나면 잠긴다 — 열람만 된다. ----
            var sideDivider2 = Img("Divider2", clueRt, P.Rule);
            Anchor(sideDivider2.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 81), V(-L.Pad * 2, -L.Unit * 81 + 2f));
            sideDivider2.raycastTarget = false;
            UiSkin.Divider(sideDivider2);

            var hypTitle = Text("HypothesesTitle", clueRt, "Hypotheses", 28f, P.Ink, TextAlignmentOptions.Left);
            hypTitle.fontStyle = FontStyles.Bold;
            Anchor(hypTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 87), V(-L.Pad * 2, -L.Unit * 82));
            var hypSub = Text("HypothesesSub", clueRt, "가설", T.Caption, P.InkSoft, TextAlignmentOptions.Left);
            Anchor(hypSub.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2 + 176f, -L.Unit * 86.5f), V(-L.Pad * 2, -L.Unit * 83));

            var hypScroll = BuildScroll("HypothesesScroll", clueRt, V(L.Pad * 2, L.Unit * 25), V(-L.Pad * 2, -L.Unit * 88));
            hypScroll.content.GetComponent<VerticalLayoutGroup>().spacing = L.Unit;
            var hypRt = hypScroll.content;
            // UI 스킨: 목록 제목 왼쪽 아이콘(봉투 · 눈 · 만년필) — 제목과 부제를 오른쪽으로 민다.
            ListIcon(clueRt, _art.listIconEvidence, evidenceTitle, evidenceSub);
            ListIcon(clueRt, _art.listIconLeads, leadsTitle, leadsSub);
            ListIcon(clueRt, _art.listIconHypotheses, hypTitle, hypSub);

            var hypEmpty = Text("HypothesesEmpty", clueRt, "아직 세운 가설이 없다", T.Caption, P.InkSoft, TextAlignmentOptions.TopLeft);
            Anchor(hypEmpty.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2 + L.Unit, -L.Unit * 92), V(-L.Pad * 2, -L.Unit * 88));

            var clueHint = Text("Hint", clueRt, "칸을 누르면 열람", T.Caption, P.InkSoft, TextAlignmentOptions.Left);
            Anchor(clueHint.rectTransform, V(0, 0), V(1, 0), V(L.Pad * 2, L.Unit * 15), V(-L.Pad * 2, L.Unit * 18));
            clueHint.gameObject.SetActive(false);   // 2026-12-04 제작자: 잘 안 보이는 임시 안내 글자 지움

            // 심문 Tip (2026-12-04 제작자) — 우측 아래 아이콘 위의 작은 안내. 심문 페이즈(1차 · 2차)에서만 보인다.
            // 글은 챕터 에셋의 '심문 Tip' 칸(ChapterHud 가 넣는다). 자리 · 크기는 UI 편집기(SidePanel › InterrogationTip).
            var tipGo = UI("InterrogationTip", clueRt);
            var tipRt = tipGo.GetComponent<RectTransform>();
            Anchor(tipRt, V(0, 0), V(1, 0), V(L.Pad * 2, L.Gutter + 108f), V(-L.Pad * 2, L.Gutter + 156f));
            tipGo.AddComponent<CanvasGroup>();
            {
                var notInterrogation = new List<GamePhase>();
                foreach (GamePhase p in System.Enum.GetValues(typeof(GamePhase)))
                    if (p != GamePhase.Interrogation1 && p != GamePhase.Interrogation2) notInterrogation.Add(p);
                tipGo.AddComponent<ScreenFrameView>().Set("hiddenIn", notInterrogation);
            }
            var tipBack = Img("Back", tipRt, new Color(0f, 0f, 0f, 0.38f));
            Stretch(tipBack.rectTransform);
            tipBack.sprite = _uiSprite; tipBack.type = Image.Type.Sliced;
            tipBack.raycastTarget = false;
            var tipHead = Text("Head", tipRt, "Tip", 17f, P.Brass, TextAlignmentOptions.MidlineLeft);
            tipHead.fontStyle = FontStyles.Bold;
            tipHead.raycastTarget = false;
            Anchor(tipHead.rectTransform, V(0, 0), V(0, 1), V(12f, 0f), V(52f, 0f));
            var tipText = Text("Text", tipRt, "", 15f, new Color32(0xE6, 0xDC, 0xC8, 0xFF), TextAlignmentOptions.MidlineLeft);
            tipText.textWrappingMode = TextWrappingModes.Normal;
            tipText.lineSpacing = -6f;
            tipText.raycastTarget = false;
            Anchor(tipText.rectTransform, V(0, 0), V(1, 1), V(56f, 2f), V(-10f, -2f));

            // 기능 아이콘 — 기록(돋보기 자리) · 설정(톱니 자리). 아이콘 소스가 오면 글자를 그림으로 바꾼다.
            var sideLogBtn = PlainButton("LogButton", clueRt, "기록", T.Caption);
            Anchor(sideLogBtn.Item1, V(0, 0), V(0, 0), V(L.Pad * 2, L.Gutter), V(L.Pad * 2 + 72f, L.Gutter + 100f));   // 2026-12-03 아이콘 크게(수첩 그림 세로형)
            var sideSettingsBtn = PlainButton("SettingsButton", clueRt, "설정", T.Caption);
            // 2026-12-04 제작자: 우측 패널이 뜨는 화면의 설정은 여기(우측 아래) — 모서리 톱니는 패널 뒤로 빠진다.
            Anchor(sideSettingsBtn.Item1, V(1, 0), V(1, 0), V(-L.Pad * 2 - 88f, L.Gutter), V(-L.Pad * 2, L.Gutter + 88f));
            ArtIcon(sideLogBtn, _art.iconRecord);
            ArtIcon(sideSettingsBtn, _art.iconSettings);

            // 배속 아이콘 (2026-12-13 QA) — 심문에서만, 톱니 왼쪽. 누르면 배속이 켜진 채로 유지된다.
            var ffBtn = PlainButton("FastForwardButton", clueRt, "▶▶", T.Caption);
            Anchor(ffBtn.Item1, V(1, 0), V(1, 0), V(-L.Pad * 2 - 88f - 16f - 88f, L.Gutter), V(-L.Pad * 2 - 88f - 16f, L.Gutter + 88f));
            ffBtn.Item1.gameObject.AddComponent<CanvasGroup>();
            {
                var notInterrogation = new List<GamePhase>();
                foreach (GamePhase p in System.Enum.GetValues(typeof(GamePhase)))
                    if (p != GamePhase.Interrogation1 && p != GamePhase.Interrogation2
                        && p != GamePhase.SuspectSelect) notInterrogation.Add(p);   // 2026-12-16 제작자: 인물 선택 전 대화에서도
                ffBtn.Item1.gameObject.AddComponent<ScreenFrameView>().Set("hiddenIn", notInterrogation).Set("clickable", true);
            }
            Image ffIcon = null;
            TMP_Text ffRate = null;
            {
                var ffImg = ffBtn.Item1.GetComponent<Image>();
                if (_art.skipIconOff != null)
                {
                    // 그림 아이콘(▶▶)은 단추 안쪽 위에, 배속 글자(×3)는 아래에.
                    ffImg.sprite = null; ffImg.color = new Color(0f, 0f, 0f, 0f);
                    ffBtn.Item1.Find("Label").gameObject.SetActive(false);
                    ffIcon = Img("Icon", ffBtn.Item1, Color.white);
                    ffIcon.sprite = _art.skipIconOff; ffIcon.preserveAspect = true; ffIcon.raycastTarget = false;
                    Anchor(ffIcon.rectTransform, V(0, 0), V(1, 1), V(10f, 30f), V(-10f, -8f));
                }
                ffRate = Text("Rate", ffBtn.Item1, "×3", 17f, new Color32(0xB9, 0x9A, 0x5A, 0xFF), TextAlignmentOptions.Center);
                ffRate.raycastTarget = false;
                Anchor(ffRate.rectTransform, V(0, 0), V(1, 0), V(0f, 2f), V(0f, 28f));
            }

            var clueTrayView = cluePanel.gameObject.AddComponent<ClueTrayView>();
            clueTrayView.Set("container", gridRt)
                        .Set("slotPrefab", cluePrefab)
                        .Set("leadsContainer", leadsRt)
                        .Set("leadPrefab", leadPrefab)
                        .Set("hypothesesContainer", hypRt)
                        .Set("hypothesisPrefab", hypothesisPrefab)
                        .Set("hypothesesEmpty", hypEmpty.gameObject);

            // ---- 아래: 주인공의 수첩 (항상 보임) ----
            // 주인공의 말 · 속마음 · 지문. 스케치의 수첩 자리 — 좌측 손과 스프링은 아트 대기.
            var dialoguePanel = Img("DialoguePanel", root, P.PanelSunk);
            var dlgRt = dialoguePanel.rectTransform;
            // 2026-12-03 제작자: 아래 테두리 장식(왼쪽 끝 ~ 340)과 우측 패널(1344~) 사이 가운데로.
            // 일반 대화(시네마틱 대사창)와는 따로 놓인다 — UI 편집기에서 각각 옮길 수 있다.
            // 오른쪽 끝은 우측 패널 왼쪽 24px 앞에 붙인다 — 화면 비율이 달라도 패널과 겹치지 않게.
            Anchor(dlgRt, V(0, 0), V(1, 0), V(NotebookLeft, NotebookBottom), V(L.ClueLeft - 24f, NotebookBottom + 224f));
            var dlgGroup = dialoguePanel.gameObject.AddComponent<CanvasGroup>();

            var notebookEdge = Img("NotebookEdge", dlgRt, P.Rule);
            Anchor(notebookEdge.rectTransform, V(0, 0), V(0, 1), V(0, 0), V(L.Unit * 3, 0));
            notebookEdge.raycastTarget = false;
            var notebookTag = Text("Tag", dlgRt, "수첩 (아트 대기)", T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.TopRight);
            Anchor(notebookTag.rectTransform, V(1, 1), V(1, 1), V(-200f, -28f), V(-L.Unit * 2, -L.Unit));
            Art(dialoguePanel, _art.notebook, false, false, notebookTag, notebookEdge);
            // 2026-10-24 제작자: 아래 대사창은 불투명도 80% — 뒤 배경이 살짝 비친다.
            // 수첩 그림(밝은 종이)은 비치면 글이 흐려져 거의 불투명하게.
            { var c = dialoguePanel.color; c.a = _art.notebook != null ? 0.97f : DialogueBoxAlpha; dialoguePanel.color = c; }

            // UI 스킨: 수첩 그림(밝은 종이)이 들어오면 글자를 어두운 잉크색으로.
            var notebookPaper = _art.notebook != null;
            var paperInkColor = new Color32(0x2B, 0x23, 0x1B, 0xFF);
            var speaker = Text("Speaker", dlgRt, "", T.Choice, notebookPaper ? (Color)new Color32(0x6B, 0x2A, 0x22, 0xFF) : P.Brass, TextAlignmentOptions.Left);
            Anchor(speaker.rectTransform, V(0, 1), V(0.5f, 1), V(L.Unit * 6, -L.Unit * 7), V(0, -L.Unit * 3));

            var direction = Text("StageDirection", dlgRt, "", T.Caption, notebookPaper ? (Color)new Color32(0x6A, 0x5E, 0x50, 0xFF) : P.InkSoft, TextAlignmentOptions.Left);
            direction.fontStyle = FontStyles.Italic;
            Anchor(direction.rectTransform, V(0, 1), V(1, 1), V(L.Unit * 6, -L.Unit * 11), V(-L.Unit * 4, -L.Unit * 7));

            // 본문만 raycastTarget 을 켠다 — 밑줄 구간을 클릭해야 하기 때문이다.
            var body = Text("Body", dlgRt, "", T.Body, notebookPaper ? (Color)paperInkColor : P.Ink, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 16f;
            body.raycastTarget = true;
            AutoShrink(body);   // 2026-12-13 QA: 긴 대사가 칸을 넘치지 않게 글자를 조금 줄인다
            Anchor(body.rectTransform, V(0, 0), V(1, 1), V(L.Unit * 6, L.Unit * 5), V(-L.Unit * 4, -L.Unit * 12));

            var advance = Text("AdvanceIndicator", dlgRt, "▼", T.Caption, notebookPaper ? (Color)new Color32(0x6B, 0x2A, 0x22, 0xFF) : P.Brass, TextAlignmentOptions.Right);
            Anchor(advance.rectTransform, V(1, 0), V(1, 0), V(-L.Unit * 8, L.Unit * 2), V(-L.Unit * 3, L.Unit * 5));
            ArrowSkin(advance, 18f);

            // ---- 위: 상대의 말풍선 (심문·조합에서만 쓰인다) ----
            // 무대 위 인물의 머리 옆. 밝은 판에 어두운 글자 — 아래 수첩과 반대 명암이라 누가 말하는지 색으로 갈린다.
            var bubbleRoot = UI("SpeechBubble", root);
            var bubbleRt = bubbleRoot.GetComponent<RectTransform>();
            Anchor(bubbleRt, V(0, 1), V(0, 1), V(L.Gutter + 560f, -L.Gutter - 208f), V(L.Gutter + 1208f, -L.Gutter - 8f));
            var bubbleGroup = bubbleRoot.AddComponent<CanvasGroup>();

            var bubbleBg = Img("Panel", bubbleRt, new Color32(0xE8, 0xE1, 0xD2, 0xFF));
            Stretch(bubbleBg.rectTransform);
            bubbleBg.sprite = _uiSprite; bubbleBg.type = Image.Type.Sliced;
            var bubbleTail = Img("Tail", bubbleRt, new Color32(0xE8, 0xE1, 0xD2, 0xFF));
            Anchor(bubbleTail.rectTransform, V(0, 0), V(0, 0), V(72f, -20f), V(112f, 20f));
            bubbleTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            bubbleTail.raycastTarget = false;
            Art(bubbleBg, _art.speechBubble);
            if (Art(bubbleTail, _art.bubbleTail)) bubbleTail.rectTransform.localRotation = Quaternion.identity;
            // 2026-12-16 제작자: 꼬리가 말풍선과 맞지 않는 경우가 많아 꼬리는 쓰지 않는다(오브젝트는 남겨 두고 꺼 둔다).
            bubbleTail.gameObject.SetActive(false);
            bubbleRoot.AddComponent<DialogueClickRelay>();
            // 감정별 말풍선(일반 / 짜증 / 불안 / 기쁨) — 대사 줄의 '말풍선' 칸(자동이면 표정)을 따라 바뀐다.
            if (_art.speechBubble != null)
                bubbleRoot.AddComponent<BubbleStyleView>()
                    .Set("panel", bubbleBg).Set("tail", bubbleTail)
                    .Set("normal", _art.speechBubble).Set("angry", _art.speechBubbleAngry)
                    .Set("anxious", _art.speechBubbleAnxious).Set("joy", _art.speechBubbleJoy)
                    .Set("tailNormal", _art.bubbleTail).Set("tailAngry", _art.bubbleTailAngry)
                    .Set("tailAnxious", _art.bubbleTailAnxious).Set("tailJoy", _art.bubbleTailJoy);

            var bubbleInk = new Color32(0x1E, 0x1B, 0x16, 0xFF);
            var bubbleSpeaker = Text("Speaker", bubbleRt, "", T.Caption, new Color32(0x6B, 0x5A, 0x2A, 0xFF), TextAlignmentOptions.Left);
            Spaced(bubbleSpeaker);
            Anchor(bubbleSpeaker.rectTransform, V(0, 1), V(0.5f, 1), V(L.Pad, -L.Unit * 6), V(0, -L.Unit * 2));

            var bubbleBody = Text("Body", bubbleRt, "", T.Body, bubbleInk, TextAlignmentOptions.TopLeft);
            bubbleBody.textWrappingMode = TextWrappingModes.Normal;
            bubbleBody.lineSpacing = 14f;
            bubbleBody.raycastTarget = true;
            AutoShrink(bubbleBody);
            Anchor(bubbleBody.rectTransform, V(0, 0), V(1, 1), V(L.Pad, L.Unit * 6), V(-L.Pad, -L.Unit * 7));

            var bubbleDirection = Text("StageDirection", bubbleRt, "", T.Caption, new Color32(0x6B, 0x66, 0x5C, 0xFF), TextAlignmentOptions.Left);
            bubbleDirection.fontStyle = FontStyles.Italic;
            Anchor(bubbleDirection.rectTransform, V(0, 0), V(1, 0), V(L.Pad, L.Unit * 2), V(-L.Unit * 10, L.Unit * 6));
            if (_art.speechBubble != null)
            {
                // 감정 말풍선은 가장자리(가시 · 물결)가 안쪽으로 들어와 글자 여백을 넓힌다.
                Anchor(bubbleSpeaker.rectTransform, V(0, 1), V(0.5f, 1), V(56f, -L.Unit * 6), V(0, -L.Unit * 2));
                Anchor(bubbleBody.rectTransform, V(0, 0), V(1, 1), V(64f, L.Unit * 6), V(-64f, -L.Unit * 7));
                Anchor(bubbleDirection.rectTransform, V(0, 0), V(1, 0), V(64f, L.Unit * 2), V(-L.Unit * 12, L.Unit * 6));
            }

            var bubbleAdvance = Text("AdvanceIndicator", bubbleRt, "▼", T.Caption, new Color32(0x6B, 0x5A, 0x2A, 0xFF), TextAlignmentOptions.Right);
            Anchor(bubbleAdvance.rectTransform, V(1, 0), V(1, 0), V(-L.Unit * 8, L.Unit * 2), V(-L.Unit * 3, L.Unit * 5));
            ArrowSkin(bubbleAdvance, 18f);

            // ---- 시네마틱 대사창 (평범한 대화 구간: 사건 이전 · 컷씬 · 인트로) ----
            // 2026-09-22 레퍼런스: 배경 전체 위에 아래 어두운 그라데이션, 색 붓자국 이름표 + 역할 캡션, 본문.
            // 화면 아무 곳이나 눌러 넘기고, 길게 누르면 SKIP.
            var cineRoot = UI("CinematicDialogue", root);
            var cineRt = cineRoot.GetComponent<RectTransform>();
            Stretch(cineRt);
            var cineGroup = cineRoot.AddComponent<CanvasGroup>();

            var cineCatcher = Img("ClickCatcher", cineRt, new Color(0f, 0f, 0f, 0f));
            Stretch(cineCatcher.rectTransform);
            cineCatcher.raycastTarget = true;
            cineCatcher.gameObject.AddComponent<DialogueClickRelay>();

            // 아래 그라데이션은 따로 떼어 둔다(2026-12-03 제작자) — 층 순서: 배경 > 그라데이션 > 화면 테두리 > 글자 · UI.
            // 대사창이 보일 때만 같이 보인다(FollowAlpha).
            var cineGradRoot = UI("CinematicGradient", root);
            Stretch(cineGradRoot.GetComponent<RectTransform>());
            cineGradRoot.AddComponent<CanvasGroup>();
            cineGradRoot.AddComponent<FollowAlpha>().Set("source", cineGroup);
            var cineGradient = Img("Gradient", cineGradRoot.transform, Color.white);
            Anchor(cineGradient.rectTransform, V(0, 0), V(1, 0), V(0, 0), V(0, CineGradientHeight));
            cineGradient.sprite = _art.bottomGradient != null ? _art.bottomGradient : EnsureGradientSprite();
            cineGradient.type = Image.Type.Simple;
            cineGradient.raycastTarget = false;

            // 이름표 — 붓자국 판 위에 이름(굵게) + "_ 역할". 글자 길이에 맞춰 판이 늘어난다.
            var cineTag = Img("NameTag", cineRt, new Color32(0x3F, 0x8A, 0x4E, 0xFF));
            var cineTagRt = cineTag.rectTransform;
            cineTagRt.anchorMin = V(0, 0); cineTagRt.anchorMax = V(0, 0); cineTagRt.pivot = V(0, 0);
            cineTagRt.anchoredPosition = V(CineTextLeft - 82f, 236f);   // 2026-12-04 글 자리 가장자리보다 살짝 왼쪽 (예전 104, 268). 2026-12-16 여백을 넓힌 만큼 왼쪽으로 — 이름 글자 자리는 그대로
            cineTagRt.sizeDelta = V(320f, 64f);
            cineTag.sprite = EnsureBrushSprite(); cineTag.type = Image.Type.Sliced;   // 아트 세트에 붓자국이 없으면 만들어 둔 흰 붓자국
            cineTag.raycastTarget = false;
            Art(cineTag, _art.nameTagBrush, false, keepColor: true);   // 흰 붓자국이 화자 색으로 물든다
            var cineTagLayout = cineTag.gameObject.AddComponent<HorizontalLayoutGroup>();
            cineTagLayout.padding = new RectOffset(54, 62, 0, 0);   // 2026-12-16 제작자: 좌우 여백을 넓게 (예전 28, 36) — 이름표 › Horizontal Layout Group › Padding
            cineTagLayout.spacing = 14f;
            cineTagLayout.childAlignment = TextAnchor.MiddleLeft;
            cineTagLayout.childControlWidth = true;
            cineTagLayout.childControlHeight = true;
            cineTagLayout.childForceExpandWidth = false;
            cineTagLayout.childForceExpandHeight = true;
            var cineTagFit = cineTag.gameObject.AddComponent<ContentSizeFitter>();
            cineTagFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            var cineSpeaker = Text("Name", cineTagRt, "", 38f, Color.white, TextAlignmentOptions.Left);
            cineSpeaker.fontStyle = FontStyles.Bold;
            var cineRole = Text("Role", cineTagRt, "", T.Caption + 2f, new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Left);

            var cineDirection = Text("StageDirection", cineRt, "", T.Caption, new Color32(0xB8, 0xB4, 0xAA, 0xFF), TextAlignmentOptions.Left);
            cineDirection.fontStyle = FontStyles.Italic;
            Anchor(cineDirection.rectTransform, V(0, 0), V(1, 0), V(CineTextLeft, 200f), V(-CineTextRight, 230f));

            var cineBody = Text("Body", cineRt, "", T.Body + 2f, Color.white, TextAlignmentOptions.TopLeft);
            cineBody.textWrappingMode = TextWrappingModes.Normal;
            cineBody.lineSpacing = 18f;
            cineBody.raycastTarget = true;
            AutoShrink(cineBody);
            Anchor(cineBody.rectTransform, V(0, 0), V(1, 0), V(CineTextLeft, 70f), V(-CineTextRight, 200f));

            var cineAdvance = Text("AdvanceIndicator", cineRt, "▼", T.Caption, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Right);
            Anchor(cineAdvance.rectTransform, V(1, 0), V(1, 0), V(-CineTextRight + 8f, 70f), V(-CineTextRight + 56f, 94f));
            ArrowSkin(cineAdvance, 22f);

            var presenter = dialoguePanel.gameObject.AddComponent<DialoguePresenter>();
            // 2026-11-30 제작자: 수첩 대사창 뒤로 주인공 손이 비쳐 보이게 — 판을 조금 어둡고 옅게, 속마음 줄은 더 옅게.
            dialoguePanel.gameObject.AddComponent<SpeechBoxTint>()
                .Set("dialogue", presenter)
                .Set("tint", _art.speechBoxTint)
                .Set("alpha", _art.speechBoxAlpha)
                .Set("innerAlpha", _art.speechBoxInnerAlpha)
                .Set("innerSprite", _art.notebookInner);
            presenter.Set("root", dlgGroup)
                     .Set("speakerLabel", speaker)
                     .Set("bodyLabel", body)
                     .Set("stageDirectionLabel", direction)
                     .Set("advanceIndicator", advance.gameObject)
                     .Set("uiCamera", (Camera)null)
                     .Set("bubbleRoot", bubbleGroup)
                     .Set("bubbleSpeakerLabel", bubbleSpeaker)
                     .Set("bubbleBodyLabel", bubbleBody)
                     .Set("bubbleDirectionLabel", bubbleDirection)
                     .Set("bubbleAdvanceIndicator", bubbleAdvance.gameObject)
                     .Set("cinematicRoot", cineGroup)
                     .Set("cinematicSpeakerLabel", cineSpeaker)
                     .Set("cinematicRoleLabel", cineRole)
                     .Set("cinematicStroke", cineTag)
                     .Set("cinematicBodyLabel", cineBody)
                     .Set("cinematicDirectionLabel", cineDirection)
                     .Set("cinematicAdvanceIndicator", cineAdvance.gameObject);
            bubbleRoot.GetComponent<DialogueClickRelay>().Set("target", presenter);
            cineCatcher.GetComponent<DialogueClickRelay>().Set("target", presenter);
            // 2026-12-13 제작자: 본문 글 칸(밑줄 구간을 누르려고 클릭을 받는다)이 화면 클릭을 삼켜, 대사창 아래쪽을 눌러도 넘어가지 않았다.
            // 본문을 누른 것도 대사창으로 넘긴다 — 밑줄 구간이면 수집, 아니면 넘기기.
            cineBody.gameObject.AddComponent<DialogueClickRelay>().Set("target", presenter);
            // 수집할 수 있는 구간의 글자가 물결치듯 통통 튄다 (2026-12-13 QA).
            dialoguePanel.gameObject.AddComponent<LinkBounce>()
                .Set("labels", new List<TMP_Text> { body, bubbleBody, cineBody });

            // ---- 하단 상태 줄 ----
            var status = Text("StatusLabel", root, "", T.Caption, P.InkSoft, TextAlignmentOptions.BottomLeft);
            Anchor(status.rectTransform, V(0, 0), V(0, 0), V(L.Gutter + 40f, L.Unit * 31), V(L.Gutter + 1064f, L.Unit * 34));

            // ======================================================= 수집 화면

            var collectScreen = UI("Screen_Collection", root);
            var collectRt = collectScreen.GetComponent<RectTransform>();
            Anchor(collectRt, V(0, 0), V(1, 1), V(L.Gutter, L.BandBottom), V(L.ClueLeft - L.Gap, L.BandTop));

            // 창밖 풍경 (2026-12-16 제작자 Phase2_BG_ — 창이 투명한 수집 배경) — 심문과 반대 방향으로 흐른다.
            var collectOutsideSprite = _art.collectionOutside != null ? _art.collectionOutside : _art.interrogationOutside;
            var collectOutside = collectOutsideSprite != null
                ? BuildOutside("Outside", collectRt, collectOutsideSprite, CollectOutsideSplit, OutsideSpeed, -OutsideSpeed)
                : null;

            var stage = Img("Stage", collectRt, new Color32(0x1E, 0x22, 0x27, 0xFF));
            Stretch(stage.rectTransform);
            stage.raycastTarget = false;
            var stageHasArt = Art(stage, _art.collectionStage, _art.collectionStagePlace);
            if (collectOutside != null) collectOutside.gameObject.AddComponent<FollowRect>().Set("target", stage.rectTransform);
            if (stageHasArt)
            {
                // 무대 그림은 비율을 지킨 채 영역을 꽉 덮는다(넘치는 위아래는 잘림). 핫스팟은 그림 위의 비율 자리라 그림과 함께 움직인다.
                collectScreen.AddComponent<RectMask2D>();
                var stageFit = stage.gameObject.AddComponent<AspectRatioFitter>();
                stageFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                var sr = _art.collectionStage.rect;
                stageFit.aspectRatio = sr.height > 0f ? sr.width / sr.height : 16f / 9f;
            }

            var stageHint = Text("Hint", stage.rectTransform,
                "객실 테이블  —  살펴볼 곳을 눌러 보세요", T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF),
                TextAlignmentOptions.Center);
            Anchor(stageHint.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
            if (stageHasArt) stageHint.gameObject.SetActive(false);

            // 고양이는 클릭 대상이 아니라 무대 위 인물이다. 그 아래로 비죽 나온 것만 핫스팟.
            var stageCat = Img("Cat_Placeholder", stage.rectTransform, new Color32(0x24, 0x29, 0x2F, 0xFF));
            Anchor(stageCat.rectTransform, V(0.56f, 0.50f), V(0.86f, 0.84f), Vector2.zero, Vector2.zero);
            stageCat.raycastTarget = false;
            var stageCatTag = Text("Label", stageCat.rectTransform, "검은 고양이\n(아트 대기)", T.Caption,
                new Color32(0x5A, 0x61, 0x69, 0xFF), TextAlignmentOptions.Center);
            Stretch(stageCatTag.rectTransform);
            if (!Art(stageCat, _art.catStage, _art.catStagePlace, false, stageCatTag) && stageHasArt) stageCat.gameObject.SetActive(false);

            // 핫스팟 여섯 개. 일반/특수의 겉모습은 완전히 같아야 한다.
            // 〈시스템 기획〉: 리본 · 커피잔 · 언듯 보이는 무언가(특수) / 신문 · 타자기 · 객실 정보(일반)
            // 무대 그림(Backgrounds/수집.png, 2026-10-24)이 있으면 그 그림 속 물건 자리. 비율 = 그림 폭 · 높이 기준, 아래가 0.
            var hotspotRects = stageHasArt ? new (string id, float x0, float y0, float x1, float y1)[]
            {
                ("OBJ_TYPEWRITER", 0.152f, 0.270f, 0.220f, 0.395f),   // 테이블 왼쪽 검은 타자기 가방
                ("OBJ_COFFEE",     0.222f, 0.274f, 0.276f, 0.334f),   // 쓰러진 잔과 받침
                ("OBJ_NEWSPAPER",  0.280f, 0.250f, 0.370f, 0.316f),   // 잔 옆 신문 · 서류
                ("OBJ_GLIMPSE",    0.396f, 0.268f, 0.472f, 0.302f),   // 고양이 아래로 비죽 나온 것
                ("OBJ_RIBBON",     0.484f, 0.244f, 0.540f, 0.306f),   // 테이블 오른쪽 붉은 리본
                ("OBJ_ROOMINFO",   0.596f, 0.616f, 0.676f, 0.690f)    // 문 위 객실 번호판 <3>
            } : new (string id, float x0, float y0, float x1, float y1)[]
            {
                ("OBJ_NEWSPAPER",  0.05f, 0.14f, 0.34f, 0.44f),
                ("OBJ_COFFEE",     0.38f, 0.26f, 0.53f, 0.52f),
                ("OBJ_TYPEWRITER", 0.58f, 0.10f, 0.88f, 0.40f),
                ("OBJ_RIBBON",     0.20f, 0.52f, 0.40f, 0.68f),
                ("OBJ_ROOMINFO",   0.90f, 0.56f, 0.99f, 0.86f),   // 벽의 객실 안내판
                ("OBJ_GLIMPSE",    0.50f, 0.46f, 0.60f, 0.56f)    // 고양이 아래로 비죽 나온 부분
            };

            var sceneObjects = new List<InteractableObject>();
            foreach (var h in hotspotRects)
            {
                var def = AssetDatabase.LoadAssetAtPath<InteractableDefinition>(
                    $"{DataRoot}/Objects/Obj_{h.id}.asset");
                if (def == null) continue;

                var spot = Img("Hotspot_" + h.id, stage.rectTransform, new Color32(0x2E, 0x34, 0x3B, 0xFF));
                Anchor(spot.rectTransform, V(h.x0, h.y0), V(h.x1, h.y1), Vector2.zero, Vector2.zero);
                spot.sprite = _uiSprite; spot.type = Image.Type.Sliced;

                var spotLabel = Text("Label", spot.rectTransform, def.HoverLabel, T.Caption,
                    new Color32(0x6E, 0x74, 0x7B, 0xFF), TextAlignmentOptions.Center);
                spotLabel.textWrappingMode = TextWrappingModes.Normal;
                Stretch(spotLabel.rectTransform);

                // 진짜 무대 그림이 있으면 색 판은 투명해지고, 마우스 오버 테두리만 남는다.
                if (stageHasArt) { spot.color = new Color(0f, 0f, 0f, 0f); spotLabel.gameObject.SetActive(false); }

                var outline = spot.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.97f, 0.88f, 0.55f);
                outline.effectDistance = new Vector2(3f, -3f);
                outline.enabled = false;

                // 예비 표시(2026-10-24 제작자): 물건 자리를 늘 보이게 하는 테두리 + 옅은 색 판.
                // 나중에 물건 일러스트를 따로 올려 스트로크로 강조하면 Marker 를 끄거나 지운다. 일반/특수 모두 같은 모양.
                var marker = Img("Marker", spot.rectTransform, new Color(1f, 0.82f, 0.45f, 0.85f));
                Anchor(marker.rectTransform, V(0, 0), V(1, 1), V(-HotspotMarkerPad, -HotspotMarkerPad), V(HotspotMarkerPad, HotspotMarkerPad));
                marker.sprite = _art.hotspotFrame != null ? _art.hotspotFrame
                    : EnsureGeneratedSprite("HotspotFrame.png", 32, 32, HotspotFrameAlpha, new Vector4(10, 10, 10, 10));
                marker.type = Image.Type.Sliced;
                marker.raycastTarget = false;

                var interactable = spot.gameObject.AddComponent<InteractableObject>();
                interactable.Set("definition", def)
                            .Set("outline", outline)
                            .Set("hitArea", spot)
                            .Set("marker", marker);
                sceneObjects.Add(interactable);
            }

            var progressLabel = Text("Progress", collectRt, "", T.Caption, P.InkSoft, TextAlignmentOptions.BottomLeft);
            Anchor(progressLabel.rectTransform, V(0, 0), V(0.5f, 0), V(L.Unit, L.Unit), V(0, L.Unit * 5));
            if (_art.progressPlate != null)
            {
                // UI 스킨: '살펴본 곳' 판 — 왼쪽 사각 자리에 눈 아이콘, 글자는 그 오른쪽.
                var plate = Img("ProgressPlate", collectRt, Color.white);
                plate.sprite = _art.progressPlate; plate.type = Image.Type.Sliced; plate.raycastTarget = false;
                Anchor(plate.rectTransform, V(0, 0), V(0, 0), V(L.Unit * 2, L.Unit * 2), V(L.Unit * 2 + 280f, L.Unit * 2 + 52f));
                if (_art.listIconLeads != null)
                {
                    var eye = Img("Icon", plate.rectTransform, Color.white);
                    eye.sprite = _art.listIconLeads; eye.preserveAspect = true; eye.raycastTarget = false;
                    Anchor(eye.rectTransform, V(0, 0.5f), V(0, 0.5f), V(10f, -12f), V(46f, 12f));
                }
                progressLabel.transform.SetParent(plate.rectTransform, false);
                progressLabel.alignment = TextAlignmentOptions.MidlineLeft;
                progressLabel.fontSize = T.Choice;
                progressLabel.color = P.Ink;
                Anchor(progressLabel.rectTransform, V(0, 0), V(1, 1), V(64f, 0f), V(-12f, 0f));
            }

            var goInterrogate = PlainButton("StartInterrogation", collectRt, "심문 시작", T.Choice);
            Anchor(goInterrogate.Item1, V(1, 0), V(1, 0), V(-L.Unit * 26, L.Unit), V(-L.Unit, L.Unit * 7));

            // ======================================================= 심문 화면
            // 주 영역(좌측 2/3) 전체. 선택지는 좌측, 인물은 가운데, 말풍선은 위, 수첩은 아래.

            var interrogateScreen = UI("Screen_Interrogation", root);
            var interRt = interrogateScreen.GetComponent<RectTransform>();
            Anchor(interRt, V(0, 0), V(1, 1), V(L.Gutter, L.Gutter), V(L.MainRight, -L.Gutter));

            // 무대 묶음 (2026-12-04) — 창밖 · 배경 · 인물 · 테이블. 고양이 심문 때 통째로 고양이 쪽으로 키우고 옮긴다(InterrogationCamera).
            // 주인공 손 · 선택지 · 말풍선은 묶음 밖이라 그대로다.
            var interStageRt = UI("Stage", interRt).GetComponent<RectTransform>();
            Stretch(interStageRt);

            // 창밖 풍경 (2026-12-03 제작자 Phase3_OutBG) — 배경 뒤에서 옆으로 흘러간다. 배경(Backdrop)의 자리 · 크기를 늘 따라간다.
            // 2026-12-16 제작자: 인물 기준 왼쪽 창은 반대로 흐른다 · 1.6배 빠르게.
            RectTransform interOutside = null;
            if (_art.interrogationOutside != null)
                interOutside = BuildOutside("Outside", interStageRt, _art.interrogationOutside, InterOutsideSplit,
                    -OutsideSpeed, OutsideSpeed);

            var interBg = Img("Backdrop", interStageRt, new Color32(0x1E, 0x22, 0x27, 0xFF));
            Stretch(interBg.rectTransform);
            interBg.raycastTarget = false;
            if (interOutside != null) interOutside.gameObject.AddComponent<FollowRect>().Set("target", interBg.rectTransform);
            var interTag = Text("Tag", interBg.rectTransform, "객실  —  게임플레이 배경 (아트 대기)",
                T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.Bottom);
            Anchor(interTag.rectTransform, V(0.4f, 0), V(0.9f, 0), V(0, L.Unit * 31), V(0, L.Unit * 34));
            Art(interBg, _art.interrogationRoom != null ? _art.interrogationRoom : _art.StageOrRoom, _art.stageBackgroundPlace, false, interTag);

            // 캐릭터 — 가운데, 수첩이 아래를 살짝 덮는다.
            var characterGo = UI("Character_Sepi", interStageRt);
            var charRt = characterGo.GetComponent<RectTransform>();
            Anchor(charRt, V(0.5f, 0), V(0.5f, 0), V(-256f, L.Unit * 12), V(256f, 784f));

            var charImg = characterGo.AddComponent<Image>();
            charImg.color = new Color32(0x3A, 0x40, 0x48, 0xFF);
            var charGroup = characterGo.AddComponent<CanvasGroup>();
            var charOutline = characterGo.AddComponent<Outline>();
            charOutline.effectColor = P.Brass;
            charOutline.effectDistance = new Vector2(4f, -4f);
            charOutline.enabled = false;

            var charLabel = Text("Label", charRt, "세피\n(플레이스홀더)", T.Caption, P.InkSoft, TextAlignmentOptions.Center);
            Stretch(charLabel.rectTransform);

            MonoBehaviour characterView;
            if (UseLive2D)
            {
                // Live2D — 판은 투명하게 두고(클릭은 그대로 받는다) 그 위에 Live2D 그림을 띄운다.
                charImg.sprite = null;
                charImg.color = new Color(1f, 1f, 1f, 0f);
                charLabel.gameObject.SetActive(false);
                charOutline.enabled = false;
                var raw = Live2DOutput(charRt, Live2DInterrogationZoom, Live2DInterrogationSink);
                raw.raycastTarget = true;   // 보이는 몸 전체가 리액션 클릭 자리 — 눌림은 부모(Character_Sepi)의 클릭 판정으로 올라간다
                var rawOutline = raw.gameObject.AddComponent<Outline>();
                rawOutline.effectColor = P.Brass;
                rawOutline.effectDistance = new Vector2(4f, -4f);
                rawOutline.enabled = false;
                var cv = characterGo.AddComponent<CubismCharacterView>();
                cv.Set("characterId", "SEPI").Set("reactionOutline", rawOutline).Set("canvasGroup", charGroup);
                _live2DViews.Add(cv);
                characterView = cv;
            }
            else
            {
                var sepiHasArtStage = Art(charImg, _art.SepiOnStage, _art.sepiStagePlace, false, charLabel);
                var pv = characterGo.AddComponent<PlaceholderCharacterView>();
                pv.Set("characterId", "SEPI")
                  .Set("body", charImg)
                  .Set("reactionOutline", charOutline)
                  .Set("canvasGroup", charGroup)
                  .Set("hasArt", sepiHasArtStage)
                  .Set("defaultSprite", _art.SepiOnStage);
                if (sepiHasArtStage) pv.Set("expressions", BuildExpressionList(_art.sepiExpressions));
                characterView = pv;
            }
            var sepiHasArt = UseLive2D || _art.SepiOnStage != null;

            var clickTarget = characterGo.AddComponent<CharacterClickTarget>();

            // ---- 심문 오브젝트 — 인물·배경 위의 핫스팟. 한 번 고르면 꺼진다 (2026-10-11) ----
            // 고양이는 세피 오른쪽 테이블 위, 프로필 서류는 세피 앞 책상 위. 무대 그림이 오면 판은 투명해지고 테두리만 남는다.
            var interCat = Img("Cat_Placeholder", interStageRt, new Color32(0x24, 0x29, 0x2F, 0xFF));
            Anchor(interCat.rectTransform, V(0.70f, 0.28f), V(0.96f, 0.62f), Vector2.zero, Vector2.zero);
            interCat.raycastTarget = false;
            var interCatTag = Text("Label", interCat.rectTransform, "검은 고양이\n(아트 대기)", T.Caption,
                new Color32(0x5A, 0x61, 0x69, 0xFF), TextAlignmentOptions.Center);
            Stretch(interCatTag.rectTransform);
            var interStageHasArt = _art.StageOrRoom != null;
            var catHasArt = Art(interCat, _art.catStage, _art.catStagePlace, false, interCatTag);
            if (!catHasArt && interStageHasArt) interCat.gameObject.SetActive(false);

            // 테이블 앞면 (2026-12-03 제작자 Phase3_BG_2 — 고양이 · 서류 포함) — 세피 앞, 주인공 손 뒤. 배경을 따라간다.
            Image interTable = null;
            if (_art.interrogationTableFront != null)
            {
                interTable = Img("TableFront", interStageRt, Color.white);
                interTable.sprite = _art.interrogationTableFront;
                interTable.raycastTarget = false;
                interTable.gameObject.AddComponent<FollowRect>().Set("target", interBg.rectTransform);
                interCat.gameObject.SetActive(false);   // 고양이는 테이블 그림 안에 있다
            }

            // 2026-12-16 제작자: 고양이 없는 테이블(Phase3_BG_2_NC) 위에 고양이 Live2D 를 앉힌다.
            // 자리는 예전 테이블 그림(Phase3_BG_2) 속 고양이 자리(그림 1672×944 기준 x 721~1009, y 544~849)에 맞춘 비율.
            RectTransform interCatLive2D = null;
            CubismCharacterView interCatView = null;          // 고양이 심문의 캐릭터 뷰(정황 테두리 · 반응) — 2026-12-16
            CharacterClickTarget interCatClick = null;
            if (interTable != null && UseCatLive2D)
            {
                interCatLive2D = UI("Cat_Live2D", interTable.rectTransform).GetComponent<RectTransform>();
                interCatLive2D.SetAsFirstSibling();   // 테이블 위, 핫스팟 아래
                Anchor(interCatLive2D, V(0.3745f, 0.0105f), V(0.6778f, 0.542f), Vector2.zero, Vector2.zero);
                var catRaw = CatLive2DOutput(interCatLive2D, 1f, 0f);
                catRaw.raycastTarget = true;   // 고양이를 눌러 정황을 집는다
                // 정황을 집을 수 있을 때 세피처럼 테두리가 켜진다.
                var catRawOutline = catRaw.gameObject.AddComponent<Outline>();
                catRawOutline.effectColor = P.Brass;
                catRawOutline.effectDistance = new Vector2(4f, -4f);
                catRawOutline.enabled = false;
                var catSlotGroup = interCatLive2D.gameObject.AddComponent<CanvasGroup>();
                interCatView = interCatLive2D.gameObject.AddComponent<CubismCharacterView>();
                interCatView.Set("characterId", "CAT").Set("reactionOutline", catRawOutline).Set("canvasGroup", catSlotGroup);
                _catLive2DViews.Add(interCatView);
                interCatClick = interCatLive2D.gameObject.AddComponent<CharacterClickTarget>();
            }

            // 고양이 심문(2026-10-13) — 고양이 판이 그대로 심문 상대의 캐릭터 뷰가 된다. 표정·연출은 세피와 같은 방식.
            var catGroup = interCat.gameObject.AddComponent<CanvasGroup>();
            var catOutline = interCat.gameObject.AddComponent<Outline>();
            catOutline.effectColor = P.Brass;
            catOutline.effectDistance = new Vector2(4f, -4f);
            catOutline.enabled = false;
            var catView = interCat.gameObject.AddComponent<PlaceholderCharacterView>();
            catView.Set("characterId", "CAT")
                   .Set("body", interCat)
                   .Set("reactionOutline", catOutline)
                   .Set("canvasGroup", catGroup)
                   .Set("hasArt", catHasArt)
                   .Set("defaultSprite", _art.catStage);

            // ---- 주인공 손 (2026-11-30) — 왼쪽 아래, 수첩 대사창 뒤. 소매와 손까지만, 늘 나와 있다 ----
            // 위쪽 일부가 수첩 위로 나오고, 나머지는 옅어진 수첩 너머로 비친다. 자리 · 크기는 아트 세트 handsPlace.
            var handsRoot = UI("Hands", interRt);
            var handsRt = handsRoot.GetComponent<RectTransform>();
            Anchor(handsRt, V(0, 0), V(0, 0), V(10f, -L.Gutter), V(450f, 330f - L.Gutter));
            var handsGroup = handsRoot.AddComponent<CanvasGroup>();
            handsGroup.blocksRaycasts = false; handsGroup.interactable = false;
            var handImg = Img("Hand", handsRt, new Color(0.55f, 0.47f, 0.40f, 0.9f));
            Stretch(handImg.rectTransform);
            handImg.raycastTarget = false;
            var handLabel = Text("Label", handImg.rectTransform, "손 (임시)", T.Caption, new Color32(0x2B, 0x23, 0x1B, 0xFF), TextAlignmentOptions.Center);
            Stretch(handLabel.rectTransform);
            handLabel.raycastTarget = false;
            if (!Art(handImg, _art.handsHold, _art.handsPlace, false, handLabel)) Place(handImg.rectTransform, _art.handsPlace);
            handImg.preserveAspect = true;
            var handsView = handsRoot.AddComponent<HandsView>();
            handsView.Set("hand", handImg.rectTransform)
                     .Set("image", handImg)
                     .Set("group", handsGroup)
                     .Set("placeholderLabel", handLabel)
                     .Set("catTarget", interCat.rectTransform)
                     .Set("catView", catView)
                     .Set("holdSprite", _art.handsHold)
                     .Set("gestureSprites", new List<Sprite>(_art.handsGesture ?? new List<Sprite>()))
                     .Set("tapSprites", new List<Sprite>(_art.handsTap ?? new List<Sprite>()))
                     .Set("memoSprite", _art.handsMemo)
                     .Set("presentSprite", _art.handsPresent)
                     .Set("slamSprites", new List<Sprite>(_art.handsSlam ?? new List<Sprite>()))
                     .Set("reachSprite", _art.handsReach);

            // 심문 카메라 (2026-12-04 제작자) — 고양이 심문은 같은 배경에서 고양이 쪽으로 확대 · 이동.
            // 왼쪽에 잘린 세피는 살짝 어둡게, 말풍선 꼬리는 말하는 쪽(고양이 / 세피)으로. 값은 Screen_Interrogation › Interrogation Camera.
            interrogateScreen.AddComponent<InterrogationCamera>()
                .Set("stage", interStageRt)
                .Set("bubbleTail", bubbleTail.rectTransform)
                .Set("shots", new List<InterrogationCamera.Shot>
                {
                    new InterrogationCamera.Shot
                    {
                        suspectId = "CAT", zoom = 1.5f,
                        focus = new Vector2(0.83f, 0.33f), placeAt = new Vector2(0.55f, 0.36f),
                        dim = new List<RectTransform> { charRt }, dimBrightness = 0.55f,
                        tails = new List<InterrogationCamera.TailSpot>
                        {
                            new InterrogationCamera.TailSpot { speaker = SpeakerId.Cat, x = 150f, flipX = false },
                            new InterrogationCamera.TailSpot { speaker = SpeakerId.Assistant, x = 24f, flipX = true },
                        }
                    }
                });

            var interHotspotRects = interTable != null
                // 테이블 그림(1672×941) 위의 비율 자리 — 그림과 함께 움직인다 (2026-12-03).
                ? new (string id, float x0, float y0, float x1, float y1)[]
                {
                    ("OBJ_INT_CAT",     0.452f, 0.10f, 0.620f, 0.50f),   // 고양이 전체 (2026-12-13 QA: 안 눌리는 자리가 있어 넓힘)
                    ("OBJ_INT_PROFILE", 0.310f, 0.06f, 0.450f, 0.19f),   // 책상 위 보조 수사관 프로필 서류
                }
                : new (string id, float x0, float y0, float x1, float y1)[]
                {
                    ("OBJ_INT_CAT",     0.72f, 0.30f, 0.94f, 0.50f),   // 고양이 엉덩이
                    ("OBJ_INT_PROFILE", 0.29f, 0.06f, 0.43f, 0.24f),   // 책상 위 보조 수사관 프로필 서류
                };
            var hotspotParent = interTable != null ? interTable.rectTransform : interStageRt;
            var interHotspots = new List<InteractableObject>();
            foreach (var h in interHotspotRects)
            {
                var def = AssetDatabase.LoadAssetAtPath<InteractableDefinition>($"{DataRoot}/Objects/Obj_{h.id}.asset");
                if (def == null) continue;

                var spot = Img("Hotspot_" + h.id, hotspotParent, new Color32(0x2E, 0x34, 0x3B, 0xC8));
                Anchor(spot.rectTransform, V(h.x0, h.y0), V(h.x1, h.y1), Vector2.zero, Vector2.zero);
                spot.sprite = _uiSprite; spot.type = Image.Type.Sliced;
                spot.gameObject.AddComponent<CanvasGroup>();

                var spotLabel = Text("Label", spot.rectTransform, def.HoverLabel, T.Caption,
                    new Color32(0x8A, 0x90, 0x97, 0xFF), TextAlignmentOptions.Center);
                spotLabel.textWrappingMode = TextWrappingModes.Normal;
                Stretch(spotLabel.rectTransform);
                if (interStageHasArt) { spot.color = new Color(0f, 0f, 0f, 0f); spotLabel.gameObject.SetActive(false); }

                var outline = spot.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.97f, 0.88f, 0.55f);
                outline.effectDistance = new Vector2(3f, -3f);
                outline.enabled = false;

                var io = spot.gameObject.AddComponent<InteractableObject>();
                io.Set("definition", def).Set("outline", outline).Set("hitArea", spot);
                interHotspots.Add(io);
            }

            // 손이 고양이에게 뻗을 자리 — 테이블 그림 안의 고양이 (2026-12-03).
            if (interTable != null)
            {
                var catSpot = interTable.rectTransform.Find("Hotspot_OBJ_INT_CAT") as RectTransform;
                if (catSpot != null) handsView.Set("catTarget", catSpot);
            }

            // 고양이 심문의 심문 오브젝트 '세피' — 화면 가운데의 세피 위. 세피 심문 중에는 보이지 않는다(InterrogationController).
            var sepiDef = AssetDatabase.LoadAssetAtPath<InteractableDefinition>($"{DataRoot}/Objects/Obj_OBJ_INT_SEPI.asset");
            if (sepiDef != null)
            {
                var spot = Img("Hotspot_OBJ_INT_SEPI", charRt, new Color32(0x2E, 0x34, 0x3B, 0xC8));
                Anchor(spot.rectTransform, V(0.18f, 0.22f), V(0.82f, 0.88f), Vector2.zero, Vector2.zero);
                spot.sprite = _uiSprite; spot.type = Image.Type.Sliced;
                spot.gameObject.AddComponent<CanvasGroup>();
                var spotLabel = Text("Label", spot.rectTransform, sepiDef.HoverLabel, T.Caption,
                    new Color32(0x8A, 0x90, 0x97, 0xFF), TextAlignmentOptions.Center);
                Stretch(spotLabel.rectTransform);
                if (interStageHasArt || sepiHasArt) { spot.color = new Color(0f, 0f, 0f, 0f); spotLabel.gameObject.SetActive(false); }
                var outline = spot.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.97f, 0.88f, 0.55f);
                outline.effectDistance = new Vector2(3f, -3f);
                outline.enabled = false;
                var io = spot.gameObject.AddComponent<InteractableObject>();
                io.Set("definition", sepiDef).Set("outline", outline).Set("hitArea", spot);
                interHotspots.Add(io);
            }

            // 선택지 — 좌측. 스케치의 "Choice".
            var choicePanel = UI("ChoicePanel", interRt);
            var choiceRt = choicePanel.GetComponent<RectTransform>();
            Anchor(choiceRt, V(0, 0), V(0, 1), V(0, L.Unit * 36), V(L.ChoiceWidth, -L.Unit * 26));
            var choiceGroup = choicePanel.gameObject.AddComponent<CanvasGroup>();

            if (_art.choicePlate != null)
            {
                var plate = Img("TitlePlate", choiceRt, Color.white);
                plate.sprite = _art.choicePlate; plate.type = Image.Type.Sliced; plate.raycastTarget = false;
                Anchor(plate.rectTransform, V(0, 1), V(0, 1), V(0, -30f), V(168f, 4f));
            }
            var choiceTitle = Text("Title", choiceRt, "Choice", T.Label, P.Brass, TextAlignmentOptions.Left);
            Spaced(choiceTitle);
            Anchor(choiceTitle.rectTransform, V(0, 1), V(1, 1), V(0, -24f), V(0, 0));
            if (_art.choicePlate != null)
            {
                choiceTitle.alignment = TextAlignmentOptions.Center;
                Anchor(choiceTitle.rectTransform, V(0, 1), V(0, 1), V(0, -30f), V(168f, 4f));
            }

            var choiceList = UI("List", choiceRt);
            var listRt = choiceList.GetComponent<RectTransform>();
            Anchor(listRt, V(0, 0), V(1, 1), V(0, L.Unit * 9), V(0, -L.Unit * 5));
            var vlg = choiceList.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = L.Unit;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childAlignment = TextAnchor.UpperLeft;

            var choiceListView = choicePanel.gameObject.AddComponent<ChoiceListView>();
            choiceListView.Set("container", listRt)
                          .Set("buttonPrefab", choicePrefab)
                          .Set("root", choiceGroup);

            // '심문을 마친다' — 선택지 목록의 맨 아래, 같은 어휘로.
            var endBtn = PlainButton("EndInterrogation", choiceRt, "심문을 마친다", T.Caption);
            Anchor(endBtn.Item1, V(0, 0), V(1, 0), V(0, 0), V(0, L.Unit * 6));

            // ======================================================= 지목 화면
            // 용의자 선택과 같은 구성. 자리에 앉은 인물 중 하나를 고르면 주인공이 이유를 말하고 엔딩으로 간다.

            var accuseScreen = UI("Screen_Accusation", root);
            var accuseRt = accuseScreen.GetComponent<RectTransform>();
            Anchor(accuseRt, V(0, 0), V(1, 1), V(L.Gutter, L.BandBottom), V(L.ClueLeft - L.Gap, L.BandTop));

            var accuseBg = Img("Backdrop", accuseRt, new Color32(0x1E, 0x22, 0x27, 0xFF));
            Stretch(accuseBg.rectTransform);
            accuseBg.raycastTarget = false;
            var accuseTag = Text("Tag", accuseBg.rectTransform, "객실  —  게임플레이 배경 (아트 대기)",
                T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.Center);
            Anchor(accuseTag.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
            Art(accuseBg, _art.StageOrRoom, _art.stageBackgroundPlace, false, accuseTag);

            var accusePrompt = Text("Prompt", accuseRt, "", T.Body, P.Alarm, TextAlignmentOptions.Center);
            Anchor(accusePrompt.rectTransform, V(0.3f, 1), V(1, 1), V(0, -L.Unit * 14), V(0, -L.Unit * 7));
            PromptBand(accusePrompt);

            var accuseSummary = Text("Summary", accuseRt, "", T.Caption, P.Brass, TextAlignmentOptions.Center);
            Spaced(accuseSummary);
            Anchor(accuseSummary.rectTransform, V(0.3f, 0), V(1, 0), V(0, L.Unit * 36), V(0, L.Unit * 40));

            // 인물은 좌측 목록 오른쪽의 무대에 앉는다.
            var accuseStage = UI("Stage", accuseRt);
            var accuseStageRt = accuseStage.GetComponent<RectTransform>();
            // 2026-12-16 제작자: 인물 선택 화면과 같은 자리(두 사람 사이를 같은 만큼 띄운다) — 무대를 화면 전체로.
            Stretch(accuseStageRt);
            var accuseCards = BuildSuspectCards(accuseStageRt);
            // 2026-12-16 제작자: 인물 뒤로 비치는 글(고를 수 없는 사유 · 고른 가설 요약)은 뺀다.
            foreach (var c in accuseCards) c.Set("showStateLabel", false);
            accuseSummary.gameObject.SetActive(false);

            // 좌측 목록 — 가설, 그다음 추론 갈래. 심문의 Choice 열과 같은 자리.
            var accuseListRoot = UI("ListPanel", accuseRt);
            var accuseListRootRt = accuseListRoot.GetComponent<RectTransform>();
            Anchor(accuseListRootRt, V(0, 0), V(0, 1), V(0, L.Unit * 36), V(L.ChoiceWidth, -L.Unit * 26));
            var accuseListTitle = Text("Title", accuseListRootRt, "Hypothesis", T.Label, P.Brass, TextAlignmentOptions.Left);
            Spaced(accuseListTitle);
            Anchor(accuseListTitle.rectTransform, V(0, 1), V(1, 1), V(0, -24f), V(0, 0));
            var accuseList = UI("List", accuseListRootRt);
            var accuseListRt = accuseList.GetComponent<RectTransform>();
            Anchor(accuseListRt, V(0, 0), V(1, 1), V(0, 0), V(0, -L.Unit * 5));
            var alvg = accuseList.AddComponent<VerticalLayoutGroup>();
            alvg.spacing = L.Unit;
            alvg.childControlHeight = false;
            alvg.childControlWidth = true;
            alvg.childForceExpandWidth = true;
            alvg.childForceExpandHeight = false;
            alvg.childAlignment = TextAnchor.UpperLeft;
            accuseListRoot.SetActive(false);

            // ======================================================= 추론 화면
            // 2026-10-11 제작자 스케치: 나무 책상 위에 펼친 서류 두 장.
            //   왼쪽 Evidence — 단서 수집에서 모은 물품 / 오른쪽 Leads — 심문에서 얻은 정황(그 말을 한 사람의 인적 사항 아래).
            //   하나씩 고르면 두 장 사이 골을 따라 붉은 선 → 선 위 「가설 추론」 → 어두워지며 추론 대사 + 「가설 도출 성공!」
            //   → 오른쪽 끝 가설 탭에 꽂힌다. 좌상단 「추론」 판과 「돌아가기」, 위 가운데 잉크, 우상단 시계.
            // 화면 전체를 덮는다 — 이 페이즈에서는 상단 바와 우측 단서 목록이 숨는다(서류 두 장이 그 역할을 한다).

            var deductScreen = UI("Screen_Deduction", root);
            var deductRt = deductScreen.GetComponent<RectTransform>();
            Stretch(deductRt);
            var deductGroup = deductScreen.AddComponent<CanvasGroup>();

            var desk = Img("Desk", deductRt, new Color32(0x2A, 0x1C, 0x13, 0xFF));
            Stretch(desk.rectTransform);
            desk.raycastTarget = true;   // 뒤의 화면이 눌리지 않게
            Art(desk, _art.deductionDesk, _art.deductionDeskPlace);

            // 서류철은 그림 한 장처럼 배치한다 — 1920×1080 판 하나에 전부 올리고, 판을 화면에 맞춰 통째로 줄였다 늘린다.
            // 요소마다 앵커를 잡으면 창 비율(16:9 ↔ 4:3)이 바뀔 때 서류·선·탭이 제각각 밀린다.
            var dFrame = UI("Frame", deductRt);
            var dFrameRt = dFrame.GetComponent<RectTransform>();
            dFrameRt.anchorMin = dFrameRt.anchorMax = V(0.5f, 0.5f);
            dFrameRt.sizeDelta = new Vector2(1920f, 1080f);
            dFrame.AddComponent<UniformFitScaler>();

            Color paper = new Color32(0x8E, 0x84, 0x7B, 0xFF);
            Color paperBack = new Color32(0x6B, 0x62, 0x5B, 0xFF);
            Color paperInk = new Color32(0x2E, 0x24, 0x1D, 0xFF);
            Color paperSoft = new Color32(0x55, 0x48, 0x3E, 0xFF);
            Color deskInk = new Color32(0xE3, 0xDE, 0xD6, 0xFF);
            Color deskSoft = new Color32(0xB4, 0xA6, 0x98, 0xFF);
            Color linkRed = new Color32(0xC8, 0x24, 0x1C, 0xFF);

            Image Sheet(string name, Vector2 min, Vector2 max, Color c)
            {
                var s = Img(name, dFrameRt, c);
                Anchor(s.rectTransform, V(0, 0), V(0, 0), min, max);
                s.sprite = _art.dossierPaper != null ? _art.dossierPaper : _uiSprite;
                s.type = Image.Type.Sliced;
                s.raycastTarget = false;
                if (_art.dossierPaper != null && c != paperBack) s.color = Color.white;
                return s;
            }

            TMP_Text Plaque(string name, string label, Vector2 min, Vector2 max, float rotate, Color fill, Color ink, float size)
            {
                var p = Img(name, dFrameRt, fill);
                Anchor(p.rectTransform, V(0, 0), V(0, 0), min, max);
                p.sprite = _uiSprite; p.type = Image.Type.Sliced;
                p.raycastTarget = false;
                p.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotate);
                var t = Text("Label", p.rectTransform, label, size, ink, TextAlignmentOptions.Center);
                Stretch(t.rectTransform);
                return t;
            }

            // 2026-12-16 제작자 시안: 정황(왼쪽) · 물품(오른쪽) 서류철 그림(Art/UI/Paper). 밑에 Back, 그 위에 F1 — 장을 넘기면 F1 ↔ F2.
            // 자리는 시안(1607×903)에 그림을 맞춰 잰 값을 1920×1080 으로 옮긴 것.
            Image Folder(string name, Sprite sprite, Vector2 min, Vector2 max)
            {
                var f = Img(name, dFrameRt, Color.white);
                Anchor(f.rectTransform, V(0, 0), V(0, 0), min, max);
                f.sprite = sprite; f.type = Image.Type.Simple;
                f.raycastTarget = false;
                if (sprite == null) f.color = paper;
                return f;
            }
            var leadsMin = V(35.8f, -8.4f); var leadsMax = V(963.1f, 1088.4f);
            var evMin = V(857.8f, 2.5f); var evMax = V(1768.7f, 1080f);
            Folder("LeadsBack", _art.dossierLeadsBack, leadsMin, leadsMax);
            var ldPage = Folder("LeadsPage", _art.dossierLeadsF1, leadsMin, leadsMax);
            Folder("EvidenceBack", _art.dossierEvidenceBack, evMin, evMax);
            var evPage = Folder("EvidencePage", _art.dossierEvidenceF1, evMin, evMax);

            // 서류 그림 픽셀(913×1080, 왼쪽 위 기준) → 그림 안의 비율 자리.
            void PagePx(RectTransform rt, float x0, float y0, float x1, float y1)
                => Anchor(rt, V(x0 / 913f, 1f - y1 / 1080f), V(x1 / 913f, 1f - y0 / 1080f), Vector2.zero, Vector2.zero);

            // 장 넘기기 — 서류 아래 끝.
            // 2026-12-16: 서류 안쪽 아래 끝(종이 위) — 화면 테두리 장식에 가리지 않게.
            (TMP_Text pager, (RectTransform, Button) prev, (RectTransform, Button) next) Pager(RectTransform page, float cx, float y0, float y1)
            {
                var label = Text("Pager", page, "1 / 1", 22f, paperInk, TextAlignmentOptions.Center);
                PagePx(label.rectTransform, cx - 60f, y0, cx + 60f, y1);
                var pv = PlainButton("Prev", page, "<", 26f); PagePx(pv.Item1, cx - 112f, y0 - 4f, cx - 68f, y1 + 4f);
                var nx = PlainButton("Next", page, ">", 26f); PagePx(nx.Item1, cx + 68f, y0 - 4f, cx + 112f, y1 + 4f);
                foreach (var b in new[] { pv, nx })
                {
                    b.Item1.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
                    b.Item1.Find("Label").GetComponent<TMP_Text>().color = paperInk;
                }
                UiSkin.ArrowIcon(pv.Item2, next: false, paperInk);
                UiSkin.ArrowIcon(nx.Item2, next: true, paperInk);
                return (label, pv, nx);
            }

            var evBody = UI("Body", evPage.rectTransform).GetComponent<RectTransform>();
            Stretch(evBody);
            var evEmpty = Text("Empty", evPage.rectTransform, "펼쳐 둘 물품이 없다", T.Choice, paperSoft, TextAlignmentOptions.Center);
            PagePx(evEmpty.rectTransform, 160f, 420f, 760f, 680f);
            var evPg = Pager(evPage.rectTransform, 458f, 924f, 956f);
            var evPager = evPg.pager; var evPrev = evPg.prev; var evNext = evPg.next;

            var ldBody = UI("Body", ldPage.rectTransform).GetComponent<RectTransform>();
            Stretch(ldBody);
            var ldEmpty = Text("Empty", ldPage.rectTransform, "심문에서 얻은 정황이 없다", T.Choice, paperSoft, TextAlignmentOptions.Center);
            PagePx(ldEmpty.rectTransform, 226f, 522f, 726f, 634f);   // 첫 노트 칸 안 (2026-12-16)
            var ldPg = Pager(ldPage.rectTransform, 420f, 906f, 936f);   // 「NO:」 칸을 피해 왼쪽으로
            var ldPager = ldPg.pager; var ldPrev = ldPg.prev; var ldNext = ldPg.next;

            // 두 서류 사이 — 잇는 선이 이 세로줄을 따라 내려간다.
            var gutterRt = UI("Gutter", dFrameRt).GetComponent<RectTransform>();
            Anchor(gutterRt, V(0, 0), V(0, 0), V(934f, 0f), V(936f, 1080f));

            // 서류 칸 자리(그림 픽셀, 왼쪽 위 기준 x · y · 폭 · 높이) — 그림 칸 · 이름 띠 · 내용.
            DeductionDossierView.PaperSlot Slot(Rect image, Rect title, Rect text)
                => new DeductionDossierView.PaperSlot { image = image, title = title, text = text };
            var evSlotsF1 = new List<DeductionDossierView.PaperSlot>
            {
                Slot(new Rect(210, 170, 183, 208), new Rect(435, 180, 265, 34), new Rect(435, 226, 270, 150)),
                Slot(new Rect(555, 446, 176, 199), new Rect(239, 453, 265, 34), new Rect(239, 497, 283, 145)),
                Slot(new Rect(200, 710, 185, 209), new Rect(433, 718, 265, 35), new Rect(433, 763, 272, 152)),
            };
            var evSlotsF2 = new List<DeductionDossierView.PaperSlot>
            {
                Slot(new Rect(533, 168, 183, 210), new Rect(226, 180, 265, 34), new Rect(226, 226, 276, 150)),
                Slot(new Rect(196, 447, 175, 197), new Rect(423, 453, 265, 34), new Rect(423, 497, 282, 145)),
                Slot(new Rect(541, 709, 187, 209), new Rect(229, 718, 265, 36), new Rect(229, 763, 276, 152)),
            };
            var ldSlots = new List<DeductionDossierView.PaperSlot>
            {
                // 2026-12-16 제작자: 노트 칸 테두리 안쪽으로 — 좌우 여유를 두고, 아래 칸 · NO 줄에 닿지 않게.
                Slot(default, new Rect(218, 476, 236, 33), new Rect(226, 522, 500, 112)),
                Slot(default, new Rect(220, 681, 236, 33), new Rect(228, 727, 498, 120)),
            };

            // ---- 잇는 선 · 「가설 추론」 도장 ----
            var linkLayer = UI("LinkLayer", dFrameRt);
            var linkRt = linkLayer.GetComponent<RectTransform>();
            Stretch(linkRt);
            Image LinkLine(string name)
            {
                var l = Img(name, linkRt, linkRed);
                l.sprite = null;
                l.raycastTarget = false;
                l.enabled = false;
                return l;
            }
            var lineA = LinkLine("LineA");
            var lineB = LinkLine("LineB");
            var lineC = LinkLine("LineC");

            var stampImg = Img("Stamp", linkRt, new Color32(0x8E, 0x1B, 0x16, 0xFF));
            stampImg.sprite = _uiSprite; stampImg.type = Image.Type.Sliced;
            stampImg.rectTransform.anchorMin = stampImg.rectTransform.anchorMax = V(0.5f, 0.5f);
            stampImg.rectTransform.sizeDelta = new Vector2(232f, 76f);
            stampImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, -3f);
            var stampBtn = stampImg.gameObject.AddComponent<Button>();
            stampBtn.targetGraphic = stampImg;
            var stampColors = stampBtn.colors;
            stampColors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            stampColors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            stampBtn.colors = stampColors;
            var stampLabel = Text("Label", stampImg.rectTransform, "가설 추론", 34f, new Color32(0xF2, 0xA2, 0x3A, 0xFF), TextAlignmentOptions.Center);
            stampLabel.fontStyle = FontStyles.Bold;
            Stretch(stampLabel.rectTransform);
            stampImg.gameObject.SetActive(false);

            var dHint = Text("Hint", dFrameRt, "", 19f, deskSoft, TextAlignmentOptions.Center);
            Anchor(dHint.rectTransform, V(0, 0), V(0, 0), V(640, 6), V(1170, 42));   // 2026-12-16 아래 가운데 — 두 장 넘기기 사이

            // ---- 종이 질감 · 그림자 (2026-12-16 제작자) — 서류 위, 가장자리 UI · 덧창 아래 ----
            // Phase3_Tex 는 곱하기, Phase3_Over 는 오버레이(근사)로 겹친다.
            if (_art.deductionTexMultiply != null)
            {
                var texMul = Img("PaperTex_Multiply", dFrameRt, Color.white);
                Stretch(texMul.rectTransform);
                texMul.sprite = _art.deductionTexMultiply; texMul.type = Image.Type.Simple;
                texMul.material = EnsureBlendMaterial("UI_Multiply", "ItIsYou/UI/Multiply");
                texMul.raycastTarget = false;
                texMul.color = new Color(1f, 1f, 1f, 0.2f);   // 2026-12-16 제작자: 30% → 화면을 밝게 하며 20%
            }
            if (_art.deductionTexOverlay != null)
            {
                var texOver = Img("PaperTex_Overlay", dFrameRt, Color.white);
                Stretch(texOver.rectTransform);
                texOver.sprite = _art.deductionTexOverlay; texOver.type = Image.Type.Simple;
                texOver.material = EnsureBlendMaterial("UI_Overlay", "ItIsYou/UI/Overlay");
                texOver.raycastTarget = false;
                texOver.color = new Color(1f, 1f, 1f, 0.3f);
            }

            // 화면 전체를 고르게 조금 밝게 (2026-12-16 제작자) — 오버레이, 세기는 이 판의 알파.
            var globalLight = Img("GlobalLight", dFrameRt, new Color(1f, 0.98f, 0.94f, 0.35f));
            Anchor(globalLight.rectTransform, V(0, 0), V(1, 1), V(-2000f, -2000f), V(2000f, 2000f));   // 판 밖(위아래 띠)까지
            globalLight.sprite = null;
            globalLight.material = EnsureBlendMaterial("UI_Overlay", "ItIsYou/UI/Overlay");
            globalLight.raycastTarget = false;

            // 화면 가운데를 점점 밝게 (2026-12-16 제작자) — 가운데에서 바깥으로 옅어지는 밝은 판을 오버레이로. 세기는 이 판의 알파.
            var centerLight = Img("CenterLight", dFrameRt, new Color(1f, 0.97f, 0.9f, 0.96f));   // 2026-12-16 2차: 3배 밝게
            Anchor(centerLight.rectTransform, V(0, 0), V(1, 1), V(160f, 60f), V(-160f, -60f));
            centerLight.sprite = EnsureCenterLightSprite(); centerLight.type = Image.Type.Simple;
            centerLight.material = EnsureBlendMaterial("UI_Overlay", "ItIsYou/UI/Overlay");
            centerLight.raycastTarget = false;

            // 화면 가장자리 그림자 (2026-12-16 제작자) — 서류 · 질감 위, 가장자리 UI 아래. 진하기는 이 판의 알파.
            var vignette = Img("EdgeShadow", dFrameRt, new Color(0f, 0f, 0f, 0.42f));   // 2026-12-16 2차: 가운데는 그대로, 가장자리만
            Anchor(vignette.rectTransform, V(0, 0), V(1, 1), V(-6f, -6f), V(6f, 6f));
            vignette.sprite = EnsureVignetteSprite(); vignette.type = Image.Type.Simple;
            vignette.raycastTarget = false;

            // 칸(이름 · 내용) 층 — 종이 질감 위. 앞장을 따라 움직인다 (2026-12-16 제작자: 글이 질감에 묻히지 않게).
            RectTransform RowLayer(string name, Image page)
            {
                var layer = UI(name, dFrameRt).GetComponent<RectTransform>();
                Anchor(layer, page.rectTransform.anchorMin, page.rectTransform.anchorMax, page.rectTransform.offsetMin, page.rectTransform.offsetMax);
                layer.gameObject.AddComponent<FollowRect>().Set("target", page.rectTransform);
                return layer;
            }
            var leadsRowLayer = RowLayer("LeadsRows", ldPage);
            var evidenceRowLayer = RowLayer("EvidenceRows", evPage);

            // ---- 좌상단: 시간 판(심문과 같은 띠) — 펜 · 시각 · 「추론」 · 장소 · 날짜 · 남은 잉크 (2026-12-16 시안) ----
            const float plateS = 1920f / 1672f;
            var topPlateImg = Img("TopPlate", dFrameRt, new Color32(0x1A, 0x18, 0x16, 0xF0));
            topPlateImg.raycastTarget = false;
            if (_art.topBar != null)
            {
                topPlateImg.sprite = _art.topBar; topPlateImg.type = Image.Type.Simple; topPlateImg.color = Color.white;
                var pw = _art.topBar.rect.width * plateS; var ph = _art.topBar.rect.height * plateS;
                Anchor(topPlateImg.rectTransform, V(0, 0), V(0, 0), V(11f * plateS, 1080f - 7f * plateS - ph), V(11f * plateS + pw, 1080f - 7f * plateS));
            }
            else Anchor(topPlateImg.rectTransform, V(0, 0), V(0, 0), V(12, 890), V(620, 1072));

            // 펜 — 커서 그림을 그대로 쓴다(그림 비율대로).
            if (_art.penCursor != null)
            {
                var pen = UI("Pen", dFrameRt).AddComponent<RawImage>();
                pen.texture = _art.penCursor; pen.raycastTarget = false;
                var asp = _art.penCursor.width / (float)Mathf.Max(1, _art.penCursor.height);
                var bw = 72f; var bh = 100f;
                var fw = asp >= bw / bh ? bw : bh * asp; var fh = asp >= bw / bh ? bw / asp : bh;
                var cx = 144f; var cy = 990f;
                Anchor(pen.rectTransform, V(0, 0), V(0, 0), V(cx - fw / 2f, cy - fh / 2f), V(cx + fw / 2f, cy + fh / 2f));
            }

            var dClock = Text("Clock", dFrameRt, "", 24f, P.Ink, TextAlignmentOptions.BottomLeft);
            dClock.characterSpacing = 3f;
            Anchor(dClock.rectTransform, V(0, 0), V(0, 0), V(206, 1014), V(390, 1044));
            var titleWord = Text("Title", dFrameRt, "추론", 62f, P.Ink, TextAlignmentOptions.MidlineLeft);
            titleWord.fontStyle = FontStyles.Bold;
            titleWord.characterSpacing = 12f;
            Anchor(titleWord.rectTransform, V(0, 0), V(0, 0), V(200, 944), V(392, 1014));
            var dLocation = Text("Location", dFrameRt, "", 26f, P.Ink, TextAlignmentOptions.BottomLeft);
            Anchor(dLocation.rectTransform, V(0, 0), V(0, 0), V(394, 982), V(620, 1014));
            var dDate = Text("Date", dFrameRt, "", 18f, P.InkSoft, TextAlignmentOptions.TopLeft);
            dDate.characterSpacing = 1f;
            Anchor(dDate.rectTransform, V(0, 0), V(0, 0), V(390, 952), V(620, 980));

            var inkCaption = Text("InkCaption", dFrameRt, "남은 잉크", 20f, P.InkSoft, TextAlignmentOptions.MidlineLeft);
            Spaced(inkCaption);
            Anchor(inkCaption.rectTransform, V(0, 0), V(0, 0), V(204, 912), V(302, 944));
            var inkRow = UI("InkDrops", dFrameRt);
            var inkRowRt = inkRow.GetComponent<RectTransform>();
            Anchor(inkRowRt, V(0, 0), V(0, 0), V(306, 911), V(466, 945));
            var inkLayout = inkRow.AddComponent<HorizontalLayoutGroup>();
            inkLayout.spacing = 6f;
            inkLayout.childAlignment = TextAnchor.MiddleLeft;
            inkLayout.childControlWidth = false;
            inkLayout.childControlHeight = false;
            inkLayout.childForceExpandWidth = false;
            inkLayout.childForceExpandHeight = false;
            var dropTemplate = Img("Drop", inkRowRt, Color.white);
            dropTemplate.rectTransform.sizeDelta = new Vector2(32f, 32f);
            dropTemplate.sprite = _art.inkDrop != null ? _art.inkDrop : EnsureInkDiscSprite();
            dropTemplate.type = Image.Type.Simple;
            dropTemplate.preserveAspect = true;
            dropTemplate.raycastTarget = false;
            if (_art.inkDrop == null)
            {
                // 잉크 방울 테두리 — 색이 바뀌어도 테두리는 짙은 그대로.
                var ring = Img("Ring", dropTemplate.rectTransform, new Color32(0x24, 0x1A, 0x14, 0xFF));
                Stretch(ring.rectTransform);
                ring.sprite = EnsureInkRingSprite(); ring.type = Image.Type.Simple;
                ring.raycastTarget = false;
            }
            dropTemplate.gameObject.SetActive(false);
            var inkCount = Text("InkCount", dFrameRt, "", 22f, P.Ink, TextAlignmentOptions.MidlineLeft);
            Anchor(inkCount.rectTransform, V(0, 0), V(0, 0), V(472, 912), V(560, 944));
            var inkView = inkRow.AddComponent<InkDropsView>();
            inkView.Set("container", inkRowRt).Set("dropPrefab", dropTemplate)
                   .Set("fullColor", (Color)new Color32(0x6A, 0x4A, 0x96, 0xFF))
                   .Set("driedColor", (Color)new Color32(0x9C, 0x96, 0x8E, 0xFF))
                   .Set("countLabel", inkCount);

            // 돌아가기 — 시간 판 아래 조금 띄워서.
            var backBtn = PlainButton("Back", dFrameRt, "돌아가기", 26f);
            Anchor(backBtn.Item1, V(0, 0), V(0, 0), V(6, 797), V(209, 859));
            AccentButton(backBtn, deskInk);

            // ---- 오른쪽 끝: 가설 탭 ----
            // 2026-10-11 2차: 칸은 늘 세 개 — 이 챕터에서 못 쓰는 칸은 빗금. 탭마다 쓰레기통, 맨 아래 「추리를 마친다」.
            // 묶음 하나로 둬야 가설 교체 때 어두운 막 위로 통째로 올릴 수 있다.
            var hypList = UI("HypothesisList", dFrameRt);
            var hypListRt = hypList.GetComponent<RectTransform>();
            Stretch(hypListRt);
            var hatchSprite = EnsureHatchSprite();
            var trashSprite = EnsureTrashSprite();
            var hypTabs = new List<DeductionDossierView.HypothesisTab>();
            // 2026-12-16 제작자: 가설란을 더 잘 보이게 — 어두운 책상 위에 종이 띠로, 뒤에 부드러운 그림자.
            Color hypPaper = new Color32(0xEC, 0xE2, 0xCE, 0xFF);
            Color hypInk = new Color32(0x2A, 0x1E, 0x16, 0xFF);
            for (int i = 0; i < 3; i++)
            {
                var top = 792f - i * 128f;
                var tabGo = UI("HypothesisTab_" + (i + 1), hypListRt);
                var tabRt = tabGo.GetComponent<RectTransform>();
                Anchor(tabRt, V(0, 0), V(0, 0), V(1608, top - 100), V(1916, top));

                var barFrame = Img("BarFrame", tabRt, new Color(0f, 0f, 0f, 0f));
                Anchor(barFrame.rectTransform, V(0, 0), V(0, 0), V(16, -4), V(312, 64));
                barFrame.sprite = _uiSprite; barFrame.type = Image.Type.Sliced;
                barFrame.raycastTarget = false;
                var barShadow = Img("Shadow", tabRt, new Color(0f, 0f, 0f, 0.7f));
                Anchor(barShadow.rectTransform, V(0, 0), V(0, 0), V(6, -16), V(322, 70));
                barShadow.sprite = EnsureSoftShadowSprite(); barShadow.type = Image.Type.Sliced;
                barShadow.raycastTarget = false;
                var bar = Img("Bar", tabRt, hypPaper);
                Anchor(bar.rectTransform, V(0, 0), V(0, 0), V(20, 0), V(308, 60));
                bar.sprite = _uiSprite; bar.type = Image.Type.Sliced;
                var barEdge = bar.gameObject.AddComponent<Outline>();
                barEdge.effectColor = new Color32(0x8A, 0x6A, 0x32, 0xFF);   // 금빛 테두리
                barEdge.effectDistance = new Vector2(2f, -2f);
                var barBtn = bar.gameObject.AddComponent<Button>();
                barBtn.targetGraphic = bar;
                var pill = Img("Pill", tabRt, new Color32(0x3A, 0x2F, 0x28, 0xFF));
                Anchor(pill.rectTransform, V(0, 0), V(0, 0), V(0, 56), V(124, 102));
                pill.sprite = _uiSprite; pill.type = Image.Type.Sliced;
                pill.raycastTarget = false;
                if (_art.namePlate != null) { pill.sprite = _art.namePlate; pill.color = Color.white; }
                // 2026-12-16 2차: 채도 낮은 금색 · 보통 굵기.
                var pillLabel = Text("Label", pill.rectTransform, "가설 " + (i + 1), 21f, new Color32(0xCF, 0xC0, 0x9C, 0xFF), TextAlignmentOptions.Center);
                pillLabel.fontStyle = FontStyles.Normal;
                Stretch(pillLabel.rectTransform);
                var lens = Img("Lens", bar.rectTransform, hypInk);
                Anchor(lens.rectTransform, V(0, 0.5f), V(0, 0.5f), V(10, -18), V(46, 18));
                lens.sprite = _art.LensIcon != null ? _art.LensIcon : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                lens.preserveAspect = true;
                lens.raycastTarget = false;
                lens.enabled = false;
                var tabTitle = Text("Title", bar.rectTransform, "", 18f, hypInk, TextAlignmentOptions.Left);
                tabTitle.fontStyle = FontStyles.Bold;
                tabTitle.overflowMode = TextOverflowModes.Ellipsis;
                tabTitle.textWrappingMode = TextWrappingModes.Normal;
                tabTitle.lineSpacing = -8f;
                Anchor(tabTitle.rectTransform, V(0, 0), V(1, 1), V(54, 0), V(-50, 0));

                // 쓰레기통 — 막대 오른쪽 끝. 막대의 버튼보다 위에 있어 먼저 눌린다.
                var trashImg = Img("Trash", bar.rectTransform, hypInk);
                Anchor(trashImg.rectTransform, V(1, 0.5f), V(1, 0.5f), V(-44, -17), V(-10, 17));
                trashImg.sprite = trashSprite;
                trashImg.type = Image.Type.Simple;
                trashImg.preserveAspect = true;
                var trashBtn = trashImg.gameObject.AddComponent<Button>();
                trashBtn.targetGraphic = trashImg;
                var trashColors = trashBtn.colors;
                trashColors.highlightedColor = new Color(2.2f, 0.9f, 0.8f, 1f);   // 올리면 붉게
                trashColors.pressedColor = new Color(1.6f, 0.5f, 0.4f, 1f);
                trashColors.colorMultiplier = 2f;
                trashBtn.colors = trashColors;

                // 빗금 — 이 챕터에서 쓸 수 없는 칸.
                var hatch = Img("Hatch", bar.rectTransform, new Color32(0x5A, 0x4A, 0x3A, 0xFF));
                Stretch(hatch.rectTransform);
                hatch.sprite = hatchSprite;
                hatch.type = Image.Type.Simple;
                hatch.raycastTarget = false;
                hatch.gameObject.SetActive(false);

                hypTabs.Add(new DeductionDossierView.HypothesisTab
                {
                    root = tabRt, bar = bar, barFrame = barFrame, title = tabTitle, lens = lens, button = barBtn,
                    trash = trashBtn, hatch = hatch.gameObject, pill = pillLabel
                });
            }

            // 「추리를 마친다」 — 가설 목록 맨 아래, 한 칸 띄워서.
            var endDeductBtn = PlainButton("EndDeduction", hypListRt, "추리를 마친다", 24f);
            Anchor(endDeductBtn.Item1, V(0, 0), V(0, 0), V(1628, 340), V(1916, 400));
            endDeductBtn.Item1.GetComponent<Image>().color = new Color32(0x5A, 0x2E, 0x34, 0xFF);
            endDeductBtn.Item1.Find("Label").GetComponent<TMP_Text>().color = deskInk;
            AccentButton(endDeductBtn, deskInk);

            // ---- 어둡게 · 가운데 한 줄 · 지우기 막대 ----
            var scrimImg = Img("Scrim", dFrameRt, new Color(0f, 0f, 0f, 0.6f));
            Anchor(scrimImg.rectTransform, V(0, 0), V(1, 1), V(-2000, -2000), V(2000, 2000));   // 판 밖까지 — 화면 전체
            scrimImg.raycastTarget = true;   // 덧창 · 교체 때 그 아래를 막는다 (평소엔 CanvasGroup 이 꺼 둔다)
            var scrimGroup = scrimImg.gameObject.AddComponent<CanvasGroup>();
            scrimGroup.alpha = 0f; scrimGroup.blocksRaycasts = false; scrimGroup.interactable = false;

            var bannerGo = UI("Banner", dFrameRt);
            var bannerRt = bannerGo.GetComponent<RectTransform>();
            Anchor(bannerRt, V(0, 0), V(0, 0), V(480, 520), V(1440, 680));
            var bannerBand = Img("Band", bannerRt, new Color(0f, 0f, 0f, 0.35f));
            Stretch(bannerBand.rectTransform);
            bannerBand.raycastTarget = false;
            var bannerLabel = Text("Label", bannerRt, "", 68f, new Color32(0xF2, 0xEA, 0xDC, 0xFF), TextAlignmentOptions.Center);
            bannerLabel.fontStyle = FontStyles.Bold;
            Stretch(bannerLabel.rectTransform);
            var bannerGroup = bannerGo.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false; bannerGroup.interactable = false;

            // ---- 가설 교체 — 가운데 새 가설 카드 + 교체 취소 (막 위. 우측 가설 목록도 그때만 막 위로 올라온다) ----
            var replaceRoot = UI("ReplaceOverlay", dFrameRt);
            Stretch(replaceRoot.GetComponent<RectTransform>());
            var replaceRootRt = replaceRoot.GetComponent<RectTransform>();
            var replacePrompt = Text("Prompt", replaceRootRt, "", 34f, deskInk, TextAlignmentOptions.Center);
            replacePrompt.fontStyle = FontStyles.Bold;
            Anchor(replacePrompt.rectTransform, V(0, 0), V(0, 0), V(360, 712), V(1560, 776));

            var newCard = UI("NewHypothesis", replaceRootRt);
            var newCardRt = newCard.GetComponent<RectTransform>();
            Anchor(newCardRt, V(0, 0), V(0, 0), V(680, 520), V(1240, 676));
            var newPill = Img("Pill", newCardRt, new Color32(0x3A, 0x2F, 0x28, 0xFF));
            Anchor(newPill.rectTransform, V(0, 0), V(0, 0), V(0, 96), V(184, 156));
            newPill.sprite = _uiSprite; newPill.type = Image.Type.Sliced;
            newPill.raycastTarget = false;
            var newPillLabel = Text("Label", newPill.rectTransform, "새 가설", 28f, deskInk, TextAlignmentOptions.Center);
            Stretch(newPillLabel.rectTransform);
            var newFrame = Img("BarFrame", newCardRt, linkRed);
            Anchor(newFrame.rectTransform, V(0, 0), V(0, 0), V(20, -6), V(560, 98));
            newFrame.sprite = _uiSprite; newFrame.type = Image.Type.Sliced;
            newFrame.raycastTarget = false;
            var newBar = Img("Bar", newCardRt, paper);
            Anchor(newBar.rectTransform, V(0, 0), V(0, 0), V(26, 0), V(554, 92));
            newBar.sprite = _uiSprite; newBar.type = Image.Type.Sliced;
            newBar.raycastTarget = false;
            var newLens = Img("Lens", newBar.rectTransform, paperInk);
            Anchor(newLens.rectTransform, V(0, 0.5f), V(0, 0.5f), V(16, -27), V(70, 27));
            newLens.sprite = _art.LensIcon != null ? _art.LensIcon : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            newLens.preserveAspect = true;
            newLens.raycastTarget = false;
            var newTitle = Text("Title", newBar.rectTransform, "", 26f, paperInk, TextAlignmentOptions.Left);
            newTitle.textWrappingMode = TextWrappingModes.Normal;
            newTitle.overflowMode = TextOverflowModes.Ellipsis;
            newTitle.lineSpacing = -6f;
            Anchor(newTitle.rectTransform, V(0, 0), V(1, 1), V(86, 0), V(-20, 0));

            var replaceCancel = PlainButton("Cancel", replaceRootRt, "교체 취소", 26f);
            Anchor(replaceCancel.Item1, V(0, 0), V(0, 0), V(840, 404), V(1080, 468));
            replaceCancel.Item1.GetComponent<Image>().color = new Color32(0x5A, 0x2E, 0x34, 0xFF);
            replaceCancel.Item1.Find("Label").GetComponent<TMP_Text>().color = deskInk;
            AccentButton(replaceCancel, deskInk);
            replaceRoot.SetActive(false);

            // ---- 가설 지우기 경고 (쓰레기통) ----
            var confirmRoot = UI("DeleteConfirm", dFrameRt);
            Stretch(confirmRoot.GetComponent<RectTransform>());
            var confirmPanel = Img("Panel", confirmRoot.transform, new Color32(0x16, 0x10, 0x0D, 0xF6));
            Anchor(confirmPanel.rectTransform, V(0, 0), V(0, 0), V(640, 400), V(1280, 680));
            confirmPanel.sprite = _uiSprite; confirmPanel.type = Image.Type.Sliced;
            var confirmOutline = confirmPanel.gameObject.AddComponent<Outline>();
            confirmOutline.effectColor = new Color32(0x8E, 0x1B, 0x16, 0xFF);
            confirmOutline.effectDistance = new Vector2(3f, -3f);
            var confirmText = Text("Message", confirmPanel.rectTransform, "", 28f, deskInk, TextAlignmentOptions.Center);
            confirmText.textWrappingMode = TextWrappingModes.Normal;
            confirmText.lineSpacing = 10f;
            Anchor(confirmText.rectTransform, V(0, 0), V(1, 1), V(40, 112), V(-40, -32));
            var confirmYes = PlainButton("Delete", confirmPanel.rectTransform, "지우기", 24f);
            Anchor(confirmYes.Item1, V(0.5f, 0), V(0.5f, 0), V(-196, 32), V(-20, 92));
            confirmYes.Item1.GetComponent<Image>().color = new Color32(0x8E, 0x1B, 0x16, 0xFF);
            confirmYes.Item1.Find("Label").GetComponent<TMP_Text>().color = deskInk;
            var confirmNo = PlainButton("Cancel", confirmPanel.rectTransform, "취소", 24f);
            Anchor(confirmNo.Item1, V(0.5f, 0), V(0.5f, 0), V(20, 32), V(196, 92));
            confirmNo.Item1.GetComponent<Image>().color = new Color32(0x3A, 0x2F, 0x28, 0xFF);
            confirmNo.Item1.Find("Label").GetComponent<TMP_Text>().color = deskInk;
            confirmRoot.SetActive(false);

            var dossierView = deductScreen.AddComponent<DeductionDossierView>();
            dossierView.Set("group", deductGroup)
                       .Set("overlay", linkRt)
                       .Set("font", _font)
                       .Set("panelSprite", _uiSprite)
                       .Set("evidencePage", evPage.rectTransform)
                       .Set("evidenceBody", evBody)
                       .Set("evidencePager", evPager)
                       .Set("evidencePrev", evPrev.Item2)
                       .Set("evidenceNext", evNext.Item2)
                       .Set("evidenceEmpty", evEmpty)
                       .Set("leadsPage", ldPage.rectTransform)
                       .Set("leadsBody", ldBody)
                       .Set("profileRoot", null)
                       .Set("profilePortrait", null)
                       .Set("profileName", null)
                       .Set("profileText", null)
                       .Set("paperLayout", true)
                       .Set("leadsFront", ldPage)
                       .Set("evidenceFront", evPage)
                       .Set("leadsF1", _art.dossierLeadsF1)
                       .Set("leadsF2", _art.dossierLeadsF2)
                       .Set("leadsPageSprites", new List<DeductionDossierView.SuspectPage>
                       {
                           new DeductionDossierView.SuspectPage { suspectId = "SEPI", sprite = _art.dossierLeadsF1 },
                           new DeductionDossierView.SuspectPage { suspectId = "CAT", sprite = _art.dossierLeadsF2 },
                       })
                       .Set("evidenceF1", _art.dossierEvidenceF1)
                       .Set("evidenceF2", _art.dossierEvidenceF2)
                       .Set("evidenceSlotsF1", evSlotsF1)
                       .Set("evidenceSlotsF2", evSlotsF2)
                       .Set("leadSlots", ldSlots)
                       .Set("frameSprite", _art.hotspotFrame)
                       .Set("gutter", gutterRt)
                       .Set("leadsOnLeft", true)
                       .Set("dateLabel", dDate)
                       .Set("leadsRowLayer", leadsRowLayer)
                       .Set("iconSoftEdge", EnsureBlendMaterial("UI_SoftEdge", "ItIsYou/UI/SoftEdge"))
                       .Set("evidenceRowLayer", evidenceRowLayer)
                       .Set("excerptMaterial", null)   // 2026-12-16: 한글 보조 글꼴에 밑깔림이 고르게 먹지 않아, 글 뒤 종이빛(TextHalo)으로 대신
                       .Set("titleMaterial", DossierTextMaterial("Dossier_Title", new Color(0f, 0f, 0f, 0.6f), new Vector2(0.6f, -0.6f), 0.15f, 0.4f, 0.05f))
                       .Set("paperExcerptSize", 20f)
                       .Set("paperTitleSize", 21f)
                       .Set("leadsPager", ldPager)
                       .Set("leadsPrev", ldPrev.Item2)
                       .Set("leadsNext", ldNext.Item2)
                       .Set("leadsEmpty", ldEmpty)
                       .Set("portraits", new List<DeductionDossierView.PortraitBinding>
                       {
                           new DeductionDossierView.PortraitBinding { suspectId = "SEPI", portrait = _art.SepiOnTalk },
                           new DeductionDossierView.PortraitBinding { suspectId = "CAT", portrait = _art.CatOnTalk },
                       })
                       .Set("lineA", lineA).Set("lineB", lineB).Set("lineC", lineC)
                       .Set("stamp", stampBtn)
                       .Set("stampLabel", stampLabel)
                       .Set("hintLabel", dHint)
                       .Set("backButton", backBtn.Item2)
                       .Set("endButton", endDeductBtn.Item2)
                       .Set("hypothesisList", hypListRt)
                       .Set("ink", inkView)
                       .Set("clockLabel", dClock)
                       .Set("locationLabel", dLocation)
                       .Set("tabs", hypTabs)
                       .Set("scrim", scrimGroup)
                       .Set("banner", bannerGroup)
                       .Set("bannerLabel", bannerLabel)
                       .Set("replaceRoot", replaceRoot)
                       .Set("replacePrompt", replacePrompt)
                       .Set("replaceTitle", newTitle)
                       .Set("replaceCancel", replaceCancel.Item2)
                       .Set("confirmRoot", confirmRoot)
                       .Set("confirmText", confirmText)
                       .Set("confirmYes", confirmYes.Item2)
                       .Set("confirmNo", confirmNo.Item2);

            // ======================================================= 게임오버 화면
            // 컷씬 #GameOver 자리. 복귀 지점은 실패한 페이즈의 시작(조합 실패 → 조합 시작).

            var gameOverScreen = UI("Screen_GameOver", root);
            Stretch(gameOverScreen.GetComponent<RectTransform>());
            var goScrim = Img("Scrim", gameOverScreen.transform, new Color(0f, 0f, 0f, 0.82f));
            Stretch(goScrim.rectTransform);
            var goPanel = Img("Panel", gameOverScreen.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            Anchor(goPanel.rectTransform, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-360f, -220f), V(360f, 220f));
            var goTitle = Text("Title", goPanel.rectTransform, "게임 오버", T.Display, P.Alarm, TextAlignmentOptions.Center);
            Anchor(goTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad, -L.Unit * 14), V(-L.Pad, -L.Unit * 4));
            var goBody = Text("Body", goPanel.rectTransform, "", T.Body, P.Ink, TextAlignmentOptions.Center);
            goBody.textWrappingMode = TextWrappingModes.Normal;
            Anchor(goBody.rectTransform, V(0, 0), V(1, 1), V(L.Pad * 2, L.Unit * 14), V(-L.Pad * 2, -L.Unit * 15));
            // 단서 수집부터 다시 · 불러오기 · 타이틀로 (2026-11-27)
            var goRetry = PlainButton("Retry", goPanel.rectTransform, "단서 수집부터 다시", T.Choice);
            Anchor(goRetry.Item1, V(0.5f, 0), V(0.5f, 0), V(-336f, L.Unit * 4), V(-120f, L.Unit * 4 + 56f));
            var goLoad = PlainButton("Load", goPanel.rectTransform, "불러오기", T.Choice);
            Anchor(goLoad.Item1, V(0.5f, 0), V(0.5f, 0), V(-104f, L.Unit * 4), V(104f, L.Unit * 4 + 56f));
            var goTitleBtn = PlainButton("ToTitle", goPanel.rectTransform, "타이틀로", T.Choice);
            Anchor(goTitleBtn.Item1, V(0.5f, 0), V(0.5f, 0), V(120f, L.Unit * 4), V(336f, L.Unit * 4 + 56f));

            // ======================================================= 엔딩 화면
            // 엔딩 분기 컷씬(지목 결과마다) → 엔딩 컷씬(#End) — 화면 전체에 한 장씩, 누르면 다음 장.
            // 다 보면 마지막 장 위에 지목 결과 한 줄과 '타이틀로'.

            var endingScreen = UI("Screen_Ending", root);
            Stretch(endingScreen.GetComponent<RectTransform>());
            var endBg = Img("Backdrop", endingScreen.transform, new Color32(0x0F, 0x11, 0x14, 0xFF));
            Stretch(endBg.rectTransform);
            Art(endBg, _art.endingBackground, _art.endingBackgroundPlace);

            // 컷은 화면을 꽉 덮는다(비율이 조금 달라도 빈 띠 없이 가장자리만 살짝 잘림).
            var endCutA = Img("CutA", endingScreen.transform, Color.white);
            Stretch(endCutA.rectTransform);
            endCutA.raycastTarget = false;
            endCutA.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var endCutB = Img("CutB", endingScreen.transform, Color.white);
            Stretch(endCutB.rectTransform);
            endCutB.raycastTarget = false;
            endCutB.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            var endAdvance = PlainButton("AdvanceArea", endingScreen.transform, "", T.Caption);
            Stretch(endAdvance.Item1);
            var endAdvanceImg = endAdvance.Item1.GetComponent<Image>();
            endAdvanceImg.color = new Color(0f, 0f, 0f, 0f);
            endAdvanceImg.sprite = null;
            endAdvance.Item2.transition = Selectable.Transition.None;
            endAdvance.Item1.Find("Label").gameObject.SetActive(false);

            var endHint = Text("AdvanceHint", endingScreen.transform, "다음  ▼", T.Caption,
                new Color32(0xB8, 0xB4, 0xAA, 0xFF), TextAlignmentOptions.Right);
            Anchor(endHint.rectTransform, V(1, 0), V(1, 0), V(-L.Gutter - 200f, L.Gutter), V(-L.Gutter, L.Gutter + 40f));
            endHint.raycastTarget = false;

            var endResult = UI("Result", endingScreen.transform);
            Stretch(endResult.GetComponent<RectTransform>());
            var endResultGroup = endResult.AddComponent<CanvasGroup>();
            var endShade = Img("Shade", endResult.transform, new Color(0f, 0f, 0f, 0.62f));
            Anchor(endShade.rectTransform, V(0, 0.5f), V(1, 0.5f), V(0, -L.Unit * 26), V(0, L.Unit * 26));
            endShade.raycastTarget = false;
            var endTitle = Text("Title", endResult.transform, "엔딩", T.Display, P.Brass, TextAlignmentOptions.Center);
            Anchor(endTitle.rectTransform, V(0, 0.5f), V(1, 0.5f), V(0, L.Unit * 8), V(0, L.Unit * 20));
            var endBody = Text("Body", endResult.transform, "", T.Body, P.Ink, TextAlignmentOptions.Center);
            endBody.textWrappingMode = TextWrappingModes.Normal;
            Anchor(endBody.rectTransform, V(0.2f, 0.5f), V(0.8f, 0.5f), V(0, -L.Unit * 12), V(0, L.Unit * 6));
            var endTitleBtn = PlainButton("ToTitle", endResult.transform, "타이틀로", T.Choice);
            Anchor(endTitleBtn.Item1, V(0.5f, 0), V(0.5f, 0), V(-140f, L.Unit * 12), V(140f, L.Unit * 12 + 56f));

            // =================================================== 사건 이전 화면
            // 기획서의 [게임플레이 배경_캐릭터 씬]. 사건이 터지기 전의 객실이며,
            // 사건 직후의 인트로 대사도 같은 배경 위에서 이어진다.

            var talkScreen = UI("Screen_Talk", root);
            var talkRt = talkScreen.GetComponent<RectTransform>();
            Stretch(talkRt);   // 평범한 대화 구간은 배경이 화면 전체를 쓴다

            var talkBg = Img("Backdrop", talkRt, new Color32(0x1E, 0x22, 0x27, 0xFF));
            Stretch(talkBg.rectTransform);
            talkBg.raycastTarget = false;

            var talkTag = Text("Tag", talkBg.rectTransform, "객실  —  게임플레이 배경 (아트 대기)",
                T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.Center);
            Anchor(talkTag.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
            Art(talkBg, _art.roomBackground, _art.roomBackgroundPlace, false, talkTag);

            var talkSepi = Img("Sepi_Placeholder", talkRt, new Color32(0x33, 0x39, 0x41, 0xFF));
            Anchor(talkSepi.rectTransform, V(TalkSepiX0, 0f), V(TalkSepiX1, TalkSepiTop), Vector2.zero, Vector2.zero);   // 2026-12-03 가운데 · 크게
            talkSepi.raycastTarget = false;
            var talkSepiTag = Text("Label", talkSepi.rectTransform, "세피\n(아트 대기)", T.Caption,
                P.InkSoft, TextAlignmentOptions.Center);
            Stretch(talkSepiTag.rectTransform);
            if (UseLive2D) { talkSepi.color = new Color(1f, 1f, 1f, 0f); talkSepiTag.gameObject.SetActive(false); Live2DOutput(talkSepi.rectTransform, Live2DTalkZoom, Live2DTalkSink); }
            else Art(talkSepi, _art.SepiOnTalk, _art.sepiTalkPlace, false, talkSepiTag);

            var talkCat = Img("Cat_Placeholder", talkRt, new Color32(0x2A, 0x2F, 0x36, 0xFF));
            Anchor(talkCat.rectTransform, V(0.18f, 0.08f), V(0.34f, 0.34f), Vector2.zero, Vector2.zero);
            talkCat.raycastTarget = false;
            var talkCatTag = Text("Label", talkCat.rectTransform, "검은 고양이\n(아트 대기)", T.Caption,
                new Color32(0x6E, 0x74, 0x7B, 0xFF), TextAlignmentOptions.Center);
            Stretch(talkCatTag.rectTransform);
            if (UseCatLive2D)
            {
                // 2026-12-16 고양이 Live2D — 판은 투명하게, 그 위에 Live2D 그림.
                talkCat.color = new Color(1f, 1f, 1f, 0f); talkCatTag.gameObject.SetActive(false);
                CatLive2DOutput(talkCat.rectTransform, CatTalkZoom, CatTalkSink);
            }
            else Art(talkCat, _art.CatOnTalk, _art.catTalkPlace, false, talkCatTag);
            // 서 있는 인물은 대사 묶음마다 켜고 끈다(StandStageView) — 자리마다 CanvasGroup 으로 흐리고 감춘다.
            var talkSepiGroup = talkSepi.gameObject.AddComponent<CanvasGroup>();
            var talkCatGroup = talkCat.gameObject.AddComponent<CanvasGroup>();

            // ================================================== 인트로 대화 (기차역)
            // 인트로 카툰이 끝난 뒤 기차에 오르기 전까지의 대화. 대사창은 위와 같고 배경만 기차역이다.
            // 세피가 다가와 인사하는 장면이라 세피만 서 있다(고양이는 아직 없다).
            var preludeScreen = UI("Screen_Prelude", root);
            var preludeRt = preludeScreen.GetComponent<RectTransform>();
            Stretch(preludeRt);

            var preludeBg = Img("Backdrop", preludeRt, new Color32(0x22, 0x24, 0x22, 0xFF));
            Stretch(preludeBg.rectTransform);
            preludeBg.raycastTarget = false;
            var preludeTag = Text("Tag", preludeBg.rectTransform, "기차역  —  인트로 대화 배경 (아트 대기)",
                T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.Center);
            Anchor(preludeTag.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
            if (_art.preludeBackground != null)
                Art(preludeBg, _art.preludeBackground, _art.preludeBackgroundPlace, false, preludeTag);
            else
                Art(preludeBg, _art.titleBackground, _art.titleBackgroundPlace, false, preludeTag);

            var preludeSepi = Img("Sepi_Placeholder", preludeRt, new Color32(0x33, 0x39, 0x41, 0xFF));
            Anchor(preludeSepi.rectTransform, V(TalkSepiX0, 0f), V(TalkSepiX1, TalkSepiTop), Vector2.zero, Vector2.zero);   // 2026-12-03 가운데 · 크게
            preludeSepi.raycastTarget = false;
            var preludeSepiTag = Text("Label", preludeSepi.rectTransform, "세피\n(아트 대기)", T.Caption,
                P.InkSoft, TextAlignmentOptions.Center);
            Stretch(preludeSepiTag.rectTransform);
            if (UseLive2D) { preludeSepi.color = new Color(1f, 1f, 1f, 0f); preludeSepiTag.gameObject.SetActive(false); Live2DOutput(preludeSepi.rectTransform, Live2DTalkZoom, Live2DTalkSink); }
            else Art(preludeSepi, _art.SepiOnTalk, _art.sepiTalkPlace, false, preludeSepiTag);
            var preludeSepiGroup = preludeSepi.gameObject.AddComponent<CanvasGroup>();

            // ---- [일러스트 컷씬#1] ----
            var cutsceneScreen = UI("Screen_Cutscene", root);
            var cutsceneRt = cutsceneScreen.GetComponent<RectTransform>();
            Stretch(cutsceneRt);

            var cutsceneImg = Img("Image", cutsceneRt, new Color32(0x15, 0x18, 0x1C, 0xFF));
            Stretch(cutsceneImg.rectTransform);
            cutsceneImg.raycastTarget = false;

            var cutsceneLabel = Text("Label", cutsceneRt, "", T.Display,
                new Color32(0x5A, 0x61, 0x69, 0xFF), TextAlignmentOptions.Center);
            cutsceneLabel.textWrappingMode = TextWrappingModes.Normal;
            Anchor(cutsceneLabel.rectTransform, V(0.1f, 0.35f), V(0.9f, 0.65f), Vector2.zero, Vector2.zero);

            cutsceneLabel.text = chapter.CutsceneName;
            GameObject recallOverlay = null;
            if (_art.recallOverlay != null)
            {
                // 회상씬(E#1 ~ E#3)에서만 그림 위에 덮는 빛바랜 질감.
                var recall = Img("RecallFilter", cutsceneRt, Color.white);
                Stretch(recall.rectTransform);
                recall.sprite = _art.recallOverlay; recall.type = Image.Type.Simple;
                recall.raycastTarget = false;
                recallOverlay = recall.gameObject;
                recallOverlay.SetActive(false);
            }

            // 회상 그림 위로 위에서 떨어지는 작은 컷 (2026-11-30, 회상E3_2) — 그림과 같은 자리 · 같은 크기, 평소엔 꺼 둔다.
            var cutsceneInset = Img("Inset", cutsceneRt, Color.white);
            Stretch(cutsceneInset.rectTransform);
            cutsceneInset.raycastTarget = false;
            cutsceneInset.preserveAspect = true;
            cutsceneInset.gameObject.SetActive(false);
            if (recallOverlay != null) recallOverlay.transform.SetAsLastSibling();

            var cutsceneView = cutsceneScreen.AddComponent<CutsceneScreenView>();
            cutsceneView.Set("image", cutsceneImg).Set("label", cutsceneLabel).Set("recallOverlay", recallOverlay).Set("inset", cutsceneInset);
            cutsceneLabel.gameObject.SetActive(chapter.CutsceneImage == null);
            if (chapter.CutsceneImage != null)
            {
                cutsceneImg.sprite = chapter.CutsceneImage;
                cutsceneImg.color = Color.white;
                cutsceneImg.preserveAspect = true;
            }

            // ================================================== 용의자 선택 화면
            // 심문과 같은 구획을 쓴다. 좌측은 대화 구간처럼 비워 두고,
            // 가운데 무대에 두 사람이 나란히 앉아 있다.

            var selectScreen = UI("Screen_SuspectSelect", root);
            var selectRt = selectScreen.GetComponent<RectTransform>();
            // 단서 패널 앞에서 멈춘다. 배경이 화면 끝까지 가면 목록을 덮어 버린다.
            Anchor(selectRt, V(0, 0), V(1, 1), V(L.Gutter, L.BandBottom), V(L.ClueLeft - L.Gap, L.BandTop));

            var selectBg = Img("Backdrop", selectRt, new Color32(0x1E, 0x22, 0x27, 0xFF));
            Stretch(selectBg.rectTransform);
            selectBg.raycastTarget = false;

            var selectTag = Text("Tag", selectBg.rectTransform, "객실  —  게임플레이 배경 (아트 대기)",
                T.Caption, new Color32(0x4A, 0x50, 0x57, 0xFF), TextAlignmentOptions.Center);
            Anchor(selectTag.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
            Art(selectBg, _art.StageOrRoom, _art.stageBackgroundPlace, false, selectTag);

            var selectPrompt = Text("Prompt", selectRt, "", T.Body, P.Brass, TextAlignmentOptions.Center);
            Anchor(selectPrompt.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 14), V(0, -L.Unit * 7));
            PromptBand(selectPrompt);

            var suspectCards = BuildSuspectCards(selectRt);
            // 2026-12-16 제작자: '…먼저 사람부터 상대하지.' 같은 사유 글은 대화 중엔 숨기고 고를 차례에만 띄운다.
            foreach (var c in suspectCards) c.Set("stateLabelOnlyWhenArmed", true);

            // 「추론 진행하기」 — 추론에서 「돌아가기」로 넘어왔을 때만. 대사창(수첩) 오른쪽 끝 바로 위.
            var toDeductionBtn = PlainButton("ToDeduction", selectRt, "추론 진행하기", T.Choice);
            // 2026-12-04 수첩이 가운데로 옮겨져 — 오른쪽 끝(우측 패널 앞)에 맞춘다.
            var toDeductionBottom = NotebookBottom + 224f - L.BandBottom + 16f;
            Anchor(toDeductionBtn.Item1, V(1, 0), V(1, 0), V(-300f, toDeductionBottom), V(0f, toDeductionBottom + 64f));
            toDeductionBtn.Item1.GetComponent<Image>().color = new Color32(0x5A, 0x2E, 0x34, 0xFF);   // 「돌아가기」「추리를 마친다」와 같은 색
            toDeductionBtn.Item1.Find("Label").GetComponent<TMP_Text>().color = new Color32(0xF2, 0xEA, 0xDC, 0xFF);
            toDeductionBtn.Item1.gameObject.SetActive(false);

            // 2차 심문 — 상대를 고른 뒤 들고 갈 가설을 고르는 덧창.
            var hypPickRoot = UI("HypothesisPick", selectRt);
            Stretch(hypPickRoot.GetComponent<RectTransform>());
            var hypPickScrim = Img("Scrim", hypPickRoot.transform, new Color(0f, 0f, 0f, 0.6f));
            Stretch(hypPickScrim.rectTransform);
            var hypPickPanel = Img("Panel", hypPickRoot.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            Anchor(hypPickPanel.rectTransform, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-360f, -200f), V(360f, 200f));
            var hypPickPrompt = Text("Prompt", hypPickPanel.rectTransform, "", T.Body, P.Ink, TextAlignmentOptions.Center);
            Anchor(hypPickPrompt.rectTransform, V(0, 1), V(1, 1), V(L.Pad, -L.Unit * 11), V(-L.Pad, -L.Unit * 4));
            var hypPickList = UI("List", hypPickPanel.rectTransform);
            var hypPickListRt = hypPickList.GetComponent<RectTransform>();
            Anchor(hypPickListRt, V(0, 0), V(1, 1), V(L.Pad * 2, L.Pad), V(-L.Pad * 2, -L.Unit * 12));
            var hvlg = hypPickList.AddComponent<VerticalLayoutGroup>();
            hvlg.spacing = L.Unit;
            hvlg.childControlHeight = false;
            hvlg.childControlWidth = true;
            hvlg.childForceExpandWidth = true;
            hvlg.childForceExpandHeight = false;
            hvlg.childAlignment = TextAnchor.UpperCenter;
            hypPickRoot.SetActive(false);

            // ================================================== 클로즈업 팝업
            // 수집 페이즈에서 오브젝트를 누르면 화면 중앙에 뜨는 이미지. 대사창보다 아래에 둔다 —
            // 설명 대사가 팝업 위로 읽혀야 하기 때문이다.
            var closeUpRoot = UI("CloseUpPopup", root);
            Stretch(closeUpRoot.GetComponent<RectTransform>());

            var closeUpScrim = Img("Scrim", closeUpRoot.transform, new Color(0f, 0f, 0f, 0.55f));
            Stretch(closeUpScrim.rectTransform);

            var closeUpPanel = Img("Panel", closeUpRoot.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            Anchor(closeUpPanel.rectTransform, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-344f, -232f), V(344f, 296f));

            var closeUpImg = Img("Image", closeUpPanel.rectTransform, new Color32(0x2E, 0x34, 0x3B, 0xFF));
            Anchor(closeUpImg.rectTransform, V(0, 0), V(1, 1), V(L.Pad, L.Unit * 9), V(-L.Pad, -L.Pad));
            closeUpImg.preserveAspect = true;
            closeUpImg.raycastTarget = false;

            var closeUpPlaceholder = Text("Placeholder", closeUpImg.rectTransform, "(이미지 대기)", T.Caption,
                new Color32(0x6E, 0x74, 0x7B, 0xFF), TextAlignmentOptions.Center);
            closeUpPlaceholder.textWrappingMode = TextWrappingModes.Normal;
            Stretch(closeUpPlaceholder.rectTransform);

            if (_art.closeupFrame != null)
            {
                // UI 스킨: 그림 둘레 액자 틀(가운데는 비어 있어 그림이 보인다).
                var frame = Img("Frame", closeUpPanel.rectTransform, Color.white);
                frame.sprite = _art.closeupFrame; frame.type = Image.Type.Sliced; frame.raycastTarget = false;
                Anchor(frame.rectTransform, V(0, 0), V(1, 1), V(L.Pad - 18f, L.Unit * 9 - 18f), V(-L.Pad + 18f, -L.Pad + 18f));
                UiSkin.Panel(closeUpPanel, small: true);
            }

            var closeUpCaption = Text("Caption", closeUpPanel.rectTransform, "", T.Choice, P.Ink, TextAlignmentOptions.Center);
            Anchor(closeUpCaption.rectTransform, V(0, 0), V(1, 0), V(L.Pad, L.Unit * 3), V(-L.Pad, L.Unit * 8));

            var closeUpHint = Text("Hint", closeUpPanel.rectTransform, "누르면 닫힘", T.Caption, P.InkSoft, TextAlignmentOptions.Right);
            Anchor(closeUpHint.rectTransform, V(0, 0), V(1, 0), V(L.Pad, L.Unit * 0.5f), V(-L.Pad, L.Unit * 3));

            var closeUpView = closeUpRoot.AddComponent<CloseUpPopup>();
            closeUpView.Set("root", closeUpRoot)
                       .Set("image", closeUpImg)
                       .Set("caption", closeUpCaption)
                       .Set("placeholder", closeUpPlaceholder)
                       .Set("continueHint", closeUpHint.gameObject);

            // ================================================== 일러스트 팝업
            // 대사 한 줄에 그림이 붙어 있으면 그 줄에서 떠오른다 — 예: 객실로 돌아왔을 때의 Scene#2.
            // 대사창보다 아래에 둬서 글이 그림 위로 읽히게 한다. 자리는 UI 편집기로(Frame).
            var illuRoot = UI("IllustrationPopup", root);
            Stretch(illuRoot.GetComponent<RectTransform>());
            var illuGroup = illuRoot.AddComponent<CanvasGroup>();
            illuGroup.alpha = 0f; illuGroup.blocksRaycasts = false; illuGroup.interactable = false;
            // 2026-10-24 2차(제작자): 앞의 컷씬(#1)처럼 화면 전체에 띄운다 — 어두운 바탕 위에 그림을 꽉 채우고, 글은 아래 대사창으로 읽힌다.
            var illuScrim = Img("Scrim", illuRoot.transform, new Color32(0x15, 0x18, 0x1C, 0xFF));
            Stretch(illuScrim.rectTransform);
            illuScrim.raycastTarget = false;
            var illuFrame = Img("Frame", illuRoot.transform, new Color(0f, 0f, 0f, 0f));
            Stretch(illuFrame.rectTransform);
            illuFrame.raycastTarget = false;
            illuFrame.gameObject.AddComponent<RectMask2D>();
            var illuFit = UI("Fit", illuFrame.rectTransform);
            Stretch(illuFit.GetComponent<RectTransform>());
            var illuFitter = illuFit.AddComponent<AspectRatioFitter>();
            illuFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            illuFitter.aspectRatio = 16f / 9f;
            var illuImg = Img("Image", illuFit.transform, Color.white);
            Stretch(illuImg.rectTransform);
            illuImg.preserveAspect = false;
            illuImg.raycastTarget = false;
            var illuView = illuRoot.AddComponent<IllustrationPopupView>();
            illuView.Set("dialogue", presenter).Set("group", illuGroup)
                    .Set("frame", illuFrame.rectTransform).Set("image", illuImg)
                    .Set("fitter", illuFitter).Set("startScale", 1f);

            // 대사창은 새로 만든 전면 배경들보다 위에 있어야 한다.
            dialoguePanel.transform.SetAsLastSibling();
            handsRoot.transform.SetAsLastSibling();   // 심문 화면 안에서 맨 위 — 그래도 수첩 대사창(화면 루트)보다는 아래
            bubbleRoot.transform.SetAsLastSibling();
            cineRoot.transform.SetAsLastSibling();
            topBar.transform.SetAsLastSibling();
            titleHost.transform.SetAsLastSibling();

            // ================================================== 대화 도구
            // LOG(좌하) · SKIP ▶ · AUTO(우하) · 톱니(우상). 평범한 대화 구간에서만 나타난다.
            var toolbar = UI("DialogueToolbar", root);
            var toolbarRt = toolbar.GetComponent<RectTransform>();
            Stretch(toolbarRt);

            var logBtn = PlainButton("LogButton", toolbarRt, "LOG", T.Caption);
            Anchor(logBtn.Item1, V(0, 0), V(0, 0), V(L.Gutter, 32f), V(L.Gutter + 80f, 32f + 112f));   // 2026-12-03 아이콘 크게
            StyleCinematicButton(logBtn);

            var autoBtn = PlainButton("AutoButton", toolbarRt, "AUTO", T.Caption);
            Anchor(autoBtn.Item1, V(1, 0), V(1, 0), V(-L.Gutter - AutoW, 32f), V(-L.Gutter, 32f + AutoH));
            StyleCinematicButton(autoBtn);

            var skipBtn = PlainButton("SkipButton", toolbarRt, "SKIP  ▶", T.Caption);
            // SKIP 은 AUTO 바로 위 — 대사창 오른쪽 위 부근 (2026-12-04 제작자: 대사창 화살표와 겹치지 않게).
            Anchor(skipBtn.Item1, V(1, 0), V(1, 0), V(-L.Gutter - SkipW, SkipBottom), V(-L.Gutter, SkipBottom + SkipH));
            StyleCinematicButton(skipBtn);
            Object.DestroyImmediate(skipBtn.Item2);                // 누르고 있는 동안만 켜지므로 Button 대신 HoldButton
            var skipHold = skipBtn.Item1.gameObject.AddComponent<HoldButton>();

            // UI 스킨: AUTO = 구슬이 미끄러지는 알약 토글, SKIP = ▶▶ 아이콘 + 글자(밝기로 켜짐 표시).
            AutoToggleView autoToggle = null;
            Image skipIcon = null;
            if (_art.autoTrackOff != null && _art.autoTrackOn != null && _art.autoKnobOff != null && _art.autoKnobOn != null)
                autoToggle = BuildAutoToggle(autoBtn);
            if (_art.skipIconOff != null && _art.skipIconOn != null)
                skipIcon = BuildSkipLook(skipBtn);

            var gearBtn = PlainButton("GearButton", toolbarRt, "설정", T.Caption);
            Anchor(gearBtn.Item1, V(1, 1), V(1, 1), V(-L.Gutter - 88f, -L.Gutter - 88f), V(-L.Gutter, -L.Gutter));
            StyleCinematicButton(gearBtn);
            ArtIcon(logBtn, _art.iconLog);
            ArtIcon(gearBtn, _art.iconSettings);

            // ---- 대화창 아래 가운데 — Q.SAVE · Q.LOAD · SAVE · LOAD · CONFIG (2026-12-13 QA) ----
            var quickBar = UI("QuickBar", toolbarRt);
            var quickRt = quickBar.GetComponent<RectTransform>();
            Anchor(quickRt, V(0.5f, 0), V(0.5f, 0), V(-330f, 34f), V(330f, 62f));   // 아래 테두리 선(바닥에서 ~20) 바로 위 — 선 · 장식과 겹치지 않게
            var quickRow = quickBar.AddComponent<HorizontalLayoutGroup>();
            quickRow.spacing = 30f;
            quickRow.childAlignment = TextAnchor.MiddleCenter;
            quickRow.childControlWidth = true; quickRow.childControlHeight = true;
            quickRow.childForceExpandWidth = false; quickRow.childForceExpandHeight = true;
            var quickShadow = EnsureShadowTextMaterial();   // 2026-12-13 제작자: 테두리 그림과 겹쳐 안 보임 — 글자 뒤 그림자
            Button QuickButton(string name, string label)
            {
                var b = PlainButton(name, quickRt, label, 19f);
                var img = b.Item1.GetComponent<Image>();
                img.sprite = null; img.color = new Color(0f, 0f, 0f, 0f);   // 글자만 — 투명한 칸이 클릭을 받는다
                var lbl = b.Item1.Find("Label").GetComponent<TMP_Text>();
                lbl.color = Color.white; lbl.characterSpacing = 3f;
                if (quickShadow != null) lbl.fontSharedMaterial = quickShadow;
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                b.Item2.targetGraphic = lbl;
                var c = b.Item2.colors;
                c.normalColor = new Color(0.90f, 0.87f, 0.80f, 0.92f);
                c.highlightedColor = new Color(1f, 0.90f, 0.66f, 1f);
                c.selectedColor = c.normalColor;
                c.pressedColor = Color.white;
                c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.3f);
                b.Item2.colors = c;
                var le = b.Item1.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = label.Length * 13f + 12f;
                return b.Item2;
            }
            var qSaveBtn = QuickButton("QSave", "Q.SAVE");
            var qLoadBtn = QuickButton("QLoad", "Q.LOAD");
            var saveBtnQ = QuickButton("Save", "SAVE");
            var loadBtnQ = QuickButton("Load", "LOAD");
            var configBtnQ = QuickButton("Config", "CONFIG");
            var quickToast = Text("QuickToast", toolbarRt, "", 18f, new Color32(0xF4, 0xEC, 0xDC, 0xFF), TextAlignmentOptions.Center);
            quickToast.raycastTarget = false;
            if (quickShadow != null) quickToast.fontSharedMaterial = quickShadow;
            Anchor(quickToast.rectTransform, V(0.5f, 0), V(0.5f, 0), V(-300f, 56f), V(300f, 82f));
            quickToast.alpha = 0f;

            // ---- 오른쪽 위 테두리 모서리 + 큰 톱니 (2026-12-03 제작자: 늘 맨 위) ----
            // 모서리 그림(UI_Frame_Up)의 둥근 어두운 자리에 톱니를 얹는다. 이 톱니가 모든 화면의 설정 버튼이 된다.
            // 테두리를 숨기는 화면(컷씬 · 엔딩 · 게임오버)에서는 대화 도구의 작은 톱니가 대신 나온다.
            Button cornerGear = null;
            ScreenFrameView screenCornerView = null;
            if (_art.frameCornerTopRight != null)
            {
                const float fs = 1920f / 1672f;   // 원본(1672×941) → 화면(1920×1080)
                var screenCorner = UI("ScreenCorner", root);
                var scRt = screenCorner.GetComponent<RectTransform>();
                Stretch(scRt);
                screenCorner.AddComponent<CanvasGroup>();
                var corner = Img("CornerTopRight", scRt, Color.white);
                corner.sprite = _art.frameCornerTopRight; corner.raycastTarget = false;
                var cw = _art.frameCornerTopRight.rect.width * fs; var ch = _art.frameCornerTopRight.rect.height * fs;
                Anchor(corner.rectTransform, V(1, 1), V(1, 1), V(-3f * fs - cw, -3f * fs - ch), V(-3f * fs, -3f * fs));

                var big = PlainButton("GearButton", corner.rectTransform, "설정", T.Caption);
                var gx = CornerGearCenter.x * fs; var gy = -CornerGearCenter.y * fs;
                Anchor(big.Item1, V(0, 1), V(0, 1), V(gx - CornerGearSize * 0.5f, gy - CornerGearSize * 0.5f), V(gx + CornerGearSize * 0.5f, gy + CornerGearSize * 0.5f));
                StyleCinematicButton(big);
                ArtIcon(big, _art.iconSettings);
                cornerGear = big.Item2;

                // 2026-12-04 제작자: 우측 패널이 뜨는 화면(수집 · 용의자 고르기 · 심문 · 지목)에서는 모서리가 패널 뒤로 빠지고
                // (화면 테두리 'ScreenFrame' 안의 같은 그림이 패널 뒤에 남는다), 설정은 우측 패널 오른쪽 아래 톱니로.
                screenCornerView = screenCorner.AddComponent<ScreenFrameView>()
                    .Set("clickable", true)
                    .Set("hiddenIn", new List<GamePhase>(SidePanelPhases) { GamePhase.None, GamePhase.GameOver })
                    .Set("showWhenHidden", new List<GameObject> { gearBtn.Item1.gameObject });
            }

            // ---- 로그 창 ----
            // 로그를 여는 순간만큼은 뒤의 장면을 눌러도 아무 일이 없어야 한다.
            var logRoot = UI("DialogueLog", root);
            var logRootRt = logRoot.GetComponent<RectTransform>();
            Stretch(logRootRt);

            var logScrim = Img("Scrim", logRootRt, new Color(0f, 0f, 0f, 0.66f));
            Stretch(logScrim.rectTransform);

            var logPanel = Img("Panel", logRootRt, new Color32(0x16, 0x19, 0x1D, 0xFF));
            var logRt = logPanel.rectTransform;
            Anchor(logRt, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-560f, -368f), V(560f, 368f));
            UiSkin.Panel(logPanel, small: false);

            var logTitle = Text("Title", logRt, "지난 대사", T.Label, P.Brass, TextAlignmentOptions.Left);
            Spaced(logTitle);
            Anchor(logTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 9), V(-L.Pad * 2, -L.Unit * 4));

            var logRule = Img("Rule", logRt, P.Rule);
            Anchor(logRule.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 11), V(-L.Pad * 2, -L.Unit * 11 + 2f));
            logRule.raycastTarget = false;
            UiSkin.Divider(logRule);

            var logScroll = BuildScroll("Scroll", logRt, V(L.Pad * 2, L.Unit * 11), V(-L.Pad * 2, -L.Unit * 13));
            var logBody = Text("Body", logScroll.content, "", T.Choice, P.Ink, TextAlignmentOptions.TopLeft);
            logBody.textWrappingMode = TextWrappingModes.Normal;
            logBody.lineSpacing = 12f;

            var logEmpty = Text("Empty", logRt, "아직 지나간 대사가 없습니다.", T.Caption, P.InkSoft,
                TextAlignmentOptions.Center);
            Anchor(logEmpty.rectTransform, V(0, 0.5f), V(1, 0.5f), V(0, -L.Unit * 3), V(0, L.Unit * 3));

            var logClose = PlainButton("Close", logRt, "닫기", T.Choice);
            Anchor(logClose.Item1, V(0.5f, 0), V(0.5f, 0), V(-96f, L.Unit * 3), V(96f, L.Unit * 3 + 56f));

            // ---- 창을 숨긴 동안 화면을 덮는 투명 버튼 ----
            var catcher = PlainButton("RestoreCatcher", root, "", T.Caption);
            Stretch(catcher.Item1);
            var catcherImg = catcher.Item1.GetComponent<Image>();
            catcherImg.color = new Color(0f, 0f, 0f, 0f);
            catcherImg.sprite = null;
            var catcherColors = catcher.Item2.colors;
            catcherColors.highlightedColor = Color.white;
            catcherColors.pressedColor = Color.white;
            catcher.Item2.colors = catcherColors;
            catcher.Item1.Find("Label").gameObject.SetActive(false);

            var catcherHint = Text("Hint", catcher.Item1, "아무 곳이나 누르면 대화창이 돌아옵니다",
                T.Caption, new Color32(0x8A, 0x90, 0x98, 0xFF), TextAlignmentOptions.BottomRight);
            Anchor(catcherHint.rectTransform, V(0.4f, 0), V(1, 0), V(0, L.Gutter), V(-L.Gutter, L.Gutter + 32f));

            // ================================================== 단서 열람창
            // 〈시스템 기획〉: 기존 화면이 반투명하게 어두워지며, 화면 중앙에 단서의 이미지 및
            // 우측에 스크롤 가능한 텍스트 툴팁 창이 팝업된다. 강조 구간을 누르면 단서 오브젝트가 된다.
            var readingRoot = UI("ClueReadingWindow", root);
            Stretch(readingRoot.GetComponent<RectTransform>());

            var readingScrim = Img("Scrim", readingRoot.transform, new Color(0f, 0f, 0f, 0.72f));
            Stretch(readingScrim.rectTransform);

            var readingPanel = Img("Panel", readingRoot.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            var readingRt = readingPanel.rectTransform;
            Anchor(readingRt, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-640f, -360f), V(640f, 360f));

            var readingImg = Img("Image", readingRt, new Color32(0x2E, 0x34, 0x3B, 0xFF));
            Anchor(readingImg.rectTransform, V(0, 0), V(0.5f, 1), V(L.Pad * 2, L.Unit * 12), V(-L.Unit, -L.Pad * 2));
            readingImg.preserveAspect = true;
            readingImg.raycastTarget = false;
            if (_art.readingWindow != null)
            {
                // UI 스킨: 펼친 서류철. 그림은 왼쪽 액자 구멍 자리(그림 기준 비율)에 맞춘다.
                readingPanel.sprite = _art.readingWindow; readingPanel.type = Image.Type.Simple; readingPanel.color = Color.white;
                Anchor(readingImg.rectTransform, V(0.047f, 0.224f), V(0.455f, 0.778f), V(6f, 6f), V(-6f, -6f));
            }

            // 그림 칸 뒤 채움 (2026-12-16 제작자 — 그림 비율이 칸과 달라 가장자리로 팝업 뒤가 뚫려 보였다).
            // 같은 그림을 칸에 꽉 차게 어둡게 깔고, 그 위에 비율을 지킨 그림이 놓인다.
            var readingImgBack = UI("ImageBack", readingRt).AddComponent<RawImage>();
            {
                var src = readingImg.rectTransform; var dst = readingImgBack.rectTransform;
                dst.anchorMin = src.anchorMin; dst.anchorMax = src.anchorMax;
                dst.offsetMin = src.offsetMin - V(3f, 3f); dst.offsetMax = src.offsetMax + V(3f, 3f);
                readingImgBack.raycastTarget = false;
                readingImgBack.transform.SetSiblingIndex(readingImg.transform.GetSiblingIndex());
                readingImgBack.gameObject.AddComponent<ImageCoverBackdrop>().Set("source", readingImg);
            }

            var readingPlaceholder = Text("Placeholder", readingImg.rectTransform, "(이미지 대기)", T.Caption,
                new Color32(0x6E, 0x74, 0x7B, 0xFF), TextAlignmentOptions.Center);
            readingPlaceholder.textWrappingMode = TextWrappingModes.Normal;
            Stretch(readingPlaceholder.rectTransform);

            // 오른쪽 면 여백 (2026-12-13 제작자: 제목 · 본문이 테두리에 붙어 답답하다) — 가운데 접힘에서 40, 오른쪽 · 위 48.
            const float readL = 40f, readR = 48f, readTop = 48f;
            var readingTitle = Text("Title", readingRt, "", T.Display, P.Ink, TextAlignmentOptions.BottomLeft);
            readingTitle.textWrappingMode = TextWrappingModes.NoWrap;
            readingTitle.overflowMode = TextOverflowModes.Ellipsis;
            readingTitle.characterSpacing = 2f;
            Anchor(readingTitle.rectTransform, V(0.5f, 1), V(1, 1), V(readL, -readTop - 52f), V(-readR, -readTop));

            var readingRule = Img("Rule", readingRt, P.Rule);
            Anchor(readingRule.rectTransform, V(0.5f, 1), V(1, 1), V(readL, -readTop - 66f), V(-readR, -readTop - 64f));
            readingRule.raycastTarget = false;
            UiSkin.Divider(readingRule);

            // 본문은 제목 줄 아래 24 띄우고, 닫기 버튼 위 16 까지. 글과 스크롤바 사이 16.
            var readingScroll = BuildScroll("Scroll", readingRt, V(-1f, L.Unit * 13), V(-readR + 12f, -readTop - 90f));
            readingScroll.scroll.GetComponent<RectTransform>().anchorMin = V(0.5f, 0);
            readingScroll.scroll.GetComponent<RectTransform>().offsetMin = V(readL, L.Unit * 13);

            // 가독성: 글자 약간 작게 · 자간 조금 · 행간 넉넉히 · 문단(줄바꿈) 사이 한 줄 반쯤. 글 내용은 건드리지 않는다.
            var readingBody = Text("Body", readingScroll.content, "", T.Body - 2f, P.Ink, TextAlignmentOptions.TopLeft);
            readingBody.textWrappingMode = TextWrappingModes.Normal;
            readingBody.lineSpacing = 26f;
            readingBody.characterSpacing = 1f;
            readingBody.paragraphSpacing = 26f;
            readingBody.margin = new Vector4(0f, 4f, 16f, 12f);
            readingBody.raycastTarget = true;   // 강조 구간을 눌러야 한다
            readingBody.gameObject.AddComponent<TmpLinkClickRelay>();
            // 2026-12-16 제작자: 단서로 정리할 수 있는 구절도 심문처럼 한 글자씩 통통 튄다.
            readingRoot.AddComponent<LinkBounce>().Set("labels", new List<TMP_Text> { readingBody });

            var promoteHint = Text("PromoteHint", readingRt, "", T.Caption, P.Brass, TextAlignmentOptions.BottomLeft);
            Anchor(promoteHint.rectTransform, V(0.5f, 0), V(1, 0), V(readL, L.Unit * 5), V(-readR - 160f, L.Unit * 10));

            var readingClose = PlainButton("Close", readingRt, "닫기", T.Choice);
            Anchor(readingClose.Item1, V(1, 0), V(1, 0), V(-L.Pad * 2 - 144f, L.Unit * 4), V(-L.Pad * 2, L.Unit * 4 + 56f));

            // 글만 보이는 모양 (2026-12-16 제작자) — 정황 · 실마리 · 가설은 왼쪽 그림 없이 팝업 판에 글만.
            var readingLayout = readingPanel.gameObject.AddComponent<ReadingWindowLayout>();
            {
                const float tL = 72f, tR = 72f, tTop = 60f;
                ReadingWindowLayout.Place P2(Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
                    => new ReadingWindowLayout.Place { anchorMin = aMin, anchorMax = aMax, offsetMin = oMin, offsetMax = oMax };
                var ruleRt = readingRule.rectTransform;
                var ruleMidY = (ruleRt.offsetMin.y + ruleRt.offsetMax.y) * 0.5f - (-readTop - 65f);   // 구분선 그림 높이만큼 위아래로 늘린 값 유지
                var ruleHalf = (ruleRt.offsetMax.y - ruleRt.offsetMin.y) * 0.5f;
                var scrollRt = readingScroll.scroll.GetComponent<RectTransform>();
                var entries = new List<ReadingWindowLayout.Entry>
                {
                    new ReadingWindowLayout.Entry { target = readingRt, withPicture = ReadingWindowLayout.Place.Of(readingRt),
                        textOnly = P2(V(0.5f, 0.5f), V(0.5f, 0.5f), V(-480f, -300f), V(480f, 300f)) },
                    new ReadingWindowLayout.Entry { target = readingTitle.rectTransform, withPicture = ReadingWindowLayout.Place.Of(readingTitle.rectTransform),
                        textOnly = P2(V(0, 1), V(1, 1), V(tL, -tTop - 52f), V(-tR, -tTop)) },
                    new ReadingWindowLayout.Entry { target = ruleRt, withPicture = ReadingWindowLayout.Place.Of(ruleRt),
                        textOnly = P2(V(0, 1), V(1, 1), V(tL, -tTop - 65f + ruleMidY - ruleHalf), V(-tR, -tTop - 65f + ruleMidY + ruleHalf)) },
                    new ReadingWindowLayout.Entry { target = scrollRt, withPicture = ReadingWindowLayout.Place.Of(scrollRt),
                        textOnly = P2(V(0, 0), V(1, 1), V(tL, L.Unit * 13), V(-tR + 12f, -tTop - 90f)) },
                    new ReadingWindowLayout.Entry { target = promoteHint.rectTransform, withPicture = ReadingWindowLayout.Place.Of(promoteHint.rectTransform),
                        textOnly = P2(V(0, 0), V(1, 0), V(tL, L.Unit * 5), V(-tR - 160f, L.Unit * 10)) },
                };
                readingLayout.Set("panel", readingPanel)
                             .Set("pictureSprite", readingPanel.sprite)
                             .Set("pictureType", readingPanel.type)
                             .Set("textOnlySprite", _art.windowPanel)
                             .Set("textOnlyType", Image.Type.Sliced)
                             .Set("pictureRoot", readingImg.gameObject)
                             .Set("entries", entries);
            }

            clueTrayView.Set("tooltipRoot", readingRoot)
                        .Set("readingLayout", readingLayout)
                        .Set("tooltipImage", readingImg)
                        .Set("tooltipImagePlaceholder", readingPlaceholder)
                        .Set("tooltipTitle", readingTitle)
                        .Set("tooltipBody", readingBody)
                        .Set("tooltipScroll", readingScroll.scroll)
                        .Set("promoteHint", promoteHint)
                        .Set("closeButton", readingClose.Item2);

            // ================================================== 튜토리얼 팝업
            var popupRoot = UI("TutorialPopup", root);
            Stretch(popupRoot.GetComponent<RectTransform>());

            var popupScrim = Img("Scrim", popupRoot.transform, new Color(0f, 0f, 0f, 0.7f));
            Stretch(popupScrim.rectTransform);

            var popupPanel = Img("Panel", popupRoot.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            var popupRt = popupPanel.rectTransform;
            Anchor(popupRt, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-480f, -320f), V(480f, 320f));
            UiSkin.Panel(popupPanel, small: false);

            var popupTitle = Text("Title", popupRt, "", T.Label, P.Brass, TextAlignmentOptions.Left);
            Spaced(popupTitle);
            Anchor(popupTitle.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 9), V(-L.Pad * 2, -L.Unit * 4));

            var popupRule = Img("Rule", popupRt, P.Rule);
            Anchor(popupRule.rectTransform, V(0, 1), V(1, 1), V(L.Pad * 2, -L.Unit * 11), V(-L.Pad * 2, -L.Unit * 11 + 2f));
            popupRule.raycastTarget = false;

            var popupScroll = BuildScroll("Scroll", popupRt, V(L.Pad * 2, L.Unit * 12), V(-L.Pad * 2, -L.Unit * 13));
            var popupBody = Text("Body", popupScroll.content, "", T.Body, P.Ink, TextAlignmentOptions.TopLeft);
            popupBody.textWrappingMode = TextWrappingModes.Normal;
            popupBody.lineSpacing = 14f;

            var popupPage = Text("Page", popupRt, "", T.Caption, P.InkSoft, TextAlignmentOptions.BottomLeft);
            Anchor(popupPage.rectTransform, V(0, 0), V(0.5f, 0), V(L.Pad * 2, L.Unit * 4), V(0, L.Unit * 10));

            var popupNext = PlainButton("Next", popupRt, "다음", T.Choice);
            Anchor(popupNext.Item1, V(1, 0), V(1, 0), V(-L.Pad * 2 - 160f, L.Unit * 4), V(-L.Pad * 2, L.Unit * 4 + 56f));

            var popupView = popupRoot.AddComponent<TutorialPopupView>();
            popupView.Set("root", popupRoot)
                     .Set("titleLabel", popupTitle)
                     .Set("bodyLabel", popupBody)
                     .Set("pageLabel", popupPage)
                     .Set("scroll", popupScroll.scroll)
                     .Set("nextButton", popupNext.Item2)
                     .Set("nextLabel", popupNext.Item1.Find("Label").GetComponent<TMP_Text>());

            // ================================================== 심문 시작 제목
            var titleRoot = UI("TitleCard", root);
            Stretch(titleRoot.GetComponent<RectTransform>());
            var titleGroup = titleRoot.AddComponent<CanvasGroup>();

            var titleBand = Img("Band", titleRoot.transform, new Color(0f, 0f, 0f, 0.78f));
            Anchor(titleBand.rectTransform, V(0, 0.5f), V(1, 0.5f), V(0, -96f), V(0, 96f));
            if (_art.interrogationBand != null)
            {
                titleBand.sprite = _art.interrogationBand; titleBand.type = Image.Type.Sliced;
                titleBand.color = new Color(1f, 1f, 1f, 0.96f);
            }

            var titleText = Text("Label", titleBand.rectTransform, "", T.Display + 12f, P.Brass, TextAlignmentOptions.Center);
            titleText.characterSpacing = 6f;
            Stretch(titleText.rectTransform);

            var titleCard = titleRoot.AddComponent<TitleCardView>();
            titleCard.Set("group", titleGroup)
                     .Set("card", titleBand.rectTransform)
                     .Set("label", titleText);

            // ================================================== 수집 튜토리얼 — 어둡게 덮고 한 곳만 밝힌다 (2026-10-13 노션)
            var coachRoot = UI("CoachMark", root);
            var coachRt = coachRoot.GetComponent<RectTransform>();
            Stretch(coachRt);
            Image Shade(string name)
            {
                var s = Img(name, coachRt, new Color(0f, 0f, 0f, 0.74f));
                s.raycastTarget = true;   // 구멍 밖은 누르지 못한다
                s.enabled = false;
                return s;
            }
            var shadeT = Shade("Shade_Top"); var shadeB = Shade("Shade_Bottom");
            var shadeL = Shade("Shade_Left"); var shadeR = Shade("Shade_Right");
            var coachCaption = Img("Caption", coachRt, new Color32(0x16, 0x19, 0x1D, 0xF4));
            var coachCaptionRt = coachCaption.rectTransform;
            coachCaptionRt.anchorMin = coachCaptionRt.anchorMax = V(0.5f, 0.5f);
            coachCaptionRt.sizeDelta = V(1280f, 196f);
            coachCaption.sprite = _uiSprite; coachCaption.type = Image.Type.Sliced;
            var coachCaptionOutline = coachCaption.gameObject.AddComponent<Outline>();
            coachCaptionOutline.effectColor = P.Brass;
            coachCaptionOutline.effectDistance = V(2f, -2f);
            var coachText = Text("Text", coachCaptionRt, "", T.Body, P.Ink, TextAlignmentOptions.MidlineLeft);
            coachText.textWrappingMode = TextWrappingModes.Normal;
            coachText.lineSpacing = 10f;
            Anchor(coachText.rectTransform, V(0, 0), V(1, 1), V(40f, 20f), V(-220f, -20f));
            var coachNext = PlainButton("Next", coachCaptionRt, "다음", T.Choice);
            Anchor(coachNext.Item1, V(1, 0.5f), V(1, 0.5f), V(-196f, -30f), V(-28f, 30f));
            coachCaption.gameObject.SetActive(false);
            var coachView = coachRoot.AddComponent<CoachMarkView>();
            coachView.Set("root", coachRt)
                     .Set("top", shadeT).Set("bottom", shadeB).Set("left", shadeL).Set("right", shadeR)
                     .Set("caption", coachCaptionRt)
                     .Set("captionText", coachText)
                     .Set("captionButton", coachNext.Item2)
                     .Set("captionButtonLabel", coachNext.Item1.Find("Label").GetComponent<TMP_Text>());

            // ================================================== 진행 확인 팝업 — [아직 수집하지 못한 …단서 수집을 종료할까요?]
            var gateRoot = UI("ConfirmPopup", root);
            Stretch(gateRoot.GetComponent<RectTransform>());
            var gateScrim = Img("Scrim", gateRoot.transform, new Color(0f, 0f, 0f, 0.62f));
            Stretch(gateScrim.rectTransform);
            var gatePanel = Img("Panel", gateRoot.transform, new Color32(0x16, 0x19, 0x1D, 0xFF));
            Anchor(gatePanel.rectTransform, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-400f, -170f), V(400f, 170f));
            var gateOutline = gatePanel.gameObject.AddComponent<Outline>();
            gateOutline.effectColor = P.Alarm;
            gateOutline.effectDistance = V(2f, -2f);
            UiSkin.Panel(gatePanel, small: true);
            var gateText = Text("Message", gatePanel.rectTransform, "", T.Body, P.Ink, TextAlignmentOptions.Center);
            gateText.textWrappingMode = TextWrappingModes.Normal;
            gateText.lineSpacing = 10f;
            Anchor(gateText.rectTransform, V(0, 0), V(1, 1), V(48f, 112f), V(-48f, -40f));
            var gateYes = PlainButton("Yes", gatePanel.rectTransform, "예", T.Choice);
            Anchor(gateYes.Item1, V(0.5f, 0), V(0.5f, 0), V(-236f, 36f), V(-16f, 96f));
            var gateNo = PlainButton("No", gatePanel.rectTransform, "아니오", T.Choice);
            Anchor(gateNo.Item1, V(0.5f, 0), V(0.5f, 0), V(16f, 36f), V(236f, 96f));
            var gateView = gateRoot.AddComponent<ConfirmPopupView>();
            gateView.Set("root", gateRoot)
                       .Set("message", gateText)
                       .Set("yesButton", gateYes.Item2)
                       .Set("yesLabel", gateYes.Item1.Find("Label").GetComponent<TMP_Text>())
                       .Set("noButton", gateNo.Item2)
                       .Set("noLabel", gateNo.Item1.Find("Label").GetComponent<TMP_Text>());
            gateRoot.SetActive(false);

            // ================================================== 데모 종료 화면 (2026-11-27)
            // 1챕터 인트로 뒤 — 컷씬(임시) 위에 어두운 상자 + "데모를 플레이해주셔서 감사합니다" + 타이틀로 가기 · 불러오기.
            // 대사창 위, 설정 · 일시 정지 아래.
            var demoRoot = UI("DemoEnd", root);
            Stretch(demoRoot.GetComponent<RectTransform>());
            var demoBack = Img("Backdrop", demoRoot.transform, new Color32(0x0F, 0x11, 0x14, 0xFF));
            Stretch(demoBack.rectTransform);
            var demoImg = Img("Image", demoRoot.transform, Color.white);
            Stretch(demoImg.rectTransform);
            demoImg.raycastTarget = false;
            demoImg.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var demoBox = UI("Box", demoRoot.transform);
            Stretch(demoBox.GetComponent<RectTransform>());
            var demoBoxGroup = demoBox.AddComponent<CanvasGroup>();
            var demoShade = Img("Shade", demoBox.transform, new Color(0f, 0f, 0f, 0.72f));
            Anchor(demoShade.rectTransform, V(0.5f, 0.5f), V(0.5f, 0.5f), V(-520f, -200f), V(520f, 200f));
            var demoText = Text("Message", demoShade.rectTransform, "데모를 플레이해주셔서 감사합니다", T.Display, P.Ink, TextAlignmentOptions.Center);
            demoText.textWrappingMode = TextWrappingModes.Normal;
            Anchor(demoText.rectTransform, V(0, 0), V(1, 1), V(L.Pad * 2, L.Unit * 14), V(-L.Pad * 2, -L.Unit * 4));
            var demoTitleBtn = PlainButton("ToTitle", demoShade.rectTransform, "타이틀로 가기", T.Choice);
            Anchor(demoTitleBtn.Item1, V(0.5f, 0), V(0.5f, 0), V(-252f, L.Unit * 5), V(-16f, L.Unit * 5 + 60f));
            var demoLoadBtn = PlainButton("Load", demoShade.rectTransform, "불러오기", T.Choice);
            Anchor(demoLoadBtn.Item1, V(0.5f, 0), V(0.5f, 0), V(16f, L.Unit * 5), V(252f, L.Unit * 5 + 60f));
            // 감사 상자와 함께 오른쪽 아래에 타이틀 로고 (2026-12-04 제작자). 그림은 아트 세트의 titleLogo — 상자와 같이 나타난다.
            if (_art.titleLogo != null)
            {
                var demoLogo = Img("TitleLogo", demoBox.transform, Color.white);
                demoLogo.sprite = _art.titleLogo; demoLogo.preserveAspect = true; demoLogo.raycastTarget = false;
                Anchor(demoLogo.rectTransform, V(1, 0), V(1, 0), V(-L.Gutter - 520f, L.Gutter), V(-L.Gutter, L.Gutter + 326f));
            }
            demoRoot.SetActive(false);

            // ---- 설정 / 일시 정지 (막 아래, 다른 팝업 위) ----
            var systems = new GameObject("Systems");
            ItIsYou.EditorTools.UiKit.Prepare();
            var settingsMenu = ItIsYou.EditorTools.SettingsUiBuilder.BuildSettings(root, systems);
            var pauseMenu = ItIsYou.EditorTools.SettingsUiBuilder.BuildPause(root, systems, settingsMenu);
            // 세이브 칸 창 — 일시 정지 · 게임오버 · 데모 종료가 같이 쓴다 (2026-11-27).
            var saveSlots = ItIsYou.EditorTools.SettingsUiBuilder.BuildSaveSlots(root, systems);
            pauseMenu.Set("slots", saveSlots);
            var demoEndView = systems.AddComponent<DemoEndView>();
            demoEndView.Set("root", demoRoot)
                       .Set("background", demoImg)
                       .Set("backdrop", demoBack)
                       .Set("box", demoBoxGroup)
                       .Set("message", demoText)
                       .Set("titleButton", demoTitleBtn.Item2)
                       .Set("loadButton", demoLoadBtn.Item2)
                       .Set("slots", saveSlots);
            // 2026-12-13 제작자: 톱니는 설정 창이 아니라 ESC 와 같은 일시 정지 창을 연다.
            var settingsOpeners = new List<Button> { sideSettingsBtn.Item2, gearBtn.Item2 };
            if (cornerGear != null) settingsOpeners.Add(cornerGear);
            settingsMenu.Set("openButtons", new List<Button>());
            pauseMenu.Set("openButtons", settingsOpeners);

            // ---- 화면 전환 막 ----
            var faderImg = Img("ScreenFader", root, Color.black);
            Stretch(faderImg.rectTransform);
            var faderGroup = faderImg.gameObject.AddComponent<CanvasGroup>();
            // 알파 1로 저장되면 플레이 전 게임 뷰가 통째로 까맣게 보인다.
            faderGroup.alpha = 0f;
            faderGroup.blocksRaycasts = false;
            var fader = faderImg.gameObject.AddComponent<ScreenFader>();
            fader.Set("group", faderGroup)
                 .Set("fadeSeconds", 0.4f)
                 .Set("holdSeconds", 1.5f);   // 2026-12-16 제작자: 화면 구성이 바뀔 때 1.5초 암전 (새 화면을 덮인 채로 채운 뒤 걷는다)

            // ========================================================== 시스템

            var cursor = systems.AddComponent<CursorController>();
            cursor.Set("penCursor", _art.penCursor).Set("eyeCursor", _art.eyeCursor)
                  .Set("eyeCursorBlink", _art.eyeCursorBlink).Set("reactionCursor", _art.reactionCursor)
                  .Set("eyeFrames", new List<Texture2D>(_art.eyeCursorFrames ?? new List<Texture2D>()))
                  .Set("penHotspot", _art.penHotspot).Set("eyeHotspot", _art.eyeHotspot).Set("reactionHotspot", _art.reactionHotspot);
            clickTarget.Set("hitArea", charImg).Set("cursor", cursor);
            if (interCatClick != null)
                interCatClick.Set("hitArea", interCatLive2D.GetComponentInChildren<RawImage>(true)).Set("cursor", cursor);

            var investigation = systems.AddComponent<InvestigationController>();
            investigation.Set("sceneObjects", sceneObjects)
                         .Set("dialogue", presenter)
                         .Set("cursor", cursor)
                         .Set("clueTray", clueTrayView)
                         .Set("closeUp", closeUpView)
                         .Set("advanceButton", goInterrogate.Item2)
                         .Set("progressLabel", progressLabel)
                         .Set("coachMark", coachView)
                         .Set("confirmPopup", gateView);

            var selectController = systems.AddComponent<SuspectSelectController>();
            selectController.Set("dialogue", presenter)
                            .Set("cards", suspectCards)
                            .Set("promptLabel", selectPrompt)
                            .Set("deductionButton", toDeductionBtn.Item2)
                            .Set("hypothesisRoot", hypPickRoot)
                            .Set("hypothesisPrompt", hypPickPrompt)
                            .Set("hypothesisContainer", hypPickListRt)
                            .Set("hypothesisButtonPrefab", plainButtonPrefab);

            // ---- 무반응 연출 사운드 (클립은 아직 없음 — ClockTick 의 AudioSource 에 초침 루프를 끼우면 된다) ----
            var audioRoot = new GameObject("Audio");
            audioRoot.transform.SetParent(systems.transform, false);
            var clockGo = new GameObject("ClockTick", typeof(AudioSource), typeof(ItIsYou.Core.SoundChannel));
            clockGo.transform.SetParent(audioRoot.transform, false);
            var clockSrc = clockGo.GetComponent<AudioSource>();
            clockSrc.playOnAwake = false; clockSrc.loop = true; clockSrc.volume = 0f;
            clockGo.GetComponent<ItIsYou.Core.SoundChannel>().Set("kind", ItIsYou.Core.SoundChannelKind.Sfx).Set("baseVolume", 0f).Set("duckable", false);
            var bgmGo = new GameObject("Bgm", typeof(AudioSource), typeof(ItIsYou.Core.SoundChannel));
            bgmGo.transform.SetParent(audioRoot.transform, false);
            var bgmSrc = bgmGo.GetComponent<AudioSource>();
            bgmSrc.playOnAwake = true; bgmSrc.loop = true; bgmSrc.volume = 1f;
            bgmGo.GetComponent<ItIsYou.Core.SoundChannel>().Set("kind", ItIsYou.Core.SoundChannelKind.Bgm).Set("baseVolume", 1f).Set("duckable", true);
            var tension = systems.AddComponent<IdleTensionAudio>();
            tension.Set("clockTick", clockSrc).Set("startSeconds", 7f).Set("clockMaxVolume", 0.85f).Set("duckFloor", 0.25f);

            var interrogation = systems.AddComponent<InterrogationController>();
            interrogation.Set("database", db)
                         .Set("dialogue", presenter)
                         .Set("choiceList", choiceListView)
                         .Set("cursor", cursor)
                         .Set("titleCard", titleCard)
                         .Set("tutorialPopup", popupView)
                         .Set("pauseMenu", pauseMenu)
                         .Set("tension", tension)
                         .Set("objectHotspots", interHotspots);

            var deductionCtl = systems.AddComponent<DeductionController>();
            deductionCtl.Set("dialogue", presenter)
                        .Set("dossier", dossierView)
                        .Set("clueTray", clueTrayView)
                        .Set("tutorialPopup", popupView)
                        .Set("cursor", cursor);

            var gameOverView = systems.AddComponent<GameOverView>();
            gameOverView.Set("root", gameOverScreen)
                        .Set("title", goTitle)
                        .Set("body", goBody)
                        .Set("retryButton", goRetry.Item2)
                        .Set("retryLabel", goRetry.Item1.Find("Label").GetComponent<TMP_Text>())
                        .Set("titleButton", goTitleBtn.Item2)
                        .Set("loadButton", goLoad.Item2)
                        .Set("slots", saveSlots);

            var flow = systems.AddComponent<GameFlowController>();
            flow.Set("database", db)
                .Set("chapter", chapter)
                .Set("fader", fader)
                .Set("investigation", investigation)
                .Set("suspectSelect", selectController)
                .Set("interrogation", interrogation)
                .Set("deduction", deductionCtl)
                .Set("gameOverView", gameOverView)
                .Set("dialogue", presenter)
                .Set("clueTray", clueTrayView)
                .Set("cursor", cursor)
                .Set("cutsceneView", cutsceneView)
                .Set("characterBindings", BuildCharacterBindings(("SEPI", characterView), ("CAT", interCatView != null ? (MonoBehaviour)interCatView : catView)));
            handsView.Set("dialogue", presenter).Set("interrogation", interrogation).Set("flow", flow);

            var accusation = accuseScreen.AddComponent<AccusationView>();
            accusation.Set("dialogue", presenter)
                      .Set("clueTray", clueTrayView)
                      .Set("cards", accuseCards)
                      .Set("prompt", accusePrompt)
                      .Set("listRoot", accuseListRoot)
                      .Set("listTitle", accuseListTitle)
                      .Set("listContainer", accuseListRt)
                      .Set("buttonPrefab", plainButtonPrefab)
                      .Set("summary", accuseSummary)
                      .Set("coachMark", coachView);   // 반박 튜토리얼 안내 (2026-12-03)

            var endingView = systems.AddComponent<EndingView>();
            endingView.Set("root", endingScreen)
                      .Set("title", endTitle)
                      .Set("body", endBody)
                      .Set("titleButton", endTitleBtn.Item2)
                      .Set("cutA", endCutA)
                      .Set("cutB", endCutB)
                      .Set("advanceArea", endAdvance.Item2)
                      .Set("advanceHint", endHint.gameObject)
                      .Set("resultGroup", endResultGroup)
                      .Set("overlayBelow", dialoguePanel.rectTransform);
            flow.Set("accusation", accusation).Set("ending", endingView).Set("demoEnd", demoEndView);
            illuView.Set("flow", flow);

            var binder = systems.AddComponent<PhaseScreenBinder>();
            binder.Set("flow", flow)
                  .Set("groups", BuildScreenGroups(preludeScreen, talkScreen, cutsceneScreen, selectScreen,
                                                    collectScreen, interrogateScreen, deductScreen, accuseScreen,
                                                    gameOverScreen, endingScreen, cluePanel.gameObject,
                                                    topBar, titleHost))
                  .Set("alwaysVisible", new List<GameObject> { dialoguePanel.gameObject });

            var logView = systems.AddComponent<DialogueLogView>();
            logView.Set("dialogue", presenter)
                   .Set("root", logRoot)
                   .Set("body", logBody)
                   .Set("scroll", logScroll.scroll)
                   .Set("closeButton", logClose.Item2)
                   .Set("emptyLabel", logEmpty);

            var toolbarView = systems.AddComponent<DialogueToolbar>();
            toolbarView.Set("flow", flow)
                       .Set("dialogue", presenter)
                       .Set("log", logView)
                       .Set("root", toolbar)
                       .Set("logButton", logBtn.Item2)
                       .Set("sideLogButton", sideLogBtn.Item2)
                       .Set("skipButton", skipHold)
                       .Set("skipGraphic", skipIcon != null ? null : skipBtn.Item1.GetComponent<Image>())
                       .Set("skipIcon", skipIcon)
                       .Set("skipIconOn", _art.skipIconOn)
                       .Set("skipIconOff", _art.skipIconOff)
                       .Set("autoToggle", autoToggle)
                       .Set("skipLabel", skipBtn.Item1.Find("Label").GetComponent<TMP_Text>())
                       .Set("autoButton", autoBtn.Item2)
                       .Set("autoGraphic", autoToggle != null ? null : autoBtn.Item1.GetComponent<Image>())
                       .Set("autoLabel", autoBtn.Item1.Find("Label").GetComponent<TMP_Text>())
                       .Set("restoreCatcher", catcher.Item1.gameObject)
                       .Set("restoreButton", catcher.Item2)
                       .Set("quickSaveButton", qSaveBtn)
                       .Set("quickLoadButton", qLoadBtn)
                       .Set("saveButton", saveBtnQ)
                       .Set("loadButton", loadBtnQ)
                       .Set("configButton", configBtnQ)
                       .Set("saveSlots", saveSlots)
                       .Set("settings", settingsMenu)
                       .Set("quickToast", quickToast)
                       .Set("visiblePhases", new List<GamePhase>
                       {
                           GamePhase.Prelude,
                           GamePhase.PreIncidentTalk,
                           GamePhase.Cutscene,
                           GamePhase.Intro,
                           GamePhase.Ending
                       });

            // 키보드 넘기기 (2026-12-13 QA) — 엔터 · 스페이스 · Z = 클릭, X · 왼쪽 Ctrl 누르고 있기 = SKIP / 빨리 감기.
            systems.AddComponent<KeyboardAdvance>()
                   .Set("dialogue", presenter)
                   .Set("tutorialPopup", popupView)
                   .Set("coachMark", coachView)
                   .Set("clueTray", clueTrayView)
                   .Set("log", logView)
                   .Set("settings", settingsMenu);

            // 정황 스포트라이트 (2026-12-13 QA) — 수집 창이 열리면 용의자 · 말풍선만 남기고 주변이 어두워진다.
            var spotDim = Img("ReactionSpotlight", root, new Color(0f, 0f, 0f, 1f));
            Stretch(spotDim.rectTransform);
            spotDim.raycastTarget = false;
            var spotGroup = spotDim.gameObject.AddComponent<CanvasGroup>();
            spotGroup.alpha = 0f; spotGroup.blocksRaycasts = false; spotGroup.interactable = false;
            spotDim.gameObject.SetActive(false);
            // 세피만 밝게 — 테이블 윗면(테이블 그림 높이의 21%) 아래는 잘라 테이블 앞으로 나오지 않게 한다.
            // 고양이는 테이블 그림 안에 있어 따로 밝힐 수 없으므로 지금은 넣지 않는다(고양이 심문에서는 어두워지지 않는다).
            var spotTargets = new List<ReactionSpotlight.Target>
            {
                new ReactionSpotlight.Target { suspectId = "SEPI", keepLit = charRt,
                    clipBelow = interTable != null ? interTable.rectTransform : null, clipBelowY = 0.21f },
            };
            // 2026-12-16 고양이가 Live2D 로 따로 그려지면 고양이 심문에서도 고양이만 밝게 남긴다.
            if (interCatLive2D != null)
                spotTargets.Add(new ReactionSpotlight.Target { suspectId = "CAT", keepLit = interCatLive2D });
            systems.AddComponent<ReactionSpotlight>()
                   .Set("dialogue", presenter)
                   .Set("interrogation", interrogation)
                   .Set("dim", spotGroup)
                   .Set("bubble", bubbleRt)
                   .Set("targets", spotTargets);

            BuildClueCutIn(root, systems);

            ffBtn.Item1.gameObject.AddComponent<FastForwardButton>()
                 .Set("dialogue", presenter)
                 .Set("button", ffBtn.Item2)
                 .Set("icon", ffIcon)
                 .Set("iconOn", _art.skipIconOn)
                 .Set("iconOff", _art.skipIconOff)
                 .Set("rateLabel", ffRate);

            var hud = systems.AddComponent<ChapterHud>();
            hud.Set("flow", flow)
               .Set("interrogation", interrogation)
               .Set("dialogue", presenter)
               .Set("characterClickTarget", clickTarget)
               .Set("catClickTarget", interCatClick)
               .Set("clueTray", clueTrayView)
               .Set("tokenLabel", tokenLabel)
               .Set("tokenIconRow", tokenIcons)
               .Set("tokenFull", _art.tokenFull)
               .Set("tokenUsed", _art.tokenUsed)
               .Set("tokenCaption", tokenCaption)
               .Set("idleFill", idleFill)
               .Set("phaseLabel", phaseLabel)
               .Set("statusLabel", status)
               .Set("chapterTitle", titleLabel)
               .Set("interrogationTip", tipText)
               .Set("clockLabel", clockLabel)
               .Set("dateLabel", dateLabel)
               .Set("locationLabel", locationLabel)
               .Set("endInterrogationButton", endBtn.Item2);

            talkScreen.SetActive(false);
            cutsceneScreen.SetActive(false);
            selectScreen.SetActive(false);
            collectScreen.SetActive(false);
            interrogateScreen.SetActive(false);
            accuseScreen.SetActive(false);
            endingScreen.SetActive(false);
            logRoot.SetActive(false);
            catcher.Item1.gameObject.SetActive(false);
            toolbar.SetActive(false);
            closeUpRoot.SetActive(false);
            readingRoot.SetActive(false);
            popupRoot.SetActive(false);
            titleRoot.SetActive(false);

            // ---- 세피 Live2D 무대 (아트 세트에 모델이 있을 때) ----
            // ---- 대화 화면의 스탠드(서 있는 인물) — 1인 · 2인 · 아무도 없음을 대사 묶음의 '스탠드' 칸으로 고른다 (2026-10-24) ----
            // 화면은 꺼져 있는 동안이 많아 늘 켜져 있는 StandStages 에 둔다.
            var standStages = new GameObject("StandStages");
            standStages.AddComponent<StandStageView>()
                .Set("dialogue", presenter).Set("sepi", talkSepiGroup).Set("cat", talkCatGroup)
                .Set("defaultStand", DialogueStand.SepiAndCat);
            standStages.AddComponent<StandStageView>()
                .Set("dialogue", presenter).Set("sepi", preludeSepiGroup).Set("cat", null)
                .Set("defaultStand", DialogueStand.Sepi);

            // 말하는 사람 연출(2026-12-01) — 말할 때 살짝 튀어 오르고, 다른 사람이 말할 때는 어두워지며 뒤로 빠진다. 도입부(기차역 · 객실 대화)부터.
            preludeSepiGroup.gameObject.AddComponent<SpeakerFocus>().Set("dialogue", presenter).Set("speaker", SpeakerId.Assistant);
            talkSepiGroup.gameObject.AddComponent<SpeakerFocus>().Set("dialogue", presenter).Set("speaker", SpeakerId.Assistant);
            talkCatGroup.gameObject.AddComponent<SpeakerFocus>().Set("dialogue", presenter).Set("speaker", SpeakerId.Cat);

            // 기차 덜컹임 (2026-12-03) — 기차 안 무대(배경 · 인물)만 몇 초에 한 번 살짝. 버튼 · 대사창은 그대로.
            {
                var rumbleTargets = new List<RectTransform> { talkRt, stage.rectTransform, interBg.rectTransform, charRt, accuseBg.rectTransform, accuseStageRt };
                // 창밖 · 테이블 앞면은 배경을 따라가므로 함께 흔들린다(FollowRect).
                var rumble = new GameObject("TrainRumble");
                rumble.AddComponent<TrainRumble>().Set("targets", rumbleTargets);
            }

            // 화면 테두리 아래 띠 (2026-12-03 제작자 UI_Frame_Down) — 배경 · 그라데이션 위, 우측 패널 · 대사창 · 시계 · 팝업 아래.
            // 오른쪽 위 모서리는 'ScreenCorner'(대화 도구 다음, 늘 위)로 따로 만든다.
            if (_art.frameBottom != null)
            {
                var frame = UI("ScreenFrame", root);
                var frameRt = frame.GetComponent<RectTransform>();
                Stretch(frameRt);
                frame.AddComponent<CanvasGroup>();
                // 2026-12-04 제작자: 컷씬 · 엔딩 컷에서도 테두리가 위에 있게. 마지막 '플레이해 주셔서 감사합니다' 화면에서만 숨는다.
                frame.AddComponent<ScreenFrameView>()
                     .Set("hiddenIn", new List<GamePhase> { GamePhase.None, GamePhase.GameOver })
                     .Set("hideWhileActive", new List<GameObject> { demoRoot });
                if (_art.frameCornerTopRight != null)
                {
                    // 우측 패널 뒤에 남는 오른쪽 위 모서리 — 우측 패널이 뜨는 화면에서만(다른 화면에서는 'ScreenCorner' 가 위에 그린다).
                    const float fs = 1920f / 1672f;
                    var behindGo = UI("CornerBehind", frameRt);
                    Stretch(behindGo.GetComponent<RectTransform>());
                    behindGo.AddComponent<CanvasGroup>();
                    var notSide = new List<GamePhase>();
                    foreach (GamePhase p in System.Enum.GetValues(typeof(GamePhase)))
                        if (!SidePanelPhases.Contains(p)) notSide.Add(p);
                    behindGo.AddComponent<ScreenFrameView>().Set("hiddenIn", notSide);
                    var behind = Img("CornerTopRight", behindGo.transform, Color.white);
                    behind.sprite = _art.frameCornerTopRight; behind.raycastTarget = false;
                    var cw = _art.frameCornerTopRight.rect.width * fs; var ch = _art.frameCornerTopRight.rect.height * fs;
                    Anchor(behind.rectTransform, V(1, 1), V(1, 1), V(-3f * fs - cw, -3f * fs - ch), V(-3f * fs, -3f * fs));
                }
                if (_art.frameBottom != null)
                {
                    var bottom = Img("Bottom", frameRt, Color.white);
                    bottom.sprite = _art.frameBottom; bottom.raycastTarget = false;
                    var bh = _art.frameBottom.rect.height * 1920f / Mathf.Max(1f, _art.frameBottom.rect.width);
                    Anchor(bottom.rectTransform, V(0, 0), V(1, 0), V(0, 0), V(0, bh));
                }
                // 우측 패널 바로 아래 층 — 대사 글자 · 우측 패널을 가리지 않게 (2026-12-03 확인).
                var sideT = root.Find("SidePanel");
                if (sideT != null) frame.transform.SetSiblingIndex(sideT.GetSiblingIndex());
            }
            // 마지막 '플레이해 주셔서 감사합니다' 화면에서는 오른쪽 위 모서리 · 시계 띠도 숨는다.
            if (screenCornerView != null) screenCornerView.Set("hideWhileActive", new List<GameObject> { demoRoot });
            if (toolbar.GetComponent<CanvasGroup>() == null) toolbar.AddComponent<CanvasGroup>();
            toolbar.AddComponent<ScreenFrameView>()
                   .Set("hiddenIn", new List<GamePhase>())
                   .Set("clickable", true)
                   .Set("hideWhileActive", new List<GameObject> { demoRoot });
            if (topBar.GetComponent<CanvasGroup>() == null) topBar.AddComponent<CanvasGroup>();
            topBar.AddComponent<ScreenFrameView>()
                  .Set("hiddenIn", new List<GamePhase>())
                  .Set("hideWhileActive", new List<GameObject> { demoRoot });

            // 일반 대화의 아래 그라데이션은 테두리 바로 아래 층(테두리가 없으면 우측 패널 아래).
            {
                var below = root.Find("ScreenFrame") ?? root.Find("SidePanel");
                if (below != null) cineGradRoot.transform.SetSiblingIndex(below.GetSiblingIndex());
                // 대사 중에 뜨는 일러스트 컷(예: 사건 진행 #1 의 Scene#2)도 그라데이션 · 테두리 아래 — 컷 위에서도 UI 가 보이게 (2026-12-04).
                illuRoot.transform.SetSiblingIndex(cineGradRoot.transform.GetSiblingIndex());
            }

            if (UseLive2D) BuildLive2DStage(presenter, cam);
            if (UseCatLive2D && _catLive2DOutputs.Count > 0) BuildCatLive2DStage(presenter, cam);

            // UI 스킨(아트 세트의 기본 · 강조 버튼 그림)을 입힌다.
            UiSkin.ApplyButtons(root);

            // UI 편집기에서 바꾼 자리 · 이미지 · 글자 모양을 입히고 저장한다(기준도 함께 적는다).
            UiLayout.SaveBuiltScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[It is You] 튜토리얼 챕터 씬 생성 완료 — {ScenePath}\n" +
                      "Play → 인트로 대사 → 단서 수집(핫스팟 6 · 클로즈업 · 열람창) → 심문(제목 · 튜토리얼 팝업) → 지목");
        }


        // ============================================================ Live2D

        private static readonly List<RawImage> _live2DOutputs = new List<RawImage>();
        private static readonly List<CubismCharacterView> _live2DViews = new List<CubismCharacterView>();

        /// <summary>아트 세트에 세피 Live2D 모델이 있고, SDK · 레이어가 준비됐는가 (메뉴 10).</summary>
        private static bool UseLive2D => _art != null && _art.HasSepiLive2D && Live2DSetup.HasCubism && Live2DSetup.LayerIndex >= 0;

        /// <summary>인물 자리 안에 Live2D 그림을 보여 줄 RawImage. 크기는 실행 중에 Live2DStage 가 맞춘다.</summary>
        // Live2D 세피 놓는 법 — 모델이 허벅지에서 잘려 있어 잘린 선이 화면 아래로 빠지게 키우고 내린다 (2026-10-24 2차).
        // 플레이 중에는 그림(Live2D) 의 Live2D Fit 컴포넌트로 바로 맞춰 볼 수 있다. 정한 값은 여기에 적는다.
        private const float Live2DTalkZoom = 1.12f, Live2DTalkSink = 0.07f;                 // 대화 · 기차역 (2026-12-03: 1.06 → 1.2, 2026-12-04: 살짝 작게 1.12)
        private const float Live2DSelectZoom = 1.36f;                                       // 용의자 고르기 · 지목 카드의 세피 (2026-12-04: 더 크게)
        // 대화 · 기차역의 세피 자리 — 화면 가로 비율 (2026-12-03 제작자: 가운데 쪽으로, 조금 더 크게. 예전 0.52 ~ 0.82, 위 0.92).
        private const float TalkSepiX0 = 0.36f, TalkSepiX1 = 0.68f, TalkSepiTop = 0.96f;
        private const float Live2DInterrogationZoom = 1.6f, Live2DInterrogationSink = 0.27f;  // 심문 (2차: 더 크고 위로)

        private const string PremultipliedMaterialPath = "Assets/_Project/Art/Generated/UI_Premultiplied.mat";

        /// <summary>Live2D 그림은 '색 × 알파'로 그려진다 — 그대로 섞는 재질(없으면 만든다).</summary>
        private static Material EnsurePremultipliedMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PremultipliedMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find("ItIsYou/UI/Premultiplied");
            if (shader == null) { Debug.LogWarning("[It is You] ItIsYou/UI/Premultiplied 셰이더가 없습니다 — Live2D 가장자리가 어둡게 보일 수 있습니다."); return null; }
            Ed.EnsureFolder("Assets/_Project/Art/Generated");
            mat = new Material(shader) { name = "UI_Premultiplied" };
            AssetDatabase.CreateAsset(mat, PremultipliedMaterialPath);
            return mat;
        }

        private static RawImage Live2DOutput(RectTransform slot, float zoom, float sink)
        {
            var go = UI("Live2D", slot);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt);
            var raw = go.AddComponent<RawImage>();
            raw.material = EnsurePremultipliedMaterial();
            go.AddComponent<Live2DFit>().Set("zoom", zoom).Set("sink", sink);
            raw.raycastTarget = false;
            raw.color = Color.white;
            raw.enabled = false;   // 그림이 준비되면 켜진다 — 그 전에 흰 판이 보이지 않게
            _live2DOutputs.Add(raw);
            return raw;
        }

        /// <summary>
        /// 화면 밖에 세피 모델과 전용 카메라를 세운다. 카메라는 Live2D 레이어만 찍어 투명 배경 그림으로 만들고,
        /// 인물 자리의 RawImage 들이 그 그림을 보여 준다. 기본 카메라는 Live2D 레이어를 찍지 않는다.
        /// </summary>
        // ---- 고양이 Live2D (2026-12-16) ----
        private static readonly List<RawImage> _catLive2DOutputs = new List<RawImage>();
        private static readonly List<CubismCharacterView> _catLive2DViews = new List<CubismCharacterView>();
        private static bool UseCatLive2D => _art != null && _art.HasCatLive2D && Live2DSetup.HasCubism && Live2DSetup.LayerIndex >= 0;
        // 고양이 모델은 엎드린 자세라 그림 둘레에 빈 곳이 있다 — 키우고 조금 내려 예전 그림과 비슷한 크기 · 자리로 맞춘다.
        private const float CatTalkZoom = 1.46f, CatTalkSink = 0.13f, CatSelectZoom = 1.4f, CatSelectSink = 0.13f;

        private static RawImage CatLive2DOutput(RectTransform slot, float zoom, float sink)
        {
            var go = UI("Live2D_Cat", slot);
            Stretch(go.GetComponent<RectTransform>());
            var raw = go.AddComponent<RawImage>();
            raw.material = EnsurePremultipliedMaterial();
            go.AddComponent<Live2DFit>().Set("zoom", zoom).Set("sink", sink);
            raw.raycastTarget = false;
            raw.color = Color.white;
            raw.enabled = false;   // 그림이 준비되면 켜진다
            _catLive2DOutputs.Add(raw);
            return raw;
        }

        /// <summary>고양이 Live2D 무대 — 세피와 따로 찍는다(멀리 떨어진 자리 · 같은 Live2D 레이어).</summary>
        private static void BuildCatLive2DStage(DialoguePresenter presenter, Camera mainCamera)
        {
            var layer = Live2DSetup.LayerIndex;
            var stageGo = new GameObject("Live2D_Cat");
            stageGo.transform.position = new Vector3(2000f, 0f, 0f);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(_art.catLive2D);
            model.transform.SetParent(stageGo.transform, false);
            model.transform.localPosition = Vector3.zero;
            SetLayer(model.transform, layer);
            Live2DSetup.PrepareModel(model);

            var actor = model.GetComponent<Live2DActor>() ?? model.AddComponent<Live2DActor>();
            actor.Set("characterId", "CAT").Set("speaker", SpeakerId.Cat)
                 .Set("motions", _art.catLive2DMotions).Set("dialogue", presenter)
                 .Set("startDelaySeconds", new Vector2(2f, 3f));   // 2026-12-16 세피와 움직임이 겹치지 않게 2~3초 늦게 시작
            foreach (var v in _catLive2DViews) v.Set("actor", actor);

            var camGo = new GameObject("Live2DCamera", typeof(Camera));
            camGo.transform.SetParent(stageGo.transform, false);
            camGo.layer = layer;
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.depth = -11f;
            cam.enabled = false;
            Live2DSetup.SetCameraRenderer(cam, Live2DSetup.EnsureCubismRenderer());
            if (mainCamera != null) mainCamera.cullingMask &= ~(1 << layer);

            stageGo.AddComponent<Live2DStage>()
                   .Set("stageCamera", cam).Set("model", model.transform).Set("outputs", new List<RawImage>(_catLive2DOutputs));
        }

        private static void BuildLive2DStage(DialoguePresenter presenter, Camera mainCamera)
        {
            var layer = Live2DSetup.LayerIndex;
            var stageGo = new GameObject("Live2D_Sepi");
            stageGo.transform.position = new Vector3(1000f, 0f, 0f);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(_art.sepiLive2D);
            model.transform.SetParent(stageGo.transform, false);
            model.transform.localPosition = Vector3.zero;
            SetLayer(model.transform, layer);

            // 겹쳐 움직이기(2026-11-30) — 모션 층 3개 · Live Face, 모션 표의 [시안] 기본값.
            Live2DSetup.PrepareModel(model);
            Live2DSetup.FillDraftDefaults(_art.sepiLive2DMotions);

            var actor = model.GetComponent<Live2DActor>() ?? model.AddComponent<Live2DActor>();
            actor.Set("characterId", "SEPI").Set("speaker", SpeakerId.Assistant)
                 .Set("motions", _art.sepiLive2DMotions).Set("dialogue", presenter);

            var camGo = new GameObject("Live2DCamera", typeof(Camera));
            camGo.transform.SetParent(stageGo.transform, false);
            camGo.layer = layer;
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.depth = -10f;
            cam.enabled = false;   // 그림을 만든 뒤 Live2DStage 가 켠다
            Live2DSetup.SetCameraRenderer(cam, Live2DSetup.EnsureCubismRenderer());

            if (mainCamera != null) mainCamera.cullingMask &= ~(1 << layer);

            var stage = stageGo.AddComponent<Live2DStage>();
            stage.Set("stageCamera", cam).Set("model", model.transform).Set("outputs", new List<RawImage>(_live2DOutputs));
            foreach (var v in _live2DViews) v.Set("actor", actor);
        }

        private static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        // ====================================================== 리플렉션 보조

        /// <summary>GameFlowController 안의 private 중첩 구조체 목록을 만든다.</summary>
        private static object BuildCharacterBindings(params (string suspectId, MonoBehaviour view)[] pairs)
        {
            var bindingType = typeof(GameFlowController).GetNestedType("CharacterBinding",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (bindingType == null) return null;

            var listType = typeof(List<>).MakeGenericType(bindingType);
            var list = (IList)System.Activator.CreateInstance(listType);
            foreach (var p in pairs)
            {
                var binding = System.Activator.CreateInstance(bindingType);
                bindingType.GetField("suspectId").SetValue(binding, p.suspectId);
                bindingType.GetField("view").SetValue(binding, p.view);
                list.Add(binding);
            }
            return list;
        }

        private static object BuildScreenGroups(GameObject prelude, GameObject talk, GameObject cutscene, GameObject select,
            GameObject collect, GameObject interrogate, GameObject deduct, GameObject accuse, GameObject gameOver, GameObject ending, GameObject cluePanel,
            GameObject topBar, GameObject chapterTitle)
        {
            // 추론 화면은 화면 전체를 쓰는 서류철이다 — 그 동안만 상단 바와 챕터 제목이 숨는다.
            var allButDeduction = new List<GamePhase>
            {
                GamePhase.PreIncidentTalk, GamePhase.Cutscene, GamePhase.Intro, GamePhase.ClueCollection,
                GamePhase.SuspectSelect, GamePhase.Interrogation1, GamePhase.Interrogation2,
                GamePhase.Accusation, GamePhase.GameOver
            };
            // 엔딩은 컷씬이 화면 전체를 쓴다 — 상단 바 · 챕터 제목도 숨긴다(2026-10-19).

            // 기차역 대화(Prelude)는 튜토리얼 챕터가 시작되기 전이라 상단 바(시계 · 대륙 횡단 열차)와 챕터 제목을 띄우지 않는다.
            var list = new List<PhaseScreenBinder.ScreenGroup>
            {
                new PhaseScreenBinder.ScreenGroup {
                    root = prelude,
                    phases = new List<GamePhase> { GamePhase.Prelude }
                },
                // 사건 이전의 대화와 사건 직후의 인트로는 같은 배경을 쓴다.
                new PhaseScreenBinder.ScreenGroup {
                    root = talk,
                    phases = new List<GamePhase> { GamePhase.PreIncidentTalk, GamePhase.Intro }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = cutscene,
                    phases = new List<GamePhase> { GamePhase.Cutscene }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = select,
                    phases = new List<GamePhase> { GamePhase.SuspectSelect }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = collect,
                    phases = new List<GamePhase> { GamePhase.ClueCollection }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = interrogate,
                    phases = new List<GamePhase> { GamePhase.Interrogation1, GamePhase.Interrogation2 }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = deduct,
                    phases = new List<GamePhase> { GamePhase.Deduction }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = accuse,
                    phases = new List<GamePhase> { GamePhase.Accusation }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = gameOver,
                    phases = new List<GamePhase> { GamePhase.GameOver }
                },
                new PhaseScreenBinder.ScreenGroup {
                    root = ending,
                    phases = new List<GamePhase> { GamePhase.Ending }
                },
                // 단서 목록은 단서가 생기는 구간부터 보인다.
                // 사건이 터지기도 전에 빈 목록을 띄워 두면 무엇을 하는 화면인지 흐려진다.
                new PhaseScreenBinder.ScreenGroup {
                    root = cluePanel,
                    phases = new List<GamePhase> {
                        GamePhase.ClueCollection, GamePhase.SuspectSelect, GamePhase.Interrogation1,
                        GamePhase.Interrogation2, GamePhase.Accusation
                    }
                },
                new PhaseScreenBinder.ScreenGroup { root = topBar, phases = new List<GamePhase>(allButDeduction) },
                // 2026-12-04 제작자: 상단 챕터 제목 표시는 쓰지 않는다 — 어떤 화면에서도 꺼 둔다.
                new PhaseScreenBinder.ScreenGroup { root = chapterTitle, phases = new List<GamePhase>() }
            };
            return list;
        }

        // ============================================================ 프리팹

        private static ChoiceButton BuildChoiceButtonPrefab()
        {
            var go = UI("ChoiceButton", null);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 96f);   // 12u

            var bg = go.AddComponent<Image>();
            bg.color = P.Surface;
            bg.sprite = _uiSprite; bg.type = Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;

            var colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (_art.choiceNormal != null)
            {
                // UI 스킨: 보통 / 올림 / 누름 / 잠김 그림으로 바꾼다.
                bg.sprite = _art.choiceNormal; bg.type = Image.Type.Sliced; bg.color = Color.white;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = _art.choiceHover != null ? _art.choiceHover : _art.choiceNormal,
                    pressedSprite = _art.choicePressed != null ? _art.choicePressed : _art.choiceNormal,
                    selectedSprite = _art.choiceNormal,
                    disabledSprite = _art.choiceLocked != null ? _art.choiceLocked : _art.choiceNormal,
                };
            }

            var group = go.AddComponent<CanvasGroup>();

            var strip = Img("ToneStrip", rt, P.Brass);
            Anchor(strip.rectTransform, V(0, 0), V(0, 1), Vector2.zero, V(L.Unit * 0.5f, 0));
            strip.raycastTarget = false;

            // 2026-12-13 QA: 20자가 넘으면 ChoiceButton 이 '...' 으로 줄인다 — 두 줄 안에, 위아래 가운데, 좌우 여백을 고르게.
            var label = Text("Label", rt, "선택지", T.Choice, P.Ink, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = 0f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Anchor(label.rectTransform, V(0, 0), V(1, 1), V(L.Unit * 5, L.Unit), V(-L.Unit * 6, -L.Unit));

            var icon = Text("UnseenIcon", rt, "＋", T.Choice, P.Brass, TextAlignmentOptions.Center);
            Anchor(icon.rectTransform, V(1, 0.5f), V(1, 0.5f), V(-L.Unit * 5, -L.Unit * 2), V(-L.Unit, L.Unit * 2));

            var choiceButton = go.AddComponent<ChoiceButton>();
            choiceButton.Set("button", button)
                        .Set("label", label)
                        .Set("toneStrip", strip)
                        .Set("unseenContentIcon", icon.gameObject)
                        .Set("usedDim", group);

            var prefab = UiLayout.SaveBuiltPrefab(go, PrefabFolder + "/ChoiceButton.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ChoiceButton>();
        }

        private static ClueSlot BuildClueSlotPrefab()
        {
            var go = UI("ClueSlot", null);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(128f, 128f);

            var bg = go.AddComponent<Image>();
            bg.color = P.Surface;
            bg.sprite = _uiSprite; bg.type = Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            SkinSlot(bg, button, _art.clueSlotFilled, _art.clueSlotHover);

            // 승격된 칸의 금색 테두리. 바깥으로 3px 나온 놋쇠 판 위에 바탕색 판을 겹쳐 테두리만 남긴다.
            var frame = Img("PromotedFrame", rt, P.Brass);
            Anchor(frame.rectTransform, V(0, 0), V(1, 1), V(-3f, -3f), V(3f, 3f));
            frame.sprite = _uiSprite; frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            var frameInner = Img("Inner", frame.rectTransform, P.Surface);
            Anchor(frameInner.rectTransform, V(0, 0), V(1, 1), V(3f, 3f), V(-3f, -3f));
            frameInner.sprite = _uiSprite; frameInner.type = Image.Type.Sliced;
            frameInner.raycastTarget = false;
            SkinPromotedFrame(frame, frameInner);

            var icon = Img("Icon", rt, new Color(1f, 1f, 1f, 0f));
            Anchor(icon.rectTransform, V(0, 0), V(1, 1), V(L.Unit, L.Unit), V(-L.Unit, -L.Unit));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // 이름표 — 배경과 글자는 반드시 별개 오브젝트여야 한다(Graphic 은 하나만 허용).
            var hoverBg = Img("HoverLabel", rt, new Color(0f, 0f, 0f, 0.88f));
            Anchor(hoverBg.rectTransform, V(0, 0), V(1, 0), V(-L.Unit * 3, -L.Unit * 4), V(L.Unit * 3, 0));
            hoverBg.raycastTarget = false;
            hoverBg.sprite = _uiSprite; hoverBg.type = Image.Type.Sliced;
            // 2026-12-13 QA: 이름표가 옆 · 아래 칸이나 목록의 가림막에 가려지지 않게 한 단 위에 그린다.
            var hoverCanvas = hoverBg.gameObject.AddComponent<Canvas>();
            hoverCanvas.overrideSorting = true;
            hoverCanvas.sortingOrder = 5;
            if (_art.namePlate != null) { hoverBg.sprite = _art.namePlate; hoverBg.color = Color.white; }

            var hoverText = Text("Text", hoverBg.rectTransform, "???", T.Caption, P.Ink, TextAlignmentOptions.Center);
            Stretch(hoverText.rectTransform);

            var selectedMark = Img("SelectedMark", rt, new Color(0.77f, 0.65f, 0.36f, 0.32f));
            Stretch(selectedMark.rectTransform);
            selectedMark.sprite = _uiSprite; selectedMark.type = Image.Type.Sliced;
            selectedMark.raycastTarget = false;
            selectedMark.gameObject.SetActive(false);

            var unread = Img("UnreadBadge", rt, P.Brass);
            Anchor(unread.rectTransform, V(1, 1), V(1, 1), V(-L.Unit * 2.5f, -L.Unit * 2.5f), V(-L.Unit, -L.Unit));
            unread.raycastTarget = false;

            var usable = Text("UsableBadge", rt, "!", T.Choice, P.Good, TextAlignmentOptions.Center);
            Anchor(usable.rectTransform, V(0, 1), V(0, 1), V(L.Unit, -L.Unit * 4), V(L.Unit * 4, -L.Unit));

            var slot = go.AddComponent<ClueSlot>();
            slot.Set("button", button)
                .Set("icon", icon)
                .Set("hoverLabel", hoverText)
                .Set("hoverRoot", hoverBg.gameObject)
                .Set("unreadBadge", unread.gameObject)
                .Set("usableBadge", usable.gameObject)
                .Set("promotedFrame", frame.gameObject)
                .Set("selectedMark", selectedMark.gameObject);
            frame.gameObject.SetActive(false);

            var prefab = UiLayout.SaveBuiltPrefab(go, PrefabFolder + "/ClueSlot.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ClueSlot>();
        }

        /// <summary>정황/실마리 목록의 한 줄 — 아이콘 + 이름이 항상 보인다.</summary>
        private static ClueSlot BuildLeadSlotPrefab() => BuildLeadLikePrefab("LeadSlot", P.Surface);

        /// <summary>가설 칸 — 정황 줄과 같은 꼴, 바탕만 조금 다르다.</summary>
        private static ClueSlot BuildHypothesisSlotPrefab() => BuildLeadLikePrefab("HypothesisSlot", new Color32(0x2A, 0x2A, 0x22, 0xFF));

        private static ClueSlot BuildLeadLikePrefab(string name, Color surface)
        {
            var go = UI(name, null);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 64f);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 64f;
            le.minHeight = 64f;

            var bg = go.AddComponent<Image>();
            bg.color = surface;
            bg.sprite = _uiSprite; bg.type = Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = bg;
            if (_art.leadPlate != null)
            {
                bg.sprite = _art.leadPlate; bg.type = Image.Type.Sliced;
                // 가설 칸은 같은 판에 살짝 누런 기운.
                bg.color = name == "HypothesisSlot" ? new Color(1f, 0.93f, 0.78f, 1f) : Color.white;
            }

            var frame = Img("PromotedFrame", rt, P.Brass);
            Anchor(frame.rectTransform, V(0, 0), V(1, 1), V(-3f, -3f), V(3f, 3f));
            frame.sprite = _uiSprite; frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            var frameInner = Img("Inner", frame.rectTransform, surface);
            Anchor(frameInner.rectTransform, V(0, 0), V(1, 1), V(3f, 3f), V(-3f, -3f));
            frameInner.sprite = _uiSprite; frameInner.type = Image.Type.Sliced;
            frameInner.raycastTarget = false;
            SkinPromotedFrame(frame, frameInner);

            var selected = Img("SelectedMark", rt, new Color(0.77f, 0.65f, 0.36f, 0.28f));
            Stretch(selected.rectTransform);
            selected.sprite = _uiSprite; selected.type = Image.Type.Sliced;
            selected.raycastTarget = false;
            selected.gameObject.SetActive(false);

            var iconBg = Img("IconBg", rt, P.PanelSunk);
            Anchor(iconBg.rectTransform, V(0, 0.5f), V(0, 0.5f), V(L.Unit, -24f), V(L.Unit + 48f, 24f));
            iconBg.sprite = _uiSprite; iconBg.type = Image.Type.Sliced;
            iconBg.raycastTarget = false;
            if (_art.clueSlotEmpty != null) { iconBg.sprite = _art.clueSlotEmpty; iconBg.color = Color.white; }
            var icon = Img("Icon", iconBg.rectTransform, new Color(1f, 1f, 1f, 0f));
            Anchor(icon.rectTransform, V(0, 0), V(1, 1), V(4f, 4f), V(-4f, -4f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var labelRoot = UI("LabelRoot", rt);
            var labelRt = labelRoot.GetComponent<RectTransform>();
            Anchor(labelRt, V(0, 0), V(1, 1), V(L.Unit * 2 + 48f, 0), V(-L.Unit * 5, 0));
            var label = Text("Text", labelRt, "???", T.Choice, P.Ink, TextAlignmentOptions.Left);
            Stretch(label.rectTransform);

            var unread = Img("UnreadBadge", rt, P.Brass);
            Anchor(unread.rectTransform, V(1, 0.5f), V(1, 0.5f), V(-L.Unit * 3, -6f), V(-L.Unit * 3 + 12f, 6f));
            unread.raycastTarget = false;

            var usable = Text("UsableBadge", rt, "!", T.Choice, P.Good, TextAlignmentOptions.Center);
            Anchor(usable.rectTransform, V(1, 0.5f), V(1, 0.5f), V(-L.Unit * 5, -14f), V(-L.Unit * 2, 14f));

            var slot = go.AddComponent<ClueSlot>();
            slot.Set("button", button)
                .Set("icon", icon)
                .Set("hoverLabel", label)
                .Set("hoverRoot", labelRoot)
                .Set("unreadBadge", unread.gameObject)
                .Set("usableBadge", usable.gameObject)
                .Set("promotedFrame", frame.gameObject)
                .Set("selectedMark", selected.gameObject)
                .Set("alwaysShowLabel", true);
            frame.gameObject.SetActive(false);

            var prefab = UiLayout.SaveBuiltPrefab(go, PrefabFolder + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ClueSlot>();
        }

        private static Button BuildPlainButtonPrefab()
        {
            var go = UI("PlainButton", null);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 56f);   // 7u

            var img = go.AddComponent<Image>();
            img.color = P.Surface;
            img.sprite = _uiSprite; img.type = Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var label = Text("Label", rt, "버튼", T.Choice, P.Ink, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            UiSkin.SkinButton(button, accent: false);

            var prefab = UiLayout.SaveBuiltPrefab(go, PrefabFolder + "/PlainButton.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Button>();
        }

        /// <summary>자리에 앉은 두 사람. 용의자 선택과 범인 지목이 같은 구성을 쓴다.</summary>
        /// <summary>
        /// 안내 글 뒤에 좌우 끝이 옅어지는 검은 띠를 깔고 글을 밝게 (2026-12-16 제작자 — 인물 선택 · 지목 화면에서 글이 배경에 묻혔다).
        /// 띠 = ArtSet › promptBand (비우면 Art/Generated/PromptBand.png). 글이 비면 띠도 숨는다(TextBackdrop).
        /// </summary>
        private static void PromptBand(TMP_Text prompt)
        {
            var rt = prompt.rectTransform;
            // 2026-12-16 제작자: 자리를 고정 — 우측 패널을 뺀 왼쪽 화면의 가운데, 두 화면(인물 선택 · 지목) 같은 자리.
            // 글은 한 줄로(길면 글자가 줄어든다) — 줄 수에 따라 글이 위아래로 움직이지 않게.
            Anchor(rt, V(0.16f, 1f), V(0.84f, 1f), V(0f, -L.Unit * 14), V(0f, -L.Unit * 7));
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.enableAutoSizing = true;
            prompt.fontSizeMax = prompt.fontSize;
            prompt.fontSizeMin = Mathf.Min(16f, prompt.fontSize);
            var band = Img("PromptBand", rt.parent, new Color(1f, 1f, 1f, 0.9f));
            var b = band.rectTransform;
            Anchor(b, V(0.06f, 1f), V(0.94f, 1f), V(0f, -L.Unit * 14 - 10f), V(0f, -L.Unit * 7 + 10f));
            band.transform.SetSiblingIndex(rt.GetSiblingIndex());
            band.raycastTarget = false;
            var sprite = _art != null && _art.promptBand != null ? _art.promptBand
                : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/PromptBand.png");
            if (sprite != null) { band.sprite = sprite; band.type = Image.Type.Simple; }
            else band.color = new Color(0f, 0f, 0f, 0.7f);
            band.gameObject.AddComponent<TextBackdrop>().Set("label", prompt);

            prompt.color = new Color32(0xF2, 0xEA, 0xD8, 0xFF);   // 밝은 크림색
            var shadowMat = EnsureShadowTextMaterial();
            if (shadowMat != null) prompt.fontSharedMaterial = shadowMat;
        }

        private static List<SuspectCard> BuildSuspectCards(RectTransform parent)
        {
            var cardSlots = new (string name, float x0, float x1)[]
            {
                // 2026-12-04 제작자: 고양이(왼쪽) · 세피(오른쪽)로 자리를 바꿈 — 0번 칸이 세피, 1번 칸이 고양이.
                ("Card_0", 0.48f, 0.68f),
                ("Card_1", 0.24f, 0.40f),
            };

            var cards = new List<SuspectCard>();
            foreach (var slot in cardSlots)
            {
                var card = UI(slot.name, parent);
                var cardRt = card.GetComponent<RectTransform>();
                Anchor(cardRt, V(slot.x0, 0.06f), V(slot.x1, 0.86f), Vector2.zero, Vector2.zero);

                var portrait = card.AddComponent<Image>();
                portrait.color = new Color32(0x33, 0x39, 0x41, 0xFF);
                var cardButton = card.AddComponent<Button>();
                cardButton.targetGraphic = portrait;
                var cardColors = cardButton.colors;
                cardColors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                cardColors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
                cardColors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 1f);
                cardButton.colors = cardColors;

                var cardGroup = card.AddComponent<CanvasGroup>();
                var cardOutline = card.AddComponent<Outline>();
                cardOutline.effectColor = P.Brass;
                cardOutline.effectDistance = new Vector2(3f, -3f);
                cardOutline.enabled = false;

                var cardName = Text("Name", cardRt, "", T.Choice, P.Ink, TextAlignmentOptions.Bottom);
                Anchor(cardName.rectTransform, V(0, 0), V(1, 0), V(0, L.Unit * 2), V(0, L.Unit * 8));

                var cardState = Text("State", cardRt, "", T.Caption, P.InkSoft, TextAlignmentOptions.Center);
                cardState.textWrappingMode = TextWrappingModes.Normal;
                Anchor(cardState.rectTransform, V(0, 0.42f), V(1, 0.58f), Vector2.zero, Vector2.zero);

                var art = Text("Art", cardRt, "(아트 대기)", T.Caption,
                    new Color32(0x6E, 0x74, 0x7B, 0xFF), TextAlignmentOptions.Top);
                Anchor(art.rectTransform, V(0, 1), V(1, 1), V(0, -L.Unit * 6), V(0, -L.Unit * 2));
                art.gameObject.name = "ArtPlaceholder";   // SuspectCard 가 초상이 있으면 끈다

                // 서 있는 인물 (2026-12-03 제작자: 대화 화면과 같은 스탠드) — 세피는 Live2D, 고양이는 대화 그림.
                // 카드보다 넓게 — 그림이 비율을 지키며 자리 안에 들어간다. 눌리는 자리는 카드 판 그대로.
                var stands = new List<SuspectCard.Stand>();
                var sepiStand = UI("Stand_SEPI", cardRt);
                var sepiStandRt = sepiStand.GetComponent<RectTransform>();
                // 아래로 길게 — 모델이 허벅지에서 잘린 선이 대사창 뒤로 숨게 (2026-12-03 확인).
                // 2026-12-04 조금 더 아래로 — 수첩이 없는 화면에서도 허벅지에서 잘린 선이 화면 아래로 빠지게.
                Anchor(sepiStandRt, V(-0.8f, -0.52f), V(1.8f, 0.82f), Vector2.zero, Vector2.zero);
                if (UseLive2D) Live2DOutput(sepiStandRt, Live2DSelectZoom, Live2DTalkSink);
                else if (_art.SepiOnTalk != null)
                {
                    var si = Img("Image", sepiStandRt, Color.white); Stretch(si.rectTransform);
                    si.sprite = _art.SepiOnTalk; si.preserveAspect = true; si.raycastTarget = false;
                }
                sepiStand.SetActive(false);
                stands.Add(new SuspectCard.Stand { suspectId = "SEPI", root = sepiStand });
                if (_art.CatOnTalk != null || UseCatLive2D)
                {
                    var catStand = UI("Stand_CAT", cardRt);
                    var catStandRt = catStand.GetComponent<RectTransform>();
                    Anchor(catStandRt, V(-0.62f, 0f), V(1.62f, 0.58f), Vector2.zero, Vector2.zero);   // 2026-12-04 더 크게
                    if (UseCatLive2D) CatLive2DOutput(catStandRt, CatSelectZoom, CatSelectSink);   // 2026-12-16 고양이 Live2D
                    else
                    {
                        var ci = catStand.AddComponent<Image>();
                        ci.sprite = _art.CatOnTalk; ci.preserveAspect = true; ci.raycastTarget = false;
                    }
                    catStand.SetActive(false);
                    stands.Add(new SuspectCard.Stand { suspectId = "CAT", root = catStand });
                }
                // 이름 · 상태 글자는 그림 위에 — 밝은 글자 + 뒤 그림자로 또렷하게 (2026-12-04 제작자).
                cardName.transform.SetAsLastSibling();
                cardState.transform.SetAsLastSibling();
                var shadowMat = EnsureShadowTextMaterial();
                if (shadowMat != null) { cardName.fontSharedMaterial = shadowMat; cardState.fontSharedMaterial = shadowMat; }
                cardName.color = new Color32(0xF4, 0xEC, 0xDC, 0xFF);
                cardState.color = new Color32(0xE6, 0xDC, 0xC8, 0xFF);
                cardName.fontStyle = FontStyles.Bold;

                var cardView = card.AddComponent<SuspectCard>();
                cardView.Set("stands", stands)
                        .Set("button", cardButton)
                        .Set("portrait", portrait)
                        .Set("nameLabel", cardName)
                        .Set("stateLabel", cardState)
                        .Set("highlight", cardOutline)
                        .Set("group", cardGroup);
                // 2026-12-16 제작자: 인물 아래 이름은 뺀다(인물 선택 · 지목 모두). 다시 보이려면 카드의 Name 을 켠다.
                cardName.gameObject.SetActive(false);
                cards.Add(cardView);
            }
            return cards;
        }

        // ============================================================ 아트 세트
        // Assets/_Project/Art/ArtSet.asset 에 끼워 둔 스프라이트를 씬을 만들 때 읽어 간다. 비어 있으면 색 판이 남는다.

        private static ArtSet _art;

        private static ArtSet LoadArtSet()
        {
            Ed.EnsureFolder("Assets/_Project/Art");
            var art = Ed.CreateOrLoad<ArtSet>("Assets/_Project/Art", "ArtSet");
            Ed.Save(art);
            return art;
        }

        /// <summary>
        /// 스프라이트가 있으면 판을 그림으로 바꾸고, 아트 세트에 적어 둔 자리(offset · scale · 좌우 반전)를 적용한 뒤
        /// 안내 글자를 지운다. 그림이 없으면 아무것도 하지 않는다 — 색 판이 그대로 남는다.
        /// </summary>
        private static bool Art(Image img, Sprite sprite, ArtSet.Placement place, bool keepColor = false, params Component[] hide)
        {
            if (!Art(img, sprite, place.preserveAspect, keepColor, hide)) return false;
            Place(img.rectTransform, place);
            return true;
        }

        /// <summary>아트 세트의 자리 값을 RectTransform 에 적용한다. 씬을 다시 만들어도 이 값은 아트 세트에 남는다.</summary>
        private static void Place(RectTransform rt, ArtSet.Placement place)
        {
            if (rt == null) return;
            rt.anchoredPosition += place.offset;
            var scale = place.Scale;
            rt.localScale = new Vector3(place.flipX ? -scale : scale, scale, 1f);
        }

        /// <summary>스프라이트가 있으면 판을 그림으로 바꾸고 안내 글자를 지운다. 없으면 그대로 둔다. 바꿨으면 true.</summary>
        private static bool Art(Image img, Sprite sprite, bool preserveAspect = false, bool keepColor = false, params Component[] hide)
        {
            if (img == null || sprite == null) return false;
            img.sprite = sprite;
            if (!keepColor) img.color = Color.white;
            // Sprite Editor 에서 border 를 잡아 두면 9-slice, 아니면 그냥 그림.
            img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = preserveAspect;
            foreach (var h in hide) if (h != null) h.gameObject.SetActive(false);
            return true;
        }

        /// <summary>글자 버튼을 아이콘 버튼으로. 아이콘이 없으면 글자 그대로.</summary>
        /// <summary>글이 칸보다 길면 글자 크기를 최대 75% 까지 줄여 칸 안에 넣는다. 넘치면 마지막에 '…'.</summary>
        private static void AutoShrink(TMP_Text t)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Round(t.fontSize * 0.75f);
            t.lineSpacingAdjustment = 0f;
            t.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static void ArtIcon((RectTransform, Button) btn, Sprite icon)
        {
            if (icon == null) return;
            var img = btn.Item1.GetComponent<Image>();
            img.sprite = icon; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white;
            var label = btn.Item1.Find("Label");
            if (label != null) label.gameObject.SetActive(false);
        }

        /// <summary>PlaceholderCharacterView 의 표정 목록(private 중첩 구조체)을 아트 세트로 채운다.</summary>
        private static object BuildExpressionList(List<ArtSet.ExpressionSprite> source)
        {
            var t = typeof(PlaceholderCharacterView).GetNestedType("ExpressionSprite",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (t == null) return null;
            var listType = typeof(List<>).MakeGenericType(t);
            var list = (IList)System.Activator.CreateInstance(listType);
            if (source == null) return list;
            foreach (var e in source)
            {
                if (e.sprite == null) continue;
                var item = System.Activator.CreateInstance(t);
                t.GetField("expression").SetValue(item, e.expression);
                t.GetField("sprite").SetValue(item, e.sprite);
                t.GetField("tint").SetValue(item, Color.white);
                list.Add(item);
            }
            return list;
        }

        // ============================================================== 헬퍼

        /// <summary>단서 칸 판 그림(보통 + 마우스 올림). 그림이 없으면 그대로.</summary>
        private static void SkinSlot(Image bg, Button button, Sprite normal, Sprite hover)
        {
            if (normal == null) return;
            bg.sprite = normal; bg.type = Image.Type.Sliced; bg.color = Color.white;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover != null ? hover : normal,
                pressedSprite = hover != null ? hover : normal,
                selectedSprite = normal,
                disabledSprite = normal,
            };
        }

        /// <summary>승격 테두리를 그림(흰 테두리에 놋쇠색)으로. 안쪽 덮개는 필요 없어진다.</summary>
        private static void SkinPromotedFrame(Image frame, Image inner)
        {
            if (_art.clueSlotPromoted == null) return;
            frame.sprite = _art.clueSlotPromoted; frame.type = Image.Type.Sliced; frame.color = P.Brass;
            Anchor(frame.rectTransform, V(0, 0), V(1, 1), V(-2f, -2f), V(2f, 2f));
            if (inner != null) Object.DestroyImmediate(inner.gameObject);
        }

        /// <summary>목록 제목 왼쪽에 아이콘을 놓고, 제목 · 부제를 오른쪽으로 민다.</summary>
        private static void ListIcon(RectTransform panel, Sprite icon, TMP_Text title, TMP_Text sub)
        {
            if (icon == null) return;
            const float shift = 44f;
            var tr = title.rectTransform;
            var img = Img(title.name + "Icon", panel, Color.white);
            img.sprite = icon; img.preserveAspect = true; img.raycastTarget = false;
            var y0 = tr.offsetMin.y; var y1 = tr.offsetMax.y;
            Anchor(img.rectTransform, V(0, 1), V(0, 1), V(tr.offsetMin.x, y0 + 4f), V(tr.offsetMin.x + 34f, y1 - 4f));
            if (icon.rect.width > icon.rect.height * 2.5f)
            {
                // 가로로 긴 그림(만년필)은 비스듬히 세워 칸을 채운다.
                Anchor(img.rectTransform, V(0, 1), V(0, 1), V(tr.offsetMin.x - 6f, y0 - 2f), V(tr.offsetMin.x + 40f, y1 + 2f));
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            }
            tr.offsetMin = new Vector2(tr.offsetMin.x + shift, tr.offsetMin.y);
            if (sub != null)
            {
                var sr = sub.rectTransform;
                sr.offsetMin = new Vector2(sr.offsetMin.x + shift, sr.offsetMin.y);
            }
        }

        /// <summary>▼ 글자를 아트 세트의 화살표 그림으로 바꾼다(글자 오브젝트는 그대로 두고 그 안에 그림). 그림이 없으면 글자 그대로.</summary>
        private static void ArrowSkin(TMP_Text t, float size)
        {
            var img = UiSkin.AdvanceArrow("Arrow", t.transform, t.color, size);
            if (img == null) return;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = V(1f, 0.5f);
            rt.pivot = V(1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            t.text = string.Empty;
        }

        /// <summary>
        /// AUTO 버튼을 알약 토글로. 판(꺼짐) 위에 켜짐 판을 겹치고, 구슬(꺼짐/켜짐 두 장)이 좌우로 미끄러진다.
        /// 크기 152×48 — 자리는 UI 편집기로 옮긴다.
        /// </summary>
        private static AutoToggleView BuildAutoToggle((RectTransform, Button) btn)
        {
            const float w = AutoW, h = AutoH, knob = 42f, inset = 5f;
            var rt = btn.Item1;
            Anchor(rt, V(1, 0), V(1, 0), V(-L.Gutter - w, 32f), V(-L.Gutter, 32f + h));

            var track = rt.GetComponent<Image>();
            track.sprite = _art.autoTrackOff; track.type = Image.Type.Sliced; track.color = Color.white;
            var colors = btn.Item2.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            btn.Item2.colors = colors;

            var on = Img("TrackOn", rt, new Color(1f, 1f, 1f, 0f));
            Stretch(on.rectTransform);
            on.sprite = _art.autoTrackOn; on.type = Image.Type.Sliced; on.raycastTarget = false;

            var knobGo = UI("Knob", rt);
            var knobRt = knobGo.GetComponent<RectTransform>();
            knobRt.anchorMin = knobRt.anchorMax = V(0.5f, 0.5f);
            knobRt.sizeDelta = V(knob, knob);
            var offX = -(w * 0.5f - inset - knob * 0.5f);
            knobRt.anchoredPosition = V(offX, 0f);
            var kOff = Img("Off", knobRt, Color.white);
            Stretch(kOff.rectTransform); kOff.sprite = _art.autoKnobOff; kOff.preserveAspect = true; kOff.raycastTarget = false;
            var kOn = Img("On", knobRt, new Color(1f, 1f, 1f, 0f));
            Stretch(kOn.rectTransform); kOn.sprite = _art.autoKnobOn; kOn.preserveAspect = true; kOn.raycastTarget = false;

            var label = rt.Find("Label").GetComponent<TMP_Text>();
            label.transform.SetAsLastSibling();
            label.fontSize = 20f;
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 2f;
            label.alignment = TextAlignmentOptions.Center;
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = V(0.5f, 0.5f);
            lrt.sizeDelta = V(w - knob - inset * 2f, h);
            var labelShift = (knob + inset) * 0.5f;
            lrt.anchoredPosition = V(labelShift, 0f);

            return rt.gameObject.AddComponent<AutoToggleView>()
                .Set("trackOn", on)
                .Set("knob", knobRt)
                .Set("knobOn", kOn)
                .Set("label", label)
                .Set("knobOffX", offX)
                .Set("knobOnX", -offX)
                .Set("labelOffX", labelShift)
                .Set("labelOnX", -labelShift);
        }

        /// <summary>SKIP 버튼을 '▶▶ SKIP' 모양으로(판 없음). 켜지면 아이콘 · 글자가 밝아진다.</summary>
        private static Image BuildSkipLook((RectTransform, Button) btn)
        {
            const float w = SkipW, h = SkipH;
            var rt = btn.Item1;
            Anchor(rt, V(1, 0), V(1, 0), V(-L.Gutter - w, SkipBottom), V(-L.Gutter, SkipBottom + h));
            var hit = rt.GetComponent<Image>();
            hit.sprite = null; hit.color = new Color(0f, 0f, 0f, 0f);   // 누르는 자리만 남긴다

            var icon = Img("Icon", rt, Color.white);
            icon.sprite = _art.skipIconOff; icon.preserveAspect = true; icon.raycastTarget = false;
            Anchor(icon.rectTransform, V(0, 0.5f), V(0, 0.5f), V(10f, -16f), V(60f, 16f));

            var label = rt.Find("Label").GetComponent<TMP_Text>();
            label.text = "SKIP";
            label.fontSize = 22f;
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 3f;
            label.alignment = TextAlignmentOptions.Left;
            label.color = new Color32(0xB9, 0x9A, 0x5A, 0xFF);
            Anchor(label.rectTransform, V(0, 0), V(1, 1), V(70f, 0f), V(0f, 0f));
            return icon;
        }

        /// <summary>시네마틱 대사창의 버튼 — 어두운 반투명 판에 밝은 글자.</summary>
        private static void StyleCinematicButton((RectTransform, Button) btn)
        {
            var img = btn.Item1.GetComponent<Image>();
            img.color = new Color(0.16f, 0.14f, 0.12f, 0.85f);
            var label = btn.Item1.Find("Label").GetComponent<TMP_Text>();
            label.color = new Color(0.93f, 0.90f, 0.84f, 1f);
            label.characterSpacing = 4f;
            if (btn.Item2 != null)
            {
                var c = btn.Item2.colors;
                c.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
                c.pressedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
                btn.Item2.colors = c;
            }
        }

        /// <summary>일반 대화 대사창(아래 그라데이션)의 진하기 — 글 자리의 불투명도와, 그 진한 띠가 차지하는 높이 비율.</summary>
        private const float CineGradientAlpha = 0.9f, CineGradientSolid = 0.5f;
        private const float CineGradientHeight = 520f;

        /// <summary>일반 대화(시네마틱) 글 자리 — 왼쪽 · 오른쪽 여백. 아래 테두리 장식(양 끝 ~340)을 피해 가운데로 (2026-12-03).</summary>
        private const float CineTextLeft = 300f, CineTextRight = 400f;   // 2026-12-04 좌우로 조금 넓게 (예전 350 · 470)
        /// <summary>수첩 대사창(단서 수집 · 심문 등) 자리 — 테두리 장식과 우측 패널 사이(1920 화면에서 344 ~ 1320).</summary>
        private const float NotebookLeft = 344f, NotebookBottom = 40f;
        /// <summary>AUTO · SKIP 버튼 너비 (2026-12-03 크게).</summary>
        private const float AutoW = 164f, AutoH = 52f, SkipW = 150f, SkipH = 52f;   // 2026-12-04 AUTO 작게, SKIP 은 AUTO 위로
        private const float SkipBottom = 32f + AutoH + 14f;
        /// <summary>모서리 그림 원본에서 둥근 어두운 자리의 가운데(왼쪽 위 기준 px)와 그 위 톱니 크기.</summary>
        private static readonly Vector2 CornerGearCenter = new Vector2(228f, 84f);   // 2026-12-04 모서리 쪽으로 (예전 205, 105)
        private const float CornerGearSize = 108f;

        /// <summary>우측 패널(단서 목록)이 뜨는 화면 — 이때 오른쪽 위 모서리는 패널 뒤로 빠진다.</summary>
        private static readonly List<GamePhase> SidePanelPhases = new List<GamePhase>
        {
            GamePhase.ClueCollection, GamePhase.SuspectSelect, GamePhase.Interrogation1, GamePhase.Interrogation2, GamePhase.Accusation
        };

        /// <summary>
        /// 글자 뒤에 부드러운 그림자(밑깔림)를 넣은 글꼴 재질 (2026-12-04 — 용의자 고르기 · 지목 카드의 이름 · 상태 글자).
        /// 기본 글꼴 재질을 복사해 'Underlay' 만 켠다. 그림자 색 · 번짐은 이 재질(Assets/_Project/Fonts/ItIsYou_KR Shadow.mat)에서 바꾼다.
        /// </summary>
        private static Material EnsureShadowTextMaterial()
        {
            if (_font == null || _font.material == null) return null;
            const string path = "Assets/_Project/Fonts/ItIsYou_KR Shadow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(_font.material) { name = "ItIsYou_KR Shadow" };
                mat.EnableKeyword("UNDERLAY_ON");
                mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.9f));
                mat.SetFloat("_UnderlayOffsetX", 0.5f);
                mat.SetFloat("_UnderlayOffsetY", -0.5f);
                mat.SetFloat("_UnderlayDilate", 0.6f);
                mat.SetFloat("_UnderlaySoftness", 0.55f);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.GetTexture("_MainTex") != _font.material.GetTexture("_MainTex"))
            {
                mat.SetTexture("_MainTex", _font.material.GetTexture("_MainTex"));   // 글꼴 그림이 바뀌었으면 따라간다
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        /// <summary>아래로 갈수록 어두워지는 세로 그라데이션 스프라이트. 없으면 PNG 로 만들어 둔다(값을 바꾸면 파일 이름도 바꿀 것).</summary>
        private static Sprite EnsureGradientSprite()
        {
            const string folder = "Assets/_Project/Art/Generated";
            const string path = folder + "/BottomGradient_v2.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Ed.EnsureFolder(folder);
            const int h = 256;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
            for (var y = 0; y < h; y++)
            {
                var t = y / (float)(h - 1);              // 0 = 아래, 1 = 위
                // 2026-10-24 2차: 글이 놓이는 아래 절반은 거의 막고(뒤가 조금만 비친다), 위 절반에서 부드럽게 사라진다.
                var a = t < CineGradientSolid ? CineGradientAlpha
                    : Mathf.Lerp(CineGradientAlpha, 0f, Mathf.SmoothStep(0f, 1f, (t - CineGradientSolid) / (1f - CineGradientSolid)));
                for (var x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(0.04f, 0.035f, 0.03f, a));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }


        // ---------------------------------------------------------------- 만들어 두는 그림 (아트가 오면 아트 세트가 덮는다)

        /// <summary>흰 그림을 코드로 그려 PNG 스프라이트로 저장한다. 이미 있으면 그것을 쓴다(지우면 다시 그린다).</summary>
        private const float HotspotMarkerPad = 6f;

        /// <summary>수집 물건 표시 판: 둥근 모서리 테두리(불투명) + 안쪽은 옅게(16%). 32×32, 가장자리 10px 9-slice.</summary>
        private static float HotspotFrameAlpha(int x, int y)
        {
            const float size = 32f, radius = 7f, stroke = 2.5f, fill = 0.16f;
            var px = Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius);
            var py = Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius);
            var outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
            var dist = outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;   // 안쪽이 음수
            if (dist > 0.5f) return 0f;
            var edge = -dist;
            if (edge < stroke) return Mathf.Clamp01(0.5f - dist);
            return Mathf.Lerp(1f, fill, Mathf.Clamp01(edge - stroke));
        }

        private static Sprite EnsureGeneratedSprite(string file, int w, int h, System.Func<int, int, float> alpha, Vector4 border)
        {
            const string folder = "Assets/_Project/Art/Generated";
            var path = folder + "/" + file;
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Ed.EnsureFolder(folder);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f));
            tex.SetPixels32(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>부드러운 1차원 잡음 — 값은 0..1. 같은 seed 면 같은 붓자국이 나온다.</summary>
        private static float[] SmoothNoise(int length, int seed, int step)
        {
            var rnd = new System.Random(seed);
            var keys = new float[length / step + 3];
            for (var i = 0; i < keys.Length; i++) keys[i] = (float)rnd.NextDouble();
            var outv = new float[length];
            for (var i = 0; i < length; i++)
            {
                var f = i / (float)step;
                var k = Mathf.FloorToInt(f);
                outv[i] = Mathf.Lerp(keys[k], keys[k + 1], Mathf.SmoothStep(0f, 1f, f - k));
            }
            return outv;
        }

        /// <summary>
        /// 이름표 붓자국 — 흰색이라 화자 색으로 물든다(주인공 「당신」 = 보라). 가로로만 늘어나도록 양 끝을 9-slice 로 고정.
        /// </summary>
        private static Sprite EnsureBrushSprite()
        {
            if (_art != null && _art.nameTagBrush != null) return _art.nameTagBrush;
            const int w = 512, h = 128;
            var top = SmoothNoise(w, 11, 9);
            var bottom = SmoothNoise(w, 23, 7);
            var start = SmoothNoise(h, 37, 6);
            var fray = SmoothNoise(h, 41, 3);
            var streak = SmoothNoise(h, 53, 2);
            return EnsureGeneratedSprite("NameTagBrush.png", w, h, (x, y) =>
            {
                var yTop = h * (0.90f - 0.08f * top[x]);
                var yBot = h * (0.10f + 0.08f * bottom[x]);
                var xL = 6f + 26f * start[y];
                var xR = w - 6f - 90f * fray[y] * fray[y];
                var a = Mathf.Clamp01(Mathf.Min(yTop - y, y - yBot) / 1.5f) * Mathf.Clamp01(Mathf.Min(x - xL, xR - x) / 1.5f);
                a *= 0.86f + 0.14f * streak[y];                           // 결
                if (streak[y] < 0.35f && x > xR - 70f) a *= Mathf.Clamp01((xR - x) / 70f);   // 마른 붓 끝
                return a;
            }, new Vector4(56f, 0f, 96f, 0f));
        }

        /// <summary>쓸 수 없는 가설 칸의 빗금.</summary>
        private static Sprite EnsureHatchSprite()
            => EnsureGeneratedSprite("HatchLocked.png", 288, 60, (x, y) =>
            {
                var d = (x + y) % 16;
                var line = d < 5 ? 0.85f : 0f;
                return Mathf.Max(line, 0.22f);
            }, Vector4.zero);

        /// <summary>쓰레기통 아이콘(흰색 — 버튼 색으로 물든다).</summary>
        private static Sprite EnsureTrashSprite()
            => EnsureGeneratedSprite("IconTrash.png", 64, 64, (x, y) =>
            {
                // 뚜껑 + 손잡이
                if (y >= 45 && y <= 50 && x >= 12 && x <= 52) return 1f;
                if (y > 50 && y <= 56 && x >= 25 && x <= 39 && !(y <= 53 && x >= 29 && x <= 35)) return 1f;
                // 몸통 — 아래가 좁은 사다리꼴, 세로 홈 셋
                if (y >= 6 && y <= 42)
                {
                    var k = (y - 6) / 36f;
                    var l = Mathf.Lerp(21f, 17f, k);
                    var r = Mathf.Lerp(43f, 47f, k);
                    if (x < l || x > r) return 0f;
                    if (y >= 12 && y <= 36 && (Mathf.Abs(x - 26) <= 1 || Mathf.Abs(x - 32) <= 1 || Mathf.Abs(x - 38) <= 1)) return 0f;
                    return 1f;
                }
                return 0f;
            }, Vector4.zero);

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---- 추론 화면 보조 (2026-12-16) ----

        /// <summary>붉은 강조 버튼(btn_accent) — 「돌아가기」「추리를 마친다」「교체 취소」.</summary>
        private static void AccentButton((RectTransform, Button) btn, Color ink)
        {
            var img = btn.Item1.GetComponent<Image>();
            if (_art.accentNormal != null)
            {
                img.sprite = _art.accentNormal; img.type = Image.Type.Sliced; img.color = Color.white;
                var st = btn.Item2.spriteState;
                st.highlightedSprite = _art.accentHover; st.pressedSprite = _art.accentPressed; st.disabledSprite = _art.accentDisabled;
                btn.Item2.spriteState = st;
                btn.Item2.transition = Selectable.Transition.SpriteSwap;
            }
            var label = btn.Item1.Find("Label");
            if (label != null) label.GetComponent<TMP_Text>().color = ink;
        }

        /// <summary>
        /// 추론 서류철 글자 재질 — 글꼴 기본 재질에 밑깔림(글로우 · 그림자)을 켜고 획을 살짝 굵게 (2026-12-16 제작자).
        /// 메뉴 2 를 돌릴 때마다 값을 다시 입힌다.
        /// </summary>
        private static Material DossierTextMaterial(string name, Color underlay, Vector2 offset, float dilate, float softness, float faceDilate)
        {
            if (_font == null || _font.material == null) return null;
            var path = "Assets/_Project/Art/Generated/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Ed.EnsureFolder("Assets/_Project/Art/Generated");
                mat = new Material(_font.material) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = _font.material.shader;
                mat.CopyPropertiesFromMaterial(_font.material);
            }
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor", underlay);
            mat.SetFloat("_UnderlayOffsetX", offset.x);
            mat.SetFloat("_UnderlayOffsetY", offset.y);
            mat.SetFloat("_UnderlayDilate", dilate);
            mat.SetFloat("_UnderlaySoftness", softness);
            mat.SetFloat("_FaceDilate", faceDilate);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>곱하기 · 오버레이 같은 섞기 셰이더의 재질 — Art/Generated 에 하나씩.</summary>
        private static Material EnsureBlendMaterial(string name, string shaderName)
        {
            var path = "Assets/_Project/Art/Generated/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogWarning("[It is You] 셰이더 " + shaderName + " 가 없습니다."); return null; }
            Ed.EnsureFolder("Assets/_Project/Art/Generated");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>화면 가장자리 그림자 — 가운데는 투명, 가장자리로 갈수록 짙어진다.</summary>
        private static Sprite EnsureVignetteSprite()
            => EnsureGeneratedSprite("EdgeVignette_v2.png", 256, 144, (x, y) =>
            {
                // 가운데 넓은 부분은 완전히 투명, 화면 끝 12% 남짓에서만 어두워진다.
                var nx = (x + 0.5f) / 256f * 2f - 1f; var ny = (y + 0.5f) / 144f * 2f - 1f;
                var edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                var corner = Mathf.Sqrt(nx * nx + ny * ny) / 1.4142f;
                var v = Mathf.Max(Mathf.SmoothStep(0.80f, 1.0f, edge), Mathf.SmoothStep(0.72f, 1.0f, corner));
                return v * v;
            }, Vector4.zero);

        /// <summary>가운데가 차 있고 바깥으로 점점 사라지는 둥근 판 — 화면 가운데 밝히기.</summary>
        private static Sprite EnsureCenterLightSprite()
            => EnsureGeneratedSprite("CenterLight.png", 256, 144, (x, y) =>
            {
                var nx = (x + 0.5f) / 256f * 2f - 1f; var ny = (y + 0.5f) / 144f * 2f - 1f;
                var d = Mathf.Sqrt(nx * nx + ny * ny);
                var v = 1f - Mathf.SmoothStep(0f, 1f, d);
                return v * v;
            }, Vector4.zero);

        /// <summary>부드러운 그림자 판(9-slice).</summary>
        private static Sprite EnsureSoftShadowSprite()
            => EnsureGeneratedSprite("SoftShadow.png", 64, 64, (x, y) =>
            {
                const float e = 20f;
                var dx = Mathf.Max(e - x, x - (63 - e), 0f);
                var dy = Mathf.Max(e - y, y - (63 - e), 0f);
                var d = Mathf.Sqrt(dx * dx + dy * dy) / e;
                return Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
            }, new Vector4(22, 22, 22, 22));

        /// <summary>잉크 방울 — 둥근 판(색이 입혀진다).</summary>
        private static Sprite EnsureInkDiscSprite()
            => EnsureGeneratedSprite("InkDisc.png", 64, 64, (x, y) =>
            {
                var d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                return Mathf.Clamp01(29.5f - d);
            }, Vector4.zero);

        /// <summary>잉크 방울 테두리.</summary>
        private static Sprite EnsureInkRingSprite()
            => EnsureGeneratedSprite("InkRing.png", 64, 64, (x, y) =>
            {
                var d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                return Mathf.Clamp01(Mathf.Min(30.5f - d, d - 25.5f));
            }, Vector4.zero);

        /// <summary>
        /// 새 정황 컷인 (2026-12-16 제작자) — 화면이 살짝 어두워지고 가운데 띠가 벌어지며 주인공이 지나간다.
        /// 띠 바탕(갈색) · 가운데 밝은 줄 · 위아래 주황 선 · 주인공 그림으로 이루어진다. 그림은 ArtSet 의 '새 정황 컷인' 칸에서 바꾼다.
        /// </summary>
        private static void BuildClueCutIn(RectTransform root, GameObject systems)
        {
            const string dir = "Assets/_Project/Art/UI/CutIn/";
            var charSprite = _art.clueCutInCharacter != null ? _art.clueCutInCharacter
                : AssetDatabase.LoadAssetAtPath<Sprite>(dir + "CutIn_Character_[임시].png");
            var stripeSprite = _art.clueCutInStripe != null ? _art.clueCutInStripe
                : AssetDatabase.LoadAssetAtPath<Sprite>(dir + "CutIn_Stripe_[임시].png");

            var cutRoot = UI("ClueCutIn", root);
            Stretch((RectTransform)cutRoot.transform);
            var canvas = cutRoot.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 6;
            cutRoot.AddComponent<GraphicRaycaster>();

            // 화면을 살짝 어둡게 — 연출 중 클릭도 막는다.
            var dim = Img("Dim", cutRoot.transform, new Color(0f, 0f, 0f, 1f));
            Stretch(dim.rectTransform);
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
            dimGroup.alpha = 0f;

            var band = UI("Band", cutRoot.transform).GetComponent<RectTransform>();
            band.anchorMin = V(0f, 0.5f); band.anchorMax = V(1f, 0.5f);
            band.pivot = V(0.5f, 0.5f);
            band.sizeDelta = V(0f, 0f);
            band.anchoredPosition = Vector2.zero;
            const float line = 8f;

            var fill = Img("Fill", band, new Color32(65, 52, 42, 255));
            Stretch(fill.rectTransform);
            fill.raycastTarget = false;
            var fillGroup = fill.gameObject.AddComponent<CanvasGroup>();

            // 가운데 줄과 주인공은 띠 안쪽에서만 보인다(위아래 선 안쪽).
            var clip = UI("Clip", band).GetComponent<RectTransform>();
            Anchor(clip, V(0, 0), V(1, 1), V(0, line), V(0, -line));
            clip.gameObject.AddComponent<RectMask2D>();

            var stripe = Img("Stripe", clip, stripeSprite != null ? Color.white : new Color32(255, 233, 204, 255));
            stripe.sprite = stripeSprite;
            stripe.raycastTarget = false;
            stripe.rectTransform.anchorMin = V(0f, 0.5f); stripe.rectTransform.anchorMax = V(1f, 0.5f);
            stripe.rectTransform.sizeDelta = V(0f, stripeSprite != null ? 80f : 58f);
            stripe.rectTransform.anchoredPosition = V(0f, 36f);
            var stripeGroup = stripe.gameObject.AddComponent<CanvasGroup>();

            var hero = Img("Character", clip, Color.white);
            hero.sprite = charSprite;
            hero.raycastTarget = false;
            hero.preserveAspect = true;
            var heroRt = hero.rectTransform;
            heroRt.anchorMin = heroRt.anchorMax = heroRt.pivot = V(0.5f, 0.5f);
            heroRt.sizeDelta = charSprite != null ? charSprite.rect.size : V(842f, 587f);
            heroRt.anchoredPosition = V(-1000f, 0f);
            if (charSprite == null) hero.color = new Color(1f, 1f, 1f, 0f);

            var orange = new Color32(179, 119, 42, 255);
            var top = Img("LineTop", band, orange);
            Anchor(top.rectTransform, V(0, 1), V(1, 1), V(0, -line), V(0, 0));
            top.raycastTarget = false;
            var bottom = Img("LineBottom", band, orange);
            Anchor(bottom.rectTransform, V(0, 0), V(1, 0), V(0, 0), V(0, line));
            bottom.raycastTarget = false;

            cutRoot.SetActive(false);

            systems.AddComponent<ClueCutIn>()
                   .Set("root", cutRoot)
                   .Set("dim", dimGroup)
                   .Set("band", band)
                   .Set("character", heroRt)
                   .Set("fadeOnOpen", new[] { fillGroup, stripeGroup })
                   .Set("bandHeight", 600f)
                   .Set("characterStartX", -1000f)   // 2026-12-16 제작자: 왼쪽에서 오른쪽으로
                   .Set("characterEndX", 1200f);
        }

        // ---- 창밖 풍경 (2026-12-16) ----
        private const float OutsideSpeed = 0.08f;          // 예전 0.05 의 1.6배
        private const float InterOutsideSplit = 0.30f;     // 심문 배경 — 이 비율 왼쪽 창(인물 기준 왼쪽)은 반대로 흐른다. 0.30 = 인물 한가운데 (배경이 화면보다 오른쪽으로 길어서 0.55 는 화면 오른쪽 끝이었다 — 2026-12-16)
        private const float CollectOutsideSplit = 0.5f;    // 수집 배경 — 왼쪽 벽 창 / 오른쪽 벽 창

        /// <summary>
        /// 창밖 풍경 두 쪽 — 배경 그림의 왼쪽 · 오른쪽을 나눠 각각 다른 방향으로 흘린다.
        /// 묶음(이름 name)은 배경을 따라가고(FollowRect 는 부른 쪽에서 붙인다), 안의 Left · Right 가 흐른다.
        /// 빠르기는 각 쪽의 Scrolling Image › speed (음수면 반대).
        /// </summary>
        private static RectTransform BuildOutside(string name, Transform parent, Sprite sprite, float split, float leftSpeed, float rightSpeed)
        {
            var group = UI(name, parent).GetComponent<RectTransform>();
            foreach (var side in new[] { (n: "Left", x0: 0f, x1: split, s: leftSpeed), (n: "Right", x0: split, x1: 1f, s: rightSpeed) })
            {
                var raw = UI(side.n, group).AddComponent<RawImage>();
                Anchor(raw.rectTransform, V(side.x0, 0f), V(side.x1, 1f), Vector2.zero, Vector2.zero);
                raw.texture = sprite.texture;
                raw.uvRect = new Rect(side.x0, 0f, side.x1 - side.x0, 1f);
                raw.raycastTarget = false;
                raw.gameObject.AddComponent<ScrollingImage>().Set("speed", side.s);
            }
            return group;
        }

        private static GameObject UI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static Image Img(string name, Transform parent, Color color)
        {
            var go = UI(name, parent);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>글자는 언제나 자기 전용 오브젝트에 만든다. Graphic 충돌을 피하기 위해서다.</summary>
        private static TMP_Text Text(string name, Transform parent, string content, float size,
            Color color, TextAlignmentOptions align)
        {
            var go = UI(name, parent);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            if (_font != null) t.font = _font;
            return t;
        }

        /// <summary>구획 제목처럼 자간을 넓혀 쓰는 작은 라벨.</summary>
        private static void Spaced(TMP_Text t)
        {
            t.characterSpacing = 10f;
            t.fontStyle = FontStyles.UpperCase;
        }

        private static (RectTransform, Button) PlainButton(string name, Transform parent, string label, float size)
        {
            var go = UI(name, parent);
            var rt = go.GetComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = P.Surface;
            img.sprite = _uiSprite; img.type = Image.Type.Sliced;
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var text = Text("Label", rt, label, size, P.Ink, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return (rt, button);
        }

        /// <summary>세로 스크롤 영역. 내용은 위에서 아래로 쌓이고 높이에 맞춰 늘어난다.</summary>
        private static (ScrollRect scroll, RectTransform content) BuildScroll(string name, Transform parent,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var scrollGo = UI(name, parent);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            Anchor(scrollRt, V(0, 0), V(1, 1), offsetMin, offsetMax);
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 32f;

            var viewport = UI("Viewport", scrollRt);
            var viewportRt = viewport.GetComponent<RectTransform>();
            Stretch(viewportRt);
            viewport.AddComponent<RectMask2D>();

            var content = UI("Content", viewportRt);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var contentLayout = content.AddComponent<VerticalLayoutGroup>();
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;

            // UI 스킨: 스크롤바(홈 + 손잡이). 글이 넘칠 때만 보인다.
            if (_art != null && _art.scrollTrack != null && _art.scrollHandle != null)
            {
                viewportRt.offsetMax = V(-20f, 0f);
                var barImg = Img("Scrollbar", scrollRt, Color.white);
                barImg.sprite = _art.scrollTrack; barImg.type = Image.Type.Sliced;
                Anchor(barImg.rectTransform, V(1, 0), V(1, 1), V(-12f, 0f), V(0f, 0f));
                var area = UI("Sliding Area", barImg.rectTransform);
                var areaRt = area.GetComponent<RectTransform>();
                Stretch(areaRt);
                var handle = Img("Handle", areaRt, Color.white);
                handle.sprite = _art.scrollHandle; handle.type = Image.Type.Sliced;
                Stretch(handle.rectTransform);
                var bar = barImg.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = handle.rectTransform;
                bar.targetGraphic = handle;
                scrollRect.verticalScrollbar = bar;
                scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
            return (scrollRect, contentRt);
        }

        private static void Stretch(RectTransform rt)
            => Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
