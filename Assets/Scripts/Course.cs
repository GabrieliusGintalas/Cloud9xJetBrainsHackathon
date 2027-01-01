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
        public const int FinishOrder = 210;

        public static readonly (int firstOrder, string name)[] Sections =
        {
            (0, "ROOFTOP"), (30, "SERVER STACKS"), (50, "SKYBRIDGE"), (70, "STORM GAP"),
            (100, "CONTROL DECK"), (120, "RELAY TOWERS"), (140, "SIGNAL YARD"), (170, "MAIN STAGE")
        };

        /// <summary>0 at the start and 1 at the finish.</summary>
        public static float Progress(int order) => order / (float)FinishOrder;

        public static string SectionOf(int order)
        {
            string name = Sections[0].name;
            foreach (var section in Sections)
                if (order >= section.firstOrder) name = section.name;
            return name;
        }
    }
}
