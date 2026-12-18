using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace UIGame.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Game.unity: import settings for the pencil art and audio, materials,
    /// the 16:9 camera with post-processing, the player, effects, audio and the whole UI, in the game's
    /// own pencil style (the original black HUD bands, menu cards drawn like rooms of the maze).
    /// Levels themselves are built at runtime from Levels.cs. Safe to run again: it regenerates the scene.
    /// </summary>
    public static class GameSceneBuilder
    {
        private const string ArtRoot = "Assets/Art/Generated";   // soft glow
        private const string PencilRoot = "Assets/Art/Pencil";    // the pencil art, 64 px per cell
        private const string AudioRoot = "Assets/Audio";
        private const string MaterialRoot = "Assets/Art/Materials";
        private const string ScenePath = "Assets/Scenes/Game.unity";
        private const string UnlitSpriteMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        private static readonly Vector2 CanvasSize = new Vector2(GameGrid.PixelWidth, GameGrid.PixelHeight);
        private static readonly Color Chalk = Palette.Chalk;
        private static readonly Color Graphite = Palette.Graphite;
        private static readonly Color Faded = Palette.FadedGraphite;
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.72f);   // the web overlay's black, a little lighter

        private static Font _font;

        [MenuItem("Tools/UI Game/Build Game Scene")]
        public static void BuildAll()
        {
            ConfigureTextures();
            ConfigureAudio();
            var materials = CreateMaterials();
            BuildScene(materials);
            ConfigurePlayer();
            Debug.Log("[Mirror Image] Game scene built: " + ScenePath);
        }

        // ------------------------------------------------------------------ assets

        private static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot, PencilRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                bool pencil = path.StartsWith(PencilRoot);
                string file = Path.GetFileName(path);

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pencil ? GameGrid.CellPixels * 2 : GameGrid.CellPixels;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                bool big = file.StartsWith("level") || file.StartsWith("scribble") || file.StartsWith("panel")
                           || file.StartsWith("hud_bar") || (file.StartsWith("timer") && !file.StartsWith("timer_ball"));
                importer.textureCompression = big ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteBorder = Vector4.zero;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = importer.defaultSampleSettings;
                // PCM for everything: Vorbis made the music's pure tones grainy, and the clips are small
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
                s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = s;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }

        private struct Materials
        {
            public Material pencil, sprite, dot, sparkle, shard;
        }

        private static Materials CreateMaterials()
        {
            Directory.CreateDirectory(MaterialRoot);
            var alpha = UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
            var m = new Materials
            {
                pencil = MaterialAsset("Pencil", "UIGame/PencilBoil", null, null),
                sprite = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMaterialPath),
                dot = MaterialAsset("Particle_Dot", "UIGame/Particle", "p_fleck.png", alpha),
                sparkle = MaterialAsset("Particle_Sparkle", "UIGame/Particle", "p_star.png", alpha),
                shard = MaterialAsset("Particle_Shard", "UIGame/Particle", "p_scrap.png", alpha),
            };
            // set explicitly: a material keeps old values when the shader's defaults change
            m.pencil.SetFloat("_Boil", 0.022f);      // world units, about one texel of the 64 px/cell art
            m.pencil.SetFloat("_BoilScale", 0.9f);
            m.pencil.SetFloat("_BoilFps", 7f);
            EditorUtility.SetDirty(m.pencil);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Material MaterialAsset(string name, string shaderName, string texture, UnityEngine.Rendering.BlendMode? dst)
        {
            string path = $"{MaterialRoot}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new FileNotFoundException("Shader not found: " + shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (texture != null) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PencilRoot}/{texture}");
            if (dst.HasValue) mat.SetFloat("_DstBlend", (float)dst.Value);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Sprite Art(string file) => LoadSprite($"{ArtRoot}/{file}");

        private static Sprite Pencil(string file) => LoadSprite($"{PencilRoot}/{file}");

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new FileNotFoundException("Sprite not found", path);
            return sprite;
        }

        private static Sprite[] Frames(string prefix, int count) =>
            Enumerable.Range(1, count).Select(i => Pencil($"{prefix}{i}.png")).ToArray();

        private static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{file}");

        // ------------------------------------------------------------------ scene

        private static void BuildScene(Materials mats)
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera: exactly the 32x18 grid, letterboxed to 16:9, with post-processing.
            // Its background is the paper: light grey in the real world, dark grey in the mirror.
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GameGrid.Height * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.LightPaper;
            cam.transform.position = new Vector3(GameGrid.Width * 0.5f, -GameGrid.Height * 0.5f, -10f);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            var rig = camGo.AddComponent<CameraRig>();

            // The drawn walls: one picture per world per level, plus the faint trace of the other world
            var worldRoot = new GameObject("Worlds").transform;
            worldRoot.position = new Vector3(GameGrid.Width * 0.5f, -GameGrid.Height * 0.5f, 0f);
            var realWorld = SpriteObject("Real World", worldRoot, Pencil("level1_real.png"), -100, mats.pencil);
            var mirrorWorld = SpriteObject("Mirror World", worldRoot, Pencil("level1_mirror.png"), -100, mats.pencil);
            var realHint = SpriteObject("Reflection Hint (real)", worldRoot, Pencil("level1_hint_real.png"), -50, mats.pencil);
            var mirrorHint = SpriteObject("Reflection Hint (mirror)", worldRoot, Pencil("level1_hint_mirror.png"), -50, mats.pencil);

            // Effects, post, audio
            var vfx = new GameObject("VFX").AddComponent<Vfx>();
            vfx.dotMaterial = mats.dot;
            vfx.sparkleMaterial = mats.sparkle;
            vfx.shardMaterial = mats.shard;

            var post = new GameObject("Post Processing").AddComponent<PostFx>();

            var audio = new GameObject("Audio").AddComponent<AudioManager>();
            audio.clips = new[] { "step", "bump", "deny", "switch", "shatter", "key", "door", "win", "lose", "tick", "click" }
                .Select(n => Clip(n + ".wav")).ToArray();
            audio.music = Clip("ambient_loop.wav");

            // Level view
            var level = new GameObject("Level").AddComponent<LevelView>();
            level.realWorld = realWorld;
            level.mirrorWorld = mirrorWorld;
            level.realHint = realHint;
            level.mirrorHint = mirrorHint;
            level.art = Enumerable.Range(1, Levels.All.Length).Select(i => new LevelArt
            {
                real = Pencil($"level{i}_real.png"),
                mirror = Pencil($"level{i}_mirror.png"),
                realHint = Pencil($"level{i}_hint_real.png"),
                mirrorHint = Pencil($"level{i}_hint_mirror.png"),
            }).ToArray();
            level.doorTall = Pencil("door_tall.png");
            level.doorSmall = Pencil("door_small.png");
            level.keySprite = Pencil("key.png");
            level.glowSprite = Art("glow.png");
            level.exitSprite = Pencil("exit_door.png");
            level.pencilMaterial = mats.pencil;
            level.spriteMaterial = mats.sprite;
            level.vfx = vfx;

            // Player: the original three frames
            var playerGo = new GameObject("Player");
            var player = playerGo.AddComponent<PlayerAvatar>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(playerGo.transform, false);
            player.visual = visual;
            player.frames = Frames("player", 3);
            player.body = SpriteObject("Body", visual, player.frames[0], 20, mats.sprite);

            // Game manager
            var game = new GameObject("Game Manager").AddComponent<GameManager>();
            game.level = level;
            game.player = player;
            game.cameraRig = rig;
            game.vfx = vfx;
            game.postFx = post;
            game.audioManager = audio;

            BuildUI(game, cam, audio);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static SpriteRenderer SpriteObject(string name, Transform parent, Sprite sprite, int order, Material material)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            if (material != null) r.sharedMaterial = material;
            return r;
        }

        // ------------------------------------------------------------------ UI

        private static void BuildUI(GameManager game, Camera cam, AudioManager audio)
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = CanvasSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<RuntimeFont>();
            var root = (RectTransform)canvasGo.transform;

            // ---- switch overlay: the scribble that carries you into the other world (under the HUD)
            var overlay = canvasGo.AddComponent<SwitchOverlay>();
            var cover = Img("Scribble Cover", root, Pencil("scribble6.png"), Color.white);
            cover.rectTransform.sizeDelta = CanvasSize * 2f;
            cover.raycastTarget = false;
            cover.enabled = false;
            overlay.cover = cover;
            overlay.coverFrames = Frames("scribble", 6);

            // ---- HUD: the original black bands with the notch, widened to 16:9
            var hudRoot = Rect("HUD", root);
            Stretch(hudRoot);
            var hud = hudRoot.gameObject.AddComponent<Hud>();
            Band("Top Band", hudRoot, top: true);
            Band("Bottom Band", hudRoot, top: false);

            hud.levelTitle = Txt("Level Title", hudRoot, "I. First Reflection", 19, Graphite, TextAnchor.MiddleLeft);
            Place(hud.levelTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -1f), new Vector2(400f, 32f));

            hud.keyRow = Rect("Keys", hudRoot);
            Place(hud.keyRow, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -4f), new Vector2(160f, 28f));
            hud.keySprite = Pencil("key.png");

            // the wavy timer line and the scribbled ball, drawn over the bottom band as in the original
            hud.timerFrames = Frames("timer", 10);
            hud.timerLine = Img("Timer Line", hudRoot, hud.timerFrames[0], Color.white);
            hud.timerLine.raycastTarget = false;
            Place(hud.timerLine.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(GameGrid.PixelWidth, 96f));
            hud.ballFrames = Frames("timer_ball", 3);
            hud.timerBall = Img("Timer Ball", hudRoot, hud.ballFrames[0], Color.white);
            hud.timerBall.raycastTarget = false;
            Place(hud.timerBall.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(96f, 96f));

            // the pencil hand mirror sits in the top notch, where the eye was
            var ind = Rect("Mirror Indicator", hudRoot);
            Place(ind, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(60f, 60f));
            var indicator = ind.gameObject.AddComponent<MirrorIndicator>();
            indicator.mirror = Img("Mirror", ind, Pencil("mirror.png"), Chalk);
            Stretch(indicator.mirror.rectTransform);
            indicator.crack = Img("Crack", ind, Pencil("mirror_crack.png"), Color.white);
            Stretch(indicator.crack.rectTransform);
            indicator.shine = Img("Glint", ind, Pencil("mirror_glint.png"), Color.white);
            Place(indicator.shine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8f, 14f), new Vector2(20f, 20f));
            foreach (var g in ind.GetComponentsInChildren<Image>()) g.raycastTarget = false;
            hud.indicator = indicator;

            var flash = Img("Flash", root, null, new Color(1f, 1f, 1f, 0f));
            Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            flash.enabled = false;
            overlay.flash = flash;

            game.hud = hud;
            game.switchOverlay = overlay;

            // ---- menus: cards drawn like a room of the maze, handwritten words instead of buttons
            var menu = canvasGo.AddComponent<MenuController>();
            menu.game = game;
            menu.audioManager = audio;
            var small = Pencil("panel_small.png");
            var smallSize = new Vector2(560f, 290f);

            menu.levelCompleteOverlay = Overlay("Level Complete", root, small, smallSize, "Through the glass", out var lc, out var lcActions, -0.6f);
            menu.levelCompleteMessage = Txt("Message", lc, "Cleared.", 20, Faded, TextAnchor.MiddleCenter);
            menu.levelCompleteMessage.transform.SetSiblingIndex(2);
            menu.nextLevelButton = Btn("Next level", lcActions);

            menu.gameOverOverlay = Overlay("Game Over", root, small, smallSize, "Time ran out", out var go, out var goActions, 0.7f);
            var goText = Txt("Message", go, "The reflection fades before you reach it.", 20, Faded, TextAnchor.MiddleCenter);
            goText.transform.SetSiblingIndex(2);
            menu.retryButton = Btn("Try again", goActions);
            menu.gameOverMenuButton = Btn("Main menu", goActions);

            menu.endOverlay = Overlay("The End", root, small, smallSize, "You found yourself", out var end, out var endActions, -0.4f);
            menu.endMessage = Txt("Message", end, "", 20, Faded, TextAnchor.MiddleCenter);
            menu.endMessage.transform.SetSiblingIndex(2);
            menu.endMenuButton = Btn("Main menu", endActions);

            // main menu: the title and its reflection
            menu.menuOverlay = Overlay("Main Menu", root, Pencil("panel_menu.png"), new Vector2(460f, 470f), null, out var mm, out var mmActions, -0.8f, vertical: true);
            var title = Txt("Title", mm, "Mirror Image", 58, Chalk, TextAnchor.MiddleCenter);
            title.transform.SetSiblingIndex(0);
            var reflection = Txt("Title Reflection", mm, "Mirror Image", 58, new Color(Chalk.r, Chalk.g, Chalk.b, 0.14f), TextAnchor.MiddleCenter);
            reflection.transform.SetSiblingIndex(1);
            reflection.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            reflection.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            var subtitle = Txt("Subtitle", mm, "a puzzle on both sides of the glass", 19, Faded, TextAnchor.MiddleCenter);
            subtitle.transform.SetSiblingIndex(2);
            Squiggle(mm, 3);
            menu.continueButton = Btn("Continue", mmActions);
            menu.continueLabel = menu.continueButton.GetComponentInChildren<Text>();
            menu.newGameButton = Btn("New Game", mmActions);
            menu.settingsButton = Btn("Settings", mmActions);
            menu.quitButton = Btn("Quit", mmActions);
            menu.usernameText = Txt("Username", mm, "Player: Guest", 16, Faded, TextAnchor.MiddleCenter);
            // the card sits a little high, so the controls fit under it, either side of the timer ball's notch
            mm.anchoredPosition = new Vector2(0f, 18f);
            var moveKeys = Txt("Controls (move)", menu.menuOverlay.transform, "arrows / WASD  walk     space  step through the mirror", 17, Graphite, TextAnchor.MiddleRight);
            Place(moveKeys.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0.5f), new Vector2(-64f, 46f), new Vector2(440f, 26f));
            var otherKeys = Txt("Controls (other)", menu.menuOverlay.transform, "R  start over     Esc  menu", 17, Graphite, TextAnchor.MiddleLeft);
            Place(otherKeys.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0.5f), new Vector2(64f, 46f), new Vector2(440f, 26f));

            menu.settingsOverlay = Overlay("Settings", root, Pencil("panel_settings.png"), new Vector2(460f, 380f), "Settings", out _, out var stActions, 0.6f, vertical: true);
            menu.soundButton = Btn("Sound: On", stActions);
            menu.soundLabel = menu.soundButton.GetComponentInChildren<Text>();
            menu.hintsButton = Btn("Reflection hints: On", stActions);
            menu.hintsLabel = menu.hintsButton.GetComponentInChildren<Text>();
            menu.resetButton = Btn("Reset saved data", stActions);
            menu.closeSettingsButton = Btn("Close", stActions);

            menu.usernameOverlay = Overlay("Username", root, small, smallSize, "Welcome", out var un, out var unActions, -0.5f);
            var ask = Txt("Message", un, "What should the mirror call you?", 20, Faded, TextAnchor.MiddleCenter);
            ask.transform.SetSiblingIndex(2);
            menu.usernameInput = InputBox(un, 3);
            menu.saveUsernameButton = Btn("Save", unActions);
        }

        /// <summary>The original UIBar: as it is at the top, flipped at the bottom.</summary>
        private static void Band(string name, RectTransform parent, bool top)
        {
            var img = Img(name, parent, Pencil("hud_bar.png"), Color.white);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, top ? -48f : 48f);
            rt.sizeDelta = new Vector2(0f, 96f);
            if (!top) rt.localScale = new Vector3(1f, -1f, 1f);
        }

        /// <summary>A wavy pencil line under a title (the same hand as the timer).</summary>
        private static void Squiggle(RectTransform parent, int index)
        {
            var f = Img("Squiggle", parent, Pencil("ui_squiggle.png"), Faded);
            f.raycastTarget = false;
            f.preserveAspect = true;
            var le = f.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 240f;
            le.preferredHeight = 18f;
            f.transform.SetSiblingIndex(index);
        }

        private static GameObject Overlay(string name, RectTransform parent, Sprite card, Vector2 size, string title,
            out RectTransform content, out RectTransform actions, float tilt, bool vertical = false)
        {
            var dim = Img(name + " Overlay", parent, null, DimColor);
            Stretch(dim.rectTransform);
            dim.gameObject.AddComponent<CanvasGroup>();

            // a small room of the maze, drawn a little askew
            var cardImg = Img("Card", dim.rectTransform, card, Color.white);
            content = cardImg.rectTransform;
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = size;
            content.localRotation = Quaternion.Euler(0f, 0f, tilt);
            var layout = cardImg.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 34, 36);
            layout.spacing = 4;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            if (title != null)
            {
                Txt("Title", content, title, 40, Chalk, TextAnchor.MiddleCenter);
                Squiggle(content, 1);
            }

            actions = Rect("Actions", content);
            HorizontalOrVerticalLayoutGroup group = vertical
                ? actions.gameObject.AddComponent<VerticalLayoutGroup>()
                : (HorizontalOrVerticalLayoutGroup)actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = vertical ? 0 : 24;
            group.padding = new RectOffset(0, 0, 8, 0);
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            return dim.gameObject;
        }

        /// <summary>A handwritten word. A pencil loop is drawn round it when it is hovered or selected.</summary>
        private static Button Btn(string label, RectTransform parent)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hit = go.AddComponent<Image>();          // invisible hit area
            hit.color = new Color(1f, 1f, 1f, 0f);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = Mathf.Max(150f, label.Length * 12f + 50f);
            element.preferredHeight = 42f;

            var loop = Img("Pencil Loop", (RectTransform)go.transform, Pencil("ui_loop.png"), Color.white);
            loop.raycastTarget = false;
            Place(loop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(element.preferredWidth + 6f, 46f));

            var button = go.AddComponent<Button>();
            button.targetGraphic = loop;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(Graphite.r, Graphite.g, Graphite.b, 0.9f);
            colors.selectedColor = new Color(Graphite.r, Graphite.g, Graphite.b, 0.6f);
            colors.pressedColor = Chalk;
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var text = Txt("Label", (RectTransform)go.transform, label, 26, Graphite, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            go.AddComponent<InkButton>().label = text;
            return button;
        }

        private static InputField InputBox(RectTransform parent, int siblingIndex)
        {
            var go = new GameObject("Username Input", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(siblingIndex);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var element = go.AddComponent<LayoutElement>();
            element.preferredWidth = 300;
            element.preferredHeight = 42;
            var rt = (RectTransform)go.transform;

            var line = Img("Pencil Line", rt, Pencil("ui_line.png"), Graphite);
            line.raycastTarget = false;
            Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(300f, 14f));

            var placeholder = Txt("Placeholder", rt, "your name", 22, new Color(Faded.r, Faded.g, Faded.b, 0.7f), TextAnchor.MiddleCenter);
            Stretch(placeholder.rectTransform, 4f);
            var text = Txt("Text", rt, string.Empty, 22, Chalk, TextAnchor.MiddleCenter);
            text.supportRichText = false;
            Stretch(text.rectTransform, 4f);

            var input = go.AddComponent<InputField>();
            input.targetGraphic = hit;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 20;
            input.lineType = InputField.LineType.SingleLine;
            input.caretColor = Chalk;
            input.selectionColor = new Color(1f, 1f, 1f, 0.25f);
            return input;
        }

        private static Text Txt(string name, Transform parent, string value, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        // ------------------------------------------------------------------ player settings

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Mirror Image";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PencilRoot}/icon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }
    }
}
