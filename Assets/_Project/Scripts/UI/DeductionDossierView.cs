using System;
using System.Collections;
using System.Collections.Generic;
using ItIsYou.Clues;
using ItIsYou.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ItIsYou.UI
{
    /// <summary>
    /// 추론(단서 조합) 페이즈의 화면 — 책상 위에 펼친 서류 두 장. (2026-10-11 제작자 스케치)
    ///
    /// <list type="number">
    /// <item>왼쪽 장 <b>Evidence</b> — 단서 수집에서 모은 물품. 한 장에 셋, 넘겨 본다.</item>
    /// <item>오른쪽 장 <b>Leads</b> — 심문에서 얻은 정황. 누구에게서 나온 말인지 그 사람의 인적 사항이 위에 붙는다.</item>
    /// <item>양쪽에서 하나씩 고르면 붉은 선이 두 장 사이의 골을 따라 이어지고, 선 위에 「가설 추론」 도장이 뜬다.</item>
    /// <item>도장을 누르면 화면이 어두워지고, 주인공의 추론과 함께 「가설 도출 성공!」 이 뜬다.</item>
    /// <item>세운 가설은 오른쪽 끝의 가설 탭에 꽂힌다. 잉크는 위 가운데, 시계는 우상단.</item>
    /// </list>
    ///
    /// 규칙은 모른다. 무엇을 골랐는지, 무엇이 눌렸는지만 알리고 판단은 DeductionController 가 한다.
    /// 칸(행)은 들어온 단서로 그때그때 만든다 — 단서 수는 챕터마다 다르다.
    /// </summary>
    [AddComponentMenu("It is You/Deduction Dossier View")]
    public class DeductionDossierView : MonoBehaviour
    {
        [Serializable]
        public class PortraitBinding
        {
            public string suspectId;
            public Sprite portrait;
        }

        [Serializable]
        public class HypothesisTab
        {
            public RectTransform root;
            public Image bar;
            public Image barFrame;
            public TMP_Text title;
            public Image lens;
            public Button button;
            [Tooltip("가설을 지우는 쓰레기통 (경고 한 번 뒤 지운다).")]
            public Button trash;
            [Tooltip("이 챕터에서 쓸 수 없는 칸을 덮는 빗금.")]
            public GameObject hatch;
            public TMP_Text pill;
        }

        [System.Serializable]
        public class PaperSlot
        {
            [Tooltip("그림 칸 — 서류 그림 픽셀(왼쪽 위 기준 x, y, 폭, 높이). 정황은 비워 둔다(0).")]
            public Rect image;
            [Tooltip("이름이 들어가는 검은 띠.")]
            public Rect title;
            [Tooltip("내용이 들어가는 자리.")]
            public Rect text;
        }

        [System.Serializable]
        public class SuspectPage
        {
            public string suspectId;
            [Tooltip("이 사람의 정황 장에 쓸 서류 그림(인적 사항이 그려진 장).")]
            public Sprite sprite;
        }

        [Header("틀")]
        [SerializeField] private CanvasGroup group;
        [Tooltip("잇는 선과 도장이 올라가는 층. 화면 전체를 덮는다.")]
        [SerializeField] private RectTransform overlay;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite panelSprite;

        [Header("Evidence 장")]
        [SerializeField] private RectTransform evidencePage;
        [SerializeField] private RectTransform evidenceBody;
        [SerializeField] private TMP_Text evidencePager;
        [SerializeField] private Button evidencePrev;
        [SerializeField] private Button evidenceNext;
        [SerializeField] private TMP_Text evidenceEmpty;
        [SerializeField] private int evidencePerPage = 3;

        [Header("Leads 장")]
        [SerializeField] private RectTransform leadsPage;
        [SerializeField] private RectTransform leadsBody;
        [SerializeField] private GameObject profileRoot;
        [SerializeField] private Image profilePortrait;
        [SerializeField] private TMP_Text profileName;
        [SerializeField] private TMP_Text profileText;
        [SerializeField] private TMP_Text leadsPager;
        [SerializeField] private Button leadsPrev;
        [SerializeField] private Button leadsNext;
        [SerializeField] private TMP_Text leadsEmpty;
        [SerializeField] private int leadsPerPage = 2;
        [SerializeField] private List<PortraitBinding> portraits = new List<PortraitBinding>();

        [Header("잇는 선 · 가설 추론")]
        [SerializeField] private Image lineA;
        [SerializeField] private Image lineB;
        [SerializeField] private Image lineC;
        [SerializeField] private Button stamp;
        [SerializeField] private TMP_Text stampLabel;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private float lineThickness = 5f;

        [Header("상단")]
        [SerializeField] private Button backButton;
        [SerializeField] private InkDropsView ink;
        [SerializeField] private TMP_Text clockLabel;
        [SerializeField] private TMP_Text locationLabel;

        [Header("가설 탭")]
        [Tooltip("가설 탭 묶음. 교체할 때 어두운 막 위로 올린다.")]
        [SerializeField] private RectTransform hypothesisList;
        [SerializeField] private List<HypothesisTab> tabs = new List<HypothesisTab>();
        [Tooltip("「추리를 마친다」 — 가설 목록 맨 아래.")]
        [SerializeField] private Button endButton;

        [Header("연출")]
        [Header("종이 서류철 (2026-12-16 제작자 — Art/UI/Paper)")]
        [Tooltip("켜면 아래 서류 그림 위에 칸을 맞춰 채운다(정황 왼쪽 · 물품 오른쪽).")]
        [SerializeField] private bool paperLayout;
        [SerializeField] private Image leadsFront;
        [SerializeField] private Image evidenceFront;
        [Tooltip("정황 장 — 첫 장 · 두 번째 장 그림(사람별 그림이 없으면 번갈아).")]
        [SerializeField] private Sprite leadsF1;
        [SerializeField] private Sprite leadsF2;
        [SerializeField] private List<SuspectPage> leadsPageSprites = new List<SuspectPage>();
        [Tooltip("물품 장 — 홀수 장 · 짝수 장 그림(칸 배치가 서로 반대).")]
        [SerializeField] private Sprite evidenceF1;
        [SerializeField] private Sprite evidenceF2;
        [Tooltip("서류 그림 한 장의 픽셀 크기.")]
        [SerializeField] private Vector2 pageSize = new Vector2(913f, 1080f);
        [SerializeField] private List<PaperSlot> evidenceSlotsF1 = new List<PaperSlot>();
        [SerializeField] private List<PaperSlot> evidenceSlotsF2 = new List<PaperSlot>();
        [SerializeField] private List<PaperSlot> leadSlots = new List<PaperSlot>();
        [Tooltip("고른 칸 둘레 테두리(흰 9-slice — 색이 입혀진다).")]
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Color paperTitleColor = new Color32(0xEE, 0xE6, 0xD6, 0xFF);
        [SerializeField] private Color paperTitleHover = new Color32(0xF2, 0xC0, 0x5A, 0xFF);
        [SerializeField] private float paperTitleSize = 20f;
        [SerializeField] private float paperExcerptSize = 18f;
        [Tooltip("두 서류 사이 — 잇는 선이 이 세로줄을 따라 내려간다. 비우면 두 장 사이 가운데.")]
        [SerializeField] private RectTransform gutter;
        [Tooltip("정황이 왼쪽 · 물품이 오른쪽.")]
        [SerializeField] private bool leadsOnLeft = true;
        [Tooltip("시각 표기 앞에 오전 · 오후를 붙인다 (예: A.M.10:51).")]
        [SerializeField] private bool clockAmPm = true;
        [SerializeField] private TMP_Text dateLabel;
        [Tooltip("칸(이름 · 내용)을 올리는 층 — 종이 질감보다 위에 둔다. 앞장을 따라 움직인다. 비우면 앞장 안에.")]
        [SerializeField] private RectTransform leadsRowLayer;
        [SerializeField] private RectTransform evidenceRowLayer;
        [Tooltip("내용 글자의 재질 — 옅은 글로우(밑깔림). 비우면 글꼴 기본.")]
        [SerializeField] private Material excerptMaterial;
        [Tooltip("이름 글자의 재질 — 살짝 그림자.")]
        [SerializeField] private Material titleMaterial;
        [Tooltip("종이 서류철에서 고른 칸의 바탕(조금 어둡게).")]
        [SerializeField] private Color paperSelectedRow = new Color(0.16f, 0.07f, 0.04f, 0.24f);
        [Tooltip("고른 칸 둘레에서 천천히 점멸하는 빛.")]
        [SerializeField] private Color pickGlowColor = new Color(0.95f, 0.42f, 0.18f, 1f);
        [SerializeField] private float pickGlowPeriod = 1.6f;
        [Tooltip("정황 장 — 아직 이 사람의 정황이 없을 때 노트 칸에 보일 글.")]
        [SerializeField] private string emptySuspectLeads = "아직 얻은 정황이 없다";
        [Tooltip("내용 글 뒤의 옅은 종이빛(글로우).")]
        [SerializeField] private Color excerptHalo = new Color(0.97f, 0.94f, 0.87f, 0f);   // 2026-12-16 제작자: 도드라져 보여 끔(알파 0)
        [Header("단서 그림 (2026-12-16)")]
        [Tooltip("가장자리를 날리는 재질(셰이더 ItIsYou/UI/SoftEdge). 비우면 그대로.")]
        [SerializeField] private Material iconSoftEdge;
        [Tooltip("그림 칸보다 얼마나 키울까 (1 = 칸에 꼭 맞게 덮기).")]
        [SerializeField] private float iconScale = 1.06f;
        [Tooltip("가장자리를 날리는 폭(그림 크기의 비율).")]
        [Range(0f, 0.5f)] [SerializeField] private float iconFeather = 0.26f;   // 2026-12-16 제작자: 더 날림 (예전 0.14)
        [Tooltip("가설 칸이 비었을 때 옅게 보일 글.")]
        [SerializeField] private string emptyTabText = "— 비어 있음 —";

        [SerializeField] private CanvasGroup scrim;
        [Tooltip("가설 교체 · 지우기 경고 때의 막 짙기(0~1).")]
        [SerializeField, Range(0f, 1f)] private float blockedScrimAlpha = 0.86f;
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private TMP_Text bannerLabel;
        [Header("가설 교체")]
        [SerializeField] private GameObject replaceRoot;
        [SerializeField] private TMP_Text replacePrompt;
        [SerializeField] private TMP_Text replaceTitle;
        [SerializeField] private Button replaceCancel;

        [Header("지우기 경고")]
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmYes;
        [SerializeField] private Button confirmNo;

        [Header("글자")]
        [SerializeField] private float nameSize = 26f;
        [SerializeField] private float excerptSize = 21f;
        [SerializeField] private float tagSize = 20f;

        [Header("색")]
        [SerializeField] private Color inkColor = new Color32(0x2E, 0x24, 0x1D, 0xFF);
        [SerializeField] private Color inkSoft = new Color32(0x55, 0x48, 0x3E, 0xFF);
        [SerializeField] private Color available = new Color32(0xE8, 0x8A, 0x1A, 0xFF);
        [SerializeField] private Color selected = new Color32(0xC8, 0x24, 0x1C, 0xFF);
        [SerializeField] private Color selectedRow = new Color(0f, 0f, 0f, 0.14f);
        [SerializeField] private Color thumbFill = new Color32(0x4E, 0x40, 0x38, 0xFF);
        [SerializeField] private Color tagFill = new Color32(0x4A, 0x3E, 0x36, 0xFF);
        [SerializeField] private Color tagText = new Color32(0xE6, 0xDD, 0xD0, 0xFF);
        [SerializeField] private Color successBanner = new Color32(0xF2, 0xEA, 0xDC, 0xFF);
        [SerializeField] private Color failBanner = new Color32(0xE0, 0x9A, 0x90, 0xFF);

        // ---- 바깥으로 ----
        public event Action<ClueDefinition> EvidencePicked;
        public event Action<ClueDefinition> LeadPicked;
        public event Action CombineRequested;
        /// <summary>「추리를 마친다」.</summary>
        public event Action EndRequested;
        /// <summary>「돌아가기」 — 1차 인물 선택으로.</summary>
        public event Action BackRequested;
        /// <summary>가설 탭의 쓰레기통을 눌렀다. (가설 id)</summary>
        public event Action<string> DeleteRequested;
        /// <summary>단서나 가설을 크게 열어 읽으려 한다 — 행을 우클릭하거나 가설 탭을 눌렀다.</summary>
        public event Action<ClueDefinition> ReadRequested;
        public event Action<string> ReplacePicked;
        public event Action ReplaceCancelled;

        // ---- 상태 ----
        private class Row
        {
            public ClueDefinition clue;
            public RectTransform rt;
            public Image bg;
            public Image frame;      // Evidence: 썸네일 테두리 / Leads: 이름표 테두리
            public RectTransform anchor;  // 선이 붙는 곳
            public TMP_Text excerpt;
            public string excerptSource;
            public bool isLead;
            public Image glow;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<ClueDefinition> _evidence = new List<ClueDefinition>();
        private readonly List<(SuspectDefinition suspect, List<ClueDefinition> leads)> _leadPages
            = new List<(SuspectDefinition, List<ClueDefinition>)>();
        private ClueInventory _inventory;
        private IReadOnlyList<SuspectDefinition> _suspects;
        private int _evidencePageIndex, _leadsPageIndex;
        private ClueDefinition _pickedEvidence, _pickedLead;
        private bool _combinable;
        private bool _replacing;
        private string[] _slots = new string[0];
        private int _maxHypotheses = 3;
        private Coroutine _bannerFade, _scrimFade;
        private Action<bool> _confirmDone;
        private float _scrimBaseAlpha = -1f;
        private int _listSiblingIndex = -1;

        public bool IsReplacing => _replacing;

        private void Awake()
        {
            if (evidencePrev != null) evidencePrev.onClick.AddListener(() => TurnEvidence(-1));
            if (evidenceNext != null) evidenceNext.onClick.AddListener(() => TurnEvidence(+1));
            if (leadsPrev != null) leadsPrev.onClick.AddListener(() => TurnLeads(-1));
            if (leadsNext != null) leadsNext.onClick.AddListener(() => TurnLeads(+1));
            if (stamp != null) stamp.onClick.AddListener(() => { if (_combinable && !_replacing) CombineRequested?.Invoke(); });
            if (backButton != null) backButton.onClick.AddListener(() => { if (!_replacing && !ConfirmOpen) BackRequested?.Invoke(); });
            if (endButton != null) endButton.onClick.AddListener(() => { if (!_replacing && !ConfirmOpen) EndRequested?.Invoke(); });
            if (replaceCancel != null) replaceCancel.onClick.AddListener(() => { if (_replacing) ReplaceCancelled?.Invoke(); });
            if (confirmYes != null) confirmYes.onClick.AddListener(() => CloseConfirm(true));
            if (confirmNo != null) confirmNo.onClick.AddListener(() => CloseConfirm(false));

            for (int i = 0; i < tabs.Count; i++)
            {
                var index = i;
                if (tabs[i]?.button != null) tabs[i].button.onClick.AddListener(() => OnTabClicked(index));
                if (tabs[i]?.trash != null) tabs[i].trash.onClick.AddListener(() => OnTrashClicked(index));
            }

            SetLineVisible(false);
            if (stamp != null) stamp.gameObject.SetActive(false);
            SetAlpha(scrim, 0f, false);
            SetAlpha(banner, 0f, false);
            if (replaceRoot != null) replaceRoot.SetActive(false);
            if (confirmRoot != null) confirmRoot.SetActive(false);
        }

        // ================================================================ 채우기

        /// <summary>
        /// 서류철을 편다. 물품은 왼쪽, 정황은 오른쪽 — 정황은 누구에게서 나온 말인지에 따라 장이 나뉜다.
        /// </summary>
        public void Open(ClueInventory inventory, IReadOnlyList<SuspectDefinition> suspects, int maxHypotheses,
            string clock, string location)
        {
            _inventory = inventory;
            _suspects = suspects;
            _maxHypotheses = Mathf.Clamp(maxHypotheses, 1, Mathf.Max(1, tabs.Count));
            // 「돌아가기」로 떠났다 다시 들어와도 탭 순서가 그대로이도록, 칸 수가 같으면 자리를 지킨다.
            if (_slots == null || _slots.Length != _maxHypotheses) _slots = new string[_maxHypotheses];
            _evidencePageIndex = 0;
            _leadsPageIndex = 0;
            _pickedEvidence = null;
            _pickedLead = null;
            _replacing = false;

            if (clockLabel != null) clockLabel.text = clockAmPm ? WithAmPm(clock) : clock ?? string.Empty;
            if (locationLabel != null) locationLabel.text = location ?? string.Empty;

            // 칸은 언제나 전부 보인다 — 이 챕터에서 못 쓰는 칸은 빗금(튜토리얼은 2칸 + 빗금 1칸).
            for (int i = 0; i < tabs.Count; i++)
                if (tabs[i]?.root != null) tabs[i].root.gameObject.SetActive(true);

            Collect();
            RenderPages();
            SetLineVisible(false);
            if (stamp != null) stamp.gameObject.SetActive(false);
            SetAlpha(scrim, 0f, false);
            SetAlpha(banner, 0f, false);
            if (_replacing) EndReplace();
            if (replaceRoot != null) replaceRoot.SetActive(false);
            if (confirmRoot != null) confirmRoot.SetActive(false);
            _confirmDone = null;
            RenderTabs();
        }

        /// <summary>단서 목록이 바뀌었을 수 있다(가설이 생기거나 지워졌다). 장을 다시 그린다.</summary>
        public void Refresh()
        {
            if (_inventory == null) return;
            Collect();
            _evidencePageIndex = Mathf.Clamp(_evidencePageIndex, 0, Mathf.Max(0, EvidencePageCount - 1));
            _leadsPageIndex = Mathf.Clamp(_leadsPageIndex, 0, Mathf.Max(0, _leadPages.Count - 1));
            RenderPages();
        }

        private int EvidencePageCount => Mathf.Max(1, Mathf.CeilToInt(_evidence.Count / (float)Mathf.Max(1, evidencePerPage)));

        private void Collect()
        {
            _evidence.Clear();
            _leadPages.Clear();
            if (_inventory == null) return;

            var leads = new List<ClueDefinition>();
            foreach (var id in _inventory.OrderedIds)
            {
                var c = _inventory.Get(id);
                if (c == null) continue;
                // 2026-11-30 — 추론에 쓸 수 없는 일반 수집품/기록(노션의 파란색)은 서류철에 펼치지 않는다.
                if (!c.UsableInDeduction) continue;
                if (c.Kind == ClueKind.Object) _evidence.Add(c);
                else if (c.Kind == ClueKind.Testimony || c.Kind == ClueKind.Reaction) leads.Add(c);
            }

            // 정황은 누구에게서 나온 말인지로 묶는다. 출처를 모르면 맨 뒤 '기타' 장.
            var bySuspect = new Dictionary<string, List<ClueDefinition>>();
            var order = new List<string>();
            foreach (var c in leads)
            {
                var key = string.IsNullOrEmpty(c.SourceSuspectId) ? string.Empty : c.SourceSuspectId;
                if (!bySuspect.TryGetValue(key, out var list)) { list = new List<ClueDefinition>(); bySuspect[key] = list; order.Add(key); }
                list.Add(c);
            }
            order.Sort((a, b) => string.IsNullOrEmpty(a) ? 1 : string.IsNullOrEmpty(b) ? -1 : SuspectOrder(a).CompareTo(SuspectOrder(b)));

            // 종이 서류철 — 아직 정황이 없는 사람의 장도 넘겨 볼 수 있게 (2026-12-16 제작자).
            if (paperLayout && _suspects != null)
            {
                for (int i = 0; i < _suspects.Count; i++)
                {
                    var sid = _suspects[i] != null ? _suspects[i].Id : null;
                    if (string.IsNullOrEmpty(sid) || bySuspect.ContainsKey(sid)) continue;
                    bySuspect[sid] = new List<ClueDefinition>();
                    order.Add(sid);
                }
                order.Sort((a, b) => string.IsNullOrEmpty(a) ? 1 : string.IsNullOrEmpty(b) ? -1 : SuspectOrder(a).CompareTo(SuspectOrder(b)));
            }

            var per = Mathf.Max(1, leadsPerPage);
            foreach (var key in order)
            {
                var list = bySuspect[key];
                var suspect = FindSuspect(key);
                if (list.Count == 0) { _leadPages.Add((suspect, list)); continue; }
                for (int i = 0; i < list.Count; i += per)
                    _leadPages.Add((suspect, list.GetRange(i, Mathf.Min(per, list.Count - i))));
            }
        }

        private int SuspectOrder(string id)
        {
            if (_suspects == null) return int.MaxValue;
            for (int i = 0; i < _suspects.Count; i++) if (_suspects[i] != null && _suspects[i].Id == id) return i;
            return int.MaxValue;
        }

        private SuspectDefinition FindSuspect(string id)
        {
            if (string.IsNullOrEmpty(id) || _suspects == null) return null;
            for (int i = 0; i < _suspects.Count; i++) if (_suspects[i] != null && _suspects[i].Id == id) return _suspects[i];
            return null;
        }

        private Sprite PortraitOf(SuspectDefinition s)
        {
            if (s == null) return null;
            if (s.Portrait != null) return s.Portrait;
            for (int i = 0; i < portraits.Count; i++)
                if (portraits[i] != null && portraits[i].suspectId == s.Id) return portraits[i].portrait;
            return null;
        }

        /// <summary>"10:51" → "A.M.10:51" (2026-12-16 시안).</summary>
        private static string WithAmPm(string clock)
        {
            if (string.IsNullOrEmpty(clock)) return string.Empty;
            var parts = clock.Split(':');
            if (parts.Length < 2 || !int.TryParse(parts[0], out var h)) return clock;
            var h12 = h % 12 == 0 ? 12 : h % 12;
            return (h < 12 ? "A.M." : "P.M.") + h12.ToString("00") + ":" + parts[1];
        }

        /// <summary>날짜 줄 (예: "· 19--. 3. 19. Tue").</summary>
        public void SetDate(string date)
        {
            if (dateLabel == null) return;
            // 시각 판에 이미 오전 · 오후가 있으니 날짜 앞의 'AM ·' 같은 머리는 뗀다.
            var d = System.Text.RegularExpressions.Regex.Replace(date ?? string.Empty, @"^\s*(A\.?M\.?|P\.?M\.?)\s*[·.]?\s*", string.Empty);
            dateLabel.text = string.IsNullOrEmpty(d) ? string.Empty : "· " + d;
        }

        // ================================================================ 장 그리기

        private void TurnEvidence(int delta)
        {
            var next = Mathf.Clamp(_evidencePageIndex + delta, 0, EvidencePageCount - 1);
            if (next == _evidencePageIndex) return;
            _evidencePageIndex = next;
            RenderPages();
        }

        private void TurnLeads(int delta)
        {
            var next = Mathf.Clamp(_leadsPageIndex + delta, 0, Mathf.Max(0, _leadPages.Count - 1));
            if (next == _leadsPageIndex) return;
            _leadsPageIndex = next;
            RenderPages();
        }

        private int _shownEvidencePage = -1, _shownLeadsPage = -1;

        private void RenderPages()
        {
            for (int i = 0; i < _rows.Count; i++) if (_rows[i]?.rt != null) Destroy(_rows[i].rt.gameObject);
            _rows.Clear();
            if (paperLayout) { RenderPaperPages(); return; }

            // ---- Evidence ----
            var per = Mathf.Max(1, evidencePerPage);
            var start = _evidencePageIndex * per;
            var count = Mathf.Min(per, _evidence.Count - start);
            for (int i = 0; i < count; i++) _rows.Add(BuildEvidenceRow(_evidence[start + i], i, per));
            if (evidenceEmpty != null) evidenceEmpty.gameObject.SetActive(_evidence.Count == 0);
            SetPager(evidencePager, evidencePrev, evidenceNext, _evidencePageIndex, EvidencePageCount);

            // ---- Leads ----
            var hasLeads = _leadPages.Count > 0;
            if (leadsEmpty != null) leadsEmpty.gameObject.SetActive(!hasLeads);
            if (hasLeads)
            {
                var page = _leadPages[_leadsPageIndex];
                RenderProfile(page.suspect);
                for (int i = 0; i < page.leads.Count; i++) _rows.Add(BuildLeadRow(page.leads[i], i, Mathf.Max(1, leadsPerPage)));
            }
            else RenderProfile(null);
            SetPager(leadsPager, leadsPrev, leadsNext, _leadsPageIndex, Mathf.Max(1, _leadPages.Count));

            ApplySelectionVisuals();
            Canvas.ForceUpdateCanvases();
            UpdateConnector();
        }

        private static void SetPager(TMP_Text label, Button prev, Button next, int index, int total)
        {
            if (label != null) label.text = $"{index + 1} / {total}";
            if (prev != null) prev.interactable = index > 0;
            if (next != null) next.interactable = index < total - 1;
        }

        private void RenderProfile(SuspectDefinition s)
        {
            if (profileRoot != null) profileRoot.SetActive(s != null);
            if (s == null) return;
            if (profileName != null) profileName.text = s.DisplayName;
            if (profileText != null) profileText.text = s.Profile ?? string.Empty;
            if (profilePortrait != null)
            {
                var sprite = PortraitOf(s);
                profilePortrait.sprite = sprite;
                profilePortrait.color = sprite != null ? Color.white : thumbFill;
                profilePortrait.preserveAspect = true;
            }
        }

        // ---------------------------------------------------------------- 종이 서류철 (2026-12-16)

        private void RenderPaperPages()
        {
            // ---- 물품 (홀수 장 F1 · 짝수 장 F2 — 칸 배치가 서로 반대) ----
            var per = Mathf.Max(1, evidencePerPage);
            var odd = _evidencePageIndex % 2 == 0;
            if (evidenceFront != null)
            {
                var s = odd ? evidenceF1 : (evidenceF2 != null ? evidenceF2 : evidenceF1);
                if (s != null) evidenceFront.sprite = s;
                if (_shownEvidencePage >= 0 && _shownEvidencePage != _evidencePageIndex) StartPageIn(evidenceFront.rectTransform, leadsOnLeft ? 1f : -1f, evidenceRowLayer);
                _shownEvidencePage = _evidencePageIndex;
            }
            var evSlots = odd || evidenceSlotsF2 == null || evidenceSlotsF2.Count == 0 ? evidenceSlotsF1 : evidenceSlotsF2;
            var start = _evidencePageIndex * per;
            var count = Mathf.Min(per, _evidence.Count - start);
            var evParent = evidenceRowLayer != null ? evidenceRowLayer : (evidenceFront != null ? evidenceFront.rectTransform : evidenceBody);
            for (int i = 0; i < count && evSlots != null && i < evSlots.Count; i++)
                _rows.Add(BuildPaperRow(_evidence[start + i], evSlots[i], evParent, false));
            if (evidenceEmpty != null) evidenceEmpty.gameObject.SetActive(_evidence.Count == 0);
            SetPager(evidencePager, evidencePrev, evidenceNext, _evidencePageIndex, EvidencePageCount);

            // ---- 정황 (사람마다 그 사람의 인적 사항 장) ----
            var hasLeads = _leadPages.Count > 0;
            var pageEmpty = !hasLeads || _leadPages[_leadsPageIndex].leads.Count == 0;
            if (leadsEmpty != null)
            {
                leadsEmpty.gameObject.SetActive(pageEmpty);
                if (pageEmpty) leadsEmpty.text = hasLeads ? emptySuspectLeads : "심문에서 얻은 정황이 없다";
            }
            if (leadsFront != null)
            {
                Sprite s = null;
                if (hasLeads)
                {
                    var sus = _leadPages[_leadsPageIndex].suspect;
                    if (sus != null && leadsPageSprites != null)
                        foreach (var p in leadsPageSprites) if (p != null && p.suspectId == sus.Id && p.sprite != null) { s = p.sprite; break; }
                }
                if (s == null) s = _leadsPageIndex % 2 == 0 ? leadsF1 : (leadsF2 != null ? leadsF2 : leadsF1);
                if (s != null) leadsFront.sprite = s;
                if (_shownLeadsPage >= 0 && _shownLeadsPage != _leadsPageIndex) StartPageIn(leadsFront.rectTransform, leadsOnLeft ? -1f : 1f, leadsRowLayer);
                _shownLeadsPage = _leadsPageIndex;
            }
            if (hasLeads)
            {
                var page = _leadPages[_leadsPageIndex];
                var ldParent = leadsRowLayer != null ? leadsRowLayer : (leadsFront != null ? leadsFront.rectTransform : leadsBody);
                for (int i = 0; i < page.leads.Count && leadSlots != null && i < leadSlots.Count; i++)
                    _rows.Add(BuildPaperRow(page.leads[i], leadSlots[i], ldParent, true));
            }
            SetPager(leadsPager, leadsPrev, leadsNext, _leadsPageIndex, Mathf.Max(1, _leadPages.Count));

            ApplySelectionVisuals();
            Canvas.ForceUpdateCanvases();
            UpdateConnector();
        }

        /// <summary>장을 넘기면 새 장이 살짝 밀려 들어오며 나타난다.</summary>
        private void StartPageIn(RectTransform page, float dir, RectTransform layer = null)
        {
            if (page == null || !isActiveAndEnabled) return;
            StartCoroutine(PageInRoutine(page, dir, layer));
        }

        private readonly Dictionary<RectTransform, Vector2> _pageHome = new Dictionary<RectTransform, Vector2>();

        private IEnumerator PageInRoutine(RectTransform page, float dir, RectTransform layer)
        {
            if (!_pageHome.TryGetValue(page, out var home)) { home = page.anchoredPosition; _pageHome[page] = home; }
            var g = page.GetComponent<CanvasGroup>();
            if (g == null) g = page.gameObject.AddComponent<CanvasGroup>();
            CanvasGroup lg = null;
            if (layer != null) { lg = layer.GetComponent<CanvasGroup>(); if (lg == null) lg = layer.gameObject.AddComponent<CanvasGroup>(); }
            const float dur = 0.22f;
            var t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / dur);
                var e = 1f - (1f - k) * (1f - k);
                page.anchoredPosition = home + new Vector2(dir * 26f * (1f - e), 6f * (1f - e));
                g.alpha = Mathf.Lerp(0.35f, 1f, e);
                if (lg != null) lg.alpha = g.alpha;
                yield return null;
            }
            page.anchoredPosition = home;
            g.alpha = 1f;
            if (lg != null) lg.alpha = 1f;
        }

        private static Sprite _softGlow, _softFill;

        /// <summary>가운데가 차 있고 가장자리가 부드럽게 사라지는 판(9-slice).</summary>
        private static Sprite SoftFillSprite()
        {
            if (_softFill != null) return _softFill;
            const int size = 64, edge = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var dx = Mathf.Max(edge - x, x - (size - 1 - edge), 0);
                var dy = Mathf.Max(edge - y, y - (size - 1 - edge), 0);
                var d = Mathf.Sqrt(dx * dx + dy * dy) / edge;
                var a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            _softFill = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(edge + 1, edge + 1, edge + 1, edge + 1));
            return _softFill;
        }

        /// <summary>가장자리가 부드럽게 번지는 판(9-slice) — 고른 칸의 빛.</summary>
        private static Sprite SoftGlowSprite()
        {
            if (_softGlow != null) return _softGlow;
            const int size = 64, edge = 22;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var dx = Mathf.Max(edge - x, x - (size - 1 - edge), 0);
                var dy = Mathf.Max(edge - y, y - (size - 1 - edge), 0);
                var d = Mathf.Sqrt(dx * dx + dy * dy) / edge;
                var a = d <= 0f ? 0f : Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f) * Mathf.Clamp01(d * 4f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply();
            _softGlow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(edge + 2, edge + 2, edge + 2, edge + 2));
            return _softGlow;
        }

        /// <summary>서류 그림 픽셀 → 이 칸의 로컬 크기 배율.</summary>
        private static float PixelToLocal(RectTransform slotRt, Rect pixelRect)
        {
            Canvas.ForceUpdateCanvases();
            var w = slotRt.rect.width;
            return pixelRect.width > 0f && w > 0f ? w / pixelRect.width : 1f;
        }

        /// <summary>서류 그림 픽셀(왼쪽 위 기준) → 앵커 비율.</summary>
        private void PlaceInPixels(RectTransform rt, Rect r, Rect parent)
        {
            var w = Mathf.Max(1f, parent.width); var h = Mathf.Max(1f, parent.height);
            rt.anchorMin = new Vector2((r.xMin - parent.xMin) / w, 1f - (r.yMax - parent.yMin) / h);
            rt.anchorMax = new Vector2((r.xMax - parent.xMin) / w, 1f - (r.yMin - parent.yMin) / h);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Rect Union(Rect a, Rect b)
        {
            if (a.width <= 0f || a.height <= 0f) return b;
            if (b.width <= 0f || b.height <= 0f) return a;
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }

        /// <summary>
        /// 서류 그림의 칸 하나 — 검은 띠에 이름, 그 옆 · 아래에 내용, (물품이면) 그림 칸에 물품 그림.
        /// 이름을 누르면 세부 정보 창이 뜨고, 칸의 나머지를 누르면 고른다.
        /// </summary>
        private Row BuildPaperRow(ClueDefinition clue, PaperSlot slot, RectTransform page, bool isLead)
        {
            var row = new Row { clue = clue, isLead = isLead };
            var hasImage = slot.image.width > 0f && slot.image.height > 0f;
            var u = Union(Union(hasImage ? slot.image : default, slot.title), slot.text);
            var pageRect = new Rect(0f, 0f, pageSize.x, pageSize.y);

            var rt = NewRect((isLead ? "Lead_" : "Evidence_") + clue.Id, page);
            PlaceInPixels(rt, u, pageRect);
            row.rt = rt;
            row.bg = rt.gameObject.AddComponent<Image>();
            row.bg.sprite = panelSprite; row.bg.type = Image.Type.Sliced;
            row.bg.color = new Color(0f, 0f, 0f, 0f);

            // 고른 표시 — 물품은 그림 칸 둘레, 정황은 이름 띠 둘레.
            var frameTarget = hasImage ? slot.image : slot.title;
            var frame = NewImage("Frame", rt, new Color(0f, 0f, 0f, 0f));
            PlaceInPixels(frame.rectTransform, frameTarget, u);
            frame.rectTransform.offsetMin = new Vector2(-6f, -6f); frame.rectTransform.offsetMax = new Vector2(6f, 6f);
            if (frameSprite != null) { frame.sprite = frameSprite; frame.type = Image.Type.Sliced; }
            frame.raycastTarget = false;
            row.frame = frame;

            // 고른 칸 둘레에서 천천히 점멸하는 빛 (테두리 뒤).
            var glow = NewImage("PickGlow", rt, pickGlowColor);
            PlaceInPixels(glow.rectTransform, frameTarget, u);
            glow.rectTransform.offsetMin = new Vector2(-22f, -22f); glow.rectTransform.offsetMax = new Vector2(22f, 22f);
            glow.sprite = SoftGlowSprite(); glow.type = Image.Type.Sliced;
            glow.raycastTarget = false;
            glow.transform.SetSiblingIndex(frame.transform.GetSiblingIndex());
            glow.gameObject.SetActive(false);
            row.glow = glow;

            if (hasImage && clue.Icon != null)
            {
                // 2026-12-16 제작자: 그림이 떠 보이지 않게 — 칸보다 살짝 크게, 가장자리는 부드럽게 날린다.
                var slotRt = NewRect("IconSlot", rt);
                PlaceInPixels(slotRt, slot.image, u);
                var sp = clue.Icon;
                var tex = sp.texture;
                var raw = NewRect("Icon", slotRt).gameObject.AddComponent<RawImage>();
                raw.texture = tex;
                var tr = sp.textureRect;
                var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                raw.uvRect = uv;
                raw.raycastTarget = false;
                if (iconSoftEdge != null)
                {
                    var mat = new Material(iconSoftEdge);
                    mat.SetVector("_UvRect", new Vector4(uv.x, uv.y, uv.width, uv.height));
                    mat.SetFloat("_Feather", iconFeather);
                    raw.material = mat;
                }
                // 칸에 비율을 지켜 꽉 맞춘 뒤 iconScale 만큼 키운다.
                var ir = raw.rectTransform;
                ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
                var sw = slot.image.width; var sh = slot.image.height;
                var aspect = tr.width / Mathf.Max(1f, tr.height);
                var w = sw; var h = sw / aspect;
                if (h < sh) { h = sh; w = sh * aspect; }   // 덮기 — 빈 띠가 생기지 않게
                ir.sizeDelta = new Vector2(w, h) * iconScale * PixelToLocal(slotRt, slot.image);
                ir.anchoredPosition = Vector2.zero;
            }

            // 이름 — 검은 띠 안. 누르면 세부 정보.
            var name = NewText("Name", rt, NameOf(clue), paperTitleSize, paperTitleColor, TextAlignmentOptions.MidlineLeft);
            PlaceInPixels(name.rectTransform, slot.title, u);
            name.rectTransform.offsetMin = new Vector2(14f, 0f); name.rectTransform.offsetMax = new Vector2(-10f, 0f);
            name.fontStyle = FontStyles.Bold;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true; name.fontSizeMin = paperTitleSize * 0.7f; name.fontSizeMax = paperTitleSize;
            name.raycastTarget = true;
            if (titleMaterial != null) name.fontSharedMaterial = titleMaterial;
            var nameRelay = name.gameObject.AddComponent<ClickRelay>();
            nameRelay.Clicked += e =>
            {
                if (_replacing || ConfirmOpen || (group != null && !group.interactable)) return;
                ReadRequested?.Invoke(row.clue);
            };
            nameRelay.HoverChanged += on =>
            {
                var ok = on && (group == null || group.interactable) && !_replacing;
                name.color = ok ? paperTitleHover : paperTitleColor;
                name.fontStyle = ok ? FontStyles.Bold | FontStyles.Underline : FontStyles.Bold;
            };

            // 내용 뒤에 옅은 종이빛 — 질감 · 얼룩 위에서도 글이 읽히게 (2026-12-16 제작자: 살짝 글로우).
            if (excerptHalo.a > 0.01f)
            {
                var halo = NewImage("TextHalo", rt, excerptHalo);
                PlaceInPixels(halo.rectTransform, slot.text, u);
                halo.rectTransform.offsetMin = new Vector2(-10f, -10f); halo.rectTransform.offsetMax = new Vector2(10f, 6f);
                halo.sprite = SoftFillSprite(); halo.type = Image.Type.Sliced;
                halo.raycastTarget = false;
            }

            // 내용 — 강조 구간은 밑줄.
            row.excerptSource = _inventory != null ? _inventory.TooltipOf(clue) : clue.Tooltip;
            var ex = NewText("Excerpt", rt, string.Empty, paperExcerptSize, inkColor, TextAlignmentOptions.TopLeft);
            PlaceInPixels(ex.rectTransform, slot.text, u);
            ex.rectTransform.offsetMin = new Vector2(10f, 0f); ex.rectTransform.offsetMax = new Vector2(-10f, 0f);
            ex.textWrappingMode = TextWrappingModes.Normal;
            ex.overflowMode = TextOverflowModes.Ellipsis;
            ex.lineSpacing = 10f;
            ex.characterSpacing = -0.5f;
            // 칸이 좁아 한 문장이 넘치면 글자를 조금 줄여 끝까지 보이게.
            ex.enableAutoSizing = true; ex.fontSizeMin = paperExcerptSize * 0.8f; ex.fontSizeMax = paperExcerptSize;
            ex.wordSpacing = 2f;
            if (excerptMaterial != null) ex.fontSharedMaterial = excerptMaterial;
            row.excerpt = ex;

            // 선이 붙는 곳 — 두 서류 사이(골) 쪽 끝, 이름 띠 높이.
            var towardGutterRight = isLead == leadsOnLeft;
            var anchor = NewRect("LinkAnchor", rt);
            var ty = 1f - ((slot.title.center.y - u.yMin) / Mathf.Max(1f, u.height));
            anchor.anchorMin = anchor.anchorMax = new Vector2(towardGutterRight ? 1f : 0f, ty);
            anchor.sizeDelta = Vector2.zero;
            row.anchor = anchor;

            Hook(rt.gameObject, row);
            return row;
        }

        // ---------------------------------------------------------------- Evidence 행

        private Row BuildEvidenceRow(ClueDefinition clue, int index, int perPage)
        {
            var row = new Row { clue = clue, isLead = false };
            var rt = NewRect("Evidence_" + clue.Id, evidenceBody);
            var h = 1f / perPage;
            rt.anchorMin = new Vector2(0f, 1f - h * (index + 1));
            rt.anchorMax = new Vector2(1f, 1f - h * index);
            rt.offsetMin = new Vector2(0f, 6f);
            rt.offsetMax = new Vector2(0f, -6f);
            row.rt = rt;

            row.bg = rt.gameObject.AddComponent<Image>();
            row.bg.sprite = panelSprite; row.bg.type = Image.Type.Sliced;
            row.bg.color = new Color(0f, 0f, 0f, 0f);

            // 지그재그 — 스케치처럼 그림이 왼쪽, 오른쪽, 왼쪽.
            var thumbLeft = index % 2 == 0;
            const float thumb = 164f;

            var frame = NewImage("Frame", rt, available);
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(thumbLeft ? 0f : 1f, 0.5f);
            frt.pivot = new Vector2(thumbLeft ? 0f : 1f, 0.5f);
            frt.sizeDelta = new Vector2(thumb, thumb);
            frt.anchoredPosition = new Vector2(thumbLeft ? 8f : -8f, 0f);
            frame.raycastTarget = false;
            row.frame = frame;

            var fill = NewImage("Fill", frt, thumbFill);
            Stretch(fill.rectTransform, 5f);
            fill.raycastTarget = false;
            if (clue.Icon != null)
            {
                var icon = NewImage("Icon", frt, Color.white);
                Stretch(icon.rectTransform, 12f);
                icon.sprite = clue.Icon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }

            var textBox = NewRect("Text", rt);
            textBox.anchorMin = new Vector2(0f, 0f);
            textBox.anchorMax = new Vector2(1f, 1f);
            textBox.offsetMin = new Vector2(thumbLeft ? thumb + 32f : 12f, 12f);
            textBox.offsetMax = new Vector2(thumbLeft ? -12f : -(thumb + 32f), -12f);

            var name = NewText("Name", textBox, NameOf(clue), nameSize, inkColor, thumbLeft ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight);
            name.fontStyle = FontStyles.Bold;
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(1f, 1f); nrt.pivot = new Vector2(0.5f, 1f);
            nrt.sizeDelta = new Vector2(0f, nameSize * 1.5f); nrt.anchoredPosition = Vector2.zero;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.textWrappingMode = TextWrappingModes.NoWrap;

            row.excerptSource = _inventory != null ? _inventory.TooltipOf(clue) : clue.Tooltip;
            var ex = NewText("Excerpt", textBox, string.Empty, excerptSize, inkSoft, thumbLeft ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight);
            var ert = ex.rectTransform;
            ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one;
            ert.offsetMin = Vector2.zero; ert.offsetMax = new Vector2(0f, -(nameSize * 1.6f));
            ex.textWrappingMode = TextWrappingModes.Normal;
            ex.overflowMode = TextOverflowModes.Ellipsis;
            ex.lineSpacing = 6f;
            row.excerpt = ex;

            // 선은 행의 오른쪽 끝(두 장 사이의 골 쪽)에서 나간다.
            var anchor = NewRect("LinkAnchor", rt);
            anchor.anchorMin = anchor.anchorMax = new Vector2(1f, 0.5f);
            anchor.sizeDelta = Vector2.zero;
            row.anchor = anchor;

            Hook(rt.gameObject, row);
            return row;
        }

        // ---------------------------------------------------------------- Leads 행

        private Row BuildLeadRow(ClueDefinition clue, int index, int perPage)
        {
            var row = new Row { clue = clue, isLead = true };
            var rt = NewRect("Lead_" + clue.Id, leadsBody);
            var h = 1f / perPage;
            rt.anchorMin = new Vector2(0f, 1f - h * (index + 1));
            rt.anchorMax = new Vector2(1f, 1f - h * index);
            rt.offsetMin = new Vector2(0f, 6f);
            rt.offsetMax = new Vector2(0f, -6f);
            row.rt = rt;

            row.bg = rt.gameObject.AddComponent<Image>();
            row.bg.sprite = panelSprite; row.bg.type = Image.Type.Sliced;
            row.bg.color = new Color(0f, 0f, 0f, 0f);

            // 이름표 — 테두리 판 + 점 + 이름.
            var tagName = NameOf(clue);
            var tagWidth = Mathf.Clamp(tagName.Length * tagSize * 0.95f + 64f, 180f, 460f);
            var frame = NewImage("TagFrame", rt, available);
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 1f);
            frt.pivot = new Vector2(0f, 1f);
            frt.sizeDelta = new Vector2(tagWidth, 52f);
            frt.anchoredPosition = new Vector2(8f, -8f);
            frame.raycastTarget = false;
            row.frame = frame;

            var tag = NewImage("Tag", frt, tagFill);
            Stretch(tag.rectTransform, 4f);
            tag.raycastTarget = false;
            var dot = NewText("Dot", frt, "●", tagSize - 4f, tagText, TextAlignmentOptions.Center);
            var drt = dot.rectTransform;
            drt.anchorMin = drt.anchorMax = new Vector2(0f, 0.5f); drt.pivot = new Vector2(0f, 0.5f);
            drt.sizeDelta = new Vector2(28f, 40f); drt.anchoredPosition = new Vector2(12f, 0f);
            var label = NewText("Name", frt, tagName, tagSize, tagText, TextAlignmentOptions.Left);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(44f, 0f); lrt.offsetMax = new Vector2(-12f, 0f);
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            row.excerptSource = _inventory != null ? _inventory.TooltipOf(clue) : clue.Tooltip;
            var ex = NewText("Excerpt", rt, string.Empty, excerptSize, inkSoft, TextAlignmentOptions.TopLeft);
            var ert = ex.rectTransform;
            ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one;
            ert.offsetMin = new Vector2(24f, 10f); ert.offsetMax = new Vector2(-16f, -72f);
            ex.textWrappingMode = TextWrappingModes.Normal;
            ex.overflowMode = TextOverflowModes.Ellipsis;
            ex.lineSpacing = 6f;
            row.excerpt = ex;

            // 선은 이름표의 왼쪽 끝으로 들어온다.
            var anchor = NewRect("LinkAnchor", frt);
            anchor.anchorMin = anchor.anchorMax = new Vector2(0f, 0.5f);
            anchor.sizeDelta = Vector2.zero;
            row.anchor = anchor;

            Hook(rt.gameObject, row);
            return row;
        }

        private string NameOf(ClueDefinition clue)
            => _inventory != null ? _inventory.DisplayName(clue.Id) : clue.ReadName;

        private void Hook(GameObject go, Row row)
        {
            var relay = go.AddComponent<ClickRelay>();
            relay.Clicked += e =>
            {
                if (_replacing || ConfirmOpen || (group != null && !group.interactable)) return;
                if (e.button == PointerEventData.InputButton.Right) { ReadRequested?.Invoke(row.clue); return; }
                if (e.button != PointerEventData.InputButton.Left) return;
                if (row.isLead) LeadPicked?.Invoke(row.clue); else EvidencePicked?.Invoke(row.clue);
            };
            relay.HoverChanged += on =>
            {
                if (row.bg == null || IsPicked(row)) return;
                row.bg.color = on && (group == null || group.interactable) && !_replacing
                    ? new Color(0f, 0f, 0f, 0.06f) : new Color(0f, 0f, 0f, 0f);
            };
        }

        // ================================================================ 고르기 · 잇기

        /// <summary>고른 것과, 도장을 누를 수 있는지. 둘 다 고르면 선이 이어진다.</summary>
        public void SetSelection(ClueDefinition evidence, ClueDefinition lead, bool combinable, string hint)
        {
            _pickedEvidence = evidence;
            _pickedLead = lead;
            _combinable = combinable;
            if (hintLabel != null) hintLabel.text = hint ?? string.Empty;
            if (stampLabel != null) stampLabel.alpha = combinable ? 1f : 0.45f;
            if (stamp != null) stamp.interactable = combinable;
            ApplySelectionVisuals();
            UpdateConnector();
        }

        private bool IsPicked(Row r) => r.clue != null && (r.clue == _pickedEvidence || r.clue == _pickedLead);

        private void ApplySelectionVisuals()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                var on = IsPicked(r);
                if (r.bg != null) r.bg.color = on ? (paperLayout ? paperSelectedRow : selectedRow) : new Color(0f, 0f, 0f, 0f);
                if (r.glow != null) r.glow.gameObject.SetActive(on);
                if (r.frame != null) r.frame.color = on ? selected : (paperLayout ? new Color(0f, 0f, 0f, 0f) : available);
                if (r.excerpt != null) r.excerpt.text = paperLayout ? FirstSentence(r.excerptSource, on ? selected : available) : Excerpt(r.excerptSource, on ? selected : available);
            }
        }

        /// <summary>
        /// 툴팁의 강조 구간(&lt;hl&gt;)을 밑줄로 보여 준다 — 이 단서의 '쓸 만한 곳'이다.
        /// 강조 구간이 없는 물품은 첫 줄만. 서류철은 훑어보는 곳이고, 전문은 우클릭으로 연다.
        /// </summary>
        /// <summary>종이 서류철 — 내용 전부(넘치면 말줄임), 강조 구간은 밑줄 (2026-12-16).</summary>
        private static string FullExcerpt(string tooltip, Color hl)
        {
            if (string.IsNullOrEmpty(tooltip)) return string.Empty;
            var hex = ColorUtility.ToHtmlStringRGB(hl);
            return tooltip.Replace("<hl>", $"<color=#{hex}><u>").Replace("</hl>", "</u></color>");
        }

        private static string Excerpt(string tooltip, Color hl)
        {
            if (string.IsNullOrEmpty(tooltip)) return string.Empty;
            var hex = ColorUtility.ToHtmlStringRGB(hl);
            var a = tooltip.IndexOf("<hl>", StringComparison.Ordinal);
            var b = a >= 0 ? tooltip.IndexOf("</hl>", a, StringComparison.Ordinal) : -1;
            if (a >= 0 && b > a)
            {
                var inner = tooltip.Substring(a + 4, b - a - 4).Replace("\n", " ");
                return $"<color=#{hex}><u>{inner}</u></color>";
            }
            var first = tooltip.Split('\n')[0];
            if (first.Length > 64) first = first.Substring(0, 64) + "…";
            return first.Replace("<hl>", string.Empty).Replace("</hl>", string.Empty);
        }

        /// <summary>
        /// 종이 서류철 — 첫 문장만, 나머지가 있으면 다음 줄에 '…' (2026-12-16 제작자). 강조 구간은 밑줄.
        /// </summary>
        private static string FirstSentence(string tooltip, Color hl)
        {
            if (string.IsNullOrEmpty(tooltip)) return string.Empty;
            var paras = tooltip.Replace("\r", string.Empty).Split('\n');
            int idx = -1;
            for (int i = 0; i < paras.Length; i++) if (!string.IsNullOrWhiteSpace(paras[i])) { idx = i; break; }
            if (idx < 0) return string.Empty;
            var first = paras[idx].Trim();

            var cut = -1;
            for (int i = 0; i < first.Length; i++)
            {
                var c = first[i];
                if (c != '.' && c != '?' && c != '!' && c != '…') continue;
                var j = i;
                while (j + 1 < first.Length && (first[j + 1] == '.' || first[j + 1] == '…' || first[j + 1] == '?' || first[j + 1] == '!')) j++;
                if (j + 1 >= first.Length || first[j + 1] == ' ' || first[j + 1] == '<') { cut = j + 1; break; }
                i = j;
            }
            var sentence = cut > 0 ? first.Substring(0, cut) : first;
            var rest = cut > 0 ? first.Substring(cut).Replace("</hl>", string.Empty).Trim() : string.Empty;
            var more = rest.Length > 0;
            for (int i = idx + 1; i < paras.Length && !more; i++) if (!string.IsNullOrWhiteSpace(paras[i])) more = true;

            // 강조 구간이 문장 가운데서 잘렸으면 닫아 준다.
            var open = CountOf(sentence, "<hl>") - CountOf(sentence, "</hl>");
            if (open > 0) sentence += "</hl>";

            var hex = ColorUtility.ToHtmlStringRGB(hl);
            sentence = sentence.Replace("<hl>", $"<color=#{hex}><u>").Replace("</hl>", "</u></color>");
            return more ? sentence + "\n…" : sentence;
        }

        private static int CountOf(string s, string sub)
        {
            int n = 0, at = 0;
            while ((at = s.IndexOf(sub, at, StringComparison.Ordinal)) >= 0) { n++; at += sub.Length; }
            return n;
        }

        private void LateUpdate()
        {
            // 레이아웃이 한 박자 늦게 잡히는 경우가 있어, 선이 떠 있는 동안은 매 프레임 맞춘다.
            if (_pickedEvidence != null && _pickedLead != null) UpdateConnector();

            // 고른 칸 둘레의 빛이 천천히 점멸한다.
            var k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(0.2f, pickGlowPeriod));
            for (int i = 0; i < _rows.Count; i++)
            {
                var g = _rows[i].glow;
                if (g == null || !g.gameObject.activeSelf) continue;
                var c = pickGlowColor; c.a *= Mathf.Lerp(0.25f, 0.85f, k);
                g.color = c;
            }
        }

        /// <summary>
        /// 두 행을 붉은 선으로 잇는다 — 물품 행의 오른쪽 끝에서 나와, 두 장 사이의 골을 따라 내려가,
        /// 정황 이름표의 왼쪽 끝으로 들어간다. 도장은 골 위, 선의 가운데에 뜬다.
        /// </summary>
        private void UpdateConnector()
        {
            Row ev = null, ld = null;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].clue == _pickedEvidence && !_rows[i].isLead) ev = _rows[i];
                if (_rows[i].clue == _pickedLead && _rows[i].isLead) ld = _rows[i];
            }

            var show = ev != null && ld != null && overlay != null;
            SetLineVisible(show);
            if (stamp != null) stamp.gameObject.SetActive(show);
            if (!show) return;

            var p0 = ToOverlay(ev.anchor);
            var p1 = ToOverlay(ld.anchor);
            var gx = GutterX();

            Segment(lineA, new Vector2(p0.x, p0.y), new Vector2(gx, p0.y));
            Segment(lineB, new Vector2(gx, p0.y), new Vector2(gx, p1.y));
            Segment(lineC, new Vector2(gx, p1.y), new Vector2(p1.x, p1.y));

            if (stamp != null)
            {
                var srt = stamp.transform as RectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(gx, (p0.y + p1.y) * 0.5f);
            }
        }

        private float GutterX()
        {
            if (gutter != null) return overlay.InverseTransformPoint(gutter.position).x;
            if (evidencePage == null || leadsPage == null) return 0f;
            var a = new Vector3[4]; var b = new Vector3[4];
            evidencePage.GetWorldCorners(a);
            leadsPage.GetWorldCorners(b);
            var right = overlay.InverseTransformPoint(a[2]).x;
            var left = overlay.InverseTransformPoint(b[0]).x;
            return (right + left) * 0.5f;
        }

        private Vector2 ToOverlay(RectTransform rt)
        {
            var p = overlay.InverseTransformPoint(rt.position);
            return new Vector2(p.x, p.y);
        }

        private void Segment(Image img, Vector2 from, Vector2 to)
        {
            if (img == null) return;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var horizontal = Mathf.Abs(from.y - to.y) < 0.5f;
            var len = horizontal ? Mathf.Abs(to.x - from.x) : Mathf.Abs(to.y - from.y);
            rt.sizeDelta = horizontal ? new Vector2(len + lineThickness, lineThickness) : new Vector2(lineThickness, len + lineThickness);
            rt.anchoredPosition = (from + to) * 0.5f;
        }

        private void SetLineVisible(bool on)
        {
            if (lineA != null) lineA.enabled = on;
            if (lineB != null) lineB.enabled = on;
            if (lineC != null) lineC.enabled = on;
        }

        // ================================================================ 가설 탭

        /// <summary>
        /// 가설 탭을 채운다. 이미 꽂힌 가설은 제자리를 지키고, 빠진 자리에 새 것이 들어간다 —
        /// 지우고 새로 세웠을 때 탭 순서가 뒤섞이지 않게.
        /// </summary>
        public void SetHypotheses(IReadOnlyList<ClueDefinition> hypotheses)
        {
            var ids = new HashSet<string>();
            if (hypotheses != null) foreach (var h in hypotheses) if (h != null) ids.Add(h.Id);

            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i] != null && !ids.Contains(_slots[i])) _slots[i] = null;

            if (hypotheses != null)
            {
                foreach (var h in hypotheses)
                {
                    if (h == null || Array.IndexOf(_slots, h.Id) >= 0) continue;
                    var free = Array.IndexOf(_slots, null);
                    if (free >= 0) _slots[free] = h.Id;
                }
            }
            RenderTabs();
        }

        private void RenderTabs()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                var t = tabs[i];
                if (t?.root == null) continue;
                var locked = i >= _slots.Length;
                var filled = !locked && _slots[i] != null;
                // 2026-12-16 빈 칸에도 '비어 있음'을 옅게 적어 칸이 보이게.
                if (t.title != null)
                {
                    t.title.text = filled ? "〈" + NameOfId(_slots[i]) + "〉" : (locked ? string.Empty : emptyTabText);
                    var c = t.title.color; c.a = filled ? 1f : 0.45f; t.title.color = c;
                }
                if (t.lens != null) t.lens.enabled = filled;
                if (t.button != null) t.button.interactable = filled;
                if (t.barFrame != null) t.barFrame.color = _replacing && filled ? selected : new Color(0f, 0f, 0f, 0f);
                if (t.hatch != null) t.hatch.SetActive(locked);
                if (t.pill != null) t.pill.alpha = locked ? 0.4f : 1f;
                if (t.trash != null)
                {
                    t.trash.gameObject.SetActive(filled && !_replacing);
                    t.trash.interactable = filled && !_replacing;
                }
            }
        }

        private string NameOfId(string id)
        {
            if (_inventory == null) return id;
            var c = _inventory.Get(id);
            return c != null ? _inventory.DisplayName(id) : id;
        }

        private void OnTabClicked(int index)
        {
            if (index < 0 || index >= _slots.Length || _slots[index] == null) return;
            var id = _slots[index];
            if (_replacing) { ReplacePicked?.Invoke(id); return; }
            if (ConfirmOpen || (group != null && !group.interactable)) return;
            var clue = _inventory != null ? _inventory.Get(id) : null;
            if (clue != null) ReadRequested?.Invoke(clue);
        }

        private void OnTrashClicked(int index)
        {
            if (_replacing || ConfirmOpen || (group != null && !group.interactable)) return;
            if (index < 0 || index >= _slots.Length || _slots[index] == null) return;
            DeleteRequested?.Invoke(_slots[index]);
        }

        /// <summary>새 가설이 꽂힌 탭을 잠깐 밝힌다.</summary>
        public void Pulse(string hypothesisId)
        {
            var i = Array.IndexOf(_slots, hypothesisId);
            if (i < 0 || i >= tabs.Count || tabs[i]?.root == null || !isActiveAndEnabled) return;
            StartCoroutine(PulseRoutine(tabs[i].root));
        }

        private static IEnumerator PulseRoutine(RectTransform rt)
        {
            var baseScale = rt.localScale;
            var t = 0f;
            const float dur = 0.5f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = baseScale * (1f + 0.08f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur)));
                yield return null;
            }
            rt.localScale = baseScale;
        }

        /// <summary>
        /// 가설 칸이 가득 찼다 — 가운데 새 가설 카드와 「교체 취소」를 띄우고, 나머지는 어두운 막으로 덮어 막는다.
        /// 우측 가설 목록만 막 위로 올려, 누른 탭 자리에 새 가설이 들어간다.
        /// </summary>
        public void BeginReplace(string prompt, string newTitle)
        {
            _replacing = true;
            if (replacePrompt != null) replacePrompt.text = prompt ?? string.Empty;
            if (replaceTitle != null) replaceTitle.text = string.IsNullOrEmpty(newTitle) ? string.Empty : "〈" + newTitle + "〉";
            BlockBehind(true);
            RaiseList(true);
            if (replaceRoot != null) replaceRoot.SetActive(true);
            if (endButton != null) endButton.interactable = false;
            RenderTabs();
        }

        public void EndReplace()
        {
            _replacing = false;
            if (replaceRoot != null) replaceRoot.SetActive(false);
            RaiseList(false);
            BlockBehind(false);
            RenderTabs();
        }

        // ---------------------------------------------------------------- 지우기 경고

        public bool ConfirmOpen => confirmRoot != null && confirmRoot.activeSelf;

        /// <summary>경고 한 번 — 답을 받으면 done(예/아니오).</summary>
        public void ShowConfirm(string message, Action<bool> done)
        {
            if (confirmRoot == null) { done?.Invoke(true); return; }
            _confirmDone = done;
            if (confirmText != null) confirmText.text = message ?? string.Empty;
            BlockBehind(true);
            confirmRoot.SetActive(true);
        }

        private void CloseConfirm(bool yes)
        {
            if (!ConfirmOpen) return;
            confirmRoot.SetActive(false);
            BlockBehind(false);
            var done = _confirmDone;
            _confirmDone = null;
            done?.Invoke(yes);
        }

        /// <summary>어두운 막을 깔고 그 아래 입력을 막는다(덧창 · 교체용). 대사 중 어둡게 하는 SetDim 과 같은 막을 쓴다.</summary>
        private void BlockBehind(bool on)
        {
            if (scrim == null) return;
            if (_scrimFade != null) { StopCoroutine(_scrimFade); _scrimFade = null; }
            // 덧창 · 교체 때는 대사용 어둠보다 한 단계 더 짙게 — 밝게 남은 것만 눈에 들어오도록.
            var img = scrim.GetComponent<Image>();
            if (img != null)
            {
                if (_scrimBaseAlpha < 0f) _scrimBaseAlpha = img.color.a;
                var c = img.color; c.a = on ? blockedScrimAlpha : _scrimBaseAlpha; img.color = c;
            }
            scrim.alpha = on ? 1f : 0f;
            scrim.blocksRaycasts = on;
            scrim.interactable = false;
        }

        /// <summary>가설 목록을 막 위로(혹은 제자리로).</summary>
        private void RaiseList(bool on)
        {
            if (hypothesisList == null || scrim == null) return;
            if (on)
            {
                if (_listSiblingIndex < 0) _listSiblingIndex = hypothesisList.GetSiblingIndex();
                var s = scrim.transform.GetSiblingIndex();
                // 앞에서 뒤로 옮기면 그 자리에 들어가고 막은 한 칸 당겨진다 — 목록이 막 바로 위가 된다.
                hypothesisList.SetSiblingIndex(_listSiblingIndex < s ? s : s + 1);
            }
            else if (_listSiblingIndex >= 0)
            {
                hypothesisList.SetSiblingIndex(_listSiblingIndex);
                _listSiblingIndex = -1;
            }
        }

        // ================================================================ 상단 · 연출

        public void SetInk(int capacity, int remaining)
        {
            if (ink == null) return;
            ink.SetCapacity(capacity);
            ink.SetRemaining(remaining);
        }

        public void SetInteractable(bool on)
        {
            if (group == null) return;
            group.interactable = on;
            group.blocksRaycasts = true;   // 덮개는 남긴다 — 뒤의 화면이 눌리면 안 된다
        }

        /// <summary>「추리를 마친다」 — 가설이 하나라도 있을 때.</summary>
        public void SetEndEnabled(bool on)
        {
            if (endButton != null) endButton.interactable = on && !_replacing;
        }

        /// <summary>「돌아가기」 — 아직 심문하지 않은 인물이 남아 있을 때.</summary>
        public void SetBackEnabled(bool on)
        {
            if (backButton != null) backButton.interactable = on && !_replacing;
        }

        /// <summary>추론 대사가 흐르는 동안 서류철을 어둡게 덮는다.</summary>
        public void SetDim(bool on) => Fade(scrim, on ? 1f : 0f, 0.25f, ref _scrimFade);

        /// <summary>「가설 도출 성공!」 같은 한 줄을 가운데 띄운다.</summary>
        public void ShowBanner(string text, bool success)
        {
            if (bannerLabel != null)
            {
                bannerLabel.text = text ?? string.Empty;
                bannerLabel.color = success ? successBanner : failBanner;
            }
            Fade(banner, 1f, 0.3f, ref _bannerFade);
        }

        public void HideBanner() => Fade(banner, 0f, 0.25f, ref _bannerFade);

        private void Fade(CanvasGroup g, float target, float seconds, ref Coroutine handle)
        {
            if (g == null) return;
            if (handle != null) StopCoroutine(handle);
            if (!isActiveAndEnabled) { SetAlpha(g, target, false); handle = null; return; }
            handle = StartCoroutine(FadeRoutine(g, target, seconds));
        }

        private static IEnumerator FadeRoutine(CanvasGroup g, float target, float seconds)
        {
            var from = g.alpha;
            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            g.alpha = target;
        }

        private static void SetAlpha(CanvasGroup g, float a, bool blocks)
        {
            if (g == null) return;
            g.alpha = a;
            g.blocksRaycasts = blocks;
            g.interactable = blocks;
        }

        // ================================================================ 만들기 보조

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private Image NewImage(string name, Transform parent, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        private TMP_Text NewText(string name, Transform parent, string content, float size, Color color, TextAlignmentOptions align)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
