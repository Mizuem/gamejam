using UnityEngine;

namespace UIGame
{
    /// <summary>
    /// Keeps the camera on the 32x18 grid at exactly 16:9 (letterboxed on other aspect ratios)
    /// and provides screen shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public const float TargetAspect = 16f / 9f;

        private Camera _camera;
        private Vector3 _home;
        private float _shake;
        private float _shakeStrength;
        private int _lastWidth, _lastHeight;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographicSize = GameGrid.Height * 0.5f;
            _home = new Vector3(GameGrid.Width * 0.5f, -GameGrid.Height * 0.5f, -10f);
            transform.position = _home;
            UpdateViewport();
        }

        public void Shake(float strength, float duration = 0.25f)
        {
            _shakeStrength = Mathf.Max(_shakeStrength * (_shake > 0f ? 1f : 0f), strength);
            _shake = Mathf.Max(_shake, duration);
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight) UpdateViewport();

            if (_shake > 0f)
            {
                _shake -= Time.unscaledDeltaTime;
                float s = _shakeStrength * Mathf.Clamp01(_shake / 0.25f);
                transform.position = _home + (Vector3)(Random.insideUnitCircle * s);
                if (_shake <= 0f) transform.position = _home;
            }
        }

        private void UpdateViewport()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (aspect > TargetAspect)
            {
                float w = TargetAspect / aspect;
                _camera.rect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = aspect / TargetAspect;
                _camera.rect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
        }
    }
}
