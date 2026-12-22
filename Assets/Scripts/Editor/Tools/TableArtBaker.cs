using System.IO;
using UnityEditor;
using UnityEngine;

namespace Editor.Tools
{
    /// <summary>Bakes the felt background, card shadow and pile slot PNGs deterministically.</summary>
    public static class TableArtBaker
    {
        private const string FeltPath = "Assets/Sprites/Table/felt_green.png";
        private const string ShadowPath = "Assets/Sprites/UI/card_shadow.png";
        private const string SlotPath = "Assets/Sprites/UI/pile_slot.png";
        private const string ThumbFeltPath = "Assets/Sprites/Table/thumb_felt_green.png";
        private const string ThumbFeltShaderPath = "Assets/Sprites/Table/thumb_felt_green_shader.png";

        private const int FeltWidth = 540;
        private const int FeltHeight = 960;
        private const int ThumbWidth = 128;
        private const int ThumbHeight = 228;
        private const int SmallSize = 64;
        private const float CornerRadius = 10f;
        private const float ShadowInset = 12f;
        private const float ShadowBlur = 6f;
        private const float SlotStroke = 2f;
        private const float SlotFillAlpha = 0.45f;
        // 0.11 overlay opacity * 0.5 mid-gray; kept faint, it exists to dither gradient banding.
        private const float NoiseAmplitude = 0.11f * 0.5f;

        private static readonly Vector2 FeltFocus = new Vector2(0.5f, 0.62f);
        private static readonly Vector2 FeltRadius = new Vector2(0.85f, 0.65f);
        private static readonly Color FeltCenter = Hex(0x2f, 0x74, 0x66);
        private static readonly Color FeltMid = Hex(0x22, 0x57, 0x4d);
        private static readonly Color FeltEdge = Hex(0x17, 0x3d, 0x36);

        [MenuItem("Tools/Solitaire/Bake Table Art")]
        public static void Bake()
        {
            WritePng(FeltPath, BakeFelt(FeltWidth, FeltHeight));
            // Both themes render the same felt, so their picker thumbnails are identical downscaled bakes.
            WritePng(ThumbFeltPath, BakeFelt(ThumbWidth, ThumbHeight));
            WritePng(ThumbFeltShaderPath, BakeFelt(ThumbWidth, ThumbHeight));
            WritePng(ShadowPath, BakeShadow());
            WritePng(SlotPath, BakeSlot());
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureImporter(FeltPath, Vector4.zero, true);
            ConfigureImporter(ThumbFeltPath, Vector4.zero, true);
            ConfigureImporter(ThumbFeltShaderPath, Vector4.zero, true);
            ConfigureImporter(ShadowPath, Vector4.one * 24f, false);
            ConfigureImporter(SlotPath, Vector4.one * 16f, false);
            AssetDatabase.SaveAssets();
        }

        private static Texture2D BakeFelt(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var uv = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                    var d = new Vector2((uv.x - FeltFocus.x) / FeltRadius.x, (uv.y - FeltFocus.y) / FeltRadius.y).magnitude;
                    var color = Color.Lerp(FeltCenter, FeltMid, Smoothstep(0f, 0.55f, d));
                    color = Color.Lerp(color, FeltEdge, Smoothstep(0.55f, 1f, d));
                    var gain = 1f + ((Hash01(x, y) - 0.5f) * 2f * NoiseAmplitude);
                    pixels[(y * width) + x] = new Color(color.r * gain, color.g * gain, color.b * gain, 1f);
                }
            }
            texture.SetPixels32(pixels);
            return texture;
        }

        private static Texture2D BakeShadow()
        {
            var texture = new Texture2D(SmallSize, SmallSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[SmallSize * SmallSize];
            var half = (SmallSize * 0.5f) - ShadowInset;
            for (var y = 0; y < SmallSize; y++)
            {
                for (var x = 0; x < SmallSize; x++)
                {
                    var sd = RoundedRectDistance(x + 0.5f, y + 0.5f, half, CornerRadius);
                    var alpha = Smoothstep(0f, 1f, Mathf.Clamp01(0.5f - (sd / ShadowBlur)));
                    pixels[(y * SmallSize) + x] = new Color(0f, 0f, 0f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            return texture;
        }

        private static Texture2D BakeSlot()
        {
            var texture = new Texture2D(SmallSize, SmallSize, TextureFormat.RGBA32, false);
            var pixels = new Color32[SmallSize * SmallSize];
            var half = SmallSize * 0.5f;
            for (var y = 0; y < SmallSize; y++)
            {
                for (var x = 0; x < SmallSize; x++)
                {
                    var sd = RoundedRectDistance(x + 0.5f, y + 0.5f, half, CornerRadius);
                    var coverage = Mathf.Clamp01(0.5f - sd);
                    var stroke = Mathf.Clamp01(0.5f + sd + SlotStroke);
                    var alpha = coverage * Mathf.Lerp(SlotFillAlpha, 1f, stroke);
                    pixels[(y * SmallSize) + x] = new Color(stroke, stroke, stroke, alpha);
                }
            }
            texture.SetPixels32(pixels);
            return texture;
        }

        /// <summary>Signed distance (negative inside) to a rounded square centered in the texture.</summary>
        private static float RoundedRectDistance(float x, float y, float halfExtent, float radius)
        {
            var center = SmallSize * 0.5f;
            var qx = Mathf.Abs(x - center) - (halfExtent - radius);
            var qy = Mathf.Abs(y - center) - (halfExtent - radius);
            var outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float Smoothstep(float edge0, float edge1, float value)
        {
            var t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - (2f * t));
        }

        /// <summary>Integer hash so re-baking yields byte-identical files (no time-seeded RNG).</summary>
        private static float Hash01(int x, int y)
        {
            unchecked
            {
                var h = (uint)((x * 374761393) + (y * 668265263));
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / (float)0x1000000;
            }
        }

        private static Color Hex(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }

        private static void WritePng(string assetPath, Texture2D texture)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        /// <summary>Applies sprite import settings; <paramref name="opaqueGradient"/> marks the felt bakes.</summary>
        private static void ConfigureImporter(string assetPath, Vector4 border, bool opaqueGradient)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.spriteBorder = border;
            if (opaqueGradient)
            {
                // Block compression bands the smooth gradient, so it stays uncompressed; the felt is
                // fully opaque, so dropping alpha imports it as RGB24 instead of RGBA32.
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaSource = TextureImporterAlphaSource.None;
            }
            importer.SaveAndReimport();
        }
    }
}
