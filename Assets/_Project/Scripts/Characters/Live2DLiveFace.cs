using UnityEngine;

namespace ItIsYou.Characters
{
    /// <summary>
    /// Live2D 모델의 입 · 눈 · 고개를 코드가 직접 움직인다 (2026-11-30). 모션(감정 루프 · 액팅) 위에 얹힌다.
    ///
    /// · 입: 립싱크 — 대사 글자가 찍힐 때마다 열렸다 닫힌다(<see cref="PushSyllable"/>). 모션의 입 여닫기 값은 덮어쓴다.
    /// · 눈: 자동 깜빡임 — 모션의 눈 열림 값에 곱한다(감정의 눈 크기는 모션이, 깜빡임은 여기서).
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
            if (_blinkStart >= 0f) return;
            _blinkStart = Time.unscaledTime;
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
            _gazeOffsetTarget = offset;
            _gazeRelease = Time.unscaledTime + hold;
        }

        // ------------------------------------------------------------ 시간

        private void Update()
        {
            var now = Time.unscaledTime;
            var dt = Time.unscaledDeltaTime * Mathf.Max(0.25f, speed);

            if (now > _mouthHoldUntil) _mouthTarget = 0f;
            _mouth = Mathf.Lerp(_mouth, _mouthTarget, 1f - Mathf.Exp(-mouthSharpness * dt));

            // 깜빡임 — 평균 blinkEvery 초, ±40% 흔들림.
            if (_nextBlink <= 0f) _nextBlink = now + Random.Range(0.6f, 1.4f) * blinkEvery;
            if (_blinkStart < 0f && now >= _nextBlink) _blinkStart = now;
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
            _gaze = Vector2.Lerp(_gaze, gazeBase + _gazeOffset + _saccade, 1f - Mathf.Exp(-gazeSharpness * 1.6f * dt));
        }

#if LIVE2D_CUBISM
        private Live2D.Cubism.Core.CubismParameter _pMouth, _pEyeL, _pEyeR, _pAx, _pAy, _pAz, _pEx, _pEy;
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
        }
#endif
    }
}
