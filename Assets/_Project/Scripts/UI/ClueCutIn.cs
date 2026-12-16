using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 새 정황 · 실마리를 얻었을 때의 컷인 (2026-12-16 제작자).
    ///
    /// 화면이 멈추고(타이머 · 인물 · 대사) 살짝 어두워진 뒤, 가운데에서 띠(마스크)가 위아래로 벌어지며
    /// 주인공 그림이 왼쪽에서 오른쪽으로 지나간다. 띠가 다시 좁아지며 오른쪽으로 빠지고 심문 화면으로 돌아온다.
    /// 전체 길이는 <see cref="totalSeconds"/>(1.8초). 속도는 골짜기 모양 — 처음과 끝은 빠르게, 가운데(띠가 다 열린 상태)는 천천히.
    ///
    /// 연출 중에는 Time.timeScale 을 0 으로 두어 인물(Live2D) · 손 등 시간에 따라 움직이는 것을 멈춘다.
    /// 대사 · 정황 창은 <see cref="Playing"/> 을 보고 멈춘다.
    /// </summary>
    [AddComponentMenu("It is You/Clue Cut In")]
    public class ClueCutIn : MonoBehaviour
    {
        public static bool Playing { get; private set; }
        public static ClueCutIn Instance { get; private set; }

        [Header("구성")]
        [SerializeField] private GameObject root;
        [Tooltip("화면을 살짝 어둡게 하는 판.")]
        [SerializeField] private CanvasGroup dim;
        [Tooltip("띠 — 마스크(RectMask2D). 높이가 벌어졌다 좁아진다.")]
        [SerializeField] private RectTransform band;
        [Tooltip("지나가는 주인공 그림.")]
        [SerializeField] private RectTransform character;
        [Tooltip("띠가 벌어지는 동안 서서히 진해지는 것들(띠 바탕 · 가운데 줄).")]
        [SerializeField] private CanvasGroup[] fadeOnOpen;

        [Header("시간 (초)")]
        [Tooltip("전체 길이. 2026-12-16 제작자: 1.2초 (처음 1.8 → 0.9 는 너무 빨라 1.2).")]
        [SerializeField] private float totalSeconds = 1.2f;
        [Tooltip("띠가 벌어지는 시간 (1번). 처음 0.32.")]
        [SerializeField] private float openSeconds = 0.21f;
        [Tooltip("띠가 좁아지며 빠지는 시간 (3번). 처음 0.42.")]
        [SerializeField] private float closeSeconds = 0.28f;

        [Header("모양")]
        [Tooltip("띠가 다 벌어졌을 때의 높이(px, 1920×1080 기준).")]
        [SerializeField] private float bandHeight = 588f;
        [Range(0f, 1f)] [SerializeField] private float dimAlpha = 0.45f;
        [Tooltip("주인공 그림의 출발 · 도착 가로 자리(화면 가운데 기준 px). 시안 그림대로 오른쪽에서 들어와 왼쪽으로 지나간다.")]
        [SerializeField] private float characterStartX = 1000f;
        [SerializeField] private float characterEndX = -560f;
        [Tooltip("가운데에서의 느림 정도 — 1 이면 아주 느리게 멈칫, 0 이면 일정한 속도.")]
        [Range(0f, 1f)] [SerializeField] private float valley = 0.86f;
        [Tooltip("띠가 좁아질 때 띠 전체가 오른쪽으로 빠지는 거리(px).")]
        [SerializeField] private float exitShift = 0f;

        private void Awake()
        {
            Instance = this;
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (Playing) { Playing = false; Time.timeScale = 1f; }
        }

        public Coroutine Play() => isActiveAndEnabled ? StartCoroutine(Run()) : null;

        private IEnumerator Run()
        {
            if (root == null || band == null) yield break;
            Playing = true;
            ItIsYou.Core.SoundDirector.PlayCutIn();   // 2026-12-16 '띵'
            var prevScale = Time.timeScale;
            Time.timeScale = 0f;
            root.SetActive(true);
            root.transform.SetAsLastSibling();

            var total = Mathf.Max(0.3f, totalSeconds);
            var open = Mathf.Clamp(openSeconds, 0.05f, total * 0.45f);
            var close = Mathf.Clamp(closeSeconds, 0.05f, total * 0.45f);
            var t = 0f;
            while (t < total)
            {
                Time.timeScale = 0f; // 연출 중 다른 창이 시간을 되돌려도 멈춘 상태를 지킨다.
                t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
                var k = Mathf.Clamp01(t / total);

                // 띠 — 1번: 빠르게 벌어짐(감속), 2번: 유지, 3번: 빠르게 좁아짐(가속).
                float h;
                if (t < open) { var u = t / open; h = 1f - (1f - u) * (1f - u) * (1f - u); }
                else if (t > total - close) { var u = (t - (total - close)) / close; h = 1f - u * u * u; }
                else h = 1f;
                SetHeight(band, bandHeight * Mathf.Clamp01(h));
                if (fadeOnOpen != null)
                {
                    var fa = t < open ? Mathf.Clamp01(h) : 1f;
                    foreach (var g in fadeOnOpen) if (g != null) g.alpha = fa;
                }
                if (exitShift != 0f)
                {
                    var u = t > total - close ? (t - (total - close)) / close : 0f;
                    band.anchoredPosition = new Vector2(exitShift * u * u, band.anchoredPosition.y);
                }

                // 주인공 — 골짜기 속도: 처음 · 끝은 빠르고 가운데는 느리게.
                if (character != null)
                {
                    var s = k * 2f - 1f;
                    var p = 0.5f + 0.5f * ((1f - valley) * s + valley * s * s * s);
                    character.anchoredPosition = new Vector2(Mathf.Lerp(characterStartX, characterEndX, p), character.anchoredPosition.y);
                }

                // 어둠 — 앞 0.2초에 깔리고, 띠가 좁아지는 동안 걷힌다.
                if (dim != null)
                {
                    var a = Mathf.Clamp01(t / 0.2f);
                    if (t > total - close) a *= 1f - (t - (total - close)) / close;
                    dim.alpha = dimAlpha * a;
                }
                yield return null;
            }

            SetHeight(band, 0f);
            if (dim != null) dim.alpha = 0f;
            root.SetActive(false);
            Time.timeScale = prevScale <= 0f ? 1f : prevScale;
            Playing = false;
        }

        private static void SetHeight(RectTransform rt, float h)
        {
            var s = rt.sizeDelta;
            s.y = h;
            rt.sizeDelta = s;
        }
    }
}
