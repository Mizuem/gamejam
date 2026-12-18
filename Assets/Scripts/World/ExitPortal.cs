using System;
using System.Collections;
using UnityEngine;

namespace UIGame
{
    /// <summary>The green door of the original, which ends the level.</summary>
    public class ExitPortal : MonoBehaviour
    {
        public RectInt rect;
        public SpriteRenderer sprite;
        public SpriteRenderer glow;
        public ParticleSystem sparkles;

        private float _alpha = 1f;

        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            var emission = sparkles.emission;
            emission.enabled = alpha > 0.5f;
        }

        private void Update()
        {
            float pulse = 0.35f + 0.15f * Mathf.Sin(Time.time * 2f);
            sprite.color = new Color(1f, 1f, 1f, _alpha);
            var g = Palette.ExitGlow;
            glow.color = new Color(g.r, g.g, g.b, pulse * _alpha);
            glow.transform.localScale = Vector3.one * (1.15f + 0.08f * Mathf.Sin(Time.time * 2f));
        }
    }
}
