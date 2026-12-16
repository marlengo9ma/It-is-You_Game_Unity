using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ItIsYou.Data
{
    /// <summary>
    /// 대사와 툴팁에 쓰는 인라인 마크업 규칙.
    ///
    /// <list type="bullet">
    /// <item><c>&lt;clue=ID&gt;문구&lt;/clue&gt;</c> — 심문 중 클릭해 증언으로 수집 가능한 구간.
    /// TMP 의 link + underline 으로 변환된다.</item>
    /// <item><c>&lt;hl&gt;문구&lt;/hl&gt;</c> — 단서 툴팁에서 "단서로 쓸 수 있음"을 알리는 강조 구간.
    /// 열람창에서는 이 구간을 눌러 수집 오브젝트를 단서 오브젝트로 승격한다.</item>
    /// </list>
    ///
    /// 기획 문서를 그대로 옮겨 적을 수 있도록 태그 문법을 단순하게 유지한다.
    /// 실제 TMP 태그는 런타임에서 생성하므로, 데이터에는 게임 규칙만 남는다.
    /// </summary>
    public static class DialogueMarkup
    {
        private static readonly Regex ClueTag =
            new Regex(@"<clue=(?<id>[^>]+)>(?<body>.*?)</clue>", RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex HighlightTag =
            new Regex(@"<hl>(?<body>.*?)</hl>", RegexOptions.Singleline | RegexOptions.Compiled);

        /// <summary>기본 강조 색. 단서로 쓸 수 있는 구간에 쓴다.</summary>
        public const string HighlightColor = "#C9A227";

        /// <summary>아직 모으지 않은(누를 수 있는) 구간의 색 — 진한 금색 + 굵게 + 밑줄 (2026-12-13 제작자). 밝은 말풍선 위에서도 읽히는 진하기.</summary>
        public const string CollectableColor = "#B07C0C";

        /// <summary>누를 수 있는 구간의 모양.</summary>
        public static string CollectableSpan(string id, string body)
            => $"<link=\"{id}\"><b><color={CollectableColor}><u>{body}</u></color></b></link>";

        /// <summary>
        /// 이미 화면에 찍힌 글에서 그 구간만 '모은 모양'(강조색, 밑줄 없음)으로 바꾼다.
        /// 글자 수가 그대로라 타자기 진행 · 기억 왜곡 글자도 그대로 남는다.
        /// </summary>
        public static string MarkCollected(string rich, string id)
        {
            if (string.IsNullOrEmpty(rich) || string.IsNullOrEmpty(id)) return rich;
            var pattern = "<link=\"" + Regex.Escape(id) + "\"><b><color=[^>]*><u>(?<body>.*?)</u></color></b></link>";
            return Regex.Replace(rich, pattern, m => $"<color={HighlightColor}>{m.Groups["body"].Value}</color>", RegexOptions.Singleline);
        }

        /// <summary>열람창에서 강조 구간에 붙는 TMP 링크 id.</summary>
        public const string PromoteLinkId = "promote";

        /// <summary>본문에 들어 있는 모든 단서 id 를 등장 순서대로 돌려준다.</summary>
        public static IEnumerable<string> ExtractClueIds(string source)
        {
            if (string.IsNullOrEmpty(source)) yield break;
            foreach (Match m in ClueTag.Matches(source))
            {
                var id = m.Groups["id"].Value.Trim();
                if (!string.IsNullOrEmpty(id)) yield return id;
            }
        }

        /// <summary>
        /// TMP 에 넘길 문자열로 변환한다.
        /// <paramref name="collectedClueIds"/> 에 이미 있는 단서는 밑줄을 지우고 수집 완료 색으로 칠한다.
        /// <paramref name="collectable"/> 이 false 면(예: 기억 짐작에서 왜곡된 구간) 링크 자체를 만들지 않는다.
        /// </summary>
        /// <summary>
        /// 인물 대사의 괄호 지시문 "(…)" 을 화면에 보이지 않게 한다 (2026-12-01 제작자). 데이터의 글은 그대로 남는다.
        /// 지문(나레이션) 줄의 괄호 — "다행(?)인지", "…(생략)" — 와 효과음 "((쾅))" 은 그대로 보인다.
        /// </summary>
        public static bool HideParentheticals = true;

        private static readonly Regex Parenthetical = new Regex(@"\s*[\(（][^\(\)（）]*[\)）]", RegexOptions.Compiled);
        private static readonly Regex SoundEffect = new Regex(@"[\(（][\(（][^\(\)（）]*[\)）][\)）]", RegexOptions.Compiled);
        private static readonly Regex DoubleSpace = new Regex(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex SoundInDirection = new Regex(@"효과음\s*[‘'""“]?\s*(?<s>[^’‘'""”\)）]+?)\s*[’‘'""”]", RegexOptions.Compiled);

        /// <summary>화면에 낼 본문 — 지문 줄은 그대로, 인물 대사는 괄호 지시문을 지운다(효과음 ((…)) 은 남김).</summary>
        public static string ForDisplay(string text, SpeakerId speaker)
        {
            if (speaker == SpeakerId.Narration) return FixQuotes(text);
            // 고양이의 짧은 괄호 — (그르릉) · (하품) — 는 울음소리로 보인다: ((그르릉)) (2026-12-01 제작자).
            if (speaker == SpeakerId.Cat && !string.IsNullOrEmpty(text)) text = CatSound.Replace(text, m => "((" + m.Groups["s"].Value + "))");
            return FixQuotes(StripParentheticals(text));
        }

        /// <summary>작은따옴표를 앞뒤 글자에 맞춰 바로잡을지. 끄면 시나리오에 적힌 그대로 보인다.</summary>
        public static bool FixSingleQuotes = true;

        /// <summary>
        /// 작은따옴표(' ‘ ’)를 자리에 맞는 모양으로 바꾼다 (2026-12-16 제작자 — 시나리오 원문에 ’단서‘ · ‘세피‘ 처럼
        /// 방향이 섞여 적힌 곳이 있어 화면에서 거꾸로 보였다). 원문 데이터는 그대로 두고 보일 때만 바꾼다.
        /// 앞이 글의 처음 · 빈칸 · 여는 괄호면 여는 따옴표(‘), 앞이 글자 · 숫자면 닫는 따옴표(’),
        /// 그 밖(… . ! ? 뒤)은 열린 따옴표가 남아 있으면 닫고 아니면 연다. &lt;태그&gt; 안은 건드리지 않는다.
        /// </summary>
        public static string FixQuotes(string text)
        {
            if (!FixSingleQuotes || string.IsNullOrEmpty(text)) return text;
            if (text.IndexOf('\'') < 0 && text.IndexOf('\u2018') < 0 && text.IndexOf('\u2019') < 0) return text;
            var sb = new System.Text.StringBuilder(text.Length);
            var prev = '\0';      // 태그를 뺀 바로 앞 글자
            var depth = 0;         // 열린 채인 따옴표 수 (겹따옴표: ‘만년필의 ‘현재’ 위치는 모른다.’)
            var inTag = false;
            foreach (var ch in text)
            {
                if (inTag) { sb.Append(ch); if (ch == '>') inTag = false; continue; }
                if (ch == '<') { inTag = true; sb.Append(ch); continue; }
                if (ch == '\'' || ch == '\u2018' || ch == '\u2019')
                {
                    bool opening;
                    if (prev == '\0' || char.IsWhiteSpace(prev) || "([{“\"「『《〈<—–-·/".IndexOf(prev) >= 0) opening = true;
                    else if (char.IsLetterOrDigit(prev)) opening = false;
                    else opening = depth == 0;
                    sb.Append(opening ? '\u2018' : '\u2019');
                    depth = opening ? depth + 1 : System.Math.Max(0, depth - 1);
                    prev = opening ? '\u2018' : '\u2019';
                    continue;
                }
                sb.Append(ch);
                prev = ch;
            }
            return sb.ToString();
        }

        /// <summary>고양이 울음소리로 볼 괄호 — 띄어쓰기 없는 네 글자 이하(예: (그르릉), (하품)). 겹괄호는 이미 효과음이라 건드리지 않는다.</summary>
        private static readonly Regex CatSound = new Regex(@"(?<![\(（])[\(（](?<s>[^\s\(\)（）/]{1,4})[\)）](?![\)）])", RegexOptions.Compiled);

        /// <summary>괄호로 묶인 구간을 지운다(괄호 안 글 포함). 효과음 ((…)) 은 남긴다. 지운 뒤 남는 겹친 띄어쓰기도 정리한다.</summary>
        public static string StripParentheticals(string source)
        {
            if (!HideParentheticals || string.IsNullOrEmpty(source) || (source.IndexOf('(') < 0 && source.IndexOf('（') < 0)) return source;
            // 효과음 ((…)) 은 잠시 빼 두었다가 되돌린다.
            var kept = new List<string>();
            var result = SoundEffect.Replace(source, m => { kept.Add(m.Value); return "\u0002" + (kept.Count - 1) + "\u0003"; });
            result = Parenthetical.Replace(result, string.Empty);
            result = DoubleSpace.Replace(result, " ").Trim();
            for (int i = 0; i < kept.Count; i++) result = result.Replace("\u0002" + i + "\u0003", kept[i]);
            return result;
        }

        /// <summary>지시문에 적힌 효과음(예: "…-효과음 ‘쾅‘")을 ((쾅)) 꼴로 돌려준다. 없으면 null.</summary>
        public static string SoundEffectIn(string direction, SpeakerId speaker = SpeakerId.Narration)
        {
            if (string.IsNullOrEmpty(direction)) return null;
            var m = SoundInDirection.Match(direction);
            if (m.Success) return "((" + m.Groups["s"].Value.Trim() + "))";
            // 고양이 줄의 지시문이 짧은 소리 하나뿐이면(예: (그르릉)) 울음소리로.
            if (speaker == SpeakerId.Cat)
            {
                var c = CatSound.Match(direction.Trim());
                if (c.Success && c.Length == direction.Trim().Length) return "((" + c.Groups["s"].Value + "))";
            }
            return null;
        }

        public static string ToRichText(string source, ICollection<string> collectedClueIds, bool collectable = true,
            System.Func<string, bool> isAvailable = null)
        {
            if (string.IsNullOrEmpty(source)) return string.Empty;

            var result = ClueTag.Replace(FixQuotes(source), m =>
            {
                var id = m.Groups["id"].Value.Trim();
                var body = m.Groups["body"].Value;

                if (!collectable)
                    return body;

                var alreadyCollected = collectedClueIds != null && collectedClueIds.Contains(id);
                if (alreadyCollected)
                    return $"<color={HighlightColor}>{body}</color>";

                // 2026-11-30 — 그 심증의 문단을 이미 다 모았으면 이 자리는 밑줄 없이 평문으로.
                if (isAvailable != null && !isAvailable(id))
                    return body;

                return CollectableSpan(id, body);
            });

            result = HighlightTag.Replace(result, m => $"<color={HighlightColor}>{m.Groups["body"].Value}</color>");
            return result;
        }

        /// <summary>
        /// 열람창 툴팁용 변환.
        /// 아직 승격되지 않은 수집 오브젝트라면 강조 구간이 밑줄 링크가 되어 누를 수 있고,
        /// 승격된 뒤에는 밑줄 없이 강조색만 남는다.
        /// </summary>
        public static string ToTooltipRichText(string source, bool promotable, bool promoted)
        {
            if (string.IsNullOrEmpty(source)) return string.Empty;

            var result = ClueTag.Replace(FixQuotes(source), m => m.Groups["body"].Value);

            if (promotable && !promoted)
            {
                result = HighlightTag.Replace(result, m =>
                    // 2026-12-16 제작자: 심문의 수집 구간처럼 — 진한 금색 · 굵게 · 밑줄 (글자는 LinkBounce 가 통통 튀게 한다).
                    $"<link=\"{PromoteLinkId}\"><b><color={CollectableColor}><u>{m.Groups["body"].Value}</u></color></b></link>");
            }
            else
            {
                result = HighlightTag.Replace(result, m => $"<color={HighlightColor}>{m.Groups["body"].Value}</color>");
            }
            return result;
        }

        /// <summary>마크업을 모두 벗긴 평문. 로그나 검색에 쓴다.</summary>
        public static string ToPlainText(string source)
        {
            if (string.IsNullOrEmpty(source)) return string.Empty;
            var result = ClueTag.Replace(source, m => m.Groups["body"].Value);
            result = HighlightTag.Replace(result, m => m.Groups["body"].Value);
            return result;
        }

        /// <summary>이 대사 묶음에 클릭해 수집할 거리(밑줄 구간 또는 리액션)가 있는가.</summary>
        public static bool HasCollectable(DialogueSequence sequence)
        {
            if (sequence == null || sequence.IsEmpty) return false;
            var lines = sequence.Lines;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line == null) continue;
                if (line.HasReaction) return true;
                if (!string.IsNullOrEmpty(line.Text) && ClueTag.IsMatch(line.Text)) return true;
            }
            return false;
        }
    }
}
