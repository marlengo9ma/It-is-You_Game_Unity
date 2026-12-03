using System.Collections.Generic;
using ItIsYou.Data;
using ItIsYou.Interrogation;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 심문 화면의 '카메라' (2026-12-04 제작자: 고양이 심문은 같은 배경을 쓰되 고양이 쪽으로 확대 · 이동).
    ///
    /// 심문 무대(배경 · 창밖 · 인물 · 테이블)를 묶은 'Stage' 를 통째로 키우고 옮긴다. 주인공 손 · 선택지 · 말풍선은 그대로다.
    /// 지금 심문 중인 용의자가 아래 '장면' 목록의 용의자면 그 장면으로 천천히 다가가고, 끝나면 돌아온다.
    /// 장면마다 어둡게 할 인물(예: 고양이 심문 때 왼쪽에 잘린 세피)과, 말하는 사람별 말풍선 꼬리 자리를 정할 수 있다.
    /// 값은 인스펙터에서 바로 바꿔 볼 수 있다(실행 중에도).
    /// </summary>
    [AddComponentMenu("It is You/Interrogation Camera")]
    public class InterrogationCamera : MonoBehaviour
    {
        [System.Serializable]
        public class TailSpot
        {
            [Tooltip("말하는 사람.")]
            public SpeakerId speaker = SpeakerId.Cat;
            [Tooltip("꼬리의 가로 자리 — 말풍선 왼쪽 끝에서부터(픽셀).")]
            public float x = 150f;
            [Tooltip("꼬리를 좌우로 뒤집는다 (반대쪽을 가리키게).")]
            public bool flipX;
        }

        [System.Serializable]
        public class Shot
        {
            [Tooltip("이 용의자를 심문할 때 (용의자 id, 예: CAT).")]
            public string suspectId = "CAT";
            [Tooltip("확대 배율. 1 이면 그대로.")]
            [Range(1f, 3f)] public float zoom = 1.45f;
            [Tooltip("무대에서 바라볼 곳 (무대 안의 비율 0~1, 왼쪽 아래가 0,0). 예: 고양이 자리.")]
            public Vector2 focus = new Vector2(0.83f, 0.45f);
            [Tooltip("바라볼 곳이 화면(심문 무대 칸)의 어디에 오게 할까 (0~1).")]
            public Vector2 placeAt = new Vector2(0.56f, 0.36f);
            [Tooltip("이 장면에서 어둡게 할 것 (예: 왼쪽에 잘린 세피).")]
            public List<RectTransform> dim = new List<RectTransform>();
            [Tooltip("어둡게 할 밝기 (1 이면 그대로).")]
            [Range(0.2f, 1f)] public float dimBrightness = 0.55f;
            [Tooltip("말하는 사람별 말풍선 꼬리 자리. 목록에 없는 사람은 원래 자리.")]
            public List<TailSpot> tails = new List<TailSpot>();
        }

        [SerializeField] private InterrogationController interrogation;
        [SerializeField] private DialoguePresenter dialogue;
        [Tooltip("키우고 옮길 무대 묶음 (배경 · 창밖 · 인물 · 테이블).")]
        [SerializeField] private RectTransform stage;
        [Tooltip("말풍선 꼬리.")]
        [SerializeField] private RectTransform bubbleTail;
        [Tooltip("다가가고 돌아오는 시간(초).")]
        [SerializeField] private float moveSeconds = 0.9f;
        [SerializeField] private List<Shot> shots = new List<Shot>();

        private Shot _active;
        private float _k, _kTarget;              // 0 = 원래, 1 = 장면
        private Shot _blendShot;                 // 돌아오는 중에도 그 장면 값으로 보간
        private Vector2 _tailBasePos;
        private Vector3 _tailBaseScale;
        private bool _tailCaptured;
        private readonly Dictionary<Graphic, Color> _baseColors = new Dictionary<Graphic, Color>();
        private float _tailX = float.NaN, _tailXTarget;
        private bool _tailFlip;

        public bool IsZoomed => _active != null;

        private void Awake()
        {
            if (interrogation == null) interrogation = FindFirstObjectByType<InterrogationController>(FindObjectsInactive.Include);
            if (dialogue == null) dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (dialogue != null) dialogue.LineStarted += OnLine;
            CaptureTail();
        }

        private void OnDestroy()
        {
            if (dialogue != null) dialogue.LineStarted -= OnLine;
        }

        private void CaptureTail()
        {
            if (_tailCaptured || bubbleTail == null) return;
            _tailBasePos = bubbleTail.anchoredPosition;
            _tailBaseScale = bubbleTail.localScale;
            _tailCaptured = true;
        }

        private Shot FindShot(string suspectId)
        {
            if (string.IsNullOrEmpty(suspectId)) return null;
            foreach (var s in shots) if (s != null && s.suspectId == suspectId) return s;
            return null;
        }

        private void Update()
        {
            var want = interrogation != null ? FindShot(interrogation.CurrentSuspectId) : null;
            if (want != _active)
            {
                if (_active != null) RestoreDim(_active);
                _active = want;
                if (want != null) _blendShot = want;
                _kTarget = want != null ? 1f : 0f;
                if (want == null) ResetTail();
            }

            var step = Time.unscaledDeltaTime / Mathf.Max(0.01f, moveSeconds);
            _k = Mathf.MoveTowards(_k, _kTarget, step);
            ApplyStage();
            ApplyDim();
            ApplyTail();
        }

        private void ApplyStage()
        {
            if (stage == null) return;
            var shot = _blendShot;
            if (shot == null || _k <= 0f)
            {
                stage.localScale = Vector3.one;
                stage.anchoredPosition = Vector2.zero;
                return;
            }
            var e = _k * _k * (3f - 2f * _k);
            var size = stage.rect.size;
            var zoom = Mathf.Lerp(1f, shot.zoom, e);
            var p = new Vector2((shot.focus.x - 0.5f) * size.x, (shot.focus.y - 0.5f) * size.y);
            var q = new Vector2((shot.placeAt.x - 0.5f) * size.x, (shot.placeAt.y - 0.5f) * size.y);
            var offset = Vector2.Lerp(Vector2.zero, q - shot.zoom * p, e);
            stage.localScale = new Vector3(zoom, zoom, 1f);
            stage.anchoredPosition = offset;
        }

        private void ApplyDim()
        {
            var shot = _blendShot;
            if (shot == null || (_k <= 0f && _baseColors.Count == 0)) return;
            var e = _k * _k * (3f - 2f * _k);
            var b = Mathf.Lerp(1f, shot.dimBrightness, e);
            foreach (var rt in shot.dim)
            {
                if (rt == null) continue;
                foreach (var g in rt.GetComponentsInChildren<Graphic>(true))
                {
                    if (g is TMPro.TMP_Text) continue;
                    if (!_baseColors.TryGetValue(g, out var c)) { c = g.color; _baseColors[g] = c; }
                    g.color = new Color(c.r * b, c.g * b, c.b * b, c.a);
                }
            }
            if (_k <= 0f) RestoreDim(shot);
        }

        private void RestoreDim(Shot shot)
        {
            if (_k > 0f) return;   // 돌아오는 동안은 ApplyDim 이 서서히 밝힌다
            foreach (var kv in _baseColors) if (kv.Key != null) kv.Key.color = kv.Value;
            _baseColors.Clear();
        }

        // ------------------------------------------------------------ 말풍선 꼬리

        private void OnLine(DialogueLine line)
        {
            if (line == null || _active == null || bubbleTail == null) return;
            CaptureTail();
            foreach (var t in _active.tails)
            {
                if (t == null || t.speaker != line.Speaker) continue;
                _tailXTarget = t.x;
                _tailFlip = t.flipX;
                if (float.IsNaN(_tailX)) _tailX = _tailBasePos.x;
                return;
            }
        }

        private void ApplyTail()
        {
            if (bubbleTail == null || float.IsNaN(_tailX)) return;
            _tailX = Mathf.MoveTowards(_tailX, _tailXTarget, Time.unscaledDeltaTime * 1600f);
            bubbleTail.anchoredPosition = new Vector2(_tailX, _tailBasePos.y);
            var sx = Mathf.Abs(_tailBaseScale.x) * (_tailFlip ? -1f : 1f);
            bubbleTail.localScale = new Vector3(sx, _tailBaseScale.y, _tailBaseScale.z);
        }

        private void ResetTail()
        {
            if (bubbleTail == null || !_tailCaptured) return;
            bubbleTail.anchoredPosition = _tailBasePos;
            bubbleTail.localScale = _tailBaseScale;
            _tailX = float.NaN;
        }
    }
}
