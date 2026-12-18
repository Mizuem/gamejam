using UnityEngine;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// The pencil hand mirror in the top band's notch (it replaces the web version's eye): bright and
    /// glinting when the player can step through, faded and cracked when the other world would trap them.
    /// </summary>
    public class MirrorIndicator : MonoBehaviour
    {
        public Image mirror;
        public Image crack;
        public Image shine;

        public float speed = 6f;

        private float _open;
        private float _target;
        private float _shake;

        public void SetCanSwitch(bool canSwitch) => _target = canSwitch ? 1f : 0f;

        /// <summary>Wobble when a switch is refused.</summary>
        public void Refuse() => _shake = 1f;

        private void Update()
        {
            float dt = Time.deltaTime;
            _open = Mathf.MoveTowards(_open, _target, speed * dt);

            mirror.color = Color.Lerp(new Color(0.55f, 0.55f, 0.55f, 0.8f), Palette.Chalk, _open);
            crack.color = new Color(0.85f, 0.85f, 0.85f, 1f - _open);

            float glint = Mathf.Repeat(Time.time * 0.6f, 1f);
            shine.color = new Color(1f, 1f, 1f, _open * Mathf.Clamp01(1f - Mathf.Abs(glint - 0.5f) * 6f) * 0.8f);
            shine.rectTransform.localScale = Vector3.one * (0.6f + glint * 0.6f);

            _shake = Mathf.MoveTowards(_shake, 0f, dt / 0.35f);
            float angle = Mathf.Sin(Time.time * 50f) * 14f * _shake;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle + Mathf.Sin(Time.time * 1.3f) * 3f * _open);
            transform.localScale = Vector3.one * (1f + 0.06f * _open * Mathf.Sin(Time.time * 2f));
        }
    }
}
