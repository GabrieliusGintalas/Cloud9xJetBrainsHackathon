using System.Collections.Generic;

namespace Flickstep
{
    /// <summary>What every shot of a run did. Perfect, clean and hit are for targets, the other two for enemies. The rest missed.</summary>
    public readonly struct ShotCounts
    {
        public readonly int all, headshots, bodyHits, perfect, clean, hit;

        public ShotCounts(int all, int headshots, int bodyHits, List<RoutePoint> route)
        {
            this.all = all;
            this.headshots = headshots;
            this.bodyHits = bodyHits;
            perfect = clean = hit = 0;
            foreach (RoutePoint point in route)
            {
                if (point.grade == ShotGrade.Perfect) perfect++;
                else if (point.grade == ShotGrade.Clean) clean++;
                else hit++;
            }
        }

        public override string ToString() =>
            $"{all} SHOTS   {headshots} HEAD   {bodyHits} BODY   {perfect} PERFECT   {clean} CLEAN   {hit} HIT";
    }
}
