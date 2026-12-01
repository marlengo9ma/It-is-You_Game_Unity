using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItIsYou.Data
{
    /// <summary>Live2D 감정 루프 8종 (2026-11-30 확정).</summary>
    public enum Live2DEmotion
    {
        [InspectorName("기본")] Neutral = 0,
        [InspectorName("당황")] Flustered = 1,
        [InspectorName("친근(웃음)")] Friendly = 2,
        [InspectorName("놀람")] Surprised = 3,
        [InspectorName("의심")] Suspicious = 4,
        [InspectorName("공포")] Fear = 5,
        [InspectorName("정색")] Stern = 6,
        [InspectorName("서운함")] Hurt = 7
    }

    /// <summary>
    /// Live2D 인물 한 명의 모션 표 (예: Assets/_Project/Data/Characters/SepiMotions.asset).
    ///
    /// · 기본(idle): <see cref="idleSequence"/> 를 차례로 되풀이한다 — 세피는 기본 → smile → 기본 → …
    /// · 특수 모션: <see cref="slots"/> 의 칸마다 이름(id)과 모션 클립. 대사 줄의 연출 이름(animationId)이나
    ///   표정(<see cref="expressionMotions"/>), 리액션 순간(<see cref="reactionSlot"/>)에 재생되고, 끝나면 기본으로 돌아온다.
    /// · 클립이 빈 칸은 조용히 건너뛴다 — 모션이 나중에 들어와도 칸에 끌어다 놓기만 하면 된다.
    ///
    /// 모션 클립은 .motion3.json 을 Unity 가 가져오면서 만든 같은 이름의 AnimationClip(.anim) 이다.
    /// </summary>
    [CreateAssetMenu(menuName = "It is You/Live2D Motion Set", fileName = "Motions")]
    public class Live2DMotionSet : ScriptableObject
    {
        [Serializable]
        public class MotionSlot
        {
            [Tooltip("이름. 대사 줄의 연출 이름(animationId)과 같으면 그 줄에서 재생된다. 예: shock, tremble")]
            public string id;

            [Tooltip("메모 — 어떤 모션인지.")]
            public string note;

            [Tooltip("모션 클립 (.motion3.json 을 가져와 만든 .anim). 비어 있으면 재생하지 않는다.")]
            public AnimationClip clip;

            [Tooltip("재생 속도.")]
            public float speed = 1f;

            [Tooltip("켜 두면 이 칸은 재생하지 않는다(표정 · 리액션 · 연출 이름 모두). 모션을 잠시 빼 둘 때.")]
            public bool disabled;

            [Tooltip("다른 이름으로도 부를 수 있게. 예: shock 칸에 startle 을 적으면 'startle' 연출에서도 이 모션이 나온다.")]
            public List<string> aliases = new List<string>();

            public bool Matches(string name)
            {
                if (string.IsNullOrEmpty(name)) return false;
                if (string.Equals(id, name, StringComparison.OrdinalIgnoreCase)) return true;
                if (aliases == null) return false;
                foreach (var a in aliases) if (string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }

        [Serializable]
        public class ExpressionMotion
        {
            [Tooltip("대사 줄의 표정")]
            public ExpressionId expression;

            [Tooltip("그 표정의 줄에서 재생할 특수 모션 칸 이름(id)")]
            public string slot;
        }

        [Header("기본 (idle)")]
        [Tooltip("차례로 되풀이되는 기본 모션. 한 개면 그 모션만 반복.")]
        public List<AnimationClip> idleSequence = new List<AnimationClip>();

        [Header("특수 모션")]
        [Tooltip("이름 붙은 모션 칸. 빈 칸은 나중에 클립만 끌어다 넣으면 된다.")]
        public List<MotionSlot> slots = new List<MotionSlot>();

        [Tooltip("심문 중 리액션(놀람 · 동공 떨림)을 포착할 수 있는 순간에 재생할 칸 이름.")]
        public string reactionSlot = "shock";

        [Tooltip("대사 줄의 연출 이름이 비어 있을 때, 표정에 따라 재생할 칸. 예: Surprised → shock")]
        public List<ExpressionMotion> expressionMotions = new List<ExpressionMotion>();

        // ================================================================ 2026-11-30 — 감정 루프 · 액팅 · 이펙트 · 입과 눈

        [Serializable]
        public class EmotionLoop
        {
            public Live2DEmotion emotion;
            [Tooltip("그 감정의 반복 모션(루프 체크). 비우면 '기본' 루프를 쓴다.")]
            public AnimationClip clip;
            [Tooltip("재생 속도 — 당황 · 공포는 1.2~1.4 로 올리면 숨이 빨라 보인다.")]
            public float speed = 1f;
            [Tooltip("말하지 않을 때도 입이 이만큼 벌어져 있다(0~1). 놀람 · 공포처럼 입이 벌어진 감정.")]
            [Range(0f, 1f)] public float mouthBase = 0f;
            [Tooltip("평균 몇 초마다 눈을 깜빡이는가. 당황 · 공포는 짧게, 정색은 길게.")]
            public float blinkEvery = 4f;
        }

        [Serializable]
        public class EmotionMap
        {
            [Tooltip("대사 줄의 표정")]
            public ExpressionId expression;
            [Tooltip("그 표정의 줄에서 쓸 감정 루프")]
            public Live2DEmotion emotion;
        }

        [Serializable]
        public class ListenWord
        {
            [Tooltip("주인공 대사에 이 글자가 찍히면 반응한다(속마음 줄은 듣지 못하므로 제외).")]
            public string word;
            [Tooltip("재생할 액팅 칸 이름(특수 모션). 비워도 된다.")]
            public string acting;
            [Tooltip("켜면 아래 감정이 0.3초쯤 스쳤다가 돌아온다(미세 표정).")]
            public bool flash;
            public Live2DEmotion flashEmotion;
            [Tooltip("이펙트 칸 이름. 비워도 된다.")]
            public string effect;
            [Tooltip("메모 — 어떤 반응인지.")]
            public string note;
        }

        [Serializable]
        public class CueReaction
        {
            [Tooltip("신호 이름. tone:Aggressive · tone:Friendly · tone:Evidence (고른 선택지 성향), hand:tap · hand:slam · hand:present · hand:pet_cat (주인공 손)")]
            public string cue;
            public string acting;
            public bool flash;
            public Live2DEmotion flashEmotion;
            public string effect;
            [Tooltip("신호 뒤 이만큼(초) 있다가 반응한다.")]
            public float delay = 0.15f;
            public string note;
        }

        [Header("감정 루프 (2026-11-30)")]
        [Tooltip("감정마다 반복 모션. 하나라도 채워지면 위의 '기본(idle)' 대신 이 루프를 쓴다.")]
        public List<EmotionLoop> loops = new List<EmotionLoop>();

        [Tooltip("대사 줄의 표정 → 감정 루프. 비어 있으면 기본 연결(불안 · 당황 → 당황, 슬픔 → 서운함 …)을 쓴다.")]
        public List<EmotionMap> emotionMap = new List<EmotionMap>();

        [Header("모델 안 이펙트 (선택 — 땀 · 홍조 등)")]
        [Tooltip("모델 안의 이펙트 파라미터만 움직이는 모션 칸(선택). 물음표 · 느낌표 · 짜증 말풍선은 모델 밖 그림(GIF)으로 따로 만든다. 대사 줄의 연출 이름이나 반응에서 이름으로 부른다.")]
        public List<MotionSlot> effects = new List<MotionSlot>();

        [Header("듣는 동안의 반응")]
        [Tooltip("주인공 대사의 단어 사전 [시안] — 최종 대사가 정해지면 여기서 고친다.")]
        public List<ListenWord> listenWords = new List<ListenWord>();
        [Tooltip("선택지 성향 · 주인공 손 신호에 대한 반응.")]
        public List<CueReaction> cueReactions = new List<CueReaction>();
        [Tooltip("단어가 찍힌 뒤 반응까지(초) — 사람이 듣고 반응하는 시차.")]
        public float listenDelay = 0.22f;
        [Tooltip("반응과 반응 사이 최소 간격(초).")]
        public float listenCooldown = 1.5f;
        [Tooltip("같은 단어에 다시 반응하기까지(초).")]
        public float wordCooldown = 8f;
        [Tooltip("미세 표정이 스치는 시간(초).")]
        public float flashSeconds = 0.32f;

        [Header("입 · 눈 · 고개 (파라미터 이름)")]
        public string mouthParam = "ParamMouthOpenY";
        public string eyeLParam = "ParamEyeLOpen";
        public string eyeRParam = "ParamEyeROpen";
        public string angleXParam = "ParamAngleX";
        public string angleYParam = "ParamAngleY";
        public string angleZParam = "ParamAngleZ";
        public string eyeBallXParam = "ParamEyeBallX";
        public string eyeBallYParam = "ParamEyeBallY";
        [Tooltip("입 벌림 배율.")]
        public float mouthGain = 1f;
        [Tooltip("말 · 문장부호에 따라 고개를 움직이는 정도(1 = 기본).")]
        public float prosodyGain = 1f;
        [Tooltip("듣는 동안 바라보는 방향(눈동자 X, Y). 주인공은 화면 왼쪽 아래.")]
        public Vector2 listenGaze = new Vector2(-0.25f, -0.18f);

        public bool HasLoops
        {
            get { foreach (var l in loops) if (l != null && l.clip != null) return true; return false; }
        }

        public EmotionLoop FindLoop(Live2DEmotion emotion)
        {
            foreach (var l in loops) if (l != null && l.emotion == emotion) return l;
            return null;
        }

        public MotionSlot FindEffect(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var s in effects) if (s != null && !s.disabled && s.Matches(name)) return s;
            return null;
        }

        public CueReaction FindCue(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return null;
            foreach (var c in cueReactions) if (c != null && string.Equals(c.cue, cue, StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }

        /// <summary>대사 줄의 표정 → 감정 루프. 표에 없으면 기본 연결.</summary>
        public Live2DEmotion EmotionFor(ExpressionId expression)
        {
            foreach (var m in emotionMap) if (m != null && m.expression == expression) return m.emotion;
            return DefaultEmotion(expression);
        }

        public static Live2DEmotion DefaultEmotion(ExpressionId e) => e switch
        {
            ExpressionId.Nervous => Live2DEmotion.Flustered,
            ExpressionId.Flustered => Live2DEmotion.Flustered,
            ExpressionId.Smile => Live2DEmotion.Friendly,
            ExpressionId.Surprised => Live2DEmotion.Surprised,
            ExpressionId.Thinking => Live2DEmotion.Suspicious,
            ExpressionId.Sly => Live2DEmotion.Suspicious,
            ExpressionId.Fearful => Live2DEmotion.Fear,
            ExpressionId.Angry => Live2DEmotion.Stern,
            ExpressionId.Sad => Live2DEmotion.Hurt,
            _ => Live2DEmotion.Neutral
        };

        public MotionSlot FindSlot(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (var s in slots) if (s != null && !s.disabled && s.Matches(name)) return s;
            return null;
        }

        public string SlotForExpression(ExpressionId expression)
        {
            foreach (var e in expressionMotions) if (e != null && e.expression == expression) return e.slot;
            return null;
        }
    }
}
