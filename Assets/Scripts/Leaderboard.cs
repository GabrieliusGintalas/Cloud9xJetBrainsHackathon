using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Flickstep
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string name;
        public float time;
        public int shots;
    }

    /// <summary>The fastest saved runs, kept on this machine.</summary>
    [Serializable]
    public class Leaderboard
    {
        public const int Size = 10;

        public List<LeaderboardEntry> entries = new();

        /// <summary>Returns the zero-based rank, or -1 if the time did not make the board.</summary>
        public int Add(LeaderboardEntry entry)
        {
            // Ties go below, so the first player to set a time keeps the higher rank.
            int rank = entries.FindIndex(other => entry.time < other.time);
            if (rank < 0) rank = entries.Count;
            if (rank >= Size) return -1;
            entries.Insert(rank, entry);
            if (entries.Count > Size) entries.RemoveRange(Size, entries.Count - Size);
            return rank;
        }

        public static Leaderboard Load() => SaveFile.Load<Leaderboard>(SaveFile.LeaderboardName) ?? new Leaderboard();

        public void Save() => SaveFile.Save(SaveFile.LeaderboardName, this);
    }

    public static class SaveFile
    {
        // The level version is part of the name, so times and ghosts from an older layout are never raced.
        // Raise it whenever the route changes.
        const int LevelVersion = 2;

        public static readonly string BestRunName = $"best-run-v{LevelVersion}.json";
        public static readonly string LeaderboardName = $"leaderboard-v{LevelVersion}.json";

        /// <summary>Set before the scene loads to keep tests away from real scores.</summary>
        public static string FolderOverride;

        static string PathTo(string name) => Path.Combine(FolderOverride ?? Application.persistentDataPath, name);

        /// <summary>Null if the file is missing or unreadable.</summary>
        public static T Load<T>(string name) where T : class
        {
            string path = PathTo(name);
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read {name}, starting without it: {e.Message}");
                return null;
            }
        }

        public static void Save<T>(string name, T data)
        {
            try
            {
                File.WriteAllText(PathTo(name), JsonUtility.ToJson(data));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save {name}: {e.Message}");
            }
        }
    }
}
