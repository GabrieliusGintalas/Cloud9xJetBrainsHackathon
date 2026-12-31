using System;
using System.Collections.Generic;
using System.IO;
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

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "best-run.json");

        /// <summary>Null if there is no usable saved run.</summary>
        public static RunRecord Load(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var record = JsonUtility.FromJson<RunRecord>(File.ReadAllText(path));
                return record != null && record.time > 0f && record.samples.Count > 0 ? record : null;
            }
            catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not read the best run, starting without one: {e.Message}");
                return null;
            }
        }

        public void Save(string path)
        {
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(this));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not save the best run: {e.Message}");
            }
        }
    }
}
