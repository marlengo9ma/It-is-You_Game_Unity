using ItIsYou.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 주인공 수첩 대사창의 색 · 불투명도 (2026-11-30).
    /// 뒤에 있는 주인공 손이 비쳐 보이도록 판을 조금 어둡고 옅게 하고, 속마음 줄에서는 더 옅게(또는 다른 판으로) 바꾼다.
    /// 판의 원래 색(빌더 · UI 편집기가 정한 색)에 곱하므로, 값을 1 로 두면 예전과 같다.
    /// 값은 아트 세트의 '대사창 색' 칸에서 채워진다 — 여기서 바꾼 것은 씬을 다시 만들면 아트 세트 값으로 돌아간다.
    /// </summary>
    [AddComponentMenu("It is You/Speech Box Tint")]
    [RequireComponent(typeof(Image))]
    public class SpeechBoxTint : MonoBehaviour
    {
        [SerializeField] private DialoguePresenter dialogue;

        [Tooltip("판에 곱하는 색. 1,1,1 이면 원래 색 — 낮출수록 어두워진다.")]
        [SerializeField] private Color tint = new Color(0.78f, 0.78f, 0.78f, 1f);
        [Tooltip("평소 불투명도 배율.")]
        [Range(0.1f, 1f)] [SerializeField] private float alpha = 0.85f;
        [Tooltip("속마음 줄의 불투명도 배율 — 더 옅게.")]
        [Range(0.1f, 1f)] [SerializeField] private float innerAlpha = 0.6f;
        [Tooltip("속마음 줄일 때 쓸 다른 판 그림 (선택). 비우면 같은 판을 옅게만.")]
        [SerializeField] private Sprite innerSprite;
        [Tooltip("바뀌는 데 걸리는 시간(초).")]
        [SerializeField] private float blendSeconds = 0.15f;

        private Image _image;
        private Color _base;
        private Sprite _baseSprite;
        private float _current, _target;   // 0 = 평소, 1 = 속마음

        private void Awake()
        {
            _image = GetComponent<Image>();
            _base = _image.color;
            _baseSprite = _image.sprite;
            if (dialogue == null) dialogue = GetComponent<DialoguePresenter>();
            if (dialogue != null) dialogue.LineStarted += OnLine;
            Apply();
        }

        private void OnDestroy()
        {
            if (dialogue != null) dialogue.LineStarted -= OnLine;
        }

        private void OnLine(DialogueLine line)
        {
            if (line == null) return;
            _target = line.Speaker == SpeakerId.Inner ? 1f : 0f;
        }

        private void Update()
        {
            if (Mathf.Approximately(_current, _target)) return;
            _current = Mathf.MoveTowards(_current, _target, Time.unscaledDeltaTime / Mathf.Max(0.01f, blendSeconds));
            Apply();
        }

        private void Apply()
        {
            if (_image == null) return;
            var a = Mathf.Lerp(alpha, innerAlpha, _current);
            _image.color = new Color(_base.r * tint.r, _base.g * tint.g, _base.b * tint.b, _base.a * tint.a * a);
            if (innerSprite != null) _image.sprite = _current > 0.5f ? innerSprite : _baseSprite;
        }

        /// <summary>미리보기 · 에디터 — 지금 값을 바로 다시 입힌다.</summary>
        public void Refresh() => Apply();
    }
}
