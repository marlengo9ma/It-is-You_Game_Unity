using System;
using ItIsYou.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 단서 목록의 칸 하나.
    ///
    /// 기획서의 표기 규칙을 그대로 구현한다.
    /// 마우스 오버 시에는 ??? 또는 단순 명칭, 목록에서 한 번 읽고 나면 세부 명칭.
    /// "'단서 오브젝트'로 변경된 수집품의 경우, 해당 수집품의 아이콘 칸의 테두리에
    ///  금색의 테두리가 둘러쌓이는 등, 별도로 표시가 활성화 된다."
    /// 일반/특수의 구분은 수집 연출이 아니라 이 칸 안의 표기로만 드러난다.
    /// </summary>
    [AddComponentMenu("It is You/Clue Slot")]
    public class ClueSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;

        [Tooltip("이름표 글자.")]
        [SerializeField] private TMP_Text hoverLabel;

        [Tooltip("이름표를 통째로 켜고 끌 오브젝트. 글자 뒤에 배경이 있을 때 그 배경을 넣는다. " +
                 "비워 두면 글자 오브젝트 자체를 켜고 끈다.")]
        [SerializeField] private GameObject hoverRoot;

        [Tooltip("아직 읽지 않은 단서에 붙는 표시.")]
        [SerializeField] private GameObject unreadBadge;

        [Tooltip("읽었지만 아직 단서로 정리하지 않은 수집품에 붙는 표시. 강조 구간을 누르라는 신호.")]
        [SerializeField] private GameObject usableBadge;

        [Tooltip("단서 오브젝트로 승격된 칸의 금색 테두리.")]
        [SerializeField] private GameObject promotedFrame;

        [Tooltip("단서 조합에서 자리에 올라간 칸의 표시. 없어도 된다.")]
        [SerializeField] private GameObject selectedMark;

        [Tooltip("켜면 이름표를 항상 보인다. 정황/실마리 목록의 줄 형태에서 쓴다.")]
        [SerializeField] private bool alwaysShowLabel = false;

        [Tooltip("마우스를 올렸을 때 뜨는 이름표를 다른 칸 · 목록 가림막보다 이만큼 위에 그린다 (캔버스 정렬 순서). 2026-12-13 QA.")]
        [SerializeField] private int hoverSortingOffset = 5;

        [Header("새로 얻었을 때 (2026-12-16)")]
        [Tooltip("새로 얻었거나 글이 덧붙은 칸이 반짝일 때의 빛 색.")]
        [SerializeField] private Color popGlowColor = new Color(1f, 0.82f, 0.42f, 1f);
        [Tooltip("살짝 커지는 정도 (1 = 그대로).")]
        [SerializeField] private float popScale = 1.12f;
        [Tooltip("반짝임 전체 길이(초).")]
        [SerializeField] private float popSeconds = 0.9f;

        private ClueDefinition _clue;
        private Image _popGlow;
        private Coroutine _pop;
        private bool _read;
        private Action<ClueDefinition> _onClick;

        public ClueDefinition Clue => _clue;

        private GameObject HoverTarget =>
            hoverRoot != null ? hoverRoot : (hoverLabel != null ? hoverLabel.gameObject : null);

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(HandleClick);
            SetHoverVisible(false);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(ClueDefinition clue, bool hasBeenRead, bool promoted, Action<ClueDefinition> onClick)
        {
            if (_clue != clue) StopPop();
            _clue = clue;
            _read = hasBeenRead;
            _onClick = onClick;

            if (icon != null)
            {
                icon.sprite = clue.Icon;
                icon.enabled = clue.Icon != null;
                // 프리팹의 아이콘 칸은 그림이 없을 때를 위해 투명으로 만들어 둔다 — 그림이 있으면 보이게.
                if (clue.Icon != null) { var c = icon.color; c.a = 1f; icon.color = c; }
            }

            if (hoverLabel != null) hoverLabel.text = clue.DisplayName(hasBeenRead);
            if (unreadBadge != null) unreadBadge.SetActive(!hasBeenRead);

            // 읽기 전에는 이 수집품이 쓸모 있는지조차 알려주지 않는다.
            // 읽어야 알 수 있다는 것이 이 게임의 수집 설계다.
            if (usableBadge != null) usableBadge.SetActive(hasBeenRead && clue.IsPromotable && !promoted);
            if (promotedFrame != null) promotedFrame.SetActive(promoted && clue.Kind == ClueKind.Object);

            // 다시 바인딩되면 이름표는 접어 둔다.
            SetHoverVisible(false);
            SetSelected(false);
        }

        /// <summary>새로 얻었거나 글이 덧붙었다 — 칸이 반짝이며 살짝 커졌다 돌아온다 (2026-12-16 제작자).</summary>
        public void PlayPop()
        {
            if (!isActiveAndEnabled) return;
            StopPop();
            _pop = StartCoroutine(PopRoutine());
        }

        private void StopPop()
        {
            if (_pop != null) { StopCoroutine(_pop); _pop = null; }
            transform.localScale = Vector3.one;
            if (_popGlow != null) _popGlow.gameObject.SetActive(false);
        }

        private Image EnsureGlow()
        {
            if (_popGlow != null) return _popGlow;
            var go = new GameObject("PopGlow", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-14f, -14f); rt.offsetMax = new Vector2(14f, 14f);
            _popGlow = go.AddComponent<Image>();
            _popGlow.raycastTarget = false;
            _popGlow.sprite = GlowSprite();
            _popGlow.type = Image.Type.Sliced;
            return _popGlow;
        }

        private static Sprite _glowSprite;

        /// <summary>가장자리가 부드럽게 번지는 흰 판(9-slice) — 칸 둘레로 빛이 새어 나오게 한다.</summary>
        private static Sprite GlowSprite()
        {
            if (_glowSprite != null) return _glowSprite;
            const int size = 64, edge = 14;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var dx = Mathf.Max(edge - x, x - (size - 1 - edge), 0);
                var dy = Mathf.Max(edge - y, y - (size - 1 - edge), 0);
                var d = Mathf.Sqrt(dx * dx + dy * dy) / edge;          // 0 = 안쪽, 1 = 바깥 끝
                var a = d <= 0f ? 0.55f : Mathf.Pow(Mathf.Clamp01(1f - d), 2f) * 0.9f;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            _glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(edge + 4, edge + 4, edge + 4, edge + 4));
            return _glowSprite;
        }

        private System.Collections.IEnumerator PopRoutine()
        {
            var glow = EnsureGlow();
            glow.gameObject.SetActive(true);
            glow.transform.SetAsLastSibling();
            var total = Mathf.Max(0.2f, popSeconds);
            var t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / total);
                // 크기 — 앞 25% 동안 빠르게 커졌다가 천천히 돌아온다.
                var s = k < 0.25f ? Mathf.Sin(k / 0.25f * Mathf.PI * 0.5f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.25f) / 0.75f);
                transform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, s);
                // 빛 — 두 번 반짝인다(두 번째는 약하게).
                var a = k < 0.5f ? Mathf.Sin(k / 0.5f * Mathf.PI) * 0.6f : Mathf.Sin((k - 0.5f) / 0.5f * Mathf.PI) * 0.35f;
                var c = popGlowColor; c.a *= a;
                glow.color = c;
                yield return null;
            }
            transform.localScale = Vector3.one;
            glow.gameObject.SetActive(false);
            _pop = null;
        }

        private void OnDisable()
        {
            if (_pop != null) { _pop = null; transform.localScale = Vector3.one; if (_popGlow != null) _popGlow.gameObject.SetActive(false); }
        }

        public void SetSelected(bool on)
        {
            if (selectedMark != null) selectedMark.SetActive(on);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_clue == null) return;
            if (hoverLabel != null) hoverLabel.text = _clue.DisplayName(_read);
            SetHoverVisible(true);
        }

        public void OnPointerExit(PointerEventData eventData) => SetHoverVisible(false);

        private void SetHoverVisible(bool visible)
        {
            var target = HoverTarget;
            if (target == null) return;
            var show = visible || alwaysShowLabel;
            var raise = show && !alwaysShowLabel;
            if (raise) Raise(target);
            target.SetActive(show);
            if (raise) Raise(target);
        }

        /// <summary>
        /// 이름표를 맨 위로 — 옆 · 아래 칸(나중에 그려지는 형제)과 목록 가림막에 가려지지 않게 한다.
        /// 프리팹을 만들 때는 캔버스가 바깥 캔버스 안에 있지 않아 '정렬 덮어쓰기'가 저장되지 않으므로, 띄울 때마다 켠다.
        /// </summary>
        private void Raise(GameObject target)
        {
            var c = target.GetComponent<Canvas>();
            if (c == null) c = target.AddComponent<Canvas>();
            var root = transform.GetComponentInParent<Canvas>(true);
            root = root != null ? root.rootCanvas : null;
            c.overrideSorting = true;
            c.sortingOrder = (root != null ? root.sortingOrder : 0) + hoverSortingOffset;
            if (root != null) c.sortingLayerID = root.sortingLayerID;
            if (!target.activeInHierarchy) return;
            foreach (var g in target.GetComponentsInChildren<MaskableGraphic>(true))
            {
                g.RecalculateClipping();
                g.RecalculateMasking();
            }
        }

        private void HandleClick()
        {
            if (_clue == null) return;
            _onClick?.Invoke(_clue);
        }
    }
}
