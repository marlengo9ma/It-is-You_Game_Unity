using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 다른 판(같은 부모)과 자리 · 크기를 늘 똑같이 맞춘다 (2026-12-03).
    /// 심문 화면의 창밖 풍경 · 테이블 앞면이 배경(Backdrop)을 따라가게 한다 — UI 편집기로 배경을 옮기거나 키우면 함께 움직인다.
    /// </summary>
    [AddComponentMenu("It is You/Follow Rect")]
    [DefaultExecutionOrder(100)]
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FollowRect : MonoBehaviour
    {
        [SerializeField] private RectTransform target;
        private RectTransform _rt;

        private void LateUpdate()
        {
            if (target == null) return;
            if (_rt == null) _rt = (RectTransform)transform;
            if (_rt.anchorMin != target.anchorMin) _rt.anchorMin = target.anchorMin;
            if (_rt.anchorMax != target.anchorMax) _rt.anchorMax = target.anchorMax;
            if (_rt.pivot != target.pivot) _rt.pivot = target.pivot;
            if (_rt.sizeDelta != target.sizeDelta) _rt.sizeDelta = target.sizeDelta;
            if (_rt.anchoredPosition != target.anchoredPosition) _rt.anchoredPosition = target.anchoredPosition;
            if (_rt.localScale != target.localScale) _rt.localScale = target.localScale;
        }
    }
}
