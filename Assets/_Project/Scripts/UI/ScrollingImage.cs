using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 창밖 풍경이 지나가게 한다 (2026-12-03) — 그림(RawImage)을 옆으로 끝없이 흘린다.
    /// 그림 가장자리는 거울처럼 이어 붙는다(가져오기 설정 Wrap Mode = Mirror), 그래서 이음매가 잘 보이지 않는다.
    /// </summary>
    [AddComponentMenu("It is You/Scrolling Image")]
    [RequireComponent(typeof(RawImage))]
    public class ScrollingImage : MonoBehaviour
    {
        [Tooltip("1초에 그림 폭의 몇 배만큼 흐를까. 0.05 = 20초에 한 바퀴. 음수면 반대로.")]
        [SerializeField] private float speed = 0.05f;
        [Tooltip("흐름이 살짝 빨라졌다 느려졌다 하는 정도(0 이면 일정).")]
        [Range(0f, 0.5f)] [SerializeField] private float wobble = 0.15f;

        private RawImage _raw;

        private void Awake() => _raw = GetComponent<RawImage>();

        private void Update()
        {
            if (_raw == null || PauseMenu.IsPaused) return;
            var s = speed * (1f + wobble * Mathf.Sin(Time.unscaledTime * 0.37f));
            var r = _raw.uvRect;
            r.x = Mathf.Repeat(r.x + s * Time.unscaledDeltaTime, 2f);   // 거울 이음은 2 마다 같은 모양
            _raw.uvRect = r;
        }
    }
}
