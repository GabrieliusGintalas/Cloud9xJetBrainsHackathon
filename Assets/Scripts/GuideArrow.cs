using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>A small red arrow at the edge of the view, pointing to what comes next. Hidden while there is something to shoot in view.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class GuideArrow : MaskableGraphic
    {
        /// <summary>Distance from the edges of the screen.</summary>
        const float Margin = 120f;
        /// <summary>Something right at the border does not count as in view yet.</summary>
        const float Border = 0.04f;

        public RunManager run;
        public Camera view;

        /// <summary>Not the same as "enabled", which would also stop the updates.</summary>
        public bool IsShowing { get; private set; }

        void LateUpdate()
        {
            Vector3 goal = Vector3.zero;
            bool wanted = !run.IsMenuOpen && run.State is RunManager.RunState.Ready or RunManager.RunState.Running
                && run.TryGetNext(out goal) && !IsInView(goal) && !SeesAnything();
            canvasRenderer.SetAlpha(wanted ? 0.75f + 0.25f * Mathf.Sin(Time.time * 9f) : 0f);
            IsShowing = wanted;
            if (!wanted) return;

            Vector3 local = view.transform.InverseTransformPoint(goal);
            var direction = new Vector2(local.x, local.y);
            // Behind the player, only left or right makes sense.
            if (local.z < 0f) direction = new Vector2(local.x < 0f ? -1f : 1f, 0f);
            direction.Normalize();
            // Anchored to the edge, so it stays put when the window changes size.
            rectTransform.anchorMin = rectTransform.anchorMax = Vector2.one * 0.5f + direction * 0.5f;
            rectTransform.anchoredPosition = -direction * Margin;
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        bool SeesAnything()
        {
            foreach (Enemy enemy in run.Enemies)
                if (enemy.IsStanding && IsInView(enemy.head.position) && !IsBlocked(enemy)) return true;
            return false;
        }

        bool IsBlocked(Enemy enemy) =>
            Physics.Linecast(view.transform.position, enemy.head.position, out RaycastHit hit) && !hit.transform.IsChildOf(enemy.transform);

        bool IsInView(Vector3 point)
        {
            Vector3 at = view.WorldToViewportPoint(point);
            return at.z > 0f && at.x is > Border and < 1f - Border && at.y is > Border and < 1f - Border;
        }

        /// <summary>Two chevrons, pointing right.</summary>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Chevron(-20f);
            Chevron(8f);

            void Chevron(float x)
            {
                const float half = 24f, depth = 20f, width = 15f;
                int start = mesh.currentVertCount;
                Add(x, half);
                Add(x + width, half);
                Add(x + depth, 0f);
                Add(x + depth + width, 0f);
                Add(x, -half);
                Add(x + width, -half);
                Quad(0, 1, 3, 2);
                Quad(2, 3, 5, 4);

                void Add(float px, float py) => mesh.AddVert(new Vector3(px, py), color, Vector4.zero);
                void Quad(int a, int b, int c, int d)
                {
                    mesh.AddTriangle(start + a, start + b, start + c);
                    mesh.AddTriangle(start + a, start + c, start + d);
                }
            }
        }
    }
}
