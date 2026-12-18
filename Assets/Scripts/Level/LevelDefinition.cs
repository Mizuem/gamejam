using System;
using UnityEngine;

namespace UIGame
{
    /// <summary>
    /// One level. All rects are in grid cells with the origin at the top-left and y pointing down,
    /// the same layout the web version used (in 32 px cells).
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        public string title;
        public float timeLimit = 80f;

        /// <summary>Top cell of the 1x2 player.</summary>
        public Vector2Int start;

        /// <summary>The standing mirror that ends the level. Exists in the real world only.</summary>
        public RectInt exit;

        /// <summary>Key i opens door i.</summary>
        public Vector2Int[] keys = Array.Empty<Vector2Int>();
        public RectInt[] doors = Array.Empty<RectInt>();

        /// <summary>Decorative walls that exist in both worlds.</summary>
        public RectInt[] frame = Array.Empty<RectInt>();

        /// <summary>Walls of the real (light) world.</summary>
        public RectInt[] real = Array.Empty<RectInt>();

        /// <summary>Walls of the mirror (dark) world.</summary>
        public RectInt[] mirror = Array.Empty<RectInt>();
    }

    /// <summary>The 16:9 play grid: 32 x 18 cells of 32 px. Rows 0 and 17 sit under the HUD.</summary>
    public static class GameGrid
    {
        public const int Width = 32;
        public const int Height = 18;
        public const int CellPixels = 32;
        public const int PixelWidth = Width * CellPixels;   // 1024
        public const int PixelHeight = Height * CellPixels; // 576

        public const int MinPlayerRow = 1;
        public const int MaxPlayerRow = Height - 3; // the 2-cell player must stay above row 17

        /// <summary>World position of the centre of a cell rect (1 world unit = 1 cell, y up).</summary>
        public static Vector3 ToWorld(RectInt r)
        {
            return new Vector3(r.x + r.width * 0.5f, -(r.y + r.height * 0.5f), 0f);
        }

        public static Vector3 CellCenter(Vector2Int c) => new Vector3(c.x + 0.5f, -(c.y + 0.5f), 0f);

        /// <summary>Converts a world position to the 1024x576 UI canvas (centre origin).</summary>
        public static Vector2 WorldToCanvas(Vector3 world)
        {
            return new Vector2(world.x * CellPixels - PixelWidth * 0.5f, world.y * CellPixels + PixelHeight * 0.5f);
        }

        public static RectInt PlayerRect(Vector2Int top) => new RectInt(top.x, top.y, 1, 2);

        public static bool[,] Rasterize(params RectInt[][] rectSets)
        {
            var grid = new bool[Width, Height];
            foreach (var set in rectSets)
            foreach (var r in set)
                for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(Width, r.xMax); x++)
                for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(Height, r.yMax); y++)
                    grid[x, y] = true;
            return grid;
        }
    }
}
