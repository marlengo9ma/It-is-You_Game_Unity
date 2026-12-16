using System.Collections.Generic;
using ItIsYou.Interrogation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 정황(리액션)을 집을 수 있는 동안 주변을 어둡게 한다 (2026-12-13 QA).
    ///
    /// 수집 창이 열리면 용의자와 말풍선만 남기고 화면이 fadeInSeconds 동안 서서히 어두워진다.
    /// 아무 곳이나 누르거나 수집 창이 닫히면 fadeOutSeconds 동안 돌아온다.
    /// 일시 정지 · 설정 · 세이브 창이 뜨면 바로 걷힌다.
    ///
    /// 어둡게 하는 판과, 밝게 남길 것(인물 · 말풍선)은 각자 정렬 순서를 덮어쓰는 캔버스로 한 단씩 올린다.
    /// 평소에는 덮어쓰지 않으므로 다른 화면의 겹침 순서는 그대로다.
    /// </summary>
    [AddComponentMenu("It is You/Reaction Spotlight")]
    public class ReactionSpotlight : MonoBehaviour
    {
        [System.Serializable]
        public class Target
        {
            [Tooltip("이 용의자를 심문할 때 (용의자 id, 예: SEPI, CAT).")]
            public string suspectId = "SEPI";
            [Tooltip("밝게 남길 것 — 인물 그림(고양이는 테이블 그림).")]
            public RectTransform keepLit;
            [Tooltip("밝게 남긴 것보다 앞에 있어야 하는 그림. 앞에 둔 채 같은 만큼 어둡게 칠한다. (화면 밖으로 넘치는 큰 그림은 넣지 않는다.)")]
            public List<Graphic> inFront = new List<Graphic>();
            [Tooltip("이 선 아래로는 밝게 남기지 않는다 — 예: 세피 앞 테이블. 비워 두면 자르지 않는다.")]
            public RectTransform clipBelow;
            [Tooltip("자르는 선의 높이 — clipBelow 칸 안의 비율(0 = 아래 끝, 1 = 위 끝). 테이블 윗면 자리.")]
            [Range(0f, 1f)] public float clipBelowY = 0.21f;
            [Tooltip("자르는 선의 부드러운 폭(픽셀).")]
            public int clipSoftness = 12;
        }

        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private InterrogationController interrogation;
        [Tooltip("화면 전체를 덮는 검은 판(CanvasGroup). 클릭은 통과한다.")]
        [SerializeField] private CanvasGroup dim;
        [Tooltip("밝게 남길 용의자의 말풍선.")]
        [SerializeField] private RectTransform bubble;
        [SerializeField] private List<Target> targets = new List<Target>();

        [Header("연출")]
        [Range(0f, 1f)]
        [Tooltip("가장 어두울 때 판의 진하기.")]
        [SerializeField] private float dimAlpha = 0.6f;
        [SerializeField] private float fadeInSeconds = 0.4f;
        [SerializeField] private float fadeOutSeconds = 0.3f;

        private bool _on;
        private bool _reactionOn, _textOn;   // 인물 반응 창 · 밑줄 글 (2026-12-16)
        private float _alpha;
        private RectTransform _lit;
        private Target _target;
        private readonly List<Canvas> _raised = new List<Canvas>();
        private readonly Dictionary<Graphic, Color> _tinted = new Dictionary<Graphic, Color>();

        private static bool Halted => PauseMenu.IsPaused || SettingsMenu.AnyOpen || SaveSlotView.AnyOpen || ClueCutIn.Playing;

        private void Awake()
        {
            if (dialogue != null)
            {
                dialogue.ReactionWindowChanged += OnWindow;
                dialogue.TextCollectChanged += OnText;
            }
            SetDim(0f);
        }

        private void OnDestroy()
        {
            if (dialogue != null)
            {
                dialogue.ReactionWindowChanged -= OnWindow;
                dialogue.TextCollectChanged -= OnText;
            }
        }

        private void OnWindow(bool open, string clueId)
        {
            if (!open) { _reactionOn = false; Refresh(true); return; }
            var id = interrogation != null ? interrogation.StagedSuspectId : null;
            if (string.IsNullOrEmpty(id)) return;
            _lit = null; _target = null;
            foreach (var t in targets) if (t != null && t.suspectId == id) { _lit = t.keepLit; _target = t; break; }
            _reactionOn = true;
            Refresh(true);
        }

        /// <summary>밑줄 글(정황)을 집을 수 있는 동안 — 화면을 어둡게 하고 글 상자만 밝게 남긴다 (2026-12-16 제작자).</summary>
        private void OnText(bool open)
        {
            _textOn = open;
            Refresh(true);
        }

        /// <summary>켜야 하는지 다시 본다. 밝게 남길 것이 바뀌었으면 다시 올린다.</summary>
        private void Refresh(bool relift)
        {
            var want = (_reactionOn || _textOn) && !Halted;
            if (want && (!_on || relift)) Raise();
            _on = want;
        }

        private void Update()
        {
            // 인물 반응만 떠 있을 때는 아무 곳이나 누르면 걷힌다(예전과 같다). 밑줄 글은 그 순간이 끝날 때까지 남는다.
            // 단, 집을 수 있는 동안(최소 3초)은 누름에 걷히지 않는다 — 선택지를 누른 그 순간에 창이 열리면 바로 걷혀 버리던 문제 (2026-12-16 고양이).
            if (_reactionOn && !_textOn && (dialogue == null || !dialogue.CollectLocked))
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame && !Halted) _reactionOn = false;
            }
            Refresh(false);

            UpdateClip();
            KeepRaised();

            var target = _on ? dimAlpha : 0f;
            var seconds = _on ? fadeInSeconds : (Halted ? 0.05f : fadeOutSeconds);
            var step = dimAlpha / Mathf.Max(0.01f, seconds) * Time.unscaledDeltaTime;
            if (!Mathf.Approximately(_alpha, target)) SetDim(Mathf.MoveTowards(_alpha, target, step));
            else if (!_on && _raised.Count > 0) Lower();
        }

        private void SetDim(float a)
        {
            _alpha = a;
            // 앞에 둔 그림은 판 위로 올라가 있으므로 판 대신 제 색을 같은 만큼 어둡게 한다.
            foreach (var kv in _tinted)
            {
                if (kv.Key == null) continue;
                var k = 1f - a;
                kv.Key.color = new Color(kv.Value.r * k, kv.Value.g * k, kv.Value.b * k, kv.Value.a);
            }
            if (dim == null) return;
            dim.alpha = a;
            dim.blocksRaycasts = false;
            dim.interactable = false;
            var active = a > 0.001f;
            if (dim.gameObject.activeSelf != active) dim.gameObject.SetActive(active);
        }

        private void Raise()
        {
            Lower();
            if (dim == null) return;
            // 꺼진 상태에서 정렬 덮어쓰기를 켜면 켜질 때 풀려 버린다 — 판을 먼저 켜 둔다(투명한 채로) (2026-12-16 고양이).
            if (!dim.gameObject.activeSelf) { dim.alpha = 0f; dim.gameObject.SetActive(true); }
            var parent = dim.transform.parent;
            var root = parent != null ? parent.GetComponentInParent<Canvas>(true) : null;
            root = root != null ? root.rootCanvas : null;
            var baseOrder = root != null ? root.sortingOrder : 0;
            var layer = root != null ? root.sortingLayerID : 0;
            Lift(dim.transform, baseOrder + 10, layer);
            if (_reactionOn && _lit != null)
            {
                Lift(_lit, baseOrder + 11, layer);
                if (_target != null && _target.clipBelow != null)
                {
                    _clip = _lit.GetComponent<RectMask2D>();
                    if (_clip == null) _clip = _lit.gameObject.AddComponent<RectMask2D>();
                    _clip.enabled = true;
                    UpdateClip();
                }
            }
            if (_reactionOn && _target != null)
                foreach (var g in _target.inFront)
                {
                    if (g == null || !g.isActiveAndEnabled) continue;
                    Lift(g.transform, baseOrder + 12, layer);
                    if (!_tinted.ContainsKey(g)) _tinted[g] = g.color;
                }
            if (_reactionOn && bubble != null) Lift(bubble, baseOrder + 13, layer);
            if (_textOn && dialogue != null)
            {
                var panel = dialogue.ActiveTextPanel;
                if (panel != null && !(_reactionOn && panel == bubble)) Lift(panel, baseOrder + 13, layer);
            }
        }

        private void Lift(Transform t, int order, int layer)
        {
            var c = t.GetComponent<Canvas>();
            if (c == null) c = t.gameObject.AddComponent<Canvas>();
            if (t.GetComponent<GraphicRaycaster>() == null) t.gameObject.AddComponent<GraphicRaycaster>();
            c.overrideSorting = true;
            c.sortingLayerID = layer;
            c.sortingOrder = order;
            _raised.Add(c);
            _orders[c] = order;
        }

        private readonly Dictionary<Canvas, int> _orders = new Dictionary<Canvas, int>();

        /// <summary>올린 것이 도중에 꺼졌다 켜지면 정렬 덮어쓰기가 풀린다 — 켜져 있는 동안 매번 다시 건다.</summary>
        private void KeepRaised()
        {
            if (!_on) return;
            foreach (var c in _raised)
            {
                if (c == null || !c.isActiveAndEnabled) continue;
                if (!c.overrideSorting) c.overrideSorting = true;
                if (_orders.TryGetValue(c, out var o) && c.sortingOrder != o) c.sortingOrder = o;
            }
        }

        private RectMask2D _clip;

        // 밝게 올린 인물은 테이블보다 위에 그려지므로, 테이블 윗면 아래는 잘라 낸다(그 아래는 어두운 원래 그림이 보인다).
        private void UpdateClip()
        {
            if (_clip == null || !_clip.enabled || !_reactionOn || _target == null || _target.clipBelow == null || _lit == null) return;
            var cb = _target.clipBelow;
            var world = cb.TransformPoint(new Vector3(cb.rect.center.x, cb.rect.yMin + cb.rect.height * _target.clipBelowY, 0f));
            var local = _lit.InverseTransformPoint(world);
            var bottom = Mathf.Max(0f, local.y - _lit.rect.yMin);
            _clip.padding = new Vector4(-4000f, bottom, -4000f, -4000f);
            _clip.softness = new Vector2Int(0, Mathf.Max(0, _target.clipSoftness));
        }

        private void Lower()
        {
            if (_clip != null) _clip.enabled = false;
            foreach (var c in _raised) if (c != null) c.overrideSorting = false;
            _raised.Clear();
            _orders.Clear();
            foreach (var kv in _tinted) if (kv.Key != null) kv.Key.color = kv.Value;
            _tinted.Clear();
        }
    }
}
