using UnityEngine;
using UnityEngine.UI;

namespace UIGame
{
    /// <summary>
    /// Applies a handwriting font from the player's system to every Text under this object, so the UI
    /// looks written with the same pencil as the game (Ink Free ships with Windows; the web version used
    /// Comic Sans MS, the next choice). Falls back to the built-in font where none is found.
    /// </summary>
    public class RuntimeFont : MonoBehaviour
    {
        public string[] fontNames = { "Ink Free", "Segoe Print", "Comic Sans MS", "Comic Sans", "Chalkboard SE", "Segoe UI Symbol" };

        private void Awake()
        {
            var font = Font.CreateDynamicFontFromOSFont(fontNames, 16);
            if (font == null) return;

            foreach (var text in GetComponentsInChildren<Text>(true))
                text.font = font;
        }
    }
}
