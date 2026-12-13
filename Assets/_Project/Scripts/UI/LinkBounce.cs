using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ItIsYou.UI
{
    /// <summary>
    /// 대사 속 수집할 수 있는 구간(링크)의 글자를 한 글자씩 물결치듯 통통 튀게 한다 (2026-12-13 QA).
    /// 밑줄은 그대로 두고 글자만 움직인다. 이미 모은 구간은 링크가 아니므로 움직이지 않는다.
    /// </summary>
    [AddComponentMenu("It is You/Link Bounce")]
    public class LinkBounce : MonoBehaviour
    {
        [Tooltip("움직일 글 — 말풍선 · 수첩 · 영화식 대사 본문.")]
        [SerializeField] private List<TMP_Text> labels = new List<TMP_Text>();

        [Tooltip("튀어 오르는 높이(픽셀).")]
        [SerializeField] private float height = 5f;
        [Tooltip("한 번 튀는 데 걸리는 시간(초).")]
        [SerializeField] private float period = 0.9f;
        [Tooltip("옆 글자가 따라 튀기까지의 간격(초) — 물결이 흐르는 느낌.")]
        [SerializeField] private float perCharacterDelay = 0.07f;

        private readonly Dictionary<TMP_Text, TMP_MeshInfo[]> _cache = new Dictionary<TMP_Text, TMP_MeshInfo[]>();
        private readonly HashSet<TMP_Text> _dirty = new HashSet<TMP_Text>();

        private void OnEnable() => TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        private void OnDisable() => TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);

        private void OnTextChanged(Object obj)
        {
            if (obj is TMP_Text t && labels.Contains(t)) _dirty.Add(t);
        }

        private void LateUpdate()
        {
            var time = Time.unscaledTime;
            foreach (var label in labels)
            {
                if (label == null || !label.isActiveAndEnabled) continue;
                // 글자 수(타자기)가 바뀌었으면 지금 메시를 새로 만들어 둔다 — 그래야 이번 프레임에 덮이지 않는다.
                if (label.havePropertiesChanged) label.ForceMeshUpdate();
                var info = label.textInfo;
                if (info == null || info.linkCount == 0) continue;

                if (_dirty.Contains(label) || !_cache.TryGetValue(label, out var source) || source == null || source.Length != info.meshInfo.Length)
                {
                    source = info.CopyMeshInfoVertexData();
                    _cache[label] = source;
                    _dirty.Remove(label);
                }

                var moved = false;
                for (int l = 0; l < info.linkCount; l++)
                {
                    var link = info.linkInfo[l];
                    for (int k = 0; k < link.linkTextLength; k++)
                    {
                        var index = link.linkTextfirstCharacterIndex + k;
                        if (index < 0 || index >= info.characterCount) break;
                        var c = info.characterInfo[index];
                        if (!c.isVisible) continue;

                        var phase = (time - k * perCharacterDelay) / Mathf.Max(0.05f, period);
                        var lift = Mathf.Abs(Mathf.Sin(phase * Mathf.PI)) * height;

                        var m = c.materialReferenceIndex;
                        var v = c.vertexIndex;
                        if (m >= source.Length || source[m].vertices == null || v + 3 >= source[m].vertices.Length) continue;
                        var dst = info.meshInfo[m].vertices;
                        var src = source[m].vertices;
                        for (int j = 0; j < 4; j++) dst[v + j] = src[v + j] + new Vector3(0f, lift, 0f);
                        moved = true;
                    }
                }
                if (moved) label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            }
        }
    }
}
