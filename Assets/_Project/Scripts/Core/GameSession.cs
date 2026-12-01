using System;
using System.Collections.Generic;
using ItIsYou.Clues;
using ItIsYou.Data;
using UnityEngine;

namespace ItIsYou.Core
{
    /// <summary>
    /// 한 판을 관통하는 상태. 단서 보관함, 신뢰도, 플레이 성향, 수집한 컷씬을 들고 있다.
    ///
    /// 성향 집계가 여기 있는 이유는 기획서의
    /// "챕터 중간마다의 플레이어의 성향 표시와 타 유저와의 선택지 차이,
    ///  수집한 컷씬을 표시" 때문이다. 엔딩 크레딧에서 쓰인다.
    /// </summary>
    public class GameSession
    {
        private readonly Dictionary<ChoiceTone, int> _toneCounts = new Dictionary<ChoiceTone, int>();
        private readonly HashSet<string> _seenCutsceneIds = new HashSet<string>();
        private readonly HashSet<string> _craftedRecipeIds = new HashSet<string>();
        private readonly HashSet<string> _flags = new HashSet<string>();

        /// <summary>판의 표시 (2026-11-30) — 예: 기시감(게임오버 뒤 다시 시작), 자백.</summary>
        public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && _flags.Contains(flag);
        public void SetFlag(string flag) { if (!string.IsNullOrEmpty(flag)) _flags.Add(flag); }
        public void ClearFlag(string flag) { if (!string.IsNullOrEmpty(flag)) _flags.Remove(flag); }

        public ClueInventory Clues { get; } = new ClueInventory();

        /// <summary>누적 신뢰도. 0 미만으로 내려가면 최종 판정에서 불리해진다.</summary>
        public int Trust { get; private set; }

        public GameOverKind GameOver { get; private set; } = GameOverKind.None;

        /// <summary>플레이어가 지목한 용의자 id. 아직 지목 전이면 null.</summary>
        public string AccusedSuspectId { get; private set; }

        public event Action<int> TrustChanged;
        public event Action<GameOverKind> GameOverTriggered;

        public bool IsGameOver => GameOver != GameOverKind.None;

        // --------------------------------------------------------------- 신뢰도

        public void AddTrust(int delta)
        {
            if (delta == 0) return;
            Trust += delta;
            TrustChanged?.Invoke(Trust);
        }

        // --------------------------------------------------------------- 성향

        public void RecordTone(ChoiceTone tone)
        {
            if (tone != ChoiceTone.Friendly && tone != ChoiceTone.Aggressive) return;
            _toneCounts.TryGetValue(tone, out var n);
            _toneCounts[tone] = n + 1;
        }

        public int ToneCount(ChoiceTone tone) => _toneCounts.TryGetValue(tone, out var n) ? n : 0;

        /// <summary>
        /// -1(완전 강압) ~ +1(완전 친근) 사이의 성향 값.
        /// 챕터 사이에 "당신의 수사 성향" 을 보여줄 때 쓴다.
        /// </summary>
        public float ToneBias
        {
            get
            {
                var friendly = ToneCount(ChoiceTone.Friendly);
                var aggressive = ToneCount(ChoiceTone.Aggressive);
                var total = friendly + aggressive;
                if (total == 0) return 0f;
                return (friendly - aggressive) / (float)total;
            }
        }

        // --------------------------------------------------------------- 컷씬

        /// <summary>컷씬을 봤다고 기록한다. 처음 본 것이면 true.</summary>
        public bool MarkCutsceneSeen(string cutsceneId)
            => !string.IsNullOrEmpty(cutsceneId) && _seenCutsceneIds.Add(cutsceneId);

        public bool HasSeenCutscene(string cutsceneId) => _seenCutsceneIds.Contains(cutsceneId);

        public IReadOnlyCollection<string> SeenCutscenes => _seenCutsceneIds;

        // --------------------------------------------------------------- 조합

        public bool MarkRecipeCrafted(string recipeId)
            => !string.IsNullOrEmpty(recipeId) && _craftedRecipeIds.Add(recipeId);

        public bool HasCrafted(string recipeId) => _craftedRecipeIds.Contains(recipeId);

        // --------------------------------------------------------------- 지목

        public void Accuse(string suspectId) => AccusedSuspectId = suspectId;

        // ------------------------------------------------------------ 게임오버

        /// <summary>게임오버 뒤 실패한 페이즈의 시작으로 되돌아갈 때. 단서·성향은 그대로 둔다.</summary>
        public void ClearGameOver() => GameOver = GameOverKind.None;

        public void TriggerGameOver(GameOverKind kind)
        {
            if (kind == GameOverKind.None || IsGameOver) return;
            GameOver = kind;
            GameOverTriggered?.Invoke(kind);
        }

        /// <summary>
        /// 조합 단계에서 재료가 모자라 더 진행할 수 없는가.
        /// 기획서의 "단서 조합 페이즈에서의 단서 부족으로 인한 추합 불가 판정으로
        /// 게임오버(자기 비하 엔딩)" 판정.
        /// </summary>
        public bool CheckDeductionDeadlock(ChapterDefinition chapter)
        {
            if (chapter == null) return false;
            var recipes = chapter.Recipes;
            if (recipes == null) return false;

            for (int i = 0; i < recipes.Count; i++)
            {
                var recipe = recipes[i];
                if (recipe == null || !recipe.IsRequiredForAccusation) continue;
                if (!recipe.CanCraftWith(Clues.OwnedIds)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ 세이브

        /// <summary>판 상태를 세이브에 적는다. 단서는 수집 순서대로.</summary>
        public void CaptureInto(SaveData data)
        {
            data.clues = new List<string>(Clues.OrderedIds);
            data.readClues = new List<string>();
            data.promotedClues = new List<string>();
            foreach (var id in Clues.OrderedIds)
            {
                if (Clues.HasBeenRead(id)) data.readClues.Add(id);
                var c = Clues.Get(id);
                if (c != null && c.Kind == ClueKind.Object && Clues.IsPromoted(id)) data.promotedClues.Add(id);
            }
            data.trust = Trust;
            data.friendly = ToneCount(ChoiceTone.Friendly);
            data.aggressive = ToneCount(ChoiceTone.Aggressive);
            data.seenCutscenes = new List<string>(_seenCutsceneIds);
            data.craftedRecipes = new List<string>(_craftedRecipeIds);
            data.accusedId = AccusedSuspectId;
            data.clueDetails = Clues.CaptureDetails();
            data.collectedKeys = Clues.CaptureKeys();
            data.flags = new List<string>(_flags);
        }

        /// <summary>세이브에서 판 상태를 되살린다. 단서는 database 에서 id 로 찾는다(못 찾은 id 는 건너뛴다).</summary>
        public void RestoreFrom(SaveData data, GameDatabase database)
        {
            if (data == null) return;
            var owned = new List<ClueDefinition>();
            if (data.clues != null && database != null)
                foreach (var id in data.clues)
                {
                    var c = database.GetClue(id);
                    if (c != null) owned.Add(c);
                    else Debug.LogWarning($"[It is You] 세이브의 단서 '{id}' 를 데이터에서 찾지 못해 건너뜁니다.");
                }
            Clues.Restore(owned, data.readClues, data.promotedClues);
            Clues.RestoreDetails(data.clueDetails, data.collectedKeys);
            _flags.Clear();
            if (data.flags != null) foreach (var f in data.flags) if (!string.IsNullOrEmpty(f)) _flags.Add(f);
            Trust = data.trust;
            _toneCounts.Clear();
            if (data.friendly > 0) _toneCounts[ChoiceTone.Friendly] = data.friendly;
            if (data.aggressive > 0) _toneCounts[ChoiceTone.Aggressive] = data.aggressive;
            _seenCutsceneIds.Clear();
            if (data.seenCutscenes != null) foreach (var id in data.seenCutscenes) _seenCutsceneIds.Add(id);
            _craftedRecipeIds.Clear();
            if (data.craftedRecipes != null) foreach (var id in data.craftedRecipes) _craftedRecipeIds.Add(id);
            AccusedSuspectId = string.IsNullOrEmpty(data.accusedId) ? null : data.accusedId;
            GameOver = GameOverKind.None;
        }

        public void Reset()
        {
            Clues.Clear();
            _toneCounts.Clear();
            _seenCutsceneIds.Clear();
            _craftedRecipeIds.Clear();
            _flags.Clear();
            Trust = 0;
            GameOver = GameOverKind.None;
            AccusedSuspectId = null;
        }
    }
}
