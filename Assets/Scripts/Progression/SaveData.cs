using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Everything that has to survive between sessions. Kept deliberately small.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int currentStage = 1;
        public int highestStage = 1;
        /// <summary>Index of the last checkpoint reached in <see cref="currentStage"/>, -1 for the stage start.</summary>
        public int checkpointIndex = -1;
        public int endingReached = (int)EndingType.None;
        public float playSeconds;
        /// <summary>Puzzle progress: solved locks, latched gates, open valves, reached checkpoints.</summary>
        public List<string> flags = new List<string>();
        /// <summary>Inscription ids the player has read.</summary>
        public List<string> discovered = new List<string>();

        public bool HasFlag(string id) => !string.IsNullOrEmpty(id) && flags.Contains(id);

        public void SetFlag(string id, bool on)
        {
            if (string.IsNullOrEmpty(id)) return;
            bool has = flags.Contains(id);
            if (on && !has) flags.Add(id);
            else if (!on && has) flags.Remove(id);
        }

        public bool MarkDiscovered(string id)
        {
            if (string.IsNullOrEmpty(id) || discovered.Contains(id)) return false;
            discovered.Add(id);
            return true;
        }
    }

    public static class SaveSystem
    {
        /// <summary>Tests can redirect the save file so they never touch a real player save.</summary>
        public static string OverridePath;

        public static string FilePath => OverridePath ?? Path.Combine(Application.persistentDataPath, "beneath_the_tide_save.json");

        public static bool Exists() => File.Exists(FilePath);

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    if (loaded != null)
                    {
                        loaded.flags ??= new List<string>();
                        loaded.discovered ??= new List<string>();
                        return loaded;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read save file, starting fresh: " + e.Message);
            }
            return new SaveData();
        }

        public static void Write(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not write save file: " + e.Message);
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("Could not delete save file: " + e.Message); }
        }
    }
}
