using System.Collections.Generic;
using UnityEngine;

namespace ItIsYou.Data
{
    /// <summary>
    /// 챕터 하나의 구성과 규칙 수치. 기획서의 임계값들이 코드가 아니라
    /// 여기에 모여 있어서, 밸런스 조정 때 스크립트를 건드리지 않아도 된다.
    /// </summary>
    [CreateAssetMenu(menuName = "It is You/Chapter", fileName = "Chapter_")]
    public class ChapterDefinition : ScriptableObject
    {
        [Header("식별")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        [Tooltip("켜면 튜토리얼 규칙이 적용된다. 신뢰도 페널티가 붙어도 심문이 끝나지 않고, " +
                 "대신 관련 설명 팝업이 뜬다.")]
        [SerializeField] private bool isTutorial;

        [Header("이동 연출 (2026-12-03) — 화면이 바뀔 때 검은 화면에서 걷는 소리와 함께 잠시 머문다")]
        [Tooltip("기차역 → 객실로 넘어갈 때의 이동 연출 이름. 사운드 표의 '이동 연출이 시작될 때' 줄에서 이 이름으로 걷는 소리를 고른다. 비우면 이동 연출 없이 보통 전환.")]
        [SerializeField] private string walkToTrain = "객실로";

        [Tooltip("객실 → 화장실(일러스트 컷씬#1)로 넘어갈 때의 이동 연출 이름. 비우면 보통 전환.")]
        [SerializeField] private string walkToRestroom = "화장실로";

        [Tooltip("이동 연출에서 검은 화면이 머무는 시간(초).")]
        [SerializeField] private float walkBlackSeconds = 1.5f;

        [Header("인트로 대화 (기차역)")]
        [Tooltip("인트로 카툰이 끝난 뒤, 기차에 오르기 전까지의 대화 — 노션 <대화 씬으로 화면 전환> 부터 튜토리얼 챕터 시작점 전까지. 배경은 기차역.")]
        [SerializeField] private DialogueSequence preludeTalk = new DialogueSequence();

        [Header("사건 이전")]
        [Tooltip("[게임플레이 배경_캐릭터 씬] — 기차에 오른 뒤의 평범한 대화.")]
        [SerializeField] private DialogueSequence preIncidentTalk = new DialogueSequence();

        [Tooltip("[일러스트 컷씬#1] 의 컷 이름. 그림이 없는 동안 화면에 표시된다.")]
        [SerializeField] private string cutsceneName = "일러스트 컷씬";

        [Tooltip("컷씬의 그림. 비어 있으면 더미 판이 표시된다.")]
        [SerializeField] private Sprite cutsceneImage;

        [Tooltip("[일러스트 컷씬#1] — 주인공 독백.")]
        [SerializeField] private DialogueSequence cutscene = new DialogueSequence();

        [Tooltip("컷씬에서 돌아온 뒤의 대화. 다시 [게임플레이 배경_캐릭터 씬].")]
        [SerializeField] private DialogueSequence afterCutsceneTalk = new DialogueSequence();

        [Tooltip("컷씬 뒤 대화 중간의 회상 장면들 — 노션 <회상씬으로 전환 E#1> <E#2> — 그림 세 장(E#1 ~ E#3)으로 나눴다. 차례로 화면을 덮었다 걷는다.")]
        [SerializeField] private List<FlashbackScene> flashbacks = new List<FlashbackScene>();

        [Tooltip("회상에서 돌아온 뒤의 대화 — <게임플레이 배경_캐릭터 일반 대화 씬으로 전환>.")]
        [SerializeField] private DialogueSequence afterFlashbackTalk = new DialogueSequence();

        [Tooltip("단서 수집 페이즈 처음에 한 번 도는 튜토리얼 — 노션 〈수집페이즈에 대한 튜토리얼 팝업〉.")]
        [SerializeField] private List<GuideStep> collectionGuide = new List<GuideStep>();

        [Tooltip("수집률이 경고 구간일 때 진행 여부를 묻는 팝업 문구.")]
        [SerializeField] private string collectionWarnQuestion = "아직 수집하지 못한 수집품/기록이 존재합니다. 단서 수집을 종료할까요?";

        [Header("인트로 (사건 발생)")]
        [Tooltip("<화면 전환> 사건 진행 #1 부터의 대사.")]
        [SerializeField] private DialogueSequence intro = new DialogueSequence();

        [Header("단서 수집 페이즈")]
        [SerializeField] private List<InteractableDefinition> sceneObjects = new List<InteractableDefinition>();

        [Tooltip("이 비율 이상 모으면 경고 없이 진행한다. 기획 기준 1.0")]
        [Range(0f, 1f)]
        [SerializeField] private float passThreshold = 1.0f;

        [Tooltip("이 비율 이상이면 경고 팝업 후 플레이어가 진행 여부를 고른다. 기획 기준 0.7")]
        [Range(0f, 1f)]
        [SerializeField] private float warnThreshold = 0.7f;

        [Tooltip("수집률 100% 일 때의 대사.")]
        [SerializeField] private DialogueSequence gatePass = new DialogueSequence();

        [Tooltip("경고 구간일 때의 대사.")]
        [SerializeField] private DialogueSequence gateWarn = new DialogueSequence();

        [Tooltip("진행 불가일 때의 대사.")]
        [SerializeField] private DialogueSequence gateBlocked = new DialogueSequence();

        [Header("용의자 선택")]
        [Tooltip("단서 수집이 끝나고, 두 사람을 자리에 앉히기까지의 대사.")]
        [SerializeField] private DialogueSequence beforeSuspectSelect = new DialogueSequence();

        [Tooltip("심증 0개 게임오버 뒤 '심문부터 다시'로 돌아왔을 때 위 대사 대신 나오는 대사 — 기시감 독백이 끼어 있다(노션 2026-11-30). 비우면 위 대사.")]
        [SerializeField] private DialogueSequence beforeSuspectSelectRetry = new DialogueSequence();

        [Tooltip("용의자 선택 화면에서 먼저 오가는 대화.")]
        [SerializeField] private DialogueSequence suspectSelectTalk = new DialogueSequence();

        [Tooltip("대화가 끝난 뒤 선택을 재촉하는 한 줄.")]
        [SerializeField] private string suspectSelectPrompt = "누구부터 이야기를 들어볼까.";

        [Header("심문")]
        [Tooltip("1차 심문에서 상대할 대상. 튜토리얼에서는 조수와 고양이.")]
        [SerializeField] private List<SuspectDefinition> firstRoundSuspects = new List<SuspectDefinition>();

        [Tooltip("2차 심문에서 상대할 대상. 비어 있으면 1차와 동일하게 쓴다.")]
        [SerializeField] private List<SuspectDefinition> secondRoundSuspects = new List<SuspectDefinition>();

        [Tooltip("심문에 막 들어갈 때 화면 가운데 잠깐 뜨는 제목. {name} 이 용의자 이름으로 바뀐다. " +
                 "기획: <용의자 ‘세피’ 심문 시작> *텍스트 이미지 애니메이션 및 소리 연출")]
        [SerializeField] private string interrogationTitleFormat = "용의자 ‘{name}’ 심문 시작";

        [Header("튜토리얼 팝업")]
        [Tooltip("숫자마다 페이지가 나뉜 설명 팝업. 트리거마다 한 챕터에 한 번만 뜬다.")]
        [SerializeField] private List<TutorialPopupDefinition> tutorialPopups = new List<TutorialPopupDefinition>();

        [Header("페널티 수치")]
        [Tooltip("강압 선택지를 몇 번 누르면 경고가 뜨는지. 기획 기준 3")]
        [SerializeField] private int aggressionWarnAt = 3;

        [Tooltip("강압 선택지를 몇 번 누르면 심문 거부인지. 기획 기준 4")]
        [SerializeField] private int aggressionRefuseAt = 4;

        [Tooltip("심문 오브젝트만 몇 번 연속 고르면 경고가 뜨는지. 기획 기준 3")]
        [SerializeField] private int objectSpamWarnAt = 3;

        [Tooltip("심문 오브젝트만 몇 번 연속 고르면 심문 거부인지. 기획 기준 4")]
        [SerializeField] private int objectSpamRefuseAt = 4;

        [Tooltip("친근/강압 교차를 몇 번 하면 경고인지. 기획 기준 1")]
        [SerializeField] private int toneAlternationWarnAt = 1;

        [Tooltip("친근/강압 교차를 몇 번 하면 게임오버인지. 기획 기준 2")]
        [SerializeField] private int toneAlternationGameOverAt = 2;

        [Tooltip("무반응으로 판정하기까지의 실제 시간(초). 기획 기준 15 (2026-09-22, 이전 30)")]
        [SerializeField] private float idleSeconds = 15f;

        [Tooltip("기억 짐작에서 조수의 도움을 쓸 때 드는 추가 타임 토큰.")]
        [SerializeField] private int assistRecallTokenCost = 1;

        [Tooltip("선택지 대사가 전부 끝난 뒤, 무반응 타이머가 다시 돌기까지의 유예 시간(초).")]
        [SerializeField] private float idleGraceAfterDialogueSeconds = 5f;

        [Header("화면 표기")]
        [Tooltip("화면 좌상단의 시계. 예: 10:24")]
        [SerializeField] private string sceneClock = "10:24";
        [Tooltip("시계 옆의 날짜 표기. 예: AM · 19--. 3. 19. Tue")]
        [SerializeField] private string sceneDate = "AM · 19--. 3. 19. Tue";
        [Tooltip("장소. 예: 대륙 횡단 열차")]
        [SerializeField] private string sceneLocation = "대륙 횡단 열차";

        [Header("화면 표기 — 흐르는 시계 (2026-12-04)")]
        [Tooltip("게임 흐름에 따라 시계를 돌리는 표. 페이즈에 들어갈 때, 또는 대화 묶음(이름 일부)이 시작될 때 시계가 그 시각으로 넘어간다.\n" +
                 "시각이 앞으로 가면 숫자가 굴러가며 넘어가고, 뒤로 가면(다시 하기 등) 바로 바뀐다. 시계 옆의 AM/PM 도 시각을 따라간다.")]
        [SerializeField] private List<ClockMark> clockMarks = new List<ClockMark>();
        [Tooltip("심문 중에 대화 묶음이 하나 지날 때마다 흐르는 분. 0 이면 위 표에 적은 때만 바뀐다. (2026-12-04 제작자: 시간이 흐르는 건 심문에서만)")]
        [SerializeField] private int minutesPerExchange = 1;
        [Tooltip("단서를 하나 얻을 때마다 흐르는 분. 0 이면 흐르지 않는다. (2026-12-04 제작자: 기본 0 — 단서 수집 중에는 흐르지 않게)")]
        [SerializeField] private int minutesPerClue = 0;
        [Tooltip("1차 심문에서 타임 토큰을 하나 쓸 때마다 흐르는 분 (2026-12-04 제작자: 2분). 0 이면 1차 심문도 대화마다 흐른다(위 칸).")]
        [SerializeField] private int minutesPerToken = 2;

        [Tooltip("심문 페이즈에서 우측 아래 아이콘 위에 작게 뜨는 'Tip' 글 (2026-12-04 제작자). 비우면 Tip 란이 숨는다.")]
        [TextArea(2, 4)]
        [SerializeField] private string interrogationTip = "대화창을 꾹 누르고 있으면 배속이됩니다.\n배속의 속도는 설정창에서 설정할 수 있습니다.";

        [Header("단서 조합 — 가설")]
        [Tooltip("가설 조합식. 물품 단서 + 정황 단서 → 추론. 여기 없는 짝은 전부 실패다.")]
        [SerializeField] private List<HypothesisRecipe> hypotheses = new List<HypothesisRecipe>();

        [Tooltip("시도 자원 — 잉크. 실패마다 하나 마른다. 기획 2026-09-23: 기본 4")]
        [SerializeField] private int deductionInk = 4;

        [Tooltip("저장할 수 있는 가설의 최대 수. 기획: 3 (튜토리얼 2)")]
        [SerializeField] private int maxHypotheses = 3;

        [Tooltip("실패 회차별 반응. 1회, 2회, 3회 이상… 부족하면 마지막 것을 되풀이한다.")]
        [SerializeField] private List<DialogueSequence> deductionFailures = new List<DialogueSequence>();

        [Tooltip("같은 가설을 또 만들려 했을 때.")]
        [SerializeField] private DialogueSequence deductionDuplicate = new DialogueSequence();

        [Tooltip("가설이 가득 찬 채 새 가설이 생겼을 때 — 지울 것을 고르라는 말.")]
        [SerializeField] private DialogueSequence deductionReplacePrompt = new DialogueSequence();
        [Tooltip("추론에서 「돌아가기」로 인물 선택에 왔는데 더 심문할 사람이 없을 때.")]
        [SerializeField] private DialogueSequence noSuspectsLeft = new DialogueSequence();

        [Tooltip("잉크가 다 마르고 가설이 하나라도 있어 페이즈가 저절로 끝날 때.")]
        [SerializeField] private DialogueSequence deductionInkOut = new DialogueSequence();

        [Header("2차 심문")]
        [Tooltip("2차 심문에서 누구를 심문할지 고르라는 한 줄.")]
        [SerializeField] private string secondRoundSelectPrompt = "가설을 들고 누구에게 갈까.";

        [Tooltip("2차 심문의 토큰이 다 떨어졌을 때, 지목으로 넘어가기 전의 대사.")]
        [SerializeField] private DialogueSequence beforeAccusation = new DialogueSequence();

        [Tooltip("범인 지목 화면의 한 줄.")]
        [SerializeField] private string accusationPrompt = "누가 가져갔다고 보십니까?";

        [Tooltip("2차 심문에서 상대를 고른 뒤, 어떤 가설로 물을지 고르라는 한 줄.")]
        [SerializeField] private string hypothesisPickPrompt = "어떤 가설로 물어볼까.";

        [Tooltip("지목 — 가설을 먼저 고르라는 한 줄.")]
        [SerializeField] private string accusationHypothesisPrompt = "어떤 가설로 답을 낼까.";

        [Tooltip("지목 — 추론 두 갈래 중 고르라는 한 줄.")]
        [SerializeField] private string accusationReasoningPrompt = "그렇다면, 어떻게 된 일인가.";

        [Tooltip("지목 — 반박할 단서를 고르라는 한 줄.")]
        [SerializeField] private string refutePrompt = "우측에서 반박할 단서를 고른다.";

        [Tooltip("지목 — 처음 반박할 때 한 번 뜨는 튜토리얼 안내 (2026-12-03). 단서 수집 튜토리얼과 같은 안내창으로, 화면이 어두워지고 우측 목록만 밝게 남는다. 비우면 뜨지 않는다.")]
        [TextArea(2, 5)]
        [SerializeField] private string refuteGuide;

        [Tooltip("〈가설〉 + 〈용의자〉 쌍마다의 추론 갈래.")]
        [SerializeField] private List<AccusationBranch> accusationBranches = new List<AccusationBranch>();

        [Tooltip("맞는 쌍이 없을 때 쓰는 기본 갈래.")]
        [SerializeField] private AccusationBranch defaultAccusationBranch;

        [Tooltip("엔딩 컷씬(#End) — 엔딩(End_) 에셋이 없을 때만 쓰는 예전 방식. 지목 결과의 엔딩 분기 컷씬들 뒤에 마지막으로 보이는 한 장. 비우면 생략.")]
        [SerializeField] private Sprite endingCutscene;

        [Header("엔딩 (2026-11-27)")]
        [Tooltip("지목 결과 엔딩들. 엔딩마다 '지목한 용의자' 칸이 맞는 것이 나온다. 지목 선택지에 엔딩을 직접 지정하면 그쪽이 먼저다.")]
        [SerializeField] private List<EndingDefinition> endings = new List<EndingDefinition>();

        [Tooltip("맞는 엔딩이 없을 때 쓰는 엔딩.")]
        [SerializeField] private EndingDefinition defaultEnding;

        [Tooltip("게임오버 — 심문 중 신뢰를 잃었을 때 (통상 게임오버, D-1).")]
        [SerializeField] private EndingDefinition trustLostEnding;

        [Tooltip("게임오버 — 잉크가 다 마르도록 가설을 잇지 못했을 때 (자기 비하, D-2).")]
        [SerializeField] private EndingDefinition selfLoathingGameOver;

        [Tooltip("게임오버 — 지목의 반박에서 엉뚱한 단서를 거듭 냈을 때 (D-3).")]
        [SerializeField] private EndingDefinition wrongEvidenceEnding;

        [Tooltip("게임오버 — 1차 심문에서 심증을 하나도 모으지 못한 채 추론으로 가려 할 때 (자존감 하락, 노션 2026-11-30). '심문부터 다시'.")]
        [SerializeField] private EndingDefinition noLeadsGameOver;

        [Header("2차 심문 · 지목 (2026-11-30)")]
        [Tooltip("켜면 2차 심문에 들어가기 전에 가설을 하나 고른다(예전 방식). 끄면 가설마다의 선택지가 심문 안에 함께 뜬다(노션 2026-11-30).")]
        [SerializeField] private bool secondRoundPicksHypothesis = false;

        [Tooltip("켜면 2차 심문에서 자백한(이야기를 마무리 짓는 선택지를 들은) 용의자만 지목할 수 있다 — 노션 C 엔딩: '범인 선택에서 고양이가 선택이 불가해진다'.")]
        [SerializeField] private bool confessionLocksAccusation = true;

        [Tooltip("지목에서 고를 수 없게 된 인물을 눌렀을 때의 한 줄.")]
        [SerializeField] private string accusationLockedReason = "…이미 답은 나왔다.";

        [Tooltip("지목의 반박에서 엉뚱한 단서를 이만큼 내면 게임오버(D-3). 0 이면 꺼짐 — 맞는 단서를 낼 때까지 계속 고른다(2026-09-23 확정 규칙).")]
        [SerializeField] private int wrongRefuteGameOverAt = 0;

        [Header("1챕터 인트로 · 데모 종료")]
        [Tooltip("일반 엔딩이 끝난 뒤 이어지는 1챕터 인트로 — 대화 장면 → 컷씬. 엔딩과 같은 방식(단계)으로 만든다.")]
        [SerializeField] private EndingDefinition chapterOneIntro;

        [Tooltip("데모 종료 화면의 배경 그림. [임시]")]
        [SerializeField] private Sprite demoEndImage;

        [Tooltip("데모 종료 화면의 어두운 상자 안 문장.")]
        [TextArea(1, 4)]
        [SerializeField] private string demoEndMessage = "데모를 플레이해주셔서 감사합니다";

        [Tooltip("조합 페이즈에 들어갈 때의 대사.")]
        [SerializeField] private DialogueSequence deductionIntro = new DialogueSequence();

        [Tooltip("추론 게임오버 뒤 '추론부터 다시'로 돌아왔을 때 위 대사 대신 — 기시감 독백이 붙어 있다(노션 2026-11-30). 비우면 위 대사.")]
        [SerializeField] private DialogueSequence deductionIntroRetry = new DialogueSequence();

        [Tooltip("추론 튜토리얼 팝업이 닫힌 뒤의 대사(노션 '하단 대화창'). 처음 들어올 때만.")]
        [SerializeField] private DialogueSequence deductionAfterTutorial = new DialogueSequence();

        [Tooltip("필요한 추론을 다 만들었을 때의 대사. 이 뒤에 2차 심문으로 넘어간다.")]
        [SerializeField] private DialogueSequence deductionOutro = new DialogueSequence();

        [Tooltip("잉크가 다 마른 채 또 틀렸을 때 — 자기 비하 게임오버 직전의 독백.")]
        [SerializeField] private DialogueSequence selfLoathingEnding = new DialogueSequence();

        [Header("조합 / 지목")]
        [SerializeField] private List<CombinationRecipe> recipes = new List<CombinationRecipe>();

        [Tooltip("범인 지목 대상. 보통 firstRoundSuspects 와 같다.")]
        [SerializeField] private List<SuspectDefinition> accusationTargets = new List<SuspectDefinition>();

        [Tooltip("기획상 '정답'에 해당하는 용의자 id. 비워 두면 정답 판정을 하지 않는다.")]
        [SerializeField] private string cannonicalCulpritId;

        // ---- 접근자 ----
        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? id : displayName;
        public bool IsTutorial => isTutorial;

        public string SceneClock => sceneClock;
        public string SceneDate => sceneDate;
        public string SceneLocation => sceneLocation;
        public IReadOnlyList<ClockMark> ClockMarks => clockMarks;
        public int MinutesPerExchange => Mathf.Max(0, minutesPerExchange);
        public int MinutesPerClue => Mathf.Max(0, minutesPerClue);
        public int MinutesPerToken => Mathf.Max(0, minutesPerToken);
        public string InterrogationTip => interrogationTip;

        public IReadOnlyList<HypothesisRecipe> Hypotheses => hypotheses;
        public int DeductionInk => Mathf.Max(1, deductionInk);
        public int MaxHypotheses => Mathf.Max(1, maxHypotheses);
        public IReadOnlyList<DialogueSequence> DeductionFailures => deductionFailures;
        public DialogueSequence DeductionDuplicate => deductionDuplicate;
        public DialogueSequence DeductionReplacePrompt => deductionReplacePrompt;
        public DialogueSequence NoSuspectsLeft => noSuspectsLeft;
        public DialogueSequence DeductionInkOut => deductionInkOut;
        public DialogueSequence DeductionIntro => deductionIntro;
        public DialogueSequence DeductionIntroFor(bool retry)
            => retry && deductionIntroRetry != null && !deductionIntroRetry.IsEmpty ? deductionIntroRetry : deductionIntro;
        public bool SecondRoundPicksHypothesis => secondRoundPicksHypothesis;
        public bool ConfessionLocksAccusation => confessionLocksAccusation;
        public string AccusationLockedReason => accusationLockedReason;
        public DialogueSequence DeductionAfterTutorial => deductionAfterTutorial;
        public DialogueSequence DeductionOutro => deductionOutro;
        public DialogueSequence SelfLoathingEnding => selfLoathingEnding;

        public string SecondRoundSelectPrompt => secondRoundSelectPrompt;
        public DialogueSequence BeforeAccusation => beforeAccusation;
        public string AccusationPrompt => accusationPrompt;
        public string HypothesisPickPrompt => hypothesisPickPrompt;
        public string AccusationHypothesisPrompt => accusationHypothesisPrompt;
        public string AccusationReasoningPrompt => accusationReasoningPrompt;
        public string RefutePrompt => refutePrompt;
        public string RefuteGuide => refuteGuide;
        public IReadOnlyList<AccusationBranch> AccusationBranches => accusationBranches;

        /// <summary>가설 + 용의자 쌍의 추론 갈래. 없으면 기본 갈래(그것도 없으면 null).</summary>
        public AccusationBranch FindAccusationBranch(string hypothesisId, string suspectId)
        {
            if (accusationBranches != null)
            {
                for (int i = 0; i < accusationBranches.Count; i++)
                {
                    var b = accusationBranches[i];
                    if (b != null && b.Matches(hypothesisId, suspectId)) return b;
                }
            }
            return defaultAccusationBranch;
        }

        /// <summary>실패 회차(1부터)에 맞는 반응. 목록이 짧으면 마지막 것을 쓴다.</summary>
        public DialogueSequence GetDeductionFailure(int round)
        {
            if (deductionFailures == null || deductionFailures.Count == 0) return null;
            var i = Mathf.Clamp(round - 1, 0, deductionFailures.Count - 1);
            return deductionFailures[i];
        }

        /// <summary>이 id 가 어떤 조합식의 결과(가설)인가.</summary>
        public bool IsHypothesisResult(string clueId)
        {
            if (string.IsNullOrEmpty(clueId) || hypotheses == null) return false;
            for (int i = 0; i < hypotheses.Count; i++)
            {
                var h = hypotheses[i];
                if (h != null && h.Result != null && h.Result.Id == clueId) return true;
            }
            return false;
        }

        /// <summary>두 단서에 맞는 조합식. 없으면 null.</summary>
        public HypothesisRecipe FindHypothesis(string a, string b)
        {
            if (hypotheses == null) return null;
            for (int i = 0; i < hypotheses.Count; i++)
            {
                var h = hypotheses[i];
                if (h != null && h.Matches(a, b)) return h;
            }
            return null;
        }

        public DialogueSequence PreludeTalk => preludeTalk;
        public DialogueSequence PreIncidentTalk => preIncidentTalk;
        public string WalkToTrain => walkToTrain;
        public string WalkToRestroom => walkToRestroom;
        public float WalkBlackSeconds => walkBlackSeconds;
        public string CutsceneName => cutsceneName;
        public Sprite CutsceneImage => cutsceneImage;
        public DialogueSequence Cutscene => cutscene;
        public DialogueSequence AfterCutsceneTalk => afterCutsceneTalk;
        public IReadOnlyList<FlashbackScene> Flashbacks => flashbacks;
        public DialogueSequence AfterFlashbackTalk => afterFlashbackTalk;
        public Sprite EndingCutscene => endingCutscene;
        public IReadOnlyList<EndingDefinition> Endings => endings;
        public EndingDefinition DefaultEnding => defaultEnding;
        public EndingDefinition ChapterOneIntro => chapterOneIntro;
        public Sprite DemoEndImage => demoEndImage;
        public string DemoEndMessage => demoEndMessage;
        public int WrongRefuteGameOverAt => Mathf.Max(0, wrongRefuteGameOverAt);

        /// <summary>
        /// 지목 결과에 맞는 엔딩. 선택지에 지정된 것 → 지목한 용의자가 같은 것 → 기본 엔딩. 없으면 null(예전 방식으로 컷만 보인다).
        /// </summary>
        public EndingDefinition FindEnding(AccusationOption option, string accusedId)
        {
            if (option != null && option.Ending != null) return option.Ending;
            if (endings != null && !string.IsNullOrEmpty(accusedId))
                for (int i = 0; i < endings.Count; i++)
                    if (endings[i] != null && endings[i].SuspectId == accusedId) return endings[i];
            return defaultEnding;
        }

        /// <summary>게임오버 종류에 맞는 엔딩. 없으면 null(게임오버 화면만 뜬다).</summary>
        public EndingDefinition FindGameOverEnding(GameOverKind kind) => kind switch
        {
            GameOverKind.Standard => trustLostEnding,
            GameOverKind.SelfLoathing => selfLoathingGameOver,
            GameOverKind.WrongEvidence => wrongEvidenceEnding,
            GameOverKind.NoLeads => noLeadsGameOver,
            _ => null
        };

        /// <summary>id 로 엔딩을 찾는다 — 세이브에서 엔딩 도중을 불러올 때.</summary>
        public EndingDefinition FindEndingById(string endingId)
        {
            if (string.IsNullOrEmpty(endingId)) return null;
            foreach (var e in new[] { defaultEnding, trustLostEnding, selfLoathingGameOver, wrongEvidenceEnding, noLeadsGameOver, chapterOneIntro })
                if (e != null && e.Id == endingId) return e;
            if (endings != null)
                for (int i = 0; i < endings.Count; i++)
                    if (endings[i] != null && endings[i].Id == endingId) return endings[i];
            if (accusationBranches != null)
                foreach (var b in accusationBranches)
                    if (b != null && b.Options != null)
                        foreach (var o in b.Options)
                            if (o != null && o.Ending != null && o.Ending.Id == endingId) return o.Ending;
            return null;
        }
        public IReadOnlyList<GuideStep> CollectionGuide => collectionGuide;
        public string CollectionWarnQuestion => collectionWarnQuestion;
        public DialogueSequence Intro => intro;
        public IReadOnlyList<InteractableDefinition> SceneObjects => sceneObjects;
        public float PassThreshold => passThreshold;
        public float WarnThreshold => warnThreshold;
        public DialogueSequence GatePass => gatePass;
        public DialogueSequence GateWarn => gateWarn;
        public DialogueSequence GateBlocked => gateBlocked;

        public DialogueSequence BeforeSuspectSelect => beforeSuspectSelect;
        public DialogueSequence BeforeSuspectSelectFor(bool retry)
            => retry && beforeSuspectSelectRetry != null && !beforeSuspectSelectRetry.IsEmpty ? beforeSuspectSelectRetry : beforeSuspectSelect;
        public DialogueSequence SuspectSelectTalk => suspectSelectTalk;
        public string SuspectSelectPrompt => suspectSelectPrompt;

        public IReadOnlyList<SuspectDefinition> FirstRoundSuspects => firstRoundSuspects;
        /// <summary>
        /// 2차 심문 대상. 비워 두면 2차 심문이 없는 챕터라는 뜻이다.
        /// 1차와 같은 인물을 다시 만나려면 명시적으로 다시 넣는다 — 암묵적 반복은 사고를 부른다.
        /// </summary>
        public IReadOnlyList<SuspectDefinition> SecondRoundSuspects => secondRoundSuspects;

        public string InterrogationTitleFormat => interrogationTitleFormat;
        public IReadOnlyList<TutorialPopupDefinition> TutorialPopups => tutorialPopups;

        public int AggressionWarnAt => aggressionWarnAt;
        public int AggressionRefuseAt => aggressionRefuseAt;
        public int ObjectSpamWarnAt => objectSpamWarnAt;
        public int ObjectSpamRefuseAt => objectSpamRefuseAt;
        public int ToneAlternationWarnAt => toneAlternationWarnAt;
        public int ToneAlternationGameOverAt => toneAlternationGameOverAt;
        public float IdleSeconds => idleSeconds;
        public int AssistRecallTokenCost => Mathf.Max(0, assistRecallTokenCost);
        public float IdleGraceAfterDialogueSeconds => Mathf.Max(0f, idleGraceAfterDialogueSeconds);

        public IReadOnlyList<CombinationRecipe> Recipes => recipes;
        public IReadOnlyList<SuspectDefinition> AccusationTargets =>
            (accusationTargets != null && accusationTargets.Count > 0) ? accusationTargets : firstRoundSuspects;
        public string CannonicalCulpritId => cannonicalCulpritId;

        /// <summary>심문 진입 제목. 형식이 비어 있으면 띄우지 않는다.</summary>
        public string BuildInterrogationTitle(SuspectDefinition suspect)
        {
            if (string.IsNullOrEmpty(interrogationTitleFormat) || suspect == null) return string.Empty;
            return interrogationTitleFormat.Replace("{name}", suspect.DisplayName);
        }

        /// <summary>해당 트리거의 튜토리얼 팝업. 튜토리얼 챕터가 아니거나 없으면 null.</summary>
        public TutorialPopupDefinition FindTutorialPopup(TutorialPopupTrigger trigger)
        {
            if (!isTutorial || tutorialPopups == null) return null;
            for (int i = 0; i < tutorialPopups.Count; i++)
            {
                var p = tutorialPopups[i];
                if (p != null && p.Trigger == trigger && !p.IsEmpty) return p;
            }
            return null;
        }

        /// <summary>수집률 계산에 포함되는 단서 전체.</summary>
        public IEnumerable<ClueDefinition> EnumerateCountedClues()
        {
            if (sceneObjects == null) yield break;
            for (int i = 0; i < sceneObjects.Count; i++)
            {
                var obj = sceneObjects[i];
                if (obj == null || !obj.GrantsClue) continue;
                var clue = obj.GrantedClue;
                if (clue.CountsTowardCompletion) yield return clue;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (warnThreshold > passThreshold) warnThreshold = passThreshold;
        }
#endif
    }
}
