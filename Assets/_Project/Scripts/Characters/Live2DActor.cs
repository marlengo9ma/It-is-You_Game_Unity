using System;
using System.Collections;
using System.Collections.Generic;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using ItIsYou.UI;
using UnityEngine;

namespace ItIsYou.Characters
{
    /// <summary>
    /// Live2D 모델 한 명의 연기를 맡는다 (모델 프리팹의 맨 위에 붙는다).
    ///
    /// 2026-11-30 — 네 층으로 겹쳐 움직인다. 층마다 맡는 파라미터가 달라 섞이거나 겹쳐도 깨지지 않는다.
    /// · 층 0 감정 루프: 대사 줄의 표정 → 감정(기본 · 당황 · 친근 · 놀람 · 의심 · 공포 · 정색 · 서운함). 그 인물의 다음 대사까지 유지.
    /// · 층 1 액팅: 대사 줄의 연출 이름 · 듣는 반응. 한 번 재생 후 루프로 돌아온다.
    /// · 층 2 미세 표정(다른 감정이 0.3초 스쳤다가 사라짐) · 모델 안의 이펙트(땀 등, 선택). 물음표 · 느낌표 · 짜증 말풍선은 모델 밖 그림(GIF)으로 따로.
    /// · 입 · 눈 · 고개는 <see cref="Live2DLiveFace"/> 가 코드로 — 립싱크, 자동 깜빡임, 문장부호에 따른 고개, 듣는 동안의 시선.
    /// 모션 표에 감정 루프가 하나도 없으면 예전처럼 기본(idle) 모션을 차례로 되풀이한다.
    ///
    /// 듣는 동안의 반응: 주인공 대사에 단어 사전의 단어가 찍히면, 고른 선택지의 성향, 주인공 손의 동작(<see cref="HandsView"/>)에
    /// 모션 표가 정한 반응을 한다. 심문 중 이 인물이 상대일 때만.
    ///
    /// Live2D Cubism SDK 가 있을 때만 동작한다(LIVE2D_CUBISM).
    /// </summary>
    [AddComponentMenu("It is You/Live2D Actor")]
    [DisallowMultipleComponent]
    public class Live2DActor : MonoBehaviour
    {
        [SerializeField] private string characterId = "SEPI";
        [Tooltip("이 인물의 대사 줄 화자. 그 줄에서 감정 · 모션을 고른다.")]
        [SerializeField] private SpeakerId speaker = SpeakerId.Assistant;
        [SerializeField] private Live2DMotionSet motions;
        [Tooltip("대사창 — 비워 두면 씬에서 찾는다.")]
        [SerializeField] private DialoguePresenter dialogue;
        [Tooltip("심문 진행 — 비워 두면 씬에서 찾는다. 듣는 반응은 이 인물이 심문 상대일 때만.")]
        [SerializeField] private InterrogationController interrogation;

        [Tooltip("같은 모션이 이 시간(초) 안에 두 번 불리면 한 번만 재생한다.")]
        [SerializeField] private float duplicateWindow = 0.3f;

        [Tooltip("처음 움직이기 시작할 때까지 기다리는 시간(초) — 최소 · 최대 사이에서 고른다. " +
                 "두 인물이 함께 나올 때 움직임이 똑같이 맞물리지 않게 한쪽을 늦춘다 (2026-12-16, 고양이 2~3초).")]
        [SerializeField] private Vector2 startDelaySeconds = Vector2.zero;
        private float _startAt = -1f;

        private const int LoopLayer = 0, ActLayer = 1, FxLayer = 2, OverlayLayer = 3;

        private int _idleIndex = -1;
        private float _retryAt;
        private string _lastName;
        private float _lastTime = -10f;
        private Live2DLiveFace _face;
        private bool _ownLine, _hearing;
        private char _prevChar;
        private readonly System.Text.StringBuilder _heard = new System.Text.StringBuilder();
        private readonly Dictionary<string, float> _wordTime = new Dictionary<string, float>();
        private float _lastReact = -10f;
        private readonly List<(float at, Action act)> _scheduled = new List<(float, Action)>();
        private float _flashEnd = -1f;
        private float _fxWeight = 1f, _fxWeightTarget = 1f;
        private Coroutine _speaking;
        private float _lastTilt = -100f;
        private bool _tiltedThisLine;

        public string CharacterId => characterId;
        public Live2DMotionSet Motions => motions;
        public Live2DEmotion Emotion { get; private set; } = Live2DEmotion.Neutral;

        /// <summary>지금 재생 중인 특수 모션 이름(없으면 null) — 확인용.</summary>
        public string CurrentSpecial { get; private set; }

        /// <summary>마지막으로 일어난 듣는 반응 — 확인용 (어떤 신호에 무엇을 했나).</summary>
        public string LastReaction { get; private set; }

        private bool UsesLoops => motions != null && motions.HasLoops;

        /// <summary>심문 중이고 이 인물이 상대인가.</summary>
        public bool OnStage => interrogation != null && interrogation.StagedSuspectId == characterId;

        private void Awake()
        {
            if (dialogue == null) dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (interrogation == null) interrogation = FindFirstObjectByType<InterrogationController>(FindObjectsInactive.Include);
            _face = GetComponent<Live2DLiveFace>();
            if (_face == null) _face = gameObject.AddComponent<Live2DLiveFace>();
            if (motions != null)
            {
                _face.mouthId = motions.mouthParam; _face.eyeLId = motions.eyeLParam; _face.eyeRId = motions.eyeRParam;
                _face.angleXId = motions.angleXParam; _face.angleYId = motions.angleYParam; _face.angleZId = motions.angleZParam;
                _face.eyeBallXId = motions.eyeBallXParam; _face.eyeBallYId = motions.eyeBallYParam;
                _face.mouthGain = motions.mouthGain;
                _face.motions = motions;   // 깜빡임 모션 (2026-12-01)
            }
            if (dialogue != null)
            {
                dialogue.LineStarted += OnLine;
                dialogue.LineCompleted += OnLineDone;
                dialogue.CharacterRevealed += OnChar;
                dialogue.FastForwardChanged += OnFastForward;
            }
            if (interrogation != null) interrogation.ChoicePicked += OnTone;
            HandsView.ActionPlayed += OnHand;
            InitController();
        }

        private void OnDestroy()
        {
            if (dialogue != null)
            {
                dialogue.LineStarted -= OnLine;
                dialogue.LineCompleted -= OnLineDone;
                dialogue.CharacterRevealed -= OnChar;
                dialogue.FastForwardChanged -= OnFastForward;
            }
            if (interrogation != null) interrogation.ChoicePicked -= OnTone;
            HandsView.ActionPlayed -= OnHand;
        }

        private void OnFastForward(float rate) { if (_face != null) _face.speed = rate; }

        private void Update()
        {
            var now = Time.unscaledTime;
            for (int i = _scheduled.Count - 1; i >= 0; i--)
            {
                if (now < _scheduled[i].at) continue;
                var a = _scheduled[i].act;
                _scheduled.RemoveAt(i);
                a?.Invoke();
            }
            if (_flashEnd > 0f && now >= _flashEnd) { _flashEnd = -1f; _fxWeightTarget = 0f; }
            if (_startAt > 0f && now < _startAt) return;   // 아직 움직이기 전
            TickController();
            if (CurrentSpecial == null) _actingPausesBlink = false;
            if (_face != null) _face.blinkPaused = _actingPausesBlink;
        }

        // ================================================================ 감정 · 액팅 · 이펙트

        /// <summary>감정 루프를 바꾼다. 바뀌는 순간 한 번 깜빡여 교차를 가린다.</summary>
        public void SetEmotion(Live2DEmotion emotion, bool force = false)
        {
            if (!force && emotion == Emotion) return;
            Emotion = emotion;
            if (motions == null) return;
            var loop = motions.FindLoop(emotion);
            if (loop == null || loop.clip == null) loop = motions.FindLoop(Live2DEmotion.Neutral);
            if (_face != null)
            {
                _face.Blink();
                _face.mouthBase = loop != null ? loop.mouthBase : 0f;
                _face.blinkEvery = loop != null && loop.blinkEvery > 0f ? loop.blinkEvery : 4f;
            }
            if (UsesLoops && loop != null && loop.clip != null) PlayLoop(loop.clip, loop.speed <= 0f ? 1f : loop.speed);
        }

        /// <summary>특수 모션(액팅) 또는 이펙트를 이름으로 재생한다. 쉼표로 여러 개. 없는 이름이면 false.</summary>
        public bool Play(string motionNames)
        {
            if (motions == null || string.IsNullOrEmpty(motionNames)) return false;
            var any = false;
            foreach (var raw in motionNames.Split(','))
            {
                var name = raw.Trim();
                if (name.Length == 0) continue;
                if (name == _lastName && Time.unscaledTime - _lastTime < duplicateWindow) { any = true; continue; }
                // 눈 전용 모션(시선 피하기 · 눈동자 떨림 · 동공 축소) — 몸 모션과 따로 겹쳐진다.
                if (_face != null && _face.PlayEye(name)) { any = true; Remember(name); }
                var slot = motions.FindSlot(name);
                if (slot != null && slot.clip != null && PlayActing(slot)) { any = true; Remember(name); continue; }
                var fx = motions.FindEffect(name);
                if (fx != null && fx.clip != null && PlayEffect(fx)) { any = true; Remember(name); }
            }
            return any;
        }

        private void Remember(string name) { _lastName = name; _lastTime = Time.unscaledTime; }

        /// <summary>지금 재생 중인 액팅이 '깜빡임 멈춤'인가 — 그 동안 자동 깜빡임을 쉰다.</summary>
        private bool _actingPausesBlink;

        /// <summary>지금 한 번 깜빡인다(모션 표의 깜빡임 비율대로) — 미리보기용.</summary>
        public void BlinkNow() { if (_face != null) _face.Blink(); }

        /// <summary>미세 표정 — 다른 감정이 잠깐 스쳤다가 지금 감정으로 돌아온다.</summary>
        public void Flash(Live2DEmotion emotion)
        {
            if (motions == null || !UsesLoops) return;
            var loop = motions.FindLoop(emotion);
            if (loop == null || loop.clip == null) return;
            // 액팅(층 1) 위의 층 2 에서 — 액팅을 끊지 않고 얼굴만 잠깐 덮었다가 사라진다.
            PlayOn(FxLayer, loop.clip, true, loop.speed <= 0f ? 1f : loop.speed);
            _fxWeight = _fxWeightTarget = 1f;
            _flashEnd = Time.unscaledTime + Mathf.Max(0.1f, motions.flashSeconds);
        }

        /// <summary>리액션 순간(수집할 수 있는 리액션) — 표의 reactionSlot + 그 표정의 감정이 스친다.</summary>
        public bool PlayReaction() => motions != null && Play(motions.reactionSlot);

        public bool PlayReaction(ExpressionId expression)
        {
            var played = PlayReaction();
            if (motions != null) Flash(motions.EmotionFor(expression));
            return played;
        }

        /// <summary>표정에 묶인 특수 모션이 있으면 재생한다.</summary>
        public bool PlayForExpression(ExpressionId expression)
            => motions != null && Play(motions.SlotForExpression(expression));

        // ================================================================ 대사

        private void OnLine(DialogueLine line)
        {
            if (line == null) return;
            _face?.EndLineOverlays();   // '그 줄 동안' 눈 덧씌우기는 새 줄에서 걷힌다 (2026-12-03)
            _ownLine = line.Speaker == speaker;
            _hearing = !_ownLine && line.Speaker == SpeakerId.Protagonist && OnStage;
            _heard.Clear();
            _prevChar = '\0';
            _tiltedThisLine = false;
            // 듣는 시선(주인공 손 쪽)은 심문 중 주인공이 말할 때만 — 도입부 · 지문 줄에서는 정면 (2026-12-03).
            if (_face != null) _face.gazeBase = _hearing && motions != null ? motions.listenGaze : Vector2.zero;
            if (!_ownLine) return;

            SetEmotion(motions != null ? motions.EmotionFor(line.Expression) : Live2DEmotion.Neutral);
            PlayOverlayFor(line.Expression);   // 2026-12-16 덧붙임 층 (예: 화날 때 꼬리2)
            if (Time.unscaledTime < _holdActingUntil) return;   // 신호 액팅(쓰담 등)이 아직 재생 중
            if (!string.IsNullOrEmpty(line.AnimationId) && Play(line.AnimationId)) return;
            PlayForExpression(line.Expression);
        }

        private void OnLineDone(DialogueLine line)
        {
            if (line == null) return;
            if (line.Speaker == speaker) { _face?.CloseMouth(); return; }
            // 주인공의 말이 끝나면 작게 끄덕인다 — 듣고 있다는 표시.
            if (line.Speaker == SpeakerId.Protagonist && OnStage && _face != null)
                _face.Impulse(new Vector3(0f, -3.5f * Gain, 0f), 0.28f);
        }

        private float Gain => motions != null ? motions.prosodyGain : 1f;

        private void OnChar(DialogueLine line, char c, float wait)
        {
            if (line == null) return;
            if (line.Speaker == speaker) { Speak(c, wait); return; }
            if (_hearing) Hear(c);
        }

        /// <summary>자기 대사의 글자 — 입을 열고, 문장부호에서 고개를 움직인다.</summary>
        private void Speak(char c, float wait)
        {
            if (_face == null) return;
            var open = MouthFor(c);
            if (open > 0f) _face.PushSyllable(open, wait);
            else _face.CloseMouth();

            var g = Gain;
            switch (c)
            {
                case '?': case '？': QuestionTilt(g); break;
                case '!': case '！': _face.Impulse(new Vector3(0f, 4f * g, 0f), 0.3f); break;
                case '…': _face.Glance(new Vector2(0f, -0.35f), 0.8f); break;
                case '.':
                    if (_prevChar == '.') _face.Glance(new Vector2(0f, -0.35f), 0.8f);   // 말줄임표
                    else _face.Impulse(new Vector3(0f, -2.5f * g, 0f), 0.22f);
                    break;
            }
            _prevChar = c;
        }

        /// <summary>
        /// 물음표 갸웃 — 모션 표의 확률 · 최소 간격을 따르고, 한 대사 줄에서는 많아야 한 번 (2026-12-04).
        /// 갸웃 액팅 칸(tilt)이 있으면 그 모션을, 없거나 다른 액팅이 재생 중이면 코드로 고개를 살짝 기울인다.
        /// </summary>
        private void QuestionTilt(float g)
        {
            if (_face == null) return;
            if (motions == null) { _face.Impulse(new Vector3(0f, 1.5f * g, 6f * g), 0.55f); return; }
            var now = Time.unscaledTime;
            if (_tiltedThisLine || now - _lastTilt < motions.questionTiltCooldown) return;
            if (UnityEngine.Random.value > motions.questionTiltChance) return;
            _tiltedThisLine = true;
            _lastTilt = now;
            var slot = string.IsNullOrEmpty(motions.questionTiltActing) ? null : motions.FindSlot(motions.questionTiltActing);
            if (CurrentSpecial == null && slot != null && slot.clip != null && Play(motions.questionTiltActing)) return;
            _face.Impulse(new Vector3(0f, 1.5f * g, 6f * g), 0.55f);
        }

        /// <summary>한글 모음으로 입을 얼마나 벌릴지. 띄어쓰기 · 문장부호는 0(닫힘).</summary>
        public static float MouthFor(char c)
        {
            if (c >= 0xAC00 && c <= 0xD7A3)
            {
                var jung = ((c - 0xAC00) % 588) / 28;
                switch (jung)
                {
                    case 0: case 2: case 9: return 1f;                 // ㅏ ㅑ ㅘ
                    case 4: case 6: case 14: return 0.85f;             // ㅓ ㅕ ㅝ
                    case 8: case 12: return 0.75f;                     // ㅗ ㅛ
                    case 1: case 3: case 5: case 7: case 10: case 11: case 15: return 0.6f;   // ㅐ ㅒ ㅔ ㅖ ㅙ ㅚ ㅞ
                    case 13: case 16: case 17: return 0.45f;           // ㅜ ㅟ ㅠ
                    default: return 0.35f;                             // ㅡ ㅢ ㅣ
                }
            }
            if (char.IsLetterOrDigit(c)) return 0.6f;
            return 0f;
        }

        /// <summary>주인공의 말 — 단어 사전의 단어가 찍히면 반응한다.</summary>
        private void Hear(char c)
        {
            if (motions == null || motions.listenWords == null) return;
            _heard.Append(c);
            if (_heard.Length > 64) _heard.Remove(0, _heard.Length - 64);
            var heard = _heard.ToString();
            var now = Time.unscaledTime;
            foreach (var w in motions.listenWords)
            {
                if (w == null || string.IsNullOrEmpty(w.word) || !heard.EndsWith(w.word, StringComparison.Ordinal)) continue;
                if (_wordTime.TryGetValue(w.word, out var t) && now - t < motions.wordCooldown) continue;
                if (now - _lastReact < motions.listenCooldown) continue;
                _wordTime[w.word] = now;
                _lastReact = now;
                var word = w;
                Schedule(motions.listenDelay, () => React(word.acting, word.flash, word.flashEmotion, word.effect, "단어 '" + word.word + "'"));
                break;
            }
        }

        private void OnTone(ChoiceTone tone) => Cue("tone:" + tone);

        private void OnHand(string action) => Cue("hand:" + action);

        private void Cue(string cue)
        {
            if (motions == null || !OnStage) return;
            var r = motions.FindCue(cue);
            if (r == null) return;
            _lastReact = Time.unscaledTime;
            Schedule(r.delay, () =>
            {
                React(r.acting, r.flash, r.flashEmotion, r.effect, cue);
                // 2026-12-16 손 · 선택지 신호의 액팅(예: 쓰담)은 끝까지 보이게 — 그 사이 다음 대사의 표정 모션이 끊지 않는다.
                var slot = motions != null && !string.IsNullOrEmpty(r.acting) ? motions.FindSlot(r.acting.Split(',')[0].Trim()) : null;
                if (slot != null && slot.clip != null)
                    _holdActingUntil = Time.unscaledTime + slot.clip.length / (slot.speed <= 0f ? 1f : slot.speed);
            });
        }

        private float _holdActingUntil = -1f;

        private void React(string acting, bool flash, Live2DEmotion flashEmotion, string effect, string why)
        {
            if (!string.IsNullOrEmpty(acting)) Play(acting);
            if (flash) Flash(flashEmotion);
            if (!string.IsNullOrEmpty(effect)) Play(effect);
            LastReaction = why + " → " + (acting ?? "") + (flash ? " · 스침 " + flashEmotion : "") + (string.IsNullOrEmpty(effect) ? "" : " · " + effect);
        }

        private void Schedule(float delay, Action act) => _scheduled.Add((Time.unscaledTime + Mathf.Max(0f, delay), act));

        // ================================================================ 미리보기 (에디터 창)

        /// <summary>미리보기 — 문장을 자기 대사처럼 입으로 말한다(글자 속도 45자/초).</summary>
        public void PreviewSpeak(string text, float charsPerSecond = 45f)
        {
            if (_speaking != null) StopCoroutine(_speaking);
            _speaking = StartCoroutine(SpeakRoutine(text ?? string.Empty, Mathf.Max(5f, charsPerSecond)));
        }

        private IEnumerator SpeakRoutine(string text, float cps)
        {
            _prevChar = '\0';
            _tiltedThisLine = false;
            foreach (var c in text)
            {
                var wait = 1f / cps;
                Speak(c, wait);
                yield return new WaitForSecondsRealtime(wait);
            }
            _face?.CloseMouth();
            _speaking = null;
        }

        /// <summary>미리보기 — 주인공이 이 문장을 말한 것처럼 듣는 반응을 확인한다(심문 중이 아니어도).</summary>
        public void PreviewHear(string text)
        {
            if (motions == null || string.IsNullOrEmpty(text)) return;
            _heard.Clear();
            _lastReact = -10f;
            _wordTime.Clear();
            foreach (var c in text)
            {
                _heard.Append(c);
                var heard = _heard.ToString();
                foreach (var w in motions.listenWords)
                {
                    if (w == null || string.IsNullOrEmpty(w.word) || !heard.EndsWith(w.word, StringComparison.Ordinal)) continue;
                    var word = w;
                    React(word.acting, word.flash, word.flashEmotion, word.effect, "단어 '" + word.word + "'");
                    return;
                }
            }
            LastReaction = "반응할 단어 없음";
        }

        /// <summary>미리보기 — 신호(tone:… / hand:…)에 대한 반응을 바로 해 본다.</summary>
        public void PreviewCue(string cue)
        {
            var r = motions != null ? motions.FindCue(cue) : null;
            if (r == null) { LastReaction = cue + " — 표에 없음"; return; }
            React(r.acting, r.flash, r.flashEmotion, r.effect, cue);
        }

        // ================================================================ Cubism

#if LIVE2D_CUBISM
        private Live2D.Cubism.Framework.Motion.CubismMotionController _controller;

        private void InitController()
        {
            _controller = GetComponentInChildren<Live2D.Cubism.Framework.Motion.CubismMotionController>(true);
            if (_controller == null)
            {
                Debug.LogWarning($"[{name}] CubismMotionController 가 없어 모션이 재생되지 않습니다. 메뉴 It is You › 10 으로 다시 준비하세요.", this);
                return;
            }
            var needLayers = motions != null && motions.HasOverlay ? 4 : 3;   // 덧붙임 층(2026-12-16)이 있으면 하나 더
            if (_controller.LayerCount < needLayers)
            {
                // 층 수는 컨트롤러가 켜질 때 정해진다 — 껐다 켜서 다시 만든다.
                var was = _controller.enabled;
                _controller.enabled = false;
                _controller.LayerCount = needLayers;
                _controller.enabled = was;
            }
        }

        private void Start()
        {
            var delay = Mathf.Max(0f, UnityEngine.Random.Range(Mathf.Min(startDelaySeconds.x, startDelaySeconds.y), Mathf.Max(startDelaySeconds.x, startDelaySeconds.y)));
            if (delay > 0f) { _startAt = Time.unscaledTime + delay; return; }   // 늦게 시작 — 시간이 되면 Update 가 기본 루프를 건다
            SetEmotion(Live2DEmotion.Neutral, force: true);
        }

        private void TickController()
        {
            if (_controller == null || motions == null) return;
            TickOverlay();
            if (_controller.LayerCount > FxLayer)
            {
                _fxWeight = Mathf.MoveTowards(_fxWeight, _fxWeightTarget, Time.unscaledDeltaTime / 0.12f);
                _controller.SetLayerWeight(FxLayer, _fxWeight);
            }

            if (UsesLoops)
            {
                if (!_controller.IsPlayingAnimation(LoopLayer) && Time.unscaledTime >= _retryAt)
                {
                    _retryAt = Time.unscaledTime + 0.5f;
                    SetEmotion(Emotion, force: true);
                }
                if (CurrentSpecial != null && _controller.LayerCount > ActLayer && !_controller.IsPlayingAnimation(ActLayer)) CurrentSpecial = null;
                return;
            }

            // ---- 예전 방식: 기본(idle) 모션을 차례로 ----
            if (_controller.IsPlayingAnimation(LoopLayer)) return;
            if (Time.unscaledTime < _retryAt) return;
            _retryAt = Time.unscaledTime + 0.5f;
            CurrentSpecial = null;
            var list = motions.idleSequence;
            if (list == null || list.Count == 0) return;
            for (int tries = 0; tries < list.Count; tries++)
            {
                _idleIndex = (_idleIndex + 1) % list.Count;
                var clip = list[_idleIndex];
                if (clip == null) continue;
                _controller.PlayAnimation(clip, LoopLayer, Live2D.Cubism.Framework.Motion.CubismMotionPriority.PriorityIdle,
                    isLoop: list.Count == 1, speed: 1f);
                return;
            }
        }

        private void PlayLoop(AnimationClip clip, float speed) => PlayOn(LoopLayer, clip, true, speed);

        /// <summary>덧붙임 층의 반복 모션 — 멈춰 있으면 다시 건다 (2026-12-16).</summary>
        private void TickOverlay()
        {
            if (motions.overlayLoop == null || _controller.LayerCount <= OverlayLayer) return;
            if (_controller.IsPlayingAnimation(OverlayLayer)) return;
            _controller.PlayAnimation(motions.overlayLoop, OverlayLayer, Live2D.Cubism.Framework.Motion.CubismMotionPriority.PriorityIdle,
                isLoop: true, speed: motions.overlayLoopSpeed <= 0f ? 1f : motions.overlayLoopSpeed);
        }

        /// <summary>이 표정에 묶인 덧붙임 모션을 한 번 — 끝나면 TickOverlay 가 반복 모션으로 되돌린다.</summary>
        private void PlayOverlayFor(ExpressionId expression)
        {
            if (_controller == null || motions == null || _controller.LayerCount <= OverlayLayer) return;
            var o = motions.FindOverlay(expression);
            if (o == null) return;
            _controller.PlayAnimation(o.clip, OverlayLayer, Live2D.Cubism.Framework.Motion.CubismMotionPriority.PriorityForce,
                isLoop: false, speed: o.speed <= 0f ? 1f : o.speed);
        }

        private void PlayOn(int layer, AnimationClip clip, bool loop, float speed)
        {
            if (_controller == null || clip == null) return;
            if (layer >= _controller.LayerCount) layer = _controller.LayerCount - 1;
            _controller.PlayAnimation(clip, layer, Live2D.Cubism.Framework.Motion.CubismMotionPriority.PriorityForce, isLoop: loop, speed: speed);
        }

        private bool PlayActing(Live2DMotionSet.MotionSlot slot)
        {
            if (_controller == null || slot == null || slot.clip == null) return false;
            var layer = UsesLoops ? ActLayer : LoopLayer;
            PlayOn(layer, slot.clip, false, slot.speed <= 0f ? 1f : slot.speed);
            CurrentSpecial = slot.id;
            _actingPausesBlink = slot.pauseBlink;
            return true;
        }

        private bool PlayEffect(Live2DMotionSet.MotionSlot slot)
        {
            if (_controller == null || slot == null || slot.clip == null) return false;
            PlayOn(FxLayer, slot.clip, false, slot.speed <= 0f ? 1f : slot.speed);
            _flashEnd = -1f;
            _fxWeight = _fxWeightTarget = 1f;
            return true;
        }
#else
        private void InitController() { }
        private void TickController() { }
        private void PlayOverlayFor(ExpressionId expression) { }
        private void PlayLoop(AnimationClip clip, float speed) { }
        private void PlayOn(int layer, AnimationClip clip, bool loop, float speed) { }
        private bool PlayActing(Live2DMotionSet.MotionSlot slot) => false;
        private bool PlayEffect(Live2DMotionSet.MotionSlot slot) => false;
#endif
    }
}
