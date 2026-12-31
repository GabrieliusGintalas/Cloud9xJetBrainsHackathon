using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>Paper thrown up from both lower corners of the screen. Drawn as one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class Confetti : MaskableGraphic
    {
        const float Gravity = 1500f, Drag = 1.1f;

        struct Piece
        {
            public Vector2 position, velocity, size;
            public float angle, spin, flip, flipSpeed;
            public Color32 color;
        }

        readonly List<Piece> pieces = new();

        public int Count => pieces.Count;

        public void Clear()
        {
            pieces.Clear();
            SetVerticesDirty();
        }

        public void Fire(int count, float power, params Color[] colors)
        {
            Rect area = rectTransform.rect;
            for (int i = 0; i < count; i++)
            {
                bool fromLeft = i % 2 == 0;
                float angle = Random.Range(48f, 82f) * Mathf.Deg2Rad;
                float speed = Random.Range(900f, 2300f) * power;
                pieces.Add(new Piece
                {
                    position = new Vector2(fromLeft ? area.xMin : area.xMax, area.yMin),
                    velocity = new Vector2(Mathf.Cos(angle) * (fromLeft ? 1f : -1f), Mathf.Sin(angle)) * speed,
                    size = new Vector2(Random.Range(10f, 20f), Random.Range(16f, 34f)),
                    angle = Random.Range(0f, 360f),
                    spin = Random.Range(-260f, 260f),
                    flip = Random.Range(0f, 6f),
                    flipSpeed = Random.Range(5f, 13f),
                    color = colors[Random.Range(0, colors.Length)]
                });
            }
            SetVerticesDirty();
        }

        void Update()
        {
            if (pieces.Count == 0) return;
            float step = Time.deltaTime, floor = rectTransform.rect.yMin - 50f;
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = pieces[i];
                piece.velocity *= Mathf.Exp(-Drag * step);
                piece.velocity.y -= Gravity * step;
                // Paper flutters down instead of dropping.
                piece.velocity.y = Mathf.Max(piece.velocity.y, -520f);
                piece.position += piece.velocity * step;
                piece.angle += piece.spin * step;
                piece.flip += piece.flipSpeed * step;
                if (piece.position.y < floor && piece.velocity.y < 0f) pieces.RemoveAt(i);
                else pieces[i] = piece;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (Piece piece in pieces)
            {
                float turn = Mathf.Cos(piece.flip), radians = piece.angle * Mathf.Deg2Rad;
                Vector2 right = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (piece.size.x / 2f);
                Vector2 up = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * (piece.size.y / 2f * turn);
                Color32 color = Color.Lerp(Color.black, piece.color, 0.6f + 0.4f * Mathf.Abs(turn));
                int first = mesh.currentVertCount;
                mesh.AddVert(piece.position - right - up, color, Vector2.zero);
                mesh.AddVert(piece.position - right + up, color, Vector2.zero);
                mesh.AddVert(piece.position + right + up, color, Vector2.zero);
                mesh.AddVert(piece.position + right - up, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
