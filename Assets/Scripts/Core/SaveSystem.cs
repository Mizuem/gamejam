using System;
using System.Collections.Generic;
using UnityEngine;

namespace UIGame
{
    [Serializable]
    public class SaveData
    {
        public int levelIndex;
        public float timerRemaining;
        public int playerX;
        public int playerY;
        public List<int> collectedKeys = new List<int>();
        public bool isWhiteWorld = true; // true = real world (name kept from the web version)
    }

    /// <summary>PlayerPrefs storage, standing in for localStorage (save keys kept from the web version).</summary>
    public static class SaveSystem
    {
        private const string SaveKey = "ui_project_save_v2";
        private const string UsernameKey = "ui_project_username_v1";
        private const string SoundKey = "mirror_image_sound";
        private const string HintsKey = "mirror_image_reflection_hints";

        public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

        public static void Save(SaveData data)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static SaveData Load()
        {
            if (!HasSave) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                if (data == null || data.levelIndex < 0 || data.levelIndex >= Levels.All.Length) return null;
                return data;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        /// <summary>Null when no name has been stored yet.</summary>
        public static string Username => PlayerPrefs.HasKey(UsernameKey) ? PlayerPrefs.GetString(UsernameKey) : null;

        public static void SetUsername(string name)
        {
            PlayerPrefs.SetString(UsernameKey, name);
            PlayerPrefs.Save();
        }

        public static void ClearUsername()
        {
            PlayerPrefs.DeleteKey(UsernameKey);
            PlayerPrefs.Save();
        }

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
            set { PlayerPrefs.SetInt(SoundKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Faint outlines of the other world's walls.</summary>
        public static bool HintsOn
        {
            get => PlayerPrefs.GetInt(HintsKey, 1) == 1;
            set { PlayerPrefs.SetInt(HintsKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void ResetAll()
        {
            ClearSave();
            ClearUsername();
            PlayerPrefs.DeleteKey(SoundKey);
            PlayerPrefs.DeleteKey(HintsKey);
            PlayerPrefs.Save();
        }
    }
}
