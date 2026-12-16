using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 마우스 커서 상태.
    ///
    /// 기획서: 상호작용 가능한 오브젝트 위에서는 "기존-펜촉 &gt; 깜빡이는 눈의 형태"로 바뀌고,
    /// 심문 중 리액션이 나타났을 때 용의자 위에서도 커서가 일시적으로 바뀐다.
    ///
    /// 커서가 이 게임에서는 "지금 볼 수 있다"는 유일한 신호라, 상태를 한 곳에서 관리한다.
    /// 여러 곳에서 동시에 요청이 들어올 수 있으므로 우선순위를 둔다.
    /// </summary>
    [AddComponentMenu("It is You/Cursor Controller")]
    public class CursorController : MonoBehaviour
    {
        public enum CursorState
        {
            /// <summary>기본 상태 — 만년필 펜촉.</summary>
            Pen = 0,
            /// <summary>상호작용 가능 — 깜빡이는 눈.</summary>
            Eye = 1,
            /// <summary>리액션 수집 가능 — 가장 강한 신호.</summary>
            Reaction = 2
        }

        [Header("커서 이미지")]
        [SerializeField] private Texture2D penCursor;
        [SerializeField] private Texture2D eyeCursor;
        [SerializeField] private Texture2D reactionCursor;

        [Header("핫스팟")]
        [SerializeField] private Vector2 penHotspot = Vector2.zero;
        [SerializeField] private Vector2 eyeHotspot = new Vector2(16f, 16f);
        [SerializeField] private Vector2 reactionHotspot = new Vector2(16f, 16f);

        [Header("깜빡임")]
        [Tooltip("눈 커서가 깜빡이는 주기(초). 0이면 깜빡이지 않는다.")]
        [SerializeField] private float blinkInterval = 0.6f;

        [SerializeField] private Texture2D eyeCursorBlink;

        [Header("눈 깜빡임 (2026-12-16)")]
        [Tooltip("눈을 뜬 그림부터 감은 그림까지 차례로. 채워 두면 위의 깜빡임 대신 1>2>3>4>3>2>1 로 감았다 뜬다.")]
        [SerializeField] private System.Collections.Generic.List<Texture2D> eyeFrames = new System.Collections.Generic.List<Texture2D>();
        [Tooltip("한 장면이 머무는 시간(초).")]
        [SerializeField] private float eyeFrameSeconds = 0.055f;
        [Tooltip("눈을 다 감은 그림에서 조금 더 머무는 시간(초).")]
        [SerializeField] private float eyeClosedHoldSeconds = 0.06f;
        [Tooltip("눈을 뜬 채로 머무는 시간(초) — 그 뒤 다시 깜빡인다.")]
        [SerializeField] private float eyeOpenHoldSeconds = 2f;

        [Header("눈 커서 색 (2026-12-16)")]
        [Tooltip("켜면 눈 커서 그림의 색을 아래 색으로 바꾼다(모양 · 투명도는 그대로).")]
        [SerializeField] private bool tintEye = true;
        [Tooltip("평소 색 — 탁하고 진한 남색.")]
        [SerializeField] private Color eyeColor = new Color32(0x2A, 0x2D, 0x3F, 0xFF);
        [Tooltip("어두운 화면 위에서의 색 — 밝은 크림색.")]
        [SerializeField] private Color eyeColorOnDark = new Color32(0xED, 0xE3, 0xC8, 0xFF);
        [Tooltip("커서 아래 화면의 밝기가 이보다 어두우면 밝은 색으로 바꾼다 (0~1).")]
        [Range(0f, 1f)] [SerializeField] private float darkBelow = 0.28f;
        [Tooltip("다시 진한 색으로 돌아오는 밝기 — 경계에서 깜빡거리지 않게 조금 높게.")]
        [Range(0f, 1f)] [SerializeField] private float lightAbove = 0.36f;
        [Tooltip("커서 아래 밝기를 재는 간격(초).")]
        [SerializeField] private float sampleSeconds = 0.25f;

        private readonly System.Collections.Generic.List<Texture2D> _eyeNavy = new System.Collections.Generic.List<Texture2D>();
        private readonly System.Collections.Generic.List<Texture2D> _eyeLight = new System.Collections.Generic.List<Texture2D>();
        private bool _onDark;
        private Texture2D _probe;

        private int _eyeStep;          // 0 = 뜬 채 머무는 중, 1.. = 깜빡이는 순서
        private float _eyeClock;
        private Texture2D _eyeShown;

        private CursorState _state = CursorState.Pen;
        private bool _hoverInteractable;
        private bool _reactionAvailable;
        private float _blinkTimer;
        private bool _blinkOn;

        public CursorState State => _state;

        private void Start()
        {
            BuildTints();
            Apply(true);
            if (tintEye) StartCoroutine(SampleLoop());
        }

        private void OnDestroy()
        {
            foreach (var t in _eyeNavy) if (t != null) Destroy(t);
            foreach (var t in _eyeLight) if (t != null) Destroy(t);
            if (_probe != null) Destroy(_probe);
            foreach (var t in _scaled.Values) if (t != null) Destroy(t);
        }

        /// <summary>눈 그림마다 남색 · 크림색 판을 하나씩 만든다(알파는 원본 그대로).</summary>
        private void BuildTints()
        {
            _eyeNavy.Clear(); _eyeLight.Clear();
            if (!tintEye) return;
            var src = HasEyeFrames ? eyeFrames : new System.Collections.Generic.List<Texture2D> { eyeCursor };
            foreach (var s in src)
            {
                _eyeNavy.Add(Tint(s, eyeColor));
                _eyeLight.Add(Tint(s, eyeColorOnDark));
            }
        }

        private static Texture2D Tint(Texture2D src, Color c)
        {
            if (src == null || !src.isReadable) return src;   // 읽을 수 없으면 원본 그대로
            var px = src.GetPixels32();
            var col = (Color32)c;
            for (int i = 0; i < px.Length; i++) { var a = px[i].a; px[i] = col; px[i].a = a; }
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { name = src.name + "_tint", filterMode = src.filterMode, wrapMode = TextureWrapMode.Clamp };
#if UNITY_EDITOR
            t.alphaIsTransparency = true;
#endif
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>i 번째 눈 그림 — 색을 입힌 판이 있으면 그것.</summary>
        private Texture2D EyeTex(int i)
        {
            var list = _onDark ? _eyeLight : _eyeNavy;
            if (tintEye && i >= 0 && i < list.Count && list[i] != null) return list[i];
            if (HasEyeFrames) return eyeFrames[Mathf.Clamp(i, 0, eyeFrames.Count - 1)];
            return eyeCursor;
        }

        /// <summary>커서 아래 화면의 밝기를 가끔 잰다 — 어두우면 크림색, 밝으면 남색.</summary>
        private System.Collections.IEnumerator SampleLoop()
        {
            var wait = new WaitForEndOfFrame();
            while (true)
            {
                yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, sampleSeconds));
                if (_state != CursorState.Eye) continue;
                yield return wait;
                var lum = SampleUnderMouse();
                if (lum < 0f) continue;
                var dark = _onDark ? lum < lightAbove : lum < darkBelow;
                if (dark == _onDark) continue;
                _onDark = dark;
                _eyeShown = null;
                var idx = HasEyeFrames && _eyeStep > 0 ? EyeFrameAt(_eyeStep) : 0;
                var tex = EyeTex(idx);
                _eyeShown = tex;
                SetCursor(tex, eyeHotspot);
            }
        }

        private float SampleUnderMouse()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return -1f;
            var p = mouse.position.ReadValue();
            const int n = 8;
            var x = Mathf.Clamp((int)p.x - n / 2, 0, Mathf.Max(0, Screen.width - n));
            var y = Mathf.Clamp((int)p.y - n / 2, 0, Mathf.Max(0, Screen.height - n));
            if (Screen.width < n || Screen.height < n) return -1f;
            if (_probe == null) _probe = new Texture2D(n, n, TextureFormat.RGB24, false);
            try
            {
                _probe.ReadPixels(new Rect(x, y, n, n), 0, 0, false);
                _probe.Apply(false);
            }
            catch { return -1f; }
            var px = _probe.GetPixels32();
            float sum = 0f;
            foreach (var c in px) sum += (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
            return sum / px.Length;
        }

        /// <summary>상호작용 가능한 대상 위에 있는지.</summary>
        public void SetHoveringInteractable(bool value)
        {
            if (_hoverInteractable == value) return;
            _hoverInteractable = value;
            Resolve();
        }

        /// <summary>리액션 수집 창이 열려 있고 커서가 그 대상 위에 있는지.</summary>
        public void SetReactionAvailable(bool value)
        {
            if (_reactionAvailable == value) return;
            _reactionAvailable = value;
            Resolve();
        }

        /// <summary>페이즈 전환 등에서 모든 상태를 내린다.</summary>
        public void ResetState()
        {
            _hoverInteractable = false;
            _reactionAvailable = false;
            Resolve();
        }

        private void Resolve()
        {
            // 리액션이 가장 강한 신호다. 놓치면 되돌릴 수 없는 수집 기회라서.
            var next = _reactionAvailable ? CursorState.Reaction
                : _hoverInteractable ? CursorState.Eye
                : CursorState.Pen;

            if (next == _state) return;
            _state = next;
            _blinkTimer = 0f;
            _blinkOn = false;
            _eyeStep = 0; _eyeClock = 0f; _eyeShown = null;   // 눈은 뜬 채로 시작
            Apply(true);
        }

        private bool HasEyeFrames => eyeFrames != null && eyeFrames.Count > 1 && eyeFrames[0] != null;

        /// <summary>깜빡이는 순서 — 0,1,2,3,2,1,0 (그림 번호). 0 이면 뜬 눈.</summary>
        private int EyeFrameAt(int step)
        {
            var n = eyeFrames.Count;               // 예: 4 → 순서 길이 2n-1 = 7
            var len = 2 * n - 1;
            var i = Mathf.Clamp(step - 1, 0, len - 1);
            return i < n ? i : (len - 1 - i);
        }

        private void TickEyeFrames()
        {
            _eyeClock += Time.unscaledDeltaTime;
            var n = eyeFrames.Count;
            var len = 2 * n - 1;
            if (_eyeStep == 0)
            {
                if (_eyeClock < eyeOpenHoldSeconds) return;
                _eyeClock = 0f; _eyeStep = 1;
            }
            else
            {
                var frame = EyeFrameAt(_eyeStep);
                var hold = eyeFrameSeconds + (frame == n - 1 ? eyeClosedHoldSeconds : 0f);
                if (_eyeClock < hold) return;
                _eyeClock = 0f;
                _eyeStep++;
                if (_eyeStep > len) _eyeStep = 0;   // 다 떴다 — 뜬 채로 머문다
            }
            var tex = EyeTex(_eyeStep == 0 ? 0 : EyeFrameAt(_eyeStep));
            if (tex != null && tex != _eyeShown) { _eyeShown = tex; SetCursor(tex, eyeHotspot); }
        }

        private void Update()
        {
            if (_state == CursorState.Eye && HasEyeFrames) { TickEyeFrames(); return; }
            if (_state != CursorState.Eye || blinkInterval <= 0f || eyeCursorBlink == null) return;

            _blinkTimer += Time.unscaledDeltaTime;
            if (_blinkTimer < blinkInterval) return;

            _blinkTimer = 0f;
            _blinkOn = !_blinkOn;
            Apply(false);
        }

        private void Apply(bool force)
        {
            switch (_state)
            {
                case CursorState.Reaction:
                    SetCursor(reactionCursor, reactionHotspot);
                    break;
                case CursorState.Eye:
                    var tex = HasEyeFrames || tintEye ? EyeTex(0) : (_blinkOn && eyeCursorBlink != null) ? eyeCursorBlink : eyeCursor;
                    _eyeShown = tex;
                    SetCursor(tex, eyeHotspot);
                    break;
                default:
                    SetCursor(penCursor, penHotspot);
                    break;
            }
        }

        [Header("크기 (2026-12-16)")]
        [Tooltip("모든 커서 그림의 크기 배율 — 0.5 면 절반. 원본 그림은 그대로 두고 실행 중에 줄인 판을 쓴다.")]
        [Range(0.25f, 1f)] [SerializeField] private float cursorScale = 1f;   // 2026-12-16 제작자: 줄인 것 되돌림 (1 = 원래 크기)

        private readonly System.Collections.Generic.Dictionary<Texture2D, Texture2D> _scaled = new System.Collections.Generic.Dictionary<Texture2D, Texture2D>();

        /// <summary>줄인 판 — 칸마다 평균을 내어 줄인다(가장자리가 거칠어지지 않게).</summary>
        private Texture2D Scaled(Texture2D src)
        {
            if (src == null || cursorScale >= 0.999f || !src.isReadable) return src;
            if (_scaled.TryGetValue(src, out var done) && done != null) return done;
            var w = Mathf.Max(4, Mathf.RoundToInt(src.width * cursorScale));
            var h = Mathf.Max(4, Mathf.RoundToInt(src.height * cursorScale));
            var sp = src.GetPixels32();
            var dp = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = x * src.width / w, x1 = Mathf.Max(x0 + 1, (x + 1) * src.width / w);
                int y0 = y * src.height / h, y1 = Mathf.Max(y0 + 1, (y + 1) * src.height / h);
                float r = 0, g = 0, b = 0, a = 0; int n = 0;
                for (int yy = y0; yy < y1; yy++)
                for (int xx = x0; xx < x1; xx++)
                {
                    var c = sp[yy * src.width + xx];
                    var ca = c.a / 255f;
                    r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca; n++;
                }
                dp[y * w + x] = a > 0.0001f
                    ? new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)Mathf.RoundToInt(a / n * 255f))
                    : new Color32(0, 0, 0, 0);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = src.name + "_half", wrapMode = TextureWrapMode.Clamp };
#if UNITY_EDITOR
            t.alphaIsTransparency = true;
#endif
            t.SetPixels32(dp);
            t.Apply(false, false);
            _scaled[src] = t;
            return t;
        }

        private void SetCursor(Texture2D texture, Vector2 hotspot)
        {
            var scaled = Scaled(texture);
            if (scaled != texture && texture != null) hotspot *= scaled.width / (float)texture.width;
            texture = scaled;
            // 텍스처가 아직 없어도 게임은 돌아가야 한다. 기본 커서로 떨어진다.
            Cursor.SetCursor(texture, texture != null ? hotspot : Vector2.zero, CursorMode.Auto);
        }
    }
}
