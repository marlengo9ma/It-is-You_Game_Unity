using System;
using UnityEngine;

namespace ItIsYou.Data
{
    /// <summary>시계를 돌리는 때 — 페이즈에 들어갈 때 / 대화 묶음이 시작될 때.</summary>
    public enum ClockTrigger
    {
        Phase = 0,
        SequenceNote = 1
    }

    /// <summary>
    /// 흐르는 시계의 한 줄 (2026-12-04 제작자: 컷씬 · 페이즈 전환 · 진행마다 시간이 자연스럽게 바뀌도록).
    /// 챕터 에셋의 '흐르는 시계' 표에 줄을 더하고 시각만 적으면 된다.
    /// </summary>
    [Serializable]
    public class ClockMark
    {
        [Tooltip("메모 — 표에서 알아보기 쉽게 (게임에는 안 나온다).")]
        public string memo;

        [Tooltip("언제 시계를 돌릴까 — 페이즈에 들어갈 때 / 대화 묶음이 시작될 때.")]
        public ClockTrigger trigger = ClockTrigger.Phase;

        [Tooltip("페이즈 (위에서 '페이즈'를 골랐을 때).")]
        public GamePhase phase = GamePhase.None;

        [Tooltip("대화 묶음 이름 — 일부만 적어도 된다 (위에서 '대화 묶음'을 골랐을 때). 예: 일러스트 컷씬#1")]
        public string sequenceNote;

        [Tooltip("시각 (24시간, 시:분). 예: 10:24, 14:05")]
        public string time = "10:24";

        /// <summary>시각을 자정부터의 분으로. 읽을 수 없으면 -1.</summary>
        public int Minutes => ParseMinutes(time);

        public static int ParseMinutes(string hhmm)
        {
            if (string.IsNullOrWhiteSpace(hhmm)) return -1;
            var parts = hhmm.Trim().Split(':');
            if (parts.Length != 2) return -1;
            if (!int.TryParse(parts[0], out var h) || !int.TryParse(parts[1], out var m)) return -1;
            if (h < 0 || m < 0 || m > 59) return -1;
            return h * 60 + m;
        }

        public static ClockMark AtPhase(GamePhase phase, string time, string memo = null)
            => new ClockMark { trigger = ClockTrigger.Phase, phase = phase, time = time, memo = memo };

        public static ClockMark AtSequence(string note, string time, string memo = null)
            => new ClockMark { trigger = ClockTrigger.SequenceNote, sequenceNote = note, time = time, memo = memo };
    }
}
