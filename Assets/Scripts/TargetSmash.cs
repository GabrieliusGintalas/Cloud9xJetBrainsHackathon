using UnityEngine;

namespace Flickstep
{
    /// <summary>
    /// Breaks a bullseye along cracks that start where the bullet landed. The pieces fly away from that point.
    /// The pieces are solid. One mesh holds every piece and is reused, so smashing a target creates no garbage.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TargetSmash : MonoBehaviour
    {
        const int Cracks = 13;
        const int Bands = 3;
        const int Pieces = Cracks * Bands;
        const int Corners = 8;
        /// <summary>In radii.</summary>
        const float Thickness = 0.16f;
        const float Gravity = 9f;

        /// <summary>Corners 0 to 3 are the front of a piece, 4 to 7 the back.</summary>
        static readonly int[] Sides =
        {
            0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6,
            0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0
        };

        struct Piece
        {
            public Vector3 center, velocity, spinAxis;
            public float spin, life;
        }

        readonly Piece[] pieces = new Piece[Pieces];
        readonly Vector3[] corners = new Vector3[Pieces * Corners];
        readonly Vector3[] vertices = new Vector3[Pieces * Corners];
        readonly Vector2[] uvs = new Vector2[Pieces * Corners];
        readonly Vector2[,] cuts = new Vector2[Cracks, Bands + 1];

        Mesh mesh;
        MeshRenderer view;
        float age;

        public bool IsPlaying => view != null && view.enabled;

        void Awake()
        {
            view = GetComponent<MeshRenderer>();
            view.enabled = false;

            var triangles = new int[Pieces * Sides.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i / Sides.Length * Corners + Sides[i % Sides.Length];
            mesh = new Mesh { name = "Target Smash" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() => Destroy(mesh);

        public void Stop() => view.enabled = false;

        /// <param name="target">Faces away from the viewer, along its forward axis.</param>
        /// <param name="radius">World-space radius of the disc.</param>
        /// <param name="minPush">Speed along the shot. Negative throws the pieces back at the player.</param>
        public void Play(Transform target, float radius, Ray shot, Material material, float minPush, float maxPush)
        {
            view.sharedMaterial = material;
            view.enabled = true;
            age = 0f;

            Vector3 origin = target.position, right = target.right, up = target.up;
            new Plane(target.forward, origin).Raycast(shot, out float distance);
            Vector3 impact3D = shot.GetPoint(distance) - origin;
            var impact = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(impact3D, right), Vector3.Dot(impact3D, up)) / radius, 0.92f);
            CutFrom(impact);

            // Bigger targets throw bigger pieces, and have to throw them harder to look the same.
            float power = Mathf.Sqrt(radius / 0.34f);
            for (int i = 0; i < Pieces; i++)
            {
                int crack = i / Bands, band = i % Bands, next = (crack + 1) % Cracks;
                int v = i * Corners;
                uvs[v] = cuts[crack, band];
                uvs[v + 1] = cuts[crack, band + 1];
                uvs[v + 2] = cuts[next, band + 1];
                uvs[v + 3] = cuts[next, band];
                Vector2 middle = (uvs[v] + uvs[v + 1] + uvs[v + 2] + uvs[v + 3]) / 4f;
                Vector3 half = target.forward * (radius * Thickness / 2f);
                for (int c = 0; c < 4; c++)
                {
                    uvs[v + c + 4] = uvs[v + c];
                    corners[v + c] = ToWorld(uvs[v + c] - middle) - half;
                    corners[v + c + 4] = corners[v + c] + half * 2f;
                }

                Vector2 away = middle - impact;
                // The closer to the bullet, the harder the piece is thrown.
                float outward = Mathf.Lerp(7f, 3.5f, away.magnitude) * Random.Range(0.75f, 1.25f);
                pieces[i] = new Piece
                {
                    center = origin + ToWorld(middle),
                    velocity = (ToWorld(away.normalized) / radius * outward + shot.direction * Random.Range(minPush, maxPush) + Vector3.up * Random.Range(0f, 1.5f)) * power,
                    spinAxis = Random.onUnitSphere,
                    spin = Random.Range(300f, 1000f),
                    life = Random.Range(0.4f, 0.75f)
                };
            }
            mesh.uv = uvs;
            Place();

            Vector3 ToWorld(Vector2 point) => (right * point.x + up * point.y) * radius;
        }

        /// <summary>Uneven cracks from the impact to the rim, each cut into bands of pieces.</summary>
        void CutFrom(Vector2 impact)
        {
            for (int crack = 0; crack < Cracks; crack++)
            {
                float angle = (crack + Random.Range(-0.32f, 0.32f)) / Cracks * 2f * Mathf.PI;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float along = Vector2.Dot(impact, direction);
                float toRim = -along + Mathf.Sqrt(along * along - impact.sqrMagnitude + 1f);
                cuts[crack, 0] = impact;
                cuts[crack, 1] = impact + direction * (toRim * Random.Range(0.22f, 0.42f));
                cuts[crack, 2] = impact + direction * (toRim * Random.Range(0.55f, 0.78f));
                cuts[crack, 3] = impact + direction * toRim;
            }
        }

        void LateUpdate()
        {
            if (!view.enabled) return;
            age += Time.deltaTime;
            Place();
        }

        void Place()
        {
            bool any = false;
            for (int i = 0; i < Pieces; i++)
            {
                Piece piece = pieces[i];
                float t = Mathf.Clamp01(age / piece.life);
                any |= t < 1f;
                Vector3 position = piece.center + piece.velocity * age + Vector3.down * (0.5f * Gravity * age * age);
                Quaternion rotation = Quaternion.AngleAxis(piece.spin * age, piece.spinAxis);
                float size = 1f - t * t * t;
                for (int c = i * Corners; c < (i + 1) * Corners; c++) vertices[c] = position + rotation * corners[c] * size;
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            if (!any) view.enabled = false;
        }
    }
}
