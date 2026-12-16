using System.Collections;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 화면 전환용 검은 막.
    ///
    /// 기획서가 &lt;화면 전환&gt; 이라고 적어 둔 자리마다 한 번씩 덮었다 걷는다.
    /// 장면이 툭 바뀌면 같은 장소에서 시간만 흐른 것처럼 보이기 때문에,
    /// 끊어 주는 한 박자가 있어야 "다른 장면"으로 읽힌다.
    /// </summary>
    [AddComponentMenu("It is You/Screen Fader")]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float fadeSeconds = 0.4f;

        [Tooltip("완전히 덮인 채로 머무는 시간(초). 2026-12-16 제작자: 화면 구성이 바뀔 때는 1.5~2초 암전 — 새 화면을 덮인 채로 다 채운 뒤에 걷는다.")]
        [SerializeField] private float holdSeconds = 1.5f;

        /// <summary>
        /// 화면이 검게 덮여 있다(새 화면을 채우는 중). 대사 · 제목 띠는 이 동안 기다렸다가 걷히기 시작할 때 움직인다.
        /// </summary>
        public static bool Covering => _coveringCount > 0;
        private static int _coveringCount;
        private bool _covering;
        private Coroutine _reveal;

        private void SetCovering(bool on)
        {
            if (_covering == on) return;
            _covering = on;
            _coveringCount += on ? 1 : -1;
            if (_coveringCount < 0) _coveringCount = 0;
        }

        private void OnDisable()
        {
            SetCovering(false);
            _reveal = null;
        }

        private void Awake() => Clear();

        private void Clear()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

#if UNITY_EDITOR
        // 이 막은 화면 전체를 덮는 검은 판이다. 알파가 1인 채로 씬에 저장되면
        // 플레이를 누르기 전의 게임 뷰가 통째로 까맣게 보인다 — 실제로 한 번 그랬다.
        // 에디터에서는 항상 걷힌 상태로 둔다.
        private void Reset() => Clear();
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            Clear();
        }
#endif

        /// <summary>
        /// 덮었다가 걷는다. 사이에 화면을 갈아 끼우려면 <paramref name="between"/> 을 넘긴다.
        /// 2026-12-16 제작자: 갈아 끼운 '뒤에' 검은 화면에서 holdSeconds 머문다. 부른 쪽은 덮인 채로 바로 돌아가
        /// 새 화면을 채우고(추론 서류 · 인물 자리 등), 걷힘은 뒤에서 따로 진행된다 — 덜 채워진 화면이 비치지 않게.
        /// </summary>
        public IEnumerator Transition(System.Action between = null)
        {
            yield return CoverAndSwap(between);
            _reveal = StartCoroutine(RevealAfter(holdSeconds));
        }

        private IEnumerator CoverAndSwap(System.Action between)
        {
            if (_reveal != null) { StopCoroutine(_reveal); _reveal = null; }
            SetCovering(true);
            yield return To(1f);
            between?.Invoke();
            // 새 화면의 배치 · 그림이 자리 잡을 두 프레임.
            yield return null;
            yield return null;
        }

        private IEnumerator RevealAfter(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
            SetCovering(false);
            yield return To(0f);
            _reveal = null;
        }

        /// <summary>이동 연출이 시작됐다(검은 화면이 다 덮인 순간) — 인자는 이동 연출 이름. 사운드 표가 걷는 소리를 낸다.</summary>
        public static event System.Action<string> MoveStarted;

        /// <summary>
        /// 이동 연출 (2026-12-03). 덮고 → 화면을 갈아 끼우고 → 검은 화면에서 <paramref name="blackSeconds"/> 머물며(걷는 소리) → 걷는다.
        /// </summary>
        public IEnumerator Walk(System.Action between, float blackSeconds, string moveName)
        {
            yield return CoverAndSwap(between);
            MoveStarted?.Invoke(moveName);
            _reveal = StartCoroutine(RevealAfter(Mathf.Max(blackSeconds, holdSeconds)));
        }

        /// <summary>바로 까맣게 덮는다. 씬이 시작되는 첫 프레임에 부르면 화면이 덮인 채로 뜬다.</summary>
        public void Cover()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) return;
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        /// <summary>덮인 화면을 <paramref name="seconds"/> 초에 걸쳐 걷는다 (씬 첫 진입용 — 보통 전환보다 길게).</summary>
        public IEnumerator FadeIn(float seconds)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null) yield break;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            // 씬을 막 불러온 직후의 첫 프레임은 로딩 시간이 통째로 delta 에 들어와 페이드가 한 번에 끝나 버린다.
            // 한 프레임 쉬고, 한 프레임에 흐르는 시간도 1/30초로 묶는다.
            yield return null;
            var t = 0f;
            while (t < seconds)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
                // 시작과 끝을 부드럽게 (smoothstep)
                var k = Mathf.Clamp01(t / seconds);
                group.alpha = 1f - k * k * (3f - 2f * k);
                yield return null;
            }
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        public IEnumerator To(float target)
        {
            if (group == null) yield break;

            group.blocksRaycasts = target > 0.01f;

            var from = group.alpha;
            if (fadeSeconds <= 0f)
            {
                group.alpha = target;
                group.blocksRaycasts = target > 0.99f;
                yield break;
            }

            var t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, target, t / fadeSeconds);
                yield return null;
            }
            group.alpha = target;
            group.blocksRaycasts = target > 0.99f;
        }
    }
}
