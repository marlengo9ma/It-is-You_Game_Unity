using System.Collections.Generic;
using ItIsYou.Data;
using UnityEditor;
using UnityEngine;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 튜토리얼 챕터 〈누가 그랬지?〉 의 데이터를 만든다.
    /// 대사와 툴팁은 전부 <see cref="TutorialScript"/> 에 있는 노션 원문이다.
    ///
    /// 원문이 없는 자리(페널티 반응, 토큰 소진 등)는 노션에 문장이 생길 때까지의 임시 대사이며,
    /// 아래에 [임시] 로 표시해 두었다.
    ///
    /// TSV 임포터가 완성되면 이 역할은 임포터가 가져간다.
    /// </summary>
    public static class TutorialDataBuilder
    {
        private const string Root = "Assets/_Project/Data";
        private const string ClueFolder = Root + "/Clues";
        private const string ChoiceFolder = Root + "/Choices";
        private const string SuspectFolder = Root + "/Suspects";
        private const string ObjectFolder = Root + "/Objects";
        private const string DeductionFolder = Root + "/Deduction";
        private const string AccusationFolder = Root + "/Accusation";

        [MenuItem("It is You/1. 튜토리얼 데이터 생성", priority = 1)]
        public static ChapterDefinition Build()
        {
            // 줄마다 골라 둔 말풍선 모양을 적어 둔다 — 다 만든 뒤 같은 글의 줄에 돌려 넣는다.
            var bubbles = BubbleKeeper.Capture();
            Ed.EnsureFolder(ClueFolder);
            Ed.EnsureFolder(ChoiceFolder);
            Ed.EnsureFolder(SuspectFolder);
            Ed.EnsureFolder(ObjectFolder);
            Ed.EnsureFolder(DeductionFolder);
            Ed.EnsureFolder(AccusationFolder);

            // 이전 구성의 오브젝트는 지운다. 남겨 두면 빈 수집품 경고가 계속 뜬다.
            DeleteIfExists(ObjectFolder + "/Obj_OBJ_PAPERS.asset");
            DeleteIfExists(ObjectFolder + "/Obj_OBJ_CAT.asset");

            // ============================================================ 수집품
            // 〈시스템 기획 및 화면 전환〉: 튜토리얼은 일반 오브젝트 3 + 특수(단서) 오브젝트 3 = 6.
            // 여섯 개 모두 우측 목록에 들어가고 수집률에 포함된다. 특수 쪽만 툴팁에 강조 구간이 있어
            // 열람창에서 '단서 오브젝트'로 승격할 수 있다.

            var ribbon = Clue("CLUE_RIBBON", ClueKind.Object,
                unread: "리본 끈", read: "포장용 고급 리본", keyClue: true,
                tooltip: TutorialScript.Tooltips.Ribbon);

            var coffee = Clue("CLUE_COFFEE", ClueKind.Object,
                unread: "커피잔", read: "엎질러졌던 커피잔", keyClue: false,
                tooltip: TutorialScript.Tooltips.Coffee);

            var glimpse = Clue("CLUE_GLIMPSE", ClueKind.Object,
                unread: "???", read: "언듯 보이는 무언가", keyClue: true,
                tooltip: TutorialScript.Tooltips.Glimpse);

            var newspaper = Clue("CLUE_NEWSPAPER", ClueKind.Object,
                unread: "신문", read: "오늘자 신문", keyClue: false,
                tooltip: TutorialScript.Tooltips.Newspaper);

            var typewriter = Clue("CLUE_TYPEWRITER", ClueKind.Object,
                unread: "타자기", read: "휴대용 타자기", keyClue: false,
                tooltip: TutorialScript.Tooltips.Typewriter);

            var roomInfo = Clue("CLUE_ROOMINFO", ClueKind.Object,
                unread: "객실 안내", read: "객실 정보", keyClue: false,
                tooltip: TutorialScript.Tooltips.RoomInfo);

            // 그림 — 정사각 = 목록 아이콘, 가로로 긴 그림 = 처음 수집할 때의 팝업 · 열람창 그림 (2026-10-19 제작자).
            // 칸이 비어 있을 때만 채운다 — 인스펙터에서 바꾼 그림은 그대로 둔다.
            FillArt(ribbon, "icon", "UI/Ribbon 1.png");    FillArt(ribbon, "closeUpImage", "UI/Ribbon.png");
            FillArt(coffee, "icon", "UI/Cup 1.png");       FillArt(coffee, "closeUpImage", "UI/cup.png");
            FillArt(glimpse, "icon", "UI/pen 1.png");      FillArt(glimpse, "closeUpImage", "UI/pen.png");
            FillArt(newspaper, "icon", "UI/News 1.png");   FillArt(newspaper, "closeUpImage", "UI/News.png");
            FillArt(typewriter, "icon", "UI/Key 1.png");   FillArt(typewriter, "closeUpImage", "UI/key.png");
            FillArt(roomInfo, "icon", "UI/Door 1.png");    FillArt(roomInfo, "closeUpImage", "UI/Door.png");

            // ---- 심증 (심문에서 얻는 정황 증거) — 노션 시스템 기획 2026-11-27 '심문 페이즈에서의 수집 가능한 정황증거(심증) 목록' ----
            // 대사 속 초록색 #N 자리(밑줄 · 리액션)를 집을 때마다 수집 순서대로 부수 문단(N_1, N_2)이 아래에 덧붙는다.
            ClueDefinition Lead(string id, ClueKind kind, string unread, string read, string source, string body, params string[] details)
            {
                var c = Clue(id, kind, unread: unread, read: read, keyClue: false, tooltip: body);
                c.Set("sourceSuspectId", source).Set("details", new List<string>(details)).Set("usableInDeduction", true);
                return c;
            }
            var lead1 = Lead("LEAD_1", ClueKind.Testimony, "조수의 말", "만년필의 행방", "SEPI",
                "만년필의 행방에 대해서 무언가 알고 있는 듯하다. 본 적이 있다는 것에 대해서는 인정했으나, 자세한 행방에 대해서는 답을 피하고 있다.",
                "‘모른다’라는 말은 거짓으로 보인다.",
                "’만년필의 ‘현재‘ 위치는 모른다.’ 며 모호한 답을 했다.");
            var lead2 = Lead("LEAD_2", ClueKind.Reaction, "고양이?", "고양이를 신경쓰는 듯한 언행", "SEPI",
                "고양이에 대한 언급마다 당황한 듯한 표정과 어색한 언행이 두드러진다. 검은 고양이와 무언가 직접적으로 관련이 있어 보인다.",
                "‘검은 고양이’에 대한 직접적인 언급을 했다.",
                "‘검은 고양이’를 계속해서 힐끗 바라보는 행동을 보인다.");
            var lead3 = Lead("LEAD_3", ClueKind.Testimony, "의심되는 정황", "만년필의 상태", "SEPI",
                "아무래도 만년필의 행방과 상태에 대해서 예상되는 상황이 있었던 듯하다. 언행이 과장되고 부자연스러웠다.",
                "리본에 대한 언급에 시선이 흔들리고 어색한 웃음을 감추지 못했다.",
                "고양이와 놀았음과 동시에 부주의했음을 인정했다. ‘그 때’에 무언가 일어난 듯 보인다.");
            var lead4 = Lead("LEAD_4", ClueKind.Reaction, "야옹", "불편한 듯한 자세", "CAT",
                "무언가 불편해보인다. 당신이 대화를 시도하면 시선을 피하고 있다. 꼼지락 거리는 고양이 아래에는 미처 정리하지 못한 서류와 신문, 그리고 반짝이는 무언가가 언듯 보인다.",
                "‘만년필’에 대한 언급에 반응이 있다.",
                "놀래키거나 소리를 질러도 자리를 피하지 않는다.");

            // ---- 일반 수집품/기록 (노션 파란색 — 추론 사용불가) — 세피의 <시간 경과*2회차> 대사 속 두 구간 ----
            // [시안] 노션에는 이름(밑줄 구간)만 있어, 툴팁은 그 대사를 그대로 옮겼다.
            ClueDefinition Record(string id, string name)
            {
                var c = Clue(id, ClueKind.Object, unread: name, read: name, keyClue: false,
                    tooltip: "세피 : “…아니면 새로 사시는 건 어때요? 아까 보니까 기차내 매점에서 다양한 잡화도 팔던 걸요?”");
                c.Set("usableInDeduction", false).Set("countsTowardCompletion", false).Set("sourceSuspectId", "SEPI");
                return c;
            }
            var recStore = Record("REC_STORE", "기차내 매점");
            var recGoods = Record("REC_GOODS", "다양한 잡화");
            // 2026-12-16 제작자 그림 — _I 가 목록 아이콘, 큰 그림이 열람창 그림.
            FillArt(recStore, "icon", "UI/Store_I.png");   FillArt(recStore, "closeUpImage", "UI/Store.png");
            FillArt(recGoods, "icon", "UI/Goods_I.png");   FillArt(recGoods, "closeUpImage", "UI/Goods.png");

            // 예전 심증 두 개(조수의 말 · 굳는 표정)와 예전 가설 세 개는 새 목록으로 바뀌었다 — 지운다.
            foreach (var old in new[] { "Clue_TES_SAW_IT", "Clue_REA_CAT_FLINCH", "Clue_DED_PEN_UNDER_CAT", "Clue_DED_SEPI_HIDES_CAT", "Clue_DED_SPILL_MOMENT" })
                DeleteIfExists(ClueFolder + "/" + old + ".asset");
            foreach (var old in new[] { "Hyp_PenUnderCat", "Hyp_SepiHidesCat", "Hyp_SpillMoment" })
                DeleteIfExists(DeductionFolder + "/" + old + ".asset");
            foreach (var old in new[] { "Acc_Pen_Sepi", "Acc_Pen_Cat", "Acc_Hides_Sepi", "Acc_Hides_Cat", "Acc_Spill_Sepi", "Acc_Spill_Cat" })
                DeleteIfExists(AccusationFolder + "/" + old + ".asset");
            foreach (var old in new[] { "Choice_CH_SEPI2_FRIENDLY", "Choice_CH_SEPI2_AGGRESSIVE", "Choice_CH_SEPI2_DEDUCED", "Choice_CH_SEPI2_CAT" })
                DeleteIfExists(ChoiceFolder + "/" + old + ".asset");

            // ---- 가설 (추론 결과) — 노션 '조합 가능 가설 목록'. 이름은 원문, 설명은 조합 성공 대사를 옮긴 [시안] ----
            ClueDefinition Hyp(string id, string title, string body)
                => Clue(id, ClueKind.Deduced, unread: title, read: title, keyClue: false, tooltip: body);   // 직접 세운 가설 — 처음부터 이름으로
            var hyp1 = Hyp("HYP_1", "숨기고 있는 이야기",
                "리본의 털과 오염, 계속 이야기를 피하는 듯한 언행. 어떤 상황이였던 저 리본을 가지고서 고양이랑 놀아준 것은 너무나 투명해 보인다.");
            var hyp2 = Hyp("HYP_2", "고양이의 난동",
                "엎질러진 커피잔과 난장판이 되어있던 서류들과 객실 안. 저 고양이가 원인인건 확실하다. 분명 어디선가 들어와서 난동을 부린 것이다.");
            var hyp3 = Hyp("HYP_3", "엉망이 된 주변",
                "그녀의 발언과 어색했던 반응, 엎질러진 커피잔과 난장판이 되어있었던 서류들과 객실 안의 상태. 만년필의 상태도 파손되었거나 원래의 상태가 아닐 확률이 높다.");
            var hyp4 = Hyp("HYP_4", "보이는 진실",
                "보이는 부분이 펜으로는 보이지 않지만… 아무리 봐도 고양이 아래에 깔린 게 의심스럽다. 어떻게든 숨기려고 하는 것 같아 보인다.");


            // ==================================================== 수집 오브젝트
            // 겉모습으로는 둘을 구분할 수 없어야 한다. 마우스 오버 반응도 동일하다.
            // 클릭 시 화면 중앙에 이미지 팝업 + 설명 대사(툴팁의 >> 줄, 있는 것만) + 목록 수집.

            // [임시] 아래 네 오브젝트의 수집 대사는 원문에 없고, 이전 버전에서 지어 넣은 것을 유지한다 (TutorialScript 참고).
            var objRibbon = Obj("OBJ_RIBBON", InteractableKind.Special, "구겨진 끈", ribbon,
                TutorialScript.RibbonInspect().ToArray());
            var objCoffee = Obj("OBJ_COFFEE", InteractableKind.Special, "쓰러진 잔", coffee,
                TutorialScript.CoffeeInspect().ToArray());
            var objGlimpse = Obj("OBJ_GLIMPSE", InteractableKind.Special, "고양이 아래", glimpse,
                TutorialScript.GlimpseInspect().ToArray());
            // 2026-10-13 〈시스템 기획〉: 신문 · 객실 정보는 "수집 시 나레이션" 을 누를 때, 툴팁 뒤의 대사는 열람창을 처음 닫을 때.
            var objNewspaper = Obj("OBJ_NEWSPAPER", InteractableKind.Ordinary, "펼쳐진 신문", newspaper,
                TutorialScript.NewspaperCollect().ToArray());
            objNewspaper.Set("onAfterRead", TutorialScript.NewspaperInspect());
            var objTypewriter = Obj("OBJ_TYPEWRITER", InteractableKind.Ordinary, "휴대용 타자기", typewriter,
                TutorialScript.TypewriterInspect().ToArray());
            var objRoomInfo = Obj("OBJ_ROOMINFO", InteractableKind.Ordinary, "객실 안내", roomInfo,
                TutorialScript.RoomInfoCollect().ToArray());
            objRoomInfo.Set("onAfterRead", TutorialScript.RoomInfoInspect());

            // ====================================================== 심문 오브젝트
            // 심문 화면의 인물·배경 요소. 아무것도 수집하지 않고 대화만 이어진다. 한 번 고르면 끝(2026-10-11 노션).
            var intCat = Obj("OBJ_INT_CAT", InteractableKind.InterrogationObject, "고양이 엉덩이", null,
                TutorialScript.InterrogationObjectCat().ToArray());
            var intProfile = Obj("OBJ_INT_PROFILE", InteractableKind.InterrogationObject, "보조 수사관 프로필 서류", null,
                TutorialScript.InterrogationObjectProfile().ToArray());
            // 고양이 심문의 심문 오브젝트 — 화면 위의 세피 (2026-10-13 노션).
            var intSepi = Obj("OBJ_INT_SEPI", InteractableKind.InterrogationObject, "세피", null,
                TutorialScript.InterrogationObjectSepi().ToArray());

            // ========================================================== 선택지

            // A — 친근. 경계를 낮추며 행방을 묻는다. 회차마다 문구와 대사가 다르고,
            // B를 먼저 골랐다면 초회가 통째로 바뀐다 (ChoiceARounds 안의 변형 칸).
            var choiceFriendly = Choice("CH_SEPI_FRIENDLY", ChoiceTone.Friendly,
                label: TutorialScript.ChoiceALabel,
                passes: TutorialScript.ChoiceARounds());

            // B — 강압. 절도를 의심하며 압박한다. 초회의 시간 경과 뒤에 페널티 설명 팝업.
            var choiceAggressive = Choice("CH_SEPI_AGGRESSIVE", ChoiceTone.Aggressive,
                label: TutorialScript.ChoiceBLabel,
                passes: TutorialScript.ChoiceBRounds());

            // C — 단서 제시. 리본을 열람창에서 '단서 오브젝트'로 정리해 두어야 나타난다.
            // 심증 #2 의 리액션 자리는 대본(TutorialScript)에 붙어 있다 (2026-11-30).
            var cRounds = TutorialScript.ChoiceCRounds();

            var choiceRibbon = Choice("CH_SEPI_RIBBON", ChoiceTone.Evidence,
                label: TutorialScript.ChoiceCLabel,
                passes: cRounds,
                requiredClueIds: Ed.L("CLUE_RIBBON"),
                requiredPromotedClueIds: Ed.L("CLUE_RIBBON"));

            // ---- 고양이 — 2026-10-13 노션 신규 ----
            var catFriendly = Choice("CH_CAT_FRIENDLY", ChoiceTone.Friendly,
                label: TutorialScript.CatALabel, passes: TutorialScript.CatARounds());
            var catAggressive = Choice("CH_CAT_AGGRESSIVE", ChoiceTone.Aggressive,
                label: TutorialScript.CatBLabel, passes: TutorialScript.CatBRounds());
            // C — 단서에 대해서(쏟아진 커피 잔). 세피의 C(리본)처럼 커피잔을 '단서'로 정리해 두어야 나타난다.
            var catCoffee = Choice("CH_CAT_COFFEE", ChoiceTone.Evidence,
                label: TutorialScript.CatCLabel, passes: TutorialScript.CatCRounds(),
                requiredClueIds: Ed.L("CLUE_COFFEE"),
                requiredPromotedClueIds: Ed.L("CLUE_COFFEE"));

            // ---- 2차 심문 (노션 2026-11-30) — 기본 선택지 + 가설마다 선택지. 두 번 묻는다. 한 번 고른 것은 사라진다. ----
            ChoiceDefinition Second(string id, ChoiceTone tone, string label, DialogueSequence seq, string requiredHyp = null)
            {
                var c = Choice(id, tone, label: label, passes: TutorialScript.Single(seq),
                    requiredClueIds: requiredHyp != null ? Ed.L(requiredHyp) : null);
                c.Set("consumeOnUse", true);
                return c;
            }
            var choice2Base = Second("CH_SEPI2_BASE", ChoiceTone.Friendly, TutorialScript.Choice2BaseLabel, TutorialScript.Choice2BasePass());
            var choice2H1 = Second("CH_SEPI2_H1", ChoiceTone.Evidence, TutorialScript.Choice2H1Label, TutorialScript.Choice2H1Pass(), "HYP_1");
            var choice2H2 = Second("CH_SEPI2_H2", ChoiceTone.Evidence, TutorialScript.Choice2H2Label, TutorialScript.Choice2H2Pass(), "HYP_2");
            var choice2H3 = Second("CH_SEPI2_H3", ChoiceTone.Evidence, TutorialScript.Choice2H3Label, TutorialScript.Choice2H3Pass(), "HYP_3");
            var choice2H4 = Second("CH_SEPI2_H4", ChoiceTone.Evidence, TutorialScript.Choice2H4Label, TutorialScript.Choice2H4Pass(), "HYP_4");

            // ========================================================== 추론 조합표 (노션 '조합에 따른 추론 결과 목록')
            // 물품 3 × 심증 4 = 12 칸. 가설이 생기는 칸 5, 실패 대사가 정해진 칸 7. 같은 가설로 이어지는 칸이 둘 있다(리본·커피 + #2 → 가설#1).
            var recipes = new List<HypothesisRecipe>();
            void Recipe(string file, string objectId, string leadId, ClueDefinition result, DialogueSequence lines)
            {
                var r = Ed.CreateOrLoad<HypothesisRecipe>(DeductionFolder, file);
                r.Set("id", file.ToUpperInvariant())
                 .Set("title", result != null ? result.ReadName : string.Empty)
                 .Set("objectClueId", objectId)
                 .Set("leadClueId", leadId)
                 .Set("result", result)
                 .Set("onSuccess", result != null ? lines : new DialogueSequence())
                 .Set("onFail", result == null ? lines : new DialogueSequence());
                recipes.Add(r);
            }
            Recipe("Hyp_Ribbon_L1", "CLUE_RIBBON", "LEAD_1", null, TutorialScript.RibbonLead1());
            Recipe("Hyp_Ribbon_L2", "CLUE_RIBBON", "LEAD_2", hyp1, TutorialScript.RibbonLead2());
            Recipe("Hyp_Ribbon_L3", "CLUE_RIBBON", "LEAD_3", null, TutorialScript.RibbonLead3());
            Recipe("Hyp_Ribbon_L4", "CLUE_RIBBON", "LEAD_4", null, TutorialScript.RibbonLead4());
            Recipe("Hyp_Coffee_L1", "CLUE_COFFEE", "LEAD_1", hyp2, TutorialScript.CoffeeLead1());
            Recipe("Hyp_Coffee_L2", "CLUE_COFFEE", "LEAD_2", hyp1, TutorialScript.CoffeeLead2());
            Recipe("Hyp_Coffee_L3", "CLUE_COFFEE", "LEAD_3", hyp3, TutorialScript.CoffeeLead3());
            Recipe("Hyp_Coffee_L4", "CLUE_COFFEE", "LEAD_4", null, TutorialScript.CoffeeLead4());
            Recipe("Hyp_Glimpse_L1", "CLUE_GLIMPSE", "LEAD_1", null, TutorialScript.GlimpseLead1());
            Recipe("Hyp_Glimpse_L2", "CLUE_GLIMPSE", "LEAD_2", null, TutorialScript.GlimpseLead2());
            Recipe("Hyp_Glimpse_L3", "CLUE_GLIMPSE", "LEAD_3", null, TutorialScript.GlimpseLead3());
            Recipe("Hyp_Glimpse_L4", "CLUE_GLIMPSE", "LEAD_4", hyp4, TutorialScript.GlimpseLead4());

            DeleteIfExists(DeductionFolder + "/Deduction_TUT_Q1.asset");

            // ============================================================ 엔딩 (2026-11-27 · 11-30)
            // 노션 엔딩 분기: #1+세피 A-2 · #1+고양이 B-2 · #2+세피 A-2 · #2+고양이 B-1 · #3+세피 A-1 · #3+고양이 B-1 · #4+세피 A-3(C 자백) · #4+고양이 B-2.
            // 대본을 바꾼 엔딩은 판(version)을 올려 다시 채운다 — 판이 같으면 인스펙터에서 고친 엔딩은 그대로 남는다.
            var endA1 = Ending("End_A1", "부주의 판결", "ENDING  A-1", EndingKind.Normal, "SEPI", null, TutorialScript.EndingA1, "1201");
            var endA2 = Ending("End_A2", "놀이의 대가", "ENDING  A-2", EndingKind.Normal, "SEPI", null, TutorialScript.EndingA2, "1201");
            var endA3 = Ending("End_A3", "세피의 자백", "ENDING  C", EndingKind.Normal, "SEPI", null, TutorialScript.EndingA3, "1201");
            var endB1 = Ending("End_B1", "침입자 퇴장", "ENDING  B-1", EndingKind.Normal, "CAT", null, TutorialScript.EndingB1, "1201");
            var endB2 = Ending("End_B2", "시치미", "ENDING  B-2", EndingKind.Normal, "CAT", null, TutorialScript.EndingB2, "1130");
            var endD1 = Ending("End_D1", "보조 인력 교체 요청", "GAME OVER  D-1", EndingKind.GameOver, null, TutorialScript.EndingD1Message, TutorialScript.EndingD1);
            var endD2 = Ending("End_D2", "자존감 하락 — 추론", "GAME OVER  D-2", EndingKind.GameOver, null, TutorialScript.EndingD2Message, TutorialScript.EndingD2, "1130");
            var endD3 = Ending("End_D3", "엉뚱한 근거", "GAME OVER  D-3", EndingKind.GameOver, null, TutorialScript.EndingD3Message, TutorialScript.EndingD3);
            var endD4 = Ending("End_D4", "자존감 하락 — 심문", "GAME OVER  D-4", EndingKind.GameOver, null, TutorialScript.EndingD4Message, TutorialScript.EndingD4, "1130");
            // 판 이름을 올리면 메뉴 1 · 2 에서 대본(TutorialScript.ChapterOneIntro)으로 한 번 다시 채운다 — 2026-12-13 제작자 대본 전체.
            var ch1Intro = Ending("End_Ch1Intro", "1챕터 인트로", string.Empty, EndingKind.Interlude, null, null, TutorialScript.ChapterOneIntro, "ch1-2026-12-16");   // 12-16: 옆 칸 이동에 걷는 소리
            ch1Intro.Set("showTitleCard", false);
            var endingsByName = new Dictionary<string, EndingDefinition>
            {
                { "End_A1", endA1 }, { "End_A2", endA2 }, { "End_A3", endA3 }, { "End_B1", endB1 }, { "End_B2", endB2 },
            };

            // ========================================================== 지목 갈래
            // [임시] 가설 3 × 용의자 2 = 6쌍 + 기본 갈래. 갈래마다 추론 2개.
            AccusationBranch Branch(string fileName, string hypId, string suspectId, List<TutorialScript.Acc> opts)
            {
                var b = Ed.CreateOrLoad<AccusationBranch>(AccusationFolder, fileName);
                var oldOptions = b.Options;
                var options = new List<AccusationOption>();
                foreach (var o in opts)
                {
                    var opt = new AccusationOption();
                    // 엔딩 분기 컷씬 — 세피를 지목하면 엔딩 A(EA#1~#4), 고양이면 B(EB#1~#2), 짝이 맞지 않는 기본 갈래는 D(EADD#1).
                    // 인스펙터에서 바꿔 둔 목록이 있으면 같은 자리(순서)에 남긴다.
                    var idx = options.Count;
                    var kept = oldOptions != null && idx < oldOptions.Count && oldOptions[idx] != null && oldOptions[idx].EndingCutscenes != null
                               && oldOptions[idx].EndingCutscenes.Count > 0
                        ? new List<Sprite>(oldOptions[idx].EndingCutscenes) : null;
                    opt.Set("endingCutscenes", o.Returns ? new List<Sprite>() : kept ?? EndingCuts(suspectId));
                    if (!string.IsNullOrEmpty(o.Ending) && endingsByName.TryGetValue(o.Ending, out var endingDef)) opt.Set("ending", endingDef);
                    else opt.Set("ending", (EndingDefinition)null);
                    opt.Set("label", o.Label)
                       .Set("speech", o.Speech ?? new DialogueSequence())
                       .Set("plea", o.Plea ?? new DialogueSequence())
                       .Set("refuteClueIds", o.RefuteIds ?? new List<string>())
                       .Set("refuteWrong", o.RefuteWrong ?? new DialogueSequence())
                       .Set("refuteSuccess", o.RefuteSuccess ?? new DialogueSequence())
                       .Set("resultTitle", o.ResultTitle ?? string.Empty)
                       .Set("result", o.Result ?? new DialogueSequence())
                       .Set("returnsToSelection", o.Returns);
                    options.Add(opt);
                }
                b.Set("id", fileName.ToUpperInvariant()).Set("hypothesisClueId", hypId ?? string.Empty)
                 .Set("suspectId", suspectId ?? string.Empty).Set("options", options);
                return b;
            }

            var accH1Sepi = Branch("Acc_H1_Sepi", "HYP_1", "SEPI", TutorialScript.AccH1Sepi());
            var accH1Cat = Branch("Acc_H1_Cat", "HYP_1", "CAT", TutorialScript.AccH1Cat());
            var accH2Sepi = Branch("Acc_H2_Sepi", "HYP_2", "SEPI", TutorialScript.AccH2Sepi());
            var accH2Cat = Branch("Acc_H2_Cat", "HYP_2", "CAT", TutorialScript.AccH2Cat());
            var accH3Sepi = Branch("Acc_H3_Sepi", "HYP_3", "SEPI", TutorialScript.AccH3Sepi());
            var accH3Cat = Branch("Acc_H3_Cat", "HYP_3", "CAT", TutorialScript.AccH3Cat());
            var accH4Sepi = Branch("Acc_H4_Sepi", "HYP_4", "SEPI", TutorialScript.AccH4Sepi());
            var accH4Cat = Branch("Acc_H4_Cat", "HYP_4", "CAT", TutorialScript.AccH4Cat());
            var accDefault = Branch("Acc_Default", null, null, TutorialScript.AccDefault());
            var branches = Ed.L(accH1Sepi, accH1Cat, accH2Sepi, accH2Cat, accH3Sepi, accH3Cat, accH4Sepi, accH4Cat);

            // ========================================================== 용의자

            var sepi = Ed.CreateOrLoad<SuspectDefinition>(SuspectFolder, "Suspect_Sepi");
            sepi.Set("id", "SEPI")
                .Set("displayName", "세피")
                .Set("speaker", SpeakerId.Assistant)
                .Set("profile",
                    "임시 배치된 보조 수사관. 서류상 '순간 기억 능력'과 '속기사' 자격이 기재되어 있으며, " +
                    "그 중 순간 기억 능력에는 공인 도장이 찍혀 있다.\n시간 약속에 대한 개념이 부족함.")
                .Set("timeTokens", 6)
                .Set("choices", Ed.L(choiceFriendly, choiceAggressive, choiceRibbon))
                // 2차 심문 (노션 2026-11-30) — 기본 + 가설마다 선택지, 두 번 묻는다, 공용 마무리(가설#4 는 자백으로 끝나 나오지 않는다)
                .Set("secondRoundChoices", Ed.L(choice2Base, choice2H1, choice2H2, choice2H3, choice2H4))
                .Set("secondRoundTokens", 2)
                .Set("onEnterSecondInterrogation", TutorialScript.SepiSecondOpening())
                .Set("onEndSecondInterrogation", TutorialScript.SepiSecondEnding())
                // ---- 아래 반응 대사는 [임시]. 노션에 "용의자의 의문 및 당황에 대한 반응" 같은 지시만 있고 문장은 없다. ----
                // 2026-10-11: 강압 3회째의 [임시] 경고 줄은 뺐다. 노션의 B선택지 3회 연속 대사가 그 자리를 채우고,
                // 규칙상 경고는 '팝업'이다 — 대사 뒤에 한 줄을 더 얹으면 같은 말을 두 번 하게 된다.
                .Set("aggressionWarning", new DialogueSequence())
                .Set("refusalByFear", Seq("[임시] 강압 누적 — 실신",
                    Line(SpeakerId.Assistant, "…죄, 죄송합니다…",
                        ExpressionId.Fearful, "(말을 잇지 못하고 얼굴이 하얗게 질린다)"),
                    Line(SpeakerId.Narration, "조수는 더 이상 당신의 질문에 답하지 못했다.")))
                // 2026-10-11 제작자 지시: 교차 선택의 튜토리얼 팝업은 그 선택지의 대사가 다 나온 뒤에 바로 뜬다.
                // 팝업 앞에 끼던 [임시] '괜찮으신 거 맞죠…?' 줄은 뺐다.
                .Set("toneAlternationWarning", new DialogueSequence())
                .Set("toneAlternationGameOver", Seq("[임시] 성향 교차 2회 — 게임오버",
                    Line(SpeakerId.Assistant, "…수사관님, 지금 저를 놀리시는 건가요?",
                        ExpressionId.Angry, "(당혹을 넘어선 표정으로 당신을 바라본다)"),
                    Line(SpeakerId.Narration, "신뢰를 잃었다. 이 상태로는 어떤 진술도 받아낼 수 없다.")))
                .Set("objectSpamWarning", Seq("[임시] 오브젝트 반복 경고",
                    Line(SpeakerId.Assistant, "저… 저한테 물어보실 건 없으신가요?",
                        ExpressionId.Nervous, "(딴 곳만 보는 당신을 물끄러미)")))
                .Set("refusalByAnger", Seq("[임시] 오브젝트 반복 — 분노",
                    Line(SpeakerId.Assistant, "…계속 딴 데만 보실 거면, 저는 이만 가보겠습니다.",
                        ExpressionId.Angry, "(자리에서 일어선다)")))
                // 노션: [타임 토큰을 전부 소모하거나, 심문 종료 버튼을 통해 정상적인 심문 종료 시] — 같은 마무리.
                .Set("onTokensExhausted", TutorialScript.SepiEnding())
                .Set("onTrustBroken", TutorialScript.SepiTrustBroken())
                .Set("interrogationObjects", Ed.L(intCat, intProfile))
                // ---- 여기부터는 원문 ----
                .Set("onEnterInterrogation", TutorialScript.SepiOpening())
                .Set("onEndInterrogation", TutorialScript.SepiEnding())
                .Set("idleRounds", TutorialScript.SepiIdleRounds())
                .Set("selectable", true)
                .Set("onIdle", Seq("[임시] 무반응",
                    Line(SpeakerId.Assistant, "…수사관님?", ExpressionId.Nervous,
                        "(침묵이 길어지자 눈치를 본다)")));

            // ---- 검은 고양이 ----
            // 2026-10-13 노션 신규 스크립트. 튜토리얼 가이드가 조수를 먼저 고르게 하므로 세피 심문 뒤에 열린다.
            var cat = Ed.CreateOrLoad<SuspectDefinition>(SuspectFolder, "Suspect_Cat");
            cat.Set("id", "CAT")
               .Set("displayName", "검은 고양이")
               .Set("speaker", SpeakerId.Cat)
               .Set("profile", "기차 안을 제집처럼 돌아다니던 녀석. 사건 당시 테이블 위에 있었다.")
               .Set("timeTokens", 6)
               .Set("choices", Ed.L(catFriendly, catAggressive, catCoffee))
               .Set("interrogationObjects", Ed.L(intSepi))
               .Set("onEnterInterrogation", TutorialScript.CatOpening())
               .Set("idleRounds", TutorialScript.CatIdleRounds())
               // 회차 대사가 동나면 마지막 회차(3회차) 반응을 다시 쓴다 — 원문에 없는 문장을 짓지 않는다.
               .Set("onIdle", TutorialScript.CatIdleRounds()[2])
               .Set("onEndInterrogation", TutorialScript.CatEnding())
               .Set("onTokensExhausted", TutorialScript.CatEnding())
               .Set("onTrustBroken", TutorialScript.CatTrustBroken())
               // 경고 · 거부 대사는 원문에 없다 — 회차 대사(B 4회 연속 · 교차 2번째)가 그 자리를 맡는다.
               .Set("aggressionWarning", new DialogueSequence())
               .Set("refusalByFear", new DialogueSequence())
               .Set("toneAlternationWarning", new DialogueSequence())
               .Set("toneAlternationGameOver", new DialogueSequence())
               .Set("objectSpamWarning", new DialogueSequence())
               .Set("refusalByAnger", new DialogueSequence())
               // 노션 '조수 선택 (튜토리얼 중 가이드)' — 세피를 먼저. 세피 심문이 끝나면 고를 수 있다.
               .Set("selectable", true)
               .Set("unlockAfterSuspectIds", Ed.L("SEPI"))
               .Set("lockedReason", "…먼저 사람부터 상대하지.");

            // ============================================================ 챕터

            var chapter = Ed.CreateOrLoad<ChapterDefinition>(Root, "Chapter_Tutorial");
            chapter.Set("id", "CH_TUTORIAL")
                   .Set("displayName", "튜토리얼 — 누가 그랬지?")
                   .Set("isTutorial", true)
                   .Set("walkBlackSeconds", 1.5f)   // 2026-12-16 제작자: 장소 이동 — 1.5초 암전 + 걷는 소리
                   // 무반응: 대사 종료 5초 뒤 타이머 시작 → 15초에 판정. 7초부터 초침 연출.
                   .Set("idleSeconds", 15f)
                   .Set("idleGraceAfterDialogueSeconds", 5f)
                   .Set("preludeTalk", KeepStand(TutorialScript.PreludeTalk(), chapter.PreludeTalk, DialogueStand.Default))
                   .Set("preIncidentTalk", KeepStand(TutorialScript.PreIncidentTalk(), chapter.PreIncidentTalk, DialogueStand.Default))
                   .Set("cutsceneName", "일러스트 컷씬#1 — 주인공 독백")
                   .Set("cutscene", TutorialScript.Cutscene())
                   // 컷씬#1 ~ 수집 페이즈 전까지(컷씬 뒤 · 회상 뒤 · 사건 진행 #1) 객실 대화는 스탠드 없이 — 혼잣말 느낌(제작자 2026-10-24)
                   .Set("afterCutsceneTalk", KeepStand(TutorialScript.AfterCutsceneTalk(), chapter.AfterCutsceneTalk, DialogueStand.None))
                   .Set("flashbacks", Flashbacks(chapter,
                        ("회상씬 E#1", TutorialScript.FlashbackE1(), "Cutscenes/회상E1.png"),
                        ("회상씬 E#2", TutorialScript.FlashbackE2(), "Cutscenes/회상E2.png"),
                        ("회상씬 E#3", TutorialScript.FlashbackE3(), "Cutscenes/회상E3_1.png")))
                   // 회상 E#3 — 용의자의 "으앗! 자,잠깐! 여기는 위험ㅎ…!" 에서 작은 컷(회상E3_2)이 위에서 떨어진다 (2026-11-30 제작자).
                   .Set("flashbacks", WithInset(chapter.Flashbacks, 2, "Cutscenes/회상E3_2.png", 2))
                   .Set("afterFlashbackTalk", KeepStand(TutorialScript.AfterFlashbackTalk(), chapter.AfterFlashbackTalk, DialogueStand.None))
                   .Set("collectionGuide", TutorialScript.CollectionGuide())
                   .Set("intro", KeepStand(WithIllustration(TutorialScript.Incident(), chapter.Intro, 0, "Cutscenes/Scene#2.png"), chapter.Intro, DialogueStand.None))
                   .Set("sceneObjects", Ed.L(objRibbon, objCoffee, objGlimpse,
                                             objNewspaper, objTypewriter, objRoomInfo))
                   .Set("gatePass", TutorialScript.GatePass())
                   .Set("gateWarn", TutorialScript.GateWarn())
                   .Set("gateBlocked", TutorialScript.GateBlocked())
                   .Set("beforeSuspectSelect", TutorialScript.BeforeSuspectSelect())
                   .Set("beforeSuspectSelectRetry", TutorialScript.BeforeSuspectSelectRetry())
                   .Set("suspectSelectTalk", TutorialScript.SuspectSelectTalk())
                   .Set("suspectSelectPrompt", "누구부터 이야기를 들어볼까.")
                   .Set("firstRoundSuspects", Ed.L(sepi, cat))
                   // 2차 심문 스크립트([임시])는 세피 것만 있다.
                   .Set("secondRoundSuspects", Ed.L(sepi))
                   .Set("interrogationTitleFormat", "용의자 ‘{name}’ 심문 시작")
                   .Set("tutorialPopups", TutorialScript.TutorialPopups())
                   .Set("accusationTargets", Ed.L(sepi, cat))
                   // [임시] 단서 조합 — 잉크 4, 가설 최대 2, 조합식 3, 진입/실패/마무리/자기 비하 대사
                   .Set("hypotheses", recipes)
                   .Set("deductionInk", 4)
                   .Set("maxHypotheses", 2)
                   .Set("deductionFailures", TutorialScript.DeductionFailures())
                   .Set("deductionDuplicate", TutorialScript.DeductionDuplicate())
                   .Set("deductionReplacePrompt", TutorialScript.DeductionReplacePrompt())
                .Set("noSuspectsLeft", TutorialScript.NoSuspectsLeft())
                   .Set("deductionInkOut", TutorialScript.DeductionInkOut())
                   .Set("deductionIntro", TutorialScript.DeductionIntro())
                   .Set("deductionIntroRetry", TutorialScript.DeductionIntroRetry())
                   .Set("deductionAfterTutorial", TutorialScript.DeductionAfterTutorial())
                   .Set("deductionOutro", TutorialScript.DeductionOutro())
                   // 자기 비하의 [임시] 독백은 게임오버 엔딩 D-2([시안])가 대신한다 (2026-11-27). 다시 쓰려면 아래 줄의 빈 묶음을 TutorialScript.SelfLoathingEnding() 으로.
                   .Set("selfLoathingEnding", new DialogueSequence())
                   // [임시] 2차 심문 — 공용 타임 토큰 6, 지목 전 대사
                   .Set("secondRoundSelectPrompt", "가설을 들고, 누구에게 다시 물어볼까.")
                   .Set("hypothesisPickPrompt", "어떤 가설로 물어볼까.")
                   .Set("secondRoundPicksHypothesis", false)
                   .Set("confessionLocksAccusation", true)
                   .Set("accusationLockedReason", "…이미 답은 나왔다.")
                   .Set("beforeAccusation", TutorialScript.BeforeAccusation())
                   // [임시] 지목 — 가설 → 용의자 → 추론 두 갈래 → 호소 → 단서로 반박(맞을 때까지) → 결과
                   .Set("accusationHypothesisPrompt", "어떤 가설로 답을 낼까.")
                   .Set("accusationPrompt", "누가 가져갔다고 보십니까?")
                   .Set("accusationReasoningPrompt", "그렇다면, 어떻게 된 일인가.")
                   .Set("refutePrompt", "우측에서 반박할 단서를 고른다.")
                   .Set("refuteGuide", TutorialScript.RefuteGuide)   // 반박 튜토리얼 안내 (2026-12-03 제작자 원문)
                   .Set("accusationBranches", branches)
                   .Set("defaultAccusationBranch", accDefault);
            // 흐르는 시계 (2026-12-04) — [임시] 시각표. 표가 비어 있을 때만 채운다(인스펙터에서 고친 시각은 그대로).
            if (chapter.ClockMarks.Count == 0) chapter.Set("clockMarks", TutorialScript.ClockMarks());
            // 엔딩 컷씬(#End) — 엔딩 분기 컷씬들 뒤의 마지막 한 장 (2026-10-19 제작자: Scene #6).
            FillArt(chapter, "endingCutscene", "Cutscenes/Scene #6.png");

            // 엔딩 목록 · 게임오버 엔딩 연결 (엔딩 에셋은 위 '엔딩' 에서 만들었다)
            {
                var so = new SerializedObject(chapter);
                var list = so.FindProperty("endings");
                if (list != null)
                {
                    // 갈래에 엔딩이 붙어 있어 이 목록은 '갈래에 엔딩이 없을 때 지목한 사람으로 찾는' 예비다.
                    var want = new Object[] { endA1, endA2, endA3, endB1, endB2 };
                    list.arraySize = want.Length;
                    for (int i = 0; i < want.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = want[i];
                }
                void FillRef(string field, Object value)
                {
                    var prop = so.FindProperty(field);
                    if (prop != null && prop.objectReferenceValue == null) prop.objectReferenceValue = value;
                }
                FillRef("trustLostEnding", endD1);
                FillRef("selfLoathingGameOver", endD2);
                FillRef("wrongEvidenceEnding", endD3);
                FillRef("noLeadsGameOver", endD4);
                FillRef("chapterOneIntro", ch1Intro);
                FillRef("demoEndImage", Art("Cutscenes/Scene_End.png"));   // [임시]
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Ed.Save(endA1, endA2, endA3, endB1, endB2, endD1, endD2, endD3, endD4, ch1Intro, chapter);

            // ============================================================ 색인

            var db = Ed.CreateOrLoad<GameDatabase>(Root, "GameDatabase");
            db.EditorSetAll(
                Ed.L(chapter),
                Ed.L(ribbon, coffee, glimpse, newspaper, typewriter, roomInfo, lead1, lead2, lead3, lead4, recStore, recGoods, hyp1, hyp2, hyp3, hyp4),
                Ed.L(choiceFriendly, choiceAggressive, choiceRibbon, catFriendly, catAggressive, catCoffee, choice2Base, choice2H1, choice2H2, choice2H3, choice2H4),
                Ed.L(objRibbon, objCoffee, objGlimpse, objNewspaper, objTypewriter, objRoomInfo, intCat, intProfile, intSepi),
                Ed.L(sepi, cat));

            Ed.Save(ribbon, coffee, glimpse, newspaper, typewriter, roomInfo, lead1, lead2, lead3, lead4, recStore, recGoods, hyp1, hyp2, hyp3, hyp4,
                    objRibbon, objCoffee, objGlimpse, objNewspaper, objTypewriter, objRoomInfo, intCat, intProfile, intSepi,
                    choiceFriendly, choiceAggressive, choiceRibbon, catFriendly, catAggressive, catCoffee, choice2Base, choice2H1, choice2H2, choice2H3, choice2H4,
                    accH1Sepi, accH1Cat, accH2Sepi, accH2Cat, accH3Sepi, accH3Cat, accH4Sepi, accH4Cat, accDefault,
                    sepi, cat, chapter, db);
            Ed.Save(recipes.ToArray());
            BubbleKeeper.Restore(bubbles);
            AssetDatabase.Refresh();

            Debug.Log("[It is You] 튜토리얼 데이터 생성 완료 — " +
                      "수집품 6(단서 3/일반 3) + 심증 4 + 기록 2 + 가설 4, 선택지 3+3+5, 조합표 12, 지목 갈래 8, 엔딩 A3·B2·D4, 용의자 2, 챕터 1");
            return chapter;
        }

        // ============================================================== 헬퍼

        /// <summary>
        /// 회상 장면 목록. 이미 끼워 둔 그림은 같은 자리(순서)에 남긴다 — 빌더는 글자만 다시 쓴다.
        /// 그림 칸이 비어 있으면 art(Art/ 아래 경로)의 기본 그림을 넣는다.
        /// </summary>
        /// <summary>회상 한 컷에 작은 컷을 붙인다 — 이미 끼워 둔 작은 컷이 있으면 그대로 둔다.</summary>
        private static List<FlashbackScene> WithInset(IReadOnlyList<FlashbackScene> scenes, int index, string art, int line)
        {
            var list = new List<FlashbackScene>(scenes);
            if (index < list.Count && list[index] != null && list[index].Inset == null)
            {
                var sprite = Art(art);
                if (sprite != null) list[index].Set("inset", sprite).Set("insetAtLine", line).Set("insetDropSeconds", 0.45f);
            }
            return list;
        }

        private static List<FlashbackScene> Flashbacks(ChapterDefinition chapter, params (string name, DialogueSequence seq, string art)[] scenes)
        {
            var old = chapter.Flashbacks;
            var list = new List<FlashbackScene>();
            for (int i = 0; i < scenes.Length; i++)
            {
                var fb = new FlashbackScene();
                fb.Set("name", scenes[i].name).Set("sequence", scenes[i].seq);
                var fresh = !string.IsNullOrEmpty(scenes[i].art) ? Art(scenes[i].art) : null;
                var kept = old != null && i < old.Count && old[i] != null ? old[i].Image : null;
                // 새 그림이 예전 그림을 대신하는 이름(예: 회상E3 → 회상E3_1)이면 새 그림으로 바꾼다 (2026-11-30).
                var superseded = kept != null && fresh != null && fresh.name.StartsWith(kept.name + "_");
                if (kept != null && !superseded) fb.Set("image", kept);
                else if (fresh != null) fb.Set("image", fresh);
                // 작은 컷 — 인스펙터에서 바꿔 둔 값이 있으면 남긴다.
                if (old != null && i < old.Count && old[i] != null && old[i].Inset != null)
                    fb.Set("inset", old[i].Inset).Set("insetAtLine", old[i].InsetLineIndex + 1).Set("insetDropSeconds", old[i].InsetDropSeconds);
                list.Add(fb);
            }
            return list;
        }

        private const string ArtRoot = "Assets/_Project/Art/";

        private static Sprite Art(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + file);

        /// <summary>그림 칸이 비어 있을 때만 채운다. 제작자가 인스펙터에서 바꾼 그림은 건드리지 않는다.</summary>
        private static void FillArt(Object target, string field, string file)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || prop.objectReferenceValue != null) return;
            var sprite = Art(file);
            if (sprite == null) { Debug.LogWarning($"[It is You] 그림을 찾지 못했습니다 — {ArtRoot}{file}"); return; }
            prop.objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>지목한 용의자별 엔딩 분기 컷씬. 용의자가 비어 있으면(기본 갈래) 엔딩 D.</summary>
        private static List<Sprite> EndingCuts(string suspectId)
        {
            string[] files;
            if (suspectId == "SEPI") files = new[] { "Cutscenes/EA#1.png", "Cutscenes/EA#2.png", "Cutscenes/EA#3.png", "Cutscenes/EA#4.png" };
            else if (suspectId == "CAT") files = new[] { "Cutscenes/EB#1.png", "Cutscenes/EB#2.png" };
            else files = new[] { "Cutscenes/EADD#1.png" };
            var list = new List<Sprite>();
            foreach (var f in files) { var s = Art(f); if (s != null) list.Add(s); }
            return list;
        }

        /// <summary>
        /// 대사 묶음의 한 줄에 일러스트 팝업을 붙인다. 이전에 같은 자리에 끼워 둔 그림이 있으면 그것을 쓴다
        /// (빌더는 글자를 매번 다시 쓰지만 그림은 남긴다).
        /// </summary>
        /// <summary>
        /// 대사 묶음의 '스탠드'(대화 화면에 서 있을 인물)를 정한다. 인스펙터에서 바꿔 둔 값(화면 기본값이 아닌 것)은 그대로 두고,
        /// 없으면 fallback. 줄마다 바꿔 둔 스탠드도 같은 글의 줄이면 옮겨 준다 — 메뉴 5 로 다시 만들어도 남는다.
        /// </summary>
        private static DialogueSequence KeepStand(DialogueSequence fresh, DialogueSequence old, DialogueStand fallback)
        {
            if (fresh == null) return null;
            fresh.Set("stand", old != null && old.Stand != DialogueStand.Default ? old.Stand : fallback);
            for (int i = 0; old != null && i < old.Lines.Count && i < fresh.Lines.Count; i++)
            {
                var o = old.Lines[i]; var f = fresh.Lines[i];
                if (o != null && f != null && o.Stand != DialogueStand.Default && o.Text == f.Text) f.Set("stand", o.Stand);
            }
            return fresh;
        }

        private static DialogueSequence WithIllustration(DialogueSequence fresh, DialogueSequence old, int lineIndex, string file)
        {
            for (int i = 0; old != null && i < old.Lines.Count && i < fresh.Lines.Count; i++)
                if (old.Lines[i] != null && old.Lines[i].Illustration != null) fresh.Lines[i].Set("illustration", old.Lines[i].Illustration);
            var has = false;
            foreach (var l in fresh.Lines) if (l != null && l.Illustration != null) { has = true; break; }
            if (!has && lineIndex < fresh.Lines.Count) fresh.Lines[lineIndex].Set("illustration", Art(file));
            return fresh;
        }

        private const string EndingFolder = Root + "/Endings";

        /// <summary>
        /// 엔딩 에셋. 단계가 하나도 없을 때만(새로 만들었을 때) 대본 시안으로 채운다 — 제작자가 인스펙터에서 고친 엔딩은 건드리지 않는다.
        /// </summary>
        private static EndingDefinition Ending(string fileName, string title, string code, EndingKind kind, string suspectId,
            string gameOverMessage, System.Func<System.Func<string, Sprite>, List<EndingStep>> steps, string version = "")
        {
            var e = Ed.CreateOrLoad<EndingDefinition>(EndingFolder, fileName);
            // 단계가 있고 대본 판이 같으면 그대로 둔다(인스펙터에서 고친 것). 대본이 바뀌어 판이 올라가면 한 번 다시 채운다.
            if (e.Steps != null && e.Steps.Count > 0 && (e.ScriptVersion ?? string.Empty) == (version ?? string.Empty)) return e;
            e.Set("scriptVersion", version ?? string.Empty);
            e.Set("id", fileName)
             .Set("title", title)
             .Set("code", code ?? string.Empty)
             .Set("kind", kind)
             .Set("suspectId", suspectId ?? string.Empty)
             .Set("gameOverMessage", gameOverMessage ?? string.Empty)
             .Set("steps", steps(Art));
            EditorUtility.SetDirty(e);
            return e;
        }

        private static void DeleteIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
        }

        private static ClueDefinition Clue(string id, ClueKind kind, string unread, string read,
            string tooltip, bool keyClue)
        {
            var clue = Ed.CreateOrLoad<ClueDefinition>(ClueFolder, "Clue_" + id);
            clue.Set("id", id)
                .Set("kind", kind)
                .Set("unreadName", unread)
                .Set("readName", read)
                .Set("tooltip", tooltip)
                .Set("isKeyClue", keyClue)
                // 증언·리액션은 화면에 놓인 오브젝트가 아니므로 수집률 계산에서 뺀다.
                .Set("countsTowardCompletion", kind == ClueKind.Object);
            return clue;
        }

        private static InteractableDefinition Obj(string id, InteractableKind kind, string hoverLabel,
            ClueDefinition grantedClue, params DialogueLine[] onInspect)
        {
            var obj = Ed.CreateOrLoad<InteractableDefinition>(ObjectFolder, "Obj_" + id);
            obj.Set("id", id)
               .Set("kind", kind)
               .Set("hoverLabel", hoverLabel)
               .Set("grantedClue", grantedClue)
               .Set("onInspect", new List<DialogueLine>(onInspect))
               // 재조사 대사는 원문에 없다. 비워 두면 이미지 팝업만 다시 뜬다.
               .Set("onReinspect", new List<DialogueLine>())
               .Set("onAfterRead", new List<DialogueLine>());
            return obj;
        }

        private static ChoiceDefinition Choice(string id, ChoiceTone tone, string label,
            List<ChoicePass> passes,
            DialogueSequence idleFollowUp = null,
            string labelWhenInformed = null,
            List<string> labelSwapClueIds = null,
            List<string> requiredClueIds = null,
            List<string> requiredPromotedClueIds = null,
            bool availableFromStart = true)
        {
            var choice = Ed.CreateOrLoad<ChoiceDefinition>(ChoiceFolder, "Choice_" + id);
            choice.Set("id", id)
                  .Set("tone", tone)
                  .Set("label", label)
                  .Set("labelWhenInformed", labelWhenInformed ?? string.Empty)
                  .Set("labelSwapClueIds", labelSwapClueIds ?? new List<string>())
                  .Set("requiredClueIds", requiredClueIds ?? new List<string>())
                  .Set("requiredPromotedClueIds", requiredPromotedClueIds ?? new List<string>())
                  .Set("availableFromStart", availableFromStart)
                  .Set("passes", passes)
                  .Set("idleFollowUp", idleFollowUp ?? new DialogueSequence())
                  .Set("tokenCost", 1);
            return choice;
        }

        private static DialogueLine Line(SpeakerId speaker, string text,
            ExpressionId expression = ExpressionId.Neutral, string direction = null)
            => TutorialScript.Line(speaker, text, expression, direction);

        /// <summary>이 줄이 출력되는 동안 캐릭터를 클릭하면 단서가 되는 리액션을 붙인다.</summary>
        private static void Reacting(DialogueLine line, string clueId, float openDelay, float window)
        {
            var cue = new ReactionCue();
            cue.Set("clueId", clueId)
               .Set("openDelay", openDelay)
               .Set("window", window)
               .Set("expression", ExpressionId.Flustered)
               .Set("blurredFromRecallDepth", 2);
            line.Set("reaction", cue);
        }

        private static DialogueSequence Seq(string note, params DialogueLine[] lines)
            => TutorialScript.Seq(note, lines);
    }
}
