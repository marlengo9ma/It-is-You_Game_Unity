using ItIsYou.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ItIsYou.UI
{
    /// <summary>
    /// 키보드로 대사 · 안내창을 넘긴다 (2026-12-13 QA).
    ///
    /// 엔터 · 스페이스 · Z = 클릭 한 번. 맨 위에 떠 있는 창 하나에만 간다:
    ///   튜토리얼 팝업(다음/닫기) → 안내(코치마크) 버튼 → 단서 열람창(닫기) → 대사창(클릭과 같음).
    /// X · 왼쪽 Ctrl 을 누르고 있는 동안 = 평범한 대화에서는 SKIP, 심문에서는 빨리 감기.
    ///
    /// 클로즈업 팝업 · 엔딩 · 인트로 카툰은 각자 같은 키를 직접 읽는다.
    /// 일시 정지 · 설정 · 세이브 창 · 대사 기록이 떠 있으면 아무것도 하지 않는다.
    /// </summary>
    [AddComponentMenu("It is You/Keyboard Advance")]
    public class KeyboardAdvance : MonoBehaviour
    {
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private TutorialPopupView tutorialPopup;
        [SerializeField] private CoachMarkView coachMark;
        [SerializeField] private ClueTrayView clueTray;
        [SerializeField] private DialogueLogView log;
        [SerializeField] private SettingsMenu settings;

        [Tooltip("넘기기 키. 엔터 · 스페이스 · Z.")]
        [SerializeField] private bool useEnter = true;
        [SerializeField] private bool useSpace = true;
        [SerializeField] private bool useZ = true;

        [Tooltip("빨리 감기 / SKIP 키(누르고 있는 동안). X · 왼쪽 Ctrl.")]
        [SerializeField] private bool useX = true;
        [SerializeField] private bool useLeftCtrl = true;

        private bool _speedHeld;

        private bool Blocked =>
            PauseMenu.IsPaused || SaveSlotView.AnyOpen
            || (settings != null && (settings.IsOpen || settings.IsTitleConfirmOpen))
            || (log != null && log.IsOpen);

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // 키보드로 고른 버튼이 엔터 · 스페이스에 같이 눌리지 않도록, 선택된 UI 를 늘 비워 둔다.
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null
                && es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() == null)
                es.SetSelectedGameObject(null);

            if (Blocked)
            {
                SetSpeed(false);
                return;
            }

            SetSpeed((useX && kb.xKey.isPressed) || (useLeftCtrl && kb.leftCtrlKey.isPressed));

            var click = (useEnter && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                     || (useSpace && kb.spaceKey.wasPressedThisFrame)
                     || (useZ && kb.zKey.wasPressedThisFrame);
            if (click) Click();
        }

        private void SetSpeed(bool held)
        {
            if (held == _speedHeld) return;
            _speedHeld = held;
            if (dialogue != null) dialogue.SetSpeedKeyHeld(held);
        }

        private void Click()
        {
            if (tutorialPopup != null && tutorialPopup.IsOpen) { tutorialPopup.Next(); return; }
            if (coachMark != null && coachMark.HasButton) { coachMark.Press(); return; }
            if (clueTray != null && clueTray.IsTooltipOpen) { clueTray.CloseTooltip(); return; }

            var playing = dialogue != null && dialogue.IsPlaying && !dialogue.IsHidden;
            // 대사 없이 떠 있는 클로즈업은 제 손으로 키를 읽어 닫힌다.
            if (!playing) return;
            dialogue.Click();
        }

        private void OnDisable() => SetSpeed(false);
    }
}
