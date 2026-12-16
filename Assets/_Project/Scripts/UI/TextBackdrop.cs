using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 글 뒤에 까는 띠 — 글이 비어 있거나 꺼져 있으면 띠도 숨긴다 (2026-12-16 제작자: 인물 선택 · 지목 화면의
    /// 안내 글이 배경에 묻혀 잘 안 보여, 좌우 끝이 옅어지는 검은 띠를 깔았다).
    /// </summary>
    [AddComponentMenu("It is You/Text Backdrop")]
    [RequireComponent(typeof(Image))]
    public class TextBackdrop : MonoBehaviour
    {
        [Tooltip("이 띠 위에 놓인 글.")]
        [SerializeField] private TMP_Text label;

        private Image _image;

        private void Awake() => _image = GetComponent<Image>();

        private void LateUpdate()
        {
            if (_image == null) return;
            var on = label != null && label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text);
            if (_image.enabled != on) _image.enabled = on;
        }
    }
}
