using System;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 선택지 버튼 하나.
    ///
    /// 기획서: "메인 선택지는 같은 선택지더라도 중복하여 여러 번 선택이 가능합니다.
    /// 경우에 따라, 중복되는 선택지를 선택하더라도 다른 내용의 심문을 이어갈 수 있습니다.
    /// 이 조건이 충족된 경우에는 이미 선택했었던 메인 선택지 위로, 별도로 아이콘이 표시 됩니다."
    ///
    /// 그래서 "이미 골랐음"과 "아직 볼 게 남았음"을 서로 다른 시각 요소로 분리한다.
    /// 흐림은 기시감을, 아이콘은 남은 여지를 나타낸다.
    /// </summary>
    [AddComponentMenu("It is You/Choice Button")]
    public class ChoiceButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image toneStrip;

        [Tooltip("아직 볼 내용이 남았다는 표시.")]
        [SerializeField] private GameObject unseenContentIcon;

        [Tooltip("선택지 글자가 이 글자 수를 넘으면 뒤를 '...' 으로 줄인다(공백 포함). 0 이면 줄이지 않는다. 2026-12-13 QA.")]
        [SerializeField] private int maxCharacters = 20;
        [SerializeField] private string ellipsis = "...";

        [Tooltip("이미 한 번 이상 고른 선택지에 붙는 흐림 처리.")]
        [SerializeField] private CanvasGroup usedDim;

        private ChoiceDefinition _definition;
        private Action<ChoiceDefinition> _onClick;
        private bool _affordable = true;

        /// <summary>이 버튼이 들고 있는 선택지의 성향.</summary>
        public ChoiceTone Tone => _definition != null ? _definition.Tone : ChoiceTone.Special;

        /// <summary>이 칸에 묶인 선택지.</summary>
        public ChoiceDefinition Definition => _definition;

        /// <summary>지금 보이는 선택지 글.</summary>
        public string LabelText => label != null ? label.text : null;

        private float _fadeBase = -1f;

        /// <summary>교체 연출용 — 칸 전체를 흐리게(0)~원래대로(1). 원래 흐림(이미 고른 칸 등)은 유지한다.</summary>
        public void SetFade(float f)
        {
            if (usedDim == null) return;
            if (_fadeBase < 0f) _fadeBase = usedDim.alpha;
            usedDim.alpha = _fadeBase * Mathf.Clamp01(f);
            if (f >= 1f) _fadeBase = -1f;
        }

        /// <summary>
        /// 바깥에서 일시적으로 잠근다.
        ///
        /// 토큰이 모자라 원래 못 누르는 버튼은 풀어 줘도 계속 잠겨 있어야 하므로,
        /// 두 조건을 곱한다.
        /// </summary>
        public void SetLocked(bool locked)
        {
            if (button != null) button.interactable = _affordable && !locked;
            if (usedDim != null && locked) usedDim.alpha = Mathf.Min(usedDim.alpha, 0.45f);
        }

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(ChoiceView view, Color toneColor, Action<ChoiceDefinition> onClick)
        {
            _definition = view.Definition;
            _onClick = onClick;
            _fadeBase = -1f;

            if (label != null) label.text = Shorten(ItIsYou.Data.DialogueMarkup.FixQuotes(view.Label), maxCharacters, ellipsis);
            if (toneStrip != null) toneStrip.color = toneColor;

            if (unseenContentIcon != null)
                unseenContentIcon.SetActive(view.TimesUsed > 0 && view.HasUnseenContent);

            // 2026-12-14 제작자: 이미 고른 선택지(다시 들어온 새 선택지 포함)를 흐리게 하지 않는다.
            if (usedDim != null)
                usedDim.alpha = 1f;

            _affordable = view.Affordable && !view.Locked;
            if (button != null) button.interactable = _affordable;

            // 잠긴 줄: 문구는 ???, 성향 색은 죽이고, 전체를 흐리게.
            if (view.Locked)
            {
                if (toneStrip != null) toneStrip.color = new Color(toneColor.r, toneColor.g, toneColor.b, 0.35f);
                if (usedDim != null) usedDim.alpha = 0.5f;
                if (unseenContentIcon != null) unseenContentIcon.SetActive(false);
            }
        }

        /// <summary>서식 태그를 뺀 글자 수가 max 를 넘으면 max 글자까지만 남기고 꼬리를 붙인다.</summary>
        public static string Shorten(string text, int max, string tail)
        {
            if (string.IsNullOrEmpty(text) || max <= 0) return text;
            var plain = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", string.Empty).Trim();
            if (plain.Length <= max) return text;
            return plain.Substring(0, max).TrimEnd() + tail;
        }

        private Image _glow;
        private Coroutine _glowing;

        /// <summary>새 선택지 표시 — 칸 위에 따뜻한 빛이 잠깐 올라왔다가 사라진다.</summary>
        public void PlayGlow(Color color, float seconds, float delay)
        {
            if (!isActiveAndEnabled) return;
            if (_glow == null)
            {
                var go = new GameObject("NewGlow", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                // 흰 판에 색을 입힌다(선택지 그림을 쓰면 어두운 그림 × 금색이라 빛이 보이지 않는다). 가장자리는 한 겹 더 번지게.
                _glow = go.AddComponent<Image>();
                _glow.raycastTarget = false;
                var edge = go.AddComponent<Outline>();
                edge.effectColor = new Color(1f, 0.85f, 0.5f, 0.9f);
                edge.effectDistance = new Vector2(3f, -3f);
                edge.useGraphicAlpha = true;
            }
            _glow.transform.SetAsFirstSibling();   // 바탕 위 · 글자 아래 — 글은 또렷하게 남는다
            if (_glowing != null) StopCoroutine(_glowing);
            _glowing = StartCoroutine(GlowRoutine(color, seconds, delay));
        }

        private System.Collections.IEnumerator GlowRoutine(Color color, float seconds, float delay)
        {
            _glow.color = new Color(color.r, color.g, color.b, 0f);
            _glow.gameObject.SetActive(true);
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var total = Mathf.Max(0.05f, seconds);
            for (var t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                var k = t / total;
                // 앞 30% 에 빠르게 밝아지고, 나머지 동안 천천히 돌아온다.
                var a = k < 0.3f ? k / 0.3f : 1f - (k - 0.3f) / 0.7f;
                a = a * a * (3f - 2f * a);
                _glow.color = new Color(color.r, color.g, color.b, color.a * a);
                transform.localScale = Vector3.one * (1f + 0.025f * a);
                yield return null;
            }
            _glow.color = new Color(color.r, color.g, color.b, 0f);
            _glow.gameObject.SetActive(false);
            transform.localScale = Vector3.one;
            _glowing = null;
        }

        private void OnDisable()
        {
            if (_glow != null) _glow.gameObject.SetActive(false);
            transform.localScale = Vector3.one;
            _glowing = null;
        }

        private void HandleClick()
        {
            if (_definition == null) return;
            _onClick?.Invoke(_definition);
        }
    }
}
