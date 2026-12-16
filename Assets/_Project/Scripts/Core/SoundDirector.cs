using System.Collections.Generic;
using ItIsYou.Data;
using ItIsYou.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ItIsYou.Core
{
    /// <summary>
    /// 배경음(BGM) · 환경음 · 효과음 연출 (2026-12-03).
    ///
    /// 사운드 표(Resources/SoundBook)를 읽어 씬이 열릴 때 · 화면(페이즈)이 바뀔 때 · 대사 묶음이 시작될 때 ·
    /// 대사 줄이 나올 때 배경음과 환경음을 바꾸고 효과음을 낸다. 씬이 바뀌어도 사라지지 않아 음악이 이어진다.
    ///
    /// 소리마다 <see cref="SoundChannel"/> 이 붙어 있어 설정의 배경 음악 · 환경음 · 효과음 볼륨을 따로 따르고,
    /// 심문의 무반응 연출(초침)이 커질 때 배경음 · 환경음이 같이 줄어든다.
    /// 씬에 따로 붙일 것은 없다 — 사운드 표만 있으면 게임이 시작될 때 저절로 만들어진다.
    /// </summary>
    [AddComponentMenu("")]
    public class SoundDirector : MonoBehaviour
    {
        public const string BookResource = "SoundBook";

        public static SoundDirector Instance { get; private set; }

        /// <summary>한 소리 줄(배경음 또는 환경음) — 소스 두 개를 번갈아 써서 겹쳐 넘어간다.</summary>
        private class Track
        {
            public readonly AudioSource[] src = new AudioSource[2];
            public readonly SoundChannel[] ch = new SoundChannel[2];
            public readonly float[] vol = new float[2];
            public readonly float[] target = new float[2];
            public readonly float[] speed = new float[2];
            public readonly float[] delay = new float[2];   // 이만큼 뒤에 재생을 시작한다 (같은 곡 다시 틀기)
            public int cur;
        }

        private SoundBook _book;
        private Track _bgm, _amb;
        private AudioSource _se;
        private GameFlowController _flow;
        private string _heldScene;   // 팀 로고 화면이 걷힐 때까지 미뤄 둔 씬 시작 소리
        private DialoguePresenter _dialogue;

        /// <summary>지금 흐르는 배경음 · 환경음 이름 — 확인용.</summary>
        public string CurrentBgm => Playing(_bgm);
        public string CurrentAmbience => Playing(_amb);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var book = Resources.Load<SoundBook>(BookResource);
            if (book == null) return;   // 사운드 표가 없으면 아무것도 하지 않는다
            var go = new GameObject("SoundDirector");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SoundDirector>();
            Instance._book = book;
            Instance.Build();
            SceneManager.sceneLoaded += (s, _) => { if (Instance != null) Instance.OnScene(s); };
            ComicPageView.CutShown += n => { if (Instance != null) Instance.OnComic(n); };
            TitleSplash.Revealing += f => { if (Instance != null) Instance.OnSplashReveal(f); };
            ScreenFader.MoveStarted += n => { if (Instance != null) Instance.OnMove(n); };
            Instance.OnScene(SceneManager.GetActiveScene());
        }

        private float _lastClueGet = -10f;

        /// <summary>단서 · 정황을 얻었다 — 사운드 표의 '단서 · 정황을 얻을 때' 소리 (2026-12-16). 같은 순간 겹치면 한 번만.</summary>
        public static void PlayClueGet()
        {
            var d = Instance;
            if (d == null || d._book == null || d._book.clueGet == null || d._se == null) return;
            if (Time.unscaledTime - d._lastClueGet < 0.4f) return;
            if (d._dialogue != null && d._dialogue.IsSkipping) return;
            d._lastClueGet = Time.unscaledTime;
            d._se.PlayOneShot(d._book.clueGet, Mathf.Clamp01(d._book.clueGetVolume));
        }

        /// <summary>새 정황 컷인이 시작될 때 — 사운드 표의 '띵' (2026-12-16).</summary>
        public static void PlayCutIn()
        {
            var d = Instance;
            if (d == null || d._book == null || d._book.clueCutIn == null || d._se == null) return;
            d._se.PlayOneShot(d._book.clueCutIn, Mathf.Clamp01(d._book.clueCutInVolume));
        }

        private void Build()
        {
            _bgm = MakeTrack("BGM", SoundChannelKind.Bgm);
            _amb = MakeTrack("Ambience", SoundChannelKind.Ambience);
            var seGo = new GameObject("SE");
            seGo.transform.SetParent(transform, false);
            _se = seGo.AddComponent<AudioSource>();
            _se.playOnAwake = false;
            _se.volume = 1f;
            seGo.AddComponent<SoundChannel>().Init(SoundChannelKind.Sfx, duck: false);
            gameObject.AddComponent<UiSoundDirector>().Init(_book);   // 버튼 · 창 · 대사 글자 소리 (2026-12-03)
        }

        private Track MakeTrack(string label, SoundChannelKind kind)
        {
            var t = new Track();
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(label + " " + (i + 1));
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.volume = 0f;
                var c = go.AddComponent<SoundChannel>();
                c.Init(kind, duck: true);
                c.SetBase(0f);
                t.src[i] = s;
                t.ch[i] = c;
            }
            return t;
        }

        // ---------------------------------------------------------------- 씬 · 신호

        private void OnScene(Scene scene)
        {
            Unbind();
            _flow = FindFirstObjectByType<GameFlowController>(FindObjectsInactive.Include);
            _dialogue = FindFirstObjectByType<DialoguePresenter>(FindObjectsInactive.Include);
            if (_flow != null) _flow.PhaseChanged += OnPhase;
            if (_dialogue != null)
            {
                _dialogue.SequenceStarted += OnSequence;
                _dialogue.LineStarted += OnLine;
            }
            // 팀 로고가 보이는 동안에는 타이틀 소리를 미뤘다가, 걷히기 시작할 때 천천히 커지게 낸다.
            if (TitleSplash.Holding) { _heldScene = scene.name; return; }
            _heldScene = null;
            Fire(SoundTrigger.SceneStart, c => Matches(scene.name, c.text));
        }

        private void OnSplashReveal(float fadeSeconds)
        {
            if (_heldScene == null) return;
            var name = _heldScene;
            _heldScene = null;
            Fire(SoundTrigger.SceneStart, c => Matches(name, c.text), fadeSeconds);
        }

        private void Unbind()
        {
            if (_flow != null) _flow.PhaseChanged -= OnPhase;
            if (_dialogue != null)
            {
                _dialogue.SequenceStarted -= OnSequence;
                _dialogue.LineStarted -= OnLine;
            }
            _flow = null;
            _dialogue = null;
        }

        private void OnDestroy()
        {
            Unbind();
            if (Instance == this) Instance = null;
        }

        private void OnPhase(GamePhase phase) => Fire(SoundTrigger.Phase, c => c.phase == phase);

        private void OnSequence(DialogueSequence seq)
        {
            if (seq == null) return;
            Fire(SoundTrigger.SequenceNote, c => Matches(seq.Note, c.text));
        }

        private void OnLine(DialogueLine line)
        {
            if (line == null) return;
            var plain = DialogueMarkup.ToPlainText(line.Text);
            Fire(SoundTrigger.LineText, c => Matches(plain, c.text));
        }

        /// <summary>이동 연출 — 이름이 같으면(앞뒤 공백 · 대소문자 무시).</summary>
        private void OnMove(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            Fire(SoundTrigger.Move, c => !string.IsNullOrEmpty(c.text) && string.Equals(name.Trim(), c.text.Trim(), System.StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>인트로 카툰 — 컷 이름(C1_2)이나 페이지(C1 = Page_C1)가 정확히 같을 때만. C1_1 이 C1_1A 에 걸리지 않게.</summary>
        private void OnComic(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            var page = name.StartsWith("Page_") ? name.Substring(5) : null;
            Fire(SoundTrigger.ComicCut, c =>
            {
                if (string.IsNullOrEmpty(c.text)) return false;
                var want = c.text.Trim();
                return string.Equals(name, want, System.StringComparison.OrdinalIgnoreCase)
                    || (page != null && string.Equals(page, want, System.StringComparison.OrdinalIgnoreCase));
            });
        }

        private static bool Matches(string where, string what)
            => !string.IsNullOrEmpty(what) && !string.IsNullOrEmpty(where) && where.Contains(what.Trim());

        private void Fire(SoundTrigger trigger, System.Func<SoundBook.SoundCue, bool> match, float fadeInOverride = -1f)
        {
            if (_book == null || _book.cues == null) return;
            foreach (var c in _book.cues)
            {
                if (c == null || c.disabled || c.trigger != trigger || !match(c)) continue;
                Apply(c, fadeInOverride);
            }
        }

        // ---------------------------------------------------------------- 재생

        private void Apply(SoundBook.SoundCue c, float fadeInOverride = -1f)
        {
            var fadeIn = fadeInOverride >= 0f ? fadeInOverride : _book.FadeInFor(c);
            var fadeOut = _book.FadeOutFor(c);
            Change(_bgm, c.bgm, c.bgmClip, c.bgmVolume, fadeIn, fadeOut);
            Change(_amb, c.ambience, c.ambienceClip, c.ambienceVolume, fadeIn, fadeOut);
            var skipping = _dialogue != null && _dialogue.IsSkipping;
            if (c.se != null && !skipping) _se.PlayOneShot(c.se, Mathf.Clamp01(c.seVolume));
        }

        private static void Change(Track t, SoundChange how, AudioClip clip, float volume, float fadeIn, float fadeOut)
        {
            if (how == SoundChange.Keep) return;
            if (how == SoundChange.Stop || clip == null)
            {
                if (how == SoundChange.Stop) for (int i = 0; i < 2; i++) FadeOut(t, i, fadeOut);
                return;
            }
            volume = Mathf.Clamp01(volume);
            var now = t.src[t.cur];
            // 같은 곡이 흐르고 있으면 (2026-12-03 제작자) 겹치지 않게 — 페이드 아웃이 끝난 뒤 처음부터 페이드 인.
            var same = now.clip == clip && (now.isPlaying || t.delay[t.cur] > 0f) && t.target[t.cur] > 0f;
            var next = 1 - t.cur;
            var s = t.src[next];
            s.Stop();
            s.clip = clip;
            s.time = 0f;
            t.vol[next] = 0f;
            t.ch[next].SetBase(0f);
            if (same && fadeOut > 0.01f)
            {
                FadeOut(t, t.cur, fadeOut);
                t.delay[next] = fadeOut;
                FadeTo(t, next, volume, fadeIn);
            }
            else
            {
                t.delay[next] = 0f;
                s.Play();
                FadeTo(t, next, volume, fadeIn);
                FadeOut(t, t.cur, fadeOut);
            }
            t.cur = next;
        }

        /// <summary>사라지게 한다. 아직 시작 전(기다리는 중)이면 시작하지 않는다.</summary>
        private static void FadeOut(Track t, int i, float seconds)
        {
            if (t.delay[i] > 0f) { t.delay[i] = 0f; t.src[i].Stop(); t.vol[i] = 0f; t.ch[i].SetBase(0f); }
            FadeTo(t, i, 0f, seconds);
        }

        private static void FadeTo(Track t, int i, float target, float seconds)
        {
            t.target[i] = target;
            var dist = Mathf.Abs(target - t.vol[i]);
            t.speed[i] = seconds <= 0.01f ? 1000f : Mathf.Max(0.0001f, dist / seconds);
        }

        private void Update()
        {
            Tick(_bgm);
            Tick(_amb);
        }

        private static void Tick(Track t)
        {
            if (t == null) return;
            for (int i = 0; i < 2; i++)
            {
                if (t.delay[i] > 0f)
                {
                    t.delay[i] -= Time.unscaledDeltaTime;
                    if (t.delay[i] > 0f) continue;
                    t.delay[i] = 0f;
                    t.src[i].time = 0f;
                    t.src[i].Play();
                }
                if (Mathf.Approximately(t.vol[i], t.target[i]))
                {
                    if (t.target[i] <= 0f && t.src[i].isPlaying) t.src[i].Stop();
                    continue;
                }
                t.vol[i] = Mathf.MoveTowards(t.vol[i], t.target[i], t.speed[i] * Time.unscaledDeltaTime);
                t.ch[i].SetBase(t.vol[i]);
            }
        }

        private static string Playing(Track t)
        {
            if (t == null) return null;
            var s = t.src[t.cur];
            return s != null && s.isPlaying && s.clip != null && t.target[t.cur] > 0f ? s.clip.name : null;
        }

        /// <summary>지금 소리를 모두 멈춘다(겹쳐 사라지며).</summary>
        public void StopAll(float fadeSeconds = 0.8f)
        {
            for (int i = 0; i < 2; i++) { FadeOut(_bgm, i, fadeSeconds); FadeOut(_amb, i, fadeSeconds); }
        }
    }
}
