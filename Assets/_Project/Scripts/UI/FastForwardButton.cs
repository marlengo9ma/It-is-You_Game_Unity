using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 심문 화면 오른쪽 아래의 배속 아이콘 (2026-12-13 QA).
    /// 누르면 빨리 감기가 켜진 채로 유지되고, 다시 누르면 꺼진다. 화면을 꾹 누르는 빨리 감기는 그대로 함께 쓴다.
    /// </summary>
    [AddComponentMenu("It is You/Fast Forward Button")]
    public class FastForwardButton : MonoBehaviour
    {
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite iconOn;
        [SerializeField] private Sprite iconOff;
        [Tooltip("아이콘 아래 글자(예: ×3). 지금 설정의 배속을 보여 준다.")]
        [SerializeField] private TMP_Text rateLabel;
        [SerializeField] private Color labelOff = new Color32(0xB9, 0x9A, 0x5A, 0xFF);
        [SerializeField] private Color labelOn = new Color32(0xF4, 0xEC, 0xDC, 0xFF);
        [Tooltip("아이콘 그림이 없을 때 쓰는 색 — 꺼짐 / 켜짐.")]
        [SerializeField] private Color tintOff = new Color(1f, 1f, 1f, 0.55f);
        [SerializeField] private Color tintOn = Color.white;

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(OnClick);
            if (dialogue != null) dialogue.FastForwardToggled += Paint;
            Paint(dialogue != null && dialogue.IsFastForwardToggled);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClick);
            if (dialogue != null) dialogue.FastForwardToggled -= Paint;
        }

        private void OnEnable() => Paint(dialogue != null && dialogue.IsFastForwardToggled);

        private CanvasGroup _group;

        private void OnDisable()
        {
            if (dialogue != null) dialogue.TalkFastForwardAvailable = false;
        }

        private void OnClick() => dialogue?.ToggleFastForward();

        private bool _painted;

        // X · Ctrl 을 누르고 있는 동안에도 켜진 것처럼 보인다 (2026-12-14 제작자).
        private void Update()
        {
            if (dialogue == null) return;
            // 아이콘이 보이는 동안에만 평범한 대화에서도 배속이 먹는다 (2026-12-16 제작자 — 인물 선택 전 대화).
            if (_group == null) _group = GetComponent<CanvasGroup>();
            dialogue.TalkFastForwardAvailable = _group == null || _group.alpha > 0.5f;
            var on = dialogue.IsFastForwardToggled || dialogue.IsSpeedKeyHeld;
            if (on != _painted) Paint(on);
        }

        private void Paint(bool on)
        {
            if (dialogue != null) on = on || dialogue.IsFastForwardToggled || dialogue.IsSpeedKeyHeld;
            _painted = on;
            if (icon != null)
            {
                var s = on ? iconOn : iconOff;
                if (s != null) icon.sprite = s;
                else icon.color = on ? tintOn : tintOff;
            }
            if (rateLabel != null)
            {
                rateLabel.text = $"×{ItIsYou.Core.GameSettings.InterrogationFastForward:0.#}";
                rateLabel.color = on ? labelOn : labelOff;
            }
        }
    }
}
