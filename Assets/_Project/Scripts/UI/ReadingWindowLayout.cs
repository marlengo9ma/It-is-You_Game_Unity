using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 단서 열람창의 두 가지 모양 (2026-12-16 제작자).
    ///
    /// 그림 있음 — 물증: 펼친 서류철(왼쪽 그림 구멍 + 오른쪽 글).
    /// 글만 — 정황 · 실마리 · 가설: 그림 자리가 없는 팝업 판에 제목과 글만 넓게.
    /// 자리 값은 씬을 만들 때(메뉴 2) 빌더가 채운다. 인스펙터에서 고쳐도 되지만 메뉴 2 를 다시 돌리면 빌더 값으로 돌아간다.
    /// </summary>
    [AddComponentMenu("It is You/Reading Window Layout")]
    public class ReadingWindowLayout : MonoBehaviour
    {
        [System.Serializable]
        public struct Place
        {
            public Vector2 anchorMin, anchorMax, offsetMin, offsetMax;

            public static Place Of(RectTransform rt) => new Place
            {
                anchorMin = rt.anchorMin, anchorMax = rt.anchorMax, offsetMin = rt.offsetMin, offsetMax = rt.offsetMax
            };

            public void Apply(RectTransform rt)
            {
                rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
                rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            }
        }

        [System.Serializable]
        public class Entry
        {
            public RectTransform target;
            public Place withPicture;
            public Place textOnly;
        }

        [Tooltip("창 판(그림).")]
        [SerializeField] private Image panel;
        [SerializeField] private Sprite pictureSprite;
        [SerializeField] private Image.Type pictureType = Image.Type.Simple;
        [Tooltip("글만 보일 때의 판 — 왼쪽 그림 자리가 없는 팝업 판.")]
        [SerializeField] private Sprite textOnlySprite;
        [SerializeField] private Image.Type textOnlyType = Image.Type.Sliced;
        [Tooltip("글만 보일 때 숨길 것(왼쪽 그림).")]
        [SerializeField] private GameObject pictureRoot;
        [SerializeField] private List<Entry> entries = new List<Entry>();

        public bool TextOnly { get; private set; }

        public void SetTextOnly(bool textOnly)
        {
            TextOnly = textOnly;
            if (panel != null)
            {
                var s = textOnly ? textOnlySprite : pictureSprite;
                if (s != null)
                {
                    panel.sprite = s;
                    panel.type = textOnly ? textOnlyType : pictureType;
                }
            }
            if (pictureRoot != null) pictureRoot.SetActive(!textOnly);
            foreach (var e in entries)
            {
                if (e == null || e.target == null) continue;
                (textOnly ? e.textOnly : e.withPicture).Apply(e.target);
            }
        }
    }
}
