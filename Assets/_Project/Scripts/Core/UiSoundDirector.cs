using System.Collections.Generic;
using ItIsYou.Data;
using ItIsYou.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ItIsYou.Core
{
    /// <summary>
    /// UI 효과음 (2026-12-03) — 사운드 표의 'UI 효과음' 칸을 읽어 버튼 · 창 · 대사 글자 소리를 낸다.
    /// <see cref="SoundDirector"/> 가 함께 만든다. 씬에 따로 붙일 것은 없다.
    ///
    /// · 버튼: 마우스를 올리면 hover, 누르면 click. 닫기 · 취소 · 돌아가기 · 아니오 · 계속하기는 back, ‹ › · 다음은 pageTurn.
    /// · ESC 로 창을 닫으면 back. 창(팝업)이 새로 열리면 popupOpen.
    /// · 대사를 눌러 넘기면 lineAdvance, 대사가 한 글자씩 찍히면 화자에 따라 typingMe / typingSepi.
    /// · SKIP 을 누르고 있는 동안 skipLoop. 칸에 저장하면 save, 불러오면 load. 인트로 카툰 페이지가 넘어가면 pageTurn.
    /// 모든 소리는 설정의 '효과음' 볼륨을 따른다.
    /// </summary>
    [AddComponentMenu("")]
    public class UiSoundDirector : MonoBehaviour
    {
        // 소리 종류를 이름으로 가른다 — 빌더가 붙인 버튼 이름 기준.
        private static readonly HashSet<string> BackNames = new HashSet<string> { "Back", "Cancel", "Close", "CloseIcon", "No", "Resume" };
        private static readonly HashSet<string> PageNames = new HashSet<string> { "Next", "Prev" };
        private static readonly HashSet<string> SilentNames = new HashSet<string> { "AdvanceArea", "RestoreCatcher" };
        private static readonly HashSet<string> PopupNames = new HashSet<string>
        {
            "TutorialPopup", "CloseUpPopup", "ClueReadingWindow", "ConfirmPopup", "TitleConfirmPopup",
            "SettingsMenu", "SaveSlots", "PauseMenu", "DialogueLog", "IllustrationPopup",
        };

        private SoundBook _book;
        private AudioSource _one, _typing, _skip;
        private DialoguePresenter _dialogue;
        private readonly List<GameObject> _popups = new List<GameObject>();
        private readonly Dictionary<GameObject, bool> _popupShown = new Dictionary<GameObject, bool>();
        private PointerEventData _ped;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private Selectable _hover;
        private float _lastPlay;
        private int _typed;

        private SoundBook.UiSounds Ui => _book != null ? _book.ui : null;

        public void Init(SoundBook book)
        {
            _book = book;
            _one = MakeSource("UI SE", false);
            _typing = MakeSource("UI Typing", false);
            _skip = MakeSource("UI Skip", true);
            SceneManager.sceneLoaded += (s, _) => Bind();
            SaveSystem.Saved += () => Play(Ui?.save);
            SaveSystem.Loading += () => Play(Ui?.load);
            ComicPageView.CutShown += OnComic;
            Bind();
        }

        private AudioSource MakeSource(string label, bool loop)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            go.AddComponent<SoundChannel>().Init(SoundChannelKind.Sfx, duck: false);
            return s;
        }

        // ---------------------------------------------------------------- 씬

        private void Bind()
        {
            if (_dialogue != null)
            {
                _dialogue.Advanced -= OnAdvanced;
                _dialogue.CharacterRevealed -= OnCharacter;
                _dialogue.SkipChanged -= OnSkip;
                _dialogue.LineStarted -= OnLine;
            }
            _dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (_dialogue != null)
            {
                _dialogue.Advanced += OnAdvanced;
                _dialogue.CharacterRevealed += OnCharacter;
                _dialogue.SkipChanged += OnSkip;
                _dialogue.LineStarted += OnLine;
            }
            OnSkip(false);

            _popups.Clear();
            _popupShown.Clear();
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas) continue;
                foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
                    if (PopupNames.Contains(t.name) && !_popupShown.ContainsKey(t.gameObject))
                    {
                        _popups.Add(t.gameObject);
                        _popupShown[t.gameObject] = Visible(t.gameObject);
                    }
            }
            _hover = null;
        }

        private static bool Visible(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return false;
            var g = go.GetComponent<CanvasGroup>();
            return g == null || g.alpha > 0.5f;
        }

        // ---------------------------------------------------------------- 대사

        private void OnAdvanced()
        {
            var ui = Ui;
            if (ui == null || _dialogue == null || _dialogue.IsSkipping) return;
            Play(ui.lineAdvance, ui.lineAdvanceVolume);
        }

        private void OnLine(DialogueLine _) => _typed = 0;

        private void OnCharacter(DialogueLine line, char c, float wait)
        {
            var ui = Ui;
            if (ui == null || line == null || char.IsWhiteSpace(c)) return;
            if (_dialogue != null && _dialogue.IsSkipping) return;
            if (_typed++ % Mathf.Max(1, ui.typingEvery) != 0) return;
            AudioClip clip = null;
            if (System.Array.IndexOf(ui.meSpeakers, line.Speaker) >= 0) clip = ui.typingMe;
            else if (System.Array.IndexOf(ui.sepiSpeakers, line.Speaker) >= 0) clip = ui.typingSepi;
            if (clip == null) return;
            _typing.pitch = Random.Range(0.96f, 1.04f);   // 같은 소리가 기계적으로 들리지 않게 살짝 흔든다
            _typing.PlayOneShot(clip, ui.typingVolume);
        }

        private void OnSkip(bool on)
        {
            var ui = Ui;
            if (_skip == null) return;
            if (on && ui != null && ui.skipLoop != null)
            {
                if (_skip.clip != ui.skipLoop) _skip.clip = ui.skipLoop;
                _skip.volume = ui.skipVolume;
                if (!_skip.isPlaying) _skip.Play();
            }
            else if (_skip.isPlaying) _skip.Stop();
        }

        private void OnComic(string name)
        {
            // 인트로 카툰 — 두 번째 페이지부터 페이지 넘김 소리.
            if (name != null && name.StartsWith("Page_") && name != "Page_C1") Play(Ui?.pageTurn);
        }

        // ---------------------------------------------------------------- 버튼 · 창

        private void Update()
        {
            var ui = Ui;
            if (ui == null) return;

            // 창이 새로 열렸나 · 닫혔나
            bool opened = false, closed = false;
            foreach (var p in _popups)
            {
                if (p == null) continue;
                var now = Visible(p);
                var was = _popupShown[p];
                if (now && !was) opened = true;
                if (!now && was) closed = true;
                _popupShown[p] = now;
            }
            if (opened) Play(ui.popupOpen);

            // ESC 로 창을 닫았으면 back (같은 프레임이든 조금 뒤든).
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) _escAt = Time.unscaledTime;
            if (closed && _escAt >= 0f && Time.unscaledTime - _escAt < 0.3f)
            {
                _escAt = -1f;
                Play(ui.back);
            }

            Pointer(ui);
        }

        private float _escAt = -1f;

        private void Pointer(SoundBook.UiSounds ui)
        {
            var es = EventSystem.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (es == null || mouse == null) return;

            _ped ??= new PointerEventData(es);
            _ped.position = mouse.position.ReadValue();
            _hits.Clear();
            es.RaycastAll(_ped, _hits);
            Selectable target = null;
            if (_hits.Count > 0 && _hits[0].gameObject != null) target = _hits[0].gameObject.GetComponentInParent<Selectable>();
            if (target != null && (!target.IsInteractable() || target is Scrollbar || target is Slider || SilentNames.Contains(target.name)))
                target = null;

            if (target != _hover)
            {
                _hover = target;
                if (target != null) Play(ui.hover);
            }

            if (target != null && mouse.leftButton.wasPressedThisFrame)
            {
                var n = target.name;
                if (n.StartsWith("Slot_")) return;   // 저장 · 불러오기 소리가 따로 난다
                if (BackNames.Contains(n)) Play(ui.back);
                else if (PageNames.Contains(n)) Play(ui.pageTurn != null ? ui.pageTurn : ui.click);
                else Play(ui.click);
            }
        }

        private void Play(AudioClip clip, float volume = -1f)
        {
            if (clip == null || _one == null) return;
            var ui = Ui;
            var v = volume >= 0f ? volume : (ui != null ? ui.volume : 1f);
            // 한 프레임에 여러 번 겹치지 않게.
            if (Time.unscaledTime - _lastPlay < 0.02f && _lastClip == clip) return;
            _lastPlay = Time.unscaledTime;
            _lastClip = clip;
            _one.PlayOneShot(clip, v);
        }

        private AudioClip _lastClip;
    }
}
