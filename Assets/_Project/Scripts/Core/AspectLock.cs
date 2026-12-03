using UnityEngine;
using UnityEngine.SceneManagement;

namespace ItIsYou.Core
{
    /// <summary>
    /// 화면 비율 16:9 고정 (2026-12-04 제작자).
    ///
    /// 창 · 전체 화면 · 웹 · 에디터 Game 창이 16:9 가 아니면 남는 자리에 검은 띠를 두고, 게임 화면은 늘 16:9 로 그린다.
    /// 씬마다 따로 붙일 것 없이 게임이 켜질 때 저절로 생긴다.
    ///
    /// 방법: 화면 캔버스(Screen Space - Overlay)를 실행할 때 메인 카메라에 붙이고(Screen Space - Camera),
    /// 메인 카메라의 그리는 자리(Viewport Rect)를 16:9 로 줄인다. 그 바깥은 검은 띠 카메라가 칠한다.
    /// 씬 파일의 캔버스 설정은 바꾸지 않는다 — UI 편집기는 그대로 쓴다.
    /// </summary>
    [AddComponentMenu("")]
    public class AspectLock : MonoBehaviour
    {
        /// <summary>고정할 비율 (가로 / 세로).</summary>
        public const float Aspect = 16f / 9f;

        private static AspectLock _instance;

        private Camera _bars;
        private Camera _main;
        private int _lastW = -1, _lastH = -1;
        private float _nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("AspectLock (16:9)");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AspectLock>();
            SceneManager.sceneLoaded += (_, __) => { if (_instance != null) _instance.Refresh(true); };
            _instance.Refresh(true);
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastW || Screen.height != _lastH || _main == null) Refresh(true);
            else if (Time.unscaledTime >= _nextScan) Refresh(false);   // 나중에 생긴 캔버스도 붙인다
        }

        /// <summary>16:9 로 그릴 화면 안의 자리 (0~1).</summary>
        public static Rect ViewportRect(int width, int height)
        {
            if (width <= 0 || height <= 0) return new Rect(0f, 0f, 1f, 1f);
            var screen = (float)width / height;
            if (Mathf.Abs(screen - Aspect) < 0.002f) return new Rect(0f, 0f, 1f, 1f);
            if (screen > Aspect)
            {
                var w = Aspect / screen;   // 좌우 띠
                return new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            var h = screen / Aspect;       // 위아래 띠
            return new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        private void Refresh(bool layout)
        {
            _nextScan = Time.unscaledTime + 0.5f;
            if (_main == null) _main = FindMainCamera();
            if (_main == null) return;

            if (layout)
            {
                _lastW = Screen.width; _lastH = Screen.height;
                var rect = ViewportRect(Screen.width, Screen.height);
                _main.rect = rect;
                EnsureBars();
                if (_bars != null) _bars.enabled = rect.width < 0.999f || rect.height < 0.999f;
            }

            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas == null || !canvas.isRootCanvas) continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = _main;
                    canvas.planeDistance = Mathf.Clamp(10f, _main.nearClipPlane + 0.5f, _main.farClipPlane - 0.5f);
                    _main.cullingMask |= 1 << canvas.gameObject.layer;
                }
                else if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null)
                {
                    canvas.worldCamera = _main;
                }
            }
        }

        private static Camera FindMainCamera()
        {
            var cam = Camera.main;
            if (cam != null && cam.targetTexture == null) return cam;
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.targetTexture == null && c.cullingMask != 0) return c;
            // 카메라가 없는 씬 — UI 만 그리는 카메라를 하나 만든다.
            var go = new GameObject("UI Camera (16:9)");
            var made = go.AddComponent<Camera>();
            made.orthographic = true;
            made.clearFlags = CameraClearFlags.SolidColor;
            made.backgroundColor = Color.black;
            made.cullingMask = ~0;
            made.depth = 0f;
            return made;
        }

        private void EnsureBars()
        {
            if (_bars != null) return;
            var go = new GameObject("Letterbox (black)");
            go.transform.SetParent(transform, false);
            _bars = go.AddComponent<Camera>();
            _bars.clearFlags = CameraClearFlags.SolidColor;
            _bars.backgroundColor = Color.black;
            _bars.cullingMask = 0;
            _bars.orthographic = true;
            _bars.rect = new Rect(0f, 0f, 1f, 1f);
            // 다른 카메라(Live2D 는 그림 파일로 그린다)보다 뒤, 메인 카메라보다 앞에 칠한다.
            _bars.depth = (_main != null ? _main.depth : 0f) - 1f;
        }
    }
}
