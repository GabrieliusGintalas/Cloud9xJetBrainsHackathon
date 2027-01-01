using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Flickstep
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string name;
        [Tooltip("Names the file with the full run, for racing its ghost.")]
        public string id;
        public float time;
        public int shots, headshots, bodyHits;
        public List<RoutePoint> route = new();

        public ShotCounts Counts => new(shots, headshots, bodyHits, route);

        /// <summary>Runs saved before head and body shots were counted still have every shot in their recording.</summary>
        public void CountFrom(RunRecord record)
        {
            if (headshots + bodyHits > 0) return;
            headshots = record.shots.Count(shot => shot.hit && shot.kind == HitKind.Head);
            bodyHits = record.shots.Count(shot => shot.hit && shot.kind == HitKind.Body);
        }
    }

    /// <summary>The fastest saved runs, kept on this machine.</summary>
    [Serializable]
    public class Leaderboard
    {
        public const int Size = 100;

        public List<LeaderboardEntry> entries = new();

        /// <summary>The zero-based rank a time would get, or -1 if it would not make the board.</summary>
        public int RankFor(float time)
        {
            // Ties go below, so the first player to set a time keeps the higher rank.
            int rank = entries.FindIndex(other => time < other.time);
            if (rank < 0) rank = entries.Count;
            return rank < Size ? rank : -1;
        }

        /// <summary>Adds a run. Returns the zero-based rank, or -1 if the time did not make the board.</summary>
        public int Add(LeaderboardEntry entry)
        {
            int rank = RankFor(entry.time);
            if (rank < 0) return -1;
            entries.Insert(rank, entry);
            while (entries.Count > Size)
            {
                // Nobody can race a run that has left the board.
                if (!string.IsNullOrEmpty(entries[^1].id)) SaveFile.Delete(SaveFile.RunName(entries[^1].id));
                entries.RemoveAt(entries.Count - 1);
            }
            return rank;
        }

        public static Leaderboard Load() => SaveFile.Load<Leaderboard>(SaveFile.LeaderboardName) ?? new Leaderboard();

        public void Save() => SaveFile.Save(SaveFile.LeaderboardName, this);
    }

    public static class SaveFile
    {
        // The level version is part of the name, so times and ghosts from an older layout are never raced.
        // Raise it whenever the route changes.
        const int LevelVersion = 11;

        public static readonly string BestRunName = $"best-run-v{LevelVersion}.json";
        public static readonly string LeaderboardName = $"leaderboard-v{LevelVersion}.json";

        public static string RunName(string id) => $"run-v{LevelVersion}-{id}.json";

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

        public static void Delete(string name)
        {
            try
            {
                File.Delete(PathTo(name));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not delete {name}: {e.Message}");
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
