using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItIsYou.Data
{
    /// <summary>사운드 표의 한 줄이 언제 울리는가.</summary>
    public enum SoundTrigger
    {
        [InspectorName("씬이 열릴 때 (Title · Prologue · Tutorial_Chapter)")] SceneStart = 0,
        [InspectorName("화면(페이즈)이 바뀔 때")] Phase = 1,
        [InspectorName("대사 묶음이 시작될 때 (묶음 메모에 이 글이 들어 있으면)")] SequenceNote = 2,
        [InspectorName("대사 줄이 나올 때 (본문에 이 글이 들어 있으면)")] LineText = 3,
        [InspectorName("인트로 카툰 컷이 나올 때 (컷 이름 C1_2 · 페이지 C1)")] ComicCut = 4,
        [InspectorName("이동 연출이 시작될 때 (이름: 객실로 · 화장실로)")] Move = 5,
    }

    /// <summary>배경음 · 환경음을 어떻게 할까.</summary>
    public enum SoundChange
    {
        [InspectorName("그대로")] Keep = 0,
        [InspectorName("바꾸기")] Change = 1,
        [InspectorName("멈추기")] Stop = 2,
    }

    /// <summary>
    /// 사운드 표 (2026-12-03) — 장면 · 화면 · 대사를 기준으로 배경음(BGM) · 환경음을 바꾸고 효과음을 한 번 낸다.
    /// 메뉴 It is You › 12. 사운드 표 열기 로 연다. Resources 폴더에 있어 씬마다 따로 연결할 필요가 없다.
    /// 대사 데이터(메뉴 5 로 다시 만드는 것)와 따로 있어서, 다시 만들어도 여기 적은 것은 지워지지 않는다.
    ///
    /// 위에서 아래로 맞는 줄을 모두 실행한다. 배경음 · 환경음은 바뀔 때 서로 겹치며(크로스페이드) 넘어가고,
    /// 다른 곡으로 '바꾸기'하면 흐르던 곡은 페이드 아웃, 새 곡은 페이드 인 하며 겹쳐 넘어간다.
    /// 같은 곡을 다시 '바꾸기'하면 겹치지 않게 페이드 아웃이 끝난 뒤 처음부터 페이드 인 한다. 이어서 흐르게 하려면 '그대로'.
    /// </summary>
    [CreateAssetMenu(menuName = "It is You/Sound Book", fileName = "SoundBook")]
    public class SoundBook : ScriptableObject
    {
        [Serializable]
        public class SoundCue
        {
            [Tooltip("메모 — 어떤 장면인지.")]
            public string note;

            [Tooltip("언제 울릴까.")]
            public SoundTrigger trigger = SoundTrigger.SequenceNote;

            [Tooltip("'화면이 바뀔 때'일 때 — 어느 화면.\n" +
                     "Prelude = 기차역 대화, PreIncidentTalk = 객실 대화, Cutscene = 컷씬 · 회상, Intro = 사건 진행,\n" +
                     "ClueCollection = 단서 수집, SuspectSelect = 인물 선택, Interrogation1 · 2 = 1 · 2차 심문,\n" +
                     "Deduction = 추론, Accusation = 지목, Ending = 엔딩, GameOver = 게임오버")]
            public GamePhase phase = GamePhase.None;

            [Tooltip("씬 이름 · 대사 묶음 메모 · 대사 본문에서 찾을 글. 일부만 적어도 된다.\n" +
                     "예) 씬: Title / 묶음 메모: 회상씬 E#1 / 대사: 기차에 올라타고\n" +
                     "인트로 카툰은 이름을 정확히 — 컷: C1_1A (그 컷이 나타나는 순간) / 페이지: C1 (페이지가 열리는 순간)")]
            public string text;

            [Header("배경음 (BGM)")]
            public SoundChange bgm = SoundChange.Keep;
            public AudioClip bgmClip;
            [Range(0f, 1f)] public float bgmVolume = 1f;

            [Header("환경음")]
            public SoundChange ambience = SoundChange.Keep;
            public AudioClip ambienceClip;
            [Range(0f, 1f)] public float ambienceVolume = 1f;

            [Header("효과음 (한 번)")]
            [Tooltip("이 순간에 한 번 내는 소리. 비워도 된다. 대사 넘기기(SKIP) 중에는 내지 않는다.")]
            public AudioClip se;
            [Range(0f, 1f)] public float seVolume = 1f;

            [Header("페이드 (초) — -1 이면 표 맨 위의 기본값")]
            [Tooltip("새 소리가 서서히 커지는 시간(페이드 인).")]
            public float fadeIn = -1f;
            [Tooltip("흐르던 소리가 서서히 꺼지는 시간(페이드 아웃). '멈추기'도 이 시간.")]
            public float fadeOut = -1f;

            [Tooltip("켜면 이 줄은 잠시 쓰지 않는다.")]
            public bool disabled;
        }

        [Header("기본 페이드 (초) — 줄의 페이드 칸이 -1 일 때")]
        [Tooltip("새 소리가 서서히 커지는 시간(페이드 인).")]
        public float fadeInSeconds = 3f;

        [Tooltip("흐르던 소리가 서서히 꺼지는 시간(페이드 아웃).")]
        public float fadeOutSeconds = 1.2f;

        public float FadeInFor(SoundCue c) => c != null && c.fadeIn >= 0f ? c.fadeIn : fadeInSeconds;
        public float FadeOutFor(SoundCue c) => c != null && c.fadeOut >= 0f ? c.fadeOut : fadeOutSeconds;

        [Tooltip("위에서 아래로 맞는 줄을 모두 실행한다.")]
        public List<SoundCue> cues = new List<SoundCue>();

        /// <summary>버튼 · 창 · 대사 글자 같은 UI 효과음 (2026-12-03). 모두 설정의 '효과음' 볼륨을 따른다.</summary>
        [Serializable]
        public class UiSounds
        {
            [Tooltip("버튼에 마우스를 올렸을 때.")]
            public AudioClip hover;
            [Tooltip("버튼을 눌렀을 때.")]
            public AudioClip click;
            [Tooltip("닫기 · 취소 · 돌아가기 · 아니오 · 계속하기 버튼, 그리고 ESC 로 창을 닫을 때.")]
            public AudioClip back;
            [Tooltip("창이 열릴 때 — 튜토리얼 · 클로즈업 · 열람창 · 확인 창 · 설정 · 일시 정지 · 세이브 칸 · 대사 기록 · 일러스트.")]
            public AudioClip popupOpen;
            [Tooltip("대사를 눌러(또는 스페이스로) 넘길 때.")]
            public AudioClip lineAdvance;
            [Tooltip("페이지를 넘길 때 — 튜토리얼 팝업 '다음' · ‹ › 버튼 · 인트로 카툰의 다음 페이지.")]
            public AudioClip pageTurn;
            [Tooltip("칸에 저장했을 때(자동 저장은 소리 없음).")]
            public AudioClip save;
            [Tooltip("세이브를 불러올 때.")]
            public AudioClip load;
            [Tooltip("SKIP 을 누르고 있는 동안 되풀이.")]
            public AudioClip skipLoop;

            [Header("글자 소리 (대사가 한 글자씩 찍힐 때)")]
            [Tooltip("주인공 줄의 글자 소리.")]
            public AudioClip typingMe;
            [Tooltip("세피 줄의 글자 소리.")]
            public AudioClip typingSepi;
            [Tooltip("주인공 글자 소리를 낼 화자.")]
            public SpeakerId[] meSpeakers = { SpeakerId.Protagonist, SpeakerId.Inner };
            [Tooltip("세피 글자 소리를 낼 화자.")]
            public SpeakerId[] sepiSpeakers = { SpeakerId.Assistant };
            [Tooltip("몇 글자마다 한 번 낼까 (빈칸은 세지 않음).")]
            [Range(1, 6)] public int typingEvery = 2;

            [Header("음량")]
            [Range(0f, 1f)] public float volume = 0.8f;
            [Range(0f, 1f)] public float lineAdvanceVolume = 0.6f;
            [Range(0f, 1f)] public float typingVolume = 0.45f;
            [Range(0f, 1f)] public float skipVolume = 0.5f;
        }

        [Header("UI 효과음 (2026-12-03)")]
        public UiSounds ui = new UiSounds();

        [Header("단서 · 정황을 얻을 때 (2026-12-16)")]
        [Tooltip("새 정황 · 실마리 · 단서를 얻거나, 이미 가진 단서에 글이 덧붙거나, 강조 구절로 단서를 정리할 때 한 번.")]
        public AudioClip clueGet;
        [Range(0f, 1f)] public float clueGetVolume = 0.85f;
        [Tooltip("새 정황 컷인(띠가 벌어지며 주인공이 지나가는 연출)이 시작될 때 한 번 — '띵'.")]
        public AudioClip clueCutIn;
        [Range(0f, 1f)] public float clueCutInVolume = 0.8f;
    }
}
