using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 컷씬 화면(Screen_Cutscene)의 그림과 이름판. 일러스트 컷씬#1 뒤에 회상씬(E#1 ~ E#3)이 같은 화면을 빌려 쓴다.
    /// 그림이 있으면 그림을, 없으면 이름판(아트 대기)을 보인다.
    ///
    /// 2026-11-30 — 회상 그림 위로 작은 컷이 위에서 떨어져 내려와 겹친다(회상E3_2). 작은 컷은 회상 그림과 같은 크기의
    /// 투명 PNG 라서 같은 자리에 겹쳐 두고 위에서 내리기만 한다.
    /// </summary>
    [AddComponentMenu("It is You/Cutscene Screen View")]
    public class CutsceneScreenView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color placeholderColor = new Color32(0x15, 0x18, 0x1C, 0xFF);
        [Tooltip("회상씬에서만 그림 위에 덮는 빛바랜 질감(아트 세트 recallOverlay). 비워도 된다.")]
        [SerializeField] private GameObject recallOverlay;

        [Header("작은 컷 (위에서 내려온다)")]
        [Tooltip("그림 위에 겹치는 작은 컷 칸. 그림과 같은 자리 · 같은 크기.")]
        [SerializeField] private Image inset;
        [Tooltip("내려온 뒤 살짝 튕기는 크기(픽셀).")]
        [SerializeField] private float insetBounce = 18f;

        private Coroutine _drop;
        private Sprite _sceneSprite;
        private bool _captured;

        private void Awake() => CaptureSceneSprite();

        /// <summary>
        /// 씬에 미리 넣어 둔 그림(UI 편집기로 바꾼 컷씬#1 그림 등)을 기억해 둔다 —
        /// 챕터 데이터의 그림 칸이 비어 있으면 이걸 쓴다(2026-12-01: 비어 있는 칸이 UI 편집기 그림을 지워 첫 컷씬이 빈 화면으로 나오던 문제).
        /// </summary>
        private void CaptureSceneSprite()
        {
            if (_captured) return;
            _captured = true;
            if (image != null) _sceneSprite = image.sprite;
        }

        /// <summary>그림을 보인다. recall = 회상씬이면 빛바랜 질감을 덮는다. sprite 가 비면 씬에 넣어 둔 그림을 쓴다.</summary>
        public void Show(string name, Sprite sprite, bool recall = false)
        {
            CaptureSceneSprite();
            if (sprite == null && !recall) sprite = _sceneSprite;
            HideInset();
            if (recallOverlay != null) recallOverlay.SetActive(recall);
            if (image != null)
            {
                image.sprite = sprite;
                image.color = sprite != null ? Color.white : placeholderColor;
                image.preserveAspect = sprite != null;
            }
            if (label != null)
            {
                label.text = name ?? string.Empty;
                label.gameObject.SetActive(sprite == null);
            }
        }

        /// <summary>작은 컷을 위에서 떨어뜨린다. instant 면 제자리에 바로 (세이브에서 이어 갈 때).</summary>
        public void DropInset(Sprite sprite, float seconds = 0.45f, bool instant = false)
        {
            if (inset == null || sprite == null) return;
            if (_drop != null) StopCoroutine(_drop);
            inset.sprite = sprite;
            inset.preserveAspect = true;
            inset.color = Color.white;
            inset.gameObject.SetActive(true);
            inset.transform.SetAsLastSibling();
            if (recallOverlay != null && recallOverlay.activeSelf) recallOverlay.transform.SetAsLastSibling();
            var rt = inset.rectTransform;
            if (instant || !isActiveAndEnabled) { rt.anchoredPosition = Vector2.zero; return; }
            _drop = StartCoroutine(DropRoutine(rt, Mathf.Max(0.05f, seconds)));
        }

        public void HideInset()
        {
            if (_drop != null) { StopCoroutine(_drop); _drop = null; }
            if (inset == null) return;
            inset.gameObject.SetActive(false);
            inset.rectTransform.anchoredPosition = Vector2.zero;
        }

        private IEnumerator DropRoutine(RectTransform rt, float seconds)
        {
            var parent = rt.parent as RectTransform;
            var height = parent != null ? parent.rect.height : 1080f;
            var from = new Vector2(0f, height);
            var t = 0f;
            // 떨어진다 — 가속(ease-in).
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / seconds);
                rt.anchoredPosition = Vector2.Lerp(from, Vector2.zero, k * k);
                yield return null;
            }
            // 닿고 나서 살짝 튕긴다.
            var b = 0f;
            const float bounceSeconds = 0.18f;
            while (b < bounceSeconds)
            {
                b += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(b / bounceSeconds);
                rt.anchoredPosition = new Vector2(0f, Mathf.Sin(k * Mathf.PI) * insetBounce);
                yield return null;
            }
            rt.anchoredPosition = Vector2.zero;
            _drop = null;
        }
    }
}
