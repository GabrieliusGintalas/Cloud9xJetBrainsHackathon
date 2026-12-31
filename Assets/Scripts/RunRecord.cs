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
        public float yaw;
    }

    /// <summary>A finished run: its time, and the samples that replay it as a ghost.</summary>
    [Serializable]
    public class RunRecord
    {
        public float time;
        public List<GhostSample> samples = new();

        public static RunRecord LoadBest()
        {
            var record = SaveFile.Load<RunRecord>(SaveFile.BestRunName);
            return record != null && record.time > 0f && record.samples.Count > 0 ? record : null;
        }

        public void SaveBest() => SaveFile.Save(SaveFile.BestRunName, this);
    }
}
