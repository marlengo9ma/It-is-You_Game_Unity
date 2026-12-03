using System.Collections.Generic;
using ItIsYou.Data;
using UnityEngine;

namespace ItIsYou.Characters
{
    /// <summary>
    /// Live2D 모델의 입 · 눈 · 고개를 코드가 직접 움직인다 (2026-11-30). 모션(감정 루프 · 액팅) 위에 얹힌다.
    ///
    /// · 입: 립싱크 — 대사 글자가 찍힐 때마다 열렸다 닫힌다(<see cref="PushSyllable"/>). 모션의 입 여닫기 값은 덮어쓴다.
    /// · 눈: 자동 깜빡임 — 모션의 눈 열림 값에 곱한다(감정의 눈 크기는 모션이, 깜빡임은 여기서).
    ///   2026-12-01: 모션 표에 깜빡임 모션(BlinkA · BlinkB …)이 있으면 비율대로 골라 그 모양으로 깜빡인다. 언제 깜빡일지는 여기서 정한다.
    /// · 눈(눈동자 · 동공) 전용 모션 (2026-12-03): 눈 기본 루프(기본 · 기본2)가 몸 루프와 따로 늘 돌고, 눈 액팅(시선 피하기)이 그 위를 잠시 덮고,
    ///   덧씌우기(눈동자 떨림 · 동공 축소)는 무엇이 재생 중이든 그 위에 더해진다(여러 개 함께). 눈 기본 루프가 있으면 코드 시선은 꺼진다.
    /// · 고개 · 눈동자: 문장부호에 따른 작은 움직임(<see cref="Impulse"/>), 듣는 동안의 시선과 미세한 눈동자 움직임 — 모션 값에 더한다.
    ///
    /// Cubism 의 갱신 순서(ICubismUpdatable)에 끼어 물리보다 먼저 적용된다 — 고개를 움직이면 머리카락이 따라 흔들린다.
    /// </summary>
    [AddComponentMenu("It is You/Live2D Live Face")]
    public class Live2DLiveFace : MonoBehaviour
#if LIVE2D_CUBISM
        , Live2D.Cubism.Framework.ICubismUpdatable
#endif
    {
        [Header("파라미터 이름")]
        public string mouthId = "ParamMouthOpenY";
        public string eyeLId = "ParamEyeLOpen";
        public string eyeRId = "ParamEyeROpen";
        public string angleXId = "ParamAngleX";
        public string angleYId = "ParamAngleY";
        public string angleZId = "ParamAngleZ";
        public string eyeBallXId = "ParamEyeBallX";
        public string eyeBallYId = "ParamEyeBallY";

        [Header("입")]
        [Tooltip("말하지 않을 때의 입 벌림(감정 루프가 정한다).")]
        [Range(0f, 1f)] public float mouthBase;
        public float mouthGain = 1f;
        [Tooltip("입이 열리고 닫히는 빠르기.")]
        public float mouthSharpness = 22f;

        [Header("눈")]
        [Tooltip("평균 몇 초마다 깜빡이는가(감정 루프가 정한다).")]
        public float blinkEvery = 4f;
        public float blinkCloseSeconds = 0.07f;
        public float blinkOpenSeconds = 0.11f;

        [Header("고개 · 눈동자")]
        [Tooltip("평소 바라보는 방향(눈동자 X, Y). 듣는 동안 주인공 쪽.")]
        public Vector2 gazeBase;
        public float gazeSharpness = 6f;
        public float headSharpness = 9f;
        [Tooltip("눈동자가 가끔 미세하게 움직이는 크기.")]
        public float saccadeSize = 0.06f;

        [Tooltip("빨리 감기 배속 — 입 · 고개가 같이 빨라진다.")]
        public float speed = 1f;

        [Tooltip("모션 표 — 깜빡임 모션을 여기서 고른다. Live2D Actor 가 채운다.")]
        [HideInInspector] public Live2DMotionSet motions;
        [Tooltip("켜져 있는 동안 새 깜빡임을 시작하지 않는다 — 눈 연기가 있는 액팅 중(모션 표의 '깜빡임 멈춤').")]
        public bool blinkPaused;

        /// <summary>지금 재생 중인 깜빡임 모션 이름(없으면 null) — 확인용.</summary>
        public string CurrentBlink => _clipBlink != null ? _clipBlink.name : null;

        private Live2DMotionSet.BlinkMotion _clipBlink, _lastBlink;
        private float _clipT;

        // ---- 눈 전용 모션 (2026-12-03) ----
        private class EyePlay
        {
            public Live2DMotionSet.EyeMotion m;
            public float t;
            public float w;
            public float target = 1f;
            public float until = -1f;
        }
        private EyePlay _eyeLoop, _eyeAct;
        private readonly List<EyePlay> _overlays = new List<EyePlay>();
        private Live2DMotionSet.EyeMotion _lastEyeLoop;
        private int _eyeLoopIndex = -1;

        /// <summary>코드 시선(듣는 시선 · 미세 떨림 · 말줄임표 시선)을 쓰는가 — 눈 기본 루프가 있으면 쓰지 않는다.</summary>
        public bool CodeGaze => motions == null || (motions.useCodeGaze && !motions.HasEyeLoops);

        /// <summary>지금 재생 중인 눈 모션 — 확인용.</summary>
        public string CurrentEye
        {
            get
            {
                var s = _eyeLoop != null ? _eyeLoop.m.id : "—";
                if (_eyeAct != null) s += " + " + _eyeAct.m.id;
                foreach (var o in _overlays) s += " + " + o.m.id;
                return s;
            }
        }

        /// <summary>눈 액팅 또는 덧씌우기를 이름으로 재생한다. 없는 이름이면 false.</summary>
        public bool PlayEye(string name)
        {
            if (motions == null || string.IsNullOrEmpty(name)) return false;
            var a = motions.FindEyeActing(name);
            if (a != null)
            {
                _eyeAct = new EyePlay { m = a, t = 0f, w = _eyeAct != null ? _eyeAct.w : 0f, target = 1f };
                return true;
            }
            var o = motions.FindEyeOverlay(name);
            if (o != null)
            {
                var p = _overlays.Find(x => ReferenceEquals(x.m, o));
                if (p == null) { p = new EyePlay { m = o, t = 0f, w = 0f }; _overlays.Add(p); }
                p.target = 1f;
                p.until = o.holdSeconds > 0f ? Time.unscaledTime + o.holdSeconds : -1f;
                return true;
            }
            return false;
        }

        /// <summary>새 대사 줄 — '그 줄 동안' 덧씌우기를 걷는다(유지 시간을 정한 것은 그대로).</summary>
        public void EndLineOverlays()
        {
            foreach (var p in _overlays) if (p.until < 0f) p.target = 0f;
        }

        /// <summary>덧씌우기를 모두 걷는다 — 미리보기용.</summary>
        public void StopOverlays()
        {
            foreach (var p in _overlays) p.target = 0f;
        }

        private float _mouth, _mouthTarget, _mouthHoldUntil;
        private float _eye = 1f, _nextBlink, _blinkStart = -1f;
        private Vector3 _head, _headTarget;
        private float _headRelease;
        private Vector2 _gaze, _gazeOffset, _gazeOffsetTarget, _saccade;
        private float _gazeRelease, _nextSaccade;

        // ------------------------------------------------------------ 바깥에서 부르는 것

        /// <summary>글자 하나 — open(0~1) 만큼 열고, seconds 동안 유지했다가 닫힌다.</summary>
        public void PushSyllable(float open, float seconds)
        {
            _mouthTarget = Mathf.Clamp01(open);
            // 글자가 찍히는 순간 반쯤 바로 열어 둔다 — 빠른 대사에서도 입이 따라오게.
            _mouth = Mathf.Max(_mouth, _mouthTarget * 0.5f);
            _mouthHoldUntil = Time.unscaledTime + Mathf.Max(0.04f, seconds * 0.75f);
        }

        /// <summary>입을 닫는다(띄어쓰기 · 문장부호 · 줄 끝).</summary>
        public void CloseMouth() => _mouthTarget = 0f;

        /// <summary>지금 깜빡인다 — 표정이 바뀌는 순간에 부르면 교차하는 동안이 눈 감은 사이에 묻힌다.</summary>
        public void Blink()
        {
            if (_blinkStart >= 0f || _clipBlink != null || blinkPaused) return;
            StartBlink();
        }

        /// <summary>깜빡임 하나를 시작한다 — 모션 표에 깜빡임 모션이 있으면 그중 하나, 없으면 코드 깜빡임.</summary>
        private void StartBlink()
        {
            var m = motions != null ? motions.PickBlink(_lastBlink) : null;
            if (m != null)
            {
                _clipBlink = m;
                _lastBlink = m;
                _clipT = 0f;
            }
            else _blinkStart = Time.unscaledTime;
        }

        /// <summary>고개를 잠깐 움직인다(각도 X, Y, Z — 도). hold 초 뒤 제자리로.</summary>
        public void Impulse(Vector3 angles, float hold)
        {
            _headTarget = angles;
            _headRelease = Time.unscaledTime + hold / Mathf.Max(0.5f, speed);
        }

        /// <summary>눈동자를 잠깐 옮긴다(평소 방향에 더해서). hold 초 뒤 제자리로.</summary>
        public void Glance(Vector2 offset, float hold)
        {
            if (!CodeGaze) return;
            _gazeOffsetTarget = offset;
            _gazeRelease = Time.unscaledTime + hold;
        }

        // ------------------------------------------------------------ 눈 전용 모션

        private void TickEyes(float now, float dt)
        {
            var fade = motions != null ? Mathf.Max(0.01f, motions.eyeFadeSeconds) : 0.15f;
            var step = Time.unscaledDeltaTime / fade;

            // 눈 기본 루프 — 끝나면 다음 것.
            if (motions != null && motions.HasEyeLoops)
            {
                if (_eyeLoop == null || _eyeLoop.t >= _eyeLoop.m.length)
                {
                    var next = motions.PickEyeLoop(_lastEyeLoop, ref _eyeLoopIndex);
                    if (next != null)
                    {
                        _eyeLoop = new EyePlay { m = next, t = 0f, w = _eyeLoop != null ? _eyeLoop.w : 1f };
                        _lastEyeLoop = next;
                    }
                }
                if (_eyeLoop != null)
                {
                    _eyeLoop.t += dt * Speed(_eyeLoop.m);
                    _eyeLoop.target = _eyeAct != null ? 0f : 1f;   // 눈 액팅 동안 물러난다
                    _eyeLoop.w = Mathf.MoveTowards(_eyeLoop.w, _eyeLoop.target, step);
                }
            }
            else _eyeLoop = null;

            // 눈 액팅 — 한 번.
            if (_eyeAct != null)
            {
                _eyeAct.t += dt * Speed(_eyeAct.m);
                var len = _eyeAct.m.length;
                _eyeAct.target = _eyeAct.t >= len - fade ? 0f : 1f;
                _eyeAct.w = Mathf.MoveTowards(_eyeAct.w, _eyeAct.target, step);
                if (_eyeAct.t >= len) _eyeAct = null;
            }

            // 덧씌우기 — 반복하다가 걷히면 사라진다.
            for (int i = _overlays.Count - 1; i >= 0; i--)
            {
                var p = _overlays[i];
                p.t += dt * Speed(p.m);
                if (p.m.length > 0f && p.t >= p.m.length) p.t %= p.m.length;
                if (p.until > 0f && now >= p.until) p.target = 0f;
                p.w = Mathf.MoveTowards(p.w, p.target, step);
                if (p.target <= 0f && p.w <= 0f) _overlays.RemoveAt(i);
            }
        }

        private static float Speed(Live2DMotionSet.EyeMotion m) => m != null && m.speed > 0f ? m.speed : 1f;

        // ------------------------------------------------------------ 시간

        private void Update()
        {
            var now = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime * Mathf.Max(0.25f, speed);

            if (now > _mouthHoldUntil) _mouthTarget = 0f;
            _mouth = Mathf.Lerp(_mouth, _mouthTarget, 1f - Mathf.Exp(-mouthSharpness * dt));

            // 깜빡임 — 평균 blinkEvery 초, ±40% 흔들림.
            if (_nextBlink <= 0f) _nextBlink = now + Random.Range(0.6f, 1.4f) * blinkEvery;
            if (_blinkStart < 0f && _clipBlink == null && now >= _nextBlink)
            {
                if (blinkPaused) _nextBlink = now + 0.5f;   // 액팅이 끝나면 곧 깜빡인다
                else StartBlink();
            }
            if (_clipBlink != null)
            {
                _clipT += Time.unscaledDeltaTime * Mathf.Max(0.25f, speed);
                if (_clipT >= _clipBlink.length)
                {
                    _clipBlink = null;
                    _nextBlink = now + Random.Range(0.6f, 1.4f) * Mathf.Max(0.8f, blinkEvery);
                }
            }
            if (_blinkStart >= 0f)
            {
                var t = now - _blinkStart;
                if (t < blinkCloseSeconds) _eye = 1f - t / blinkCloseSeconds;
                else if (t < blinkCloseSeconds + blinkOpenSeconds) _eye = (t - blinkCloseSeconds) / blinkOpenSeconds;
                else { _eye = 1f; _blinkStart = -1f; _nextBlink = now + Random.Range(0.6f, 1.4f) * Mathf.Max(0.8f, blinkEvery); }
            }

            if (now > _headRelease) _headTarget = Vector3.zero;
            _head = Vector3.Lerp(_head, _headTarget, 1f - Mathf.Exp(-headSharpness * dt));

            if (now > _gazeRelease) _gazeOffsetTarget = Vector2.zero;
            if (now > _nextSaccade)
            {
                _saccade = Random.insideUnitCircle * saccadeSize;
                _nextSaccade = now + Random.Range(0.6f, 2.2f);
            }
            _gazeOffset = Vector2.Lerp(_gazeOffset, _gazeOffsetTarget, 1f - Mathf.Exp(-gazeSharpness * dt));
            // 눈 기본 루프가 있으면 코드 시선은 0 으로 — 눈동자는 작가의 눈 모션이 맡는다.
            var gazeTarget = CodeGaze ? gazeBase + _gazeOffset + _saccade : Vector2.zero;
            _gaze = Vector2.Lerp(_gaze, gazeTarget, 1f - Mathf.Exp(-gazeSharpness * 1.6f * dt));

            TickEyes(now, dt);
        }

#if LIVE2D_CUBISM
        private Live2D.Cubism.Core.CubismParameter _pMouth, _pEyeL, _pEyeR, _pAx, _pAy, _pAz, _pEx, _pEy;
        private readonly Dictionary<string, Live2D.Cubism.Core.CubismParameter> _byId = new Dictionary<string, Live2D.Cubism.Core.CubismParameter>();
        private bool _found;

        public int ExecutionOrder => 650;   // 입(500) 다음, 물리(800) 전
        public bool NeedsUpdateOnEditing => false;
        public bool HasUpdateController { get; set; }

        private void Start()
        {
            Find();
            var uc = GetComponent<Live2D.Cubism.Framework.CubismUpdateController>();
            if (uc != null) uc.Refresh();
        }

        private void Find()
        {
            var model = GetComponent<Live2D.Cubism.Core.CubismModel>();
            if (model == null || model.Parameters == null) return;
            foreach (var p in model.Parameters)
            {
                if (p == null) continue;
                _byId[p.Id] = p;
                if (p.Id == mouthId) _pMouth = p;
                else if (p.Id == eyeLId) _pEyeL = p;
                else if (p.Id == eyeRId) _pEyeR = p;
                else if (p.Id == angleXId) _pAx = p;
                else if (p.Id == angleYId) _pAy = p;
                else if (p.Id == angleZId) _pAz = p;
                else if (p.Id == eyeBallXId) _pEx = p;
                else if (p.Id == eyeBallYId) _pEy = p;
            }
            _found = true;
        }

        private void LateUpdate()
        {
            if (!HasUpdateController) OnLateUpdate();
        }

        public void OnLateUpdate()
        {
            if (!_found) Find();
            var blend = Live2D.Cubism.Framework.CubismParameterBlendMode.Additive;
            if (_pMouth != null)
            {
                var open = Mathf.Max(mouthBase, _mouth * mouthGain);
                Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pMouth,
                    Live2D.Cubism.Framework.CubismParameterBlendMode.Override, Mathf.Lerp(_pMouth.MinimumValue, _pMouth.MaximumValue, Mathf.Clamp01(open)), 1f);
            }
            if (_pEyeL != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pEyeL, Live2D.Cubism.Framework.CubismParameterBlendMode.Multiply, _eye, 1f);
            if (_pEyeR != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pEyeR, Live2D.Cubism.Framework.CubismParameterBlendMode.Multiply, _eye, 1f);
            if (_pAx != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pAx, blend, _head.x, 1f);
            if (_pAy != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pAy, blend, _head.y, 1f);
            if (_pAz != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pAz, blend, _head.z, 1f);
            if (_pEx != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pEx, blend, _gaze.x, 1f);
            if (_pEy != null) Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(_pEy, blend, _gaze.y, 1f);
            ApplyEye(_eyeLoop);
            ApplyEye(_eyeAct);
            foreach (var o in _overlays) ApplyEye(o);
            ApplyClipBlink();
        }

        /// <summary>
        /// 눈 모션 한 개 — 파라미터의 기본값(모델에 정해진 값)과의 차이를 무게만큼 더한다.
        /// 눈 뜸 파라미터가 들어 있으면 기본값 대비 비율을 곱한다.
        /// </summary>
        private void ApplyEye(EyePlay p)
        {
            if (p == null || p.w <= 0f || p.m == null || p.m.baked == null) return;
            var t = Mathf.Min(p.t, p.m.length);
            foreach (var bc in p.m.baked)
            {
                if (bc == null || bc.curve == null || string.IsNullOrEmpty(bc.param)) continue;
                if (!_byId.TryGetValue(bc.param, out var prm) || prm == null) continue;
                var v = bc.curve.Evaluate(t);
                var def = prm.DefaultValue;
                if (bc.param == eyeLId || bc.param == eyeRId)
                {
                    var k = Mathf.Abs(def) > 0.0001f ? v / def : v;
                    Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(prm,
                        Live2D.Cubism.Framework.CubismParameterBlendMode.Multiply, Mathf.Lerp(1f, Mathf.Clamp(k, 0f, 2f), p.w), 1f);
                }
                else
                {
                    Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(prm,
                        Live2D.Cubism.Framework.CubismParameterBlendMode.Additive, (v - def) * p.w, 1f);
                }
            }
        }

        /// <summary>
        /// 깜빡임 모션 — 눈 뜸 파라미터는 첫 프레임 대비 비율을 지금 값에 곱하고(표정의 눈 크기를 지킨 채 깜빡),
        /// 나머지(눈썹 · 눈웃음 등)는 첫 프레임과의 차이를 더한다.
        /// </summary>
        private void ApplyClipBlink()
        {
            var m = _clipBlink;
            if (m == null || m.baked == null) return;
            foreach (var bc in m.baked)
            {
                if (bc == null || bc.curve == null || string.IsNullOrEmpty(bc.param)) continue;
                if (!_byId.TryGetValue(bc.param, out var p) || p == null) continue;
                var v = bc.curve.Evaluate(_clipT);
                var rest = bc.curve.Evaluate(0f);
                if (bc.param == eyeLId || bc.param == eyeRId)
                {
                    var k = Mathf.Abs(rest) > 0.0001f ? v / rest : v;
                    Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(p,
                        Live2D.Cubism.Framework.CubismParameterBlendMode.Multiply, Mathf.Clamp(k, 0f, 2f), 1f);
                }
                else
                {
                    Live2D.Cubism.Framework.CubismParameterExtensionMethods.BlendToValue(p,
                        Live2D.Cubism.Framework.CubismParameterBlendMode.Additive, v - rest, 1f);
                }
            }
        }
#endif
    }
}
