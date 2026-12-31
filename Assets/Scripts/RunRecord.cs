using System;
using System.Collections.Generic;
using UnityEngine;

namespace Flickstep
{
    [Serializable]
    public struct GhostSample
    {
        public float time;
        public Vector3 eye;
        public float yaw, pitch;
    }

    /// <summary>One shot and what it did, so a run can be played back exactly.</summary>
    [Serializable]
    public struct ShotSample
    {
        public float time, yaw, pitch;
        /// <summary>False for a miss. The rest is only set for a hit.</summary>
        public bool hit;
        public HitKind kind;
        public int order;
        public float miss;
    }

    /// <summary>A finished run: its time, and everything needed to replay it.</summary>
    [Serializable]
    public class RunRecord
    {
        /// <summary>Empty until the player has saved a name.</summary>
        public string name = "";
        public float time;
        public List<GhostSample> samples = new();
        public List<ShotSample> shots = new();

        public static RunRecord LoadBest() => Load(SaveFile.BestRunName);

        public void SaveBest() => SaveFile.Save(SaveFile.BestRunName, this);

        /// <summary>The run behind a leaderboard entry, or null if it was not kept.</summary>
        public static RunRecord LoadFor(LeaderboardEntry entry) => string.IsNullOrEmpty(entry.id) ? null : Load(SaveFile.RunName(entry.id));

        public void SaveFor(LeaderboardEntry entry) => SaveFile.Save(SaveFile.RunName(entry.id), this);

        static RunRecord Load(string file)
        {
            var record = SaveFile.Load<RunRecord>(file);
            return record != null && record.time > 0f && record.samples.Count > 0 ? record : null;
        }
    }
}
