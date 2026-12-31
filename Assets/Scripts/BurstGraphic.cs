using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>A comic-book explosion behind the headshot text: a jagged flash with splinters flying off. Different every time.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BurstGraphic : MaskableGraphic
    {
        const int Spikes = 15;
        const int Splinters = 14;
        const float Duration = 0.5f;
        const float GrowTime = 0.09f;

        [Tooltip("The edge of the flash and the splinters. The normal color fills the middle.")]
        public Color edgeColor = Color.red;

        readonly float[] reach = new float[Spikes], angles = new float[Splinters], speeds = new float[Splinters];
        float age = Duration;

        public bool IsPlaying => age < Duration;

        public void Play()
        {
            for (int i = 0; i < Spikes; i++) reach[i] = Random.Range(0.72f, 1.15f);
            for (int i = 0; i < Splinters; i++)
            {
                angles[i] = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / Splinters;
                speeds[i] = Random.Range(0.75f, 1.25f);
            }
            age = 0f;
            SetVerticesDirty();
        }

        public void Stop()
        {
            age = Duration;
            SetVerticesDirty();
        }

        void Update()
        {
            if (!IsPlaying) return;
            age += Time.deltaTime;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!IsPlaying) return;
            Vector2 size = rectTransform.rect.size / 2f;
            float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / GrowTime), 2f);
            float life = age / Duration;
            float alpha = Mathf.Clamp01((1f - life) * 2.2f);
            float scale = Mathf.Lerp(0.35f, 1f, grow) + life * 0.12f;

            float fly = 1f - Mathf.Pow(1f - life, 3f);
            for (int i = 0; i < Splinters; i++)
            {
                var direction = new Vector2(Mathf.Cos(angles[i]), Mathf.Sin(angles[i]));
                Vector2 tail = direction * size * (0.7f + 0.85f * fly * speeds[i]);
                float length = 46f * (1f - life), width = 9f * (1f - life);
                Vector2 side = new Vector2(-direction.y, direction.x) * width;
                Triangle(tail + side, tail - side, tail + direction * length, i % 3 == 0 ? color : edgeColor);
            }
            Star(scale, edgeColor);
            Star(scale * 0.8f, color);

            void Star(float starScale, Color starColor)
            {
                for (int i = 0; i < Spikes; i++)
                {
                    Vector2 left = Point(i - 0.5f, 0.62f), tip = Point(i, reach[i]), right = Point(i + 0.5f, 0.62f);
                    Triangle(left, tip, right, starColor);
                    Triangle(Vector2.zero, left, right, starColor);
                }
                Vector2 Point(float step, float distance)
                {
                    float angle = step * Mathf.PI * 2f / Spikes;
                    return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size * (distance * starScale);
                }
            }

            void Triangle(Vector2 a, Vector2 b, Vector2 c, Color shade)
            {
                shade.a *= alpha;
                int start = mesh.currentVertCount;
                mesh.AddVert(a, shade, Vector4.zero);
                mesh.AddVert(b, shade, Vector4.zero);
                mesh.AddVert(c, shade, Vector4.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }
    }
}
