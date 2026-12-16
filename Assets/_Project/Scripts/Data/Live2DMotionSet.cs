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

            [Tooltip("이 액팅이 재생되는 동안 자동 눈 깜빡임을 멈춘다 — 액팅 안에 눈 연기(크게 뜸 · 질끈 감음)가 있을 때 켠다. 따로 '안 깜빡이는' 모션을 만들 필요는 없다.")]
            public bool pauseBlink;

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

        // ================================================================ 2026-12-03 — 눈(눈동자 · 동공) 전용 모션

        [Serializable]
        public class EyeMotion
        {
            [Tooltip("이름. 대사 줄의 연출 이름이나 반응의 액팅 · 이펙트 칸에 이 이름을 적으면 재생된다. 쉼표로 여러 개를 함께 적으면 겹쳐진다. 예: shock,tremble,pupil_shrink")]
            public string id;
            [Tooltip("메모 — 어떤 모션인지.")]
            public string note;
            [Tooltip("모션 클립 (.motion3.json 을 가져와 만든 .anim). 눈동자 · 동공 파라미터만 키를 넣는다.")]
            public AnimationClip clip;
            [Tooltip("재생 속도.")]
            public float speed = 1f;
            [Tooltip("다른 이름으로도 부를 수 있게.")]
            public List<string> aliases = new List<string>();
            [Tooltip("(덧씌우기 전용) 몇 초 동안 반복할까. 0 이면 그 대사 줄 동안 반복하다가 다음 줄이 시작되면 사라진다.")]
            public float holdSeconds = 0f;

            [Tooltip("클립에서 읽어 둔 곡선 — 클립을 넣으면 저절로 채워진다. 손대지 않는다.")]
            public List<BakedCurve> baked = new List<BakedCurve>();
            [Tooltip("클립 길이(초) — 저절로 채워진다.")]
            public float length;

            public EyeMotion() { }
            public EyeMotion(string id, string note, params string[] aliases)
            {
                this.id = id;
                this.note = note;
                if (aliases != null) this.aliases.AddRange(aliases);
            }

            public bool Usable => clip != null && baked != null && baked.Count > 0 && length > 0f;

            public bool Matches(string name)
            {
                if (string.IsNullOrEmpty(name)) return false;
                if (string.Equals(id, name, StringComparison.OrdinalIgnoreCase)) return true;
                if (aliases == null) return false;
                foreach (var a in aliases) if (string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }

        [Header("눈 — 눈동자 · 동공 전용 모션 (2026-12-03)")]
        [Tooltip("눈 기본 루프. 몸 루프와 따로 늘 돌아간다 — 하나가 끝나면 다음 것을 고른다(기본 → 기본2 …). 하나라도 채워지면 코드 시선(듣는 시선 · 미세 떨림)은 꺼진다.")]
        public List<EyeMotion> eyeLoops = new List<EyeMotion>
        {
            new EyeMotion("기본", "눈 기본 루프"),
            new EyeMotion("기본2", "눈 기본 루프 2"),
        };
        [Tooltip("켜면 눈 기본 루프를 무작위로(같은 것이 연달아 나오지 않게), 끄면 순서대로 고른다.")]
        public bool eyeLoopRandom = true;

        [Tooltip("한 번 하는 눈 액팅 — 재생되는 동안 눈 기본 루프는 잠시 물러난다.")]
        public List<EyeMotion> eyeActings = new List<EyeMotion>
        {
            new EyeMotion("lookaway_up", "시선을 위로 피하기"),
            new EyeMotion("lookaway_side", "시선을 옆으로 피하기", "lookaway"),
        };

        [Tooltip("덧씌우기 — 지금 재생 중인 다른 모션(몸 루프 · 액팅 · 눈 루프) 위에 더해진다. 여러 개를 함께 켤 수 있다. 그 대사 줄 동안 반복(또는 '유지 시간'초).")]
        public List<EyeMotion> eyeOverlays = new List<EyeMotion>
        {
            new EyeMotion("tremble", "눈동자 떨림"),
            new EyeMotion("pupil_shrink", "동공 축소", "pupil"),
        };

        [Tooltip("코드 시선(심문 중 듣는 시선 · 눈동자 미세 떨림 · 말줄임표 시선)을 쓸까. 눈 기본 루프가 하나라도 있으면 이 값과 상관없이 꺼진다.")]
        public bool useCodeGaze = true;
        [Tooltip("눈 모션이 들어오고 빠질 때 섞이는 시간(초).")]
        public float eyeFadeSeconds = 0.15f;

        public bool HasEyeLoops
        {
            get { if (eyeLoops != null) foreach (var e in eyeLoops) if (e != null && e.Usable) return true; return false; }
        }

        public EyeMotion FindEyeActing(string name)
        {
            if (string.IsNullOrEmpty(name) || eyeActings == null) return null;
            foreach (var e in eyeActings) if (e != null && e.Usable && e.Matches(name)) return e;
            return null;
        }

        public EyeMotion FindEyeOverlay(string name)
        {
            if (string.IsNullOrEmpty(name) || eyeOverlays == null) return null;
            foreach (var e in eyeOverlays) if (e != null && e.Usable && e.Matches(name)) return e;
            return null;
        }

        /// <summary>다음 눈 기본 루프. 무작위면 바로 앞 것은 피한다(하나뿐이면 그것).</summary>
        public EyeMotion PickEyeLoop(EyeMotion last, ref int index)
        {
            if (eyeLoops == null) return null;
            var usable = new List<EyeMotion>();
            foreach (var e in eyeLoops) if (e != null && e.Usable) usable.Add(e);
            if (usable.Count == 0) return null;
            if (usable.Count == 1) return usable[0];
            if (eyeLoopRandom)
            {
                var pool = usable.FindAll(e => !ReferenceEquals(e, last));
                return pool[UnityEngine.Random.Range(0, pool.Count)];
            }
            index = (index + 1) % usable.Count;
            return usable[index];
        }

        // ================================================================ 2026-12-01 — 눈 깜빡임 모션

        [Serializable]
        public class BakedCurve
        {
            public string param;
            public AnimationCurve curve;
        }

        [Serializable]
        public class BlinkMotion
        {
            [Tooltip("이름 — 확인용. 예: BlinkA (한 번), BlinkB (빠르게 두 번)")]
            public string name;
            [Tooltip("깜빡임 모션 클립 (.motion3.json 을 가져와 만든 .anim). 눈꺼풀 · 눈썹 등 깜빡임에 쓰는 파라미터만 키를 넣는다.")]
            public AnimationClip clip;
            [Tooltip("나올 비율. 예: BlinkA 70 · BlinkB 30 → 70% · 30%.")]
            [Min(0f)] public float weight = 1f;
            [Tooltip("켜면 이 깜빡임은 연달아 두 번 나오지 않는다(바로 앞이 이것이면 다른 것을 고른다).")]
            public bool noRepeat;

            [Tooltip("클립에서 읽어 둔 곡선 — 클립을 넣으면 저절로 채워진다. 손대지 않는다.")]
            public List<BakedCurve> baked = new List<BakedCurve>();
            [Tooltip("클립 길이(초) — 저절로 채워진다.")]
            public float length;

            public bool Usable => clip != null && weight > 0f && baked != null && baked.Count > 0 && length > 0f;
        }

        [Header("눈 깜빡임 모션 (2026-12-01)")]
        [Tooltip("자동 깜빡임 때 이 중 하나를 비율대로 골라 재생한다. 비어 있으면 코드 깜빡임(눈만 감았다 뜸). 언제 깜빡일지는 감정 루프의 '깜빡임 간격'이 정한다.\n" +
                 "눈 뜸 파라미터는 지금 표정의 눈 크기에 곱해지고(반쯤 감은 눈이면 그 상태에서 깜빡), 나머지 파라미터는 첫 프레임과의 차이만 더해진다.")]
        public List<BlinkMotion> blinks = new List<BlinkMotion>();

        /// <summary>다음 깜빡임을 비율대로 고른다. last 가 '연달아 금지'면 그것은 뺀다. 쓸 것이 없으면 null.</summary>
        public BlinkMotion PickBlink(BlinkMotion last)
        {
            if (blinks == null) return null;
            float total = 0f;
            foreach (var b in blinks) if (Allowed(b, last)) total += b.weight;
            if (total <= 0f)
            {
                // 금지 때문에 고를 것이 없으면(목록에 그것 하나뿐) 그래도 쓴다.
                foreach (var b in blinks) if (b != null && b.Usable) return b;
                return null;
            }
            var r = UnityEngine.Random.value * total;
            foreach (var b in blinks)
            {
                if (!Allowed(b, last)) continue;
                r -= b.weight;
                if (r <= 0f) return b;
            }
            foreach (var b in blinks) if (Allowed(b, last)) return b;
            return null;
        }

        private static bool Allowed(BlinkMotion b, BlinkMotion last)
            => b != null && b.Usable && !(b.noRepeat && ReferenceEquals(b, last));

        public bool HasBlinks
        {
            get { if (blinks != null) foreach (var b in blinks) if (b != null && b.Usable) return true; return false; }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var a = BakeBlinks();
            var b = BakeEyes();
            if (a || b) UnityEditor.EditorApplication.delayCall += () => { if (this != null) UnityEditor.EditorUtility.SetDirty(this); };
        }

        /// <summary>눈 모션(루프 · 액팅 · 덧씌우기)의 곡선을 읽어 둔다.</summary>
        public bool BakeEyes()
        {
            var changed = false;
            foreach (var list in new[] { eyeLoops, eyeActings, eyeOverlays })
            {
                if (list == null) continue;
                foreach (var e in list)
                {
                    if (e == null) continue;
                    if (BakeClip(e.clip, ref e.baked, ref e.length)) changed = true;
                }
            }
            return changed;
        }

        /// <summary>클립의 파라미터 곡선을 읽어 baked 에 넣는다. 바뀌었으면 true.</summary>
        private static bool BakeClip(AnimationClip clip, ref List<BakedCurve> baked, ref float length)
        {
            if (clip == null)
            {
                if (baked != null && baked.Count > 0) { baked.Clear(); length = 0f; return true; }
                return false;
            }
            var list = new List<BakedCurve>();
            foreach (var binding in UnityEditor.AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.propertyName != "Value" || string.IsNullOrEmpty(binding.path)) continue;
                var slash = binding.path.LastIndexOf('/');
                var id = slash >= 0 ? binding.path.Substring(slash + 1) : binding.path;
                var curve = UnityEditor.AnimationUtility.GetEditorCurve(clip, binding);
                if (curve != null) list.Add(new BakedCurve { param = id, curve = curve });
            }
            var len = clip.length;
            var same = baked != null && baked.Count == list.Count && Mathf.Approximately(length, len);
            if (same) for (int i = 0; i < list.Count; i++) if (baked[i].param != list[i].param || baked[i].curve == null || baked[i].curve.length != list[i].curve.length) { same = false; break; }
            if (same) return false;
            baked = list;
            length = len;
            return true;
        }

        /// <summary>깜빡임 클립의 곡선을 읽어 둔다 — 실행 중에는 클립에서 곡선을 꺼낼 수 없어서(에디터 전용 기능) 미리 저장한다.</summary>
        public bool BakeBlinks()
        {
            if (blinks == null) return false;
            var changed = false;
            foreach (var b in blinks)
            {
                if (b == null) continue;
                if (BakeClip(b.clip, ref b.baked, ref b.length))
                {
                    if (string.IsNullOrEmpty(b.name) && b.clip != null) b.name = b.clip.name;
                    changed = true;
                }
            }
            return changed;
        }
#endif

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

        // ================================================================ 2026-12-16 — 덧붙임 층 (예: 고양이 꼬리)

        [Serializable]
        public class OverlayOnce
        {
            [Tooltip("이 표정의 대사 줄에서.")]
            public ExpressionId expression;
            [Tooltip("덧붙임 층에서 한 번 재생할 모션. 끝나면 반복 모션으로 돌아온다.")]
            public AnimationClip clip;
            public float speed = 1f;
            public string note;
        }

        [Header("덧붙임 층 (2026-12-16) — 몸 모션과 따로 겹쳐 도는 모션 (예: 고양이 꼬리)")]
        [Tooltip("늘 반복하는 모션. 몸 모션 위에 겹쳐진다(같은 파라미터는 이쪽이 이긴다). 비우면 덧붙임 층을 쓰지 않는다.")]
        public AnimationClip overlayLoop;
        public float overlayLoopSpeed = 1f;
        [Tooltip("표정마다 덧붙임 층에 한 번 재생할 모션 — 예: 화남 → 꼬리2. 끝나면 반복 모션으로 돌아온다.")]
        public List<OverlayOnce> overlayOnExpression = new List<OverlayOnce>();

        public bool HasOverlay => overlayLoop != null || (overlayOnExpression != null && overlayOnExpression.Count > 0);

        public OverlayOnce FindOverlay(ExpressionId expression)
        {
            if (overlayOnExpression == null) return null;
            foreach (var o in overlayOnExpression) if (o != null && o.clip != null && o.expression == expression) return o;
            return null;
        }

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

        [Header("물음표 갸웃 (2026-12-04)")]
        [Tooltip("자기 대사에 물음표(?)가 찍힐 때 고개를 갸웃할 확률(0~1). 0 이면 갸웃하지 않는다. 한 대사 줄에서는 많아야 한 번.")]
        [Range(0f, 1f)] public float questionTiltChance = 0.3f;
        [Tooltip("한 번 갸웃한 뒤 다시 갸웃하기까지 최소 시간(초).")]
        public float questionTiltCooldown = 12f;
        [Tooltip("갸웃할 때 재생할 액팅 칸 이름(예: tilt). 칸이 비었거나 다른 액팅이 재생 중이면 코드가 고개를 살짝 기울인다.")]
        public string questionTiltActing = "tilt";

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
