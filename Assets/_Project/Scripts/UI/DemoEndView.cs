using System.Collections;
using ItIsYou.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 데모 종료 화면 (2026-11-27) — 컷씬(임시) 위에 어두운 상자를 올리고 감사 문장과
    /// '타이틀로 가기' · '불러오기' 버튼을 띄운다. 1챕터 인트로가 끝난 뒤에 나온다.
    /// 그림 · 문장은 챕터 에셋의 '데모 종료' 칸에서 바꾼다. 자리 · 크기는 UI 편집기로.
    /// </summary>
    [AddComponentMenu("It is You/Demo End View")]
    public class DemoEndView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image background;
        [Tooltip("그림 뒤의 어두운 바탕. 컷씬 위에 띄울 때는 끈다.")]
        [SerializeField] private Graphic backdrop;
        [Tooltip("어두운 상자 + 문장 + 버튼 묶음. 배경이 먼저 뜨고 이것이 천천히 나타난다.")]
        [SerializeField] private CanvasGroup box;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button titleButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private SaveSlotView slots;
        [SerializeField] private float backgroundFadeSeconds = 0.8f;
        [SerializeField] private float boxDelaySeconds = 0.6f;
        [SerializeField] private float boxFadeSeconds = 0.9f;

        [Header("컷씬 위에 띄울 때 (2026-12-13 제작자)")]
        [Tooltip("컷씬 위에 띄울 때 먼저 화면을 이만큼 어둡게 한다(0 = 그대로, 1 = 새까맣게). 컷 그림은 비쳐 보인다.")]
        [Range(0f, 1f)] [SerializeField] private float overScreenDim = 0.55f;
        [Tooltip("어두워지는 데 걸리는 시간(초).")]
        [SerializeField] private float overScreenDimSeconds = 1.2f;

        private Color _backdropColor;
        private bool _backdropCaptured;

        private CanvasGroup _rootGroup;
        private bool _overScreen;

        private void Awake()
        {
            if (titleButton != null) titleButton.onClick.AddListener(() => { PauseMenu.ForceUnpause(); SceneManager.LoadScene(SceneRoutes.Title); });
            if (loadButton != null) loadButton.onClick.AddListener(() => slots?.Open(SaveSlotView.Mode.Load));
            if (root != null && root != gameObject) root.SetActive(false);
        }

        public bool IsShown => root != null && root.activeSelf;

        /// <param name="overScreen">지금 보이는 화면(컷씬) 위에 그대로 띄운다 — 배경을 깔지 않고 상자만 나타난다.</param>
        public void Show(Sprite image, string text, bool overScreen = false)
        {
            if (root == null) return;
            root.SetActive(true);
            _overScreen = overScreen;
            if (backdrop != null)
            {
                if (!_backdropCaptured) { _backdropColor = backdrop.color; _backdropCaptured = true; }
                // 컷씬 위라면 어두운 바탕을 투명에서 시작해 overScreenDim 까지 천천히 깐다(Reveal).
                backdrop.enabled = !overScreen || overScreenDim > 0f;
                backdrop.color = overScreen ? new Color(0f, 0f, 0f, 0f) : _backdropColor;
            }
            if (background != null)
            {
                background.sprite = image;
                background.color = overScreen ? new Color(0f, 0f, 0f, 0f)
                    : image != null ? Color.white : new Color32(0x0F, 0x11, 0x14, 0xFF);
                var fitter = background.GetComponent<AspectRatioFitter>();
                if (fitter != null && image != null && image.rect.height > 0f) fitter.aspectRatio = image.rect.width / image.rect.height;
            }
            if (message != null) message.text = text ?? string.Empty;
            if (loadButton != null) loadButton.interactable = SaveSystem.AnyExists;
            StartCoroutine(Reveal());
        }

        private IEnumerator Reveal()
        {
            _rootGroup = root.GetComponent<CanvasGroup>();
            if (_rootGroup == null) _rootGroup = root.AddComponent<CanvasGroup>();
            if (box != null) { box.alpha = 0f; box.interactable = false; box.blocksRaycasts = false; }

            if (_overScreen)
            {
                // 컷씬 위 — 화면이 서서히 어두워진 뒤 상자(감사 문구 · 타이틀)가 나타난다.
                _rootGroup.alpha = 1f;
                if (backdrop != null && overScreenDim > 0f)
                {
                    for (var t = 0f; t < overScreenDimSeconds; t += Time.unscaledDeltaTime)
                    {
                        var k = Mathf.Clamp01(t / Mathf.Max(0.01f, overScreenDimSeconds));
                        backdrop.color = new Color(0f, 0f, 0f, overScreenDim * k * k * (3f - 2f * k));
                        yield return null;
                    }
                    backdrop.color = new Color(0f, 0f, 0f, overScreenDim);
                }
            }
            else yield return FadeGroup(_rootGroup, backgroundFadeSeconds);
            if (boxDelaySeconds > 0f) yield return new WaitForSecondsRealtime(boxDelaySeconds);
            if (box != null)
            {
                yield return FadeGroup(box, boxFadeSeconds);
                box.interactable = true;
                box.blocksRaycasts = true;
            }
        }

        private static IEnumerator FadeGroup(CanvasGroup g, float seconds)
        {
            if (g == null) yield break;
            var t = 0f;
            g.alpha = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / Mathf.Max(0.01f, seconds));
                g.alpha = k * k * (3f - 2f * k);
                yield return null;
            }
            g.alpha = 1f;
        }
    }
}
