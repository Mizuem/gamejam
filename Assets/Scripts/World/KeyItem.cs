using System;
using System.Collections;
using UnityEngine;

namespace UIGame
{
    /// <summary>A floating key. When collected it flies to its door.</summary>
    public class KeyItem : MonoBehaviour
    {
        public int index;
        public Vector2Int cell;
        public SpriteRenderer sprite;
        public SpriteRenderer glow;

        public bool Collected { get; private set; }

        private float _alpha = 1f;
        private Vector3 _home;

        private void Start()
        {
            _home = transform.position;
        }

        public void SetAlpha(float alpha) => _alpha = alpha;

        public void Collect(Vector3? target, Action onArrive)
        {
            Collected = true;
            StartCoroutine(Fly(target, onArrive));
        }

        public void CollectInstantly()
        {
            Collected = true;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Collected) return;
            float t = Time.time * 2.4f + index * 1.3f;
            transform.position = _home + new Vector3(0f, Mathf.Sin(t) * 0.08f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * 8f);
            var c = Palette.KeyColor(index);
            sprite.color = new Color(c.r, c.g, c.b, _alpha);
            glow.color = new Color(c.r, c.g, c.b, (0.25f + 0.12f * Mathf.Sin(t * 1.7f)) * _alpha);
        }

        private IEnumerator Fly(Vector3? target, Action onArrive)
        {
            var start = transform.position;
            var end = target ?? start + Vector3.up * 1.5f;
            float duration = target.HasValue ? Mathf.Clamp(Vector3.Distance(start, end) * 0.045f, 0.35f, 0.75f) : 0.4f;
            var control = (start + end) * 0.5f + Vector3.up * (2f + Vector3.Distance(start, end) * 0.15f);
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / duration);
                float e = t * t * (3f - 2f * t);
                var a = Vector3.Lerp(start, control, e);
                var b = Vector3.Lerp(control, end, e);
                transform.position = Vector3.Lerp(a, b, e);
                transform.localRotation = Quaternion.Euler(0f, 0f, e * 720f);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.5f;
                transform.localScale = Vector3.one * s;
                yield return null;
            }

            onArrive?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
