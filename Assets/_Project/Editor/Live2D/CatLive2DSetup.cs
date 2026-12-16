using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ItIsYou.Data;
using UnityEditor;
using UnityEngine;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 고양이 Live2D 준비 (2026-12-16) — 메뉴 It is You › 10-e.
    ///
    /// 1. 모델 프리팹(Art/Characters/Cat_model/Cat_model.prefab)에 모션 컨트롤러 · 모션 목록 · 겹쳐 움직이기(Live Face)를 붙인다.
    /// 2. 모션 표(Data/Characters/CatMotions.asset)를 만든다 — 기본은 '기본', 나머지 모션은 이름 그대로 칸이 된다.
    ///    대사 줄의 표정 → 모션: 놀람 · 당황 · 화남 · 공포 · 미소 · 서운 · 궁금 · 시선 피함 · 의심 (표에서 고칠 수 있다).
    /// 3. 아트 세트에 연결한다(catLive2D · catLive2DMotions). 그다음 메뉴 2 로 챕터 씬을 다시 만들면 반영된다.
    /// 이미 고친 모션 표 칸은 덮어쓰지 않는다 — 빈 칸만 채운다.
    /// </summary>
    public static class CatLive2DSetup
    {
        public const string ModelFolder = "Assets/_Project/Art/Characters/Cat_model";
        public const string MotionSetPath = "Assets/_Project/Data/Characters/CatMotions.asset";

        private static readonly string[] IdleFiles = { "기본" };

        // 표정 → 모션 칸 [시안]. 모션 표에서 바꿀 수 있다.
        private static readonly (ExpressionId expression, string slot)[] ExpressionSlots =
        {
            (ExpressionId.Surprised, "놀람"),
            (ExpressionId.Flustered, "당황"),
            (ExpressionId.Angry, "화남"),
            (ExpressionId.Fearful, "공포"),
            (ExpressionId.Smile, "미소"),
            (ExpressionId.Sad, "서운"),
            (ExpressionId.Thinking, "궁금"),
            (ExpressionId.Nervous, "시선 피함"),
            (ExpressionId.Sly, "의심"),
        };

        [MenuItem("It is You/10-e. 고양이 Live2D 준비 (모델 · 모션 표)", priority = 64)]
        private static void SetupMenu() => Debug.Log("[It is You] 고양이 Live2D 준비\n" + Setup());

        public static string Setup()
        {
            var log = new List<string>();
            if (!Live2DSetup.HasCubism) return "Live2D Cubism SDK 가 프로젝트에 없습니다.";

            var model3 = Directory.GetFiles(ModelFolder, "*.model3.json").Select(p => p.Replace('\\', '/')).FirstOrDefault();
            if (model3 == null) return "모델(.model3.json)을 찾지 못했습니다: " + ModelFolder;
            var prefabPath = model3.Replace(".model3.json", ".prefab");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return "모델 프리팹이 없습니다: " + prefabPath;

            // 모션이 모델 폴더에 바로 있으면 Cubism 이 한 단계 위(Characters)에 모션 목록을 만든다 — 고양이 폴더로 옮긴다.
            var listPath = $"{ModelFolder}/{Path.GetFileName(ModelFolder)}.fadeMotionList.asset";
            var parent = Path.GetDirectoryName(ModelFolder).Replace('\\', '/');
            var stray = $"{parent}/{Path.GetFileName(parent)}.fadeMotionList.asset";
            if (AssetDatabase.LoadMainAssetAtPath(listPath) == null && AssetDatabase.LoadMainAssetAtPath(stray) != null)
            {
                var err = AssetDatabase.MoveAsset(stray, listPath);
                log.Add(string.IsNullOrEmpty(err) ? "모션 목록을 고양이 폴더로: " + listPath : "⚠ 모션 목록 옮기기 실패: " + err);
            }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var mcType = Type.GetType("Live2D.Cubism.Framework.Motion.CubismMotionController, Live2D.Cubism");
                if (mcType != null && root.GetComponent(mcType) == null) { root.AddComponent(mcType); log.Add("CubismMotionController 추가"); }
                var fcType = Type.GetType("Live2D.Cubism.Framework.MotionFade.CubismFadeController, Live2D.Cubism");
                var fc = fcType != null ? root.GetComponent(fcType) : null;
                var listField = fcType?.GetField("CubismFadeMotionList");
                var list = AssetDatabase.LoadMainAssetAtPath(listPath);
                if (fc != null && listField != null && list != null && !ReferenceEquals(listField.GetValue(fc), list))
                {
                    listField.SetValue(fc, list);
                    log.Add("모션 목록 연결");
                }
                if (list == null) log.Add("⚠ 모션 목록(fadeMotionList)을 찾지 못했습니다 — 모델을 Original Workflow 로 다시 가져와 주세요");
                Live2DSetup.PrepareModel(root, log);
                var animator = root.GetComponent<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null) animator.runtimeAnimatorController = null;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // ---- 모션 표 ----
            var set = Ed.CreateOrLoad<Live2DMotionSet>(Path.GetDirectoryName(MotionSetPath).Replace('\\', '/'), Path.GetFileNameWithoutExtension(MotionSetPath));
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { ModelFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null).ToList();
            AnimationClip Clip(string name) => clips.FirstOrDefault(c => string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase));

            if (set.idleSequence == null || set.idleSequence.Count == 0 || set.idleSequence.All(c => c == null))
                set.idleSequence = IdleFiles.Select(Clip).Where(c => c != null).ToList();
            foreach (var c in clips)
            {
                if (IdleFiles.Contains(c.name) || c.name.StartsWith("Blink", StringComparison.OrdinalIgnoreCase)) continue;
                var slot = set.slots.FirstOrDefault(s => s != null && s.id == c.name);
                if (slot == null) set.slots.Add(new Live2DMotionSet.MotionSlot { id = c.name, note = "고양이 — " + c.name, clip = c });
                else if (slot.clip == null) slot.clip = c;
            }
            if (string.IsNullOrEmpty(set.reactionSlot) || set.reactionSlot == "shock") set.reactionSlot = "화들짝";
            foreach (var (expression, slot) in ExpressionSlots)
                if (Clip(slot) != null && !set.expressionMotions.Any(e => e.expression == expression))
                    set.expressionMotions.Add(new Live2DMotionSet.ExpressionMotion { expression = expression, slot = slot });
            // 2026-12-16 제작자: 꼬리1 은 늘 반복, 화날 때 꼬리2 한 번 → 다시 꼬리1. 손이 쓰다듬으면(hand:pet_cat) 쓰담.
            if (set.overlayLoop == null) set.overlayLoop = Clip("꼬리1");
            if (Clip("꼬리2") != null && set.FindOverlay(ExpressionId.Angry) == null)
                set.overlayOnExpression.Add(new Live2DMotionSet.OverlayOnce { expression = ExpressionId.Angry, clip = Clip("꼬리2"), note = "화날 때 꼬리 — 끝나면 꼬리1 로" });
            if (Clip("쓰담") != null && set.FindCue("hand:pet_cat") == null)
                set.cueReactions.Add(new Live2DMotionSet.CueReaction { cue = "hand:pet_cat", acting = "쓰담", delay = 0.05f, note = "주인공 손이 쓰다듬음 — 쓰담" });
            EditorUtility.SetDirty(set);
            log.Add($"모션 표: {MotionSetPath} — 기본 {string.Join(", ", set.idleSequence.Where(c => c != null).Select(c => c.name))}, 특수 {set.slots.Count}칸");

            // ---- 아트 세트 ----
            var art = AssetDatabase.LoadAssetAtPath<ArtSet>("Assets/_Project/Art/ArtSet.asset");
            if (art != null)
            {
                art.catLive2D = prefab;
                art.catLive2DMotions = set;
                EditorUtility.SetDirty(art);
                log.Add("아트 세트 › catLive2D · catLive2DMotions 연결");
            }
            AssetDatabase.SaveAssets();
            log.Add("이제 메뉴 2(챕터 씬 생성)를 돌리면 씬에 반영됩니다.");
            return string.Join("\n", log);
        }
    }
}
