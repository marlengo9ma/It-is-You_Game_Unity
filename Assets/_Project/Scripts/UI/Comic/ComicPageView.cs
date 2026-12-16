using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 인트로 한 페이지 (C1 ~ C6). 자식으로 놓인 컷(<see cref="ComicCutView"/>)을 순번대로 띄운다.
    ///
    /// 재생 규칙 (2026-12-03 — 대사 글자처럼 저절로 이어지고, 누르면 앞당겨진다)
    /// · 같은 순번의 컷은 한 컷처럼 함께 나온다. 그 안에서 「늦게 나오기」를 준 컷(효과음 글씨 등)은 그만큼 뒤에 따라 나온다.
    /// · 컷이 들어오는 중에 화면을 누르면 그 컷이 바로 제자리에 놓인다.
    /// · 다 나온 뒤에는 「머무는 시간」이 지나면 다음 컷이 저절로 나오고, 그 사이에 누르면 바로 다음 컷이 나온다.
    /// · 페이지가 다 나오면 「페이지 머무는 시간」 뒤 저절로 넘어간다(누르면 바로).
    /// · 페이지에 <see cref="ComicEnvelope"/> 가 붙어 있으면 컷이 다 나온 뒤 봉투를 눌러야 넘어간다.
    /// </summary>
    [AddComponentMenu("It is You/Comic Page View")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class ComicPageView : MonoBehaviour
    {
        /// <summary>
        /// 페이지가 시작될 때(페이지 이름, 예: Page_C1)와 컷이 나타나기 시작할 때(컷 이름, 예: C1_2) 알린다.
        /// 사운드 표의 「인트로 카툰 컷이 나올 때」가 이것을 듣는다.
        /// </summary>
        public static event Action<string> CutShown;

        [Tooltip("첫 컷이 나오기 전에 비어 있는 페이지로 머무는 시간(초).")]
        [SerializeField] private float startDelay = 0.2f;

        [Header("자동 진행 (누르면 바로 다음)")]
        [Tooltip("켜면 컷이 저절로 이어진다(누르면 바로 다음 컷). 끄면 예전처럼 한 번 눌러야 다음 컷이 나온다.")]
        [SerializeField] private bool autoAdvance = true;

        [Tooltip("장면이 바뀌는 컷(컷의 'Wait For Click' 켜짐)이 나오기 전, 앞 컷을 보여 주며 머무는 시간(초).")]
        [SerializeField] private float readSeconds = 1.6f;

        [Tooltip("페이지의 컷이 다 나온 뒤 다음 페이지로 넘어가기 전 머무는 시간(초). 아래 '다음 페이지는 클릭으로'를 끄면 쓰인다.")]
        [SerializeField] private float pageHoldSeconds = 2.0f;

        [Tooltip("켜면 한 페이지 안의 컷은 저절로 이어지되, 다음 페이지로는 반드시 화면을 눌러야 넘어간다 (2026-12-14 제작자).")]
        [SerializeField] private bool clickToNextPage = true;

        [Header("자동 진행을 껐을 때")]
        [Tooltip("다 나온 뒤 화면을 눌러야 다음 페이지로 넘어가는가. 끄면 아래 시간만큼 머문 뒤 저절로 넘어간다.")]
        [SerializeField] private bool waitClickAtEnd = true;

        [Tooltip("자동으로 넘어갈 때 다 나온 화면에 머무는 시간(초).")]
        [SerializeField] private float holdSeconds = 1.2f;

        [Header("사라짐")]
        [Tooltip("페이지가 사라지는 데 걸리는 시간(초).")]
        [SerializeField] private float exitFadeSeconds = 0.35f;

        private CanvasGroup _group;

        public IReadOnlyList<ComicCutView> Cuts => GetComponentsInChildren<ComicCutView>(true);

        private CanvasGroup Group
        {
            get
            {
                if (_group == null) _group = GetComponent<CanvasGroup>();
                return _group;
            }
        }

        /// <summary>재생 전 상태 — 페이지는 켜고, 컷은 전부 출발 자리에 숨긴다.</summary>
        public void Prepare()
        {
            gameObject.SetActive(true);
            Group.alpha = 1f;
            Group.blocksRaycasts = true;
            foreach (var cut in Cuts) cut.ResetToStart();
            var envelope = GetComponent<ComicEnvelope>();
            if (envelope != null) envelope.Prepare();
        }

        public void Hide()
        {
            Group.alpha = 0f;
            gameObject.SetActive(false);
        }

        public IEnumerator Play(IComicDirector d)
        {
            if (!d.Skipping) CutShown?.Invoke(name);
            yield return Wait(d, startDelay, skippable: true, hint: false);

            // 순번별로 묶는다.
            var groups = new SortedDictionary<int, List<ComicCutView>>();
            foreach (var cut in Cuts)
            {
                if (!cut.gameObject.activeSelf) continue;   // 꺼 둔 컷은 건너뛴다
                if (!groups.TryGetValue(cut.Order, out var list)) groups[cut.Order] = list = new List<ComicCutView>();
                list.Add(cut);
            }

            foreach (var pair in groups)
            {
                if (d.Skipping) yield break;
                var cuts = pair.Value;

                var sceneChange = false;
                var delay = 0f;
                foreach (var c in cuts) { sceneChange |= c.WaitForClick; delay = Mathf.Max(delay, c.Delay); }

                if (sceneChange && autoAdvance)
                {
                    // 대사 글자처럼 — 머무는 동안 누르면 바로 다음 컷.
                    yield return Wait(d, readSeconds, skippable: true, hint: true);
                }
                else if (sceneChange)
                {
                    d.SetAdvanceHint(true);
                    d.ClearClicks();
                    while (!d.ConsumeClick() && !d.Skipping) yield return null;
                    d.SetAdvanceHint(false);
                }
                else
                {
                    yield return Wait(d, delay, skippable: true, hint: false);
                }

                yield return Animate(d, cuts);
            }

            if (d.Skipping) yield break;

            var envelope = GetComponent<ComicEnvelope>();
            if (envelope != null)
            {
                yield return envelope.Run(d);
                if (d.Skipping) yield break;
            }
            else if (autoAdvance && !clickToNextPage)
            {
                yield return Wait(d, pageHoldSeconds, skippable: true, hint: true);
            }
            else if (autoAdvance || waitClickAtEnd)
            {
                d.SetAdvanceHint(true);
                d.ClearClicks();
                while (!d.ConsumeClick() && !d.Skipping) yield return null;
                d.SetAdvanceHint(false);
            }
            else
            {
                yield return Wait(d, holdSeconds, skippable: true, hint: false);
            }

            yield return FadeOut(d);
        }

        /// <summary>한 순번의 컷을 함께 들인다. 「늦게 나오기」를 준 컷은 그만큼 뒤에 출발한다.</summary>
        private static IEnumerator Animate(IComicDirector d, List<ComicCutView> cuts)
        {
            var longest = 0f;
            foreach (var c in cuts) longest = Mathf.Max(longest, c.Lag + c.Duration);
            var shown = new bool[cuts.Count];

            d.ClearClicks();
            var t = 0f;
            while (t < longest)
            {
                if (d.Skipping) break;
                if (d.ConsumeClick()) break;           // 누르면 이 순번의 컷이 바로 제자리에 놓인다
                if (!d.Paused) t += Time.unscaledDeltaTime;
                for (int i = 0; i < cuts.Count; i++)
                {
                    var c = cuts[i];
                    var local = t - c.Lag;
                    if (local < 0f) { c.Apply(0f); continue; }
                    if (!shown[i]) { shown[i] = true; CutShown?.Invoke(c.name); }
                    c.Apply(c.Duration <= 0f ? 1f : local / c.Duration);
                }
                yield return null;
            }
            for (int i = 0; i < cuts.Count; i++)
            {
                if (!shown[i] && !d.Skipping) CutShown?.Invoke(cuts[i].name);
                cuts[i].Complete();
            }
        }

        private IEnumerator FadeOut(IComicDirector d)
        {
            var t = 0f;
            while (t < exitFadeSeconds)
            {
                if (!d.Paused) t += Time.unscaledDeltaTime;
                Group.alpha = 1f - Mathf.Clamp01(t / exitFadeSeconds);
                yield return null;
            }
            Hide();
        }

        /// <summary>시간을 기다린다. skippable 이면 화면을 눌러 건너뛸 수 있다. hint 면 그동안 「누르면 다음」 안내를 띄운다.</summary>
        private static IEnumerator Wait(IComicDirector d, float seconds, bool skippable, bool hint)
        {
            if (seconds <= 0f) yield break;
            d.ClearClicks();
            if (hint) d.SetAdvanceHint(true);
            var t = 0f;
            while (t < seconds)
            {
                if (d.Skipping) break;
                if (skippable && d.ConsumeClick()) break;
                if (!d.Paused) t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (hint) d.SetAdvanceHint(false);
        }
    }
}
