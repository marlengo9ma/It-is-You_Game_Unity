using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 비율을 지키는 그림(source) 뒤를 채우는 판 (2026-12-16 제작자 — 단서 열람창의 왼쪽 그림 칸에서
    /// 그림 비율이 칸과 다르면 가장자리가 비어 팝업 뒤가 뚫려 보였다).
    ///
    /// 같은 그림을 칸에 꽉 차게(넘치는 쪽은 잘라) 깔고 어둡게 물들인다. 그림이 없으면 바탕색만 칠한다.
    /// source 가 꺼지면(글만 보이는 모양) 이 판도 같이 숨는다.
    /// </summary>
    [AddComponentMenu("It is You/Image Cover Backdrop")]
    [RequireComponent(typeof(RawImage))]
    public class ImageCoverBackdrop : MonoBehaviour
    {
        [Tooltip("앞에 놓인, 비율을 지키는 그림.")]
        [SerializeField] private Image source;
        [Tooltip("뒤에 깐 그림에 곱할 색 — 어둡게 해서 앞 그림이 돋보이게.")]
        [SerializeField] private Color tint = new Color(0.42f, 0.38f, 0.34f, 1f);
        [Tooltip("그림이 없을 때 칠할 바탕색.")]
        [SerializeField] private Color emptyColor = new Color32(0x2E, 0x2A, 0x26, 0xFF);

        private RawImage _raw;
        private Sprite _shown;
        private Vector2 _size;

        private void Awake() => _raw = GetComponent<RawImage>();

        private void LateUpdate()
        {
            if (_raw == null) return;
            var on = source != null && source.isActiveAndEnabled;
            if (_raw.enabled != on) _raw.enabled = on;
            if (!on) return;

            var size = ((RectTransform)transform).rect.size;
            if (source.sprite == _shown && size == _size) return;
            _shown = source.sprite;
            _size = size;

            if (_shown == null)
            {
                _raw.texture = null;
                _raw.color = emptyColor;
                _raw.uvRect = new Rect(0f, 0f, 1f, 1f);
                return;
            }

            var tex = _shown.texture;
            var r = _shown.textureRect;
            _raw.texture = tex;
            _raw.color = tint;
            // 칸을 꽉 채우도록(cover) — 넘치는 쪽을 가운데 기준으로 자른다.
            var u = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            if (size.x > 0f && size.y > 0f && r.width > 0f && r.height > 0f)
            {
                var boxAspect = size.x / size.y;
                var picAspect = r.width / r.height;
                if (picAspect > boxAspect)
                {
                    var w = u.width * boxAspect / picAspect;
                    u.x += (u.width - w) * 0.5f; u.width = w;
                }
                else
                {
                    var h = u.height * picAspect / boxAspect;
                    u.y += (u.height - h) * 0.5f; u.height = h;
                }
            }
            _raw.uvRect = u;
        }
    }
}
