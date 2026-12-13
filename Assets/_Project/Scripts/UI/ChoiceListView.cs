using System;
using System.Collections;
using System.Collections.Generic;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 화면 좌측의 메인 선택지 목록.
    ///
    /// 기획서에서 선택지는 "용의자마다 최소 2가지에서 최대 5가지가 생성/변경될 수 있다"고
    /// 되어 있어, 목록 자체가 심문 중에 계속 다시 그려진다.
    /// 그래서 버튼을 풀로 돌려쓰고 매번 <see cref="Rebuild"/> 한다.
    /// </summary>
    [AddComponentMenu("It is You/Choice List View")]
    public class ChoiceListView : MonoBehaviour
    {
        [SerializeField] private RectTransform container;
        [SerializeField] private ChoiceButton buttonPrefab;
        [SerializeField] private CanvasGroup root;

        [Header("성향 색")]
        [SerializeField] private Color friendlyColor = new Color(0.80f, 0.84f, 0.78f);
        [SerializeField] private Color aggressiveColor = new Color(0.86f, 0.74f, 0.70f);
        [SerializeField] private Color evidenceColor = new Color(0.79f, 0.76f, 0.62f);
        [SerializeField] private Color specialColor = new Color(0.76f, 0.78f, 0.86f);

        [Header("선택지 교체 연출 (2026-12-13 제작자)")]
        [Tooltip("반응이 끝난 뒤 지금 선택지들이 왼쪽으로 빠지는 시간(초).")]
        [SerializeField] private float slideOutSeconds = 0.3f;
        [Tooltip("새 선택지들이 왼쪽에서 들어오는 시간(초).")]
        [SerializeField] private float slideInSeconds = 0.45f;
        [Tooltip("빠지고 들어오는 거리(픽셀). 0 이면 목록 너비만큼.")]
        [SerializeField] private float slideDistance = 0f;
        [Tooltip("들어온 선택지가 차례로 반짝이는 간격(초).")]
        [SerializeField] private float glowStagger = 0.07f;
        [Tooltip("반짝임이 올라갔다 돌아오는 시간(초).")]
        [SerializeField] private float glowSeconds = 0.6f;
        [Tooltip("반짝임 색 — 알파가 가장 밝을 때의 진하기.")]
        [SerializeField] private Color glowColor = new Color(1f, 0.85f, 0.5f, 0.2f);

        private readonly List<ChoiceButton> _pool = new List<ChoiceButton>();
        private bool _interactable = true;
        private bool _animating;

        /// <summary>선택지를 골랐다.</summary>
        public event Action<ChoiceDefinition> ChoiceSelected;

        public void SetInteractable(bool value)
        {
            _interactable = value;
            if (root != null)
            {
                root.interactable = value;
                root.blocksRaycasts = value && !_animating;   // 바뀌는 동안은 누를 수 없다
                root.alpha = value ? 1f : 0.45f;
            }
            for (int i = 0; i < _pool.Count; i++) _pool[i].SetLocked(!value);
        }

        /// <summary>
        /// 대사가 나오는 동안 선택지를 잠그되, 한 성향만 열어 둔다.
        ///
        /// 기획: 말하는 도중에 끼어드는 행동은 강압에 해당한다. 그래서 강압 선택지만
        /// 살아 있고 나머지는 잠긴다. 목록 전체를 CanvasGroup 으로 끄면 열어 둔 것까지
        /// 같이 죽으므로, 버튼마다 따로 잠근다.
        /// </summary>
        public void SetInteractableExcept(ChoiceTone keepEnabled)
        {
            if (root != null)
            {
                root.interactable = true;
                root.blocksRaycasts = true;
                root.alpha = 1f;
            }
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].gameObject.activeSelf) continue;
                _pool[i].SetLocked(_pool[i].Tone != keepEnabled);
            }
        }

        public void Rebuild(IReadOnlyList<ChoiceView> choices)
        {
            EnsurePool(choices?.Count ?? 0);

            for (int i = 0; i < _pool.Count; i++)
            {
                var active = choices != null && i < choices.Count;
                _pool[i].gameObject.SetActive(active);
                if (!active) continue;

                var view = choices[i];
                _pool[i].Bind(view, ToneColor(view.Definition.Tone), OnClicked);
            }
        }

        public void Clear() => Rebuild(null);

        /// <summary>
        /// 선택지를 바꾸는 연출 — 지금 선택지들이 왼쪽으로 부드럽게 빠지고, 새 선택지들이 왼쪽에서 들어오며
        /// 한 번씩 반짝였다 돌아온다. '새로운 선택지'라는 표시. 처음 뜰 때는 들어오기만 한다.
        /// </summary>
        public Coroutine RebuildAnimated(IReadOnlyList<ChoiceView> choices, string pickedId = null)
        {
            if (!isActiveAndEnabled || container == null) { Rebuild(choices); return null; }
            return StartCoroutine(RebuildRoutine(choices, pickedId));
        }

        private static string IdOf(ChoiceButton b) => b != null && b.Definition != null ? b.Definition.Id : null;

        /// <summary>
        /// 고른 선택지 칸만 왼쪽으로 빠졌다가, 그 자리의 다음 선택지가 왼쪽에서 들어오며 반짝인다 (2026-12-13 제작자).
        /// 나머지 칸은 그대로 둔다. 새로 생긴 선택지(다른 선택지가 열어 준 것)도 같은 모양으로 들어온다.
        /// 처음 뜰 때(앞 선택지가 없을 때)는 모든 칸이 들어온다.
        /// </summary>
        private IEnumerator RebuildRoutine(IReadOnlyList<ChoiceView> choices, string pickedId)
        {
            _animating = true;
            if (root != null) root.blocksRaycasts = false;
            var distance = slideDistance > 0f ? slideDistance : container.rect.width + 60f;

            var before = new HashSet<string>();
            var beforeText = new Dictionary<string, string>();
            ChoiceButton picked = null;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].gameObject.activeSelf) continue;
                var id = IdOf(_pool[i]);
                if (id != null) { before.Add(id); beforeText[id] = _pool[i].LabelText; }
                if (picked == null && !string.IsNullOrEmpty(pickedId) && id == pickedId) picked = _pool[i];
            }
            var firstShow = before.Count == 0;

            // 1) 고른 칸만 왼쪽으로 빠진다.
            if (picked != null)
            {
                var rt = (RectTransform)picked.transform;
                var x0 = rt.anchoredPosition.x;
                for (var t = 0f; t < slideOutSeconds; t += Time.unscaledDeltaTime)
                {
                    var k = Mathf.Clamp01(t / Mathf.Max(0.01f, slideOutSeconds));
                    var e = k * k;   // 천천히 출발해 빨라진다
                    SetX(rt, x0 - distance * e);
                    picked.SetFade(1f - e);
                    yield return null;
                }
                SetX(rt, x0);
                picked.SetFade(1f);
            }

            // 2) 내용을 바꾼다.
            Rebuild(choices);
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(container);

            // 들어올 칸: 처음 뜰 때는 전부, 아니면 고른 선택지(의 다음 회차)와 새로 생긴 선택지.
            // 고르지 않았어도 글이 바뀐 칸은 사실상 새 선택지라, 제자리에서 반짝이기만 한다.
            var entering = new List<ChoiceButton>();
            var baseX = new List<float>();
            for (int i = 0; i < _pool.Count; i++)
            {
                var b = _pool[i];
                if (!b.gameObject.activeSelf) continue;
                var id = IdOf(b);
                if (firstShow || id == pickedId || (id != null && !before.Contains(id)))
                {
                    entering.Add(b);
                    baseX.Add(((RectTransform)b.transform).anchoredPosition.x);
                }
                else if (id != null && beforeText.TryGetValue(id, out var old) && old != b.LabelText)
                    b.PlayGlow(glowColor, glowSeconds, 0f);
            }

            // 3) 왼쪽에서 들어오며 차례로 반짝인다.
            if (entering.Count > 0)
            {
                for (int j = 0; j < entering.Count; j++)
                {
                    SetX((RectTransform)entering[j].transform, baseX[j] - distance);
                    entering[j].SetFade(0f);
                    entering[j].PlayGlow(glowColor, glowSeconds, j * glowStagger);
                }
                for (var t = 0f; t < slideInSeconds; t += Time.unscaledDeltaTime)
                {
                    var k = Mathf.Clamp01(t / Mathf.Max(0.01f, slideInSeconds));
                    var e = 1f - Mathf.Pow(1f - k, 3f);   // 빠르게 들어와 부드럽게 멈춘다
                    for (int j = 0; j < entering.Count; j++)
                    {
                        SetX((RectTransform)entering[j].transform, Mathf.Lerp(baseX[j] - distance, baseX[j], e));
                        entering[j].SetFade(Mathf.Clamp01(k * 1.6f));
                    }
                    yield return null;
                }
                for (int j = 0; j < entering.Count; j++)
                {
                    SetX((RectTransform)entering[j].transform, baseX[j]);
                    entering[j].SetFade(1f);
                }
            }
            _animating = false;
            if (root != null) root.blocksRaycasts = _interactable;
        }

        private static void SetX(RectTransform rt, float x)
        {
            var p = rt.anchoredPosition;
            p.x = x;
            rt.anchoredPosition = p;
        }

        private void OnClicked(ChoiceDefinition choice) => ChoiceSelected?.Invoke(choice);

        private Color ToneColor(ChoiceTone tone) => tone switch
        {
            ChoiceTone.Friendly => friendlyColor,
            ChoiceTone.Aggressive => aggressiveColor,
            ChoiceTone.Evidence => evidenceColor,
            _ => specialColor
        };

        private void EnsurePool(int needed)
        {
            if (buttonPrefab == null || container == null) return;
            while (_pool.Count < needed)
            {
                var button = Instantiate(buttonPrefab, container);
                _pool.Add(button);
            }
        }
    }
}
