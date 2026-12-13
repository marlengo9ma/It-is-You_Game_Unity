using System.Collections.Generic;
using ItIsYou.Core;
using ItIsYou.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 평범한 대화 구간에만 붙는 조작들 — LOG, SKIP, AUTO (그리고 선택적으로 창 숨기기).
    ///
    /// 증거 수집·심문·단서 조합 페이즈에서는 나타나지 않는다.
    /// 그 세 구간에는 타임 토큰과 무반응 타이머가 돌고 있어서,
    /// 대사창을 치우거나 지난 대사를 들추는 일이 규칙의 일부여야 하기 때문이다.
    /// (심문에서 지난 대사를 보는 수단은 [기억 짐작] 이고, 값을 치른다.)
    ///
    /// SKIP 은 버튼을 쥐고 있는 동안(또는 화면을 길게 누르는 동안) 켜지며, 켜지는 순간 AUTO 를 끈다.
    /// AUTO 는 토글이며, 텍스트가 다 찍힌 뒤 설정의 "자동 넘김 속도" 만큼 기다렸다가 넘어간다.
    /// </summary>
    [AddComponentMenu("It is You/Dialogue Toolbar")]
    public class DialogueToolbar : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private GameFlowController flow;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private DialogueLogView log;

        [Header("화면")]
        [Tooltip("버튼들을 담고 있는 묶음. 해당 페이즈가 아니면 통째로 꺼진다.")]
        [SerializeField] private GameObject root;

        [SerializeField] private Button logButton;
        [SerializeField] private Button hideButton;

        [Tooltip("SKIP. HoldButton 이 붙어 있어야 한다. 누를 때마다 켜고 끈다(2026-12-13 — 예전엔 누르고 있는 동안만).")]
        [SerializeField] private HoldButton skipButton;
        [SerializeField] private Graphic skipGraphic;
        [SerializeField] private TMP_Text skipLabel;

        [Tooltip("AUTO 토글.")]
        [SerializeField] private Button autoButton;
        [SerializeField] private Graphic autoGraphic;
        [SerializeField] private TMP_Text autoLabel;

        [Header("새 모양 (UI 스킨) — 있으면 위의 색 판 대신 쓴다")]
        [Tooltip("AUTO 토글 모양(구슬이 미끄러지는 알약). 있으면 autoGraphic 색 바꾸기 대신 이걸 움직인다.")]
        [SerializeField] private AutoToggleView autoToggle;
        [Tooltip("SKIP 아이콘(▶▶). 켜지면 밝은 그림, 평소엔 어두운 그림.")]
        [SerializeField] private Image skipIcon;
        [SerializeField] private Sprite skipIconOn;
        [SerializeField] private Sprite skipIconOff;
        [Tooltip("SKIP 글자 — 평소(어둡게) / 켜졌을 때(밝게).")]
        [SerializeField] private Color skipLabelOff = new Color32(0xB9, 0x9A, 0x5A, 0xFF);
        [SerializeField] private Color skipLabelOn = new Color32(0xF4, 0xEC, 0xDC, 0xFF);

        [Header("예전 모양(색 판)")]
        [SerializeField] private Color idleColor = new Color(0.16f, 0.14f, 0.12f, 0.85f);
        [SerializeField] private Color activeColor = new Color(0.78f, 0.62f, 0.32f, 1f);
        [SerializeField] private Color idleLabelColor = new Color(0.93f, 0.90f, 0.84f, 1f);
        [SerializeField] private Color activeLabelColor = new Color(0.12f, 0.10f, 0.08f, 1f);

        [Header("대화창 아래 가운데 — Q.SAVE · Q.LOAD · SAVE · LOAD · CONFIG (2026-12-13 QA)")]
        [SerializeField] private Button quickSaveButton;
        [SerializeField] private Button quickLoadButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button configButton;
        [Tooltip("SAVE · LOAD 가 여는 세이브 칸 창.")]
        [SerializeField] private SaveSlotView saveSlots;
        [Tooltip("CONFIG 가 여는 설정 창 — 게임 탭으로 바로 열린다.")]
        [SerializeField] private SettingsMenu settings;
        [Tooltip("Q.SAVE · Q.LOAD 결과를 잠깐 보여 주는 글자.")]
        [SerializeField] private TMP_Text quickToast;
        [SerializeField] private float quickToastSeconds = 1.6f;
        [SerializeField] private string quickSavedText = "퀵 저장했습니다.";
        [SerializeField] private string quickEmptyText = "퀵 저장한 내용이 없습니다.";
        [SerializeField] private string quickCantSaveText = "지금은 저장할 수 없습니다.";

        [Tooltip("우측 패널의 기록 버튼. 항상 보이되, 로그를 볼 수 있는 페이즈에서만 눌린다.")]
        [SerializeField] private Button sideLogButton;

        [Tooltip("창을 숨긴 동안 화면 전체를 덮는 투명 버튼. 아무 데나 누르면 되돌아온다.")]
        [SerializeField] private GameObject restoreCatcher;

        [SerializeField] private Button restoreButton;

        [Header("표시 조건")]
        [Tooltip("이 페이즈들에서만 버튼이 나타난다.")]
        [SerializeField]
        private List<GamePhase> visiblePhases = new List<GamePhase>
        {
            GamePhase.Prelude,
            GamePhase.PreIncidentTalk,
            GamePhase.Cutscene,
            GamePhase.Intro
        };

        private void Awake()
        {
            if (logButton != null) logButton.onClick.AddListener(OnLog);
            if (sideLogButton != null) sideLogButton.onClick.AddListener(OnLog);
            if (hideButton != null) hideButton.onClick.AddListener(OnHide);
            if (restoreButton != null) restoreButton.onClick.AddListener(OnRestore);
            if (autoButton != null) autoButton.onClick.AddListener(OnAuto);
            if (skipButton != null) skipButton.HeldChanged += OnSkipHeld;
            if (quickSaveButton != null) quickSaveButton.onClick.AddListener(OnQuickSave);
            if (quickLoadButton != null) quickLoadButton.onClick.AddListener(OnQuickLoad);
            if (saveButton != null) saveButton.onClick.AddListener(OnSave);
            if (loadButton != null) loadButton.onClick.AddListener(OnLoad);
            if (configButton != null) configButton.onClick.AddListener(OnConfig);
            SaveSystem.Changed += RefreshQuick;
            if (quickToast != null) quickToast.alpha = 0f;

            if (dialogue != null)
            {
                dialogue.AutoChanged += PaintAuto;
                dialogue.SkipChanged += PaintSkip;
            }
            PaintAuto(dialogue != null && dialogue.AutoEnabled);
            if (autoToggle != null) autoToggle.SetOn(dialogue != null && dialogue.AutoEnabled, instant: true);
            PaintSkip(dialogue != null && dialogue.IsSkipping);

            if (restoreCatcher != null) restoreCatcher.SetActive(false);

            if (flow != null)
            {
                flow.PhaseChanged += Apply;
                Apply(flow.Phase);
            }
            else
            {
                // 흐름 컨트롤러가 없는 씬(인트로 등)에서는 그냥 켜 둔다.
                if (root != null) root.SetActive(true);
            }
        }

        private void OnDestroy()
        {
            if (logButton != null) logButton.onClick.RemoveListener(OnLog);
            if (sideLogButton != null) sideLogButton.onClick.RemoveListener(OnLog);
            if (hideButton != null) hideButton.onClick.RemoveListener(OnHide);
            if (restoreButton != null) restoreButton.onClick.RemoveListener(OnRestore);
            if (autoButton != null) autoButton.onClick.RemoveListener(OnAuto);
            if (skipButton != null) skipButton.HeldChanged -= OnSkipHeld;
            SaveSystem.Changed -= RefreshQuick;
            if (dialogue != null)
            {
                dialogue.AutoChanged -= PaintAuto;
                dialogue.SkipChanged -= PaintSkip;
            }
            if (flow != null) flow.PhaseChanged -= Apply;
        }

        private void Apply(GamePhase phase)
        {
            var show = visiblePhases != null && visiblePhases.Contains(phase);
            if (root != null) root.SetActive(show);
            if (sideLogButton != null) sideLogButton.interactable = show;

            // 자동 넘김과 스킵은 대화 구간에서만 허용된다. 심문에 들어가면 둘 다 꺼진다.
            if (dialogue != null)
            {
                if (!show)
                {
                    dialogue.SetAuto(false);
                    dialogue.SetSkipHeld(false);
                    dialogue.SetSkipToggled(false);
                }
            }

            // 페이즈가 바뀌면 숨김과 로그는 원래대로 되돌린다.
            // 심문이 시작됐는데 대사창이 치워져 있으면 플레이어가 길을 잃는다.
            if (!show)
            {
                OnRestore();
                log?.Close();
            }
            RefreshQuick();
        }

        private void OnLog() => log?.Toggle();

        private void OnAuto() => dialogue?.ToggleAuto();

        // 누르는 순간 켜고 끈다. 손을 떼는 것은 무시한다.
        private void OnSkipHeld(bool held)
        {
            if (held) dialogue?.ToggleSkip();
        }

        // ---- Q.SAVE · Q.LOAD · SAVE · LOAD · CONFIG ----

        private void OnEnable() => RefreshQuick();

        private void RefreshQuick()
        {
            if (quickLoadButton != null) quickLoadButton.interactable = SaveSystem.Has(SaveSystem.QuickSlot);
            if (loadButton != null) loadButton.interactable = SaveSystem.AnyExists;
        }

        private void OnQuickSave()
        {
            Toast(SaveSystem.CanSaveNow && SaveSystem.QuickSave() ? quickSavedText : quickCantSaveText);
            RefreshQuick();
        }

        private void OnQuickLoad()
        {
            if (!SaveSystem.QuickLoad()) Toast(quickEmptyText);
        }

        private void OnSave()
        {
            if (saveSlots == null) saveSlots = FindFirstObjectByType<SaveSlotView>(FindObjectsInactive.Include);
            saveSlots?.Open(SaveSlotView.Mode.Save);
        }

        private void OnLoad()
        {
            if (saveSlots == null) saveSlots = FindFirstObjectByType<SaveSlotView>(FindObjectsInactive.Include);
            saveSlots?.Open(SaveSlotView.Mode.Load);
        }

        private void OnConfig()
        {
            if (settings == null) settings = FindFirstObjectByType<SettingsMenu>(FindObjectsInactive.Include);
            settings?.OpenGameTab();
        }

        private Coroutine _toast;

        private void Toast(string text)
        {
            if (quickToast == null || !isActiveAndEnabled) return;
            if (_toast != null) StopCoroutine(_toast);
            _toast = StartCoroutine(ToastRoutine(text));
        }

        private System.Collections.IEnumerator ToastRoutine(string text)
        {
            quickToast.text = text;
            quickToast.alpha = 1f;
            yield return new WaitForSecondsRealtime(quickToastSeconds);
            for (var t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                quickToast.alpha = 1f - t / 0.3f;
                yield return null;
            }
            quickToast.alpha = 0f;
            _toast = null;
        }

        private void PaintAuto(bool on)
        {
            if (autoToggle != null) { autoToggle.SetOn(on); return; }
            if (autoGraphic != null) autoGraphic.color = on ? activeColor : idleColor;
            if (autoLabel != null) autoLabel.color = on ? activeLabelColor : idleLabelColor;
        }

        private void PaintSkip(bool on)
        {
            if (skipIcon != null)
            {
                var s = on ? skipIconOn : skipIconOff;
                if (s != null) skipIcon.sprite = s;
                if (skipLabel != null) skipLabel.color = on ? skipLabelOn : skipLabelOff;
                return;
            }
            if (skipGraphic != null) skipGraphic.color = on ? activeColor : idleColor;
            if (skipLabel != null) skipLabel.color = on ? activeLabelColor : idleLabelColor;
        }

        private void OnHide()
        {
            if (dialogue == null) return;
            dialogue.SetHidden(true);
            if (root != null) root.SetActive(false);
            if (restoreCatcher != null) restoreCatcher.SetActive(true);
        }

        private void OnRestore()
        {
            if (dialogue != null) dialogue.SetHidden(false);
            if (restoreCatcher != null) restoreCatcher.SetActive(false);

            var phase = flow != null ? flow.Phase : GamePhase.None;
            var show = flow == null || (visiblePhases != null && visiblePhases.Contains(phase));
            if (root != null) root.SetActive(show);
        }
    }
}
