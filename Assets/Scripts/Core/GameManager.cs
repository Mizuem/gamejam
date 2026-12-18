using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UIGame
{
    /// <summary>
    /// Game rules, input and level flow. The rules are the web version's: one cell per step, walls of the
    /// current world plus closed doors block, and you can only step through the mirror where the other
    /// world is free. Everything visual is layered on top of that grid logic.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Scene")]
        public LevelView level;
        public PlayerAvatar player;
        public CameraRig cameraRig;
        public Vfx vfx;
        public PostFx postFx;
        public AudioManager audioManager;
        public Hud hud;
        public SwitchOverlay switchOverlay;

        [Header("Feel")]
        public float repeatDelay = 0.22f;
        public float repeatInterval = 0.1f;

        /// <summary>isLast, seconds spent.</summary>
        public event Action<bool, float> LevelCompleted;
        public event Action TimeUp;

        public bool InSession { get; private set; }
        public bool IsPlaying => InSession && !_paused && !_ended;

        private int _levelIndex;
        private LevelDefinition _def;
        private bool _isReal = true;
        private float _timeLeft;
        private bool _paused = true;
        private bool _ended;
        private bool _switching;
        private readonly List<int> _collected = new List<int>();

        private Vector2Int _heldDirection;
        private float _repeatTimer;

        private void Start()
        {
            LoadLevel(0);
            Pause();
        }

        // ------------------------------------------------------------------ flow (called by the menu)

        public void NewGame()
        {
            SaveSystem.ClearSave();
            LoadLevel(0);
            Begin();
        }

        public bool ContinueFromSave()
        {
            var data = SaveSystem.Load();
            if (data == null) return false;

            LoadLevel(data.levelIndex);
            _timeLeft = Mathf.Max(1f, data.timerRemaining);
            var cell = new Vector2Int(data.playerX, data.playerY);
            if (!Blocked(cell, data.isWhiteWorld)) player.Place(cell);

            foreach (int i in data.collectedKeys.Distinct())
            {
                if (i < 0 || i >= level.Keys.Count) continue;
                _collected.Add(i);
                level.Keys[i].CollectInstantly();
                if (i < level.Doors.Count) level.Doors[i].OpenInstantly();
                hud.SetKey(i, true, false);
            }

            SetWorld(data.isWhiteWorld);
            Begin();
            return true;
        }

        public void RestartLevel()
        {
            LoadLevel(_levelIndex);
            Begin();
        }

        public void NextLevel()
        {
            LoadLevel(Mathf.Min(_levelIndex + 1, Levels.All.Length - 1));
            Begin();
            SaveGame();
        }

        public void Pause() => _paused = true;

        public void Resume() => _paused = false;

        public void SetHints(bool on) => level.SetHints(on);

        private void Begin()
        {
            InSession = true;
            _paused = false;
            _ended = false;
        }

        private void LoadLevel(int index)
        {
            StopAllCoroutines();
            _levelIndex = index;
            _def = Levels.All[index];
            level.Build(_def, index);
            hud.Setup(_def);
            _collected.Clear();
            _timeLeft = _def.timeLimit;
            _switching = false;
            _ended = false;
            switchOverlay.Hide();
            player.Place(_def.start);
            player.FacingLeft = false;
            SetWorld(true);
            level.SetWorldAlpha(1f);
            player.SetAlpha(1f);
        }

        // ------------------------------------------------------------------ loop

        private void Update()
        {
            bool canSwitch = !_ended && CanSwitch();
            hud.indicator.SetCanSwitch(canSwitch);

            if (!IsPlaying)
            {
                postFx.SetDanger(0f);
                return;
            }

            ReadInput();

            _timeLeft -= Time.deltaTime;
            if (hud.SetTime(_timeLeft, _def.timeLimit)) audioManager.Play(Sfx.Tick, 0.7f, 0f);
            postFx.SetDanger(_timeLeft <= 10f ? 1f - _timeLeft / 10f * 0.6f : 0f);
            if (_timeLeft <= 0f) OnTimeUp();
        }

        private void ReadInput()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            bool switchPressed = (kb?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (switchPressed) TrySwitch();

            if ((kb?.rKey.wasPressedThisFrame ?? false) || (pad?.buttonNorth.wasPressedThisFrame ?? false))
            {
                RestartLevel();
                return;
            }

            var dir = HeldDirection(kb, pad);
            if (dir == Vector2Int.zero)
            {
                _heldDirection = Vector2Int.zero;
                return;
            }

            if (dir != _heldDirection)
            {
                _heldDirection = dir;
                _repeatTimer = repeatDelay;
                TryMove(dir);
            }
            else
            {
                _repeatTimer -= Time.deltaTime;
                if (_repeatTimer <= 0f)
                {
                    _repeatTimer = repeatInterval;
                    TryMove(dir);
                }
            }
        }

        private static Vector2Int HeldDirection(Keyboard kb, Gamepad pad)
        {
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) return Vector2Int.left;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) return Vector2Int.right;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) return new Vector2Int(0, -1);
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) return new Vector2Int(0, 1);
            }
            if (pad != null)
            {
                var v = pad.dpad.ReadValue() + pad.leftStick.ReadValue();
                if (v.magnitude > 0.5f)
                {
                    if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) return v.x < 0 ? Vector2Int.left : Vector2Int.right;
                    return v.y > 0 ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
                }
            }
            return Vector2Int.zero;
        }

        // ------------------------------------------------------------------ rules

        private void TryMove(Vector2Int dir)
        {
            if (_switching) return;
            if (dir.x != 0) player.FacingLeft = dir.x < 0;

            var target = player.Cell + dir;
            if (Blocked(target, _isReal))
            {
                player.Bump(dir);
                audioManager.Play(Sfx.Bump, 0.55f);
                vfx.Dust(player.WorldPosition + new Vector3(dir.x * 0.5f, -dir.y * 0.9f, 0f), DustColor, -(Vector2)dir);
                return;
            }

            player.MoveTo(target);
            audioManager.Play(Sfx.Step, 0.5f, 0.12f);
            vfx.Dust(player.FeetPosition, DustColor, dir);

            CollectKeys();
            if (CheckWin()) return;
            SaveGame();
        }

        private bool Blocked(Vector2Int top, bool realWorld)
        {
            if (top.x < 0 || top.x >= GameGrid.Width || top.y < GameGrid.MinPlayerRow || top.y > GameGrid.MaxPlayerRow)
                return true;

            var solid = realWorld ? level.RealSolid : level.MirrorSolid;
            if (solid[top.x, top.y] || solid[top.x, top.y + 1]) return true;

            var rect = GameGrid.PlayerRect(top);
            return level.Doors.Any(d => !d.IsOpen && d.rect.Overlaps(rect));
        }

        private bool CanSwitch() => level.RealSolid != null && !Blocked(player.Cell, !_isReal);

        private void CollectKeys()
        {
            var rect = GameGrid.PlayerRect(player.Cell);
            foreach (var key in level.Keys)
            {
                if (key.Collected || !rect.Contains(key.cell)) continue;

                int i = key.index;
                _collected.Add(i);
                hud.SetKey(i, true);
                audioManager.Play(Sfx.Key);
                vfx.Sparkle(key.transform.position, Palette.KeyColor(i), 18);

                var door = i < level.Doors.Count ? level.Doors[i] : null;
                if (door != null) door.Open(); // stops blocking right away, the shatter plays when the key arrives
                Vector3? target = door != null ? door.transform.position : (Vector3?)null;
                key.Collect(target, () =>
                {
                    if (door == null) return;
                    audioManager.Play(Sfx.Door, 0.8f);
                    vfx.Shards(door.transform.position, Palette.KeyColor(i), 22, 5f);
                    vfx.Sparkle(door.transform.position, Palette.KeyColor(i), 10, 2f);
                    cameraRig.Shake(0.08f, 0.2f);
                });
            }
        }

        private bool CheckWin()
        {
            if (!_isReal || !level.Exit.rect.Overlaps(GameGrid.PlayerRect(player.Cell))) return false;

            _ended = true;
            bool isLast = _levelIndex >= Levels.All.Length - 1;
            float spent = _def.timeLimit - _timeLeft;
            audioManager.Play(Sfx.Win, 0.9f, 0f);
            vfx.Sparkle(level.Exit.transform.position, Palette.ExitGlow, 40, 5f);
            vfx.Sparkle(player.WorldPosition, PlayerColor, 20, 3f);
            postFx.Warp(0.6f);
            StartCoroutine(WinRoutine(isLast, spent));
            return true;
        }

        private IEnumerator WinRoutine(bool isLast, float spent)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                switchOverlay.SetFlash(Mathf.Sin(t * Mathf.PI) * 0.6f, Palette.Chalk);
                yield return null;
            }
            switchOverlay.SetFlash(0f, Palette.Chalk);

            if (isLast) SaveSystem.ClearSave();
            else
            {
                SaveSystem.Save(new SaveData
                {
                    levelIndex = _levelIndex + 1,
                    timerRemaining = Levels.All[_levelIndex + 1].timeLimit,
                    playerX = Levels.All[_levelIndex + 1].start.x,
                    playerY = Levels.All[_levelIndex + 1].start.y,
                });
            }

            InSession = !isLast;
            LevelCompleted?.Invoke(isLast, spent);
        }

        private void OnTimeUp()
        {
            _timeLeft = 0f;
            _ended = true;
            hud.SetTime(0f, _def.timeLimit);
            audioManager.Play(Sfx.Lose, 0.9f, 0f);
            vfx.Shards(player.WorldPosition, PlayerColor, 30, 4f);
            player.SetAlpha(0.25f);
            cameraRig.Shake(0.15f, 0.4f);
            postFx.Warp(1f);
            SaveSystem.ClearSave();
            InSession = false;
            TimeUp?.Invoke();
        }

        // ------------------------------------------------------------------ stepping through the mirror

        private void TrySwitch()
        {
            if (_switching) return;
            if (!CanSwitch())
            {
                audioManager.Play(Sfx.Deny, 0.8f, 0.02f);
                cameraRig.Shake(0.12f, 0.2f); // the web version's 200 ms jitter
                hud.indicator.Refuse();
                postFx.Warp(0.25f);
                return;
            }
            StartCoroutine(SwitchRoutine());
        }

        private IEnumerator SwitchRoutine()
        {
            _switching = true;
            bool toReal = !_isReal;
            var center = player.WorldPosition;
            var otherPaper = toReal ? Palette.LightPaper : Palette.DarkPaper;
            switchOverlay.Center(center);
            audioManager.Play(Sfx.Switch, 0.9f, 0.03f);   // scribble, page flip, the other side opening
            vfx.Shards(center, PlayerColor, 18);
            vfx.Sparkle(center, Palette.MirrorGlow, 12, 4f);
            postFx.Warp(0.8f);

            // the other world's paper is scribbled over this one, starting from the player
            const float coverTime = 0.28f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / coverTime)
            {
                switchOverlay.SetCover(t, 1f, otherPaper);
                player.SetAlpha(1f - t * 0.6f);
                yield return null;
            }
            switchOverlay.SetCover(1f, 1f, otherPaper);

            // swap under the scribble
            SetWorld(toReal);
            cameraRig.Shake(0.1f, 0.18f);

            // ... and rub it out again, from the edges back towards the player
            const float revealTime = 0.34f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / revealTime)
            {
                float e = 1f - Mathf.Pow(1f - t, 2f);
                switchOverlay.SetCover(1f - e, 1f - e * e, otherPaper);
                player.SetAlpha(0.4f + 0.6f * e);
                yield return null;
            }

            switchOverlay.Hide();
            level.SetWorldAlpha(1f);
            player.SetAlpha(1f);
            _switching = false;
            SaveGame();
        }

        private void SetWorld(bool real)
        {
            _isReal = real;
            level.ShowWorld(real, SaveSystem.HintsOn);
            player.SetColor(PlayerColor);
            vfx.SetMotes(real ? Palette.RealMotes : Palette.MirrorMotes);
            cameraRig.GetComponent<Camera>().backgroundColor = real ? Palette.LightPaper : Palette.DarkPaper;
        }

        private Color PlayerColor => _isReal ? Palette.RealPlayer : Palette.MirrorPlayer;
        private Color DustColor => _isReal ? Palette.RealDust : Palette.MirrorDust;

        // ------------------------------------------------------------------ saving

        private void SaveGame()
        {
            if (!InSession || _ended) return;
            SaveSystem.Save(new SaveData
            {
                levelIndex = _levelIndex,
                timerRemaining = _timeLeft,
                playerX = player.Cell.x,
                playerY = player.Cell.y,
                collectedKeys = new List<int>(_collected),
                isWhiteWorld = _isReal,
            });
        }

        private void OnApplicationQuit() => SaveGame();
    }
}
