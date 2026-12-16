using ItIsYou.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 대화 화면에 서 있는 인물의 '말하는 사람' 연출 (2026-12-01).
    ///
    /// · 다른 사람이 말하는 동안(주인공 대사 · 속마음 포함)에는 조금 어두워지고 작아지며 뒤로 빠진다(발끝은 제자리).
    ///   지문 줄에서만 그대로 둔다.
    /// · 대사 줄에 '튀어 오름(hop)'을 켜 둔 줄에서만, 이 인물이 말할 때 살짝 튀어 오른다 (2026-12-01 제작자: 경우별 움직임은 빼고 이것만).
    ///
    /// 인물 자리(Sepi_Placeholder · Cat_Placeholder)에 붙인다. 자리의 위치 · 크기는 실행 중에 기억해 둔 값에
    /// 더하기만 하므로 UI 편집기로 옮겨 둔 자리는 그대로다. 밝기는 자리 안의 Image · RawImage(Live2D 그림 포함) 색에 곱한다.
    /// 값은 인스펙터에서 바로 바꿔 볼 수 있다 — 씬을 다시 만들면(메뉴 5) 기본값으로 돌아간다.
    /// </summary>
    [AddComponentMenu("It is You/Speaker Focus")]
    public class SpeakerFocus : MonoBehaviour
    {
        [SerializeField] private DialoguePresenter dialogue;
        [Tooltip("이 자리에 서 있는 인물.")]
        [SerializeField] private SpeakerId speaker = SpeakerId.Assistant;

        [Header("말하지 않을 때 (뒤로 빠짐)")]
        [Tooltip("밝기 배율. 1 이면 그대로.")]
        [Range(0.3f, 1f)] [SerializeField] private float idleBrightness = 0.62f;
        [Tooltip("크기 배율 — 조금 작아지며 뒤로 빠져 보인다.")]
        [Range(0.85f, 1f)] [SerializeField] private float idleScale = 0.985f;   // 2026-12-16 제작자: 크기 차이를 줄임 (예전 0.97)
        [Tooltip("말하는 사람으로 바뀌거나 빠질 때 걸리는 시간(초).")]
        [SerializeField] private float blendSeconds = 0.22f;
        [Tooltip("지문 줄에서도 어둡게 할까.")]
        [SerializeField] private bool dimOnNarration = false;
        [Tooltip("주인공 속마음 줄에서도 어둡게 할까.")]
        [SerializeField] private bool dimOnInner = true;

        [Header("말할 때 (튀어 오름 — 대사 줄의 '튀어 오름' 칸을 켠 줄만)")]
        [Tooltip("튀어 오르는 높이(픽셀).")]
        [SerializeField] private float hopHeight = 10f;
        [SerializeField] private float hopSeconds = 0.28f;

        private RectTransform _rt;
        private Vector2 _basePos;
        private Vector3 _baseScale;
        private Graphic[] _graphics;
        private Color[] _baseColors;
        private bool _captured;

        private float _focus = 1f, _focusTarget = 1f;
        private float _hopStart = -1f;

        private void Awake()
        {
            if (dialogue == null) dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (dialogue != null)
            {
                dialogue.LineStarted += OnLine;
                dialogue.SequenceStarted += OnSequence;
            }
            Capture();
        }

        private void OnDestroy()
        {
            if (dialogue == null) return;
            dialogue.LineStarted -= OnLine;
            dialogue.SequenceStarted -= OnSequence;
        }

        private void OnDisable()
        {
            // 화면이 꺼질 때는 원래 모습으로 두고 나간다 — 다음에 켜질 때 바로 맞춘다.
            if (_captured) Apply(_focusTarget, 0f);
            _hopStart = -1f;
        }

        private void Capture()
        {
            if (_captured) return;
            _rt = transform as RectTransform;
            if (_rt == null) return;
            _basePos = _rt.anchoredPosition;
            _baseScale = _rt.localScale;
            _graphics = GetComponentsInChildren<Graphic>(true);
            _baseColors = new Color[_graphics.Length];
            for (int i = 0; i < _graphics.Length; i++) _baseColors[i] = _graphics[i].color;
            _captured = true;
        }

        // ------------------------------------------------------------ 대사

        private void OnSequence(DialogueSequence _) { }

        private void OnLine(DialogueLine line)
        {
            if (line == null) return;
            Capture();
            var who = line.Speaker;
            var mine = who == speaker;
            var neutral = (who == SpeakerId.Narration && !dimOnNarration) || (who == SpeakerId.Inner && !dimOnInner) || who == SpeakerId.System;
            _focusTarget = mine || neutral ? 1f : 0f;
            // 화면이 꺼져 있으면 바로 맞춘다(다음에 보일 때 서서히 바뀌지 않게).
            if (!isActiveAndEnabled) { _focus = _focusTarget; Apply(_focus, 0f); return; }
            if (mine && line.Hop) _hopStart = Time.unscaledTime;
        }

        // ------------------------------------------------------------ 매 프레임

        private void LateUpdate()
        {
            if (!_captured) return;
            var dt = Time.unscaledDeltaTime;
            _focus = Mathf.MoveTowards(_focus, _focusTarget, dt / Mathf.Max(0.01f, blendSeconds));

            float y = 0f;
            if (_hopStart >= 0f)
            {
                var t = Time.unscaledTime - _hopStart;
                y = Hop(t, hopSeconds, hopHeight);
                if (t >= hopSeconds) _hopStart = -1f;
            }
            Apply(_focus, y);
        }

        /// <summary>위로 튀었다가 내려온다(포물선).</summary>
        private static float Hop(float t, float seconds, float height)
        {
            if (t >= seconds || seconds <= 0f) return 0f;
            var k = t / seconds;
            return 4f * height * k * (1f - k);
        }

        private void Apply(float focus, float y)
        {
            if (_rt == null) return;
            var s = Mathf.Lerp(idleScale, 1f, focus);
            // 발끝은 제자리 — 작아진 만큼 아래로 내린다.
            var h = _rt.rect.height * _baseScale.y;
            var keepFeet = -(1f - s) * h * _rt.pivot.y;
            _rt.anchoredPosition = _basePos + new Vector2(0f, keepFeet + y);
            _rt.localScale = _baseScale * s;

            var b = Mathf.Lerp(idleBrightness, 1f, focus);
            for (int i = 0; i < _graphics.Length; i++)
            {
                var g = _graphics[i];
                if (g == null || g is TMPro.TMP_Text) continue;
                var c = _baseColors[i];
                g.color = new Color(c.r * b, c.g * b, c.b * b, c.a);
            }
        }
    }
}
