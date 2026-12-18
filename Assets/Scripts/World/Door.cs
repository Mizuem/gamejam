using System;
using System.Collections;
using UnityEngine;

namespace UIGame
{
    /// <summary>A door drawn in coloured pencil (the original red door, tinted); the key with the same index opens it.</summary>
    public class Door : MonoBehaviour
    {
        public int index;
        public RectInt rect;
        public SpriteRenderer sprite;
        public SpriteRenderer glow;

        public bool IsOpen { get; private set; }

        private float _alpha = 1f;
        private float _openT = -1f;

        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            Apply(1f);
        }

        /// <summary>Plays the shatter animation. The door stops blocking immediately (as in the web version).</summary>
        public void Open()
        {
            IsOpen = true;
            _openT = 0f;
        }

        /// <summary>Opened from a save: no animation.</summary>
        public void OpenInstantly()
        {
            IsOpen = true;
            gameObject.SetActive(false);
        }

        private void Apply(float fade)
        {
            var c = Palette.KeyColor(index);
            sprite.color = new Color(c.r, c.g, c.b, _alpha * fade);
            float pulse = 0.18f + 0.08f * Mathf.Sin(Time.time * 2.5f + index);
            glow.color = new Color(c.r, c.g, c.b, pulse * _alpha * fade);
        }

        private void Update()
        {
            if (_openT < 0f)
            {
                Apply(1f);
                return;
            }

            _openT += Time.deltaTime / 0.28f;
            float k = Mathf.Clamp01(_openT);
            transform.localScale = Vector3.one * (1f + 0.25f * k);
            Apply(1f - k);
            if (k >= 1f) gameObject.SetActive(false);
        }
    }
}
