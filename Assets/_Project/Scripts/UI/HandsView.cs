using System;
using System.Collections;
using System.Collections.Generic;
using ItIsYou.Characters;
using ItIsYou.Clues;
using ItIsYou.Core;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 심문 화면 왼쪽 아래의 주인공 손 (2026-11-30). 수첩 대사창 뒤에 있어 대사창 너머로 비쳐 보인다.
    /// 소매와 손까지만 — 늘 나와 있고, 상황에 따라 그림을 바꾼다. 그림이 없으면 '손 (임시)' 판이 대신 나온다.
    ///
    /// 평소 상태
    /// · 수첩을 든 손(hold) — 숨 쉬듯 아주 조금 오르내린다.
    /// · 주인공이 말할 때(gesture) — 가벼운 손짓.
    /// · 선택지를 기다릴 때(tap) — 책상을 손끝으로 두드린다. 오래 고민하면(시간 제한 절반 이후) 빨라지고, 한 번 'tap' 신호를 낸다.
    ///
    /// 한 번 하는 동작 — 대사 줄의 '연출 이름'에 적거나, 저절로
    /// · memo — 단서를 얻으면 저절로 수첩에 적는다.
    /// · present — 증거 선택지를 고르면 저절로 내민다.
    /// · slam — (선택) 책상을 내려친다. 연출 이름 slam.
    /// · pet_cat — 고양이 쪽으로 뻗다가 사라지고, 고양이가 'pet' 연기를 한 뒤 손이 돌아온다. 연출 이름 pet_cat.
    ///
    /// 동작마다 <see cref="ActionPlayed"/> 신호를 낸다 — 심문 상대의 Live2D 가 모션 표(hand:이름)대로 반응한다.
    /// </summary>
    [AddComponentMenu("It is You/Hands View")]
    public class HandsView : MonoBehaviour
    {
        /// <summary>손 동작이 일어났다 — "slam" · "tap" · "memo" · "present" · "pet_cat" · "gesture".</summary>
        public static event Action<string> ActionPlayed;

        [Header("연결")]
        [Tooltip("움직이는 손 (그림 칸).")]
        [SerializeField] private RectTransform hand;
        [SerializeField] private Image image;
        [SerializeField] private CanvasGroup group;
        [Tooltip("그림이 없을 때 보이는 '손 (임시)' 글자.")]
        [SerializeField] private TMP_Text placeholderLabel;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private InterrogationController interrogation;
        [SerializeField] private GameFlowController flow;
        [Tooltip("쓰다듬을 고양이 자리 — 손이 이쪽으로 뻗는다.")]
        [SerializeField] private RectTransform catTarget;
        [Tooltip("고양이의 캐릭터 뷰 — 'pet' 연기를 시킨다 (지금은 임시 판, 나중에 고양이 Live2D).")]
        [SerializeField] private MonoBehaviour catView;

        [Header("그림 (아트 세트 '주인공 손'에서 채워진다)")]
        [SerializeField] private Sprite holdSprite;
        [SerializeField] private List<Sprite> gestureSprites = new List<Sprite>();
        [SerializeField] private List<Sprite> tapSprites = new List<Sprite>();
        [SerializeField] private Sprite memoSprite;
        [SerializeField] private Sprite presentSprite;
        [SerializeField] private List<Sprite> slamSprites = new List<Sprite>();
        [SerializeField] private Sprite reachSprite;

        [Header("평소")]
        [Tooltip("숨 쉬듯 오르내리는 크기(픽셀)와 한 번 오르내리는 시간(초).")]
        [SerializeField] private float bobPixels = 3f;
        [SerializeField] private float bobSeconds = 3.2f;
        [Tooltip("손짓 그림을 바꾸는 간격(초).")]
        [SerializeField] private float gestureInterval = 0.7f;
        [Tooltip("두드리는 간격(초) — 평소 / 오래 고민할 때.")]
        [SerializeField] private float tapInterval = 0.5f;
        [SerializeField] private float tapFastInterval = 0.24f;
        [Tooltip("시간 제한의 이만큼이 지나면 빨리 두드린다(0~1).")]
        [Range(0f, 1f)] [SerializeField] private float tapFastAt = 0.5f;

        [Header("동작")]
        [SerializeField] private float memoSeconds = 1.4f;
        [SerializeField] private float presentSeconds = 1.1f;
        [Tooltip("내밀 때 움직이는 거리(픽셀).")]
        [SerializeField] private Vector2 presentOffset = new Vector2(60f, 50f);
        [SerializeField] private float slamSeconds = 0.55f;
        [Tooltip("쓰다듬으러 뻗는 시간(초)과 고양이까지 가는 비율(0~1) — 이만큼 가다가 사라진다.")]
        [SerializeField] private float reachSeconds = 0.5f;
        [Range(0f, 1f)] [SerializeField] private float reachDistance = 0.35f;
        [SerializeField] private float fadeSeconds = 0.18f;
        [Tooltip("고양이가 쓰다듬음을 받는 시간(초) — 2~4초.")]
        [Range(1f, 6f)] [SerializeField] private float petSeconds = 2.6f;
        [Tooltip("고양이에게 시킬 연기 이름 (고양이 모션 표의 칸 이름).")]
        [SerializeField] private string petAnimation = StageAnimation.Pet;

        [Header("부드럽게 (2026-12-04 제작자)")]
        [Tooltip("그림이 바뀔 때(수첩 ↔ 손짓 등) 앞 그림이 스르르 사라지고 새 그림이 나타나는 시간(초). 0 이면 바로 바뀐다.")]
        [SerializeField] private float crossfadeSeconds = 0.28f;
        [Tooltip("주인공 대사마다 손짓 그림으로 바뀔 확률 (0~1). 0.4 = 10줄 중 4줄쯤.")]
        [Range(0f, 1f)] [SerializeField] private float gestureChance = 0.4f;
        [Tooltip("평소 · 손짓 자리로 옮겨 갈 때의 부드러움 — 클수록 빨리 따라간다.")]
        [SerializeField] private float followSharpness = 9f;

        private Image _ghost;          // 바뀌기 전 그림 — 위에 겹쳐 두고 서서히 사라진다
        private float _fade = -1f;     // 전환 진행도 0~1 (-1 = 전환 없음)

        private Vector2 _home;
        private bool _homeKnown;
        private Coroutine _action;
        private bool _speaking;
        private float _frameTimer;
        private int _frame;
        private bool _tapSignalled;

        /// <summary>지금 상태 — 확인용 (hold · gesture · tap · memo · present · slam · pet_cat).</summary>
        public string State { get; private set; } = "hold";

        private static readonly HashSet<string> Actions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            StageAnimation.Slam, StageAnimation.PetCat, StageAnimation.Memo, StageAnimation.Present, "gesture", "tap"
        };

        /// <summary>대사 줄의 연출 이름이 손 동작인가.</summary>
        public static bool IsHandAction(string name) => !string.IsNullOrEmpty(name) && Actions.Contains(name.Trim());

        private void Awake()
        {
            if (dialogue == null) dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (interrogation == null) interrogation = FindFirstObjectByType<InterrogationController>(FindObjectsInactive.Include);
            if (flow == null) flow = FindFirstObjectByType<GameFlowController>(FindObjectsInactive.Include);
            if (dialogue != null) { dialogue.LineStarted += OnLine; dialogue.LineCompleted += OnLineDone; }
            if (interrogation != null) interrogation.ChoicePicked += OnChoice;
            if (flow != null) flow.ClueCollected += OnClue;
            EnsureGhost();
        }

        private void EnsureGhost()
        {
            if (_ghost != null || image == null) return;
            var go = new GameObject("HandFade", typeof(RectTransform));
            go.transform.SetParent(image.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            _ghost = go.AddComponent<Image>();
            _ghost.raycastTarget = false;
            _ghost.enabled = false;
        }

        private void LateUpdate()
        {
            if (_fade < 0f || image == null) return;
            _fade += Time.unscaledDeltaTime / Mathf.Max(0.01f, crossfadeSeconds);
            var k = Mathf.Clamp01(_fade);
            var e = k * k * (3f - 2f * k);
            if (image.sprite != null) image.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, e));
            if (_ghost != null) _ghost.color = new Color(1f, 1f, 1f, 1f - e);
            if (k >= 1f)
            {
                _fade = -1f;
                if (_ghost != null) _ghost.enabled = false;
                if (image.sprite != null) image.color = Color.white;
            }
        }

        /// <summary>앞 그림을 위에 겹쳐 두고 서서히 지운다 — 새 그림은 그 아래에서 나타난다.</summary>
        private void BeginCrossfade(Sprite from)
        {
            if (crossfadeSeconds <= 0f || from == null || !isActiveAndEnabled) return;
            EnsureGhost();
            if (_ghost == null) return;
            _ghost.sprite = from;
            _ghost.preserveAspect = image.preserveAspect;
            _ghost.color = Color.white;
            _ghost.enabled = true;
            _fade = 0f;
        }

        /// <summary>손 자리를 목표로 부드럽게 옮긴다.</summary>
        private void SmoothTo(Vector2 target)
        {
            if (hand == null) return;
            var k = 1f - Mathf.Exp(-Mathf.Max(0.1f, followSharpness) * Time.unscaledDeltaTime);
            hand.anchoredPosition = Vector2.Lerp(hand.anchoredPosition, target, k);
        }

        private void OnDestroy()
        {
            if (dialogue != null) { dialogue.LineStarted -= OnLine; dialogue.LineCompleted -= OnLineDone; }
            if (interrogation != null) interrogation.ChoicePicked -= OnChoice;
            if (flow != null) flow.ClueCollected -= OnClue;
        }

        private void OnEnable()
        {
            RememberHome();
            ResetPose();
        }

        private void OnDisable()
        {
            if (_action != null) { StopCoroutine(_action); _action = null; }
            ResetPose();
        }

        private void RememberHome()
        {
            if (_homeKnown || hand == null) return;
            _home = hand.anchoredPosition;
            _homeKnown = true;
        }

        private void ResetPose()
        {
            if (hand != null && _homeKnown) { hand.anchoredPosition = _home; hand.localRotation = Quaternion.identity; }
            if (group != null) group.alpha = 1f;
            _speaking = false;
            State = "hold";
            Show(holdSprite);
        }

        // ------------------------------------------------------------ 신호

        private void OnLine(DialogueLine line)
        {
            if (line == null) return;
            // 2026-12-04 제작자: 주인공이 말할 때마다가 아니라 확률(기본 40%)로 손짓 그림이 된다.
            _speaking = line.Speaker == SpeakerId.Protagonist && UnityEngine.Random.value < gestureChance;
            if (string.IsNullOrEmpty(line.AnimationId)) return;
            foreach (var raw in line.AnimationId.Split(','))
            {
                var name = raw.Trim();
                if (IsHandAction(name)) { Play(name); break; }
            }
        }

        private void OnLineDone(DialogueLine line) { if (line != null && line.Speaker == SpeakerId.Protagonist) _speaking = false; }

        private void OnChoice(ChoiceTone tone)
        {
            _tapSignalled = false;
            if (tone == ChoiceTone.Evidence) Play(StageAnimation.Present);
        }

        private void OnClue(ClueDefinition clue) => Play(StageAnimation.Memo);

        // ------------------------------------------------------------ 동작

        /// <summary>손 동작을 한다. 화면이 꺼져 있으면(심문이 아니면) 하지 않는다.</summary>
        public bool Play(string action)
        {
            if (!isActiveAndEnabled || string.IsNullOrEmpty(action)) return false;
            RememberHome();
            IEnumerator routine;
            switch (action.Trim().ToLowerInvariant())
            {
                case StageAnimation.Memo: routine = Hold(StageAnimation.Memo, memoSprite, memoSeconds, Vector2.zero, wiggle: true); break;
                case StageAnimation.Present: routine = Hold(StageAnimation.Present, presentSprite, presentSeconds, presentOffset, wiggle: false); break;
                case StageAnimation.Slam: routine = Slam(); break;
                case StageAnimation.PetCat: routine = PetCat(); break;
                case "gesture": routine = Hold("gesture", gestureSprites.Count > 0 ? gestureSprites[0] : holdSprite, gestureInterval * 2f, Vector2.zero, wiggle: true); break;
                case "tap": ActionPlayed?.Invoke("tap"); return true;
                default: return false;
            }
            if (_action != null) StopCoroutine(_action);
            ResetPose();
            _action = StartCoroutine(Run(routine));
            return true;
        }

        private IEnumerator Run(IEnumerator routine)
        {
            yield return routine;
            ResetPose();
            _action = null;
        }

        private IEnumerator Hold(string state, Sprite sprite, float seconds, Vector2 offset, bool wiggle)
        {
            State = state;
            Show(sprite != null ? sprite : holdSprite);
            ActionPlayed?.Invoke(state);
            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((seconds - t) / 0.22f);   // 나갔다가 돌아온다
                var p = _home + offset * k;
                if (wiggle) p += new Vector2(Mathf.Sin(t * 18f) * 2.5f, Mathf.Abs(Mathf.Sin(t * 9f)) * 2f) * k;
                if (hand != null) hand.anchoredPosition = p;
                yield return null;
            }
        }

        private IEnumerator Slam()
        {
            State = StageAnimation.Slam;
            var frames = slamSprites.Count > 0 ? slamSprites : null;
            Show(frames != null ? frames[0] : holdSprite);
            // 들었다가 —
            var t = 0f;
            while (t < 0.12f) { t += Time.unscaledDeltaTime; Move(new Vector2(0f, 26f * (t / 0.12f))); yield return null; }
            // 내려친다
            if (frames != null) Show(frames[Mathf.Min(1, frames.Count - 1)]);
            Move(new Vector2(0f, -14f));
            ActionPlayed?.Invoke(StageAnimation.Slam);
            t = 0f;
            while (t < slamSeconds)
            {
                t += Time.unscaledDeltaTime;
                var shake = Mathf.Clamp01(1f - t / 0.25f);
                Move(new Vector2(UnityEngine.Random.Range(-3f, 3f) * shake, -14f * (1f - t / slamSeconds)));
                if (frames != null && frames.Count > 2 && t > slamSeconds * 0.6f) Show(frames[2]);
                yield return null;
            }
        }

        private IEnumerator PetCat()
        {
            State = StageAnimation.PetCat;
            Show(reachSprite != null ? reachSprite : holdSprite);
            var target = _home + (CatOffset() * reachDistance);
            // 고양이 쪽으로 뻗다가 —
            var t = 0f;
            while (t < reachSeconds)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.SmoothStep(0f, 1f, t / reachSeconds);
                if (hand != null) hand.anchoredPosition = Vector2.Lerp(_home, target, k);
                if (group != null) group.alpha = Mathf.Clamp01((reachSeconds - t) / Mathf.Max(0.01f, fadeSeconds));
                yield return null;
            }
            if (group != null) group.alpha = 0f;
            // 사라진 손 대신 고양이 모델 안의 손이 쓰다듬는다.
            if (catView is ICharacterView cv) cv.PlayAnimation(petAnimation);
            ActionPlayed?.Invoke(StageAnimation.PetCat);
            yield return new WaitForSecondsRealtime(petSeconds);
            // 제자리에서 다시 나타난다.
            if (hand != null) hand.anchoredPosition = _home;
            Show(holdSprite);
            t = 0f;
            while (t < fadeSeconds * 1.5f)
            {
                t += Time.unscaledDeltaTime;
                if (group != null) group.alpha = Mathf.Clamp01(t / (fadeSeconds * 1.5f));
                yield return null;
            }
        }

        /// <summary>손 자리에서 고양이 가운데까지 (손 부모 기준 좌표).</summary>
        private Vector2 CatOffset()
        {
            if (catTarget == null || hand == null || hand.parent == null) return new Vector2(500f, 300f);
            var parent = (RectTransform)hand.parent;
            var world = catTarget.TransformPoint(catTarget.rect.center);
            var local = (Vector2)parent.InverseTransformPoint(world);
            var handWorld = hand.TransformPoint(hand.rect.center);
            var handLocal = (Vector2)parent.InverseTransformPoint(handWorld);
            return local - handLocal;
        }

        private void Move(Vector2 offset) { if (hand != null) hand.anchoredPosition = _home + offset; }

        // ------------------------------------------------------------ 평소

        private void Update()
        {
            if (_action != null || hand == null) return;
            RememberHome();
            var now = Time.unscaledTime;

            var waiting = interrogation != null && interrogation.AwaitingChoice && !(dialogue != null && dialogue.IsPlaying);
            if (waiting)
            {
                var progress = interrogation.Session != null ? interrogation.Session.Idle.Progress : 0f;
                var fast = progress >= tapFastAt;
                if (fast && !_tapSignalled) { _tapSignalled = true; ActionPlayed?.Invoke("tap"); }
                State = "tap";
                Step(fast ? tapFastInterval : tapInterval, tapSprites);
                // 두드릴 때 손끝이 톡톡 — 그림이 없어도 보이게 살짝 움직인다.
                var tick = (_frame % 2 == 0) ? 0f : -3f;
                hand.anchoredPosition = _home + new Vector2(0f, tick);
                return;
            }

            if (_speaking)
            {
                State = "gesture";
                Step(gestureInterval, gestureSprites);
                SmoothTo(_home + new Vector2(Mathf.Sin(now * 2.3f) * 4f, Mathf.Abs(Mathf.Sin(now * 3.1f)) * 5f));
                return;
            }

            State = "hold";
            _tapSignalled = false;
            Show(holdSprite);
            var bob = bobSeconds > 0f ? Mathf.Sin(now * Mathf.PI * 2f / bobSeconds) * bobPixels : 0f;
            SmoothTo(_home + new Vector2(0f, bob));
        }

        private void Step(float interval, List<Sprite> frames)
        {
            _frameTimer += Time.unscaledDeltaTime;
            if (_frameTimer >= Mathf.Max(0.05f, interval)) { _frameTimer = 0f; _frame++; }
            if (frames != null && frames.Count > 0) Show(frames[_frame % frames.Count]);
            else Show(holdSprite);
        }

        private void Show(Sprite sprite)
        {
            if (image != null)
            {
                if (sprite != null)
                {
                    if (image.sprite != sprite)
                    {
                        BeginCrossfade(image.sprite);
                        image.sprite = sprite;
                    }
                    if (_fade < 0f) image.color = Color.white;   // 전환 중에는 LateUpdate 가 투명도를 맡는다
                }
                else
                {
                    image.sprite = null;
                    image.color = new Color(0.55f, 0.47f, 0.40f, 0.9f);   // 임시 판 — 소매 색
                }
            }
            if (placeholderLabel != null)
            {
                placeholderLabel.gameObject.SetActive(sprite == null);
                if (sprite == null) placeholderLabel.text = "손 (임시)\n<size=75%>" + State + "</size>";
            }
        }
    }
}
