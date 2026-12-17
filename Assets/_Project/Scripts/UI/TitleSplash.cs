using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ItIsYou.UI
{
    /// <summary>
    /// 게임을 켰을 때의 팀 로고 화면 (2026-12-03).
    ///
    /// 순서 (2026-12-03 제작자): 검은 화면 → 로고가 서서히 나타남(<see cref="logoFadeInSeconds"/>) → 머묾(<see cref="logoHoldSeconds"/>)
    /// → 검은 화면 위에서 로고가 먼저 사라짐(<see cref="logoFadeOutSeconds"/>) → 잠깐 검은 화면(<see cref="blackPauseSeconds"/>)
    /// → 검은 막이 서서히 걷히며 타이틀 화면(<see cref="revealSeconds"/>). 걷히기 시작할 때 타이틀 배경음이
    /// <see cref="soundFadeInSeconds"/> 동안 천천히 커진다 (사운드 표의 '씬이 열릴 때 · Title' 줄).
    ///
    /// 게임을 켠 뒤 처음 한 번만 나온다 — 게임 도중 타이틀로 돌아오면 바로 타이틀이 보인다.
    /// 로고가 보이는 동안 화면을 누르거나 키를 누르면 로고가 바로 사라지기 시작한다.
    /// 로고 그림은 아트 세트의 teamLogo(메뉴 3 · 5 로 다시 만들 때 들어감) 또는 이 오브젝트 아래 Logo 의 Image 에 직접 넣는다.
    /// </summary>
    [AddComponentMenu("It is You/Title Splash")]
    [RequireComponent(typeof(CanvasGroup))]
    public class TitleSplash : MonoBehaviour
    {
        /// <summary>검은 막이 걷히기 시작했다 — 인자는 소리가 커지는 시간(초).</summary>
        public static event Action<float> Revealing;

        /// <summary>로고를 보여 주는 중이라 타이틀 소리를 아직 내지 않는다.</summary>
        public static bool Holding { get; private set; }

        private static bool _playedThisRun;

        // 에디터에서 플레이를 다시 누를 때마다 처음 켠 것으로 본다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _playedThisRun = false; Holding = false; Revealing = null; }

        [Tooltip("로고 그림. 비어 있으면 안내 글이 대신 보인다.")]
        [SerializeField] private Image logo;
        [Tooltip("로고가 없을 때 보이는 안내 글.")]
        [SerializeField] private GameObject placeholder;

        [Header("시간 (초)")]
        [Tooltip("로고가 검은 화면에서 서서히 나타나는 시간.")]
        [SerializeField] private float logoFadeInSeconds = 2f;
        [Tooltip("로고가 다 나타난 뒤 머무는 시간.")]
        [SerializeField] private float logoHoldSeconds = 2f;
        [Tooltip("검은 화면 위에서 로고가 서서히 사라지는 시간.")]
        [SerializeField] private float logoFadeOutSeconds = 1f;
        [Tooltip("로고가 사라진 뒤 타이틀이 나오기 전까지 검은 화면으로 쉬는 시간.")]
        [SerializeField] private float blackPauseSeconds = 0.5f;
        [Tooltip("검은 막이 걷히며 타이틀 화면이 나오는 시간.")]
        [SerializeField] private float revealSeconds = 2f;
        [Tooltip("타이틀 배경음이 커지는 시간.")]
        [SerializeField] private float soundFadeInSeconds = 3f;

        [Header("팀 로고 영상 (2026-12-14 제작자)")]
        [Tooltip("StreamingAssets 아래 영상 파일 경로(예: Video/TeamLogo.mp4). 있으면 그림 로고 대신 영상을 튼다. 비우면 그림 로고.")]
        [SerializeField] private string videoFile = "Video/TeamLogo_intro.mp4";
        [Tooltip("영상이 그려질 판.")]
        [SerializeField] private RawImage videoImage;
        [Tooltip("영상 뒤 바탕 — 영상의 배경색과 같게.")]
        [SerializeField] private Graphic videoBackground;
        [Tooltip("영상 판과 바탕을 함께 서서히 보이게 하는 묶음.")]
        [SerializeField] private CanvasGroup videoGroup;
        [Tooltip("검은 화면에서 영상 화면(바탕 + 영상)이 서서히 나타나는 시간.")]
        [SerializeField] private float videoFadeInSeconds = 1.2f;
        [Tooltip("영상이 끝난 뒤 마지막 장면(로고)에서 멈춰 머무는 시간.")]
        [SerializeField] private float videoHoldLastFrameSeconds = 0f;
        [Tooltip("영상 중 클릭(또는 키)하면 이 시점(초)으로 건너뛴 뒤 끝까지 보고 넘어간다. 이미 지났으면 바로 넘어간다. 음수면 클릭 시 바로 넘어간다.")]
        [SerializeField] private float videoSkipToSeconds = 4f;
        [Tooltip("영상 소리 크기(전체 음량 · 효과음 음량에 곱한다).")]
        [Range(0f, 1f)] [SerializeField] private float videoVolume = 0.5f;
        [Tooltip("영상 가장자리를 바탕색으로 부드럽게 덮는 폭(영상 크기에 대한 비율). 영상과 바탕의 미세한 색 차이로 네모 테두리가 보이지 않게 한다. 0 이면 끈다.")]
        [Range(0f, 0.3f)] [SerializeField] private float videoEdgeFeather = 0f;

        [Tooltip("켜면 게임을 켤 때마다가 아니라 타이틀에 올 때마다 나온다(시험용).")]
        [SerializeField] private bool everyTime;

        private CanvasGroup _group;
        private CanvasGroup _logoGroup;
        private enum Stage { LogoIn, LogoHold, LogoOut, Pause, Reveal }
        private Stage _stage;
        private float _t;
        private bool _revealing;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_playedThisRun && !everyTime)
            {
                gameObject.SetActive(false);
                Holding = false;
                return;
            }
            _playedThisRun = true;
            Holding = true;
            _group.alpha = 1f;
            _group.blocksRaycasts = true;

            var hasLogo = logo != null && logo.sprite != null;
            if (logo != null) logo.enabled = hasLogo;
            if (placeholder != null) placeholder.SetActive(!hasLogo);
            var shown = hasLogo ? logo.gameObject : placeholder;
            if (shown != null)
            {
                _logoGroup = shown.GetComponent<CanvasGroup>();
                if (_logoGroup == null) _logoGroup = shown.AddComponent<CanvasGroup>();
            }
            if (_logoGroup != null) _logoGroup.alpha = 0f;

            if (videoGroup != null) videoGroup.alpha = 0f;
            if (!string.IsNullOrEmpty(videoFile) && videoImage != null) StartVideo();
        }

        // ---------------------------------------------------------------- 영상

        private VideoPlayer _player;
        private RenderTexture _rt;
        private bool _videoMode;
        private bool _videoEnded;
        private float _videoClock;
        private double _lastVideoTime;
        private float _stall;
        private bool _retriedMuted;

        /// <summary>
        /// 영상 모드 — 검은 화면에서 (영상 배경색 바탕 + 영상)이 서서히 나타나며 재생되고, 끝나면 마지막 장면(로고)에서
        /// 멈춘 채 잠깐 머물렀다가, 타이틀 화면으로 서서히 바뀐다. 영상을 못 틀면 그림 로고 방식으로 돌아간다.
        /// </summary>
        private void StartVideo()
        {
            _videoMode = true;
            if (logo != null) logo.enabled = false;
            if (placeholder != null) placeholder.SetActive(false);
            _logoGroup = null;

            _rt = new RenderTexture(1920, 1080, 0) { name = "TeamLogoVideo" };
            videoImage.texture = _rt;
            videoImage.color = new Color(1f, 1f, 1f, 0f);   // 첫 장면이 그려지기 전에는 바탕만 보인다

            AddEdgeFeather();

            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = false;
            _player.waitForFirstFrame = true;
            _player.skipOnDrop = true;
            _player.source = VideoSource.Url;
            _player.url = System.IO.Path.Combine(Application.streamingAssetsPath, videoFile);
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _rt;
            _player.audioOutputMode = VideoAudioOutputMode.Direct;
            // 2026-12-17 제작자: 웹에서는 소리를 끈 채로 튼다 — 브라우저는 화면을 한 번도 누르기 전에는 소리 있는 영상의
            // 자동 재생을 막는다(처음 여는 사이트에서 로고가 빈 화면으로 보였다). 소리 설정은 준비(Prepare) 전에 정해야 먹는다.
            if (Application.platform == RuntimePlatform.WebGLPlayer) _player.audioOutputMode = VideoAudioOutputMode.None;
            SetVideoVolume();
            _player.loopPointReached += _ => _videoEnded = true;
            _player.errorReceived += (_, msg) => { Debug.LogWarning("[It is You] 팀 로고 영상을 틀지 못해 그림 로고로 넘어갑니다 — " + msg); FallbackToImage(); };
            _player.prepareCompleted += p => p.Play();
            _player.Prepare();
        }

        private Texture2D _featherTex;

        /// <summary>영상 둘레에 바탕색 → 투명으로 번지는 테를 얹는다.</summary>
        private void AddEdgeFeather()
        {
            if (videoEdgeFeather <= 0f || videoBackground == null) return;
            const int w = 192, h = 108;
            _featherTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TeamLogoFeather" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var u = (x + 0.5f) / w; var v = (y + 0.5f) / h;
                var d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v) * h / (float)w);   // 가장자리까지 거리(가로 기준 비율)
                var k = Mathf.Clamp01(d / videoEdgeFeather);
                k = k * k * (3f - 2f * k);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * (1f - k)));
            }
            _featherTex.SetPixels32(px);
            _featherTex.Apply();

            var go = new GameObject("EdgeFeather", typeof(RectTransform));
            go.transform.SetParent(videoImage.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-2f, -2f); rt.offsetMax = new Vector2(2f, 2f);
            var img = go.AddComponent<RawImage>();
            img.texture = _featherTex;
            img.color = videoBackground.color;
            img.raycastTarget = false;
        }

        private void SetVideoVolume()
        {
            if (_player == null) return;
            if (!ItIsYou.Core.GameSettings.Loaded) ItIsYou.Core.GameSettings.Load();
            var v = ItIsYou.Core.GameSettings.Muted ? 0f
                : Mathf.Clamp01(ItIsYou.Core.GameSettings.MasterVolume * ItIsYou.Core.GameSettings.SfxVolume * videoVolume);
            for (ushort i = 0; i < 8; i++) _player.SetDirectAudioVolume(i, v);
        }

        private void FallbackToImage()
        {
            if (!_videoMode) return;
            _videoMode = false;
            if (_player != null) _player.Stop();
            if (videoGroup != null) videoGroup.alpha = 0f;
            var hasLogo = logo != null && logo.sprite != null;
            if (logo != null) logo.enabled = hasLogo;
            if (placeholder != null) placeholder.SetActive(!hasLogo);
            var shown = hasLogo ? logo.gameObject : placeholder;
            if (shown != null)
            {
                _logoGroup = shown.GetComponent<CanvasGroup>();
                if (_logoGroup == null) _logoGroup = shown.AddComponent<CanvasGroup>();
                _logoGroup.alpha = 0f;
            }
            Go(Stage.LogoIn);
        }

        private void UpdateVideo()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _videoClock += dt;

            if (_stage == Stage.Reveal) return;

            // 화면이 서서히 나타난다 (영상은 그동안 이미 흐른다).
            if (videoGroup != null) videoGroup.alpha = Smooth(_videoClock / Mathf.Max(0.01f, videoFadeInSeconds));
            if (_player != null && videoImage.color.a < 1f && (_player.frame > 0 || _player.time > 0.0))
                videoImage.color = Color.white;

            if (Pressed())
            {
                // 2026-12-14 제작자: 클릭하면 로고가 완성되는 4초 부근으로 건너뛰고, 나머지를 본 뒤 넘어간다.
                var canSeek = videoSkipToSeconds >= 0f && _player != null && _player.isPrepared && !_videoEnded
                              && _player.time < videoSkipToSeconds - 0.05 && (_player.length <= 0 || videoSkipToSeconds < _player.length);
                if (canSeek)
                {
                    _player.time = videoSkipToSeconds;
                    _lastVideoTime = videoSkipToSeconds;
                    _stall = 0f;
                    if (videoGroup != null && videoGroup.alpha < 1f) _videoClock = Mathf.Max(_videoClock, videoFadeInSeconds);
                }
                else { _videoEnded = true; if (_player != null) _player.Pause(); BeginReveal(); return; }
            }

            if (!_videoEnded)
            {
                // 브라우저가 소리 때문에 자동 재생을 막으면 시간이 흐르지 않는다 — 소리를 끄고 한 번 더, 그래도 안 되면 그림 로고.
                if (_player != null && _player.isPrepared)
                {
                    if (_player.time > _lastVideoTime + 0.001) { _lastVideoTime = _player.time; _stall = 0f; }
                    else _stall += dt;
                    if (_stall > 1.5f)
                    {
                        if (!_retriedMuted)
                        {
                            _retriedMuted = true; _stall = 0f;
                            _player.audioOutputMode = VideoAudioOutputMode.None;
                            _player.Play();
                        }
                        else { FallbackToImage(); return; }
                    }
                    // 끝 알림이 오지 않는 경우를 위한 안전장치.
                    if (_player.length > 0 && _player.time >= _player.length - 0.05) _videoEnded = true;
                }
                else if (_videoClock > 6f) { FallbackToImage(); return; }
                if (_videoEnded) _t = 0f;
                return;
            }

            // 끝났다 — 마지막 장면(로고)에서 멈춘 채 머문다. RenderTexture 에 마지막 프레임이 남아 있다.
            if (_player != null && _player.isPlaying) _player.Pause();
            _t += dt;
            if (_t >= videoHoldLastFrameSeconds) BeginReveal();
        }

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_featherTex != null) Destroy(_featherTex);
        }

        private void OnDisable()
        {
            if (Holding && !_revealing) { Holding = false; Revealing?.Invoke(0f); }
        }

        private void Update()
        {
            if (_videoMode && _stage != Stage.Reveal) { UpdateVideo(); return; }

            // 첫 프레임은 씬을 불러온 시간이 통째로 들어오므로 한 프레임에 흐르는 시간을 1/30초로 묶는다.
            _t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

            switch (_stage)
            {
                case Stage.LogoIn:
                    SetLogo(Ratio(logoFadeInSeconds));
                    if (Pressed()) { Go(Stage.LogoOut, startFrom: _logoGroup != null ? _logoGroup.alpha : 1f); break; }
                    if (_t >= logoFadeInSeconds) Go(Stage.LogoHold);
                    break;

                case Stage.LogoHold:
                    SetLogo(1f);
                    if (_t >= logoHoldSeconds || Pressed()) Go(Stage.LogoOut);
                    break;

                case Stage.LogoOut:
                    SetLogo(_outFrom * (1f - Ratio(logoFadeOutSeconds)));
                    if (_t >= logoFadeOutSeconds) Go(Stage.Pause);
                    break;

                case Stage.Pause:
                    SetLogo(0f);
                    if (_t >= blackPauseSeconds) BeginReveal();
                    break;

                case Stage.Reveal:
                    _group.alpha = 1f - Ratio(revealSeconds);
                    if (_t >= revealSeconds)
                    {
                        _group.alpha = 0f;
                        _group.blocksRaycasts = false;
                        gameObject.SetActive(false);
                    }
                    break;
            }
        }

        private float _outFrom = 1f;

        private void Go(Stage next, float startFrom = 1f)
        {
            _stage = next;
            _t = 0f;
            if (next == Stage.LogoOut) _outFrom = startFrom;
        }

        private float Ratio(float seconds) => seconds <= 0f ? 1f : Smooth(_t / seconds);

        private void SetLogo(float a)
        {
            if (_logoGroup != null) _logoGroup.alpha = a;
        }

        private void BeginReveal()
        {
            _revealing = true;
            Go(Stage.Reveal);
            Holding = false;
            Revealing?.Invoke(soundFadeInSeconds);
        }

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private static bool Pressed()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.anyKey.wasPressedThisFrame;
        }
    }
}
