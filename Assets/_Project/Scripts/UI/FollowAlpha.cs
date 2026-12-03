using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 다른 묶음(CanvasGroup)이 보일 때만 같이 보인다 — 투명도를 그대로 따라간다.
    /// 예: 일반 대화의 아래 그라데이션은 층 순서 때문에 대사창과 떨어져 있지만, 대사창이 뜰 때만 나온다.
    /// </summary>
    [AddComponentMenu("It is You/Follow Alpha")]
    [RequireComponent(typeof(CanvasGroup))]
    public class FollowAlpha : MonoBehaviour
    {
        [Tooltip("이 묶음의 투명도를 따라간다(꺼져 있으면 숨는다).")]
        [SerializeField] private CanvasGroup source;

        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            LateUpdate();
        }

        private void LateUpdate()
        {
            var a = source != null && source.gameObject.activeInHierarchy ? source.alpha : 0f;
            if (!Mathf.Approximately(_group.alpha, a)) _group.alpha = a;
        }
    }
}
