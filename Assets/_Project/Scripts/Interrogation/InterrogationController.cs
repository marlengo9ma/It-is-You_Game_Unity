using System;
using System.Collections;
using System.Collections.Generic;
using ItIsYou.Characters;
using ItIsYou.Clues;
using ItIsYou.Data;
using ItIsYou.Investigation;
using ItIsYou.UI;
using UnityEngine;

namespace ItIsYou.Interrogation
{
    /// <summary>
    /// 심문 페이즈의 진행자.
    ///
    /// 규칙 판단은 전부 <see cref="InterrogationSession"/> 이 한다.
    /// 이 클래스가 하는 일은 그 판단을 화면에 옮기고, 화면에서 들어온 입력을 다시 넘기는 것뿐이다.
    /// 그래서 연출을 갈아엎어도 심문 규칙은 그대로 남는다.
    /// </summary>
    [AddComponentMenu("It is You/Interrogation Controller")]
    public class InterrogationController : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private GameDatabase database;

        [Header("UI")]
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private ChoiceListView choiceList;
        [SerializeField] private CursorController cursor;

        [Tooltip("심문 진입 시 가운데 떠오르는 제목. <용의자 ‘세피’ 심문 시작>")]
        [SerializeField] private TitleCardView titleCard;

        [Tooltip("튜토리얼 챕터의 설명 팝업.")]
        [SerializeField] private TutorialPopupView tutorialPopup;

        [Tooltip("일시 정지 메뉴. 열려 있는 동안 무반응 타이머를 멈춘다.")]
        [SerializeField] private PauseMenu pauseMenu;

        [Header("연출")]
        [Tooltip("무반응 타이머가 7초를 넘기면 초침이 커지고 나머지 사운드가 줄어드는 연출.")]
        [SerializeField] private IdleTensionAudio tension;

        [Header("심문 오브젝트")]
        [Tooltip("심문 화면 위의 인물·배경 핫스팟. 지금 상대의 심문 오브젝트 목록에 든 것만 켜지고, 한 번 고르면 꺼진다. 1차 심문에서만.")]
        [SerializeField] private List<InteractableObject> objectHotspots = new List<InteractableObject>();

        private InterrogationSession _session;
        private ICharacterView _characterView;
        private ClueInventory _inventory;
        private bool _busy;

        /// <summary>심문이 끝났다. (사유)</summary>
        public event Action<InterrogationEndReason> Finished;

        /// <summary>튜토리얼에서 페널티가 유예됐다. 설명 팝업을 띄울 시점. (판정)</summary>
        public event Action<PressureVerdict> TutorialLessonRequested;

        public InterrogationSession Session => _session;
        private bool _skipOpening;
        public bool IsRunning => _session != null && !_session.IsOver;

        /// <summary>지금 심문 중인 용의자 id. 심문 밖이면 null. (2026-11-30 — 듣는 반응 · 주인공 손)</summary>
        public string CurrentSuspectId => IsRunning ? _suspectId : null;

        /// <summary>
        /// 화면에 올라와 있는 심문 상대. 세션이 끝나도 마무리 대사가 다 나올 때까지(Finished 직전까지) 유지된다.
        /// 카메라 · 스포트라이트가 이걸 본다 — 마무리 대사 도중 시점이 다른 인물로 튀지 않게 (2026-12-13 QA).
        /// </summary>
        public string StagedSuspectId => _staged ? _suspectId : null;

        private bool _staged;

        /// <summary>선택지를 고르기를 기다리는 중인가(대사 · 연출이 돌지 않는다). 주인공 손이 책상을 두드리는 때.</summary>
        public bool AwaitingChoice => IsRunning && !_busy;

        /// <summary>선택지를 골랐다 (성향). 듣는 반응 · 주인공 손이 받는다.</summary>
        public event Action<ChoiceTone> ChoicePicked;

        private string _suspectId;

        // ------------------------------------------------------------- 시작

        public void Begin(ChapterDefinition chapter, SuspectDefinition suspect,
            ClueInventory inventory, ICharacterView characterView, int round = 1,
            TimeTokenPool sharedTokens = null, bool skipOpening = false, bool untimed = false, string activeHypothesisId = null)
        {
            _inventory = inventory;
            _characterView = characterView;
            _skipOpening = skipOpening;
            _suspectId = suspect != null ? suspect.Id : null;
            _staged = true;

            _session = new InterrogationSession(chapter, suspect, inventory, round, sharedTokens, untimed, activeHypothesisId);
            _session.Idle.Elapsed += OnIdleElapsed;

            Subscribe();
            HookHotspots();
            RefreshHotspots();

            dialogue.SyncCollected(inventory.OwnedIds);
            // 2026-11-30 — 심증의 수집 자리는 'LEAD_2@b' 처럼 자리마다 이름이 다르다. 이미 집은 자리 · 다 모은 심증은 밑줄이 없다.
            dialogue.CanCollect = key =>
            {
                var c = database != null ? database.GetClue(key) : null;
                return c == null || _inventory.CanCollect(c, key);
            };

            // 심문은 듣는 구간이다. 말하는 속도로 나오고, 넘길 수 없다.
            dialogue?.SetPacing(slowSpeech: true, allowSkip: false);

            _session.Begin();
            StartCoroutine(OpenRoutine());
        }

        /// <summary>
        /// 심문에 막 들어갔을 때 — 제목이 떠오르고, 상대가 먼저 한 마디 한다.
        ///
        /// 선택지부터 띄우면 플레이어가 무엇을 묻는 자리인지 모른 채 고르게 된다.
        /// 상대가 먼저 입을 떼야 "지금부터 이 사람을 상대한다"가 성립한다.
        /// 그 뒤에 튜토리얼 팝업 1 — "[대사 이후, 튜토리얼 팝업_1 창 실행]".
        /// </summary>
        private IEnumerator OpenRoutine()
        {
            _busy = true;
            if (choiceList != null) choiceList.Clear();
            _session.Idle.Hold();

            var title = _skipOpening ? string.Empty : _session.Chapter.BuildInterrogationTitle(_session.Suspect);
            if (titleCard != null && !string.IsNullOrEmpty(title))
                yield return titleCard.Play(title);

            var opening = _skipOpening ? null : _session.Suspect.OpeningForRound(_session.Round);
            if (opening != null && !opening.IsEmpty)
            {
                LogSequence(opening, null);
                yield return dialogue.Play(opening);
            }

            yield return ShowTutorial(TutorialPopupTrigger.AfterSuspectOpening);

            _busy = false;
            _session.Idle.Release();
            _session.Idle.Restart();

            // 첫 선택지는 왼쪽에서 들어오며 반짝인다 (2026-12-13 제작자).
            if (choiceList != null) choiceList.SetInteractable(true);
            yield return RebuildChoicesAnimated();
            RefreshHotspots();
        }

        private void Subscribe()
        {
            if (pauseMenu != null) pauseMenu.PauseChanged += OnPauseChanged;
            if (choiceList != null) choiceList.ChoiceSelected += OnChoiceSelected;
            if (dialogue != null)
            {
                dialogue.TestimonyClicked += OnTestimonyClicked;
                dialogue.ReactionWindowChanged += OnReactionWindowChanged;
                dialogue.LineStarted += OnLineStarted;
                dialogue.SequenceStarted += OnSequenceStarted;
            }
        }

        private void Unsubscribe()
        {
            if (pauseMenu != null) pauseMenu.PauseChanged -= OnPauseChanged;
            if (choiceList != null) choiceList.ChoiceSelected -= OnChoiceSelected;
            if (dialogue != null)
            {
                dialogue.TestimonyClicked -= OnTestimonyClicked;
                dialogue.ReactionWindowChanged -= OnReactionWindowChanged;
                dialogue.LineStarted -= OnLineStarted;
                dialogue.SequenceStarted -= OnSequenceStarted;
            }
            if (_session != null) _session.Idle.Elapsed -= OnIdleElapsed;
            UnhookHotspots();
        }

        private void OnDisable() => Unsubscribe();

        // ------------------------------------------------------------- 심문 오브젝트

        private void HookHotspots()
        {
            UnhookHotspots();
            for (int i = 0; i < objectHotspots.Count; i++)
            {
                var h = objectHotspots[i];
                if (h == null) continue;
                h.Clicked += OnHotspotClicked;
                h.HoverChanged += OnHotspotHover;
            }
        }

        private void UnhookHotspots()
        {
            for (int i = 0; i < objectHotspots.Count; i++)
            {
                var h = objectHotspots[i];
                if (h == null) continue;
                h.Clicked -= OnHotspotClicked;
                h.HoverChanged -= OnHotspotHover;
            }
        }

        /// <summary>이 핫스팟을 지금 누를 수 있는가. 상대의 목록에 있고, 1차 심문이고, 아직 고르지 않았고, 대사 중이 아니어야 한다.</summary>
        private bool IsHotspotLive(InteractableObject h)
        {
            if (h == null || h.Definition == null || _session == null) return false;
            if (_busy || !IsRunning || _session.Round != 1) return false;
            if (_session.HasInspectedObject(h.Definition.Id)) return false;
            var list = _session.Suspect.InterrogationObjects;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i] == h.Definition) return true;
            return false;
        }

        private bool BelongsToSuspect(InteractableObject h)
        {
            if (h == null || h.Definition == null || _session == null || _session.Round != 1) return false;
            var list = _session.Suspect.InterrogationObjects;
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i] == h.Definition) return true;
            return false;
        }

        /// <summary>
        /// 핫스팟의 켜짐을 지금 상태에 맞춘다. 한 번 고른 것은 다시 켜지지 않는다 — 다른 선택지처럼
        /// 여러 번 고를 수 없다(2026-10-11). 대사가 흐르는 동안에는 잠시 꺼 둔다.
        /// </summary>
        private void RefreshHotspots()
        {
            for (int i = 0; i < objectHotspots.Count; i++)
            {
                var h = objectHotspots[i];
                if (h == null) continue;
                var live = IsHotspotLive(h);
                h.SetEnabled(live);
                // 이미 고른 것은 흐리게 남긴다. 그림이 들어오면 핫스팟 판은 투명하므로 티가 나지 않는다.
                var used = _session != null && h.Definition != null && _session.HasInspectedObject(h.Definition.Id);
                // 지금 상대의 심문 오브젝트가 아니면 보이지 않는다 — 세피 심문 중의 '세피' 핫스팟, 고양이 심문 중의 '고양이 엉덩이' 등.
                var mine = BelongsToSuspect(h);
                var g = h.GetComponent<CanvasGroup>();
                if (g != null) g.alpha = !mine ? 0f : used ? 0.45f : 1f;
            }
            if (cursor != null) cursor.SetHoveringInteractable(false);
        }

        private void OnHotspotHover(InteractableObject h, bool hovering)
        {
            if (!IsHotspotLive(h)) { cursor?.SetHoveringInteractable(false); return; }
            cursor?.SetHoveringInteractable(hovering);
        }

        private void OnHotspotClicked(InteractableObject h)
        {
            if (!IsHotspotLive(h)) return;
            h.SetEnabled(false);   // 누르는 순간 꺼서 두 번 눌리지 않게
            cursor?.SetHoveringInteractable(false);
            SelectInterrogationObject(h.Definition);
        }

        /// <summary>기획: "게임 일시 정지 - 타이머 일시 정지".</summary>
        private void OnPauseChanged(bool paused)
        {
            if (_session == null || _session.IsOver) return;
            if (paused) _session.Idle.Hold();
            else _session.Idle.Release();
        }

        // ------------------------------------------------------------- 루프

        private void Update()
        {
            if (!IsRunning) return;

            _session.Tick(Time.unscaledDeltaTime);

            // 무반응이 다가올수록 초침 소리가 커지고 나머지 사운드가 줄어든다.
            // 기획서가 이 요소를 "플레이어에게 실질적인 스트레스를 주는 요소"로 규정했으므로,
            // 시각 표시보다 청각 변화를 우선한다. 타이머가 멈춰 있으면 연출도 그 자리에 선다.
            if (tension != null)
                tension.Drive(_session.Idle.ElapsedSeconds, _session.Idle.ThresholdSeconds);
        }

        // ------------------------------------------------------------- 입력

        private void OnChoiceSelected(ChoiceDefinition choice)
        {
            if (_busy || !IsRunning) return;
            ChoicePicked?.Invoke(choice.Tone);
            _lastPickedId = choice.Id;   // 반응이 끝난 뒤 이 칸만 빠졌다 다시 들어온다
            StartCoroutine(RunStep(_session.SelectChoice(choice), choice.Tone));
        }

        /// <summary>심문 화면 안의 오브젝트를 클릭했을 때 외부에서 호출한다.</summary>
        public void SelectInterrogationObject(InteractableDefinition target)
        {
            if (_busy || !IsRunning) return;
            StartCoroutine(RunStep(_session.SelectInterrogationObject(target), null));
        }

        /// <summary>플레이어가 직접 심문을 끝낸다. 용의자의 마무리 대사가 있으면 그것을 먼저 듣는다.</summary>
        public void EndManually()
        {
            if (_busy || !IsRunning) return;
            StartCoroutine(RunStep(_session.EndManually(), null));
        }

        private void OnTestimonyClicked(string clueId)
        {
            var clue = database != null ? database.GetClue(clueId) : null;
            if (clue == null)
            {
                Debug.LogWarning($"대사에 걸린 단서 id '{clueId}' 를 GameDatabase 에서 찾지 못했습니다.", this);
                return;
            }

            var isNew = _inventory != null && !_inventory.Has(clue.Id);
            if (_session.CollectTestimony(clue, clueId))
            {
                dialogue.NotifyCollected(clueId);
                if (isNew) PlayCutIn();
            }
        }

        /// <summary>새 정황 · 실마리를 얻었다 — 컷인 연출. 그동안 무반응 타이머도 멈춘다 (2026-12-16 제작자).</summary>
        private void PlayCutIn()
        {
            if (ClueCutIn.Instance == null || ClueCutIn.Playing) return;
            StartCoroutine(CutInRoutine());
        }

        private IEnumerator CutInRoutine()
        {
            var session = _session;
            session?.Idle.Hold();
            var running = ClueCutIn.Instance.Play();
            if (running != null) yield return running;
            session?.Idle.Release();
        }

        /// <summary>
        /// 줄이 시작될 때 상대의 표정과 연출을 건다.
        ///
        /// 표정은 데이터에 줄마다 적혀 있었지만 그동안 화면에 옮겨지지 않고 있었다.
        /// 리액션(수집 창)만 얼굴을 바꾸고 있었던 셈인데, 그러면 ‘표정 변화를 읽는 게임’에서
        /// 정작 평소 표정이 없다. 여기서 매 줄 적용한다.
        ///
        /// 말하는 쪽이 상대일 때만 건다 — 주인공의 속마음에 상대 얼굴이 따라 움직이면 거짓 신호가 된다.
        /// </summary>
        private void OnLineStarted(DialogueLine line)
        {
            if (_characterView == null || line == null || _session == null) return;

            var speaking = line.Speaker == _session.Suspect.Speaker;
            _characterView.SetSpeaking(speaking);
            if (!speaking) return;

            _characterView.SetExpression(line.Expression);
            if (!string.IsNullOrEmpty(line.AnimationId))
                _characterView.PlayAnimation(line.AnimationId);
        }

        /// <summary>묶음 전체에 걸리는 연출. 회차마다 다른 연출을 줄 때 쓰는 자리.</summary>
        private void OnSequenceStarted(DialogueSequence sequence)
        {
            if (_characterView == null || sequence == null) return;

            // 앞 묶음에서 멈춰 선 자세(눈을 피한 채 등)를 되돌린다.
            // 되돌리지 않으면 다음 대사 내내 그 자세로 남는다.
            _characterView.ResetPose();

            if (!string.IsNullOrEmpty(sequence.AnimationId))
                _characterView.PlayAnimation(sequence.AnimationId);
        }

        private void OnReactionWindowChanged(bool open, string clueId)
        {
            _characterView?.SetReactionCollectable(open);
            if (cursor != null && !open) cursor.SetReactionAvailable(false);

            if (open && _characterView != null && dialogue.CurrentLine != null)
                _characterView.PlayReaction(dialogue.CurrentLine.Reaction.Expression);
        }

        /// <summary>
        /// 리액션이 열려 있는 동안 캐릭터를 클릭했을 때 호출한다.
        /// 캐릭터 위 히트박스가 이 메서드를 부른다.
        /// </summary>
        public void TryCollectReaction()
        {
            // 2026-12-16: 토큰이 다 떨어져 끝난 것으로 표시된 뒤에도 마지막 대사의 반응은 집을 수 있다.
            if (_session == null || !dialogue.ReactionWindowOpen) return;

            var line = dialogue.CurrentLine;
            if (line == null || !line.HasReaction) return;

            var clue = database != null ? database.GetClue(line.Reaction.ClueId) : null;
            if (clue == null) return;

            var entry = _session.Log.Append(line, _session.Suspect.Id, null);
            var isNew = _inventory != null && !_inventory.Has(clue.Id);
            if (_session.CollectReaction(entry, clue, line.Reaction.ClueId))
            {
                dialogue.NotifyCollected(line.Reaction.ClueId);
                _characterView?.SetReactionCollectable(false);
                if (isNew) PlayCutIn();
            }
        }

        private void OnIdleElapsed()
        {
            if (_busy || !IsRunning) return;
            StartCoroutine(RunStep(_session.ApplyIdlePenalty(), null));
        }

        // ------------------------------------------------------------- 진행

        private IEnumerator RunStep(InterrogationStep step, ChoiceTone? tone)
        {
            _busy = true;
            // 대사가 나오는 동안에는 선택지를 모두 잠근다 (2026-12-14 제작자: 강압 선택지만 열어 두던 규칙 제거). 모양은 그대로.
            if (choiceList != null) choiceList.SetInteractable(false);

            // 대사가 나오는 동안에는 무반응 타이머를 멈춘다. 읽는 시간은 플레이어의 침묵이 아니다.
            _session.Idle.Hold();
            RefreshHotspots();

            var distortion = _session.Recall.CurrentDistortion();

            if (step.Main != null && !step.Main.IsEmpty)
            {
                // 밑줄 구간·리액션이 처음 나오기 직전에 수집 방법을 설명한다 (튜토리얼 팝업 2).
                if (DialogueMarkup.HasCollectable(step.Main))
                    yield return ShowTutorial(TutorialPopupTrigger.BeforeFirstCollectableLine);

                LogSequence(step.Main, tone);
                yield return dialogue.Play(step.Main, distortion.TextCorruption, _session.Recall.EffectiveDepth);
            }

            if (step.Follow != null && !step.Follow.IsEmpty)
            {
                LogSequence(step.Follow, null);
                yield return dialogue.Play(step.Follow, distortion.TextCorruption, _session.Recall.EffectiveDepth);
            }

            if (step.TutorialLesson)
                TutorialLessonRequested?.Invoke(step.Verdict);

            // 첫 선택지의 대사가 끝난 뒤 — 기억 짐작 설명 (튜토리얼 팝업 3).
            if (tone.HasValue && _session.ChoicesMade == 1)
                yield return ShowTutorial(TutorialPopupTrigger.AfterFirstChoice);

            // 페널티에 대한 첫 설명. 먼저 오는 계기에서 한 번만.
            if (step.PenaltyLesson || step.TutorialLesson)
                yield return ShowTutorial(TutorialPopupTrigger.OnFirstPenalty);

            _busy = false;

            // 안전장치: 스텝이 끝을 알리지 않았어도 세션이 이미 끝났다면(토큰 소진 등) 여기서 마무리한다.
            // 그러지 않으면 선택지도 타이머도 없는 채로 화면이 멈춘다.
            var ends = step.Ends || (_session != null && _session.IsOver);
            if (ends && !step.Ends) step = new InterrogationStep(null, null, PressureVerdict.None, true, _session.EndReason, false);

            if (step.Ends)
            {
                RefreshHotspots();   // 끝났으므로 전부 꺼진다
                if (choiceList != null) choiceList.Clear();
                cursor?.ResetState();
                tension?.Clear();
                dialogue?.SetPacing(slowSpeech: false, allowSkip: true);
                _staged = false;
                Finished?.Invoke(step.EndReason);
                yield break;
            }

            // 반응이 끝나면 지금 선택지가 왼쪽으로 빠지고, 다음 선택지가 왼쪽에서 들어오며 반짝인다 (2026-12-13 제작자).
            if (choiceList != null) choiceList.SetInteractable(true);
            yield return RebuildChoicesAnimated();
            RefreshHotspots();

            // 스크립트가 전부 끝나고 유예 시간이 지난 뒤에야 타이머가 다시 돈다.
            var grace = _session.Chapter.IdleGraceAfterDialogueSeconds;
            if (grace > 0f) yield return new WaitForSecondsRealtime(grace);

            _session.Idle.Release();
            _session.Idle.Restart();
        }

        /// <summary>튜토리얼 팝업을 한 번만 띄운다. 떠 있는 동안 타이머는 이미 멈춰 있다(RunStep/OpenRoutine 이 Hold 중).</summary>
        private IEnumerator ShowTutorial(TutorialPopupTrigger trigger)
        {
            if (tutorialPopup == null || _session == null) yield break;
            var popup = _session.Chapter.FindTutorialPopup(trigger);
            if (popup == null || tutorialPopup.HasShown(popup)) yield break;
            yield return tutorialPopup.ShowOnce(popup);
        }

        private void LogSequence(DialogueSequence sequence, ChoiceTone? tone)
        {
            if (sequence == null) return;
            var lines = sequence.Lines;
            for (int i = 0; i < lines.Count; i++)
                _session.Log.Append(lines[i], _session.Suspect.Id, sequence.Note);
        }

        private void RebuildChoices()
        {
            if (choiceList == null || _session == null) return;
            choiceList.Rebuild(_session.BuildChoiceList());
        }

        private string _lastPickedId;

        private IEnumerator RebuildChoicesAnimated()
        {
            if (choiceList == null || _session == null) yield break;
            var picked = _lastPickedId;
            _lastPickedId = null;
            var running = choiceList.RebuildAnimated(_session.BuildChoiceList(), picked);
            if (running != null) yield return running;
        }

        // --------------------------------------------------------- 기억 짐작

        public RecallDistortion EnterRecall()
        {
            var d = _session.EnterRecall();
            _characterView?.SetRecallDistortion(d.Blur, d.SilhouetteFade);
            return d;
        }

        public bool UseRecallAssist()
        {
            if (!_session.UseRecallAssist()) return false;
            var d = _session.Recall.CurrentDistortion();
            _characterView?.SetRecallDistortion(d.Blur, d.SilhouetteFade);
            return true;
        }

        public void ExitRecall()
        {
            _session.ExitRecall();
            _characterView?.SetRecallDistortion(0f, 0f);
        }
    }
}
