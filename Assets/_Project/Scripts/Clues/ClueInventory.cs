using System;
using System.Collections.Generic;
using ItIsYou.Data;

namespace ItIsYou.Clues
{
    /// <summary>
    /// 수집한 단서 보관함. MonoBehaviour 가 아니라 순수 C# 이라
    /// 플레이 모드 없이도 규칙을 테스트할 수 있다.
    ///
    /// 세 가지 상태를 따로 든다 — 기획서의 규칙이 세 단계이기 때문이다.
    /// <list type="bullet">
    /// <item>수집 — 목록에 들어왔다. ??? 또는 단순 명칭으로 보인다.</item>
    /// <item>읽음 — 열람창을 한 번 열었다. 세부 명칭으로 보인다.</item>
    /// <item>승격 — 툴팁의 강조 구간을 눌러 '수집 오브젝트'가 '단서 오브젝트'가 됐다. 금색 테두리.</item>
    /// </list>
    /// </summary>
    public class ClueInventory
    {
        private readonly Dictionary<string, ClueDefinition> _owned = new Dictionary<string, ClueDefinition>();
        private readonly HashSet<string> _read = new HashSet<string>();
        private readonly HashSet<string> _promoted = new HashSet<string>();
        private readonly List<string> _order = new List<string>();
        /// <summary>심증마다 지금까지 덧붙은 부수 문단 수 (2026-11-30).</summary>
        private readonly Dictionary<string, int> _details = new Dictionary<string, int>();
        /// <summary>이미 집은 대사 속 수집 자리 ('LEAD_2@b'). 같은 자리를 두 번 집지 못한다.</summary>
        private readonly HashSet<string> _keys = new HashSet<string>();

        /// <summary>새 단서를 얻었을 때. 이미 가진 단서면 발생하지 않는다.</summary>
        public event Action<ClueDefinition> ClueAdded;

        /// <summary>단서를 처음 읽었을 때. 표시 명칭이 바뀌는 시점이다.</summary>
        public event Action<ClueDefinition> ClueRead;

        /// <summary>수집 오브젝트가 단서 오브젝트로 승격됐을 때.</summary>
        public event Action<ClueDefinition> CluePromoted;

        /// <summary>이미 가진 심증에 부수 문단이 하나 덧붙었을 때. (단서, 지금까지 덧붙은 문단 수)</summary>
        public event Action<ClueDefinition, int> ClueDetailAdded;

        /// <summary>단서를 버렸을 때.</summary>
        public event Action<ClueDefinition> ClueRemoved;

        public int Count => _owned.Count;

        /// <summary>수집 순서대로의 단서 id.</summary>
        public IReadOnlyList<string> OrderedIds => _order;

        /// <summary>조건 검사에 넘기기 위한 id 집합.</summary>
        public ICollection<string> OwnedIds => _owned.Keys;

        public bool Has(string clueId) => !string.IsNullOrEmpty(clueId) && _owned.ContainsKey(clueId);

        public bool HasAll(IReadOnlyList<string> clueIds)
        {
            if (clueIds == null || clueIds.Count == 0) return true;
            for (int i = 0; i < clueIds.Count; i++)
            {
                if (!Has(clueIds[i])) return false;
            }
            return true;
        }

        public bool HasBeenRead(string clueId) => !string.IsNullOrEmpty(clueId) && _read.Contains(clueId);

        /// <summary>
        /// 심문에서 제시할 수 있는 상태인가. 승격된 수집 오브젝트이거나,
        /// 얻는 순간부터 단서인 증언·리액션·추론이면 참.
        /// </summary>
        public bool IsPromoted(string clueId)
        {
            var clue = Get(clueId);
            if (clue == null) return false;
            if (clue.Kind != ClueKind.Object) return true;
            return _promoted.Contains(clueId);
        }

        public bool HasAllPromoted(IReadOnlyList<string> clueIds)
        {
            if (clueIds == null || clueIds.Count == 0) return true;
            for (int i = 0; i < clueIds.Count; i++)
            {
                if (!IsPromoted(clueIds[i])) return false;
            }
            return true;
        }

        public ClueDefinition Get(string clueId)
            => (!string.IsNullOrEmpty(clueId) && _owned.TryGetValue(clueId, out var c)) ? c : null;

        /// <summary>단서를 추가한다. 새로 추가됐으면 true.</summary>
        public bool Add(ClueDefinition clue)
        {
            if (clue == null || string.IsNullOrEmpty(clue.Id)) return false;
            if (_owned.ContainsKey(clue.Id)) return false;

            _owned.Add(clue.Id, clue);
            _order.Add(clue.Id);
            ClueAdded?.Invoke(clue);
            return true;
        }

        // ------------------------------------------------------------ 심증 · 부수 문단 (2026-11-30)

        /// <summary>
        /// 대사 속 수집 자리(key, 예: 'LEAD_2@b')에서 심증을 집는다. 처음이면 목록에 넣고 첫 부수 문단을,
        /// 이미 가졌으면 다음 부수 문단을 덧붙인다. 무언가 새로 생겼으면 true.
        /// </summary>
        public bool Collect(ClueDefinition clue, string key = null)
        {
            if (clue == null || string.IsNullOrEmpty(clue.Id)) return false;
            if (!string.IsNullOrEmpty(key) && _keys.Contains(key)) return false;

            if (!_owned.ContainsKey(clue.Id))
            {
                if (!string.IsNullOrEmpty(key)) _keys.Add(key);
                if (clue.DetailCount > 0) _details[clue.Id] = 1;
                Add(clue);
                return true;
            }

            var shown = DetailsShown(clue.Id);
            if (shown >= clue.DetailCount) return false;
            if (!string.IsNullOrEmpty(key)) _keys.Add(key);
            _details[clue.Id] = shown + 1;
            ClueDetailAdded?.Invoke(clue, shown + 1);
            return true;
        }

        /// <summary>이 수집 자리에서 아직 무언가를 얻을 수 있는가 — 이미 집었거나, 그 심증의 문단을 다 모았으면 false.</summary>
        public bool CanCollect(ClueDefinition clue, string key)
        {
            if (clue == null) return false;
            if (!string.IsNullOrEmpty(key) && _keys.Contains(key)) return false;
            if (!_owned.ContainsKey(clue.Id)) return true;
            return DetailsShown(clue.Id) < clue.DetailCount;
        }

        public bool HasCollectedKey(string key) => !string.IsNullOrEmpty(key) && _keys.Contains(key);

        /// <summary>지금까지 덧붙은 부수 문단 수.</summary>
        public int DetailsShown(string clueId)
            => !string.IsNullOrEmpty(clueId) && _details.TryGetValue(clueId, out var n) ? n : 0;

        /// <summary>열람창 · 추론 서류철에 보일 본문 — 기본 설명 + 지금까지 모은 부수 문단.</summary>
        public string TooltipOf(ClueDefinition clue)
        {
            if (clue == null) return string.Empty;
            var n = Math.Min(DetailsShown(clue.Id), clue.DetailCount);
            if (n <= 0) return clue.Tooltip ?? string.Empty;
            var sb = new System.Text.StringBuilder(clue.Tooltip ?? string.Empty);
            for (int i = 0; i < n; i++)
            {
                var d = clue.Details[i];
                if (string.IsNullOrEmpty(d)) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("· ").Append(d);
            }
            return sb.ToString();
        }

        /// <summary>세이브용 — "단서id:문단수" 목록과 집은 자리 목록.</summary>
        public List<string> CaptureDetails()
        {
            var list = new List<string>();
            foreach (var kv in _details) list.Add(kv.Key + ":" + kv.Value);
            return list;
        }

        public List<string> CaptureKeys() => new List<string>(_keys);

        public void RestoreDetails(IEnumerable<string> details, IEnumerable<string> keys)
        {
            _details.Clear();
            _keys.Clear();
            if (details != null)
                foreach (var e in details)
                {
                    if (string.IsNullOrEmpty(e)) continue;
                    var i = e.LastIndexOf(':');
                    if (i <= 0 || !int.TryParse(e.Substring(i + 1), out var n)) continue;
                    var id = e.Substring(0, i);
                    if (_owned.ContainsKey(id)) _details[id] = n;
                }
            if (keys != null) foreach (var k in keys) if (!string.IsNullOrEmpty(k)) _keys.Add(k);
        }

        /// <summary>단서를 버린다. 가설 칸이 가득 찼을 때 기존 가설을 지우는 데 쓴다. 실제로 지워졌으면 true.</summary>
        public bool Remove(string clueId)
        {
            if (!Has(clueId)) return false;
            var clue = _owned[clueId];
            _owned.Remove(clueId);
            _order.Remove(clueId);
            _read.Remove(clueId);
            _promoted.Remove(clueId);
            _details.Remove(clueId);
            ClueRemoved?.Invoke(clue);
            return true;
        }

        /// <summary>목록에서 단서를 읽었다고 표시한다. 처음 읽은 것이면 true.</summary>
        public bool MarkRead(string clueId)
        {
            if (!Has(clueId)) return false;
            if (!_read.Add(clueId)) return false;

            ClueRead?.Invoke(_owned[clueId]);
            return true;
        }

        /// <summary>툴팁의 강조 구간을 눌러 단서 오브젝트로 승격한다. 처음 승격됐으면 true.</summary>
        public bool Promote(string clueId)
        {
            var clue = Get(clueId);
            if (clue == null || !clue.IsPromotable) return false;
            if (!_promoted.Add(clueId)) return false;

            CluePromoted?.Invoke(clue);
            return true;
        }

        /// <summary>UI 에 뿌릴 표시 이름. 읽기 전에는 ??? 또는 단순 명칭.</summary>
        public string DisplayName(string clueId)
        {
            var clue = Get(clueId);
            if (clue == null) return string.Empty;
            return clue.DisplayName(HasBeenRead(clueId));
        }

        /// <summary>종류별로 걸러 본다. 가방 화면의 탭 구분에 쓴다.</summary>
        public IEnumerable<ClueDefinition> OfKind(ClueKind kind)
        {
            for (int i = 0; i < _order.Count; i++)
            {
                var clue = _owned[_order[i]];
                if (clue.Kind == kind) yield return clue;
            }
        }

        public void Clear()
        {
            _owned.Clear();
            _read.Clear();
            _promoted.Clear();
            _order.Clear();
            _details.Clear();
            _keys.Clear();
        }

        /// <summary>세이브 복원용.</summary>
        public void Restore(IEnumerable<ClueDefinition> owned, IEnumerable<string> readIds,
            IEnumerable<string> promotedIds = null)
        {
            Clear();
            if (owned != null)
            {
                foreach (var clue in owned)
                {
                    if (clue == null || string.IsNullOrEmpty(clue.Id)) continue;
                    if (_owned.ContainsKey(clue.Id)) continue;
                    _owned.Add(clue.Id, clue);
                    _order.Add(clue.Id);
                }
            }
            if (readIds != null)
            {
                foreach (var id in readIds)
                {
                    if (_owned.ContainsKey(id)) _read.Add(id);
                }
            }
            if (promotedIds != null)
            {
                foreach (var id in promotedIds)
                {
                    if (_owned.ContainsKey(id)) _promoted.Add(id);
                }
            }
        }
    }
}
