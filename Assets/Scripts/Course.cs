using System;

namespace Flickstep
{
    /// <summary>One target hit during a run.</summary>
    [Serializable]
    public struct RoutePoint
    {
        public float time;
        public int order;
        public ShotGrade grade;
    }

    /// <summary>The sections of the level, by the order of their first enemy.</summary>
    public static class Course
    {
        /// <summary>One step past the last enemy.</summary>
        public const int FinishOrder = 250;
        public const int ShortcutCount = 5;

        public static readonly (int firstOrder, string name)[] Sections =
        {
            (0, "ROOFTOP"), (40, "SERVER STACKS"), (70, "SKYBRIDGE"), (100, "STORM GAP"),
            (140, "CONTROL DECK"), (170, "RELAY TOWERS"), (200, "MAIN STAGE")
        };

        /// <summary>0 at the start and 1 at the finish. Skipped enemies still count, so a shortcut shows as a jump.</summary>
        public static float Progress(int order) => order / (float)FinishOrder;

        /// <summary>The main route uses the tens.</summary>
        public static bool IsShortcut(int order) => order % 10 != 0;

        public static string SectionOf(int order)
        {
            // A shortcut belongs to the enemies it skips.
            if (IsShortcut(order)) order += 5;
            string name = Sections[0].name;
            foreach (var section in Sections)
                if (order >= section.firstOrder) name = section.name;
            return name;
        }
    }
}
