using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Component.Celebration
{
    /// <summary>
    /// Draws any number of <see cref="Spark"/>s as one mesh. Unlike a particle system it takes its place among its UI
    /// siblings, so it can sit between a panel's scrim and its card.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SparkGraphic : Graphic
    {
        [Tooltip("One sprite per SparkShape, in its order. They must share an atlas: the mesh has one texture.")]
        [SerializeField] private Sprite[] shapes;

        private readonly List<Spark> sparks = new();

        public override Texture mainTexture => ((shapes != null) && (shapes.Length > 0) && (shapes[0] != null)) ? shapes[0].texture : s_WhiteTexture;

        /// <summary>Replaces what is drawn; an empty list draws nothing.</summary>
        public void Show(IReadOnlyList<Spark> next)
        {
            if ((sparks.Count == 0) && (next.Count == 0)) return;

            sparks.Clear();
            sparks.AddRange(next);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var spark in sparks) AddQuad(mesh, spark);
        }

        private void AddQuad(VertexHelper mesh, in Spark spark)
        {
            var sprite = shapes[(int)spark.Shape];
            var uv = DataUtility.GetOuterUV(sprite);
            var inset = DataUtility.GetPadding(sprite);
            var size = sprite.rect.size;
            Color32 tint = spark.Color * color;
            float radians = spark.Angle * Mathf.Deg2Rad;
            var across = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * spark.Size.x;
            var up = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)) * spark.Size.y;

            // The atlas cuts a sprite's empty border off, so the quad shrinks by it and the picture keeps its size and centre.
            float left = (inset.x / size.x) - 0.5f;
            float bottom = (inset.y / size.y) - 0.5f;
            float right = 0.5f - (inset.z / size.x);
            float top = 0.5f - (inset.w / size.y);

            int first = mesh.currentVertCount;
            mesh.AddVert(spark.Position + (across * left) + (up * bottom), tint, new Vector4(uv.x, uv.y));
            mesh.AddVert(spark.Position + (across * left) + (up * top), tint, new Vector4(uv.x, uv.w));
            mesh.AddVert(spark.Position + (across * right) + (up * top), tint, new Vector4(uv.z, uv.w));
            mesh.AddVert(spark.Position + (across * right) + (up * bottom), tint, new Vector4(uv.z, uv.y));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
