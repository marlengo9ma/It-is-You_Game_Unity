using System.Collections.Generic;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 달리는 기차의 덜컹임 (2026-12-03). 몇 초에 한 번, 화면 속 배경 · 인물이 아주 살짝 위아래로 튀었다 가라앉는다.
    ///
    /// 흔드는 것은 '무대'(배경 · 인물 자리)뿐이다 — 버튼 · 대사창 · 우측 패널은 흔들지 않는다.
    /// 꺼져 있는 화면(기차역 · 컷씬 등)의 무대는 목록에 없거나 보이지 않으므로 기차 안에서만 덜컹인다.
    /// 세기 · 간격은 아래 값으로 바꾼다(씬을 다시 만들면 기본값으로 돌아간다 — 바꾼 값은 Claude 에게 알려 주면 빌더에 적는다).
    /// </summary>
    [AddComponentMenu("It is You/Train Rumble")]
    [DefaultExecutionOrder(50)]
    public class TrainRumble : MonoBehaviour
    {
        [Tooltip("흔들 무대들 (배경 · 인물 자리).")]
        [SerializeField] private List<RectTransform> targets = new List<RectTransform>();

        [Header("덜컹")]
        [Tooltip("덜컹 사이의 시간(초) — 이 사이에서 무작위.")]
        [SerializeField] private float minInterval = 4f;
        [SerializeField] private float maxInterval = 9f;
        [Tooltip("튀는 높이(px, 1920×1080 기준). '정말 살짝'은 2 ~ 4.")]
        [SerializeField] private float amplitude = 3f;
        [Tooltip("한 번 덜컹이 가라앉는 시간(초).")]
        [SerializeField] private float duration = 0.5f;
        [Tooltip("덜컹일 때 좌우로도 조금 (높이에 대한 비율).")]
        [Range(0f, 1f)] [SerializeField] private float sideways = 0.25f;

        [Header("잔떨림 (늘)")]
        [Tooltip("늘 아주 조금씩 흔들리는 양(px). 0 이면 없음.")]
        [SerializeField] private float swayAmplitude = 0.4f;

        private readonly Dictionary<RectTransform, Vector2> _base = new Dictionary<RectTransform, Vector2>();
        private float _next = -1f, _start = -10f, _sign = 1f;

        private void OnEnable() => _next = Time.unscaledTime + Random.Range(minInterval, maxInterval) * 0.5f;

        private void LateUpdate()
        {
            var now = Time.unscaledTime;
            var paused = PauseMenu.IsPaused;
            if (!paused && now >= _next)
            {
                _start = now;
                _sign = Random.value < 0.5f ? -1f : 1f;
                _next = now + Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
            }

            var offset = Vector2.zero;
            var t = now - _start;
            if (!paused && t < duration && duration > 0f)
            {
                // 아래로 툭 떨어졌다가 튕겨 가라앉는다(감쇠 진동).
                var k = t / duration;
                var damp = Mathf.Exp(-5f * k);
                var wave = Mathf.Sin(k * Mathf.PI * 3.5f);
                offset = new Vector2(_sign * sideways * amplitude * damp * Mathf.Sin(k * Mathf.PI * 2.5f), -amplitude * damp * wave);
            }
            if (!paused && swayAmplitude > 0f)
                offset += new Vector2(0f, Mathf.Sin(now * 5.3f) * Mathf.Sin(now * 1.7f) * swayAmplitude);

            foreach (var rt in targets)
            {
                if (rt == null) continue;
                if (!_base.TryGetValue(rt, out var b))
                {
                    if (!rt.gameObject.activeInHierarchy) continue;
                    _base[rt] = b = rt.anchoredPosition;   // 처음 보일 때의 자리(UI 편집기로 옮긴 자리 포함)
                }
                rt.anchoredPosition = b + offset;
            }
        }

        private void OnDisable()
        {
            foreach (var kv in _base) if (kv.Key != null) kv.Key.anchoredPosition = kv.Value;
        }
    }
}
