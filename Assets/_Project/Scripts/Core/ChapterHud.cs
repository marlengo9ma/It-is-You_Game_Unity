using ItIsYou.Data;
using ItIsYou.Interrogation;
using ItIsYou.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.Core
{
    /// <summary>
    /// 챕터 내내 화면 위에 떠 있는 표시들 — 페이즈 이름, 타임 토큰, 무반응 게이지, 상태 줄.
    ///
    /// 각 페이즈 컨트롤러는 자기 규칙만 알면 되도록, 화면 공통 표시는 여기로 모았다.
    /// 버튼 연결도 여기서 한다 — 에디터에서 붙인 연결은 씬에 저장되지 않기 때문이다.
    /// </summary>
    [AddComponentMenu("It is You/Chapter HUD")]
    public class ChapterHud : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private GameFlowController flow;
        [SerializeField] private InterrogationController interrogation;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private CharacterClickTarget characterClickTarget;
        [Tooltip("고양이(Live2D)를 눌러 정황을 집는 자리 (2026-12-16). 없어도 된다.")]
        [SerializeField] private CharacterClickTarget catClickTarget;
        [SerializeField] private ClueTrayView clueTray;

        [Header("표시")]
        [SerializeField] private TMP_Text clockLabel;
        [SerializeField] private TMP_Text dateLabel;
        [SerializeField] private TMP_Text locationLabel;
        [SerializeField] private TMP_Text chapterTitle;
        [SerializeField] private TMP_Text phaseLabel;
        [SerializeField] private TMP_Text tokenLabel;
        [SerializeField] private TMP_Text tokenCaption;
        [SerializeField] private Image idleFill;
        [SerializeField] private TMP_Text statusLabel;

        [Header("남은 시간 토큰 그림 (UI 스킨)")]
        [Tooltip("토큰 그림을 나란히 놓을 줄. 비우면 숫자만 보인다.")]
        [SerializeField] private RectTransform tokenIconRow;
        [Tooltip("남은 토큰(놋쇠 회중시계).")]
        [SerializeField] private Sprite tokenFull;
        [Tooltip("쓴 토큰(빈 테두리).")]
        [SerializeField] private Sprite tokenUsed;
        [Tooltip("토큰 그림 하나의 크기(px).")]
        [SerializeField] private Vector2 tokenIconSize = new Vector2(22f, 28f);
        [SerializeField] private float tokenIconSpacing = 4f;

        [Header("버튼")]
        [SerializeField] private Button endInterrogationButton;
        [Tooltip("심문 페이즈의 'Tip' 글 (우측 아래 아이콘 위). 글은 챕터 에셋의 '심문 Tip' 칸.")]
        [SerializeField] private TMP_Text interrogationTip;

        [Header("흐르는 시계 (2026-12-04) — 시각표는 챕터 에셋의 '흐르는 시계'")]
        [Tooltip("시각이 앞으로 갈 때 숫자가 굴러가는 시간(초). 크게 건너뛰어도 이 시간 안에 끝난다.")]
        [SerializeField] private float clockRollSeconds = 1.1f;
        [Tooltip("시각이 바뀔 때 시계 글자가 살짝 커졌다 돌아오는 정도. 1 이면 없음.")]
        [SerializeField] private float clockPulseScale = 1.08f;

        /// <summary>지금 화면 시계에 보이는 시각 (추론 책상 등 다른 화면이 같이 쓴다). 아직 없으면 null.</summary>
        public static string ClockText { get; private set; }

        private int _clockMinutes = -1;      // 목표 시각 (자정부터의 분)
        private float _shownMinutes = -1f;   // 굴러가는 중의 표시 값
        private float _rollFrom, _rollStart = -1f, _rollSeconds;
        private string _baseDate;
        private bool _clockProvisional;   // 시각표가 아직 한 번도 안 맞춘 '기본 시계' — 첫 시각표 값은 앞뒤 상관없이 받는다

        private void Awake()
        {
            ClockText = null;
            if (endInterrogationButton != null)
                endInterrogationButton.onClick.AddListener(OnEndInterrogation);

            if (characterClickTarget != null && interrogation != null)
                characterClickTarget.ReactionClicked += interrogation.TryCollectReaction;
            if (catClickTarget != null && interrogation != null)
                catClickTarget.ReactionClicked += interrogation.TryCollectReaction;

            if (dialogue != null)
            {
                dialogue.ReactionWindowChanged += OnReactionWindowChanged;
                dialogue.SequenceStarted += OnSequenceForClock;
            }

            if (interrogation != null)
            {
                interrogation.Finished += OnInterrogationFinished;
                interrogation.TutorialLessonRequested += OnTutorialLesson;
            }

            if (flow != null)
            {
                flow.PhaseChanged += OnPhaseChanged;
                flow.GameOver += OnGameOver;
                flow.ChapterCompleted += OnChapterCompleted;
                flow.ClueCollected += OnClueCollected;
            }

            if (clueTray != null)
            {
                clueTray.CluePromoted += OnCluePromoted;
            }

            SetTokenVisible(false);
            SetStatus(string.Empty);
        }

        private void Start()
        {
            if (flow == null || flow.Chapter == null) return;
            var ch = flow.Chapter;
            if (chapterTitle != null) chapterTitle.text = ch.DisplayName;
            _baseDate = ch.SceneDate;
            // 페이즈 시각표가 이미 시계를 돌려 놓았으면(시작 페이즈) 그대로 둔다.
            if (_clockMinutes < 0) { SetClock(ClockMark.ParseMinutes(ch.SceneClock), animate: false); _clockProvisional = true; }
            else PaintClock(Mathf.RoundToInt(_shownMinutes));
            if (locationLabel != null) locationLabel.text = ch.SceneLocation;
            if (interrogationTip != null)
            {
                interrogationTip.text = ch.InterrogationTip ?? string.Empty;
                // 글을 비우면 Tip 란째로 숨는다.
                var box = interrogationTip.transform.parent;
                if (box != null && string.IsNullOrWhiteSpace(ch.InterrogationTip)) box.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ 흐르는 시계

        private void OnSequenceForClock(DialogueSequence seq)
        {
            if (seq == null || flow == null || flow.Chapter == null) return;
            var ch = flow.Chapter;
            var mark = FindMark(ch, ClockTrigger.SequenceNote, GamePhase.None, seq.Note);
            if (mark >= 0) { if (_clockProvisional || mark >= _clockMinutes) SetClock(mark, animate: !_clockProvisional); _clockProvisional = false; return; }
            // 심문에서만 이야기가 오갈 때마다 조금씩 흐른다 (2026-12-04 제작자: 그 밖에는 시각표에 적은 때만).
            var p = flow.Phase;
            // 1차 심문은 타임 토큰을 쓸 때마다 흐른다(아래 TickTokens) — 토큰 칸이 0 이면 대화마다.
            var ticking = p == GamePhase.Interrogation2 || (p == GamePhase.Interrogation1 && ch.MinutesPerToken <= 0);
            if (ticking && ch.MinutesPerExchange > 0 && _clockMinutes >= 0) SetClock(_clockMinutes + ch.MinutesPerExchange, animate: true);
        }

        private void OnPhaseForClock(GamePhase phase)
        {
            if (flow == null || flow.Chapter == null) return;
            // 시각표는 앞으로만 간다 — 같은 페이즈로 돌아와도(컷씬 뒤 객실 등) 시계가 되감기지 않게.
            var mark = FindMark(flow.Chapter, ClockTrigger.Phase, phase, null);
            if (mark >= 0 && (_clockProvisional || mark >= _clockMinutes)) { SetClock(mark, animate: _clockMinutes >= 0 && !_clockProvisional); _clockProvisional = false; }
        }

        private static int FindMark(ChapterDefinition ch, ClockTrigger trigger, GamePhase phase, string note)
        {
            var marks = ch.ClockMarks;
            if (marks == null) return -1;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m == null || m.trigger != trigger) continue;
                if (trigger == ClockTrigger.Phase && m.phase != phase) continue;
                if (trigger == ClockTrigger.SequenceNote && !NoteMatches(note, m.sequenceNote)) continue;
                var minutes = m.Minutes;
                if (minutes >= 0) return minutes;
            }
            return -1;
        }

        private static bool NoteMatches(string note, string want)
        {
            if (string.IsNullOrWhiteSpace(note) || string.IsNullOrWhiteSpace(want)) return false;
            return note.Replace(" ", string.Empty).IndexOf(want.Replace(" ", string.Empty), System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>시계를 돌린다. 앞으로 가면 숫자가 굴러가고, 뒤로 가면(다시 하기 등) 바로 바뀐다.</summary>
        private void SetClock(int minutes, bool animate)
        {
            if (minutes < 0) return;
            minutes %= 24 * 60;
            if (minutes == _clockMinutes) return;
            var forward = _clockMinutes >= 0 && minutes > _clockMinutes;
            _clockMinutes = minutes;
            if (animate && forward && clockRollSeconds > 0f && isActiveAndEnabled)
            {
                _rollFrom = _shownMinutes < 0f ? minutes : _shownMinutes;
                _rollStart = Time.unscaledTime;
                // 1분은 짧게 톡, 크게 건너뛰면 끝까지 굴러간다.
                _rollSeconds = Mathf.Lerp(0.35f, clockRollSeconds, Mathf.Clamp01((minutes - _rollFrom) / 20f));
            }
            else
            {
                _rollStart = -1f;
                _shownMinutes = minutes;
                PaintClock(minutes);
            }
        }

        private object _tokenPool;
        private int _tokenLast = -1;

        /// <summary>1차 심문 — 타임 토큰이 줄어든 만큼 시계가 흐른다 (2026-12-04 제작자: 토큰 하나에 2분).</summary>
        private void TickTokens(InterrogationSession session)
        {
            var ch = flow != null ? flow.Chapter : null;
            if (session == null || session.Untimed || ch == null || ch.MinutesPerToken <= 0 || flow.Phase != GamePhase.Interrogation1)
            {
                _tokenPool = null; _tokenLast = -1;
                return;
            }
            var pool = session.Tokens;
            var remaining = pool.Remaining;
            if (!ReferenceEquals(pool, _tokenPool)) { _tokenPool = pool; _tokenLast = remaining; return; }
            if (remaining < _tokenLast && _clockMinutes >= 0)
                SetClock(_clockMinutes + (_tokenLast - remaining) * ch.MinutesPerToken, animate: true);
            _tokenLast = remaining;
        }

        private void TickClock()
        {
            if (_rollStart < 0f) return;
            var k = Mathf.Clamp01((Time.unscaledTime - _rollStart) / Mathf.Max(0.01f, _rollSeconds));
            var e = 1f - (1f - k) * (1f - k);
            _shownMinutes = Mathf.Lerp(_rollFrom, _clockMinutes, e);
            PaintClock(Mathf.FloorToInt(_shownMinutes + 0.0001f));
            if (clockLabel != null && clockPulseScale > 1f)
            {
                var s = 1f + (clockPulseScale - 1f) * Mathf.Sin(k * Mathf.PI);
                clockLabel.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            if (k >= 1f)
            {
                _rollStart = -1f;
                _shownMinutes = _clockMinutes;
                PaintClock(_clockMinutes);
                if (clockLabel != null) clockLabel.rectTransform.localScale = Vector3.one;
            }
        }

        private void PaintClock(int minutes)
        {
            if (minutes < 0) return;
            minutes %= 24 * 60;
            var text = $"{minutes / 60:00}:{minutes % 60:00}";
            ClockText = text;
            if (clockLabel != null) clockLabel.text = text;
            if (dateLabel != null) dateLabel.text = DateFor(minutes);
        }

        /// <summary>날짜 표기 앞의 AM / PM 을 시각에 맞춘다 (예: "AM · 19--. 3. 19. Tue").</summary>
        private string DateFor(int minutes)
        {
            var d = _baseDate ?? (flow != null && flow.Chapter != null ? flow.Chapter.SceneDate : string.Empty);
            if (string.IsNullOrEmpty(d)) return string.Empty;
            var t = d.TrimStart();
            if (t.StartsWith("AM") || t.StartsWith("PM")) return (minutes < 12 * 60 ? "AM" : "PM") + t.Substring(2);
            return d;
        }

        private void OnDestroy()
        {
            if (endInterrogationButton != null)
                endInterrogationButton.onClick.RemoveListener(OnEndInterrogation);
            if (characterClickTarget != null && interrogation != null)
                characterClickTarget.ReactionClicked -= interrogation.TryCollectReaction;
            if (catClickTarget != null && interrogation != null)
                catClickTarget.ReactionClicked -= interrogation.TryCollectReaction;
            if (dialogue != null)
            {
                dialogue.ReactionWindowChanged -= OnReactionWindowChanged;
                dialogue.SequenceStarted -= OnSequenceForClock;
            }
            if (interrogation != null)
            {
                interrogation.Finished -= OnInterrogationFinished;
                interrogation.TutorialLessonRequested -= OnTutorialLesson;
            }
            if (flow != null)
            {
                flow.PhaseChanged -= OnPhaseChanged;
                flow.GameOver -= OnGameOver;
                flow.ChapterCompleted -= OnChapterCompleted;
                flow.ClueCollected -= OnClueCollected;
            }
            if (clueTray != null)
            {
                clueTray.CluePromoted -= OnCluePromoted;
            }
        }

        private void Update()
        {
            TickClock();
            var running = interrogation != null && interrogation.IsRunning;
            var session = running ? interrogation.Session : null;
            TickTokens(session);

            if (session != null)
            {
                if (tokenLabel != null)
                    tokenLabel.text = session.Untimed ? "—" : $"{session.Tokens.Remaining} / {session.Tokens.Capacity}";
                PaintTokenIcons(session.Untimed ? 0 : session.Tokens.Capacity, session.Untimed ? 0 : session.Tokens.Remaining);

                // 무반응 게이지. 완성된 게임에서는 초침 소리가 이 역할을 하고,
                // 이 막대는 지금 규칙이 도는지 눈으로 확인하기 위한 것이다.
                if (idleFill != null) idleFill.fillAmount = session.Idle.Progress;
            }
            else if (idleFill != null && idleFill.fillAmount != 0f)
            {
                idleFill.fillAmount = 0f;
            }
        }

        // ------------------------------------------------------------ 페이즈

        private void OnPhaseChanged(GamePhase phase)
        {
            OnPhaseForClock(phase);
            if (phaseLabel != null) phaseLabel.text = PhaseName(phase);

            var inInterrogation = phase == GamePhase.Interrogation1 || phase == GamePhase.Interrogation2;
            SetTokenVisible(inInterrogation);

            SetStatus(phase switch
            {
                GamePhase.Prelude => "화면을 눌러 넘기세요",
                GamePhase.Intro => "화면을 눌러 넘기세요",
                GamePhase.ClueCollection => "살펴볼 곳을 눌러 수집하고, 우측 목록에서 읽어 보세요",
                GamePhase.Interrogation1 => "좌측 선택지를 고르세요",
                GamePhase.Deduction => "조수의 질문에 좌측의 단서로 답하세요",
                GamePhase.Interrogation2 => "좌측 선택지를 고르세요",
                GamePhase.Accusation => "누가 가져갔는지 지목하세요",
                _ => string.Empty
            });
        }

        private static string PhaseName(GamePhase phase) => phase switch
        {
            GamePhase.Intro => "사건 발생",
            GamePhase.ClueCollection => "단서 수집",
            GamePhase.Interrogation1 => "1차 심문",
            GamePhase.Deduction => "단서 조합",
            GamePhase.Interrogation2 => "2차 심문",
            GamePhase.Accusation => "범인 지목",
            GamePhase.Ending => "결말",
            GamePhase.GameOver => "게임 오버",
            _ => string.Empty
        };

        private int _iconCapacity = -1, _iconRemaining = -1;

        /// <summary>토큰 그림을 capacity 개 늘어놓고, 앞의 remaining 개는 '남음', 나머지는 '씀'으로.</summary>
        private void PaintTokenIcons(int capacity, int remaining)
        {
            if (tokenIconRow == null || tokenFull == null) return;
            if (capacity == _iconCapacity && remaining == _iconRemaining) return;
            _iconCapacity = capacity; _iconRemaining = remaining;

            while (tokenIconRow.childCount < capacity)
            {
                var go = new GameObject("Token", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(tokenIconRow, false);
                var img = go.GetComponent<Image>();
                img.preserveAspect = true; img.raycastTarget = false;
            }
            for (int i = 0; i < tokenIconRow.childCount; i++)
            {
                var child = (RectTransform)tokenIconRow.GetChild(i);
                var on = i < capacity;
                child.gameObject.SetActive(on);
                if (!on) continue;
                child.anchorMin = child.anchorMax = new Vector2(0f, 0.5f);
                child.pivot = new Vector2(0f, 0.5f);
                child.sizeDelta = tokenIconSize;
                child.anchoredPosition = new Vector2(i * (tokenIconSize.x + tokenIconSpacing), 0f);
                child.GetComponent<Image>().sprite = i < remaining ? tokenFull : (tokenUsed != null ? tokenUsed : tokenFull);
            }
        }

        private void SetTokenVisible(bool visible)
        {
            if (tokenIconRow != null) tokenIconRow.gameObject.SetActive(visible);
            if (tokenLabel != null) tokenLabel.gameObject.SetActive(visible);
            if (tokenCaption != null) tokenCaption.gameObject.SetActive(visible);
            if (idleFill != null) idleFill.transform.parent.gameObject.SetActive(visible);
            if (endInterrogationButton != null) endInterrogationButton.gameObject.SetActive(visible);
        }

        // -------------------------------------------------------------- 심문

        private void OnEndInterrogation()
        {
            if (interrogation != null && interrogation.IsRunning) interrogation.EndManually();
        }

        private void OnReactionWindowChanged(bool open, string clueId)
        {
            characterClickTarget?.SetArmed(open);
            catClickTarget?.SetArmed(open);
            if (open) SetStatus("지금 — 상대를 클릭하세요");
        }

        /// <summary>
        /// 단서를 주운 순간의 피드백.
        ///
        /// 목록에 칸이 하나 느는 것만으로는 우측 구석이라 눈에 안 띈다.
        /// 무엇을 주웠는지 종류까지 적어 줘야 "방금 그 클릭이 먹혔다"가 읽힌다.
        /// </summary>
        private void OnClueCollected(ClueDefinition clue)
        {
            if (clue == null) return;
            var kind = clue.Kind switch
            {
                ClueKind.Testimony => "증언",
                ClueKind.Reaction => "정황",
                ClueKind.Deduced => "추론",
                _ => "수집품"
            };
            SetStatus($"+ {kind} — 우측 목록에 추가되었습니다");
            // 단서를 하나 얻을 때마다 시계가 조금 흐른다.
            var ch = flow != null ? flow.Chapter : null;
            if (ch != null && ch.MinutesPerClue > 0 && _clockMinutes >= 0) SetClock(_clockMinutes + ch.MinutesPerClue, animate: true);
        }

        private void OnCluePromoted(ClueDefinition clue)
        {
            if (clue == null) return;
            SetStatus($"‘{clue.ReadName}’ 을(를) 단서로 정리했습니다");
        }

        private void OnTutorialLesson(PressureVerdict verdict)
        {
            var what = verdict switch
            {
                PressureVerdict.RefusedByFear => "강압이 과했습니다. 본 챕터였다면 여기서 심문이 끝났습니다.",
                PressureVerdict.RefusedByAnger => "질문 없이 주변만 살폈습니다. 본 챕터였다면 상대가 자리를 떴습니다.",
                PressureVerdict.GameOverByToneAlternation => "태도를 번복했습니다. 본 챕터였다면 게임오버입니다.",
                _ => verdict.ToString()
            };
            SetStatus("[튜토리얼 유예] " + what);
        }

        private void OnInterrogationFinished(InterrogationEndReason reason)
        {
            SetStatus(reason switch
            {
                InterrogationEndReason.PlayerEnded => "심문을 마쳤습니다.",
                InterrogationEndReason.TokensExhausted => "시간이 다했습니다.",
                InterrogationEndReason.RefusedByFear => "상대가 공포로 심문을 거부했습니다.",
                InterrogationEndReason.RefusedByAnger => "상대가 분노로 심문을 거부했습니다.",
                InterrogationEndReason.GameOverByErraticTone => "신뢰를 잃었습니다.",
            InterrogationEndReason.TrustBroken => "신뢰를 잃어 심문이 끝났습니다.",
                _ => string.Empty
            });
        }

        // ------------------------------------------------------------ 마무리

        private void OnGameOver(GameOverKind kind)
        {
            SetStatus(kind == GameOverKind.SelfLoathing
                ? "게임 오버 — 단서가 모자라 사건을 추합할 수 없었습니다."
                : "게임 오버 — 신뢰를 잃었습니다.");
        }

        private void OnChapterCompleted(string accusedId)
        {
            var session = flow != null ? flow.Session : null;
            var clues = session != null ? session.Clues.Count : 0;
            SetStatus($"챕터 종료 — 지목: {accusedId} · 수집한 단서 {clues}개");
        }

        // 열람창에 따른 무반응 타이머 정지/재개는 GameFlowController 가 맡는다 (한 곳에서만).

        private void SetStatus(string text)
        {
            if (statusLabel != null) statusLabel.text = text;
        }
    }
}
