using UnityEngine;

namespace Flickstep
{
    public static class TimeFormat
    {
        public static int ToCentiseconds(float seconds) => Mathf.FloorToInt(seconds * 100f);

        public static string Format(float seconds)
        {
            int centiseconds = ToCentiseconds(seconds);
            return $"{centiseconds / 6000}:{centiseconds / 100 % 60:00}.{centiseconds % 100:00}";
        }
    }
}
