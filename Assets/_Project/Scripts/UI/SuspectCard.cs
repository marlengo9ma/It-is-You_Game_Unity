using System;
using System.Collections.Generic;
using ItIsYou.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 용의자 선택 화면에 서 있는 인물 하나.
    ///
    /// 카드가 아니라 "그 자리에 앉아 있는 사람"으로 보여야 하므로,
    /// 틀을 그리지 않고 인물 그림 자체가 반응한다.
    /// 마우스를 올리면 살짝 떠오르고 테두리가 들어온다.
    ///
    /// 고를 수 없는 인물도 화면에는 남는다. 사라지면 "둘 중 하나를 고른다"는
    /// 상황 자체가 전달되지 않기 때문이다. 대신 눌러도 사유만 뜬다.
    /// </summary>
    [AddComponentMenu("It is You/Suspect Card")]
    public class SuspectCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("구성")]
        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text stateLabel;
        [Tooltip("고를 수 없을 때 인물 아래에 사유 글을 띄울지. 범인 지목 화면은 끈다 (2026-12-16 제작자 — 인물 뒤로 비쳐 어색함).")]
        [SerializeField] private bool showStateLabel = true;
        [Tooltip("사유 글을 고를 수 있는 순간(대화가 끝나고 선택을 기다릴 때)에만 띄운다. 대화 중에는 숨긴다 (2026-12-16 제작자).")]
        [SerializeField] private bool stateLabelOnlyWhenArmed = false;
        [SerializeField] private Outline highlight;
        [SerializeField] private CanvasGroup group;

        [Serializable]
        public class Stand
        {
            [Tooltip("이 인물의 id (예: SEPI, CAT).")]
            public string suspectId;
            [Tooltip("이 인물이 이 자리에 앉았을 때 켜지는 그림(대화 화면과 같은 스탠드 — 세피는 Live2D).")]
            public GameObject root;
        }

        [Header("서 있는 인물 (2026-12-03)")]
        [Tooltip("인물마다 세울 스탠드. 이 자리에 앉은 인물의 것만 켜진다. 스탠드가 있으면 초상 판은 투명한 '눌리는 자리'로만 남는다.")]
        [SerializeField] private List<Stand> stands = new List<Stand>();

        [Header("반응")]
        [Tooltip("마우스를 올렸을 때 떠오르는 높이(px).")]
        [SerializeField] private float hoverRise = 16f;

        [SerializeField] private float hoverSeconds = 0.12f;

        [Tooltip("고를 수 없는 인물의 흐림 정도.")]
        [SerializeField] private float lockedAlpha = 0.5f;

        private RectTransform _rect;
        private Vector2 _basePosition;
        private SuspectDefinition _suspect;
        private bool _selectable;
        private string _lockedReason;
        private bool _armed;
        private Coroutine _move;

        /// <summary>이 인물을 골랐다.</summary>
        public event Action<SuspectDefinition> Picked;

        /// <summary>고를 수 없는 인물을 눌렀다. (사유)</summary>
        public event Action<string> Refused;

        public SuspectDefinition Suspect => _suspect;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _basePosition = _rect.anchoredPosition;
            if (button != null) button.onClick.AddListener(HandleClick);
            if (highlight != null) highlight.enabled = false;
            if (portrait != null) _portraitBase = portrait.color;
            // 2026-12-14 QA: 아직 인물이 앉지 않은 칸은 아무것도 보이지 않게 — 예전엔 회색 빈 판과 임시 이름이
            // 화면 전환 · 선택 전 대화 동안 '그림이 안 불러진 상자'처럼 보였다.
            if (_suspect == null) HideUnbound();
        }

        private Color _portraitBase = Color.white;

        private void HideUnbound()
        {
            if (portrait != null) { portrait.sprite = null; portrait.color = new Color(1f, 1f, 1f, 0f); }
            foreach (var s in stands) if (s != null && s.root != null) s.root.SetActive(false);
            if (nameLabel != null) nameLabel.text = string.Empty;
            if (stateLabel != null) stateLabel.text = string.Empty;
            var art = transform.Find("ArtPlaceholder");
            if (art != null) art.gameObject.SetActive(false);   // Bind 가 다시 정한다
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        /// <param name="selectableOverride">정의의 Selectable 대신 쓸 값 (2차 심문에서 이미 끝난 상대 등).</param>
        /// <param name="lockedReasonOverride">고를 수 없을 때 보일 사유.</param>
        public void Bind(SuspectDefinition suspect, bool? selectableOverride = null, string lockedReasonOverride = null)
        {
            _suspect = suspect;
            _selectable = suspect != null && (selectableOverride ?? suspect.Selectable);
            _lockedReason = lockedReasonOverride ?? (suspect != null ? suspect.LockedReason : string.Empty);

            if (nameLabel != null) nameLabel.text = suspect != null ? suspect.DisplayName : string.Empty;

            if (portrait != null) portrait.color = _portraitBase;   // 숨겨 둔 판을 되돌린다 — 아래에서 그림 · 스탠드에 맞춰 다시 정한다
            if (portrait != null && suspect != null && suspect.Portrait != null)
            {
                portrait.sprite = suspect.Portrait;
                portrait.color = Color.white;
                portrait.preserveAspect = true;
            }
            // 서 있는 인물(스탠드) — 이 자리에 앉은 인물의 것만 켠다 (2026-12-03).
            var hasStand = false;
            foreach (var s in stands)
            {
                if (s == null || s.root == null) continue;
                var on = suspect != null && s.suspectId == suspect.Id;
                s.root.SetActive(on);
                hasStand |= on;
            }
            if (hasStand && portrait != null)
            {
                portrait.sprite = null;
                portrait.color = new Color(1f, 1f, 1f, 0f);   // 그림은 스탠드가 — 판은 눌리는 자리로만
            }

            // 초상이나 스탠드가 있으면 "(아트 대기)" 글자는 끈다.
            var placeholder = transform.Find("ArtPlaceholder");
            if (placeholder != null) placeholder.gameObject.SetActive(!hasStand && (suspect == null || suspect.Portrait == null));

            if (stateLabel != null)
            {
                stateLabel.text = _selectable ? string.Empty : _lockedReason;
            }
            RefreshStateLabel();

            if (group != null) group.alpha = _selectable ? 1f : lockedAlpha;
        }

        /// <summary>대화가 끝나기 전에는 아무도 고를 수 없다.</summary>
        public void SetArmed(bool armed)
        {
            _armed = armed;
            if (button != null) button.interactable = armed;
            RefreshStateLabel();
        }

        private void RefreshStateLabel()
        {
            if (stateLabel == null) return;
            var on = _suspect != null && !_selectable && showStateLabel && (!stateLabelOnlyWhenArmed || _armed);
            stateLabel.gameObject.SetActive(on);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_armed) return;
            if (highlight != null) highlight.enabled = _selectable;
            MoveTo(_basePosition + new Vector2(0f, _selectable ? hoverRise : hoverRise * 0.25f));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (highlight != null) highlight.enabled = false;
            MoveTo(_basePosition);
        }

        private void HandleClick()
        {
            if (!_armed || _suspect == null) return;

            if (!_selectable)
            {
                Refused?.Invoke(_lockedReason);
                return;
            }
            Picked?.Invoke(_suspect);
        }

        private void MoveTo(Vector2 target)
        {
            if (!isActiveAndEnabled) return;
            if (_move != null) StopCoroutine(_move);
            _move = StartCoroutine(MoveRoutine(target));
        }

        private System.Collections.IEnumerator MoveRoutine(Vector2 target)
        {
            var from = _rect.anchoredPosition;
            var t = 0f;
            while (t < hoverSeconds)
            {
                t += Time.unscaledDeltaTime;
                _rect.anchoredPosition = Vector2.Lerp(from, target, t / hoverSeconds);
                yield return null;
            }
            _rect.anchoredPosition = target;
            _move = null;
        }
    }
}
