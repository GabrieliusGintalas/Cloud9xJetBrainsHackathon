using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>One run as the chart shows it.</summary>
    public class ChartRun
    {
        public string name = "";
        public List<RoutePoint> route = new();
        /// <summary>Headshots and body hits, in the order they happened.</summary>
        public List<ShotSample> enemyHits = new();
        public ShotCounts counts;

        public ChartRun() { }

        /// <param name="shots">Every shot of the run, or null if they were not kept.</param>
        public ChartRun(string name, List<RoutePoint> route, ShotCounts counts, List<ShotSample> shots)
        {
            this.name = name;
            this.route = route;
            this.counts = counts;
            if (shots != null) enemyHits = shots.FindAll(shot => shot.hit && shot.kind is HitKind.Head or HitKind.Body);
        }

        public float End => route.Count == 0 ? 0f : route[^1].time;
        public string Summary => route.Count == 0 ? "" : $"{name}:  {counts}";

        /// <summary>How far through the level the line is at a time, from 0 to 1.</summary>
        public float ProgressAt(float time)
        {
            float fromTime = 0f, from = 0f;
            foreach (RoutePoint point in route)
            {
                float to = Course.Progress(point.order);
                if (time <= point.time) return Mathf.Lerp(from, to, Mathf.InverseLerp(fromTime, point.time, time));
                fromTime = point.time;
                from = to;
            }
            return from;
        }
    }

    /// <summary>
    /// Time across, progress through the level up. Every dot is a target hit, colored by its grade.
    /// Diamonds above the line are headshots and squares below it are body hits.
    /// A second run can be laid underneath.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RunChart : MaskableGraphic
    {
        const float DotRadius = 7f, MarkRadius = 6.5f, MarkOffset = 15f, RingWidth = 2.5f, LineWidth = 3f, GridWidth = 1.5f;
        const float HoverDistance = 26f;
        const float OtherSize = 0.75f;

        [Tooltip("In the same order as ShotGrade.")]
        public Color[] gradeColors;
        public Color headshotColor = Color.yellow, bodyColor = Color.magenta;
        public Color lineColor = Color.white, otherLineColor = Color.gray, gridColor = Color.gray, surfaceColor = Color.black;
        [Tooltip("One per section, bottom to top.")]
        public Text[] sectionLabels;
        public Text[] timeLabels;
        [Tooltip("Which line is whose.")]
        public Text lineName, otherLineName;
        [Tooltip("Describes the dot under the mouse, or counts the shots.")]
        public Text readout;

        ChartRun run = new(), other = new();
        string summary;
        float maxTime = 1f, timeStep = 1f;

        /// <param name="otherRun">Null to show one run on its own.</param>
        public void Show(ChartRun shown, ChartRun otherRun = null)
        {
            run = shown;
            other = otherRun ?? new ChartRun();
            summary = run.Summary;
            if (other.route.Count > 0) summary += "\n" + other.Summary;
            readout.text = summary;

            float longest = Mathf.Max(run.End, other.End, 1f);
            timeStep = StepFor(longest, timeLabels.Length - 1);
            maxTime = Mathf.Max(longest, timeStep);
            PlaceLabels();
            SetVerticesDirty();
        }

        static float StepFor(float longest, int most)
        {
            foreach (float step in new[] { 1f, 2f, 5f, 10f, 15f, 30f, 60f, 120f, 300f })
                if (longest / step <= most) return step;
            return longest / most;
        }

        Vector2 ToChart(RoutePoint point) => At(point.time, Course.Progress(Mathf.Min(point.order, Course.FinishOrder)));

        /// <summary>Beside the line, because a target is often hit so soon after the headshot that its dot would cover the mark.</summary>
        Vector2 ToChart(ChartRun from, ShotSample shot, float size)
        {
            Vector2 side = new Vector2(-1f, 1f).normalized * (MarkOffset * size);
            return At(shot.time, from.ProgressAt(shot.time)) + (shot.kind == HitKind.Head ? side : -side);
        }

        Vector2 At(float time, float progress)
        {
            Rect rect = rectTransform.rect;
            return new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, time / maxTime), Mathf.Lerp(rect.yMin, rect.yMax, progress));
        }

        void PlaceLabels()
        {
            for (int i = 0; i < sectionLabels.Length; i++)
            {
                float from = Course.Progress(Course.Sections[i].firstOrder);
                float to = i + 1 < Course.Sections.Length ? Course.Progress(Course.Sections[i + 1].firstOrder) : 1f;
                sectionLabels[i].rectTransform.localPosition = At(0f, (from + to) / 2f) + Vector2.left * 12f;
            }
            for (int i = 0; i < timeLabels.Length; i++)
            {
                float time = i * timeStep;
                timeLabels[i].gameObject.SetActive(time <= maxTime + 0.01f);
                timeLabels[i].text = $"{time:0}s";
                timeLabels[i].rectTransform.localPosition = At(time, 0f) + Vector2.down * 10f;
            }
            // Two names are only needed when two runs share the chart.
            lineName.gameObject.SetActive(other.route.Count > 0);
            otherLineName.gameObject.SetActive(other.route.Count > 0);
            lineName.text = run.name;
            otherLineName.text = other.name;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, mouse.position.ReadValue(), canvas.worldCamera, out Vector2 at)) return;
            string found = null;
            float nearest = HoverDistance;
            Find(other);
            Find(run);
            readout.text = found ?? summary;

            void Find(ChartRun from)
            {
                foreach (ShotSample shot in from.enemyHits)
                    Check(from, ToChart(from, shot, from == run ? 1f : OtherSize), shot.time, shot.kind == HitKind.Head ? "HEADSHOT" : "BODY HIT", shot.order);
                foreach (RoutePoint point in from.route)
                    Check(from, ToChart(point), point.time, point.grade.ToString().ToUpperInvariant(), point.order);
            }

            void Check(ChartRun from, Vector2 mark, float time, string what, int order)
            {
                float distance = Vector2.Distance(at, mark);
                if (distance > nearest) return;
                nearest = distance;
                found = $"{from.name}:  {time:0.00}s   {what}   {(order >= Course.FinishOrder ? "FINISH" : Course.SectionOf(order))}";
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var section in Course.Sections) Line(mesh, At(0f, Course.Progress(section.firstOrder)), At(maxTime, Course.Progress(section.firstOrder)), GridWidth, gridColor);
            Line(mesh, At(0f, 1f), At(maxTime, 1f), GridWidth, gridColor);
            Draw(mesh, other, otherLineColor, OtherSize);
            Draw(mesh, run, lineColor, 1f);
        }

        void Draw(VertexHelper mesh, ChartRun shown, Color line, float size)
        {
            Vector2 from = At(0f, 0f);
            foreach (RoutePoint point in shown.route)
            {
                Vector2 to = ToChart(point);
                Line(mesh, from, to, LineWidth * size, line);
                from = to;
            }
            foreach (ShotSample shot in shown.enemyHits)
            {
                bool head = shot.kind == HitKind.Head;
                Vector2 at = ToChart(shown, shot, size);
                // Four corners: standing on one for a headshot, lying flat for a body hit.
                float turn = head ? 0f : Mathf.PI / 4f;
                Dot(mesh, at, (MarkRadius + RingWidth) * size, 4, surfaceColor, turn);
                Dot(mesh, at, MarkRadius * size, 4, head ? headshotColor : bodyColor, turn);
            }
            foreach (RoutePoint point in shown.route)
            {
                float radius = DotRadius * size;
                Dot(mesh, ToChart(point), radius + RingWidth, 16, surfaceColor);
                Dot(mesh, ToChart(point), radius, 16, gradeColors[(int)point.grade]);
            }
        }

        static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 side = Vector2.Perpendicular((to - from).normalized) * (width / 2f);
            int start = mesh.currentVertCount;
            mesh.AddVert(from - side, color, Vector4.zero);
            mesh.AddVert(from + side, color, Vector4.zero);
            mesh.AddVert(to + side, color, Vector4.zero);
            mesh.AddVert(to - side, color, Vector4.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        static void Dot(VertexHelper mesh, Vector2 center, float radius, int sides, Color color, float turn = 0f)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < sides; i++)
            {
                float angle = turn + 2f * Mathf.PI * i / sides;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector4.zero);
            }
            for (int i = 2; i < sides; i++) mesh.AddTriangle(start, start + i, start + i - 1);
        }
    }
}
