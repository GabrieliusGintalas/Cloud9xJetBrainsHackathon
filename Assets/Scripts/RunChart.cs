using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>
    /// Time across, progress through the level up. Every dot is a target hit, colored by its grade.
    /// Shortcuts are diamonds, and show as a jump in the line. A second run can be laid underneath.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RunChart : MaskableGraphic
    {
        const float DotRadius = 7f, RingWidth = 2.5f, LineWidth = 3f, GridWidth = 1.5f;
        const float HoverDistance = 26f;

        [Tooltip("In the same order as ShotGrade.")]
        public Color[] gradeColors;
        public Color lineColor = Color.white, otherLineColor = Color.gray, gridColor = Color.gray, surfaceColor = Color.black;
        [Tooltip("One per section, bottom to top.")]
        public Text[] sectionLabels;
        public Text[] timeLabels;
        [Tooltip("Which line is whose.")]
        public Text lineName, otherLineName;
        [Tooltip("Describes the dot under the mouse, or the shortcuts taken.")]
        public Text readout;

        List<RoutePoint> route = new(), other = new();
        string routeName, otherName, summary;
        float maxTime = 1f, timeStep = 1f;

        /// <param name="otherRoute">Null to show one run on its own.</param>
        public void Show(string name, List<RoutePoint> points, string nameOfOther = null, List<RoutePoint> otherRoute = null)
        {
            route = points ?? new List<RoutePoint>();
            other = otherRoute ?? new List<RoutePoint>();
            routeName = name;
            otherName = nameOfOther;
            summary = Summary(routeName, route);
            if (other.Count > 0) summary += "\n" + Summary(otherName, other);
            readout.text = summary;

            float longest = Mathf.Max(EndOf(route), EndOf(other), 1f);
            timeStep = StepFor(longest, timeLabels.Length - 1);
            maxTime = Mathf.Max(longest, timeStep);
            PlaceLabels();
            SetVerticesDirty();
        }

        static float EndOf(List<RoutePoint> points) => points.Count == 0 ? 0f : points[^1].time;

        static float StepFor(float longest, int most)
        {
            foreach (float step in new[] { 1f, 2f, 5f, 10f, 15f, 30f, 60f, 120f, 300f })
                if (longest / step <= most) return step;
            return longest / most;
        }

        static string Summary(string name, List<RoutePoint> points)
        {
            if (points.Count == 0) return "";
            string[] taken = points.Where(p => Course.IsShortcut(p.order) && p.order < Course.FinishOrder).Select(p => Course.SectionOf(p.order)).ToArray();
            if (taken.Length == 0) return $"{name}:  NO SHORTCUTS";
            return taken.Length == Course.ShortcutCount ? $"{name}:  ALL {taken.Length} SHORTCUTS" : $"{name}:  CUT  {string.Join(", ", taken)}";
        }

        Vector2 ToChart(RoutePoint point) => At(point.time, Course.Progress(Mathf.Min(point.order, Course.FinishOrder)));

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
            lineName.gameObject.SetActive(other.Count > 0);
            otherLineName.gameObject.SetActive(other.Count > 0);
            lineName.text = routeName;
            otherLineName.text = otherName;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, mouse.position.ReadValue(), canvas.worldCamera, out Vector2 at)) return;
            string found = null;
            float nearest = HoverDistance;
            Find(other, otherName);
            Find(route, routeName);
            readout.text = found ?? summary;

            void Find(List<RoutePoint> points, string name)
            {
                foreach (RoutePoint point in points)
                {
                    float distance = Vector2.Distance(at, ToChart(point));
                    if (distance > nearest) continue;
                    nearest = distance;
                    string place = point.order >= Course.FinishOrder ? "FINISH" : Course.SectionOf(point.order);
                    bool shortcut = Course.IsShortcut(point.order) && point.order < Course.FinishOrder;
                    found = $"{name}:  {point.time:0.00}s   {point.grade.ToString().ToUpperInvariant()}   {place}{(shortcut ? "   SHORTCUT" : "")}";
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var section in Course.Sections) Line(mesh, At(0f, Course.Progress(section.firstOrder)), At(maxTime, Course.Progress(section.firstOrder)), GridWidth, gridColor);
            Line(mesh, At(0f, 1f), At(maxTime, 1f), GridWidth, gridColor);
            Draw(mesh, other, otherLineColor, 0.75f);
            Draw(mesh, route, lineColor, 1f);
        }

        void Draw(VertexHelper mesh, List<RoutePoint> points, Color line, float size)
        {
            Vector2 from = At(0f, 0f);
            foreach (RoutePoint point in points)
            {
                Vector2 to = ToChart(point);
                Line(mesh, from, to, LineWidth * size, line);
                from = to;
            }
            foreach (RoutePoint point in points)
            {
                bool shortcut = Course.IsShortcut(point.order) && point.order < Course.FinishOrder;
                float radius = (shortcut ? DotRadius * 1.6f : DotRadius) * size;
                Dot(mesh, ToChart(point), radius + RingWidth, shortcut ? 4 : 16, surfaceColor);
                Dot(mesh, ToChart(point), radius, shortcut ? 4 : 16, gradeColors[(int)point.grade]);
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

        static void Dot(VertexHelper mesh, Vector2 center, float radius, int sides, Color color)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector4.zero);
            }
            for (int i = 2; i < sides; i++) mesh.AddTriangle(start, start + i, start + i - 1);
        }
    }
}
