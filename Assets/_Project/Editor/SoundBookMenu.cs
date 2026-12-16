using ItIsYou.Core;
using ItIsYou.Data;
using UnityEditor;
using UnityEngine;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 사운드 표 (2026-12-03) — 장면 · 대사 기준으로 배경음 · 환경음 · 효과음을 정하는 표를 연다(없으면 만든다).
    /// 표는 Assets/_Project/Resources/SoundBook.asset 하나 — 게임이 시작될 때 저절로 읽힌다.
    /// </summary>
    public static class SoundBookMenu
    {
        private const string Folder = "Assets/_Project/Resources";
        private const string AssetPath = Folder + "/" + SoundDirector.BookResource + ".asset";

        [MenuItem("It is You/12. 사운드 표 열기 (배경음 · 환경음 · 효과음)", priority = 72)]
        public static void Open()
        {
            var book = Ensure();
            Selection.activeObject = book;
            EditorGUIUtility.PingObject(book);
        }

        public static SoundBook Ensure()
        {
            var book = AssetDatabase.LoadAssetAtPath<SoundBook>(AssetPath);
            if (book != null) return book;
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            book = ScriptableObject.CreateInstance<SoundBook>();
            // 자주 쓸 자리를 미리 만들어 둔다 — 소리 파일만 끌어다 넣으면 된다.
            book.cues.Add(new SoundBook.SoundCue { note = "타이틀", trigger = SoundTrigger.SceneStart, text = "Title", bgm = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "인트로 카툰 — 배경음 없이 환경음만", trigger = SoundTrigger.SceneStart, text = "Prologue", bgm = SoundChange.Stop, ambience = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "카툰 C1 웅성 (효과음)", trigger = SoundTrigger.ComicCut, text = "C1_1A" });
            book.cues.Add(new SoundBook.SoundCue { note = "카툰 C1 달그락 (효과음)", trigger = SoundTrigger.ComicCut, text = "C1_2A" });
            book.cues.Add(new SoundBook.SoundCue { note = "이동 — 기차역에서 객실로 (걷는 소리)", trigger = SoundTrigger.Move, text = "객실로" });
            book.cues.Add(new SoundBook.SoundCue { note = "이동 — 화장실로 (걷는 소리)", trigger = SoundTrigger.Move, text = "화장실로" });
            book.cues.Add(new SoundBook.SoundCue { note = "이동 — 옆 칸으로 (걷는 소리)", trigger = SoundTrigger.Move, text = "옆칸으로" });
            book.cues.Add(new SoundBook.SoundCue { note = "기차역 대화", trigger = SoundTrigger.Phase, phase = GamePhase.Prelude, bgm = SoundChange.Change, ambience = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "객실 대화", trigger = SoundTrigger.Phase, phase = GamePhase.PreIncidentTalk, bgm = SoundChange.Change, ambience = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "단서 수집", trigger = SoundTrigger.Phase, phase = GamePhase.ClueCollection, bgm = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "심문", trigger = SoundTrigger.Phase, phase = GamePhase.Interrogation1, bgm = SoundChange.Change });
            book.cues.Add(new SoundBook.SoundCue { note = "추론", trigger = SoundTrigger.Phase, phase = GamePhase.Deduction, bgm = SoundChange.Change });
            AssetDatabase.CreateAsset(book, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[It is You] 사운드 표를 만들었습니다 — " + AssetPath);
            return book;
        }
    }
}
