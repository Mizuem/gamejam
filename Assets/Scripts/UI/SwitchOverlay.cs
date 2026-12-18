using UnityEngine;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// Full-screen layers used when stepping through the mirror: a pencil scribble in the other world's
    /// paper colour that spreads from the player until it covers everything, and a flash used on winning.
    /// Driven by the GameManager timeline.
    /// </summary>
    public class SwitchOverlay : MonoBehaviour
    {
        public Image cover;
        public Sprite[] coverFrames;
        public Image flash;

        public void Hide()
        {
            cover.enabled = false;
            flash.enabled = false;
        }

        /// <summary>Centres the scribble on a world position (the scribble image is twice the screen size).</summary>
        public void Center(Vector3 world)
        {
            cover.rectTransform.anchoredPosition = GameGrid.WorldToCanvas(world);
        }

        /// <param name="progress">0..1 spreads the scribble through its frames.</param>
        public void SetCover(float progress, float alpha, Color paper)
        {
            cover.enabled = alpha > 0.001f && progress > 0.001f;
            if (!cover.enabled || coverFrames.Length == 0) return;
            int i = Mathf.Clamp(Mathf.FloorToInt(progress * coverFrames.Length), 0, coverFrames.Length - 1);
            cover.sprite = coverFrames[i];
            paper.a = alpha;
            cover.color = paper;
        }

        public void SetFlash(float alpha, Color color)
        {
            flash.enabled = alpha > 0.001f;
            color.a = alpha;
            flash.color = color;
        }
    }
}
