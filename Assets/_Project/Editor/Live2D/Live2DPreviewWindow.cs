using System.Linq;
using ItIsYou.Characters;
using ItIsYou.Data;
using ItIsYou.UI;
using UnityEditor;
using UnityEngine;

namespace ItIsYou.EditorTools
{
    /// <summary>
    /// 세피 Live2D 미리보기 (메뉴 It is You › 10-d). 플레이 중에 감정 루프 · 액팅 · 이펙트 · 립싱크 · 듣는 반응 · 주인공 손을 버튼으로 바로 확인한다.
    /// 모션 표(SepiMotions)를 고치고 여기서 다시 누르면 곧바로 반영된다 — 다시 만들기(메뉴 5) 없이.
    /// </summary>
    public class Live2DPreviewWindow : EditorWindow
    {
        private string _speak = "그, 그건… 정말 몰라요! 저는 그냥 커피를 가지러 갔을 뿐이에요.";
        private string _hear = "고양이 털이 만년필에 묻어 있었습니다. 숨기는 게 있죠?";
        private Vector2 _scroll;

        [MenuItem("It is You/10-d. 세피 Live2D 미리보기 (플레이 중)", priority = 63)]
        public static void Open() => GetWindow<Live2DPreviewWindow>("세피 Live2D 미리보기");

        private void Update() { if (Application.isPlaying) Repaint(); }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이를 누른 뒤 쓰세요. 챕터 씬에서 플레이하면 위의 '심문으로 건너뛰기' 버튼이 생깁니다.\n" +
                                        "모션 표는 메뉴 10-b, 빈 칸 점검은 10-c.", MessageType.Info);
                if (GUILayout.Button("모션 표 열기 (10-b)")) Live2DSetup.OpenMotionSet();
                if (GUILayout.Button("빈 칸 점검 (10-c)")) Live2DSetup.CheckMissingMenu();
                EditorGUILayout.EndScrollView();
                return;
            }

            var flow = FindFirstObjectByType<ItIsYou.Core.GameFlowController>();
            if (flow != null && GUILayout.Button("심문으로 건너뛰기 (단서 모두 가진 채로)")) flow.DebugJumpToInterrogation();

            var actor = FindFirstObjectByType<Live2DActor>();
            if (actor == null || actor.Motions == null)
            {
                EditorGUILayout.HelpBox("씬에 Live2D 세피가 없습니다 (아트 세트 useSepiLive2D · 메뉴 10 · 5 확인).", MessageType.Warning);
                EditorGUILayout.EndScrollView();
                return;
            }
            var set = actor.Motions;

            EditorGUILayout.LabelField("지금 감정", Live2DSetup.EmotionName(actor.Emotion));
            EditorGUILayout.LabelField("지금 액팅", actor.CurrentSpecial ?? "—");
            EditorGUILayout.LabelField("마지막 반응", actor.LastReaction ?? "—");
            EditorGUILayout.LabelField("심문 상대인가", actor.OnStage ? "예 (듣는 반응 켜짐)" : "아니요 — 아래 버튼은 그래도 동작");

            Header("감정 루프 (층 0) — 누르면 바뀌고 한 번 깜빡인다");
            Grid(System.Enum.GetValues(typeof(Live2DEmotion)).Cast<Live2DEmotion>().ToArray(),
                e => Live2DSetup.EmotionName(e) + (set.FindLoop(e)?.clip == null ? " (빈칸)" : ""),
                e => actor.SetEmotion(e, force: true));

            var face = actor.GetComponent<Live2DLiveFace>();
            Header("눈 깜빡임 — 모션 표 '눈 깜빡임 모션'의 비율대로 (지금: " + (face != null && face.CurrentBlink != null ? face.CurrentBlink : "—") + ")");
            if (!set.HasBlinks) EditorGUILayout.HelpBox("깜빡임 모션이 없어 코드 깜빡임(눈만 감았다 뜸)이 나옵니다.", MessageType.None);
            if (GUILayout.Button("지금 깜빡이기")) actor.BlinkNow();

            Header("눈 — 눈동자 · 동공 전용 (지금: " + (face != null ? face.CurrentEye : "—") + ")");
            if (!set.HasEyeLoops) EditorGUILayout.HelpBox("눈 기본 루프가 비어 있어 코드 시선이 쓰입니다. 모션 표 '눈' 칸에 클립을 넣으세요.", MessageType.None);
            Grid(set.eyeActings.Where(e => e != null).ToArray(), e => e.id + " · " + e.note + (e.Usable ? "" : " (빈칸)"), e => actor.Play(e.id), 2);
            Grid(set.eyeOverlays.Where(e => e != null).ToArray(), e => "덧씌우기 " + e.id + " · " + e.note + (e.Usable ? "" : " (빈칸)"), e => actor.Play(e.id), 2);
            if (face != null && GUILayout.Button("덧씌우기 모두 걷기")) face.StopOverlays();

            Header("미세 표정 — 0.3초 스쳤다가 돌아온다 (층 1)");
            Grid(System.Enum.GetValues(typeof(Live2DEmotion)).Cast<Live2DEmotion>().ToArray(),
                e => "스침 " + Live2DSetup.EmotionName(e), e => actor.Flash(e));

            Header("액팅 (층 1)");
            Grid(set.slots.Where(s => s != null).ToArray(), s => s.id + (s.clip == null ? " (빈칸)" : ""), s => actor.Play(s.id));

            if (set.effects.Count > 0)
            {
                Header("이펙트 (층 2)");
                Grid(set.effects.Where(s => s != null).ToArray(), s => s.id + (s.clip == null ? " (빈칸)" : ""), s => actor.Play(s.id));
            }

            Header("립싱크 — 세피가 이 문장을 말한다 (45자/초)");
            _speak = EditorGUILayout.TextField(_speak);
            if (GUILayout.Button("말하기")) actor.PreviewSpeak(_speak);

            Header("듣는 반응 — 주인공이 이 문장을 말했을 때 (단어 사전)");
            _hear = EditorGUILayout.TextField(_hear);
            if (GUILayout.Button("들려주기")) actor.PreviewHear(_hear);

            Header("신호 반응 (선택지 성향 · 주인공 손)");
            Grid(set.cueReactions.Where(c => c != null && !string.IsNullOrEmpty(c.cue)).ToArray(), c => c.cue, c => actor.PreviewCue(c.cue));

            var hands = FindFirstObjectByType<HandsView>();
            Header("주인공 손 — 심문 화면에서만 (지금: " + (hands != null && hands.isActiveAndEnabled ? hands.State : "꺼짐") + ")");
            if (hands != null)
                Grid(new[] { StageAnimation.Memo, StageAnimation.Present, StageAnimation.Slam, StageAnimation.PetCat, "gesture", "tap" },
                    n => n, n => hands.Play(n));

            EditorGUILayout.EndScrollView();
        }

        private static void Header(string text)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        private static void Grid<T>(T[] items, System.Func<T, string> label, System.Action<T> click, int columns = 4)
        {
            for (int i = 0; i < items.Length; i += columns)
            {
                EditorGUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(items.Length, i + columns); j++)
                    if (GUILayout.Button(label(items[j]))) click(items[j]);
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
