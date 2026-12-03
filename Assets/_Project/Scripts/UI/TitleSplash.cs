using System;
using UnityEngine;
using UnityEngine.UI;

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
        }

        private void OnDisable()
        {
            if (Holding && !_revealing) { Holding = false; Revealing?.Invoke(0f); }
        }

        private void Update()
        {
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
