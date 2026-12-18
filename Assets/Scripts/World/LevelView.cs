using System.Collections.Generic;
using UnityEngine;

namespace UIGame
{
    /// <summary>The pencil drawings of one level: each world's walls, and a faint trace of the other world's walls.</summary>
    [System.Serializable]
    public class LevelArt
    {
        public Sprite real;
        public Sprite mirror;
        [Tooltip("Shown over the real world: the mirror's walls.")]
        public Sprite realHint;
        [Tooltip("Shown over the mirror world: the real walls.")]
        public Sprite mirrorHint;
    }

    /// <summary>
    /// Shows a level: its drawn worlds (one picture of the walls per world, on the camera's paper colour),
    /// the reflection hints, doors, keys and the exit door. The rules use the grid from <see cref="LevelDefinition"/>.
    /// </summary>
    public class LevelView : MonoBehaviour
    {
        [Header("Worlds")]
        public SpriteRenderer realWorld;
        public SpriteRenderer mirrorWorld;
        public SpriteRenderer realHint;
        public SpriteRenderer mirrorHint;
        [Tooltip("One entry per level, in the order of Levels.All.")]
        public LevelArt[] art = new LevelArt[0];

        [Header("Sprites")]
        public Sprite doorTall;
        public Sprite doorSmall;
        public Sprite keySprite;
        public Sprite glowSprite;
        public Sprite exitSprite;

        [Header("Materials")]
        [Tooltip("Pencil material: the lines boil like a hand-drawn animation.")]
        public Material pencilMaterial;
        [Tooltip("Plain sprite material, for the soft glows.")]
        public Material spriteMaterial;

        public Vfx vfx;

        public LevelDefinition Definition { get; private set; }
        public bool[,] RealSolid { get; private set; }
        public bool[,] MirrorSolid { get; private set; }
        public readonly List<Door> Doors = new List<Door>();
        public readonly List<KeyItem> Keys = new List<KeyItem>();
        public ExitPortal Exit { get; private set; }

        private Transform _root;
        private bool _isReal = true;
        private bool _hints = true;

        public void Build(LevelDefinition def, int index)
        {
            Clear();
            Definition = def;
            _root = new GameObject("Level: " + def.title).transform;
            _root.SetParent(transform, false);

            RealSolid = GameGrid.Rasterize(def.real, def.frame);
            MirrorSolid = GameGrid.Rasterize(def.mirror, def.frame);

            var a = art[Mathf.Clamp(index, 0, art.Length - 1)];
            realWorld.sprite = a.real;
            mirrorWorld.sprite = a.mirror;
            realHint.sprite = a.realHint;
            mirrorHint.sprite = a.mirrorHint;

            for (int i = 0; i < def.doors.Length; i++) Doors.Add(MakeDoor(i, def.doors[i]));
            for (int i = 0; i < def.keys.Length; i++) Keys.Add(MakeKey(i, def.keys[i]));
            Exit = MakeExit(def.exit);
        }

        public void ShowWorld(bool real, bool hints)
        {
            _isReal = real;
            _hints = hints;
            realWorld.gameObject.SetActive(real);
            mirrorWorld.gameObject.SetActive(!real);
            realHint.gameObject.SetActive(real && hints);
            mirrorHint.gameObject.SetActive(!real && hints);
            Exit.gameObject.SetActive(real);
        }

        public void SetHints(bool hints) => ShowWorld(_isReal, hints);

        /// <summary>Fades everything that belongs to the current world (used during the world switch).</summary>
        public void SetWorldAlpha(float alpha)
        {
            var c = new Color(1f, 1f, 1f, alpha);
            realWorld.color = c;
            mirrorWorld.color = c;
            realHint.color = c;
            mirrorHint.color = c;
            foreach (var d in Doors) d.SetAlpha(alpha);
            foreach (var k in Keys) k.SetAlpha(alpha);
            Exit.SetAlpha(alpha);
        }

        private void Clear()
        {
            Doors.Clear();
            Keys.Clear();
            if (_root != null) Destroy(_root.gameObject);
        }

        private Door MakeDoor(int index, RectInt rect)
        {
            var go = new GameObject($"Door {index}");
            go.transform.SetParent(_root, false);
            go.transform.position = GameGrid.ToWorld(rect);
            var door = go.AddComponent<Door>();
            door.index = index;
            door.rect = rect;
            door.glow = NewRenderer("Glow", go.transform, glowSprite, 4, spriteMaterial);
            door.glow.transform.localScale = new Vector3(rect.width * 2.2f, rect.height * 1.6f, 1f) / 4f; // glow sprite is 4 units wide
            bool tall = rect.height > rect.width;
            door.sprite = NewRenderer("Door", go.transform, tall ? doorTall : doorSmall, 5, pencilMaterial);
            var size = door.sprite.sprite.bounds.size;
            door.sprite.transform.localScale = new Vector3(rect.width / size.x, rect.height / size.y, 1f);
            return door;
        }

        private KeyItem MakeKey(int index, Vector2Int cell)
        {
            var go = new GameObject($"Key {index}");
            go.transform.SetParent(_root, false);
            go.transform.position = GameGrid.CellCenter(cell);
            var key = go.AddComponent<KeyItem>();
            key.index = index;
            key.cell = cell;
            key.glow = NewRenderer("Glow", go.transform, glowSprite, 9, spriteMaterial);
            key.glow.transform.localScale = Vector3.one * 0.55f;
            key.sprite = NewRenderer("Key", go.transform, keySprite, 10, pencilMaterial);
            return key;
        }

        private ExitPortal MakeExit(RectInt rect)
        {
            var go = new GameObject("Exit Door");
            go.transform.SetParent(_root, false);
            go.transform.position = GameGrid.ToWorld(rect);
            var exit = go.AddComponent<ExitPortal>();
            exit.rect = rect;
            exit.glow = NewRenderer("Glow", go.transform, glowSprite, 2, spriteMaterial);
            exit.sprite = NewRenderer("Door", go.transform, exitSprite, 3, pencilMaterial);
            var size = exit.sprite.sprite.bounds.size;
            exit.sprite.transform.localScale = new Vector3(rect.width / size.x, rect.height / size.y, 1f);
            exit.sparkles = vfx.CreateExitSparkles(go.transform, rect);
            return exit;
        }

        private SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, int order, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            if (material != null) r.sharedMaterial = material;
            return r;
        }

        private void OnDestroy() => Clear();
    }
}
