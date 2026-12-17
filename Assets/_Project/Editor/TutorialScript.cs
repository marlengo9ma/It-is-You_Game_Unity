using System.Collections.Generic;
using ItIsYou.Data;
using UnityEngine;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 튜토리얼 챕터의 시나리오 스크립트. 노션 〈시나리오〉 〈시스템 기획 및 화면 전환〉 문서의 원문을 그대로 옮긴 것이다.
    ///
    /// 문서의 구획이 그대로 메서드 하나가 된다:
    ///   [게임플레이 배경_캐릭터 씬] → [일러스트 컷씬#1] → [게임플레이 배경_캐릭터 씬]
    ///   → &lt;화면 전환&gt; 사건 진행 #1 → 단서 수집 → 용의자 선택 → 세피 심문
    ///
    /// 문장은 손대지 않는다. 표현을 다듬고 싶어지는 자리가 있더라도,
    /// 그건 이 파일이 아니라 노션 쪽에서 고쳐야 한 벌만 존재하게 된다.
    /// TSV 임포터가 완성되면 이 파일의 역할은 임포터가 가져간다.
    /// </summary>
    public static class TutorialScript
    {
        // ================================================================ 인트로 대화 (기차역)

        /// <summary>
        /// 인트로 카툰 뒤의 기차역 대화 — 노션 〈인트로(카툰)〉 의 &lt;대화 씬으로 화면 전환&gt; 부터 「튜토리얼 챕터」 직전까지.
        /// 화자 표시가 없는 따옴표 대사는 앞뒤 서술로 화자를 정했다(세피 / 당신).
        /// </summary>
        public static DialogueSequence PreludeTalk() => Seq("인트로 대화 — 기차역",
            N("당신이 누군가의 인적사항이 적힌 서류에 짧막한 메모를 남기는 사이,\n" +
              "서류의 증명사진 속 얼굴과 비슷하게 생긴 소녀가 저 멀리서 당신을 발견하고는 빠른 걸음으로 다가오고 있는 것을 발견한다."),
            N("다가오고 있는 소녀의 얼굴에는 약간의 긴장감과 미안함이 느껴지고 있다."),
            N("마치 자신의 잘못을 아는 듯한 머쓱함과 상사와의 첫 대면이라는 상황이 겹쳐서인지 표정과 행동에는 조급함이 묻어나고 있다."),
            A("안녕하세요 조사관님, 저,저는 저번 파트너분의 부상으로 인해 임시 배치된 보조조사관 '세피’라고 합니다!", ExpressionId.Nervous),
            P("…음."),
            N("자신을 ‘세피’라고 소개한 소녀는 인사를 마치고, 자신이 들고 있던 가방에서 서류철 하나를 서둘러 꺼내어 들고는 당신에게 조심스럽게 내민다."),
            A("이번 사건에 대한 개요 파일입니다!", ExpressionId.Nervous),
            N("건내받은 서류철 속에는 이번에 배정받은 사건에 대한 문서와 이번 출장의 필요에 따라 지원된 기차표가 들어있었다."),
            N("당신은 기차표를 꺼내 안주머니에 집어넣고는 다른 문서를 꺼내들어 사건에 대한 개요와 정황을 간단히 읽어보는 당신."),
            N("시선을 올려 소녀를 쳐다보자 당신에게서 느껴지는 어딘가 언짢은 분위기와 무게감을 느낀 듯, 눈치를 보고 있는 소녀가 보인다."),
            N("곧장 당신의 시선을 눈치 챈 소녀는 조심스럽게 당신에게 부연 설명을 덧붙이려 한다."),
            A("급히 배정된 강력 사건이니 만큼, 본부에서는 조사관님께 필요한 인수인계를 받았으니 언제든 의ㅈ..", ExpressionId.Nervous),
            P("…출발하죠."),
            A("네?..넵!", ExpressionId.Flustered),
            N("소녀에게는 크게 신경을 쓰지 않고 있다는 듯, 당신은 서류를 대충 훑어보고는 자리를 정리하고 일어난다."),
            N("소녀는 그런 당신의 행동에 순간 당황했다가 정신을 차리고 당신을 따라 이동하기 위해 걸음을 옮긴다."),
            P("…저 타자기도 챙겨요. 당신껍니다."),
            A("..네?", ExpressionId.Surprised),
            N("잊었었다는 듯, 무심한 한 마디를 툭 던지고 먼저 기차 안으로 향하는 당신."),
            N("잠시 멀뚱히 서있던 소녀는 당신과 타자기를 번갈아 바라본다."),
            N("예상치 못한 선물에 조금은 긴장이 풀린 걸까?"),
            N("소녀가 살며시 미소를 짓고는 타자기를 챙겨 다소 가벼워진 발걸음으로 당신을 따라 기차에 올라탄다."));

        // ================================================================ 사건 이전

        /// <summary>[게임플레이 배경_캐릭터 씬] — 기차에 오른 뒤, 사건 발생 전.</summary>
        public static DialogueSequence PreIncidentTalk() => Seq("사건 이전 — 객실",
            N("기차에 올라타고 약간의 시간이 흐른 뒤, 당신은 다소 후회스러운 얼굴을 하고 있다."),
            N("소녀는 당신의 선물이 마음에 들었는지 휴대용 타자기를 계속 두들기며 조잘 조잘 떠들고 있다. " +
              "당신의 행동으로 인해 긴장이 풀려 거리감이 가까워졌거나, 본래 이런 성격이거나, 둘 중 하나임은 분명하다."),
            A("…그래서 본부 기록에는 수사관님이 완전 무섭게 묘사되어 있더라고요! " +
              "선배님들이 남긴 기록을 보면, 수사할 때 사람이 180도씩 180번 바뀐다면서요? " +
              "악령이 씌었다는 소문도 있고, 심문할 때는 상냥하다가 갑자기 소리를 질러서 " +
              "용의자가 기절한 적도 한두 번이 아니라면서요! ",
              ExpressionId.Smile),
            P("…"),
            N("당신은 소녀의 조잘거림에 질려가면서도 전 파트너가 복귀하면 쓴소리를 좀 해야겠다고 마음 먹는다."),
            A("그런데 이게 무슨 일! 무뚝뚝한 듯 보이지만 사실은 이렇게 센스넘치고 귀여운 선물을 " +
              "준비해주시는 마음 따듯한 수사관님이셨을 줄은 몰랐지 뭐예요?",
              ExpressionId.Smile),
            P("…그만. 잠시 일 좀 보고 오겠습니다."),
            A("..큼큼, 네~", ExpressionId.Nervous),
            N("당신은 간지러운 분위기를 이기지 못 하고 급하게 자리에서 일어났다. " +
              "그런 분위기를 느꼈는지, 소녀도 조금은 진정하려는 것처럼 자신의 옷매무새를 다듬으며 발랄하게 대답한다."));

        /// <summary>[일러스트 컷씬#1] — 화장실 칸, 주인공 독백과 세계관 설명.</summary>
        public static DialogueSequence Cutscene() => Seq("일러스트 컷씬#1 — 주인공 독백",
            I("…"),
            N("당신은 기차 내의 화장실 칸으로 향하고, 이내 세면대의 거울 앞에 서서 한숨을 내쉰다. " +
              "당신은 사실 소녀가 가진 능력에 대해 약간의 의구심을 품고 있다. " +
              "지나치게 어린 나이에 현장에 발령된 것으로도 모자라, 소녀가 가진 이력 역시 과하게 부풀려졌다고 느꼈기 때문이다."),
            N("특히 특기란에 적혀있던 ‘순간 기억 능력’ 에 공인까지 붙어있는 경우는 당신으로서도 처음 보는 것이다."),
            I("무언가 높은 사람의 뒷배라도 있는 건가?"),
            N("충분히 있을 만한 이야기이다."),
            N("하지만 서류상이라면 모를까, 실제 사건 현장에서는 허위 기재는 엄연한 징계대상이자, " +
              "확실히 하지 않으면 도리어 위험요소가 될 수 있기에 이는 절대로 있어서는 안 되는 일이다."),
            P("…이름이 뭐라고 했지? 세라?"),
            N("당장은 서류가 없으니 확인 할 방도는 없지만 왠지 입에 잘 안 붙은 이름이였다."),
            P("뭐, 정 안 되면 현장에서 인력 교체 요청을 하면 되니."),
            N("‘그 정도야 뭐, 한 번쯤은 괜찮겠지.’ 생각하며 당신은 옷매무새를 다듬은 뒤 자리로 돌아갈 채비를 마쳤다."),
            N("물론 이런 여유는 당연하다. 당신은 이 시대에 가장 각광 받는 직업을 가진 사람이니까."),
            N("‘표정 심리 수사관‘."),
            N("현재 당신이 가진 직업이자, 최근 새롭게 만들어진 수사 기법인 ‘표정 행동 해부학’ 을 " +
              "주력으로 각종 사건에 대한 수사를 진행하는 특수 직업이다."),
            N("최근 급증하는 신종 범죄에 맞서기 위해 다양한 실험적 기법을 시도하는 수사팀이 꾸려졌고, " +
              "그중 '과학 수사'는 대중에게 '이단'으로 취급받았다. " +
              "지문이나 혈흔 같은 보이지 않는 증거는 사람들에게 마녀사냥처럼 불합리하게 느껴졌다."),
            N("반면, '표정 행동 해부학'은 달랐다. 타인의 미세한 표정과 행동을 통계학적인 수치와 근거로 " +
              "분석하여 자백을 끌어내는 방식은 직관적이고 설득력 있었다. " +
              "특히, 앞서 과학 수사팀이 잘못 지목했던 범인을 표정 수사로 바로잡았던 사건은 " +
              "이 새로운 수사 기법에 대한 절대적인 신뢰를 구축했다."),
            N("그렇게 당신처럼 타인의 표정과 행동을 읽어내는 데 천부적인 재능을 가진 이들은 " +
              "엄중하고 까다로운 선발 과정을 거쳐 '표정 행동 수사관'으로 임명되었다."),
            N("젊은 나이에 높은 검거율과 뛰어난 능력을 인정받은 당신은, " +
              "그렇게 언제나 처럼 또 다시 새로운 사건을 맡게 되었다."));

        /// <summary>[게임플레이 배경_캐릭터 씬] — 복도를 지나 자리로 돌아가는 길.</summary>
        public static DialogueSequence AfterCutsceneTalk() => Seq("사건 이전 — 복도",
            P("…그러니까 조심 좀 하라니까."),
            N("당신은 복도를 통해 객실 방향으로 걸어가며 앞선 사건까지 함께 했던, " +
              "말 주변은 없지만 일에는 열정이 넘쳤던 전 보조 수사관을 생각했다."));

        /// <summary>
        /// &lt;회상씬으로 전환 E#1&gt; · &lt;E#2&gt; — 2026-10-13 노션 추가. 회상 속 인물(용의자 · 이전 조수 · 행인)은
        /// 한 번만 나오므로 화자 종류 대신 이름을 직접 적는다.
        ///
        /// 회상 그림이 세 장(회상E1~E3)이 되어 대사를 세 컷으로 나눴다(제작자 2026-11-20). 글은 그대로, 나눈 자리만 바뀌었다.
        /// · E#1 대치 — 노션 E#1 의 앞 세 줄
        /// · E#2 추격 — 노션 E#1 의 뒤 두 줄
        /// · E#3 사고 — 노션 E#2 전체
        /// </summary>
        public static DialogueSequence FlashbackE1() => Seq("회상씬 E#1",
            P("뭐, 어떻게 봐도 당신이 범인임을 모든 정황과 단서들이 말해주는 듯 하군요."),
            Who("용의자", SpeakerId.SuspectA, "에잇, 이젠 됐습니다! 이야기도 제대로 듣지도 않고, 나라고 그러고 싶어서 그런 건 줄 알아!"),
            P("?! 어딜 도망가는 겁니까!!"));

        public static DialogueSequence FlashbackE2() => Seq("회상씬 E#2",
            Who("이전 조수", SpeakerId.SuspectB, "…제가 가겠습니다!"),
            Who("용의자", SpeakerId.SuspectA, "하하!! 내가 그 동안의 소매치기 짬빠가 얼마인데! 쉽게 잡혀줄 것 같아?"));

        public static DialogueSequence FlashbackE3() => Seq("회상씬 E#3",
            Who("이전 조수", SpeakerId.SuspectB, "붙잡았ㅅ..!"),
            Who("용의자", SpeakerId.SuspectA, "으앗! 자,잠깐! 여기는 위험ㅎ…!"),
            P("…!  조심하십시오! 그 방향은..!"),
            N("((쾅))"),
            Who("행인", SpeakerId.SuspectC, "꺄악! 여기 사람이 치였어요!!"),
            N("…"),
            N("그는 바로 이전 사건에서 심문 도중에 도주하려던 용의자를 추적하는 도중, 용의자와 함께 자동차에 치여 부상을 입게 되었다."),
            N("불행 중 다행(?)인지 치이기 직전 붙잡았던 용의자가 대부분의 충격을 흡수해준 덕에 생명에는 큰 지장은 없는 듯 하다."),
            N("하지만 그렇더라도 당분간은 거동에 문제가 생겼기에, 아무래도 현장 수사를 함께하기에는 무리가 있게 되었다."));

        /// <summary>&lt;게임플레이 배경_캐릭터 일반 대화 씬으로 전환&gt; — 회상에서 돌아와 객실까지.</summary>
        public static DialogueSequence AfterFlashbackTalk() => Seq("사건 이전 — 회상 뒤",
            N("본부에서는 그런 그를 대신하여 아까의 소녀를 당신의 보조 수사관으로 배치해 주어, 함께 이 기차에 오르게 된 것이다."),
            P("아무렴, 조용히만 갔으면 좋겠군요."),
            N("아까의 상황을 재차 떠올렸던 당신은 약간 질린 듯한 표정을 지으며 소리내어 혼잣말을 뱉어내었다."),
            N("약간의 바램을 담은 혼잣말은 안타깝게도 객실에 복귀함과 함께 거부당해버렸지만 말이다."));

        // ================================================================ 사건 진행

        /// <summary>&lt;화면 전환&gt; 사건 진행 #1 — 사라진 만년필과 두 명?의 용의자.</summary>
        public static DialogueSequence Incident() => Seq("사건 진행 #1 — 사라진 만년필",
            P("…그래서 이게 무슨 일이죠?"),
            N("당신은 다소 엉망이 된 테이블과 주변 바닥, 그리고 어질러진 주변을 정돈하며 " +
              "일부로 당신의 눈을 피하는 듯한 소녀와, 왜 인지는 모르겠지만 테이블 위에서 " +
              "만족스러운 표정으로 식빵을 굽고 있는 검은 고양이 한 마리를 마주했다."),
            A("하하… 어서 오세요, 수사관님. 금방 정리할게요. 조금만 기다려주세요!", ExpressionId.Nervous),
            C("웨옹."),
            N("아무래도 이 난장판이 된 상황은 저 고양이의 등장과 연관이 있겠거니 싶어 보였다."),
            N("당신은 버릇처럼 미간을 문지르며, 소녀를 도와 자리를 정돈하기 시작했다."),
            I("입 밖으로도 꺼냈으면 안 되는 거였나."),
            N("당신은 방금 전에 혼잣말로 빌었던 바람을 생각하며, 이전에 동료들과 이야기 나누었던 " +
              "‘징크스’나 ‘플래그’와 같은 심리적 현상에 대한 이야기를 떠올렸다."),
            N("그러는 와중, 아까 서류 뭉치와 함께 테이블에 올려놓고 갔던, -고급 만년필-이 보이지 않음을 알아차렸다."),
            N("기차에 탑승하기 전, 잠깐 사용했던 그 만년필은 수사관 임명 당시에 선물 받은 물건으로, " +
              "클래식하지만 수려한 외형과 필기감 및 코너링이 뛰어나고……"),   // 2026-12-17 제작자: '(생략)' 이 커뮤체 같다는 피드백 — 말줄임표로
            N("아무튼 고급진 외형만큼이나 좋은 퀄리티의 만년필이기에 눈에 띌 수밖에 없는 물건이다."),
            N("꽤나 애용하던 만년필이기도 한 만큼, 소녀에게 행방을 물어보려 뒤쪽을 바라보는 순간,"),
            A("흐음~~..", ExpressionId.Sly),
            Line(SpeakerId.Cat, "그릉..", ExpressionId.Sly),
            N("당신은 수사관으로서의 ‘감’을 느꼈다."));

        // ================================================================ 단서 수집

        /// <summary>수집률 판정 대사. "수집한 단서와 수집 요소들의 누락된 갯수에 따라서 대사가 일부 바뀜."</summary>
        public static DialogueSequence GatePass() => Seq("수집 100%", I("음, 이 정도면 충분하겠군."));
        public static DialogueSequence GateWarn() => Seq("수집 70% 이상", I("필요한 건 찾은 것 같긴 한데..조금만 더 살펴볼까?"));
        public static DialogueSequence GateBlocked() => Seq("수집 부족", I("뭔가 부족해. 조금 더 꼼꼼하게 봐야겠어."));

        /// <summary>
        /// 〈시스템 기획 및 화면 전환〉의 튜토리얼 오브젝트 툴팁 6종. 원문 그대로.
        /// &lt;hl&gt; 로 감싼 구간은 열람창에서 눌러 '단서 오브젝트'로 승격하는 자리 — 노션에는 강조 표시가 없어
        /// 여기서 정한 것이므로, 노션에서 강조를 정하면 이 구간만 옮긴다.
        /// </summary>
        public static class Tooltips
        {
            public const string Ribbon =
                "당신이 선물용도로 구매했던 휴대용 타자기에 약간(?)의 정성과 성의의 표시를 위해 별도로 구매했던 붉은색의 고급 리본이다.\n" +
                "물론 포장 리본을 묶을 줄 몰랐던 당신은 여러 번의 시도 끝에 금새 포기했지만. \n" +
                "기차역 테이블에 두고 온 줄 알았으나, 조수가 타자기를 가져오면서 같이 챙긴 듯 하다.\n\n" +
                "지금은 일부분이 액체에 의해 얼룩졌으며, <hl>드문드문 헤진 곳과 고양이 털이 박혀있는 것</hl>이 보인다. " +
                "아무래도 처음 구매했었던 상태와는 컨디션이 많이 달라져 있다.";

            public const string Coffee =
                "당신이 기차에 올라, 새로이 시켰던 커피의 말로이다.\n" +
                "다행히 잔에 금이 가거나 깨져 보이지는 않지만 그 안에 있던 내용물의 행방은 " +
                "객실내 테이블 위의 각종 신문, 서류들과, 주변 바닥에서 확인이 가능했다.\n\n" +
                "아마도 누군가가 급하게 움직이면서 실수를 했거나, <hl>자유분방하고 빠르게 움직이는 무언가에 의해 쏟아졌을 것이다.</hl>";

            // 2026-11-27 노션 시스템 기획 갱신. 강조(<hl>) 자리는 노션에 표시가 없어 '반짝이는 무언가' 문장에 두었다.
            public const string Glimpse =
                "고양이가 앉아 있음으로 인해 미처 치우지 못한 잡다한 신문과 서류들이 고양이 아래에 깔려있다. " +
                "<hl>…자세히보니 반짝이는 무언가가 보인다.</hl> " +
                "고양이의 아래에 깔려있기에 자세히 볼 수는 없지만 종이가 아닌 무언가의 일부분일지도 모른다.";

            // 2026-10-13 〈시스템 기획〉: ">> 수집 시 나레이션" 두 줄은 NewspaperCollect 로, ">> 수집품 클릭 시" 의 기사만 여기에.
            // 기사 제목의 꺾쇠는 TMP 가 태그로 읽지 않도록 noparse 로 감싼다.
            // 2026-12-16 제작자: 가독성 — 제목 굵게, 문단 첫 줄 들여쓰기, 내용 묶음 사이 빈 줄 (글자는 원문 그대로).
            public const string Newspaper =
                "<b><size=112%><noparse><최첨단 기술이라고 자부하던 과학 수사, 죄 없는 이에게 사형을?></noparse></size></b>\n\n" +
                "<line-indent=1em>" +
                "최근 급진적인 산업의 발달로 인해서 우리들은 귀족 평민 할 것 없이 일상의 새로움을 느끼고 있음은 아무도 부정하지 못할 것이다. 말 대신 돌을 넣어서 철길 위를 달리는 무쇠로 된 마차와 불안했던 어두운 골목에 불빛을 켜준 가로등 등, 우리들은 일상생활에서 점점 편리와 편안을 보다 쉽게 느낄 수 있게 되었다.\n" +
                "하지만 동시에 이런 기술의 발전을 이용한 새로운 방식의 범죄들도 생겨나기 시작하며, 귀족은 귀족대로, 일반 시민도 시민대로 이런 신종범죄에 노출되어 버렸다.\n" +
                "그래도 우리의 대단한 경찰분들은 시민의 불안함을 해소하고자, 범죄 수사관련해서도 여러 새로운 방식을 연구하였고 이에 따라 다양한 실험적인 수사팀이 꾸려져 있는 것에 대해서는 이제는 모두가 알 것이라 생각한다.\n\n" +
                "허나 혈흔 검사, 지문 감식 등, 평민은 물론 귀족에게 조차 생소한 ‘과학’이라는 분야가 발달하면서 새롭게 생겨난 과학수사 방식은, 기존의 수사방법과는 차이가 컸다.\n" +
                "이 혈액 검사나 지문 감식 등의 그들이 말하고 있는 ‘과학적 수사 방식‘들은 우리들에겐 그저 몰아가기 식의 마녀 사냥과 같다. 기득권층의 명목을 내새우기 위해 그럴 듯하게 보이는 내용만을 가지고 처벌을 하는 것은 불평등하고 뭔가 잘못되었다.\n" +
                "심지어 콧대 높으신 귀족들도 그렇게 생각할 정도면 더욱이 잘못된 것이 아닐까.\n" +
                "피는 같거나 비슷한 사람도 있다면서 손가락 끝에는 수 만명의 사람마다 각 고유의 다른 모양이 있다고 하는 것도 믿기 어려운데, 얼마 전에는 이 ‘지문 검식’ 수사 방법을 사용하던 수사팀이 엄한 사람을 범인으로 지목해서 사형시키뻔 하기도 했다!\n\n" +
                "이렇게 수사 과정에서 오류도 있는 방법은 그들만의 좋은 핑계거리라고 밖에 생각이 들지 않는다. 눈에 잘 보이지도 않는 걸 증거로 삼아 범인으로 이야기하는 것도 웃긴데, 모르는 사람 입장에서는 그럴듯 한 말을 이유로 지어내서 엄한 사람을 범인으로 몰아가는 것처럼밖에 안 느껴지는 건 과연 우리의 탓일까?\n\n" +
                "그에 비해서 우리들의 영웅, ’표정 행동 수사팀’은 달랐다!\n" +
                "직관적인 검시 및 법의학 경험과 구색, 선조에서 부터 내려온 경험들과 과거의 통계 수치를 활용한 심문과 변호는 무고한 자의 결백을 밝히거나 지독한 범죄자에게서 자백을 이끌어내기도 효율적이다!\n" +
                "심지어 위의 지문 감식 수사 방식을 가지고 무고한 이를 범인 지목을 했던 사건에서도 ‘표정 행동 수사과’에서 제대로 된 범인에게서 자수를 받아 해결하지 않았는가!\n" +
                "나는 이 표정 행동 수사 방식이야말로 오히려 그들이 말했던 ‘과학’이라는 것에 더욱 가까운게 아닐까 필자는 생각한다.\n\n" +
                "</line-indent><align=right>……</align>";

            public const string Typewriter =
                "당신이 새롭게 배치된 보조 수사관에게 선물한 유명한 브랜드의 휴대용 타자기이다.\n" +
                "고급진 전용 케이스 가방도 있으며, 휴대하기 편하게 가볍게 개량된 나름 중상급의 타자기로 " +
                "초면의 인물에게 주는 선물로는 조금 과한 감이 있었나 싶은 생각이 든다.\n" +
                "그새에 사용해보았는지 고통 주제를 찾을 수 없는 여러 잡다한 글들이 적혀있다.";

            public const string RoomInfo =
                "당신과 새로운 조수가 머물 객실에 대한 정보이다.\n" +
                "장기 운행용 기차의 객실 번호로, 1번부터 4번까지는 고급 객실이고, 5번부터 16번까지는 일반 객실로, " +
                "객실마다 공간 여유와 서비스의 차이가 존재한다고 한다.\n" +
                "4번 객실과 5번 객실 사이에는 누구나 이용 가능한 매점 및 칵테일 바 등, 장기 운행에 필요한 생필품들의 조달과 유흥을 위한 오락 및  편의 시설이 존재한다. " +
                "당신은 수사 본부를 통해 해당 기차의 3번 객실 티켓을 지원 받았다. ";
        }

        /// <summary>오늘자 신문 — ">> 수집 시 나레이션".</summary>
        public static List<DialogueLine> NewspaperCollect() => new List<DialogueLine>
        {
            N("기차역에서 구매했던 오늘자 신문이다."),
            N("펼쳐진 신문의 페이지의 한 쪽에는 최근 대두되는 신종 범죄 사건에 관련된 이야기를 다루고 있다."),
        };

        /// <summary>객실 정보 — ">> 수집 시 나리에션".</summary>
        public static List<DialogueLine> RoomInfoCollect() => new List<DialogueLine>
        {
            N("문의 벽면에 고급스러운 장식과 <noparse><3></noparse>이라는 숫자가 적혀있다."),
        };

        /// <summary>오늘자 신문 — "*수집품을 읽고 난 뒤, 대사 및 나레이션 재생". 열람창을 처음 닫을 때.</summary>
        public static List<DialogueLine> NewspaperInspect() => new List<DialogueLine>
        {
            I("좋게 봐주는 건 고맙지만 오히려 이런 조명 때문에 관련 시험들이 깐깐해져서 신입들이 잘 안 들어온단 말이죠."),
            I("어서 빨리 인원 충당이 되어야지 이런 장기 출장도 없어질텐데…"),
            N("당신은 작은 한숨을 쉬며, 신문을 덮어 해당 기사를 외면했다."),
        };

        /// <summary>객실 정보 — 툴팁 뒤의 &gt;&gt; 줄. 신문과 같이 열람창을 처음 닫을 때.</summary>
        public static List<DialogueLine> RoomInfoInspect() => new List<DialogueLine>
        {
            I("하마터면 못 탈뻔 했지만 말이죠."),
            N("당신은 옆에서 꼼지락 거리며 정돈을 하고 있는 조수를 잠시 바라봤다가 시선을 거둔다."),
        };

        // ---------------------------------------------- [임시] 수집 시 대사 (원문 없음)
        // 노션 원문에는 이 네 오브젝트의 >> 줄이 없다. 아래는 이전 버전에서 임의로 지어 넣은 대사로,
        // 제작자 확인 후 '그대로 남겨 두기'로 결정된 것. 원문이 생기면 교체한다.

        /// <summary>[임시] 리본 끈을 처음 살펴볼 때.</summary>
        public static List<DialogueLine> RibbonInspect() => new List<DialogueLine>
        {
            I("…기차역 테이블에 두고 온 줄 알았던 리본이군."),
            A("아, 그거 제가 타자기랑 같이 챙겨왔어요! 잘했죠?", ExpressionId.Smile, "(뿌듯한 표정)"),
            I("…원래 이런 상태는 아니었는데."),
        };

        /// <summary>[임시] 쏟아진 커피를 처음 살펴볼 때.</summary>
        public static List<DialogueLine> CoffeeInspect() => new List<DialogueLine>
        {
            I("방금 시킨 커피다. 잔은 멀쩡한데 내용물이 전부 밖에 있군."),
            A("그, 그건… 제가 치우려던 참이었어요.", ExpressionId.Nervous, "(시선을 피하며)"),
        };

        /// <summary>[임시] 고양이 아래의 무언가를 처음 살펴볼 때.</summary>
        public static List<DialogueLine> GlimpseInspect() => new List<DialogueLine>
        {
            I("저 고양이, 아까부터 저 자세 그대로군."),
            Line(SpeakerId.Cat, "…웨옹.", ExpressionId.Sly, "(꼬리를 살랑이며 자세를 고쳐 앉는다)"),
            I("발 아래로 뭔가 비죽 나와 있다."),
        };

        /// <summary>[임시] 휴대용 타자기를 처음 살펴볼 때.</summary>
        public static List<DialogueLine> TypewriterInspect() => new List<DialogueLine>
        {
            I("선물로 준 휴대용 타자기다. 벌써 자기 물건처럼 쓰고 있군."),
            A("이거 정말 좋아요! 속기할 때 손목이 하나도 안 아파요.", ExpressionId.Smile),
        };

        // ================================================================ 수집 튜토리얼

        /// <summary>
        /// 〈수집페이즈에 대한 튜토리얼 팝업〉 — 2026-10-13 노션. 문장은 원문 그대로, &lt;화면이 어두워지고 …만이 하이라이트 된다&gt;
        /// 지시는 무엇을 밝힐지(focus)와 무엇을 해야 넘어가는지(advance)로 옮겼다.
        /// </summary>
        public static List<GuideStep> CollectionGuide() => new List<GuideStep>
        {
            Guide("COLLECT_1", GuideFocus.Dim, GuideAdvance.Button, null,
                "이 화면은 증거 수집 화면입니다.\n" +
                "당신은 유능한 표정행동수사관이자 심문관으로, 앞으로 진행할 심문을 확실하고 보다 용이하게 하기 위해 현장의 여러 단서들을 수집해야 합니다."),
            // <화면이 어두워지고 테이블 위의 리본만이 하이라이트 된다.>
            Guide("COLLECT_2", GuideFocus.SceneObject, GuideAdvance.ObjectCollected, "OBJ_RIBBON",
                "우선 저 물건이 수상해 보이는 군요.\n" +
                "좌측 화면에서 수상한 물건을 좌클릭해서 수집하거나 기록할 수 있습니다."),
            // <화면이 다시 어두워지고 우측에 수집된 수집품만이 하이라이트 된다.>
            Guide("COLLECT_3", GuideFocus.TraySlot, GuideAdvance.TooltipOpened, "CLUE_RIBBON",
                "기록하거나 수집한 수집품/기록은 이처럼 우측 ‘수집 인벤토리’ 내에 정리됩니다.\n" +
                "방금 수집한 ‘리본’수집품을 클릭하여 세부적인 내용을 확인해 보세요."),
            // <수집품을 재차 좌클릭 시, 수집품에 대한 툴팁이 뜨며 화면이 다시 어두워진다.>
            Guide("COLLECT_4", GuideFocus.TooltipWindow, GuideAdvance.Button, "CLUE_RIBBON",
                "수집한 기록/수집품들 중, 추후 심문에 ‘단서’로 활용할 수 있는 경우도 존재합니다."),
            // <증거 수집이 가능한 강조된 텍스트 박스만 하이라이트 된다.>
            Guide("COLLECT_5", GuideFocus.TooltipHighlight, GuideAdvance.Promoted, "CLUE_RIBBON",
                "이 경우에는 세부 툴팁 내에서 강조된 텍스트를 찾아 좌클릭함으로써, 단순 수집품/기록이 아닌, 이후 심문에서 활용할 수 있는 ’단서‘로 갱신시킬 수 있습니다."),
            // <강조 텍스트 박스 좌클릭 시 … 추가 팝업 창으로 예시 이미지와 설명이 뜬다.>
            Guide("COLLECT_6", GuideFocus.Dim, GuideAdvance.Button, null,
                "’단서‘로 갱신된 수집품/기록들은 수집 인벤토리 내에서 표시가 되며, 상단에 우선 정렬됩니다.\n" +
                "추가로 일반 수집품/기록들도 세부 툴팁을 확인하면 단순화되어 있던 이름이 갱신되거나, 알 수 없었던 이후 단서나 심문 등에 도움을 주는 힌트 등도 얻을 수 있습니다."),
        };

        // ================================================================ 용의자 선택

        /// <summary>단서 수집이 끝나고, 두 사람을 자리에 앉히기까지.</summary>
        public static DialogueSequence BeforeSuspectSelect() => Seq("두 용의자를 자리에 앉히다",
            N("당신은 대부분 정돈이 되었음에도 어딘가 어색하게 주변을 정돈하고 있던 조수를 나즈막히 불러 " +
              "멈추게 하고 고양이가 엎드려 있는 테이블 자리에 앉아 소녀를 부른다."),
            P("보조 수사관? 잠시 이리로 와 앉아보도록."),
            A("..네? 저, 저요?", ExpressionId.Surprised),
            N("그런 분위기 탓일까? 늘어지게 하품만 하던 검은 고양이가 스윽하고 당신의 눈치를 보더니, " +
              "마치 어딘가로 도망가려는 듯 자세를 일으키려 한다."),
            N("당신은 그런 고양이에게 조차, 마치 ‘너도 가만히 있어’라는 듯이 날카롭게 째려보았고"),
            N("그런 당신의 카리스마에 무서움을 느꼈는지 당신의 눈치를 보고는 애초부터 움직일 생각이 " +
              "없었다는 듯이 다시 자세를 고쳐 앉았다."),
            P("…"),
            Line(SpeakerId.Cat, "…..먁."),
            P("그래, 너도 포함이야"),
            N("그렇게 두 용의자(?)를 자리에 앉힌 뒤, 당신은 진지한 눈으로 재차 주변과 두 사람을 " +
              "흝어보며 말을 꺼냈다."));

        /// <summary>심증 0개 게임오버 뒤 '심문부터 다시' — 기시감 독백이 끼어 있다. 노션 원문(2026-11-30, 갈색 표시 줄).</summary>
        public static DialogueSequence BeforeSuspectSelectRetry() => Seq("두 용의자를 자리에 앉히다 — 다시 (기시감)",
            N("당신은 대부분 정돈이 되었음에도 어딘가 어색하게 주변을 정돈하고 있던 조수를 나즈막히 불러 " +
              "멈추게 하고 고양이가 엎드려 있는 테이블 자리에 앉아 소녀를 부른다."),
            P("보조 수사관? 잠시 이리로 와 앉아보도록."),
            A("..네? 저, 저요?", ExpressionId.Surprised),
            I("음…?"),
            N("당신은 왠지 모를 기시감을 느꼈다."),
            N("하지만 이내 당신은 별일 아니라고 생각하며, 다시금 상황에 집중하며 정신을 가다듬고 행동을 이어간다."),
            N("그런 분위기 탓일까? 늘어지게 하품만 하던 검은 고양이가 스윽하고 당신의 눈치를 보더니, " +
              "마치 어딘가로 도망가려는 듯 자세를 일으키려 한다."),
            N("당신은 그런 고양이에게 조차, 마치 ‘너도 가만히 있어’라는 듯이 날카롭게 째려보았고"),
            N("그런 당신의 카리스마에 무서움을 느꼈는지 당신의 눈치를 보고는 애초부터 움직일 생각이 " +
              "없었다는 듯이 다시 자세를 고쳐 앉았다."),
            P("…"),
            Line(SpeakerId.Cat, "…..먁."),
            P("그래, 너도 포함이야"),
            N("그렇게 두 용의자(?)를 자리에 앉힌 뒤, 당신은 진지한 눈으로 재차 주변과 두 사람을 " +
              "흝어보며 말을 꺼냈다."));

        /// <summary>
        /// step.1 — 용의자 선택 화면에서 먼저 오가는 대화.
        ///
        /// 원문의 &lt;움찔하는 두 캐릭터&gt; 같은 연출 지시는 지문 칸으로 옮겼다.
        /// 본문에 꺾쇠를 그대로 두면 TMP 가 서식 태그로 읽어 통째로 지워 버린다.
        /// </summary>
        public static DialogueSequence SuspectSelectTalk() => Seq("두 용의자 앞에서",
            Line(SpeakerId.Protagonist, "그래서 누구죠? 제 만년필을 가져간 녀석이",
                ExpressionId.Neutral, "(움찔하는 두 캐릭터)"),
            A("네? 만,만년필이요? 저는 당연히 어지른 거를 혼내실 줄 알았어요.", ExpressionId.Flustered),
            Line(SpeakerId.Cat, "…뭬웅."),
            P("뭐, 어지럽인건 이 고양이가 들어온게 원인일 거라고 생각했는데, 제가 틀린건가요?"),
            A("그으…건 그렇죠", ExpressionId.Nervous, "(눈을 피하며 땀이 삐질)"),
            Line(SpeakerId.Cat, "", ExpressionId.Sly, "(고개 피함/대충 꼬리 살랑)"));

        // ================================================================ 세피 심문
        // 2026-10-11 노션 최신본. 같은 선택지를 다시 골라도 주인공이 하는 말이 매번 다르고,
        // 친근↔강압을 갈아타는 순간(교차) 그 회차가 통째로 다른 내용이 된다.
        //   · 1번째 교차 — "B선택지 이후, 선택 시" / "A선택지 이후 선택 시"
        //   · 2번째 교차 — "A선택지 > B선택지 이후, A선택지 재 선택 시" 등 → 신뢰도 하락으로 심문 강제 종료
        // B선택지의 2·3회 연속은 초회 뒤의 <시간 경과_a> 가 실제로 나왔는지에 따라 또 갈린다.
        // 그 구조는 ChoicePass 한 칸이 담는다 — 목록 문구 · 대사 · <시간 경과> · 연출 · 조건이 함께 들어 있다.

        /// <summary>&lt;용의자 ‘세피’ 심문 시작&gt; — 첫 마디. 이 뒤에 튜토리얼 팝업 1.</summary>
        public static DialogueSequence SepiOpening() => Seq("세피 심문 시작",
            A("하하, 만년필이라…주변에 떨어지지 않았을까요?", ExpressionId.Smile));

        /// <summary>
        /// &lt;시간 경과&gt; 회차별 반응. 고른 선택지에 그 회차용 &lt;시간 경과&gt; 가 없을 때 나온다.
        /// 3회차가 끝나면 [신뢰도 하락 및 게임 오버에 대한 경고와 설명 튜토리얼 팝업]
        /// (미출현 시 추후 선택지로 인한 설명에서 재출현 — 한 번만 뜬다).
        /// </summary>
        public static List<DialogueSequence> SepiIdleRounds() => new List<DialogueSequence>
        {
            Seq("시간 경과 1회차",
                A("제,제가 신경써서 조금 더 찾아볼테니까요!", ExpressionId.Nervous, "(당신의 기분을 살핀다)")),
            Seq("시간 경과 2회차",
                // 2026-11-30 노션: 파란색 — 일반 수집품/기록(추론 사용불가). 밑줄을 눌러 기록으로 모은다.
                A("…아니면 새로 사시는 건 어때요? 아까 보니까 <clue=REC_STORE>기차내 매점</clue>에서 <clue=REC_GOODS>다양한 잡화</clue>도 팔던 걸요?",
                  ExpressionId.Smile)),
            Seq("시간 경과 3회차",
                A("…저기, 수사관님? 괜찮으신거죠…?", ExpressionId.Nervous)),
        };

        // ------------------------------------------------------------ A선택지
        // 감성적으로 경계를 낮추며 진행. 회차가 올라갈수록 주인공이 집요해지고, 조수가 질려 간다.

        public const string ChoiceALabel =
            "내가 매우 아끼는 만년필이라. 그러니 행방을 꼭 알려주었음 합니다.";

        private const string ChoiceALabel2 =
            "정말로 주변에 없었나요? 워낙 화려한 디자인이라 못 봤을 것 같지는 않아서요.";
        private const string ChoiceALabel3 =
            "…진짜로 모르겠나요? 제 기억상으로는 테이블 위의 서류철 위에 두고 간거로 기억나서요.";
        private const string ChoiceALabel4 = "정말, 진짜로요?";
        private const string ChoiceALabel5 = "정말 정말 진짜 진짜로요??";
        private const string ChoiceALabel6 = "정말, ㅈ…";

        /// <summary>1번째 교차 — B선택지 이후에 A를 고르면 이 말로 바뀐다.</summary>
        private const string ChoiceALabelAfterB1 = "후우, 미안합니다. 내가 매우 아끼는 만년필이라 조금 흥분을 했군요.";
        private const string ChoiceALabelAfterB2 = "혹 만년필의 행방에 대해서 아는 게 있다면 꼭 알려주었음 합니다.";

        /// <summary>2번째 교차 — A &gt; B 이후 A를 다시 고르면 이 말로 바뀐다. 신뢰를 잃는다.</summary>
        private const string ChoiceALabelSecondCross = "아, 여러모로 이해합니다. 혹시 제가 가진 다른 물건과 교환하지 않겠습니까?";

        /// <summary>A선택지의 칸 목록 — 보통 회차 6 + 교차 칸 2.</summary>
        public static List<ChoicePass> ChoiceARounds() => new List<ChoicePass>
        {
            Round(ChoiceALabel, ChoiceAPass(), ChoiceAIdle()),
            Round(ChoiceALabel2, ChoiceAPass2()),
            Round(ChoiceALabel3, ChoiceAPass3(), ChoiceAIdle3()),
            Round(ChoiceALabel4, ChoiceAPass4()),
            Round(ChoiceALabel5, ChoiceAPass5()),
            Round(ChoiceALabel6, ChoiceAPass6()),
            // "B선택지 이후, 선택 시" — 이후 위와 동일(<시간 경과> 도 초회의 것).
            Alternation(1, ChoiceALabelAfterB1 + " " + ChoiceALabelAfterB2, ChoiceAAfterB(), ChoiceAIdle()),
            // "A선택지 > B선택지 이후, A선택지 재 선택 시" — [신뢰도 하락으로 인한 ‘세피‘ 심문 강제 종료]
            Alternation(2, ChoiceALabelSecondCross, ChoiceASecondCross(), breaksTrust: true),
        };

        /// <summary>A 초회 — 봤다는 것까지는 인정한다. 밑줄 구간이 증언 단서가 된다.</summary>
        public static DialogueSequence ChoiceAPass() => Seq("A 초회 — 봤다는 것까지는 인정",
            P(ChoiceALabel),
            Lead(A("사,사실은… 아까 봤던 것 같긴 한데요…",
              ExpressionId.Nervous, "(고양이와 당신을 번갈아보며 고민하는 모습)", StageAnimation.GlanceCat), "LEAD_2@a1"),
            P("오, 다행이네요. 그래서 어디서 봤을까요?"),
            A("음…역시 잘 모르겠어요. 죄송해요, 수사관님…", ExpressionId.Sad,
              "(고민하는 듯 눈을 감고 생각하는 듯 하다가, 작은 한숨 후, 미안하다는 듯 옅은 미소를 지으며)",
              StageAnimation.Ponder),
            I("거짓말을 하는 것 같군…이유는 모르겠지만서도 일단 만년필을 모르는 반응은 아니야."));

        /// <summary>A 초회 뒤의 &lt;시간 경과&gt;.</summary>
        public static DialogueSequence ChoiceAIdle() => Seq("A 초회 — 시간 경과",
            A("…혹시 무슨 문제라도 있을까요…?", ExpressionId.Nervous, "(계속 눈치를 보며)"));

        public static DialogueSequence ChoiceAPass2() => Seq("A 2회 — 알긴 알지만 모른다",
            P(ChoiceALabel2),
            A("저도 수사관님께서 무슨 만년필을 이야기하시는 건지는 알 것 같아요. 하지만… 역시 <clue=LEAD_1@a2>지금 어디에 있는 지에 대해서</clue>는 잘 모르겠어요…",
              ExpressionId.Nervous, "(살짝 눈을 피하며)", StageAnimation.LookAway),
            P("흐음…그렇군요, 우선 알겠습니다."),
            A("자리 비우실 때에 가져가셨거나 하신 건 아니시죠? 있다가 복도 쪽도 한 번 찾아볼게요!",
              ExpressionId.Smile));

        public static DialogueSequence ChoiceAPass3() => Seq("A 3회 — 분명히 봤었다",
            P(ChoiceALabel3),
            A("계속 이야기하지만… 저도 아까는 분명히 봤었어요. 그래도 지금은 모르겠는걸요.",
              ExpressionId.Nervous, "(약간 고개는 피하는 듯, 하지만 한숨을 쉬며)", StageAnimation.Sigh),
            P("하아…그렇군요. 미안합니다."),
            A("아,아니에요! 그 만큼 아끼시는 걸테니…", ExpressionId.Surprised,
              "(사과에 놀라며) (미안한 마음인 듯)", StageAnimation.Startle));

        /// <summary>A 3회 뒤의 &lt;시간 경과&gt; — 처음으로 고양이를 입에 올린다.</summary>
        public static DialogueSequence ChoiceAIdle3() => Seq("A 3회 — 시간 경과",
            A("…호,혹시라도 저 <clue=LEAD_2@a3>고양이가 가져갔다거나</clue>…?", ExpressionId.Nervous,
              "(계속 눈치를 보다가)", StageAnimation.GlanceCat));

        public static DialogueSequence ChoiceAPass4() => Seq("A 4회 — 저도 속상해요",
            P(ChoiceALabel4),
            A("…수사관님, 아쉬우신 마음은 이해하지만…계속 이러시면 저도 속상해요…", ExpressionId.Sad,
              "(살짝 질린 표정으로)"));

        public static DialogueSequence ChoiceAPass5() => Seq("A 5회 — 무언의 째려봄",
            P(ChoiceALabel5),
            A("…", ExpressionId.Angry, "(한심하다는 듯 째려보며)", StageAnimation.Glare));

        public static DialogueSequence ChoiceAPass6() => Seq("A 6회 — 조수가 화를 낸다",
            P(ChoiceALabel6),
            A("…저기요, 수사관님~~?", ExpressionId.Angry, "(화가 나는 듯 부들거리며)", StageAnimation.Fume),
            Line(SpeakerId.Protagonist, "아, 알겠습니다.", ExpressionId.Neutral, "(땀 삐질, 펼쳐지는 손)"));

        /// <summary>1번째 교차 — B선택지 이후에 고른 A. 태도가 바뀐 것을 조수가 먼저 알아챈다.
        /// 이 대사가 끝나면 [교차 선택으로 인한 신뢰도 하락 및 게임 오버에 대한 경고와 설명 튜토리얼 팝업].</summary>
        public static DialogueSequence ChoiceAAfterB() => Seq("A (B 이후, 1번째 교차) — 거짓과 진실을 섞는다",
            P(ChoiceALabelAfterB1),
            P(ChoiceALabelAfterB2),
            A("…처음 자리에 앉으셨을 때는… 분명히 저도 봤던 것 같긴 한데요.",
              ExpressionId.Flustered, "(바뀐 태도에 조금 당황하고 긴장한 듯)", StageAnimation.Tremble),
            P("오, 다행이네요. 그래서 어디서 봤을까요?"),
            Lead(A("음…역시 그 이후로는 잘 모르겠어요. 도움이 못 되어서 죄송해요, 수사관님.", ExpressionId.Sad,
              "(고민하는 듯 눈을 감고 생각하는 듯 하다가, 고양이 쪽을 힐끗 바라보며)", StageAnimation.GlanceCat), "LEAD_2@ab"),
            I("거짓말과 진실을 섞어서 이야기하는 것 같군…이유는 모르겠지만서도 일단 만년필의 행방 자체를 모르는 반응은 아니야."));

        /// <summary>2번째 교차 — A &gt; B 이후 다시 A. 장난으로 받아들인 조수가 실망한다. 심문 강제 종료.</summary>
        public static DialogueSequence ChoiceASecondCross() => Seq("A (A>B 이후, 2번째 교차) — 신뢰를 잃는다",
            P(ChoiceALabelSecondCross),
            A("네? 그, 어…? 뭘 이해하신다는 말씀이실까요…?", ExpressionId.Flustered,
              "(당신의 행동이 이상하다는 듯)", StageAnimation.Startle),
            A("그리고 무엇을 교환하신다는 이야기죠?", ExpressionId.Flustered),
            P("음? 당신이 가진 만년필과 제가 가진 다른 물건들을 이야기하는 거죠?"),
            A("…진심이세요, 수사관님?", ExpressionId.Angry, "(당신의 이야기에 화가난 듯)", StageAnimation.Glare),
            A("아무리 제가 어려보여도 엄연한 정식 수사관이에요.", ExpressionId.Angry),
            A("상황상, 제가 의심될만 하니까 심문하시고 그런 것까지는 이해를 해요.", ExpressionId.Angry),
            A("하지만 그것과 별개로 저를 그렇게 얕잡고 장난스럽게 대하시는 건", ExpressionId.Angry),
            A("동료로서 너무하신 거 아닌가요?", ExpressionId.Angry),
            P("아뇨, 그러려던 의도는 없었습니다만…"),
            A("분명 말했지만 저는 그 만년필을 가지고 있지도 않고, 행방도 몰라요.", ExpressionId.Sad,
              "(화나고 속상한 듯한 표정으로)"),
            A("제가 그렇게 의심스러우시면 본부에 이야기해서 보조인력을 바꾸시는건 어떤가요?", ExpressionId.Sad),
            A("…수사관님을 존경했던 제 자신에게 실망스러워지네요.", ExpressionId.Sad, null, StageAnimation.LookAway),
            I("잘못 생각했나…"),
            I("…신뢰를 완전히 잃어버린 모양이군. 더 이상 심문을 이어가긴 어렵겠어."));

        // ------------------------------------------------------------ B선택지
        // 강압적으로 공격하듯 진행. 2·3회는 '연속' — 반대로 갈아타는 순간 교차가 되므로, 실제로도 늘 연속이다.
        // 2·3회 연속은 초회 뒤의 <시간 경과_a> 가 나왔는지에 따라 -A(미출현) / -B(출현) 로 갈린다.
        // 4회 연속이면 신뢰를 잃고 심문이 강제로 끝난다.

        /// <summary>B 초회·1번째 교차 뒤의 &lt;시간 경과_a&gt; 이름표.</summary>
        private const string IdleKeyBTimeA = "SEPI_B_TIME_A";

        public const string ChoiceBLabel =
            "아무리 그래도 그렇지 상사의 물건을 훔치다니, 초면부터 적잖이 얕보였나보군요?";

        private const string ChoiceBPressLine =
            "그러면 뭐죠? 제가 모르는 새에 본부에서는 보조 수사관 이수 과목에 ‘현장에서의 짐 관리’같은 과목이라도 포함되었었나 보죠?";

        private const string ChoiceBLabel2A1 = "저는 그리 좋은 사람은 아닙니다?";
        private const string ChoiceBLabel2A2 = "어서 빨리 행방을 이야기하는 것이 보조 수사관에게는 좋을 겁니다.";
        private const string ChoiceBLabel2B1 = "하지만 그렇더라도 저는 참을성이 그리 좋은 사람은 아닙니다.";
        private const string ChoiceBLabel2B2 = "억울한 부분은 이해하지만 저라면 오히려 솔직하게 이야기해서 어서 빨리 오해를 풀텐데요?";
        private const string ChoiceBLabel3A1 = "지금 저랑 장난하자는 겁니까?";
        private const string ChoiceBLabel3B1 = "앞뒤가 안 맞지 않습니까…";
        private const string ChoiceBLabel3Common = "하다못해 숨기는 것에 대해서 말을 못하는 이유가 뭐죠?";
        private const string ChoiceBLabel4 = "결국 당신이 가져간 범인이라는 거 아닙니까!";

        /// <summary>1번째 교차 — A선택지 이후에 B를 고르면 이 말로 바뀐다.</summary>
        private const string ChoiceBLabelAfterA = "아무래도 제가 적잖이 얕보였나 봅니다? 당당하게 거짓말을 내뱉고.";

        /// <summary>2번째 교차 — B &gt; A 이후 B를 다시 고르면 이 말로 바뀐다. 신뢰를 잃는다.</summary>
        private const string ChoiceBLabelSecondCross = "이래도 제가 좋은 사람으로 보입니까? 어서 빨리 실토하는 게 빠를겁니다?";

        /// <summary>B선택지의 칸 목록 — 보통 회차 4 + 회차 변형 2 + 교차 칸 2.</summary>
        public static List<ChoicePass> ChoiceBRounds() => new List<ChoicePass>
        {
            Round(ChoiceBLabel, ChoiceBPass(), ChoiceBIdleA(), IdleKeyBTimeA),
            Round(ChoiceBLabel2A1 + " " + ChoiceBLabel2A2, ChoiceBPass2A(), ChoiceBIdle2()),
            Round(ChoiceBLabel3A1 + " " + ChoiceBLabel3Common, ChoiceBPass3A(), ChoiceBIdle3()),
            Round(ChoiceBLabel4, ChoiceBPass4(), breaksTrust: true),
            // <시간 경과_a> 가 나왔다면 2·3회 연속의 말이 바뀐다.
            Variant(1, ChoiceBLabel2B1 + " " + ChoiceBLabel2B2, ChoiceBPass2B(), ChoiceBIdle2(), requiresSeenIdleKey: IdleKeyBTimeA),
            Variant(2, ChoiceBLabel3B1 + " " + ChoiceBLabel3Common, ChoiceBPass3B(), ChoiceBIdle3(), requiresSeenIdleKey: IdleKeyBTimeA),
            // "A선택지 이후 선택 시" — 대사 뒤 경고 팝업, 이어서 <시간 경과_a>.
            Alternation(1, ChoiceBLabelAfterA, ChoiceBAfterA(), ChoiceBIdleA(), IdleKeyBTimeA),
            // "B선택지 > A선택지 이후, B 선택지 재 선택 시" — [신뢰도 하락으로 인한 ‘세피‘ 심문 강제 종료]
            Alternation(2, ChoiceBLabelSecondCross, ChoiceBSecondCross(), breaksTrust: true),
        };

        public static DialogueSequence ChoiceBPass() => Seq("B 초회 — 당황, 그러나 거짓은 아님",
            P(ChoiceBLabel),
            A("엥? 그, 그게 아니라요, 수사관님…", ExpressionId.Flustered,
              "(당신의 적대적인 언행에 당황한 듯, 눈을 못 마주치며 동공이 떨리는 모습)", StageAnimation.Tremble),
            P(ChoiceBPressLine),
            Lead(A("아니에요, 저는 훔치거나 하지 않았어요! 제가 당황한 건 그런 이유가 아니라, 그저…", ExpressionId.Sad,
              "(당신의 공격적인 언행에 다소 당혹스럽지만 최대한 감정을 가다듬고는 억울한 표정을 지으며) " +
              "(고양이쪽을 힐끔 힐끔 바라보며 고민하는 모습)", StageAnimation.GlanceCat), "LEAD_2@b1"),
            I("거짓말을 하는 것 같지는 않은데… 뭔가 숨기는 것 같아 보이는군."));

        /// <summary>&lt;시간 경과_a&gt; — B 초회와 1번째 교차 B 뒤. 끝나면 [신뢰도 하락 및 게임 오버에 대한 경고와 설명].</summary>
        public static DialogueSequence ChoiceBIdleA() => Seq("B — 시간 경과_a",
            A("죄송합니다,수사관님. 하지만 저는 감히 남의 물건을 가지고 탐내거나 하지 않아요.",
              ExpressionId.Neutral, "(작은 한 숨을 쉬고는 감정이 정돈된 말투로)", StageAnimation.Sigh),
            A("제가 오해할 만한 행동을 했다고는 하지만 그렇게 생각하지 않아 주셨음 해요.",
              ExpressionId.Sad, "(또렷하게 주인공을 바라보며)"));

        /// <summary>B 2회 연속 -A — &lt;시간 경과_a&gt; 미출현.</summary>
        public static DialogueSequence ChoiceBPass2A() => Seq("B 2회 연속 -A (시간 경과_a 미출현)",
            P(ChoiceBLabel2A1),
            P(ChoiceBLabel2A2),
            A("그, 수사관님…죄송하지만 저도 만년필의 행방에 관해서는 아는 게 없어서요...", ExpressionId.Nervous,
              "(당신이 조금 낯설어진 듯 눈치를 보며)", StageAnimation.LookAway),
            P("하아… 그러면 무엇하러 제게 거짓말을 한거죠?"),
            A("그건…말할 수 없어요…", ExpressionId.Nervous,
              "(눈을 피하고 고양이쪽을 힐끗 바라보며)", StageAnimation.GlanceCat));

        /// <summary>B 2회 연속 -B — &lt;시간 경과_a&gt; 출현.</summary>
        public static DialogueSequence ChoiceBPass2B() => Seq("B 2회 연속 -B (시간 경과_a 출현)",
            P(ChoiceBLabel2B1),
            P(ChoiceBLabel2B2),
            A("그, 수사관님…죄송하지만 저도 만년필의 행방에 관해서는 아는 게 없어서요...", ExpressionId.Nervous,
              "(당신이 조금 낯설어진 듯 눈치를 보며)", StageAnimation.LookAway),
            P("하아… 그러면 무엇하러 제게 거짓말을 한거죠?"),
            A("그건…말할 수 없어요…", ExpressionId.Nervous,
              "(눈을 피하고 고양이쪽을 힐끗 바라보며)", StageAnimation.GlanceCat));

        /// <summary>B 2회 연속 뒤의 &lt;시간 경과&gt;.</summary>
        public static DialogueSequence ChoiceBIdle2() => Seq("B 2회 연속 — 시간 경과",
            A("…더 하시 말씀이라도 있으신가요…?", ExpressionId.Nervous, "(눈치를 보는 듯)"));

        /// <summary>B 3회 연속 -A — &lt;시간 경과_a&gt; 미출현.</summary>
        public static DialogueSequence ChoiceBPass3A() => Seq("B 3회 연속 -A (시간 경과_a 미출현)",
            P(ChoiceBLabel3A1),
            P(ChoiceBLabel3Common),
            A("정말이에요!… 어떤 것 때문에 제가 의심받는건지는 모르겠어요.", ExpressionId.Sad, "(억울한 듯 호소하며)"),
            A("제가 만년필을 가져갈 이유도, 만약에라도 행방을 알고 있다면…", ExpressionId.Sad),
            A("굳이 숨길 이유도 없는걸요.", ExpressionId.Sad),
            Line(SpeakerId.Protagonist, "그래도 예상이 가는 이유가 있기 때문에 숨기는 거 아닙니까!",
                ExpressionId.Neutral, "(책상을 내려치며)", StageAnimation.Slam),
            A("저는 그저 고양이랑 놀아준 것뿐이라고요!", ExpressionId.Flustered,
              "(모르겠다는 듯 질끈 눈을 감으며)", StageAnimation.Shrink),
            A("<clue=LEAD_3@b3a>…아마 그 때 어디론가 튕겨나간 거 아닐까 싶긴하네요…</clue>", ExpressionId.Sad, "(입삐죽하며)"));

        /// <summary>B 3회 연속 -B — &lt;시간 경과_a&gt; 출현.</summary>
        public static DialogueSequence ChoiceBPass3B() => Seq("B 3회 연속 -B (시간 경과_a 출현)",
            P(ChoiceBLabel3B1),
            P(ChoiceBLabel3Common),
            A("…정말 말해야 될까요?", ExpressionId.Sad, "(억울하고 서운한 듯 이야기하며)"),
            A("제가 만년필을 가져갈 이유도, 만약에라도 행방을 알고 있다면…", ExpressionId.Sad),
            A("굳이 숨길 이유도 없는걸요.", ExpressionId.Sad),
            Line(SpeakerId.Protagonist, "그래도 예상이 가는 이유가 있기 때문에 숨기는 거 아닙니까!",
                ExpressionId.Neutral, "(책상을 내려치며)", StageAnimation.Slam),
            A("저는 그저 고양이랑 놀아준 것뿐이라고요!", ExpressionId.Flustered,
              "(모르겠다는 듯 질끈 눈을 감으며)", StageAnimation.Shrink),
            A("<clue=LEAD_3@b3b>…아마 그 때 어디론가 튕겨나간 거 아닐까 싶긴하네요…</clue>", ExpressionId.Sad, "(입삐죽하며)"));

        /// <summary>B 3회 연속 뒤의 &lt;시간 경과&gt;.</summary>
        public static DialogueSequence ChoiceBIdle3() => Seq("B 3회 연속 — 시간 경과",
            A("…이제 된거죠?", ExpressionId.Nervous, "(눈치를 보는 듯)"));

        /// <summary>B 4회 연속 — 조수가 정색한다. 심문 강제 종료.</summary>
        public static DialogueSequence ChoiceBPass4() => Seq("B 4회 연속 — 신뢰를 잃는다",
            P(ChoiceBLabel4),
            A("네? 제가 가져간게 아니라고 몇 번을 말씀드려요!", ExpressionId.Angry,
              "(억울하고 화가 난 듯 소리치며)", StageAnimation.Fume),
            A("놀리시는 것도 아니고 정말 너무하시네요, 수사관님.", ExpressionId.Angry),
            A("제가 아무리 의심된다고 해도 그렇지, 큰소리 내신다고 모든 일이 해결되나요?", ExpressionId.Angry),
            P("…"),
            A("하아… 분명 제가 어리다고 무시하시는 거겠죠.", ExpressionId.Angry, "(정색하며)", StageAnimation.Sigh),
            A("저도 수사관님과 똑같은 수사관입니다.", ExpressionId.Angry),
            A("여러 까다로운 테스트를 통해 수사관으로서 임명되었어요.", ExpressionId.Angry),
            A("그리고 아직 현장 경험이 적기 때문에 보조일 뿐,", ExpressionId.Angry),
            A("저도 엄연히 본부에서 정식으로 발령받은 보조 수사관입니다.", ExpressionId.Angry),
            A("놀리기 쉬운 어린애도, 수사관님의 심심풀이용 장난감도 아니라고요.", ExpressionId.Angry, null, StageAnimation.Glare),
            I("…신뢰를 완전히 잃어버린 모양이군. 더 이상 심문을 이어가긴 어렵겠어."));

        /// <summary>1번째 교차 — A선택지 이후에 고른 B. 대사가 끝나면 경고 팝업, 이어서 &lt;시간 경과_a&gt;.</summary>
        public static DialogueSequence ChoiceBAfterA() => Seq("B (A 이후, 1번째 교차) — 갑자기 바뀐 태도",
            P(ChoiceBLabelAfterA),
            A("네,네? 제가요? 그, 그게 아니라요, 수사관님…", ExpressionId.Flustered,
              "(당신의 갑작스럽게 바뀐 태도와 적대적인 언행에 당황한 듯, 눈을 못 마주치며 동공이 떨리는 모습)",
              StageAnimation.Tremble),
            Line(SpeakerId.Protagonist, "표정 행동 수사관 앞에서 거짓말을 내뱉으면서까지, 고급 만년필이 탐난 건가요?",
                ExpressionId.Neutral, "(책상을 내려치며)", StageAnimation.Slam),
            P("그게 아니라면 뭐죠?"),
            P("제가 모르는 새에 본부에서는 보조 수사관 이수 과목에 ‘현장에서의 짐 관리’같은 과목이라도 포함되었었나 보죠?"),
            A("아니에요, 저는 훔치거나 하지 않았어요! 제가 당황한 건 그런 이유가 아니라, 그저…", ExpressionId.Sad,
              "(당신의 공격적인 언행에 다소 당혹스럽지만 최대한 감정을 가다듬고는 억울한 표정을 지으며) " +
              "(눈을 꾹 감으며 생각하는 모습)", StageAnimation.Ponder),
            I("거짓말을 하는 것 같지는 않은데… 뭔가 숨기는 것 같아 보이는군."));

        /// <summary>2번째 교차 — B &gt; A 이후 다시 B. 장난으로 받아들였다가 실망한다. 심문 강제 종료.</summary>
        public static DialogueSequence ChoiceBSecondCross() => Seq("B (B>A 이후, 2번째 교차) — 신뢰를 잃는다",
            P(ChoiceBLabelSecondCross),
            A("그… 수사관님? 장난치시는 거라면 저는 마저 정리하러 갈게요.", ExpressionId.Neutral,
              "(당신의 행동에 의문을 가지고 안심한 듯, 한 숨을 쉬며)", StageAnimation.Sigh),
            P("…네?"),
            A("설마 진심으로 제게 캐물어보셨던 거예요?", ExpressionId.Angry,
              "(당신의 반응에 실망한 듯, 찡그리며)", StageAnimation.Glare),
            A("평소에도 그런 식으로 심문하시는 건 아니시죠?", ExpressionId.Angry),
            I("…신뢰를 완전히 잃어버린 모양이군. 더 이상 심문을 이어가긴 어렵겠어."));

        // ------------------------------------------------------------ C선택지

        /// <summary>C선택지 - 단서에 대해서(리본 끈).</summary>
        public const string ChoiceCLabel = "이 리본은 분명 기차역에 두고 왔던 거 같은데 타자기랑 같이 챙겨왔었나 보군요?";
        private const string ChoiceCLabel2 = "고양이가 물고 다니기라도 했나 보군요? 이리 얼룩지고 털들이 붙은걸 보니.";
        private const string ChoiceCLabel3 = "고양이가 원래 리본을 이렇게 좋아했나요?";
        private const string ChoiceCLabel4 = "리본…나름 고급 리본이였는데 말이죠.";
        private const string ChoiceCLabel5 = "리본…";
        private const string ChoiceCLabel6 = "내 리본…";

        /// <summary>리액션 수집 지점은 데이터 빌더가 <c>Reacting</c> 으로 감싼다 — 6번째 줄.</summary>
        public static DialogueSequence ChoiceCPass() => Seq("C 초회 — 고양이 단어에서 굳는다",
            P(ChoiceCLabel),
            A("앗, 네! 수사관님께서 구매하셨던 것 아닌가요?", ExpressionId.Smile,
              "(갑작스러운 주제 전환에 조금 당황한 듯 했지만)"),
            A("헉 혹시 저희 짐이 아니였나요?! 누군가의 소중한 리본이었다던 건… 이미 기차는 출발해 버렸는데 어떻게 하죠, 수사관님?",
              ExpressionId.Surprised, "(미처 생각 못한 부분이 생각난 듯, 살짝 놀라며)", StageAnimation.Startle),
            P("…제가 구매한 게 맞으니 그건 걱정하지 않으셔도 괜찮습니다."),
            A("그렇다면 다행이네요! 그건 그렇고 이렇게 멋진 리본을 까먹고 두고가시다니, 제가 안 가져왔으면 어쩔 뻔 했어요?",
              ExpressionId.Smile, "(당신의 말에 안심한 듯 하다가, 장난스러운 표정으로)"),
            P("…고양이 털도 붙어 있고 커피 자국도 그렇고. 멋진 리본이라기엔 이제는 조금 아쉬워졌군요."),
            Lead(A("그,그러게요. 하,하핫…", ExpressionId.Flustered,
              "(당신의 고양이라는 단어에 대한 반응으로 다소 비이상적인 당혹감을 보여주며) (결국 시선을 피하며 얼머무린다)",
              StageAnimation.LookAway), "LEAD_2@c1"),
            I("고양이 때문에 오염된 것은 확실해 보이는군. 그런데… 마치 다른 이유라도 있는 듯한 반응인걸."));

        public static DialogueSequence ChoiceCPass2() => Seq("C 2회",
            P(ChoiceCLabel2),
            A("그,그랬던 것 같아요. 아마도 붙잡고, 물고, 신나서 여기저기 다녔던 것 같은데요?", ExpressionId.Nervous,
              "(시선을 피하지만 끄덕이며)", StageAnimation.LookAway));

        public static DialogueSequence ChoiceCPass3() => Seq("C 3회",
            P(ChoiceCLabel3),
            A("어…그게 그러게 중요할까요?", ExpressionId.Thinking, "(고개를 갸웃기울이며)"));

        public static DialogueSequence ChoiceCPass4() => Seq("C 4회",
            P(ChoiceCLabel4),
            A("아…네…", ExpressionId.Thinking, "(엉뚱하다는 표정으로)"));

        public static DialogueSequence ChoiceCPass5() => Seq("C 5회",
            P(ChoiceCLabel5),
            A("…조금 있다가 매점에 리본을 파는지 한 번 보고 올게요.", ExpressionId.Sad, "(한숨을 쉬며)", StageAnimation.Sigh));

        public static DialogueSequence ChoiceCPass6() => Seq("C 6회",
            P(ChoiceCLabel6),
            A("…도착해서 제 사비로 하나 사올게요. 기운내세요.", ExpressionId.Sad, "(한숨을 쉬며)", StageAnimation.Sigh));

        public static List<ChoicePass> ChoiceCRounds() => new List<ChoicePass>
        {
            Round(ChoiceCLabel, ChoiceCPass()),
            Round(ChoiceCLabel2, ChoiceCPass2()),
            Round(ChoiceCLabel3, ChoiceCPass3()),
            Round(ChoiceCLabel4, ChoiceCPass4()),
            Round(ChoiceCLabel5, ChoiceCPass5()),
            Round(ChoiceCLabel6, ChoiceCPass6()),
        };

        // ------------------------------------------------------------ 심문 오브젝트
        // 심문 화면의 인물·배경 요소. 한 번 고르면 다시 고를 수 없다(노션: "1회 선택 시, 재선택이 불가능하도록 변경").

        /// <summary>심문 오브젝트 — 고양이 엉덩이.</summary>
        public static List<DialogueLine> InterrogationObjectCat() => new List<DialogueLine>
        {
            P("이 아이는 본인이 데려온 겁니까?"),
            A("앗,아뇨! 에헤헤... 귀엽죠? 기차내에서 돌아다니고 있었어요.", ExpressionId.Smile,
              "(고양이쪽을 보고 베시시 웃으며)", StageAnimation.GlanceCat),
            A("…계속 데리고 있는 건 안 되겠죠?", ExpressionId.Nervous),
            P("뭐, 상황봐서 생각해보죠"),
            A("앗,네! 고려해주셔서 감사드려요!!", ExpressionId.Smile, "(살짝 놀라 기쁘게 웃으며)", StageAnimation.Startle),
        };

        /// <summary>심문 오브젝트 — 보조 수사관 프로필 서류.</summary>
        public static List<DialogueLine> InterrogationObjectProfile() => new List<DialogueLine>
        {
            P("혹시 여기있는 본인 서류를 읽어봤습니까?"),
            A("네,조금 궁금해서요. 멋대로 읽어봐서 죄송해요.", ExpressionId.Smile,
              "(베시시 미소를 짓고 멋슥하게 끄덕이며)", StageAnimation.Bow),
            P("…감상은 어떤지 궁금하군요?"),
            A("대부분 알고 있는 내용이였는데요… 지각은 다시 한 번 죄송합니다!", ExpressionId.Flustered,
              "(>.<;; 사과)", StageAnimation.Bow),
            P("뭐, 덕분에 잔소리하는 수고는 덜었군요."),
        };

        // ------------------------------------------------------------ 마무리

        /// <summary>
        /// [타임 토큰을 전부 소모하거나, 심문 종료 버튼을 통해 정상적인 심문 종료 시] — 다음 상대(고양이)로 넘어가는 다리.
        /// </summary>
        public static DialogueSequence SepiEnding() => Seq("세피 심문 마무리",
            P("일단 알았습니다. 그리고 잠시만 기다려보시죠. 아직 이야기를 나눠야 될 분이 남아계시니."),
            A("이야기요…? 설마 이 고양이요?!", ExpressionId.Surprised));

        /// <summary>[신뢰도 하락으로 인한 ‘세피‘ 심문 강제 종료 시].</summary>
        public static DialogueSequence SepiTrustBroken() => Seq("세피 심문 강제 종료 — 신뢰도 하락",
            P("아무래도 이야기를 더 나누기에는 무리가 있는 듯 하군요."),
            P("뭐, 일단 알았습니다. 그래도 잠시만 기다려보시죠."),
            P("아직 이야기를 나눠야 될 분이 남아계시니."),
            A("아,네… 설마 이 고양이요…?", ExpressionId.Sad));

        // ================================================================ 고양이 심문
        // 2026-10-13 노션 신규. 세피 심문과 같은 틀 — 회차마다 다른 말, 친근↔강압 교차 2단계(2번째는 신뢰 상실로 강제 종료),
        // B선택지 4회 연속도 강제 종료. 고양이의 대사 속 괄호 묘사는 지문 칸으로 옮겼다(“…뮥.(꼬리를 좌우로 …)” → 대사 “…뮥.” + 지문).

        /// <summary>&lt;용의자 ‘고양이’ 심문 시작&gt; — 첫 마디.</summary>
        public static DialogueSequence CatOpening() => Seq("고양이 심문 시작",
            K("뭬에옹", "(무언가 마음에 들지 않는 듯 하다.)", ExpressionId.Angry));

        /// <summary>&lt;시간 경과*n회차&gt;. 3회차 뒤 [이전, 해당 팝업이 뜨지 않았을 경우에만] 신뢰도 경고 팝업.</summary>
        public static List<DialogueSequence> CatIdleRounds() => new List<DialogueSequence>
        {
            Seq("고양이 시간 경과 1회차", K("", "(꼬리를 몸쪽으로 말며 당신의 기분을 살핀다)", ExpressionId.Nervous)),
            Seq("고양이 시간 경과 2회차", CatGrumble()),
            Seq("고양이 시간 경과 3회차", K("…므응", "(테이블에 꼬리를 탁탁치며 짜증을 토로하는 듯하다.)", ExpressionId.Angry, StageAnimation.Fume)),
        };

        private static DialogueLine CatGrumble() => K("…뮥.", "(꼬리를 좌우로 흔들며 불만을 표하는 듯하다.)", ExpressionId.Sly);
        private static DialogueSequence CatIdleGrumble() => Seq("고양이 — 시간 경과", CatGrumble());

        private const string SlamDirection = "(왼쪽 하단 손이 책상을 내려친다.-효과음 ‘쾅‘)";
        private const string PetDirection = "*쓰다듬으며*";

        // ------------------------------------------------------------ A선택지 — 감성적으로 경계를 낮추며 진행

        public const string CatALabel = "쓰다듬는다.";
        private const string CatAAfterB1 = "후우… 미안합니다. 제가 침착하지 못했군요.";
        private const string CatAAfterB2 = "내가 매우 아끼는 물건이라서 그러니, 행방을 꼭 알려주었음 합니다.";
        private const string CatASecondCross = "후우, 미안합니다… 겁을 준 모양이군요.";

        public static List<ChoicePass> CatARounds() => new List<ChoicePass>
        {
            Round(CatALabel, Seq("고양이 A 초회 — 쓰다듬는다",
                Line(SpeakerId.Protagonist, "내가 매우 아끼는 만년필이라. 그러니 행방을 꼭 알려주었음 합니다.", ExpressionId.Neutral, PetDirection, StageAnimation.PetCat),
                K("그르릉…", "(그저 쓰다듬음에 기분이 좋아진 듯 그르릉거리는 모습)", ExpressionId.Smile),
                P("음, 그렇군요."),
                A("…혹시 조사관님은 고양이들의 언어도 알아들으시는 건가요…?", ExpressionId.Surprised),
                I("음, 귀엽군")), CatIdleGrumble()),
            Round("음…그래서 알겠습니까?", Seq("고양이 A 2회",
                P("음…그래서 알겠습니까?"),
                K("먁?", "(고개를 갸웃거리며 꼬리를 흔든다.)", ExpressionId.Thinking),
                P("흐음…그렇군요, 우선 알겠습니다."),
                A("…?", ExpressionId.Thinking),
                I("뭔가 반응은 있는 듯 한데..."))),
            Round("혹, 이 정도 크기의 만년필에 대해서…정말 모릅니까?", Seq("고양이 A 3회",
                P("혹, 이 정도 크기의 만년필에 대해서…정말 모릅니까?"),
                Lead(K("웨옹…", "(시선을 피하며 앉아 있는 자세로 몸을 꼼지락 거린다.)", ExpressionId.Nervous, StageAnimation.LookAway), "LEAD_4@ka3"),
                I("음? 뭔가 확실한 반응이 있군. 똑똑한 아이로 보이니 비슷한 거라도 본 적이 있는게 분명해."))),
            Round("…야옹.", Seq("고양이 A 4회",
                P("…야옹."),
                K("…! 야옹!", "(놀랐다는 듯 동공이 수축되며 꼬리가 세워진다.)", ExpressionId.Surprised, StageAnimation.Startle),
                A("…풉.. 아, 죄송해요. 의외의 모습이라…", ExpressionId.Smile),
                P("크흠…"))),
            Round("…먀,아옹.", Seq("고양이 A 5회",
                P("…먀,아옹."),
                K("그르릉~", "(웃으며 꼬리가 세워진다.)", ExpressionId.Smile))),
            Round("하아…이게 무슨 짓인지.", Seq("고양이 A 6회",
                Line(SpeakerId.Protagonist, "하아…이게 무슨 짓인지.", ExpressionId.Neutral, PetDirection, StageAnimation.PetCat),
                K("므응?", null, ExpressionId.Thinking),
                A("하하…", ExpressionId.Nervous))),
            // "B선택지 이후, 선택 시" — 이후 위와 동일(<시간 경과> 도 초회의 것).
            Alternation(1, CatAAfterB1 + " " + CatAAfterB2, Seq("고양이 A (B 이후, 1번째 교차)",
                P(CatAAfterB1),
                Line(SpeakerId.Protagonist, CatAAfterB2, ExpressionId.Neutral, PetDirection, StageAnimation.PetCat),
                K("", "(마치 무슨 말을 하느냐는 듯 귀를 쫑긋 거리는 모습)", ExpressionId.Thinking),
                P("…음, 그렇군요."),
                A("…혹시 조사관님은 고양이들의 언어도 알아들으시는 건가요…?", ExpressionId.Surprised),
                I("음.")), CatIdleGrumble()),
            // "A선택지 > B선택지 이후, A선택지 재 선택 시" — [신뢰도 하락으로 인한 ‘검은 고양이‘ 심문 강제 종료]
            Alternation(2, CatASecondCross, Seq("고양이 A (A>B 이후, 2번째 교차) — 신뢰를 잃는다",
                P(CatASecondCross),
                K("마, 먀옹~", "(당신에게서 겁을 먹은 듯, 식은 땀을 흘리고 눈치 보듯 딴짓을 하며)", ExpressionId.Fearful, StageAnimation.Tremble),
                P("…제 사과를 받아주시겠습니까?"),
                K("므응…", "(당신의 태도의 변화에 당황스러워하며 아예 눈을 피한다.)", ExpressionId.Fearful, StageAnimation.LookAway),
                A("…수사관님, 고양이가 겁을 먹었나봐요.", ExpressionId.Nervous),
                I("잘못된 접근이였나…"),
                I("…역시 고양이에게 미움받는건 싫군..."),
                I("고양이도 겁을 먹어버린 모양이고… 더 이상 심문을 이어가긴 어렵겠어.")), breaksTrust: true),
        };

        // ------------------------------------------------------------ B선택지 — 강압적으로 공격하듯 진행
        // 2회 연속은 <단서_고양이 밑에 깔린 무언가> 를 얻었는지에 따라 -A(획득) / -B(미획득).

        public const string CatBLabel = "책상을 내려치며 째려본다.";
        private const string CatBSecondCross1 = "이렇게 물어본다고 제가 좋은 사람으로 보입니까?";
        private const string CatBSecondCross2 = "어서 빨리 뭐라도 이야기하는 게 좋을 겁니다?";

        public static List<ChoicePass> CatBRounds() => new List<ChoicePass>
        {
            Round(CatBLabel, Seq("고양이 B 초회 — 책상을 내려치며 째려본다",
                Line(SpeakerId.Protagonist, "", ExpressionId.Neutral, SlamDirection, StageAnimation.Slam),
                K("므으응…", "(당신의 갑작스러운 행동에 놀란 듯 하다가 곧 반항하듯이 눈을 째려보며 꼬리를 탁탁 치며 찡그린다.)", ExpressionId.Angry, StageAnimation.Glare),
                A("ㅅ,수사관님? 이야기를 해 보신다지 않으셨어요?", ExpressionId.Flustered)), CatIdleGrumble()),
            // 2회 연속 -B (앞서 <단서_고양이 밑에 깔린 무언가>를 미획득 했을 시) — 기본 칸
            Round("뭐, 어쩌자는 거죠?", Seq("고양이 B 2회 연속 -B (단서 미획득)",
                P("뭐, 어쩌자는 거죠? 제가 뭘 찾고 있는지는 알텐데요?"),
                K("햐아악.", "(당신의 날카로운 태도가 마음에 안 드는 듯, 하악질한다.)", ExpressionId.Angry, StageAnimation.Fume),
                A("저… 수사관님? 상대가 고양이인건 알고 계신거죠?", ExpressionId.Nervous),
                Lead(K("", "(꼼지락 거리더니 고개를 획 돌려버린다.)", ExpressionId.Sly, StageAnimation.LookAway), "LEAD_4@kb2b"))),
            Round("알아 듣고 있는 거,", Seq("고양이 B 3회 연속",
                P("알아 듣고 있는 거, 다 알고 있습니다!"),
                K("…므응?", "(찡그린 표정으로 갸웃거린다)", ExpressionId.Thinking),
                A("…정말요?", ExpressionId.Flustered))),
            Round("하아…됐습니다.", Seq("고양이 B 4회 연속 — 신뢰를 잃는다",
                P("하아…됐습니다."),
                P("베라씨, 고양이를 데리고 직원한테 맡겨두고 오시죠."),
                K("캬아악. 크르릉…", "(당신의 말에 하악질을 하고 털이 스며 적의를 들어내고 꼬리펑)", ExpressionId.Angry, StageAnimation.Fume),
                A("…? 혹시 저 이야기 하시는 건가요?", ExpressionId.Flustered),
                P("…여기 제가 부를 사람이 누가 있죠?"),
                A("아, 제 이름은 세피라서요…", ExpressionId.Sad),
                P("…"),
                K("…웨옹.", "(됐다는 듯, 한숨을 쉬고 고개를 돌린다.)", ExpressionId.Exhausted, StageAnimation.Sigh),
                A("하하…지금은 잘못건들면 상처를 입을 것 같으니…조금 뒤에 직원을 불러볼게요.", ExpressionId.Nervous),
                I("…더 이상 이야기하다가는 이상한 눈초리를 받겠군."),
                I("고양이도 흥미를 잃어버린 모양이고. 더 이상 심문을 이어가긴 어렵겠어.")), breaksTrust: true),
            // 2회 연속 -A (앞서 <단서_고양이 밑에 깔린 무언가>를 획득 했을 시) — 단서가 있으면 2회차를 대신한다.
            Variant(1, "그 밑에 깔려있는 거,", Seq("고양이 B 2회 연속 -A (단서 획득)",
                P("그 밑에 깔려있는 거, 제가 찾고 있는 것 같은데. 아직도 엉덩이가 무겁군요?"),
                K("햐아악.", "(당신의 날카로운 태도가 마음에 안 드는 듯, 하악질한다.)", ExpressionId.Angry, StageAnimation.Fume),
                P("뭐, 어쩌자는 거죠?"),
                Lead(K("", "(꼼지락 거리더니 고개를 획 돌려버린다.)", ExpressionId.Sly, StageAnimation.LookAway), "LEAD_4@kb2a")),
                requiresSeenIdleKey: "HAS:CLUE_GLIMPSE"),
            // "A선택지 이후 선택 시" — 이후 위와 동일.
            Alternation(1, CatBLabel, Seq("고양이 B (A 이후, 1번째 교차)",
                Line(SpeakerId.Protagonist, "", ExpressionId.Neutral, SlamDirection, StageAnimation.Slam),
                K("에옹…", "(당신의 갑작스러운 행동에 놀란 듯 하다가 겁을 먹은 듯 울먹인다.)", ExpressionId.Fearful, StageAnimation.Shrink),
                A("ㅅ,수사관님?, 아무리 그래도…", ExpressionId.Flustered),
                I("겁을 먹으면 놀라서 도망갈 만도 한데… 계속 저 자리를 고수하는 군.")), CatIdleGrumble()),
            // "B선택지 > A선택지 이후, B 선택지 재 선택 시" — [신뢰도 하락으로 인한 ‘검은 고양이‘ 심문 강제 종료]
            Alternation(2, CatBSecondCross1 + " " + CatBSecondCross2, Seq("고양이 B (B>A 이후, 2번째 교차) — 신뢰를 잃는다",
                P(CatBSecondCross1),
                P(CatBSecondCross2),
                K(",,,먀악", "(당신의 행동에, 한 숨을 쉬며 고개를 옆으로 휙 돌려버리며)", ExpressionId.Sly, StageAnimation.LookAway),
                A("수사관님…? 고양이는 인간의 말을 하지 못해요…", ExpressionId.Nervous),
                P("…"),
                I("…더 이상 이야기하다가는 이상한 눈초리를 받겠군."),
                I("고양이도 흥미를 잃어버린 모양이고. 더 이상 심문을 이어가긴 어렵겠어.")), breaksTrust: true),
        };

        // ------------------------------------------------------------ C선택지 — 단서에 대해서(쏟아진 커피 잔)

        public const string CatCLabel = "제대로 마셔보지도 못했는데, 아쉽군요.";

        public static List<ChoicePass> CatCRounds() => new List<ChoicePass>
        {
            Round(CatCLabel, Seq("고양이 C 초회",
                P(CatCLabel),
                Lead(K("먀,먁…", "(당신의 눈치를 보듯 눈을 피하며)", ExpressionId.Nervous, StageAnimation.LookAway), "LEAD_4@kc1"),
                P("…뭐 됐습니다. 이건 당신이 들어오면서 그런거죠?"),
                K("야,야옹…야옹…", "(딴청하는 듯 울어대며)", ExpressionId.Nervous),
                P("깨지거나 누가 다치진 않았으니 다행입니다."),
                I("일단 커피잔을 가르킬 때마다 시선을 피하는 것이 이 고양이가 쓰러뜨린 범인인 건 맞나보군."),
                I("하지만 그렇다고 만년필의 행방을 알고 있다고는 생각하기 어려워."))),
            // 원문의 화자는 '조수' 로 적혀 있으나 대사가 고양이 울음이라 고양이로 두었다 (보고서 참고).
            Round("그래도 아쉽네요. 이 커피, 나름 비싸보였는데 말이죠.", Seq("고양이 C 2회",
                P("그래도 아쉽네요. 이 커피, 나름 비싸보였는데 말이죠."),
                K("먀,먀옹…", "(미안한 듯 눈치를 보며)", ExpressionId.Nervous))),
            Round("야옹…", Seq("고양이 C 3회",
                P("야옹…"),
                K("…야옹…?", "(고개를 갸웃기울이며)", ExpressionId.Thinking))),
            Round("…야옹", Seq("고양이 C 4회",
                P("…야옹"),
                K("그르릉…?", "(귀를 쫑긋, 주인공을 바라보며)", ExpressionId.Thinking))),
            Round("먀,야옹…", Seq("고양이 C 5회",
                P("먀,야옹…"),
                K("…! 야옹!", "(놀랐다는 듯 동공이 수축되며 꼬리가 세워진다.)", ExpressionId.Surprised, StageAnimation.Startle),
                A("…풉.. 아, 죄송해요. 의외의 모습이라…", ExpressionId.Smile),
                P("크흠…"))),
            Round("하아…이게 무슨 짓인지.", Seq("고양이 C 6회",
                Line(SpeakerId.Protagonist, "하아…이게 무슨 짓인지.", ExpressionId.Neutral, PetDirection, StageAnimation.PetCat),
                K("므응?", null, ExpressionId.Thinking),
                A("하하…", ExpressionId.Nervous))),
        };

        /// <summary>심문 오브젝트 — 세피. (1회 선택 시 재선택 불가)</summary>
        public static List<DialogueLine> InterrogationObjectSepi() => new List<DialogueLine>
        {
            P("그나저나 이 아이는 왜 계속 여기에 앉아있는거죠?"),
            A("글쎄요… 이 기차에서 키우는 걸까요?", ExpressionId.Thinking),
            P("음, 나중에 직원이 오면 한 번 물어보죠."),
            K("…(하품)", "(하품하며)", ExpressionId.Exhausted),
        };

        /// <summary>[타임 토큰을 전부 소모하거나, 심문 종료 버튼을 통해 정상적인 심문 종료 시] — 고양이.</summary>
        public static DialogueSequence CatEnding() => Seq("고양이 심문 마무리",
            P("음, 이젠 알았습니다. 그리고 이제 정리를 한 번 해보죠. 누가 범인인지에 대해서."),
            A("어? 범인이요…?", ExpressionId.Surprised));

        /// <summary>[신뢰도 하락으로 인한 ‘검은 고양이‘ 심문 강제 종료 시].</summary>
        public static DialogueSequence CatTrustBroken() => Seq("고양이 심문 강제 종료 — 신뢰도 하락",
            P("아무래도 이야기를 더 나누기에는 무리가 있는 듯 하군요."),
            A("어…아무래도 그렇죠?", ExpressionId.Nervous),
            P("이제 정리를 한 번 해볼까요."),
            A("아,네…", ExpressionId.Nervous));

        // ================================================================ 추론 · 2차 심문 · 지목 (2026-11-30 노션)
        // 추론 페이즈의 진입 · 조합표 · 실패 · 중복 · 잉크 소진 · 마무리, 2차 심문은 노션 원문(2026-11-30).
        // [임시] / [시안] 표시가 붙은 것만 클로드가 지어 넣은 자리 채우기 — 지목의 추론 갈래(노션에 없음)와 일반 실패 대사 등.

        /// <summary>&lt;화면 전환-추론&gt; — 추론 페이즈 진입 대사. 노션 Phase.추론 원문.</summary>
        public static DialogueSequence DeductionIntro() => Seq("추론 페이즈 진입",
            I("이제까지 모은 단서들과 정황들을 추합할 차례야."),
            N("당신은 앞서 모았던 단서들을 정리해 보았다."),
            I("앞선 심문을 통해 얻었던 정황 한 가지와 이와 이어지는 수집품이나 기록 한 가지..."),
            I("두 개를 이어서 하나의 그럴 듯한 [가설]로 추론을 하는거야."));

        /// <summary>
        /// 추론 게임오버 뒤 '추론부터 다시' — 진입 대사에 기시감 독백이 붙는다. 노션 원문(2026-11-30, 갈색 표시 줄).
        /// </summary>
        public static DialogueSequence DeductionIntroRetry() => Seq("추론 페이즈 진입 — 다시 (기시감)",
            I("이제까지 모은 단서들과 정황들을 추합할 차례야."),
            N("당신은 앞서 모았던 단서들을 정리해 보았다."),
            I("앞선 심문을 통해 얻었던 정황 한 가지와 이와 이어지는 수집품이나 기록 한 가지..."),
            I("두 개를 이어서 하나의 그럴 듯한 [가설]로 추론을 하는거야."),
            I("음…?"),
            N("당신은 왠지 모를 기시감을 느꼈다."),
            N("하지만 이내 당신은 별일 아니라고 생각하며, 다시금 상황에 집중하며 정신을 가다듬고 행동을 이어간다."));

        /// <summary>추론 튜토리얼 팝업 뒤 '하단 대화창' — 잉크 이야기. 노션 Phase.추론 원문.</summary>
        public static DialogueSequence DeductionAfterTutorial() => Seq("추론 — 팝업 뒤 잉크",
            I("그나저나 여분으로 가지고 있던 만년필은 카트리지 형식이 아니라서 한 번에 쓸 수 있는 잉크가 얼마 되지 않는군."),
            I("앞으로도 상황을 앞에 두고 잉크를 계속 충전하면서 추론을 적어볼 수는 없는 노릇이니…"),
            I("가설을 메모할 때에 허투로 잉크를 낭비하지 않도록 주의해야겠어."));

        /// <summary>[임시] 조합표에 없는 짝(예: 신문 + 심증)을 이었을 때의 일반 실패 — 실패 회차별. 노션 조합표에 있는 짝은 그 짝의 대사가 나온다.</summary>
        public static List<DialogueSequence> DeductionFailures() => new List<DialogueSequence>
        {
            Seq("[임시] 실패 1회차", I("음, 너무 벗어난 추측이군. 아무래도 다시 생각해 봐야겠어.")),
        };

        /// <summary>같은 가설을 다시 세우려 했을 때 — 추론 보류(잉크 소모 없음). 노션 원문.</summary>
        public static DialogueSequence DeductionDuplicate() => Seq("추론 보류 — 같은 가설",
            I("앞서서 생각했었던 가설과 거의 같군. 한 가지에 매몰되어 있는 것은 좋지 않아. 다른 방향의 가설도 추론해보도록 할까."));

        /// <summary>
        /// 가설 칸이 가득 찬 채 새 가설이 생겼을 때 — 이 대사 뒤 가운데 새 가설 카드 + 「교체 취소」.
        /// 2026-10-11 제작자가 예로 든 문장을 그대로 썼다("~같은 대사" — 원문 확정 전 [임시]).
        /// </summary>
        public static DialogueSequence DeductionReplacePrompt() => Seq("[임시] 가설 자리 없음",
            I("이보다 더 많은 가설을 생각해두기에는 어려워."));

        /// <summary>추론의 「돌아가기」로 인물 선택에 왔는데 더 심문할 사람이 없을 때. (2026-10-11 제작자 문장)</summary>
        public static DialogueSequence NoSuspectsLeft() => Seq("더 이상 심문할 용의자가 없음",
            I("더 이상 심문 할 용의자가 없어. 지금은 가설을 세울 때야."));

        /// <summary>❓잉크 소진 시(추론한 가설 1개 이상) — 노션 원문.</summary>
        public static DialogueSequence DeductionInkOut() => Seq("잉크 소진 — 가설 있음",
            N("… 잉크를 다 쓴 모양이다. 더 이상의 가설은 정리해두기가 힘들 것으로 보인다."),
            P("… 자, 다시 한 번 이야기를 나누어보죠."));

        /// <summary>📢잉크가 남아있는 상태에서 추론 페이즈 마무리 시 — 노션 원문.</summary>
        public static DialogueSequence DeductionOutro() => Seq("추론 마무리 — 잉크 남음",
            N("당신은 직접 수첩에 정리한 가설들을 재차 읽어보며 만족스럽게 끄덕인다."),
            P("이제 알겠습니다. 자, 다시 한 번 이야기를 나누어보죠."));

        /// <summary>[임시] 예전 자기 비하 독백 — 지금은 게임오버 엔딩 D-2(노션 원문)가 대신한다. 챕터에서 쓰지 않는다.</summary>
        public static DialogueSequence SelfLoathingEnding() => Seq("[임시] 자기 비하",
            N("잉크가 말랐다. 수첩에는 지운 자국만 남았다."));

        // ---- 조합표 (노션 '조합에 따른 추론 결과 목록') — 물품 3 × 심증 4 ----
        // 가설#1 숨기고 있는 이야기 · #2 고양이의 난동 · #3 엉망이 된 주변 · #4 보이는 진실

        private static DialogueSequence Off(string note) => Seq(note, I("음, 너무 벗어난 추측이군. 아무래도 다시 생각해 봐야겠어."));
        private static DialogueSequence Unsure(string note, string first) => Seq(note,
            I(first), I("아무래도 다시 생각해 봐야겠군."));
        private static DialogueSequence Links(string note, params DialogueLine[] lines)
        {
            var all = new List<DialogueLine>(lines) { I("이 가설은 충분히 이어져.") };
            return Seq(note, all.ToArray());
        }

        // 포장용 고급 리본
        public static DialogueSequence RibbonLead1() => Seq("리본 + #1 만년필의 행방 — 실패",
            A("음…? 리본은 제가 챙겨온 게 맞아요. 혹시 무슨 상관이 있는 걸까요?", ExpressionId.Thinking),
            I("음, 너무 벗어난 추측이군. 아무래도 다시 생각해 봐야겠어."));
        public static DialogueSequence RibbonLead2() => Links("리본 + #2 고양이를 신경쓰는 듯한 언행 — 가설#1",
            I("리본의 털과 오염, 계속 이야기를 피하는 듯한 언행, 어떤 상황이였던 저 리본을 가지고서 고양이랑 놀아준 것은 너무나 투명해보이는군."));
        public static DialogueSequence RibbonLead3() => Seq("리본 + #3 만년필의 상태 — 실패",
            A("어라…? 리본이요? 혹시 무슨 상관이 있는 걸까요?", ExpressionId.Surprised),
            I("음… 의심스럽긴 하지만 명확하게 이을 확신의 단서가 없어."),
            I("아무래도 다시 생각해 봐야겠군."));
        public static DialogueSequence RibbonLead4() => Seq("리본 + #4 불편한 듯한 자세 — 실패",
            K("", "(그르릉)", ExpressionId.Smile),
            I("음, 너무 벗어난 추측이군. 아무래도 다시 생각해 봐야겠어."));

        // 엎질러졌던 커피잔
        public static DialogueSequence CoffeeLead1() => Links("커피잔 + #1 만년필의 행방 — 가설#2",
            I("엎질러진 커피잔과 난장판이 되어있던 서류들과 객실 안. 저 고양이가 원인인건 확실하군. 분명 어디선가 들어와서 난동을 부린 거 겠지."));
        public static DialogueSequence CoffeeLead2() => Links("커피잔 + #2 고양이를 신경쓰는 듯한 언행 — 가설#1",
            I("엎질러진 커피잔과 난장판이 되어있던 서류들과 객실 안. 계속 이야기를 피하는 듯한 언행도 의심스럽지만, 그녀 본인이 고양이와 놀아준 것은 너무나 투명해보이는군."));
        public static DialogueSequence CoffeeLead3() => Links("커피잔 + #3 만년필의 상태 — 가설#3",
            I("그녀의 발언과 어색했던 반응을 미루어보아, 엎질러진 커피잔과 난장판이 되어있었던 서류들과 객실 안의 상태도 생각해본다면…분명 만년필의 상태도 파손되었거나 원래의 상태가 아닐 확률이 높을테지."));
        public static DialogueSequence CoffeeLead4() => Seq("커피잔 + #4 불편한 듯한 자세 — 실패",
            K("", "(그르릉)", ExpressionId.Smile),
            I("음, 너무 벗어난 추측이군. 아무래도 다시 생각해 봐야겠어."));

        // 언듯 보이는 무언가
        public static DialogueSequence GlimpseLead1() => Unsure("언듯 보이는 무언가 + #1 — 실패", "음… 이 방향도 의심스럽긴 하지만 명확하게 이을 확신의 단서가 없어.");
        public static DialogueSequence GlimpseLead2() => Unsure("언듯 보이는 무언가 + #2 — 실패", "음… 의심스럽긴 하지만 명확하게 이을 확신의 단서가 없어.");
        public static DialogueSequence GlimpseLead3() => Unsure("언듯 보이는 무언가 + #3 — 실패", "음… 이 방향도 의심스럽긴 하지만 명확하게 이을 확신의 단서가 없어.");
        public static DialogueSequence GlimpseLead4() => Links("언듯 보이는 무언가 + #4 불편한 듯한 자세 — 가설#4",
            N("당신은 엎드려 있는 고양이의 앞발을 살짝 치워 보려 해 보았다."),
            K("먁?!", null, ExpressionId.Surprised, StageAnimation.Startle),
            I("보이는 부분이 펜으로는 보이지 않지만…아무리 봐도 이 아래에 깔린 게 의심스러운데 말이지."),
            I("어떻게든 숨기려고 하는 것 같아 보이는 군. 그렇다면…"));

        // ---- 2차 심문 (노션 Phase.2차 심문) — 가설로 두 번 묻는다. 공용 마무리는 가설#4 를 고르면 나오지 않는다. ----

        /// <summary>[임시] 2차 심문 첫 마디 — 노션에 없다(비우면 1차의 첫 마디가 나오므로 둔다).</summary>
        public static DialogueSequence SepiSecondOpening() => Seq("[임시] 2차 심문 진입",
            A("…또 물어보실 게 있으세요?", ExpressionId.Nervous, "(자리에 다시 앉으며)"));

        public const string Choice2BaseLabel = "마지막으로 물어보죠.";
        public static DialogueSequence Choice2BasePass() => Seq("2차 기본 — 마지막으로 물어보죠",
            P("마지막으로 물어보죠. 만년필은 어디에 있죠?"),
            A("저는 모른다고 말씀드렸잖아요...", ExpressionId.Sad));

        public const string Choice2H1Label = "무언가 숨기고 있을텐데요.";
        public static DialogueSequence Choice2H1Pass() => Seq("2차 가설#1 — 숨기고 있는 이야기",
            P("무언가 숨기고 있을텐데요. 왜 계속 숨기려고 하는거죠?"),
            P("고양이와 논 사실을 그렇게 들키기 싫은 건가요?"),
            A("헉. 네? 그, 그게요…", ExpressionId.Flustered, "(당황하며 고개를 피한다.)", StageAnimation.LookAway),
            P("애초에 제가 돌아오기 전에 다 정리해놓지 못한 상황에서 부터 이미 눈치챘다고 생각하는 게 맞지 않나요? 제가 모른다고 생각하고 있지는 않았을 텐데요."),
            A("그게…요… 전 제가 잘 연기해서 안 들켰을 줄 알고…", ExpressionId.Nervous, "(부끄러운 듯 고민하다가)"),
            P("하아…"));

        public const string Choice2H2Label = "도대체 왜 고양이를 내버려 둔겁니까.";
        public static DialogueSequence Choice2H2Pass() => Seq("2차 가설#2 — 고양이의 난동",
            P("도대체 왜 고양이를 내버려 둔겁니까?"),
            P("객실 안에 들어온 걸 봤다"),
            P("하다못해 중요한 서류들이 있는 테이블 위에서는 내쫒았어야죠."),
            A("헉. 네? 그, 그게요…", ExpressionId.Flustered, "(당황하며 고개를 피한다.)", StageAnimation.LookAway),
            P("고양이가 아무리 귀엽더라도 난동을 부리는 것 같으면 멈추게 하던 내쫒던 했어야죠."),
            P("혹시 좋아하기만 하고 만지는 건 무서워 하는 건가요?"),
            A("그건 아니지만요… 귀여운 걸 보니까 저도 덩달아 신나서…", ExpressionId.Nervous, "(부끄러운 듯 고민하다가)"),
            P("하아…"));

        public const string Choice2H3Label = "부서진 조각 하나도 못봤나요?";
        public static DialogueSequence Choice2H3Pass() => Seq("2차 가설#3 — 엉망이 된 주변",
            P("부서진 조각 하나도 못봤나요?"),
            P("이렇게 난리가 났었으면 당연히 원형 그대로의 만년필을 찾을 거라는 기대는 없습니다."),
            A("헉. 네? 그, 그게요…", ExpressionId.Flustered, "(당황하며 고개를 피한다.)", StageAnimation.LookAway),
            P("부서진 건 그러려니 하지만 이렇게까지 숨길 일인가요? 그냥 이야기하고 사과하면 될텐데요."),
            A("그게…요…정말 모르겠는걸요…", ExpressionId.Nervous, "(부끄러운 듯 고민하다가)"),
            P("하아…"));

        public const string Choice2H4Label = "자, 이제 이야기하시죠.";
        /// <summary>가설#4 — 세피가 다 말하겠다고 한다. 이 묶음으로 2차 심문이 끝나고(공용 마무리 없음), 지목에서 고양이를 고를 수 없게 된다.</summary>
        public static DialogueSequence Choice2H4Pass()
        {
            var seq = Seq("2차 가설#4 — 보이는 진실 (자백)",
                P("자, 이제 이야기하시죠. 더 이상 감출 필요도 없지 않습니까."),
                P("이렇게 난리가 났었으면 당연히 원형 그대로의 만년필을 찾을 거라는 기대는 없었습니다"),
                A("헉. 네? 그, 그게요…", ExpressionId.Flustered, "(당황하며 고개를 피한다.)", StageAnimation.LookAway),
                P("부서진 건 그러려니 하지만 이렇게까지 숨길 일인가요? 그냥 이야기하고 사과하면 될텐데요."),
                P("무엇보다 고양이 아래에 반짝이는 저거. 제가 계속해서 물어보던 만년필의 단서 같은데요?"),
                A("그게…사실은요…", ExpressionId.Nervous, "(부끄러운 듯 고민하다가)"),
                P("하아…"),
                A("아, 알겠어요 수사관님… 제가 다 말씀드릴게요.", ExpressionId.Sad));
            seq.Set("endsInterrogation", true);
            return seq;
        }

        /// <summary>2차 심문 공용 마무리 *가설#4 제외 — 노션 원문.</summary>
        public static DialogueSequence SepiSecondEnding() => Seq("2차 심문 공용 마무리",
            P("이제 됐습니다. 여기까지 하죠. 어차피 다 알아냈습니다."));

        /// <summary>[임시] 2차 심문이 끝나고 지목으로 넘어가기 전.</summary>
        public static DialogueSequence BeforeAccusation() => Seq("[임시] 지목 전",
            N("물어볼 만큼 물었다."),
            I("..이제 답을 내야 한다."));

        // ---- [시안] 지목 — 가설 × 용의자 쌍마다 추론 갈래(노션에 없음) → 노션의 엔딩 분기표로 이어진다 ----
        // 노션 엔딩 분기: #1+세피 A-2 · #1+고양이 B-2 · #2+세피 A-2 · #2+고양이 B-1 · #3+세피 A-1 · #3+고양이 B-1 · #4+세피 A-3(C 자백) · #4+고양이 B-2

        public sealed class Acc
        {
            public string Label; public DialogueSequence Speech, Plea, RefuteWrong, RefuteSuccess, Result;
            public List<string> RefuteIds = new List<string>(); public string ResultTitle; public bool Returns;
            /// <summary>이 갈래로 지목하면 나오는 엔딩 에셋 이름 (End_A1 …).</summary>
            public string Ending;
        }

        private static Acc Opt(string label, DialogueSequence speech, string ending,
            DialogueSequence plea = null, List<string> refuteIds = null, DialogueSequence refuteWrong = null,
            DialogueSequence refuteSuccess = null)
            => new Acc { Label = label, Speech = speech, ResultTitle = string.Empty, Result = null, Ending = ending,
                         Plea = plea, RefuteIds = refuteIds ?? new List<string>(), RefuteWrong = refuteWrong,
                         RefuteSuccess = refuteSuccess, Returns = false };

        private static Acc Undecided(string inner) => new Acc { Label = "…아직 확신이 없다.", Speech = Seq("[시안] 되돌아가기", I(inner)), Returns = true };

        private static DialogueSequence WrongRefute(string note) => Seq(note,
            A("…그게 무슨 상관이죠?", ExpressionId.Nervous),
            I("..아니다. 이걸로는 안 된다."));

        /// <summary>가설#1 숨기고 있는 이야기 × 세피 → A-2</summary>
        public static List<Acc> AccH1Sepi() => new List<Acc>
        {
            Opt("세피가 고양이와 놀다 일을 벌였다.",
                Seq("[시안] 추론 #1×세피",
                    P("세피 씨. 리본의 털과 얼룩, 계속 이야기를 피하던 언행… 당신이 저 고양이와 놀아준 건 너무나 투명합니다."),
                    A("그, 그건…", ExpressionId.Flustered)),
                "End_A2",
                plea: Seq("[시안] 호소 #1×세피", A("고양이랑 놀아준 건 맞아요. 하지만 만년필은 정말 몰라요…", ExpressionId.Nervous)),
                refuteIds: new List<string> { "CLUE_RIBBON", "LEAD_2" },
                refuteWrong: WrongRefute("[시안] 반박 실패 #1×세피"),
                refuteSuccess: Seq("[시안] 반박 성공 #1×세피",
                    P("고양이 이야기만 나오면 시선이 저 고양이로 가더군요."),
                    A("…네. 제가 잘못했어요.", ExpressionId.Sad))),
            Undecided("..세피가 숨기는 건 분명하다. 하지만 그걸로 충분한가."),
        };

        /// <summary>가설#1 × 고양이 → B-2</summary>
        public static List<Acc> AccH1Cat() => new List<Acc>
        {
            Opt("고양이가 만년필을 부수고 숨겼다.",
                Seq("[시안] 추론 #1×고양이",
                    I("..세피는 고양이와 놀아줬을 뿐이다."),
                    P("범인은 저 고양이입니다. 놀다가 만년필을 부수고, 깔고 앉아 숨긴 거죠."),
                    A("수사관님… 진심이세요?", ExpressionId.Flustered),
                    C("냐앙.")),
                "End_B2"),
            Undecided("..고양이 혼자 벌인 일일까. 다시 생각하자."),
        };

        /// <summary>가설#2 고양이의 난동 × 세피 → A-2</summary>
        public static List<Acc> AccH2Sepi() => new List<Acc>
        {
            Opt("세피가 고양이의 난동을 부추겼다.",
                Seq("[시안] 추론 #2×세피",
                    P("고양이가 난동을 부리는 걸 보고도 내버려 뒀죠. 아니, 같이 놀아 줬습니다."),
                    A("저, 저는…", ExpressionId.Flustered)),
                "End_A2",
                plea: Seq("[시안] 호소 #2×세피", A("고양이가 들어온 건 제 탓이 아니에요…!", ExpressionId.Nervous)),
                refuteIds: new List<string> { "CLUE_COFFEE", "LEAD_2" },
                refuteWrong: WrongRefute("[시안] 반박 실패 #2×세피"),
                refuteSuccess: Seq("[시안] 반박 성공 #2×세피",
                    P("엎질러진 커피, 난장판이 된 서류. 그리고 고양이 이야기마다 굳는 얼굴."),
                    A("…맞아요. 귀여워서 저도 덩달아…", ExpressionId.Sad))),
            Undecided("..난동을 부린 건 고양이다. 세피를 탓할 수 있을까."),
        };

        /// <summary>가설#2 × 고양이 → B-1</summary>
        public static List<Acc> AccH2Cat() => new List<Acc>
        {
            Opt("고양이가 들어와 난동을 부린 탓이다.",
                Seq("[시안] 추론 #2×고양이",
                    I("..이 소동은 저 고양이가 들어온 순간 시작됐다."),
                    P("범인은 고양이입니다."),
                    A("그, 그렇게 되나요…?", ExpressionId.Flustered)),
                "End_B1"),
            Undecided("..고양이가 들어온 것만으로 다 설명이 될까."),
        };

        /// <summary>가설#3 엉망이 된 주변 × 세피 → A-1</summary>
        public static List<Acc> AccH3Sepi() => new List<Acc>
        {
            Opt("세피의 부주의가 객실을 엉망으로 만들었다.",
                Seq("[시안] 추론 #3×세피",
                    P("엎질러진 커피잔, 난장판이 된 서류. 그 자리에 있던 건 당신뿐이었습니다."),
                    A("저, 저는 그때 닦느라…", ExpressionId.Flustered)),
                "End_A1",
                plea: Seq("[시안] 호소 #3×세피", A("커피는 정말 실수였어요. 만년필은… 닦다가 어디 굴러갔나 봐요.", ExpressionId.Nervous)),
                refuteIds: new List<string> { "CLUE_COFFEE", "LEAD_3" },
                refuteWrong: WrongRefute("[시안] 반박 실패 #3×세피"),
                refuteSuccess: Seq("[시안] 반박 성공 #3×세피",
                    P("'그 때 어디론가 튕겨나간 거 아닐까' — 당신이 한 말입니다."),
                    A("…네. 제가 그랬어요.", ExpressionId.Sad))),
            Undecided("..엉망이 된 건 맞다. 누구의 부주의였는지가 문제다."),
        };

        /// <summary>가설#3 × 고양이 → B-1</summary>
        public static List<Acc> AccH3Cat() => new List<Acc>
        {
            Opt("커피 소동은 고양이 짓이다.",
                Seq("[시안] 추론 #3×고양이",
                    I("..커피가 쏟아지고, 서류가 젖고. 그 난장판의 주인은 고양이다."),
                    P("범인은 고양이입니다."),
                    A("…아.", ExpressionId.Surprised)),
                "End_B1"),
            Undecided("..고양이가 놀란 건 맞다. 그런데 누가 고양이를 놀라게 했지."),
        };

        /// <summary>가설#4 보이는 진실 × 세피 → A-3 (C 세피의 자백)</summary>
        public static List<Acc> AccH4Sepi() => new List<Acc>
        {
            Opt("세피는 고양이 아래 만년필을 알고 있었다.",
                Seq("[시안] 추론 #4×세피",
                    P("고양이 아래에 반짝이는 저것. 세피 씨, 당신은 처음부터 알고 있었죠."),
                    A("……", ExpressionId.Nervous, "(고양이 쪽을 힐끗 본다)", StageAnimation.GlanceCat)),
                "End_A3"),
            Undecided("..만년필은 저 아래에 있다. 남은 건 누구의 일이냐다."),
        };

        /// <summary>가설#4 × 고양이 → B-2</summary>
        public static List<Acc> AccH4Cat() => new List<Acc>
        {
            Opt("고양이가 만년필을 깔고 앉아 숨겼다.",
                Seq("[시안] 추론 #4×고양이",
                    I("..범인은 저 고양이다."),
                    P("만년필을 깔고 앉아 있던 건 저 녀석이니까."),
                    A("수사관님… 진심이세요?", ExpressionId.Flustered),
                    C("냐앙.")),
                "End_B2"),
            Undecided("..고양이가 스스로 만년필을 옮겼을 리 없다. 다시 생각하자."),
        };

        /// <summary>맞는 쌍이 없을 때의 기본 갈래 — 실제로는 가설 4 × 용의자 2 가 모두 있어 쓰이지 않는다.</summary>
        public static List<Acc> AccDefault() => new List<Acc>
        {
            Undecided("..이 가설로는 이 사람을 가리킬 수 없다."),
        };

        // ================================================================ 튜토리얼 팝업

        /// <summary>튜토리얼 팝업 1~3 과 페널티 설명. 본문은 노션 원문을 페이지로 나눈 것.</summary>
        public static List<TutorialPopupDefinition> TutorialPopups() => new List<TutorialPopupDefinition>
        {
            Popup("POPUP_1", "1차 심문 페이즈 — 튜토리얼 1", TutorialPopupTrigger.AfterSuspectOpening,
                "기본적으로 주인공과 용의자의 대화로 진행되며, 각 용의자마다 제한된 양의 [타임 토큰]이 주어집니다.\n\n" +
                ">>[타임 토큰]은 기본적으로 플레이어의 행동에 따라 소모되며, 이에 따라서 심문/단서 조합 페이즈가 진행됩니다.",
                "[심문 페이즈]에 진입 시, 화면 좌측에 나열된 <메인 선택지>를 좌클릭을 통해 선택하여 심문을 진행하거나, " +
                "[심문 페이즈] 화면내에서 특수 오브젝트 요소인, <심문 오브젝트>를 좌클릭하여 메인 선택지와는 별개의 대화를 진행할 수 있습니다.",
                "<메인 선택지>에는 기본적으로 ’경계도를 낮추며 자연스럽게 대화를 이끌어내는 <친근 선택지>‘와 " +
                "’추궁하거나 강압적으로 압박하며 심문하는 <강압 선택지>‘가 생성됩니다. \n\n" +
                ">>앞서 [단서 수집 페이즈]에서 수집한 특정 단서의 유무에 따라서도 선택지가 추가되거나, 기본 메인 선택지의 텍스트가 변경될 수 있습니다.",
                ">>특정한 대화 혹은 심문의 진행 및 시간의 흐름(타임 토큰의 잔여량) 등, 특정 트리거에 따라서 화면 좌측에 선택지에 별도의 선택지가 추가로 생성되기도 합니다. \n\n" +
                ">> 기본적으로 주어지는 선택지와, 특정 트리거 및 진행에 따라 추가/변경되는 선택지를 포함하여, 용의자마다 최소 2가지 이상의 선택지가 생성/변경될 수 있습니다."),

            Popup("POPUP_2", "1차 심문 페이즈 — 튜토리얼 2", TutorialPopupTrigger.BeforeFirstCollectableLine,
                "메인 선택지 선택 및 심문 오브젝트 선택 시, 해당 선택지 혹은 오브젝트에 대한 반응이 용의자에게서 나타나며, 주인공과 용의자 간의 심문 및 대화가 진행됩니다.\n\n" +
                ">> 대화 중에 밑줄이 그어져있는 특정 단어나 문장 표현을 클릭하면 [증언 및 정황 증거]로써 수집이 가능해지며, 우측의 단서 목록에 추가됩니다.",
                "주인공의 대사 및 행동에 따라, 용의자 캐릭터에게서는 놀라거나 동공이 떨리는 등, 일반적이지 않은 반응인 <리액션>이 나타나기도 합니다.\n\n" +
                ">>특정 <리액션>이 나타났을 때에 대사가 진행될 동안 용의자 캐릭터 위로 마우스 오버시, 커서 이미지가 일시적으로 바뀌게 되며, " +
                "해당 타이밍에 좌클릭 시, 해당 행동을 [증언 및 정황 단서]로써 수집이 됩니다.",
                "메인 선택지는 같은 선택지더라도 중복하여 여러 번 선택이 가능합니다. 경우에 따라, 중복되는 선택지를 선택하더라도 다른 내용의 심문을 이어갈 수 있습니다. \n\n" +
                ">>이 조건이 충족된 경우에는 이미 선택했었던 메인 선택지 위로, 별도로 아이콘이 표시 됩니다."),

            Popup("POPUP_3", "1차 심문 페이즈 — 튜토리얼 3", TutorialPopupTrigger.OnRecallAvailable,
                "특정 선택지나 질문에 대한 반응 및 대화를 돌아볼 때에는 [기억 짐작]을 진행합니다.\n\n" +
                ">>[기억 짐작]통해 앞서 용의자와 나누었던 대화 내용이나 용의자의 리액션을 흐릿해진 화면으로 다시 볼 수 있습니다. ",
                "기억 짐작은 심문 페이즈 중에 여러 번 진행 할 수 있으나, 횟수에 따라 더욱 불분명한 내용과 인영, 왜곡된 내용들로 보여집니다.\n\n" +
                ">>기억 짐작 중에도 동일한 상호 작용을 통해서  ‘증언 및 정황 단서’를 수집할 수 있으나, 일부 흐릿해진 표정 리액션이나 왜곡된 텍스트에서는 수집이 불가능해집니다."),

            Popup("POPUP_PENALTY", "타임 토큰과 페널티", TutorialPopupTrigger.OnFirstPenalty,
                "[타임 토큰]은 게임내에서의 시간을 토큰으로 시각화 한 요소이며, 각 페이즈에 할당된 타임 토큰이 전부 소진되면 해당 페이즈가 <강제 종료>된다.\n\n" +
                "타임 토큰은 플레이어의 다음과 같은 행동으로 소모된다.\n" +
                "· 선택지 선택&재선택 시 (심문 페이즈)\n" +
                "· 심문 오브젝트 선택 시 (심문 페이즈)\n" +
                "· 30초 간의 미행동으로 인한 무반응 판정 시 (심문 페이즈)\n" +
                "· 회상 기능 내에서의 ‘조수의 도움(약어 미정)‘ 사용 시 (심문 페이즈)\n" +
                "· 스토리 진행으로 인한 강제 대화 진행 시 (심문 페이즈)",
                "다음과 같은 행동으로 타임 토큰의 잔여량과 별개로 전량 소진된다.\n\n" +
                "과도한 <강압 선택지>의 재선택 혹은 사건과는 동 떨어진 질문들의 반복으로 인한 용의자의 심문 거부.\n" +
                "3번 이상의 <강압 선택지> 선택 시 경고 팝업, 4번 이상 선택 시에는 잔여 타임 토큰의 갯수와 상관 없이, 용의자가 공포 및 실신으로 인한 심문 거부 및 불가 판정이 나타난다.\n" +
                "심문 페이즈의 시작 이후에 메인 선택지가 아닌, <심문 오브젝트>의 선택만 3번 이상 반복 될 시, 용의자의 의문 혹은 불쾌에 대한 반응과 함께 경고 팝업이 나타나며, " +
                "4번 이상 선택 시 잔여 타임 토큰의 갯수와 상관 없이, 용의자의 분노에 대한 반응과 함께 심문 거부 및 불가 판정이 나타난다.",
                "비정상적인 선택지 선택의 양상으로 인한 게임오버 (통상 게임오버 엔딩)\n\n" +
                "비정상적인 선택지 선택 양상의 기준은 2번 이상의 <친근 선택지>와 <강압 선택지>를 교차 선택 시 이루어진다.\n" +
                "1번 째 교차 선택 시, 용의자의 의문 및 당황에 대한 반응이 나타난다. \n" +
                "2번 째 교차 선택 시, 용의자의 분노 혹은 당혹에 대한 반응과 함께 게임오버 된다.",
                "무반응 판정은 실제 현실에서의 시간 흐름과 상호 작용되어 판정이 이루어진다.\n\n" +
                "무반응에 대한 시간 타이머 판정은 다음과 같은 행동으로 일시 정지 및 초기화 할 수 있다.\n" +
                "· 선택지 선택&재선택 후 대화 진행 - 타이머 초기화\n" +
                "· 심문 오브젝트 선택 후 대화 진행 및 텍스트 출력 - 타이머 초기화 \n" +
                "· 게임 일시 정지 - 타이머 일시 정지\n" +
                "· 단서 툴팁 팝업 시 - 텍스트 출력 중 및 출력 이후 1~20초 간 타이머 일시 정지\n\n" +
                ">> 최종적으로 수동으로 페이즈를 종료시키거나, 해당 용의자 캐릭터 마다 할당된 타임 토큰을 전부 소진하게 될 시, 해당 용의자 캐릭터의 페이즈가 자동으로 마무리된다. \n" +
                ">> 타임 토큰의 소진으로 인해 특정 단서나 주요 증언 등을 못 듣게 될 수 있으며, 이 경우에는 최종적으로 게임 오버로 이어지게 된다."),
            // ---- 추론 팝업. 1쪽은 노션 Phase.추론 원문(2026-11-20). 2쪽 이후는 노션 '세부적인 내용은 시스템에 기재' 자리 —
            //      시스템 기획 원문이 아직 없어 2026-09-23 기획 규칙을 내 문장으로 적은 [임시]. ----
            Popup("POPUP_4", "추론 페이즈 — 튜토리얼 4", TutorialPopupTrigger.BeforeDeduction,
                "추론 페이즈에서는 주인공이 지금까지 얻었던 <수집품/기록> 과 심문 페이즈에서의 <정황>을 가지고 [가설]을 도출하기 위한 추론을 진행합니다.\n\n" +
                "올바른 <수집품/기록> 한 가지와 <정황>을 한 가지를 선택하여 추론한다면, 제대로된 <가설>이 만들어진다면 우측에 최대 3개(튜토리얼 2개) 저장됩니다.\n\n" +
                "이 <가설>은 용의자에게 최종 심문을 하기 위해 활용되며, 해석한 가설에 따라서 사건에 대한 진상과 진행되는 스토리가 변화합니다.",
                "[추론 페이즈]에서는 왼쪽 서류의 [Evidence(물품 증거)] 하나와 오른쪽 서류의 [Leads(정황 증거)] 하나를 골라 잇습니다. " +
                "두 단서가 이어지면 〈가설〉이 되어 오른쪽 끝의 [가설] 탭에 꽂힙니다.\n\n" +
                ">>양쪽에서 하나씩 누르면 붉은 선이 이어집니다. 선 위의 [가설 추론]을 누르세요. 항목을 우클릭하면 전문을 읽을 수 있습니다.",
                "[가설 추론]을 누를 때마다 위쪽의 [잉크]가 한 방울 마릅니다 — 성공해도, 실패해도. 잉크는 4번의 시도입니다. " +
                "관계없는 두 단서를 이으면 실패하고 가설을 얻지 못합니다. 잉크가 다 마른 채 가설이 하나도 없으면 [게임 오버]가 됩니다.\n\n" +
                ">>가설은 최대 2개(튜토리얼)까지 저장됩니다. 가득 찬 채 새 가설이 생기면 교체할 가설 탭을 고릅니다. " +
                "탭의 [쓰레기통]으로 가설을 언제든 지울 수 있습니다(잉크는 돌아오지 않습니다). " +
                "가설이 하나라도 있으면 목록 아래 [추리를 마친다]로 추론을 마칩니다. [돌아가기]로 인물 선택 화면에 돌아갈 수 있으며, 그곳의 [추론 진행하기]로 다시 이어 갑니다."),
            Popup("POPUP_4B", "잉크와 실패", TutorialPopupTrigger.OnDeductionFirstMiss,
                "이미 이어 본 짝은 [가설 추론]이 눌리지 않습니다. 남은 잉크만큼만 더 이어 볼 수 있습니다.\n\n" +
                "이미 세운 가설과 같은 가설로 이어지는 짝은 잉크를 쓰지 않고 보류됩니다.\n\n" +
                ">>2차 심문에서는 가지고 있는 가설로 두 번 물을 수 있고, 지목에서는 가설과 용의자를 골라 답을 냅니다. 어떤 가설을 남길지가 곧 어떤 결말에 닿을지입니다."),
        };

        // ================================================================ 엔딩 [시안] (2026-11-27)
        // 클로드 문서 「엔딩 대본 시안」의 A-1 · B-1 · D-1 ~ D-3 을 옮긴 것. [노션] 표시가 붙은 줄만 노션 원문이고 나머지는 전부 [시안].
        // [컷 이름] 한 번이 한 단계(EndingStep), [팝업 Evt_#2] 는 바로 다음 줄의 '일러스트' 칸.
        // 데이터 빌더는 엔딩 에셋(End_*)이 비어 있을 때만 이것으로 채운다 — 인스펙터에서 고친 엔딩은 다시 덮어쓰지 않는다.

        private static EndingStep Step(string note, EndingScreen screen, Sprite cut, EndingEffect effect, DialogueSequence talk, string walk = null)
        {
            var step = new EndingStep();
            step.Set("note", note).Set("screen", screen).Set("cut", cut).Set("effect", effect)
                .Set("talk", talk ?? new DialogueSequence());
            if (!string.IsNullOrEmpty(walk)) step.Set("walk", walk);   // 이동 연출 (2026-12-03)
            return step;
        }

        private static DialogueLine Pd(string text, string direction, ExpressionId expression = ExpressionId.Neutral)
            => Line(SpeakerId.Protagonist, text, expression, direction);

        private static DialogueLine WithArt(DialogueLine line, Sprite illustration)
        {
            if (illustration != null) line.Set("illustration", illustration);
            return line;
        }

        private static DialogueLine WithStand(DialogueLine line, DialogueStand stand)
        {
            line.Set("stand", stand);
            return line;
        }

        private static DialogueSequence Standing(DialogueSequence seq, DialogueStand stand)
        {
            seq.Set("stand", stand);
            return seq;
        }

        // ---- 세피의 이야기 컷 (A 엔딩들이 함께 쓴다) [시안] ----
        private static List<EndingStep> SepiStorySteps(System.Func<string, Sprite> art, string code)
        {
            return new List<EndingStep>
            {
                Step($"[시안] {code} — 컷 EA#1", EndingScreen.Cut, art("Cutscenes/EA#1.png"), EndingEffect.None, Seq($"[시안] {code} EA#1",
                    A("…처음엔 그냥 구경만 하려고 했어요.", ExpressionId.Sad, "(작은 목소리로)"))),
                Step($"[시안] {code} — 컷 EA#2", EndingScreen.Cut, art("Cutscenes/EA#2.png"), EndingEffect.None, Seq($"[시안] {code} EA#2",
                    A("리본을 살짝 흔들었더니, 얘가 너무 좋아해서…", ExpressionId.Sad))),
                Step($"[시안] {code} — 컷 EA#3", EndingScreen.Cut, art("Cutscenes/EA#3.png"), EndingEffect.None, Seq($"[시안] {code} EA#3",
                    A("안아 올린 순간에 꼬리가 잔을 쳤어요. 커피가 쏟아지고, 서류가 젖고…", ExpressionId.Sad))),
                Step($"[시안] {code} — 컷 EA#4", EndingScreen.Cut, art("Cutscenes/EA#4.png"), EndingEffect.None, Seq($"[시안] {code} EA#4",
                    A("얘가 놀라서 튀어나가더니…", ExpressionId.Sad))),
                Step($"[시안] {code} — 컷 EADD#1", EndingScreen.Cut, art("Cutscenes/EADD#1.png"), EndingEffect.None, Seq($"[시안] {code} EADD#1",
                    A("…수사관님 만년필이, 바닥에.", ExpressionId.Sad),
                    P("그래서, 지금 그 만년필은."))),
            };
        }

        /// <summary>[시안] 공통 마무리 A — 세피를 지목한 엔딩(A-1 · A-2 · A-3). 고양이가 세피를 따라온다(Scene #6).</summary>
        private static List<EndingStep> ClosingA(System.Func<string, Sprite> art)
        {
            return new List<EndingStep>
            {
                Step("[시안] 공통 마무리 A — 화면 전환(복도)", EndingScreen.Black, null, EndingEffect.None, Seq("[시안] 공통 마무리 A 복도",
                    N("잠시 뒤. 당신은 복도 창밖을 보며 빈 만년필 자리를 손끝으로 두드린다."),
                    A("수사관님~! 이거 받으세요!", ExpressionId.Smile))),
                Step("[시안] 공통 마무리 A — 컷 Scene #6", EndingScreen.Cut, art("Cutscenes/Scene #6.png"), EndingEffect.None, Seq("[시안] 공통 마무리 A Scene #6",
                    N("작은 상자를 든 소녀가 복도를 달려온다. 그 뒤를 검은 고양이가 졸졸 따른다."),
                    A("매점에 만년필이 딱 하나 남아 있더라고요. 원래 것만큼은 아니겠지만… 제 사비예요!", ExpressionId.Smile),
                    P("…어느 쪽이 상사인지 모르겠군요."),
                    A("헤헤. 그럼 이걸로 작은 사건은 해결이죠?", ExpressionId.Smile))),
                // 2026-12-13 제작자: 비명 → 소란스러운 소리. '조용히 가긴 글렀군.' 은 1챕터 인트로 끝으로 옮겼다.
                Step("[시안] 공통 마무리 A — 소란 → [1챕터]", EndingScreen.Keep, null, EndingEffect.Shake, Seq("[시안] 공통 마무리 A 소란",
                    N("— 그때, 객차 저편에서 소란스러운 소리가 들려온다."),
                    N("당신과 세피가 동시에 고개를 돌린다."))),
            };
        }

        /// <summary>
        /// [시안] 공통 마무리 B — 고양이를 지목한 엔딩(B-1 · B-2). 고양이는 객차에서 내보내져, 세피 혼자 달려온다(Scene#6_2, 2026-11-30 소스).
        /// </summary>
        private static List<EndingStep> ClosingB(System.Func<string, Sprite> art)
        {
            return new List<EndingStep>
            {
                Step("[시안] 공통 마무리 B — 화면 전환(복도)", EndingScreen.Black, null, EndingEffect.None, Seq("[시안] 공통 마무리 B 복도",
                    Who("승무원", SpeakerId.Narration, "수사관님, 고양이는 저희 칸에서 맡아 두겠습니다."),
                    A("수사관님~! 잠깐만요!"))),
                Step("[시안] 공통 마무리 B — 컷 Scene#6_2", EndingScreen.Cut, art("Cutscenes/Scene#6_2.png"), EndingEffect.None, Seq("[시안] 공통 마무리 B Scene#6_2",
                    N("작은 상자를 든 소녀가 복도를 달려온다."),
                    A("매점에 들렀다 왔어요. 만년필이 딱 하나 남아 있더라고요. 제 사비예요!", ExpressionId.Smile),
                    P("…어느 쪽이 상사인지 모르겠군요."))),
                Step("[시안] 공통 마무리 B — 소란 → [1챕터]", EndingScreen.Keep, null, EndingEffect.Shake, Seq("[시안] 공통 마무리 B 소란",
                    N("— 그때, 객차 저편에서 소란스러운 소리가 들려온다."))),
            };
        }

        private static List<EndingStep> Join(params List<EndingStep>[] parts)
        {
            var all = new List<EndingStep>();
            foreach (var p in parts) all.AddRange(p);
            return all;
        }

        /// <summary>[시안] 엔딩 A-1 부주의 판결 — 가설#3 엉망이 된 주변 + 세피 지목 (노션: 세피의 부주의로 객실을 엉망으로 만든 게 잘못이다).
        /// 컷 순서는 노션 A 연출: 고양이를 바라보는 세피(EA#1) › 리본 놀이(EA#2) › 커피 · 껴안기(EA#3 · EA#4) › 만년필 부서짐(EADD#1). EB 컷은 쓰지 않는다.</summary>
        public static List<EndingStep> EndingA1(System.Func<string, Sprite> art)
        {
            var evt = art("Cutscenes/Evt_#2.png");
            return Join(new List<EndingStep>
            {
                Step("[시안] A-1 — 지목 화면 그대로", EndingScreen.Keep, null, EndingEffect.None, Seq("[시안] A-1 정리",
                    P("정리하죠. 커피를 쏟은 건, 보조 수사관입니다."),
                    A("네? 제, 제가요?", ExpressionId.Surprised, "(눈이 휘둥그레져서)"),
                    WithArt(P("테이블 위의 얼룩은 한쪽으로만 튀어 있습니다. 누군가 잔 바로 옆에서 크게 움직였다는 뜻이죠."), evt),
                    A("아니에요! 저는 커피잔에 손도 안 댔는걸요!", ExpressionId.Flustered, "(두 손을 내저으며)"),
                    P("손은 안 대셨겠죠. 대신 이건 어떻습니까?"),
                    N("당신은 커피 자국이 밴 리본을 테이블 위에 내려놓는다."),
                    P("커피 얼룩에, 고양이 털. 이 리본은 커피가 쏟아질 때 바로 그 자리에 있었습니다."),
                    A("그, 그건…", ExpressionId.Nervous),
                    P("그리고 아까 그러셨죠. ‘아마 그 때 어디론가 튕겨나간 거 아닐까’. 그 때, 그 자리에 계셨다는 뜻입니다."),
                    A("…….", ExpressionId.Nervous, "(입술을 꾹 다물고 고양이를 힐끗 본다)"),
                    I("시선이 또 고양이로 가는군."),
                    P("정확히는, 고양이를 테이블 위에서 뛰게 만든 사람이 있었다는 거죠."))),
            }, SepiStorySteps(art, "A-1"), new List<EndingStep>
            {
                Step("[시안] A-1 — 객실", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("[시안] A-1 객실",
                    N("당신이 고양이 쪽으로 손을 뻗자, 고양이가 마지못해 몸을 일으킨다. 그 아래에서 부서진 만년필 조각이 드러난다."),
                    C("…먀옹."),
                    A("어, 거기 있었어요…? 죄송해요! 어디로 튕겨 나간 줄로만 알았어요.", ExpressionId.Flustered),
                    Pd("하아… 본부 보고서에는 한 줄만 적겠습니다. ‘현장에서의 짐 관리 미숙.’", "(미간을 문지르며)"),
                    A("…그 과목, 진짜로 있는 거예요?", ExpressionId.Surprised),
                    P("방금 생겼습니다."),
                    A("와, 역시 수사관님이시네요.", ExpressionId.Smile)), DialogueStand.Sepi)),
            }, ClosingA(art));
        }

        /// <summary>[시안] 엔딩 A-2 놀이의 대가 — 가설#1 · #2 + 세피 지목 (노션: 세피가 고양이에게 장난친 것이 잘못이다).</summary>
        public static List<EndingStep> EndingA2(System.Func<string, Sprite> art)
        {
            return Join(new List<EndingStep>
            {
                Step("[시안] A-2 — 지목 화면 그대로", EndingScreen.Keep, null, EndingEffect.None, Seq("[시안] A-2 정리",
                    P("정리하죠. 이 소동의 시작은, 보조 수사관이 저 고양이와 놀아준 겁니다."),
                    A("네? 제, 제가요?", ExpressionId.Surprised, "(눈이 휘둥그레져서)"),
                    P("리본에 박힌 털과 커피 얼룩. 그리고 '고양이' 이야기가 나올 때마다 흔들리던 시선."),
                    A("…….", ExpressionId.Nervous, "(고양이를 힐끗 본다)"),
                    I("시선이 또 고양이로 가는군."))),
            }, SepiStorySteps(art, "A-2"), new List<EndingStep>
            {
                Step("[시안] A-2 — 객실", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("[시안] A-2 객실",
                    N("당신이 고양이 쪽으로 손을 뻗자, 고양이가 마지못해 몸을 일으킨다. 그 아래에서 부서진 만년필 조각이 드러난다."),
                    C("…먀옹."),
                    A("어, 거기 있었어요…? 죄송해요! 어디로 튕겨 나간 줄로만 알았어요.", ExpressionId.Flustered),
                    Pd("하아… 본부 보고서에는 한 줄만 적겠습니다. ‘근무 중 고양이와 놀이.’", "(미간을 문지르며)"),
                    A("…그런 것도 적어요?", ExpressionId.Surprised),
                    P("방금 생겼습니다."),
                    A("와, 역시 수사관님이시네요.", ExpressionId.Smile)), DialogueStand.Sepi)),
            }, ClosingA(art));
        }

        /// <summary>
        /// 엔딩 A-3 (C 세피의 자백) — 가설#4 보이는 진실 + 세피 지목. 범인 지목 없이 유일하게 자백하는 엔딩.
        /// [노션] 표시 줄만 노션 원문, 나머지(이야기 컷의 세피 대사)는 [시안].
        /// </summary>
        public static List<EndingStep> EndingA3(System.Func<string, Sprite> art)
        {
            return Join(new List<EndingStep>
            {
                Step("C — 자백", EndingScreen.Keep, null, EndingEffect.None, Seq("C 자백 ([노션])",
                    A("제,제가 제대로 다 설명드릴게요, 수사관님.", ExpressionId.Sad))),   // [노션]
            }, SepiStorySteps(art, "C"), new List<EndingStep>
            {
                Step("C — 객실", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("C 객실 ([노션] 4줄)",
                    N("[시안] 세피가 말없이 고양이를 가리킨다. 당신이 손을 뻗자, 고양이가 마지못해 몸을 일으킨다. 그 아래에 부서진 만년필 조각이 깔려 있다."),
                    C("…먀옹."),
                    P("하아…그냥 처음부터 말하면 됐던 거 아닙니까…?"),          // [노션]
                    A("…그 만년필, 비싸 보였는걸요.", ExpressionId.Sad),          // [노션]
                    A("하지만 역시 수사관님이시네요.", ExpressionId.Smile),        // [노션]
                    A("수사관님께 숨긴다는 건 역시 무리였던거네요.", ExpressionId.Smile)), DialogueStand.Sepi)),   // [노션]
            }, ClosingA(art));
        }

        /// <summary>[시안] 엔딩 B-1 침입자 퇴장 — 가설#2 · #3 + 고양이 지목 (노션: 고양이가 들어온 것이 잘못이다). 고양이는 객차에서 내보내진다.
        /// 컷 순서는 노션 B 연출: EA#1 › EA#2 › 반짝눈(EB#1) › 만년필 부서짐(EADD#1). 식빵자세 아래 만년필(EB#2)은 B-2 에만.</summary>
        public static List<EndingStep> EndingB1(System.Func<string, Sprite> art)
        {
            return Join(new List<EndingStep>
            {
                Step("[시안] B-1 — 지목 화면 그대로", EndingScreen.Keep, null, EndingEffect.None, Seq("[시안] B-1 정리",
                    P("이 소동은 저 고양이가 객실에 들어온 순간에 시작됐습니다."),
                    K("…먁?", "(귀를 쫑긋)"),
                    A("에이, 그건 너무해요! 얘는 아직 아무것도 안 했잖아요…!", ExpressionId.Flustered, "(화들짝 놀라며)"),
                    P("아무것도요? 커피잔을 다시 보십시오. 잔은 멀쩡한데 내용물만 사방으로 튀었습니다. 사람 손이었다면 잔부터 잡았겠죠."),
                    P("자유분방하고, 빠르게 움직이는 무언가의 짓입니다."))),
                Step("[시안] B-1 — 컷 EA#1", EndingScreen.Cut, art("Cutscenes/EA#1.png"), EndingEffect.None, Seq("[시안] B-1 EA#1",
                    P("저 고양이는 들어오자마자 테이블에 올랐습니다. 보조 수사관은 그걸 보고 있었고요."))),
                Step("[시안] B-1 — 컷 EA#2", EndingScreen.Cut, art("Cutscenes/EA#2.png"), EndingEffect.None, Seq("[시안] B-1 EA#2",
                    A("…그냥 리본으로 조금 놀아 준 것뿐인데요.", ExpressionId.Nervous, "(작은 목소리로)"))),
                Step("[시안] B-1 — 컷 EB#1", EndingScreen.Cut, art("Cutscenes/EB#1.png"), EndingEffect.None, Seq("[시안] B-1 EB#1",
                    P("그 눈이죠. 사냥감을 발견한 눈."))),
                Step("[시안] B-1 — 컷 EADD#1", EndingScreen.Cut, art("Cutscenes/EADD#1.png"), EndingEffect.None, Seq("[시안] B-1 EADD#1",
                    P("그리고 테이블 위를 뛰어다니는 동안, 제 만년필은 이렇게 됐습니다."),
                    N("당신은 승무원을 부르는 줄을 당긴다. 곧 문이 열리고, 승무원이 고양이를 들어 올린다. 고양이는 끝까지 다리에 힘을 주며 버티다가 결국 들려 올라간다."),
                    C("캬아악…!"))),
                Step("[시안] B-1 — 객실", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("[시안] B-1 객실",
                    N("고양이가 버티던 자리에는, 부서진 만년필 조각이 남아 있었다."),
                    A("…결국 이렇게 됐네요. 그래도 얘가 나가고 나니까 좀 허전하기도 하고요.", ExpressionId.Sad, "(고양이가 나간 문 쪽을 한참 보다가 돌아선다)"),
                    P("범인은 현장에서 퇴장했습니다. 사건 종결입니다."),
                    A("와, 역시 수사관님이시네요.", ExpressionId.Smile)), DialogueStand.Sepi)),
            }, ClosingB(art));
        }

        /// <summary>[시안] 엔딩 B-2 시치미 — 가설#1 · #4 + 고양이 지목 (노션: 고양이가 부시고 숨긴게 잘못이다). 고양이는 객차에서 내보내진다.</summary>
        public static List<EndingStep> EndingB2(System.Func<string, Sprite> art)
        {
            return Join(new List<EndingStep>
            {
                Step("[시안] B-2 — 지목 화면 그대로", EndingScreen.Keep, null, EndingEffect.None, Seq("[시안] B-2 정리",
                    P("만년필을 부수고, 그 위에 앉아 시치미를 뗀 건 저 고양이입니다."),
                    K("…먁?", "(귀를 쫑긋)"),
                    A("에이, 그건 너무해요…!", ExpressionId.Flustered, "(화들짝 놀라며)"))),
                Step("[시안] B-2 — 컷 EA#1", EndingScreen.Cut, art("Cutscenes/EA#1.png"), EndingEffect.None, Seq("[시안] B-2 EA#1",
                    P("저 고양이는 들어오자마자 테이블에 올랐습니다."))),
                Step("[시안] B-2 — 컷 EA#2", EndingScreen.Cut, art("Cutscenes/EA#2.png"), EndingEffect.None, Seq("[시안] B-2 EA#2",
                    A("…그냥 리본으로 조금 놀아 준 것뿐인데요.", ExpressionId.Nervous, "(작은 목소리로)"))),
                Step("[시안] B-2 — 컷 EB#1", EndingScreen.Cut, art("Cutscenes/EB#1.png"), EndingEffect.None, Seq("[시안] B-2 EB#1",
                    P("그 눈이죠. 사냥감을 발견한 눈."))),
                Step("[시안] B-2 — 컷 EADD#1", EndingScreen.Cut, art("Cutscenes/EADD#1.png"), EndingEffect.None, Seq("[시안] B-2 EADD#1",
                    P("테이블 위를 뛰어다니다, 제 만년필은 이렇게 됐습니다."))),
                Step("[시안] B-2 — 컷 EB#2", EndingScreen.Cut, art("Cutscenes/EB#2.png"), EndingEffect.None, Seq("[시안] B-2 EB#2",
                    N("당신이 고양이를 들어 올리자, 그 아래에서 부서진 만년필 조각이 드러났다."),
                    C("캬아악…!"),
                    P("깔고 앉은 채 시치미를 떼고 있었던 거죠."),
                    N("곧 승무원이 와 고양이를 데려간다."),
                    A("와, 역시 수사관님이시네요.", ExpressionId.Smile))),
            }, ClosingB(art));
        }

        /// <summary>지목 — 처음 반박할 때 뜨는 튜토리얼 안내 (2026-12-03 제작자 원문).</summary>
        /// <summary>
        /// 흐르는 시계 (2026-12-04) — [임시] 시각. 챕터 에셋의 '흐르는 시계' 표가 비어 있을 때만 채운다.
        /// 시각은 앞으로만 간다. 사건 발생 10:24 는 예전 고정 시계 값 그대로.
        /// </summary>
        public static List<ClockMark> ClockMarks() => new List<ClockMark>
        {
            // 2026-12-04 제작자: 기차에 올라탈 때 · 화장실에서 돌아올 때 · 페이즈가 바뀔 때 · 심문 중에만 시간이 흐른다.
            ClockMark.AtPhase(GamePhase.Prelude, "09:42", "[임시] 기차역 — 출발 전"),
            ClockMark.AtPhase(GamePhase.PreIncidentTalk, "10:05", "[임시] 기차에 올라탐 (객실)"),
            ClockMark.AtSequence("사건 이전 — 복도", "10:16", "[임시] 화장실에서 돌아옴 (복도)"),
            ClockMark.AtPhase(GamePhase.Intro, "10:24", "사건 발생 (예전 고정 시계)"),
            ClockMark.AtPhase(GamePhase.ClueCollection, "10:27", "[임시] 단서 수집"),
            ClockMark.AtPhase(GamePhase.SuspectSelect, "10:41", "[임시] 용의자 고르기"),
            ClockMark.AtPhase(GamePhase.Interrogation1, "10:45", "[임시] 1차 심문"),
            ClockMark.AtPhase(GamePhase.Deduction, "11:08", "[임시] 단서 조합"),
            ClockMark.AtPhase(GamePhase.Interrogation2, "11:20", "[임시] 2차 심문"),
            ClockMark.AtPhase(GamePhase.Accusation, "11:34", "[임시] 범인 지목"),
            ClockMark.AtPhase(GamePhase.Ending, "11:50", "[임시] 결말"),
        };

        public const string RefuteGuide = "용의자는 얌전히 당신의 추리에 수긍하지 않는 경우가 많습니다. 당신이 지금까지 모아왔던 수집/기록/정황 중에 반박할 단서를 골라 반박하세요!";

        public const string EndingD1Message = "보조 수사관의 신뢰를 잃었습니다.";
        public const string EndingD2Message = "아무것도 잇지 못했습니다.";
        public const string EndingD3Message = "엉뚱한 근거로 신뢰를 잃었습니다.";

        /// <summary>[시안] 게임오버 D-1 보조 인력 교체 요청 — 심문 중 신뢰를 잃었을 때. 객실 배경 + 세피 스탠드.</summary>
        public static List<EndingStep> EndingD1(System.Func<string, Sprite> art)
        {
            return new List<EndingStep>
            {
                Step("[시안] D-1 — 객실", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("[시안] D-1 교체 요청서",
                    N("타자기 소리만 탁, 탁, 울린다."),
                    P("…보조 수사관."),
                    A("잠시만요. 이것만 마저 칠게요.", ExpressionId.Neutral, "(돌아보지 않고)"),
                    A("다음 역에서 본부로 보낼 전보예요. 보조 인력 교체 요청서."),
                    P("……."),
                    A("아까 말씀드렸죠. 그렇게 의심스러우시면 바꾸시는 게 맞다고. 수사관님이 안 하시니까, 제가 하는 거예요.", ExpressionId.Sad),
                    N("세피가 마지막 줄을 치고 종이를 뽑는다. 그리고 타자기 덮개를 닫아 테이블 위에 가지런히 올려 둔다."),
                    A("이건 두고 갈게요. 제가 받을 만한 선물은 아니었던 것 같아서요.", ExpressionId.Sad),
                    K("…….", "(하품)"),
                    WithStand(N("세피가 객실 문을 닫는다. 철컥."), DialogueStand.None),
                    I("…이름이 뭐라고 했더라. 세라였나, 베라였나."),
                    I("끝내 제대로 불러 보지도 못했군.")), DialogueStand.Sepi)),
                Step("[시안] D-1 — 어두워짐", EndingScreen.Keep, null, EndingEffect.Darken, Seq("[시안] D-1 끝",
                    N("멈춘 타자기 위로 화면이 어두워진다."))),
            };
        }

        // ---- 자존감 하락 게임오버 (노션 2026-11-30) — 컷씬 #1 + 어두운 글리치 → '괜찮…을…' 과 함께 까만 화면으로 ----
        private static List<EndingStep> SelfLoathingSteps(System.Func<string, Sprite> art, string code, DialogueSequence first)
        {
            return new List<EndingStep>
            {
                Step($"{code} — 그 자리", EndingScreen.Keep, null, EndingEffect.None, first),
                Step($"{code} — 컷씬 #1 + 어두운 글리치", EndingScreen.Cut, art("Cutscenes/scene_#1.png"), EndingEffect.Glitch, Seq($"{code} 화장실",
                    N("급하게 화장실로 자리를 피한 당신은 마른 세수를 하며 어떻게든 멘탈을 다 잡기 위해 혼잣말을 뱉는다."),
                    P("후… 수사관이 되어서 이런 사소한 일하나 해결하지 못해서…")), walk: "화장실로"),
                Step($"{code} — 글리치가 심해지며 까만 화면으로", EndingScreen.Keep, null, EndingEffect.GlitchToBlack, Seq($"{code} 괜찮…을…",
                    P("아니, 난 괜찮을거야… 괜찮…을…"))),
            };
        }

        /// <summary>게임오버 D-2 자존감 하락(추론) — 잉크를 다 쓰도록 가설을 하나도 잇지 못했을 때. 노션 원문(2026-11-30). 다시 하기는 추론부터.</summary>
        public static List<EndingStep> EndingD2(System.Func<string, Sprite> art)
            => SelfLoathingSteps(art, "D-2", Seq("D-2 잉크 소진",
                N("… 잉크를 다 소진해 버렸다. 당신이 정리한 가설은 제대로 이어지지도 않는 엉터리들 뿐이다."),
                I("하아… 이렇게 간단한 가설 하나 제대로 추론해내지 못하다니… 오늘 컨디션이 많이 좋지 않은건가… 아니, 뭐가 되었던 변명일 뿐이야."),
                A("수사관님? 괜찮으신가요?", ExpressionId.Nervous),
                N("방금까지 의심받았던 일은 잊었는지, 걱정스러운 눈빛으로 당신을 바라보는 소녀가 보인다."),
                N("그런 소녀의 상냥한 행동은 한 껏 낮아진 당신의 자존심을 마치 확인 사살을 하려는 것 처럼 잔인하게만 다가왔다."),
                P("아, 됐습니다. 저는 크게 신경 쓰지 마시고 쉬시죠. 잠시 머리 좀 식히고 와야겠습니다."),
                N("…틀렸다. 당신의 멘탈은 이미 너덜너덜하다. 자리를 피해야만 했다.")));

        /// <summary>게임오버 D-4 자존감 하락(심문) — 1차 심문에서 심증을 하나도 모으지 못했을 때. 노션 원문(2026-11-30). 다시 하기는 심문부터.</summary>
        public static List<EndingStep> EndingD4(System.Func<string, Sprite> art)
            => SelfLoathingSteps(art, "D-4", Seq("D-4 심증 0개",
                I("하아… 이런 간단한 심문 조차 제대로 해내지 못하다니… 오늘 컨디션이 많이 좋지 않은건가… 아니, 뭐가 되었던 변명일 뿐이야."),
                A("수사관님? 괜찮으신가요?", ExpressionId.Nervous),
                N("방금까지의 일은 잊었는지, 걱정스러운 눈빛으로 당신을 바라보는 세피가 보인다."),
                N("그런 소녀의 상냥한 행동은 한 껏 낮아진 당신의 자존심을 마치 확인 사살이라도 하려는 듯, 잔인하게만 다가왔다."),
                P("아, 됐습니다. 저는 크게 신경 쓰지 마시고 쉬시죠. 잠시 머리 좀 식히고 와야겠습니다."),
                N("…틀렸다. 당신의 멘탈은 이미 너덜너덜하다. 자리를 피해야만 했다.")));

        public const string EndingD4Message = "[시안] 심증을 하나도 얻지 못했습니다.";

        /// <summary>[시안] 게임오버 D-3 엉뚱한 근거 — 지목의 반박에서 관계없는 단서를 냈을 때(오늘자 신문의 예). 챕터에서 켤 때만 나온다.</summary>
        public static List<EndingStep> EndingD3(System.Func<string, Sprite> art)
        {
            var evt = art("Cutscenes/Evt_#2.png");
            return new List<EndingStep>
            {
                Step("[시안] D-3 — 지목 화면 그대로", EndingScreen.Keep, null, EndingEffect.None, Seq("[시안] D-3 신문",
                    P("이 신문을 보십시오."),
                    A("…신문이요?", ExpressionId.Surprised),
                    P("여기 커피 얼룩이 있습니다. 범인이 남긴 흔적입니다."),
                    A("그 얼룩은… 수사관님이 기차역에서 커피를 리필하시면서 흘리신 거잖아요.", ExpressionId.Thinking, "(고개를 갸웃하며)"),
                    A("그게 만년필이랑 무슨 상관인데요?", ExpressionId.Thinking),
                    K("…먁.", "(눈을 감고 늘어지게 하품한다)"),
                    I("…아니, 이게 아닌데."),
                    P("상관이 있습니다. 범인은 처음부터—"),
                    WithArt(A("…수사관님.", ExpressionId.Angry, "(표정이 천천히 식는다)"), evt),
                    A("본부 기록에 쓰여 있던 거, 반은 맞네요. 수사할 때 사람이 바뀐다는 거.", ExpressionId.Sad),
                    A("…와, 역시 수사관님이시네요.", ExpressionId.Sad, "(짧게 한숨을 쉬며)"),
                    N("세피는 더 이상 당신을 보지 않고, 테이블 위의 리본을 주워 고양이 앞에 놓는다."),
                    A("가자. 여기 있어봐야 혼나기만 하겠다.", ExpressionId.Sad),
                    N("고양이가 자리에서 일어난다. 그 밑에서 부서진 만년필 조각이 드러났지만, 세피는 돌아보지 않는다."),
                    I("…그런 데에 있었군."))),
                Step("[시안] D-3 — 어두워짐", EndingScreen.Keep, null, EndingEffect.Darken, Seq("[시안] D-3 끝",
                    N("화면이 어두워진다."))),
            };
        }

        /// <summary>
        /// [임시] 1챕터 인트로 — 엔딩 뒤 별도 대화 장면 → 컷씬. 제작자가 대화 약 30줄을 넣을 자리(2026-11-27).
        /// 컷은 임시로 Scene_End. 데모 종료 화면이 이 컷 위에 어두운 상자를 올린다.
        /// </summary>
        public static List<EndingStep> ChapterOneIntro(System.Func<string, Sprite> art)
        {
            return new List<EndingStep>
            {
                // 2026-12-13 제작자 대본 — 엔딩의 소란에서 이어진다. '조용히 가긴 글렀군.' 은 엔딩에서 옮겨 온 속마음 —
                // 세피가 소곤거린 뒤, 당신이 옆 칸에 물어보러 가기로 하기 바로 앞에 둔다.
                Step("1챕터 인트로 — 옆 칸의 소란 (대화 장면)", EndingScreen.Room, null, EndingEffect.None, Standing(Seq("1챕터 인트로 대화",
                    N("당신과 세피는 소란스러운 소리를 못 이기고는 옆 칸과 이어지는 문 앞에 서서 귀를 기울였다."),
                    WhoDir("???", "그러니까, 자네는 지금 상황이 전부, 나, 본인의 잘못이다 이건가?", "벽넘어소리"),
                    WhoDir("???", "나는 분명 자네랑 대면하고 있었는데?", "벽넘어소리"),
                    Who("직원으로 보이는 목소리", SpeakerId.Narration, "아니요, 그게 아니라요... 잠시만 기다려주시면 저희가 상황과 조사를 조금 더..."),
                    Who("???", SpeakerId.Narration, "그러니까!! 그 말은 즉슨 내 말을 못 믿고 있다는거 아니냔 말이야!"),
                    N("...아무래도 상황이 빠르게 정리될 것 같아 보이지는 않아보인다."),
                    A("무슨 일이라도 있는 걸까요...?"),
                    N("당신의 뒤에서 조용히 옆 칸에서 나는 소란스런 소리를 듣던 소녀는 당신의 눈치를 보며 소곤소곤 말을 전한다."),
                    I("조용히 가긴 글렀군."),
                    P("음... 일단 무슨 상황인지 좀 물어봐 보죠."),
                    N("분명, 이 앞 칸은 간단한 요깃거리와 음료를 마실 수 있는 식당과 바가 있는 칸이였을 터이다.")), DialogueStand.SepiAndCat)),
                // 2026-12-13 제작자: '옆칸으로 걸어들어 갔다.' 와 함께 컷씬(C1#1)으로 바뀐다.
                // 이 묶음이 끝나면 화면이 어두워지며 그 위에 감사 문구 · 타이틀이 뜬다(데모 종료 화면, '컷씬 위' 모드).
                Step("1챕터 인트로 — 컷씬 C1#1 (옆 칸으로)", EndingScreen.Cut, art("Cutscenes/C1#1.png"), EndingEffect.None, Seq("1챕터 인트로 컷씬",
                    N("당신과 세피는 서로를 바라보고 고개를 끄덕이고는 칸 사이의 문을 열고 조심스럽게 옆칸으로 걸어들어 갔다."),
                    N("...")), walk: "옆칸으로"),   // 2026-12-16 장소 이동 — 암전 + 걷는 소리
            };
        }

        // ============================================================== 헬퍼
        // 화자별로 짧은 이름을 둔 이유는, 원문을 옮겨 적을 때
        // 문장보다 코드가 길어지지 않게 하기 위해서다.

        private static DialogueLine N(string text) => Line(SpeakerId.Narration, text);
        private static DialogueLine P(string text) => Line(SpeakerId.Protagonist, text);
        private static DialogueLine I(string text) => Line(SpeakerId.Inner, text);
        private static DialogueLine C(string text) => Line(SpeakerId.Cat, text);

        /// <summary>고양이 줄 — 대사 + 지문(원문 괄호) + 표정 + 연출.</summary>
        private static DialogueLine K(string text, string direction = null, ExpressionId expression = ExpressionId.Neutral, string animation = null)
            => Line(SpeakerId.Cat, text, expression, direction, animation);

        /// <summary>
        /// 심증을 집는 리액션 자리 (2026-11-30 노션: 초록색 표시 #N). 이 줄이 나오는 동안 인물을 누르면 그 심증을 얻고,
        /// 이미 가졌으면 부수 문단이 하나 덧붙는다. key = '심증id@자리이름' — 자리마다 한 번만.
        /// </summary>
        private static DialogueLine Lead(DialogueLine line, string key, float openDelay = 0.35f, float window = 2.6f)
        {
            var cue = new ReactionCue();
            cue.Set("clueId", key)
               .Set("openDelay", openDelay)
               .Set("window", window)
               .Set("expression", line.Expression)
               .Set("blurredFromRecallDepth", 2);
            line.Set("reaction", cue);
            return line;
        }

        /// <summary>화자 이름 + 괄호 지시문(예: 벽넘어소리)이 붙은 줄 — 지문 화자로.</summary>
        private static DialogueLine WhoDir(string name, string text, string direction)
        {
            var line = Line(SpeakerId.Narration, text, ExpressionId.Neutral, direction);
            line.Set("speakerName", name);
            return line;
        }

        /// <summary>한 번만 나오는 인물의 줄 — 화자 이름을 직접 적는다.</summary>
        private static DialogueLine Who(string name, SpeakerId speaker, string text)
        {
            var line = Line(speaker, text);
            line.Set("speakerName", name);
            return line;
        }

        private static DialogueLine A(string text, ExpressionId expression = ExpressionId.Neutral,
            string direction = null, string animation = null)
            => Line(SpeakerId.Assistant, text, expression, direction, animation);

        public static DialogueLine Line(SpeakerId speaker, string text,
            ExpressionId expression = ExpressionId.Neutral, string direction = null, string animation = null)
        {
            var line = new DialogueLine(speaker, text);
            line.Set("expression", expression);
            line.Set("stageDirection", direction ?? string.Empty);
            line.Set("animationId", animation ?? string.Empty);
            return line;
        }

        /// <summary>회차가 하나뿐인 선택지. 목록 문구는 선택지 기본값을 그대로 쓴다.</summary>
        public static List<ChoicePass> Single(DialogueSequence sequence, string label = null)
            => new List<ChoicePass> { Round(label, sequence) };

        /// <summary>
        /// 순서대로 쌓이는 보통 회차 한 칸. 목록에 뜰 문구와 대사, 그리고 그 회차에만 붙는
        /// &lt;시간 경과&gt; 를 함께 넣는다. 시간 경과를 비우면 용의자의 일반 무반응 회차 대사가 나온다.
        /// <paramref name="idleKey"/> 는 그 &lt;시간 경과&gt; 가 실제로 나왔는지를 다른 칸이 조건으로 볼 때의 이름표.
        /// </summary>
        private static ChoicePass Round(string label, DialogueSequence sequence,
            DialogueSequence idleFollowUp = null, string idleKey = null, bool breaksTrust = false, string animation = null)
        {
            var pass = new ChoicePass();
            pass.Set("note", sequence != null ? sequence.Note : string.Empty)
                .Set("labelOverride", label ?? string.Empty)
                .Set("sequence", sequence ?? new DialogueSequence())
                .Set("idleFollowUp", idleFollowUp ?? new DialogueSequence())
                .Set("idleFollowUpKey", idleKey ?? string.Empty)
                .Set("breaksTrust", breaksTrust)
                .Set("animationId", animation ?? string.Empty);
            return pass;
        }

        /// <summary>
        /// 회차 변형 한 칸. <paramref name="round"/> 회차(0 = 초회)를 대신하되, 조건이 맞을 때만 쓰인다.
        /// 예: B선택지 2회 연속의 -B 는 "&lt;시간 경과_a&gt; 가 나왔을 때".
        /// </summary>
        private static ChoicePass Variant(int round, string label, DialogueSequence sequence,
            DialogueSequence idleFollowUp = null, string idleKey = null,
            string requiresSeenIdleKey = null, string afterChoiceId = null, bool breaksTrust = false)
        {
            var pass = Round(label, sequence, idleFollowUp, idleKey, breaksTrust);
            pass.Set("variantOfRound", round);
            if (!string.IsNullOrEmpty(requiresSeenIdleKey))
                pass.Set("requiresSeenIdleKeys", new List<string> { requiresSeenIdleKey });
            if (!string.IsNullOrEmpty(afterChoiceId))
                pass.Set("requiresPriorChoiceIds", new List<string> { afterChoiceId });
            return pass;
        }

        /// <summary>
        /// 교차 칸 한 칸. 이번 선택이 <paramref name="n"/> 번째 친근↔강압 교차일 때 쓰인다 — 회차 순서보다 먼저.
        /// 1번째 = "B선택지 이후, 선택 시", 2번째 = "A선택지 &gt; B선택지 이후, A선택지 재 선택 시".
        /// </summary>
        private static ChoicePass Alternation(int n, string label, DialogueSequence sequence,
            DialogueSequence idleFollowUp = null, string idleKey = null, bool breaksTrust = false)
        {
            var pass = Round(label, sequence, idleFollowUp, idleKey, breaksTrust);
            pass.Set("onAlternation", n);
            return pass;
        }

        public static DialogueSequence Seq(string note, params DialogueLine[] lines)
        {
            var seq = new DialogueSequence();
            seq.Set("note", note)
               .Set("lines", new List<DialogueLine>(lines));
            return seq;
        }

        private static GuideStep Guide(string id, GuideFocus focus, GuideAdvance advance, string targetId, string text)
        {
            var step = new GuideStep();
            step.Set("id", id).Set("text", text).Set("focus", focus).Set("advance", advance).Set("targetId", targetId ?? string.Empty);
            return step;
        }

        private static TutorialPopupDefinition Popup(string id, string title, TutorialPopupTrigger trigger,
            params string[] pages)
        {
            var popup = new TutorialPopupDefinition();
            popup.Set("id", id)
                 .Set("title", title)
                 .Set("trigger", trigger)
                 .Set("pages", new List<string>(pages));
            return popup;
        }
    }
}
