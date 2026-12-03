using System.Collections.Generic;
using ItIsYou.Core;
using ItIsYou.Data;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 화면 테두리(오른쪽 위 모서리 · 아래 띠 — 2026-12-03 제작자 UI_Frame_Up · Down).
    /// 게임 화면 위에 늘 깔려 있다가, 그림이 화면을 다 쓰는 장면(컷씬 · 엔딩 · 게임오버)에서는 숨는다.
    /// 숨길 화면은 아래 목록에서 고른다.
    /// </summary>
    [AddComponentMenu("It is You/Screen Frame View")]
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFrameView : MonoBehaviour
    {
        [SerializeField] private GameFlowController flow;

        [Tooltip("이 화면(페이즈)에서는 테두리를 숨긴다.")]
        [SerializeField] private List<GamePhase> hiddenIn = new List<GamePhase>
        {
            GamePhase.None, GamePhase.Cutscene, GamePhase.Ending, GamePhase.GameOver
        };

        [Tooltip("안에 누르는 버튼(예: 오른쪽 위 모서리의 톱니)이 있으면 켠다 — 보일 때만 눌린다.")]
        [SerializeField] private bool clickable;

        [Tooltip("테두리가 숨을 때 대신 켜 둘 것 (예: 컷씬에서는 대화 도구의 작은 톱니).")]
        [SerializeField] private List<GameObject> showWhenHidden = new List<GameObject>();

        [Tooltip("이것들이 켜져 있는 동안은 페이즈와 상관없이 숨는다 (예: 마지막 '플레이해 주셔서 감사합니다' 화면).")]
        [SerializeField] private List<GameObject> hideWhileActive = new List<GameObject>();

        private CanvasGroup _group;
        private GamePhase _phase;
        private bool _shown = true, _applied;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            if (flow == null) flow = FindFirstObjectByType<GameFlowController>(FindObjectsInactive.Include);
            if (flow != null) flow.PhaseChanged += Apply;
            Apply(flow != null ? flow.Phase : GamePhase.None);
        }

        private void OnDestroy()
        {
            if (flow != null) flow.PhaseChanged -= Apply;
        }

        private void LateUpdate()
        {
            if (hideWhileActive.Count > 0) Apply(_phase);
        }

        private bool Blocked()
        {
            foreach (var go in hideWhileActive) if (go != null && go.activeInHierarchy) return true;
            return false;
        }

        private void Apply(GamePhase phase)
        {
            _phase = phase;
            var show = !hiddenIn.Contains(phase) && !Blocked();
            if (_applied && show == _shown) return;
            _applied = true;
            _shown = show;
            _group.alpha = show ? 1f : 0f;
            if (clickable) { _group.blocksRaycasts = show; _group.interactable = show; }
            foreach (var go in showWhenHidden) if (go != null) go.SetActive(!show);
        }
    }
}
