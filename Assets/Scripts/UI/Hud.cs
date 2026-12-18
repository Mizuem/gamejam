using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// The web version's HUD: two black bands with a notch. The top band holds the level name, the keys
    /// and, in the notch, the hand mirror (it replaced the eye). The bottom band holds the wavy timer line,
    /// which shrinks towards the scribbled ball in the notch.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public Text levelTitle;
        public RectTransform keyRow;
        public Sprite keySprite;
        public MirrorIndicator indicator;

        [Header("Timer (original frames)")]
        public Image timerLine;
        [Tooltip("timer1..timer10: the line shrinks as time runs out.")]
        public Sprite[] timerFrames;
        public Image timerBall;
        public Sprite[] ballFrames;
        public float ballFrameDuration = 0.16f;

        private readonly List<Image> _keyIcons = new List<Image>();
        private readonly List<float> _keyPop = new List<float>();
        private float _lastWholeSecond = -1f;
        private int _ballFrame;
        private float _ballTime;
        private bool _danger;

        public void Setup(LevelDefinition def)
        {
            levelTitle.text = def.title;
            foreach (var icon in _keyIcons) Destroy(icon.gameObject);
            _keyIcons.Clear();
            _keyPop.Clear();
            for (int i = 0; i < def.keys.Length; i++)
            {
                var go = new GameObject($"Key {i}", typeof(RectTransform));
                go.transform.SetParent(keyRow, false);
                var img = go.AddComponent<Image>();
                img.sprite = keySprite;
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(24, 24);
                rt.anchoredPosition = new Vector2(-(def.keys.Length - 1 - i) * 28f, 0f);
                _keyIcons.Add(img);
                _keyPop.Add(1f);
                SetKey(i, false, false);
            }
        }

        public void SetKey(int index, bool collected, bool animate = true)
        {
            if (index < 0 || index >= _keyIcons.Count) return;
            var faded = Palette.FadedGraphite;
            _keyIcons[index].color = collected ? Palette.KeyColor(index) : new Color(faded.r, faded.g, faded.b, 0.45f);
            if (collected && animate) _keyPop[index] = 0f;
        }

        /// <returns>True when a new whole second has started below the warning threshold.</returns>
        public bool SetTime(float remaining, float total)
        {
            float progress = total > 0f ? 1f - Mathf.Clamp01(remaining / total) : 1f;
            bool over = remaining <= 0f;
            timerLine.enabled = !over && timerFrames.Length > 0;
            if (timerLine.enabled)
            {
                int i = Mathf.Min(timerFrames.Length - 1, Mathf.FloorToInt(progress * timerFrames.Length));
                timerLine.sprite = timerFrames[Mathf.Max(0, i)];
            }

            int seconds = Mathf.CeilToInt(remaining);
            _danger = remaining <= 10f && remaining > 0f;
            bool tick = _danger && seconds != (int)_lastWholeSecond;
            _lastWholeSecond = seconds;
            return tick;
        }

        private void Update()
        {
            // the timer ball's own little loop, as in the original
            if (ballFrames.Length > 0)
            {
                _ballTime += Time.deltaTime;
                if (_ballTime >= ballFrameDuration)
                {
                    _ballTime = 0f;
                    _ballFrame = (_ballFrame + 1) % ballFrames.Length;
                    timerBall.sprite = ballFrames[_ballFrame];
                }
            }

            // last ten seconds: the line and the ball turn red and throb
            float pulse = _danger ? 0.5f + 0.5f * Mathf.Sin(Time.time * 10f) : 0f;
            var c = _danger ? Color.Lerp(Color.white, Palette.Danger, 0.55f + 0.45f * pulse) : Color.white;
            timerLine.color = c;
            timerBall.color = c;
            timerBall.rectTransform.localScale = Vector3.one * (1f + 0.12f * pulse);

            for (int i = 0; i < _keyIcons.Count; i++)
            {
                if (_keyPop[i] >= 1f) continue;
                _keyPop[i] = Mathf.Min(1f, _keyPop[i] + Time.deltaTime / 0.35f);
                float s = 1f + Mathf.Sin(_keyPop[i] * Mathf.PI) * 0.6f;
                _keyIcons[i].rectTransform.localScale = Vector3.one * s;
            }
        }
    }
}
